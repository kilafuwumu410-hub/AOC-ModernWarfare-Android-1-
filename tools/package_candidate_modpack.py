#!/usr/bin/env python3
"""Package the CI-built HostProbe/Core DLLs and ARM64 sidecar into an import ZIP.

Usage:
  python tools/package_candidate_modpack.py \
    --hostprobe HostProbeCandidate.zip \
    --native Arm64NativeArtifact.zip \
    --output AOC_ModernWarfare_0.3.16_Candidate_Modpack.zip

This creates a candidate only; it does not certify launcher/device compatibility.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import shutil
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
    parser.add_argument("--native", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()

    for path in (args.hostprobe, args.native):
        if not path.is_file():
            raise FileNotFoundError(path)

    with tempfile.TemporaryDirectory(prefix="aocmw-pack-") as tmp:
        root = Path(tmp)
        pack = root / "AOC_ModernWarfare_0.3.16"
        plugins = pack / "plugins"
        plugins.mkdir(parents=True)

        with zipfile.ZipFile(args.hostprobe) as host:
            (plugins / "AOC.ModernWarfare.HostProbe.dll").write_bytes(
                require_member(host, "/AOC.ModernWarfare.HostProbe.dll")
            )
            (plugins / "AOC.ModernWarfare.Core.dll").write_bytes(
                require_member(host, "/AOC.ModernWarfare.Core.dll")
            )
        with zipfile.ZipFile(args.native) as native:
            (plugins / "libaoc_readonly_runtime.so").write_bytes(
                require_member(native, "libaoc_readonly_runtime.so")
            )

        manifest = {
            "name": "AOC Modern Warfare 0.3.16 Candidate",
            "packageName": "com.JoySparkGames.AgesofConflict",
            "createdAt": int(time.time() * 1000),
            "modCount": 2,
            "version": "0.3.16-candidate",
            "description": (
                "Read-only diagnostics candidate. Public framework candidate build; "
                "exact launcher v1.0.0-ci.2 and device compatibility are unverified."
            ),
            "mods": ["AOC.ModernWarfare.HostProbe.dll", "AOC.ModernWarfare.Core.dll"],
        }
        (pack / "modpack.json").write_text(
            json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
        )
        (pack / "README_CN.txt").write_text(
            "候选只读测试包。尚未证明与目标手机 Launcher v1.0.0-ci.2 完全兼容。"
            "首次运行只验证 PLUGIN_LOAD、UNITY_UPDATE_FIRST、READONLY_RUNTIME_READY "
            "和只读快照；不写入游戏状态。失败时停用并恢复原模组包。\n",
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
        required = [
            "modpack.json",
            "plugins/AOC.ModernWarfare.HostProbe.dll",
            "plugins/AOC.ModernWarfare.Core.dll",
            "plugins/libaoc_readonly_runtime.so",
        ]
        names = check.namelist()
        for suffix in required:
            if not any(name.endswith(suffix) for name in names):
                raise RuntimeError(f"Pack is missing {suffix}")

    digest = hashlib.sha256(args.output.read_bytes()).hexdigest()
    args.output.with_suffix(args.output.suffix + ".sha256").write_text(
        f"{digest}  {args.output.name}\n", encoding="ascii"
    )
    print(f"Created {args.output} ({args.output.stat().st_size} bytes)")
    print(f"SHA-256 {digest}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
