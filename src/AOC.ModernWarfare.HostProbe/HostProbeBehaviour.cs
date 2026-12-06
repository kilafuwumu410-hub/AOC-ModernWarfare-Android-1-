using System;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace AOC.ModernWarfare.HostProbe
{
    /// <summary>
    /// Managed-only host. Each native diagnostic operation is an isolated manual stage.
    /// Stage zero is strictly file metadata validation; no Unity API or native loader.
    /// </summary>
    public sealed class HostProbeBehaviour : MonoBehaviour
    {
        private static ManualLogSource? _log;
        private static int _pluginLoadThreadId;
        private static string _pluginDirectory = string.Empty;
        private bool _firstUpdateLogged;
        private int _lastHeartbeatFrame = -1;
        private long _updateCount;
        private AocStagedNativeDiagnostic? _diagnostic;
        private string _lastError = string.Empty;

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
            _log?.LogInfo("[AOC-MW-0.3.24] UNITY_AWAKE thread=" +
                Environment.CurrentManagedThreadId + " plugin_load_thread=" +
                _pluginLoadThreadId + " native_load=NOT_ATTEMPTED");
        }

        private void Update()
        {
            _updateCount++;
            int frame = Time.frameCount;
            if (!_firstUpdateLogged)
            {
                _firstUpdateLogged = true;
                _log?.LogInfo("[AOC-MW-0.3.24] UNITY_UPDATE_FIRST thread=" +
                    Environment.CurrentManagedThreadId + " plugin_load_thread=" +
                    _pluginLoadThreadId + " frame=" + frame);
            }
            if (frame >= 600 && frame % 600 == 0 && frame != _lastHeartbeatFrame)
            {
                _lastHeartbeatFrame = frame;
                _log?.LogInfo("[AOC-MW-0.3.24] UNITY_UPDATE_HEARTBEAT frame=" +
                    frame + " updates=" + _updateCount + " native=MANUAL_STAGED");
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
                        _log?.LogWarning("[AOC-MW-0.3.24] IMGUI_API_UNAVAILABLE");
                    }
                    return;
                }

                float width = Math.Max(300f, Math.Min(Screen.width - 24f, 640f));
                float left = 12f;
                float top = 24f;
                float inner = width - 24f;
                AocStagedNativeDiagnostic? diag = _diagnostic;

                InvokeGui(_guiBoxMethod!, new Rect(left, top, width, 326f),
                    "AOC Modern Warfare 0.3.24 — ANDROID PRIVATE CACHE");
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 27f, inner, 22f),
                    "Plugin: ACTIVE | Unity Update: " + (_firstUpdateLogged ? "OK" : "WAITING"));
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 50f, inner, 22f),
                    "Native auto-load: OFF | Game object reads: OFF");
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 74f, inner, 22f),
                    "Completed stages: " + (diag?.CompletedStages ?? 0) + "/" + (diag?.TotalStages ?? 9));
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 98f, inner, 36f),
                    "Next: " + (diag?.NextAction ?? "RUN STAGE 0 — CHECK PLUGIN FOLDER ONLY"));
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 138f, inner, 60f),
                    Limit(diag?.Details ?? "Stage 0 checks only the plugin folder and sidecar file metadata. No Unity API, native API, cache copy or resolver operation.", 190));
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 201f, inner, 42f),
                    Limit(_lastError, 145));
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 247f, inner, 22f),
                    "Frames: " + Time.frameCount + " | Updates: " + _updateCount);
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 270f, inner, 22f),
                    "One tap = one operation. Wait for result before continuing.");

                if (diag == null || (!diag.Faulted && !diag.Complete))
                {
                    string action = diag?.NextAction ?? "RUN STAGE 0 — CHECK PLUGIN FOLDER ONLY";
                    if (InvokeGuiButton(_guiButtonMethod!, new Rect(left + 12f, top + 292f, inner, 26f), action))
                        RunNextStage();
                }
                else
                {
                    string finalState = diag.Faulted
                        ? "LOCKED — disable this build after recording failed stage"
                        : "DONE — no game data or objects were read";
                    InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 292f, inner, 26f), finalState);
                }
            }
            catch (Exception ex)
            {
                if (!_guiUnavailableLogged)
                {
                    _guiUnavailableLogged = true;
                    _log?.LogWarning("[AOC-MW-0.3.24] IMGUI_DRAW_FAILED " +
                        ex.GetType().FullName + ": " + ex.Message);
                }
            }
        }

        private void RunNextStage()
        {
            if (_diagnostic == null)
                _diagnostic = new AocStagedNativeDiagnostic(_pluginDirectory);
            try
            {
                int stage = _diagnostic.CompletedStages;
                _log?.LogWarning("[AOC-MW-0.3.24] BEGIN_STAGE " + stage +
                    " " + _diagnostic.NextAction);
                _diagnostic.RunNextStage();
                _log?.LogInfo("[AOC-MW-0.3.24] STAGE_PASSED completed=" +
                    _diagnostic.CompletedStages + " status=" + _diagnostic.Status +
                    " details=" + _diagnostic.Details);
                _lastError = string.Empty;
            }
            catch (Exception ex)
            {
                _lastError = ex.GetType().FullName + ": " + ex.Message;
                _log?.LogError("[AOC-MW-0.3.24] STAGE_FAILED_LOCKED " + _lastError);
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
                if (candidate != null) { _guiType = candidate; break; }
            }
            if (_guiType == null)
            {
                try
                {
                    Assembly assembly = Assembly.Load(new AssemblyName("UnityEngine.IMGUIModule"));
                    _guiType = assembly.GetType("UnityEngine.GUI", false);
                }
                catch { _guiType = null; }
            }
            if (_guiType == null) return false;
            Type[] signature = { typeof(Rect), typeof(string) };
            _guiBoxMethod = _guiType.GetMethod("Box", BindingFlags.Public | BindingFlags.Static, null, signature, null);
            _guiLabelMethod = _guiType.GetMethod("Label", BindingFlags.Public | BindingFlags.Static, null, signature, null);
            _guiButtonMethod = _guiType.GetMethod("Button", BindingFlags.Public | BindingFlags.Static, null, signature, null);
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
            _log?.LogInfo("[AOC-MW-0.3.24] UNITY_COMPONENT_DESTROYED updates=" + _updateCount);
        }
    }
}
