#!/usr/bin/env python3
"""Create neutral, tint-friendly colour maps while retaining the sourced surface detail."""
from pathlib import Path
from PIL import Image, ImageDraw
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
sheet = Image.new("RGB", (1024, 542), "#151a24")
draw = ImageDraw.Draw(sheet)
for index, asset_id in enumerate(("Rock064", "Ground111")):
    folder = ROOT / "Assets" / "ThirdParty" / "ambientCG" / asset_id
    source = folder / f"{asset_id}_1K-JPG_Color.jpg"
    target = folder / f"{asset_id}_StylizedColor.jpg"
    pixels = np.asarray(Image.open(source).convert("RGB"), dtype=np.float32) / 255.0
    luminance = pixels[..., 0] * 0.2126 + pixels[..., 1] * 0.7152 + pixels[..., 2] * 0.0722
    normalized = np.clip(0.82 + (luminance - float(luminance.mean())) * 0.55, 0.52, 1.0)
    neutral = np.repeat(normalized[..., None], 3, axis=2)
    result = np.clip(neutral * 0.94 + pixels * 0.06, 0.0, 1.0)
    image = Image.fromarray(np.uint8(result * 255.0), "RGB")
    image.save(target, quality=94, subsampling=0)
    image.thumbnail((502, 502), Image.Resampling.LANCZOS)
    sheet.paste(image, (index * 512 + 5, 35))
    draw.text((index * 512 + 12, 12), f"{asset_id} neutral tint map", fill="#f3f0df")
    print(f"STYLIZED {target}")
sheet_path = ROOT / "Reference" / "Surfaces" / "stylized-sheet.jpg"
sheet.save(sheet_path, quality=92)
print(f"SHEET {sheet_path}")
