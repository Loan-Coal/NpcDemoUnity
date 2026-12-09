"""Lint planning/ROADMAP.md: every open task in the LOOP:QUEUE fence is schedulable.

Rules (the subset of NPCSystem's DEC-372 DAG lint this repo needs, not a copy of it):
  R1  every task has a `Deps:` line (`Deps: none` allowed) and a `Files:` line naming >=1 backticked path;
  R2  every dep names a known task id or phase id;
  R3  the dependency graph has no cycle;
  R4  no game task in phases G0..G6 depends (directly or transitively) on an art (A*) task:
      the greybox must never wait for art;
  R5  a task id cited in an open task's `Spec:` or `Done when:` is ticked or among its deps (direct or not):
      A6.6 cited A7.1 without depending on it and cost a session to find out (D-018).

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
NEEDS_RE = re.compile(r"^\s+Needs:\s*(?P<needs>.+)$")
OWNER_RE = re.compile(r"^\s+Owner-run:")
GPU_RE = re.compile(r"^\s+GPU:\s*yes\b", re.IGNORECASE)
CITES_RE = re.compile(r"^\s+(?:Spec|Done when):")
TASK_ID_RE = re.compile(r"\b[AG]\d+\.\d+[a-z]?\b")
BACKTICKED_RE = re.compile(r"`([^`]+)`")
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
    needs: tuple[str, ...] = ()
    owner_run: bool = False
    cites: frozenset[str] = frozenset()
    block: str = ""
    gpu: bool = False
    files: tuple[str, ...] = ()


@dataclass
class _Builder:
    id: str
    phase: str
    done: bool
    deps: tuple[str, ...] | None = None
    has_files: bool = False
    needs: tuple[str, ...] = ()
    files: tuple[str, ...] = ()
    lines: list[str] = field(default_factory=list)

    def freeze(self) -> Task:
        cites = {i for line in self.lines if CITES_RE.match(line) for i in TASK_ID_RE.findall(line)}
        return Task(self.id, self.phase, self.done, self.deps, self.has_files, self.needs,
                    any(OWNER_RE.match(line) for line in self.lines), frozenset(cites - {self.id}),
                    "\n".join(self.lines).rstrip(), any(GPU_RE.match(line) for line in self.lines), self.files)


def fenced_lines(text: str) -> list[str] | None:
    """Return the lines between the LOOP:QUEUE markers, or None when the fence is missing."""
    if FENCE_START not in text or FENCE_END not in text:
        return None
    return text.split(FENCE_START, 1)[1].split(FENCE_END, 1)[0].splitlines()


def parse_tasks(lines: list[str]) -> list[Task]:
    """Parse phases and tasks (with their fields and full text) from fenced lines."""
    tasks: list[_Builder] = []
    phase = ""
    in_task = False
    for line in lines:
        if m := PHASE_RE.match(line):
            phase, in_task = m["id"], False
            continue
        if m := TASK_RE.match(line):
            tasks.append(_Builder(m["id"], phase, m["done"] == "x"))
            in_task = True
        if not in_task:
            continue
        tasks[-1].lines.append(line)
        if m := DEPS_RE.match(line):
            raw = m["deps"].strip().rstrip(".")
            deps = () if raw.lower() == "none" else tuple(d.strip(" `") for d in raw.split(",") if d.strip())
            tasks[-1].deps = deps
        elif m := FILES_RE.match(line):
            tasks[-1].has_files = "`" in m["files"]
            tasks[-1].files = tuple(BACKTICKED_RE.findall(m["files"]))
        elif m := NEEDS_RE.match(line):
            tasks[-1].needs = tuple(BACKTICKED_RE.findall(m["needs"]))
    return [t.freeze() for t in tasks]


def expand(dep: str, tasks: dict[str, Task]) -> list[str]:
    """The task ids a dep names: itself, or every task of that phase."""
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
    errors.extend(_graph_errors(by_id))
    return errors


def closure(start: str, by_id: dict[str, Task]) -> tuple[set[str], bool]:
    """Every task `start` depends on, directly or not, and whether it depends on itself."""
    seen: set[str] = set()
    stack = [d for dep in (by_id[start].deps or ()) for d in expand(dep, by_id)]
    cyclic = False
    while stack:
        cur = stack.pop()
        if cur == start:
            cyclic = True
        if cur in seen or cur not in by_id:
            continue
        seen.add(cur)
        stack.extend(d for dep in (by_id[cur].deps or ()) for d in expand(dep, by_id))
    return seen, cyclic


def _graph_errors(by_id: dict[str, Task]) -> list[str]:
    errors: list[str] = []
    for t in by_id.values():
        reach, cyclic = closure(t.id, by_id)
        if cyclic:
            errors.append(f"R3 {t.id}: dependency cycle")
        if t.phase in GREYBOX_PHASES and not t.done:
            art = sorted(r for r in reach if r.startswith("A"))
            if art:
                errors.append(f"R4 {t.id}: greybox task depends on art {art}")
        if not t.done:
            errors.extend(f"R5 {t.id}: cites {c}, which is open and not among its deps"
                          for c in sorted(t.cites) if c in by_id and not by_id[c].done and c not in reach)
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
