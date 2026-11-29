from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
source = ROOT / "src/AOC.ModernWarfare.Core/FrontlineOperationsEngine.cs"
text = source.read_text(encoding="utf-8")
checks = {
    "multi-nation side aggregation": "_aggregator.Aggregate(nations, sector.FriendlyNationIds, sector.EnemyNationIds)" in text,
    "supply affects friendly strength": "* supply * (1f + entrenchment)" in text,
    "terrain affects enemy strength": "* terrain" in text,
    "sealed pocket gate": "if (!pocket.IsSealed || pocket.Eliminated) return 0;" in text,
    "pocket attrition applied to active then reserve": "pocket.IsolatedReserve -= Math.Min(pocket.IsolatedReserve, loss - activeLoss);" in text,
    "active losses bounded": "Math.Min(Math.Min(share, n.ActiveManpower), losses)" in text,
    "duplicate participant guard": "seen.Add(n.Id)" in text,
}
for name, ok in checks.items():
    print(("PASS" if ok else "FAIL") + ": " + name)
if not all(checks.values()):
    raise SystemExit(1)
print(f"{len(checks)}/{len(checks)} contract checks passed (static source checks; not a C# compile).")
