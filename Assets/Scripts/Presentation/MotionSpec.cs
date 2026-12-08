using UnityEngine;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// Dear Threads motion style guide in code (lecture "Thiết kế UI động", part 1, slides 88-93): one easing palette,
    /// one timing baseline and named animations. Every screen transition reads its numbers from here, so things that do
    /// the same job always move the same way.
    ///
    /// Brand voice "cosy, playful, handmade" → mostly soft Ease-Out entrances, quick Ease-In exits, and the bouncy
    /// Back curve only for the one thing the player should press next (easing contrast, part 1 slide 46).
    /// </summary>
    public static class MotionSpec
    {
        // ---- Timing baseline (seconds). Most UI motion sits in 200-500 ms (part 1 slide 31).
        public const float Tap = .10f;      // press feedback: under 100 ms reads as instant
        public const float Exit = .16f;     // leaving content is quicker than arriving content
        public const float Fade = .22f;     // background cross-fade
        public const float Enter = .30f;    // a content group arriving
        public const float Accent = .38f;   // the focal call-to-action (bounce needs a bit longer to read)
        public const float Stagger = .035f; // offset between items in one group (overlapping action)
        public const float WipeIn = .22f;   // one quilt patch landing
        public const float WipeOut = .20f;  // one quilt patch lifting
        public const float WipeSpread = .14f; // how long the wave takes to cross the screen

        // ---- Easing palette
        public const Ease EnterEase = Ease.OutCubic;  // slow out: arrive and settle
        public const Ease ExitEase = Ease.InCubic;    // slow in: gather speed and leave
        public const Ease AccentEase = Ease.OutBack;  // overshoot: only for the focal button and landing patches
        public const Ease LiftEase = Ease.InBack;     // anticipation: a small pull back before lifting away

        // ---- Distances (design px)
        public const float Drift = 48;      // content slides in from this far, in the direction of travel
        public const float EdgeDrift = 40;  // header from above, footer from below, side items from their side
        public const float ContentScale = .94f; // "pop from ~60-90%" = calm pop-up (part 2 slide 41)
        public const float AccentScale = .6f;   // the focal button pops from 60%
    }

    /// <summary>
    /// A gentle idle bob with squash and stretch: rises, hangs, lands with a little squash. Runs on its own clock, so it
    /// keeps going no matter what other tweens do to the parent (used by Mai's "you are here" sticker on the map).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Bobber : MonoBehaviour
    {
        public float height = 10;   // design px
        public float period = 1.2f; // seconds (CSS @keyframes hop 1.2s ease-in-out infinite)
        public float squash = .06f;
        RectTransform rt; Vector2 home; bool homed; float t0;

        void OnEnable() { rt = (RectTransform)transform; if (!homed) { home = rt.anchoredPosition; homed = true; } t0 = Time.unscaledTime; }

        void LateUpdate()
        {
            if (Tw.Instant) { rt.anchoredPosition = home; rt.localScale = Vector3.one; return; }
            float k = ((Time.unscaledTime - t0) / period) % 1f;
            float up = (1 - Mathf.Cos(k * Mathf.PI * 2)) / 2;           // ease-in-out up and down
            float land = Mathf.Clamp01(1 - Mathf.Abs(k - .0f) * 8) + Mathf.Clamp01(1 - Mathf.Abs(k - 1f) * 8); // near the bottom
            rt.anchoredPosition = home + new Vector2(0, height * up);
            rt.localScale = new Vector3(1 + squash * land, 1 - squash * land + squash * .5f * up, 1);
        }

        void OnDisable() { if (rt != null && homed) { rt.anchoredPosition = home; rt.localScale = Vector3.one; } }
    }

    // Endless, seamless drift of a tiled Image: moves one tile up-right every seconds and wraps by exactly
    // one tile. The Image must be built at least one tile larger to the left and below than the area it covers.
    [DisallowMultipleComponent]
    public sealed class TileDrift : MonoBehaviour
    {
        public float seconds = 18;
        UnityEngine.UI.Image im; Vector2 home, tile; float t; bool ready;

        void LateUpdate()
        {
            if (Tw.Instant) return;
            if (!ready)
            {
                im = GetComponent<UnityEngine.UI.Image>(); if (im == null || im.sprite == null) return;
                float ppu = Mathf.Max(.0001f, im.pixelsPerUnit * im.pixelsPerUnitMultiplier);
                tile = im.sprite.rect.size / ppu; home = im.rectTransform.anchoredPosition; ready = true;
            }
            t = (t + Time.unscaledDeltaTime / Mathf.Max(.1f, seconds)) % 1f;
            im.rectTransform.anchoredPosition = home + new Vector2(tile.x * t, tile.y * t);
        }
    }
}
