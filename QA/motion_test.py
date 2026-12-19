"""Run python3 QA/motion_test.py /path/to/player. Keeps PNG sequences for visual review."""
import json
from pathlib import Path
import re
import subprocess
import sys
import tempfile


CASES = {
    "w": ("Warrior", "en", "key Enter; wait 0.6; shot idle; key Q; down W; "
          "record 1.15 24 run; up W; rclick 0.5 0.5; record 0.75 24 whirl; "
          "click 0.5 0.5; record 0.65 24 sword; down D; down Space; "
          "record 0.6 24 dodge; up Space; up D"),
    "a": ("Archer", "ru", "key Digit2; key Enter; wait 0.6; key Q; wait 0.35; "
          "shot idle; click 0.5 0.5; record 0.7 24 arrow; rclick 0.5 0.5; "
          "record 0.9 24 fan; key E; record 1 24 rain"),
    "m": ("Mage", "ru", "key Digit3; key Enter; wait 0.6; key Q; wait 0.35; "
          "shot idle; click 0.5 0.5; record 1 24 magic; rclick 0.5 0.5; "
          "record 0.9 24 nova; key E; record 1 24 chain"),
    "boss": ("Warrior", "en", "key Enter; wait 0.45; key Q; down W; record 0.95 24 run; "
             "up W; key E; record 1 24 charge; rclick 0.5 0.5; record 2.8 24 duel"),
}


def check(folder):
    hero, language, steps = CASES[folder.name]
    log = (folder / "player.log").read_text(encoding="utf-8")
    assert log.count("QA AUDIO listener_volume=0") == 2, folder
    assert re.search(r"QA DONE .*errors_logged=0\b", log), folder
    assert not any(token in log for token in ("Exception:", "QA ERROR", "QA TIMEOUT")), folder
    assert f"language={language}" in log and "qa_isolated=1" in log, folder
    for size in ("1152x648", "1280x720", "1600x900"):
        assert f"visible texts, 0 problem(s), screen {size}" in log, folder
    last = (folder / "tel.log").read_text(encoding="utf-8").splitlines()[-1].split()
    assert f"class={hero}" in last and "ability_uses=1" in last, last
    if folder.name != "w":
        assert "secondary_uses=1" in last, last
    if folder.name == "boss":
        assert 'TEXT "RIFT WARDEN"' in log, folder
    else:
        assert "attacks=1" in last, last
    for clip in re.findall(r"record [\d.]+ 24 (\w+)", steps):
        frames = list(folder.glob(f"rec_*_{clip}_*.png"))
        assert len(frames) >= 2 and all(path.stat().st_size for path in frames), clip
    print("Passed", folder.name, flush=True)


def check_bursts(player, out):
    out.mkdir()
    log = out / "player.log"
    # Two consecutive bursts exceed the six cached rings. Both must display all eight.
    steps = "wait 1; key Enter; wait 0.3; riftprobe burst; riftprobe burst; memory; quit"
    subprocess.run([str(player), "-runSeed", "15122026", "-screen-fullscreen", "0",
                    "-screen-width", "960", "-screen-height", "540", "-qaOut", str(out),
                    "-logFile", str(log), "-qaSteps", steps],
                   stdout=subprocess.DEVNULL, check=True, timeout=90)
    text = log.read_text(encoding="utf-8")
    assert text.count("QA AUDIO listener_volume=0") == 2, log
    assert re.search(r"QA DONE .*errors_logged=0\b", text) and "QA ERROR" not in text, log
    bursts = re.findall(r"QA BURST live=(\d+).*?combat_sfx=(\d+).*?merged_sfx=(\d+)", text)
    assert bursts == [("8", "1", "7"), ("8", "2", "14")], bursts
    assert text.count("QA BURST idle=6 retained=6") == 2, log
    print("Passed effect and impact bursts", flush=True)


if __name__ == "__main__":
    player = Path(sys.argv[1]).resolve(strict=True)
    root = Path(tempfile.mkdtemp(prefix="cuberift-motion-"))
    print("Logs and captures:", root, flush=True)
    check_bursts(player, root / "bursts")
    for name, (_, locale, actions) in CASES.items():
        out = root / name
        out.mkdir()
        if locale == "ru":
            # Use the player's own default settings with just the language changed.
            settings = json.loads((root / "w" / "settings.json").read_text())
            settings["Language"] = locale
            (out / "settings.json").write_text(json.dumps(settings))
        flags = ["-bossStart"] if name == "boss" else []
        script = f"wait 1; {actions}; tel; audit hud 1280x720,1600x900; quit"
        subprocess.run([str(player), *flags, "-runSeed", "15122026", "-screen-fullscreen", "0",
                        "-screen-width", "1152", "-screen-height", "648", "-qaOut", str(out),
                        "-logFile", str(out / "player.log"), "-qaSteps", script],
                       stdout=subprocess.DEVNULL, check=True, timeout=90)
        check(out)
