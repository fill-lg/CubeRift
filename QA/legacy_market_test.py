"""Run python3 QA/legacy_market_test.py /path/to/player. Only uses temporary profiles."""
import json, subprocess, sys, tempfile
from pathlib import Path
root = Path(tempfile.mkdtemp(prefix="rift-legacy-"))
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
# Recreate the previous v2 schema by dropping only the new economy fields.
route='key Enter; wait 0.4; '+clear+('riftenter; wait 0.8; '+clear)*2
play('prepare',route+'tel')
data=json.loads(save.read_text())
assert data["RoomInLocation"]==3
fields=['HasRecord','IncompleteHistory','Bosses','Kills','Strikes','RiskDepth','BestCritical','FoundRelics','ClearedRisks','LastAltarDepth','LastForgeDepth','LastChestDepth','Gold','Potions']
for field in fields:
    data.pop(field)
save.write_text(json.dumps(data))
attempt=play('legacy','click @CONTINUE; wait 1.6; key F; key B; key G; tel')
assert 'RUN RESUMED:' in attempt and 'TRADE empty gold=0 potions=0' in attempt
assert attempt.count('TRADE poor gold=0 potions=0')==2
assert 'TRADE forged' not in attempt
data['Gold']=55
save.write_text(json.dumps(data))
exact=play('exact','click @CONTINUE; wait 1.6; key G; tel')
assert 'TRADE forged gold=0 potions=0' in exact
saved=json.loads(save.read_text())
assert saved['IncompleteHistory'] and saved['LastForgeDepth']==3 and saved['LastChestDepth']==0
assert saved['Upgrades'][:-1]==data['Upgrades']
print('Legacy v2 and exact forge price passed')
