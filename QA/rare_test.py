"""Run python3 QA/rare_test.py /path/to/player."""
from pathlib import Path
import tempfile, subprocess, sys, re, json

root = Path(tempfile.mkdtemp(prefix='rift-rare-'))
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

draft = play('draft','key Enter; wait 0.4; riftclear; wait 1.6; shot rare')
dodge = play('dodge','key Enter; wait 0.35; down Space; wait 0.04; riftprobe enemyHit; riftprobe enemyHit; up Space; riftprobe status; shot dodge; key Escape; riftprobe status; key Escape; wait 0.15; riftprobe status','-bossStart')
combo = play('combo','key Enter; wait 0.45; key Q; down W; wait 0.95; up W; key E; wait 0.8; '+ 'click 0.5 0.5; wait 0.6; '*3+'shot combo; tel','-bossStart')
options = re.search('options=(.*)',next(l for l in draft.splitlines() if 'UPGRADE DRAFT:' in l))[1].split('|')
slot = options.index('KEEN EYE')+1
pick = play('pick',f'click @CONTINUE; wait 1.6; key Digit{slot}; wait 0.45; tel')
resume = play('resume','click @CONTINUE; wait 1.6; tel')
assert 'crit_pct=17' in resume and 'upgrade=KeenEye' in pick
assert dodge.count('PERFECT DODGE')==1 and re.findall(r'QA RIFT PROBE status scale=([\d.]+)',dodge)==['0.42','0','1']
assert 'COMBO FINISHER' in combo
print('Passed')
