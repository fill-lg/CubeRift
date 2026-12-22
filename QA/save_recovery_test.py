"""Run python3 QA/save_recovery_test.py /path/to/player. Uses only disposable saves."""
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

PLAYER = Path(sys.argv.pop(1)).resolve(strict=True)
ROOT = Path(tempfile.mkdtemp(prefix="cube-save-"))
SEED = 15122026
EARN = "key Enter; wait 0.4; riftclear; waitlog REWARD: depth=1 xp= 6; wait 0.25"
RESUME = "key Enter; waitlog RUN RESUMED: 6; wait 0.25"


class SaveRecovery(unittest.TestCase):
    def setUp(self):
        self.out = ROOT / self._testMethodName
        self.out.mkdir()
        self.meta = self.out / "meta-progression.json"
        self.run = self.out / "run-save.json"

    def play(self, name, steps="tel", *, blocked_replace=False):
        log = self.out / (name + ".log")
        subprocess.run([str(PLAYER), "-screen-fullscreen", "0", "-screen-width", "960",
                        "-screen-height", "540", "-runSeed", str(SEED), "-qaOut", str(self.out),
                        "-logFile", str(log), "-qaSteps", f"wait 1; {steps}; tel; quit"],
                       stdout=subprocess.DEVNULL, timeout=60, check=True)
        text = log.read_text()
        self.assertIn("QA DONE", text, log)
        failures = text.count("RUN SAVE ERROR:")
        self.assertEqual(failures > 0, blocked_replace, log)
        self.assertIn(f"errors_logged={failures} ", text, log)
        self.assertEqual(text.count("QA AUDIO listener_volume=0"), 2, log)
        self.assertNotRegex(text, "QA ERROR|Exception:|QA TIMEOUT|WARN waitlog timed out", log)
        return text

    def test_failed_replace_keeps_checkpoint(self):
        self.play("first", EARN)
        previous = self.run.read_bytes()
        # A directory cannot be the destination of File.Replace's backup.
        blocker = self.out / "run-save.json.bak"
        blocker.mkdir()
        text = self.play("blocked", RESUME + "; key Digit1; wait 0.3", blocked_replace=True)
        self.assertIn("ROUTE DRAFT:", text)
        self.assertEqual(self.run.read_bytes(), previous)
        self.assertFalse(list(self.out.glob("*.tmp")))
        blocker.rmdir()
        resumed = self.play("retry", RESUME)
        self.assertIn("RUN RESUMED: stage=Upgrade depth=1", resumed)
        self.assertNotIn("ROOM REWARD:", resumed)

    def test_incomplete_profile(self):
        partial = '{"Version":1,"Warrior":{"Rank":2}}'
        self.meta.write_text(partial)
        self.play("missing-classes")
        self.assertEqual((self.out / "meta-progression.json.corrupt").read_text(), partial)

    def test_older_versions_are_preserved(self):
        for path in (self.meta, self.run):
            path.write_text('{"Version":0}')
        self.play("older", EARN)
        for path in (self.meta, self.run):
            self.assertEqual(path.read_text(), '{"Version":0}')
            self.assertFalse(list(self.out.glob(path.name + ".corrupt*")))

    def test_incompatible_versions_are_preserved(self):
        self.meta.write_text('{"Version":99}')
        self.run.write_text('{"Version":99}')
        self.play("newer", EARN)
        for path in (self.meta, self.run):
            self.assertEqual(path.read_text(), '{"Version":99}')
            self.assertFalse(list(self.out.glob(path.name + ".corrupt*")))

    def test_failed_quarantine_blocks_later_writes(self):
        for path in (self.meta, self.run):
            path.write_text("{truncated")
            (self.out / (path.name + ".corrupt")).mkdir()
        self.play("blocked", EARN)
        for path in (self.meta, self.run):
            self.assertEqual(path.read_text(), "{truncated")

    def test_io_error_is_not_corruption(self):
        self.meta.mkdir()
        text = self.play("io", "riftmetagrant 40")
        self.assertIn("META SAVE READ ONLY", text)
        self.assertNotIn("CORRUPT", text)
        self.assertTrue(self.meta.is_dir())

    def test_corrupt_without_backup(self):
        self.meta.write_text("{not-json")
        self.run.write_text("[]")
        self.play("bad")
        self.assertEqual(json.loads(self.meta.read_text())["Warrior"]["Rank"], 1)
        self.assertFalse(self.run.exists())
        self.assertEqual((self.out / "meta-progression.json.corrupt").read_text(), "{not-json")
        self.assertEqual((self.out / "run-save.json.corrupt").read_text(), "[]")

    def test_previous_checkpoint_after_corruption(self):
        self.play("first", EARN)
        previous = json.loads(self.run.read_text())
        self.play("choose", RESUME + "; key Digit1; wait 0.3")
        backup = self.out / "run-save.json.bak"
        self.assertEqual(json.loads(backup.read_text()), previous)
        self.assertNotEqual(json.loads(self.run.read_text()), previous)
        meta = self.meta.read_bytes()
        self.run.write_text("{broken")
        text = self.play("recover", RESUME)
        self.assertIn("RUN RESUMED: stage=Upgrade depth=1", text)
        self.assertNotIn("ROOM REWARD:", text)
        self.assertNotIn("META XP:", text)
        self.assertEqual(self.meta.read_bytes(), meta)
        self.assertEqual(json.loads(self.run.read_text()), previous)

    def test_meta_recovery(self):
        self.play("xp", "riftmetagrant 100; riftmetagrant 30")
        backup = self.out / "meta-progression.json.bak"
        self.assertEqual(json.loads(backup.read_text())["Warrior"]["TotalExperience"], 100)
        self.meta.write_text("{broken")
        self.play("recover")
        self.assertEqual(self.meta.read_bytes(), backup.read_bytes())
        self.assertEqual((self.out / "meta-progression.json.corrupt").read_text(), "{broken")


if __name__ == "__main__":
    print("Logs:", ROOT, flush=True)
    unittest.main(verbosity=2)
