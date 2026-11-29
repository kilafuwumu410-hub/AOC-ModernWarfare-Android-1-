using System;
using System.Globalization;
using System.Linq;
using System.Text;
namespace AOC.ModernWarfare
{
    public static class RuntimeInventoryCsvExporter
    {
        public static RuntimeInventoryCsvBundle Export(RuntimeInventory inventory)
        {
            if (inventory == null) throw new ArgumentNullException(nameof(inventory));
            var classes = new StringBuilder("image,namespace,class,parent\n");
            var fields = new StringBuilder("image,namespace,class,field,type,flags,is_static,offset\n");
            var methods = new StringBuilder("image,namespace,class,method,return_type,flags,is_static,implementation_flags,parameter_index,parameter_name,parameter_type\n");
            var roots = new StringBuilder("image,owner,member,kind,signature,evidence,confidence\n");
            foreach (RuntimeClassInfo klass in inventory.Classes.OrderBy(c => c.FullName, StringComparer.Ordinal))
            {
                Append(classes, inventory.ImageName, klass.Namespace, klass.Name, klass.ParentName);
                foreach (RuntimeFieldInfo f in klass.Fields.OrderBy(x => x.Name, StringComparer.Ordinal))
                    Append(fields, inventory.ImageName, klass.Namespace, klass.Name, f.Name, f.TypeName, f.Flags.ToString(CultureInfo.InvariantCulture), f.IsStatic ? "true" : "false", f.Offset.ToString(CultureInfo.InvariantCulture));
                foreach (RuntimeMethodInfo m in klass.Methods.OrderBy(x => x.Name, StringComparer.Ordinal))
                {
                    if (m.Parameters.Count == 0) Append(methods, inventory.ImageName, klass.Namespace, klass.Name, m.Name, m.ReturnType, m.Flags.ToString(CultureInfo.InvariantCulture), m.IsStatic ? "true" : "false", m.ImplementationFlags.ToString(CultureInfo.InvariantCulture), "", "", "");
                    else for (int i = 0; i < m.Parameters.Count; i++)
                    {
                        RuntimeParameterInfo p = m.Parameters[i];
                        Append(methods, inventory.ImageName, klass.Namespace, klass.Name, m.Name, m.ReturnType, m.Flags.ToString(CultureInfo.InvariantCulture), m.IsStatic ? "true" : "false", m.ImplementationFlags.ToString(CultureInfo.InvariantCulture), i.ToString(CultureInfo.InvariantCulture), p.Name, p.TypeName);
                    }
                }
            }
            foreach (RuntimeEntryPointCandidate c in RuntimeEntryPointAnalyzer.Analyze(inventory).Candidates.OrderBy(x => x.Owner, StringComparer.Ordinal))
                Append(roots, inventory.ImageName, c.Owner, c.Member, c.Kind, c.Signature, c.Evidence, c.Confidence);
            return new RuntimeInventoryCsvBundle(classes.ToString(), fields.ToString(), methods.ToString(), roots.ToString());
        }
        private static void Append(StringBuilder b, params string[] values)
        {
            for (int i = 0; i < values.Length; i++) { if (i != 0) b.Append(','); b.Append(Escape(values[i] ?? string.Empty)); }
            b.Append('\n');
        }
        private static string Escape(string value)
        {
            if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
    public sealed class RuntimeInventoryCsvBundle
    {
        public string ClassesCsv { get; private set; }
        public string FieldsCsv { get; private set; }
        public string MethodsCsv { get; private set; }
        public string RootCandidatesCsv { get; private set; }
        public RuntimeInventoryCsvBundle(string classesCsv, string fieldsCsv, string methodsCsv, string rootCandidatesCsv = "")
        {
            ClassesCsv = classesCsv ?? string.Empty; FieldsCsv = fieldsCsv ?? string.Empty; MethodsCsv = methodsCsv ?? string.Empty; RootCandidatesCsv = rootCandidatesCsv ?? string.Empty;
        }
    }
}