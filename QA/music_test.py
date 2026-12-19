"""Run python3 QA/music_test.py /path/to/player. Listener stays muted."""
import json, re, subprocess, sys, tempfile
from pathlib import Path
root = Path(tempfile.mkdtemp(prefix="rift-score-"))
print(root, flush=True)
for name in ['boss','quiet','arena']:
    out=root/name
    out.mkdir()
    flags=[] if name=='arena' else ['-bossStart']
    (out/'settings.json').write_text(json.dumps(dict(Version=1,Language='ru',MusicVolume=0 if name=='quiet' else .42,ReducedFlashes=name=='quiet',Fullscreen=False)))
    steps="wait 1; key Enter; record 1.8 24 intro; tel; "
    if flags:
        steps+="bossdamage 230; wait 1; tel; shot phase2; bossdamage 220; wait 1; tel; shot phase3; "
    steps+="key Escape; wait 0.8; tel; key Escape; wait 1.4; tel; quit"
    log=out/'player.log'
    subprocess.run([sys.argv[1],*flags,'-screen-fullscreen','0','-screen-width','1152','-screen-height','648','-qaTrack','DimensionAudio','-qaOut',str(out),'-logFile',str(log),'-qaSteps',steps],stdout=subprocess.DEVNULL,timeout=70,check=True)
    s=log.read_text()
    assert s.count('QA AUDIO listener_volume=0')==2 and 'errors_logged=0' in s and 'Exception:' not in s and 'QA ERROR' not in s,log
    tel=(out/'tel.log').read_text()
    rows=re.findall(r'state=(\w+).*?pulse=([\d.]+) tension=([\d.]+) tempo=(\d+)',tel)
    print(name,rows[-1:],flush=True)
    assert rows and any(a=='Paused' and float(b)==0 for a,b,c,d in rows)
    if name=='quiet':
        assert all(float(b)==0 for a,b,c,d in rows)
    else:
        assert float(rows[-1][1])>0 and rows[-1][-1]==('120' if flags else '100')
    if flags:
        assert all(any(float(c)==level for a,b,c,d in rows) for level in (.4,.7,1))
