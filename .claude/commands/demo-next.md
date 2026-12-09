---
description: Implement exactly ONE spec from planning/specs/ (Unity demo) with strict TDD, scripts/check.ps1 as the gate, one commit, mark it done. Stops at owner_run specs and prints the owner's instructions.
---

# /demo-next (NpcDemoUnity)

One task per session. The spec file `planning/specs/<id>.md` is the task (schema: `../Orchestrator/docs/SPEC_SCHEMA.md`);
this command holds no task knowledge. `planning/ROADMAP.md` is retired: never pick from it or tick it.
`$ARGUMENTS` names a spec id (`G1.2`); without one, list the ready specs from `planning/specs/BACKLOG.md` and ask.
Interactive only: overnight, `../Orchestrator` runs the ready specs itself.

## 1. Pick and orient
1. Read `CLAUDE.md`, then `planning/specs/<id>.md`. It can start when `done` is false and every `depends_on`
   spec is done (an id prefixed `npcsystem:` or `assetlab:` lives in that repo's `planning/specs/`).
2. Read the spec's body, `acceptance`, `contracts`, and every file in `touches` that exists. Skim
   `planning/DECISIONS.md` and `planning/ISSUES.md` for anything touching it.
3. **Stop and report in one line** (write no code) if:
   - the spec has `owner_run` → print the owner's steps verbatim, then what the agent will verify afterwards;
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
4. **Gate** — `scripts\check.ps1` while iterating (EditMode only), `scripts\check.ps1 -Full` before the commit (add `-Live` when the task touches engine calls and the stack is up). Green or
   no commit. On red, fix the cause; never weaken a test to pass.
5. **Review the diff** — layer order, magic values, methods > 40 lines, nesting > 3, swallowed exceptions,
   `Debug.Log` instead of `GameLog`, every new `.cs` committed with its `.meta`.

## 4. Finish
1. Set `done: true` in the spec's frontmatter.
2. One commit per repo touched (AssetLab first): `<type>(<task id>): <description>`. Stage the task's files
   explicitly, `.meta` included.
3. Final message: what changed, the gate result, the pre-merge checklist below, and the next ready task.

### Pre-merge checklist
- [ ] Gate green (`scripts\check.ps1 -Full`); live tests run if engine calls changed
- [ ] No file over 400 lines; no layer reference added against the order
- [ ] Every new public type has an XML doc summary
- [ ] No hand-edited scene/prefab YAML; builders regenerate cleanly
- [ ] Deferred problems in `planning/ISSUES.md`; non-obvious choices in `planning/DECISIONS.md`
- [ ] Every new asset has a row in `docs/ASSET_MANIFEST.md`
