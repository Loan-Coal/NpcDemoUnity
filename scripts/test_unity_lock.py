"""Tests for unity_lock.ps1: only a lockfile some process holds means an Editor has the project open.

A running Unity keeps Temp/UnityLockfile open. One nothing holds was left by a crashed or killed Editor; check.ps1 used to
read it as "open" and fail with "No Pipeline instance found" (orchestrator night of 2026-12-09, task G7.5).

Run: py -3.14 -m unittest scripts/test_unity_lock.py   (scripts/check.ps1 runs it when the helper changes)
"""
from __future__ import annotations

import subprocess
import tempfile
import unittest
from pathlib import Path

SCRIPT = Path(__file__).resolve().parent / "unity_lock.ps1"


def project_open(root: Path, unity_cmdlines: list[str] | None = None) -> str:
    """What Test-UnityProjectOpen says for the project at root: 'True' or 'False'.

    unity_cmdlines stands in for the running Unity.exe processes (none by default, so a real Editor never interferes).
    """
    procs = ",".join(f"[pscustomobject]@{{ CommandLine = '{c}' }}" for c in unity_cmdlines or [])
    cmd = f". '{SCRIPT}'; Test-UnityProjectOpen -Root '{root}' -UnityProcesses @({procs})"
    out = subprocess.run(["powershell", "-NoProfile", "-Command", cmd], capture_output=True, text=True, check=True)
    return out.stdout.strip().splitlines()[-1]


class UnityLockTests(unittest.TestCase):
    def setUp(self) -> None:
        self._tmp = tempfile.TemporaryDirectory()
        self.root = Path(self._tmp.name)
        self.lock = self.root / "Temp" / "UnityLockfile"
        self.lock.parent.mkdir()

    def tearDown(self) -> None:
        self._tmp.cleanup()

    def test_no_lockfile_means_closed(self) -> None:
        self.assertEqual(project_open(self.root), "False")

    def test_a_held_lockfile_means_open_and_stays(self) -> None:
        with open(self.lock, "w") as held:  # stands in for the running Editor's handle
            self.assertEqual(project_open(self.root), "True")
            held.write("x")
        self.assertTrue(self.lock.exists())

    def test_a_stale_lockfile_means_closed_and_is_removed(self) -> None:
        self.lock.write_text("")
        self.assertEqual(project_open(self.root), "False")
        self.assertFalse(self.lock.exists())

    def test_a_unity_process_on_the_project_means_open_even_if_the_lock_is_free(self) -> None:
        self.lock.write_text("")
        editor = f'"C:\\Unity\\Unity.exe" -batchmode -projectPath "{str(self.root).upper()}" -runTests'
        self.assertEqual(project_open(self.root, [editor]), "True")
        self.assertTrue(self.lock.exists())

    def test_a_unity_process_on_another_project_does_not_count(self) -> None:
        self.lock.write_text("")
        other = f'"C:\\Unity\\Unity.exe" -projectpath "{self.root}-other"'
        self.assertEqual(project_open(self.root, [other]), "False")


if __name__ == "__main__":
    unittest.main()
