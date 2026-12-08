"""Pick the loop's next task and print what its session needs to know (D-018).

  --next [--halted FILE] [--other-repo REL] [--exclude-other WHY]
                           JSON: {"task", "hash", "gpu", "borrow", "owner_run", "skipped"}; task is null when nothing can start;
                           gpu: the picked task has a `GPU: yes` line; borrow: its `Files:` line names a path in REL;
                           WHY, when given, is the reason every task with such a path is passed over
  --brief ID               the phase heading and intro, then that one task block, then its confirmed inputs
       [--contract FILE --out FILE]   write a session's whole prompt instead: FILE's text, then the brief
  --tick ID --summary S    tick the box and add the Session-log row (line endings kept)

The runner picks, not the session: no session is spent choosing, or finding out that nothing is ready. A task is
startable when it is open, every dep is ticked, it has no `Owner-run:` line, its `Needs:` files exist, and it did not
halt before with the same text (FILE maps id -> {"hash": ...}). A `GPU: yes` task is passed over (not halted) while the
shared GPU lock is held by a live process (`GPU busy: <owner>`). Engine tasks run on fakes and recorded fixtures (D-025);
a task that needs the live engine carries `Owner-run:`.
"""
from __future__ import annotations

import argparse
import ctypes
import hashlib
import json
import os
import sys
import time
from collections.abc import Callable, Mapping
from datetime import date
from pathlib import Path

from check_roadmap import DEFAULT_PATH, Task, expand, fenced_lines, parse_tasks

HASH_CHARS = 12
GPU_PIDLESS_GRACE_S = 30.0
_STILL_ACTIVE = 259
_PROCESS_QUERY_LIMITED_INFORMATION = 0x1000


def _pid_alive(pid: int) -> bool:
    """True when a process with this pid runs. Read-only: on Windows it asks for its exit code, it sends no signal."""
    if pid <= 0:
        return False
    if sys.platform != "win32":
        try:
            os.kill(pid, 0)
        except OSError:
            return False
        return True
    kernel32 = ctypes.windll.kernel32
    handle = kernel32.OpenProcess(_PROCESS_QUERY_LIMITED_INFORMATION, False, pid)
    if not handle:
        return False
    try:
        code = ctypes.c_ulong()
        return bool(kernel32.GetExitCodeProcess(handle, ctypes.byref(code))) and code.value == _STILL_ACTIVE
    finally:
        kernel32.CloseHandle(handle)


def _read_lock_file(path: Path) -> str | None:
    try:
        return path.read_text(encoding="utf-8-sig").strip()
    except OSError:
        return None


def gpu_holder(env: Mapping[str, str] = os.environ, alive: Callable[[int], bool] = _pid_alive,
               now: Callable[[], float] = time.time) -> str | None:
    """Who holds the shared GPU lock, or None when it is free. Reads only: it never takes or removes the lock.

    Same rules as pipeline/gpu_lock.py and gpu-run.ps1: `GPU_LOCK_DIR`, else `%LOCALAPPDATA%/hackathons/gpu.lock`; a
    dead pid means free; a folder without a readable pid counts as held for its first 30 s.
    """
    base = env.get("LOCALAPPDATA") or str(Path.home())
    lock = Path(env["GPU_LOCK_DIR"]) if env.get("GPU_LOCK_DIR") else Path(base) / "hackathons" / "gpu.lock"
    if not lock.is_dir():
        return None
    try:
        pid = int(_read_lock_file(lock / "pid") or "")
    except ValueError:
        try:
            held = now() - lock.stat().st_mtime < GPU_PIDLESS_GRACE_S
        except OSError:
            return None
        return "a process starting up" if held else None
    if not alive(pid):
        return None
    return f"{_read_lock_file(lock / 'owner') or '?'} (pid {pid})"


def task_hash(task: Task) -> str:
    """A short hash of the task's text: a halted task becomes startable again when its text changes."""
    return hashlib.sha256(task.block.strip().encode("utf-8")).hexdigest()[:HASH_CHARS]


def _ready(tasks: list[Task], by_id: dict[str, Task]) -> list[Task]:
    """Open tasks whose deps are all ticked, in file order."""
    return [t for t in tasks if not t.done
            and all(by_id[d].done for dep in t.deps or () for d in expand(dep, by_id))]


def _norm_path(path: str) -> str:
    return path.strip().replace("\\", "/").removeprefix("./").rstrip("/").lower()


def writes_other_repo(task: Task, other_repo: str) -> bool:
    """True when a path on the task's `Files:` line is the other repo or inside it (`../AssetLab/...`).

    Only `Files:` counts: a mention in `Needs:` or `Spec:` is a read.
    """
    prefix = _norm_path(other_repo)
    if not prefix:
        return False
    return any(_norm_path(f) == prefix or _norm_path(f).startswith(prefix + "/") for f in task.files)


def pick(tasks: list[Task], root: Path, halted: dict[str, str], gpu_busy: str | None = None,
         other_repo: str = "", exclude_other: str = "") -> dict:
    """The next startable task, with the ready owner steps and every ready task passed over (and why).

    `gpu_busy` names the holder of the shared GPU lock (None = free): a `GPU: yes` task is passed over while it is set,
    and picked again by a later call. `gpu` in the result says whether the picked task needs the GPU.
    `other_repo` is the other repo's path as the roadmap writes it (`../AssetLab`): `borrow` says whether the picked task
    writes there (its `Files:` line names it). A non-empty `exclude_other` is the reason every such task is passed over
    (the runner could not borrow the repo); nothing is halted.
    """
    by_id = {t.id: t for t in tasks}
    result: dict = {"task": None, "hash": "", "gpu": False, "borrow": False, "owner_run": [], "skipped": []}
    for t in _ready(tasks, by_id):
        if t.owner_run:
            result["owner_run"].append(t.id)
            continue
        if result["task"]:
            continue
        missing = [n for n in t.needs if not (root / n).exists()]
        if missing:
            result["skipped"].append({"id": t.id, "why": f"missing: {', '.join(missing)}"})
        elif halted.get(t.id) == task_hash(t):
            result["skipped"].append({"id": t.id, "why": "halted before, text unchanged"})
        elif exclude_other and writes_other_repo(t, other_repo):
            result["skipped"].append({"id": t.id, "why": exclude_other})
        elif t.gpu and gpu_busy:
            result["skipped"].append({"id": t.id, "why": f"GPU busy: {gpu_busy}"})
        else:
            result.update(task=t.id, hash=task_hash(t), gpu=t.gpu, borrow=writes_other_repo(t, other_repo))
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
    parser.add_argument("--other-repo", default="", help="the other repo as the roadmap writes it, e.g. ../AssetLab")
    parser.add_argument("--exclude-other", default="", help="why tasks writing the other repo are passed over")
    args = parser.parse_args(argv)
    text = args.roadmap.read_text(encoding="utf-8")
    root = args.roadmap.resolve().parent.parent
    if args.next:
        tasks = parse_tasks(fenced_lines(text) or [])
        print(json.dumps(pick(tasks, root, _load_halted(args.halted), gpu_holder(), args.other_repo, args.exclude_other)))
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
