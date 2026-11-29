using System;
using System.Collections.Generic;
using System.Linq;
namespace AOC.ModernWarfare
{
    public static class AocStaticRootResolver
    {
        public static Il2CppObjectHandle CaptureUniqueStaticRoot(Il2CppReadOnlyRuntime runtime, RuntimeInventory inventory, string expectedType)
        {
            if (runtime == null) throw new ArgumentNullException(nameof(runtime));
            if (inventory == null) throw new ArgumentNullException(nameof(inventory));
            if (string.IsNullOrWhiteSpace(expectedType)) throw new ArgumentException("Expected type is required.", nameof(expectedType));
            string normalizedExpected = NormalizeType(expectedType);
            List<RuntimeEntryPointCandidate> matches = RuntimeEntryPointAnalyzer.Analyze(inventory).Candidates
                .Where(c => string.Equals(c.Kind, "static-field", StringComparison.Ordinal) &&
                            string.Equals(NormalizeType(c.Signature), normalizedExpected, StringComparison.Ordinal))
                .OrderBy(c => c.Owner, StringComparer.Ordinal).ThenBy(c => c.Member, StringComparer.Ordinal).ToList();
            if (matches.Count == 0) throw new InvalidOperationException("No static field candidate resolves to " + expectedType + ".");
            if (matches.Count != 1) throw new InvalidOperationException("Static root resolution is ambiguous for " + expectedType + ": " + matches.Count + " candidates.");
            RuntimeEntryPointCandidate candidate = matches[0];
            return runtime.ReadStaticObject(candidate.Owner, candidate.Member, expectedType);
        }
        private static string NormalizeType(string typeName)
        {
            if (string.IsNullOrWhiteSpace(typeName)) return string.Empty;
            string value = typeName.Trim();
            if (value.StartsWith("class ", StringComparison.Ordinal)) value = value.Substring(6).Trim();
            if (value.StartsWith("valuetype ", StringComparison.Ordinal)) value = value.Substring(10).Trim();
            return value;
        }
    }
}