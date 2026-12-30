using UnityEngine;

namespace CubeRift
{
    // Geometry and dyes only. No gameplay stats, colliders, hit tests or weapon sockets.
    internal static partial class HeroOutfits
    {
        internal enum Dye { Cloth, Plate, Trim, Shade, Glow, Lining, Steel }
        internal enum Slot { Root, Neck, Body, Cape, Middle, Hem, Shield, Sword, Quiver, Upper, Lower, Staff }

        internal readonly struct Detail
        {
            internal readonly Slot Pivot;
            internal readonly Dye Tone;
            internal readonly Vector3 LocalCenter, Size;
            internal readonly int Angle;

            internal Detail(Slot slot, Dye tone, int x, int y, int z, int w, int h, int d, int angle)
            {
                Pivot = slot;
                Tone = tone;
                LocalCenter = new Vector3(x,y,z) * .001f;
                Size = new Vector3(w,h,d) * .001f;
                Angle = angle;
            }
        }

        internal sealed class Outfit
        {
            internal readonly string Russian, English;
            internal readonly string[] Replaced;
            internal readonly Color32[] Palette;
            internal readonly Detail[] Parts;

            internal Outfit(string ru, string en, int[] colors, string[] replaced, Detail[] parts)
            {
                Russian = ru;
                English = en;
                Replaced = replaced;
                Parts = parts;
                Palette = new Color32[colors.Length];
                for (int i=0; i<colors.Length; ++i)
                {
                    int rgb = colors[i];
                    Palette[i] = new Color32((byte)(rgb>>16), (byte)(rgb>>8), (byte)rgb, 255);
                }
            }
        }

        internal static Outfit Get(HeroClass hero, int id)
        {
            Outfit[] list = hero == HeroClass.Archer ? ArcherItems : hero == HeroClass.Mage ? MageItems : WarriorItems;
            return id > 0 && id <= list.Length ? list[id-1] : null;
        }

        internal static string Name(HeroClass hero, int id)
        {
            var model = Get(hero, id);
            bool ru = Localization.CurrentLanguage == Localization.Russian;
            if (model == null) return ru ? "Базовый" : "Original";
            return ru ? model.Russian : model.English;
        }
    }
}
