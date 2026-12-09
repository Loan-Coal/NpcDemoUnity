"""Stand-in for `claude -p` in scripts/test_run_loop.py: replays one scripted action per call.

FAKE_SCRIPT holds one action per line; FAKE_COUNTER counts calls. Actions:
  complete:<id>   tick <id> in planning/ROADMAP.md, commit "feat(<id>): ...", report TASK_COMPLETE <id>
  lie:<id>        report TASK_COMPLETE <id> without committing
  halt:<id>       leave a dirty file, report HALT <id> <reason>
  hang            sleep (the runner must kill the session)
  limit           leave a dirty file, print the CLI's session-limit message, no status line
  protected:<id>  like complete, but the commit also edits scripts/check.ps1
  partial:<id>    commit and tick, then report HALT
  lost            what `--resume` prints for a session that no longer exists (exit 1)
  apierror        an error result with no status line
  nostatus:<id>   like complete, but the final message has no AUTO_STATUS line
  protectednostatus:<id>  like protected, with no AUTO_STATUS line
  silentlie:<id>  no commit and no AUTO_STATUS line
  errorcommit:<id>  like complete, but the result is an API error with no status line
  reviewline:<id> like complete, and the commit adds the unticked line `- [ ] <id>: look` to planning/REVIEW.md
  selfapprove:<id>  like complete, and the commit ticks <id>'s line in planning/REVIEW.md (adds it ticked if absent)
  othercommit:<id>  like complete, and a commit in the other repo (FAKE_OTHER_REPO) adds other.txt
  otherprotected:<id>  like othercommit, but the other repo's commit edits scripts/check.ps1
  otherdirty:<id>   like othercommit, and an uncommitted file is left in the other repo
  otherfail:<id>    a commit and an uncommitted file in the other repo, then HALT (the task did not complete)
  otherlimit:<id>   a commit and an uncommitted file in the other repo, then the session-limit message
  otherrewrite:<id> rewrites the other repo's HEAD (amend), leaves an uncommitted file there, then HALT
Each call appends its arguments to FAKE_COUNTER.args, its stdin to FAKE_COUNTER.stdin and its auto-memory switch to
FAKE_COUNTER.memory.
  slowwait:<id>   leave a dirty file, create FAKE_SIGNAL, wait for the file FAKE_WAIT_FOR, then like complete
  touch:<id>      wait for the file FAKE_WAIT_FOR (when set), like complete, then create FAKE_SIGNAL
FAKE_ROADMAP names another roadmap file to tick; FAKE_OTHER_REPO is the other repo of the othercommit actions.
"""
from __future__ import annotations

import json
import os
import subprocess
import sys
import time
from pathlib import Path


def _result(text: str) -> None:
    print(json.dumps({"type": "result", "subtype": "success", "is_error": False, "result": text,
                      "permission_denials": []}), flush=True)


OTHER_ONLY = ("otherfail", "otherlimit", "otherrewrite")
COMMITTING = ("complete", "protected", "partial", "nostatus", "protectednostatus", "errorcommit", "reviewline",
              "selfapprove", "othercommit", "otherprotected", "otherdirty", "slowwait", "touch")
REVIEW = Path("planning/REVIEW.md")


def _edit_review(kind: str, task: str) -> None:
    """reviewline adds an unticked line; selfapprove ticks the id's line (adding it ticked when absent)."""
    text = REVIEW.read_text(encoding="utf-8") if REVIEW.exists() else ""
    unticked, ticked = f"- [ ] {task}: look", f"- [x] {task}: look"
    if kind == "reviewline":
        text = f"{text}{unticked}\n"
    else:
        text = text.replace(unticked, ticked) if unticked in text else f"{text}{ticked}\n"
    REVIEW.write_text(text, encoding="utf-8", newline="\n")


def _commit_other(kind: str, task: str) -> None:
    """A commit in the other repo, the way a session working in both trees makes one."""
    repo = Path(os.environ["FAKE_OTHER_REPO"])
    name = "scripts/check.ps1" if kind == "otherprotected" else "other.txt"
    (repo / name).parent.mkdir(parents=True, exist_ok=True)
    (repo / name).write_text("changed", encoding="utf-8")
    subprocess.run(["git", "-C", str(repo), "add", "-A"], check=True)
    subprocess.run(["git", "-C", str(repo), "commit", "-qm", f"feat({task}): other repo"], check=True)


def _dirty_other() -> None:
    (Path(os.environ["FAKE_OTHER_REPO"]) / "leftover.txt").write_text("half done", encoding="utf-8")


def _wait_for(name: str) -> None:
    path = os.environ.get(name)
    deadline = time.time() + 120
    while path and not Path(path).exists() and time.time() < deadline:
        time.sleep(0.3)


def _signal() -> None:
    if os.environ.get("FAKE_SIGNAL"):
        Path(os.environ["FAKE_SIGNAL"]).write_text("go")


def _finish(kind: str) -> None:
    if kind == "partial":
        _result("AUTO_STATUS: HALT gate red")
    elif kind == "errorcommit":
        print(json.dumps({"type": "result", "subtype": "success", "is_error": True, "result": "API Error: 500"}))
    elif kind in ("nostatus", "protectednostatus"):
        _result("Done.")
    else:
        _result("Done.\nAUTO_STATUS: TASK_COMPLETE")


def main() -> int:
    if "--version" in sys.argv[1:]:  # the runner's launch preflight; not a session, so it is not counted
        print("0.0.0 (fake)", flush=True)
        return 0
    counter = Path(os.environ["FAKE_COUNTER"])
    n = int(counter.read_text()) if counter.exists() else 0
    counter.write_text(str(n + 1))
    with Path(os.environ["FAKE_COUNTER"] + ".args").open("a") as log:
        log.write(" ".join(sys.argv[1:]) + "\n")
    with Path(os.environ["FAKE_COUNTER"] + ".stdin").open("ab") as log:
        log.write(sys.stdin.buffer.read() + b"\n=====\n")
    with Path(os.environ["FAKE_COUNTER"] + ".memory").open("a") as log:
        print(os.environ.get("CLAUDE_CODE_DISABLE_AUTO_MEMORY", "unset"), file=log)
    actions = Path(os.environ["FAKE_SCRIPT"]).read_text().split()
    action = actions[n] if n < len(actions) else "apierror"
    kind, _, task = action.partition(":")
    print(json.dumps({"type": "system", "subtype": "init"}), flush=True)
    print(json.dumps({"type": "assistant", "message": {"id": "m1", "usage": {"input_tokens": 7}}}), flush=True)
    if kind in COMMITTING:
        if kind in ("protected", "protectednostatus"):
            Path("scripts/check.ps1").write_text("exit 0")
        if kind in ("reviewline", "selfapprove"):
            _edit_review(kind, task)
        if kind in ("othercommit", "otherprotected", "otherdirty"):
            _commit_other(kind, task)
        if kind == "otherdirty":
            _dirty_other()
        if kind == "slowwait":
            Path("wip.txt").write_text("half done")
            _signal()
            _wait_for("FAKE_WAIT_FOR")
        if kind == "touch":
            _wait_for("FAKE_WAIT_FOR")
        roadmap = Path(os.environ.get("FAKE_ROADMAP", "planning/ROADMAP.md"))
        roadmap.write_text(roadmap.read_text(encoding="utf-8").replace(f"- [ ] **{task}**", f"- [x] **{task}**"), encoding="utf-8")
        subprocess.run(["git", "add", "-A", "--", ".", ":!planning/LOOP_LOG.md"], check=True)
        subprocess.run(["git", "commit", "-qm", f"feat({task}): done"], check=True)
        _finish(kind)
        if kind == "touch":
            _signal()
    elif kind in OTHER_ONLY:
        if kind == "otherrewrite":
            subprocess.run(["git", "-C", os.environ["FAKE_OTHER_REPO"], "commit", "--amend", "--allow-empty", "-qm", "rewritten"], check=True)
        else:
            _commit_other("othercommit", task)
        _dirty_other()
        Path("wip.txt").write_text("half done")
        _result("AUTO_STATUS: HALT gave up" if kind != "otherlimit"
                else "You've hit your session limit · resets 11:59pm (Europe/Budapest)")
    elif kind == "silentlie":
        _result("Done.")
    elif kind == "lie":
        _result("AUTO_STATUS: TASK_COMPLETE")
    elif kind == "halt":
        Path("leftover.txt").write_text("half done")
        _result(f"AUTO_STATUS: HALT decision needed: D-099")
    elif kind == "hang":
        time.sleep(600)
    elif kind == "limit":
        Path("wip.txt").write_text("half done")
        _result("You've hit your session limit · resets 11:59pm (Europe/Budapest)")
    elif kind == "lost":
        print("No conversation found with session ID: x", file=sys.stderr, flush=True)
        return 1
    else:
        print(json.dumps({"type": "result", "subtype": "success", "is_error": True, "result": "API Error: 500"}))
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
