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

## ISSUE-006: `Walking_Into_Npc_Range_And_Pressing_E_Raises_Interact` fails when run with all PlayMode tests [FIXED]
**Found:** 2026-12-07, A6.6b gate run
**Severity:** P2 (gate fails non-deterministically)
**Where:** `Assets/Game/Tests/PlayMode/InteractorTests.cs:Walking_Into_Npc_Range_And_Pressing_E_Raises_Interact`
**Description:** The test passes in isolation but sometimes fails when Unity runs the full PlayMode suite. The test
uses `InputSystem.QueueStateEvent` for physics-based player movement; running after asset-import-heavy tests may
leave Unity in a state where the physics step fires before the input loop-hook runs, so `position.z` never advances
past 0.02 m.
**Why deferred:** Flaky, not consistently reproducible; passes on re-run. Task A6.6b is not responsible.
**To fix:** Isolate test using `[UnitySetUp]` domain reload, or add `yield return new WaitForFixedUpdate()` after
each `yield return null` in the walk loop to guarantee physics has run before position is checked.
**Fixed:** 2026-12-08: the walk loop waits for a fixed update after each step, with a step cap that fails in seconds instead of spinning.
**Real cause, fixed later on 2026-12-08:** the test had no floor, so on slow frames gravity pulled the player out of the NPC's
range before E was pressed. The test now has a floor and forces 0.1 s frames, which fail every time without it.

## ISSUE-007: NpcAnimatorController has no clips, so every NPC body is in the Humanoid default pose [FIXED]
**Found:** 2026-12-08, rendering the G7.2a review stills
**Severity:** P1 (no NPC animates; the G7.2a done-when is met only by state names)
**Where:** `Assets/Game/Editor/SceneBuild/NpcAnimatorControllerBuilder.cs`, `Assets/Game/Presentation/NpcAnimator.cs`
**Description:** The builder adds the Idle/Walk/Talk/Think states but assigns no `Motion` to any of them. On `lira_fence`
every state therefore shows the same static Humanoid default pose with the hips at the floor (ankles 0.65 m below it);
Idle, Talk and Think are identical. Walk adds foot IK, which pins the ankle bone itself to the hit point, so the ankle
sits at floor height with no foot offset. The look-at works (the face turns 81 to 8 degrees toward a player at the side).
`NpcBodyRenderTests` renders what really happens and logs `KNOWN GAP`; its strict assertions (a clip plays, ankles on
the floor, the pose leaves the bind pose and the states differ) switch on by themselves once the controller has clips.
**Why deferred:** choosing and wiring the clips (D-009: UAL1/UAL2) and fixing the foot offset is more than a one-line fix
in a task that only renders.
**To fix:** give each state a UAL clip in the builder (Idle_Loop, Walk_Loop, a talking and a thinking loop), regenerate the
controller, offset the foot IK goal by the ankle height, then re-run `NpcBodyRenderTests` and review `docs/review/G7.2a/`.
**Fixed:** 2026-12-08: each state now plays a looping UAL Humanoid clip chosen in `NpcStateClips` (Idle_Loop, Walk_Loop,
Idle_Talking_Loop; Think is UAL2's Idle_FoldArms_Loop, the closest the libraries have to thinking). The builder sets the
import (loop, baked root) from code, throws on a missing clip, keeps the controller's GUID and blends states for 0.2 s.
`NpcAnimator` plants the soles with `Animator.leftFeetBottomHeight`/`rightFeetBottomHeight` plus a toe check, lifts only,
and lets a swinging foot go. `NpcBodyRenderTests` lost its KNOWN GAP path and now fails on no clip, no motion, the bind
pose, a sole more than 3 cm off the floor, drift, or two states looking alike, on lira_fence and the mannequin; an EditMode
test checks every state has a looping Humanoid clip.
