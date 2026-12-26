"""Short, silent combat checks in temporary profiles. Usage: python3 QA/feedback_test.py <CubeRift executable>."""
from pathlib import Path
from collections import Counter
import json
import re
import subprocess
import sys
import tempfile

root = Path(tempfile.mkdtemp(prefix="rift-feedback-"))
print(root, flush=True)

def play(name, steps, *flags):
    out = root / name
    out.mkdir()
    log = out / 'player.log'
    config = dict(Version=1, Language="ru", FpsLimit=120, Fullscreen=False)
    (out / 'settings.json').write_text(json.dumps(config))
    subprocess.run([sys.argv[1], *flags, '-screen-fullscreen', '0', '-screen-width', '1280',
                    '-screen-height', '720', '-runSeed', '2357', '-qaOut', str(out),
                    '-logFile', str(log), '-qaTrack', 'Player,TargetCanvas,DimensionAudio,RiftWarden',
                    '-qaTel', '0.07', '-qaSteps', 'wait .9; ' + steps + '; tel; quit'],
                   timeout=65, stdout=subprocess.DEVNULL, check=True)
    s = log.read_text(encoding="utf-8")
    assert s.count("QA AUDIO listener_volume=0") == 2 and 'qa_isolated=1' in s, log
    assert 'errors_logged=0' in s and not any(k in s for k in (
        'Exception:', 'QA ERROR', 'QA TIMEOUT', 'WARN waitlog timed out')), log
    return s, (out/'tel.log').read_text(encoding="utf-8")

if '--elite' in sys.argv[2:]:
    # Cycle through the two guards after a shared Whirlwind hit.
    # Either one can win the initial lock as the camera settles.
    s, tel = play('elite',
        'key Enter; wait .25; riftelite Orc; wait .08; key Q; wait .23; hold W .56; '
        'wait .65; rclick .5 .5; wait .48; shot hit; key Q; wait .28; shot lock; wait .4')
    assert 'promoted=1 hp=160' in s and 'target=Orc crit=' in s, root
    cards = re.findall(r'target_hp=\d+/160 .*?target_visible=1 .*?compact=(\w+) crown_gap_px=([-.0-9]+)', tel)
    assert {mode for mode, _ in cards} == {'True', 'False'}, (cards, root)
    minimum = min(float(px) for _, px in cards)
    assert minimum >= 5, (minimum, root)
    print('Passed elite lock and on-hit bars, minimum clearance', minimum, 'px', root)
    sys.exit(0)

if '--ai' in sys.argv[2:]:
    s, tel = play('movement',
        'key Enter; down D; wait .46; up D; down A; wait .55; up A; wait .4; '
        'down D; key Space; wait .20; up D; wait 1.25; down D; key Space; wait .20; up D; wait 1.58; '
        'down A; key Space; wait .20; up A; wait 2.3', '-bossStart')
    # Follow the lane to the depth of the moving hero, then verify a
    # reversal evades it. Repeating a dash should change only the next
    # windup until the hero switches the direction of their dodge.
    first = s.split('VOLLEY fired=1')[1]
    assert 'PROJECTILE HIT: target=Player' not in first, root
    ray = re.search(r'origin=\(([-.0-9]+), [^,]+, ([-.0-9]+)\) heading=\(([-.0-9]+), [^,]+, ([-.0-9]+)\)', first)
    assert ray, root
    ox, oz, dx, dz = map(float, ray.groups())
    pos = re.findall(r'TEL t=([.0-9]+) who=Player x=([-.0-9]+).*? z=([-.0-9]+)', tel)
    path = [(float(x), float(z)) for t, x, z in pos if .2 < float(t) < 1.25]
    assert path and dz > .5, root
    x, z = min(path)
    assert ox + (z - oz) * dx / dz < x - .25, root
    times = re.findall(r'^BOSS ATTACK: phase=1 attack=AimedShot stage=telegraph duration=([0-9.]+)', s, re.M)
    assert times[:2] == ['0.75', '0.75'] and '0.91' in times, (times, root)
    assert '0.75' in times[times.index('0.91') + 1:], (times, root)
    print('Passed movement and timing', root)
    sys.exit(0)

s, tel = play('crowd',
    'key Enter; wait 1.53; rclick .5 .5; wait .52; shot group; wait 2.45; shot fade; '
    'wait .6; shot gone; key Q; wait .43; shot lock; key Escape; wait .2; shot pause; '
    'key DownArrow; key DownArrow; key Enter; wait .25; shot settings; audit hud 1280x720,1600x900; '
    'key Escape; wait .2; shot back; key Escape; wait .2')
assert s.count("0 problem(s), screen") >= 2, root
assert s.count('ABILITY HIT: class=Warrior') >= 2, root
assert 'TARGET LOCK:' in s and 'SettingsCard/Title' in s and 'state=Playing' in tel, root
assert any(.05 < float(a) < .96 for a in re.findall(r'target_visible=1 alpha=([0-9.]+) compact=True', tel)), root
# Both damaged targets, at the same time. Hidden displays at the title screen do not count.
pairs = Counter(re.findall(r"^TEL t=([\d.]+) who=TargetCanvas .*target_hp=60/100 .*target_visible=1 alpha=1.00 compact=True", tel, re.M))
assert pairs and max(pairs.values()) >= 2, root
assert re.search(r'target_hp=60/100 .*target_visible=0 alpha=0.00 compact=True', tel), root
assert 'target_visible=1 alpha=1.00 compact=False' in tel, root
assert 'AUDIO STATE: Playing' in s.split('AUDIO STATE: Paused')[-1] and 'AUDIO STATE: Paused' in s, root

s, tel = play('warden',
    'key Enter; key Q; wait .26; shot single; waitlog VOLLEY fired=1 2; bossdamage 230; '
    'waitlog attack=Fan stage=telegraph 3; wait .36; shot fan; wait .22; shot committed; '
    'waitlog VOLLEY fired=5 2; waitlog PROJECTILE HIT: target=Player 2; bossdamage 220; '
    'waitlog attack=Ring stage=telegraph 5; wait .58; shot ring; waitlog VOLLEY fired=16 2; '
    'waitlog attack=Fan stage=telegraph 5; wait .31; shot spread; waitlog VOLLEY fired=7 2', '-bossStart')
assert re.search(r'VOLLEY fired=5 damage=17.28 locked=True.*?PROJECTILE HIT: target=Player hp=81.12 damage=17.28', s, re.S), root
assert all(re.search(fr'^VOLLEY fired={n} .*locked=True', s, re.M) for n in (1, 5, 7, 16)), root
# Run straight at the sword boss during the windup. The rays overlap at point blank.
s, tel = play('close',
    'key Enter; key Q; waitlog VOLLEY fired=1 2; bossdamage 230; down W; '
    'waitlog VOLLEY fired=5 3; up W; wait .25; shot close', '-bossStart')
fan = s.split('VOLLEY fired=5 damage=17.28 locked=True')[-1]
assert fan != s and fan.count('PROJECTILE HIT: target=Player') == 1, root
assert 'hp=81.12 damage=17.28' in fan, root
print('Passed', root)
