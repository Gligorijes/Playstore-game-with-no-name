using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace BoomChain.View
{
    /// <summary>
    /// Local, offline playtest telemetry: one JSON object per line, appended to
    /// persistentDataPath/chainoku_stats.jsonl (plus an in-memory copy for tests).
    /// Nothing ever leaves the device; Settings -> EXPORT STATS opens the folder with the file,
    /// and Tools/analyze_stats.ps1 turns the log into playtest numbers.
    /// </summary>
    public sealed class BoomTelemetry
    {
        public const string FileName = "chainoku_stats.jsonl";

        private readonly object _lock = new object();
        private readonly List<string> _events = new List<string>();
        private readonly string _path;
        private readonly bool _write;

        public BoomTelemetry(string directory, bool writeToFile)
        {
            _path = Path.Combine(directory, FileName);
            _write = writeToFile;
            if (_write)
            {
                try { Directory.CreateDirectory(directory); } catch { }
            }
        }

        public string FilePath { get { return _path; } }

        /// <summary>Copy of the in-memory log (kept even in batch mode / tests).</summary>
        public string[] Events
        {
            get { lock (_lock) { return _events.ToArray(); } }
        }

        public void ClearMemory()
        {
            lock (_lock) { _events.Clear(); }
        }

        /// <summary>Appends one event. `fieldsJson` is an optional comma-separated JSON fragment (build it with Kv).</summary>
        public void Event(string name, string fieldsJson = null)
        {
            string line = "{\"t\":\"" + DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture) + "\",\"e\":\"" + Escape(name) + "\"" +
                          (string.IsNullOrEmpty(fieldsJson) ? "" : "," + fieldsJson) + "}";
            lock (_lock)
            {
                _events.Add(line);
                if (_events.Count > 4000) _events.RemoveAt(0);
                if (_write)
                {
                    try { File.AppendAllText(_path, line + "\n"); } catch { }
                }
            }
        }

        /// <summary>Opens the folder that holds the stats file in the OS file manager.</summary>
        public void OpenStatsFolder()
        {
            try
            {
                string dir = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(dir)) Application.OpenURL("file://" + dir.Replace("\\", "/"));
            }
            catch { }
        }

        /// <summary>Builds a JSON object body from key/value pairs: Kv("round", 3, "taps", 7, "ok", true).</summary>
        public static string Kv(params object[] pairs)
        {
            if (pairs == null || pairs.Length == 0) return string.Empty;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                if (sb.Length > 0) sb.Append(',');
                sb.Append('"').Append(Escape(Convert.ToString(pairs[i], CultureInfo.InvariantCulture))).Append("\":");
                AppendValue(sb, pairs[i + 1]);
            }
            return sb.ToString();
        }

        private static void AppendValue(System.Text.StringBuilder sb, object value)
        {
            if (value == null) { sb.Append("null"); return; }
            if (value is string) { sb.Append('"').Append(Escape((string)value)).Append('"'); return; }
            if (value is bool) { sb.Append((bool)value ? "true" : "false"); return; }
            if (value is int || value is long || value is uint || value is ulong) { sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture)); return; }
            if (value is float) { sb.Append(((float)value).ToString("0.###", CultureInfo.InvariantCulture)); return; }
            if (value is double) { sb.Append(((double)value).ToString("0.###", CultureInfo.InvariantCulture)); return; }
            sb.Append('"').Append(Escape(Convert.ToString(value, CultureInfo.InvariantCulture))).Append('"');
        }

        private static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
