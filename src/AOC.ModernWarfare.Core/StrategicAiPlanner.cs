using System;
namespace AOC.ModernWarfare
{
    public sealed class StrategicAiPlanner
    {
        public AiAssessment Evaluate(FrontSnapshot f)
        {
            float ratio = Math.Max(0, f.FriendlyActive) / (float)Math.Max(1, f.EnemyActive);
            float supply = Clamp(f.SupplyRatio, 0f, 1f);
            var a = new AiAssessment { NationId = f.OwnerNationId, FrontId = f.Id };
            if (supply < 0.25f || ratio < 0.55f) { a.Order = f.ThreatensCapital ? AiOrderType.Reinforce : AiOrderType.Regroup; a.Confidence = 0.8f; a.Reason = "Force ratio or supply too low; reinforce or preserve the formation."; }
            else if (f.ThreatensCapital || f.StrategicValue >= 2.2f) { a.Order = AiOrderType.Defend; a.Confidence = 0.82f; a.Reason = "Protect capital or high-value territory."; }
            else if (ratio >= 1.6f && supply >= 0.65f) { a.Order = AiOrderType.Attack; a.Confidence = Clamp(0.65f + (ratio - 1.6f) * 0.12f, 0f, 0.95f); a.Reason = "Local superiority and sufficient supply."; }
            else { a.Order = AiOrderType.Defend; a.Confidence = 0.6f; a.Reason = "Hold the line pending a favorable opportunity."; }
            return a;
        }
        private static float Clamp(float v, float min, float max) => Math.Max(min, Math.Min(max, v));
    }
}