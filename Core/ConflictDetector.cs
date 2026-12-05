using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace AtlasDisplay.Core
{
    /// <summary>Finds other programs that may be writing to the same display at the same time.</summary>
    public static class ConflictDetector
    {
        static readonly string[] Known = { "zeus", "signalrgb", "gamdias" };

        public static List<string> Find(bool includePython)
        {
            var found = new List<string>();
            int self = Process.GetCurrentProcess().Id;
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (p.Id == self) continue;
                    string n = p.ProcessName;
                    string l = n.ToLowerInvariant();
                    if (Known.Any(k => l.Contains(k)) || (includePython && l.StartsWith("python")))
                        found.Add(n);
                }
                catch { }
                finally { p.Dispose(); }
            }
            return found.Distinct().OrderBy(x => x).ToList();
        }
    }
}
