using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace AOC.ModernWarfare
{
    /// <summary>Runtime-only IL2CPP inventory probe. Metadata discovery only; no object mutation or gameplay invocation.</summary>
    public static class Il2CppRuntimeInspector
    {
        private const string Il2Cpp = "libil2cpp.so";
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_domain_get")] private static extern IntPtr DomainGet();
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_thread_attach")] private static extern IntPtr ThreadAttach(IntPtr domain);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_thread_current")] private static extern IntPtr ThreadCurrent();
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_thread_detach")] private static extern void ThreadDetach(IntPtr thread);
        [return: MarshalAs(UnmanagedType.I1)]
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_is_vm_thread")] private static extern bool IsVmThread();
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_class_get_parent")] private static extern IntPtr ClassGetParent(IntPtr klass);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_domain_get_assemblies")] private static extern IntPtr DomainGetAssemblies(IntPtr domain, out UIntPtr size);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_assembly_get_image")] private static extern IntPtr AssemblyGetImage(IntPtr assembly);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_image_get_name")] private static extern IntPtr ImageGetName(IntPtr image);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_image_get_class_count")] private static extern UIntPtr ImageGetClassCount(IntPtr image);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_image_get_class")] private static extern IntPtr ImageGetClass(IntPtr image, UIntPtr index);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_class_get_name")] private static extern IntPtr ClassGetName(IntPtr klass);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_class_get_namespace")] private static extern IntPtr ClassGetNamespace(IntPtr klass);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_class_get_fields")] private static extern IntPtr ClassGetFields(IntPtr klass, ref IntPtr iterator);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_class_get_methods")] private static extern IntPtr ClassGetMethods(IntPtr klass, ref IntPtr iterator);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_field_get_name")] private static extern IntPtr FieldGetName(IntPtr field);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_field_get_type")] private static extern IntPtr FieldGetType(IntPtr field);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_field_get_flags")] private static extern uint FieldGetFlags(IntPtr field);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_field_get_offset")] private static extern UIntPtr FieldGetOffset(IntPtr field);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_type_get_name")] private static extern IntPtr TypeGetName(IntPtr type);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_method_get_name")] private static extern IntPtr MethodGetName(IntPtr method);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_method_get_flags")] private static extern uint MethodGetFlags(IntPtr method, out uint implementationFlags);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_method_get_param_count")] private static extern uint MethodGetParamCount(IntPtr method);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_method_get_param")] private static extern IntPtr MethodGetParam(IntPtr method, uint index);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_method_get_param_name")] private static extern IntPtr MethodGetParamName(IntPtr method, uint index);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_method_get_return_type")] private static extern IntPtr MethodGetReturnType(IntPtr method);
        [DllImport(Il2Cpp, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2cpp_free")] private static extern void Il2CppFree(IntPtr memory);
        private static readonly HashSet<string> TargetTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "Nation", "NationBase", "War", "BattleLogic", "WarBorder", "NationLogic", "Map", "LandTile", "GameData",
            "Session", "State_ActiveGame", "BaseState", "BaseStateMachine", "TroopManager", "March",
            "ReinforcementUnit", "TroopSettingsUI", "PersistentDataManager", "DataCollection"
        };
        public static RuntimeInventory CaptureTargetInventory()
        {
            IntPtr domain = DomainGet();
            if (domain == IntPtr.Zero) throw new InvalidOperationException("IL2CPP domain is not initialized.");
            IntPtr thread = ThreadCurrent();
            bool attachedByProbe = false;
            if (thread == IntPtr.Zero) { thread = ThreadAttach(domain); attachedByProbe = thread != IntPtr.Zero; }
            if (thread == IntPtr.Zero) throw new InvalidOperationException("Could not attach current thread to IL2CPP.");
            try
            {
                if (!IsVmThread()) throw new InvalidOperationException("Current thread is not recognized as an IL2CPP VM thread.");
                UIntPtr assemblyCount;
                IntPtr assemblyArray = DomainGetAssemblies(domain, out assemblyCount);
                ulong count = assemblyCount.ToUInt64();
                if (assemblyArray == IntPtr.Zero || count == 0 || count > 4096) throw new InvalidOperationException("IL2CPP returned an invalid assembly list.");
                RuntimeInventory inventory = new RuntimeInventory { CurrentThreadIsVmThread = true };
                bool assemblyFound = false;
                for (ulong i = 0; i < count; i++)
                {
                    IntPtr assembly = Marshal.ReadIntPtr(assemblyArray, checked((int)(i * (ulong)IntPtr.Size)));
                    if (assembly == IntPtr.Zero) continue;
                    IntPtr image = AssemblyGetImage(assembly);
                    if (image == IntPtr.Zero) continue;
                    string imageName = PtrToString(ImageGetName(image));
                    if (!string.Equals(imageName, "Assembly-CSharp.dll", StringComparison.Ordinal)) continue;
                    assemblyFound = true; inventory.ImageName = imageName;
                    ulong classCount = ImageGetClassCount(image).ToUInt64();
                    if (classCount > 100000) throw new InvalidOperationException("Unexpectedly large Assembly-CSharp class count.");
                    for (ulong c = 0; c < classCount; c++)
                    {
                        IntPtr klass = ImageGetClass(image, new UIntPtr(c));
                        if (klass == IntPtr.Zero) continue;
                        string name = PtrToString(ClassGetName(klass)), ns = PtrToString(ClassGetNamespace(klass));
                        string fullName = string.IsNullOrEmpty(ns) ? name : ns + "." + name;
                        if (!TargetTypes.Contains(fullName)) { CaptureRootCandidates(klass, fullName, inventory); continue; }
                        if (!inventory.FoundTargetTypes.Add(fullName)) inventory.DuplicateTargetTypes.Add(fullName);
                        IntPtr parent = ClassGetParent(klass);
                        RuntimeClassInfo info = new RuntimeClassInfo { Name = name, Namespace = ns, ParentName = parent == IntPtr.Zero ? string.Empty : PtrToString(ClassGetName(parent)) };
                        IntPtr fieldIterator = IntPtr.Zero, field;
                        while ((field = ClassGetFields(klass, ref fieldIterator)) != IntPtr.Zero)
                            info.Fields.Add(new RuntimeFieldInfo { Name = PtrToString(FieldGetName(field)), TypeName = TypeName(FieldGetType(field)), Flags = FieldGetFlags(field), Offset = FieldGetOffset(field).ToUInt64() });
                        IntPtr methodIterator = IntPtr.Zero, method;
                        while ((method = ClassGetMethods(klass, ref methodIterator)) != IntPtr.Zero)
                        {
                            uint implementationFlags, flags = MethodGetFlags(method, out implementationFlags);
                            RuntimeMethodInfo methodInfo = new RuntimeMethodInfo { Name = PtrToString(MethodGetName(method)), ReturnType = TypeName(MethodGetReturnType(method)), Flags = flags, ImplementationFlags = implementationFlags };
                            uint parameters = MethodGetParamCount(method);
                            if (parameters > 64) throw new InvalidOperationException("Unexpected method parameter count.");
                            for (uint p = 0; p < parameters; p++)
                                methodInfo.Parameters.Add(new RuntimeParameterInfo { Name = PtrToString(MethodGetParamName(method, p)), TypeName = TypeName(MethodGetParam(method, p)) });
                            info.Methods.Add(methodInfo);
                        }
                        inventory.Classes.Add(info);
                    }
                }
                if (!assemblyFound) throw new InvalidOperationException("Assembly-CSharp.dll was not found in the initialized IL2CPP domain.");
                foreach (string target in TargetTypes) if (!inventory.FoundTargetTypes.Contains(target)) inventory.MissingTargetTypes.Add(target);
                return inventory;
            }
            finally { if (attachedByProbe) ThreadDetach(thread); }
        }
        private static void CaptureRootCandidates(IntPtr klass, string owner, RuntimeInventory inventory)
        {
            IntPtr iterator = IntPtr.Zero, field;
            while ((field = ClassGetFields(klass, ref iterator)) != IntPtr.Zero)
            {
                uint flags = FieldGetFlags(field);
                if ((flags & 0x0010u) == 0) continue;
                string typeName = TypeName(FieldGetType(field));
                if (!LooksLikeGameRootType(typeName)) continue;
                inventory.RootCandidates.Add(new RuntimeEntryPointCandidate { Owner = owner, Member = PtrToString(FieldGetName(field)), Kind = "static-field", Signature = typeName, Evidence = "static field metadata points to a game root type; value not read", Confidence = "metadata-lead" });
            }
            iterator = IntPtr.Zero; IntPtr method;
            while ((method = ClassGetMethods(klass, ref iterator)) != IntPtr.Zero)
            {
                uint implementationFlags, flags = MethodGetFlags(method, out implementationFlags);
                if ((flags & 0x0010u) == 0 || MethodGetParamCount(method) != 0) continue;
                string returnType = TypeName(MethodGetReturnType(method));
                if (!LooksLikeGameRootType(returnType)) continue;
                string methodName = PtrToString(MethodGetName(method));
                inventory.RootCandidates.Add(new RuntimeEntryPointCandidate { Owner = owner, Member = methodName, Kind = "static-zero-arg-method", Signature = returnType + " " + methodName + "()", Evidence = "static parameterless method metadata returns a game root type; method not invoked", Confidence = "metadata-lead" });
            }
        }
        private static bool LooksLikeGameRootType(string typeName)
        {
            if (string.IsNullOrEmpty(typeName)) return false;
            string[] tokens = { "GameData", "TroopManager", "Session", "WarBorder", "Nation", "War" };
            foreach (string token in tokens) if (typeName.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }
        private static string TypeName(IntPtr type)
        {
            if (type == IntPtr.Zero) return string.Empty;
            IntPtr name = TypeGetName(type);
            if (name == IntPtr.Zero) return string.Empty;
            try { return PtrToString(name); } finally { Il2CppFree(name); }
        }
        private static string PtrToString(IntPtr value) => value == IntPtr.Zero ? string.Empty : (Marshal.PtrToStringAnsi(value) ?? string.Empty);
    }
    public sealed class RuntimeInventory
    {
        public string ImageName { get; set; } = string.Empty;
        public bool CurrentThreadIsVmThread { get; set; }
        public HashSet<string> FoundTargetTypes { get; } = new HashSet<string>(StringComparer.Ordinal);
        public List<string> MissingTargetTypes { get; } = new List<string>();
        public List<string> DuplicateTargetTypes { get; } = new List<string>();
        public List<RuntimeClassInfo> Classes { get; } = new List<RuntimeClassInfo>();
        public List<RuntimeEntryPointCandidate> RootCandidates { get; } = new List<RuntimeEntryPointCandidate>();
    }
    public sealed class RuntimeClassInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Namespace { get; set; } = string.Empty;
        public string ParentName { get; set; } = string.Empty;
        public string FullName => string.IsNullOrEmpty(Namespace) ? Name : Namespace + "." + Name;
        public List<RuntimeFieldInfo> Fields { get; } = new List<RuntimeFieldInfo>();
        public List<RuntimeMethodInfo> Methods { get; } = new List<RuntimeMethodInfo>();
    }
    public sealed class RuntimeFieldInfo
    {
        public string Name { get; set; } = string.Empty;
        public string TypeName { get; set; } = string.Empty;
        public uint Flags { get; set; }
        public ulong Offset { get; set; }
        public bool IsStatic => (Flags & 0x0010u) != 0;
    }
    public sealed class RuntimeMethodInfo
    {
        public string Name { get; set; } = string.Empty;
        public string ReturnType { get; set; } = string.Empty;
        public uint Flags { get; set; }
        public uint ImplementationFlags { get; set; }
        public bool IsStatic => (Flags & 0x0010u) != 0;
        public List<RuntimeParameterInfo> Parameters { get; } = new List<RuntimeParameterInfo>();
    }
    public sealed class RuntimeParameterInfo
    {
        public string Name { get; set; } = string.Empty;
        public string TypeName { get; set; } = string.Empty;
    }
}