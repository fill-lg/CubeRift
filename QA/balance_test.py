"""Run one targeted group: python3 QA/balance_test.py /path/to/player routes|risk|results."""
import argparse
import json
from pathlib import Path
import re
import subprocess
import tempfile

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player", type=Path)
    parser.add_argument("group", choices=["routes", "risk", "results"])
    args = parser.parse_args()
    base = Path(tempfile.mkdtemp(prefix="rift-balance-"))
    print(base, flush=True)

    def play(profile, name, steps, language='ru', seed=15122026, *flags):
        out = base / profile
        out.mkdir(exist_ok=True)
        log = out / (name+'.log')
        (out/'settings.json').write_text(json.dumps(dict(Version=1,Language=language,Fullscreen=False)))
        subprocess.run([str(args.player.resolve()),*flags,'-screen-fullscreen','0','-screen-width','1152',
                        '-screen-height','648','-runSeed',str(seed),'-logFile',str(log),'-qaOut',str(out),
                        '-qaSteps','wait 1; '+steps+'; quit'],stdout=subprocess.DEVNULL,timeout=60,check=True)
        text=log.read_text()
        assert 'QA DONE' in text and 'errors_logged=0' in text and text.count('QA AUDIO listener_volume=0')==2, log
        assert not any(t in text for t in ('QA ERROR','QA TIMEOUT','Exception:','WARN waitlog timed out')),log
        print(name,flush=True)
        return text

    def data(profile):
        return json.loads((base/profile/'run-save.json').read_text())

    first = 'key Enter; wait 0.3; riftclear; waitlog REWARD: depth=1 xp= 6; wait 0.12; key Digit1; wait 0.2; key Digit'
    enter = 'riftenter; wait 0.45; '
    resume = 'click @CONTINUE; wait 1.45; '
    def clear(depth):
        return f'riftclear; waitlog REWARD: depth={depth} xp= 6; wait 0.14; '+'down Digit1; up Digit1; '*7+'wait 0.24; '

    if args.group == "routes":
        for choice,route in enumerate(("Battle","Elite","Recovery"),1):
            log = play(route,route,first+str(choice)+'; wait 0.28; '+enter+clear(2)+enter+clear(3)+'tel', 'en')
            saved = data(route)
            print(route, saved["Gold"],saved["MetaXP"], flush=True)
            assert f'ROUTE SELECTED: route={route} ' in log
            assert saved["Depth"]==3 and saved["RoomInLocation"]==3 and saved['NextNode']=='boss'
            assert (saved['Gold'],saved['MetaXP']) == {"Battle":(56,320),"Elite":(104,628),"Recovery":(48,262)}[route]
            assert saved["ClearedRisks"]==0 and saved["RiskDepth"]==0
        return

    if args.group == "risk":
        play('risk','offer',first+'1; wait 0.3; shot offer; key X; wait 0.25; shot risk')
        assert data('risk')['RiskDepth']==2
        test=play('risk','rejoin',resume+'shot restored; key X; key X; '+enter+
                  'riftprobe status; riftprobe enemyHit; wait 0.15; riftprobe status; shot combat; '+clear(2)+'shot prize')
        assert 'INSTABILITY queued=False' in test
        assert test.count("INSTABILITY cleared depth=2 reward=15")==1
        hp = [float(h) for h in re.findall(r'QA RIFT PROBE status scale=[\d.]+ hp=([\d.]+)',test)]
        assert len(hp)==2 and hp[0]-hp[1]==12.5,hp
        saved = data('risk')
        assert saved['Gold']==47 and saved['ClearedRisks']==1 and saved['RiskDepth']==0
        after=play('risk','paid',resume+enter+clear(3)+'key G; wait 0.2; key V; wait 0.15; tel')
        assert 'INSTABILITY cleared' not in after and 'TRADE forged gold=16' in after and 'TRADE poor' in after
        return

    # A real critical through a partial shield, then an accelerated defeat of the boss.
    run = play('record','boss','key Enter; wait 0.45; key Q; riftprobe bossShield; down W; wait 0.95; up W; '
               'key E; wait 0.8; rclick 0.5 0.5; wait 0.95; click 0.5 0.5; wait 0.55; bossdamage 9999; '
               'waitlog REWARD: depth=1 xp= 6; wait 0.15; '+'key Digit1; wait 0.1; '*6+'tel','ru',15122030,'-bossStart')
    before=data('record')
    assert 'crit=1 hp_lost=45 shield=15' in run
    assert before['BestCritical']==45 and before['Bosses']==1 and len(before['FoundRelics'])==1 and before['Strikes']>=1
    end = play('record','summary',resume+enter+'playerdamage 9999; wait 0.5; shot results; tel')
    assert 'bosses=1 kills=1 crit=45 relics=1' in end and 'strikes='+str(before['Strikes']) in end
    en = play('new','restart','key Enter; wait 0.4; playerdamage 9999; wait 0.5; shot fresh; key Enter; wait 1.1; tel','en')
    assert 'bosses=0 kills=0 crit=0 relics=0' in en

if __name__ == '__main__':
    main()
