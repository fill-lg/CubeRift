"""Run python3 QA/rooms_test.py /path/to/player. Uses an isolated profile."""
import argparse
import re
import subprocess
import tempfile
from pathlib import Path


def check(log, count=50):
    assert log.count("QA AUDIO listener_volume=0") == 2, "QA must remain muted"
    assert "QA DONE" in log and "errors_logged=0" in log
    assert not any(token in log for token in ("Exception:", "QA ERROR", "QA TIMEOUT", "WARN waitlog timed out"))
    rewards = re.findall(r"ROOM REWARD: depth=(\d+) ", log)
    assert list(map(int, rewards)) == list(range(1, count + 1)), rewards
    rooms = re.findall(r"ROOM ENTERED depth=(\d+).*?location=(\d+) room=(\d+)/(\d+) final=(\d)", log)
    assert len(rooms) == count, len(rooms)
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
    assert log.count("MAP CHOSEN:") == count - bosses
    assert len(re.findall(r"MAP CHOSEN: .*?map_current=boss ", log)) == bosses + int(index == length)
    print(f"Passed {count} transitions, {bosses} boss rewards, {location} locations")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("player")
    parser.add_argument("--series", type=int, default=1, choices=range(1, 11))
    parser.add_argument("--memory", action="store_true", help="Sample Unity objects every ten transitions")
    args = parser.parse_args()
    count = 50 * args.series
    out = Path(tempfile.mkdtemp(prefix="cuberift-rooms-"))
    print("Logs:", out, flush=True)
    steps = ["wait 1", "key Enter", "wait 0.4"]
    # Repeated input resolves multiple level-ups and the route or relic draft.
    for i in range(count):
        if args.memory and i % 10 == 0:
            steps.append("memory")
        # Wait for the scaled room-clear delay, even when a long frame stalls gameplay.
        steps += ["riftclear", f"waitlog REWARD: depth={i+1} xp= 6", "wait 0.06"] + ["down Digit1", "up Digit1"] * 7
        steps += ["wait 0.1", "riftenter", "wait 0.35", "tel"]
    if args.memory:
        steps.append("memory")
    script = out / "rooms.steps"
    script.write_text("\n".join(steps + ["quit"]))
    log = out / "player.log"
    subprocess.run([args.player, "-screen-fullscreen", "0", "-screen-width", "960",
                    "-screen-height", "540", "-runSeed", "15122026", "-qaTimeout", str(220 * args.series),
                    "-qaOut", str(out), "-logFile", str(log), "-qaStepsFile", str(script)],
                   check=True, timeout=220 * args.series + 40, stdout=subprocess.DEVNULL)
    text = log.read_text()
    check(text, count)
    if args.memory:
        samples = [line for line in text.splitlines() if line.startswith("QA MEMORY ")]
        assert len(samples) == count // 10 + 1, samples
        for i, sample in enumerate(samples):
            print(i * 10, sample)
        metrics = [dict((k, int(v)) for k, v in re.findall(r"(\w+)=(\d+)", row)) for row in samples]
        # Allow variation between arenas, while catching retention across room changes.
        for key in ("voxel_meshes", "combined", "nav"):
            limit = max(4, metrics[0][key] * 3)
            assert all(row[key] <= limit for row in metrics), (key, metrics)
        assert len({row["sources"] for row in metrics}) == 1, metrics
