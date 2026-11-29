using System;
using System.Collections.Generic;
namespace AOC.ModernWarfare
{
    public enum RuntimeValueKind { Unsupported, Int32, Boolean, String, ObjectReference, CollectionReference }
    public sealed class RuntimeFieldValue
    {
        public string Name { get; set; } = string.Empty;
        public string RuntimeType { get; set; } = string.Empty;
        public RuntimeValueKind Kind { get; set; }
        public object? Value { get; set; }
    }
    public sealed class RuntimeObjectSnapshot
    {
        public string RuntimeClass { get; set; } = string.Empty;
        public List<RuntimeFieldValue> Fields { get; } = new List<RuntimeFieldValue>();
    }
    public sealed class Il2CppReadOnlyGameAdapter : IReadOnlyGameApiAdapter
    {
        private readonly Il2CppReadOnlyRuntime _runtime;
        public Il2CppReadOnlyGameAdapter(Il2CppReadOnlyRuntime runtime) { _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime)); }
        public RuntimeObjectSnapshot ReadSnapshot(Il2CppObjectHandle handle, params string[] fields)
        {
            if (handle == null) throw new ArgumentNullException(nameof(handle));
            if (fields == null) throw new ArgumentNullException(nameof(fields));
            var result = new RuntimeObjectSnapshot { RuntimeClass = _runtime.GetClassName(handle) };
            foreach (string fieldName in fields)
            {
                if (string.IsNullOrWhiteSpace(fieldName)) continue;
                string type = _runtime.GetFieldType(handle, fieldName);
                var value = new RuntimeFieldValue { Name = fieldName, RuntimeType = type };
                if (type == "System.Int32" || type == "int") { value.Kind = RuntimeValueKind.Int32; value.Value = _runtime.ReadInt32(handle, fieldName); }
                else if (type == "System.Boolean" || type == "bool") { value.Kind = RuntimeValueKind.Boolean; value.Value = _runtime.ReadBoolean(handle, fieldName); }
                else if (type == "System.String" || type == "string") { value.Kind = RuntimeValueKind.String; value.Value = _runtime.ReadString(handle, fieldName); }
                else if (type.StartsWith("System.Collections.Generic.List<", StringComparison.Ordinal)) value.Kind = RuntimeValueKind.CollectionReference;
                else if (!string.IsNullOrEmpty(type) && !IsValueTypeName(type)) value.Kind = RuntimeValueKind.ObjectReference;
                else value.Kind = RuntimeValueKind.Unsupported;
                result.Fields.Add(value);
            }
            return result;
        }
        public RuntimeObjectSnapshot ReadNation(Il2CppObjectHandle nation) { EnsureType(nation, "Nation"); return ReadSnapshot(nation, "id", "name", "destroyed", "wars", "tiles", "occupiedTiles", "cities", "neighbours"); }
        public RuntimeObjectSnapshot ReadWar(Il2CppObjectHandle war) { EnsureType(war, "War"); return ReadSnapshot(war, "attackers", "attackersLeft", "defenders", "defendersLeft"); }
        public RuntimeObjectSnapshot ReadMap(Il2CppObjectHandle map) { EnsureType(map, "Map"); return ReadSnapshot(map, "grid", "tilesToUpdate", "landArea", "totalLandValue"); }
        public Il2CppObjectHandle ReadReference(Il2CppObjectHandle owner, string field, string expectedType) => _runtime.ReadObject(owner, field, expectedType);
        public Il2CppObjectHandle[] ReadReferenceList(Il2CppObjectHandle owner, string field, string expectedType) => _runtime.ReadObjectList(owner, field, expectedType);
        private void EnsureType(Il2CppObjectHandle handle, string expected)
        {
            if (handle == null) throw new ArgumentNullException(nameof(handle));
            string actual = _runtime.GetClassName(handle);
            if (!string.Equals(actual, expected, StringComparison.Ordinal)) throw new InvalidOperationException("Expected " + expected + " but runtime object is " + actual + ".");
        }
        private static bool IsValueTypeName(string type)
        {
            return type == "System.Byte" || type == "System.SByte" || type == "System.Int16" || type == "System.UInt16" ||
                type == "System.Int32" || type == "System.UInt32" || type == "System.Int64" || type == "System.UInt64" ||
                type == "System.Single" || type == "System.Double" || type == "System.Boolean" || type == "System.Char" || type == "System.Decimal";
        }
    }
}