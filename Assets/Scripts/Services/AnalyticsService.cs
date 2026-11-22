using System;
using UnityEngine;

namespace MemoryShop.Services
{
    public interface IAnalyticsSink { void Track(string eventName, int level, string action, int value); }
    public sealed class LocalAnalyticsSink : IAnalyticsSink
    {
        public void Track(string eventName, int level, string action, int value) => Debug.Log($"[Analytics preview] {eventName} level={level} action={action} value={value}");
    }
    /// <summary>Consent gateway. No SDK dependency in the offline game.</summary>
    public sealed class AnalyticsService
    {
        private readonly SaveService save;
        private IAnalyticsSink sink = new LocalAnalyticsSink();
        public AnalyticsService(SaveService save) { this.save = save; }
        public void SetSink(IAnalyticsSink next) { sink = next ?? new LocalAnalyticsSink(); }
        public void Track(string name, int level = 0, string action = "", int value = 0)
        {
            if (!save.Data.analyticsConsent) return;
            try { sink.Track(name, level, action, value); } catch (Exception e) { Debug.LogWarning("Analytics không khả dụng: " + e.Message); }
        }
    }
}
