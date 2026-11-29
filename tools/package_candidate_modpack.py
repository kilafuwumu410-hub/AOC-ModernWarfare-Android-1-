#!/usr/bin/env python3
"""Package the managed-only 0.3.18 safe-mode candidate.

The safe-mode ZIP deliberately excludes all native .so files. Native loading
must stay disabled until the device's pre-menu crash is isolated.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import tempfile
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

    with tempfile.TemporaryDirectory(prefix="aocmw-safe-pack-") as tmp:
        root = Path(tmp)
        pack = root / "AOC_ModernWarfare_0.3.18"
        plugins = pack / "plugins"
        plugins.mkdir(parents=True)

        with zipfile.ZipFile(args.hostprobe) as host:
            (plugins / "AOC.ModernWarfare.HostProbe.dll").write_bytes(
                require_member(host, "/AOC.ModernWarfare.HostProbe.dll")
            )
            (plugins / "AOC.ModernWarfare.Core.dll").write_bytes(
                require_member(host, "/AOC.ModernWarfare.Core.dll")
            )

        manifest = {
            "name": "AOC Modern Warfare 0.3.18 SAFE MODE",
            "packageName": "com.JoySparkGames.AgesofConflict",
            "createdAt": 0,
            "modCount": 2,
            "version": "0.3.18-safe-mode",
            "description": (
                "Managed-only diagnostic isolation build. Native sidecars are intentionally "
                "excluded; no IL2CPP native loading or live snapshot is attempted."
            ),
            "mods": ["AOC.ModernWarfare.HostProbe.dll", "AOC.ModernWarfare.Core.dll"],
        }
        (pack / "modpack.json").write_text(
            json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
        )
        (pack / "README_CN.txt").write_text(
            "0.3.18 SAFE MODE：仅包含托管 DLL，不包含任何 .so 原生库。"
            "本版只验证游戏能否安全进入主菜单、插件是否加载及 Unity Update 是否运行。"
            "不执行原生库加载、不读取 IL2CPP 实时数据、不修改游戏状态。\n",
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
            "plugins/AOC.ModernWarfare.Core.dll",
            "README_CN.txt",
        ]
        for suffix in required:
            if not any(name.endswith(suffix) for name in names):
                raise RuntimeError(f"Pack is missing {suffix}")
        if any(name.lower().endswith((".so", ".dylib", ".dll.config")) for name in names):
            raise RuntimeError("Safe-mode package unexpectedly contains a native/shared-library payload")
        manifest_name = next(name for name in names if name.endswith("modpack.json"))
        manifest = json.loads(check.read(manifest_name).decode("utf-8"))
        if manifest.get("version") != "0.3.18-safe-mode":
            raise RuntimeError("Unexpected safe-mode manifest version")

    digest = hashlib.sha256(args.output.read_bytes()).hexdigest()
    args.output.with_suffix(args.output.suffix + ".sha256").write_text(
        f"{digest}  {args.output.name}\n", encoding="ascii"
    )
    print(f"Created managed-only safe-mode package {args.output} ({args.output.stat().st_size} bytes)")
    print(f"SHA-256 {digest}")
    print("PASS: no native .so payload included")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
