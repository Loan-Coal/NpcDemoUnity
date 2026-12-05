"""Stand-in for `claude -p` in scripts/test_run_loop.py: replays one scripted action per call.

FAKE_SCRIPT holds one action per line; FAKE_COUNTER counts calls. Actions:
  complete:<id>   tick <id> in planning/ROADMAP.md, commit "feat(<id>): ...", report TASK_COMPLETE <id>
  lie:<id>        report TASK_COMPLETE <id> without committing
  halt:<id>       leave a dirty file, report HALT <id> <reason>
  hang            sleep (the runner must kill the session)
  limit           print the CLI's session-limit message, no status line
  empty           report HALT no ready auto task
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
    actions = Path(os.environ["FAKE_SCRIPT"]).read_text().split()
    action = actions[n] if n < len(actions) else "empty"
    kind, _, task = action.partition(":")
    print(json.dumps({"type": "system", "subtype": "init"}), flush=True)
    if task:
        print(json.dumps({"type": "assistant", "text": f"AUTO_TASK: {task}"}), flush=True)
    if kind == "complete":
        roadmap = Path("planning/ROADMAP.md")
        roadmap.write_text(roadmap.read_text().replace(f"- [ ] **{task}**", f"- [x] **{task}**"))
        subprocess.run(["git", "commit", "-qam", f"feat({task}): done"], check=True)
        _result(f"Done.\nAUTO_STATUS: TASK_COMPLETE {task}")
    elif kind == "lie":
        _result(f"AUTO_STATUS: TASK_COMPLETE {task}")
    elif kind == "halt":
        Path("leftover.txt").write_text("half done")
        _result(f"AUTO_STATUS: HALT {task} decision needed: D-099")
    elif kind == "hang":
        time.sleep(600)
    elif kind == "limit":
        _result("You've hit your session limit · resets 11:59pm (Europe/Budapest)")
    else:
        _result("AUTO_STATUS: HALT no ready auto task")
    return 0


if __name__ == "__main__":
    sys.exit(main())
