using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Security.Cryptography;
using AOC.ModernWarfare;
using UnityEngine;
namespace AOC.ModernWarfare.HostProbe
{
    internal static class AocNativeLibraryBootstrap
    {
        private const string RuntimeLibraryName = "aoc_readonly_runtime";
        private const string RuntimeFileName = "libaoc_readonly_runtime.so";
        private const string Il2CppLibraryName = "libil2cpp.so";
        private static readonly object Gate = new object();
        private static readonly Dictionary<string, IntPtr> Handles = new Dictionary<string, IntPtr>(StringComparer.Ordinal);
        private static string _pluginDirectory = string.Empty, _stagedRuntimePath = string.Empty;
        private static bool _configured;

        public static string StagedRuntimePath => _stagedRuntimePath;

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
                string source = Path.Combine(_pluginDirectory, RuntimeFileName);
                if (!File.Exists(source)) throw new DllNotFoundException("Missing Android sidecar library: " + source);
                string privateCache = ResolveAppPrivateCodeCacheDirectory();
                _stagedRuntimePath = StagePrivateCopy(source, privateCache);
                NativeLibrary.SetDllImportResolver(typeof(Il2CppReadOnlyRuntime).Assembly, Resolve);
                _configured = true;
            }
        }

        public static IntPtr AcquireIl2CppHandle()
        {
            lock (Gate) { EnsureConfigured(); return LoadAndRetain(Il2CppLibraryName, Il2CppLibraryName); }
        }

        private static string ResolveAppPrivateCodeCacheDirectory()
        {
            // Unity 6 exposes this directly from CoreModule. On Android it resolves to
            // the application's internal cache directory (Context.getCacheDir()).
            // This avoids the generic JNI reflection path that failed on-device.
            string cachePath = Application.temporaryCachePath;
            if (string.IsNullOrWhiteSpace(cachePath))
                throw new PlatformNotSupportedException("Unity Application.temporaryCachePath returned an empty path.");
            string fullPath = Path.GetFullPath(cachePath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string normalized = fullPath.Replace('\\', '/');
            if (!normalized.StartsWith("/data/", StringComparison.Ordinal))
                throw new IOException("Unity temporaryCachePath is not in Android internal app storage: " + normalized);
            string packageMarker = "/com.JoySparkGames.AgesofConflict/";
            if (normalized.IndexOf(packageMarker, StringComparison.Ordinal) < 0 &&
                !normalized.EndsWith("/com.JoySparkGames.AgesofConflict", StringComparison.Ordinal))
                throw new IOException("Unity temporaryCachePath does not match target game package: " + normalized);
            if (IsSharedStoragePath(normalized))
                throw new IOException("Refusing to stage native code in shared storage: " + normalized);

            Directory.CreateDirectory(fullPath);
            string probe = Path.Combine(fullPath, ".aocmw_cache_write_test");
            try
            {
                File.WriteAllText(probe, "AOCMW");
                File.Delete(probe);
            }
            catch (Exception ex)
            {
                throw new IOException("Unity internal cache directory is not writable: " + normalized, ex);
            }
            return fullPath;
        }

        private static bool IsSharedStoragePath(string path)
        {
            string full = Path.GetFullPath(path).Replace('\\', '/');
            return full.StartsWith("/storage/", StringComparison.Ordinal) ||
                full.StartsWith("/sdcard/", StringComparison.Ordinal) ||
                full.StartsWith("/mnt/media_rw/", StringComparison.Ordinal);
        }

        private static string StagePrivateCopy(string source, string privateCache)
        {
            string directory = Path.Combine(privateCache, "AOCModernWarfare", "native");
            Directory.CreateDirectory(directory);
            string destination = Path.Combine(directory, RuntimeFileName), temporary = destination + ".new";
            string sourceHash;
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(source))
                sourceHash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty);
            if (File.Exists(destination))
            {
                string currentHash;
                using (SHA256 sha = SHA256.Create())
                using (FileStream stream = File.OpenRead(destination))
                    currentHash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty);
                if (string.Equals(sourceHash, currentHash, StringComparison.OrdinalIgnoreCase)) return destination;
            }
            if (File.Exists(temporary)) File.Delete(temporary);
            File.Copy(source, temporary, true);
            File.Move(temporary, destination, true);
            string finalHash;
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(destination))
                finalHash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty);
            if (!string.Equals(sourceHash, finalHash, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Private sidecar staging hash mismatch; source=" + sourceHash + " staged=" + finalHash);
            return destination;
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
            if (Handles.TryGetValue(key, out IntPtr current) && current != IntPtr.Zero) return current;
            try
            {
                IntPtr loaded = NativeLibrary.Load(pathOrName);
                if (loaded == IntPtr.Zero) throw new DllNotFoundException("NativeLibrary.Load returned a null handle for " + pathOrName);
                Handles[key] = loaded;
                return loaded;
            }
            catch (Exception ex)
            {
                throw new DllNotFoundException("Unable to load native library '" + pathOrName + "'. The file may be missing, inaccessible, wrong-ABI, or have an unresolved DT_NEEDED dependency. Original error: " + ex.GetType().FullName + ": " + ex.Message, ex);
            }
        }

        private static void EnsureConfigured()
        {
            if (!_configured) throw new InvalidOperationException("Configure the AOC native library resolver before initializing the runtime.");
        }
    }
}