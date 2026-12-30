using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    // One entry per pixel size. Refresh rate is independent of the game's frame cap.
    internal sealed class DisplayModes
    {
        private readonly HashSet<Vector2Int> supported = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> custom = new HashSet<Vector2Int>();
        private readonly List<Vector2Int> entries = new List<Vector2Int>();
        public IReadOnlyList<Vector2Int> Entries => entries;
        public Vector2Int Desktop { get; private set; }
        public Vector2Int Maximum { get; private set; }
        public static Vector2Int Current => new Vector2Int(Screen.width, Screen.height);
        public bool IsCustom(Vector2Int size) => custom.Contains(size);
        public bool IsSupported(Vector2Int size) => supported.Contains(size);

        public void Read(GameSettingsSnapshot settings)
        {
            supported.Clear();
            custom.Clear();
            entries.Clear();
            var display = Screen.mainWindowDisplayInfo;
            Desktop = new Vector2Int(display.width, display.height);
            if (Desktop.x <= 0 || Desktop.y <= 0)
            {
                var fallback = Screen.currentResolution;
                Desktop = new Vector2Int(fallback.width, fallback.height);
            }
            Maximum = Vector2Int.Max(Desktop, Current);
            foreach (var mode in Screen.resolutions)
            {
                var size = new Vector2Int(mode.width, mode.height);
                if (!GameSettings.ValidSize(size)) continue;
                supported.Add(size);
                Maximum = Vector2Int.Max(Maximum, size);
            }
            if (GameSettings.ValidSize(Desktop)) supported.Add(Desktop);
            int maxSide = SystemInfo.maxTextureSize > 0 ? Mathf.Min(16384, SystemInfo.maxTextureSize) : 16384;
            Maximum = Vector2Int.Min(Maximum, new Vector2Int(maxSide, maxSide));
            foreach (var size in settings.CustomResolutions)
                if (Fits(size) && custom.Add(size)) entries.Add(size);
            var sorted = new List<Vector2Int>(supported);
            sorted.Sort((a,b) => a.x == b.x ? b.y.CompareTo(a.y) : b.x.CompareTo(a.x));
            foreach (var size in sorted)
                if (!custom.Contains(size)) entries.Add(size);
            // A resized window is still a valid selection, even on a system with no mode list.
            if (!entries.Contains(Current)) entries.Insert(0, Current);
        }

        public bool Fits(Vector2Int size) => GameSettings.ValidSize(size) &&
            size.x <= Maximum.x && size.y <= Maximum.y;

        public static string Pixels(Vector2Int size) => $"{size.x} × {size.y}";

        public static string Aspect(Vector2Int size)
        {
            if (size.y <= 0) return "";
            float ratio = size.x / (float)size.y;
            // Do not display 683:384 for a 1366 × 768 screen.
            if (Mathf.Abs(ratio - 16f / 9f) < .004f) return "16:9";
            if (Mathf.Abs(ratio - 1.6f) < .004f) return "16:10";
            if (Mathf.Abs(ratio - 4f / 3f) < .004f) return "4:3";
            int x = size.x, y = size.y;
            while (y != 0) (x,y) = (y,x % y);
            return x > 0 && size.y / x < 100 ? $"{size.x / x}:{size.y / x}" : $"{ratio:0.00}:1";
        }
    }
}
