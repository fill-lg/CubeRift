"""Package a local, ad-hoc CubeRift player. Does not use a Developer ID or notarize."""
import argparse
from pathlib import Path
import plistlib
import subprocess
import tempfile


def run(*args):
    subprocess.run(args, check=True)


def package(player, destination):
    player = player.resolve()
    destination = destination.absolute()
    with (player / "Contents/Info.plist").open("rb") as stream:
        info = plistlib.load(stream)
    if player.suffix != ".app" or info.get("CFBundleExecutable") != "CubeRift":
        raise ValueError("Expected a CubeRift macOS player")
    if destination.suffix != ".zip" or player in destination.resolve().parents:
        raise ValueError("Choose a ZIP path outside the player")
    signature = subprocess.run(["codesign", "-dv", player], capture_output=True, text=True, check=True)
    if "Signature=adhoc" not in signature.stderr:
        raise ValueError("This utility only handles a local ad-hoc build")
    with tempfile.TemporaryDirectory(dir=destination.parent) as tmp:
        root = Path(tmp)
        app = root / player.name
        archive = root / "player.zip"
        run("ditto", player, app)
        # A thin Unity player may retain invalid signatures on the engine
        # libraries. Re-sign the bundled copies inside-out, leaving Unity,
        # the original build and any other plugins alone.
        for lib in ("UnityPlayer", "libMonoPosixHelper", "libmono-native", "libmonobdwgc-2.0"):
            path = app / "Contents/Frameworks" / (lib + ".dylib")
            if not path.exists():
                continue
            if path.is_symlink() or app not in path.resolve().parents:
                raise ValueError(f"Unexpected library path {path}")
            if subprocess.run(["codesign", "--verify", "--strict", path], capture_output=True).returncode:
                run("codesign", "--force", "--sign", "-", "--timestamp=none", path)
        run("codesign", "--force", "--sign", "-", "--timestamp=none",
            "--preserve-metadata=identifier,entitlements", app)
        run("codesign", "--verify", "--strict", "--deep", app)
        run("ditto", "-c", "-k", "--keepParent", app, archive)
        run("unzip", "-tq", archive)
        run("ditto", "-x", "-k", archive, root / "verify")
        restored = root / "verify" / player.name
        run("codesign", "--verify", "--strict", "--deep", restored)
        archive.replace(destination)
        print(f"CubeRift {info['CFBundleShortVersionString']} {destination}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player", type=Path)
    parser.add_argument("destination", type=Path)
    args = parser.parse_args()
    package(args.player, args.destination)
