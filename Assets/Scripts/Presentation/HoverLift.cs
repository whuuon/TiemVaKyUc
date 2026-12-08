using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// Soft hover/press feel for the big hub panels (CSS: .pan:hover{transform: translateY(-5px) scale(1.02)}; transition .15s).
    /// Instead of firing a fixed-length tween on every enter/exit (which snaps when the pointer flickers across an
    /// edge), the panel follows a small spring towards its target every frame, so it eases in, eases out and can be
    /// interrupted at any moment without a jump. It only writes the transform while it is moving.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HoverLift : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float lift = 6;        // design px raised on hover
        public float grow = .02f;     // extra scale on hover
        public float press = .05f;    // squash under the finger
        Selectable selectable;
        RectTransform rt;
        Vector2 home; Vector3 restScale; bool homed;
        bool hover, down, moving;
        float h, hv, p, pv;           // spring values + velocities

        // How hovered the panel is right now (0 = resting, 1 = fully lifted), following the same spring.
        public float Amount => Mathf.Max(0, h);

        void Awake() { rt = (RectTransform)transform; selectable = GetComponent<Selectable>(); }
        bool Active => selectable == null || selectable.IsInteractable();

        void Home()
        {
            if (homed && moving) return;
            // Rest scale is always 1: the page's pop-in tween may still be scaling the panel when the pointer arrives.
            home = rt.anchoredPosition; restScale = Vector3.one; homed = true;
        }

        public void OnPointerEnter(PointerEventData e) { if (!Active) return; Home(); hover = true; moving = true; }
        public void OnPointerExit(PointerEventData e) { hover = false; down = false; moving = homed; }
        public void OnPointerDown(PointerEventData e) { if (!Active) return; Home(); down = true; moving = true; }
        public void OnPointerUp(PointerEventData e) { down = false; moving = homed; }

        static void Spring(ref float x, ref float v, float target, float dt, float stiffness, float damping)
        {
            v += (target - x) * stiffness * dt;
            v *= Mathf.Exp(-damping * dt);
            x += v * dt;
        }

        void LateUpdate()
        {
            if (!moving || !homed) return;
            if (Tw.Instant) { h = hover ? 1 : 0; p = down ? 1 : 0; hv = pv = 0; }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1 / 30f);
            // slightly under-damped: a gentle overshoot on release, no jitter
            Spring(ref h, ref hv, hover ? 1 : 0, dt, 260, 20);
            Spring(ref p, ref pv, down ? 1 : 0, dt, 700, 28);
            rt.anchoredPosition = home + new Vector2(0, lift * h - lift * .5f * p);
            float s = 1 + grow * h - press * p;
            rt.localScale = new Vector3(restScale.x * s * (1 + press * .4f * p), restScale.y * s * (1 - press * .3f * p), restScale.z);
            if (!hover && !down && Mathf.Abs(h) < .001f && Mathf.Abs(hv) < .01f && Mathf.Abs(p) < .001f && Mathf.Abs(pv) < .01f)
            {
                h = hv = p = pv = 0; rt.anchoredPosition = home; rt.localScale = restScale; moving = false;
            }
        }

        void OnDisable()
        {
            if (!homed || rt == null) return;
            rt.anchoredPosition = home; rt.localScale = restScale; h = hv = p = pv = 0; moving = false; hover = down = false;
        }
    }

    // The pattern behind a hub panel's character (dots, stripes, gingham, sunburst) rests while the panel is idle and
    // drifts in one direction while the pointer is over it, speeding up and slowing down on the panel's hover spring
    // (slow in / slow out), so the background comes alive together with the lift instead of starting or stopping dead.
    // Secondary action: it supports the main motion (the panel rising) and never competes with it.
    [DisallowMultipleComponent]
    public sealed class PanelDrift : MonoBehaviour
    {
        public Image pattern;              // tiled pattern, built with a margin of at least one tile on every side
        public RectTransform spinner;      // or: something that turns (sunburst rays)
        public float speed = 36;           // design px per second at full hover, along the diagonal
        public float spin = 40;            // degrees per second at full hover
        HoverLift lift; Vector2 home, tile; float along; bool ready;

        void Awake() { lift = GetComponent<HoverLift>(); }

        void LateUpdate()
        {
            if (lift == null || Tw.Instant) return;
            float a = lift.Amount; if (a <= .001f) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1 / 30f);
            if (pattern != null)
            {
                if (!ready)
                {
                    var sp = pattern.sprite; float ppu = Mathf.Max(.0001f, pattern.pixelsPerUnit * pattern.pixelsPerUnitMultiplier);
                    tile = sp != null ? sp.rect.size / ppu : new Vector2(60, 60);
                    home = pattern.rectTransform.anchoredPosition; ready = true;
                }
                along += speed * a * dt;
                // Move up-right and wrap by exactly one tile, so the loop is seamless.
                float d = along / 1.4142f;
                pattern.rectTransform.anchoredPosition = home + new Vector2(tile.x > 0 ? d % tile.x : 0, tile.y > 0 ? d % tile.y : 0);
            }
            if (spinner != null) spinner.localRotation = Quaternion.Euler(0, 0, spinner.localEulerAngles.z - spin * a * dt);
        }
    }
}
