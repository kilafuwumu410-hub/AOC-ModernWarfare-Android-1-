using System.Collections.Generic;
using System.Linq;
namespace AOC.ModernWarfare
{
    /// <summary>
    /// Graph-based encirclement detectors. The legacy supply-core detector remains available.
    /// The live-map detector is deliberately conservative and diagnostic-only: it excludes the
    /// largest connected component (capital/supply root is not yet verified) and requires every
    /// exposed edge to be owned by a verified hostile participant.
    /// </summary>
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
                results.Add(pocket);
            }
            return results;
        }

        /// <summary>
        /// Diagnostic-only detector for a live LandTile graph. The largest connected own-land
        /// component is treated as the unverified mainland reference. Smaller components are
        /// returned as candidates; a candidate is sealed only when every neighbor is known,
        /// every node is captured, no node has unknown edges, and every exposed owner belongs
        /// to the specified hostile participant set. No attrition or game-state change occurs.
        /// </summary>
        public List<PocketResult> DetectFullySealedComponents(
            IReadOnlyDictionary<string, TerritoryNode> map,
            string nationId,
            IEnumerable<string> hostileNationIds)
        {
            var results = new List<PocketResult>();
            if (map == null || string.IsNullOrWhiteSpace(nationId) || hostileNationIds == null)
                return results;

            var hostiles = new HashSet<string>(hostileNationIds.Where(x => !string.IsNullOrWhiteSpace(x)), System.StringComparer.Ordinal);
            if (hostiles.Count == 0) return results;

            var unseen = new HashSet<string>(
                map.Values.Where(n => n.OwnerNationId == nationId && n.IsLand && n.IsOwnable).Select(n => n.Id),
                System.StringComparer.Ordinal);
            var components = new List<List<string>>();

            while (unseen.Count > 0)
            {
                string seed = unseen.First();
                unseen.Remove(seed);
                var queue = new Queue<string>();
                var component = new List<string>();
                queue.Enqueue(seed);

                while (queue.Count > 0)
                {
                    string id = queue.Dequeue();
                    component.Add(id);
                    if (!map.TryGetValue(id, out var node)) continue;
                    foreach (string neighborId in node.Neighbors)
                    {
                        if (unseen.Remove(neighborId) &&
                            map.TryGetValue(neighborId, out var adjacent) &&
                            adjacent.OwnerNationId == nationId &&
                            adjacent.IsLand && adjacent.IsOwnable)
                        {
                            queue.Enqueue(neighborId);
                        }
                        else if (map.TryGetValue(neighborId, out adjacent) &&
                                 adjacent.OwnerNationId == nationId &&
                                 adjacent.IsLand && adjacent.IsOwnable &&
                                 unseen.Contains(neighborId))
                        {
                            // Defensive no-op; a future duplicate edge must not enqueue twice.
                        }
                    }
                }
                components.Add(component);
            }

            if (components.Count <= 1) return results;
            int mainIndex = 0;
            for (int i = 1; i < components.Count; i++)
                if (components[i].Count > components[mainIndex].Count) mainIndex = i;

            for (int i = 0; i < components.Count; i++)
            {
                if (i == mainIndex) continue;
                var pocket = new PocketResult
                {
                    NationId = nationId,
                    IsHeuristic = true,
                    DetectionBasis = "largest-connected-land-component-excluded; verified-war-opponent-boundaries-only"
                };
                pocket.TerritoryIds.AddRange(components[i]);
                var adjacentEnemies = new HashSet<string>(System.StringComparer.Ordinal);
                int hostileBoundaryEdges = 0;
                int unknownEdges = 0;

                foreach (string id in components[i])
                {
                    if (!map.TryGetValue(id, out var node))
                    {
                        unknownEdges++;
                        continue;
                    }

                    if (!node.IsCaptured || node.HasUnknownBoundaryEdges)
                        unknownEdges++;

                    var seenNeighbors = new HashSet<string>(System.StringComparer.Ordinal);
                    foreach (string neighborId in node.Neighbors)
                    {
                        if (!seenNeighbors.Add(neighborId)) continue;
                        if (!map.TryGetValue(neighborId, out var neighbor))
                        {
                            unknownEdges++;
                            continue;
                        }

                        if (neighbor.OwnerNationId == nationId && neighbor.IsLand && neighbor.IsOwnable)
                            continue;

                        if (!neighbor.IsCaptured || !neighbor.IsLand || !neighbor.IsOwnable ||
                            string.IsNullOrWhiteSpace(neighbor.OwnerNationId) ||
                            !hostiles.Contains(neighbor.OwnerNationId))
                        {
                            unknownEdges++;
                            continue;
                        }

                        hostileBoundaryEdges++;
                        adjacentEnemies.Add(neighbor.OwnerNationId);
                    }
                }

                pocket.UnknownBoundaryEdgeCount = unknownEdges;
                pocket.AdjacentEnemyNationIds.AddRange(adjacentEnemies);
                pocket.IsFullySealed = hostileBoundaryEdges > 0 && unknownEdges == 0 && adjacentEnemies.Count > 0;
                results.Add(pocket);
            }

            return results;
        }
    }
}
