"""Run python3 QA/trade_test.py /path/to/player. Only uses temporary profiles."""
import json, subprocess, sys, tempfile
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
first=play('buy','key Enter; wait 0.4; '+clear+'shot shop; key V; key B; key F; wait 0.3; tel')
assert 'TRADE poor gold=16 potions=0' in first
assert 'TRADE bought gold=1 potions=1' in first
assert 'TRADE healthy gold=1 potions=1' in first
assert json.loads(save.read_text())['Potions']==1
second=play('load','click @CONTINUE; wait 1.5; playerdamage 45; wait 0.2; key F; key F; tel')
assert 'TRADE healed gold=1 potions=0' in second and 'TRADE empty' in second
data=json.loads(save.read_text())
assert data['Potions']==0 and data['Gold']==1
data.update(Gold=100,Potions=3)
save.write_text(json.dumps(data))
last=play('cap','click @CONTINUE; wait 1.5; key B; key V; tel')
assert 'TRADE full gold=100 potions=3' in last and 'TRADE vitality gold=45 potions=3' in last
assert json.loads(save.read_text())['PlayerMaxHP']==data['PlayerMaxHP']+15
print("Passed")
