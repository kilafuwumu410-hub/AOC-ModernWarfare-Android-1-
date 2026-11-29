from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]

def read(relative: str) -> str:
    path = ROOT / relative
    if not path.is_file():
        raise FileNotFoundError(path)
    return path.read_text(encoding="utf-8")

checks = {
    "game-data reader exists": (ROOT / "src/AOC.ModernWarfare.Core/AocGameDataSnapshotReader.cs").is_file(),
    "troop-manager reader exists": (ROOT / "src/AOC.ModernWarfare.Core/AocTroopManagerSnapshotReader.cs").is_file(),
    "encirclement simulation exists": (ROOT / "src/AOC.ModernWarfare.Core/EncirclementDetector.cs").is_file(),
    "front manpower aggregator exists": (ROOT / "src/AOC.ModernWarfare.Core/FrontManpowerAggregator.cs").is_file(),
    "frontline simulation exists": (ROOT / "src/AOC.ModernWarfare.Core/FrontlineOperationsEngine.cs").is_file(),
    "managed HostProbe source exists": (ROOT / "src/AOC.ModernWarfare.HostProbe/HostProbeBehaviour.cs").is_file(),
    "native runtime source exists for a later isolated milestone": (ROOT / "native/aoc_readonly_runtime.cpp").is_file(),
    "native header exposes no game-write API": "write_field" not in read("native/aoc_readonly_runtime.h").lower(),
}

host = read("src/AOC.ModernWarfare.HostProbe/HostProbeBehaviour.cs")
plugin = read("src/AOC.ModernWarfare.HostProbe/HostProbePlugin.cs")
project = read("src/AOC.ModernWarfare.HostProbe/AOC.ModernWarfare.HostProbe.csproj")
checks["HostProbe version is 0.3.19"] = 'PluginVersion = "0.3.19.0"' in plugin
checks["managed baseline overlay is present"] = "private void OnGUI()" in host
checks["overlay label is 0.3.19 MANAGED BASELINE"] = "AOC Modern Warfare 0.3.19 — MANAGED BASELINE" in host
checks["Unity GUI remains reflection-resolved"] = "UnityEngine.IMGUIModule" in host and "ResolveGuiMethods" in host
checks["baseline marker emitted"] = "[AOC-MW-MANAGED-BASELINE] NATIVE_DISABLED" in host
checks["HostProbe has no native P/Invoke"] = "DllImport" not in host and "NativeLibrary" not in host
checks["HostProbe has no IL2CPP runtime bridge"] = "Il2CppReadOnlyRuntime" not in host and "AocNativeLibraryBootstrap" not in host
checks["HostProbe has no worker-thread startup path"] = "System.Threading" not in host and "new Thread" not in host and "ThreadPool" not in host
checks["HostProbe has no filesystem trace side effect"] = "AocProbeFileTrace" not in (host + plugin)
checks["HostProbe no longer depends on Core assembly"] = "ProjectReference" not in project and "AOC.ModernWarfare.Core.csproj" not in project
checks["legacy native bootstrap excluded from baseline compile"] = '<Compile Remove="AocNativeLibraryBootstrap.cs" />' in project
checks["plugin load marker is emitted"] = "[AOC-MW-MANAGED-BASELINE] PLUGIN_LOAD" in plugin

update_start = host.find("private void Update()")
update_end = host.find("private void OnGUI()", update_start + 1)
update_body = host[update_start:update_end] if update_start >= 0 and update_end > update_start else ""
checks["Unity Update method found"] = bool(update_body)
checks["Update does not call native initializer"] = "TryInitializeLiveRuntime(" not in update_body
checks["Update does not capture live snapshots"] = "CaptureLiveSnapshot(" not in update_body
checks["Update does not configure native resolver"] = "AocNativeLibraryBootstrap.Configure(" not in update_body
checks["Update emits stable native-disabled state"] = "MANAGED_ONLY_NATIVE_DISABLED" in update_body or "NATIVE_DISABLED" in update_body

packager = read("tools/package_candidate_modpack.py")
checks["package manifest version is 0.3.19"] = '"version": "0.3.19-managed-baseline"' in packager
checks["package declares one plugin mod"] = '"modCount": 1' in packager
checks["package has no Core DLL dependency"] = "AOC.ModernWarfare.Core.dll" not in packager
checks["package rejects native shared libraries"] = 'endswith((".so", ".dylib"' in packager

workflow = read(".github/workflows/core-static-check.yml")
checks["CI artifact names are 0.3.19"] = (
    "aoc-modern-warfare-0.3.19-hostprobe-candidate" in workflow
    and "aoc-modern-warfare-0.3.19-managed-baseline-modpack" in workflow
)
checks["CI package output is 0.3.19"] = "AOC_ModernWarfare_0.3.19_ManagedBaseline_Modpack.zip" in workflow
checks["CI package job depends only on HostProbe"] = "needs: [hostprobe-candidate-build]" in workflow


graph_reader = read("src/AOC.ModernWarfare.Core/AocTerritoryGraphSnapshotReader.cs")
game_reader = read("src/AOC.ModernWarfare.Core/AocGameDataSnapshotReader.cs")
troop_reader = read("src/AOC.ModernWarfare.Core/AocTroopManagerSnapshotReader.cs")
detector = read("src/AOC.ModernWarfare.Core/EncirclementDetector.cs")
schema = read("src/AOC.ModernWarfare.Core/RuntimeSchemaValidator.cs")
inspector = read("src/AOC.ModernWarfare.Core/Il2CppRuntimeInspector.cs")
checks["LandTile graph reader is present"] = "class AocTerritoryGraphSnapshotReader" in graph_reader
checks["graph reader validates List<LandTile> at runtime"] = "expected List<LandTile>" in graph_reader and 'ReadObjectList(nation, fieldName, AocTerritoryGraphSnapshot.RuntimeTypeName)' in graph_reader
checks["graph reader captures all four real tile neighbors"] = all(x in graph_reader for x in ['"pright"', '"pleft"', '"pup"', '"pdown"'])
checks["graph reader reads live current tile owner"] = 'ReadObject(tile, "_owner", "NationBase")' in graph_reader
checks["graph reader treats null edges as unknown"] = "NullNeighborEdgeCount" in graph_reader and "HasUnknownBoundaryEdges = true" in graph_reader
checks["GameData snapshot integrates territory graph"] = "AocTerritoryGraphSnapshotReader(_runtime).Capture(nationHandles)" in game_reader
checks["runtime inventory includes target LandTile type"] = '"LandTile"' in inspector
checks["runtime schema validates LandTile and NationBase"] = '"LandTile"' in schema and '"NationBase"' in schema
checks["WarBorder reader captures opposing countries"] = 'ReadObject(borders[i], "nation", "NationBase")' in troop_reader and 'ReadObject(borders[i], "enemy", "NationBase")' in troop_reader
checks["WarBorder unitsByTile runtime type is not assumed"] = 'GetFieldType(borders[i], "unitsByTile")' in troop_reader
checks["live pocket detector requires verified hostile edges"] = (
    "DetectFullySealedComponents" in detector
    and "node.HasUnknownBoundaryEdges" in detector
    and "hostiles.Contains(neighbor.OwnerNationId)" in detector
    and "IsHeuristic = true" in detector
)
checks["live country tile counts are not labelled manpower"] = (
    "OwnedTileCount" in game_reader and "OccupiedTileCount" in game_reader
    and "not a verified soldier headcount" in game_reader
)


# The target game's combat-efficiency rating is a separate force score, not a manpower field.
frontline = read("src/AOC.ModernWarfare.Core/FrontlineOperationsEngine.cs")
schema = read("src/AOC.ModernWarfare.Core/RuntimeSchemaValidator.cs")
tests = read("tests/AOC.ModernWarfare.Core.Tests/Program.cs")
checks["frontline stores combat-efficiency scores separately from manpower"] = (
    "FriendlyCombatEfficiencyScore" in frontline and "EnemyCombatEfficiencyScore" in frontline
)
checks["war participants aggregate raw CE scores per side"] = (
    "FriendlyCombatEfficiencyScore +=" in game_reader
    and "EnemyCombatEfficiencyScore +=" in game_reader
)
checks["schema validates target CE and troop-visual method names"] = (
    "GetDisplayCE" in schema and "DisplayCEtoInternal" in schema
    and "CEToStep" in schema and "UpdateWarBorder" in schema
)
checks["CE and troop-visual game methods are not invoked by read-only reader"] = (
    ".ModifyCE(" not in game_reader and ".IncreaseCE(" not in game_reader
    and ".DecreaseCE(" not in game_reader and ".CEToStep(" not in game_reader
)
checks["multi-country raw CE aggregation has a behavior test"] = (
    "multi-country raw combat-efficiency score is aggregated by war side" in tests
)


live_snapshot = read("src/AOC.ModernWarfare.Core/AocLiveSnapshotCoordinator.cs")
checks["snapshot diagnostics report per-war raw CE side scores"] = "war_ce_raw_scores" in live_snapshot

failed = [name for name, ok in checks.items() if not ok]
for name, ok in checks.items():
    print(("PASS" if ok else "FAIL") + ": " + name)
print(f"\nRESULT: {len(checks)-len(failed)}/{len(checks)} source-contract checks passed")
if failed:
    print("Failed checks: " + ", ".join(failed), file=sys.stderr)
    raise SystemExit(1)
