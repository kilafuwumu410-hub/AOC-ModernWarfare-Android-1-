using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using AOC.ModernWarfare;
namespace AOC.ModernWarfare.HostProbe
{
    internal static class AocNativeLibraryBootstrap
    {
        private const string RuntimeLibraryName = "aoc_readonly_runtime";
        private const string Il2CppLibraryName = "libil2cpp.so";
        private static readonly object Gate = new object();
        private static readonly Dictionary<string, IntPtr> Handles = new Dictionary<string, IntPtr>(StringComparer.Ordinal);
        private static string _pluginDirectory = string.Empty;
        private static bool _configured;
        public static void Configure(string pluginDirectory)
        {
            if (string.IsNullOrWhiteSpace(pluginDirectory)) throw new ArgumentException("Plugin directory is required.", nameof(pluginDirectory));
            string fullPath = Path.GetFullPath(pluginDirectory);
            if (!Directory.Exists(fullPath)) throw new DirectoryNotFoundException("Plugin directory does not exist: " + fullPath);
            lock (Gate)
            {
                if (_configured)
                {
                    if (!string.Equals(_pluginDirectory, fullPath, StringComparison.Ordinal)) throw new InvalidOperationException("Native library resolver was already configured for a different plugin directory.");
                    return;
                }
                _pluginDirectory = fullPath;
                NativeLibrary.SetDllImportResolver(typeof(Il2CppReadOnlyRuntime).Assembly, Resolve);
                _configured = true;
            }
        }
        public static IntPtr AcquireIl2CppHandle()
        {
            lock (Gate) { EnsureConfigured(); return LoadAndRetain(Il2CppLibraryName, Il2CppLibraryName); }
        }
        private static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
        {
            lock (Gate)
            {
                EnsureConfigured();
                if (string.Equals(libraryName, RuntimeLibraryName, StringComparison.Ordinal))
                {
                    string path = Path.Combine(_pluginDirectory, "libaoc_readonly_runtime.so");
                    if (!File.Exists(path)) throw new DllNotFoundException("Missing Android sidecar library: " + path);
                    return LoadAndRetain(RuntimeLibraryName, path);
                }
                if (string.Equals(libraryName, Il2CppLibraryName, StringComparison.Ordinal)) return LoadAndRetain(Il2CppLibraryName, Il2CppLibraryName);
                return IntPtr.Zero;
            }
        }
        private static IntPtr LoadAndRetain(string key, string pathOrName)
        {
            if (Handles.TryGetValue(key, out IntPtr current) && current != IntPtr.Zero) return current;
            IntPtr loaded = NativeLibrary.Load(pathOrName);
            if (loaded == IntPtr.Zero) throw new DllNotFoundException("NativeLibrary.Load returned a null handle for " + pathOrName);
            Handles[key] = loaded; return loaded;
        }
        private static void EnsureConfigured()
        {
            if (!_configured) throw new InvalidOperationException("Configure the AOC native library resolver before initializing the runtime.");
        }
    }
}