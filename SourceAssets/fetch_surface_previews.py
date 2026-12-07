#!/usr/bin/env python3
"""Fetch ambientCG surface candidates for visual comparison; no game assets are imported."""
from pathlib import Path
from urllib.request import Request, urlopen
from PIL import Image, ImageDraw, ImageOps
import io
import time

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Reference" / "Surfaces"
IDS = ("Rock064", "Rock063", "Rock058", "Ground111", "Ground110", "Ground109")
OUT.mkdir(parents=True, exist_ok=True)
images = []
for asset_id in IDS:
    url = f"https://acg-media.struffelproductions.com/file/ambientCG-Web/media/thumbnail/512-PNG/{asset_id}.png"
    target = OUT / f"{asset_id}.png"
    if not target.exists():
        with urlopen(Request(url, headers={"User-Agent": "CubeRift-content-sourcing"}), timeout=45) as response:
            target.write_bytes(response.read())
        time.sleep(0.4)
    image = Image.open(target).convert("RGB")
    images.append((asset_id, image))
    print(f"PREVIEW {asset_id} {image.width}x{image.height} {target}")

sheet = Image.new("RGB", (3 * 360, 2 * 390), "#151a24")
draw = ImageDraw.Draw(sheet)
for index, (asset_id, image) in enumerate(images):
    x = (index % 3) * 360
    y = (index // 3) * 390
    tile = ImageOps.fit(image, (344, 344), method=Image.Resampling.LANCZOS)
    sheet.paste(tile, (x + 8, y + 34))
    draw.text((x + 12, y + 10), asset_id, fill="#f3f0df")
sheet_path = OUT / "_sheet.jpg"
sheet.save(sheet_path, quality=92)
print(f"SHEET {sheet_path}")
