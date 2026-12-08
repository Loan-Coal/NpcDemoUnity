"""Tests for roadmap_task.py (what the runner starts next, and what that session is told) and loop_usage.py."""
from __future__ import annotations

import json
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from check_roadmap import fenced_lines, parse_tasks  # noqa: E402
from loop_usage import summarise  # noqa: E402
from roadmap_task import brief, pick, tick  # noqa: E402

TEXT = """# Roadmap
<!-- LOOP:QUEUE start -->
### Phase G0 — engine
- [ ] **G0.1** engine up
  Files: `a`
  Deps: none
  Owner-run: tag it
- [x] **G0.3** old
  Files: `a`
  Deps: none
### Phase G1 — client
- [ ] **G1.1** needs the engine
  Files: `a`
  Deps: G0.1
### Phase A1 — art
Goal: PHASE-INTRO.
- [ ] **A1.1** first
  Files: `a`
  Deps: none
  Needs: `raw/stone.jpg`
  Spec: SPEC-ONE
- [ ] **A1.2** second
  Files: `a`
  Deps: G0.3
  Spec: SPEC-TWO
- [ ] **A1.3** third
  Files: `a`
  Deps: A1.1
<!-- LOOP:QUEUE end -->
"""


class PickTests(unittest.TestCase):
    def setUp(self) -> None:
        self._tmp = tempfile.TemporaryDirectory()
        self.root = Path(self._tmp.name)
        (self.root / "raw").mkdir()
        (self.root / "raw" / "stone.jpg").write_text("x")

    def tearDown(self) -> None:
        self._tmp.cleanup()

    def _pick(self, text: str = TEXT, halted: dict[str, str] | None = None) -> dict:
        return pick(parse_tasks(fenced_lines(text) or []), self.root, halted or {})

    def test_the_first_ready_task_wins_and_an_owner_task_never_does(self) -> None:
        got = self._pick()
        self.assertEqual((got["task"], got["owner_run"]), ("A1.1", ["G0.1"]))

    def test_an_engine_task_waits_for_the_release_then_starts(self) -> None:
        self.assertNotEqual(self._pick()["task"], "G1.1")
        text = TEXT.replace("- [ ] **G0.1**", "- [x] **G0.1**")
        self.assertEqual(self._pick(text)["task"], "G1.1")

    def test_a_missing_input_file_skips_the_task_and_names_the_file(self) -> None:
        (self.root / "raw" / "stone.jpg").unlink()
        got = self._pick()
        self.assertEqual(got["task"], "A1.2")
        self.assertEqual(got["skipped"], [{"id": "A1.1", "why": "missing: raw/stone.jpg"}])

    def test_a_halted_task_is_skipped_until_its_text_changes(self) -> None:
        halted = {"A1.1": self._pick()["hash"]}
        self.assertEqual(self._pick(halted=halted)["task"], "A1.2")
        self.assertEqual(self._pick(TEXT.replace("SPEC-ONE", "SPEC-ONE, split"), halted)["task"], "A1.1")

    def test_nothing_ready_gives_no_task(self) -> None:
        text = TEXT.replace("- [ ] **A1.", "- [x] **A1.")
        self.assertIsNone(self._pick(text)["task"])


class BriefTests(unittest.TestCase):
    def test_a_brief_holds_the_phase_intro_and_one_task(self) -> None:
        got = brief(TEXT, "A1.2")
        for wanted in ("### Phase A1", "PHASE-INTRO", "SPEC-TWO"):
            self.assertIn(wanted, got)
        self.assertNotIn("SPEC-ONE", got)
        self.assertNotIn("A1.3", got)

    def test_an_unknown_task_is_an_error(self) -> None:
        with self.assertRaises(KeyError):
            brief(TEXT, "A9.9")


class TickTests(unittest.TestCase):
    LOG = TEXT + "\n## Session log\n| Date | Task | Summary |\n|---|---|---|\n| d | G0.3 | old |\n"

    def test_tick_closes_one_box_and_appends_one_log_row(self) -> None:
        got = tick(self.LOG, "A1.1", "a | b\nc", "2026-12-06")
        self.assertIn("- [x] **A1.1** first", got)
        self.assertIn("- [ ] **A1.2** second", got)
        self.assertTrue(got.endswith("| d | G0.3 | old |\n| 2026-12-06 | A1.1 | a / b c |\n"))

    def test_a_closed_or_unknown_task_cannot_be_ticked(self) -> None:
        for task in ("G0.3", "A9.9"):
            with self.assertRaises(KeyError):
                tick(self.LOG, task, "x", "2026-12-06")


class UsageTests(unittest.TestCase):
    def test_each_model_call_counts_once(self) -> None:
        def row(ident: str, fresh: int, cached: int) -> str:
            return json.dumps({"type": "assistant", "message": {"id": ident, "usage": {
                "input_tokens": 1, "cache_creation_input_tokens": fresh, "cache_read_input_tokens": cached,
                "output_tokens": 5}}})
        # A streamed call reports only its first output tokens; the result line has the real total.
        done = json.dumps({"type": "result", "usage": {"output_tokens": 900}})
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "t.jsonl"
            path.write_text("\n".join([row("m1", 100, 0), row("m1", 100, 0), row("m2", 50, 100), done, "{torn"]))
            self.assertEqual(summarise(path), {"calls": 2, "start_context": 101, "peak_context": 151,
                                               "fresh": 152, "cached": 100, "output": 900})


if __name__ == "__main__":
    unittest.main()
