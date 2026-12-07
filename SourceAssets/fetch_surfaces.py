#!/usr/bin/env python3
"""Download selected CC0 ambientCG PBR maps, one archive at a time."""
from pathlib import Path
from urllib.request import Request, urlopen
from zipfile import ZipFile
import shutil

ROOT = Path(__file__).resolve().parents[1]
DOWNLOADS = ROOT / "SourceAssets" / "Packages"
IDS = ("Rock064", "Ground111")
KEEP = ("_Color.jpg", "_NormalGL.jpg", "_Roughness.jpg", "_AmbientOcclusion.jpg")
for asset_id in IDS:
    staging = DOWNLOADS / asset_id
    staging.mkdir(parents=True, exist_ok=True)
    archive = DOWNLOADS / f"{asset_id}_1K-JPG.zip"
    if not archive.exists():
        url = f"https://ambientcg.com/get?file={asset_id}_1K-JPG.zip"
        partial = archive.with_suffix(".part")
        with urlopen(Request(url, headers={"User-Agent": "CubeRift-content-sourcing"}), timeout=90) as response:
            with partial.open("wb") as output:
                shutil.copyfileobj(response, output)
        partial.replace(archive)
    with ZipFile(archive) as zipped:
        members = [name for name in zipped.namelist() if name.lower().endswith(".jpg") and name.endswith(KEEP)]
        if not members:
            raise RuntimeError(f"No selected PBR maps in {archive}")
        for name in members:
            target = staging / Path(name).name
            with zipped.open(name) as source, target.open("wb") as output:
                shutil.copyfileobj(source, output)
            print(f"MAP {asset_id} {target.name} {target.stat().st_size}")
    destination = ROOT / "Assets" / "ThirdParty" / "ambientCG" / asset_id
    destination.mkdir(parents=True, exist_ok=True)
    for source in staging.glob("*.jpg"):
        shutil.copy2(source, destination / source.name)
    print(f"IMPORTED {asset_id} -> {destination}")
