using System;
using System.Collections.Generic;
using System.Globalization;

namespace AOC.ModernWarfare
{
    /// <summary>
    /// Read-only graph capture for the target game's LandTile objects.
    /// Runtime List&lt;LandTile&gt; element types are checked before any elements are read.
    /// The reader never invokes game methods and never writes game state.
    /// </summary>
    public sealed class AocTerritoryGraphSnapshot
    {
        public const string RuntimeTypeName = "LandTile";
        public Dictionary<string, TerritoryNode> Nodes { get; } =
            new Dictionary<string, TerritoryNode>(StringComparer.Ordinal);
        public Dictionary<string, int> OwnedTileListCounts { get; } =
            new Dictionary<string, int>(StringComparer.Ordinal);
        public Dictionary<string, int> OccupiedTileListCounts { get; } =
            new Dictionary<string, int>(StringComparer.Ordinal);
        public List<string> Errors { get; } = new List<string>();
        public int SourceNationCount { get; internal set; }
        public int TileListCount { get; internal set; }
        public int OccupiedTileListCount { get; internal set; }
        public int CapturedTileCount { get; internal set; }
        public int PlaceholderTileCount { get; internal set; }
        public int UnknownBoundaryNodeCount
        {
            get
            {
                int count = 0;
                foreach (TerritoryNode node in Nodes.Values)
                    if (node.HasUnknownBoundaryEdges || !node.IsCaptured) count++;
                return count;
            }
        }
        public bool HasFatalErrors => Errors.Count > 0;
        public bool CanClassifyPockets => !HasFatalErrors && CapturedTileCount > 0;
        public string ErrorSummary => Errors.Count == 0 ? "none" : string.Join(" | ", Errors);
    }

    public sealed class AocTerritoryGraphSnapshotReader
    {
        private const int MaxTiles = 200000;
        private static readonly string[] NeighborFields = { "pright", "pleft", "pup", "pdown" };
        private readonly Il2CppReadOnlyRuntime _runtime;

        public AocTerritoryGraphSnapshotReader(Il2CppReadOnlyRuntime runtime)
        {
            _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
        }

        public AocTerritoryGraphSnapshot Capture(IReadOnlyList<Il2CppObjectHandle> nationHandles)
        {
            if (nationHandles == null) throw new ArgumentNullException(nameof(nationHandles));
            var snapshot = new AocTerritoryGraphSnapshot { SourceNationCount = nationHandles.Count };

            for (int i = 0; i < nationHandles.Count; i++)
            {
                Il2CppObjectHandle nation = nationHandles[i];
                if (nation == null)
                {
                    AddError(snapshot, "GameData.nations[" + i.ToString(CultureInfo.InvariantCulture) + "] is null");
                    continue;
                }

                string nationId;
                try
                {
                    nationId = _runtime.ReadInt32(nation, "id").ToString(CultureInfo.InvariantCulture);
                }
                catch (Exception ex)
                {
                    AddError(snapshot, "Nation[" + i.ToString(CultureInfo.InvariantCulture) + "] id read failed: " + Describe(ex));
                    continue;
                }

                CaptureNationTileList(nation, nationId, "tiles", snapshot.OwnedTileListCounts, snapshot, false);
                CaptureNationTileList(nation, nationId, "occupiedTiles", snapshot.OccupiedTileListCounts, snapshot, true);
            }

            snapshot.CapturedTileCount = CountCaptured(snapshot);
            snapshot.PlaceholderTileCount = snapshot.Nodes.Count - snapshot.CapturedTileCount;
            return snapshot;
        }

        private void CaptureNationTileList(
            Il2CppObjectHandle nation,
            string nationId,
            string fieldName,
            IDictionary<string, int> perNationCounts,
            AocTerritoryGraphSnapshot snapshot,
            bool occupied)
        {
            string actualType;
            try { actualType = _runtime.GetFieldType(nation, fieldName); }
            catch (Exception ex)
            {
                AddError(snapshot, "Nation." + fieldName + " type read failed: " + Describe(ex));
                return;
            }

            string elementType = GetListElementType(actualType);
            if (!string.Equals(elementType, AocTerritoryGraphSnapshot.RuntimeTypeName, StringComparison.Ordinal))
            {
                AddError(snapshot, "Nation." + fieldName + " expected List<LandTile>, actual=" + actualType);
                return;
            }

            Il2CppObjectHandle[] tiles;
            try { tiles = _runtime.ReadObjectList(nation, fieldName, AocTerritoryGraphSnapshot.RuntimeTypeName); }
            catch (Exception ex)
            {
                AddError(snapshot, "Nation." + fieldName + " collection read failed: " + Describe(ex));
                return;
            }

            int capturedInList = 0;
            try
            {
                if (occupied) snapshot.OccupiedTileListCount++;
                else snapshot.TileListCount++;

                if (tiles.Length > MaxTiles || snapshot.CapturedTileCount + tiles.Length > MaxTiles)
                {
                    AddError(snapshot, "LandTile safety limit exceeded while reading Nation." + fieldName);
                    return;
                }

                for (int i = 0; i < tiles.Length; i++)
                {
                    try
                    {
                        CaptureTileAndNeighbors(tiles[i], snapshot);
                        capturedInList++;
                    }
                    catch (Exception ex)
                    {
                        AddError(snapshot, "LandTile from Nation." + fieldName + "[" +
                            i.ToString(CultureInfo.InvariantCulture) + "] failed: " + Describe(ex));
                    }
                }
            }
            finally
            {
                DisposeHandles(tiles);
            }

            perNationCounts[nationId] = perNationCounts.TryGetValue(nationId, out int old)
                ? old + capturedInList
                : capturedInList;
        }

        private void CaptureTileAndNeighbors(Il2CppObjectHandle tile, AocTerritoryGraphSnapshot snapshot)
        {
            if (tile == null) throw new InvalidOperationException("tile handle is null");
            TileIdentity identity = ReadTileIdentity(tile);
            string id = MakeTileId(identity.X, identity.Y);
            TerritoryNode node = GetOrCreateNode(snapshot, identity, true);
            node.IsCaptured = true;
            node.HasUnknownBoundaryEdges = false;

            for (int i = 0; i < NeighborFields.Length; i++)
            {
                string fieldName = NeighborFields[i];
                string fieldType = _runtime.GetFieldType(tile, fieldName);
                if (!IsLandTileReference(fieldType))
                {
                    node.HasUnknownBoundaryEdges = true;
                    AddError(snapshot, "LandTile." + fieldName + " expected LandTile reference, actual=" + fieldType);
                    continue;
                }

                Il2CppObjectHandle neighbor = null;
                try
                {
                    neighbor = _runtime.ReadObject(tile, fieldName, AocTerritoryGraphSnapshot.RuntimeTypeName);
                }
                catch (Il2CppRuntimeException ex) when (ex.NativeStatus == 21)
                {
                    // A null map edge is intentionally unknown, not a confirmed hostile edge.
                    node.HasUnknownBoundaryEdges = true;
                    continue;
                }
                catch (Exception ex)
                {
                    node.HasUnknownBoundaryEdges = true;
                    AddError(snapshot, "LandTile." + fieldName + " read failed: " + Describe(ex));
                    continue;
                }

                using (neighbor)
                {
                    try
                    {
                        TileIdentity adjacent = ReadTileIdentity(neighbor);
                        string adjacentId = MakeTileId(adjacent.X, adjacent.Y);
                        if (!node.Neighbors.Contains(adjacentId)) node.Neighbors.Add(adjacentId);
                        GetOrCreateNode(snapshot, adjacent, false);
                    }
                    catch (Exception ex)
                    {
                        node.HasUnknownBoundaryEdges = true;
                        AddError(snapshot, "LandTile neighbor " + fieldName + " identity failed: " + Describe(ex));
                    }
                }
            }
        }

        private TileIdentity ReadTileIdentity(Il2CppObjectHandle tile)
        {
            int x = _runtime.ReadInt32(tile, "x");
            int y = _runtime.ReadInt32(tile, "y");
            bool isLand = _runtime.ReadBoolean(tile, "<isLand>k__BackingField");
            bool isOwnable = _runtime.ReadBoolean(tile, "<isOwnable>k__BackingField");
            string ownerId = ReadOwnerId(tile);
            return new TileIdentity(x, y, ownerId, isLand, isOwnable);
        }

        private string ReadOwnerId(Il2CppObjectHandle tile)
        {
            string ownerType = _runtime.GetFieldType(tile, "_owner");
            string simple = SimpleTypeName(ownerType);
            if (simple != "NationBase" && simple != "Nation")
                throw new InvalidOperationException("LandTile._owner expected NationBase/Nation, actual=" + ownerType);

            try
            {
                using (Il2CppObjectHandle owner = _runtime.ReadObject(tile, "_owner", "NationBase"))
                    return _runtime.ReadInt32(owner, "id").ToString(CultureInfo.InvariantCulture);
            }
            catch (Il2CppRuntimeException ex) when (ex.NativeStatus == 21)
            {
                return string.Empty;
            }
        }

        private static TerritoryNode GetOrCreateNode(
            AocTerritoryGraphSnapshot snapshot,
            TileIdentity identity,
            bool captured)
        {
            string id = MakeTileId(identity.X, identity.Y);
            if (!snapshot.Nodes.TryGetValue(id, out TerritoryNode node))
            {
                node = new TerritoryNode
                {
                    Id = id,
                    OwnerNationId = identity.OwnerNationId,
                    IsLand = identity.IsLand,
                    IsOwnable = identity.IsOwnable,
                    IsCaptured = captured,
                    HasUnknownBoundaryEdges = !captured
                };
                snapshot.Nodes.Add(id, node);
                return node;
            }

            if (node.IsCaptured && captured)
            {
                if (!string.Equals(node.OwnerNationId, identity.OwnerNationId, StringComparison.Ordinal))
                {
                    node.OwnerNationId = string.Empty;
                    node.HasUnknownBoundaryEdges = true;
                    AddError(snapshot, "Conflicting current owners observed for LandTile " + id);
                }
                node.IsLand = node.IsLand && identity.IsLand;
                node.IsOwnable = node.IsOwnable && identity.IsOwnable;
                return node;
            }

            if (captured)
            {
                if (!string.IsNullOrEmpty(node.OwnerNationId) &&
                    !string.Equals(node.OwnerNationId, identity.OwnerNationId, StringComparison.Ordinal))
                {
                    node.OwnerNationId = string.Empty;
                    node.HasUnknownBoundaryEdges = true;
                    AddError(snapshot, "Conflicting placeholder/captured owners observed for LandTile " + id);
                }
                else
                {
                    node.OwnerNationId = identity.OwnerNationId;
                }
                node.IsLand = identity.IsLand;
                node.IsOwnable = identity.IsOwnable;
                node.IsCaptured = true;
                node.HasUnknownBoundaryEdges = false;
                return node;
            }

            if (string.IsNullOrEmpty(node.OwnerNationId))
                node.OwnerNationId = identity.OwnerNationId;
            else if (!string.Equals(node.OwnerNationId, identity.OwnerNationId, StringComparison.Ordinal))
            {
                node.OwnerNationId = string.Empty;
                node.HasUnknownBoundaryEdges = true;
                AddError(snapshot, "Neighbor owner mismatch observed for LandTile " + id);
            }
            node.IsLand = node.IsLand && identity.IsLand;
            node.IsOwnable = node.IsOwnable && identity.IsOwnable;
            return node;
        }

        private static int CountCaptured(AocTerritoryGraphSnapshot snapshot)
        {
            int count = 0;
            foreach (TerritoryNode node in snapshot.Nodes.Values)
                if (node.IsCaptured) count++;
            return count;
        }

        private static string MakeTileId(int x, int y) =>
            x.ToString(CultureInfo.InvariantCulture) + "," + y.ToString(CultureInfo.InvariantCulture);

        private static string GetListElementType(string type)
        {
            if (string.IsNullOrWhiteSpace(type)) return string.Empty;
            int open = type.IndexOf('<'), close = type.LastIndexOf('>');
            if (open < 0 || close <= open ||
                (type.IndexOf("List`1", StringComparison.Ordinal) < 0 &&
                 type.IndexOf("List<", StringComparison.Ordinal) < 0))
                return string.Empty;
            return SimpleTypeName(type.Substring(open + 1, close - open - 1));
        }

        private static bool IsLandTileReference(string type) => SimpleTypeName(type) == "LandTile";

        private static string SimpleTypeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return string.Empty;
            string value = name.Trim();
            if (value.StartsWith("class ", StringComparison.Ordinal)) value = value.Substring(6).Trim();
            if (value.StartsWith("valuetype ", StringComparison.Ordinal)) value = value.Substring(10).Trim();
            int dot = value.LastIndexOf('.');
            return dot >= 0 ? value.Substring(dot + 1) : value;
        }

        private static void DisposeHandles(Il2CppObjectHandle[] handles)
        {
            if (handles == null) return;
            for (int i = 0; i < handles.Length; i++)
                if (handles[i] != null) handles[i].Dispose();
        }

        private static void AddError(AocTerritoryGraphSnapshot snapshot, string message)
        {
            if (snapshot.Errors.Count < 500) snapshot.Errors.Add(message);
        }

        private static string Describe(Exception ex) => ex.GetType().FullName + ": " + ex.Message;

        private readonly struct TileIdentity
        {
            public TileIdentity(int x, int y, string ownerNationId, bool isLand, bool isOwnable)
            {
                X = x; Y = y; OwnerNationId = ownerNationId; IsLand = isLand; IsOwnable = isOwnable;
            }
            public int X { get; }
            public int Y { get; }
            public string OwnerNationId { get; }
            public bool IsLand { get; }
            public bool IsOwnable { get; }
        }
    }
}
