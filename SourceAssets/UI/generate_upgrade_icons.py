#!/usr/bin/env python3
"""Generate CubeRift's transparent, class-aware upgrade icon set.

Run from any directory with the managed Python / Pillow installed:
    python SourceAssets/UI/generate_upgrade_icons.py

The generator is deterministic and uses no external artwork or fonts for icons.
"""
from __future__ import annotations

import math
from pathlib import Path
from typing import Iterable, Sequence

from PIL import Image, ImageDraw, ImageFilter, ImageFont

SIZE = 512
SCALE = 3
CANVAS = SIZE * SCALE
ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Assets" / "Art" / "UI" / "UpgradeIcons"
SHEET = ROOT / "SourceAssets" / "UI" / "upgrade_icon_sheet.png"

UPGRADES = (
    "power", "vitality", "swiftness", "haste", "rift_fury",
    "rift_alacrity", "rift_siphon", "ability_mastery", "class_special",
)
CLASSES = ("warrior", "archer", "mage")
PALETTES = {
    "warrior": ((242, 184, 75), (255, 226, 151), (164, 91, 39)),
    "archer": ((89, 225, 232), (184, 252, 255), (33, 128, 155)),
    "mage": ((181, 140, 242), (233, 207, 255), (99, 65, 164)),
}
INK = (10, 18, 32, 255)
EDGE = (7, 13, 25, 255)
IVORY = (237, 246, 250, 255)


def rgba(color: Sequence[int], alpha: int | None = None) -> tuple[int, int, int, int]:
    values = tuple(color[:3])
    return (*values, color[3] if len(color) > 3 and alpha is None else (255 if alpha is None else alpha))


def mix(a: Sequence[int], b: Sequence[int], t: float, alpha: int = 255) -> tuple[int, int, int, int]:
    return tuple(round(a[i] * (1 - t) + b[i] * t) for i in range(3)) + (alpha,)


class Pen:
    def __init__(self, image: Image.Image):
        self.image = image
        self.draw = ImageDraw.Draw(image)

    @staticmethod
    def box(values: Iterable[float]) -> tuple[int, ...]:
        return tuple(round(v * SCALE) for v in values)

    def ellipse(self, box, fill, outline=None, width=1):
        self.draw.ellipse(self.box(box), fill=fill, outline=outline, width=round(width * SCALE))

    def rectangle(self, box, fill, outline=None, width=1, radius=0):
        method = self.draw.rounded_rectangle if radius else self.draw.rectangle
        kwargs = {"radius": round(radius * SCALE)} if radius else {}
        method(self.box(box), fill=fill, outline=outline, width=round(width * SCALE), **kwargs)

    def polygon(self, points, fill, outline=None, width=1):
        pts = [(round(x * SCALE), round(y * SCALE)) for x, y in points]
        self.draw.polygon(pts, fill=fill)
        if outline:
            self.draw.line(pts + [pts[0]], fill=outline, width=round(width * SCALE), joint="curve")

    def line(self, points, fill, width=1, joint="curve"):
        self.draw.line([(round(x * SCALE), round(y * SCALE)) for x, y in points],
                       fill=fill, width=max(1, round(width * SCALE)), joint=joint)

    def arc(self, box, start, end, fill, width=1):
        self.draw.arc(self.box(box), start=start, end=end, fill=fill, width=round(width * SCALE))


def layer() -> Image.Image:
    return Image.new("RGBA", (CANVAS, CANVAS), (0, 0, 0, 0))


def composite_with_shadow(base: Image.Image, symbol: Image.Image, blur=7, offset=(0, 7), opacity=170):
    alpha = symbol.getchannel("A").point(lambda value: value * opacity // 255)
    shadow = Image.new("RGBA", symbol.size, (0, 0, 0, 0))
    shadow.putalpha(alpha)
    shadow = shadow.filter(ImageFilter.GaussianBlur(blur * SCALE / 2))
    base.alpha_composite(shadow, (round(offset[0] * SCALE), round(offset[1] * SCALE)))
    base.alpha_composite(symbol)


def background(accent, light, dark) -> Image.Image:
    image = layer()
    glow = layer()
    gp = Pen(glow)
    gp.ellipse((57, 54, 455, 452), rgba(accent, 70))
    image.alpha_composite(glow.filter(ImageFilter.GaussianBlur(24 * SCALE)))

    shadow = layer()
    sp = Pen(shadow)
    sp.ellipse((48, 52, 468, 472), (0, 0, 0, 190))
    image.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(13 * SCALE)))

    p = Pen(image)
    p.ellipse((43, 39, 469, 465), EDGE, rgba(dark), 7)
    p.ellipse((52, 48, 460, 456), mix(dark, INK, 0.55), rgba(accent, 190), 3)

    gradient = layer()
    pixels = gradient.load()
    top = mix((35, 51, 73), accent, 0.10)
    bottom = mix((8, 15, 28), dark, 0.13)
    for y in range(round(66 * SCALE), round(442 * SCALE)):
        t = (y / SCALE - 66) / 376
        color = mix(top, bottom, t)
        for x in range(round(66 * SCALE), round(442 * SCALE)):
            pixels[x, y] = color
    mask = Image.new("L", gradient.size, 0)
    ImageDraw.Draw(mask).ellipse(Pen.box((66, 62, 446, 442)), fill=255)
    gradient.putalpha(mask)
    image.alpha_composite(gradient)

    p = Pen(image)
    p.ellipse((67, 63, 445, 441), (0, 0, 0, 0), (255, 255, 255, 30), 2)
    p.arc((55, 51, 457, 453), 202, 314, rgba(light, 235), 6)
    p.arc((55, 51, 457, 453), 22, 116, rgba(accent, 160), 4)
    p.arc((77, 73, 435, 431), 202, 280, (255, 255, 255, 34), 3)
    for angle in (45, 135, 225, 315):
        radians = math.radians(angle)
        x = 256 + math.cos(radians) * 192
        y = 252 + math.sin(radians) * 192
        p.ellipse((x - 4, y - 4, x + 4, y + 4), rgba(light, 210))
    return image


def sword(symbol: Image.Image, accent, light, center=(256, 256), angle=-38, scale=1.0):
    tile = layer()
    p = Pen(tile)
    # Local upright sword: long faceted blade, guard and wrapped grip.
    p.polygon([(256, 86), (282, 127), (276, 310), (256, 344), (236, 310), (230, 127)],
              IVORY, EDGE, 7)
    p.polygon([(256, 99), (268, 132), (264, 298), (256, 321)], rgba(light))
    p.line([(239, 139), (244, 294)], (255, 255, 255, 180), 4)
    p.rectangle((205, 326, 307, 351), rgba(accent), EDGE, 6, 8)
    p.polygon([(205, 326), (187, 311), (193, 345), (211, 351)], rgba(dark_global(accent)), EDGE, 4)
    p.polygon([(307, 326), (325, 311), (319, 345), (301, 351)], rgba(dark_global(accent)), EDGE, 4)
    p.rectangle((243, 348, 269, 402), rgba(dark_global(accent)), EDGE, 5, 5)
    for y in (358, 372, 386):
        p.line([(245, y), (267, y + 7)], rgba(light, 180), 4)
    p.ellipse((237, 393, 275, 431), rgba(accent), EDGE, 5)
    tile = tile.resize((round(CANVAS * scale), round(CANVAS * scale)), Image.Resampling.LANCZOS)
    tile = tile.rotate(angle, resample=Image.Resampling.BICUBIC, expand=False)
    x = round((center[0] - 256 * scale) * SCALE)
    y = round((center[1] - 256 * scale) * SCALE)
    symbol.alpha_composite(tile, (x, y))


def dark_global(accent):
    return tuple(round(c * 0.50) for c in accent[:3])


def arrow(p: Pen, start, end, color, width=12, head=24):
    x1, y1 = start
    x2, y2 = end
    dx, dy = x2 - x1, y2 - y1
    length = max(1.0, math.hypot(dx, dy))
    ux, uy = dx / length, dy / length
    px, py = -uy, ux
    p.line([(x1, y1), (x2, y2)], EDGE, width + 7)
    p.line([(x1, y1), (x2, y2)], color, width)
    tip = (x2 + ux * head * 0.45, y2 + uy * head * 0.45)
    back = (x2 - ux * head, y2 - uy * head)
    p.polygon([tip, (back[0] + px * head * 0.65, back[1] + py * head * 0.65),
               (back[0] - px * head * 0.65, back[1] - py * head * 0.65)], color, EDGE, 5)
    for offset in (-1, 1):
        feather = (x1 + ux * 24 + px * offset * 12, y1 + uy * 24 + py * offset * 12)
        p.polygon([(x1 - ux * 5, y1 - uy * 5), feather,
                   (x1 + ux * 40, y1 + uy * 40)], mix(color, IVORY, 0.25), EDGE, 3)


def heart_points(cx=256, cy=260, size=8.3):
    points = []
    for i in range(180):
        t = math.tau * i / 180
        x = 16 * math.sin(t) ** 3
        y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        points.append((cx + x * size, cy - y * size))
    return points


def draw_power(symbol, hero, accent, light, dark):
    p = Pen(symbol)
    if hero == "warrior":
        sword(symbol, accent, light, angle=-42, scale=0.94)
        p = Pen(symbol)
        p.line([(133, 337), (176, 365)], rgba(light, 170), 7)
        p.line([(122, 309), (157, 330)], rgba(accent, 170), 5)
    elif hero == "archer":
        p.arc((122, 104, 388, 410), 102, 258, EDGE, 25)
        p.arc((122, 104, 388, 410), 102, 258, rgba(accent), 14)
        p.line([(199, 126), (199, 390)], IVORY, 5)
        arrow(p, (139, 322), (349, 174), IVORY, 11, 28)
        p.arc((151, 129, 359, 385), 108, 250, rgba(light, 150), 3)
    else:
        p.line([(176, 385), (301, 154)], EDGE, 29)
        p.line([(176, 385), (301, 154)], rgba(dark), 18)
        p.line([(181, 372), (297, 159)], rgba(light, 180), 4)
        p.polygon([(319, 93), (354, 146), (329, 202), (280, 189), (272, 135)],
                  rgba(accent), EDGE, 7)
        p.polygon([(319, 106), (338, 147), (319, 180), (294, 169)], rgba(light, 215))
        p.polygon([(210, 144), (229, 191), (275, 205), (227, 220), (208, 270),
                   (194, 222), (148, 208), (193, 190)], IVORY, EDGE, 5)


def draw_vitality(symbol, hero, accent, light, dark):
    p = Pen(symbol)
    p.polygon([(256, 99), (366, 137), (352, 287), (314, 354), (256, 404),
               (198, 354), (160, 287), (146, 137)], rgba(dark, 235), EDGE, 9)
    p.polygon([(256, 114), (348, 147), (335, 278), (301, 338), (256, 378),
               (211, 338), (177, 278), (164, 147)], (22, 35, 52, 255), rgba(accent), 5)
    p.polygon(heart_points(256, 254, 7.5), rgba(accent), EDGE, 7)
    p.polygon(heart_points(242, 235, 4.5), rgba(light, 120))
    p.line([(202, 256), (235, 256), (250, 225), (270, 289), (287, 256), (316, 256)], IVORY, 8)


def draw_swiftness(symbol, hero, accent, light, dark):
    p = Pen(symbol)
    # Speed streaks and a broad boot silhouette remain legible at card size.
    for y, length in ((197, 92), (234, 126), (274, 82)):
        p.line([(102, y), (102 + length, y)], rgba(accent, 150), 8)
    p.polygon([(212, 125), (288, 125), (283, 262), (320, 302), (379, 325),
               (390, 367), (337, 389), (213, 378), (183, 344), (204, 280)],
              IVORY, EDGE, 9)
    p.polygon([(229, 145), (269, 145), (265, 272), (294, 318), (351, 339),
               (330, 355), (229, 346), (211, 328), (226, 275)], rgba(accent, 220))
    p.line([(210, 365), (337, 377), (384, 353)], rgba(light), 8)
    # Three wing feathers.
    for i in range(3):
        y = 160 + i * 42
        p.polygon([(205, y + 42), (117 - i * 5, y), (155, y + 54), (211, y + 68)],
                  rgba(light, 240 - i * 35), EDGE, 5)


def draw_haste(symbol, hero, accent, light, dark):
    p = Pen(symbol)
    p.arc((110, 108, 402, 400), 25, 205, rgba(accent), 17)
    p.arc((110, 108, 402, 400), 218, 350, rgba(light, 190), 9)
    p.polygon([(105, 148), (93, 219), (157, 189)], rgba(accent), EDGE, 5)
    p.polygon([(407, 350), (419, 281), (357, 309)], rgba(light), EDGE, 5)
    sword(symbol, accent, light, center=(256, 260), angle=-45, scale=0.72)
    p = Pen(symbol)
    p.line([(119, 330), (188, 374)], rgba(light, 160), 6)
    p.line([(328, 126), (385, 166)], rgba(accent, 180), 6)


def draw_rift_fury(symbol, hero, accent, light, dark):
    p = Pen(symbol)
    # Flame silhouette around a fractured rift crystal.
    p.polygon([(256, 79), (286, 144), (321, 111), (330, 177), (382, 161),
               (357, 227), (403, 252), (354, 281), (366, 349), (307, 330),
               (273, 411), (237, 347), (181, 382), (185, 312), (119, 296),
               (165, 248), (135, 195), (198, 190), (203, 123)],
              rgba(dark, 245), EDGE, 8)
    p.polygon([(256, 123), (321, 213), (300, 335), (256, 385), (207, 329),
               (190, 217)], rgba(accent), EDGE, 8)
    p.polygon([(256, 139), (290, 218), (274, 319), (256, 348)], rgba(light, 220))
    p.line([(252, 177), (274, 231), (244, 264), (271, 307), (251, 350)], IVORY, 8)
    for x, y in ((141, 146), (372, 126), (391, 362)):
        p.polygon([(x, y - 15), (x + 6, y - 5), (x + 17, y), (x + 6, y + 5),
                   (x, y + 16), (x - 6, y + 5), (x - 17, y), (x - 6, y - 5)], rgba(light, 200))


def draw_rift_alacrity(symbol, hero, accent, light, dark):
    p = Pen(symbol)
    p.ellipse((125, 122, 387, 384), (15, 27, 44, 255), EDGE, 14)
    p.ellipse((136, 133, 376, 373), (20, 36, 54, 255), rgba(accent), 9)
    p.arc((152, 149, 360, 357), 195, 355, rgba(light, 180), 5)
    for i in range(12):
        a = math.tau * i / 12 - math.pi / 2
        inner, outer = (91, 105) if i % 3 == 0 else (97, 105)
        p.line([(256 + math.cos(a) * inner, 253 + math.sin(a) * inner),
                (256 + math.cos(a) * outer, 253 + math.sin(a) * outer)], IVORY, 5 if i % 3 == 0 else 3)
    p.line([(256, 253), (256, 176)], IVORY, 12)
    p.line([(256, 253), (315, 284)], rgba(light), 12)
    p.ellipse((243, 240, 269, 266), rgba(accent), EDGE, 4)
    p.rectangle((219, 92, 293, 126), rgba(dark), EDGE, 6, 8)
    p.polygon([(278, 163), (221, 259), (258, 255), (230, 339), (307, 224),
               (267, 229)], rgba(accent, 225), EDGE, 5)


def draw_rift_siphon(symbol, hero, accent, light, dark):
    p = Pen(symbol)
    p.polygon(heart_points(293, 295, 6.2), rgba(accent), EDGE, 8)
    p.polygon(heart_points(279, 277, 3.6), rgba(light, 125))
    # Soul wisps visibly travel into the heart.
    for i, (sx, sy) in enumerate(((137, 151), (188, 117), (116, 236))):
        points = []
        for j in range(30):
            t = j / 29
            x = sx * (1 - t) + 264 * t + math.sin(t * math.pi) * (26 - i * 9)
            y = sy * (1 - t) + 254 * t - math.sin(t * math.pi) * 18
            points.append((x, y))
        p.line(points, rgba(light, 180 - i * 25), 8 - i)
        p.ellipse((sx - 20, sy - 20, sx + 20, sy + 20), rgba(accent), EDGE, 5)
        p.ellipse((sx - 7, sy - 9, sx + 5, sy + 3), (255, 255, 255, 190))
    p.polygon([(341, 143), (350, 168), (375, 177), (350, 186), (341, 211),
               (332, 186), (307, 177), (332, 168)], IVORY, EDGE, 4)


def draw_ability_mastery(symbol, hero, accent, light, dark):
    p = Pen(symbol)
    if hero == "warrior":
        p.arc((103, 107, 409, 397), 18, 153, rgba(accent), 18)
        p.arc((103, 107, 409, 397), 174, 321, rgba(light), 13)
        p.polygon([(394, 130), (416, 200), (349, 172)], rgba(accent), EDGE, 5)
        p.polygon([(119, 375), (95, 306), (163, 333)], rgba(light), EDGE, 5)
        sword(symbol, accent, light, center=(256, 258), angle=-45, scale=0.68)
    elif hero == "archer":
        for i, angle in enumerate((-56, -28, 0, 28, 56)):
            a = math.radians(angle)
            start = (150 + i * 7, 352 - abs(i - 2) * 9)
            end = (start[0] + math.cos(a) * 210, start[1] + math.sin(a) * 210)
            arrow(p, start, end, rgba(light if i == 2 else accent), 8 if i != 2 else 11, 21)
        p.arc((112, 132, 332, 402), 105, 248, IVORY, 10)
    else:
        p.ellipse((190, 188, 322, 320), rgba(accent), EDGE, 9)
        p.ellipse((215, 211, 287, 277), rgba(light, 230))
        p.ellipse((235, 224, 269, 256), (255, 255, 255, 230))
        for i in range(12):
            a = math.tau * i / 12
            r1, r2 = (78, 145) if i % 2 == 0 else (85, 119)
            p.line([(256 + math.cos(a) * r1, 254 + math.sin(a) * r1),
                    (256 + math.cos(a) * r2, 254 + math.sin(a) * r2)],
                   rgba(light if i % 2 == 0 else accent), 11 if i % 2 == 0 else 7)
        p.arc((136, 131, 376, 371), 12, 144, IVORY, 5)
        p.arc((136, 131, 376, 371), 192, 324, rgba(accent), 6)


def draw_class_special(symbol, hero, accent, light, dark):
    p = Pen(symbol)
    if hero == "warrior":
        p.arc((91, 127, 421, 409), 185, 344, rgba(accent), 24)
        p.arc((112, 149, 400, 389), 190, 337, rgba(light, 190), 5)
        p.polygon([(397, 153), (431, 223), (360, 206)], rgba(accent), EDGE, 6)
        sword(symbol, accent, light, center=(244, 242), angle=-78, scale=0.78)
    elif hero == "archer":
        for radius, color, width in ((125, dark, 20), (91, accent, 13), (54, light, 9)):
            p.ellipse((256 - radius, 254 - radius, 256 + radius, 254 + radius),
                      (0, 0, 0, 0), rgba(color), width)
        p.ellipse((239, 237, 273, 271), rgba(accent), EDGE, 4)
        arrow(p, (108, 353), (334, 172), IVORY, 13, 30)
        p.line([(115, 300), (176, 253)], rgba(accent, 160), 6)
        p.line([(135, 335), (193, 290)], rgba(light, 150), 5)
    else:
        p.ellipse((195, 193, 317, 315), (3, 7, 18, 255), EDGE, 8)
        p.polygon([(256, 178), (302, 254), (256, 330), (210, 254)], rgba(dark), rgba(accent), 7)
        for radius, start, end, color, width in ((155, 195, 511, accent, 14),
                                                 (123, 20, 292, light, 9),
                                                 (91, 150, 460, IVORY, 6)):
            p.arc((256 - radius, 254 - radius, 256 + radius, 254 + radius), start, end, rgba(color), width)
        for x, y in ((133, 136), (382, 169), (363, 377)):
            p.ellipse((x - 8, y - 8, x + 8, y + 8), rgba(light))


DRAWERS = {
    "power": draw_power,
    "vitality": draw_vitality,
    "swiftness": draw_swiftness,
    "haste": draw_haste,
    "rift_fury": draw_rift_fury,
    "rift_alacrity": draw_rift_alacrity,
    "rift_siphon": draw_rift_siphon,
    "ability_mastery": draw_ability_mastery,
    "class_special": draw_class_special,
}


def make_icon(upgrade: str, hero: str) -> Image.Image:
    accent, light, dark = PALETTES[hero]
    image = background(accent, light, dark)
    symbol = layer()
    DRAWERS[upgrade](symbol, hero, accent, light, dark)
    composite_with_shadow(image, symbol)
    # A restrained specular arc ties all emblems together.
    p = Pen(image)
    p.arc((57, 53, 455, 451), 215, 286, (255, 255, 255, 90), 3)
    return image.resize((SIZE, SIZE), Image.Resampling.LANCZOS)


def make_sheet(files: dict[tuple[str, str], Path]):
    thumb = 128
    cell_w, cell_h = 154, 174
    margin = 24
    sheet = Image.new("RGB", (margin * 2 + cell_w * len(UPGRADES), 70 + cell_h * len(CLASSES)), (13, 22, 37))
    draw = ImageDraw.Draw(sheet)
    font = ImageFont.load_default(size=15)
    small = ImageFont.load_default(size=12)
    for col, upgrade in enumerate(UPGRADES):
        x = margin + col * cell_w + cell_w // 2
        draw.text((x, 19), upgrade.replace("_", " ").upper(), fill=(202, 219, 231), font=small, anchor="mm")
    for row, hero in enumerate(CLASSES):
        y = 62 + row * cell_h
        accent = PALETTES[hero][0]
        draw.text((margin + 4, y + 7), hero.upper(), fill=accent, font=font)
        for col, upgrade in enumerate(UPGRADES):
            icon = Image.open(files[(upgrade, hero)]).convert("RGBA").resize((thumb, thumb), Image.Resampling.LANCZOS)
            x = margin + col * cell_w + (cell_w - thumb) // 2
            sheet.paste(icon, (x, y + 25), icon)
    sheet.save(SHEET, optimize=True)


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    SHEET.parent.mkdir(parents=True, exist_ok=True)
    files = {}
    for hero in CLASSES:
        for upgrade in UPGRADES:
            path = OUTPUT / f"{upgrade}_{hero}.png"
            make_icon(upgrade, hero).save(path, optimize=True)
            files[(upgrade, hero)] = path
            print(path.relative_to(ROOT))
    make_sheet(files)
    print(f"Generated {len(files)} icons and {SHEET.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
