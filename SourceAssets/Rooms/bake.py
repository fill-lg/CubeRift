"""Bake Sculta's Z-up boxes into Unity room layouts, wall lanterns and rift splinters. No runtime dependency."""
from itertools import combinations, product
from pathlib import Path
from tempfile import TemporaryDirectory
import argparse
import math
import os
import shutil
import subprocess

HERE = Path(__file__).resolve().parent
TARGET = HERE.parents[1] / "Assets/Scripts/ArenaLayout.Generated.cs"
# Main pieces use the matching prefab dimensions in ArenaTemplateBuilder.
MODELS = {
    "RingCourt": (4, 8, (1.4, 1.4, 3.195)),
    "Crossroads": (4, 4, (2.2, 1.4, 1.57)),
    "SplitGallery": (4, 2, (3.3, 1, 1.7)),
    "CitadelA": (6, 0, (1.75, 1.75, 3.375)),
    "CitadelB": (8, 0, (1.75, 1.75, 3.375)),
    "CitadelC": (8, 0, (1.75, 1.75, 3.375)),
}


def read_boxes(obj):
    parts = {}
    for line in obj.read_text().splitlines():
        if line.startswith("o "):
            name = line[2:].strip()
            if name in parts:
                raise ValueError(f"{obj.name}: duplicate {name}")
            verts = parts[name] = []
        elif line.startswith("v "):
            verts.append(tuple(map(float, line.split()[1:4])))
    boxes = {}
    for name, verts in parts.items():
        edges = [sorted(set(values)) for values in zip(*verts)]
        if len(verts) != 8 or any(len(e) != 2 for e in edges) or set(verts) != set(product(*edges)):
            raise ValueError(f"{name} must be an axis-aligned box")
        (left, right), (near, far), (bottom, top) = edges
        boxes[name] = tuple(round(n, 5) for n in (
            (left + right) / 2, -(near + far) / 2, right - left, far - near, top - bottom, bottom))
    return boxes


def export_boxes(name, obj, sculta):
    subprocess.run([sculta, "eval", "--strict", "--scene", "--out", obj,
                    HERE / (name + ".sculta")], check=True, stdout=subprocess.DEVNULL)
    return read_boxes(obj)


def bake(name, obj, sculta):
    parts = export_boxes(name, obj, sculta)
    mains, rails, dims = MODELS[name]
    x, z, width, depth, h, bottom = parts.pop("Deck")
    if (x, z, depth, h, bottom) != (0, 0, 25, 1.3, -1.3) or width < 25 or (width - 25) % 4:
        raise ValueError(f"{name} needs a centred deck with complete 2 m tiles")
    pieces = list(parts.values())
    lines = [f"        internal static readonly ArenaLayout {name} = new ArenaLayout({int(width)},"]
    for prefix, count in (("Main", mains), ("Rail", rails)):
        lines.append("            new Block[] {")
        for i in range(count):
            key = prefix + str(i)
            x, z, w, d, h, y = parts.pop(key)
            if (y != 0 or abs(x) + w/2 > width/2 - 1.6 or abs(z) + d/2 > depth/2 - 1.6
                    or abs(x) - w/2 < 2.5):
                raise ValueError(f"{name}/{key} outside the allowed area or blocking the centre")
            if prefix == "Main" and (w, d, h) != dims or prefix == "Rail" and (min(w,d), h) != (.7, .81):
                raise ValueError(f"{name}/{key} does not match the Unity model")
            lines.append(f"                new Block({x:g}f, {z:g}f, {w:g}f, {d:g}f),")
        lines.append("            }" + ("," if prefix == "Main" else ");"))
    if parts:
        raise ValueError(f"{name} has unexpected objects: {list(parts)}")
    gap = min(math.hypot(max(0, abs(a[0]-b[0]) - (a[2]+b[2])/2),
                         max(0, abs(a[1]-b[1]) - (a[3]+b[3])/2))
              for a, b in combinations(pieces, 2))
    if gap < 2:
        raise ValueError(f"{name}: only {gap:.2f} m between obstacles")
    print(f"{name}: {width:g} x {depth:g} m, {mains + rails} pieces, closest pair {gap:.2f} m")
    return "\n".join(lines)


def lantern(obj, sculta):
    palette = ("stone", "dark", "roof", "trim", "glow")
    lines = ["        private void Beacon(float x, float y, float z, float scale,",
             "            int stone, int dark, int roof, int trim, int glow)", "        {"]
    parts = export_boxes("Beacon", obj, sculta)
    for name, (x, z, w, d, h, bottom) in sorted(parts.items()):
        slot = name.rstrip("0123456789").lower()
        if (slot not in palette or abs(x)+w/2 > 1 or abs(z)+d/2 > 1 or
                bottom < 0 or bottom+h > 3.2):
            raise ValueError(f"Bad palette name or out of bounds: Beacon/{name}")
        def offset(axis, value):
            return axis if not value else f"{axis}{value:+g}f*scale"
        lines.append(f"            Box({offset('x', x)}, {offset('y', bottom+h/2)}, "
                     f"{offset('z', z)}, {w:g}f*scale, {h:g}f*scale, {d:g}f*scale, {slot});")
    return "\n".join(lines + ["        }"])


def splinter(obj, sculta):
    parts = export_boxes("Splinter", obj, sculta)
    palette = {"Shoe":"Obsidian", "Glass":"Glass", "Shade":"Slate", "Glow":"Core", "Tip":"Tip"}
    lines = ["        private void Splinter(UnityEngine.Vector3 origin, UnityEngine.Quaternion pose, float width, float height)",
             "        {", "            void Part(float x, float y, float z, float w, float h, float d, int color) =>",
             "                Box(origin + pose * new UnityEngine.Vector3(x*width,y*height,z*width),",
             "                    new UnityEngine.Vector3(w*width,h*height,d*width),pose,color);"]
    for name,(x,z,w,d,h,bottom) in sorted(parts.items()):
        slot = palette[name.rstrip("0123456789")]
        if abs(x)+w/2 > .32 or abs(z)+d/2 > .24 or bottom < 0 or bottom+h > 1.05:
            raise ValueError(f"Bad splinter bounds for {name}")
        lines.append(f"            Part({x:g}f, {bottom+h/2:g}f, {z:g}f, {w:g}f, {h:g}f, {d:g}f, {slot});")
    return "\n".join(lines + ["        }"])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="compare without writing")
    parser.add_argument("--sculta", default=shutil.which("sculta") or
                        os.path.expanduser("~/.local/bin/sculta"))
    args = parser.parse_args()
    with TemporaryDirectory() as tmp:
        fields = [bake(name, Path(tmp) / (name + ".obj"), args.sculta) for name in MODELS]
        lamp = lantern(Path(tmp) / "Beacon.obj", args.sculta)
        tooth = splinter(Path(tmp) / "Splinter.obj", args.sculta)
    for cls, body in (("ArenaLayout", "\n\n".join(fields)), ("RiftScenery", lamp), ("RiftShardMesh", tooth)):
        target = TARGET.with_name(cls + ".Generated.cs")
        result = ("// Generated by SourceAssets/Rooms/bake.py from Sculta. Edit the .sculta files.\n"
                  f"namespace CubeRift\n{{\n    internal sealed partial class {cls}\n    {{\n"
                  + body + "\n    }\n}\n")
        if args.check:
            if not target.exists() or result != target.read_text():
                raise SystemExit(f"Out of date: {target}")
        else:
            target.write_text(result)


if __name__ == "__main__":
    main()
