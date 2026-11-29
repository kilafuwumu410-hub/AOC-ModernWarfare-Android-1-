using System;
using System.Collections.Generic;
using System.Globalization;

namespace AOC.ModernWarfare
{
    /// <summary>
    /// A single read-only capture of the live game's war/nation model and troop
    /// rendering subsystem. Capture must be called from a verified Unity main-thread
    /// callback after Il2CppReadOnlyRuntime has been initialized and marked.
    /// </summary>
    public sealed class AocLiveGameSnapshot
    {
        public DateTime CapturedAtUtc { get; internal set; }
        public AocGameRuntimeSnapshot? GameData { get; internal set; }
        public AocTroopManagerSnapshot? Troops { get; internal set; }
        public string GameDataError { get; internal set; } = string.Empty;
        public string TroopManagerError { get; internal set; } = string.Empty;
        public List<FrontlineSector> WarSectors { get; } = new List<FrontlineSector>();
        public bool HasGameData => GameData != null;
        public bool HasTroopManager => Troops != null;
        public bool IsComplete => HasGameData && HasTroopManager;
        public int NationCount => GameData?.Nations.Count ?? 0;
        public int DestroyedNationCount => GameData?.DestroyedNationCount ?? 0;
        public int WarCount => GameData?.Wars.Count ?? 0;
        public int FrontSectorCount => WarSectors.Count;
        public AocTerritoryGraphSnapshot? TerritoryGraph => GameData?.Territories;
        public string ToDiagnosticLine()
        {
            string visualUnits = Troops?.UnitsCount?.ToString(CultureInfo.InvariantCulture) ?? "unknown";
            string visualMarchers = Troops?.MarchersCount?.ToString(CultureInfo.InvariantCulture) ?? "unknown";
            string marches = Troops?.MarchCollectionCount?.ToString(CultureInfo.InvariantCulture) ?? "unverified";
            string reinforcements = Troops?.MovingUnitCollectionCount?.ToString(CultureInfo.InvariantCulture) ?? "unverified";
            string warBorders = Troops?.WarBorderCollectionCount?.ToString(CultureInfo.InvariantCulture) ?? "unverified";
            var ceScores = new List<string>(WarSectors.Count);
            foreach (FrontlineSector sector in WarSectors)
            {
                ceScores.Add(
                    sector.Id + ":" +
                    sector.FriendlyCombatEfficiencyScore.ToString(CultureInfo.InvariantCulture) + "/" +
                    sector.EnemyCombatEfficiencyScore.ToString(CultureInfo.InvariantCulture));
            }
            string warCeRawScores = ceScores.Count == 0 ? "none" : string.Join(",", ceScores);
            string unitsByTileType = Troops != null && Troops.WarBorders.Count > 0
                ? Troops.WarBorders[0].UnitsByTileRuntimeType
                : "unverified";
            return "[AOC-MW-LIVE-SNAPSHOT]" +
                " complete=" + IsComplete.ToString().ToLowerInvariant() +
                " nations=" + NationCount.ToString(CultureInfo.InvariantCulture) +
                " destroyed_nations=" + DestroyedNationCount.ToString(CultureInfo.InvariantCulture) +
                " wars=" + WarCount.ToString(CultureInfo.InvariantCulture) +
                " war_sectors=" + FrontSectorCount.ToString(CultureInfo.InvariantCulture) +
                " territory_nodes=" + (TerritoryGraph?.Nodes.Count ?? 0).ToString(CultureInfo.InvariantCulture) +
                " territory_captured=" + (TerritoryGraph?.CapturedTileCount ?? 0).ToString(CultureInfo.InvariantCulture) +
                " territory_placeholders=" + (TerritoryGraph?.PlaceholderTileCount ?? 0).ToString(CultureInfo.InvariantCulture) +
                " territory_unknown_edges=" + (TerritoryGraph?.NullNeighborEdgeCount ?? 0).ToString(CultureInfo.InvariantCulture) +
                " territory_ready=" + (TerritoryGraph?.CanClassifyPockets ?? false).ToString().ToLowerInvariant() +
                " troop_visual_units=" + visualUnits +
                " troop_visual_marchers=" + visualMarchers +
                " march_objects=" + marches +
                " reinforcement_objects=" + reinforcements +
                " war_borders=" + warBorders +
                " first_units_by_tile_type=" + unitsByTileType +
                " war_ce_raw_scores=" + warCeRawScores;
        }
    }
    public sealed class AocLiveSnapshotCoordinator
    {
        private readonly AocGameDataSnapshotReader _gameReader;
        private readonly AocTroopManagerSnapshotReader _troopReader;
        public AocLiveSnapshotCoordinator(Il2CppReadOnlyRuntime runtime)
        {
            if (runtime == null) throw new ArgumentNullException(nameof(runtime));
            _gameReader = new AocGameDataSnapshotReader(runtime);
            _troopReader = new AocTroopManagerSnapshotReader(runtime);
        }
        public AocLiveGameSnapshot CaptureFromScene(bool includeTerritoryGraph = true)
        {
            var snapshot = new AocLiveGameSnapshot { CapturedAtUtc = DateTime.UtcNow };
            try
            {
                AocGameRuntimeSnapshot gameData = _gameReader.CaptureFromScenePersistentDataManager(includeTerritoryGraph);
                snapshot.GameData = gameData;
                snapshot.WarSectors.AddRange(gameData.CreateWarParticipantSectors());
            }
            catch (Exception ex) { snapshot.GameDataError = Describe(ex); }
            try { snapshot.Troops = _troopReader.CaptureFromScene(); }
            catch (Exception ex) { snapshot.TroopManagerError = Describe(ex); }
            return snapshot;
        }
        private static string Describe(Exception exception) => exception.GetType().FullName + ": " + exception.Message;
    }
}