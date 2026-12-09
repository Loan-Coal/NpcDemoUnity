"""Tests for gpu-run.ps1 with a throwaway lock folder and a fake Ollama; the real lock and the GPU are never touched.

Run: py -3.14 -m unittest scripts/test_gpu_run.py   (scripts/check.ps1 runs it)
"""
from __future__ import annotations

import json
import os
import subprocess
import sys
import tempfile
import threading
import time
import unittest
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

SCRIPT = Path(__file__).resolve().parent / "gpu-run.ps1"
TIMED_OUT = 75


class FakeOllama(ThreadingHTTPServer):
    """Answers /api/ps with the loaded models; /api/generate with keep_alive 0 unloads one."""

    def __init__(self, models: list[str]) -> None:
        super().__init__(("127.0.0.1", 0), _Handler)
        self.loaded = list(models)
        self.unloaded: list[str] = []
        threading.Thread(target=self.serve_forever, daemon=True).start()


class _Handler(BaseHTTPRequestHandler):
    server: FakeOllama

    def do_GET(self) -> None:
        self._reply({"models": [{"name": m} for m in self.server.loaded]})

    def do_POST(self) -> None:
        body = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
        if self.path == "/api/generate" and body.get("keep_alive") == 0:
            self.server.loaded.remove(body["model"])
            self.server.unloaded.append(body["model"])
        self._reply({"done": True})

    def _reply(self, payload: dict) -> None:
        data = json.dumps(payload).encode()
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def log_message(self, *args: object) -> None:
        """Keep the test output quiet."""


class GpuRunTests(unittest.TestCase):
    def setUp(self) -> None:
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.tmp = Path(tmp.name)
        self.lock = self.tmp / "hackathons" / "gpu.lock"
        self.ollama = FakeOllama(["qwen2.5:7b", "nomic-embed-text:latest"])
        self.addCleanup(self.ollama.server_close)
        self.addCleanup(self.ollama.shutdown)

    def _run(self, *command: str, wait: int = 0, ollama: str | None = None) -> tuple[int, str]:
        env = {**os.environ, "GPU_LOCK_DIR": str(self.lock), "GPU_LOCK_WAIT_SECS": str(wait), "GPU_LOCK_POLL_SECS": "1",
               "GPU_RUN_OLLAMA_URL": ollama or f"http://127.0.0.1:{self.ollama.server_port}"}
        done = subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(SCRIPT), *command],
                              env=env, capture_output=True, text=True, timeout=120)
        return done.returncode, done.stdout + done.stderr

    def _python(self, code: str, *args: str, **kwargs) -> tuple[int, str]:
        program = self.tmp / "command.py"
        program.write_text(code, encoding="utf-8")
        return self._run(sys.executable, str(program), *args, **kwargs)

    def _hold(self, pid: int | None, owner: str = "AssetLab") -> None:
        self.lock.mkdir(parents=True)
        if pid is not None:
            (self.lock / "pid").write_text(f"{pid}\n", encoding="utf-8")
            (self.lock / "owner").write_text(f"{owner}\n", encoding="utf-8")

    @staticmethod
    def _dead_pid() -> int:
        done = subprocess.Popen([sys.executable, "-c", ""])
        done.wait()
        return done.pid

    def test_the_command_runs_under_the_lock_and_the_gpu_is_freed_after(self) -> None:
        seen = self.tmp / "seen.json"
        rc, out = self._python(
            "import json, os, pathlib, sys\n"
            "lock = pathlib.Path(os.environ['GPU_LOCK_DIR'])\n"
            "pid = int((lock / 'pid').read_text(encoding='utf-8'))\n"
            f"pathlib.Path(r'{seen}').write_text(json.dumps([pid, sys.argv[1:]]))\n",
            "-NoProfile", "-Live", "two words")
        self.assertEqual(rc, 0, out)
        pid, args = json.loads(seen.read_text())
        self.assertGreater(pid, 0, "the pid must be readable by the Python and bash users of the lock")
        self.assertEqual(args, ["-NoProfile", "-Live", "two words"])
        self.assertFalse(self.lock.exists())
        self.assertEqual(self.ollama.loaded, [])

    def test_a_live_holder_keeps_the_gpu_and_its_models(self) -> None:
        self._hold(os.getpid())
        rc, out = self._python("print('RAN')")
        self.assertEqual(rc, TIMED_OUT, out)
        self.assertNotIn("RAN", out)
        self.assertIn(f"AssetLab (pid {os.getpid()})", out)
        self.assertEqual((self.lock / "pid").read_text().strip(), str(os.getpid()))
        self.assertEqual(self.ollama.unloaded, [], "the holder may be using them")

    def test_it_waits_for_the_holder_to_finish(self) -> None:
        holder = subprocess.Popen([sys.executable, "-c", "import time; time.sleep(4)"])
        self.addCleanup(holder.wait)
        self._hold(holder.pid)
        rc, out = self._python("print('RAN')", wait=60)
        self.assertEqual(rc, 0, out)
        self.assertIn("RAN", out)

    def test_a_dead_holder_is_reclaimed(self) -> None:
        self._hold(self._dead_pid())
        rc, out = self._python("print('RAN')")
        self.assertEqual(rc, 0, out)
        self.assertIn("RAN", out)
        self.assertFalse(self.lock.exists())

    def test_a_lock_without_a_pid_is_held_only_while_it_is_young(self) -> None:
        self._hold(None)
        rc, out = self._python("print('RAN')")
        self.assertEqual(rc, TIMED_OUT, out)
        old = time.time() - 60
        os.utime(self.lock, (old, old))
        rc, out = self._python("print('RAN')")
        self.assertEqual(rc, 0, out)

    def test_a_failing_command_still_frees_the_gpu_and_keeps_its_exit_code(self) -> None:
        rc, out = self._python("import sys; print('oops', file=sys.stderr); sys.exit(7)")
        self.assertEqual(rc, 7, out)
        self.assertEqual(sorted(self.ollama.unloaded), ["nomic-embed-text:latest", "qwen2.5:7b"])
        self.assertFalse(self.lock.exists())

    def test_a_windowed_program_keeps_the_gpu_until_it_closes(self) -> None:
        # PowerShell does not wait for a GUI program (the built game) by itself.
        marker, program = self.tmp / "held.txt", self.tmp / "window.py"
        program.write_text("import os, pathlib, sys, time\ntime.sleep(3)\n"
                           f"pathlib.Path(r'{marker}').write_text(str(os.path.isdir(os.environ['GPU_LOCK_DIR'])))\n"
                           "sys.exit(5)\n", encoding="utf-8")
        rc, out = self._run(str(Path(sys.executable).with_name("pythonw.exe")), str(program))
        self.assertTrue(marker.exists(), "gpu-run returned before the program closed")
        self.assertEqual(marker.read_text(), "True", out)
        self.assertEqual(rc, 5, out)

    def test_release_leaves_a_lock_that_is_no_longer_ours(self) -> None:
        rc, out = self._python(
            "import os, pathlib\n"
            f"(pathlib.Path(os.environ['GPU_LOCK_DIR']) / 'pid').write_text('{os.getpid()}')\n")
        self.assertEqual(rc, 0, out)
        self.assertEqual((self.lock / "pid").read_text().strip(), str(os.getpid()))
        self.assertEqual(self.ollama.unloaded, [], "the new holder may be using them")

    def test_without_ollama_the_command_still_succeeds(self) -> None:
        rc, out = self._python("print('RAN')", ollama="http://127.0.0.1:9")
        self.assertEqual(rc, 0, out)
        self.assertFalse(self.lock.exists())

    def test_an_unknown_command_never_takes_the_lock(self) -> None:
        rc, out = self._run("no-such-command-here")
        self.assertEqual(rc, 2, out)
        self.assertFalse(self.lock.exists())


if __name__ == "__main__":
    unittest.main()
