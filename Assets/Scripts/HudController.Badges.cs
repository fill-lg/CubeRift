using UnityEngine;
using UnityEngine.UI;

namespace CubeRift
{
    public sealed partial class HudController
    {
        private Image portrait, accentLine;
        private Texture2D portraitAtlas;
        private readonly Sprite[] portraits = new Sprite[3];
        private readonly Image[] readyMarks = new Image[3];

        private void CreatePortraits(Transform root)
        {
            // Tiny pixel portraits share one point-filtered texture. The outer
            // silhouette matches the plume, hood and crystal of each character.
            portraitAtlas = new Texture2D(48,16,TextureFormat.RGBA32,false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                name = "ClassPortraits"
            };
            DrawPortrait(HeroClass.Warrior, 0x7C91AB, 0xBACFDF, 0xFFBD49,
                ".......xx.......",
                "......x++x......",
                "......x++x......",
                "....xHH++HHx....",
                "...xHhH++HHHx...",
                "...xHhH++HHHx...",
                "..x++++++++++x..",
                "...xHHHHHHHHx...",
                "...x..oo..oox...",
                "...xHHHL.LHHx...",
                "...xLHLHHLHLx...",
                "....xLLLLLLx....",
                "..x++xxxxxx++x..",
                ".x+h+LL++LL+h+x.",
                ".x+++Lh++hL+++x.",
                ".xLLxLLLLLLxLLx.");
            DrawPortrait(HeroClass.Archer,0x297E61,0x54C387,0xFFC36C,
                "............++..",
                "...........+h+..",
                "......HHHH.++...",
                "....HHhhHHHL....",
                "...HHhHHHHHHL...",
                "...HhHHLLHHHHL..",
                "..HHHLxxxxLHHL..",
                "..HHLxxxxxxLHL..",
                "..HHLxoo.ooLHL..",
                "..HL+xxxxxx+LL..",
                "..LLHHHLLHHHLL..",
                "...LLhhHHHLHL...",
                "....LLLLLLLL....",
                "..LLH++LLHH++L..",
                ".LHHHLH++HHLLHL.",
                ".LLHLHHLL++LHLL.");
            DrawPortrait(HeroClass.Mage,0x54429B,0x9E72F1,0x6CEBFF,
                "..........HHL...",
                "........HHhHHL..",
                "......HHHHL..L..",
                ".....HHhHHHL....",
                "....HHhHHHHHL...",
                "....HHL++HHHL...",
                "...LLL+hh+LLLL..",
                "..LLLLL++LLLLLL.",
                ".HHHHHHHHHHHHHH.",
                "...LxxxxxxxxL...",
                "...Lxoo..ooxL...",
                "...LxxxxxxxxL...",
                "..LHHxxxxxxHHL..",
                "..LHHLH++HLHHL..",
                ".HHhL++hh++LhHH.",
                ".LLLHLH++HLHLLL.");
            portraitAtlas.Apply(false,true);
            Panel(root,"PortraitFrame",18,13,76,76,Track);
            portrait = Panel(root,"Portrait",20,15,72,72,Color.white);
            for (int i=0; i<portraits.Length; ++i)
                portraits[i] = Sprite.Create(portraitAtlas,new Rect(16*i,0,16,16),
                    Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }

        private void DrawPortrait(HeroClass hero, int low, int high, int accent, params string[] rows)
        {
            for (int y=0; y<16; y++)
            for (int x=0; x<16; x++)
            {
                int rgb = rows[y][x] switch
                {
                    'x' => 0x0C1626, 'L' => low, 'H' => high, '+' => accent,
                    'h' => 0xFFF4D9, 'o' => 0x92FFF4,
                    _ => x+y<16 ? 0x22334D : 0x192940
                };
                portraitAtlas.SetPixel(16*(int)hero+x,15-y,
                    new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
            }
        }

        private void SetPortrait(HeroClass hero)
        {
            Sprite selected = portraits[(int)hero];
            if (portrait.sprite == selected) return;
            portrait.sprite = selected;
            accentLine.color = hero == HeroClass.Archer ? Mint : hero == HeroClass.Mage ? Violet : Gold;
        }
    }
}
