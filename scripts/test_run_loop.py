"""Tests for run-loop.ps1 with a fake `claude` (fake_claude.py) and a fake gate, in a throwaway git repo.

Run: py -3.12 -m unittest scripts/test_run_loop.py   (part of scripts/check.ps1)
"""
from __future__ import annotations

import os
import subprocess
import tempfile
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
RUNNER = HERE / "run-loop.ps1"
ROADMAP = """# Roadmap
<!-- LOOP:QUEUE start -->
- [ ] **G1.1** one
- [ ] **G1.2** two
- [ ] **G1.3** three
<!-- LOOP:QUEUE end -->
"""


def _git(repo: Path, *args: str) -> str:
    return subprocess.run(["git", "-C", str(repo), *args], check=True, capture_output=True, text=True).stdout


class RunLoopTests(unittest.TestCase):
    def setUp(self) -> None:
        self._tmp = tempfile.TemporaryDirectory()
        self.tmp = Path(self._tmp.name)
        self.repo = self.tmp / "repo"
        (self.repo / "planning").mkdir(parents=True)
        (self.repo / "scripts").mkdir()
        (self.repo / "planning" / "ROADMAP.md").write_text(ROADMAP)
        (self.repo / "scripts" / "loop.settings.json").write_text("{}")
        _git(self.repo, "init", "-q")
        _git(self.repo, "-c", "user.name=t", "-c", "user.email=t@t", "commit", "-q", "--allow-empty", "-m", "init")
        _git(self.repo, "config", "user.name", "t")
        _git(self.repo, "config", "user.email", "t@t")
        _git(self.repo, "add", "-A")
        _git(self.repo, "commit", "-qm", "roadmap")
        self.gate = self.tmp / "gate.ps1"
        self.gate.write_text("exit [int]$env:FAKE_GATE_RC\n")
        self.claude = self.tmp / "claude.cmd"
        self.claude.write_text(f'@py -3.12 "{HERE / "fake_claude.py"}" %*\n')

    def tearDown(self) -> None:
        self._tmp.cleanup()

    def _run(self, actions: list[str], *extra: str, gate_rc: int = 0, claude: str | None = "fixture",
             path_first: Path | None = None) -> tuple[int, str]:
        (self.tmp / "script.txt").write_text("\n".join(actions))
        env = {**os.environ, "FAKE_SCRIPT": str(self.tmp / "script.txt"), "FAKE_COUNTER": str(self.tmp / "n.txt"),
               "FAKE_GATE_RC": str(gate_rc), "LOCALAPPDATA": str(self.tmp / "local")}
        if path_first:
            env["PATH"] = f"{path_first}{os.pathsep}{env['PATH']}"
        claude_arg = str(self.claude) if claude == "fixture" else claude
        done = subprocess.run(
            ["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(RUNNER),
             "-Root", str(self.repo), "-AssetLab", str(self.tmp / "no-assetlab"), "-Gate", str(self.gate),
             *(["-Claude", claude_arg] if claude_arg else []), "-StopAt", "23:59:59", *extra],
            env=env, capture_output=True, text=True, timeout=240)
        log = self.repo / "planning" / "LOOP_LOG.md"
        return done.returncode, (log.read_text(encoding="utf-8-sig") if log.exists() else "") + done.stdout

    def test_proven_tasks_complete_until_the_queue_is_empty(self) -> None:
        rc, out = self._run(["complete:G1.1", "complete:G1.2", "empty"])
        self.assertEqual(rc, 0, out)
        self.assertEqual(out.count("| TASK_COMPLETE |"), 2, out)
        self.assertIn("Queue empty", out)

    def test_an_unproven_completion_is_a_failure_and_skipped(self) -> None:
        rc, out = self._run(["lie:G1.1", "complete:G1.2", "empty"])
        self.assertEqual(rc, 0, out)
        self.assertIn("unproven: HEAD did not move", out)
        second_call = (self.tmp / "n.txt.args").read_text().splitlines()[1]
        self.assertIn("--skip G1.1", second_call)

    def test_a_halted_task_is_stashed_and_the_night_goes_on(self) -> None:
        rc, out = self._run(["halt:G1.1", "complete:G1.2", "empty"])
        self.assertEqual(rc, 0, out)
        self.assertIn("| HALT | G1.1", out)
        self.assertIn("stashed", out)
        self.assertIn("| TASK_COMPLETE | G1.2", out)
        self.assertIn("loop skip G1.1", _git(self.repo, "stash", "list"))

    def test_a_hung_session_is_killed(self) -> None:
        rc, out = self._run(["hang:G1.1", "empty"], "-SessionMinutes", "0.15")
        self.assertEqual(rc, 0, out)
        self.assertIn("| TIMEOUT | G1.1 session killed", out)

    def test_a_usage_limit_sleeps_and_retries_the_same_task(self) -> None:
        rc, out = self._run(["limit", "complete:G1.1", "empty"], "-MaxUsageSleepSec", "1")
        self.assertEqual(rc, 0, out)
        self.assertIn("| USAGE |", out)
        self.assertIn("| TASK_COMPLETE | G1.1", out)

    def test_repeated_failures_stop_the_night(self) -> None:
        rc, out = self._run(["lie:G1.1", "lie:G1.2", "lie:G1.3", "complete:G1.1"], "-MaxFailures", "3")
        self.assertEqual(rc, 1, out)
        self.assertIn("3 failed sessions in a row", out)

    def test_a_red_gate_before_the_night_refuses_to_start(self) -> None:
        rc, out = self._run(["complete:G1.1"], gate_rc=1)
        self.assertEqual(rc, 1, out)
        self.assertIn("HEAD is red before the night", out)

    def _npm_like_bin(self) -> Path:
        """A PATH dir shaped like %APPDATA%\\npm: claude.ps1, an extensionless sh shim and the runnable claude.cmd.

        claude.ps1 matters: PowerShell resolves the bare name to it first, Start-Process cannot run a script, and
        .NET then finds the extensionless sh file.
        """
        bin_dir = self.tmp / "bin"
        bin_dir.mkdir()
        (bin_dir / "claude").write_text('#!/bin/sh\nexec node "$basedir/cli.js" "$@"\n')
        (bin_dir / "claude.ps1").write_text('& "$PSScriptRoot\\claude.cmd" @args\nexit $LASTEXITCODE\n')
        (bin_dir / "claude.cmd").write_text(self.claude.read_text())
        return bin_dir

    def test_bare_claude_on_path_resolves_to_a_runnable_shim(self) -> None:
        # Regression, night of 2026-12-04: Start-Process picked npm's extensionless sh shim and every session
        # died before it began ("%1 is not a valid Win32 application").
        rc, out = self._run(["complete:G1.1", "empty"], claude=None, path_first=self._npm_like_bin())
        self.assertEqual(rc, 0, out)
        self.assertIn("| TASK_COMPLETE | G1.1", out)

    def test_an_unlaunchable_claude_halts_the_night_once(self) -> None:
        shim = self._npm_like_bin() / "claude"
        rc, out = self._run(["complete:G1.1"], claude=str(shim))
        self.assertEqual(rc, 1, out)
        self.assertEqual(out.count("| HALT |"), 1, out)
        self.assertIn("cannot launch claude", out)
        self.assertNotIn("| FAIL |", out)
        self.assertFalse((self.tmp / "n.txt").exists(), "no task session may start")


if __name__ == "__main__":
    unittest.main()
