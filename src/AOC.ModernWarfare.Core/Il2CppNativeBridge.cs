using System;
using System.Runtime.InteropServices;
namespace AOC.ModernWarfare
{
    internal static class Il2CppNativeBridge
    {
        private const string Library = "aoc_readonly_runtime";
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_abi_version_v1")] internal static extern int GetAbiVersion();
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_build_id_v1")] private static extern IntPtr GetBuildIdNative();
        internal static string GetBuildId() { IntPtr value = GetBuildIdNative(); return value == IntPtr.Zero ? "unknown" : (Marshal.PtrToStringAnsi(value) ?? "unknown"); }
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_initialize_v1")] internal static extern int Initialize(IntPtr existingIl2CppHandle);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_mark_unity_main_thread_v1")] internal static extern int MarkUnityMainThread();
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_shutdown_v1")] internal static extern int Shutdown();
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_capture_object_v1")] internal static extern int CaptureObject(IntPtr borrowedObject, [MarshalAs(UnmanagedType.LPUTF8Str)] string expectedType, out ulong token);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_find_unique_scene_object_v1")] internal static extern int FindUniqueSceneObject([MarshalAs(UnmanagedType.LPUTF8Str)] string expectedType, out ulong token);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_release_handle_v1")] internal static extern int ReleaseHandle(ulong token);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_get_class_name_v1")] internal static extern int GetClassName(ulong token, [Out] byte[] buffer, UIntPtr capacity, out UIntPtr needed);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_get_field_type_v1")] internal static extern int GetFieldType(ulong token, [MarshalAs(UnmanagedType.LPUTF8Str)] string fieldName, [Out] byte[] buffer, UIntPtr capacity, out UIntPtr needed);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_read_int32_field_v1")] internal static extern int ReadInt32Field(ulong token, [MarshalAs(UnmanagedType.LPUTF8Str)] string fieldName, out int value);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_read_bool_field_v1")] internal static extern int ReadBoolField(ulong token, [MarshalAs(UnmanagedType.LPUTF8Str)] string fieldName, out byte value);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_read_string_field_v1")] internal static extern int ReadStringField(ulong token, [MarshalAs(UnmanagedType.LPUTF8Str)] string fieldName, [Out] byte[] buffer, UIntPtr capacity, out UIntPtr needed);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_read_static_object_field_v1")] internal static extern int ReadStaticObjectField([MarshalAs(UnmanagedType.LPUTF8Str)] string ownerType, [MarshalAs(UnmanagedType.LPUTF8Str)] string fieldName, [MarshalAs(UnmanagedType.LPUTF8Str)] string expectedType, out ulong newToken);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_read_object_field_v1")] internal static extern int ReadObjectField(ulong token, [MarshalAs(UnmanagedType.LPUTF8Str)] string fieldName, [MarshalAs(UnmanagedType.LPUTF8Str)] string expectedType, out ulong newToken);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_read_object_list_field_v1")] internal static extern int ReadObjectListField(ulong token, [MarshalAs(UnmanagedType.LPUTF8Str)] string fieldName, [MarshalAs(UnmanagedType.LPUTF8Str)] string expectedElementType, [Out] ulong[]? outputTokens, UIntPtr capacity, out UIntPtr count);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_read_int32_list_field_v1")] internal static extern int ReadInt32ListField(ulong token, [MarshalAs(UnmanagedType.LPUTF8Str)] string fieldName, [Out] int[]? outputValues, UIntPtr capacity, out UIntPtr count);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "aoc_rt_status_name_v1")] private static extern IntPtr StatusNameNative(int status);
        internal static string StatusName(int status) { IntPtr ptr = StatusNameNative(status); return ptr == IntPtr.Zero ? "UNKNOWN_STATUS" : (Marshal.PtrToStringAnsi(ptr) ?? "UNKNOWN_STATUS"); }
    }
    public sealed class Il2CppRuntimeException : Exception
    {
        public int NativeStatus { get; }
        public Il2CppRuntimeException(string operation, int status) : base(operation + " failed: " + Il2CppNativeBridge.StatusName(status) + " (" + status + ")") { NativeStatus = status; }
    }
    public sealed class Il2CppObjectHandle : IDisposable
    {
        private ulong _token;
        private bool _disposed;
        internal Il2CppObjectHandle(ulong token) { if (token == 0) throw new ArgumentOutOfRangeException(nameof(token)); _token = token; }
        public bool IsDisposed => _disposed;
        internal ulong Token
        {
            get { if (_disposed || _token == 0) throw new ObjectDisposedException(nameof(Il2CppObjectHandle)); return _token; }
        }
        public void Dispose()
        {
            if (_disposed) return;
            ulong token = _token; _token = 0; _disposed = true;
            int status = Il2CppNativeBridge.ReleaseHandle(token);
            if (status != 0 && status != 23) throw new Il2CppRuntimeException("ReleaseHandle", status);
        }
    }
    public sealed class Il2CppReadOnlyRuntime : IDisposable
    {
        private bool _initialized, _disposed;
        private string _nativeBuildId = string.Empty;
        public void Initialize(IntPtr existingIl2CppLibraryHandle)
        {
            ThrowIfDisposed(); if (_initialized) return;
            int abi = Il2CppNativeBridge.GetAbiVersion();
            if (abi != 1) throw new NotSupportedException("Unsupported AOC native bridge ABI: " + abi + " (expected 1).");
            string buildId = Il2CppNativeBridge.GetBuildId();
            const string prefix = "AOCMW-0.3.17;abi=1;package=com.JoySparkGames.AgesofConflict;game=4.5.2;unity=6000.3.8f1;metadata=39;target=";
            if (!buildId.StartsWith(prefix, StringComparison.Ordinal) || !buildId.EndsWith("arm64-v8a", StringComparison.Ordinal))
                throw new NotSupportedException("Native sidecar identity does not match this AOC 4.5.2 ARM64 build: " + buildId);
            Ensure(Il2CppNativeBridge.Initialize(existingIl2CppLibraryHandle), "Initialize");
            _nativeBuildId = buildId; _initialized = true;
        }
        public string NativeBuildId { get { EnsureInitialized(); return _nativeBuildId; } }
        public void MarkCurrentThreadAsUnityMainThread() { EnsureInitialized(); Ensure(Il2CppNativeBridge.MarkUnityMainThread(), "MarkUnityMainThread"); }
        public Il2CppObjectHandle CaptureFromHostRoot(IIl2CppObjectRootProvider roots, string rootKey, string expectedFullTypeName)
        {
            EnsureInitialized(); if (roots == null) throw new ArgumentNullException(nameof(roots));
            if (!roots.TryGetBorrowedObject(rootKey, out IntPtr pointer) || pointer == IntPtr.Zero)
                throw new InvalidOperationException("Host root provider did not return a live object for key: " + rootKey);
            return CaptureBorrowedObject(pointer, expectedFullTypeName);
        }
        public Il2CppObjectHandle FindUniqueSceneObject(string expectedFullTypeName)
        {
            EnsureInitialized(); if (string.IsNullOrWhiteSpace(expectedFullTypeName)) throw new ArgumentException("Expected type is required.", nameof(expectedFullTypeName));
            int status = Il2CppNativeBridge.FindUniqueSceneObject(expectedFullTypeName, out ulong token);
            Ensure(status, "FindUniqueSceneObject(" + expectedFullTypeName + ")");
            return new Il2CppObjectHandle(token);
        }
        public Il2CppObjectHandle CaptureBorrowedObject(IntPtr borrowedObject, string expectedFullTypeName)
        {
            EnsureInitialized(); if (borrowedObject == IntPtr.Zero) throw new ArgumentException("Object pointer is null.", nameof(borrowedObject));
            if (string.IsNullOrWhiteSpace(expectedFullTypeName)) throw new ArgumentException("Expected type is required.", nameof(expectedFullTypeName));
            Ensure(Il2CppNativeBridge.CaptureObject(borrowedObject, expectedFullTypeName, out ulong token), "CaptureObject");
            return new Il2CppObjectHandle(token);
        }
        public string GetClassName(Il2CppObjectHandle handle)
        {
            EnsureInitialized(); if (handle == null) throw new ArgumentNullException(nameof(handle));
            return ReadText((byte[] b, UIntPtr c, out UIntPtr n) => Il2CppNativeBridge.GetClassName(handle.Token, b, c, out n), "GetClassName");
        }
        public string GetFieldType(Il2CppObjectHandle handle, string fieldName)
        {
            EnsureInitialized(); if (handle == null) throw new ArgumentNullException(nameof(handle));
            return ReadText((byte[] b, UIntPtr c, out UIntPtr n) => Il2CppNativeBridge.GetFieldType(handle.Token, fieldName, b, c, out n), "GetFieldType");
        }
        public int ReadInt32(Il2CppObjectHandle handle, string fieldName)
        {
            EnsureInitialized(); if (handle == null) throw new ArgumentNullException(nameof(handle));
            Ensure(Il2CppNativeBridge.ReadInt32Field(handle.Token, fieldName, out int value), "ReadInt32(" + fieldName + ")"); return value;
        }
        public bool ReadBoolean(Il2CppObjectHandle handle, string fieldName)
        {
            EnsureInitialized(); if (handle == null) throw new ArgumentNullException(nameof(handle));
            Ensure(Il2CppNativeBridge.ReadBoolField(handle.Token, fieldName, out byte value), "ReadBoolean(" + fieldName + ")"); return value != 0;
        }
        public string ReadString(Il2CppObjectHandle handle, string fieldName)
        {
            EnsureInitialized(); if (handle == null) throw new ArgumentNullException(nameof(handle));
            return ReadText((byte[] b, UIntPtr c, out UIntPtr n) => Il2CppNativeBridge.ReadStringField(handle.Token, fieldName, b, c, out n), "ReadString(" + fieldName + ")");
        }
        public Il2CppObjectHandle ReadStaticObject(string ownerFullTypeName, string fieldName, string expectedFullTypeName)
        {
            EnsureInitialized();
            if (string.IsNullOrWhiteSpace(ownerFullTypeName)) throw new ArgumentException("Owner type is required.", nameof(ownerFullTypeName));
            if (string.IsNullOrWhiteSpace(fieldName)) throw new ArgumentException("Field name is required.", nameof(fieldName));
            if (string.IsNullOrWhiteSpace(expectedFullTypeName)) throw new ArgumentException("Expected type is required.", nameof(expectedFullTypeName));
            Ensure(Il2CppNativeBridge.ReadStaticObjectField(ownerFullTypeName, fieldName, expectedFullTypeName, out ulong token), "ReadStaticObject(" + ownerFullTypeName + "." + fieldName + ")");
            return new Il2CppObjectHandle(token);
        }
        public Il2CppObjectHandle ReadObject(Il2CppObjectHandle owner, string fieldName, string expectedFullTypeName)
        {
            EnsureInitialized(); if (owner == null) throw new ArgumentNullException(nameof(owner));
            Ensure(Il2CppNativeBridge.ReadObjectField(owner.Token, fieldName, expectedFullTypeName, out ulong token), "ReadObject(" + fieldName + ")");
            return new Il2CppObjectHandle(token);
        }
        public Il2CppObjectHandle[] ReadObjectList(Il2CppObjectHandle owner, string fieldName, string expectedElementType)
        {
            EnsureInitialized(); if (owner == null) throw new ArgumentNullException(nameof(owner));
            int status = Il2CppNativeBridge.ReadObjectListField(owner.Token, fieldName, expectedElementType, null, UIntPtr.Zero, out UIntPtr count);
            if (status == 0 && count == UIntPtr.Zero) return Array.Empty<Il2CppObjectHandle>();
            if (status != 29) Ensure(status, "ReadObjectList(count:" + fieldName + ")");
            ulong size = count.ToUInt64(); if (size > 1_000_000) throw new InvalidOperationException("Runtime collection exceeds safe adapter limit.");
            ulong[] tokens = new ulong[(int)size];
            Ensure(Il2CppNativeBridge.ReadObjectListField(owner.Token, fieldName, expectedElementType, tokens, new UIntPtr(size), out count), "ReadObjectList(" + fieldName + ")");
            var result = new Il2CppObjectHandle[checked((int)count.ToUInt64())];
            for (int i = 0; i < result.Length; i++) result[i] = new Il2CppObjectHandle(tokens[i]);
            return result;
        }
        public int[] ReadInt32List(Il2CppObjectHandle owner, string fieldName)
        {
            EnsureInitialized(); if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (string.IsNullOrWhiteSpace(fieldName)) throw new ArgumentException("Field name is required.", nameof(fieldName));
            int status = Il2CppNativeBridge.ReadInt32ListField(owner.Token, fieldName, null, UIntPtr.Zero, out UIntPtr count);
            if (status == 0 && count == UIntPtr.Zero) return Array.Empty<int>();
            if (status != 29) Ensure(status, "ReadInt32List(count:" + fieldName + ")");
            ulong size = count.ToUInt64(); if (size > 1_000_000) throw new InvalidOperationException("Runtime integer collection exceeds safe adapter limit.");
            int[] values = new int[checked((int)size)];
            Ensure(Il2CppNativeBridge.ReadInt32ListField(owner.Token, fieldName, values, new UIntPtr(size), out count), "ReadInt32List(" + fieldName + ")");
            if (count.ToUInt64() != size) throw new InvalidOperationException("Runtime collection changed during the two-pass read.");
            return values;
        }
        public void Dispose()
        {
            if (_disposed) return;
            if (_initialized) { Ensure(Il2CppNativeBridge.Shutdown(), "Shutdown"); _initialized = false; }
            _disposed = true;
        }
        private delegate int TextRead(byte[] buffer, UIntPtr capacity, out UIntPtr needed);
        private static string ReadText(TextRead read, string operation)
        {
            byte[] buffer = new byte[256];
            int status = read(buffer, new UIntPtr((uint)buffer.Length), out UIntPtr needed);
            if (status == 27)
            {
                ulong length = needed.ToUInt64();
                if (length == 0 || length > 4_194_304) throw new InvalidOperationException("Invalid native text length.");
                buffer = new byte[(int)length]; status = read(buffer, new UIntPtr((uint)buffer.Length), out needed);
            }
            Ensure(status, operation);
            int terminator = Array.IndexOf(buffer, (byte)0);
            return System.Text.Encoding.UTF8.GetString(buffer, 0, terminator >= 0 ? terminator : buffer.Length);
        }
        private void EnsureInitialized() { ThrowIfDisposed(); if (!_initialized) throw new InvalidOperationException("IL2CPP read-only runtime is not initialized."); }
        private void ThrowIfDisposed() { if (_disposed) throw new ObjectDisposedException(nameof(Il2CppReadOnlyRuntime)); }
        private static void Ensure(int status, string operation) { if (status != 0) throw new Il2CppRuntimeException(operation, status); }
    }
}