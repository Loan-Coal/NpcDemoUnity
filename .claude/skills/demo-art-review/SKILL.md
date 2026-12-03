---
name: demo-art-review
description: The end-of-task gate for NpcDemoUnity art tasks (track A, G7, G8). Runs demo-asset-checks, the VRAM check, records the owner's aesthetic notes (never gating), decides PASS/ITERATE and logs ART-DECs. Use when an art task claims it is done, and for the morning review of overnight generation.
---

# demo-art-review

The only skill that gives an art task a PASS/ITERATE verdict.

## Run order
1. **(a) Machine checks:** `demo-asset-checks` mode A for every asset the task touched, mode B for affected
   scenes. Any FAIL → ITERATE.
2. **(b) VRAM:** with the release engine stack up, Play the affected scene and record VRAM (Task Manager
   dedicated GPU memory or `nvidia-smi`). ≥ 10 GB → ITERATE.
3. **(c) Owner's eye:** ask the owner and record their notes verbatim (reads as a person? fits the bible? seams,
   face, hands?). Never fail on taste yourself; dissatisfaction becomes an ITERATE with the owner's own notes.
4. **(d) Verdict:** PASS → tick the task in `planning/ROADMAP.md`. ITERATE → list exact fixes; for overnight work
   write corrective jobs into `..\AssetLab\queue\`.
5. **(e) Log:** non-obvious choices → `ART-DEC-NNN` in `planning/DECISIONS.md`; deferred problems → `planning/ISSUES.md`.

## Verdict
```
ART-REVIEW <task id>
  (a) asset-checks : PASS | FAIL (n)
  (b) VRAM         : PASS | FAIL (x.x GB)
  (c) owner notes  : … (not gating)
  VERDICT: PASS | ITERATE
  next: <tick | fixes / corrective jobs>
```
