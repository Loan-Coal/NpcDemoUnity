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
Each call appends its arguments to FAKE_COUNTER.args, its stdin to FAKE_COUNTER.stdin and its auto-memory switch to
FAKE_COUNTER.memory.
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
    if kind in ("complete", "protected", "partial"):
        if kind == "protected":
            Path("scripts/check.ps1").write_text("exit 0")
        roadmap = Path("planning/ROADMAP.md")
        roadmap.write_text(roadmap.read_text(encoding="utf-8").replace(f"- [ ] **{task}**", f"- [x] **{task}**"), encoding="utf-8")
        subprocess.run(["git", "add", "-A", "--", ".", ":!planning/LOOP_LOG.md"], check=True)
        subprocess.run(["git", "commit", "-qm", f"feat({task}): done"], check=True)
        _result("AUTO_STATUS: HALT gate red" if kind == "partial" else "Done.\nAUTO_STATUS: TASK_COMPLETE")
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
