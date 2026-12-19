"""Run python3 QA/slowdown_test.py /path/to/player."""
from pathlib import Path
import tempfile, subprocess, sys, re, json

root = Path(tempfile.mkdtemp(prefix='rift-slowdown-'))
print(root, flush=True)
def play(name, steps, *flags):
    out = root / (name if flags else 'save')
    out.mkdir(exist_ok=True)
    log = out / (name+'.log')
    subprocess.run([sys.argv[1], *flags, '-screen-fullscreen','0','-screen-width','1152','-screen-height','648','-runSeed','15122027' if flags else '15122026','-qaOut',str(out),'-logFile',str(log),'-qaSteps','wait 1; '+steps+'; quit'],stdout=subprocess.DEVNULL,check=True,timeout=60)
    s = log.read_text()
    assert s.count("QA AUDIO listener_volume=0")==2 and 'errors_logged=0' in s and 'Exception:' not in s and 'QA ERROR' not in s, log
    print(name,flush=True)
    return s

# Enemy damage inside the real dodge window triggers slow motion.
start='key Enter; wait 0.35; down Space; wait 0.04; riftprobe enemyHit; up Space; riftprobe status; '
def scales(log):
    assert log.count('PERFECT DODGE')==1
    return re.findall(r'QA RIFT PROBE status scale=([\d.]+)',log)

# A normal dodge prevents damage until after the slow timer. End protection only in QA.
death=play('death',start+'riftprobe endDodgeProtection; playerdamage 999; riftprobe status; wait 0.6; riftprobe status; shot lost','-bossStart')
assert 'hp=0 ' in death and scales(death)==['0.42','0','0'], scales(death)

route=play('route',start+'riftclear; wait 1.6; '+ 'key Digit1; wait 0.22; '*5+'riftprobe status; riftenter; wait 1; riftprobe status; tel')
assert scales(route)==['0.42','1','1'], scales(route)
print('Passed')
