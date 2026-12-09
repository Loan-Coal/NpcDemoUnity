"""Tests for review_hold.py: tasks held until the owner ticks their REVIEW.md line (D-023).

Run: py -3.14 -m unittest scripts/test_review_hold.py   (scripts/check.ps1 runs it on every gate)
"""
from __future__ import annotations

import json
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

from check_roadmap import fenced_lines, parse_tasks  # noqa: E402
from review_hold import held_tasks, merged_halted, names_review, parse_review  # noqa: E402
from roadmap_task import task_hash  # noqa: E402

ROADMAP = """# Roadmap
<!-- LOOP:QUEUE start -->
### Phase A1 — art
- [x] **A1.8** looks
  Files: `a`
  Deps: none
  Done when: a render in `docs/review/A1.8/`.
- [x] **A1.8a** looks too
  Files: `a`
  Deps: none
  Done when: a render in `docs/review/A1.8a/`; a test.
  Spec: the look
- [x] **A1.9** plain
  Files: `a`
  Deps: A1.8
  Done when: a test.
- [ ] **A1.10** after the plain one
  Files: `a`
  Deps: A1.9
  Done when: a test.
- [ ] **A1.11** after the look
  Files: `a`
  Deps: A1.8a
  Done when: a test.
- [ ] **A1.12** a review task that never ran
  Files: `a`
  Deps: none
  Done when: a render in `docs/review/A1.12/`.
<!-- LOOP:QUEUE end -->
"""


def _held(review: str = "", roadmap: str = ROADMAP) -> dict[str, str]:
    tasks = parse_tasks(fenced_lines(roadmap) or [])
    return {h["id"]: h["why"] for h in held_tasks(tasks, review)}


class HeldTests(unittest.TestCase):
    def test_a_missing_line_means_not_approved_for_direct_and_transitive_dependents(self) -> None:
        held = _held()
        self.assertEqual(sorted(held), ["A1.10", "A1.11"])
        self.assertIn("A1.8", held["A1.10"])
        self.assertIn("A1.8a", held["A1.11"])
        self.assertIn("review", held["A1.10"])

    def test_ticking_a_line_releases_only_that_tasks_dependents(self) -> None:
        held = _held("- [x] A1.8: look → docs/review/A1.8/\n- [ ] A1.8a: look → docs/review/A1.8a/\n")
        self.assertEqual(sorted(held), ["A1.11"])

    def test_the_id_must_match_exactly(self) -> None:
        self.assertEqual(sorted(_held("- [x] A1.8a: look\n")), ["A1.10"], "A1.8a does not approve A1.8")
        self.assertEqual(sorted(_held("- [x] A1.8: look\n")), ["A1.11"], "A1.8 does not approve A1.8a")

    def test_every_line_of_an_id_must_be_ticked(self) -> None:
        review = "- [x] A1.8: render\n- [ ] A1.8: propose deleting the scratch folder\n- [x] A1.8a: look\n"
        self.assertEqual(sorted(_held(review)), ["A1.10"])

    def test_an_open_task_whose_own_review_line_is_open_is_held_even_though_its_box_was_unticked(self) -> None:
        review = "- [ ] A1.12: look → docs/review/A1.12/\n"
        self.assertIn("A1.12", _held(review))
        self.assertIn("open", _held(review)["A1.12"])

    def test_a_review_task_that_never_ran_stays_startable(self) -> None:
        self.assertNotIn("A1.12", _held())

    def test_a_review_task_is_released_by_a_ticked_line_or_a_line_about_something_else(self) -> None:
        self.assertNotIn("A1.12", _held("- [x] A1.12: look → docs/review/A1.12/\n"))
        self.assertNotIn("A1.12", _held("- [ ] A1.12: propose deleting ../AssetLab/scratch\n"))

    def test_indented_notes_and_other_ids_are_not_review_lines(self) -> None:
        text = "- [ ] A1.8: look\n  - [x] A1.8: nested\n- [x] A1.8b: other\n- [x]A1.8: no space\n"
        self.assertEqual({k: [t for t, _ in v] for k, v in parse_review(text).items()},
                         {"A1.8": [False], "A1.8b": [True]})
        self.assertEqual(sorted(parse_review("- [X] A1.9: ok\r\n")), ["A1.9"])

    def test_names_review_looks_only_at_the_done_when(self) -> None:
        tasks = {t.id: t for t in parse_tasks(fenced_lines(ROADMAP) or [])}
        self.assertTrue(names_review(tasks["A1.8a"]))
        text = ROADMAP.replace("Done when: a render in `docs/review/A1.8a/`; a test.\n  Spec: the look",
                               "Done when: a test.\n  Spec: see `docs/review/A1.8a/`")
        self.assertFalse(names_review({t.id: t for t in parse_tasks(fenced_lines(text) or [])}["A1.8a"]))


class MergeTests(unittest.TestCase):
    def test_held_tasks_get_their_current_hash_and_the_real_entries_stay(self) -> None:
        tasks = parse_tasks(fenced_lines(ROADMAP) or [])
        held = held_tasks(tasks, "")
        merged = merged_halted({"A9.9": {"hash": "x", "reason": "r"}}, held, tasks)
        by_id = {t.id: t for t in tasks}
        self.assertEqual(merged["A1.10"]["hash"], task_hash(by_id["A1.10"]))
        self.assertEqual(merged["A9.9"], {"hash": "x", "reason": "r"})


class CliTests(unittest.TestCase):
    def test_the_merged_file_keeps_held_tasks_out_of_next_and_leaves_the_real_file_alone(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / "planning").mkdir()
            roadmap = root / "planning" / "ROADMAP.md"
            roadmap.write_text(ROADMAP, encoding="utf-8")
            (root / "planning" / "REVIEW.md").write_text("- [ ] A1.12: look → docs/review/A1.12/\n", encoding="utf-8")
            real = root / "halted.json"
            real.write_text(json.dumps({"A9.9": {"hash": "x"}}), encoding="utf-8")
            merged = root / "merged.json"
            done = subprocess.run([sys.executable, str(HERE / "review_hold.py"), "--roadmap", str(roadmap),
                                   "--halted", str(real), "--out", str(merged)], capture_output=True, text=True)
            self.assertEqual(done.returncode, 0, done.stderr)
            answer = json.loads(done.stdout)
            self.assertEqual(sorted(h["id"] for h in answer["held"]), ["A1.10", "A1.11", "A1.12"])
            self.assertEqual(answer["review"], ["A1.8", "A1.8a", "A1.12"])
            self.assertEqual(json.loads(real.read_text(encoding="utf-8")), {"A9.9": {"hash": "x"}})
            nxt = subprocess.run([sys.executable, str(HERE / "roadmap_task.py"), "--roadmap", str(roadmap), "--next",
                                  "--halted", str(merged)], capture_output=True, text=True)
            self.assertIsNone(json.loads(nxt.stdout)["task"], nxt.stderr)

    def test_without_a_halted_file_or_a_review_file_it_still_works(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / "planning").mkdir()
            (root / "planning" / "ROADMAP.md").write_text(ROADMAP, encoding="utf-8")
            done = subprocess.run([sys.executable, str(HERE / "review_hold.py"), "--roadmap",
                                   str(root / "planning" / "ROADMAP.md"), "--halted", str(root / "none.json"),
                                   "--out", str(root / "out.json")], capture_output=True, text=True)
            self.assertEqual(done.returncode, 0, done.stderr)
            nxt = subprocess.run([sys.executable, str(HERE / "roadmap_task.py"), "--roadmap",
                                  str(root / "planning" / "ROADMAP.md"), "--next", "--halted", str(root / "out.json")],
                                 capture_output=True, text=True)
            self.assertEqual(json.loads(nxt.stdout)["task"], "A1.12", "the never-run review task starts")


class ProtectionTests(unittest.TestCase):
    def test_loop_sessions_cannot_edit_the_helper_and_the_runner_rejects_a_commit_that_does(self) -> None:
        settings = (HERE / "loop.settings.json").read_text(encoding="utf-8")
        runner = (HERE / "run-loop.ps1").read_text(encoding="utf-8")
        gate = (HERE / "check.ps1").read_text(encoding="utf-8")
        for name in ("review_hold.py", "test_review_hold.py"):
            self.assertIn(f'"Edit(./scripts/{name})"', settings)
            self.assertIn(name.replace(".", "\\."), runner)
            self.assertIn(name, gate)


if __name__ == "__main__":
    unittest.main()
