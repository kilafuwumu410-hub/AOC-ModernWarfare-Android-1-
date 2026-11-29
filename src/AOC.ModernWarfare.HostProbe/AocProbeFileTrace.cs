using System;
using System.Globalization;
using System.IO;
using System.Text;
namespace AOC.ModernWarfare.HostProbe
{
    internal static class AocProbeFileTrace
    {
        private const long MaxBytes = 512 * 1024;
        private static readonly object Gate = new object();
        private static string _path = string.Empty, _directory = string.Empty;
        private static bool _writeFailed;
        public static void Configure(string pluginDirectory)
        {
            if (string.IsNullOrWhiteSpace(pluginDirectory)) return;
            lock (Gate)
            {
                string full = Path.GetFullPath(pluginDirectory);
                if (!Directory.Exists(full)) return;
                _directory = full; _path = Path.Combine(full, "AOC_ModernWarfare_LiveProbe.log"); _writeFailed = false;
            }
            Write("TRACE_START version=0.3.15");
        }
        public static void Write(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            lock (Gate)
            {
                if (string.IsNullOrEmpty(_path) || _writeFailed) return;
                try
                {
                    var info = new FileInfo(_path);
                    if (info.Exists && info.Length >= MaxBytes)
                    {
                        string rotated = _path + ".1";
                        if (File.Exists(rotated)) File.Delete(rotated);
                        File.Move(_path, rotated);
                    }
                    string safe = message.Replace('\r', ' ').Replace('\n', ' ');
                    if (!string.IsNullOrEmpty(_directory)) safe = safe.Replace(_directory, "<plugin-dir>");
                    if (safe.Length > 700) safe = safe.Substring(0, 700);
                    string line = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture) + " " + safe + Environment.NewLine;
                    File.AppendAllText(_path, line, new UTF8Encoding(false));
                }
                catch { _writeFailed = true; }
            }
        }
    }
}