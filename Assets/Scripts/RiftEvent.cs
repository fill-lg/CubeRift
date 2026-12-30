using UnityEngine;
using UnityEngine.InputSystem;
using static CubeRift.RiftMarket;

namespace CubeRift
{
    // Owned by the room. Only completed objectives and claimed rewards enter the checkpoint.
    public sealed class RiftEvent : MonoBehaviour
    {
        internal enum Stage { Ready, Running, Expired, Unlocked, Claimed, Camp, Rested }
        internal const int Seconds = 10;
        internal Stage State { get; private set; }
        internal float Remaining { get; private set; }
        internal int Count { get; private set; }
        internal float CampDistanceSquared => camp == null ? float.PositiveInfinity : Direction(camp).sqrMagnitude;
        internal bool NearCamp => flow.NearbyStation == MarketStation.Camp;
        internal bool Brewed { get; private set; }
        internal int Award { get; private set; }
        internal float Notice { get; private set; }
        internal bool Visible => State != Stage.Claimed && State != Stage.Rested || Notice > 0f;

        private GameFlow flow;
        private Transform hero, guide, cache, cover, coins, camp;
        private Transform[] runes, seals, flames;
        private float age;
        private const float Feedback = 2.4f;

        internal void Build(GameFlow owner, bool isCamp, Material dark, Material gold, Material accent)
        {
            flow = owner;
            hero = flow.PlayerHealth.transform;
            var progress = flow.Progression;
            if (isCamp)
            {
                State = progress.LastCampDepth == flow.RoomDepth ? Stage.Rested : Stage.Camp;
                BuildCamp(dark, gold, accent);
                return;
            }

            State = progress.LastCacheDepth == flow.RoomDepth ? Stage.Claimed :
                progress.LastTrialDepth == flow.RoomDepth ? Stage.Unlocked : Stage.Ready;
            if (State == Stage.Claimed) return;
            BuildCache(dark, gold, accent);
            guide = Joint(transform, "Compass", Vector3.zero);
            foreach (int side in new[] { -1, 1 })
            {
                var arm = Part(guide, "Pointer", new Vector3(.16f*side, 0, 0), new Vector3(.12f,.07f,.53f), gold);
                arm.localRotation = Quaternion.Euler(0, -side * 42f, 0);
            }
            guide.gameObject.SetActive(State == Stage.Unlocked);
            if (State == Stage.Unlocked) return;

            // These lanes stay clear of pillars, ring cover, breakables and hazards in all templates.
            runes = new Transform[3];
            seals = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var point = i == 0 ? new Vector3(0,.15f,3.2f) : new Vector3(i == 1 ? -3.4f : 3.4f,.15f,-.5f);
                var beacon = runes[i] = Joint(transform, "Seal" + i, point);
                var frame = seals[i] = Joint(beacon, "Diamond", Vector3.up * 1.4f);
                foreach (int side in new[] { -1, 1 })
                {
                    Part(frame,"Edge",new Vector3(side*.43f,0,0),new Vector3(.11f,.97f,.11f),accent);
                    Part(frame,"Edge",new Vector3(0,side*.43f,0),new Vector3(.76f,.11f,.11f),accent);
                    Part(beacon,"Base",new Vector3(0,0,side*.7f),new Vector3(1.38f,.04f,.09f),accent);
                    Part(beacon,"Base",new Vector3(side*.7f,0,0),new Vector3(.09f,.04f,1.38f),accent);
                }
                Part(frame, "Key", Vector3.zero, Vector3.one*.32f, gold);
                beacon.gameObject.SetActive(false);
            }
        }

        private void BuildCache(Material dark, Material gold, Material mint)
        {
            cache = Joint(transform, "RuneCache", new Vector3(0,.11f,-6.8f));
            Part(cache,"Vault",Vector3.up*.29f,new Vector3(1.14f,.58f,.96f),dark);
            Part(cache,"Inlay",Vector3.up*.53f,new Vector3(1.18f,.12f,1f),mint);
            Part(cache,"Seal",new Vector3(0,.33f,.49f),new Vector3(.29f,.29f,.08f),gold)
                .localRotation = Quaternion.Euler(0,0,45);
            cover = Joint(cache,"Hinge",new Vector3(0,.6f,-.48f));
            Part(cover,"Cover",new Vector3(0,.1f,.48f),new Vector3(1.22f,.2f,1.04f),gold);
            coins = Joint(cache,"Treasure",Vector3.up*1.35f);
            for (int i = -1; i <= 1; ++i)
                Part(coins,"Coin",new Vector3(i*.25f,-Mathf.Abs(i)*.27f,0),new Vector3(.16f,.34f,.34f),gold)
                    .localRotation = Quaternion.Euler(0,35,0);
            cache.gameObject.SetActive(State == Stage.Unlocked);
        }

        private void BuildCamp(Material dark, Material gold, Material fire)
        {
            camp = Joint(transform, "Camp", new Vector3(-1.3f,.11f,-6.2f));
            for (int i=0; i<8; ++i)
            {
                var rot = Quaternion.Euler(0,45*i,0);
                Part(camp,"Stone",rot*Vector3.forward*.78f + Vector3.up*.12f,new Vector3(.49f,.24f,.28f),dark)
                    .localRotation = rot;
            }
            for (int i=0; i<2; ++i)
                Part(camp,"Log",Vector3.up*(.15f+.15f*i),new Vector3(.24f,.18f,1.32f),dark)
                    .localRotation = Quaternion.Euler(0,45+90*i,0);
            flames = new Transform[5];
            for (int i=0; i<flames.Length; ++i)
            {
                var angle = Quaternion.Euler(0,i == 0 ? 15f : 90f*i,0);
                var pos = angle*Vector3.forward*(i == 0 ? 0f : .31f);
                flames[i] = Part(camp,"Flame",pos,Vector3.one*.25f,i == 0 ? gold : fire);
                flames[i].localRotation = angle*Quaternion.Euler(10,0,0);
            }
            AnimateFire();
        }

        private void AnimateFire()
        {
            for (int i=0; i<flames.Length; ++i)
            {
                float height = State == Stage.Rested ? .12f : (i == 0 ? 1.04f : .68f);
                if (!GameSettings.Current.ReducedFlashes) height *= 1f + .18f*Mathf.Sin(age*5f+i*2f);
                Vector3 pos = flames[i].localPosition;
                pos.y = .22f + height*.5f;
                flames[i].localPosition = pos;
                flames[i].localScale = new Vector3(.27f,height,.27f);
            }
        }

        private Vector3 Direction(Transform target)
        {
            Vector3 offset = target.position - hero.position;
            offset.y = 0;
            return offset;
        }

        private void PointTo(Vector3 offset)
        {
            guide.position = hero.position + Vector3.up*.19f + offset.normalized*1.22f;
            if (offset.sqrMagnitude > .01f) guide.rotation = Quaternion.LookRotation(offset);
        }

        // GameFlow calls this only in RiftOpen, so pause, map and transitions never consume time.
        internal void Tick(float dt, Keyboard keyboard)
        {
            age += dt;
            Notice = Mathf.Max(0, Notice - dt);
            if (camp != null)
            {
                AnimateFire();
                if (State != Stage.Camp || keyboard == null || !NearCamp) return;
                bool brew = PlayControls.Pressed(PlayKey.Brew);
                if (!brew && !PlayControls.Pressed(PlayKey.Heal)) return;
                Brewed = brew;
                Notice = Feedback;
                if (!flow.Progression.Rest(flow.RoomDepth, flow.PlayerHealth, brew)) return;
                State = Stage.Rested;
                flow.SaveRoomEvent();
                Debug.Log($"CAMP rested depth={flow.RoomDepth} brew={brew} hp={flow.PlayerHealth.Current} potions={flow.Progression.Potions}");
                return;
            }

            if (State == Stage.Ready || State == Stage.Expired)
            {
                if (keyboard == null || !PlayControls.Pressed(PlayKey.Runes)) return;
                Count = 0;
                State = Stage.Running;
                Remaining = Seconds;
                foreach (var rune in runes) rune.gameObject.SetActive(true);
                guide.gameObject.SetActive(true);
                Debug.Log($"TRIAL started depth={flow.RoomDepth}");
            }

            if (State == Stage.Running)
            {
                Remaining = Mathf.Max(0, Remaining - dt);
                if (Remaining <= 0)
                {
                    foreach (var rune in runes) rune.gameObject.SetActive(false);
                    guide.gameObject.SetActive(false);
                    State = Stage.Expired;
                    Debug.Log($"TRIAL expired depth={flow.RoomDepth}");
                    return;
                }
                Vector3 nearest = Vector3.one*100;
                for (int i=0; i<runes.Length; ++i)
                {
                    if (!runes[i].gameObject.activeSelf) continue;
                    seals[i].localPosition = Vector3.up*(1.36f+.13f*Mathf.Sin(age*3f+i));
                    seals[i].rotation = Quaternion.Euler(0,18f*Mathf.Sin(age*2f+i),45f);
                    Vector3 delta = Direction(runes[i]);
                    if (delta.sqrMagnitude <= 1.32f*1.32f)
                    {
                        runes[i].gameObject.SetActive(false);
                        Count++;
                        Debug.Log($"TRIAL rune={Count} remaining={Remaining:F2}");
                    }
                    else if (delta.sqrMagnitude < nearest.sqrMagnitude) nearest = delta;
                }
                if (Count < runes.Length) { PointTo(nearest); return; }
                State = Stage.Unlocked;
                cache.gameObject.SetActive(true);
                flow.Progression.UnlockCache(flow.RoomDepth);
                flow.SaveRoomEvent();
                Debug.Log($"TRIAL unlocked depth={flow.RoomDepth}");
            }

            if (State == Stage.Unlocked)
            {
                coins.localRotation = Quaternion.Euler(0,age*90f,0);
                var delta = Direction(cache);
                PointTo(delta);
                if (delta.sqrMagnitude > 1.6f*1.6f) return;
                guide.gameObject.SetActive(false);
                Award = flow.Progression.ClaimCache(flow.RoomDepth);
                State = Stage.Claimed;
                Notice = Feedback;
                flow.SaveRoomEvent();
                Debug.Log($"CACHE claimed depth={flow.RoomDepth} amount={Award} gold={flow.Progression.Gold}");
            }
            if (State == Stage.Claimed && cache != null && cache.gameObject.activeSelf)
            {
                float t = Mathf.Clamp01((Feedback-Notice)*1.5f);
                cover.localRotation = Quaternion.Euler(-110*t,0,0);
                coins.localPosition = Vector3.up*(1.35f+t);
                coins.localScale = Vector3.one*(1f-t);
                if (Notice <= 0f) cache.gameObject.SetActive(false);
            }
        }
    }
}
