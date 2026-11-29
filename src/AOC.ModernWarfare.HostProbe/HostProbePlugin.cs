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
        public const string PluginName = "AOC Modern Warfare Live Probe";
        public const string PluginVersion = "0.3.13.0";
        public override void Load()
        {
            int loadThreadId = Environment.CurrentManagedThreadId;
            HostProbeBehaviour.Initialize(Log, loadThreadId);
            try
            {
                string assemblyPath = typeof(HostProbePlugin).Assembly.Location;
                string? directory = Path.GetDirectoryName(assemblyPath);
                if (!string.IsNullOrWhiteSpace(directory)) AocProbeFileTrace.Configure(directory);
            }
            catch (Exception ex) { Log.LogWarning("[AOC-MW-HOST-PROBE] FILE_TRACE_UNAVAILABLE " + ex.GetType().FullName); }
            string marker = "[AOC-MW-HOST-PROBE] PLUGIN_LOAD" +
                " version=" + PluginVersion + " unity_target=IL2CPP" +
                " package_target=com.JoySparkGames.AgesofConflict" + " load_thread=" + loadThreadId;
            Log.LogInfo(marker); AocProbeFileTrace.Write(marker);
            AddComponent<HostProbeBehaviour>();
        }
    }
}