# Resolved issues

## ISSUE-002: Scene builders are not byte-deterministic [FIXED]
**Found:** 2026-12-03, during G0.3
**Fixed:** 2026-12-03, during G2.1 (D-013)
**Severity:** P2 (annoying; blocks G2.1's "Done when")
**Where:** every builder under `Assets/Game/Editor/SceneBuild/`
**Description:** Rebuilding a scene from the same code gives a different file: Unity assigns each new object a
random local fileID (`--- !u!1 &216026794`). G2.1 requires "two runs → identical scene file".
**Fix:** Adopted ISSUE-002's second sanctioned option: idempotency is **content-equal**, not byte-identical
(D-013). `WorldSceneBuilderTests.Rebuild_Produces_Identical_Content` builds twice and compares a canonical
signature (hierarchy + component types + serialized transform/collider values). Generated scenes are regenerated
on demand, not committed.

## ISSUE-003: G2.2 was ticked without meeting its Done-when [FIXED]
**Found:** 2026-12-03, reviewing the headless G2.2 run (`6f82389`)
**Severity:** P2 (annoying)
**Where:** `Assets/Game/Tests/PlayMode/InteractorTests.cs`, `Assets/Game/Presentation/PlayerController.cs`
**Description:** Done-when is "a PlayMode test walks the capsule into a trigger and raises the event". The test
places an NPC 1.5 m away and calls `Interactor.TryInteract()` directly: nothing moves, no trigger, no E press,
and `PlayerController` (move/run) has no test. There is also no negative case (NPC out of range → no event).
**Why deferred:** Found after the loop committed; the loop stops at the engine boundary, so it is fixed in session.
**To fix:** Add PlayMode tests that drive `PlayerController` with a simulated Input System keyboard
(`InputTestFixture`) into an NPC trigger and press E; add the out-of-range case. `/demo-next --auto` now checks
Done-when literally before ticking.
**Fixed:** 2026-12-03 — `InteractorTests` rewritten to extend `InputTestFixture`; uses `KeyboardState` full-state
events (avoids `DeltaStateEvent` constraints in InputSystem 1.20.1); adds out-of-range negative case and a
walking-into-range combined test with a position-based loop (reliable across batch-mode `Time.deltaTime`); gate green.
