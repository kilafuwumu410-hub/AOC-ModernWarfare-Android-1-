using System;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace AOC.ModernWarfare.HostProbe
{
    /// <summary>
    /// Stable managed host with an explicit, user-triggered read-only native diagnostic.
    /// No native code is loaded during plugin Load, Awake, or Update.
    /// </summary>
    public sealed class HostProbeBehaviour : MonoBehaviour
    {
        private static ManualLogSource? _log;
        private static int _pluginLoadThreadId;
        private static string _pluginDirectory = string.Empty;
        private bool _firstUpdateLogged;
        private bool _safeModeMarkerLogged;
        private int _lastHeartbeatFrame = -1;
        private long _updateCount;
        private bool _diagnosticAttempted;
        private AocLiveDiagnosticSession? _liveSession;
        private string _diagnosticUiStatus = "NATIVE_DIAGNOSTIC_OFF";

        private static Type? _guiType;
        private static MethodInfo? _guiBoxMethod;
        private static MethodInfo? _guiLabelMethod;
        private static MethodInfo? _guiButtonMethod;
        private static bool _guiLookupAttempted;
        private static bool _guiUnavailableLogged;

        public HostProbeBehaviour(IntPtr pointer) : base(pointer) { }

        internal static void Initialize(ManualLogSource log, int pluginLoadThreadId, string pluginDirectory)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _pluginLoadThreadId = pluginLoadThreadId;
            _pluginDirectory = pluginDirectory ?? string.Empty;
        }

        private void Awake()
        {
            _log?.LogInfo(
                "[AOC-MW-0.3.21] UNITY_AWAKE thread=" +
                Environment.CurrentManagedThreadId +
                " plugin_load_thread=" + _pluginLoadThreadId +
                " native_load=NOT_ATTEMPTED");
        }

        private void Update()
        {
            int frame = Time.frameCount;
            _updateCount++;

            if (!_firstUpdateLogged)
            {
                _firstUpdateLogged = true;
                _log?.LogInfo(
                    "[AOC-MW-0.3.21] UNITY_UPDATE_FIRST thread=" +
                    Environment.CurrentManagedThreadId +
                    " plugin_load_thread=" + _pluginLoadThreadId +
                    " frame=" + frame);
            }

            if (!_safeModeMarkerLogged)
            {
                _safeModeMarkerLogged = true;
                _log?.LogInfo(
                    "[AOC-MW-0.3.21] NATIVE_MANUAL_ONLY auto_load=OFF " +
                    "il2cpp_bridge=NOT_TOUCHED gameplay_writes=0");
            }

            if (frame >= 600 && frame % 600 == 0 && frame != _lastHeartbeatFrame)
            {
                _lastHeartbeatFrame = frame;
                _log?.LogInfo(
                    "[AOC-MW-0.3.21] UNITY_UPDATE_HEARTBEAT frame=" +
                    frame + " updates=" + _updateCount);
            }
        }

        private void OnGUI()
        {
            try
            {
                if (!ResolveGuiMethods())
                {
                    if (!_guiUnavailableLogged)
                    {
                        _guiUnavailableLogged = true;
                        _log?.LogWarning("[AOC-MW-0.3.21] IMGUI_API_UNAVAILABLE");
                    }
                    return;
                }

                float width = Math.Max(280f, Math.Min(Screen.width - 24f, 600f));
                float left = 12f;
                float top = 36f;
                float inner = width - 24f;

                InvokeGui(_guiBoxMethod!, new Rect(left, top, width, 310f),
                    "AOC Modern Warfare 0.3.21 — MANUAL LIVE DIAGNOSTIC");

                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 27f, inner, 22f),
                    "Plugin: ACTIVE | Unity Update: " + (_firstUpdateLogged ? "OK" : "WAITING"));
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 50f, inner, 22f),
                    "Native: " + _diagnosticUiStatus + " | Auto-load: OFF");
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 73f, inner, 22f),
                    _liveSession?.Summary ?? "Game data: not connected");
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 96f, inner, 36f),
                    Limit(_liveSession?.FrontlineSummary ?? "Frontline: waiting for read-only scan", 100));
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 132f, inner, 36f),
                    Limit(_liveSession?.WarBorderSummary ?? "WarBorder: waiting", 120));
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 169f, inner, 42f),
                    Limit(_liveSession?.PocketSummary ?? "Pocket check: waiting", 140));
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 212f, inner, 28f),
                    Limit(_liveSession?.ErrorSummary ?? string.Empty, 100));
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 242f, inner, 20f),
                    "Frames: " + Time.frameCount + " | Updates: " + _updateCount);

                if (_liveSession == null && !_diagnosticAttempted)
                {
                    if (InvokeGuiButton(_guiButtonMethod!, new Rect(left + 12f, top + 267f, inner, 36f),
                        "START READ-ONLY DIAGNOSTIC"))
                        StartLiveDiagnostic();
                }
                else if (_liveSession != null && _liveSession.IsInitialized)
                {
                    float half = (inner - 8f) / 2f;
                    if (InvokeGuiButton(_guiButtonMethod!, new Rect(left + 12f, top + 267f, half, 36f),
                        "REFRESH GAME DATA"))
                        CaptureLiveSnapshot(false);
                    if (InvokeGuiButton(_guiButtonMethod!, new Rect(left + 20f + half, top + 267f, half, 36f),
                        "SCAN MAP GRAPH"))
                        CaptureLiveSnapshot(true);
                }
                else
                {
                    InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 267f, inner, 36f),
                        "Restart the game to retry after a failed native diagnostic.");
                }
            }
            catch (Exception ex)
            {
                if (!_guiUnavailableLogged)
                {
                    _guiUnavailableLogged = true;
                    _log?.LogWarning("[AOC-MW-0.3.21] IMGUI_DRAW_FAILED " +
                        ex.GetType().FullName + ": " + ex.Message);
                }
            }
        }

        private void StartLiveDiagnostic()
        {
            // Set this before any native operation: failed attempts never auto-retry or loop.
            _diagnosticAttempted = true;
            _diagnosticUiStatus = "STARTING_MANUALLY";
            _log?.LogWarning("[AOC-MW-0.3.21] MANUAL_NATIVE_DIAGNOSTIC_REQUESTED");
            try
            {
                _liveSession = new AocLiveDiagnosticSession(_pluginDirectory);
                _liveSession.Start();
                _diagnosticUiStatus = _liveSession.Status;
                _log?.LogInfo("[AOC-MW-0.3.21] " + _liveSession.LastDiagnosticLine);
                if (!string.IsNullOrEmpty(_liveSession.ErrorSummary))
                    _log?.LogWarning("[AOC-MW-0.3.21] SNAPSHOT_ERRORS " + _liveSession.ErrorSummary);
            }
            catch (Exception ex)
            {
                _diagnosticUiStatus = "START_FAILED";
                _log?.LogError("[AOC-MW-0.3.21] MANUAL_DIAGNOSTIC_FAILED " +
                    ex.GetType().FullName + ": " + ex.Message);
                try { _liveSession?.Dispose(); } catch { }
                _liveSession = null;
            }
        }

        private void CaptureLiveSnapshot(bool includeTerritoryGraph)
        {
            if (_liveSession == null || !_liveSession.IsInitialized) return;
            try
            {
                _liveSession.Capture(includeTerritoryGraph);
                _diagnosticUiStatus = _liveSession.Status;
                _log?.LogInfo("[AOC-MW-0.3.21] " + _liveSession.LastDiagnosticLine);
                if (!string.IsNullOrEmpty(_liveSession.ErrorSummary))
                    _log?.LogWarning("[AOC-MW-0.3.21] SNAPSHOT_ERRORS " + _liveSession.ErrorSummary);
            }
            catch (Exception ex)
            {
                _diagnosticUiStatus = "CAPTURE_FAILED";
                _log?.LogError("[AOC-MW-0.3.21] SNAPSHOT_CAPTURE_FAILED " +
                    ex.GetType().FullName + ": " + ex.Message);
            }
        }

        private static bool ResolveGuiMethods()
        {
            if (_guiLookupAttempted)
                return _guiType != null && _guiBoxMethod != null &&
                    _guiLabelMethod != null && _guiButtonMethod != null;

            _guiLookupAttempted = true;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type? candidate = assembly.GetType("UnityEngine.GUI", false);
                if (candidate != null)
                {
                    _guiType = candidate;
                    break;
                }
            }

            if (_guiType == null)
            {
                try
                {
                    Assembly assembly = Assembly.Load(new AssemblyName("UnityEngine.IMGUIModule"));
                    _guiType = assembly.GetType("UnityEngine.GUI", false);
                }
                catch
                {
                    _guiType = null;
                }
            }

            if (_guiType == null) return false;

            Type[] signature = { typeof(Rect), typeof(string) };
            _guiBoxMethod = _guiType.GetMethod(
                "Box", BindingFlags.Public | BindingFlags.Static, null, signature, null);
            _guiLabelMethod = _guiType.GetMethod(
                "Label", BindingFlags.Public | BindingFlags.Static, null, signature, null);
            _guiButtonMethod = _guiType.GetMethod(
                "Button", BindingFlags.Public | BindingFlags.Static, null, signature, null);
            return _guiBoxMethod != null && _guiLabelMethod != null && _guiButtonMethod != null;
        }

        private static void InvokeGui(MethodInfo method, Rect rect, string value)
        {
            method.Invoke(null, new object[] { rect, value });
        }

        private static bool InvokeGuiButton(MethodInfo method, Rect rect, string value)
        {
            object? result = method.Invoke(null, new object[] { rect, value });
            return result is bool pressed && pressed;
        }

        private static string Limit(string value, int max)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= max) return value;
            return value.Substring(0, max - 3) + "...";
        }

        private void OnDestroy()
        {
            try { _liveSession?.Dispose(); }
            catch (Exception ex)
            {
                _log?.LogWarning("[AOC-MW-0.3.21] RUNTIME_SHUTDOWN_FAILED " +
                    ex.GetType().FullName + ": " + ex.Message);
            }
            _liveSession = null;
            _log?.LogInfo(
                "[AOC-MW-0.3.21] UNITY_COMPONENT_DESTROYED updates=" + _updateCount);
        }
    }
}
