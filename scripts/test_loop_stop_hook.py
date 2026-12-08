"""Tests for loop_stop_hook.py: the Stop hook that keeps a loop session from ending without its AUTO_STATUS line (D-023).

Run: py -3.12 -m unittest scripts/test_loop_stop_hook.py   (scripts/check.ps1 runs it on every gate; it takes < 2 s)
"""
from __future__ import annotations

import json
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
HOOK = HERE / "loop_stop_hook.py"
PROJECT_DIR_VAR = "${CLAUDE_PROJECT_DIR}"
HOOK_FILES = ("loop_stop_hook.py", "test_loop_stop_hook.py")


def _run_hook(stdin: str, hook: Path = HOOK) -> subprocess.CompletedProcess[str]:
    return subprocess.run([sys.executable, str(hook)], input=stdin, capture_output=True, text=True, timeout=30)


def _stop(message: object, **extra: object) -> str:
    return json.dumps({"hook_event_name": "Stop", "last_assistant_message": message, **extra})


class DecisionTests(unittest.TestCase):
    def _blocked(self, message: str, **extra: object) -> bool:
        done = _run_hook(_stop(message, **extra))
        self.assertEqual(done.returncode, 0, done.stderr)
        if not done.stdout.strip():
            return False
        answer = json.loads(done.stdout)
        self.assertEqual(answer["decision"], "block")
        self.assertIn("AUTO_STATUS:", answer["reason"])
        return True

    def test_a_final_message_without_a_status_line_is_blocked_with_the_way_out(self) -> None:
        self.assertTrue(self._blocked("All done, gate green."))

    def test_a_valid_status_line_lets_the_session_end(self) -> None:
        self.assertFalse(self._blocked("Changed X.\nAUTO_STATUS: TASK_COMPLETE"))
        self.assertFalse(self._blocked("Stuck.\nAUTO_STATUS: HALT decision needed: D-099\n\n"))

    def test_the_status_must_be_one_the_runner_accepts_and_near_the_end(self) -> None:
        self.assertTrue(self._blocked("AUTO_STATUS: DONE"))
        self.assertTrue(self._blocked("AUTO_STATUS: TASK_COMPLETE\n" + "\n".join(f"line {n}" for n in range(6))))
        self.assertFalse(self._blocked("AUTO_STATUS: TASK_COMPLETE\n" + "\n".join(f"line {n}" for n in range(4))))

    def test_a_second_stop_is_never_blocked(self) -> None:
        self.assertFalse(self._blocked("still no status line", stop_hook_active=True))

    def test_unreadable_input_lets_the_session_stop_and_says_why(self) -> None:
        for stdin in ("", "{torn", "[]", json.dumps({"hook_event_name": "Stop"}), _stop(None), _stop(7)):
            done = _run_hook(stdin)
            self.assertEqual((done.returncode, done.stdout.strip()), (0, ""), stdin)
            self.assertIn("loop_stop_hook", done.stderr, stdin)

    def test_the_rule_is_the_runners_rule(self) -> None:
        runner = (HERE / "run-loop.ps1").read_text(encoding="utf-8")
        sys.path.insert(0, str(HERE))
        from loop_stop_hook import STATUS_PATTERN, TAIL_LINES
        self.assertIn(STATUS_PATTERN, runner)
        self.assertIn(f"Select-Object -Last {TAIL_LINES}", runner)


class RegistrationTests(unittest.TestCase):
    def _hook_entry(self) -> dict:
        settings = json.loads((HERE / "loop.settings.json").read_text(encoding="utf-8"))
        stops = [h for group in settings["hooks"]["Stop"] for h in group["hooks"]]
        self.assertEqual(len(stops), 1)
        return stops[0]

    def test_it_is_registered_for_loop_sessions_only(self) -> None:
        self.assertEqual(self._hook_entry()["type"], "command")
        project = (HERE.parent / ".claude" / "settings.json").read_text(encoding="utf-8")
        self.assertNotIn("loop_stop_hook", project, "an interactive session must be free to stop")

    def test_the_command_runs_from_any_folder_and_from_a_path_with_spaces(self) -> None:
        entry = self._hook_entry()
        self.assertIn("args", entry, "exec form: no shell, so a space in the path cannot split it")
        with tempfile.TemporaryDirectory() as tmp:
            project = Path(tmp) / "my project (copy)"
            (project / "scripts").mkdir(parents=True)
            shutil.copy(HOOK, project / "scripts")
            elsewhere = Path(tmp) / "elsewhere"
            elsewhere.mkdir()
            argv = [a.replace(PROJECT_DIR_VAR, str(project)) for a in [entry["command"], *entry["args"]]]
            done = subprocess.run(argv, input=_stop("no status"), capture_output=True, text=True, timeout=30,
                                  cwd=elsewhere)
            self.assertEqual(done.returncode, 0, done.stderr)
            self.assertEqual(json.loads(done.stdout)["decision"], "block")
        self.assertTrue(any(PROJECT_DIR_VAR in a for a in entry["args"]), "the path comes from the project dir")

    def test_loop_sessions_cannot_edit_the_hook_and_the_runner_rejects_a_commit_that_does(self) -> None:
        settings = (HERE / "loop.settings.json").read_text(encoding="utf-8")
        runner = (HERE / "run-loop.ps1").read_text(encoding="utf-8")
        gate = (HERE / "check.ps1").read_text(encoding="utf-8")
        for name in HOOK_FILES:
            self.assertIn(f'"Edit(./scripts/{name})"', settings)
            self.assertIn(name.replace(".", "\\."), runner)
            self.assertIn(name, gate, "a change to it must trigger the loop tests")


if __name__ == "__main__":
    unittest.main()
