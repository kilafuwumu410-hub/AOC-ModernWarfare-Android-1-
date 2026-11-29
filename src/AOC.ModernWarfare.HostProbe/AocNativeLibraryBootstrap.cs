using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using AOC.ModernWarfare;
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
            Type? javaClassType = FindUnityType("UnityEngine.AndroidJavaClass");
            Type? javaObjectType = FindUnityType("UnityEngine.AndroidJavaObject");
            if (javaClassType == null || javaObjectType == null)
                throw new PlatformNotSupportedException("Unity AndroidJava JNI bridge types are unavailable; refusing to dlopen a sidecar from shared storage.");
            object? unityPlayer = null, activity = null, codeCache = null;
            try
            {
                unityPlayer = Activator.CreateInstance(javaClassType, new object[] { "com.unity3d.player.UnityPlayer" });
                if (unityPlayer == null) throw new InvalidOperationException("Could not create UnityPlayer JNI bridge.");
                activity = InvokeGeneric(javaClassType, unityPlayer, "GetStatic", javaObjectType, "currentActivity");
                if (activity == null) throw new InvalidOperationException("UnityPlayer.currentActivity is null.");
                try { codeCache = InvokeGeneric(javaObjectType, activity, "Call", javaObjectType, "getCodeCacheDir"); }
                catch { codeCache = InvokeGeneric(javaObjectType, activity, "Call", javaObjectType, "getCacheDir"); }
                if (codeCache == null) throw new InvalidOperationException("Android Context returned no private cache directory.");
                string path = InvokeGeneric(javaObjectType, codeCache, "Call", typeof(string), "getAbsolutePath") as string ?? string.Empty;
                if (string.IsNullOrWhiteSpace(path) || IsSharedStoragePath(path))
                    throw new IOException("Android returned a non-private native-code staging path: " + path);
                Directory.CreateDirectory(path);
                return path;
            }
            finally { DisposeJavaObject(codeCache); DisposeJavaObject(activity); DisposeJavaObject(unityPlayer); }
        }

        private static Type? FindUnityType(string fullName)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type? type = assembly.GetType(fullName, false);
                if (type != null) return type;
            }
            return null;
        }

        private static object? InvokeGeneric(Type type, object target, string methodName, Type resultType, string argument)
        {
            var rejected = new List<string>();
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.FlattenHierarchy))
            {
                if (!string.Equals(method.Name, methodName, StringComparison.Ordinal)) continue;
                if (!method.IsGenericMethodDefinition) { rejected.Add(DescribeMethod(method) + " [not generic definition]"); continue; }
                ParameterInfo[] parameters = method.GetParameters();
                if (parameters.Length < 1 || parameters[0].ParameterType != typeof(string))
                {
                    rejected.Add(DescribeMethod(method) + " [first parameter is not string]");
                    continue;
                }

                Type[] genericArguments = method.GetGenericArguments();
                Type[] closedArguments;
                if (genericArguments.Length == 1)
                {
                    closedArguments = new[] { resultType };
                }
                else if (genericArguments.Length == 2 && parameters.Length == 2 && parameters[1].ParameterType.IsArray)
                {
                    // Unity 6 also exposes Call<ReturnType, T>(string, T[]).
                    closedArguments = new[] { resultType, typeof(object) };
                }
                else
                {
                    rejected.Add(DescribeMethod(method) + " [unsupported generic arity=" + genericArguments.Length + "]");
                    continue;
                }

                try
                {
                    MethodInfo closed = method.MakeGenericMethod(closedArguments);
                    ParameterInfo[] closedParameters = closed.GetParameters();
                    object?[] invokeArguments;
                    if (closedParameters.Length == 1)
                    {
                        invokeArguments = new object?[] { argument };
                    }
                    else if (closedParameters.Length == 2 && closedParameters[1].ParameterType.IsArray)
                    {
                        Type elementType = closedParameters[1].ParameterType.GetElementType() ?? typeof(object);
                        invokeArguments = new object?[] { argument, Array.CreateInstance(elementType, 0) };
                    }
                    else
                    {
                        rejected.Add(DescribeMethod(closed) + " [unsupported closed parameter list]");
                        continue;
                    }
                    return closed.Invoke(target, invokeArguments);
                }
                catch (ArgumentException ex)
                {
                    rejected.Add(DescribeMethod(method) + " [generic close/invoke arguments failed: " + ex.Message + "]");
                }
            }

            string detail = rejected.Count == 0 ? "No methods with this name were exposed by the runtime type." : string.Join(" | ", rejected.ToArray());
            throw new MissingMethodException(type.FullName, methodName + "<" + resultType.FullName + "> not found. Candidates: " + detail);
        }

        private static string DescribeMethod(MethodInfo method)
        {
            string generic = method.IsGenericMethod ? "<" + method.GetGenericArguments().Length + " generic args>" : string.Empty;
            string[] parameters = Array.ConvertAll(method.GetParameters(), p => p.ParameterType.FullName ?? p.ParameterType.Name);
            return method.Name + generic + "(" + string.Join(",", parameters) + ")";
        }
        private static void DisposeJavaObject(object? value) { if (value is IDisposable disposable) disposable.Dispose(); }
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