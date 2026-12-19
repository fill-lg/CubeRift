using UnityEngine;
using UnityEngine.InputSystem;

namespace CubeRift
{
    // Save order. Append new actions at the end so existing bindings stay valid.
    internal enum PlayKey
    {
        Forward, Left, Back, Right, Dodge, Secondary, Target, Drink, Map,
        Risk, Runes, Heal, Brew, Buy, Vitality, Forge, Altar
    }

    internal static class PlayControls
    {
        private static readonly Key[] Defaults =
        {
            Key.W, Key.A, Key.S, Key.D, Key.Space, Key.E, Key.Q, Key.F, Key.M,
            Key.X, Key.C, Key.H, Key.J, Key.B, Key.V, Key.G, Key.T
        };

        internal static int Count => Defaults.Length;
        internal static Key[] DefaultKeys() => (Key[])Defaults.Clone();
        internal static Key Get(PlayKey action) =>
            Application.isPlaying ? GameSettings.Current.Binding(action) : Defaults[(int)action];

        // Reserve confirmation, restart, pause, choice and OS shortcuts.
        internal static bool Allowed(Key key)
        {
            if (key == Key.R || key == Key.Y || key == Key.N) return false;
            return ((int)key >= (int)Key.A && (int)key <= (int)Key.Z) || key == Key.Space || key == Key.Tab ||
                key == Key.LeftShift || key == Key.RightShift || key == Key.LeftCtrl || key == Key.RightCtrl ||
                key == Key.LeftArrow || key == Key.RightArrow || key == Key.UpArrow || key == Key.DownArrow;
        }

        internal static bool Valid(Key[] bindings)
        {
            if (bindings == null || bindings.Length != Count) return false;
            for (int i=0; i<bindings.Length; i++)
            {
                if (!Allowed(bindings[i])) return false;
                for (int j=0; j<i; j++)
                    if (bindings[i] == bindings[j]) return false;
            }
            return true;
        }

        internal static int AssignedTo(Key key)
        {
            for (int i=0; i<Count; i++)
                if (Get((PlayKey)i) == key) return i;
            return -1;
        }

        internal static string Name(PlayKey action) => Name(Get(action));
        internal static string Name(Key key) => key switch
        {
            Key.Space => Localization.CurrentLanguage == Localization.Russian ? "ПРОБЕЛ" : "SPACE",
            Key.LeftShift => "L SHIFT", Key.RightShift => "R SHIFT",
            Key.LeftCtrl => "L CTRL", Key.RightCtrl => "R CTRL",
            Key.LeftArrow => "LEFT", Key.RightArrow => "RIGHT",
            Key.UpArrow => "UP", Key.DownArrow => "DOWN", Key.Tab => "TAB",
            _ => key.ToString()
        };

        internal static string MoveLabel()
        {
            string f = Name(PlayKey.Forward), l = Name(PlayKey.Left), b = Name(PlayKey.Back), r = Name(PlayKey.Right);
            return f.Length+l.Length+b.Length+r.Length == 4 ? f+l+b+r : $"{f} / {l} / {b} / {r}";
        }

        internal static bool Pressed(PlayKey action)
        {
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard[Get(action)].wasPressedThisFrame;
        }

        internal static Vector2 Move()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return Vector2.zero;
            int x = (keyboard[Get(PlayKey.Right)].isPressed ? 1 : 0) - (keyboard[Get(PlayKey.Left)].isPressed ? 1 : 0);
            int y = (keyboard[Get(PlayKey.Forward)].isPressed ? 1 : 0) - (keyboard[Get(PlayKey.Back)].isPressed ? 1 : 0);
            return new Vector2(x,y).normalized;
        }
    }
}
