"""Run python3 QA/altar_test.py /path/to/player. Only uses temporary profiles."""
import json, subprocess, sys, tempfile
from pathlib import Path
root = Path(tempfile.mkdtemp(prefix="rift-altar-"))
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
(root/'settings.json').write_text(json.dumps(dict(Version=1,Language='ru',Fullscreen=False)))
first=play('decline','key Enter; wait 0.4; '+clear+'shot gate; key T; wait 0.3; shot offer; key N; key Y; tel')
assert 'TRADE declined gold=16' in first and 'TRADE offered' not in first
data=json.loads(save.read_text())
assert data['LastAltarDepth']==0 and data['Gold']==16
resume='click @CONTINUE; wait 1.6; '
low=dict(data,PlayerHP=35)
save.write_text(json.dumps(low))
weak=play('weak',resume+'key T; key Y; tel')
assert 'TRADE weak gold=16 potions=0 hp=35' in weak
save.write_text(json.dumps(data))
yes=play('yes',resume+'key T; key Y; wait 0.3; shot accepted; key T; key Y; tel')
assert yes.count('TRADE offered')==1
paid=json.loads(save.read_text())
assert paid['Gold']==31 and paid['LastAltarDepth']==1 and paid['PlayerHP']==data['PlayerHP']-35
again=play('again',resume+'key T; key Y; tel')
assert 'TRADE offered' not in again and json.loads(save.read_text())['Gold']==31
print('Altar passed')
