"""Stop hook for loop sessions (D-023): a session may not end without its `AUTO_STATUS:` line.

Registered in scripts/loop.settings.json only, so interactive sessions are not affected. Claude Code sends the Stop
event as JSON on stdin; this hook answers `{"decision": "block", "reason": ...}` on stdout (exit 0) when the final
assistant message has no status line, which makes the session continue and add it.

Bounded: when `stop_hook_active` is true the session is already continuing because of a Stop hook, so it may stop.
A session is therefore held back once, never in a loop. Input that cannot be read lets the session stop, with the
reason on stderr: a broken hook must not trap a night's session.

The rule is the runner's (run-loop.ps1, Read-Outcome): one of the last TAIL_LINES non-empty lines holds STATUS_PATTERN.
"""
from __future__ import annotations

import json
import re
import sys

STATUS_PATTERN = r"AUTO_STATUS:\s*(TASK_COMPLETE|HALT)\b"
TAIL_LINES = 5
HOOK_NAME = "loop_stop_hook"
BLOCK_REASON = (
    "Your final message has no status line. Repeat your result in a line or two, then end the message with exactly "
    "one line of its own, plain text, nothing after it: `AUTO_STATUS: TASK_COMPLETE` or `AUTO_STATUS: HALT <reason>`."
)


def has_status_line(message: str) -> bool:
    """True when one of the last TAIL_LINES non-empty lines of `message` carries a valid status."""
    tail = [line for line in message.splitlines() if line.strip()][-TAIL_LINES:]
    return any(re.search(STATUS_PATTERN, line) for line in tail)


def decide(raw: str) -> tuple[str, str]:
    """The (stdout, stderr) for one Stop event. Both empty means: let the session stop."""
    try:
        event = json.loads(raw)
    except json.JSONDecodeError as err:
        return "", f"{HOOK_NAME}: stdin is not JSON ({err}); letting the session stop"
    if not isinstance(event, dict) or not isinstance(event.get("last_assistant_message"), str):
        return "", f"{HOOK_NAME}: no last_assistant_message in the Stop event; letting the session stop"
    if event.get("stop_hook_active") or has_status_line(event["last_assistant_message"]):
        return "", ""
    return json.dumps({"decision": "block", "reason": BLOCK_REASON}), ""


def main() -> int:
    """CLI entry point: always exit 0; the decision is in the JSON."""
    out, err = decide(sys.stdin.buffer.read().decode("utf-8", errors="replace"))
    if out:
        print(out)
    if err:
        print(err, file=sys.stderr)
    return 0


if __name__ == "__main__":
    sys.exit(main())
