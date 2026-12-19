"""Run with python3 QA/checkpoint_test.py /path/to/CubeRift.app/Contents/MacOS/CubeRift."""
import json
from pathlib import Path
import subprocess
import sys
import tempfile

player = Path(sys.argv[1]).resolve(strict=True)
root = Path(tempfile.mkdtemp(prefix="cuberift-qa-"))
print("QA logs:", root)
save = root / "run-save.json"


def play(name, steps, *flags):
    log = root / (name + ".log")
    subprocess.run([str(player), *flags, "-screen-fullscreen", "0", "-screen-width", "960",
                    "-screen-height", "540", "-logFile", str(log), "-qaOut", str(root),
                    "-qaSteps", "wait 1; " + steps + "; quit"], timeout=90, check=True,
                   stdout=subprocess.DEVNULL)
    text = log.read_text()
    assert "QA DONE" in text and "errors_logged=0" in text, log
    assert "QA ERROR" not in text and "Exception:" not in text, log
    return text


def draft(text):
    return next(line for line in text.splitlines() if line.startswith("UPGRADE DRAFT:"))


resume = "click @CONTINUE; wait 1.6; tel"
play("boss", "key Digit3; key Digit5; key Enter; wait 0.6; bossdamage 9999; wait 1.6; "
     + "key Digit1; wait 0.25; " * 4 + "tel", "-bossStart")
data = json.loads(save.read_text())
assert len(data["Upgrades"]) == 3 and len(data["ActiveRelics"]) == 1
assert data["PendingChoices"] == 0 and data["SecondaryVariant"] == 1
loaded = play("resume", resume)
assert "RUN RESUMED: stage=RiftOpen depth=1 class=Mage" in loaded
assert "relic_active=" + data["ActiveRelics"][0] in loaded
assert "BOSS REWARD:" not in loaded and "ROOM REWARD:" not in loaded
assert json.loads(save.read_text()) == data
play("portal", resume + "; riftenter; wait 1.4; tel")
room = json.loads(save.read_text())
assert room["Depth"] == 2 and room["RunSeed"] == data["RunSeed"]
before = play("clear", resume + "; riftclear; wait 1.5; tel")
after = play("upgrade", resume + "; key Digit1; wait 0.4; tel")
assert draft(before) == draft(after) and "ROUTE DRAFT:" in after
assert "MAP OPENED:" not in after
travel = play("map", resume + "; key M; wait 0.3; key Escape; wait 0.3; key M; wait 0.3; click 0.748 0.72; wait 0.4; tel")
assert "RUN RESUMED: stage=RouteChoice" in travel and travel.count("MAP OPENED: choose=True") == 2
assert travel.count("MAP CHOSEN:") == 1 and "SANCTUARY spent" in travel
selected = json.loads(save.read_text())
assert selected["CurrentMapNode"] == "r2_Recovery" and not selected["Sanctuary"]
assert selected["VisitedMapNodes"] == ["start", "r2_Recovery"]
end = play("exit", resume + "; key M; wait 0.3; key Digit2; key Escape; wait 0.3; "
           "riftenter; wait 1; playerdamage 9999; wait 0.8; tel")
assert "MAP OPENED: choose=False" in end and "MAP CHOSEN:" not in end
assert "ROUTE ENCOUNTER: route=Recovery enemies=1" in end
assert "ROOM ENTERED depth=3" in end and not save.exists()
assert (root / "meta-progression.json").exists()
print("Checkpoint regression passed")
