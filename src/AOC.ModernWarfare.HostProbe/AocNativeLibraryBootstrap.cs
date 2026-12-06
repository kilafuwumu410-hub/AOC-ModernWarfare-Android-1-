using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using AOC.ModernWarfare;

namespace AOC.ModernWarfare.HostProbe
{
    /// <summary>
    /// Native bootstrap primitives split into independently callable stages.
    /// No method in this class is called from plugin Load / Awake / Update.
    /// </summary>
    internal static class AocNativeLibraryBootstrap
    {
        private const string RuntimeLibraryName = "aoc_readonly_runtime";
        private const string RuntimeFileName = "libaoc_readonly_runtime.so";
        private const string Il2CppLibraryName = "libil2cpp.so";
        private static readonly object Gate = new object();
        private static readonly Dictionary<string, IntPtr> Handles = new Dictionary<string, IntPtr>(StringComparer.Ordinal);
        private static string _pluginDirectory = string.Empty;
        private static string _stagedRuntimePath = string.Empty;
        private static bool _configured;

        public static string StagedRuntimePath => _stagedRuntimePath;

        // Stage 0: only inspect the plugin folder and packaged sidecar metadata.
        // No Unity API, hashing, file writes, NativeLibrary API or resolver registration.
        public static string ValidatePackagedSidecar(string pluginDirectory)
        {
            if (string.IsNullOrWhiteSpace(pluginDirectory))
                throw new ArgumentException("Plugin directory is required.", nameof(pluginDirectory));
            string fullPath = Path.GetFullPath(pluginDirectory);
            if (!Directory.Exists(fullPath))
                throw new DirectoryNotFoundException("Plugin directory does not exist: " + fullPath);
            string source = Path.Combine(fullPath, RuntimeFileName);
            var info = new FileInfo(source);
            if (!info.Exists)
                throw new DllNotFoundException("Missing Android sidecar library: " + source);
            if (info.Length < 4096)
                throw new InvalidDataException("Packaged sidecar is unexpectedly small: " + info.Length);
            return source;
        }

        // Stage 1: resolve the target package's existing Android app-private cache directory.
        // This avoids UnityEngine.Application.temporaryCachePath and performs no writes.
        public static string ResolveAndroidPrivateCacheDirectory()
        {
            const string packageName = "com.JoySparkGames.AgesofConflict";
            string[] candidates =
            {
                Path.Combine("/data/user/0", packageName, "cache"),
                Path.Combine("/data/data", packageName, "cache"),
                Path.Combine("/data/user_de/0", packageName, "cache")
            };
            var inspected = new List<string>();
            foreach (string candidate in candidates)
            {
                string fullPath = Path.GetFullPath(candidate);
                string normalized = fullPath.Replace('\\\\', '/');
                if (!normalized.StartsWith("/data/", StringComparison.Ordinal) ||
                    IsSharedStoragePath(normalized))
                {
                    inspected.Add(fullPath + " [rejected: not private app storage]");
                    continue;
                }

                try
                {
                    FileAttributes attributes = File.GetAttributes(fullPath);
                    if ((attributes & FileAttributes.Directory) != 0)
                        return fullPath;
                    inspected.Add(fullPath + " [exists but is not a directory]");
                }
                catch (Exception ex)
                {
                    inspected.Add(fullPath + " [" + ex.GetType().Name + ": " + ex.Message + "]");
                }
            }

            throw new DirectoryNotFoundException(
                "No existing app-private cache directory was accessible for " + packageName +
                ". Checked: " + string.Join(" | ", inspected));
        }

        // Stage 2: private managed file operations only. Does not call Unity or NativeLibrary.
        public static string CopySidecarToPrivateCache(string source, string privateCache)
        {
            if (string.IsNullOrWhiteSpace(source) || !File.Exists(source))
                throw new FileNotFoundException("Packaged ARM64 sidecar is missing.", source);
            if (string.IsNullOrWhiteSpace(privateCache))
                throw new ArgumentException("Private cache path is required.", nameof(privateCache));
            string normalized = Path.GetFullPath(privateCache).Replace('\\', '/');
            if (!normalized.StartsWith("/data/", StringComparison.Ordinal) || IsSharedStoragePath(normalized))
                throw new IOException("Sidecar destination is not private application storage: " + normalized);

            string directory = Path.Combine(privateCache, "AOCModernWarfare", "native");
            Directory.CreateDirectory(directory);
            string destination = Path.Combine(directory, RuntimeFileName);
            string temporary = destination + ".new";
            string sourceHash = ComputeSha256(source);
            if (File.Exists(destination) &&
                string.Equals(sourceHash, ComputeSha256(destination), StringComparison.OrdinalIgnoreCase))
                return destination;

            if (File.Exists(temporary)) File.Delete(temporary);
            File.Copy(source, temporary, true);
            if (File.Exists(destination)) File.Delete(destination);
            File.Move(temporary, destination);
            string finalHash = ComputeSha256(destination);
            if (!string.Equals(sourceHash, finalHash, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Private sidecar staging hash mismatch.");
            return destination;
        }

        // Stage 3: register the resolver. No native library is loaded by this method.
        public static void RegisterResolver(string pluginDirectory, string stagedRuntimePath)
        {
            if (string.IsNullOrWhiteSpace(pluginDirectory) || string.IsNullOrWhiteSpace(stagedRuntimePath))
                throw new ArgumentException("Plugin and staged sidecar paths are required.");
            string fullPlugin = Path.GetFullPath(pluginDirectory);
            string fullSidecar = Path.GetFullPath(stagedRuntimePath);
            if (!File.Exists(fullSidecar))
                throw new FileNotFoundException("Private sidecar copy is missing.", fullSidecar);

            lock (Gate)
            {
                if (_configured)
                {
                    if (!string.Equals(_pluginDirectory, fullPlugin, StringComparison.Ordinal) ||
                        !string.Equals(_stagedRuntimePath, fullSidecar, StringComparison.Ordinal))
                        throw new InvalidOperationException("Native resolver was already registered with different paths.");
                    return;
                }

                _pluginDirectory = fullPlugin;
                _stagedRuntimePath = fullSidecar;
                NativeLibrary.SetDllImportResolver(typeof(Il2CppReadOnlyRuntime).Assembly, Resolve);
                _configured = true;
            }
        }

        public static IntPtr AcquireIl2CppHandle()
        {
            lock (Gate)
            {
                EnsureConfigured();
                return LoadAndRetain(Il2CppLibraryName, Il2CppLibraryName);
            }
        }

        private static bool IsSharedStoragePath(string path)
        {
            string full = Path.GetFullPath(path).Replace('\\', '/');
            return full.StartsWith("/storage/", StringComparison.Ordinal) ||
                full.StartsWith("/sdcard/", StringComparison.Ordinal) ||
                full.StartsWith("/mnt/media_rw/", StringComparison.Ordinal);
        }

        private static string ComputeSha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty);
        }

        private static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
        {
            lock (Gate)
            {
                EnsureConfigured();
                if (string.Equals(libraryName, RuntimeLibraryName, StringComparison.Ordinal))
                    return LoadAndRetain(RuntimeLibraryName, _stagedRuntimePath);
                if (string.Equals(libraryName, Il2CppLibraryName, StringComparison.Ordinal))
                    return LoadAndRetain(Il2CppLibraryName, Il2CppLibraryName);
                return IntPtr.Zero;
            }
        }

        private static IntPtr LoadAndRetain(string key, string pathOrName)
        {
            if (Handles.TryGetValue(key, out IntPtr current) && current != IntPtr.Zero)
                return current;
            try
            {
                IntPtr loaded = NativeLibrary.Load(pathOrName);
                if (loaded == IntPtr.Zero)
                    throw new DllNotFoundException("NativeLibrary.Load returned a null handle for " + pathOrName);
                Handles[key] = loaded;
                return loaded;
            }
            catch (Exception ex)
            {
                throw new DllNotFoundException(
                    "Unable to load native library '" + pathOrName +
                    "'. Original error: " + ex.GetType().FullName + ": " + ex.Message, ex);
            }
        }

        private static void EnsureConfigured()
        {
            if (!_configured)
                throw new InvalidOperationException("Register the AOC native resolver before initializing the runtime.");
        }
    }
}
