"""Run python3 QA/forge_test.py /path/to/player. Only uses temporary profiles."""
import json, subprocess, sys, tempfile
from pathlib import Path
root = Path(tempfile.mkdtemp(prefix="rift-forge-"))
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
route='key Enter; wait 0.4; '+clear+('riftenter; wait 0.8; '+clear)*2
first=play('gate',route+'wait 0.3; shot forge; key G; wait 0.25; key G; tel')
assert first.count('TRADE forged')==1 and 'TRADE spent' in first,root
data=json.loads(save.read_text())
assert data["LastForgeDepth"]==3
again=play('again','click @CONTINUE; wait 1.6; key G; tel; shot cooled')
assert 'TRADE spent' in again and 'TRADE forged' not in again
saved=json.loads(save.read_text())
assert saved['Gold']==data['Gold'] and saved['Upgrades']==data['Upgrades']
print("Passed")
