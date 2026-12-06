using System;
using System.IO;
using System.Runtime.InteropServices;
using AOC.ModernWarfare;

namespace AOC.ModernWarfare.HostProbe
{
    /// <summary>
    /// Nine isolated gates. Stage 0 is managed file metadata only; each later API family
    /// is deliberately separated to identify the exact operation that exits the process.
    /// No game objects or gameplay data are accessed.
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
        private string _sourceSidecarPath = string.Empty;
        private string _privateCachePath = string.Empty;
        private string _stagedSidecarPath = string.Empty;
        private bool _faulted;

        private static readonly string[] StageNames =
        {
            "CHECK PLUGIN FOLDER ONLY",
            "RESOLVE ANDROID PRIVATE CACHE",
            "COPY SIDECAR TO PRIVATE CACHE",
            "REGISTER DLL RESOLVER",
            "LOAD SIDECAR ONLY",
            "CHECK ABI AND BUILD ID",
            "PREFLIGHT libil2cpp SYMBOLS",
            "INITIALIZE READ-ONLY BRIDGE",
            "CHECK UNITY / IL2CPP THREAD"
        };

        public int CompletedStages { get; private set; }
        public int TotalStages => StageNames.Length;
        public bool Faulted => _faulted;
        public bool Complete => CompletedStages >= StageNames.Length && !_faulted;
        public string Status { get; private set; } = "STAGED_DIAGNOSTIC_READY";
        public string Details { get; private set; } = "No diagnostic stage has run.";
        public string NextAction => _faulted ? "LOCKED — disable this build if the game is unstable" :
            Complete ? "All gates passed; no game objects were read." :
            "RUN STAGE " + CompletedStages + " — " + StageNames[CompletedStages];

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
                    case 0: ValidatePluginFolderOnly(); break;
                    case 1: ReadAndroidPrivateCachePathOnly(); break;
                    case 2: CopySidecarOnly(); break;
                    case 3: RegisterResolverOnly(); break;
                    case 4: LoadSidecarOnly(); break;
                    case 5: CheckAbiAndBuildId(); break;
                    case 6: PreflightIl2CppSymbols(); break;
                    case 7: InitializeReadOnlyBridge(); break;
                    case 8: CheckUnityIl2CppThread(); break;
                    default: throw new InvalidOperationException("Unknown diagnostic stage.");
                }
                CompletedStages++;
                Status = CompletedStages == StageNames.Length
                    ? "ALL_STAGED_GATES_PASSED"
                    : "STAGE_" + stage + "_PASSED";
            }
            catch (Exception ex)
            {
                _faulted = true;
                Status = "STAGE_" + stage + "_FAILED_LOCKED";
                Details = StageNames[stage] + " failed: " + ex.GetType().FullName + ": " + ex.Message;
                throw;
            }
        }

        private void ValidatePluginFolderOnly()
        {
            _sourceSidecarPath = AocNativeLibraryBootstrap.ValidatePackagedSidecar(_pluginDirectory);
            var info = new FileInfo(_sourceSidecarPath);
            Details = "Plugin directory and packaged ARM64 sidecar verified; bytes=" +
                info.Length + ". No Unity/native API or file write was used.";
        }

        private void ReadAndroidPrivateCachePathOnly()
        {
            if (string.IsNullOrEmpty(_sourceSidecarPath))
                throw new InvalidOperationException("Stage 0 has not passed.");
            _privateCachePath = AocNativeLibraryBootstrap.ResolveAndroidPrivateCacheDirectory();
            Details = "Android app-private cache directory found (no Unity API / no Java bridge / no writes): " + _privateCachePath +
                ". No directory/file was created or modified.";
        }

        private void CopySidecarOnly()
        {
            if (string.IsNullOrEmpty(_sourceSidecarPath) || string.IsNullOrEmpty(_privateCachePath))
                throw new InvalidOperationException("Stages 0 and 1 must pass first.");
            _stagedSidecarPath = AocNativeLibraryBootstrap.CopySidecarToPrivateCache(
                _sourceSidecarPath, _privateCachePath);
            var info = new FileInfo(_stagedSidecarPath);
            Details = "Sidecar copied and SHA-256 verified; bytes=" + info.Length +
                "; path=" + _stagedSidecarPath;
        }

        private void RegisterResolverOnly()
        {
            if (string.IsNullOrEmpty(_stagedSidecarPath))
                throw new InvalidOperationException("Stage 2 has not passed.");
            AocNativeLibraryBootstrap.RegisterResolver(_pluginDirectory, _stagedSidecarPath);
            Details = "Core assembly DllImport resolver registered. No native library was loaded.";
        }

        private void LoadSidecarOnly()
        {
            if (string.IsNullOrEmpty(_stagedSidecarPath))
                throw new InvalidOperationException("Stage 2 has not passed.");
            _sidecarHandle = NativeLibrary.Load(_stagedSidecarPath);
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
            const string prefix = "AOCMW-0.3.24;abi=1;package=com.JoySparkGames.AgesofConflict;game=4.5.2;unity=6000.3.8f1;metadata=39;target=";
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
            _runtime = new Il2CppReadOnlyRuntime();
            _runtime.Initialize(IntPtr.Zero);
            Details = "Read-only bridge initialized from preflight function table. No scene or game object access performed.";
        }

        private void CheckUnityIl2CppThread()
        {
            if (_runtime == null) throw new InvalidOperationException("Bridge initialization has not passed.");
            _runtime.MarkCurrentThreadAsUnityMainThread();
            Details = "Current Unity callback thread passed IL2CPP VM-thread check.";
        }
    }
}
