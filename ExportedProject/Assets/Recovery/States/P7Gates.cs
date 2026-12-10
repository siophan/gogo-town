using System;
using System.Collections.Generic;
using System.IO;

namespace GGT.Recovery.States
{
    /// <summary>
    /// Switches for code restored in pass par7 that is translated faithfully but stays OFF until someone turns it on:
    ///   render:&lt;FeatureType&gt;  custom URP render passes (never run in the -nographics boot check; many exported shaders are dummies)
    ///   net:twitch            outbound connections of the Twitch integration (HTTP / WebSocket)
    ///   net:multiplayer       sockets opened by the multiplayer transports (bind / listen / connect)
    /// Turn a switch on by listing its key (or "render:*", "net:*", "*") on its own line in
    /// &lt;project&gt;/Recovery/par7-gates.txt (lines starting with # are comments), or for one Editor session with Set().
    /// Requests to the original developer's servers are NOT behind a switch: they are never sent (user decision 2026-12-10).
    /// This class is not game code; it exists only so the gated restores can be verified one at a time.
    /// </summary>
    public static class P7Gates
    {
        static readonly object s_lock = new object();
        static HashSet<string> s_on;
        static readonly Dictionary<string, bool> s_forced = new Dictionary<string, bool>();

        static HashSet<string> Load()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                // The Editor (interactive and batch) runs with the Unity project folder as current directory.
                string path = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "Recovery", "par7-gates.txt"));
                if (File.Exists(path))
                {
                    foreach (string raw in File.ReadAllLines(path))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line[0] == '#') continue;
                        set.Add(line);
                    }
                }
            }
            catch (Exception)
            {
                // unreadable file = everything stays off
            }
            return set;
        }

        /// <summary>True when the switch <paramref name="key"/> (e.g. "render:LXDraw", "net:twitch") is on. Thread-safe.</summary>
        public static bool IsOn(string key)
        {
            lock (s_lock)
            {
                if (s_forced.TryGetValue(key, out bool forced)) return forced;
                if (s_on == null) s_on = Load();
                if (s_on.Contains(key) || s_on.Contains("*")) return true;
                int colon = key.IndexOf(':');
                return colon > 0 && s_on.Contains(key.Substring(0, colon) + ":*");
            }
        }

        /// <summary>Overrides one switch for the current Editor session (for interactive verification).</summary>
        public static void Set(string key, bool on)
        {
            lock (s_lock) s_forced[key] = on;
        }

        /// <summary>Forgets session overrides and re-reads the file on next use.</summary>
        public static void Reload()
        {
            lock (s_lock)
            {
                s_forced.Clear();
                s_on = null;
            }
        }
    }
}
