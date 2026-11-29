using System;
using System.Collections.Generic;
using System.Linq;
namespace AOC.ModernWarfare
{
    public static class RuntimeEntryPointAnalyzer
    {
        private static readonly string[] GameTypeTokens = { "Nation", "War", "Map", "Battle", "WarBorder", "GameData", "TroopManager", "Session", "ReinforcementUnit" };
        public static RuntimeEntryPointReport Analyze(RuntimeInventory inventory)
        {
            if (inventory == null) throw new ArgumentNullException(nameof(inventory));
            var report = new RuntimeEntryPointReport { ImageName = inventory.ImageName };
            report.Candidates.AddRange(inventory.RootCandidates);
            foreach (RuntimeClassInfo klass in inventory.Classes)
            {
                foreach (RuntimeFieldInfo field in klass.Fields)
                {
                    if (!field.IsStatic || !LooksGameRelated(field.TypeName)) continue;
                    report.Candidates.Add(new RuntimeEntryPointCandidate { Owner = klass.FullName, Member = field.Name, Kind = "static-field", Signature = field.TypeName, Evidence = "static field type mentions a game object; value not read", Confidence = "lead" });
                }
                foreach (RuntimeMethodInfo method in klass.Methods)
                {
                    if (!method.IsStatic || method.Parameters.Count != 0 || !LooksGameRelated(method.ReturnType)) continue;
                    report.Candidates.Add(new RuntimeEntryPointCandidate { Owner = klass.FullName, Member = method.Name, Kind = "static-zero-arg-method", Signature = method.ReturnType + " " + method.Name + "()", Evidence = "static parameterless method returns a game-related type; not invoked", Confidence = "lead" });
                }
            }
            report.Candidates = report.Candidates.GroupBy(c => c.Owner + "|" + c.Member + "|" + c.Kind, StringComparer.Ordinal).Select(g => g.First())
                .OrderBy(c => c.Owner, StringComparer.Ordinal).ThenBy(c => c.Kind, StringComparer.Ordinal).ThenBy(c => c.Member, StringComparer.Ordinal).ToList();
            return report;
        }
        private static bool LooksGameRelated(string typeName)
        {
            if (string.IsNullOrEmpty(typeName)) return false;
            return GameTypeTokens.Any(token => typeName.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }
    public sealed class RuntimeEntryPointReport
    {
        public string ImageName { get; set; } = string.Empty;
        public List<RuntimeEntryPointCandidate> Candidates { get; set; } = new List<RuntimeEntryPointCandidate>();
    }
    public sealed class RuntimeEntryPointCandidate
    {
        public string Owner { get; set; } = string.Empty;
        public string Member { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;
        public string Signature { get; set; } = string.Empty;
        public string Evidence { get; set; } = string.Empty;
        public string Confidence { get; set; } = "lead";
    }
}