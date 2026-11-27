from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parent
source = root / "compare-round3.png"
target = root / "compare-round3-preview.jpg"
with Image.open(source) as image:
    image.thumbnail((1800, 1800))
    image.convert("RGB").save(target, quality=86, optimize=True)
print(f"{target} {target.stat().st_size} bytes")
