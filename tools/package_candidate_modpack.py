#!/usr/bin/env python3
"""Package the 0.3.19 managed-only startup baseline."""
from __future__ import annotations

import argparse
import hashlib
import json
import tempfile
import time
import zipfile
from pathlib import Path


def require_member(archive: zipfile.ZipFile, suffix: str) -> bytes:
    matches = [name for name in archive.namelist() if name.endswith(suffix)]
    if len(matches) != 1:
        raise ValueError(f"Expected exactly one {suffix!r} in {archive.filename}, found {len(matches)}")
    return archive.read(matches[0])


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--hostprobe", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()

    if not args.hostprobe.is_file():
        raise FileNotFoundError(args.hostprobe)

    with tempfile.TemporaryDirectory(prefix="aocmw-managed-pack-") as tmp:
        root = Path(tmp)
        pack = root / "AOC_ModernWarfare_0.3.19"
        plugins = pack / "plugins"
        plugins.mkdir(parents=True)

        with zipfile.ZipFile(args.hostprobe) as host:
            (plugins / "AOC.ModernWarfare.HostProbe.dll").write_bytes(
                require_member(host, "/AOC.ModernWarfare.HostProbe.dll")
            )

        manifest = {
            "name": "AOC Modern Warfare 0.3.19 MANAGED BASELINE",
            "packageName": "com.JoySparkGames.AgesofConflict",
            "createdAt": int(time.time() * 1000),
            "modCount": 1,
            "version": "0.3.19-managed-baseline",
            "description": (
                "Minimal managed-only startup test. It contains one BepInEx plugin DLL; "
                "no Core assembly, native sidecar, IL2CPP access, worker thread, or gameplay write."
            ),
            "mods": ["AOC.ModernWarfare.HostProbe.dll"],
        }
        (pack / "modpack.json").write_text(
            json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
        )
        (pack / "README_CN.txt").write_text(
            "0.3.19 托管稳定性基线：只含 HostProbe.dll。\n"
            "不包含 Core.dll、任何 .so/.dylib，不创建后台线程，不访问 IL2CPP，不修改游戏状态。\n"
            "用于确认插件加载、Unity Update 和诊断面板能否稳定运行。\n",
            encoding="utf-8",
        )

        args.output.parent.mkdir(parents=True, exist_ok=True)
        with zipfile.ZipFile(args.output, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as out:
            for file in sorted(pack.rglob("*")):
                if file.is_file():
                    out.write(file, file.relative_to(root).as_posix())

    with zipfile.ZipFile(args.output) as check:
        bad = check.testzip()
        if bad:
            raise zipfile.BadZipFile(f"CRC failure: {bad}")
        names = check.namelist()
        required = [
            "modpack.json",
            "plugins/AOC.ModernWarfare.HostProbe.dll",
            "README_CN.txt",
        ]
        for suffix in required:
            if not any(name.endswith(suffix) for name in names):
                raise RuntimeError(f"Pack is missing {suffix}")
        if any(name.lower().endswith((".so", ".dylib", ".dll.config")) for name in names):
            raise RuntimeError("Managed-only package unexpectedly contains a native/shared-library payload")
        dlls = [name for name in names if name.lower().endswith(".dll")]
        if dlls != ["AOC_ModernWarfare_0.3.19/plugins/AOC.ModernWarfare.HostProbe.dll"]:
            raise RuntimeError(f"Unexpected managed assembly list: {dlls}")
        manifest_name = next(name for name in names if name.endswith("modpack.json"))
        manifest = json.loads(check.read(manifest_name).decode("utf-8"))
        if manifest.get("version") != "0.3.19-managed-baseline" or manifest.get("modCount") != 1:
            raise RuntimeError("Unexpected managed-baseline manifest")

    digest = hashlib.sha256(args.output.read_bytes()).hexdigest()
    args.output.with_suffix(args.output.suffix + ".sha256").write_text(
        f"{digest}  {args.output.name}\n", encoding="ascii"
    )
    print(f"Created one-DLL managed baseline {args.output} ({args.output.stat().st_size} bytes)")
    print(f"SHA-256 {digest}")
    print("PASS: one managed DLL; no Core DLL, .so, .dylib, or config sidecar")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
