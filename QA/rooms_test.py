"""Run python3 QA/rooms_test.py /path/to/player. Uses an isolated profile."""
import re
import subprocess
import sys
import tempfile
from pathlib import Path


def check(log):
    assert "QA DONE" in log and "errors_logged=0" in log
    assert not any(token in log for token in ("Exception:", "QA ERROR", "QA TIMEOUT"))
    rewards = re.findall(r"ROOM REWARD: depth=(\d+) ", log)
    assert list(map(int, rewards)) == list(range(1, 51)), rewards
    rooms = re.findall(r"ROOM ENTERED depth=(\d+).*?location=(\d+) room=(\d+)/(\d+) final=(\d)", log)
    assert len(rooms) == 50, len(rooms)
    location, index, length = 1, 1, 4
    bosses = 0
    for depth, actual in enumerate(rooms, 2):
        if index == length:
            bosses += 1
            index = 1
            location += 1
            length = min(8, length + 1)
        else:
            index += 1
        assert tuple(map(int, actual)) == (depth, location, index, length, int(index == length)), actual
    assert log.count("BOSS REWARD:") == bosses
    assert log.count("MAP CHOSEN:") == 50 - bosses
    assert len(re.findall(r"MAP CHOSEN: .*?map_current=boss ", log)) == bosses + int(index == length)
    print(f"Passed 50 transitions, {bosses} boss rewards, {location} locations")


if __name__ == "__main__":
    out = Path(tempfile.mkdtemp(prefix="cuberift-rooms-"))
    print("Logs:", out, flush=True)
    steps = ["wait 1", "key Enter", "wait 0.4"]
    # Repeated input resolves multiple level-ups and the route or relic draft.
    for _ in range(50):
        steps += ["riftclear", "wait 1.15"] + ["down Digit1", "up Digit1"] * 7
        steps += ["wait 0.1", "riftenter", "wait 0.35", "tel"]
    script = out / "rooms.steps"
    script.write_text("\n".join(steps + ["quit"]))
    log = out / "player.log"
    subprocess.run([sys.argv[1], "-screen-fullscreen", "0", "-screen-width", "960",
                    "-screen-height", "540", "-runSeed", "15122026", "-qaTimeout", "220",
                    "-qaOut", str(out), "-logFile", str(log), "-qaStepsFile", str(script)],
                   check=True, timeout=260, stdout=subprocess.DEVNULL)
    check(log.read_text())
