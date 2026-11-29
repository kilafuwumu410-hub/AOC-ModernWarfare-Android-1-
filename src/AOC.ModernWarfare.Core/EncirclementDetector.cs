using System.Collections.Generic;
using System.Linq;
namespace AOC.ModernWarfare
{
    /// <summary>Graph-based pocket detector. A disconnected component is fully sealed only when every exposed edge is hostile.</summary>
    public sealed class EncirclementDetector
    {
        public List<PocketResult> Detect(IReadOnlyDictionary<string, TerritoryNode> map, string nationId)
        {
            var reachable = new HashSet<string>();
            var queue = new Queue<string>();
            foreach (var n in map.Values)
                if (n.OwnerNationId == nationId && n.IsSupplyCore && reachable.Add(n.Id)) queue.Enqueue(n.Id);
            while (queue.Count > 0)
            {
                var n = map[queue.Dequeue()];
                foreach (var id in n.Neighbors)
                    if (map.TryGetValue(id, out var next) && next.OwnerNationId == nationId && reachable.Add(id)) queue.Enqueue(id);
            }

            var unseen = new HashSet<string>(map.Values.Where(n => n.OwnerNationId == nationId && !reachable.Contains(n.Id)).Select(n => n.Id));
            var results = new List<PocketResult>();
            while (unseen.Count > 0)
            {
                var seed = unseen.First(); unseen.Remove(seed);
                var q = new Queue<string>(); q.Enqueue(seed);
                var pocket = new PocketResult { NationId = nationId };
                var hostile = new HashSet<string>();
                bool hasExposedEdge = false;
                bool everyEdgeHostile = true;
                while (q.Count > 0)
                {
                    var id = q.Dequeue();
                    pocket.TerritoryIds.Add(id);
                    var node = map[id];
                    foreach (var neighborId in node.Neighbors)
                    {
                        if (!map.TryGetValue(neighborId, out var neighbor))
                        {
                            hasExposedEdge = true; everyEdgeHostile = false; continue;
                        }
                        if (neighbor.OwnerNationId == nationId)
                        {
                            if (unseen.Remove(neighborId)) q.Enqueue(neighborId);
                        }
                        else
                        {
                            hasExposedEdge = true;
                            if (string.IsNullOrWhiteSpace(neighbor.OwnerNationId)) everyEdgeHostile = false;
                            else hostile.Add(neighbor.OwnerNationId);
                        }
                    }
                }
                pocket.AdjacentEnemyNationIds.AddRange(hostile);
                pocket.IsFullySealed = hasExposedEdge && everyEdgeHostile && hostile.Count > 0;
                // Return disconnected components for diagnostics; only IsFullySealed pockets should receive encirclement attrition.
                results.Add(pocket);
            }
            return results;
        }
    }
}
