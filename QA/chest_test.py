"""Run python3 QA/chest_test.py /path/to/player. Only uses temporary profiles."""
import json, re, subprocess, sys, tempfile
from pathlib import Path
root = Path(tempfile.mkdtemp(prefix="rift-trade-"))
print(root,flush=True)
save = root / 'run-save.json'
def play(name,steps):
    log=root/(name+'.log')
    subprocess.run([sys.argv[1],'-screen-fullscreen','0','-screen-width','1152','-screen-height','648','-runSeed','15122026','-qaOut',str(root),'-logFile',str(log),'-qaSteps','wait 1; '+steps+'; quit'],stdout=subprocess.DEVNULL,timeout=70,check=True)
    s=log.read_text()
    assert s.count('QA AUDIO listener_volume=0')==2 and 'errors_logged=0' in s and 'Exception:' not in s and 'QA ERROR' not in s,log
    print(name,flush=True)
    return s
clear='riftclear; wait 1.6; '+ 'key Digit1; wait 0.22; '*5
walk = 'down W; wait 1.65; down D; wait 0.88; up D; wait 0.45; up W; wait 0.4; tel; shot chest; audit hud'
start=play('treasury','key Enter; wait 0.35; '+clear+'riftenter; wait 0.55; '+clear+'shot gate; '+walk)
assert start.count("TREASURE claimed depth=2")==1
data=json.loads(save.read_text())
assert data["LastChestDepth"]==2
assert f'TREASURE claimed depth=2 gold={data["Gold"]} award=25' in start
assert re.search(r'QA HUD .*?"\+25 GOLD".*?ChestReward/Award', start), root
assert re.search(fr'QA HUD .*?"TOTAL +{data["Gold"]}".*?ChestReward/Balance', start), root
# The default menu action must resume when a checkpoint exists, not erase it.
again=play('taken','key Enter; wait 1.6; '+walk)
assert 'RUN RESUMED: stage=RiftOpen depth=2' in again and 'LEVEL START:' not in again, root
assert 'TREASURE claimed' not in again and 'ChestReward/Award' not in again, root
assert json.loads(save.read_text())["Gold"]==data["Gold"]
print("Passed")
