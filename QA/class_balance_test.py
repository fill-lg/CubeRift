"""One silent Crossroads fight per class and risk setting. All profiles are temporary."""
import argparse
import csv
import json
from pathlib import Path
import re
import subprocess
import tempfile

SEED = 15122026
CLASSES = {"Warrior": (1, 120), "Archer": (2, 90), "Mage": (3, 85)}


def attacks(count, delay):
    return f"mdown; mup; wait {delay}; " * count


def rotation(hero):
    # Use the same input timings in both runs. Leave room for the previous
    # action to finish, including the hit-stop on the first bolt.
    start = "wait 0.23; key Q; "
    if hero == "Warrior":
        return (start + "down W; wait .38; up W; key E; wait .32; rclick .5 .5; wait .34; " +
                attacks(2, .34) + "down A; key Space; wait .12; up A; down W; wait .25; up W; " +
                attacks(12, .34))
    if hero == "Archer":
        return (start + "down A; key E; wait .80; up A; " + attacks(2, .36) +
                "rclick .5 .5; wait .42; down D; key Space; wait .22; " +
                attacks(2, .36) + "up D; " + attacks(12, .36))
    return (start + "down D; " + attacks(1, .77) +
            "up D; key E; wait .5; rclick .5 .5; wait .41; down S; key Space; wait .23; up S; " +
            attacks(9, .65))


def sequence(hero, risk, stationary=False, film=False):
    # Only skip the antechamber. All damage from room entry onward comes from real combat.
    slot, _ = CLASSES[hero]
    setup = (f"wait 1; key Digit{slot}; key Enter; wait 0.3; riftclear; "
             "waitlog REWARD: depth=1 xp= 6; wait 0.12; key Digit1; wait 0.2; key Digit1; wait 0.25; ")
    if risk:
        setup += "key X; wait 0.2; "
    setup += "fightwatch 30; riftenter; "
    if film:
        setup += f"film 8.3 30 {hero.lower()}; "
    finish = ("endfilm; " if film else "") + "tel; quit"
    if not stationary:
        return setup + rotation(hero) + finish
    # Optional stress case. Deliberately take the first attack without dodging.
    opening = "wait 0.2; key Q; waitlog ORC HIT: 6; wait 0.14; "
    skills, gap = {
        "Warrior": ("key E; wait 0.47; rclick 0.5 0.5; wait 0.56; ", 0.47),
        "Archer": ("rclick 0.5 0.5; wait 0.54; key E; wait 1.26; ", 0.49),
        "Mage": ("rclick 0.5 0.5; wait 0.54; key E; wait 0.46; ", 0.75)
    }[hero]
    return setup + opening + skills + f"click 0.5 0.5; wait {gap}; " * (7 if hero == "Mage" else 10) + finish


def encounter(player, base, hero, risk, stationary=False, film=False):
    out = base / (hero + ("-risk" if risk else "-normal"))
    out.mkdir()
    log = out / "player.log"
    (out / "settings.json").write_text(json.dumps(dict(Version=1, Language="ru", Fullscreen=False)))
    steps = sequence(hero, risk, stationary, film)
    (out / "input.steps").write_text(steps.replace("; ", "\n"))
    subprocess.run([str(player.resolve()), "-screen-fullscreen", "0", "-screen-width", "1280",
                    "-screen-height", "720", "-runSeed", str(SEED), "-logFile", str(log),
                    "-qaOut", str(out), "-qaSteps", steps], stdout=subprocess.DEVNULL,
                   check=True, timeout=90)
    return read_result(out, hero, risk, stationary)


def read_result(out, hero, risk, stationary=False):
    log = out / "player.log"
    text = log.read_text()
    assert "QA DONE" in text and "errors_logged=0" in text and text.count("QA AUDIO listener_volume=0") == 2, log
    assert not any(term in text for term in ("QA ERROR", "QA TIMEOUT", "Exception:", "WARN waitlog timed out", "Shader error")), log
    assert f"META PERKS APPLIED: class={hero} rank=2" in text, log
    assert f"UPGRADE APPLIED: class={hero} upgrade=ClassSpecial " in text, log
    assert ("INSTABILITY queued=True target=2" in text) == risk, log
    assert "ROOM ENTERED depth=2 dimension=OVERWORLD location=1 room=2/4 final=0 room_seed=15242593 arena=CROSSROADS enemies=2" in text, log
    assert re.findall(r"ENEMY SPAWN: kind=(\w+) name=\w+ elite=(\d) hp=(\d+)", text)[-2:] == [
        ("OrcGuard", "0", "112"), ("OrcBrute", "0", "157")], log
    combat = text.split("ROOM ENTERED depth=2", 1)[1]
    assert "QA-only accelerated" not in combat and "HERO IMPACT" in combat, log
    events = re.findall(r"FIGHT (\w+) real=([\d.]+) game=([\d.]+) hp=([\d.]+)", (out / "qa.log").read_text())
    assert len(events) >= 2 and events[0][0] == "start", (events, log)
    status, elapsed, sim, life = events[-1]
    start = float(events[0][3])
    assert combat.count(f"HERO ABILITY CAST: class={hero}") == 1, log
    assert combat.count(f"HERO SECONDARY CAST: class={hero}") == 1, log
    if not stationary:
        assert f"SECONDARY HIT: class={hero}" in combat, log
    if status == "clear":
        assert ("INSTABILITY cleared depth=2 reward=15 " in combat) == risk, log
    # Orc pathfinding can swap the first two contacts. Check both raw damage
    # possibilities and the fixed maximum for several overlapping swings.
    initial = start - float(events[1][3])
    overlap = len(events) > 2 and events[2][0] == "overlap"
    damage = start - float(events[2 if overlap else 1][3])
    scale = 1.25 if risk else 1
    assert start == CLASSES[hero][1] and 0 <= damage < start
    if events[1][0] == "hit":
        assert min(abs(initial - d * 1.025 * scale) for d in (21, 26)) < .01, events
    else:
        assert not stationary and status == "clear" and damage == 0, events
    if overlap:
        assert abs(damage - 26 * 1.025 * scale) < .01, events
    assert status == "clear" or (stationary and float(life) == 0), (events, log)
    summary = dict(hero=hero, risk=int(risk), result=status if status == "clear" else "defeat",
                   game_seconds=sim, start_hp=start, first_exchange=round(damage, 3),
                   hits=sum(e[0] == "hit" for e in events), overlaps=sum(e[0] == "overlap" for e in events),
                   crits=len(re.findall(r"HERO IMPACT: .*? crit=1 ", combat)), end_hp=float(life))
    print(summary, flush=True)
    return summary


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player", type=Path)
    parser.add_argument("--hero", choices=CLASSES)
    parser.add_argument("--stationary", action="store_true", help="Take the first melee blows and skip dodge")
    parser.add_argument("--film", action="store_true", help="Optional 30 fps PNG footage per fight")
    args = parser.parse_args()
    base = Path(tempfile.mkdtemp(prefix="rift-classes-"))
    print(base, flush=True)
    with (base / "comparison.csv").open("w", newline="") as stream:
        writer = None
        for hero in ([args.hero] if args.hero else CLASSES):
            for risk in (False, True):
                row = encounter(args.player, base, hero, risk, args.stationary, args.film)
                if writer is None:
                    writer = csv.DictWriter(stream, fieldnames=row)
                    writer.writeheader()
                writer.writerow(row)
                stream.flush()


if __name__ == "__main__":
    main()
