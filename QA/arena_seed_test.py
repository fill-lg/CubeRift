"""Reproduce the first three arenas of run 15122026. Pass a player executable."""
import re
from pathlib import Path
import subprocess
import sys
import tempfile

out = Path(tempfile.mkdtemp(prefix="cube-arenas-"))
print("Logs:", out, flush=True)
log = out / "player.log"
steps = "wait 1; key Enter; wait 0.4; tel; "
for depth in (1, 2):
    steps += (f"riftclear; waitlog REWARD: depth={depth} xp= 6; wait 0.15; "
              + "key Digit1; wait 0.10; " * 5 + "riftenter; wait 1.8; tel; ")
subprocess.run([sys.argv[1], "-screen-fullscreen", "0", "-screen-width", "960",
                "-screen-height", "540", "-runSeed", "15122026", "-qaOut", str(out),
                "-qaTrack", "RiftRun,Rubble_0,Column_0,CrossroadsCover_0,RingColumn_0",
                "-logFile", str(log), "-qaSteps", steps + "quit"],
               check=True, stdout=subprocess.DEVNULL, timeout=60)
text = log.read_text()
assert "QA DONE" in text and "errors_logged=0" in text
assert not any(x in text for x in ("QA ERROR", "QA TIMEOUT", "Exception:", "WARN waitlog timed out"))
telemetry = (out / "tel.log").read_text()
# Recorded on d46b9b4. Include downstream random draws after floor/column generation.
rooms = set(re.findall(
    r"room_seed=(\d+) arena=(\w+).*?batch_static=(\d+) batch_dynamic=(\d+)", telemetry))
assert rooms == {
    ("15234674", "RING_COURT", "606", "109"),
    ("15242593", "CROSSROADS", "560", "109"),
    ("15250512", "CITADEL", "600", "115"),
}, rooms
positions = set(re.findall(
    r"who=(Rubble_0|Column_0|CrossroadsCover_0|RingColumn_0) x=(-?[\d.]+) .*?z=(-?[\d.]+) .*?yaw=(\d+)",
    telemetry))
assert positions == {
    ("RingColumn_0", "-10.40", "-8.60", "0"),
    ("CrossroadsCover_0", "-6.00", "-4.40", "0"),
    ("Column_0", "-8.00", "-7.00", "0"),
    ("Rubble_0", "-6.75", "-10.50", "52"),
    ("Rubble_0", "0.78", "9.56", "0"),
    ("Rubble_0", "10.39", "-11.44", "138"),
}, positions
assert re.findall(r"ENEMY SPAWN: kind=(\w+)", text) == [
    "OrcGuard", "OrcGuard", "OrcGuard", "OrcBrute", "ShieldSupport", "Flanker", "DemonCaster"]
print("Seed 15122026 matched three arena layouts, renderer counts, props and enemy composition")
