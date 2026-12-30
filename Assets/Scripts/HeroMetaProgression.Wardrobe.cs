using System;
using UnityEngine;

namespace CubeRift
{
    // One entry per run that has paid out. Locations only increase within a run.
    [Serializable]
    public sealed class BossReceipt
    {
        public string RunId;
        public int LastLocation;
        public int Earned;
    }

    internal enum OutfitResult { Equipped, Purchased, Owned, Insufficient, Unavailable }

    public static partial class HeroMetaProgression
    {
        internal const int OutfitCount = 5;
        private static readonly int[] Prices = { 0, 10, 30, 50, 90, 150 };

        internal static int Sparks
        {
            get { EnsureLoaded(); return data.Sparks; }
        }

        internal static int BossReward(int location, RoomRouteType route)
        {
            int tier = Mathf.Clamp(location, 1, 5) + 1;
            return route switch
            {
                RoomRouteType.Recovery => tier * 5,
                RoomRouteType.Elite => (tier * 15 + 1) / 2,
                _ => tier * 6
            };
        }

        private static BossReceipt Receipt(string id) =>
            data.BossReceipts.Find(r => r != null && r.RunId == id);

        internal static int RunSparks(string id)
        {
            EnsureLoaded();
            return Math.Max(0, Receipt(id)?.Earned ?? 0);
        }

        internal static int PayBoss(string id, int location, RoomRouteType route)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(id) || location < 1 || !storage.CanWrite) return 0;
            var receipt = Receipt(id);
            if (receipt != null && receipt.LastLocation >= location)
            {
                Debug.Log($"SPARKS repeat location={location} balance={data.Sparks}");
                return 0;
            }

            // The receipt and the wallet share one atomic write. Replaying a room, even
            // from a pre-kill backup with a different route, cannot pay for it twice.
            int gain = Math.Min(BossReward(location, route), int.MaxValue - data.Sparks);
            bool first = receipt == null;
            if (first)
            {
                receipt = new BossReceipt { RunId = id };
                data.BossReceipts.Add(receipt);
            }
            int previous = receipt.LastLocation, earned = receipt.Earned;
            receipt.LastLocation = location;
            receipt.Earned = SafeAdd(earned, gain);
            data.Sparks += gain;
            if (!SaveLoaded())
            {
                data.Sparks -= gain;
                if (first) data.BossReceipts.Remove(receipt);
                else { receipt.LastLocation = previous; receipt.Earned = earned; }
                return 0;
            }
            Debug.Log($"SPARKS boss location={location} route={route} gain={gain} balance={data.Sparks}");
            return gain;
        }

        private static bool ValidOutfit(int id) => id >= 0 && id <= OutfitCount;

        private static bool Owns(HeroMetaClassData profile, int id) => id == 0 ||
            (ValidOutfit(id) && (profile.OwnedOutfits & (1 << (id - 1))) != 0);

        internal static int OutfitPrice(int id) => Prices[id];

        internal static int Equipped(HeroClass hero)
        {
            EnsureLoaded();
            return ClassData(hero).EquippedOutfit;
        }

        internal static bool Owned(HeroClass hero, int id)
        {
            EnsureLoaded();
            return Owns(ClassData(hero), id);
        }

        internal static OutfitResult Wear(HeroClass hero, int id, bool purchase)
        {
            EnsureLoaded();
            if (!ValidOutfit(id) || !Enum.IsDefined(typeof(HeroClass), hero)) return OutfitResult.Unavailable;
            var profile = ClassData(hero);
            bool owned = Owns(profile, id);
            if (owned && profile.EquippedOutfit == id) return OutfitResult.Owned;
            if (!owned && !purchase) return OutfitResult.Unavailable;
            int price = owned ? 0 : OutfitPrice(id);
            if (data.Sparks < price) return OutfitResult.Insufficient;
            if (!storage.CanWrite) return OutfitResult.Unavailable;

            int previous = profile.EquippedOutfit, mask = profile.OwnedOutfits;
            if (!owned) profile.OwnedOutfits |= 1 << (id - 1);
            profile.EquippedOutfit = id;
            data.Sparks -= price;
            if (!SaveLoaded())
            {
                data.Sparks += price;
                profile.OwnedOutfits = mask;
                profile.EquippedOutfit = previous;
                return OutfitResult.Unavailable;
            }
            Debug.Log($"OUTFIT worn hero={hero} id={id} price={price} balance={data.Sparks}");
            return owned ? OutfitResult.Equipped : OutfitResult.Purchased;
        }
    }
}
