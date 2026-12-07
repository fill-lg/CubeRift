from pathlib import Path
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent
FONT = ImageFont.load_default(size=16)


def make_sheet(folder: Path) -> None:
    shots = sorted(folder.glob("shot_*.png"))
    if not shots:
        raise RuntimeError(f"No screenshots in {folder}")
    columns = 3
    thumb_w, thumb_h, caption_h = 480, 270, 28
    rows = (len(shots) + columns - 1) // columns
    sheet = Image.new("RGB", (columns * thumb_w, rows * (thumb_h + caption_h)), "#11151b")
    draw = ImageDraw.Draw(sheet)
    for index, shot in enumerate(shots):
        with Image.open(shot) as source:
            image = source.convert("RGB")
            pixels = np.asarray(image)[::4, ::4]
            magenta = (pixels[:, :, 0] > 180) & (pixels[:, :, 2] > 180) & (pixels[:, :, 1] < 80)
            ratio = float(magenta.mean()) * 100.0
            print(f"IMAGE {folder.name}/{shot.name} magenta_like={ratio:.4f}%")
            image.thumbnail((thumb_w, thumb_h), Image.Resampling.LANCZOS)
            x = (index % columns) * thumb_w
            y = (index // columns) * (thumb_h + caption_h)
            sheet.paste(image, (x + (thumb_w - image.width) // 2, y))
            draw.text((x + 8, y + thumb_h + 5), shot.name, fill="white", font=FONT)
    output = folder / "sheet.png"
    sheet.save(output)
    print(f"SHEET {output}")


def make_comparison(project: Path) -> None:
    pairs = [
        (project / "Reference/Target/hades-01.jpg", project / "QA/squad-final/shot_07_shield_granted.png"),
        (project / "Reference/Target/minecraft-dungeons-02.jpg", project / "QA/squad-final/shot_01_squad_start.png"),
        (project / "Reference/Target/death-s-door-01.jpg", project / "QA/squad-final/shot_09_flanker_recover.png"),
    ]
    width, height, caption_h = 640, 360, 28
    sheet = Image.new("RGB", (width * 2, (height + caption_h) * len(pairs)), "#11151b")
    draw = ImageDraw.Draw(sheet)
    for row, pair in enumerate(pairs):
        for column, path in enumerate(pair):
            if not path.exists():
                print(f"COMPARE MISSING {path}")
                continue
            with Image.open(path) as source:
                image = source.convert("RGB")
                image.thumbnail((width, height), Image.Resampling.LANCZOS)
                x = column * width + (width - image.width) // 2
                y = row * (height + caption_h) + (height - image.height) // 2
                sheet.paste(image, (x, y))
            label = ("REFERENCE " if column == 0 else "CUBERIFT ") + path.name
            draw.text((column * width + 8, row * (height + caption_h) + height + 5), label, fill="white", font=FONT)
    output = project / "QA/squad-final/reference-comparison.jpg"
    sheet.save(output, quality=90)
    print(f"COMPARISON {output}")


if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1] == "--compare":
        make_comparison(ROOT)
    else:
        for name in sys.argv[1:]:
            make_sheet(ROOT / name)
