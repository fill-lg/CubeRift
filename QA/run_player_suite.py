"""Run every checked-in Player test against one binary; retain per-case logs and JSON."""
import argparse
from concurrent.futures import ThreadPoolExecutor
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import time

CASES = {"balance": [("routes",), ("risk",), ("results",)],
         "room_events": [("trial",), ("chief",), ("colossus",)],
         "feedback": [(), ("--ai",), ("--elite",)],
         "rooms": [("--memory",)]}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player", type=Path)
    parser.add_argument("--jobs", type=int, default=1, choices=(1, 2))
    parser.add_argument("--output", type=Path, help="new directory for logs")
    args = parser.parse_args()
    player = args.player.resolve(strict=True)
    if args.output:
        out = args.output.resolve()
        out.mkdir(parents=True, exist_ok=False)
    else:
        out = Path(tempfile.mkdtemp(prefix="cube-acceptance-"))
    tests = []
    for script in sorted(Path(__file__).resolve().parent.glob("*_test.py")):
        name = script.name.removesuffix("_test.py")
        for group in CASES.get(name, [()]):
            tests.append((script, group))
    if not tests:
        parser.error("No *_test.py scripts found")
    # Start with the regression that prompted this acceptance pass.
    tests.sort(key=lambda t: t[0].name != "motion_test.py")
    def check(test):
        script, group = test
        label = " ".join((script.stem, *group))
        started = time.monotonic()
        with (out / (label.replace(" ", "_")+".log")).open("w") as log:
            result = subprocess.run([sys.executable, str(script), str(player), *group],
                                    stdout=log, stderr=subprocess.STDOUT)
        elapsed = round(time.monotonic() - started, 1)
        print(f"{label}: exit={result.returncode} ({elapsed}s)", flush=True)
        return {"case": label, "exit": result.returncode, "seconds": elapsed}
    print(out, flush=True)
    with ThreadPoolExecutor(max_workers=args.jobs) as pool:
        results = list(pool.map(check, tests))
    (out / "results.json").write_text(json.dumps(results, indent=2)+"\n")
    return int(any(r["exit"] != 0 for r in results))


if __name__ == "__main__":
    sys.exit(main())
