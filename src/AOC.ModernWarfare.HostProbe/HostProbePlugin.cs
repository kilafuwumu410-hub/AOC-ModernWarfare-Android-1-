using System;
using System.IO;
using BepInEx;
using BepInEx.Unity.IL2CPP;

namespace AOC.ModernWarfare.HostProbe
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class HostProbePlugin : BasePlugin
    {
        public const string PluginGuid = "com.aoc.modernwarfare.hostprobe";
        public const string PluginName = "AOC Modern Warfare Staged Native Diagnostic";
        public const string PluginVersion = "0.3.22.0";

        public override void Load()
        {
            int loadThreadId = Environment.CurrentManagedThreadId;
            string assemblyLocation = typeof(HostProbePlugin).Assembly.Location;
            string pluginDirectory = string.IsNullOrWhiteSpace(assemblyLocation)
                ? string.Empty
                : (Path.GetDirectoryName(assemblyLocation) ?? string.Empty);

            HostProbeBehaviour.Initialize(Log, loadThreadId, pluginDirectory);
            Log.LogInfo(
                "[AOC-MW-0.3.22] PLUGIN_LOAD managed_only=true native_diagnostic=MANUAL_ONLY" +
                " package_target=com.JoySparkGames.AgesofConflict load_thread=" + loadThreadId);
            AddComponent<HostProbeBehaviour>();
        }
    }
}
