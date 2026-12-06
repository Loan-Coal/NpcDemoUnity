"""Pick the loop's next task and print what its session needs to know (D-018).

  --next [--halted FILE]   JSON: {"task", "hash", "owner_run", "skipped"}; task is null when nothing can start
  --brief ID               the phase heading and intro, then that one task block, then its confirmed inputs
       [--contract FILE --out FILE]   write a session's whole prompt instead: FILE's text, then the brief
  --tick ID --summary S    tick the box and add the Session-log row (line endings kept)

The runner picks, not the session: no session is spent choosing, or finding out that nothing is ready. A task is
startable when it is open, every dep is ticked, it has no `Owner-run:` line, it does not depend on the live engine
(G0.1/G0.2), its `Needs:` files exist, and it did not halt before with the same text (FILE maps id -> {"hash": ...}).
"""
from __future__ import annotations

import argparse
import hashlib
import json
import sys
from datetime import date
from pathlib import Path

from check_roadmap import DEFAULT_PATH, Task, closure, expand, fenced_lines, parse_tasks

ENGINE_TASKS = {"G0.1", "G0.2"}
HASH_CHARS = 12


def task_hash(task: Task) -> str:
    """A short hash of the task's text: a halted task becomes startable again when its text changes."""
    return hashlib.sha256(task.block.strip().encode("utf-8")).hexdigest()[:HASH_CHARS]


def _ready(tasks: list[Task], by_id: dict[str, Task]) -> list[Task]:
    """Open tasks whose deps are all ticked, in file order."""
    return [t for t in tasks if not t.done
            and all(by_id[d].done for dep in t.deps or () for d in expand(dep, by_id))]


def pick(tasks: list[Task], root: Path, halted: dict[str, str]) -> dict:
    """The next startable task, with the ready owner steps and every ready task passed over (and why)."""
    by_id = {t.id: t for t in tasks}
    result: dict = {"task": None, "hash": "", "owner_run": [], "skipped": []}
    for t in _ready(tasks, by_id):
        if t.owner_run:
            result["owner_run"].append(t.id)
            continue
        if closure(t.id, by_id)[0] & ENGINE_TASKS or result["task"]:
            continue
        missing = [n for n in t.needs if not (root / n).exists()]
        if missing:
            result["skipped"].append({"id": t.id, "why": f"missing: {', '.join(missing)}"})
        elif halted.get(t.id) == task_hash(t):
            result["skipped"].append({"id": t.id, "why": "halted before, text unchanged"})
        else:
            result.update(task=t.id, hash=task_hash(t))
    return result


def brief(text: str, task_id: str) -> str:
    """The phase heading and intro plus one task block. Raises KeyError for an unknown id."""
    lines = fenced_lines(text) or []
    tasks = {t.id: t for t in parse_tasks(lines)}
    task = tasks[task_id]
    intro: list[str] = []
    inside = False
    for line in lines:
        if line.startswith("### Phase "):
            inside = line.startswith(f"### Phase {task.phase} ")
        elif line.startswith("- ["):
            inside = False
        if inside:
            intro.append(line)
    return "\n".join([*intro, task.block])


def tick(text: str, task_id: str, summary: str, today: str) -> str:
    """The roadmap with that open box ticked and a Session-log row appended. KeyError when it is not open."""
    box = f"- [ ] **{task_id}**"
    if box not in text:
        raise KeyError(task_id)
    row = " ".join(summary.replace("|", "/").split())
    return f"{text.replace(box, f'- [x] **{task_id}**', 1).rstrip()}\n| {today} | {task_id} | {row} |\n"


def _tick_file(path: Path, task_id: str, summary: str) -> None:
    raw = path.read_bytes().decode("utf-8")
    newline = "\r\n" if "\r\n" in raw else "\n"
    new = tick(raw.replace("\r\n", "\n"), task_id, summary, date.today().isoformat())
    path.write_bytes(new.replace("\n", newline).encode("utf-8"))


def _brief_with_inputs(text: str, task_id: str, root: Path) -> str:
    out = brief(text, task_id)
    needs = next(t.needs for t in parse_tasks(fenced_lines(text) or []) if t.id == task_id)
    if not needs or not all((root / n).exists() for n in needs):
        return out
    return f"{out}\n\nEvery file in `Needs:` was just confirmed to exist, relative to {root}."


def _load_halted(path: Path | None) -> dict[str, str]:
    if path is None or not path.exists():
        return {}
    return {k: v["hash"] for k, v in json.loads(path.read_text(encoding="utf-8-sig") or "{}").items()}


def main(argv: list[str] | None = None) -> int:
    """CLI entry point."""
    sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description="The loop's next task, or one task's brief.")
    action = parser.add_mutually_exclusive_group(required=True)
    action.add_argument("--next", action="store_true")
    action.add_argument("--brief", metavar="ID")
    action.add_argument("--tick", metavar="ID")
    parser.add_argument("--summary", default="")
    parser.add_argument("--halted", type=Path)
    parser.add_argument("--contract", type=Path)
    parser.add_argument("--out", type=Path)
    parser.add_argument("--roadmap", type=Path, default=DEFAULT_PATH)
    args = parser.parse_args(argv)
    text = args.roadmap.read_text(encoding="utf-8")
    root = args.roadmap.resolve().parent.parent
    if args.next:
        print(json.dumps(pick(parse_tasks(fenced_lines(text) or []), root, _load_halted(args.halted))))
        return 0
    try:
        if args.tick:
            if not args.summary.strip():
                parser.error("--tick needs --summary")
            _tick_file(args.roadmap, args.tick, args.summary)
            return 0
        out = _brief_with_inputs(text, args.brief, root)
    except KeyError as missing:
        print(f"no such {'open ' if args.tick else ''}task in the queue: {missing}", file=sys.stderr)
        return 1
    if args.contract:
        out = f"{args.contract.read_text(encoding='utf-8')}\n# Your task: {args.brief}\n\n{out}\n"
    if args.out:
        args.out.write_text(out, encoding="utf-8", newline="\n")
    else:
        print(out)
    return 0


if __name__ == "__main__":
    sys.exit(main())
