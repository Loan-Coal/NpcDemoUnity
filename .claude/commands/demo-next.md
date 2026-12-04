---
description: Implement exactly ONE open task from planning/ROADMAP.md (Unity demo) with strict TDD, scripts/check.ps1 as the gate, one commit, tick the box. Stops at Owner-run tasks and prints the owner's instructions.
---

# /demo-next (NpcDemoUnity)

One task per session. The task block in `planning/ROADMAP.md` is the spec; this command holds no task knowledge.
`$ARGUMENTS` may name a task id (`G1.2`) or a track (`A`); default: the first ready task in track G.

## Headless mode (`--auto` in `$ARGUMENTS`)
Run by `scripts/run-loop.ps1` with the Unity Editor **closed**, nobody watching, often beside the NPCSystem loop
(D-017). The owner reviews once, in the morning. Everything below applies, with these overrides:
- **Never ask a question.** Where this command would ask or stop for a human, end with `HALT <id> <reason>`.
- **Pick** the first ready task in file order, either track, that (a) is not in `--skip <ids>` (the runner's
  list of tasks that failed tonight; treat them as not done), (b) does not depend, directly or through its
  deps, on G0.1 or G0.2 (no live engine, no generated DTOs), and (c) has no `Owner-run:` line. If none qualifies
  but ready `Owner-run` tasks exist, end with `OWNER_RUN <their ids, comma-separated>`; otherwise
  `HALT no ready auto task`.
- **Announce the pick** as soon as it is made, on its own line: `AUTO_TASK: <id>` (the runner uses it if the
  session is killed).
- **Known environment, do not probe it:** `unity` is on PATH, the Editor is closed, `ENGINE_VERSION` is
  irrelevant. Do not use `unity command`, the playbook or `engine-up.ps1`. Use Glob/Grep, never `find`/`ls`.
- **RED:** `unity test . --mode EditMode --filter <Name> --output Logs/gate/red.xml`, then Read
  `Logs/gate/red.xml` (gitignored). Compile errors are in `Logs/gate/*.log` after a gate run.
- **Gate:** exactly `powershell -NoProfile -File scripts/check.ps1`, with the tool timeout at 600000 ms. A red
  run prints the failing tests; the reports and Unity logs are in `Logs/gate/`.
- **One command per call:** no `cd`, no `&&`, `;` or multi-line chains (they match no allow rule). The
  working directory is already the repo root.
- **Done-when is literal:** before ticking, quote the task's `Done when` and point to the test that does exactly
  that. If a test only approximates it, finish it or `HALT <id> done-when not met: <why>`.
- **Visual results are rendered, not looked at:** anything the owner should see (a scene, a model, a UI) is
  rendered to PNG by code (a camera render in an EditMode test, or Blender Workbench stills) into
  `docs/review/<id>/`, and the task adds `- [ ] <id>: <what to look at> → docs/review/<id>/` to
  `planning/REVIEW.md`. That replaces a screenshot.
- **Git:** plain `git …` from the repo root. Moves and deletes go through `git mv` / `git rm` (a `.cs` file and
  its `.meta` together). Nothing that rewrites history, no stash.
- **AssetLab (`../AssetLab`, its own repo):** a task whose `Files:` are there edits there; its gate is
  `python -m unittest discover -s ../AssetLab -t ../AssetLab` (tool timeout 600000 ms). Commit there **first**:
  `git -C ../AssetLab add <files>`, then `git -C ../AssetLab commit -m "<type>(<id>): …"`; then the commit here
  that ticks the box. Never edit `../AssetLab/config/pipeline.json` (owner-local).
- **Never touch** `../NPCSystem*`, `../npc-engine-release` or `../DemoGame`: the NPCSystem loop stops its night
  when its worktrees change. An engine gap → `HALT <id> engine issue: <one line>` (the owner files it).
- **Other stop conditions of §1.3** (package, ProjectSettings) → `HALT <id> <reason>`. A new `D-NNN` that adopts
  an option an open ISSUE already lists as acceptable is written as `✅ ACCEPTED (headless, pre-sanctioned by
  ISSUE-NNN)` and the task continues. Any other new decision: write it as `📝 PROPOSED (headless)`, leave it
  uncommitted and end with `HALT <id> decision needed: D-NNN` (the runner keeps the work in a stash).
- **Red gate you cannot fix** in this session → leave the work uncommitted and `HALT <id> gate red: <step>`.
- On success both trees must be clean: stage every file the task created, in each repo.
- The **last line** of the final message is exactly one of:
  `AUTO_STATUS: TASK_COMPLETE <id>` | `AUTO_STATUS: OWNER_RUN <ids>` | `AUTO_STATUS: HALT <id> <reason>` |
  `AUTO_STATUS: HALT no ready auto task`
  (plain text: no backticks, bold or list marker; one line). Nothing may follow it.

## 1. Pick and orient
1. Read `CLAUDE.md`, then the LOOP:QUEUE fence of `planning/ROADMAP.md`. A task is **ready** when it is `[ ]`
   and every `Deps:` id (task or whole phase) is `[x]`. Pick per `$ARGUMENTS`, else the first ready G task.
2. Read the task's `Spec`, `RED anchor`, `Done when`, and every file in `Files:` that exists. Skim
   `planning/DECISIONS.md` and `planning/ISSUES.md` for anything touching it.
3. **Stop and report in one line** (write no code) if:
   - the task has `Owner-run:` → print the owner's steps verbatim, then what the agent will verify afterwards;
   - it needs a new package, a `ProjectSettings/` change beyond the task, or an asmdef reference that breaks
     the layer order (`EngineApi ← Game ← Presentation ← Editor`) → write a `D-NNN` proposal instead;
   - it needs an engine change → log an ISSUE in `..\NPCSystem\planning\ISSUES.md` (next free id across
     ISSUES and archive) and stop.
4. Make sure the editor state is known: `unity status --project-path <repo>`. Live tasks also need
   `scripts\engine-up.ps1 -NoSeed` to report healthy.

## 2. Plan (a short list, not prose)
Files to create or edit; the RED test; any file that will pass 400 lines (split now); constants to name.

## 3. TDD
1. **RED** — write the anchor test. Run only it:
   open Editor: `unity recompile --project-path <repo>` then `unity command test run --mode editor --filter <Name> --project-path <repo>`;
   closed: `unity test . --mode EditMode --filter <Name> --output Logs/gate/red.xml` (gitignored; Read it there).
   It must fail **for the missing behaviour**, not a compile error or typo.
2. **GREEN** — the least code that passes. Fakes only for infrastructure (HTTP, WebSocket, clock) and they must
   behave like the real transport.
3. **Scene work** goes through the builders in `Assets/Game/Editor/SceneBuild/` (D-003). Never hand-edit
   `.unity` / `.prefab` YAML. Verify visually with the sequence in `docs/AGENT_PLAYBOOK.md` (Play → `script eval`
   → screenshot → console), one screenshot per visual change.
4. **Gate** — `scripts\check.ps1` (add `-Live` when the task touches engine calls and the stack is up). Green or
   no commit. On red, fix the cause; never weaken a test to pass.
5. **Review the diff** — layer order, magic values, methods > 40 lines, nesting > 3, swallowed exceptions,
   `Debug.Log` instead of `GameLog`, every new `.cs` committed with its `.meta`.

## 4. Finish
1. Tick `[x]` on the task in `ROADMAP.md`; add a Session-log row (date, task, one sentence).
2. One commit per repo touched (AssetLab first): `<type>(<task id>): <description>`. Stage the task's files
   explicitly, `.meta` included.
3. Final message: what changed, the gate result, the pre-merge checklist below, and the next ready task.

### Pre-merge checklist
- [ ] Gate green (`scripts\check.ps1`); live tests run if engine calls changed
- [ ] No file over 400 lines; no layer reference added against the order
- [ ] Every new public type has an XML doc summary
- [ ] No hand-edited scene/prefab YAML; builders regenerate cleanly
- [ ] Deferred problems in `planning/ISSUES.md`; non-obvious choices in `planning/DECISIONS.md`
- [ ] Every new asset has a row in `docs/ASSET_MANIFEST.md`
