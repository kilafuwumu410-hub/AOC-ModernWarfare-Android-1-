using System;
using System.IO;
using System.Reflection;
using System.Threading;
using AOC.ModernWarfare;
using AOC.ModernWarfare.Core;
using BepInEx.Logging;
using UnityEngine;
namespace AOC.ModernWarfare.HostProbe
{
    public sealed class HostProbeBehaviour : MonoBehaviour
    {
        private static ManualLogSource? _log;
        private static int _pluginLoadThreadId;
        private static UnityMainThreadDispatcher? _dispatcher;
        private static int _dispatchPostState;
        private static int _dispatchCallbackThread;
        private static Il2CppReadOnlyRuntime? _liveRuntime;
        private static AocLiveSnapshotCoordinator? _snapshotCoordinator;
        private bool _firstUpdateLogged, _safeModeMarkerLogged;
        private int _firstUpdateThreadId, _previousUpdateThreadId, _lastReportedHeartbeat = -1, _lastLoggedDispatchState;
        private int _nextRuntimeAttemptFrame, _runtimeRetryDelayFrames = 120, _nextSnapshotFrame;
        private long _updateCount;
        private static string _overlayRuntimeStatus = "WAITING_FOR_UNITY_UPDATE";
        private static string _overlayLastError = "none";
        private static Type? _guiType;
        private static MethodInfo? _guiBoxMethod;
        private static MethodInfo? _guiLabelMethod;
        private static bool _guiLookupAttempted;
        private static bool _guiUnavailableLogged;
        private int _threadSwitchCount;
        public HostProbeBehaviour(IntPtr pointer) : base(pointer) { }
        internal static void Initialize(ManualLogSource log, int pluginLoadThreadId)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _pluginLoadThreadId = pluginLoadThreadId; _dispatcher = null; _liveRuntime = null; _snapshotCoordinator = null;
            _overlayRuntimeStatus = "SAFE_MODE_NATIVE_DISABLED"; _overlayLastError = "native bootstrap intentionally disabled after 0.3.17 startup crash";
            Interlocked.Exchange(ref _dispatchPostState, 0); Interlocked.Exchange(ref _dispatchCallbackThread, 0);
        }
        private void Awake()
        {
            int thread = Environment.CurrentManagedThreadId;
            string line = "[AOC-MW-HOST-PROBE] UNITY_AWAKE awake_thread=" + thread + " plugin_load_thread=" + _pluginLoadThreadId;
            _log?.LogInfo(line); AocProbeFileTrace.Write(line);
        }
        private void Update()
        {
            int thread = Environment.CurrentManagedThreadId, frame = Time.frameCount; _updateCount++;
            if (!_firstUpdateLogged)
            {
                _firstUpdateLogged = true; _firstUpdateThreadId = thread; _previousUpdateThreadId = thread;
                _overlayRuntimeStatus = "UNITY_UPDATE_OK";
                string line = "[AOC-MW-HOST-PROBE] UNITY_UPDATE_FIRST update_thread=" + thread + " plugin_load_thread=" + _pluginLoadThreadId + " frame=" + frame;
                _log?.LogInfo(line); AocProbeFileTrace.Write(line); StartSynchronizationContextRoundTrip();
            }
            else if (thread != _previousUpdateThreadId)
            {
                _threadSwitchCount++;
                string line = "[AOC-MW-HOST-PROBE] UPDATE_THREAD_CHANGED previous=" + _previousUpdateThreadId + " current=" + thread + " switches=" + _threadSwitchCount;
                _log?.LogWarning(line); AocProbeFileTrace.Write(line); _previousUpdateThreadId = thread;
            }
            ReportSynchronizationContextResult(thread);
            // 0.3.18 SAFE MODE: never stage or load the native sidecar during startup.
            // The 0.3.17 candidate crashed before the main menu on the user's device.
            // Keep the managed diagnostic component alive while isolating native bootstrap.
            if (!_safeModeMarkerLogged)
            {
                _safeModeMarkerLogged = true;
                const string safe = "[AOC-MW-SAFE-MODE] SAFE_MODE_NATIVE_DISABLED native_load=SKIPPED snapshot=SKIPPED";
                _overlayRuntimeStatus = "SAFE_MODE_NATIVE_DISABLED";
                _overlayLastError = "native loading disabled for startup stability";
                _log?.LogWarning(safe); AocProbeFileTrace.Write(safe);
            }
            int heartbeat = frame / 600;
            if (heartbeat > 0 && heartbeat != _lastReportedHeartbeat && frame % 600 == 0)
            {
                _lastReportedHeartbeat = heartbeat;
                string line = "[AOC-MW-HOST-PROBE] UNITY_UPDATE_HEARTBEAT frame=" + frame + " updates=" + _updateCount +
                    " first_update_thread=" + _firstUpdateThreadId + " current_thread=" + thread + " thread_switches=" + _threadSwitchCount;
                _log?.LogInfo(line); AocProbeFileTrace.Write(line);
            }
        }
        private void TryInitializeLiveRuntime(int frame)
        {
            _nextRuntimeAttemptFrame = frame + _runtimeRetryDelayFrames;
            Il2CppReadOnlyRuntime? candidate = null;
            try
            {
                string assemblyPath = typeof(HostProbePlugin).Assembly.Location;
                string? directory = Path.GetDirectoryName(assemblyPath);
                if (string.IsNullOrWhiteSpace(directory)) throw new InvalidOperationException("Could not determine plugin DLL directory.");
                AocNativeLibraryBootstrap.Configure(directory);
                IntPtr handle = AocNativeLibraryBootstrap.AcquireIl2CppHandle();
                candidate = new Il2CppReadOnlyRuntime();
                candidate.Initialize(handle);
                string buildId = candidate.NativeBuildId;
                candidate.MarkCurrentThreadAsUnityMainThread();
                var coordinator = new AocLiveSnapshotCoordinator(candidate);
                _liveRuntime = candidate; _snapshotCoordinator = coordinator; _nextSnapshotFrame = frame; _runtimeRetryDelayFrames = 120;
                _overlayRuntimeStatus = "READONLY_RUNTIME_READY"; _overlayLastError = "none";
                string ready = "[AOC-MW-LIVE-PROBE] READONLY_RUNTIME_READY unity_thread=" + Environment.CurrentManagedThreadId +
                    " native_library=libaoc_readonly_runtime.so il2cpp_library=libil2cpp.so native_build=" + buildId;
                _log?.LogInfo(ready); AocProbeFileTrace.Write(ready);
            }
            catch (Exception ex)
            {
                try { candidate?.Dispose(); }
                catch (Exception cleanup) { _log?.LogWarning("[AOC-MW-LIVE-PROBE] INIT_CLEANUP_FAILED error=" + cleanup.GetType().FullName); }
                _overlayRuntimeStatus = "RUNTIME_INIT_FAILED"; _overlayLastError = ex.GetType().Name + ": " + ex.Message;
                string failed = "[AOC-MW-LIVE-PROBE] READONLY_RUNTIME_INIT_FAILED retry_frame=" + _nextRuntimeAttemptFrame +
                    " retry_delay_frames=" + _runtimeRetryDelayFrames + " error=" + ex.GetType().FullName + ": " + ex.Message;
                _log?.LogWarning(failed); AocProbeFileTrace.Write(failed);
                _runtimeRetryDelayFrames = Math.Min(_runtimeRetryDelayFrames * 2, 1800);
            }
        }
        private void CaptureLiveSnapshot()
        {
            try
            {
                AocLiveGameSnapshot snapshot = _snapshotCoordinator!.CaptureFromScene();
                string line = snapshot.ToDiagnosticLine(); _log?.LogInfo(line); AocProbeFileTrace.Write(line);
                if (!string.IsNullOrEmpty(snapshot.GameDataError))
                {
                    string error = "[AOC-MW-LIVE-SNAPSHOT] GAMEDATA_READ_FAILED " + snapshot.GameDataError;
                    _log?.LogWarning(error); AocProbeFileTrace.Write(error);
                }
                if (!string.IsNullOrEmpty(snapshot.TroopManagerError))
                {
                    string error = "[AOC-MW-LIVE-SNAPSHOT] TROOP_MANAGER_READ_FAILED " + snapshot.TroopManagerError;
                    _log?.LogWarning(error); AocProbeFileTrace.Write(error);
                }
            }
            catch (Exception ex)
            {
                string error = "[AOC-MW-LIVE-SNAPSHOT] CAPTURE_FAILED " + ex.GetType().FullName + ": " + ex.Message;
                _log?.LogWarning(error); AocProbeFileTrace.Write(error);
            }
        }
        private static void StartSynchronizationContextRoundTrip()
        {
            try
            {
                UnityMainThreadDispatcher d = UnityMainThreadDispatcher.CaptureCurrent(); _dispatcher = d;
                Interlocked.Exchange(ref _dispatchPostState, 1);
                var worker = new Thread(() =>
                {
                    try
                    {
                        d.Post(() =>
                        {
                            Interlocked.Exchange(ref _dispatchCallbackThread, Environment.CurrentManagedThreadId);
                            Interlocked.Exchange(ref _dispatchPostState, d.IsMainThread ? 2 : -1);
                        });
                    }
                    catch { Interlocked.Exchange(ref _dispatchPostState, -2); }
                }) { IsBackground = true, Name = "AOC-MW-HostProbe-PostTest" };
                worker.Start();
            }
            catch (Exception ex)
            {
                Interlocked.Exchange(ref _dispatchPostState, -3);
                _log?.LogWarning("[AOC-MW-HOST-PROBE] SYNC_CONTEXT_UNAVAILABLE exception=" + ex.GetType().FullName);
            }
        }
        private void ReportSynchronizationContextResult(int currentThread)
        {
            int state = Volatile.Read(ref _dispatchPostState);
            if (state == 0 || state == 1 || state == _lastLoggedDispatchState) return;
            _lastLoggedDispatchState = state; int callbackThread = Volatile.Read(ref _dispatchCallbackThread);
            if (state == 2)
            {
                string line = "[AOC-MW-HOST-PROBE] SYNC_CONTEXT_POST_OK callback_thread=" + callbackThread + " update_thread=" + currentThread;
                _log?.LogInfo(line); AocProbeFileTrace.Write(line);
            }
            else if (state == -1)
            {
                string line = "[AOC-MW-HOST-PROBE] SYNC_CONTEXT_POST_WRONG_THREAD callback_thread=" + callbackThread + " update_thread=" + currentThread;
                _log?.LogWarning(line); AocProbeFileTrace.Write(line);
            }
            else if (state == -2)
            {
                _log?.LogWarning("[AOC-MW-HOST-PROBE] SYNC_CONTEXT_POST_FAILED"); AocProbeFileTrace.Write("[AOC-MW-HOST-PROBE] SYNC_CONTEXT_POST_FAILED");
            }
        }

        private void OnGUI()
        {
            // Resolve UnityEngine.GUI at runtime so IMGUI is optional at compile time.
            try
            {
                if (!ResolveGuiMethods())
                {
                    if (!_guiUnavailableLogged)
                    {
                        _guiUnavailableLogged = true;
                        const string warning = "[AOC-MW-HOST-PROBE] IMGUI_API_UNAVAILABLE overlay_not_drawn";
                        _log?.LogWarning(warning);
                        AocProbeFileTrace.Write(warning);
                    }
                    return;
                }
                float width = Math.Max(260f, Math.Min(Screen.width - 24f, 560f));
                float left = 12f, top = 42f;
                InvokeGui(_guiBoxMethod!, new Rect(left, top, width, 148f), "AOC Modern Warfare 0.3.17 — DIAGNOSTICS");
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 28f, width - 24f, 22f),
                    "Plugin component: ACTIVE | Unity Update: " + (_firstUpdateLogged ? "OK" : "WAITING"));
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 51f, width - 24f, 22f),
                    "Runtime: " + _overlayRuntimeStatus);
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 74f, width - 24f, 22f),
                    "Frames: " + Time.frameCount + " | Updates: " + _updateCount);
                InvokeGui(_guiLabelMethod!, new Rect(left + 12f, top + 97f, width - 24f, 42f),
                    "Last init error: " + _overlayLastError);
            }
            catch (Exception ex)
            {
                _overlayLastError = "Overlay: " + ex.GetType().Name + ": " + ex.Message;
                if (!_guiUnavailableLogged)
                {
                    _guiUnavailableLogged = true;
                    _log?.LogWarning("[AOC-MW-HOST-PROBE] IMGUI_DRAW_FAILED " + _overlayLastError);
                    AocProbeFileTrace.Write("[AOC-MW-HOST-PROBE] IMGUI_DRAW_FAILED " + _overlayLastError);
                }
            }
        }

        private static bool ResolveGuiMethods()
        {
            if (_guiLookupAttempted) return _guiType != null && _guiBoxMethod != null && _guiLabelMethod != null;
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
            return _guiBoxMethod != null && _guiLabelMethod != null;
        }

        private static void InvokeGui(MethodInfo method, Rect rect, string value)
        {
            method.Invoke(null, new object[] { rect, value });
        }
        private void OnDestroy()
        {
            string line = "[AOC-MW-HOST-PROBE] UNITY_COMPONENT_DESTROYED updates=" + _updateCount + " thread_switches=" + _threadSwitchCount;
            _log?.LogInfo(line); AocProbeFileTrace.Write(line);
            if (_liveRuntime != null)
            {
                try { _liveRuntime.Dispose(); }
                catch (Exception ex) { _log?.LogWarning("[AOC-MW-LIVE-PROBE] RUNTIME_SHUTDOWN_FAILED " + ex.GetType().FullName + ": " + ex.Message); }
                _liveRuntime = null; _snapshotCoordinator = null;
            }
        }
    }
}