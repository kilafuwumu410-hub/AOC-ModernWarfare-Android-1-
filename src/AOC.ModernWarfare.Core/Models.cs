using System;
using System.Collections.Generic;
namespace AOC.ModernWarfare
{
    public sealed class NationState
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public int ActiveManpower { get; set; }
        public int ReserveManpower { get; set; }
        public int DailyRecruitment { get; set; }
        public int DailyLosses { get; set; }
        public float IndustrialCapacity { get; set; } = 1f;
        public float Mobilization { get; set; } = 1f;
        public bool AtWar { get; set; }
        public int TotalManpower => Math.Max(0, ActiveManpower) + Math.Max(0, ReserveManpower);
    }
    public sealed class TerritoryNode
    {
        public string Id { get; set; } = "";
        public string OwnerNationId { get; set; } = "";
        public bool IsSupplyCore { get; set; }
        public bool IsLand { get; set; } = true;
        public bool IsOwnable { get; set; } = true;
        // True only when the live tile object itself and its owner/coordinate fields were captured.
        // Synthetic Core tests default to true; live-map placeholders explicitly set this false.
        public bool IsCaptured { get; set; } = true;
        // A null or unreadable neighbor, conflicting owner, or missing tile reference blocks
        // full-encirclement classification for the component containing this tile.
        public bool HasUnknownBoundaryEdges { get; set; }
        public List<string> Neighbors { get; } = new List<string>();
    }
    public sealed class PocketResult
    {
        public string NationId { get; set; } = "";
        public List<string> TerritoryIds { get; } = new List<string>();
        public List<string> AdjacentEnemyNationIds { get; } = new List<string>();
        public bool IsFullySealed { get; set; }
        public bool IsHeuristic { get; set; }
        public int UnknownBoundaryEdgeCount { get; set; }
        public string DetectionBasis { get; set; } = "";
    }
    public enum AiOrderType { None, Attack, Defend, Reinforce, Regroup }
    public sealed class AiAssessment
    {
        public string NationId { get; set; } = "";
        public string FrontId { get; set; } = "";
        public AiOrderType Order { get; set; }
        public float Confidence { get; set; }
        public string Reason { get; set; } = "";
    }
    public sealed class FrontSnapshot
    {
        public string Id { get; set; } = "";
        public string OwnerNationId { get; set; } = "";
        public string EnemyNationId { get; set; } = "";
        public int FriendlyActive { get; set; }
        public int EnemyActive { get; set; }
        public float StrategicValue { get; set; } = 1f;
        public float SupplyRatio { get; set; } = 1f;
        public float TerrainDefense { get; set; } = 1f;
        public bool ThreatensCapital { get; set; }
    }
    public sealed class FrontManpowerSummary
    {
        public int FriendlyActive { get; set; }
        public int EnemyActive { get; set; }
        public int FriendlyReserve { get; set; }
        public int EnemyReserve { get; set; }
    }
}
