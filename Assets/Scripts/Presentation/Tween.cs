using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryShop.Presentation
{
    public enum Ease { Linear, OutQuad, InQuad, OutCubic, InOutSine, OutBack, InBack, OutElastic, OutBounce, InCubic, InOutCubic }

    /// <summary>
    /// Tiny tween runner for uGUI (no package dependency). Runs on unscaled time so pause screens still animate.
    /// Every tween is bound to a Unity object: when it is destroyed the tween stops silently.
    /// </summary>
    public sealed class Tw : MonoBehaviour
    {
        sealed class Job
        {
            public UnityEngine.Object owner;
            public int channel;
            public float delay, duration, time;
            public Ease ease;
            public Action<float> step;
            public Action done;
            public bool killed;
        }

        static Tw runner;
        static readonly List<Job> jobs = new List<Job>();
        static readonly List<Job> pending = new List<Job>();
        // Finished jobs are recycled: menus start dozens of tweens per screen, so this keeps navigation garbage-free.
        static readonly Stack<Job> pool = new Stack<Job>();
        static Job Take(UnityEngine.Object owner, int channel, float duration, Ease ease, Action<float> step, Action done, float delay)
        {
            var j = pool.Count > 0 ? pool.Pop() : new Job();
            j.owner = owner; j.channel = channel; j.duration = duration; j.ease = ease; j.step = step; j.done = done; j.delay = delay; j.time = 0; j.killed = false;
            return j;
        }
        static void Recycle(Job j) { j.owner = null; j.step = null; j.done = null; pool.Push(j); }
        /// <summary>When true (reduced motion) every tween jumps to its end value.</summary>
        public static bool Instant;

        static Tw Runner
        {
            get
            {
                if (runner == null)
                {
                    var go = new GameObject("Tween Runner");
                    DontDestroyOnLoad(go);
                    runner = go.AddComponent<Tw>();
                }
                return runner;
            }
        }

        public static float Evaluate(Ease ease, float t)
        {
            t = Mathf.Clamp01(t);
            switch (ease)
            {
                case Ease.OutQuad: return 1 - (1 - t) * (1 - t);
                case Ease.InQuad: return t * t;
                case Ease.OutCubic: return 1 - Mathf.Pow(1 - t, 3);
                case Ease.InCubic: return t * t * t;
                case Ease.InOutCubic: return t < .5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2;
                case Ease.InOutSine: return -(Mathf.Cos(Mathf.PI * t) - 1) / 2;
                case Ease.OutBack: { const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2); }
                case Ease.InBack: { const float c1 = 1.70158f, c3 = c1 + 1; return c3 * t * t * t - c1 * t * t; }
                case Ease.OutElastic:
                    if (t <= 0 || t >= 1) return t;
                    return Mathf.Pow(2, -10 * t) * Mathf.Sin((t * 10 - .75f) * (2 * Mathf.PI / 3)) + 1;
                case Ease.OutBounce:
                    {
                        const float n1 = 7.5625f, d1 = 2.75f;
                        if (t < 1 / d1) return n1 * t * t;
                        if (t < 2 / d1) { t -= 1.5f / d1; return n1 * t * t + .75f; }
                        if (t < 2.5f / d1) { t -= 2.25f / d1; return n1 * t * t + .9375f; }
                        t -= 2.625f / d1; return n1 * t * t + .984375f;
                    }
                default: return t;
            }
        }

        /// <summary>Generic value tween. channel lets a new tween replace an older one on the same owner.</summary>
        public static void Run(UnityEngine.Object owner, int channel, float duration, Ease ease, Action<float> step, Action done = null, float delay = 0)
        {
            if (owner == null) return;
            Kill(owner, channel);
            if (Instant || duration <= 0)
            {
                step?.Invoke(1);
                done?.Invoke();
                return;
            }
            var _ = Runner;
            pending.Add(Take(owner, channel, duration, ease, step, done, delay));
        }

        /// <summary>True while a tween on this owner (and channel, or any) is queued or running.</summary>
        public static bool IsRunning(UnityEngine.Object owner, int channel = -1)
        {
            foreach (var j in jobs) if (!j.killed && j.owner == owner && (channel < 0 || j.channel == channel)) return true;
            foreach (var j in pending) if (!j.killed && j.owner == owner && (channel < 0 || j.channel == channel)) return true;
            return false;
        }

        public static void Kill(UnityEngine.Object owner, int channel = -1)
        {
            foreach (var j in jobs) if (j.owner == owner && (channel < 0 || j.channel == channel)) j.killed = true;
            foreach (var j in pending) if (j.owner == owner && (channel < 0 || j.channel == channel)) j.killed = true;
        }

        public static void Delay(UnityEngine.Object owner, float seconds, Action action)
        {
            if (owner == null) return;
            if (Instant) { action?.Invoke(); return; }
            var _ = Runner;
            pending.Add(Take(owner, 99, seconds, Ease.Linear, null, action, 0));
        }

        void Update()
        {
            if (pending.Count > 0) { jobs.AddRange(pending); pending.Clear(); }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1 / 20f);
            for (int i = jobs.Count - 1; i >= 0; i--)
            {
                var j = jobs[i];
                if (j.killed || j.owner == null) { jobs.RemoveAt(i); Recycle(j); continue; }
                if (j.delay > 0) { j.delay -= dt; if (j.delay > 0) continue; }
                j.time += dt;
                float t = Mathf.Clamp01(j.time / j.duration);
                try { j.step?.Invoke(Evaluate(j.ease, t)); }
                catch (Exception e) { Debug.LogException(e); j.killed = true; }
                if (t >= 1 && !j.killed)
                {
                    jobs.RemoveAt(i);
                    var done = j.done; Recycle(j);
                    try { done?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
                }
            }
        }

        // ---------------------------------------------------------------- shortcuts
        public const int ChMove = 1, ChScale = 2, ChFade = 3, ChRotate = 4, ChColor = 5, ChShake = 6, ChValue = 7;

        public static void Move(RectTransform rt, Vector2 to, float duration, Ease ease = Ease.OutCubic, Action done = null, float delay = 0)
        {
            if (rt == null) return;
            var from = rt.anchoredPosition;
            Run(rt, ChMove, duration, ease, t => rt.anchoredPosition = Vector2.LerpUnclamped(from, to, t), done, delay);
        }

        public static void Scale(Transform tr, Vector3 to, float duration, Ease ease = Ease.OutBack, Action done = null, float delay = 0)
        {
            if (tr == null) return;
            var from = tr.localScale;
            Run(tr, ChScale, duration, ease, t => tr.localScale = Vector3.LerpUnclamped(from, to, t), done, delay);
        }

        public static void ScaleFrom(Transform tr, Vector3 from, float duration, Ease ease = Ease.OutBack, float delay = 0)
        {
            if (tr == null) return;
            var to = tr.localScale;
            tr.localScale = from;
            Run(tr, ChScale, duration, ease, t => tr.localScale = Vector3.LerpUnclamped(from, to, t), null, delay);
        }

        public static void Rotate(Transform tr, float fromZ, float toZ, float duration, Ease ease = Ease.OutBack)
        {
            if (tr == null) return;
            Run(tr, ChRotate, duration, ease, t => tr.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(fromZ, toZ, t)));
        }

        public static void Fade(CanvasGroup g, float to, float duration, Ease ease = Ease.OutQuad, Action done = null, float delay = 0)
        {
            if (g == null) return;
            float from = g.alpha;
            Run(g, ChFade, duration, ease, t => g.alpha = Mathf.LerpUnclamped(from, to, t), done, delay);
        }

        public static void Fade(Graphic g, float to, float duration, Ease ease = Ease.OutQuad, Action done = null, float delay = 0)
        {
            if (g == null) return;
            var from = g.color;
            var target = from; target.a = to;
            Run(g, ChFade, duration, ease, t => g.color = UnityEngine.Color.LerpUnclamped(from, target, t), done, delay);
        }

        public static void Tint(Graphic g, UnityEngine.Color to, float duration, Ease ease = Ease.OutQuad)
        {
            if (g == null) return;
            var from = g.color;
            Run(g, ChColor, duration, ease, t => g.color = UnityEngine.Color.LerpUnclamped(from, to, t));
        }

        /// <summary>Squash-and-stretch punch that always settles back to the given rest scale.</summary>
        public static void Punch(Transform tr, float amount = .18f, float duration = .32f, float rest = 1)
        {
            if (tr == null) return;
            Run(tr, ChScale, duration, Ease.Linear, t =>
            {
                float decay = 1 - t;
                float wave = Mathf.Sin(t * Mathf.PI * 3) * amount * decay;
                tr.localScale = new Vector3(rest + wave, rest - wave * .6f, 1);
            }, () => { if (tr != null) tr.localScale = Vector3.one * rest; });
        }

        /// <summary>Horizontal shake ("no") around the current anchored position.</summary>
        public static void Shake(RectTransform rt, float amplitude = 12, float duration = .35f)
        {
            if (rt == null) return;
            var origin = rt.anchoredPosition;
            Run(rt, ChShake, duration, Ease.Linear, t =>
            {
                float d = (1 - t) * amplitude;
                rt.anchoredPosition = origin + new Vector2(Mathf.Sin(t * Mathf.PI * 7) * d, 0);
            }, () => { if (rt != null) rt.anchoredPosition = origin; });
        }

        /// <summary>Slow looping breathing pulse; stops when the owner is destroyed or Kill is called.</summary>
        public static void Pulse(Transform tr, float amount = .05f, float period = 1.1f)
        {
            if (tr == null || Instant) return;
            void Loop()
            {
                if (tr == null) return;
                Run(tr, ChScale, period, Ease.Linear, t => tr.localScale = Vector3.one * (1 + Mathf.Sin(t * Mathf.PI * 2) * amount), Loop);
            }
            Loop();
        }
    }
}
