using System.Collections.Generic;
namespace AOC.ModernWarfare
{
    public sealed class FrontManpowerAggregator
    {
        public FrontManpowerSummary Aggregate(IEnumerable<NationState> nations, IEnumerable<string> friendlyIds, IEnumerable<string> enemyIds)
        {
            var friendly = new HashSet<string>(friendlyIds);
            var enemy = new HashSet<string>(enemyIds);
            var result = new FrontManpowerSummary();
            foreach (var n in nations)
            {
                if (friendly.Contains(n.Id)) { result.FriendlyActive += n.ActiveManpower; result.FriendlyReserve += n.ReserveManpower; }
                else if (enemy.Contains(n.Id)) { result.EnemyActive += n.ActiveManpower; result.EnemyReserve += n.ReserveManpower; }
            }
            return result;
        }
    }
}
