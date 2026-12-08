using UnityEngine;
using UnityEngine.UI;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// "Done" state from the Candy Quilt demo, shared by Daily (login gifts, today's patches), Awards and Letters:
    /// the card turns lilac-grey with a grey rim and drop, its content fades (grayscale + opacity .45) and a round
    /// teal stamp with a check mark lands on top of it.
    /// </summary>
    public sealed partial class GckGameApp
    {
        static readonly Color DoneFace = Hex("#E9E6F2"), DoneRim = Hex("#9C98B8"), StampTeal = Hex("#2EC4B6"), StampInk = Hex("#178F84");
        const float DoneFadeAmount = .45f;
        static Material doneFadeMat;

        /// <summary>UI material for faded content (Resources/Gck/Shaders/UIDoneFade). Null if the shader is missing.</summary>
        static Material DoneFadeMaterial
        {
            get
            {
                if (doneFadeMat != null) return doneFadeMat;
                var sh = Resources.Load<Shader>("Gck/Shaders/UIDoneFade");
                if (sh == null) { Debug.LogWarning("Done fade shader missing: falling back to flat fading."); return null; }
                doneFadeMat = new Material(sh) { name = "UI Done Fade" };
                doneFadeMat.SetColor("_Face", DoneFace); doneFadeMat.SetFloat("_Amount", DoneFadeAmount);
                return doneFadeMat;
            }
        }

        /// <summary>Tile in the done look (CSS: background #E9E6F2, border and drop #9C98B8). Children start inside the rim.</summary>
        Image DoneTile(Transform p, string name, float x, float y, float w, float h, float r = 20, float drop = 4, float bw = 4)
        {
            if (drop > 0) RoundRect(p, name + " drop", x, y + drop, w, h, DoneRim, r).raycastTarget = false;
            return Pill(p, name, x, y, w, h, DoneFace, DoneRim, r, bw);
        }

        /// <summary>Recolour an existing Pill/Tile card to the done look (face, rim and its drop, if it has one).</summary>
        static void DoneRecolor(Image card)
        {
            card.color = DoneRim;
            var face = card.transform.Find("Fill"); if (face != null) face.GetComponent<Image>().color = DoneFace;
            var drop = card.transform.parent != null ? card.transform.parent.Find(card.name + " drop") : null;
            if (drop != null) drop.GetComponent<Image>().color = DoneRim;
        }

        /// <summary>Fade everything drawn inside a done card (CSS filter: grayscale(1) opacity(.45)); the face and any stamp stay as they are.</summary>
        static void DoneFade(Image card)
        {
            var mat = DoneFadeMaterial;
            var face = card.transform.Find("Fill");
            foreach (var g in card.GetComponentsInChildren<Graphic>(true))
            {
                if (g == card || (face != null && g.transform == face) || InStamp(g.transform, card.transform)) continue;
                if (mat != null) g.material = mat;
                else
                {
                    var c = g.color; float l = c.r * .2126f + c.g * .7152f + c.b * .0722f;
                    var o = Color.Lerp(DoneFace, new Color(l, l, l), DoneFadeAmount); o.a = c.a; g.color = o;
                }
            }
        }
        static bool InStamp(Transform t, Transform stop)
        {
            for (; t != null && t != stop; t = t.parent) if (t.name == "Done stamp") return true;
            return false;
        }

        /// <summary>3 px line through a left-aligned label at mid height (demo: text-decoration line-through), demo pixels.</summary>
        void Strike(Transform p, Text label, float x, float y, float w, float h)
        {
            // Measure at scale 1 so the result is in design px whatever the canvas scale is.
            // Best Fit often shrinks Baloo (tall line box), so first find the size it really draws at.
            var gen = new TextGenerator();
            var set = label.GetGenerationSettings(label.rectTransform.rect.size); set.scaleFactor = 1;
            if (set.resizeTextForBestFit) { gen.Populate(label.text, set); if (gen.fontSizeUsedForBestFit > 0) set.fontSize = gen.fontSizeUsedForBestFit; }
            set.resizeTextForBestFit = false; set.horizontalOverflow = HorizontalWrapMode.Overflow;
            float tw = Mathf.Min(w, gen.GetPreferredWidth(label.text, set) / K + 2);
            RoundRect(p, "Strike", x - 1, y + h / 2 - 1.5f, tw, 3, label.color).raycastTarget = false;
        }

        /// <summary>
        /// Round teal stamp (demo .stamp): white disc, 4 px teal rim, 3 px white gap and a 2 px teal inner ring, a soft drop
        /// 4 px down, a teal check mark and an optional word under it. Rotated rotationDeg (CSS sense), never catches clicks,
        /// and lands with "stampIn" (.45 s: scale 1.8 → .92 at 60 % → 1, alpha 0 → 1) unless motion is instant.
        /// </summary>
        RectTransform DoneStamp(Transform parent, float x, float y, float d, string word, float rotationDeg = -14)
        {
            var holder = R(parent, "Done stamp", x, y, d, d, rotationDeg);
            RoundRect(holder, "Stamp shadow", 0, 4, d, d, new Color(30 / 255f, 27 / 255f, 75 / 255f, .35f));
            // 94 % white over the card face is indistinguishable from white, and an opaque face keeps the drop from showing through.
            Pill(holder, "Stamp", 0, 0, d, d, new Color(1, 1, 1, 1), StampTeal, -1, 4);
            RoundRect(holder, "Inner ring", 7, 7, d - 14, d - 14, StampTeal);
            RoundRect(holder, "Inner face", 9, 9, d - 18, d - 18, Color.white);

            bool hasWord = !string.IsNullOrEmpty(word);
            float b = hasWord ? d * .36f : d * .5f;                           // the check's 24 × 24 box
            float bx = (d - b) / 2, by = hasWord ? d * .5f - b * .74f : (d - b) / 2 + b * .02f;
            // Check path 4,12.5 → 9,17.5 → 20,6.5 (stroke 3.8, round caps) as two pill bars meeting at the corner.
            Vector2 P(float px, float py) => new Vector2(bx + px * b / 24f, by + py * b / 24f);
            float st = 3.8f * b / 24f;
            CheckBar(holder, P(4, 12.5f), P(9, 17.5f), st);
            CheckBar(holder, P(9, 17.5f), P(20, 6.5f), st);
            if (hasWord)
            {
                float f = Mathf.Clamp(d * .16f, 9, 16);
                var t = T(holder, word, d * .08f, d * .5f + b * .1f, d * .84f, f * 1.25f, f, StampInk, TextAnchor.MiddleCenter);
                t.name = "Stamp word";
            }
            foreach (var g in holder.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            holder.SetAsLastSibling();
            StampIn(holder);
            return holder;
        }

        /// <summary>One stroke of the check: a fully round bar from a to b (demo px, y down), caps included.</summary>
        void CheckBar(Transform p, Vector2 a, Vector2 b, float stroke)
        {
            Vector2 mid = (a + b) / 2, dv = b - a; float len = dv.magnitude + stroke;
            var bar = RoundRect(p, "Check", mid.x - len / 2, mid.y - stroke / 2, len, stroke, StampInk);
            bar.rectTransform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(dv.y, dv.x) * Mathf.Rad2Deg);
        }

        static void StampIn(RectTransform holder)
        {
            if (Tw.Instant) return;
            var cg = holder.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0; cg.blocksRaycasts = false; cg.interactable = false;
            holder.localScale = Vector3.one * 1.8f;
            Tw.Run(holder, Tw.ChScale, .45f, Ease.Linear, t =>
            {
                float sc = t < .6f
                    ? Mathf.LerpUnclamped(1.8f, .92f, Tw.Evaluate(Ease.OutCubic, t / .6f))
                    : Mathf.LerpUnclamped(.92f, 1f, Tw.Evaluate(MotionSpec.AccentEase, (t - .6f) / .4f));
                holder.localScale = Vector3.one * sc;
                cg.alpha = Mathf.Clamp01(t / .6f);
            }, () => { if (holder != null) holder.localScale = Vector3.one; if (cg != null) cg.alpha = 1; });
        }
    }
}
