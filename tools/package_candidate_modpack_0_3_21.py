#!/usr/bin/env python3
"""Package the 0.3.21 manual, read-only live diagnostic candidate."""
from __future__ import annotations

import argparse
import hashlib
import json
import tempfile
import time
import zipfile
from pathlib import Path


def require_file(path: Path, label: str) -> bytes:
    if not path.is_file():
        raise FileNotFoundError(f"Missing {label}: {path}")
    data = path.read_bytes()
    if not data:
        raise ValueError(f"{label} is empty: {path}")
    return data


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--hostprobe", required=True, type=Path)
    parser.add_argument("--core", required=True, type=Path)
    parser.add_argument("--native", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()

    host = require_file(args.hostprobe, "HostProbe assembly")
    core = require_file(args.core, "Core assembly")
    native = require_file(args.native, "Android ARM64 native sidecar")

    with tempfile.TemporaryDirectory(prefix="aocmw-live-diagnostic-") as tmp:
        root = Path(tmp)
        pack = root / "AOC_ModernWarfare_0.3.21"
        plugins = pack / "plugins"
        plugins.mkdir(parents=True)

        (plugins / "AOC.ModernWarfare.HostProbe.dll").write_bytes(host)
        (plugins / "AOC.ModernWarfare.Core.dll").write_bytes(core)
        (plugins / "libaoc_readonly_runtime.so").write_bytes(native)

        manifest = {
            "name": "AOC Modern Warfare 0.3.21 MANUAL LIVE DIAGNOSTIC",
            "packageName": "com.JoySparkGames.AgesofConflict",
            "createdAt": int(time.time() * 1000),
            "modCount": 2,
            "version": "0.3.21-manual-live-diagnostic",
            "description": (
                "Opt-in read-only live diagnostic for Ages of Conflict 4.5.2 ARM64. "
                "Native loading is OFF until the user presses the in-game button. "
                "No game-state write API or gameplay mutation is included."
            ),
            "mods": [
                "AOC.ModernWarfare.HostProbe.dll",
                "AOC.ModernWarfare.Core.dll",
            ],
            "nativeLibraries": ["libaoc_readonly_runtime.so"],
        }
        (pack / "modpack.json").write_text(
            json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
        )
        (pack / "README_CN.txt").write_text(
            "AOC Modern Warfare 0.3.21 手动实时诊断候选版\n"
            "目标：Ages of Conflict 4.5.2 / Unity 6000.3.8f1 / Android ARM64。\n"
            "重要：插件启动时不会加载原生库。进入游戏后，必须由玩家手动点击面板中的 "
            "START READ-ONLY DIAGNOSTIC 才会尝试加载。\n"
            "REFRESH GAME DATA 读取 Nation / War / TroopManager；SCAN MAP GRAPH "
            "会额外扫描 LandTile 邻接图，可能短暂卡顿，建议先保存测试存档。\n"
            "本版本只读，不修改国家、战争、地块、兵力、存档或游戏单位。\n"
            "combatEfficiency 只显示为 CE 分值，不代表士兵人数；TroopManager 全局计数也不是国家兵力。\n"
            "若手动加载阶段崩溃，请禁用本版本并恢复 0.3.19 托管基线。\n",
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
        names = set(check.namelist())
        required = {
            "AOC_ModernWarfare_0.3.21/modpack.json",
            "AOC_ModernWarfare_0.3.21/README_CN.txt",
            "AOC_ModernWarfare_0.3.21/plugins/AOC.ModernWarfare.HostProbe.dll",
            "AOC_ModernWarfare_0.3.21/plugins/AOC.ModernWarfare.Core.dll",
            "AOC_ModernWarfare_0.3.21/plugins/libaoc_readonly_runtime.so",
        }
        missing = required - names
        if missing:
            raise RuntimeError(f"Package is missing: {sorted(missing)}")
        dlls = sorted(n for n in names if n.lower().endswith(".dll"))
        expected_dlls = sorted([
            "AOC_ModernWarfare_0.3.21/plugins/AOC.ModernWarfare.HostProbe.dll",
            "AOC_ModernWarfare_0.3.21/plugins/AOC.ModernWarfare.Core.dll",
        ])
        if dlls != expected_dlls:
            raise RuntimeError(f"Unexpected managed assembly list: {dlls}")
        manifest_path = "AOC_ModernWarfare_0.3.21/modpack.json"
        manifest = json.loads(check.read(manifest_path).decode("utf-8"))
        if manifest.get("version") != "0.3.21-manual-live-diagnostic" or manifest.get("modCount") != 2:
            raise RuntimeError("Unexpected 0.3.21 manifest metadata")
        native_member = "AOC_ModernWarfare_0.3.21/plugins/libaoc_readonly_runtime.so"
        if check.getinfo(native_member).file_size < 4096:
            raise RuntimeError("Native sidecar is unexpectedly small")

    digest = hashlib.sha256(args.output.read_bytes()).hexdigest()
    args.output.with_suffix(args.output.suffix + ".sha256").write_text(
        f"{digest}  {args.output.name}\n", encoding="ascii"
    )
    print(f"Created manual live diagnostic modpack: {args.output} ({args.output.stat().st_size} bytes)")
    print(f"SHA-256 {digest}")
    print("PASS: HostProbe + Core + ARM64 read-only sidecar; manual native activation only")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
