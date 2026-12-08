"""Tests for roadmap_task.py (what the runner starts next, and what that session is told) and loop_usage.py."""
from __future__ import annotations

import json
import os
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from check_roadmap import fenced_lines, parse_tasks  # noqa: E402
from loop_usage import summarise  # noqa: E402
from roadmap_task import brief, gpu_holder, pick, tick, writes_other_repo  # noqa: E402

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


GPU_TEXT = TEXT.replace("  Spec: SPEC-ONE\n", "  GPU: yes\n  Spec: SPEC-ONE\n")


class GpuPickTests(unittest.TestCase):
    def setUp(self) -> None:
        self._tmp = tempfile.TemporaryDirectory()
        self.root = Path(self._tmp.name)
        (self.root / "raw").mkdir()
        (self.root / "raw" / "stone.jpg").write_text("x")

    def tearDown(self) -> None:
        self._tmp.cleanup()

    def _pick(self, busy: str | None, halted: dict[str, str] | None = None) -> dict:
        return pick(parse_tasks(fenced_lines(GPU_TEXT) or []), self.root, halted or {}, gpu_busy=busy)

    def test_a_gpu_task_starts_when_the_gpu_is_free_and_says_so(self) -> None:
        got = self._pick(None)
        self.assertEqual((got["task"], got["gpu"]), ("A1.1", True))

    def test_a_gpu_task_is_skipped_while_the_gpu_is_busy_and_the_next_one_starts(self) -> None:
        got = self._pick("worker (pid 7)")
        self.assertEqual((got["task"], got["gpu"]), ("A1.2", False))
        self.assertEqual(got["skipped"], [{"id": "A1.1", "why": "GPU busy: worker (pid 7)"}])

    def test_a_busy_gpu_halts_nothing_and_the_task_returns_when_it_frees(self) -> None:
        self._pick("w")
        self.assertEqual(self._pick(None, {})["task"], "A1.1")

    def test_a_task_without_a_gpu_line_never_waits(self) -> None:
        got = pick(parse_tasks(fenced_lines(TEXT) or []), self.root, {}, gpu_busy="w")
        self.assertEqual((got["task"], got["gpu"]), ("A1.1", False))


BORROW_TEXT = """# Roadmap
<!-- LOOP:QUEUE start -->
### Phase G1 - test
- [ ] **G1.1** writes the lab
  Files: `Assets/a.cs`, `../AssetLab/pipeline/x.py`
  Deps: none
- [ ] **G1.2** only reads the lab
  Files: `Assets/b.cs`
  Deps: none
  Spec: read `../AssetLab/docs/y.md`
- [ ] **G1.3** another repo with a similar name
  Files: `../AssetLab2/x.py`
  Deps: none
<!-- LOOP:QUEUE end -->
"""


class BorrowPickTests(unittest.TestCase):
    def setUp(self) -> None:
        self._tmp = tempfile.TemporaryDirectory()
        self.root = Path(self._tmp.name)

    def tearDown(self) -> None:
        self._tmp.cleanup()

    def _pick(self, **kw: object) -> dict:
        (self.root / "raw").mkdir(exist_ok=True)
        return pick(parse_tasks(fenced_lines(BORROW_TEXT) or []), self.root, {}, **kw)

    def test_only_a_files_path_inside_the_other_repo_means_a_borrow(self) -> None:
        tasks = {t.id: t for t in parse_tasks(fenced_lines(BORROW_TEXT) or [])}
        got = {i: writes_other_repo(t, "../AssetLab") for i, t in tasks.items()}
        self.assertEqual(got, {"G1.1": True, "G1.2": False, "G1.3": False})
        self.assertTrue(writes_other_repo(tasks["G1.3"], "../AssetLab2"))
        self.assertTrue(writes_other_repo(tasks["G1.1"], r"..\AssetLab/"))
        self.assertFalse(writes_other_repo(tasks["G1.1"], ""))

    def test_the_pick_says_whether_it_borrows(self) -> None:
        self.assertEqual((self._pick(other_repo="../AssetLab")["task"], self._pick(other_repo="../AssetLab")["borrow"]), ("G1.1", True))
        self.assertFalse(self._pick()["borrow"])

    def test_a_refused_borrow_passes_over_every_task_that_needs_the_repo_and_halts_none(self) -> None:
        got = self._pick(other_repo="../AssetLab", exclude_other="AssetLab is in use by its own loop")
        self.assertEqual((got["task"], got["borrow"]), ("G1.2", False))
        self.assertEqual(got["skipped"], [{"id": "G1.1", "why": "AssetLab is in use by its own loop"}])


class GpuLockTests(unittest.TestCase):
    """The picker only reads the lock (same rules as pipeline/gpu_lock.py and gpu-run.ps1) and never changes it."""

    def setUp(self) -> None:
        self._tmp = tempfile.TemporaryDirectory()
        self.lock = Path(self._tmp.name) / "gpu.lock"
        self.env = {"GPU_LOCK_DIR": str(self.lock)}

    def tearDown(self) -> None:
        self._tmp.cleanup()

    def _make(self, pid: str | None, owner: str = "NPCSystem ollama") -> None:
        self.lock.mkdir()
        if pid is not None:
            (self.lock / "pid").write_text(pid + "\n")
            (self.lock / "owner").write_text(owner + "\n")

    def test_no_folder_means_free(self) -> None:
        self.assertIsNone(gpu_holder(self.env))

    def test_a_live_holder_is_named(self) -> None:
        self._make(str(os.getpid()))
        self.assertEqual(gpu_holder(self.env), f"NPCSystem ollama (pid {os.getpid()})")

    def test_a_dead_pid_means_free_and_the_folder_is_left_alone(self) -> None:
        done = subprocess.Popen([sys.executable, "-c", "pass"])
        done.wait()
        self._make(str(done.pid))
        self.assertIsNone(gpu_holder(self.env))
        self.assertTrue((self.lock / "pid").exists())

    def test_a_folder_without_a_pid_is_held_for_its_first_30_seconds_only(self) -> None:
        self._make(None)
        self.assertIn("starting up", gpu_holder(self.env) or "")
        old = self.lock.stat().st_mtime - 31
        os.utime(self.lock, (old, old))
        self.assertIsNone(gpu_holder(self.env))

    def test_an_unreadable_pid_counts_as_no_pid(self) -> None:
        self._make("not-a-number")
        self.assertIn("starting up", gpu_holder(self.env) or "")

    def test_without_the_override_the_lock_is_under_local_app_data(self) -> None:
        base = Path(self._tmp.name)
        (base / "hackathons" / "gpu.lock").mkdir(parents=True)
        (base / "hackathons" / "gpu.lock" / "pid").write_text(f"{os.getpid()}\n")
        self.assertIn(f"pid {os.getpid()}", gpu_holder({"LOCALAPPDATA": str(base)}) or "")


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
