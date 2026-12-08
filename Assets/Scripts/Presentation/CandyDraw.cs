using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using U = MemoryShop.Presentation.UIFactory;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// Candy Quilt shapes drawn in code, in design pixels (1600 × 900, top-left origin). Every sprite here is generated
    /// with mipmaps and a soft one-texel rim, so outlines stay smooth when they are scaled down, rotated or skewed
    /// (the plain white quad Unity uses by default has hard edges that turn into stair steps as soon as it tilts).
    /// </summary>
    public static class CandyDraw
    {
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        public static readonly Color Ink = Hex("#1E1B4B");

        static Sprite disc, soft, burst;

        /// <summary>Anti-aliased 64 px disc whose 9-slice border is its radius: sliced, it draws exact circles and pill ends.</summary>
        public static Sprite Disc
        {
            get
            {
                if (disc != null) return disc;
                const int n = 64; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Candy disc" }; // no mipmaps (Android rims)
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float dx = x + .5f - 32, dy = y + .5f - 32;
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(31.5f - Mathf.Sqrt(dx * dx + dy * dy))));
                }
                tex.Apply(false);
                return disc = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(31.5f, 31.5f, 31.5f, 31.5f));
            }
        }

        /// <summary>White square with a transparent rim. Sliced with <see cref="SoftEdge"/>, a plain block gets a ~1 px
        /// anti-aliased edge: use it for anything that is rotated (seams, cells and swatches on tilted cards).</summary>
        public static Sprite Soft
        {
            get
            {
                if (soft != null) return soft;
                const int n = 8; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Candy soft" };
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                    tex.SetPixel(x, y, new Color(1, 1, 1, x == 0 || y == 0 || x == n - 1 || y == n - 1 ? 0 : 1));
                tex.Apply(false);
                return soft = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(2, 2, 2, 2));
            }
        }

        /// <summary>Give a plain block soft, anti-aliased edges (about one design pixel wide).</summary>
        public static Image SoftEdge(Image im)
        {
            if (im == null) return null;
            im.sprite = Soft; im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1.6f;
            return im;
        }

        /// <summary>Sunburst rays (20 rays, CSS repeating-conic-gradient 0 9deg / 18deg) that fade out towards the rim.</summary>
        public static Sprite Sunburst
        {
            get
            {
                if (burst != null) return burst;
                const int n = 512; var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = "Candy sunburst" };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float dx = x + .5f - n / 2f, dy = y + .5f - n / 2f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = (Mathf.Atan2(dy, dx) * Mathf.Rad2Deg + 360) % 18f; // 0..18, ray covers 0..9
                    float edge = Mathf.Min(ang, 9 - ang); // degrees inside the ray (negative = outside)
                    if (ang > 9) edge = -Mathf.Min(ang - 9, 18 - ang);
                    float pxEdge = edge * Mathf.Deg2Rad * Mathf.Max(d, 1); // distance to the ray edge in pixels
                    float ray = Mathf.Clamp01(pxEdge + .5f);
                    float r = d / (n / 2f * 1.4142f); // CSS "circle" = farthest corner
                    float mask = 1 - Mathf.Clamp01((r - .30f) / (.68f - .30f));
                    px[y * n + x] = new Color(1, 1, 1, ray * mask);
                }
                tex.SetPixels32(px); tex.Apply(true);
                return burst = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100);
            }
        }

        static readonly System.Collections.Generic.Dictionary<int, Sprite> rings = new System.Collections.Generic.Dictionary<int, Sprite>();
        /// <summary>Anti-aliased hollow ring (inner radius = inner × outer radius). Drawn over masked portraits it hides
        /// the hard stencil edge, so round faces get a clean outline.</summary>
        public static Sprite Ring(float inner)
        {
            int key = Mathf.RoundToInt(Mathf.Clamp01(inner) * 200);
            if (rings.TryGetValue(key, out var sp) && sp != null) return sp;
            const int n = 256; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Candy ring" };
            float ro = n / 2f - 1, ri = ro * key / 200f;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = x + .5f - n / 2f, dy = y + .5f - n / 2f, d = Mathf.Sqrt(dx * dx + dy * dy);
                px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(ro - d + .5f) * Mathf.Clamp01(d - ri + .5f));
            }
            tex.SetPixels32(px); tex.Apply(false);
            return rings[key] = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100);
        }

        /// <summary>
        /// Round portrait in design px: coloured disc, the picture clipped to it, and an anti-aliased ink ring on top.
        /// zoom/top place the picture inside the circle (1 = picture width equals the circle).
        /// </summary>
        /// <summary>
        /// THE round character face (design px), used everywhere a face sits in a circle. Layers: fill disc → circular
        /// mask holding the art → one navy ring drawn ON TOP, so the outline is always clean and above the art and nothing
        /// shows outside it. The art is framed by kind, so its own frame never doubles ours:
        ///  • stickers/avatar_* are finished round portraits with their own disc and navy ring: zoomed so that ring falls
        ///    outside the mask (hidden) and only our ring remains;
        ///  • other stickers/face_* are cut-out busts with a white sticker outline: zoomed and lifted so the face is
        ///    centred and the outline, bun and shoulders are clipped by the circle;
        ///  • poses/* are full bodies: zoomed onto the head.
        /// (zoom / top are kept for old call sites and no longer used.)
        /// </summary>
        public static RectTransform Portrait(Transform p, string name, string picture, float x, float y, float size, float ring, Color bg, float zoom = 1.1f, float top = 0)
        {
            var root = U.Rect(p, name, x, y, size, size);
            // The mask disc reaches 1 px under the ring on every side, so the clip edge is always hidden by the ring.
            float inner = size - 2 * ring + 2, o = ring - 1;
            var disc = RoundRect(root, "Disc", o, o, inner, inner, bg); disc.raycastTarget = false;
            disc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var sp = string.IsNullOrEmpty(picture) ? null : GckArt.Load(picture);
            if (sp != null)
            {
                float aspect = sp.rect.height / sp.rect.width, w, h, px, py;
                string file = picture.Substring(picture.LastIndexOf('/') + 1);
                if (file.StartsWith("avatar_"))
                {   // own disc ≈ 86 % of the image inside its ring: scale that disc to our mask, centred
                    w = inner / .84f; h = w * aspect; px = (inner - w) / 2; py = (inner - h) / 2;
                }
                else if (picture.Contains("/poses/"))
                {   // full body: the head (about 13 % down the image) in the middle of the circle
                    w = inner * 2.3f; h = w * aspect; px = (inner - w) / 2; py = inner * .5f - h * .14f;
                }
                else
                {   // bust sticker: face (about 42 % down) centred, outline/bun/shoulders clipped
                    w = inner * 1.38f; h = w * aspect; px = (inner - w) / 2; py = inner * .5f - h * .43f;
                }
                var im = GckArt.Image(disc.transform, picture, 0, 0, 10, 10, false); im.raycastTarget = false; im.name = "Picture";
                var rt = im.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
                rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = new Vector2(px, -py);
            }
            var edge = U.Panel(root, "Ring", 0, 0, size, size, Ink, false); edge.sprite = Ring(1 - 2 * ring / size); edge.type = Image.Type.Simple; edge.raycastTarget = false;
            edge.transform.SetAsLastSibling();
            return root;
        }

        /// <summary>radius &lt; 0: fully round (disc / pill). Otherwise a rounded rect with that corner radius (design px).</summary>
        public static void Shape(Image im, float radius, float half)
        {
            im.type = Image.Type.Sliced;
            if (radius < 0 || radius >= half - .5f) { im.sprite = Disc; im.pixelsPerUnitMultiplier = Mathf.Max(.02f, 31.5f / Mathf.Max(.5f, half)); }
            else { im.sprite = U.Rounded; im.pixelsPerUnitMultiplier = Mathf.Max(.05f, 14f / Mathf.Max(.5f, radius)); }
        }

        /// <summary>Rounded flat rect in design px (r &lt; 0 = fully round).</summary>
        public static Image RoundRect(Transform p, string name, float x, float y, float w, float h, Color c, float r = -1)
        {
            var im = U.Panel(p, name, x, y, w, h, c, false);
            Shape(im, r, Mathf.Min(w, h) / 2);
            return im;
        }

        /// <summary>Box with a border (CSS border bw). Children of the returned image are laid out from its outer corner.</summary>
        /// <summary>Result of <see cref="FaceBubble"/> (all design px, relative to the bubble's top-left).</summary>
        public struct FaceBubbleLayout
        {
            public RectTransform root; public Image bubble; public RectTransform face;
            public float height, textX, textY, textW, textH;
        }

        /// <summary>
        /// The one layout for every speech bubble with a character face (coach, tips, spotlights, shop coach): cream bubble,
        /// navy outline bw and drop, the round portrait (cream disc + navy ring) fully INSIDE with 12 demo px (15 design px)
        /// of padding on every side and vertically centred, and the text column 14 demo px (17.5) after it. The bubble
        /// grows to fit the portrait or the text, whichever is taller, so the portrait never touches the outline.
        /// The portrait is created after the fill, so it draws above it and nothing of the outline crosses it.
        /// </summary>
        public static FaceBubbleLayout FaceBubble(Transform parent, string name, float x, float y, float w, float contentH,
            string face, float portrait, float bw = 6.25f, float drop = 6.25f, float radius = 27.5f, float zoom = 1.05f)
        {
            const float pad = 15f, gap = 17.5f;
            float inset = bw + pad;
            float h = Mathf.Max(contentH, portrait) + 2 * inset;
            var root = U.Rect(parent, name, x, y, w, h + drop);
            RoundRect(root, name + " drop", 0, drop, w, h, Ink, radius).raycastTarget = false;
            var bubble = Pill(root, name, 0, 0, w, h, Hex("#FFF6E3"), Ink, radius, bw);
            var pic = Portrait(bubble.transform, "Face", face, inset, (h - portrait) / 2, portrait, Mathf.Max(3f, portrait * .05f), Hex("#FFF6E3"), zoom, .04f);
            // Anchor the face to the bubble's LEFT-MIDDLE (child of the bubble rect): it stays inside with `inset` padding
            // whatever moves or resizes the bubble (screen clamp, spotlight clearance, entrance tweens, hops).
            pic.anchorMin = pic.anchorMax = new Vector2(0, .5f); pic.pivot = new Vector2(0, .5f);
            pic.sizeDelta = new Vector2(portrait, portrait); pic.anchoredPosition = new Vector2(inset, 0);
            pic.SetAsLastSibling(); // above the bubble's fill; the outline is the bubble's own image, drawn underneath
            foreach (var g in pic.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            float tx = inset + portrait + gap;
            return new FaceBubbleLayout
            {
                root = root, bubble = bubble, face = pic, height = h,
                textX = tx, textY = inset + (Mathf.Max(contentH, portrait) - contentH) / 2, textW = w - tx - inset, textH = contentH,
            };
        }

        /// <summary>A framed thing on screen a bubble must not cross (design px). ring = elliptical hoop: only its band counts.</summary>
        public struct Obstacle { public Rect r; public bool ring; public float weight; }

        /// <summary>
        /// Framed UI currently on the stage (design px), from the page's direct children: buttons, panels, cards, the
        /// shelf, the hoop (as an elliptical band), the board. Full-screen layers, empty labels, hidden objects and the
        /// given transforms (the bubble's own layer, the spotlight target) are left out.
        /// </summary>
        public static List<Obstacle> Obstacles(RectTransform page, params Transform[] ignore)
        {
            var list = new List<Obstacle>();
            if (page == null) return list;
            foreach (Transform t in page)
            {
                if (!(t is RectTransform rt) || !t.gameObject.activeInHierarchy || System.Array.IndexOf(ignore, t) >= 0) continue;
                var r = StageRect(page, rt);
                if (r.width >= 1500 && r.height >= 800) continue;                  // backdrops and full-screen layers
                if (r.width < 4 || r.height < 4) continue;
                var text = t.GetComponent<Text>();
                if (text != null && t.childCount == 0 && string.IsNullOrEmpty(text.text)) continue;
                if (t.GetComponentInChildren<Graphic>() == null) continue;           // empty containers
                bool hoop = t.name == "Embroidery hoop";
                // 12 px breathing room around framed things (no bubble hugging a panel edge); the big dimmed hoop ring
                // is the cheapest thing to overlap, the board (where the player sews) the most expensive.
                if (!hoop) r = new Rect(r.x - 12, r.y - 12, r.width + 24, r.height + 24);
                list.Add(new Obstacle { r = r, ring = hoop, weight = hoop ? .6f : t.name == "Board input" ? 3 : 1 });
                // Big panels (sheets, cards with content): their framed children count too, so a bubble placed inside
                // a panel still keeps off the cards and buttons in it.
                if (!hoop && r.width * r.height > 160000) AddChildren(page, t, ignore, list, 0);
            }
            return list;
        }

        static void AddChildren(RectTransform page, Transform parent, Transform[] ignore, List<Obstacle> list, int depth)
        {
            foreach (Transform t in parent)
            {
                if (!(t is RectTransform rt) || !t.gameObject.activeInHierarchy || System.Array.IndexOf(ignore, t) >= 0) continue;
                if (t.GetComponent<Graphic>() == null)
                {
                    if (depth < 2) AddChildren(page, t, ignore, list, depth + 1); // plain holders (masks, rows)
                    continue;
                }
                var r = StageRect(page, rt);
                if (r.width < 24 || r.height < 24 || r.width >= 1200) continue;     // tiny bits and the panel's own fill
                var text = t.GetComponent<Text>();
                if (text != null && string.IsNullOrEmpty(text.text)) continue;
                list.Add(new Obstacle { r = new Rect(r.x - 8, r.y - 8, r.width + 16, r.height + 16), weight = 1 });
            }
        }

        /// <summary>A RectTransform's box on the 1600 × 900 stage, top-left origin, design px.</summary>
        public static Rect StageRect(RectTransform page, RectTransform rt)
        {
            var c = new Vector3[4]; rt.GetWorldCorners(c);
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            var pr = page.rect;
            foreach (var w in c)
            {
                var l = page.InverseTransformPoint(w);
                float x = l.x - pr.xMin, y = pr.yMax - l.y;
                x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y);
            }
            return new Rect(x0, y0, x1 - x0, y1 - y0);
        }

        static float Overlap(Rect a, Obstacle o)
        {
            if (!o.ring)
            {
                float w = Mathf.Min(a.xMax, o.r.xMax) - Mathf.Max(a.xMin, o.r.xMin), h = Mathf.Min(a.yMax, o.r.yMax) - Mathf.Max(a.yMin, o.r.yMin);
                if (w <= 0 || h <= 0) return 0;
                // Lying fully inside a big panel, or fully covering a small thing, crosses no outline: almost free.
                // (o.r is padded by up to 12 px: "inside" means 12 px within the real edge, i.e. 24 px within o.r)
                bool inside = a.xMin >= o.r.xMin + 24 && a.xMax <= o.r.xMax - 24 && a.yMin >= o.r.yMin + 24 && a.yMax <= o.r.yMax - 24;
                bool covers = o.r.xMin >= a.xMin && o.r.xMax <= a.xMax && o.r.yMin >= a.yMin && o.r.yMax <= a.yMax;
                return w * h * o.weight * (inside || covers ? .12f : 1f);
            }
            // Elliptical hoop ring: sample the bubble; points on the ring band (0.86..1.04 of the radius) count.
            int hits = 0; const int nx = 16, ny = 8;
            Vector2 c = o.r.center; float rx = o.r.width / 2, ry = o.r.height / 2;
            for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++)
            {
                float px = a.xMin + (i + .5f) / nx * a.width, py = a.yMin + (j + .5f) / ny * a.height;
                float d = Mathf.Sqrt(Mathf.Pow((px - c.x) / rx, 2) + Mathf.Pow((py - c.y) / ry, 2));
                if (d > .86f && d < 1.04f) hits++;
            }
            return hits / (float)(nx * ny) * a.width * a.height * o.weight;
        }

        /// <summary>
        /// Where to put a bubble of the given size (design px): at least `margin` from every screen edge, 20 px clear of
        /// the spotlight ring, and crossing no obstacle. Tries below / above / left / right of the target first, then
        /// scans the whole stage; if nothing is fully free, returns the spot with the least overlap (callers draw a dim
        /// layer under the bubble so whatever it covers sits visibly behind).
        /// </summary>
        public static Vector2 PlaceBubble(Vector2 size, Rect? ring, List<Obstacle> obstacles, out float overlap, float margin = 30, float clearance = 20)
        {
            float w = size.x, h = size.y;
            var cands = new List<Vector2>();
            if (ring.HasValue)
            {
                var k = new Rect(ring.Value.xMin - clearance, ring.Value.yMin - clearance, ring.Value.width + 2 * clearance, ring.Value.height + 2 * clearance);
                float cx = k.center.x - w / 2, cy = k.center.y - h / 2;
                cands.Add(new Vector2(cx, k.yMax)); cands.Add(new Vector2(cx, k.yMin - h));
                cands.Add(new Vector2(k.xMin - w, cy)); cands.Add(new Vector2(k.xMax, cy));
            }
            var focus = ring.HasValue ? ring.Value.center : new Vector2(800, 450);
            var grid = new List<Vector2>();
            for (float y = margin; y <= 900 - margin - h; y += 12) for (float x = margin; x <= 1600 - margin - w; x += 16) grid.Add(new Vector2(x, y));
            grid.Sort((a, b) => Vector2.SqrMagnitude(a + new Vector2(w, h) / 2 - focus).CompareTo(Vector2.SqrMagnitude(b + new Vector2(w, h) / 2 - focus)));
            cands.AddRange(grid);
            Vector2 best = new Vector2(margin, margin); float bestScore = float.MaxValue;
            foreach (var p0 in cands)
            {
                var p = new Vector2(Mathf.Clamp(p0.x, margin, 1600 - margin - w), Mathf.Clamp(p0.y, margin, 900 - margin - h));
                var a = new Rect(p, size); float score = 0;
                if (ring.HasValue)
                {
                    var k = new Rect(ring.Value.xMin - clearance, ring.Value.yMin - clearance, ring.Value.width + 2 * clearance, ring.Value.height + 2 * clearance);
                    score += Overlap(a, new Obstacle { r = k, weight = 20 });
                }
                foreach (var o in obstacles) { score += Overlap(a, o); if (score >= bestScore) break; }
                if (score < bestScore) { bestScore = score; best = p; if (score <= 0) break; }
            }
            overlap = bestScore;
            return best;
        }

        /// <summary>Moves a bubble rect (design px) off a spotlight ring: keeps 20 px (16 demo) clearance, preferring the
        /// space above or below the target, clamped to the 1600 × 900 stage. Returns the new top-left.</summary>
        public static Vector2 ClearOfSpot(Rect bubble, Rect ring, float clearance = 20f)
        {
            var keep = new Rect(ring.xMin - clearance, ring.yMin - clearance, ring.width + 2 * clearance, ring.height + 2 * clearance);
            if (!bubble.Overlaps(keep)) return bubble.position;
            float above = keep.yMin - bubble.height, below = keep.yMax;
            bool fitsAbove = above >= 4, fitsBelow = below + bubble.height <= 896;
            float ny = fitsAbove ? above : fitsBelow ? below : (keep.yMin > 900 - keep.yMax ? Mathf.Max(4, above) : Mathf.Min(896 - bubble.height, below));
            float nx = Mathf.Clamp(bubble.x, 4, 1596 - bubble.width);
            return new Vector2(nx, ny);
        }

        public static Image Pill(Transform p, string name, float x, float y, float w, float h, Color bg, Color border, float r = -1, float bw = 4)
        {
            var outer = RoundRect(p, name, x, y, w, h, border, r);
            var inner = RoundRect(outer.transform, "Fill", bw, bw, w - 2 * bw, h - 2 * bw, bg, r < 0 ? -1 : Mathf.Max(1, r - bw));
            inner.raycastTarget = false;
            return outer;
        }

        /// <summary>
        /// The demo's chunky candy button face, in design px: ink border, ink drop shadow below, and the two inset
        /// shadows (white light along the top, ink shade along the bottom) that make the face read as a puffy sweet.
        /// CSS: border bw solid ink; box-shadow 0 drop 0 ink, inset 0 -shade 0 rgba(ink,.16), inset 0 light 0 rgba(255,255,255,.5).
        /// Returns the outer (border) image; content goes on top of it.
        /// </summary>
        public static Image Sweet(Transform p, string name, float x, float y, float w, float h, Color face, float r, float bw, float drop, float shade, float light, float shadeAlpha = .16f, Color? border = null)
        {
            if (drop > 0) { var d = RoundRect(p, name + " drop", x, y + drop, w, h, Ink, r); d.raycastTarget = false; }
            var outer = RoundRect(p, name, x, y, w, h, border ?? Ink, r);
            float iw = w - 2 * bw, ih = h - 2 * bw, ir = r < 0 ? -1 : Mathf.Max(1, r - bw);
            var t = outer.transform;
            Color lit = Color.Lerp(face, Color.white, .5f), dark = Color.Lerp(face, Ink, shadeAlpha);
            RoundRect(t, "Light", bw, bw, iw, ih, light > 0 ? lit : face, ir).raycastTarget = false;
            RoundRect(t, "Shade", bw, bw + light, iw, ih - light, shade > 0 ? dark : face, ir).raycastTarget = false;
            RoundRect(t, "Face", bw, bw + light, iw, ih - light - shade, face, ir).raycastTarget = false;
            return outer;
        }
    }
}
