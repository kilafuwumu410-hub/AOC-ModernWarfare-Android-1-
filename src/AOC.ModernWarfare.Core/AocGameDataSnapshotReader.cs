using System;
using System.Collections.Generic;
using System.Globalization;
namespace AOC.ModernWarfare
{
    public static class AocGameDataRootKeys { public const string GameData = "AOC.GameData"; }
    public sealed class AocRuntimeNation
    {
        public int NumericId { get; set; }
        public string Id => NumericId.ToString(CultureInfo.InvariantCulture);
        public string Name { get; set; } = string.Empty;
        public bool Destroyed { get; set; }
        public int CombatEfficiency { get; set; }
    }
    public sealed class AocRuntimeWar
    {
        public int SnapshotIndex { get; set; }
        public List<int> Attackers { get; } = new List<int>();
        public List<int> AttackersLeft { get; } = new List<int>();
        public List<int> Defenders { get; } = new List<int>();
        public List<int> DefendersLeft { get; } = new List<int>();
        public List<string> UnsupportedParticipantFields { get; } = new List<string>();
        public bool HasAttackersLeftField { get; set; }
        public bool HasDefendersLeftField { get; set; }
        public IList<int> CurrentAttackers => HasAttackersLeftField ? AttackersLeft : Attackers;
        public IList<int> CurrentDefenders => HasDefendersLeftField ? DefendersLeft : Defenders;
    }
    public sealed class AocGameRuntimeSnapshot
    {
        public List<AocRuntimeNation> Nations { get; } = new List<AocRuntimeNation>();
        public List<AocRuntimeWar> Wars { get; } = new List<AocRuntimeWar>();
        public int DestroyedNationCount { get; set; }
        public int UnsupportedWarParticipantFieldCount { get; set; }
        public List<FrontlineSector> CreateWarParticipantSectors()
        {
            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (AocRuntimeNation nation in Nations) if (!nation.Destroyed) known.Add(nation.NumericId.ToString(CultureInfo.InvariantCulture));
            var sectors = new List<FrontlineSector>();
            foreach (AocRuntimeWar war in Wars)
            {
                var sector = new FrontlineSector { Id = "war-" + war.SnapshotIndex.ToString(CultureInfo.InvariantCulture) };
                AddKnownIds(sector.FriendlyNationIds, war.CurrentAttackers, known);
                AddKnownIds(sector.EnemyNationIds, war.CurrentDefenders, known);
                if (sector.FriendlyNationIds.Count > 0 && sector.EnemyNationIds.Count > 0) sectors.Add(sector);
            }
            return sectors;
        }
        private static void AddKnownIds(IList<string> dst, IList<int> src, HashSet<string> known)
        {
            var added = new HashSet<string>(StringComparer.Ordinal);
            foreach (int numericId in src) { string id = numericId.ToString(CultureInfo.InvariantCulture); if (known.Contains(id) && added.Add(id)) dst.Add(id); }
        }
    }
    public sealed class AocGameDataSnapshotReader
    {
        private readonly Il2CppReadOnlyRuntime _runtime;
        public AocGameDataSnapshotReader(Il2CppReadOnlyRuntime runtime) { _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime)); }
        public AocGameRuntimeSnapshot CaptureFromScenePersistentDataManager()
        {
            using (Il2CppObjectHandle manager = _runtime.FindUniqueSceneObject("PersistentDataManager"))
            using (Il2CppObjectHandle data = _runtime.ReadObject(manager, "dataCollection", "DataCollection"))
            using (Il2CppObjectHandle gameData = _runtime.ReadObject(data, "gameData", "GameData")) return Capture(gameData);
        }
        public AocGameRuntimeSnapshot CaptureFromUniqueStaticRoot(RuntimeInventory inventory)
        {
            using (Il2CppObjectHandle gameData = AocStaticRootResolver.CaptureUniqueStaticRoot(_runtime, inventory, "GameData")) return Capture(gameData);
        }
        public AocGameRuntimeSnapshot CaptureFromHostRoot(IIl2CppObjectRootProvider roots)
        {
            if (roots == null) throw new ArgumentNullException(nameof(roots));
            using (Il2CppObjectHandle gameData = _runtime.CaptureFromHostRoot(roots, AocGameDataRootKeys.GameData, "GameData")) return Capture(gameData);
        }
        public AocGameRuntimeSnapshot Capture(Il2CppObjectHandle gameData)
        {
            if (gameData == null) throw new ArgumentNullException(nameof(gameData));
            string actual = _runtime.GetClassName(gameData);
            if (!string.Equals(actual, "GameData", StringComparison.Ordinal)) throw new InvalidOperationException("Expected GameData root, received " + actual + ".");
            string nationElement = GetListElementType(_runtime.GetFieldType(gameData, "nations"));
            RequireListElement(nationElement, "Nation", "GameData.nations");
            RequireListElement(GetListElementType(_runtime.GetFieldType(gameData, "wars")), "War", "GameData.wars");
            Il2CppObjectHandle[] nationHandles = Array.Empty<Il2CppObjectHandle>(), warHandles = Array.Empty<Il2CppObjectHandle>();
            var snapshot = new AocGameRuntimeSnapshot();
            try
            {
                nationHandles = _runtime.ReadObjectList(gameData, "nations", nationElement);
                warHandles = _runtime.ReadObjectList(gameData, "wars", "War");
                for (int i = 0; i < nationHandles.Length; i++)
                {
                    Il2CppObjectHandle n = nationHandles[i]; string type = _runtime.GetClassName(n);
                    if (type != "Nation" && type != "NationBase") throw new InvalidOperationException("Unexpected nation collection element: " + type + ".");
                    var item = new AocRuntimeNation
                    {
                        NumericId = _runtime.ReadInt32(n, "id"), Name = _runtime.ReadString(n, "name"),
                        Destroyed = _runtime.ReadBoolean(n, "destroyed"), CombatEfficiency = _runtime.ReadInt32(n, "combatEfficiency")
                    };
                    if (item.Destroyed) snapshot.DestroyedNationCount++;
                    snapshot.Nations.Add(item);
                }
                for (int i = 0; i < warHandles.Length; i++)
                {
                    Il2CppObjectHandle w = warHandles[i];
                    if (_runtime.GetClassName(w) != "War") throw new InvalidOperationException("Unexpected war collection element.");
                    var item = new AocRuntimeWar { SnapshotIndex = i };
                    ReadParticipantIds(w, "attackers", item.Attackers, item);
                    item.HasAttackersLeftField = ReadParticipantIds(w, "attackersLeft", item.AttackersLeft, item);
                    ReadParticipantIds(w, "defenders", item.Defenders, item);
                    item.HasDefendersLeftField = ReadParticipantIds(w, "defendersLeft", item.DefendersLeft, item);
                    snapshot.UnsupportedWarParticipantFieldCount += item.UnsupportedParticipantFields.Count;
                    snapshot.Wars.Add(item);
                }
            }
            finally { DisposeHandles(nationHandles); DisposeHandles(warHandles); }
            return snapshot;
        }
        private bool ReadParticipantIds(Il2CppObjectHandle war, string name, List<int> dst, AocRuntimeWar record)
        {
            string type = _runtime.GetFieldType(war, name), element = GetListElementType(type);
            if (IsInt32Type(element)) { dst.AddRange(_runtime.ReadInt32List(war, name)); return true; }
            if (IsNationType(element))
            {
                string expected = element.EndsWith("NationBase", StringComparison.Ordinal) ? "NationBase" : "Nation";
                Il2CppObjectHandle[] items = _runtime.ReadObjectList(war, name, expected);
                try { foreach (Il2CppObjectHandle item in items) dst.Add(_runtime.ReadInt32(item, "id")); }
                finally { DisposeHandles(items); }
                return true;
            }
            record.UnsupportedParticipantFields.Add(name + "=" + type); return false;
        }
        private static void RequireListElement(string actual, string expected, string subject)
        {
            if (actual != expected && !(expected == "Nation" && actual == "NationBase"))
                throw new InvalidOperationException(subject + " has unsupported runtime collection element type: " + actual + ".");
        }
        private static string GetListElementType(string type)
        {
            if (string.IsNullOrWhiteSpace(type)) return string.Empty;
            int open = type.IndexOf('<'), close = type.LastIndexOf('>');
            if (open < 0 || close <= open || (type.IndexOf("List`1", StringComparison.Ordinal) < 0 && type.IndexOf("List<", StringComparison.Ordinal) < 0)) return string.Empty;
            string value = type.Substring(open + 1, close - open - 1).Trim();
            if (value.StartsWith("class ", StringComparison.Ordinal)) value = value.Substring(6).Trim();
            if (value.StartsWith("valuetype ", StringComparison.Ordinal)) value = value.Substring(10).Trim();
            int dot = value.LastIndexOf('.'); return dot >= 0 ? value.Substring(dot + 1) : value;
        }
        private static bool IsInt32Type(string t) => t == "System.Int32" || t == "Int32" || t == "int";
        private static bool IsNationType(string t) => t == "Nation" || t == "NationBase";
        private static void DisposeHandles(Il2CppObjectHandle[] handles)
        {
            if (handles == null) return;
            for (int i = 0; i < handles.Length; i++) if (handles[i] != null) handles[i].Dispose();
        }
    }
}