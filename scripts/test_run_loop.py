"""Tests for run-loop.ps1 with a fake `claude` (fake_claude.py) and a fake gate, in a throwaway git repo.

Run: py -3.12 -m unittest scripts/test_run_loop.py   (scripts/check.ps1 runs it when a loop script changed, D-020)
"""
from __future__ import annotations

import json
import os
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
RUNNER = HERE / "run-loop.ps1"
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

    def _calls(self) -> list[str]:
        return (self.tmp / "n.txt.args").read_text().splitlines()

    def _prompts(self) -> list[str]:
        return (self.tmp / "n.txt.stdin").read_bytes().decode("utf-8").split("\n=====\n")[:-1]

    def _state(self, name: str) -> Path:
        return self.tmp / "local" / "NpcDemoUnity" / "loop" / name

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
    FAILED_RUN = ('{"status":"completed","summary":{"total":1,"passed":0,"failed":1},'
                  '"results":[{"fullName":"Live.Probe","message":"no reply"}]}')

    def _modes(self, *args: str) -> tuple[list[str], str]:
        code, calls, out = self._gate(*args)
        self.assertEqual(code, 0, out)
        return [self._mode(call) for call in calls], out

    @staticmethod
    def _mode(call: str) -> str:
        return call.split("--mode ")[1].split()[0]

    def _gate(self, *args: str, open_editor_status: str = "", unity_rc: int = 0) -> tuple[int, list[str], str]:
        """The gate's exit code, its `unity` test calls and its output. A status JSON means the Editor is open."""
        with tempfile.TemporaryDirectory() as tmp:
            repo, bin_dir, log = Path(tmp) / "repo", Path(tmp) / "bin", Path(tmp) / "unity.log"
            for folder in (repo / "scripts", bin_dir):
                folder.mkdir(parents=True)
            shutil.copy(HERE / "check.ps1", repo / "scripts")
            _git(repo, "init", "-q")
            (bin_dir / "py.cmd").write_text("@exit /b 0\n")
            (bin_dir / "unity.cmd").write_text(f'@echo %*>> "{log}"\n@if "%3"=="status" echo {open_editor_status}\n'
                                               f'@if "%3"=="status" exit /b 0\n@if "%1"=="recompile" exit /b 0\n@exit /b {unity_rc}\n')
            if open_editor_status:
                (repo / "Temp").mkdir()
                (repo / "Temp" / "UnityLockfile").write_text("")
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
                self.assertEqual([self._mode(call) for call in calls if call not in live], suites)
                self.assertEqual([self._mode(call) for call in live], ["EditMode", "PlayMode"])
                self.assertIn("live.xml", live[0])
                self.assertIn("live_playmode.xml", live[1])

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
            shutil.copy(HERE / "check.ps1", repo / "scripts")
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
