from __future__ import annotations

import collections
import os
import platform
import runpy
import sys


_Uname = collections.namedtuple(
    "uname_result", "system node release version machine processor"
)


def _safe_uname():
    return _Uname("Windows", "localhost", "10", "10", "AMD64", "AMD64")


platform.uname = _safe_uname
platform.processor = lambda: "AMD64"
platform.machine = lambda: "AMD64"
platform.platform = lambda *args, **kwargs: "Windows-10-AMD64"

comfy_root = "C:/Unity/ComfyUI"
os.chdir(comfy_root)
sys.path.insert(0, comfy_root)
sys.argv = [
    "main.py",
    "--listen",
    "127.0.0.1",
    "--port",
    "8188",
    "--disable-dynamic-vram",
    "--disable-auto-launch",
]
runpy.run_path(os.path.join(comfy_root, "main.py"), run_name="__main__")
