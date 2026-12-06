using System;
using System.IO;
using System.Runtime.InteropServices;
using AOC.ModernWarfare;

namespace AOC.ModernWarfare.HostProbe
{
    /// <summary>
    /// One-click-per-stage diagnostic. No game objects are searched or read in this version.
    /// A stage failure permanently blocks subsequent stages for this process.
    /// </summary>
    internal sealed class AocStagedNativeDiagnostic
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int AbiVersionDelegate();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr BuildIdDelegate();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int PreflightDelegate();

        private IntPtr _sidecarHandle;
        private AbiVersionDelegate? _getAbiVersion;
        private BuildIdDelegate? _getBuildId;
        private PreflightDelegate? _preflight;
        private Il2CppReadOnlyRuntime? _runtime;
        private readonly string _pluginDirectory;
        private bool _faulted;

        public int CompletedStages { get; private set; }
        public bool Faulted => _faulted;
        public bool Complete => CompletedStages >= 6 && !_faulted;
        public string Status { get; private set; } = "STAGED_DIAGNOSTIC_READY";
        public string Details { get; private set; } = "No native stage has run.";
        public string NextAction => _faulted ? "LOCKED — restart and review last stage" :
            Complete ? "Diagnostic gates complete; no game objects were read." :
            "RUN STAGE " + CompletedStages + " — " + StageNames[CompletedStages];

        private static readonly string[] StageNames =
        {
            "PREPARE PRIVATE CACHE",
            "LOAD SIDECAR ONLY",
            "CHECK ABI AND BUILD ID",
            "PREFLIGHT libil2cpp SYMBOLS",
            "INITIALIZE READ-ONLY BRIDGE",
            "CHECK UNITY / IL2CPP THREAD"
        };

        public AocStagedNativeDiagnostic(string pluginDirectory)
        {
            _pluginDirectory = pluginDirectory ?? string.Empty;
        }

        public void RunNextStage()
        {
            if (_faulted || Complete) return;
            int stage = CompletedStages;
            Status = "RUNNING_STAGE_" + stage;
            Details = StageNames[stage];
            try
            {
                switch (stage)
                {
                    case 0: PreparePrivateCache(); break;
                    case 1: LoadSidecarOnly(); break;
                    case 2: CheckAbiAndBuildId(); break;
                    case 3: PreflightIl2CppSymbols(); break;
                    case 4: InitializeReadOnlyBridge(); break;
                    case 5: CheckUnityIl2CppThread(); break;
                    default: throw new InvalidOperationException("Unknown diagnostic stage.");
                }
                CompletedStages++;
                Status = CompletedStages == 6 ? "ALL_STAGED_GATES_PASSED" : "STAGE_" + stage + "_PASSED";
            }
            catch (Exception ex)
            {
                _faulted = true;
                Status = "STAGE_" + stage + "_FAILED_LOCKED";
                Details = StageNames[stage] + " failed: " + ex.GetType().FullName + ": " + ex.Message;
                throw;
            }
        }

        private void PreparePrivateCache()
        {
            AocNativeLibraryBootstrap.Configure(_pluginDirectory);
            string staged = AocNativeLibraryBootstrap.StagedRuntimePath;
            if (string.IsNullOrWhiteSpace(staged) || !File.Exists(staged))
                throw new FileNotFoundException("Private cached sidecar was not created.", staged);
            var info = new FileInfo(staged);
            if (info.Length < 4096)
                throw new InvalidDataException("Cached sidecar size is unexpectedly small: " + info.Length);
            string normalized = Path.GetFullPath(staged).Replace('\\', '/');
            if (!normalized.StartsWith("/data/", StringComparison.Ordinal))
                throw new IOException("Sidecar is not in private application storage: " + normalized);
            Details = "Private sidecar staged; bytes=" + info.Length + "; path=" + normalized;
        }

        private void LoadSidecarOnly()
        {
            string path = AocNativeLibraryBootstrap.StagedRuntimePath;
            if (string.IsNullOrWhiteSpace(path))
                throw new InvalidOperationException("Run stage 0 first.");
            // Keep this explicit handle alive for the process. No IL2CPP API is called here.
            _sidecarHandle = NativeLibrary.Load(path);
            if (_sidecarHandle == IntPtr.Zero)
                throw new DllNotFoundException("NativeLibrary.Load returned a null handle.");
            Details = "Sidecar loaded without calling any exported function.";
        }

        private void CheckAbiAndBuildId()
        {
            if (_sidecarHandle == IntPtr.Zero) throw new InvalidOperationException("Sidecar handle is missing.");
            IntPtr abiPtr = NativeLibrary.GetExport(_sidecarHandle, "aoc_rt_abi_version_v1");
            IntPtr buildPtr = NativeLibrary.GetExport(_sidecarHandle, "aoc_rt_build_id_v1");
            _getAbiVersion = Marshal.GetDelegateForFunctionPointer<AbiVersionDelegate>(abiPtr);
            _getBuildId = Marshal.GetDelegateForFunctionPointer<BuildIdDelegate>(buildPtr);
            int abi = _getAbiVersion();
            IntPtr buildPtrValue = _getBuildId();
            string buildId = buildPtrValue == IntPtr.Zero ? "unknown" :
                (Marshal.PtrToStringAnsi(buildPtrValue) ?? "unknown");
            const string prefix = "AOCMW-0.3.22;abi=1;package=com.JoySparkGames.AgesofConflict;game=4.5.2;unity=6000.3.8f1;metadata=39;target=";
            if (abi != 1) throw new NotSupportedException("Unexpected sidecar ABI: " + abi);
            if (!buildId.StartsWith(prefix, StringComparison.Ordinal) ||
                !buildId.EndsWith("arm64-v8a", StringComparison.Ordinal))
                throw new NotSupportedException("Sidecar build identity mismatch: " + buildId);
            Details = "ABI=" + abi + "; " + buildId;
        }

        private void PreflightIl2CppSymbols()
        {
            if (_sidecarHandle == IntPtr.Zero) throw new InvalidOperationException("Sidecar handle is missing.");
            IntPtr symbol = NativeLibrary.GetExport(_sidecarHandle, "aoc_rt_preflight_il2cpp_v1");
            _preflight = Marshal.GetDelegateForFunctionPointer<PreflightDelegate>(symbol);
            int status = _preflight();
            if (status != 0)
                throw new InvalidOperationException("libil2cpp dlopen / symbol preflight failed with native status " + status);
            Details = "libil2cpp opened; required exports resolved by dlsym. No IL2CPP API function was invoked.";
        }

        private void InitializeReadOnlyBridge()
        {
            // Native initialization now reuses the retained preflight handle and function table.
            // This stage only installs the resolved API table; it does not search the scene.
            _runtime = new Il2CppReadOnlyRuntime();
            _runtime.Initialize(IntPtr.Zero);
            Details = "Read-only bridge initialized from the preflight function table. No game object access performed.";
        }

        private void CheckUnityIl2CppThread()
        {
            if (_runtime == null) throw new InvalidOperationException("Bridge initialization has not passed.");
            _runtime.MarkCurrentThreadAsUnityMainThread();
            Details = "Current Unity callback thread passed the IL2CPP VM-thread check.";
        }
    }
}
