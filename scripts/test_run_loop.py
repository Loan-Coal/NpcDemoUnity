"""Tests for run-loop.ps1 with a fake `claude` (fake_claude.py) and a fake gate, in a throwaway git repo.

Run: py -3.14 -m unittest scripts/test_run_loop.py   (scripts/check.ps1 runs it when a loop script changed, D-020)
"""
from __future__ import annotations

import datetime
import contextlib
import json
import os
import shutil
import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
RUNNER = HERE / "run-loop.ps1"
ROADMAP_FILE = "planning/ROADMAP.md"
ROADMAP = """# Roadmap
<!-- LOOP:QUEUE start -->
### Phase G1 — test
- [ ] **G1.1** one — first
- [ ] **G1.2** two
- [ ] **G1.3** three
<!-- LOOP:QUEUE end -->
"""
REVIEW_ROADMAP = """# Roadmap
<!-- LOOP:QUEUE start -->
### Phase G1 — test
- [ ] **G1.1** look
  Files: `a`
  Deps: none
  Done when: renders in `docs/review/G1.1/`.
- [ ] **G1.2** after the look
  Files: `a`
  Deps: G1.1
  Done when: a test.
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
        (self.repo / "planning" / "ROADMAP.md").write_text(ROADMAP, encoding="utf-8")
        (self.repo / "scripts" / "loop.settings.json").write_text("{}")
        _git(self.repo, "init", "-q")
        _git(self.repo, "-c", "user.name=t", "-c", "user.email=t@t", "commit", "-q", "--allow-empty", "-m", "init")
        _git(self.repo, "config", "user.name", "t")
        _git(self.repo, "config", "user.email", "t@t")
        _git(self.repo, "add", "-A")
        _git(self.repo, "commit", "-qm", "roadmap")
        self.gate = self.tmp / "gate.ps1"
        self.gate.write_text("param([switch]$Full)\nif (-not $Full) { exit 99 }\nexit [int]$env:FAKE_GATE_RC\n")
        self.roadmap_file = ROADMAP_FILE
        self.claude = self.tmp / "claude.cmd"
        self.claude.write_text(f'@py -3.14 "{HERE / "fake_claude.py"}" %*\n')

    def tearDown(self) -> None:
        self._tmp.cleanup()

    def _runner_cmd(self, claude: str | None, extra: tuple[str, ...], configured: bool) -> list[str]:
        """The runner's command line. A configured run leaves -Gate and -AssetLab to the repo's loop.config.json."""
        claude_arg = str(self.claude) if claude == "fixture" else claude
        plain = [] if configured else ["-AssetLab", str(self.tmp / "no-assetlab"), "-Gate", str(self.gate)]
        return ["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(RUNNER), "-Root", str(self.repo),
                *plain, *(["-Claude", claude_arg] if claude_arg else []), "-StopAt", "23:59:59", *extra]

    def _env(self, actions: list[str], gate_rc: int = 0, path_first: Path | None = None) -> dict[str, str]:
        (self.tmp / "script.txt").write_text("\n".join(actions))
        env = {**os.environ, "FAKE_SCRIPT": str(self.tmp / "script.txt"), "FAKE_COUNTER": str(self.tmp / "n.txt"),
               "FAKE_GATE_RC": str(gate_rc), "LOCALAPPDATA": str(self.tmp / "local"),
               "GPU_LOCK_DIR": str(self.tmp / "gpu.lock"), "GATE_LOG": str(self.tmp / "gate.log"),
               "FAKE_OTHER_REPO": str(self.tmp / "other"), "FAKE_ROADMAP": str(self.repo / self.roadmap_file)}
        if path_first:
            env["PATH"] = f"{path_first}{os.pathsep}{env['PATH']}"
        return env

    def _run(self, actions: list[str], *extra: str, gate_rc: int = 0, claude: str | None = "fixture",
             path_first: Path | None = None, configured: bool = False, env_extra: dict[str, str] | None = None
             ) -> tuple[int, str]:
        env = {**self._env(actions, gate_rc, path_first), **(env_extra or {})}
        done = subprocess.run(self._runner_cmd(claude, extra, configured), env=env, capture_output=True, text=True,
                              timeout=240)
        log = self.repo / "planning" / "LOOP_LOG.md"
        return done.returncode, (log.read_text(encoding="utf-8-sig") if log.exists() else "") + done.stdout

    def _calls(self) -> list[str]:
        return (self.tmp / "n.txt.args").read_text().splitlines()

    def _prompts(self) -> list[str]:
        return (self.tmp / "n.txt.stdin").read_bytes().decode("utf-8").split("\n=====\n")[:-1]

    def _state(self, name: str, folder: str = "NpcDemoUnity") -> Path:
        return self.tmp / "local" / folder / "loop" / name

    def test_the_runner_picks_each_task_until_the_queue_is_empty(self) -> None:
        rc, out = self._run(["complete:G1.1", "complete:G1.2", "complete:G1.3"])
        self.assertEqual(rc, 0, out)
        self.assertEqual(out.count("| TASK_COMPLETE |"), 3, out)
        self.assertIn("Nothing left to start", out)
        self.assertEqual(len(self._calls()), 3, "no session may be spent on an empty queue")

    def test_a_session_is_lean_and_gets_only_its_own_task(self) -> None:
        self._run(["complete:G1.1"], "-MaxTasks", "1")
        call, prompt = self._calls()[0], self._prompts()[0]
        for flag in ("--model sonnet", "--effort medium", "--setting-sources project,local", "--strict-mcp-config",
                     "--tools Bash,Read,Edit,Write,Glob,Grep", "--settings", "--session-id"):
            self.assertIn(flag, call)
        self.assertIn("**G1.1** one \u2014 first", prompt)
        self.assertNotIn("**G1.2**", prompt)
        self.assertIn("AUTO_STATUS", prompt)
        self.assertIn("G1.1", self._state("usage.csv").read_text())
        self.assertEqual((self.tmp / "n.txt.memory").read_text().split(), ["1"], "auto-memory costs 3k tokens a call")

    def test_loop_settings_drop_the_user_rules_and_still_deny_a_push(self) -> None:
        loop = json.loads((HERE / "loop.settings.json").read_text(encoding="utf-8"))
        project = json.loads((HERE.parent / ".claude" / "settings.json").read_text(encoding="utf-8"))
        self.assertIn("**/.claude/rules/**", loop.get("claudeMdExcludes", []))
        self.assertIs(loop.get("includeGitInstructions"), False)
        self.assertIn("Bash(git push*)", project["permissions"]["deny"], "the git instructions no longer warn about it")

    def test_a_failed_task_is_remembered_until_it_changes_or_is_retried(self) -> None:
        rc, out = self._run(["lie:G1.1", "complete:G1.2"], "-MaxTasks", "1")
        self.assertEqual(rc, 0, out)
        self.assertIn("unproven: HEAD did not move", out)
        self._run(["x", "x", "halt:G1.3"], "-MaxFailures", "1")
        self.assertIn("**G1.3**", self._prompts()[2], "the next launch still skips G1.1")
        self._run(["x", "x", "x", "complete:G1.1"], "-MaxTasks", "1", "-Retry", "G1.1")
        self.assertIn("**G1.1**", self._prompts()[3])

    def test_a_halted_task_is_stashed_and_the_night_goes_on(self) -> None:
        rc, out = self._run(["halt:G1.1", "complete:G1.2"], "-MaxTasks", "1")
        self.assertEqual(rc, 0, out)
        self.assertIn("| HALT | G1.1", out)
        self.assertIn("| TASK_COMPLETE | G1.2", out)
        self.assertIn("loop skip G1.1", _git(self.repo, "stash", "list"))

    def test_a_stash_leaves_the_night_log_alone(self) -> None:
        self._run(["halt:G1.1", "halt:G1.2"], "-MaxFailures", "2")
        log = (self.repo / "planning" / "LOOP_LOG.md").read_text(encoding="utf-8-sig")
        self.assertIn("| HALT | G1.1", log)
        self.assertIn("| HALT | G1.2", log)

    def test_commits_of_a_task_that_did_not_complete_are_set_aside(self) -> None:
        before = _git(self.repo, "rev-parse", "HEAD")
        _, out = self._run(["partial:G1.1"], "-MaxFailures", "1")
        self.assertEqual(_git(self.repo, "rev-parse", "HEAD"), before, out)
        self.assertIn("feat(G1.1)", _git(self.repo, "log", "-1", "--format=%s", "loop-failed/G1.1"))
        self.assertIn("kept on loop-failed/G1.1", out)

    def test_a_missing_input_file_starts_no_session(self) -> None:
        roadmap = self.repo / "planning" / "ROADMAP.md"
        text = ROADMAP.replace("** one \u2014 first\n", "** one \u2014 first\n  Needs: `raw/none.jpg`\n")
        roadmap.write_text(text, encoding="utf-8")
        _git(self.repo, "commit", "-qam", "needs")
        _, out = self._run(["complete:G1.2"], "-MaxTasks", "1")
        self.assertIn("missing: raw/none.jpg", out)
        self.assertIn("**G1.2**", self._prompts()[0])

    def test_a_commit_to_a_protected_file_is_set_aside(self) -> None:
        before = _git(self.repo, "rev-parse", "HEAD")
        rc, out = self._run(["protected:G1.1"], "-MaxFailures", "1")
        self.assertEqual(rc, 1, out)
        self.assertIn("protected file: scripts/check.ps1", out)
        self.assertEqual(_git(self.repo, "rev-parse", "HEAD"), before)
        self.assertIn("feat(G1.1)", _git(self.repo, "log", "-1", "--format=%s", "loop-failed/G1.1-protected"))

    def test_a_hung_session_is_killed(self) -> None:
        rc, out = self._run(["hang:G1.1"], "-SessionMinutes", "0.15", "-MaxFailures", "1")
        self.assertEqual(rc, 1, out)
        self.assertIn("| TIMEOUT | G1.1 session killed", out)

    def test_a_usage_limit_keeps_the_work_and_resumes_the_session(self) -> None:
        rc, out = self._run(["limit", "complete:G1.1"], "-MaxUsageSleepSec", "1", "-MaxTasks", "1")
        self.assertEqual(rc, 0, out)
        self.assertIn("| USAGE |", out)
        self.assertIn("| TASK_COMPLETE | G1.1", out)
        first, second = self._calls()
        session = first.split("--session-id ")[1].split()[0]
        self.assertIn(f"--resume {session}", second)
        self.assertIn("wip.txt", _git(self.repo, "show", "--name-only", "HEAD"))
        self.assertEqual(_git(self.repo, "stash", "list"), "")
        self.assertFalse(self._state("resume.json").exists())

    def test_a_limit_past_the_stop_time_resumes_at_the_next_launch(self) -> None:
        rc, out = self._run(["limit"], "-MaxUsageSleepSec", "90000", "-ResetMarginSec", "86400")
        self.assertEqual(rc, 0, out)
        self.assertTrue(self._state("resume.json").exists(), out)
        rc, out = self._run(["x", "complete:G1.1"], "-MaxTasks", "1")
        self.assertEqual(rc, 0, out)
        self.assertIn("--resume", self._calls()[1])

    def test_a_limit_right_after_waking_stops_the_night(self) -> None:
        rc, out = self._run(["limit", "limit", "complete:G1.1"], "-MaxUsageSleepSec", "1")
        self.assertEqual(rc, 0, out)
        self.assertEqual(len(self._calls()), 2, out)
        self.assertTrue(self._state("resume.json").exists())

    def test_a_lost_session_starts_the_task_afresh(self) -> None:
        rc, out = self._run(["limit", "lost", "complete:G1.1"], "-MaxUsageSleepSec", "1", "-MaxTasks", "1")
        self.assertEqual(rc, 0, out)
        self.assertIn("--session-id", self._calls()[2])
        self.assertIn("loop lost session G1.1", _git(self.repo, "stash", "list"))

    def test_an_api_error_is_not_held_against_the_task(self) -> None:
        rc, out = self._run(["apierror", "apierror"], "-MaxFailures", "2")
        self.assertEqual(rc, 1, out)
        self.assertIn("2 failed sessions in a row", out)
        self.assertIn("**G1.1**", self._prompts()[1])
        self.assertFalse(self._state("halted.json").exists())

    def test_repeated_failures_stop_the_night(self) -> None:
        rc, out = self._run(["lie:G1.1", "lie:G1.2", "lie:G1.3"], "-MaxFailures", "3")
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
        rc, out = self._run(["complete:G1.1"], "-MaxTasks", "1", claude=None, path_first=self._npm_like_bin())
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

    def _use_roadmap(self, text: str, review: str | None = None) -> None:
        (self.repo / "planning" / "ROADMAP.md").write_text(text, encoding="utf-8")
        if review is not None:
            (self.repo / "planning" / "REVIEW.md").write_text(review, encoding="utf-8")
        _git(self.repo, "add", "-A")
        _git(self.repo, "commit", "-qm", "roadmap and review")

    def test_a_proven_task_without_a_status_line_is_accepted_and_says_so(self) -> None:
        rc, out = self._run(["nostatus:G1.1"], "-MaxTasks", "1")
        self.assertEqual(rc, 0, out)
        self.assertIn("| TASK_COMPLETE | G1.1", out)
        self.assertIn("status line was missing", out)

    def test_an_unproven_task_without_a_status_line_still_fails(self) -> None:
        rc, out = self._run(["silentlie:G1.1"], "-MaxFailures", "1")
        self.assertEqual(rc, 1, out)
        self.assertIn("| FAIL | G1.1 no status line", out)
        self.assertNotIn("TASK_COMPLETE", out)

    def test_an_api_error_stays_an_error_even_with_a_commit(self) -> None:
        before = _git(self.repo, "rev-parse", "HEAD")
        rc, out = self._run(["errorcommit:G1.1"], "-MaxFailures", "1")
        self.assertEqual(rc, 1, out)
        self.assertIn("| ERROR | G1.1", out)
        self.assertEqual(_git(self.repo, "rev-parse", "HEAD"), before)
        self.assertFalse(self._state("halted.json").exists())

    def test_a_task_without_a_status_line_still_meets_the_protected_file_check(self) -> None:
        rc, out = self._run(["protectednostatus:G1.1"], "-MaxFailures", "1")
        self.assertEqual(rc, 1, out)
        self.assertIn("| FAIL | G1.1 protected file: scripts/check.ps1", out)

    def test_a_review_task_is_logged_as_review_and_its_dependents_wait(self) -> None:
        self._use_roadmap(REVIEW_ROADMAP)
        rc, out = self._run(["reviewline:G1.1"], "-MaxFailures", "1")
        self.assertEqual(rc, 0, out)
        self.assertIn("| REVIEW | G1.1", out)
        self.assertNotIn("| TASK_COMPLETE |", out)
        self.assertIn("holding G1.2: waiting for your review of G1.1", out)
        self.assertIn("Nothing left to start", out)
        self.assertEqual(len(self._calls()), 1)

    def test_the_owner_ticking_the_line_releases_the_dependents(self) -> None:
        self._use_roadmap(REVIEW_ROADMAP)
        self._run(["reviewline:G1.1"])
        review = self.repo / "planning" / "REVIEW.md"
        review.write_text(review.read_text(encoding="utf-8").replace("- [ ]", "- [x]"), encoding="utf-8")
        _git(self.repo, "commit", "-qam", "owner reviewed")
        rc, out = self._run(["x", "complete:G1.2"])
        self.assertEqual(rc, 0, out)
        self.assertIn("| TASK_COMPLETE | G1.2", out)

    def test_a_session_that_ticks_its_own_review_line_is_set_aside(self) -> None:
        self._use_roadmap(REVIEW_ROADMAP)
        before = _git(self.repo, "rev-parse", "HEAD")
        rc, out = self._run(["selfapprove:G1.1"], "-MaxFailures", "1")
        self.assertEqual(rc, 1, out)
        self.assertIn("| FAIL | G1.1 ticked a REVIEW.md line", out)
        self.assertEqual(_git(self.repo, "rev-parse", "HEAD"), before)
        self.assertIn("feat(G1.1)", _git(self.repo, "log", "-1", "--format=%s", "loop-failed/G1.1-protected"))

    def test_a_session_that_flips_an_unticked_review_line_is_set_aside(self) -> None:
        self._use_roadmap(REVIEW_ROADMAP, "- [ ] G1.1: look\n")
        rc, out = self._run(["selfapprove:G1.1"], "-MaxFailures", "1")
        self.assertEqual(rc, 1, out)
        self.assertIn("ticked a REVIEW.md line", out)


    # ------------------------------------------------------------ per-repo config and borrowing (L0.4)
    OWN_GATE = 'param([switch]$Full, [switch]$Gpu)\nAdd-Content $env:GATE_LOG "own full=$Full gpu=$Gpu"\nexit [int]$env:FAKE_GATE_RC\n'
    OTHER_GATE = 'param([switch]$Full)\nAdd-Content $env:GATE_LOG "other full=$Full"\nexit [int]$env:FAKE_OTHER_RC\n'
    GPU_ROADMAP = ROADMAP.replace("- [ ] **G1.1** one \u2014 first\n", "- [ ] **G1.1** one \u2014 first\n  GPU: yes\n")
    BORROW_ROADMAP = ROADMAP.replace("- [ ] **G1.1** one \u2014 first\n",
                                     "- [ ] **G1.1** one \u2014 first\n  Files: `a`, `../other/other.txt`\n  Deps: none\n")

    def _configure(self, other_config: dict | None = None, roadmap: str | None = None, **over: object) -> dict:
        """Make this repo a configured one (name OtherLab, roadmap planning/PLAN.md) beside a second repo `other`."""
        other = self.tmp / "other"
        (other / "scripts").mkdir(parents=True)
        (other / "scripts" / "gate.ps1").write_text(self.OTHER_GATE)
        if other_config is not None:
            (other / "scripts" / "loop.config.json").write_text(json.dumps(other_config))
        _git(other, "init", "-q")
        _git(other, "config", "user.name", "t")
        _git(other, "config", "user.email", "t@t")
        _git(other, "add", "-A")
        _git(other, "commit", "-qm", "init")
        (self.repo / "planning" / "ROADMAP.md").rename(self.repo / "planning" / "PLAN.md")
        if roadmap is not None:
            (self.repo / "planning" / "PLAN.md").write_text(roadmap, encoding="utf-8")
        self.roadmap_file = "planning/PLAN.md"
        (self.repo / "scripts" / "gate.ps1").write_text(self.OWN_GATE)
        (self.repo / "scripts" / "p.md").write_text("CONFIG-PROMPT AUTO_STATUS\n")
        config = {"name": "OtherLab", "roadmap": "planning/PLAN.md", "prompt": "scripts/p.md", "protected": ["^nothing/"],
                  "gate": "scripts/gate.ps1", "otherRepo": "../other", "otherGate": "scripts/gate.ps1", **over}
        (self.repo / "scripts" / "loop.config.json").write_text(json.dumps(config))
        _git(self.repo, "add", "-A")
        _git(self.repo, "commit", "-qm", "config")
        return config

    def _gate_log(self) -> list[str]:
        log = self.tmp / "gate.log"
        return log.read_text().splitlines() if log.exists() else []

    def _holder(self, repo: Path, kind: str, seconds: int) -> subprocess.Popen:
        proc = hold_mutex(repo, kind, seconds)
        self.addCleanup(lambda: (proc.kill(), proc.wait()))
        return proc

    def test_a_config_sets_the_state_folder_the_prompt_the_roadmap_and_this_repos_gate(self) -> None:
        self._configure()
        rc, out = self._run(["complete:G1.1"], "-MaxTasks", "1", configured=True)
        self.assertEqual(rc, 0, out)
        self.assertIn("| TASK_COMPLETE | G1.1", out)
        self.assertIn("CONFIG-PROMPT", self._prompts()[0])
        self.assertIn("**G1.1**", self._prompts()[0])
        self.assertIn("G1.1", self._state("usage.csv", "OtherLab").read_text())
        self.assertFalse((self.tmp / "local" / "NpcDemoUnity").exists())
        self.assertNotIn("--add-dir", self._calls()[0], "a task that does not write the other repo is not given it")
        self.assertEqual(self._gate_log(), ["own full=True gpu=False", "own full=True gpu=False"])

    def test_an_explicit_gate_still_wins_over_the_config(self) -> None:
        self._configure()
        rc, out = self._run(["complete:G1.1"], "-MaxTasks", "1", "-Gate", str(self.gate), configured=True)
        self.assertEqual(rc, 0, out)
        self.assertNotIn("own full=True gpu=False", self._gate_log())

    def test_a_borrowing_task_gets_the_other_repo_gated_before_and_after_and_may_write_it(self) -> None:
        self._configure(roadmap=self.BORROW_ROADMAP)
        rc, out = self._run(["othercommit:G1.1"], "-MaxTasks", "1", configured=True)
        self.assertEqual(rc, 0, out)
        self.assertIn("| TASK_COMPLETE | G1.1", out)
        self.assertIn(f"--add-dir {self.tmp / 'other'}", self._calls()[0])
        self.assertEqual(self._gate_log(), ["own full=True gpu=False", "other full=True", "own full=True gpu=False", "other full=True"])
        self.assertIn("feat(G1.1)", _git(self.tmp / "other", "log", "-1", "--format=%s"))
        self._holder(self.tmp / "other", "tree", 1)   # raises when the runner still holds the other repo

    def test_a_borrow_is_refused_while_the_other_loop_runs_and_nothing_is_halted(self) -> None:
        self._configure(roadmap=self.BORROW_ROADMAP)
        self._holder(self.tmp / "other", "tree", 120)
        rc, out = self._run(["complete:G1.2"], "-MaxTasks", "1", configured=True)
        self.assertEqual(rc, 0, out)
        self.assertIn("skipping G1.1: other is in use by its own loop", out)
        self.assertIn("**G1.2**", self._prompts()[0])
        self.assertFalse(self._state("halted.json", "OtherLab").exists())
        self.assertNotIn("other full=True", self._gate_log(), "the other repo is not even gated")

    def _skipped_for_the_night(self, why: str, env: dict[str, str]) -> None:
        rc, out = self._run(["complete:G1.2"], "-MaxTasks", "1", configured=True, env_extra=env)
        self.assertEqual(rc, 0, out)
        self.assertEqual(out.count("| SKIP |"), 1, out)
        self.assertIn(why, out)
        self.assertIn("| TASK_COMPLETE | G1.2", out)
        self.assertIn("**G1.2**", self._prompts()[0])
        self.assertFalse(self._state("halted.json", "OtherLab").exists())

    def test_a_red_gate_in_the_other_repo_skips_its_tasks_but_not_the_night(self) -> None:
        self._configure(roadmap=self.BORROW_ROADMAP)
        self._skipped_for_the_night("its gate is red", {"FAKE_OTHER_RC": "1"})

    def test_a_dirty_tree_in_the_other_repo_skips_its_tasks_but_not_the_night(self) -> None:
        self._configure(roadmap=self.BORROW_ROADMAP)
        (self.tmp / "other" / "mine.txt").write_text("their work")
        self._skipped_for_the_night("its working tree is dirty", {})
        self.assertTrue((self.tmp / "other" / "mine.txt").exists())
        self.assertEqual(_git(self.tmp / "other", "stash", "list"), "")

    def test_without_a_borrow_the_other_repos_tree_head_and_gate_do_not_matter(self) -> None:
        self._configure()
        other = self.tmp / "other"
        (other / "mine.txt").write_text("their work in progress")
        (other / "scripts" / "mine2.txt").write_text("more")
        _git(other, "add", "scripts/mine2.txt")
        _git(other, "commit", "-qm", "their commit")
        rc, out = self._run(["halt:G1.1", "complete:G1.2"], "-MaxTasks", "1", configured=True, env_extra={"FAKE_OTHER_RC": "1"})
        self.assertEqual(rc, 0, out)
        self.assertIn("| HALT | G1.1", out)
        self.assertIn("| TASK_COMPLETE | G1.2", out)
        self.assertEqual(_git(other, "stash", "list"), "", "the other repo must never be stashed")
        self.assertTrue((other / "mine.txt").exists())
        self.assertNotIn("other full=True", self._gate_log())

    def test_a_configs_protected_list_replaces_the_built_in_one(self) -> None:
        self._configure(protected=["^scripts/check\\.ps1$"])
        rc, out = self._run(["protected:G1.1"], "-MaxFailures", "1", configured=True)
        self.assertEqual(rc, 1, out)
        self.assertIn("protected file: scripts/check.ps1", out)
        self.assertIn("loop-failed/G1.1-protected", _git(self.repo, "branch", "--list", "loop-failed/*"))

    def test_a_file_outside_the_configs_protected_list_is_free_to_change(self) -> None:
        self._configure()
        rc, out = self._run(["protected:G1.1"], "-MaxTasks", "1", configured=True)
        self.assertEqual(rc, 0, out)
        self.assertIn("| TASK_COMPLETE | G1.1", out)

    def test_a_commit_to_a_protected_file_of_the_borrowed_repo_fails_the_task(self) -> None:
        self._configure(other_config={"protected": ["^scripts/check\\.ps1$"]}, roadmap=self.BORROW_ROADMAP)
        rc, out = self._run(["otherprotected:G1.1"], "-MaxFailures", "1", configured=True)
        self.assertEqual(rc, 1, out)
        self.assertIn("| FAIL | G1.1 protected file in other: scripts/check.ps1", out)
        self.assertIn("its other commits kept on loop-failed/G1.1-protected", out)
        self.assertIn("feat(G1.1)", _git(self.tmp / "other", "log", "-1", "--format=%s", "loop-failed/G1.1-protected"))
        self.assertNotIn("AssetLab", out)

    def test_a_borrowed_repo_without_a_config_is_guarded_by_the_unity_list(self) -> None:
        self._configure(roadmap=self.BORROW_ROADMAP)
        rc, out = self._run(["otherprotected:G1.1"], "-MaxFailures", "1", configured=True)
        self.assertEqual(rc, 1, out)
        self.assertIn("protected file in other: scripts/check.ps1", out)

    def test_an_ordinary_commit_to_the_borrowed_repo_passes(self) -> None:
        self._configure(other_config={"protected": ["^scripts/check\\.ps1$"]}, roadmap=self.BORROW_ROADMAP)
        rc, out = self._run(["othercommit:G1.1"], "-MaxTasks", "1", configured=True)
        self.assertEqual(rc, 0, out)
        self.assertIn("| TASK_COMPLETE | G1.1", out)

    def test_a_bad_config_stops_before_any_session_and_changes_nothing(self) -> None:
        good = self._configure()
        cases = {"malformed": "{not json", "empty list": json.dumps({**good, "protected": []}),
                 "bad regex": json.dumps({**good, "protected": ["("]}), "list as text": json.dumps({**good, "protected": "x"}),
                 "path as name": json.dumps({**good, "name": "a/b"}), "dots as name": json.dumps({**good, "name": ".."}),
                 "no prompt file": json.dumps({**good, "prompt": "scripts/none.md"}),
                 "no gate file": json.dumps({**good, "gate": "scripts/none.ps1"}),
                 "no other gate": json.dumps({**good, "otherGate": "scripts/none.ps1"}),
                 "no other repo": json.dumps({**good, "otherRepo": "../missing"}),
                 "no roadmap file": json.dumps({**good, "roadmap": "planning/none.md"}),
                 **{f"no {key}": json.dumps({k: v for k, v in good.items() if k != key}) for key in good}}
        for label, text in cases.items():
            with self.subTest(label):
                (self.repo / "scripts" / "loop.config.json").write_text(text)
                rc, out = self._run(["complete:G1.1"], configured=True)
                self.assertEqual(rc, 2, out)
                self.assertIn("loop.config.json", out)
                self.assertFalse((self.tmp / "n.txt").exists(), "no session may start")
                self.assertFalse((self.tmp / "local").exists(), "nothing is created before the config is proven")
                self.assertFalse((self.tmp / "gate.log").exists(), "no gate may run")

    def _gpu_setup(self, holder_pid: int | None) -> None:
        self._configure()
        plan = self.repo / "planning" / "PLAN.md"
        plan.write_text(self.GPU_ROADMAP, encoding="utf-8")
        _git(self.repo, "commit", "-qam", "gpu roadmap")
        if holder_pid is not None:
            lock = self.tmp / "gpu.lock"
            lock.mkdir()
            (lock / "pid").write_text(f"{holder_pid}\n")
            (lock / "owner").write_text("NPCSystem ollama\n")

    def test_a_gpu_task_is_passed_over_while_the_lock_is_held_and_never_halted(self) -> None:
        self._gpu_setup(os.getpid())
        rc, out = self._run(["complete:G1.2"], "-MaxTasks", "1", configured=True)
        self.assertEqual(rc, 0, out)
        self.assertIn("skipping G1.1: GPU busy: NPCSystem ollama", out)
        self.assertIn("**G1.2**", self._prompts()[0])
        self.assertFalse(self._state("halted.json", "OtherLab").exists())
        self.assertTrue((self.tmp / "gpu.lock" / "pid").exists(), "the picker never touches the lock")

    def test_a_dead_holder_frees_the_gpu_task(self) -> None:
        done = subprocess.Popen([sys.executable, "-c", "pass"])
        done.wait()
        self._gpu_setup(done.pid)
        rc, out = self._run(["complete:G1.1"], "-MaxTasks", "1", configured=True)
        self.assertEqual(rc, 0, out)
        self.assertIn("**G1.1**", self._prompts()[0])

    def test_only_a_gpu_task_gets_the_gpu_gate(self) -> None:
        self._gpu_setup(None)
        rc, out = self._run(["complete:G1.1", "complete:G1.2"], "-MaxTasks", "2", configured=True)
        self.assertEqual(rc, 0, out)
        own = [line for line in self._gate_log() if line.startswith("own")]
        self.assertEqual(own, ["own full=True gpu=False", "own full=True gpu=True", "own full=True gpu=False"])

    def test_the_gpu_gate_survives_a_resume(self) -> None:
        self._gpu_setup(None)
        rc, out = self._run(["limit", "complete:G1.1"], "-MaxUsageSleepSec", "1", "-MaxTasks", "1", configured=True)
        self.assertEqual(rc, 0, out)
        self.assertEqual([line for line in self._gate_log() if line.startswith("own")][-1], "own full=True gpu=True")

    def test_a_gpu_task_survives_a_second_launch_resume(self) -> None:
        self._gpu_setup(None)
        self._run(["limit"], "-MaxUsageSleepSec", "90000", "-ResetMarginSec", "86400", configured=True)
        self.assertTrue(self._state("resume.json", "OtherLab").exists())
        rc, out = self._run(["x", "complete:G1.1"], "-MaxTasks", "1", configured=True)
        self.assertEqual(rc, 0, out)
        self.assertEqual(self._gate_log()[-1], "own full=True gpu=True")

    def test_a_timeout_on_a_gpu_task_is_not_remembered_but_counts_as_a_failure(self) -> None:
        self._gpu_setup(None)
        rc, out = self._run(["hang:G1.1", "complete:G1.1"], "-SessionMinutes", "0.15", "-MaxTasks", "1", configured=True)
        self.assertEqual(rc, 0, out)
        self.assertIn("| TIMEOUT | G1.1", out)
        self.assertIn("| TASK_COMPLETE | G1.1", out)
        self.assertFalse(self._state("halted.json", "OtherLab").exists(), "the timeout was probably a wait for the GPU lock")
        (self.tmp / "n.txt").unlink()
        _git(self.repo, "reset", "-q", "--hard", "HEAD~1")
        rc, out = self._run(["hang:G1.1", "hang:G1.1"], "-SessionMinutes", "0.15", "-MaxFailures", "2", configured=True)
        self.assertEqual(rc, 1, out)
        self.assertIn("2 failed sessions in a row", out)

    def test_a_timeout_on_an_ordinary_task_is_still_remembered(self) -> None:
        rc, out = self._run(["hang:G1.1"], "-SessionMinutes", "0.15", "-MaxFailures", "1")
        self.assertEqual(rc, 1, out)
        self.assertTrue(self._state("halted.json").exists())

    def test_without_a_config_no_gate_ever_gets_gpu(self) -> None:
        self._use_roadmap(self.GPU_ROADMAP)
        rc, out = self._run(["complete:G1.1"], "-MaxTasks", "1")   # the fake gate rejects a parameter it does not know
        self.assertEqual(rc, 0, out)
        self.assertIn("| TASK_COMPLETE | G1.1", out)

    def test_a_second_launch_on_the_same_root_is_refused_and_changes_nothing(self) -> None:
        first = subprocess.Popen(self._runner_cmd("fixture", ("-SessionMinutes", "5"), False), env=self._env(["hang:G1.1"]),
                                 stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        try:
            wait_for_file(self.tmp / "n.txt")
            (self.repo / "dirty.txt").write_text("someone's work")
            rc, out = self._run(["complete:G1.1"])
            self.assertEqual(rc, 2, out)
            self.assertIn("already runs", out)
            self.assertEqual(_git(self.repo, "stash", "list"), "", "the live tree must not be stashed")
            self.assertTrue((self.repo / "dirty.txt").exists())
            self.assertEqual(len(self._calls()), 1)
        finally:
            subprocess.run(["taskkill", "/T", "/F", "/PID", str(first.pid)], capture_output=True)
            first.wait()

    def test_a_runner_waits_at_start_up_while_its_checkout_is_borrowed(self) -> None:
        self._holder(self.repo, "tree", 12)
        began = time.time()
        rc, out = self._run(["complete:G1.1"], "-MaxTasks", "1")
        self.assertEqual(rc, 0, out)
        self.assertIn("is borrowed by another loop for one task; waiting", out)
        self.assertGreaterEqual(time.time() - began, 8)

    def test_a_runner_that_is_still_waiting_at_the_stop_time_leaves_without_a_trace(self) -> None:
        self._holder(self.repo, "tree", 60)
        stop = (datetime.datetime.now() + datetime.timedelta(seconds=6)).strftime("%H:%M:%S")
        env = self._env(["complete:G1.1"])
        cmd = self._runner_cmd("fixture", (), False)
        cmd[cmd.index("23:59:59")] = stop
        done = subprocess.run(cmd, env=env, capture_output=True, text=True, timeout=120)
        self.assertEqual(done.returncode, 2, done.stdout)
        self.assertFalse((self.tmp / "local").exists())
        self.assertFalse((self.tmp / "n.txt").exists())

    def _other(self, *args: str) -> str:
        return _git(self.tmp / "other", *args)

    def _assert_other_restored(self, before: str, out: str) -> None:
        """The other repo is back on its old HEAD with a clean tree, and its tree mutex is free."""
        self.assertEqual(self._other("rev-parse", "HEAD"), before, out)
        self.assertEqual(self._other("status", "--porcelain"), "", out)
        self._holder(self.tmp / "other", "tree", 1)

    def test_a_failed_borrowing_task_is_undone_in_both_repos_and_remembered(self) -> None:
        self._configure(roadmap=self.BORROW_ROADMAP)
        before = self._other("rev-parse", "HEAD")
        rc, out = self._run(["otherfail:G1.1"], "-MaxFailures", "1", configured=True)
        self.assertEqual(rc, 1, out)
        self.assertIn("its other commits kept on loop-failed/G1.1", out)
        self._assert_other_restored(before, out)
        self.assertIn("feat(G1.1)", self._other("log", "-1", "--format=%s", "loop-failed/G1.1"))
        stash = self._other("stash", "list")
        self.assertIn("OtherLab", stash)
        self.assertIn("G1.1", stash)
        self.assertIn("G1.1", self._state("halted.json", "OtherLab").read_text(encoding="utf-8-sig"))

    def test_a_completed_task_leaves_the_other_repo_clean_and_keeps_its_green_commits(self) -> None:
        self._configure(roadmap=self.BORROW_ROADMAP)
        rc, out = self._run(["otherdirty:G1.1"], "-MaxTasks", "1", configured=True)
        self.assertEqual(rc, 0, out)
        self.assertIn("feat(G1.1)", self._other("log", "-1", "--format=%s"))
        self.assertEqual(self._other("status", "--porcelain"), "", out)
        self.assertIn("G1.1", self._other("stash", "list"))
        self._holder(self.tmp / "other", "tree", 1)

    def test_a_red_gate_after_a_borrowed_task_fails_it_and_the_night_goes_on(self) -> None:
        self.OTHER_GATE = ('param([switch]$Full)\nAdd-Content $env:GATE_LOG "other full=$Full"\n'
                           'if (Test-Path "$PSScriptRoot\\..\\other.txt") { exit 1 }\nexit 0\n')
        self._configure(roadmap=self.BORROW_ROADMAP)
        before = self._other("rev-parse", "HEAD")
        rc, out = self._run(["othercommit:G1.1", "complete:G1.2"], "-MaxTasks", "1", configured=True)
        self.assertEqual(rc, 0, out)
        self.assertIn("| FAIL | G1.1", out)
        self.assertIn("| TASK_COMPLETE | G1.2", out)
        self._assert_other_restored(before, out)
        self.assertEqual(_git(self.repo, "log", "--format=%s", "-3").count("feat(G1.1)"), 0)
        self.assertIn("feat(G1.1)", _git(self.repo, "log", "-1", "--format=%s", "loop-failed/G1.1"))
        self.assertIn("G1.1", self._state("halted.json", "OtherLab").read_text(encoding="utf-8-sig"))

    def test_a_limit_that_ends_the_run_undoes_a_borrowed_task_and_leaves_no_resume_file(self) -> None:
        self._configure(roadmap=self.BORROW_ROADMAP)
        before = self._other("rev-parse", "HEAD")
        rc, out = self._run(["otherlimit:G1.1"], "-MaxUsageSleepSec", "90000", "-ResetMarginSec", "86400", configured=True)
        self.assertEqual(rc, 0, out)
        self.assertIn("| USAGE | G1.1", out)
        self.assertIn("borrowed task undone", out)
        self._assert_other_restored(before, out)
        self.assertFalse(self._state("resume.json", "OtherLab").exists())
        self.assertFalse(self._state("halted.json", "OtherLab").exists())
        self.assertEqual(_git(self.repo, "status", "--porcelain", "--", ".", ":!planning/LOOP_LOG.md"), "")

    def test_a_borrowed_task_keeps_its_borrow_through_a_wait_inside_the_run(self) -> None:
        self._configure(roadmap=self.BORROW_ROADMAP)
        rc, out = self._run(["limit", "othercommit:G1.1"], "-MaxUsageSleepSec", "1", "-MaxTasks", "1", configured=True)
        self.assertEqual(rc, 0, out)
        self.assertIn("--resume", self._calls()[1])
        self.assertIn("--add-dir", self._calls()[1])
        self.assertFalse(self._state("resume.json", "OtherLab").exists())

    def test_a_resume_file_of_a_borrowing_or_old_format_task_is_discarded_untouched(self) -> None:
        self._configure(roadmap=self.BORROW_ROADMAP)
        head = _git(self.repo, "rev-parse", "HEAD").strip()
        (self.tmp / "other" / "mine.txt").write_text("their work")
        saved = self._state("resume.json", "OtherLab")
        saved.parent.mkdir(parents=True)
        for extra in ({"Borrow": True}, {}):
            saved.write_text(json.dumps({"Id": "G1.1", "Hash": "x", "Session": "s", "Before": head, "Head": head, **extra}))
            rc, out = self._run(["complete:G1.2"], "-MaxTasks", "1", configured=True, env_extra={"FAKE_OTHER_RC": "1"})
            self.assertEqual(rc, 0, out)
            self.assertIn("Discarding the resume file of G1.1", out)
            self.assertFalse(saved.exists())
            self.assertTrue((self.tmp / "other" / "mine.txt").exists())
            self.assertEqual(self._other("stash", "list"), "")
            (self.tmp / "n.txt").unlink()
            _git(self.repo, "reset", "-q", "--hard", head)

    def test_an_other_repo_whose_head_was_rewritten_is_left_untouched_and_the_night_stops(self) -> None:
        self._configure(roadmap=self.BORROW_ROADMAP)
        rc, out = self._run(["otherrewrite:G1.1", "complete:G1.2"], "-MaxTasks", "1", configured=True)
        self.assertEqual(rc, 1, out)
        self.assertIn("UNTOUCHED", out)
        self.assertEqual(out.count("UNTOUCHED"), 1, out.replace("\n", " / "))
        self.assertTrue((self.tmp / "other" / "leftover.txt").exists())
        self.assertEqual(self._other("stash", "list"), "")
        self.assertEqual(self._other("branch", "--list", "loop-failed/*"), "")
        self.assertIn("rewritten", self._other("log", "-1", "--format=%s"))


def wait_for_file(path: Path, seconds: int = 120) -> None:
    for _ in range(seconds * 2):
        if path.exists():
            return
        time.sleep(0.5)
    raise AssertionError(f"{path} never appeared")


FN_HARNESS = r'''
$ast = [Management.Automation.Language.Parser]::ParseFile($env:T_RUNNER, [ref]$null, [ref]$null)
foreach ($fn in $ast.FindAll({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] }, $false)) {
    . ([scriptblock]::Create($fn.Extent.Text))
}
'''


def _harness(body: str, **env: str) -> str:
    """Run `body` in a PowerShell process where run-loop.ps1's functions are loaded; its stdout."""
    with tempfile.TemporaryDirectory() as tmp:
        script = Path(tmp) / "h.ps1"
        script.write_text(FN_HARNESS + body, encoding="utf-8")
        done = subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(script)],
                              env={**os.environ, "T_RUNNER": str(RUNNER), **env}, capture_output=True, text=True, timeout=120)
        return done.stdout.strip() + done.stderr


def hold_mutex(repo: Path, kind: str, seconds: int) -> subprocess.Popen:
    """A process that holds the `kind` mutex of `repo` for `seconds` (what another loop does); returns once it holds it."""
    tmp = tempfile.mkdtemp()
    script = Path(tmp) / "hold.ps1"
    script.write_text(FN_HARNESS + f'$ok = Enter-Mutex (Get-RepoMutexName $env:T_REPO $env:T_KIND)\n"HELD=$ok"\n'
                      f"Start-Sleep -Seconds {seconds}\n", encoding="utf-8")
    proc = subprocess.Popen(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(script)],
                            env={**os.environ, "T_RUNNER": str(RUNNER), "T_REPO": str(repo), "T_KIND": kind},
                            stdout=subprocess.PIPE, text=True)
    if (proc.stdout.readline() or "").strip() != "HELD=True":
        proc.kill()
        raise AssertionError("the holder could not take the mutex")
    return proc


class MutexAndEditorTests(unittest.TestCase):
    """The per-repo mutexes and which Unity process counts as open on a repo."""

    def test_a_mutex_name_ignores_case_slashes_and_a_trailing_slash_and_differs_by_repo_and_kind(self) -> None:
        out = _harness(r'''
$a = Get-RepoMutexName 'C:\Games\NpcDemoUnity' 'tree'
$b = Get-RepoMutexName 'c:/games/npcdemounity/' 'tree'
"$($a -eq $b) $($a -eq (Get-RepoMutexName 'C:\Games\NpcDemoUnity' 'loop')) $($a -eq (Get-RepoMutexName 'C:\Games\NpcDemoUnity2' 'tree'))"
''')
        self.assertEqual(out, "True False False")

    def test_a_held_mutex_is_refused_a_dead_holders_is_taken_and_one_held_here_answers_at_once(self) -> None:
        body = '$ok = Enter-Mutex (Get-RepoMutexName $env:T_REPO "tree"); "ENTER=$ok"\n'
        repo = r"C:\mutex-test\one"
        holder = hold_mutex(Path(repo), "tree", 60)
        try:
            self.assertEqual(_harness(body, T_REPO=repo), "ENTER=False")
            self.assertEqual(_harness(body, T_REPO=repo.upper() + "\\"), "ENTER=False", "spelled differently, the same repo")
            self.assertEqual(_harness(body, T_REPO=r"C:\mutex-test\two"), "ENTER=True")
        finally:
            holder.kill()
            holder.wait()
        self.assertEqual(_harness(body, T_REPO=repo), "ENTER=True", "a killed holder leaves an abandoned mutex: acquired")
        twice = _harness('$n = Get-RepoMutexName $env:T_REPO "tree"; $a = Enter-Mutex $n; $b = Enter-Mutex $n; Exit-Mutex $n; '
                         '"$a $b $(Enter-Mutex $n)"', T_REPO=repo)
        self.assertEqual(twice, "True True True")

    def test_only_a_unity_started_on_exactly_this_project_is_selected(self) -> None:
        # The AssetLab loop must never pick the Unity loop's batch process by a look-alike path.
        out = _harness(r'''
function Fake($id, $line) { [pscustomobject]@{ ProcessId = $id; CommandLine = $line } }
$procs = @(
    (Fake 1 'Unity.exe -batchmode -projectPath "C:\Games\NpcDemoUnity" -runTests'),
    (Fake 2 'Unity.exe -batchmode -projectPath C:\Games\NpcDemoUnity2 -runTests'),
    (Fake 3 'Unity.exe -batchmode -projectPath "C:\Games\NpcDemoUnity\loop-per-repo"'),
    (Fake 4 'Unity.exe -projectpath C:/GAMES/npcdemounity/ -silent-crashes'),
    (Fake 5 'Unity.exe -batchmode -quit -logFile C:\Games\NpcDemoUnity\Logs\x.log'),
    (Fake 6 'Unity.exe --project-path "C:\Games\NpcDemoUnity"'),
    (Fake 7 $null))
"ids=" + ((Select-EditorsOn $procs 'C:\Games\NpcDemoUnity' | ForEach-Object { $_.ProcessId }) -join ',')
''')
        self.assertEqual(out, "ids=1,4,6")


    def test_an_open_editor_stops_the_night_on_the_own_repo_and_on_a_borrowed_one_only(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root, other, bin_dir = Path(tmp) / "root", Path(tmp) / "other", Path(tmp) / "bin"
            for folder in (root, other, bin_dir):
                folder.mkdir()
            exe = bin_dir / "Unity.exe"   # a copy of powershell.exe whose command line names the project
            shutil.copy(Path(os.environ["SystemRoot"]) / "System32" / "WindowsPowerShell" / "v1.0" / "powershell.exe", exe)
            sleeper = Path(tmp) / "sleeper.ps1"
            sleeper.write_text("param($projectPath)\nStart-Sleep 60\n")
            body = "$Root = $env:T_A; $AssetLab = $env:T_B; $Borrowed = ($env:T_BORROWED -eq '1')" + chr(10) + '"CLEAR=$(Clear-StaleLocks)"' + chr(10)
            for project, borrowed, clear in ((root, "0", "False"), (other, "0", "True"), (other, "1", "False")):
                editor = subprocess.Popen([str(exe), "-NoProfile", "-File", str(sleeper), "-projectPath", str(project)])
                try:
                    time.sleep(2)
                    out = _harness(body, T_A=str(root), T_B=str(other), T_BORROWED=borrowed)
                    self.assertEqual(out.splitlines()[-1], f"CLEAR={clear}", f"{project.name} borrowed={borrowed}: {out}")
                finally:
                    editor.kill()
                    editor.wait()


class TwoLoopTests(unittest.TestCase):
    """Two real runner processes on two temp repos at once, each configured with the other as its other repo."""

    def setUp(self) -> None:
        self._tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self._tmp.cleanup)
        self.tmp = Path(self._tmp.name)
        self.roots = {name: self._make_repo(name, other, tasks) for name, other, tasks in
                      (("alpha", "beta", ("A1.1", "A1.2")), ("beta", "alpha", ("B1.1", "B1.2", "B1.3")))}
        self.procs: list[subprocess.Popen] = []
        self.addCleanup(self._kill_all)

    def _kill_all(self) -> None:
        for proc in self.procs:
            subprocess.run(["taskkill", "/T", "/F", "/PID", str(proc.pid)], capture_output=True)
            proc.wait()

    def _make_repo(self, name: str, other: str, tasks: tuple[str, ...]) -> Path:
        repo = self.tmp / name
        (repo / "planning").mkdir(parents=True)
        (repo / "scripts").mkdir()
        lines = "".join(f"- [ ] **{t}** task {t}\n  Files: `a`\n  Deps: none\n" for t in tasks)
        phase = tasks[0][0]
        (repo / "planning" / "ROADMAP.md").write_text(
            f"# Roadmap\n<!-- LOOP:QUEUE start -->\n### Phase {phase}1 - test\n{lines}<!-- LOOP:QUEUE end -->\n", encoding="utf-8")
        (repo / "scripts" / "loop.settings.json").write_text("{}")
        (repo / "scripts" / "p.md").write_text("PROMPT AUTO_STATUS\n")
        (repo / "scripts" / "gate.ps1").write_text(
            'param([switch]$Full, [switch]$Gpu)\nAdd-Content $env:GATE_LOG "gate full=$Full"\nexit 0\n')
        (repo / "scripts" / "loop.config.json").write_text(json.dumps({
            "name": f"Loop-{name}", "roadmap": "planning/ROADMAP.md", "prompt": "scripts/p.md", "protected": ["^nothing/"],
            "gate": "scripts/gate.ps1", "otherRepo": f"../{other}", "otherGate": "scripts/gate.ps1"}))
        _git(repo, "init", "-q")
        _git(repo, "config", "user.name", "t")
        _git(repo, "config", "user.email", "t@t")
        _git(repo, "add", "-A")
        _git(repo, "commit", "-qm", "init")
        return repo

    def _start(self, name: str, actions: list[str], *extra: str, **env: str) -> subprocess.Popen:
        claude = self.tmp / f"claude-{name}.cmd"
        claude.write_text(f'@py -3.14 "{HERE / "fake_claude.py"}" %*\n')
        script = self.tmp / f"script-{name}.txt"
        script.write_text("\n".join(actions))
        full_env = {**os.environ, "FAKE_SCRIPT": str(script), "FAKE_COUNTER": str(self.tmp / f"n-{name}.txt"),
                    "LOCALAPPDATA": str(self.tmp / "local"), "GPU_LOCK_DIR": str(self.tmp / "gpu.lock"),
                    "GATE_LOG": str(self.tmp / f"gate-{name}.log"), "FAKE_GATE_RC": "0", **env}
        proc = subprocess.Popen(
            ["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(RUNNER), "-Root", str(self.roots[name]),
             "-Claude", str(claude), "-StopAt", "23:59:59", *extra], env=full_env, stdout=subprocess.PIPE,
            stderr=subprocess.STDOUT, text=True)
        self.procs.append(proc)
        return proc

    def test_both_loops_finish_their_own_tasks_while_the_others_tree_is_dirty_and_its_head_moves(self) -> None:
        dirty, moved = self.tmp / "alpha.dirty", self.tmp / "beta.signal"
        alpha = self._start("alpha", ["slowwait:A1.1", "complete:A1.2"], FAKE_SIGNAL=str(dirty), FAKE_WAIT_FOR=str(moved))
        beta = self._start("beta", ["complete:B1.1", "touch:B1.2", "complete:B1.3"], FAKE_SIGNAL=str(moved), FAKE_WAIT_FOR=str(dirty))
        out_a, out_b = alpha.communicate(timeout=400)[0], beta.communicate(timeout=400)[0]
        self.assertEqual((alpha.returncode, beta.returncode), (0, 0), out_a + out_b)
        for name, count in (("alpha", 2), ("beta", 3)):
            repo = self.roots[name]
            self.assertEqual(_git(repo, "stash", "list"), "", f"{name} must not have been stashed")
            log = (repo / "planning" / "LOOP_LOG.md").read_text(encoding="utf-8-sig")
            self.assertEqual(log.count("| TASK_COMPLETE |"), count, log)
        self.assertIn("wip.txt", _git(self.roots["alpha"], "ls-files"), "alpha's half-done file was its own to commit")

    def test_a_borrow_is_refused_while_the_other_loop_runs(self) -> None:
        (self.roots["alpha"] / "planning" / "ROADMAP.md").write_text(
            "# Roadmap\n<!-- LOOP:QUEUE start -->\n### Phase A1 - test\n"
            "- [ ] **A1.1** writes beta\n  Files: `../beta/x.txt`\n  Deps: none\n"
            "- [ ] **A1.2** own work\n  Files: `a`\n  Deps: none\n<!-- LOOP:QUEUE end -->\n", encoding="utf-8")
        _git(self.roots["alpha"], "commit", "-qam", "borrowing roadmap")
        beta = self._start("beta", ["hang:B1.1"], "-SessionMinutes", "5")
        wait_for_file(self.tmp / "n-beta.txt")
        alpha = self._start("alpha", ["complete:A1.2"], "-MaxTasks", "1")
        out = alpha.communicate(timeout=300)[0]
        self.assertEqual(alpha.returncode, 0, out)
        self.assertIn("skipping A1.1: beta is in use by its own loop", out)
        self.assertEqual(_git(self.roots["beta"], "stash", "list"), "")
        self.assertIsNone(beta.poll(), "beta's loop must not have been disturbed")


class GateEnvTests(unittest.TestCase):
    """Invoke-Gates, loaded alone from run-loop.ps1, with a fake gate and a fake AssetLab suite that log their env."""

    HARNESS = r'''
param($Runner, $Gate, $AssetLab, $WithLab)
$ast = [Management.Automation.Language.Parser]::ParseFile($Runner, [ref]$null, [ref]$null)
foreach ($fn in $ast.FindAll({ param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] }, $false)) {
    . ([scriptblock]::Create($fn.Extent.Text))
}
$env:AL_REQUIRE_BLENDER = 'keep'
Remove-Item Env:AL_REQUIRE_GPU -ErrorAction SilentlyContinue
$verdict = Invoke-Gates ($WithLab -eq '1')
"RESULT $verdict|$env:AL_REQUIRE_BLENDER|$env:AL_REQUIRE_GPU"
'''

    def _invoke(self, lab_fails: bool, with_lab: bool = True) -> tuple[str, list[str]]:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_dir = Path(tmp)
            log = tmp_dir / "env.log"
            lab = tmp_dir / "AssetLab"
            (lab / ".git").mkdir(parents=True)
            (lab / "test_env.py").write_text(
                "import os, unittest\n"
                "class T(unittest.TestCase):\n"
                "    def test_env(self):\n"
                "        with open(os.environ['ENV_LOG'], 'a') as f:\n"
                "            f.write('lab:%s:%s\\n' % (os.environ.get('AL_REQUIRE_BLENDER'), os.environ.get('AL_REQUIRE_GPU')))\n"
                "        self.assertFalse(os.environ.get('LAB_FAILS'))\n", encoding="utf-8")
            gate = tmp_dir / "gate.ps1"
            gate.write_text("param([switch]$Full)\n"
                            "Add-Content $env:ENV_LOG \"gate:${env:AL_REQUIRE_BLENDER}:${env:AL_REQUIRE_GPU}:full=$Full\"\nexit 0\n")
            harness = tmp_dir / "harness.ps1"
            harness.write_text(self.HARNESS, encoding="utf-8")
            env = {**os.environ, "ENV_LOG": str(log), "LAB_FAILS": "1" if lab_fails else ""}
            done = subprocess.run(
                ["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(harness), "-Runner", str(RUNNER),
                 "-Gate", str(gate), "-AssetLab", str(lab), "-WithLab", "1" if with_lab else "0"],
                env=env, capture_output=True, text=True, timeout=120)
            result = next((ln[len("RESULT "):] for ln in done.stdout.splitlines() if ln.startswith("RESULT ")), "")
            self.assertTrue(result, done.stdout + done.stderr)
            return result, log.read_text().split()

    def test_the_assetlab_suite_alone_requires_blender_and_gpu_and_the_env_is_put_back(self) -> None:
        result, seen = self._invoke(lab_fails=False)
        self.assertEqual(seen, ["gate:keep::full=True", "lab:1:1"])
        self.assertEqual(result, "green|keep|")

    def test_the_env_is_put_back_when_the_suite_fails(self) -> None:
        result, seen = self._invoke(lab_fails=True)
        self.assertEqual(seen, ["gate:keep::full=True", "lab:1:1"])
        self.assertEqual(result, "RED (AssetLab)|keep|")

    def test_without_an_assetlab_change_its_suite_does_not_run(self) -> None:
        result, seen = self._invoke(lab_fails=True, with_lab=False)
        self.assertEqual((result, seen), ("green|keep|", ["gate:keep::full=True"]))


class GateModeTests(unittest.TestCase):
    """Which test modes check.ps1 runs, with fake `py` and `unity` commands (D-031)."""

    EMPTY_RUN = '{"status":"completed","summary":{"total":0,"passed":0,"failed":0},"results":[]}'
    GREEN_RUN = '{"status":"completed","summary":{"total":3,"passed":3,"failed":0},"results":[]}'
    FAILED_RUN = ('{"status":"completed","summary":{"total":1,"passed":0,"failed":1},'
                  '"results":[{"fullName":"Live.Probe","message":"no reply"}]}')

    def _modes(self, *args: str) -> tuple[list[str], str]:
        """The modes of the plain (no category) test runs."""
        code, calls, out = self._gate(*args)
        self.assertEqual(code, 0, out)
        return [self._mode(call) for call in calls if not self._category(call)], out

    @staticmethod
    def _mode(call: str) -> str:
        return call.split("--mode ")[1].split()[0]

    @staticmethod
    def _category(call: str) -> bool:
        return "-testCategory" in call or "--filter-type Category" in call

    def _gate(self, *args: str, open_editor_status: str = "", unity_rc: int = 0,
              slow_total: int = 3) -> tuple[int, list[str], str]:
        """The gate's exit code, its `unity` test calls and its output. A status JSON means the Editor is open.
        A batch run selecting the Slow category writes a report holding `slow_total` tests."""
        with tempfile.TemporaryDirectory() as tmp:
            repo, bin_dir, log = Path(tmp) / "repo", Path(tmp) / "bin", Path(tmp) / "unity.log"
            for folder in (repo / "scripts", bin_dir):
                folder.mkdir(parents=True)
            for name in ("check.ps1", "unity_lock.ps1"):
                shutil.copy(HERE / name, repo / "scripts")
            _git(repo, "init", "-q")
            (bin_dir / "py.cmd").write_text("@exit /b 0\n")
            (bin_dir / "unity.cmd").write_text(f'@echo %*>> "{log}"\n@if "%3"=="status" echo {open_editor_status}\n'
                                               f'@if "%3"=="status" exit /b 0\n@if "%1"=="recompile" exit /b 0\n'
                                               f'@echo %* | findstr /c:"-testCategory Slow" >nul && '
                                               f'echo ^<test-run total="{slow_total}" /^> > "{repo / "Logs" / "gate" / "slow.xml"}"\n'
                                               f'@exit /b {unity_rc}\n')
            with contextlib.ExitStack() as editor:
                if open_editor_status:  # an open Editor holds its lockfile (an unheld one is stale: unity_lock.ps1)
                    (repo / "Temp").mkdir()
                    editor.enter_context(open(repo / "Temp" / "UnityLockfile", "w"))
                done = subprocess.run(
                    ["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(repo / "scripts" / "check.ps1"), *args],
                    env={**os.environ, "PATH": f"{bin_dir}{os.pathsep}{os.environ['PATH']}"},
                    capture_output=True, text=True, timeout=120)
            calls = [line for line in log.read_text().splitlines() if "--mode " in line]
            return done.returncode, calls, done.stdout + done.stderr

    def test_the_default_run_is_editmode_only_and_says_so(self) -> None:
        for args in ((), ("-Fast",)):
            with self.subTest(args=args):
                modes, out = self._modes(*args)
                self.assertEqual(modes, ["EditMode"])
                self.assertIn("a commit needs -Full", out)

    def test_full_runs_both_modes(self) -> None:
        for args in (("-Full",), ("-Full", "-Fast")):
            with self.subTest(args=args):
                modes, out = self._modes(*args)
                self.assertEqual(modes, ["EditMode", "PlayMode"])
                self.assertNotIn("a commit needs -Full", out)

    def test_live_runs_the_live_category_in_both_modes(self) -> None:
        # Regression, 2026-12-08: batch -Live ran EditMode only, so a PlayMode live test (G6.2) never ran.
        for args, suites in ((("-Live",), ["EditMode"]), (("-Full", "-Live"), ["EditMode", "PlayMode"])):
            with self.subTest(args=args):
                code, calls, out = self._gate(*args)
                self.assertEqual(code, 0, out)
                live = [call for call in calls if "-testCategory Live" in call]
                self.assertEqual([self._mode(call) for call in calls if not self._category(call)], suites)
                self.assertEqual([self._mode(call) for call in live], ["EditMode", "PlayMode"])
                self.assertIn("live.xml", live[0])
                self.assertIn("live_playmode.xml", live[1])

    def test_full_adds_the_slow_editmode_tests_and_the_default_run_leaves_them_out(self) -> None:
        for args, expected in (((), []), (("-Full",), ["EditMode"])):
            with self.subTest(args=args):
                code, calls, out = self._gate(*args)
                self.assertEqual(code, 0, out)
                slow = [call for call in calls if "-testCategory Slow" in call]
                self.assertEqual([self._mode(call) for call in slow], expected)
                if slow:
                    self.assertIn("slow.xml", slow[0])
                    self.assertIn("Slow EditMode: 3 test(s) ran", out)

    def test_full_is_red_when_no_slow_test_runs(self) -> None:
        # The Slow tests run only under -Full: if they all vanished (category renamed, tests deleted), the gate says so.
        code, _, out = self._gate("-Full", slow_total=0)
        self.assertEqual(code, 1, out)
        self.assertIn("Slow EditMode tests (batch) (exit 15)", out)

    def test_full_in_an_open_editor_runs_the_slow_category_and_needs_at_least_one(self) -> None:
        code, calls, out = self._gate("-Full", open_editor_status=self.GREEN_RUN)
        self.assertEqual(code, 0, out)
        slow = [call for call in calls if "--filter Slow --filter-type Category" in call]
        self.assertEqual([self._mode(call) for call in slow], ["editor"])
        self.assertIn("--include-explicit true", slow[0])
        code, _, out = self._gate("-Full", open_editor_status=self.EMPTY_RUN)
        self.assertEqual(code, 1, out)
        self.assertIn("Slow EditMode tests (open Editor) (exit 15)", out)

    def test_a_failing_batch_live_run_is_red(self) -> None:
        code, _, out = self._gate("-Live", unity_rc=8)
        self.assertEqual(code, 1, out)
        self.assertIn("Live EditMode tests (batch) (exit 8)", out)
        self.assertIn("Live PlayMode tests (batch) (exit 8)", out)

    def test_live_in_an_open_editor_runs_both_modes_and_an_empty_selection_is_green(self) -> None:
        code, calls, out = self._gate("-Live", open_editor_status=self.EMPTY_RUN)
        self.assertEqual(code, 0, out)
        live = [call for call in calls if "--filter Live --filter-type Category" in call]
        self.assertEqual([self._mode(call) for call in live], ["editor", "playmode"])
        for call in live:
            self.assertIn("--include-explicit true", call)
            self.assertIn("--async-tests true", call)   # a synchronous run fails when no test matches
        self.assertEqual([self._mode(call) for call in calls if call not in live], ["editor"])

    def test_a_failing_live_test_in_an_open_editor_is_red(self) -> None:
        code, _, out = self._gate("-Live", open_editor_status=self.FAILED_RUN)
        self.assertEqual(code, 1, out)
        self.assertIn("FAIL Live.Probe: no reply", out)

    def test_a_run_that_cannot_start_in_an_open_editor_is_red(self) -> None:
        # The status still holds the previous run, which may be green.
        code, _, out = self._gate("-Live", open_editor_status=self.EMPTY_RUN, unity_rc=3)
        self.assertEqual(code, 1, out)
        self.assertIn("Live PlayMode tests (open Editor) (exit 3)", out)

    def test_engine_upgrade_exits_with_the_gates_code(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            scripts = Path(tmp) / "repo" / "scripts"
            scripts.mkdir(parents=True)
            shutil.copy(HERE / "engine-upgrade.ps1", scripts)
            (scripts / "_engine.ps1").write_text(
                "$RepoRoot = Split-Path $PSScriptRoot -Parent\n$ReleaseWt = Join-Path $RepoRoot 'none'\n$EngineRepo = $RepoRoot\n"
                "function Get-EngineTag { 'engine-v0.1.0' }\nfunction Get-TagSha([string]$tag) { 'abc' }\n")
            for name in ("engine-up.ps1", "gen-api.ps1"):
                (scripts / name).write_text("")
            for gate_rc in (0, 1):
                with self.subTest(gate_rc=gate_rc):
                    (scripts / "check.ps1").write_text(f"param([switch]$Full)\nif (-not $Full) {{ exit 99 }}\nexit {gate_rc}\n")
                    done = subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File",
                                           str(scripts / "engine-upgrade.ps1"), "0.2.0"], capture_output=True, text=True, timeout=120)
                    self.assertEqual(done.returncode, gate_rc, done.stdout + done.stderr)

    def test_whoever_proves_a_commit_asks_for_the_full_gate(self) -> None:
        root = HERE.parent
        self.assertIn("scripts/check.ps1 -Full", (HERE / "loop_prompt.md").read_text(encoding="utf-8"))
        self.assertIn('check.ps1" -Full', (HERE / "engine-upgrade.ps1").read_text(encoding="utf-8"))
        self.assertIn("scripts/check.ps1 -Full", (root / "CLAUDE.md").read_text(encoding="utf-8"))
        self.assertIn("scripts\\check.ps1 -Full", (root / ".claude" / "commands" / "demo-next.md").read_text(encoding="utf-8"))


class GateRenderTests(unittest.TestCase):
    """check.ps1 with fake `py` and `unity` commands: the fake `unity` re-renders every review image."""

    def test_the_gate_puts_back_only_the_committed_renders_it_rewrote(self) -> None:
        # Regression, 2026-12-07: G7.2a's render test rewrote its committed PNGs in G7.3a's gate, and the dirty tree
        # stopped the loop.
        with tempfile.TemporaryDirectory() as tmp:
            repo, bin_dir = Path(tmp) / "repo", Path(tmp) / "bin"
            review = repo / "docs" / "review"
            for folder in (review, repo / "scripts", bin_dir):
                folder.mkdir(parents=True)
            for name in ("check.ps1", "unity_lock.ps1"):
                shutil.copy(HERE / name, repo / "scripts")
            (repo / ".gitignore").write_text("Logs/\n")
            for name in ("committed.png", "edited.png"):
                (review / name).write_bytes(b"old")
            _git(repo, "init", "-q")
            _git(repo, "add", "-A")
            _git(repo, "-c", "user.name=t", "-c", "user.email=t@t", "commit", "-qm", "init")
            (review / "edited.png").write_bytes(b"changed before the gate")
            (bin_dir / "py.cmd").write_text("@exit /b 0\n")
            renders = "".join(f'@echo rendered> "{review / n}"\n' for n in ("committed.png", "edited.png", "new.png"))
            (bin_dir / "unity.cmd").write_text(renders + "@exit /b 0\n")
            done = subprocess.run(
                ["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(repo / "scripts" / "check.ps1")],
                env={**os.environ, "PATH": f"{bin_dir}{os.pathsep}{os.environ['PATH']}"},
                capture_output=True, text=True, timeout=120)
            self.assertEqual(done.returncode, 0, done.stdout + done.stderr)
            self.assertEqual((review / "committed.png").read_bytes(), b"old")
            self.assertIn(b"rendered", (review / "edited.png").read_bytes())
            self.assertTrue((review / "new.png").exists())


if __name__ == "__main__":
    unittest.main()
