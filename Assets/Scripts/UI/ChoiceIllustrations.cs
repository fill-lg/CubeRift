using UnityEngine;

namespace CubeRift
{
    // A point-filtered sheet for the three paths and five boss relics.
    // Coordinates are whole pixels with the origin at the bottom left.
    internal sealed class ChoiceIllustrations
    {
        private const int W = 112, H = 38, Rows = 9;
        private readonly Texture2D sheet;
        private readonly Sprite[] sprites = new Sprite[Rows];
        private Color32[] pixels = new Color32[W * H * Rows];
        private int row;

        internal ChoiceIllustrations()
        {
            sheet = new Texture2D(W, H * Rows, TextureFormat.RGBA32, false)
            {
                name = "PathsAndRelics", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point
            };
            Gate();
            Hunt();
            Spring();
            Relic(3, 0x6136AC, 0xB574FF, 0xE2B8FF,
                "       g       ", "      g*g      ", "     g # g     ", "    g #*# g    ",
                "   g #*++# g   ", "  g #*++mm# g  ", " g #*++mmmb# g ", "g*#*++mwmbbb#*g",
                " g #+mmwbbb# g ", "  g #mmbbb# g  ", "   g #bbb# g   ", "    g #b# g    ",
                "     g # g     ", "      g*g      ", "       g       ");
            Relic(4, 0x952951, 0xF04C6B, 0xFF9585,
                "   ggg   ggg   ", "  g+++g g+++g  ", " g+**++g+m+++g ", "g+*++mmm+mmmmmg",
                "g++mmmmwmmmmmbg", "gmmmmmwwwmmmmbg", " gmmwwwwwwwmbg ", " gmmmbwwwmbbbg ",
                "  gmmmbwmbbbg  ", "   gmmmbbbbg   ", "    gmbbbbg    ", "     gbbbg     ",
                "      gbg      ", "       g       ");
            Relic(5, 0x226886, 0x25C6D9, 0x85F7ED,
                "       g       ", "      g*g      ", "     g*++g     ", "ww  g*++mmg  ww",
                " **#g++mmbg#** ", " ++*g+mmmbg*++ ", "  mmg+mmmbgmm  ", "   #gmmbbbg#   ",
                " +**gmmbbbg**+ ", "  ++gmbbbbg++  ", "   mgmbbbbgm   ", "     gbbbg     ",
                "      gbg      ", "       g       ");
            Relic(6, 0x3B4D9A, 0x638FFF, 0x9FE5FF,
                "       g       ", "      g*g      ", "    ++gmg++    ", "   +bb # bb+   ",
                "  +b   *   b+  ", "  +   *+*   +  ", " ggm *+++* mgg ", "g*gm*++w++*mg*g",
                " ggm *+m+* mgg ", "  +   *m*   +  ", "  +b   *   b+  ", "   +bb # bb+   ",
                "    ++gmg++    ", "      g*g      ", "       g       ");
            Relic(7, 0x922739, 0xF04C43, 0xFF9464,
                "      ggg      ", "    gg***gg    ", "  gg*++++++gg  ", "gg*++++++++++gg",
                "g+gg+++++++ggbg", "gmm+gg+++ggbbbg", "gmmmm+gggbbbbmg", "gmmmmm+gbbbmmmg",
                "gmmmmm+gbbmmmbg", "gmmmmm+gbmmmbbg", "gmbbmm+gbbmbbbg", "ggbbbm+gbbbbbgg",
                "  ggbb+gbbbgg  ", "    ggbgbgg    ", "      ggg      ");
            row = 8;
            Stamp(0x754333, 0xD88235, 0xFFD05B,
                "       g       ", "   +   g   +   ", "    +     +    ", "     ggggg     ",
                "   gg+***+gg   ", "  g+wm#b#mwwg  ", " g+wm##*##mwwg ", "g+wwm#####mww+g",
                " gwwm#####mw+g ", "  gwwm#b#mw+g  ", "   ggm+++mgg   ", "     ggggg     ",
                "    +     +    ", "   +   g   +   ", "       g       ");
            sheet.SetPixels32(pixels);
            sheet.Apply(false, true);
            pixels = null;
            for (int i = 0; i < Rows; ++i)
                sprites[i] = Sprite.Create(sheet, i == 8 ? new Rect((W-H)/2, i*H, H, H) : new Rect(0, i * H, W, H),
                    new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
        }

        internal Sprite KeenEye => sprites[8];

        internal Sprite Route(RoomRouteType type) => sprites[type == RoomRouteType.Elite ? 1 :
            type == RoomRouteType.Recovery ? 2 : 0];

        internal Sprite Relic(BossRelicId id) => id switch
        {
            BossRelicId.WardenHeart => sprites[4],
            BossRelicId.WindstepPrism => sprites[5],
            BossRelicId.RiftReach => sprites[6],
            BossRelicId.BloodedgeCube => sprites[7],
            _ => sprites[3]
        };

        internal void Dispose()
        {
            foreach (var sprite in sprites) Object.Destroy(sprite);
            Object.Destroy(sheet);
        }

        private static Color32 Ink(int hex) =>
            new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        private void Box(int x, int y, int w, int h, int color)
        {
            Color32 ink = Ink(color);
            for (int v = Mathf.Max(0, y); v < Mathf.Min(H, y + h); v++)
            for (int u = Mathf.Max(0, x); u < Mathf.Min(W, x + w); u++)
                pixels[(row * H + v) * W + u] = ink;
        }

        private void Spark(int x, int y, int color)
        {
            Box(x - 1, y, 3, 1, color);
            Box(x, y - 1, 1, 3, color);
            Box(x, y, 1, 1, 0xFFFCE6);
        }

        private void Hills(int top, int horizon, int distant, int close)
        {
            for (int y = 0; y < H; y++)
            {
                var tint = Color32.Lerp(Ink(horizon), Ink(top), Mathf.Clamp01((y / 3 * 3 - 10) / 26f));
                for (int x = 0; x < W; ++x) pixels[(row * H + y) * W + x] = tint;
            }
            for (int x = 0; x < W; x += 2)
            {
                int ridge = Mathf.Abs((x + row * 5) % 39 - 20);
                Box(x, 0, 2, 13 + ridge * 2 / 3, distant);
                Box(x, 0, 2, 6 + Mathf.Abs((x + 4) % 32 - 16) / 2, close);
            }
        }

        private void Pine(int x, int y, int height, int color)
        {
            Box(x - 1, y, 2, height, color);
            for (int h = 2; h < height; h += 2)
            {
                int half = h / 4 + h % 6 / 2;
                Box(x - half, y + height - h, 2 * half + 1, 2, color);
            }
        }

        private void Gate()
        {
            row = 0;
            Hills(0x244978, 0x99E9FD, 0x457BA7, 0x285177);
            Box(76, 24, 10, 10, 0xFFDF94);
            Box(74, 26, 14, 6, 0xFFDF94);
            Box(19, 30, 17, 1, 0xACE9FA);
            Box(24, 31, 7, 2, 0xACE9FA);
            Box(67, 25, 16, 1, 0xFFEAC1);
            Box(0, 0, W, 8, 0x142D47);
            for (int x = 0; x < W; x += 12)
                Box(x, 7, 11, 2, 0x42ADAB);
            for (int i = 0; i < 4; i++)
                Box(40 + i * 3, i * 2, 32 - i * 6, 1, 0x79BADA);
            Box(45, 8, 22, 21, 0x10213B);
            Box(50, 8, 12, 17, 0x2BBAD3);
            Box(52, 8, 8, 14, 0x67ECFF);
            Box(54, 8, 4, 11, 0xD6FCFF);
            foreach (int side in new [] { 45, 62 })
            {
                Box(side, 9, 4, 17, 0x35577A);
                Box(side, 9, 1, 17, 0x81ADC3);
                Box(side - 1, 22, 7, 2, 0xF6BB5D);
                Box(side - 1, 8, 7, 3, 0x18314F);
            }
            Box(42, 26, 28, 4, 0x152744);
            Box(42, 29, 28, 2, 0x77C9DB);
            Box(40, 30, 32, 2, 0x237B86);
            Box(40, 32, 32, 1, 0x68D8B9);
            for (int i = -3; i <= 3; i++)
                Box(52 + Mathf.Abs(i), 28 + i, 8 - 2 * Mathf.Abs(i), 1, 0xFFC660);
            Spark(55, 28, 0xFFFCE6);
            foreach (int x in new [] { 4, 16, 31, 89, 99, 109 })
                Pine(x, 6, 9 + x % 13, 0x122B42);
            Spark(36, 16, 0x94FAFA);
            Spark(78, 13, 0x94FAFA);
        }

        private void Hunt()
        {
            row = 1;
            Hills(0x632547, 0xFF9961, 0xA34243, 0x4C253D);
            Box(0, 0, W, 6, 0x1B1930);
            foreach (int x in new [] { 9, 28, 77, 96 })
            {
                int y = x == 9 || x == 96 ? 27 : 21;
                Box(x, 5, 8, y - 5, 0x2A1931);
                Box(x - 1, y - 3, 10, 3, 0x2A1931);
                for (int j = 0; j < 3; j++) Box(x - 1 + j * 4, y, 2, 2, 0x2A1931);
                Box(x + 3, y - 8, 2, 4, 0xFFAF4F);
                Box(x + 3, 5, 2, 2, 0xFE5B37);
            }
            Stamp(0x563044, 0xBD4739, 0xFF924C,
                "g             g","gg    ggg    gg"," g+  gbmbg  +g "," g++gbm+mbg++g ",
                "  ggmbmgmbmgg  ","   bmbmgmbmb   ","   bbbmgmbbb   ","   ##bmgmb##   ",
                "   #**#g#**#   ","   b#w#g#w#b   ","   bm#bbb#mb   ","   bmmb#bmmb   ",
                "   bbm###mbb   ","    bg###gb    ","    g     g    ");
            for (int i = 0; i < 23; ++i)
                Box((i * 43 + 8) % W, 1 + i * 7 % 14, 1, 1 + i % 2, 0xFFB756);
        }

        private void Spring()
        {
            row = 2;
            Hills(0x13566B, 0xADFFBF, 0x388D7C, 0x225C5E);
            foreach (int x in new [] { 0, 9, 21, 30, 38, 74, 83, 91, 104, 110 })
                Pine(x, 5, 11 + Mathf.Abs(56 - x) / 4 + x % 8, 0x103B44);
            Box(0, 0, W, 9, 0x135061);
            for (int i = 0; i < 26; i++)
                Box(i * 19 % W, i * 5 % 9, 3 + i % 8, 1, 0x21888A);
            for (int i = 0; i < 3; ++i)
            {
                Box(40 + 3 * i, 6 + i * 3, 32 - i * 6, 3, 0x183447);
                Box(40 + 3 * i, 8 + i * 3, 32 - i * 6, 1, 0x72DF9D);
            }
            Box(50, 14, 12, 2, 0xD4FFAC);
            for (int y = -8; y <= 8; ++y)
            {
                int span = 9 - Mathf.Abs(y);
                Box(56 - span, 25 + y, 2 * span, 1, 0x2CC88C);
                Box(56 - span, 25 + y, span, 1, 0x65FFB6);
            }
            Box(54, 20, 4, 10, 0xFFFDCC);
            Box(51, 23, 10, 4, 0xFFFDCC);
            Spark(42, 24, 0xFFF9A4);
            Spark(67, 30, 0xFFF9A4);
            Box(51, 4, 10, 1, 0x7BF5B3);
            Box(53, 2, 6, 1, 0x45D29F);
        }

        private void Relic(int index, int low, int mid, int high, params string[] rune)
        {
            row = index;
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int d = Mathf.Abs(56 - x) + Mathf.Abs(19 - y);
                float glow = Mathf.Clamp01(1 - d / 4 * .10f);
                pixels[(row * H + y) * W + x] = Color32.Lerp(Ink(0x101833), Ink(low), glow * .85f);
            }
            for (int i = 0; i < 26; i++)
                Box((17 * i + index * 13) % W, (11 * i + index * 5) % H, 1, 1, low);
            Spark(26, 11 + index, high);
            Spark(82, 30 - index, high);
            Box(7, 19, 14, 1, low);
            Box(91, 19, 14, 1, low);
            Stamp(low, mid, high, rune);
        }

        private void Stamp(int low, int mid, int high, params string[] rune)
        {
            for (int y = 0; y < rune.Length; y++)
            for (int x = 0; x < rune[y].Length; x++)
            {
                int ink = rune[y][x] switch
                {
                    '#' => 0x111425, 'g' => 0xFFCB67, 'b' => low, 'm' => mid,
                    '+' => high, '*' => 0xFFF0B4, 'w' => 0xFFFFFF, _ => -1
                };
                if (ink >= 0) Box(41 + 2*x, 32 - 2*y, 2, 2, ink);
            }
        }
    }
}
