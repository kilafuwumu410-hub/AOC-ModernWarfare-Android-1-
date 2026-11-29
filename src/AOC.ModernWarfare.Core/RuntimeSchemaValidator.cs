using System;
using System.Collections.Generic;
using System.Linq;
namespace AOC.ModernWarfare
{
    public static class RuntimeSchemaValidator
    {
        private static readonly Dictionary<string, string[]> RequiredFields = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["NationBase"] = new[] { "id", "name", "destroyed", "combatEfficiency" },
            ["Nation"] = new[] { "wars", "tiles", "occupiedTiles", "cities", "neighbours" },
            ["War"] = new[] { "attackers", "defenders", "attackersLeft", "defendersLeft" },
            ["GameData"] = new[] { "width", "height", "nations", "wars" },
            ["WarBorder"] = new[] { "nation", "enemy", "unitsByTile" },
            ["LandTile"] = new[] { "x", "y", "<isLand>k__BackingField", "<isOwnable>k__BackingField",
                "pright", "pleft", "pup", "pdown", "_owner" },
            ["Session"] = new[] { "activeGameState" },
            ["PersistentDataManager"] = new[] { "dataCollection" },
            ["DataCollection"] = new[] { "gameData" },
            ["TroopSettingsUI"] = new[] { "troopManager" },
            ["BaseState"] = new[] { "stateMachine" },
            ["BaseStateMachine"] = new[] { "currentState" },
            ["TroopManager"] = new[] { "warBorders", "movingUnits", "marches", "unitsCount", "marchersCount",
                "sectionsCount", "spawnQueueCount", "poolCount", "<TroopsEnabled>k__BackingField" },
            ["March"] = new[] { "go", "unit", "t" },
            ["ReinforcementUnit"] = new[] { "path", "enemy", "source", "startT", "distance", "delay" }
        };
        private static readonly Dictionary<string, string[]> RequiredFieldTypes = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["NationBase.id"] = new[] { "Int32" },
            ["NationBase.name"] = new[] { "String" },
            ["NationBase.destroyed"] = new[] { "Boolean" },
            ["NationBase.combatEfficiency"] = new[] { "Int32" },
            ["Nation.tiles"] = new[] { "List<LandTile>", "List`1<LandTile>" },
            ["Nation.occupiedTiles"] = new[] { "List<LandTile>", "List`1<LandTile>" },
            ["GameData.nations"] = new[] { "List<Nation>", "List`1<Nation>" },
            ["GameData.wars"] = new[] { "List<War>", "List`1<War>" },
            ["LandTile.x"] = new[] { "Int32" },
            ["LandTile.y"] = new[] { "Int32" },
            ["LandTile.<isLand>k__BackingField"] = new[] { "Boolean" },
            ["LandTile.<isOwnable>k__BackingField"] = new[] { "Boolean" },
            ["LandTile.pright"] = new[] { "LandTile" },
            ["LandTile.pleft"] = new[] { "LandTile" },
            ["LandTile.pup"] = new[] { "LandTile" },
            ["LandTile.pdown"] = new[] { "LandTile" },
            ["LandTile._owner"] = new[] { "NationBase", "Nation" },
            ["PersistentDataManager.dataCollection"] = new[] { "DataCollection" },
            ["DataCollection.gameData"] = new[] { "GameData" },
            ["TroopSettingsUI.troopManager"] = new[] { "TroopManager" },
            ["Session.activeGameState"] = new[] { "State_ActiveGame" },
            ["BaseState.stateMachine"] = new[] { "BaseStateMachine" },
            ["BaseStateMachine.currentState"] = new[] { "BaseState" },
            ["March.unit"] = new[] { "ReinforcementUnit" }
        };
        private static readonly Dictionary<string, string[]> RequiredMethods = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Nation"] = new[] { "IsAtWar", "GetWarEnemies", "GetDisplayCE", "DisplayCEtoInternal",
                "ModifyCE", "IncreaseCE", "DecreaseCE", "LowCE", "HighCE" },
            ["War"] = new[] { "GetInvolvedNations", "GetAttackers", "GetDefenders" },
            ["TroopManager"] = new[] { "CEToStep", "UpdateWarBorder", "CreateUnitGO", "MakeReinforcementUnit",
                "AddReinforcements", "TryReinforceSide", "SendReinforcements", "ClearAllTroops" },
            ["NationLogic"] = new[] { "Attack", "Move" }
        };
        private static readonly Dictionary<string, int> RequiredMethodParameterCounts = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["Nation.DisplayCEtoInternal"] = 1,
            ["Nation.ModifyCE"] = 1,
            ["Nation.IncreaseCE"] = 1,
            ["Nation.DecreaseCE"] = 1,
            ["TroopManager.CEToStep"] = 1,
            ["TroopManager.UpdateWarBorder"] = 2,
            ["TroopManager.CreateUnitGO"] = 4,
            ["TroopManager.MakeReinforcementUnit"] = 2,
            ["TroopManager.AddReinforcements"] = 1,
            ["TroopManager.TryReinforceSide"] = 3,
            ["TroopManager.SendReinforcements"] = 2
        };
        private static readonly Dictionary<string, bool> RequiredMethodStaticState = new Dictionary<string, bool>(StringComparer.Ordinal)
        {
            ["Nation.DisplayCEtoInternal"] = true,
            ["Nation.ModifyCE"] = false,
            ["Nation.IncreaseCE"] = false,
            ["Nation.DecreaseCE"] = false,
            ["TroopManager.CEToStep"] = false,
            ["TroopManager.UpdateWarBorder"] = false,
            ["TroopManager.CreateUnitGO"] = false,
            ["TroopManager.MakeReinforcementUnit"] = false,
            ["TroopManager.AddReinforcements"] = false,
            ["TroopManager.TryReinforceSide"] = false,
            ["TroopManager.SendReinforcements"] = false
        };
        private static readonly string[] ExpectedClasses =
        {
            "Nation", "NationBase", "War", "BattleLogic", "WarBorder", "NationLogic", "Map", "LandTile", "GameData",
            "Session", "State_ActiveGame", "BaseState", "BaseStateMachine", "TroopManager", "March",
            "ReinforcementUnit", "TroopSettingsUI", "PersistentDataManager", "DataCollection"
        };

        public static RuntimeSchemaReport Validate(RuntimeInventory inventory)
        {
            if (inventory == null) throw new ArgumentNullException(nameof(inventory));
            var report = new RuntimeSchemaReport { ImageName = inventory.ImageName };
            var groups = inventory.Classes.GroupBy(c => c.Name, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
            var resolved = new Dictionary<string, RuntimeClassInfo>(StringComparer.Ordinal);

            foreach (string name in ExpectedClasses)
            {
                if (!groups.TryGetValue(name, out List<RuntimeClassInfo> matches) || matches.Count == 0)
                {
                    Add(report, name, "class", false, "runtime class missing");
                    continue;
                }
                RuntimeClassInfo globalMatch = matches.FirstOrDefault(c => string.IsNullOrEmpty(c.Namespace));
                if (globalMatch == null)
                {
                    Add(report, name, "class", false, "class name exists, but not in the expected global namespace");
                    continue;
                }
                if (matches.Count(c => string.IsNullOrEmpty(c.Namespace)) != 1)
                {
                    Add(report, name, "class", false, "ambiguous duplicate class in global namespace");
                    continue;
                }
                resolved[name] = globalMatch;
                Add(report, name, "class", true, "runtime class found in expected namespace");
            }

            foreach (var pair in RequiredFields)
            {
                if (!resolved.TryGetValue(pair.Key, out RuntimeClassInfo klass)) continue;
                foreach (string fieldName in pair.Value)
                {
                    List<RuntimeFieldInfo> found = klass.Fields
                        .Where(f => string.Equals(f.Name, fieldName, StringComparison.Ordinal)).ToList();
                    bool unique = found.Count == 1;
                    bool instance = unique && !found[0].IsStatic;
                    bool plausible = unique && found[0].Offset >= (ulong)(IntPtr.Size * 2);
                    bool valid = unique && instance && plausible;
                    string detail = found.Count == 0 ? "runtime field missing" :
                        found.Count > 1 ? "duplicate field name; refusing ambiguous match" :
                        !instance ? "field is static; refusing instance binding" :
                        !plausible ? "field offset overlaps expected object header; refusing binding" :
                        "unique instance field with plausible offset; value type and lifetime still require review";
                    Add(report, pair.Key + "." + fieldName, "field", valid, detail);
                }
            }

            foreach (var pair in RequiredFieldTypes)
            {
                int sep = pair.Key.IndexOf('.');
                if (sep <= 0) continue;
                string ownerName = pair.Key.Substring(0, sep);
                string fieldName = pair.Key.Substring(sep + 1);
                if (!resolved.TryGetValue(ownerName, out RuntimeClassInfo owner)) continue;
                RuntimeFieldInfo field = owner.Fields.FirstOrDefault(f => string.Equals(f.Name, fieldName, StringComparison.Ordinal));
                if (field == null) continue;
                string actual = SimpleTypeName(field.TypeName);
                bool match = pair.Value.Any(expected => string.Equals(actual, expected, StringComparison.Ordinal));
                Add(report, pair.Key, "field-type", match,
                    match ? "runtime field type matches verified object-navigation contract" :
                    "runtime field type " + field.TypeName + " differs from expected navigation type");
            }

            if (resolved.TryGetValue("Session", out RuntimeClassInfo session))
            {
                List<RuntimeFieldInfo> f = session.Fields.Where(x => string.Equals(x.Name, "Instance", StringComparison.Ordinal)).ToList();
                bool unique = f.Count == 1;
                bool isStatic = unique && f[0].IsStatic;
                bool typeMatches = unique && string.Equals(SimpleTypeName(f[0].TypeName), "Session", StringComparison.Ordinal);
                bool valid = unique && isStatic && typeMatches;
                string detail = f.Count == 0 ? "Session.Instance field missing" :
                    f.Count > 1 ? "duplicate singleton field; refusing ambiguous match" :
                    !isStatic ? "Instance field is not static" :
                    !typeMatches ? "static field type does not resolve to Session" :
                    "static Session reference candidate; value has not been read";
                Add(report, "Session.Instance", "static-root-candidate", valid, detail);
            }

            foreach (var pair in RequiredMethods)
            {
                if (!resolved.TryGetValue(pair.Key, out RuntimeClassInfo klass)) continue;
                foreach (string methodName in pair.Value)
                {
                    List<RuntimeMethodInfo> found = klass.Methods
                        .Where(m => string.Equals(m.Name, methodName, StringComparison.Ordinal)).ToList();
                    string methodKey = pair.Key + "." + methodName;
                    int expectedParameterCount = RequiredMethodParameterCounts.TryGetValue(methodKey, out int count) ? count : 0;
                    bool unique = found.Count == 1;
                    bool expectedStatic = RequiredMethodStaticState.TryGetValue(methodKey, out bool staticValue) && staticValue;
                    bool staticStateMatches = unique && found[0].IsStatic == expectedStatic;
                    bool parameterCountMatches = unique && found[0].Parameters.Count == expectedParameterCount;
                    bool valid = unique && staticStateMatches && parameterCountMatches;
                    string expectedKind = expectedStatic ? "static" : "instance";
                    string detail = found.Count == 0 ? "runtime method missing" :
                        found.Count > 1 ? "overloaded method name; refusing ambiguous match" :
                        !staticStateMatches ? "method static/instance state differs from verified " + expectedKind + " contract" :
                        !parameterCountMatches ? "parameter count " + found[0].Parameters.Count +
                            " differs from verified expected count " + expectedParameterCount :
                        "unique " + expectedKind + " method with expected parameter count; return ABI and invocation safety still require review";
                    Add(report, methodKey, "method", valid, detail);
                }
            }

            report.PassedCount = report.Checks.Count(c => c.Passed);
            report.FailedCount = report.Checks.Count - report.PassedCount;
            return report;
        }

        private static string SimpleTypeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return string.Empty;
            string value = name.Trim();
            if (value.StartsWith("class ", StringComparison.Ordinal)) value = value.Substring(6).Trim();
            if (value.StartsWith("valuetype ", StringComparison.Ordinal)) value = value.Substring(10).Trim();
            int dot = value.LastIndexOf('.');
            return dot >= 0 ? value.Substring(dot + 1) : value;
        }

        private static void Add(RuntimeSchemaReport report, string subject, string kind, bool passed, string detail)
        {
            report.Checks.Add(new RuntimeSchemaCheck { Subject = subject, Kind = kind, Passed = passed, Detail = detail });
        }
    }

    public sealed class RuntimeSchemaReport
    {
        public string ImageName { get; set; } = string.Empty;
        public List<RuntimeSchemaCheck> Checks { get; } = new List<RuntimeSchemaCheck>();
        public int PassedCount { get; set; }
        public int FailedCount { get; set; }
        public bool AllPassed { get { return Checks.Count > 0 && FailedCount == 0; } }
    }

    public sealed class RuntimeSchemaCheck
    {
        public string Subject { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;
        public bool Passed { get; set; }
        public string Detail { get; set; } = string.Empty;
    }
}
