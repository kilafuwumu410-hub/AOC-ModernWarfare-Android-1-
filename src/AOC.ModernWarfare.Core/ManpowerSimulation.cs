using System;
using System.Collections.Generic;
namespace AOC.ModernWarfare
{
    public sealed class ManpowerSimulation
    {
        public float ReserveDeploymentPerDay { get; set; } = 0.015f;
        public float BaseRecoveryPerDay { get; set; } = 0.0015f;
        public float WarRecoveryMultiplier { get; set; } = 0.35f;
        public void TickDay(IEnumerable<NationState> nations)
        {
            foreach (var n in nations)
            {
                n.ActiveManpower = Math.Max(0, n.ActiveManpower); n.ReserveManpower = Math.Max(0, n.ReserveManpower);
                int deploy = Math.Min(n.ReserveManpower, (int)Math.Floor(n.ReserveManpower * ReserveDeploymentPerDay * Clamp(n.Mobilization, 0f, 2f)));
                n.ReserveManpower -= deploy; n.ActiveManpower += deploy;
                n.ReserveManpower += (int)Math.Floor(Math.Max(0, n.DailyRecruitment) * Clamp(n.IndustrialCapacity, 0.1f, 3f));
                n.ActiveManpower -= Math.Min(n.ActiveManpower, Math.Max(0, n.DailyLosses)); n.DailyLosses = 0;
                float recovery = BaseRecoveryPerDay * (n.AtWar ? WarRecoveryMultiplier : 1f) * Clamp(n.IndustrialCapacity, 0.1f, 3f);
                n.ReserveManpower += (int)Math.Floor(n.TotalManpower * recovery);
            }
        }
        public int CalculateCombatLoss(int engaged, float intensity, float supply, float terrain)
        {
            if (engaged <= 0) return 0;
            float loss = engaged * 0.0025f * Clamp(intensity, 0f, 5f) * (1f + 1f - Clamp(supply, 0f, 1f)) * Clamp(terrain, 0.5f, 2f);
            return Math.Max(0, (int)Math.Ceiling(loss));
        }
        public int CalculatePocketLoss(int manpower, float supply, int days)
        {
            if (manpower <= 0) return 0;
            float rate = 0.005f + (1f - Clamp(supply, 0f, 1f)) * 0.025f + Math.Min(Math.Max(days, 0), 30) * 0.0005f;
            return Math.Min(manpower, Math.Max(1, (int)Math.Ceiling(manpower * rate)));
        }
        private static float Clamp(float v, float min, float max) => Math.Max(min, Math.Min(max, v));
    }
}
