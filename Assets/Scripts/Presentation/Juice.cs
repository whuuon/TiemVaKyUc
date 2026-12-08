using UnityEngine;
using UnityEngine.UI;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// Small reusable motions that make the Candy UI feel alive: breathing characters, hops, nudges, wobbles and
    /// floating motes. Every helper is a no-op under Gentle motion (Tw.Instant), and loops stop when their owner dies.
    /// Breathing works on the rect size (pivot at the feet), so it never fights scale tweens such as Punch or pop-ins.
    /// </summary>
    public static class Juice
    {
        public const int ChIdle = 11, ChHop = 12, ChNudge = 13, ChSway = 14;

        /// <summary>Move the pivot without moving the picture.</summary>
        public static void Repivot(RectTransform rt, Vector2 pivot)
        {
            var delta = pivot - rt.pivot;
            rt.pivot = pivot;
            rt.anchoredPosition += new Vector2(delta.x * rt.sizeDelta.x * Mathf.Sign(rt.localScale.x), delta.y * rt.sizeDelta.y);
        }

        /// <summary>Idle breathing squash: a little taller, a little thinner, from the feet up.</summary>
        public static void Breathe(RectTransform rt, float amount = .018f, float period = 2.8f)
        {
            if (rt == null || Tw.Instant) return;
            Repivot(rt, new Vector2(.5f, 0));
            var size = rt.sizeDelta; float phase = Random.Range(0f, 1f);
            void Loop()
            {
                if (rt == null || Tw.Instant) return;
                Tw.Run(rt, ChIdle, period, Ease.Linear, k =>
                {
                    float s = Mathf.Sin((k + phase) * Mathf.PI * 2);
                    rt.sizeDelta = new Vector2(size.x * (1 - s * amount * .6f), size.y * (1 + s * amount));
                }, Loop);
            }
            Loop();
        }

        /// <summary>A happy jump: up with a stretch, down with a squash (position only, so it stacks with breathing).</summary>
        public static void Hop(RectTransform rt, float height = 22, int times = 1, float duration = .42f)
        {
            if (rt == null || Tw.Instant) return;
            var home = rt.GetComponent<JuiceHome>();
            if (home == null) { home = rt.gameObject.AddComponent<JuiceHome>(); home.home = rt.anchoredPosition; }
            var start = home.home;
            Tw.Run(rt, ChHop, duration * times, Ease.Linear, k =>
            {
                float t = k * times % 1f;
                rt.anchoredPosition = start + new Vector2(0, Mathf.Sin(t * Mathf.PI) * height);
            }, () => { if (rt != null) rt.anchoredPosition = start; });
        }

        /// <summary>"Press me!" — every few seconds the button wiggles and swells a touch.</summary>
        public static void Nudge(Transform t, float every = 3.6f, float angle = 5)
        {
            if (t == null || Tw.Instant) return;
            var rest = t.localRotation.eulerAngles.z;
            void Wiggle()
            {
                if (t == null || Tw.Instant) return;
                Tw.Run(t, ChNudge, .55f, Ease.Linear, k =>
                    t.localRotation = Quaternion.Euler(0, 0, rest + Mathf.Sin(k * Mathf.PI * 5) * angle * (1 - k)),
                    () => Tw.Delay(t, every, Wiggle));
            }
            Tw.Delay(t, every * .5f, Wiggle);
        }

        /// <summary>
        /// Floating speech card: it bobs up and down and swings a little from side to side, forever (CSS @keyframes bob
        /// translateY(-6px) 2.4s, plus a gentle swing). The rest position is re-read every cycle, so a re-layout never drifts.
        /// </summary>
        public static void Sway(RectTransform rt, float angle = 2.2f, float lift = 7.5f, float period = 2.6f)
        {
            if (rt == null || Tw.Instant) return;
            void Loop()
            {
                if (rt == null || Tw.Instant) return;
                var home = rt.anchoredPosition;
                Tw.Run(rt, ChSway, period, Ease.Linear, k =>
                {
                    float a = k * Mathf.PI * 2;
                    rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(a) * angle);
                    rt.anchoredPosition = home + new Vector2(0, lift * (1 - Mathf.Cos(a)) / 2);
                }, () => { if (rt == null) return; rt.anchoredPosition = home; rt.localRotation = Quaternion.identity; Loop(); });
            }
            Loop();
        }

        /// <summary>A quick decaying twist (a spool spinning on its axle, a card being flicked).</summary>
        public static void Wobble(Transform t, float angle = 14, float duration = .45f)
        {
            if (t == null || Tw.Instant) return;
            var rest = t.GetComponent<JuiceTilt>(); // remember the resting tilt so repeated wobbles never drift
            if (rest == null) { rest = t.gameObject.AddComponent<JuiceTilt>(); rest.z = t.localRotation.eulerAngles.z; }
            float z = rest.z;
            Tw.Run(t, Tw.ChRotate, duration, Ease.Linear, k =>
                t.localRotation = Quaternion.Euler(0, 0, z + Mathf.Sin(k * Mathf.PI * 4) * angle * (1 - k)),
                () => { if (t != null) t.localRotation = Quaternion.Euler(0, 0, z); });
        }

        /// <summary>Soft sparkles drifting up through an area (design pixels, top-left origin), forever.</summary>
        public static void Motes(RectTransform parent, Rect area, int count, Color color)
        {
            if (parent == null || Tw.Instant) return;
            var layer = UIFactory.Rect(parent, "Ambient sparkles", 0, 0, 1600, 900);
            for (int i = 0; i < count; i++)
            {
                float size = Random.Range(8f, 16f);
                var mote = GckArt.Image(layer, "Candy/items/star", 0, 0, size, size, true);
                mote.color = new Color(color.r, color.g, color.b, 0); mote.name = "Mote";
                var rt = mote.rectTransform;
                void Drift()
                {
                    if (rt == null || Tw.Instant) return;
                    var from = new Vector2(Random.Range(area.xMin, area.xMax), -Random.Range(area.yMin + area.height * .4f, area.yMax));
                    float rise = Random.Range(120f, 260f), sway = Random.Range(10f, 30f), life = Random.Range(4f, 7f), spin = Random.Range(-90f, 90f);
                    Tw.Run(rt, Tw.ChMove, life, Ease.Linear, k =>
                    {
                        rt.anchoredPosition = from + new Vector2(Mathf.Sin(k * 6) * sway, rise * k);
                        rt.localRotation = Quaternion.Euler(0, 0, spin * k);
                        float a = Mathf.Sin(k * Mathf.PI) * color.a;
                        mote.color = new Color(color.r, color.g, color.b, a);
                    }, Drift, Random.Range(0f, 3f));
                }
                Drift();
            }
        }
    }

    /// <summary>Remembers where a hopping element rests, so overlapping hops always land in the same place.</summary>
    public sealed class JuiceHome : MonoBehaviour { public Vector2 home; }
    public sealed class JuiceTilt : MonoBehaviour { public float z; }
}
