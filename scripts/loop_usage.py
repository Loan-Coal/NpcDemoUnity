"""Append one loop session's token usage to a CSV, so a context regression is visible (D-018).

Usage: python scripts/loop_usage.py <transcript.jsonl> <task id> <usage.csv>
"""
from __future__ import annotations

import csv
import json
import sys
from datetime import datetime
from pathlib import Path


def summarise(transcript: Path) -> dict[str, int]:
    """Totals over a `--output-format stream-json` transcript; a call streamed in pieces counts once."""
    calls: dict[str, dict[str, int]] = {}
    total_output: int | None = None
    with transcript.open(encoding="utf-8", errors="replace") as handle:
        for line in handle:
            try:
                row = json.loads(line)
            except json.JSONDecodeError:
                continue  # a killed session leaves a torn last line
            if row.get("type") == "result":
                total_output = (row.get("usage") or {}).get("output_tokens")
            message = row.get("message") if row.get("type") == "assistant" else None
            if message and message.get("usage"):
                calls[message["id"]] = message["usage"]
    fresh = [u.get("input_tokens", 0) + u.get("cache_creation_input_tokens", 0) for u in calls.values()]
    cached = [u.get("cache_read_input_tokens", 0) for u in calls.values()]
    contexts = [a + b for a, b in zip(fresh, cached)]
    if total_output is None:  # killed before the result line: a lower bound
        total_output = sum(u.get("output_tokens", 0) for u in calls.values())
    return {"calls": len(calls), "start_context": contexts[0] if contexts else 0,
            "peak_context": max(contexts, default=0), "fresh": sum(fresh), "cached": sum(cached),
            "output": total_output}


def main(argv: list[str]) -> int:
    """CLI entry point."""
    transcript, task, out = Path(argv[1]), argv[2], Path(argv[3])
    usage = summarise(transcript)
    is_new = not out.exists()
    with out.open("a", encoding="utf-8", newline="") as handle:
        writer = csv.writer(handle)
        if is_new:
            writer.writerow(["time", "task", "transcript", *usage])
        writer.writerow([datetime.now().isoformat(timespec="seconds"), task, transcript.name, *usage.values()])
    print(" ".join(f"{k}={v}" for k, v in usage.items()))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
