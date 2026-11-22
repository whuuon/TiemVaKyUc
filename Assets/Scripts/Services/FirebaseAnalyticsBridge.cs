// Import the official Firebase Unity Analytics SDK, then enable MEMORYSHOP_FIREBASE.
// The offline project compiles without either. Production Analytics targets Android/iOS.
#if MEMORYSHOP_FIREBASE
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using UnityEngine;
namespace MemoryShop.Services
{
    public sealed class FirebaseAnalyticsBridge : MonoBehaviour, IAnalyticsSink
    {
        private bool ready;
        private AnalyticsService analytics;
        public void Initialize(AnalyticsService service)
        {
            analytics = service;
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (this == null || task.IsCanceled || task.IsFaulted || task.Result != DependencyStatus.Available) { Debug.LogWarning("Firebase unavailable; continuing offline."); return; }
                ready = true;
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(false);
                analytics.SetSink(this);
            });
        }
        public void SetConsent(bool consent) { if (ready) FirebaseAnalytics.SetAnalyticsCollectionEnabled(consent); }
        public void Track(string eventName, int level, string action, int value)
        {
            if (!ready) return;
            FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
            FirebaseAnalytics.LogEvent(eventName, new Parameter("level_number", (long)level), new Parameter("action_type", action), new Parameter("action_value", (long)value));
        }
    }
}
#endif
