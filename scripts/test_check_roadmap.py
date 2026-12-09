"""Tests for check_roadmap.py. Run: python -m unittest scripts/test_check_roadmap.py"""
from __future__ import annotations

import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from check_roadmap import fenced_lines, lint, parse_tasks  # noqa: E402

GOOD = """
<!-- LOOP:QUEUE start -->
### Phase G0 — engine
- [ ] **G0.1** engine up
  Deps: none
  Files: `scripts/engine-up.ps1`
### Phase A0 — lab
- [ ] **A0.1** lab up
  Deps: none
  Files: `../AssetLab/compose.yaml`
### Phase G7 — camera
- [ ] **G7.1** camera
  Deps: G0, A0.1
  Files: `Assets/Game/Presentation/Camera.cs`
<!-- LOOP:QUEUE end -->
"""


def _lint(text: str) -> list[str]:
    lines = fenced_lines(text)
    assert lines is not None
    return lint(parse_tasks(lines))


class CheckRoadmapTests(unittest.TestCase):
    def test_clean_roadmap_has_no_errors(self) -> None:
        self.assertEqual(_lint(GOOD), [])

    def test_missing_fence_returns_none(self) -> None:
        self.assertIsNone(fenced_lines("### Phase G0\n- [ ] **G0.1** x\n"))

    def test_missing_deps_and_files_are_reported(self) -> None:
        text = GOOD.replace("  Deps: none\n  Files: `scripts/engine-up.ps1`\n", "")
        errors = _lint(text)
        self.assertIn("R1 G0.1: missing `Deps:` line", errors)
        self.assertIn("R1 G0.1: missing `Files:` line with a backticked path", errors)

    def test_unknown_dep_is_reported(self) -> None:
        errors = _lint(GOOD.replace("Deps: G0, A0.1", "Deps: G0, Z9"))
        self.assertIn("R2 G7.1: unknown dep 'Z9'", errors)

    def test_cycle_is_reported(self) -> None:
        errors = _lint(GOOD.replace("- [ ] **G0.1** engine up\n  Deps: none", "- [ ] **G0.1** engine up\n  Deps: G7.1"))
        self.assertTrue(any(e.startswith("R3 G0.1") for e in errors), errors)

    def test_greybox_task_depending_on_art_is_reported(self) -> None:
        text = GOOD.replace("### Phase G7 — camera", "### Phase G4 — dialogue").replace("G7.1", "G4.1")
        errors = _lint(text)
        self.assertIn("R4 G4.1: greybox task depends on art ['A0.1']", errors)

    def test_a_cited_open_task_must_be_a_dep(self) -> None:
        spec = "  Files: `Assets/Game/Presentation/Camera.cs`\n"
        cites_open = GOOD.replace("Deps: G0, A0.1", "Deps: G0").replace(spec, spec + "  Done when: run with A0.1\n")
        self.assertIn("R5 G7.1: cites A0.1, which is open and not among its deps", _lint(cites_open))
        self.assertEqual(_lint(cites_open.replace("- [ ] **A0.1**", "- [x] **A0.1**")), [])
        self.assertEqual(_lint(GOOD.replace(spec, spec + "  Spec: after A0.1\n")), [])

    def test_a_gpu_line_marks_the_task(self) -> None:
        text = GOOD.replace("  Deps: none\n  Files: `scripts/engine-up.ps1`\n",
                            "  Deps: none\n  Files: `scripts/engine-up.ps1`\n  GPU: yes\n")
        got = {t.id: t.gpu for t in parse_tasks(fenced_lines(text) or [])}
        self.assertEqual(got, {"G0.1": True, "A0.1": False, "G7.1": False})
        self.assertEqual(_lint(text), [])

    def test_a_gpu_no_line_does_not_mark_the_task(self) -> None:
        text = GOOD.replace("  Files: `scripts/engine-up.ps1`\n", "  Files: `scripts/engine-up.ps1`\n  GPU: no\n")
        self.assertFalse(parse_tasks(fenced_lines(text) or [])[0].gpu)

    def test_the_files_line_lists_every_backticked_path(self) -> None:
        text = GOOD.replace("  Files: `scripts/engine-up.ps1`", "  Files: `scripts/engine-up.ps1`, `../AssetLab/x.py` and `y/z.md`")
        got = {t.id: t.files for t in parse_tasks(fenced_lines(text) or [])}
        self.assertEqual(got["G0.1"], ("scripts/engine-up.ps1", "../AssetLab/x.py", "y/z.md"))
        self.assertEqual(got["A0.1"], ("../AssetLab/compose.yaml",))

    def test_done_tasks_are_not_linted(self) -> None:
        text = GOOD.replace("- [ ] **G0.1** engine up\n  Deps: none\n", "- [x] **G0.1** engine up\n")
        self.assertEqual(_lint(text), [])


if __name__ == "__main__":
    unittest.main()
