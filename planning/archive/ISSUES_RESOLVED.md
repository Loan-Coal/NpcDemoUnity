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
