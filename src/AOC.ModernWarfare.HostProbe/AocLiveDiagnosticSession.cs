using System;
using System.Collections.Generic;
using AOC.ModernWarfare;

namespace AOC.ModernWarfare.HostProbe
{
    /// <summary>
    /// Opt-in read-only runtime session. Native loading only starts after the user presses
    /// the in-game diagnostic button; no automatic startup or game-state write path exists.
    /// </summary>
    internal sealed class AocLiveDiagnosticSession : IDisposable
    {
        private readonly string _pluginDirectory;
        private Il2CppReadOnlyRuntime? _runtime;
        private AocLiveSnapshotCoordinator? _coordinator;
        private bool _disposed;

        public bool IsInitialized => _coordinator != null;
        public string Status { get; private set; } = "NATIVE_DIAGNOSTIC_OFF";
        public string Summary { get; private set; } = "Not started";
        public string FrontlineSummary { get; private set; } = "Frontline data not captured";
        public string ErrorSummary { get; private set; } = string.Empty;
        public string LastDiagnosticLine { get; private set; } = string.Empty;
        public AocLiveGameSnapshot? LatestSnapshot { get; private set; }

        public AocLiveDiagnosticSession(string pluginDirectory)
        {
            _pluginDirectory = pluginDirectory ?? string.Empty;
        }

        public void Start()
        {
            ThrowIfDisposed();
            if (IsInitialized) return;

            Status = "STAGING_NATIVE_SIDECAR";
            AocNativeLibraryBootstrap.Configure(_pluginDirectory);

            Status = "INITIALIZING_READ_ONLY_BRIDGE";
            var runtime = new Il2CppReadOnlyRuntime();
            try
            {
                // The native bridge resolves libil2cpp.so itself after the user opts in.
                runtime.Initialize(IntPtr.Zero);
                runtime.MarkCurrentThreadAsUnityMainThread();
                _runtime = runtime;
                _coordinator = new AocLiveSnapshotCoordinator(runtime);
                Status = "READ_ONLY_BRIDGE_READY";
                Capture(includeTerritoryGraph: false);
            }
            catch
            {
                try { runtime.Dispose(); } catch { }
                throw;
            }
        }

        public void Capture(bool includeTerritoryGraph)
        {
            ThrowIfDisposed();
            if (_coordinator == null)
                throw new InvalidOperationException("The read-only runtime has not been initialized.");

            Status = includeTerritoryGraph ? "SCANNING_TERRITORY_GRAPH" : "CAPTURING_GAME_DATA";
            AocLiveGameSnapshot snapshot = _coordinator.CaptureFromScene(includeTerritoryGraph);
            LatestSnapshot = snapshot;
            LastDiagnosticLine = snapshot.ToDiagnosticLine();

            int graphNodes = snapshot.TerritoryGraph?.Nodes.Count ?? 0;
            int frontCount = snapshot.FrontSectorCount;
            Summary = "Nations " + snapshot.NationCount +
                " | Wars " + snapshot.WarCount +
                " | Fronts " + frontCount +
                " | Map nodes " + graphNodes;

            FrontlineSummary = BuildFrontlineSummary(snapshot);
            var errorParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(snapshot.GameDataError))
                errorParts.Add(snapshot.GameDataError);
            if (!string.IsNullOrWhiteSpace(snapshot.TroopManagerError))
                errorParts.Add(snapshot.TroopManagerError);
            string graphErrors = snapshot.TerritoryGraph?.ErrorSummary ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(graphErrors) && graphErrors != "none")
                errorParts.Add(graphErrors);
            ErrorSummary = errorParts.Count == 0 ? string.Empty : Limit(string.Join(" | ", errorParts), 180);
            Status = snapshot.HasGameData || snapshot.HasTroopManager
                ? (includeTerritoryGraph ? "LIVE_MAP_SNAPSHOT_CAPTURED" : "LIVE_GAME_SNAPSHOT_CAPTURED")
                : "BRIDGE_READY_BUT_GAME_ROOT_UNAVAILABLE";
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _coordinator = null;
            if (_runtime != null)
            {
                _runtime.Dispose();
                _runtime = null;
            }
            Status = "READ_ONLY_RUNTIME_STOPPED";
        }

        private static string BuildFrontlineSummary(AocLiveGameSnapshot snapshot)
        {
            if (snapshot.WarSectors.Count == 0) return "No active war sectors detected";
            FrontlineSector sector = snapshot.WarSectors[0];
            string friendly = string.Join(",", sector.FriendlyNationIds);
            string enemy = string.Join(",", sector.EnemyNationIds);
            return "War 0 A[" + friendly + "] CE " +
                sector.FriendlyCombatEfficiencyScore + " : D[" + enemy + "] CE " +
                sector.EnemyCombatEfficiencyScore + " (score, not soldiers)";
        }

        private static string Limit(string value, int max)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= max) return value;
            return value.Substring(0, max - 3) + "...";
        }

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(AocLiveDiagnosticSession));
        }
    }
}
