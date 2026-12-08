"""Tests for new-worktree.ps1 in a throwaway git repo with a fake Library.

Run: py -3.12 -m unittest scripts/test_new_worktree.py   (scripts/check.ps1 runs it when the script changed)
"""
from __future__ import annotations

import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent


def _git(repo: Path, *args: str) -> str:
    return subprocess.run(["git", "-C", str(repo), *args], check=True, capture_output=True, text=True).stdout.strip()


class NewWorktreeTests(unittest.TestCase):
    def setUp(self) -> None:
        self._tmp = tempfile.TemporaryDirectory()
        self.main = Path(self._tmp.name) / "Demo"
        (self.main / "scripts").mkdir(parents=True)
        shutil.copy(HERE / "new-worktree.ps1", self.main / "scripts")
        (self.main / ".gitignore").write_text("/Library/\n/Temp/\n")
        _git(self.main, "init", "-q", "-b", "main")
        _git(self.main, "config", "user.name", "t")
        _git(self.main, "config", "user.email", "t@t")
        _git(self.main, "add", "-A")
        _git(self.main, "commit", "-qm", "init")
        for name in ("ArtifactDB", "ArtifactDB-lock", "UnityCliBuild.lock", "ilpp.pid", "Artifacts/00/a", "TempArtifacts/t"):
            path = self.main / "Library" / name
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(name)

    def tearDown(self) -> None:
        self._tmp.cleanup()

    def _run(self, name: str, branch: str, root: Path | None = None) -> subprocess.CompletedProcess[str]:
        script = (root or self.main) / "scripts" / "new-worktree.ps1"
        return subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(script), name, branch],
                              capture_output=True, text=True, timeout=120)

    def _sibling(self, name: str) -> Path:
        return self.main.parent / f"Demo-{name}"

    def test_it_adds_a_sibling_on_a_new_branch_with_the_library_but_no_lock_or_temp_files(self) -> None:
        done = self._run("a", "fix/a")
        self.assertEqual(done.returncode, 0, done.stdout + done.stderr)
        tree = self._sibling("a")
        self.assertEqual(_git(tree, "branch", "--show-current"), "fix/a")
        copied = sorted(p.relative_to(tree / "Library").as_posix() for p in (tree / "Library").rglob("*") if p.is_file())
        self.assertEqual(copied, ["ArtifactDB", "Artifacts/00/a"])
        self.assertTrue((self.main / "Library" / "ArtifactDB-lock").exists(), "the source stays as it was")

    def test_an_existing_branch_is_checked_out_as_it_is(self) -> None:
        _git(self.main, "branch", "old")
        _git(self.main, "commit", "-q", "--allow-empty", "-m", "later")
        done = self._run("b", "old")
        self.assertEqual(done.returncode, 0, done.stdout + done.stderr)
        self.assertEqual(_git(self._sibling("b"), "rev-parse", "HEAD"), _git(self.main, "rev-parse", "old"))

    def test_from_another_worktree_it_still_copies_the_main_checkout(self) -> None:
        self.assertEqual(self._run("a", "fix/a").returncode, 0)
        shutil.rmtree(self._sibling("a") / "Library")
        done = self._run("c", "fix/c", root=self._sibling("a"))
        self.assertEqual(done.returncode, 0, done.stdout + done.stderr)
        self.assertTrue((self._sibling("c") / "Library" / "ArtifactDB").exists())

    def test_it_refuses_an_existing_folder_and_leaves_it_alone(self) -> None:
        self._sibling("a").mkdir()
        (self._sibling("a") / "keep.txt").write_text("mine")
        done = self._run("a", "fix/a")
        self.assertNotEqual(done.returncode, 0)
        self.assertEqual([p.name for p in self._sibling("a").iterdir()], ["keep.txt"])
        self.assertEqual(_git(self.main, "branch", "--list", "fix/a"), "")

    def test_it_refuses_while_an_editor_has_the_main_checkout_open(self) -> None:
        (self.main / "Temp").mkdir()
        (self.main / "Temp" / "UnityLockfile").write_text("")
        done = self._run("a", "fix/a")
        self.assertNotEqual(done.returncode, 0)
        self.assertFalse(self._sibling("a").exists(), "a Library copied while Unity writes it can be corrupt")


if __name__ == "__main__":
    unittest.main()
