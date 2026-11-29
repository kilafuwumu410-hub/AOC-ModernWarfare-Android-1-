using System;
using System.Collections.Generic;
using AOC.ModernWarfare;

internal static class Program
{
    private static int _passed;
    private static int _failed;

    private static void Check(string name, bool condition)
    {
        if (condition) { Console.WriteLine("PASS: " + name); _passed++; }
        else { Console.WriteLine("FAIL: " + name); _failed++; }
    }

    private static TerritoryNode Node(string id, string owner)
    {
        return new TerritoryNode { Id = id, OwnerNationId = owner, IsLand = true, IsOwnable = true, IsCaptured = true };
    }

    private static Dictionary<string, TerritoryNode> BuildLivePocketMap(
        string secondBoundaryOwner = "B",
        bool unknownPocketEdge = false,
        bool connectPocketToMainland = false)
    {
        var map = new Dictionary<string, TerritoryNode>(StringComparer.Ordinal)
        {
            ["main-1"] = Node("main-1", "A"),
            ["main-2"] = Node("main-2", "A"),
            ["main-3"] = Node("main-3", "A"),
            ["pocket"] = Node("pocket", "A"),
            ["enemy-1"] = Node("enemy-1", "B"),
            ["enemy-2"] = Node("enemy-2", secondBoundaryOwner)
        };
        map["main-1"].Neighbors.Add("main-2");
        map["main-2"].Neighbors.Add("main-1");
        map["main-2"].Neighbors.Add("main-3");
        map["main-3"].Neighbors.Add("main-2");
        map["pocket"].Neighbors.Add("enemy-1");
        map["pocket"].Neighbors.Add("enemy-2");
        if (unknownPocketEdge) map["pocket"].HasUnknownBoundaryEdges = true;
        if (connectPocketToMainland)
        {
            map["pocket"].Neighbors.Add("main-1");
            map["main-1"].Neighbors.Add("pocket");
        }
        return map;
    }

    private static void Main()
    {
        var nations = new List<NationState>
        {
            new NationState { Id = "A", ActiveManpower = 1000, ReserveManpower = 300 },
            new NationState { Id = "B", ActiveManpower = 500, ReserveManpower = 100 },
            new NationState { Id = "C", ActiveManpower = 800, ReserveManpower = 200 },
            new NationState { Id = "D", ActiveManpower = 250, ReserveManpower = 50 }
        };
        var liveGame = new AocGameRuntimeSnapshot();
        liveGame.Nations.Add(new AocRuntimeNation { NumericId = 1, Name = "A", CombatEfficiency = 35 });
        liveGame.Nations.Add(new AocRuntimeNation { NumericId = 2, Name = "B", CombatEfficiency = 45 });
        liveGame.Nations.Add(new AocRuntimeNation { NumericId = 3, Name = "C", CombatEfficiency = 20 });
        liveGame.Nations.Add(new AocRuntimeNation { NumericId = 4, Name = "D", CombatEfficiency = 15 });
        var liveWar = new AocRuntimeWar { SnapshotIndex = 0 };
        liveWar.Attackers.AddRange(new[] { 1, 2 });
        liveWar.Defenders.AddRange(new[] { 3, 4 });
        liveGame.Wars.Add(liveWar);
        List<FrontlineSector> liveSectors = liveGame.CreateWarParticipantSectors();
        Check("multi-country raw combat-efficiency score is aggregated by war side",
            liveSectors.Count == 1 &&
            liveSectors[0].FriendlyCombatEfficiencyScore == 80 &&
            liveSectors[0].EnemyCombatEfficiencyScore == 35);

        var aggregator = new FrontManpowerAggregator();
        FrontManpowerSummary summary = aggregator.Aggregate(nations,
            new[] { "A", "B" }, new[] { "C", "D" });
        Check("multi-country friendly active aggregation", summary.FriendlyActive == 1500);
        Check("multi-country enemy active aggregation", summary.EnemyActive == 1050);
        Check("reserve pools aggregated separately", summary.FriendlyReserve == 400 && summary.EnemyReserve == 250);

        var map = new Dictionary<string, TerritoryNode>(StringComparer.Ordinal)
        {
            ["core"] = new TerritoryNode { Id = "core", OwnerNationId = "A", IsSupplyCore = true },
            ["pocket"] = new TerritoryNode { Id = "pocket", OwnerNationId = "A" },
            ["red-1"] = new TerritoryNode { Id = "red-1", OwnerNationId = "B" },
            ["red-2"] = new TerritoryNode { Id = "red-2", OwnerNationId = "B" }
        };
        map["core"].Neighbors.Add("pocket");
        map["pocket"].Neighbors.Add("core");
        map["pocket"].Neighbors.Add("red-1");
        map["pocket"].Neighbors.Add("red-2");
        map["red-1"].Neighbors.Add("pocket");
        map["red-2"].Neighbors.Add("pocket");
        List<PocketResult> pockets = new EncirclementDetector().Detect(map, "A");
        Check("supply-connected territory is not classified as pocket", pockets.Count == 0);

        var isolatedMap = new Dictionary<string, TerritoryNode>(StringComparer.Ordinal)
        {
            ["core"] = new TerritoryNode { Id = "core", OwnerNationId = "A", IsSupplyCore = true },
            ["pocket"] = new TerritoryNode { Id = "pocket", OwnerNationId = "A" },
            ["red-1"] = new TerritoryNode { Id = "red-1", OwnerNationId = "B" },
            ["red-2"] = new TerritoryNode { Id = "red-2", OwnerNationId = "B" }
        };
        isolatedMap["pocket"].Neighbors.Add("red-1");
        isolatedMap["pocket"].Neighbors.Add("red-2");
        isolatedMap["red-1"].Neighbors.Add("pocket");
        isolatedMap["red-2"].Neighbors.Add("pocket");
        pockets = new EncirclementDetector().Detect(isolatedMap, "A");
        Check("disconnected hostile-surrounded territory is detected", pockets.Count == 1 && pockets[0].IsFullySealed);
        Check("pocket records enemy neighbors", pockets.Count == 1 && pockets[0].AdjacentEnemyNationIds.Count == 1 && pockets[0].AdjacentEnemyNationIds[0] == "B");

        var liveDetector = new EncirclementDetector();
        pockets = liveDetector.DetectFullySealedComponents(BuildLivePocketMap(), "A", new[] { "B" });
        Check("live-map detector recognizes a smaller fully hostile-enclosed component",
            pockets.Count == 1 && pockets[0].IsFullySealed && pockets[0].IsHeuristic);
        pockets = liveDetector.DetectFullySealedComponents(BuildLivePocketMap(""), "A", new[] { "B" });
        Check("unowned/neutral boundary blocks full encirclement",
            pockets.Count == 1 && !pockets[0].IsFullySealed && pockets[0].UnknownBoundaryEdgeCount > 0);
        pockets = liveDetector.DetectFullySealedComponents(BuildLivePocketMap("C"), "A", new[] { "B" });
        Check("non-participant country boundary blocks full encirclement",
            pockets.Count == 1 && !pockets[0].IsFullySealed);
        pockets = liveDetector.DetectFullySealedComponents(BuildLivePocketMap(unknownPocketEdge: true), "A", new[] { "B" });
        Check("unknown tile edge blocks full encirclement",
            pockets.Count == 1 && !pockets[0].IsFullySealed && pockets[0].UnknownBoundaryEdgeCount > 0);
        pockets = liveDetector.DetectFullySealedComponents(BuildLivePocketMap(connectPocketToMainland: true), "A", new[] { "B" });
        Check("open land corridor reconnects the component to the mainland",
            pockets.Count == 0);

        var engine = new FrontlineOperationsEngine();
        var sealedPocket = new PocketForceState { PocketId = "p1", NationId = "A", IsolatedActive = 1000, IsolatedReserve = 100, IsSealed = true };
        int loss = engine.TickPocketDay(sealedPocket, 0.1f);
        Check("sealed pocket suffers attrition", loss > 0 && sealedPocket.Total < 1100);
        var openPocket = new PocketForceState { PocketId = "p2", NationId = "A", IsolatedActive = 1000, IsolatedReserve = 100, IsSealed = false };
        int openLoss = engine.TickPocketDay(openPocket, 0f);
        Check("unsealed pocket is not attrited", openLoss == 0 && openPocket.Total == 1100);

        var strongFront = new FrontSnapshot
        {
            Id = "front-1", OwnerNationId = "A", EnemyNationId = "B",
            FriendlyActive = 2000, EnemyActive = 800, SupplyRatio = 0.9f, StrategicValue = 1f
        };
        AiAssessment ai = new StrategicAiPlanner().Evaluate(strongFront);
        Check("local superiority plus supply recommends attack", ai.Order == AiOrderType.Attack);

        var weakFront = new FrontSnapshot
        {
            Id = "front-2", OwnerNationId = "A", EnemyNationId = "B",
            FriendlyActive = 300, EnemyActive = 1000, SupplyRatio = 0.2f, StrategicValue = 1f
        };
        ai = new StrategicAiPlanner().Evaluate(weakFront);
        Check("weak and undersupplied front recommends regroup", ai.Order == AiOrderType.Regroup);

        Console.WriteLine($"RESULT: {_passed}/{_passed + _failed} Core behavior checks passed");
        if (_failed != 0) Environment.ExitCode = 1;
    }
}
