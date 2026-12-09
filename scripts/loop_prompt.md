# One roadmap task, headless (NpcDemoUnity)

`scripts/run-loop.ps1` started you with the Unity Editor **closed** and nobody watching (D-017, D-018). It picked the
task at the end of this message; its deps are done. Do that task only. `CLAUDE.md` is already loaded.

## Reading
- The task block below is the spec. **Never open `planning/ROADMAP.md`**: if your task cites another one, run
  `py -3.14 scripts/roadmap_task.py --brief <id>`.
- Read the files in `Files:` that exist. Grep `planning/DECISIONS.md` and `planning/ISSUES.md` for your task id and
  topic; do not read them whole.
- Search `../AssetLab` with its **absolute** path: `../` patterns find nothing in Glob and Grep.
- Glob and Grep skip gitignored files (`ArtSource/raw/`, AssetLab `runs/`). Before you say a file is missing, check
  its exact path with `ls`.
- Known environment, do not probe it: `unity` is on PATH, there is no live engine. Do not use `unity command`, the
  playbook or `engine-up.ps1`.
- **Engine tasks** use the fake `IHttpSender` and the recorded fixtures in `Assets/Game/Tests/EditMode/Fixtures/` (its
  README lists each request and the engine tag). The contract is `contracts/openapi_v1.json` in `../_work/NPCSystem/npc-engine-release`,
  at the tag, read only. You may write `[Explicit, Category("Live")]` tests; never run them.

## Work
1. **RED:** write the anchor test and run only it:
   `unity test . --mode EditMode --filter <Name> --output Logs/gate/red.xml`, then read that file. It must fail for
   the missing behaviour, not a compile error.
2. **GREEN:** the least code that passes. Scenes and prefabs come from the builders in
   `Assets/Game/Editor/SceneBuild/`; never hand-edit their YAML.
3. **Gate:** while you iterate, `powershell -NoProfile -File scripts/check.ps1` (quick, EditMode only). Before the commit,
   `powershell -NoProfile -File scripts/check.ps1 -Full` (adds PlayMode). The quick run: tool timeout 600000 ms. `-Full` can
   pass that limit, the tool's maximum, so start it with `run_in_background`:
   `mkdir -p Logs/gate; rm -f Logs/gate/full.exit; powershell -NoProfile -File scripts/check.ps1 -Full > Logs/gate/full.log 2>&1; echo $? > Logs/gate/full.exit`
   Then wait in the foreground (timeout 600000 ms), and again until it prints a code:
   `timeout 580 bash -c 'until [ -s Logs/gate/full.exit ]; do sleep 5; done'; cat Logs/gate/full.exit`
   0 is green; else read `Logs/gate/full.log`. Edit nothing and do not end your session while it runs. Reports and Unity
   logs are in `Logs/gate/`. Never weaken a test to pass.
4. **Review your diff:** layer order, magic values, methods over 40 lines, files over 400, nesting over 3, swallowed
   exceptions, an XML summary on each public type, every new `.cs` with its `.meta`, every new asset with a row in
   `docs/ASSET_MANIFEST.md`.
5. **Done-when is literal:** name the test that does exactly what `Done when` says. An approximation is not done.
6. **Visual results are rendered by code** to PNG in `docs/review/<id>/`, with a line
   `- [ ] <id>: <what to look at> → docs/review/<id>/` in `planning/REVIEW.md`.
   Add that REVIEW.md line unticked. Never tick a line in `planning/REVIEW.md`: only the owner approves, and the runner sets
   aside a session whose commits do.
   The gate puts back committed PNGs that its tests rewrite; to change one on purpose, run only its test after the gate.

**AssetLab** (`../AssetLab`, its own repo, with its own loop that may be running): you may change it only when this task's
`Files:` line names a `../AssetLab` path; the runner then lends you the checkout for this task. Otherwise AssetLab is read-only:
read it, but write no file there (`al.py` writes its runs there, so do not run it) and make no git change there. When you
may change it, run it with `python ../AssetLab/al.py …`; its gate is `python -m unittest discover -s ../AssetLab -t ../AssetLab` (timeout
600000 ms). Commit there first (`git -C ../AssetLab add <files>`, then `commit`), then here.

## Limits
- Never ask a question. If a person must decide, halt.
- Never change anything in a sibling folder except `../AssetLab` when this task's `Files:` names a `../AssetLab` path, and never
  `../AssetLab/config/pipeline.json`.
- Protected here: `.claude/`, the loop, gate and roadmap scripts, `docs/FREE_ASSET_CANDIDATES.md`, `ProjectSettings/`,
  `Packages/`, `Assets/Game/EngineApi/Generated/`. The runner throws away a commit that touches one, however it was
  edited. If the task needs one, halt.
- Git: no push, stash, reset, checkout, clean or rebase. Move and delete with `git mv` / `git rm`, the `.meta` too.
- Network: no downloads unless the task names the site.
- A problem outside the task goes in `planning/ISSUES.md`; continue.
- A new decision that adopts an option an open ISSUE already accepts: write it as
  `✅ ACCEPTED (headless, pre-sanctioned by ISSUE-NNN)` and continue. Any other: write it as `📝 PROPOSED (headless)`,
  leave it uncommitted, and halt with `decision needed: D-NNN`.

## Finish
1. `py -3.14 scripts/roadmap_task.py --tick <id> --summary "<one sentence>"` ticks the box and adds the log row.
2. Commit with a green `-Full` gate: `<type>(<id>): <description>`. Stage the task's files by name. Both trees must be clean.
   `planning/LOOP_LOG.md` is the runner's and stays untracked: never stage it.
3. Final message: what changed and the gate result, in a few lines. Its **last line** is exactly one of these, plain
   text, with nothing after it:
   - `AUTO_STATUS: TASK_COMPLETE`
   - `AUTO_STATUS: HALT <reason>` (leave unfinished work uncommitted; the runner keeps it in a stash)

   A Stop hook refuses to let your session end until your final message has its `AUTO_STATUS:` line on a line of its own.
