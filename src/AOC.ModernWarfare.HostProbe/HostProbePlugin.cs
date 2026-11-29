using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;

namespace AOC.ModernWarfare.HostProbe
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class HostProbePlugin : BasePlugin
    {
        public const string PluginGuid = "com.aoc.modernwarfare.hostprobe";
        public const string PluginName = "AOC Modern Warfare Managed Baseline";
        public const string PluginVersion = "0.3.19.0";

        public override void Load()
        {
            int loadThreadId = Environment.CurrentManagedThreadId;
            HostProbeBehaviour.Initialize(Log, loadThreadId);

            Log.LogInfo(
                "[AOC-MW-MANAGED-BASELINE] PLUGIN_LOAD version=" + PluginVersion +
                " unity_target=IL2CPP package_target=com.JoySparkGames.AgesofConflict" +
                " load_thread=" + loadThreadId);

            AddComponent<HostProbeBehaviour>();
        }
    }
}
