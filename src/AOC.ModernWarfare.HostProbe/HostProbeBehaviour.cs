using System;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace AOC.ModernWarfare.HostProbe
{
    /// <summary>
    /// Minimal managed-only startup baseline.
    /// This class intentionally has no native loader, IL2CPP bridge, worker thread,
    /// filesystem trace, or gameplay write path.
    /// </summary>
    public sealed class HostProbeBehaviour : MonoBehaviour
    {
        private static ManualLogSource? _log;
        private static int _pluginLoadThreadId;
        private bool _firstUpdateLogged;
        private bool _safeModeMarkerLogged;
        private int _lastHeartbeatFrame = -1;
        private long _updateCount;

        private static string _overlayRuntimeStatus = "WAITING_FOR_UNITY_UPDATE";
        private static Type? _guiType;
        private static MethodInfo? _guiBoxMethod;
        private static MethodInfo? _guiLabelMethod;
        private static bool _guiLookupAttempted;
        private static bool _guiUnavailableLogged;

        public HostProbeBehaviour(IntPtr pointer) : base(pointer) { }

        internal static void Initialize(ManualLogSource log, int pluginLoadThreadId)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _pluginLoadThreadId = pluginLoadThreadId;
            _overlayRuntimeStatus = "MANAGED_ONLY_NATIVE_DISABLED";
        }

        private void Awake()
        {
            _log?.LogInfo(
                "[AOC-MW-MANAGED-BASELINE] UNITY_AWAKE thread=" +
                Environment.CurrentManagedThreadId +
                " plugin_load_thread=" + _pluginLoadThreadId);
        }

        private void Update()
        {
            int frame = Time.frameCount;
            _updateCount++;

            if (!_firstUpdateLogged)
            {
                _firstUpdateLogged = true;
                _overlayRuntimeStatus = "UNITY_UPDATE_OK";
                _log?.LogInfo(
                    "[AOC-MW-MANAGED-BASELINE] UNITY_UPDATE_FIRST thread=" +
                    Environment.CurrentManagedThreadId +
                    " plugin_load_thread=" + _pluginLoadThreadId +
                    " frame=" + frame);
            }

            if (!_safeModeMarkerLogged)
            {
                _safeModeMarkerLogged = true;
                _overlayRuntimeStatus = "MANAGED_ONLY_NATIVE_DISABLED";
                _log?.LogInfo(
                    "[AOC-MW-MANAGED-BASELINE] NATIVE_DISABLED native_load=SKIPPED " +
                    "il2cpp_bridge=NOT_TOUCHED worker_threads=0 gameplay_writes=0");
            }

            if (frame >= 600 && frame % 600 == 0 && frame != _lastHeartbeatFrame)
            {
                _lastHeartbeatFrame = frame;
                _log?.LogInfo(
                    "[AOC-MW-MANAGED-BASELINE] UNITY_UPDATE_HEARTBEAT frame=" +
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
                        _log?.LogWarning("[AOC-MW-MANAGED-BASELINE] IMGUI_API_UNAVAILABLE");
                    }
                    return;
                }

                float width = Math.Max(260f, Math.Min(Screen.width - 24f, 560f));
                float left = 12f;
                float top = 42f;

                InvokeGui(_guiBoxMethod!, new Rect(left, top, width, 140f),
                    "AOC Modern Warfare 0.3.19 — MANAGED BASELINE");
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 28f, width - 24f, 22f),
                    "Plugin component: ACTIVE | Unity Update: " + (_firstUpdateLogged ? "OK" : "WAITING"));
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 52f, width - 24f, 22f),
                    "Runtime: " + _overlayRuntimeStatus);
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 76f, width - 24f, 22f),
                    "Frames: " + Time.frameCount + " | Updates: " + _updateCount);
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 100f, width - 24f, 28f),
                    "Native loader: OFF | IL2CPP: untouched");
            }
            catch (Exception ex)
            {
                if (!_guiUnavailableLogged)
                {
                    _guiUnavailableLogged = true;
                    _log?.LogWarning("[AOC-MW-MANAGED-BASELINE] IMGUI_DRAW_FAILED " +
                        ex.GetType().FullName + ": " + ex.Message);
                }
            }
        }

        private static bool ResolveGuiMethods()
        {
            if (_guiLookupAttempted)
                return _guiType != null && _guiBoxMethod != null && _guiLabelMethod != null;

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
            return _guiBoxMethod != null && _guiLabelMethod != null;
        }

        private static void InvokeGui(MethodInfo method, Rect rect, string value)
        {
            method.Invoke(null, new object[] { rect, value });
        }

        private void OnDestroy()
        {
            _log?.LogInfo(
                "[AOC-MW-MANAGED-BASELINE] UNITY_COMPONENT_DESTROYED updates=" + _updateCount);
        }
    }
}
