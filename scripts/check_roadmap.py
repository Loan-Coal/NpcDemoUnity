"""Lint planning/ROADMAP.md: every open task in the LOOP:QUEUE fence is schedulable.

Rules (the subset of NPCSystem's DEC-372 DAG lint this repo needs, not a copy of it):
  R1  every task has a `Deps:` line (`Deps: none` allowed) and a `Files:` line naming >=1 backticked path;
  R2  every dep names a known task id or phase id;
  R3  the dependency graph has no cycle;
  R4  no game task in phases G0..G6 depends (directly or transitively) on an art (A*) task:
      the greybox must never wait for art.

Usage: python scripts/check_roadmap.py [path]   (exit 0 = clean, 1 = violations, 2 = no fence)
"""
from __future__ import annotations

import re
import sys
from dataclasses import dataclass, field
from pathlib import Path

FENCE_START = "<!-- LOOP:QUEUE start -->"
FENCE_END = "<!-- LOOP:QUEUE end -->"
PHASE_RE = re.compile(r"^### Phase (?P<id>[A-Z]\d+)\b")
TASK_RE = re.compile(r"^- \[(?P<done>[ x])\] \*\*(?P<id>[A-Z]\d+(?:\.\d+[a-z]?)?)\*\*")
DEPS_RE = re.compile(r"^\s+Deps:\s*(?P<deps>.+)$")
FILES_RE = re.compile(r"^\s+Files:\s*(?P<files>.+)$")
GREYBOX_PHASES = {f"G{n}" for n in range(7)}
DEFAULT_PATH = Path(__file__).resolve().parent.parent / "planning" / "ROADMAP.md"


@dataclass(frozen=True)
class Task:
    """One roadmap task as parsed from the fence."""

    id: str
    phase: str
    done: bool
    deps: tuple[str, ...] | None
    has_files: bool


@dataclass
class _Builder:
    id: str
    phase: str
    done: bool
    deps: tuple[str, ...] | None = None
    has_files: bool = False
    extra: list[str] = field(default_factory=list)

    def freeze(self) -> Task:
        return Task(self.id, self.phase, self.done, self.deps, self.has_files)


def fenced_lines(text: str) -> list[str] | None:
    """Return the lines between the LOOP:QUEUE markers, or None when the fence is missing."""
    if FENCE_START not in text or FENCE_END not in text:
        return None
    return text.split(FENCE_START, 1)[1].split(FENCE_END, 1)[0].splitlines()


def parse_tasks(lines: list[str]) -> list[Task]:
    """Parse phases and tasks (with their Deps/Files lines) from fenced lines."""
    tasks: list[_Builder] = []
    phase = ""
    for line in lines:
        if m := PHASE_RE.match(line):
            phase = m["id"]
        elif m := TASK_RE.match(line):
            tasks.append(_Builder(m["id"], phase, m["done"] == "x"))
        elif tasks and (m := DEPS_RE.match(line)):
            raw = m["deps"].strip().rstrip(".")
            deps = () if raw.lower() == "none" else tuple(d.strip(" `") for d in raw.split(",") if d.strip())
            tasks[-1].deps = deps
        elif tasks and (m := FILES_RE.match(line)):
            tasks[-1].has_files = "`" in m["files"]
    return [t.freeze() for t in tasks]


def _expand(dep: str, tasks: dict[str, Task]) -> list[str]:
    if dep in tasks:
        return [dep]
    return [t.id for t in tasks.values() if t.phase == dep]


def lint(tasks: list[Task]) -> list[str]:
    """Return one message per violated rule; empty means clean."""
    by_id = {t.id: t for t in tasks}
    phases = {t.phase for t in tasks}
    errors: list[str] = []
    for t in tasks:
        if t.done:
            continue
        if t.deps is None:
            errors.append(f"R1 {t.id}: missing `Deps:` line")
        if not t.has_files:
            errors.append(f"R1 {t.id}: missing `Files:` line with a backticked path")
        for d in t.deps or ():
            if d not in by_id and d not in phases:
                errors.append(f"R2 {t.id}: unknown dep {d!r}")
    errors.extend(_cycle_and_art_errors(by_id))
    return errors


def _closure(start: str, by_id: dict[str, Task]) -> tuple[set[str], bool]:
    seen: set[str] = set()
    stack = [d for dep in (by_id[start].deps or ()) for d in _expand(dep, by_id)]
    cyclic = False
    while stack:
        cur = stack.pop()
        if cur == start:
            cyclic = True
        if cur in seen or cur not in by_id:
            continue
        seen.add(cur)
        stack.extend(d for dep in (by_id[cur].deps or ()) for d in _expand(dep, by_id))
    return seen, cyclic


def _cycle_and_art_errors(by_id: dict[str, Task]) -> list[str]:
    errors: list[str] = []
    for t in by_id.values():
        reach, cyclic = _closure(t.id, by_id)
        if cyclic:
            errors.append(f"R3 {t.id}: dependency cycle")
        if t.phase in GREYBOX_PHASES and not t.done:
            art = sorted(r for r in reach if r.startswith("A"))
            if art:
                errors.append(f"R4 {t.id}: greybox task depends on art {art}")
    return errors


def main(argv: list[str]) -> int:
    """CLI entry point."""
    path = Path(argv[1]) if len(argv) > 1 else DEFAULT_PATH
    lines = fenced_lines(path.read_text(encoding="utf-8"))
    if lines is None:
        print(f"check_roadmap: no LOOP:QUEUE fence in {path}")
        return 2
    tasks = parse_tasks(lines)
    errors = lint(tasks)
    for e in errors:
        print(e)
    open_count = sum(not t.done for t in tasks)
    print(f"check_roadmap: {len(tasks)} tasks ({open_count} open), {len(errors)} violation(s)")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
