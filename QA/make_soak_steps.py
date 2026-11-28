from pathlib import Path

lines = ["wait 1", "key Enter", "wait 0.5"]
for location in range(1, 7):
    rooms = min(8, 3 + location)
    for room in range(1, rooms + 1):
        lines += ["wait 0.15", "tel", "riftclear"]
        if room == rooms and location == 1:
            lines += ["wait 2.1", "shot portal-fully-open", "tel"]
        else:
            lines += ["wait 0.95"]
        lines += ["tel", "riftenter", "wait 0.2"]
        if room == rooms:
            lines += [f"shot location-{location + 1}-start", "tel", "audit hud"]
lines += ["audit hud 1280x720,1600x900", "tel"]
Path(__file__).with_name("upgrade-soak.steps").write_text("\n".join(lines) + "\n", encoding="utf-8")
