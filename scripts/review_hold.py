"""Tasks the loop must not start while the owner has not reviewed what they or their ancestors rendered (D-023).

A task whose Done-when names `docs/review/` leaves stills for the owner and a line `- [ ] <id>: ... docs/review/<id>/` in
planning/REVIEW.md. Only the owner ticks that line. Held (not started):
  1. an open task of that kind whose own line is still open (it ran, was unticked later, and awaits the review);
  2. every open task that depends, directly or not, on such a task unless all its REVIEW.md lines are ticked.
     A missing line is "not approved". A review task that never ran has no line yet: rule 1 leaves it startable.
The id must match exactly (A6.8 never matches A6.8a).

  --roadmap FILE --halted FILE --out FILE
      writes FILE: the real halted file plus one entry per held task (with its current hash), for `roadmap_task.py
      --next --halted FILE`; the real halted file is never written. Prints {"held": [{id, why}], "review": [ids]},
      "review" being every task whose Done-when names docs/review/.
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path

from check_roadmap import DEFAULT_PATH, Task, closure, fenced_lines, parse_tasks
from roadmap_task import task_hash

REVIEW_DIR = "docs/review/"
REVIEW_FILE = Path("planning") / "REVIEW.md"
REVIEW_LINE_RE = re.compile(r"^- \[(?P<mark>[ xX])\] (?P<id>[^\s:]+):(?P<rest>.*)$")
FIELD_RE = re.compile(r"^\s+[A-Z][A-Za-z -]*:(\s|$)")


def names_review(task: Task) -> bool:
    """True when the task's Done-when (all of its lines) names the review folder."""
    inside = False
    for line in task.block.splitlines():
        if line.lstrip().startswith("Done when:"):
            inside = True
        elif FIELD_RE.match(line) or line.startswith("- ["):
            inside = False
        if inside and REVIEW_DIR in line:
            return True
    return False


def parse_review(text: str) -> dict[str, list[tuple[bool, str]]]:
    """id -> [(ticked, rest of line)] for every unindented `- [ ] <id>: ...` line of REVIEW.md."""
    lines: dict[str, list[tuple[bool, str]]] = {}
    for line in text.splitlines():
        if m := REVIEW_LINE_RE.match(line):
            lines.setdefault(m["id"], []).append((m["mark"] != " ", m["rest"]))
    return lines


def _approved(lines: dict[str, list[tuple[bool, str]]], task_id: str) -> bool:
    mine = lines.get(task_id, [])
    return bool(mine) and all(ticked for ticked, _ in mine)


def _own_review_open(lines: dict[str, list[tuple[bool, str]]], task_id: str) -> bool:
    return any(not ticked and f"{REVIEW_DIR}{task_id}/" in rest for ticked, rest in lines.get(task_id, []))


def held_tasks(tasks: list[Task], review_text: str) -> list[dict[str, str]]:
    """Every open task the loop must not start, each with the reason."""
    by_id = {t.id: t for t in tasks}
    lines = parse_review(review_text)
    reviews = {t.id for t in tasks if names_review(t)}
    held: list[dict[str, str]] = []
    for t in tasks:
        if t.done:
            continue
        if t.id in reviews and _own_review_open(lines, t.id):
            held.append({"id": t.id, "why": f"waiting for your review: its line in {REVIEW_FILE.as_posix()} is open"})
            continue
        waiting = sorted(d for d in closure(t.id, by_id)[0] & reviews if not _approved(lines, d))
        if waiting:
            held.append({"id": t.id, "why": f"waiting for your review of {', '.join(waiting)}: "
                                            f"tick its line in {REVIEW_FILE.as_posix()}"})
    return held


def merged_halted(real: dict, held: list[dict[str, str]], tasks: list[Task]) -> dict:
    """The real halted map plus the held tasks, each keyed to its current hash so `--next` skips it."""
    by_id = {t.id: t for t in tasks}
    extra = {h["id"]: {"hash": task_hash(by_id[h["id"]]), "reason": h["why"]} for h in held}
    return {**real, **extra}


def main(argv: list[str] | None = None) -> int:
    """CLI entry point."""
    sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description="Tasks held back until the owner reviews.")
    parser.add_argument("--roadmap", type=Path, default=DEFAULT_PATH)
    parser.add_argument("--halted", type=Path)
    parser.add_argument("--out", type=Path, required=True)
    args = parser.parse_args(argv)
    tasks = parse_tasks(fenced_lines(args.roadmap.read_text(encoding="utf-8")) or [])
    review = args.roadmap.resolve().parent.parent / REVIEW_FILE
    held = held_tasks(tasks, review.read_text(encoding="utf-8-sig") if review.exists() else "")
    real = {}
    if args.halted and args.halted.exists():
        real = json.loads(args.halted.read_text(encoding="utf-8-sig") or "{}")
    args.out.write_text(json.dumps(merged_halted(real, held, tasks)), encoding="utf-8", newline="\n")
    print(json.dumps({"held": held, "review": [t.id for t in tasks if names_review(t)]}))
    return 0


if __name__ == "__main__":
    sys.exit(main())
