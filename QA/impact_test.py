"""Run python3 QA/impact_test.py /path/to/player. Uses separate, muted test profiles."""
import json
from pathlib import Path
import re
import subprocess
import sys
import tempfile


def play(player, directory, seed, steps, locale, reduced=False):
    directory.mkdir()
    settings = dict(Version=1, Language=locale, ReducedFlashes=reduced, Fullscreen=False)
    (directory / "settings.json").write_text(json.dumps(settings))
    log = directory / "player.log"
    subprocess.run([str(player), "-bossStart", "-qaTrack", "DimensionAudio", "-screen-fullscreen", "0", "-screen-width", "1152",
                    "-screen-height", "648", "-runSeed", str(seed), "-logFile", str(log),
                    "-qaOut", str(directory), "-qaSteps", f"wait 1; {steps}; quit"],
                   stdout=subprocess.DEVNULL, check=True, timeout=70)
    text = log.read_text(encoding="utf-8")
    assert text.count("QA AUDIO listener_volume=0") == 2, log
    assert "QA DONE" in text and "errors_logged=0" in text, log
    assert not any(token in text for token in ("QA ERROR", "QA TIMEOUT", "Exception:")), log
    assert f"language={locale}" in text and f"reduced_flashes={int(reduced)}" in text, log
    return text


if __name__ == "__main__":
    player = Path(sys.argv[1]).resolve(strict=True)
    root = Path(tempfile.mkdtemp(prefix="cuberift-impacts-"))
    print("Logs and captures:", root, flush=True)

    # Real charge, whirlwind and basic attack. The seed fixes the second hit as critical.
    shield = play(player, root / "shield", 15122030,
                  "key Enter; wait 0.45; key Q; riftprobe bossShield; down W; wait 0.95; up W; "
                  "key E; wait 0.45; riftprobe numbers; shot shield; wait 0.35; "
                  "rclick 0.5 0.5; wait 0.4; riftprobe numbers; tel; shot mixed; wait 0.9; "
                  "riftprobe numbers; click 0.5 0.5; wait 0.36; riftprobe numbers; key Escape; "
                  "riftprobe numbers; wait 0.3; riftprobe status; key Escape; wait 0.4; riftprobe status", "ru")
    assert "accents=1 " in (root / "shield" / "tel.log").read_text()
    assert "crit=0 hp_lost=0 shield=40 remaining=620" in shield
    assert "crit=1 hp_lost=45 shield=15 remaining=575" in shield
    assert "crit=0 hp_lost=25 shield=0 remaining=550" in shield
    labels = re.findall(r"QA NUMBERS \[(.*?)\]", shield)
    assert labels == ["40, ЩИТ", "45, КРИТ  ЩИТ 15", "", "25", ""], labels
    assert re.findall(r"QA RIFT PROBE status scale=(\d+)", shield) == ["0", "1"]

    # A setup hit must not consume the hero's first critical roll or show a number.
    # Only the ten HP left on the target should be displayed after a 60 damage attack.
    finish = play(player, root / "finish", 15122065,
                  "key Enter; wait 0.45; key Q; bossdamage 610; riftprobe numbers; "
                  "down W; wait 0.95; up W; key E; wait 0.4; riftprobe numbers; shot finish", "en", True)
    assert finish.count("HERO IMPACT:") == 1
    assert "crit=1 hp_lost=10 shield=0 remaining=0" in finish
    assert re.findall(r"QA NUMBERS \[(.*?)\]", finish) == ["", "10, CRIT"]
    print("Passed shield, partial absorption, critical hit, pause, overkill and reduced flashes")
