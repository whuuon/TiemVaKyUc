// Compiled only when the Firebase Analytics Unity SDK is in the project: Editor/GckFirebaseSetup.cs adds the
// MEMORYSHOP_FIREBASE define automatically after FirebaseAnalytics.unitypackage is imported. Without the SDK the game
// still builds and runs; AnalyticsService then only prints events to the Console.
#if MEMORYSHOP_FIREBASE
using System.Collections.Generic;
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using UnityEngine;

namespace MemoryShop.Services
{
    public sealed class FirebaseAnalyticsBridge : MonoBehaviour, IAnalyticsSink
    {
        bool ready;
        /// <summary>"starting", "ready" or the reason Firebase could not start (shown in the log).</summary>
        public static string Status = "starting";

        public void Initialize(AnalyticsService service)
        {
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (this == null) return;
                if (task.IsCanceled || task.IsFaulted || task.Result != DependencyStatus.Available)
                {
                    Status = task.IsFaulted ? "error: " + task.Exception?.GetBaseException().Message : "unavailable: " + (task.IsCanceled ? "cancelled" : task.Result.ToString());
                    Debug.LogWarning("[Analytics] Firebase " + Status + ". The game continues offline.");
                    return;
                }
                ready = true; Status = "ready";
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                Debug.Log("[Analytics] Firebase ready (project " + FirebaseApp.DefaultInstance.Options.ProjectId + ").");
                service.SetSink(this);
            });
        }

        public void SetConsent(bool on) { if (ready) FirebaseAnalytics.SetAnalyticsCollectionEnabled(on); }

        public void Log(string eventName, IReadOnlyList<KeyValuePair<string, object>> parameters)
        {
            if (!ready) return;
            if (parameters == null || parameters.Count == 0) { FirebaseAnalytics.LogEvent(eventName); return; }
            var list = new Parameter[parameters.Count];
            for (int i = 0; i < list.Length; i++) list[i] = Make(parameters[i].Key, parameters[i].Value);
            FirebaseAnalytics.LogEvent(eventName, list);
        }

        public void SetUserProperty(string name, string value) { if (ready) FirebaseAnalytics.SetUserProperty(name, value); }

        static Parameter Make(string key, object value)
        {
            switch (value)
            {
                case bool b: return new Parameter(key, b ? 1L : 0L);
                case int i: return new Parameter(key, (long)i);
                case long l: return new Parameter(key, l);
                case float f: return new Parameter(key, (double)f);
                case double d: return new Parameter(key, d);
                default: return new Parameter(key, value.ToString());
            }
        }
    }
}
#endif
