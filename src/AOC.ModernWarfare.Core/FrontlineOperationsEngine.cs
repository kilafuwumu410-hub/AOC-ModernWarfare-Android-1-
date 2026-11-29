using System;
using System.Collections.Generic;
using System.Linq;

namespace AOC.ModernWarfare
{
    /// <summary>
    /// Pure simulation layer for modern front sectors. It deliberately has no Unity/IL2CPP
    /// dependencies so it can be unit-tested before a verified game adapter is connected.
    /// </summary>
    public sealed class FrontlineSector
    {
        public string Id { get; set; } = "";
        public List<string> FriendlyNationIds { get; } = new List<string>();
        public List<string> EnemyNationIds { get; } = new List<string>();
        // Raw game combat-efficiency sums; deliberately distinct from soldier headcount.
        public long FriendlyCombatEfficiencyScore { get; set; }
        public long EnemyCombatEfficiencyScore { get; set; }
        public float SupplyRatio { get; set; } = 1f;
        public float TerrainDefense { get; set; } = 1f;
        public float StrategicValue { get; set; } = 1f;
        public float CombatIntensity { get; set; } = 1f;
        public float Entrenchment { get; set; }
        public int DaysHeld { get; set; }
    }

    public sealed class FrontlineOperationsResult
    {
        public FrontManpowerSummary Manpower { get; set; } = new FrontManpowerSummary();
        public float ForceRatio { get; set; }
        public float EffectiveFriendlyStrength { get; set; }
        public float EffectiveEnemyStrength { get; set; }
        public int FriendlyLosses { get; set; }
        public int EnemyLosses { get; set; }
        public string TacticalPosture { get; set; } = "Hold";
    }

    public sealed class PocketForceState
    {
        public string PocketId { get; set; } = "";
        public string NationId { get; set; } = "";
        public int IsolatedActive { get; set; }
        public int IsolatedReserve { get; set; }
        public int DaysIsolated { get; set; }
        public bool IsSealed { get; set; }
        public bool Eliminated => IsolatedActive <= 0 && IsolatedReserve <= 0;
        public int Total => Math.Max(0, IsolatedActive) + Math.Max(0, IsolatedReserve);
    }

    public sealed class FrontlineOperationsEngine
    {
        private readonly FrontManpowerAggregator _aggregator = new FrontManpowerAggregator();
        private readonly ManpowerSimulation _simulation = new ManpowerSimulation();

        public FrontlineOperationsResult Evaluate(FrontlineSector sector, IEnumerable<NationState> nations)
        {
            var result = new FrontlineOperationsResult();
            result.Manpower = _aggregator.Aggregate(nations, sector.FriendlyNationIds, sector.EnemyNationIds);
            result.ForceRatio = result.Manpower.FriendlyActive / (float)Math.Max(1, result.Manpower.EnemyActive);

            float supply = Clamp(sector.SupplyRatio, 0.05f, 1f);
            float terrain = Clamp(sector.TerrainDefense, 0.5f, 2f);
            float entrenchment = Clamp(sector.Entrenchment, 0f, 0.75f);
            result.EffectiveFriendlyStrength = result.Manpower.FriendlyActive * supply * (1f + entrenchment);
            result.EffectiveEnemyStrength = result.Manpower.EnemyActive * terrain;

            if (supply < 0.25f || result.ForceRatio < 0.55f) result.TacticalPosture = "Regroup";
            else if (result.ForceRatio >= 1.6f && supply >= 0.65f) result.TacticalPosture = "Counterattack";
            else if (result.ForceRatio >= 1.1f && supply >= 0.5f) result.TacticalPosture = "Probe";
            else result.TacticalPosture = "Hold";
            return result;
        }

        /// <summary>Apply one simulated combat day to the active manpower pools of participants.</summary>
        public FrontlineOperationsResult TickCombatDay(FrontlineSector sector, IList<NationState> nations)
        {
            var result = Evaluate(sector, nations);
            float intensity = Clamp(sector.CombatIntensity, 0f, 5f);
            int friendlyEngaged = Math.Max(0, result.Manpower.FriendlyActive);
            int enemyEngaged = Math.Max(0, result.Manpower.EnemyActive);
            result.FriendlyLosses = _simulation.CalculateCombatLoss(friendlyEngaged, intensity, sector.SupplyRatio, sector.TerrainDefense);
            result.EnemyLosses = _simulation.CalculateCombatLoss(enemyEngaged, intensity, 1f, 1f);
            ApplyLosses(nations, sector.FriendlyNationIds, result.FriendlyLosses);
            ApplyLosses(nations, sector.EnemyNationIds, result.EnemyLosses);
            sector.DaysHeld = Math.Max(0, sector.DaysHeld) + 1;
            sector.Entrenchment = Clamp(sector.Entrenchment + 0.015f, 0f, 0.75f);
            return result;
        }

        /// <summary>Sealed pockets suffer escalating attrition; open/disputed pockets are untouched.</summary>
        public int TickPocketDay(PocketForceState pocket, float supplyRatio)
        {
            if (!pocket.IsSealed || pocket.Eliminated) return 0;
            pocket.IsolatedActive = Math.Max(0, pocket.IsolatedActive);
            pocket.IsolatedReserve = Math.Max(0, pocket.IsolatedReserve);
            pocket.DaysIsolated = Math.Max(0, pocket.DaysIsolated) + 1;
            int loss = _simulation.CalculatePocketLoss(pocket.Total, supplyRatio, pocket.DaysIsolated);
            int activeLoss = Math.Min(pocket.IsolatedActive, loss);
            pocket.IsolatedActive -= activeLoss;
            pocket.IsolatedReserve -= Math.Min(pocket.IsolatedReserve, loss - activeLoss);
            return loss;
        }

        private static void ApplyLosses(IList<NationState> nations, IList<string> participantIds, int losses)
        {
            if (losses <= 0 || participantIds.Count == 0) return;
            var eligible = new List<NationState>();
            var seen = new HashSet<string>();
            for (int i = 0; i < nations.Count; i++)
            {
                var n = nations[i];
                if (n != null && participantIds.Contains(n.Id) && seen.Add(n.Id) && n.ActiveManpower > 0) eligible.Add(n);
            }
            while (losses > 0 && eligible.Count > 0)
            {
                int share = Math.Max(1, losses / eligible.Count);
                for (int i = eligible.Count - 1; i >= 0 && losses > 0; i--)
                {
                    var n = eligible[i];
                    int applied = Math.Min(Math.Min(share, n.ActiveManpower), losses);
                    n.ActiveManpower -= applied;
                    losses -= applied;
                    if (n.ActiveManpower <= 0) eligible.RemoveAt(i);
                }
            }
        }

        private static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));
    }
}
