using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace MemoryShop.Services
{
    /// <summary>Where events go once a real backend is ready (Firebase on Android). See FirebaseAnalyticsBridge.</summary>
    public interface IAnalyticsSink
    {
        void Log(string eventName, IReadOnlyList<KeyValuePair<string, object>> parameters);
        void SetUserProperty(string name, string value);
    }

    /// <summary>
    /// Game-side analytics gateway. Safe without any SDK: until a sink is attached, events are only written to the
    /// Console (Editor / development builds) and kept in a small queue that is sent as soon as Firebase is ready.
    /// Parameter values may be int, long, float, double, bool or string.
    /// Example: analytics.Log("level_start", ("level_number", 4), ("level_name", "Teddy"));
    /// </summary>
    public sealed class AnalyticsService
    {
        const int MaxQueued = 100;
        readonly SaveService save;
        IAnalyticsSink sink;
        readonly Queue<KeyValuePair<string, List<KeyValuePair<string, object>>>> pending = new Queue<KeyValuePair<string, List<KeyValuePair<string, object>>>>();
        readonly Dictionary<string, string> pendingProps = new Dictionary<string, string>();

        /// <summary>Print every event to the Console ("[Analytics] ..."). On by default in the Editor and development builds.</summary>
        public static bool LogToConsole = Application.isEditor || Debug.isDebugBuild;

        public AnalyticsService(SaveService save) { this.save = save; }

        /// <summary>True once Firebase (or another sink) is attached and events really leave the device.</summary>
        public bool Live => sink != null;

        bool OptedOut => save != null && save.Data != null && save.Data.analyticsOptOut;

        public void SetSink(IAnalyticsSink next)
        {
            sink = next;
            if (sink == null) return;
            foreach (var p in pendingProps) Safe(() => sink.SetUserProperty(p.Key, p.Value));
            pendingProps.Clear();
            while (pending.Count > 0) { var e = pending.Dequeue(); Safe(() => sink.Log(e.Key, e.Value)); }
        }

        public void Log(string eventName, params (string key, object value)[] parameters)
        {
            if (OptedOut) return;
            string name = Clean(eventName);
            if (name.Length == 0) return;
            var list = new List<KeyValuePair<string, object>>();
            if (parameters != null)
                foreach (var param in parameters)
                {
                    string k = Clean(param.key);
                    object value = param.value;
                    if (k.Length == 0 || value == null || list.Count >= 25) continue; // Firebase: at most 25 parameters
                    if (value is string s) { if (s.Length == 0) continue; if (s.Length > 100) value = s.Substring(0, 100); }
                    list.Add(new KeyValuePair<string, object>(k, value));
                }
            if (LogToConsole) Debug.Log("[Analytics] " + name + Describe(list) + (Live ? "" : "  (not sent: Firebase not ready / Editor)"));
            if (sink != null) { Safe(() => sink.Log(name, list)); return; }
            if (pending.Count >= MaxQueued) pending.Dequeue();
            pending.Enqueue(new KeyValuePair<string, List<KeyValuePair<string, object>>>(name, list));
        }

        /// <summary>Old call shape (kept for GameApp and tools): level number + one action + one value.</summary>
        public void Track(string name, int level = 0, string action = "", int value = 0)
            => Log(name, ("level_number", level), ("action", action), ("value", value));

        public void SetUserProperty(string name, string value)
        {
            if (OptedOut) return;
            string n = Clean(name); if (n.Length == 0) return;
            if (n.Length > 24) n = n.Substring(0, 24);
            if (value != null && value.Length > 36) value = value.Substring(0, 36);
            if (sink != null) Safe(() => sink.SetUserProperty(n, value)); else pendingProps[n] = value;
        }

        /// <summary>Firebase names: letters, digits and _, start with a letter, at most 40 characters.</summary>
        static string Clean(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var sb = new StringBuilder(raw.Length);
            foreach (char c in raw.ToLowerInvariant()) sb.Append((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' ? c : '_');
            string s = sb.ToString().TrimStart('_', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            return s.Length > 40 ? s.Substring(0, 40) : s;
        }

        static string Describe(List<KeyValuePair<string, object>> list)
        {
            if (list.Count == 0) return "";
            var sb = new StringBuilder(" {");
            for (int i = 0; i < list.Count; i++) sb.Append(i == 0 ? " " : ", ").Append(list[i].Key).Append('=').Append(list[i].Value);
            return sb.Append(" }").ToString();
        }

        static void Safe(Action a)
        {
            try { a(); } catch (Exception e) { Debug.LogWarning("[Analytics] send failed, the game continues: " + e.Message); }
        }
    }
}
