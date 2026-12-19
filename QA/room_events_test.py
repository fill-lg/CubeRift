"""Run one muted check: python3 QA/room_events_test.py /path/to/player trial|chief|colossus."""
import argparse
import json
from pathlib import Path
import subprocess
import tempfile


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player", type=Path)
    parser.add_argument("scenario", choices=["trial", "chief", "colossus"])
    args = parser.parse_args()
    player = args.player.resolve(strict=True)
    root = Path(tempfile.mkdtemp(prefix="rift-events-"))
    print(root, flush=True)
    save = root / 'run-save.json'
    (root/'settings.json').write_text(json.dumps(dict(Version=1, Language='ru', Fullscreen=False)))

    def play(name, steps):
        log = root / (name+'.log')
        subprocess.run([str(player), '-screen-fullscreen','0','-screen-width','1152','-screen-height','648',
                        '-runSeed','15122026','-qaOut',str(root),'-logFile',str(log),
                        '-qaSteps','wait 1; '+steps+'; quit'], stdout=subprocess.DEVNULL,timeout=70,check=True)
        s = log.read_text()
        assert s.count('QA AUDIO listener_volume=0') == 2 and 'QA DONE' in s and 'errors_logged=0' in s, log
        assert not any(x in s for x in ('Exception:', 'QA ERROR', 'QA TIMEOUT', 'WARN waitlog timed out')), log
        print(name, flush=True)
        return s

    def clear(room):
        return f'riftclear; waitlog REWARD: depth={room} xp= 6; wait 0.1; ' + 'key Digit1; wait 0.08; '*5

    if args.scenario == "trial":
        start = 'key Enter; wait 0.4; '+clear(1)+'riftenter; wait 0.6; '+clear(2)
        # Allow timeout once, retry, pause briefly, then cross the three runes with normal movement.
        path = ('down W; wait 0.47; down D; wait 0.88; up W; up D; wait 0.15; shot firstSide; '
                'down A; wait 1.21; up A; wait 0.35; shot unlock; tel')
        trial = play('trial',start+'key C; wait 10.1; shot expired; key C; wait 0.25; shot runes; '
                     'key Escape; wait 0.9; key Escape; wait 0.15; '+path)
        assert trial.count('TRIAL expired') == 1 and trial.count('TRIAL started') == 2
        assert trial.count('TRIAL rune=') == 3 and trial.count('TRIAL unlocked') == 1
        data = json.loads(save.read_text())
        assert data['LastTrialDepth'] == 2 and data['LastCacheDepth'] == 0
        resume = 'click @CONTINUE; wait 1.5; '
        walk = 'down W; wait 2.15; up W; wait 0.25; '
        cache = play('cache',resume+'key C; '+walk+'shot paid')
        assert cache.count('CACHE claimed') == 1 and 'TRIAL started' not in cache
        paid = json.loads(save.read_text())
        assert paid['Gold'] == data['Gold'] + 20 and paid['LastCacheDepth'] == 2
        camp = play('camp',resume+'key C; '+walk+'riftenter; wait 0.65; '+clear(3)+walk+
                    'shot camp; key H; wait 0.15; key J; key J; tel')
        assert 'CACHE claimed' not in camp and 'TRIAL started' not in camp
        assert camp.count('CAMP rested') == 1 and 'brew=True' in camp
        rest = json.loads(save.read_text())
        assert rest['LastCampDepth'] == 3 and rest['Potions'] == 1
        print('Passed rune trial, cache reload, repeat protection and camp')

    if args.scenario == "chief":
        route = ('key Enter; wait 0.4; riftclear; waitlog REWARD: depth=1 xp= 6; wait 0.12; '
                 'key Digit1; wait 0.25; key Digit2; wait 0.4; riftenter; waitlog CHIEFTAIN windup 5; ')
        attack = play('sidestep',route+'wait 0.21; shot windup; down D; wait 0.48; up D; '
                      'wait 0.75; shot wave; wait 0.8; tel')
        assert 'route=Elite' in attack and 'CHIEFTAIN wave contact=False' in attack
        # Continue restores the beginning of combat. Remove the leader mid-windup via QA.
        kill = play('cancel','click @CONTINUE; waitlog CHIEFTAIN windup 6; wait 0.25; riftclear; '
                    'waitlog REWARD: depth=2 xp= 6; wait 0.25; '+'key Digit1; wait 0.15; '*6+'shot cleared')
        assert kill.count('CHIEFTAIN defeated bounty=32')==1 and 'CHIEFTAIN wave contact' not in kill
        assert json.loads(save.read_text())['Gold']==80
        print('Passed elite sidestep, reload, cancellation and bounty')

    if args.scenario == "colossus":
        # Recreate a pre-boss checkpoint in a temporary QA profile, then select the dimension there.
        play('prepare','key Enter; wait 0.4; '+clear(1)+'riftenter; wait 0.6; '+clear(2)+
             'riftenter; wait 0.6; '+clear(3)+'tel')
        data = json.loads(save.read_text())
        assert data["RoomInLocation"] == 3 and data["NextNode"] == "boss"
        data["Dimension"] = "NETHER"
        save.write_text(json.dumps(data))
        boss = play('colossus','click @CONTINUE; wait 1.6; riftenter; waitlog COLOSSUS vents=1 5; '
                    'wait 0.35; shot target; down D; wait 0.58; up D; wait 0.7; shot eruption; '
                    'bossdamage 285; waitlog COLOSSUS vents=2 8; wait 0.3; shot pair; '
                    'wait 1.45; bossdamage 250; waitlog COLOSSUS vents=3 8; wait 0.24; shot triple; '
                    'bossdamage 9999; waitlog REWARD: depth=4 xp= 6; wait 0.15; '+
                    'key Digit1; wait 0.16; '*7+'riftenter; wait 0.9; tel')
        assert "BOSS SPAWN: name=InfernalColossus dimension=NETHER" in boss
        assert "COLOSSUS eruption avoided" in boss and "BOSS HIT: attack=Eruption" in boss
        assert boss.count("BOSS REWARD:")==1 and "ROOM ENTERED depth=5" in boss
        next_room=json.loads(save.read_text())
        assert next_room['Dimension']!='NETHER' and next_room['RoomInLocation']==1
        print('Passed all three phases, dodge, damage, death and portal')


if __name__ == "__main__":
    main()
