using System;
using System.Collections.Generic;
namespace AOC.ModernWarfare
{
    public static class AocTroopManagerRootKeys { public const string TroopManager = "AOC.TroopManager"; }

    public sealed class AocWarBorderSnapshot
    {
        public string NationId { get; set; } = string.Empty;
        public string EnemyNationId { get; set; } = string.Empty;
        public string UnitsByTileRuntimeType { get; set; } = string.Empty;
        public string Error { get; set; } = string.Empty;
    }

    public sealed class AocTroopManagerSnapshot
    {
        public bool? TroopsEnabled { get; set; }
        public int? SectionsCount { get; set; }
        public int? UnitsCount { get; set; }
        public int? SpawnQueueCount { get; set; }
        public int? MarchersCount { get; set; }
        public int? PoolCount { get; set; }
        public string WarBordersRuntimeType { get; set; } = string.Empty;
        public string MovingUnitsRuntimeType { get; set; } = string.Empty;
        public string MarchesRuntimeType { get; set; } = string.Empty;
        public int? WarBorderCollectionCount { get; set; }
        public int? MarchCollectionCount { get; set; }
        public int? MovingUnitCollectionCount { get; set; }
        public List<AocWarBorderSnapshot> WarBorders { get; } = new List<AocWarBorderSnapshot>();
        public List<string> UnsupportedOrUnverifiedFields { get; } = new List<string>();
        public bool HasNativeTroopCounters => UnitsCount.HasValue && MarchersCount.HasValue;
    }

    public sealed class AocTroopManagerSnapshotReader
    {
        private readonly Il2CppReadOnlyRuntime _runtime;
        public AocTroopManagerSnapshotReader(Il2CppReadOnlyRuntime runtime) { _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime)); }
        public AocTroopManagerSnapshot CaptureFromScene()
        {
            using (Il2CppObjectHandle manager = _runtime.FindUniqueSceneObject("TroopManager")) return Capture(manager);
        }
        public AocTroopManagerSnapshot CaptureFromUniqueStaticRoot(RuntimeInventory inventory)
        {
            using (Il2CppObjectHandle manager = AocStaticRootResolver.CaptureUniqueStaticRoot(_runtime, inventory, "TroopManager")) return Capture(manager);
        }
        public AocTroopManagerSnapshot CaptureFromHostRoot(IIl2CppObjectRootProvider roots)
        {
            if (roots == null) throw new ArgumentNullException(nameof(roots));
            using (Il2CppObjectHandle manager = _runtime.CaptureFromHostRoot(roots, AocTroopManagerRootKeys.TroopManager, "TroopManager")) return Capture(manager);
        }
        public AocTroopManagerSnapshot Capture(Il2CppObjectHandle manager)
        {
            if (manager == null) throw new ArgumentNullException(nameof(manager));
            string actual = _runtime.GetClassName(manager);
            if (!string.Equals(actual, "TroopManager", StringComparison.Ordinal)) throw new InvalidOperationException("Expected TroopManager, received " + actual + ".");
            var s = new AocTroopManagerSnapshot();
            ReadBoolIfType(manager, "<TroopsEnabled>k__BackingField", s, v => s.TroopsEnabled = v);
            ReadCounter(manager, "sectionsCount", s, v => s.SectionsCount = v);
            ReadCounter(manager, "unitsCount", s, v => s.UnitsCount = v);
            ReadCounter(manager, "spawnQueueCount", s, v => s.SpawnQueueCount = v);
            ReadCounter(manager, "marchersCount", s, v => s.MarchersCount = v);
            ReadCounter(manager, "poolCount", s, v => s.PoolCount = v);
            s.WarBordersRuntimeType = ReadCollectionDescriptor(manager, "warBorders", s);
            s.MovingUnitsRuntimeType = ReadCollectionDescriptor(manager, "movingUnits", s);
            s.MarchesRuntimeType = ReadCollectionDescriptor(manager, "marches", s);
            TryReadWarBorders(manager, s);
            TryReadKnownObjectList(manager, "marches", "March", s, v => s.MarchCollectionCount = v);
            TryReadKnownObjectList(manager, "movingUnits", "ReinforcementUnit", s, v => s.MovingUnitCollectionCount = v);
            return s;
        }

        private void TryReadWarBorders(Il2CppObjectHandle manager, AocTroopManagerSnapshot snapshot)
        {
            string actual = snapshot.WarBordersRuntimeType;
            string element = GetListElementType(actual);
            if (!string.Equals(element, "WarBorder", StringComparison.Ordinal))
            {
                snapshot.UnsupportedOrUnverifiedFields.Add("warBorders not verified as List<WarBorder> (actual: " + actual + ")");
                return;
            }

            Il2CppObjectHandle[] borders;
            try { borders = _runtime.ReadObjectList(manager, "warBorders", "WarBorder"); }
            catch (Exception ex)
            {
                snapshot.UnsupportedOrUnverifiedFields.Add("warBorders collection read failed: " + Describe(ex));
                return;
            }

            try
            {
                snapshot.WarBorderCollectionCount = borders.Length;
                for (int i = 0; i < borders.Length; i++)
                {
                    var record = new AocWarBorderSnapshot();
                    snapshot.WarBorders.Add(record);
                    try
                    {
                        using (Il2CppObjectHandle nation = _runtime.ReadObject(borders[i], "nation", "NationBase"))
                            record.NationId = _runtime.ReadInt32(nation, "id").ToString(System.Globalization.CultureInfo.InvariantCulture);
                        using (Il2CppObjectHandle enemy = _runtime.ReadObject(borders[i], "enemy", "NationBase"))
                            record.EnemyNationId = _runtime.ReadInt32(enemy, "id").ToString(System.Globalization.CultureInfo.InvariantCulture);
                        record.UnitsByTileRuntimeType = _runtime.GetFieldType(borders[i], "unitsByTile");
                    }
                    catch (Il2CppRuntimeException ex) when (ex.NativeStatus == 21)
                    {
                        record.Error = "war border participant reference is null";
                    }
                    catch (Exception ex)
                    {
                        record.Error = Describe(ex);
                    }
                }
            }
            finally
            {
                for (int i = 0; i < borders.Length; i++)
                    if (borders[i] != null) borders[i].Dispose();
            }
        }

        private void ReadCounter(Il2CppObjectHandle owner, string name, AocTroopManagerSnapshot s, Action<int> assign)
        {
            string type = _runtime.GetFieldType(owner, name);
            if (type != "System.Int32" && type != "int") { s.UnsupportedOrUnverifiedFields.Add(name + "=" + type); return; }
            int value = _runtime.ReadInt32(owner, name);
            if (value < 0 || value > 10000000) { s.UnsupportedOrUnverifiedFields.Add(name + " has implausible value " + value); return; }
            assign(value);
        }
        private void ReadBoolIfType(Il2CppObjectHandle owner, string name, AocTroopManagerSnapshot s, Action<bool> assign)
        {
            string type = _runtime.GetFieldType(owner, name);
            if (type != "System.Boolean" && type != "bool") { s.UnsupportedOrUnverifiedFields.Add(name + "=" + type); return; }
            assign(_runtime.ReadBoolean(owner, name));
        }
        private string ReadCollectionDescriptor(Il2CppObjectHandle owner, string name, AocTroopManagerSnapshot s)
        {
            string type = _runtime.GetFieldType(owner, name);
            if (string.IsNullOrWhiteSpace(type)) s.UnsupportedOrUnverifiedFields.Add(name + " runtime type unavailable");
            return type;
        }
        private void TryReadKnownObjectList(Il2CppObjectHandle owner, string name, string expected, AocTroopManagerSnapshot s, Action<int> assign)
        {
            string actual = _runtime.GetFieldType(owner, name), element = GetListElementType(actual);
            if (!string.Equals(element, expected, StringComparison.Ordinal)) { s.UnsupportedOrUnverifiedFields.Add(name + " not verified as List<" + expected + "> (actual: " + actual + ")"); return; }
            Il2CppObjectHandle[] items = _runtime.ReadObjectList(owner, name, expected);
            try { assign(items.Length); }
            finally { for (int i = 0; i < items.Length; i++) if (items[i] != null) items[i].Dispose(); }
        }
        private static string GetListElementType(string type)
        {
            if (string.IsNullOrWhiteSpace(type)) return string.Empty;
            int open = type.IndexOf('<'), close = type.LastIndexOf('>');
            if (open < 0 || close <= open || type.IndexOf("List", StringComparison.Ordinal) < 0) return string.Empty;
            string value = type.Substring(open + 1, close - open - 1).Trim();
            if (value.StartsWith("class ", StringComparison.Ordinal)) value = value.Substring(6).Trim();
            int dot = value.LastIndexOf('.');
            return dot >= 0 ? value.Substring(dot + 1) : value;
        }
        private static string Describe(Exception ex) => ex.GetType().FullName + ": " + ex.Message;
    }
}
