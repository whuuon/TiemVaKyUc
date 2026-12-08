using System;
using System.Collections.Generic;
using System.Linq;
using MemoryShop.Core;
using MemoryShop.Data;
using MemoryShop.Services;
using UnityEngine;
using UnityEngine.UI;
using U = MemoryShop.Presentation.UIFactory;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// Full-screen Candy Quilt pages, laid out exactly like the approved web demo (1280 × 720 boards, scaled ×1.25
    /// into the 1600 × 900 design space). Daily, Wardrobe, Bag, Awards, Album, Letters, Guide, Shop, Pause and Result.
    /// </summary>
    public sealed partial class GckGameApp
    {
        const float K = 1.25f;
        public const int LettersScreen = 21;
        static readonly int[] CandyScreens = { 0, 1, 3, 5, 6, 7, 8, 11, 13, 15, 16, 17, LettersScreen, MyFabricsScreen };
        static bool IsCandyScreen(int id) => Array.IndexOf(CandyScreens, id) >= 0;

        int wardrobeTab, wardrobeSel = 1, wardrobePose, bagTab, bagSel, bagPage, awardsTab; string dailySaid; int albumSel = -1, albumTab = -1, lettersSel, guideStep; // albumSel = level id
        float albumScroll; // Memory Album: how far the card grid is scrolled (design px), kept while the page redraws

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static readonly Color Ink = Hex("#1E1B4B"), Cream = Hex("#FFF6E3"), Sub = Hex("#77729F"), BodyInk = Hex("#4A4675");

        // ------------------------------------------------------------------ helpers (demo pixels → design pixels)
        // Every candy frame is drawn so its *visible face* covers the demo's CSS box exactly: the transparent margin
        // and the drop shadow baked into the sprite spill outside, like CSS box-shadow. Children of a frame are laid
        // out from the inside of its ink border (the CSS padding box), so content never touches the outline.
        static readonly (string prefix, float l, float t, float r, float b, float ink)[] Pads =
        {
            ("btn_", 6, 4, 6, 18, 6), ("card_mask", 4, 4, 4, 12, 6), ("card_", 4, 4, 4, 12, 6), ("square_", 4, 4, 4, 14, 6),
            ("panel_", 4, 4, 4, 16, 8), ("ribbon_", 4, 4, 4, 16, 7), ("tab_", 5, 4, 5, 12, 6), ("bar_", 3, 2, 3, 2, 0), ("chip_dark", 6, 3, 6, 3, 5),
        };
        readonly Dictionary<Transform, Vector2> origins = new Dictionary<Transform, Vector2>();
        Vector2 O(Transform p) => p != null && origins.TryGetValue(p, out var v) ? v : Vector2.zero;

        static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = new Vector2(x + w * .5f, -y - h * .5f);
        }

        /// <summary>Fit a 9-sliced candy sprite so its face fills (x, y, w, h) in design units. Returns the inner origin offset.</summary>
        static Vector2 Fit(Image im, float x, float y, float w, float h)
        {
            var sp = im.sprite; var rt = im.rectTransform;
            int k = sp == null ? -1 : Array.FindIndex(Pads, q => sp.name.StartsWith(q.prefix));
            if (k < 0) { Place(rt, x, y, w, h); return Vector2.zero; }
            var q2 = Pads[k]; var b = sp.border;
            bool strip = b.y + b.w < 1 || sp.name.StartsWith("btn_");
            im.type = sp.name.StartsWith("panel_") || sp.name.StartsWith("ribbon_") ? Image.Type.Tiled : Image.Type.Sliced;
            float m = 1, rw = w, rh = h;
            for (int i = 0; i < 4; i++)
            {
                rw = w + (q2.l + q2.r) / m; rh = h + (q2.t + q2.b) / m;
                float mm = strip ? sp.rect.height / rh : 1;
                mm = Mathf.Max(mm, (b.x + b.z) / (rw * .96f), (b.y + b.w) / (rh * .96f));
                if (sp.name.StartsWith("panel_") && Mathf.Min(rw, rh) > 260) mm = Mathf.Max(mm, 1.15f);
                m = Mathf.Max(.35f, mm);
            }
            im.pixelsPerUnitMultiplier = m;
            Place(rt, x - q2.l / m, y - q2.t / m, rw, rh);
            return new Vector2((q2.l + q2.ink) / m, (q2.t + q2.ink) / m);
        }

        RectTransform R(Transform p, string name, float x, float y, float w, float h, float rot = 0)
        {
            var o = O(p);
            var r = U.Rect(p, name, x * K + o.x, y * K + o.y, w * K, h * K);
            if (rot != 0) r.localRotation = Quaternion.Euler(0, 0, -rot);
            return r;
        }
        Image Pic(Transform p, string path, float x, float y, float w, float h, bool preserve = true)
        {
            var o = O(p);
            var im = GckArt.Image(p, path, x * K + o.x, y * K + o.y, w * K, h * K, preserve); im.raycastTarget = false; return im;
        }
        Image Fill(Transform p, string name, float x, float y, float w, float h, Color c)
        {
            var o = O(p); return U.Panel(p, name, x * K + o.x, y * K + o.y, w * K, h * K, c, false);
        }
        /// <summary>Candy frame whose face is the CSS box (x, y, w, h) in demo pixels.</summary>
        Image Box(Transform p, string sprite, float x, float y, float w, float h, Color? tint = null, float rot = 0)
        {
            var o = O(p);
            var im = GckArt.Image(p, sprite, 0, 0, 10, 10); im.fillCenter = true;
            origins[im.transform] = Fit(im, x * K + o.x, y * K + o.y, w * K, h * K);
            if (tint.HasValue) im.color = tint.Value;
            if (rot != 0) im.rectTransform.localRotation = Quaternion.Euler(0, 0, -rot);
            return im;
        }
        Text T(Transform p, string text, float x, float y, float w, float h, float size, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool heading = true)
        {
            var o = O(p);
            // CSS boxes are measured to the glyphs; Unity needs ~1.3 em of line box or Best Fit shrinks the text.
            float fs = size * K, bx = x * K + o.x, by = y * K + o.y, bw = w * K, bh = h * K, need = fs * 1.32f;
            if (bh < need)
            {
                float extra = need - bh;
                bool upper = a == TextAnchor.UpperLeft || a == TextAnchor.UpperCenter || a == TextAnchor.UpperRight;
                bool lower = a == TextAnchor.LowerLeft || a == TextAnchor.LowerCenter || a == TextAnchor.LowerRight;
                if (lower) by -= extra; else if (!upper) by -= extra / 2;
                bh += extra;
            }
            var t = U.Label(p, text, bx, by, bw, bh, Mathf.RoundToInt(fs), c, a);
            if (heading) { t.font = U.HeadingFont ?? U.Font; t.fontStyle = FontStyle.Bold; }
            else { t.fontStyle = FontStyle.Bold; t.fontSize = Mathf.RoundToInt(fs); } // Nunito, like the demo: no small-size nudge
            t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(10, Mathf.RoundToInt(fs * .78f)); t.resizeTextMaxSize = t.fontSize;
            t.verticalOverflow = VerticalWrapMode.Truncate; t.lineSpacing = .95f;
            return t;
        }
        Text Out(Transform p, string text, float x, float y, float w, float h, float size, TextAnchor a = TextAnchor.MiddleCenter)
            => GameUi.OnColor(T(p, text, x, y, w, h, size, Color.white, a));

        static readonly HashSet<string> DarkTints = new HashSet<string> { "coral", "teal", "lilac", "green", "indigo" };
        /// <summary>Pill button: face is the CSS box, the 6 px ink drop sits below it, label centred on the face.</summary>
        Button Btn(Transform p, string text, string tint, float x, float y, float w, float h, float size, Action action, bool outline = true)
        {
            var o = O(p);
            Button b = null;
            b = GameUi.Button(p, text, 0, 0, w * K, h * K, () => { if (modal == null || (b != null && b.transform.IsChildOf(modal))) action?.Invoke(); }, feel, tint == "yellow", Mathf.RoundToInt(size * K));
            var img = (Image)b.targetGraphic;
            img.sprite = GckArt.Load("Candy/ui/btn_" + tint);
            var st = b.spriteState; st.disabledSprite = GckArt.Load("Candy/ui/btn_disabled"); b.spriteState = st;
            var inner = Fit(img, x * K + o.x, y * K + o.y, w * K, h * K);
            var label = b.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.text = text;
                label.fontSize = Mathf.RoundToInt(size * K); label.resizeTextMaxSize = label.fontSize; label.resizeTextMinSize = Mathf.Max(10, label.fontSize * 2 / 3);
                // Centre on the face, a hair above the inner shade line.
                Place(label.rectTransform, inner.x + 4, inner.y - 1, w * K - 2 * (inner.x - (inner.x - 6 / img.pixelsPerUnitMultiplier)) - 8, h * K - 2 * 6 / img.pixelsPerUnitMultiplier - 4);
                label.rectTransform.sizeDelta = new Vector2(w * K - 12 / img.pixelsPerUnitMultiplier - 8, h * K - 12 / img.pixelsPerUnitMultiplier - 5);
                label.rectTransform.anchoredPosition = new Vector2(inner.x - 6 / img.pixelsPerUnitMultiplier + w * K / 2, -(inner.y - 6 / img.pixelsPerUnitMultiplier) - h * K / 2 + 1);
                if (DarkTints.Contains(tint) && outline) GameUi.OnColor(label); else label.color = DarkTints.Contains(tint) ? Color.white : Ink;
            }
            return b;
        }
        /// <summary>Round button whose visible disc is size × size demo pixels at (x, y).</summary>
        Button Round(Transform p, string icon, string name, string tint, float x, float y, float size, Action action)
        {
            var o = O(p); float s = size * K * 128f / 110f;
            var b = GameUi.RoundButton(p, icon, name, x * K + o.x - 9 * s / 128, y * K + o.y - 2 * s / 128, s, () => { if (modal == null) action?.Invoke(); }, feel, tint);
            return b;
        }
        /// <summary>Painted pose fitted into a box like CSS object-fit: contain (bottom = object-position 50% 100%).</summary>
        Image Pose(Transform p, string path, float x, float y, float w, float h, bool flip = false, bool bottom = true, bool top = false)
        {
            var sp = GckArt.Load(path); if (sp == null) return null;
            float aspect = sp.rect.width / sp.rect.height;
            float fw = Mathf.Min(w, h * aspect), fh = fw / aspect;
            float px = x + (w - fw) / 2, py = top ? y : bottom ? y + h - fh : y + (h - fh) / 2;
            var im = Pic(p, path, px, py, fw, fh, false);
            im.name = "Pose " + path.Substring(path.LastIndexOf('/') + 1);
            if (flip) im.rectTransform.localScale = new Vector3(-1, 1, 1);
            Juice.Breathe(im.rectTransform);
            return im;
        }
        /// <summary>CSS object-fit: cover with object-position (fx, fy).</summary>
        Image Cover(Transform p, string path, float x, float y, float w, float h, float fx = .5f, float fy = .5f)
        {
            var sp = GckArt.Load(path); if (sp == null) return null;
            float s = Mathf.Max(w / sp.rect.width, h / sp.rect.height), cw = sp.rect.width * s, ch = sp.rect.height * s;
            var im = Pic(p, path, x + (w - cw) * fx, y + (h - ch) * fy, cw, ch, false); im.name = "Art"; return im;
        }

        /// <summary>Cream speech card: 4 px border, 12/14 padding, height grows with the text (CSS line-height 1.35).</summary>
        Text Speech(Transform p, string text, float x, float y, float w, float size = 16)
        {
            float inner = w - 8 - 28;
            int lines = Mathf.Max(1, Mathf.CeilToInt(text.Length * size * .56f / inner));
            float h = lines * size * 1.35f + 24 + 8;
            var card = Box(p, "Candy/ui/card_cream", x, y, w, h); card.name = "Speech";
            var t = T(card.transform, text, 14, 12 - 1, inner, h - 8 - 24 + 2, size, Ink, TextAnchor.MiddleLeft, false);
            t.lineSpacing = 1.05f;
            return t;
        }

        void CandyBackdrop(string bg, float overlay)
        {
            var bgImg = GckArt.Image(page, "Candy/bg/" + bg, 0, 0, 1600, 900); bgImg.name = "Workshop room"; bgImg.raycastTarget = true;
            if (overlay > 0)
            {
                U.Panel(page, "Overlay", 0, 0, 1600, 900, new Color(46 / 255f, 42 / 255f, 122 / 255f, overlay), false);
                var dots = GckArt.Image(page, "Candy/bg/dots_tile", 0, 0, 1600, 900); dots.type = Image.Type.Tiled; dots.color = new Color(1, 1, 1, .14f); dots.pixelsPerUnitMultiplier = 2f; dots.raycastTarget = false; dots.name = "Dots";
            }
        }

        /// <summary>Navy pill with a cream rim: coin disc + amount (CSS: height 58, padding 0 22 0 8).</summary>
        Text CoinChip(float right = 22, float top = 24, float h = 58, float textSize = 26)
        {
            string txt = save.Data.coins.ToString();
            float d = h - 22, w = 4 + 8 + d + 8 + txt.Length * textSize * .58f + 22 + 4;
            var chip = Pill(page, "Wallet", 1280 - right - w, top, w, h, Ink, Cream);
            walletRt = chip.rectTransform; walletAt = new Vector2((1280 - right - w + 4 + 8 + d / 2) * K, (top + h / 2) * K);
            Pill(chip.transform, "Coin", 8, (h - 8 - d) / 2, d, d, Hex("#FFC93C"), Color.white, -1, 3);
            return T(chip.transform, txt, 8 + d + 8, 0, w - 8 - (8 + d + 8), h - 8, textSize, Cream, TextAnchor.MiddleLeft);
        }

        static Color TintColor(string tint) => tint switch
        {
            "coral" => Hex("#FF7A6B"), "teal" => Hex("#2EC4B6"), "yellow" => Hex("#FFC93C"), "lilac" => Hex("#B48CF2"),
            "green" => Hex("#6CC24A"), "indigo" => Hex("#4B47C4"), "cream" => Cream, "berry" => Hex("#C2185B"), _ => Color.white
        };

        /// <summary>Row of pill tabs, each sized to its label (CSS: height h, padding 0 30, font 22).</summary>
        void Tabs(Transform p, string[] labels, int active, float x, float y, float w, float h, Action<int> pick, string activeTint = "yellow")
        {
            float cx = x;
            for (int i = 0; i < labels.Length; i++)
            {
                int tab = i; float tw = Mathf.Max(w, labels[i].Length * 22 * .55f + 60 + 8);
                var b = Btn(p, labels[i], i == active ? activeTint : "indigo", cx, y, tw, h, 22, () => { if (tab != active) { feel.Sound("tick"); pick(tab); } }, false);
                if (i != active) b.GetComponentInChildren<Text>().color = Hex("#E4E0FF");
                b.name = "Tab " + labels[i];
                cx += tw + 12;
            }
        }

        Image CBar(Transform p, float x, float y, float w, float h, float ratio, Color fill)
        {
            Box(p, "Candy/ui/bar_track", x, y, w, h);
            if (ratio <= 0) return null;
            var f = Box(p, "Candy/ui/bar_fill", x, y, Mathf.Max(h, w * Mathf.Clamp01(ratio)), h, fill); f.name = "Bar fill"; return f;
        }

        /// <summary>Red notification dot (28 px, white 3 px rim).</summary>
        void Dot(Transform p, float x, float y, int count, string name = "Badge")
        {
            if (count <= 0) return;
            var ring = Pill(p, name, x, y, 28, 28, Hex("#FF4D6D"), Color.white, -1, 3);
            var t = U.Label(ring.transform, count.ToString(), 0, 0, 28 * K, 28 * K, Mathf.RoundToInt(15 * K), Color.white, TextAnchor.MiddleCenter);
            t.font = U.HeadingFont ?? U.Font; t.fontStyle = FontStyle.Bold; t.raycastTarget = false;
            foreach (var g in ring.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        /// <summary>Selected tile: CSS outline 4px #FFC93C, offset 2–3px, drawn behind the tile.</summary>
        void SelRing(Transform p, float x, float y, float w, float h, float r, float offset = 2)
        {
            float d = offset + 4;
            var ring = RoundRect(p, "Selected", x - d, y - d, w + 2 * d, h + 2 * d + 4, Hex("#FFC93C"), r + d);
            ring.raycastTarget = false;
        }
        /// <summary>Plain tile (CSS: background, 4px ink border, radius r, 4–5px ink drop). Returns the face; children start inside the border.</summary>
        Image Tile(Transform p, string name, float x, float y, float w, float h, Color bg, float r = 20, float drop = 4, float bw = 4)
        {
            if (drop > 0) RoundRect(p, name + " drop", x, y + drop, w, h, Ink, r).raycastTarget = false;
            var t = Pill(p, name, x, y, w, h, bg, Ink, r, bw); return t;
        }
        Button Tap(Graphic g, Action a)
        {
            var b = g.gameObject.AddComponent<Button>(); b.targetGraphic = g; g.raycastTarget = true; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { if (modal == null) a(); });
            g.gameObject.AddComponent<ButtonFeel>().feel = feel;
            return b;
        }
        /// <summary>Thin progress bar (CSS: height h incl. 3px ink border, track #E4DCF7).</summary>
        void InkBar(Transform p, float x, float y, float w, float h, float ratio, Color fill, string track = "#E4DCF7")
        {
            var t = Pill(p, "Bar", x, y, w, h, Hex(track), Ink, -1, 3);
            if (ratio > 0) RoundRect(t.transform, "Bar fill", 0, 0, Mathf.Max(h - 6, (w - 6) * Mathf.Clamp01(ratio)), h - 6, fill);
        }
        /// <summary>Sub-page title ribbon (CSS: top 18, left 110, border 5, radius 22, padding 4px 32px, font 34, rotate -2).</summary>
        void SubHeader(string title, string tint, bool coins = true, bool centred = false, float size = 34, float pad = 32, float chipH = 56, float chipFont = 24)
        {
            Round(page, "back", "Back", "cream", 22, 20, 66, Back);
            float w = title.Length * size * .55f + 2 * pad + 10, h = size * 1.22f + 8 + 10;
            float x = centred ? 640 - w / 2 : 110;
            var holder = R(page, "Title ribbon", x, 18, w, h, -2);
            RoundRect(holder, "Title drop", 0, 8, w, h, Ink, 22);
            var rib = Pill(holder, "Ribbon", 0, 0, w, h, TintColor(tint), Ink, 22, 5);
            Out(rib.transform, title, 0, -1, w - 10, h - 10, size);
            if (coins) CoinChip(22, 24, chipH, chipFont);
        }
        void Ellipse(float x, float y, float w, float h, Color c) => RoundRect(page, "Floor shadow", x, y, w, h, c).raycastTarget = false;

        void PopIn(Transform t, float delay = 0) { if (!Tw.Instant && t != null) Tw.ScaleFrom(t, Vector3.one * .9f, .28f, Ease.OutBack, delay); }

        void DrawCandy(int id)
        {
            origins.Clear();
            switch (id)
            {
                case 0: DrawDailyCandy(); break;
                case 1: DrawOrderCandy(); break;
                case 3: DrawResultCandy(); break;
                case 5: DrawThreadsCandy(); break;
                case 16: DrawProfileCandy(); break;
                case 6: DrawWardrobeCandy(); break;
                case 7: DrawAwardsCandy(); break;
                case 8: DrawShopCandy(); break;
                case 11: DrawBagCandy(); break;
                case 13: DrawAlbumCandy(); break;
                case 15: DrawGuideCandy(); break;
                case 17: DrawPauseCandy(); break;
                case LettersScreen: DrawLettersCandy(); break;
                case MyFabricsScreen: DrawMyFabricsCandy(); break;
            }
        }

        // ------------------------------------------------------------------ 4 · Workshop hub (Workshop.dc.html)
        readonly Dictionary<Transform, RectTransform> panelClips = new Dictionary<Transform, RectTransform>();
        readonly List<Image> heroDots = new List<Image>();

        /// <summary>Rounded flat rect (CSS border-radius r, demo px). r &lt; 0 = fully round.</summary>
        Image RoundRect(Transform p, string name, float x, float y, float w, float h, Color c, float r = -1)
        {
            var im = Fill(p, name, x, y, w, h, c);
            Shape(im, r < 0 ? -1 : r * K, Mathf.Min(w, h) / 2 * K);
            return im;
        }
        /// <summary>Anti-aliased, mipmapped disc (see CandyDraw): sliced, it draws exact circles and pill ends.</summary>
        static Sprite Disc => CandyDraw.Disc;
        /// <summary>radius &lt; 0: fully round (disc / pill). Otherwise a rounded rect with that corner radius (design px).</summary>
        static void Shape(Image im, float radius, float half)
        {
            im.type = Image.Type.Sliced;
            if (radius < 0 || radius >= half - .5f) { im.sprite = Disc; im.pixelsPerUnitMultiplier = Mathf.Max(.02f, 31.5f / Mathf.Max(.5f, half)); }
            else { im.sprite = U.Rounded; im.pixelsPerUnitMultiplier = Mathf.Max(.05f, 14f / Mathf.Max(.5f, radius)); }
        }

        /// <summary>Navy box with a cream rim (CSS border 4px). Children start inside the rim.</summary>
        Image Pill(Transform p, string name, float x, float y, float w, float h, Color bg, Color border, float r = -1, float bw = 4)
        {
            var outer = RoundRect(p, name, x, y, w, h, border, r);
            float ir = r < 0 ? -1 : Mathf.Max(1, r - bw);
            var inner = Fill(outer.transform, "Fill", bw, bw, w - 2 * bw, h - 2 * bw, bg);
            Shape(inner, ir < 0 ? -1 : ir * K, (Mathf.Min(w, h) / 2 - bw) * K);
            origins[outer.transform] = new Vector2(bw * K, bw * K);
            return outer;
        }

        /// <summary>Comic panel (CSS .pan): coloured card, content clipped inside the ink border, ink frame on top.</summary>
        RectTransform MenuPanel(string name, float x, float y, float w, float h, Color bg, string pattern, float border, Action action)
        {
            var root = R(page, name, x, y, w, h);
            var card = Box(root, "Candy/ui/card_white", 0, 0, w, h, bg); card.name = "Window"; card.raycastTarget = true;
            var o = O(card.transform);
            Image Layer(string sprite, string n)
            {
                var im = GckArt.Image(card.transform, sprite, 0, 0, 10, 10); im.name = n; im.raycastTarget = false;
                im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = card.pixelsPerUnitMultiplier;
                var rt = im.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                return im;
            }
            var clipImg = Layer("Candy/ui/card_mask", "Clip"); clipImg.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var inner = U.Rect(clipImg.transform, "Inner", o.x, o.y, (w - 2 * border) * K, (h - 2 * border) * K);
            if (pattern != null)
            {
                // Extra margin of more than one tile, so the pattern can drift on hover and wrap without showing an edge.
                const float m = 140;
                var pat = GckArt.Image(inner, "Candy/patterns/" + pattern, -m, -m, (w - 2 * border) * K + 2 * m, (h - 2 * border) * K + 2 * m); pat.type = Image.Type.Tiled;
                pat.color = new Color(1, 1, 1, .45f); pat.pixelsPerUnitMultiplier = 1.4f; pat.raycastTarget = false; pat.name = "Pattern";
            }
            Layer("Candy/ui/card_frame", "Frame");
            panelClips[root] = inner;
            if (action != null)
            {
                var b = root.gameObject.AddComponent<Button>(); b.targetGraphic = card;
                // Colour and motion both ease (CSS transition .15s): no tint snap, the panel floats up on a spring.
                var c = b.colors; c.highlightedColor = new Color(1, .98f, .94f); c.pressedColor = new Color(.9f, .87f, .94f); c.fadeDuration = .2f; b.colors = c;
                b.onClick.AddListener(() => { if (modal != null) return; feel.Sound("click"); action(); });
                root.gameObject.AddComponent<HoverLift>();
                var drift = root.gameObject.AddComponent<PanelDrift>();
                drift.pattern = inner.Find("Pattern")?.GetComponent<Image>();
            }
            return root;
        }
        /// <summary>Outlined name tag (CSS .tag: border 4, radius 12, padding 2px 14px).</summary>
        void PanelTag(Transform root, string text, string tint, float size, float x, float bottom)
        {
            float th = size * 1.25f + 4 + 8, tw = text.Length * size * .55f + 28 + 8;
            var tag = Pill(root, "Tag", x, bottom - th, tw, th, TintColor(tint), Ink, 12);
            Out(tag.transform, text, 0, -1, tw - 8, th - 8, size);
        }

        // Workshop.dc.html .res pill (height 56, border 4 cream, navy): icon, label (Nunito 900 10px, #C9C3FF) over the
        // value (Fredoka 21px), and a yellow 30 px "+" disc on the right. Icon space is 36 px (coin) or 34 px (spool).
        Image ResPill(string name, float x, float y, float w, string label, string value, string iconSprite, Action action)
        {
            const float h = 56, inner = h - 8;
            var pill = Pill(page, name, x, y, w, h, Ink, Cream);
            float tx = iconSprite == null ? 6 + 36 + 8 : 6 + 4 + 30 + 8;
            if (iconSprite != null) Pic(pill.transform, iconSprite, 6 + 4, (inner - 38) / 2, 30, 38).name = "Icon";
            float textW = w - 8 - tx - 8 - 34 - 6;
            T(pill.transform, label, tx, 7, textW, 11, 10, Hex("#C9C3FF"), TextAnchor.MiddleLeft, false).name = "Label";
            var v = T(pill.transform, value, tx, 19, textW, 23, 21, Cream); v.name = "Value"; v.supportRichText = true;
            var plus = Pill(pill.transform, name + " plus", w - 8 - 6 - 30, (inner - 30) / 2, 30, 30, Hex("#FFC93C"), Cream, -1, 3);
            RoundRect(plus.transform, "Bar", 6, 10.5f, 12, 3, Ink);
            RoundRect(plus.transform, "Stem", 10.5f, 6, 3, 12, Ink);
            pill.raycastTarget = true;
            var b = pill.gameObject.AddComponent<Button>(); b.targetGraphic = pill; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { if (modal != null) return; feel.Sound("click"); action?.Invoke(); });
            var hl = pill.gameObject.AddComponent<HoverLift>(); hl.lift = 3; hl.grow = .03f;
            return pill;
        }
        // Faint sewing-motif watermark over the whole room (Workshop.dc.html .wm: 220 px tile, opacity .13, drifting one
        // tile up-right every 18 s). Ambient "world" motion (lecture 2, slide 24): slow, linear and low-contrast so it
        // keeps the screen alive without competing with the panels.
        void SewingWatermark(Transform p)
        {
            const float tile = 220 * K;
            var wm = GckArt.Image(p, "Candy/bg/sew_motifs", -tile, 0, 1600 + tile, 900 + tile);
            wm.type = Image.Type.Tiled; wm.pixelsPerUnitMultiplier = 1.6f; wm.color = new Color(1, 1, 1, .13f);
            wm.raycastTarget = false; wm.name = "Watermark";
            if (!feel.ReducedMotion) wm.gameObject.AddComponent<TileDrift>().seconds = 18;
        }

        void DrawHubCandy()
        {
            characterMenuInput = null; panelClips.Clear(); origins.Clear();
            // Workshop.dc.html: room photo, indigo wash rgba(46,42,122,.5), then the sewing-motif watermark drifting slowly.
            CandyBackdrop("workshop_room", 0);
            U.Panel(page, "Overlay", 0, 0, 1600, 900, new Color(46 / 255f, 42 / 255f, 122 / 255f, .5f), false);
            SewingWatermark(page);
            Juice.Motes(page, new Rect(140, 120, 1440, 760), 10, new Color(1, .93f, .62f, .8f));
            if (Quests.Refresh(save.Data, DateTime.Now)) save.Save();

            // --- top bar: profile plaque, coins, spools, settings (row top 16, 72 tall)
            var plaque = R(page, "Profile plaque", 18, 16, 247, 72);
            var pBg = Pill(plaque, "Plaque card", 0, 0, 247, 72, Ink, Cream, 20); pBg.raycastTarget = true;
            var av = Face(plaque, "Avatar", "Candy/stickers/avatar_mai", 9, 9, 54, 3, Hex("#FFC93C"));
            foreach (var g in av.GetComponentsInChildren<Graphic>()) g.name = "Portrait"; // kept upright by the plaque skew below
            T(plaque, "Lv " + Rank + " · Apprentice", 73, 13, 165, 22, 18, Cream);
            RoundRect(plaque, "Rank track", 73, 41, 150, 12, Hex("#4B47C4"));
            float ratio = levels.Count == 0 ? 0 : Mathf.Clamp01(save.Data.completed.Count / (float)levels.Count);
            if (ratio > 0) RoundRect(plaque, "Progress fill", 73, 41, Mathf.Max(12, 150 * ratio), 12, Hex("#2EC4B6"));
            var pb = pBg.gameObject.AddComponent<Button>(); pb.targetGraphic = pBg;
            pb.onClick.AddListener(() => { if (modal != null) return; feel.Sound("click"); SetCharacterMenu(characterMenuInput == null || !characterMenuInput.activeSelf); });
            SkewEffect.Apply(plaque, -7, "Portrait");

            var gear = Round(page, "gear", "Open settings", "indigo", 1200, 21, 62, () => OpenSettings(18));
            foreach (var gimg in gear.GetComponentsInChildren<Image>()) if (gimg.gameObject != gear.gameObject) gimg.sprite = GckArt.Load("Candy/menu/gear_white");
            // Resource pills (Workshop.dc.html .res): navy pill, cream rim, icon, small-caps label over the value, yellow +.
            string coins = save.Data.coins.ToString();
            int ownedSets = Palettes.All.Count(ps => Palettes.Owned(save.Data, ps.id)), allSets = Palettes.All.Length;
            const float resY = 19, resH = 56, threadW = 184, coinW = 158;
            float threadX = 1200 - 12 - threadW, coinX = threadX - 12 - coinW;
            var wallet = ResPill("Wallet", coinX, resY, coinW, "COINS", coins, null, OpenCoinShop); // + opens the coin shop (CoinShop.dc.html)
            var coinDisc = Pill(wallet.transform, "Coin", 6, 6, 36, 36, Hex("#FFC93C"), Color.white, -1, 3);
            T(coinDisc.transform, "¢", 0, 0, 30, 30, 16, Hex("#B07A00"), TextAnchor.MiddleCenter);
            walletRt = wallet.rectTransform; walletAt = new Vector2((coinX + 4 + 6 + 18) * K, (resY + 4 + 6 + 18) * K);
            var spool = ResPill("Spools", threadX, resY, threadW, "THREAD SETS", ownedSets + " <color=#C9C3FF><size=" + Mathf.RoundToInt(15 * K) + ">/ " + allSets + "</size></color>", "Candy/items/spool", () => Show(5));
            shownCoins = save.Data.coins;

            // --- side shortcuts (72 px squares, label below, 111 px apart)
            SideSquare("Daily", "yellow", "side_daily", 116, () => Show(0), Quests.Claimable(save.Data) + (LoginReady ? 1 : 0));
            SideSquare("Album", "teal", "side_album", 227, () => Show(13), 0);
            SideSquare("Guide", "lilac", "side_guide", 338, () => Show(15), 0);
            SideSquare("Letters", "cream", "side_letters", 449, () => Show(LettersScreen), UnreadLetters);

            // --- hero panel (skewX(-5deg)): a still portrait of Mai (feedback: no animation when it is pressed)
            var hero = MenuPanel("Mai hero", 140, 100, 400, 596, Hex("#2EC4B6"), "polka", 6, null);
            heroPanel = hero;
            heroPose = GckArt.Image(panelClips[hero], "Candy/poses/mai_proud", 0, 0, 10, 10, true); heroPose.name = "Hero pose"; heroPose.raycastTarget = false;
            Place(heroPose.rectTransform, (193 - 290.5f) * K, (584 - 16 - 557) * K, 581 * K, 557 * K);
            PanelTag(hero, "Mai · Apprentice", "coral", 28, 6 + 14, 596 - 6 - 14);
            SkewEffect.Apply(hero, -5, "Hero pose");
            heroPoseIndex = save.Data.completed.Count % HeroPoses.Length;
            heroLine = Speech(page, HeroPoses[heroPoseIndex].line, 470, 128, 210, 16); heroLine.name = "Hero line";
            heroDots.Clear();
            SetHeroPose(heroPoseIndex, false);
            // Mai's speech card floats and sways (Workshop.dc.html @keyframes bob, plus a little swing) so it catches the eye.
            if (!feel.ReducedMotion) Juice.Sway((RectTransform)heroLine.transform.parent, 2.2f, 7.5f, 2.6f);

            // --- MENU
            var menu = Out(page, "MENU", 700, 80, 220, 66, 48, TextAnchor.MiddleLeft); menu.name = "Menu title";
            menu.rectTransform.localRotation = Quaternion.Euler(0, 0, 3);
            SkewEffect.Apply(menu.rectTransform, -7);
            bool newOrder = NextOrderIndex() >= 0 && (board == null || won);
            questSign = MenuPanel("Quests", 700, 150, 330, 210, Hex("#B48CF2"), "polka", 5, () => Show(12));
            Cover(panelClips[questSign], "Candy/poses/granny_point", -30, 0, 320 + 60, 200, .5f, .04f);
            var shop = MenuPanel("Shop", 1046, 150, 210, 210, Hex("#FFC93C"), "stripes", 5, () => Show(8));
            Cover(panelClips[shop], "Candy/poses/bao_toss", -30, 0, 200 + 60, 200, .5f, .06f);
            var ward = MenuPanel("Wardrobe", 700, 376, 174, 150, Hex("#2EC4B6"), "polka", 5, () => Show(6));
            Cover(panelClips[ward], "Candy/poses/mai_wave", -30, 0, 164 + 60, 140, .5f, .08f);
            // Bag: a basket of fabric rolls on lilac gingham; Awards: a medal on a sunburst (Workshop.dc.html).
            var bag = MenuPanel("Bag", 890, 376, 174, 150, Cream, "gingham", 5, () => Show(11));
            var gingham = panelClips[bag].Find("Pattern")?.GetComponent<Image>(); if (gingham != null) gingham.color = new Color(.71f, .55f, .95f, .55f);
            Pic(panelClips[bag], "Candy/menu/bag_box", (164 - 118) / 2f, (140 - 92) / 2f - 12, 118, 92).name = "Art";
            CountChip(panelClips[bag], BagCount() + " items");
            characterSign = MenuPanel("Awards", 1080, 376, 174, 150, Hex("#FF7A6B"), null, 5, () => Show(7));
            var rays = GckArt.Image(panelClips[characterSign], "Candy/items/star", 0, 0, 10, 10); rays.sprite = CandyDraw.Sunburst; rays.name = "Sunburst"; rays.raycastTarget = false;
            Place(rays.rectTransform, (82 - 280) * K, (59 - 280) * K, 560 * K, 560 * K); rays.color = new Color(1, 1, 1, .22f);
            characterSign.GetComponent<PanelDrift>().spinner = rays.rectTransform; // still at rest, turns while hovered
            Pic(panelClips[characterSign], "Candy/menu/awards_medal", (164 - 92) / 2f, (140 - 98) / 2f - 10, 92, 98).name = "Art";
            int got = 0, all = 0;
            for (int t = 0; t < 3; t++) foreach (var a in AwardViews(t)) { all++; if (a.claimed) got++; }
            CountChip(panelClips[characterSign], got + " / " + all);
            PanelTag(questSign, "Granny's Orders", "coral", 24, 15, 200);
            PanelTag(shop, "Shop", "yellow", 24, 15, 200);
            PanelTag(ward, "Wardrobe", "teal", 20, 15, 140);
            PanelTag(bag, "Bag", "lilac", 20, 15, 140);
            PanelTag(characterSign, "Awards", "yellow", 20, 15, 140);
            Dot(questSign, 330 - 5 - 14 - 28, 5 + 8, newOrder ? 1 : 0, "New order badge");
            Dot(characterSign, 174 - 5 - 14 - 28, 5 + 8, Achievements.Claimable(save.Data), "Achievement badge");
            foreach (var pnl in new[] { questSign, shop, ward, bag, characterSign }) SkewEffect.Apply(pnl, -7, "Art", "Sunburst");

            // --- daily patch card (navy, cream rim, radius 16)
            int done = save.Data.quests.Count(q => Quests.Done(q)), total = Mathf.Max(1, save.Data.quests.Count);
            var dRoot = R(page, "Daily patch", 700, 568, 200, 120);
            var dCard = Pill(dRoot, "Daily card", 0, 0, 200, 120, Ink, Cream, 16); dCard.raycastTarget = true;
            T(dCard.transform, "Daily patch", 12, 8, 168, 26, 19, Hex("#FFC93C"));
            T(dCard.transform, done + " of " + total + " tasks done", 12, 40, 168, 20, 14, Cream, TextAnchor.MiddleLeft, false);
            RoundRect(dCard.transform, "Track", 12, 70, 168, 14, Hex("#4B47C4"));
            if (done > 0) RoundRect(dCard.transform, "Fill bar", 12, 70, Mathf.Max(14, 168f * done / total), 14, Hex("#FFC93C"));
            var db = dCard.gameObject.AddComponent<Button>(); db.targetGraphic = dCard; db.onClick.AddListener(() => { if (modal == null) { feel.Sound("click"); Show(0); } });
            SkewEffect.Apply(dRoot, -7);
            dRoot.gameObject.AddComponent<HoverLift>().lift = 4;

            // --- MEND! (Workshop.dc.html: yellow, border 5, radius 24, box-shadow 0 9px 0 ink,
            //     inset 0 -10px 0 rgba(ink,.16), inset 0 5px 0 rgba(255,255,255,.5); skewX(-7deg))
            bool resume = board != null && !won;
            var ctaRoot = R(page, "Main action holder", 928, 568, 330, 120);
            var ctaImg = CandyDraw.Sweet(ctaRoot, "Main action", 0, 0, 330 * K, 120 * K, Hex("#FFC93C"), 24 * K, 5 * K, 9 * K, 10 * K, 5 * K);
            ctaImg.raycastTarget = true; origins[ctaImg.transform] = new Vector2(5 * K, 5 * K);
            var cta = ctaImg.gameObject.AddComponent<Button>(); cta.targetGraphic = ctaImg; cta.transition = Selectable.Transition.None;
            cta.onClick.AddListener(() => { if (modal != null) return; feel.Sound("click"); if (resume) { selectedLevel = activeLevelIndex; Show(2); } else AcceptNextOrder(); });
            var big = Out(ctaImg.transform, resume ? "CONTINUE" : "MEND!", 0, 12, 320, 62, 52); big.name = "Main action title";
            ThickOutline.Add(big, 5f);
            int next = NextOrderIndex();
            string sub = resume && level != null ? "Order " + OrderNo(level) + " · " + level.name : next >= 0 ? "Order " + OrderNo(levels[next]) + " · " + levels[next].name : "Replay any order";
            T(ctaImg.transform, sub, 0, 72, 320, 22, 17, Ink, TextAnchor.MiddleCenter);
            SkewEffect.Apply(ctaRoot, -7);
            ctaRoot.gameObject.AddComponent<HoverLift>().lift = 5;
            Juice.Nudge(ctaRoot, 3.4f, 4);
            ApplyFeatureGates();   // tiles locked until their order, NEW badges (Unlock.dc.html)
            if (!MaybeWorkshopCoach()) MaybeShowUnlocks(); // after Level 3: Quilt Map spotlight first, then the unlock popup
        }

        /// <summary>Navy count chip in a hub panel's top-left corner (CSS .count: left 12, top 10, padding 3px 10px, 14 px).</summary>
        void CountChip(Transform clip, string text)
        {
            float w = text.Length * 14 * .58f + 20 + 4, h = 24;
            var chip = RoundRect(clip, "Count", 12 - 5, 10 - 5, w, h, Ink);
            var t = T(chip.transform, text, 0, 0, w, h, 14, Cream, TextAnchor.MiddleCenter); t.raycastTarget = false;
        }

        int BagCount()
        {
            int n = 4; // the four sewing tools
            for (int f = 1; f < Fabrics.All.Length; f++) if (Fabrics.Owned(save.Data, Fabrics.All[f])) n++;
            foreach (var id in new[] { 1, 2, 3 }) if (save.Data.completed.Contains(id)) n++;
            return n;
        }

        void SideSquare(string name, string tint, string icon, float top, Action action, int badge)
        {
            var root = R(page, name, 24, top, 72, 97);
            var sq = Box(root, "Candy/ui/square_" + tint, 0, 0, 72, 72); sq.name = "Plate"; sq.raycastTarget = true;
            Pic(sq.transform, "Candy/menu/" + icon, (72 - 8 - 34) / 2f, (72 - 8 - 34) / 2f, 34, 34);
            var lbl = Out(root, name, -20, 76, 112, 22, 17); lbl.raycastTarget = false;
            var b = root.gameObject.AddComponent<Button>(); b.targetGraphic = sq;
            var c = b.colors; c.fadeDuration = .2f; b.colors = c;
            b.onClick.AddListener(() => { if (modal != null) return; feel.Sound("click"); action(); });
            root.gameObject.AddComponent<HoverLift>().lift = 5;
            Dot(root, 72 + 8 - 28, -8, badge, name + " badge");
        }

        // ------------------------------------------------------------------ customers and their art
        // Level content comes from StoryBook (one entry per level): client face, after/before pictures, keepsake.
        static string FaceOf(string client) => StoryBook.ClientOf(client)?.face ?? "Candy/stickers/avatar_granny";
        /// <summary>A round character face (demo px) through the one shared CandyDraw.Portrait: fill disc, circular mask,
        /// one navy ring on top. Every round face in the Candy pages goes through here.</summary>
        RectTransform Face(Transform p, string name, string pic, float x, float y, float size, float ring, Color bg)
        {
            var o = O(p); return CandyDraw.Portrait(p, name, pic, x * K + o.x, y * K + o.y, size * K, ring * K, bg);
        }
        static Color ClientBg(string client) { var c = StoryBook.ClientOf(client); return c != null ? Hex(c.color) : Hex("#B48CF2"); }
        static string ArtOf(int levelId) => StoryBook.For(levelId).art;
        static string BeforeArtOf(int levelId) => StoryBook.For(levelId).artBefore;
        static string KeepsakeOf(int levelId) => StoryBook.For(levelId).keepsake;
        static string KeepsakeIcon(int levelId) => StoryBook.For(levelId).keepsakeIcon ?? "Candy/items/gift";

        /// <summary>Round face medallion (sticker cropped into a circle).</summary>
        void Face(Transform p, string path, float x, float y, float size, Color bg)
        {
            var disc = Box(p, "Candy/ui/card_mask", x, y, size, size, bg); disc.name = "Face";
            disc.sprite = GckArt.Load("Candy/ui/round_cream"); disc.type = Image.Type.Simple; disc.color = bg;
            var holder = R(p, "Face clip", x + 3, y + 3, size - 6, size - 6);
            var mask = holder.gameObject.AddComponent<Image>(); mask.sprite = GckArt.Load("Candy/ui/round_cream"); mask.color = bg;
            holder.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var pic = GckArt.Image(holder, path, -size * .1f * K, -size * .02f * K, (size - 6) * 1.2f * K, (size - 6) * 1.2f * K, true); pic.raycastTarget = false;
        }

        // ------------------------------------------------------------------ 0 · Daily Patches
        static readonly (string label, string icon, int coins, string fabric)[] LoginGifts =
        {
            ("20", "coin", 20, null), ("1 spool", "spool", 30, null), ("40", "coin", 40, null), ("1 hint", "hint", 30, null),
            ("60", "coin", 60, null), ("Gingham", "fabric", 0, "gingham"), ("Big box", "chest", 120, null),
        };
        bool LoginReady => save.Data.loginClaimDay != DateTime.Now.ToString("yyyy-MM-dd");

        void ClaimLogin()
        {
            if (!LoginReady) return;
            int day = save.Data.loginDay % 7; var gift = LoginGifts[day];
            string oldDay = save.Data.loginClaimDay; int oldIndex = save.Data.loginDay;
            save.Data.loginClaimDay = DateTime.Now.ToString("yyyy-MM-dd"); save.Data.loginDay = oldIndex + 1;
            if (gift.fabric != null && !save.Data.ownedItems.Contains("fabric_" + gift.fabric)) save.Data.ownedItems.Add("fabric_" + gift.fabric);
            int coins = gift.fabric != null && save.Data.ownedItems.Contains("fabric_" + gift.fabric) ? gift.coins : gift.coins;
            shownCoins = save.Data.coins; save.Data.coins += coins;
            if (!save.Save()) { save.Data.loginClaimDay = oldDay; save.Data.loginDay = oldIndex; save.Data.coins -= coins; Toast("Couldn't save the gift."); return; }
            feel.Sound("coin"); feel.Sound("sparkle", 1.1f, .7f);
            dailySaid = "Ha! Another gift for my favourite apprentice!";
            Show(0); FlyCoins(new Vector2(800, 260), coins);
            Toast(gift.fabric != null ? "Gingham fabric! It's in your fabric box." : "+" + coins + " coins!");
        }

        void DrawDailyCandy()
        {
            CandyBackdrop("workshop_room", .22f);
            Ellipse(40, 668, 240, 30, new Color(30 / 255f, 27 / 255f, 75 / 255f, .45f));
            Pose(page, "Candy/poses/bao_thumbs", -25, 144, 421, 548);
            // Daily.dc.html: Mr. Bao reacts to the last claim, otherwise the morning greeting.
            Speech(page, dailySaid ?? "Morning, little stitcher! A gift waits for you every day. Don't miss one!", 29, 128, 270);
            dailySaid = null;
            SubHeader("Daily Patches", "teal");

            var login = Box(page, "Candy/ui/panel_cream", 330, 104, 926, 250); login.name = "Login gifts";
            T(login.transform, "Login gifts", 22, 18, 300, 29, 24, Ink);
            var left = DateTime.Today.AddDays(1) - DateTime.Now;
            T(login.transform, "Come back every day · resets in " + left.ToString(@"hh\:mm\:ss"), 400, 22, 450, 24, 14, Sub, TextAnchor.MiddleRight, false);
            int today = save.Data.loginDay % 7; bool ready = LoginReady;
            float cw = (926 - 10 - 44 - 72) / 7f;
            for (int i = 0; i < 7; i++)
            {
                bool claimed = i < today || (i == today && !ready), isToday = i == today && ready;
                float x = 22 + i * (cw + 12), y = 18 + 29 + 12 - (isToday ? 4 : 0);
                var bg = isToday ? Hex("#FFC93C") : i == 6 ? Hex("#FFE0DA") : Color.white;
                var card = claimed ? DoneTile(login.transform, "Day " + (i + 1), x, y, cw, 168, 20, 5) : Tile(login.transform, "Day " + (i + 1), x, y, cw, 168, bg, 20, 5);
                T(card.transform, "Day " + (i + 1), 0, 10, cw - 8, 20, 16, Ink, TextAnchor.MiddleCenter);
                GiftIcon(card.transform, LoginGifts[i].icon, (cw - 8) / 2, 42 + 22);
                T(card.transform, LoginGifts[i].label, 0, 91, cw - 8, 21, 17, Ink, TextAnchor.MiddleCenter);
                string state = claimed ? "Claimed" : isToday ? "Claim!" : "Soon";
                float bw2 = state.Length * 13 * .6f + 20 + 6;
                var pill = Pill(card.transform, "State", (cw - 8 - bw2) / 2, 120, bw2, 22, claimed ? Hex("#2EC4B6") : isToday ? Color.white : Hex("#E4DCF7"), Ink, -1, 3);
                T(pill.transform, state, 0, -1, bw2 - 6, 16, 13, claimed ? Color.white : isToday ? Ink : Sub, TextAnchor.MiddleCenter);
                // Done look: faded content and a 70 px "GOT IT" stamp centred, its middle 79 px below the card top.
                if (claimed) { DoneFade(card); DoneStamp(card.transform, (cw - 8 - 70) / 2, 79 - 4 - 35, 70, "GOT IT"); }
                if (isToday) { Tap(card, ClaimLogin); if (!Tw.Instant) Tw.Pulse(card.transform, .03f, 1.2f); }
            }

            var tasks = Box(page, "Candy/ui/panel_cream", 330, 372, 926, 330); tasks.name = "Today's patches";
            T(tasks.transform, "Today's patches", 22, 16, 400, 29, 24, Ink);
            string[] cols = { "#FF7A6B", "#2EC4B6", "#B48CF2" };
            var quests = save.Data.quests.Take(3).ToList();
            for (int i = 0; i < quests.Count; i++)
            {
                var q = quests[i]; var def = Quests.Def(q.id); if (def == null) continue;
                bool full = Quests.Done(q), got = q.claimed;
                float rowY = 16 + 29 + 10 + i * 82;
                var row = got ? DoneTile(tasks.transform, "Quest " + q.id, 22, rowY, 872, 72, 20, 0) : Tile(tasks.transform, "Quest " + q.id, 22, rowY, 872, 72, Color.white, 20, 0);
                var ic = Pill(row.transform, "Icon", 14, 8, 48, 48, Hex(cols[i]), Ink, 14, 4);
                var title = T(row.transform, def.title, 78, 9, 475, 23, 19, Ink);
                if (got) Strike(row.transform, title, 78, 9, 475, 23);
                InkBar(row.transform, 78, 38, 475, 16, def.target == 0 ? 0 : (float)q.progress / def.target, Hex(cols[i]));
                T(row.transform, Mathf.Min(q.progress, def.target) + "/" + def.target, 569, 20, 60, 24, 17, Ink, TextAnchor.MiddleCenter);
                var chip = Pill(row.transform, "Reward", 645, 14, 85, 36, Hex("#FFE8A3"), Ink, 14, 3);
                Pill(chip.transform, "Coin", 7, 4, 22, 22, Hex("#FFC93C"), Ink, -1, 3);
                T(chip.transform, "+" + def.reward, 35, 0, 44, 30, 17, Ink);
                string id = q.id;
                // Claimed: the Claim/Go button gives way to a 64 px "DONE" stamp in the same 104 × 50 slot.
                if (got) { DoneFade(row); DoneStamp(row.transform, 746 + (104 - 64) / 2f, 7 + (50 - 64) / 2f, 64, "DONE"); continue; }
                var b = Btn(row.transform, full ? "Claim" : "Go", full ? "yellow" : "cream", 746, 7, 104, 50, 19,
                    () => { if (full) ClaimQuest(id); else Show(12); }, true);
                b.name = "Quest action " + id;
            }
        }
        /// <summary>Login gift shapes from the demo: coin disc, spool, hint ring, gingham swatch, chest.</summary>
        void GiftIcon(Transform p, string kind, float cx, float cy)
        {
            switch (kind)
            {
                case "coin": Pill(p, "Coin", cx - 22, cy - 22, 44, 44, Hex("#FFC93C"), Ink, -1, 4); break;
                case "spool": Pill(p, "Spool", cx - 15, cy - 22, 30, 44, Hex("#FF7A6B"), Ink, 8, 4); break;
                case "hint": { var o = Pill(p, "Hint", cx - 22, cy - 22, 44, 44, Hex("#FFC93C"), Ink, -1, 4); Pill(o.transform, "Hole", 6, 6, 24, 24, Cream, Hex("#FFC93C"), -1, 0); break; }
                case "fabric": { var f = Pill(p, "Fabric", cx - 22, cy - 22, 44, 44, Hex("#2EC4B6"), Ink, 10, 4); var fill = f.transform.Find("Fill").GetComponent<Image>(); fill.gameObject.AddComponent<Mask>(); var g = GckArt.Image(fill.transform, "Candy/patterns/gingham", 0, 0, 36 * K, 36 * K); g.type = Image.Type.Tiled; g.pixelsPerUnitMultiplier = 2.4f; g.raycastTarget = false; break; }
                case "chest": { var c = Pill(p, "Chest", cx - 28, cy - 22, 56, 44, Hex("#C98B5A"), Ink, 10, 4); Fill(c.transform, "Lid", 0, 0, 48, 10, Hex("#E3A974")); break; }
            }
        }

        // ------------------------------------------------------------------ 6 · Wardrobe
        static readonly string[][] OutfitNames =
        {
            new[] { "Plum Apron", "Sunny Apron", "Mint Apron", "Coral Apron", "Denim Apron", "Rose Apron", "Night Apron", "Star Apron", "Lilac Apron", "Leaf Apron", "Cocoa Apron", "Rainbow Apron" },
            new[] { "Red Bow", "Yellow Bow", "Teal Bow", "Pink Bow", "Star Clip", "Spool Clip", "Plum Bow", "Sky Bow", "Leaf Clip", "Heart Clip", "Gold Bow", "Velvet Bow" },
            new[] { "Polka Scarf", "Sunny Scarf", "Mint Scarf", "Coral Scarf", "Denim Scarf", "Rose Scarf", "Night Scarf", "Star Scarf", "Lilac Scarf", "Leaf Scarf", "Cocoa Scarf", "Knit Scarf" },
        };
        static readonly string[] HeroPoseNames = { "proud", "wave", "think", "cheer", "oops" };
        bool OutfitOwned(int tab, int i) => (tab == 0 && i < 3) || i == 0 || save.Data.ownedItems.Contains("outfit_" + tab + "_" + i);
        int Worn(int tab) { var w = save.Data.worn.FirstOrDefault(s => s.StartsWith(tab + ":")); return w != null && int.TryParse(w.Substring(2), out var v) ? v : (tab == 0 ? 1 : -1); }
        void SetWorn(int tab, int i) { save.Data.worn.RemoveAll(s => s.StartsWith(tab + ":")); save.Data.worn.Add(tab + ":" + i); }
        static int OutfitPrice(int i) => 40 + i * 10;
        int Rank => Mathf.Min(levels.Count, save.Data.completed.Count + 1);

        void DrawWardrobeCandy()
        {
            CandyBackdrop("workshop_room", .22f);
            SubHeader("Wardrobe", "teal");
            var rug = Tile(page, "Rug", 60, 560, 380, 110, Hex("#FF7A6B"), 55, 8, 5);
            foreach (var im in rug.GetComponentsInChildren<Image>()) if (im.name == "Rug" || im.name == "Fill") im.pixelsPerUnitMultiplier = 14f / (55 * K);
            var rf = rug.transform.Find("Fill").GetComponent<Image>(); rf.gameObject.AddComponent<Mask>();
            var dots = GckArt.Image(rf.transform, "Candy/patterns/polka", 0, 0, 370 * K, 100 * K); dots.type = Image.Type.Tiled; dots.color = Hex("#FFB3A8"); dots.pixelsPerUnitMultiplier = 1.6f; dots.raycastTarget = false;
            Pose(page, "Candy/poses/mai_" + HeroPoseNames[wardrobePose], 30, 120, 440, 500);
            for (int i = 0; i < 5; i++)
            {
                int pose = i;
                var d = Pill(page, "Pose dot " + i, 40 + i * 30, 104, 22, 22, i == wardrobePose ? Hex("#FFC93C") : Cream, Ink, -1, 4);
                Tap(d, () => { wardrobePose = pose; feel.Sound("tick"); Show(6); });
            }
            Out(page, "Tap a dot to pose", 200, 99, 230, 26, 18, TextAnchor.MiddleLeft);

            var panel = Box(page, "Candy/ui/panel_cream", 500, 100, 756, 596); panel.name = "Wardrobe sheet";
            PageTabs(panel.transform, new[] { "Aprons", "Hair clips", "Scarves" }, wardrobeTab, 24, 20, "teal", t => { wardrobeTab = t; wardrobeSel = 0; Show(6); });
            float cw = (756 - 10 - 48 - 42) / 4f;
            string[] cols = { "#5B3FA8", "#FFC93C", "#5ED3A8", "#FF7A6B", "#3D5BD9", "#F78FC4", "#2E2A7A", "#FFE08A", "#B48CF2", "#6CC24A", "#9A6B4F", "#E8484F" };
            for (int i = 0; i < 12; i++)
            {
                int index = i;
                bool own = OutfitOwned(wardrobeTab, i), worn = Worn(wardrobeTab) == i, sel = wardrobeSel == i, locked = i >= 9 && Rank < 6;
                float x = 24 + (i % 4) * (cw + 14), y = 20 + 50 + 14 + (i / 4) * (122 + 14);
                if (sel) SelRing(panel.transform, x, y, cw, 122, 20);
                var card = Tile(panel.transform, OutfitNames[wardrobeTab][i], x, y, cw, 122, sel ? Hex("#FFE8A3") : Color.white, 20, 4);
                if (locked) foreach (var g in card.GetComponentsInChildren<Graphic>()) { var c = g.color; c.a *= .6f; g.color = c; }
                Pic(card.transform, "Candy/outfits/o" + wardrobeTab + "_" + i, (cw - 8 - 56) / 2, 4, 56, 56);
                T(card.transform, OutfitNames[wardrobeTab][i], 2, 62, cw - 12, 18, 14, Ink, TextAnchor.MiddleCenter);
                string tag = worn ? "Wearing" : own ? "Owned" : locked ? "Lv 6" : OutfitPrice(i) + " coins";
                float tw = tag.Length * 12 * .6f + 16 + 4;
                var pill = Pill(card.transform, "Tag", (cw - 8 - tw) / 2, 84, tw, 20, worn ? Hex("#2EC4B6") : own ? Color.white : locked ? Hex("#D9D6EA") : Hex("#FFE8A3"), Ink, -1, 2);
                T(pill.transform, tag, 0, -1, tw - 4, 16, 12, worn ? Color.white : locked ? Sub : Ink, TextAnchor.MiddleCenter);
                Tap(card, () => { wardrobeSel = index; feel.Sound("tick"); Show(6); });
            }
            string Name(int tab) { int w = Worn(tab); return w >= 0 ? OutfitNames[tab][w] : null; }
            var wearing = string.Join(" · ", new[] { Name(0), Name(1), Name(2) }.Where(n => n != null));
            bool selOwn = OutfitOwned(wardrobeTab, wardrobeSel), selLocked = wardrobeSel >= 9 && Rank < 6, selWorn = Worn(wardrobeTab) == wardrobeSel;
            string eqText = selLocked ? "Locked" : selOwn ? (selWorn ? "Wearing" : "Wear it") : "Buy " + OutfitPrice(wardrobeSel);
            float eqW = eqText.Length * 22 * .56f + 80 + 8, favW = 10 * 20 * .56f + 52 + 8;
            float right = 756 - 10 - 24, by = 596 - 10 - 20 - 58;
            var wl = T(panel.transform, "Wearing: <color=#1E1B4B>" + wearing + "</color>", 24, by, right - eqW - favW - 28 - 24, 58, 15, BodyInk, TextAnchor.MiddleLeft, false); wl.supportRichText = true;
            Btn(panel.transform, "Favourites", "lilac", right - eqW - 14 - favW, by, favW, 58, 20, () => Toast("Saved to your favourite looks!"), false);
            var eq = Btn(panel.transform, eqText, "green", right - eqW, by, eqW, 58, 22, () =>
            {
                if (selLocked || selWorn) return;
                if (!selOwn)
                {
                    if (save.Data.coins < OutfitPrice(wardrobeSel)) { Toast("Not enough coins yet."); feel.Sound("tick", .8f); return; }
                    if (!save.PurchaseItem("outfit_" + wardrobeTab + "_" + wardrobeSel, OutfitPrice(wardrobeSel))) { Toast("Couldn't save the purchase."); return; }
                    feel.Sound("coin");
                }
                SetWorn(wardrobeTab, wardrobeSel); save.Save(); feel.Sound("sparkle"); Show(6);
            }, false);
            eq.name = "Wardrobe action";
        }
        /// <summary>Page tabs (CSS: height 50, padding 0 24, font 20, gap 10; active tinted, others white).</summary>
        void PageTabs(Transform p, string[] labels, int active, float x, float y, string activeTint, Action<int> pick)
        {
            float cx = x;
            for (int i = 0; i < labels.Length; i++)
            {
                int tab = i; float tw = labels[i].Length * 20 * .56f + 48 + 8;
                var b = Btn(p, labels[i], i == active ? activeTint : "white", cx, y, tw, 50, 20, () => { if (tab != active) { feel.Sound("tick"); pick(tab); } }, false);
                b.name = "Tab " + labels[i];
                cx += tw + 10;
            }
        }

        // ------------------------------------------------------------------ 11 · Bag (Fabric Box)
        void DrawBagCandy()
        {
            CandyBackdrop("workshop_room", .22f);
            SubHeader("Fabric Box", "lilac");
            var panel = Box(page, "Candy/ui/panel_cream", 30, 100, 770, 596); panel.name = "Bag sheet";
            PageTabs(panel.transform, new[] { "Fabrics", "Tools", "Keepsakes" }, bagTab, 24, 20, "lilac", t => { bagTab = t; bagSel = 0; bagPage = 0; Show(11); });
            var items = new List<(string name, string icon, string count, string desc, int fabric, string color)>();
            string[] descs = { "A fabric you own. Pick it while sewing to give your patches this look. Thread colours are always free!", "A handy tool. Use it during a puzzle when you are stuck.", "A little thank-you gift from someone you helped. It lives in your Memory Album too." };
            if (bagTab == 0)
                for (int f = 1; f < Fabrics.All.Length; f++) { var fab = Fabrics.All[f]; if (Fabrics.Owned(save.Data, fab)) items.Add((fab.name, null, "Owned", descs[0], f, fab.bg)); }
            else if (bagTab == 1)
            {
                items.Add(("Hint needle", "Candy/items/hint_needle", "×2", descs[1], -1, "#FFF6E3"));
                items.Add(("Lucky thimble", "Candy/items/thimble", "×1", descs[1], -1, "#FFC93C"));
                items.Add(("Seam ripper", "Candy/items/seam_ripper", "×3", descs[1], -1, "#FF7A6B"));
                items.Add(("Measuring tape", "Candy/items/tape", "×1", descs[1], -1, "#6CC24A"));
            }
            else
                foreach (var l in levels) if (save.Data.completed.Contains(l.id) && KeepsakeOf(l.id) != null)
                {
                    // Bag.dc.html: "A thank-you from <client> for mending the <item>. It lives in your Memory Album too."
                    var cl = StoryBook.ClientFor(l.id); var st = StoryBook.For(l.id);
                    string thing = st.item ?? "order";
                    foreach (var pre in new[] { "her ", "his ", "the ", "a ", "an " }) if (thing.StartsWith(pre)) { thing = thing.Substring(pre.Length); break; }
                    string desc = "A thank-you from " + st.client + " for mending the " + thing + ". It lives in your Memory Album too.";
                    items.Add((KeepsakeOf(l.id), KeepsakeIcon(l.id), "×1", desc, -1, cl != null ? cl.color : "#FFC93C"));
                }
            bagSel = Mathf.Clamp(bagSel, 0, Mathf.Max(0, items.Count - 1));
            // 15 slots (5 × 3) per page; more items get page arrows with "Page x / y" under the grid.
            const int perPage = 15;
            int pages = Mathf.Max(1, Mathf.CeilToInt(items.Count / (float)perPage));
            bagPage = Mathf.Clamp(bagPage, 0, pages - 1);
            float cw = (770 - 10 - 48 - 56) / 5f;
            for (int s = 0; s < perPage; s++)
            {
                int i = bagPage * perPage + s;
                float x = 24 + (s % 5) * (cw + 14), y = 20 + 50 + 14 + (s / 5) * (112 + 14);
                if (i >= items.Count)
                {
                    var e = Pill(panel.transform, "Empty slot", x, y, cw, 112, Hex("#FFFBF2"), Hex("#D8C3A5"), 20, 3);
                    continue;
                }
                int index = i; var it = items[i];
                if (i == bagSel) SelRing(panel.transform, x, y, cw, 112, 20);
                var card = Tile(panel.transform, it.name, x, y, cw, 112, i == bagSel ? Hex("#FFE8A3") : Color.white, 20, 4);
                BagIcon(card.transform, it.fabric, it.icon, it.color, (cw - 8 - 54) / 2, (104 - 54) / 2, 54);
                float bw2 = it.count.Length * 15 * .6f + 16;
                var badge = RoundRect(card.transform, "Count", cw - 8 - 8 - bw2, 104 - 6 - 20, bw2, 20, Ink);
                T(badge.transform, it.count, 0, -1, bw2, 20, 15, Color.white, TextAnchor.MiddleCenter);
                Tap(card, () => { bagSel = index; feel.Sound("tick"); Show(11); });
            }
            if (pages > 1)
            {
                float py = 20 + 50 + 14 + 3 * (112 + 14) + 6, mid = (770 - 10) / 2f;
                var prev = Btn(panel.transform, "‹", "cream", mid - 120 - 60, py, 60, 46, 26, () => { if (bagPage > 0) { bagPage--; feel.Sound("page", 1.1f, .6f); Show(11); } }, false);
                prev.name = "Previous page"; prev.interactable = bagPage > 0;
                T(panel.transform, "Page " + (bagPage + 1) + " / " + pages, mid - 110, py + 6, 220, 30, 18, Ink, TextAnchor.MiddleCenter);
                var next = Btn(panel.transform, "›", "cream", mid + 120, py, 60, 46, 26, () => { if (bagPage < pages - 1) { bagPage++; feel.Sound("page", 1.1f, .6f); Show(11); } }, false);
                next.name = "Next page"; next.interactable = bagPage < pages - 1;
            }
            var detail = Box(page, "Candy/ui/panel_cream", 830, 100, 426, 350); detail.name = "Bag detail";
            if (items.Count > 0)
            {
                var it = items[bagSel];
                BagIcon(detail.transform, it.fabric, it.icon, it.color, 26, 22, 96);
                bool two = it.name.Length * 26 * .55f > 240;
                T(detail.transform, it.name, 26 + 96 + 18, 22 + (two ? 6 : 22), 240, two ? 56 : 28, 26, Ink, TextAnchor.UpperLeft);
                float cwid = it.count.Length * 16 * .6f + 20 + 6;
                var chip = Pill(detail.transform, "Count chip", 26 + 96 + 18, 22 + (two ? 68 : 56), cwid, 26, Hex("#FFE8A3"), Ink, 10, 3);
                T(chip.transform, it.count, 0, -1, cwid - 6, 20, 16, Ink, TextAnchor.MiddleCenter);
                T(detail.transform, it.desc, 26, 22 + 96 + 10, 364, 90, 15, BodyInk, TextAnchor.UpperLeft, false).lineSpacing = 1.15f;
            }
            else T(detail.transform, bagTab == 2 ? "Mend orders to collect keepsakes." : "Nothing here yet.", 26, 60, 364, 80, 18, Sub, TextAnchor.MiddleCenter);
            if (bagTab == 0) Btn(detail.transform, "Open My Fabrics", "yellow", 26, 350 - 10 - 22 - 58, 364, 58, 21, () => Show(MyFabricsScreen)).name = "My Fabrics";
            else Btn(detail.transform, "Sew with it", "yellow", 26, 350 - 10 - 22 - 58, 364, 58, 21, () => { if (board != null && !won) { selectedLevel = activeLevelIndex; Show(2); } else Show(12); });
            Pose(page, "Candy/poses/bao_wink", 1000, 440, 300, 290, false, false, true);
            var sp = Speech(page, "Running low? Psst, my shop has fresh stock!", 830, 520, 190, 14);
            var card2 = sp.transform.parent;
            var link = T(card2, "Visit the shop ›", 12, 66, 160, 20, 14, Hex("#FF7A6B"));
            Tap(link, () => Show(8)); link.name = "Visit the shop";
            Fit(card2.GetComponent<Image>(), 830 * K, 520 * K, 190 * K, 104 * K);
        }
        /// <summary>Bag slot icon: fabric swatch, or the item on a coloured disc.</summary>
        void BagIcon(Transform p, int fabric, string icon, string color, float x, float y, float size)
        {
            if (fabric >= 0) { FabricSwatch(p, fabric, x, y, size, size); return; }
            var disc = Pill(p, "Disc", x, y, size, size, Hex(color), Ink, -1, 4);
            Pic(disc.transform, icon, size * .1f, size * .1f, size * .8f - 8, size * .8f - 8);
        }

        /// <summary>Fabric swatch (CSS: border 4, radius 16, base colour + pattern; optional folded corner).</summary>
        void FabricSwatch(Transform p, int fabric, float x, float y, float w, float h, bool fold = false)
        {
            var f = Fabrics.Get(fabric);
            var box = Pill(p, "Swatch", x, y, w, h, Hex(f.bg), Ink, Mathf.Min(16, w / 4), 4);
            var fill = box.transform.Find("Fill").GetComponent<Image>();
            fill.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            if (fabric > 0 && GckArt.Load("Candy/patterns/" + f.id) != null)
            {
                var pat = GckArt.Image(fill.transform, "Candy/patterns/" + f.id, 0, 0, (w - 8) * K, (h - 8) * K); pat.type = Image.Type.Tiled; pat.pixelsPerUnitMultiplier = 1.6f; pat.raycastTarget = false;
                pat.color = f.id == "lace" ? Hex("#B48CF2") : f.id == "stars" ? Hex("#FFC93C") : new Color(1, 1, 1, .9f);
            }
            if (fold) Pic(box.transform, "Candy/menu/fold", w - 8 - 30 + 2, h - 8 - 30 + 2, 30, 30);
        }
        void FabricSwatch(Transform p, int fabric, float x, float y, float size) => FabricSwatch(p, fabric, x, y, size, size);

        // ------------------------------------------------------------------ 7 · Awards
        sealed class AwardView { public string id, title, desc, color; public int prog, target, reward = 25; public bool claimed, ready, real; }
        /// <summary>Awards v3 (Awards.dc.html): all 18 awards live in Achievements.All, six per tab.</summary>
        List<AwardView> AwardViews(int tab)
        {
            var d = save.Data;
            return Achievements.InTab(tab).Select(a => new AwardView
            {
                id = a.id, title = a.title, desc = a.desc, color = a.color, prog = Achievements.Progress(d, a), target = a.target, reward = a.reward,
                claimed = Achievements.Claimed(d, a), ready = Achievements.Ready(d, a), real = true,
            }).ToList();
        }
        void ClaimAward(AwardView a)
        {
            if (!a.ready) return;
            if (a.real) { ClaimAchievement(a.id); return; }
            save.Data.achievementsClaimed.Add(a.id); shownCoins = save.Data.coins; save.Data.coins += a.reward;
            if (!save.Save()) { save.Data.achievementsClaimed.Remove(a.id); save.Data.coins -= a.reward; Toast("Couldn't save the award."); return; }
            feel.Sound("coin"); feel.Sound("sparkle"); Show(7); FlyCoins(new Vector2(900, 450), a.reward); Toast(a.title + "! +" + a.reward + " coins");
        }

        void DrawAwardsCandy()
        {
            CandyBackdrop("workshop_room", .22f);
            Ellipse(60, 668, 260, 30, new Color(30 / 255f, 27 / 255f, 75 / 255f, .45f));
            Pose(page, "Candy/poses/mai_cheer", -52, 17, 457, 686);
            SubHeader("Awards", "coral");
            int got = 0, all = 0;
            for (int t = 0; t < 3; t++) foreach (var a in AwardViews(t)) { all++; if (a.claimed) got++; }
            var counter = Pill(page, "Awards earned", 40, 108, 196, 72, Ink, Cream, 22);
            Pic(counter.transform, "Candy/menu/star", 14, 15, 34, 34);
            T(counter.transform, got + " / " + all, 60, 10, 120, 26, 26, Cream);
            T(counter.transform, "awards earned", 60, 37, 120, 18, 13, Hex("#C9C3FF"), TextAnchor.MiddleLeft, false);

            var panel = Box(page, "Candy/ui/panel_cream", 380, 100, 876, 596); panel.name = "Awards sheet";
            PageTabs(panel.transform, new[] { "Sewing", "Collecting", "Friends" }, awardsTab, 22, 20, "coral", t => { awardsTab = t; Show(7); });
            var list = AwardViews(awardsTab);
            float cw = (876 - 10 - 44 - 14) / 2f;
            for (int i = 0; i < list.Count && i < 6; i++)
            {
                var a = list[i];
                float x = 22 + (i % 2) * (cw + 14), y = 84 + (i / 2) * (142 + 14);
                var card = a.claimed ? Pill(panel.transform, "Award " + a.id, x, y, cw, 142, DoneFace, DoneRim, 22, 4)
                                     : Pill(panel.transform, "Award " + a.id, x, y, cw, 142, a.ready ? Hex("#FFF3C9") : Color.white, Ink, 22, 4);
                bool full = a.prog >= a.target;
                RoundRect(card.transform, "Medal drop", 14, 35 + 4, 64, 64, Ink);
                var medal = Pill(card.transform, "Medal", 14, 35, 64, 64, full ? Hex(a.color) : Hex("#D9D6EA"), Ink, -1, 4);
                Pic(medal.transform, "Candy/menu/star", 8, 8, 40, 40);
                // Claimed: content padded 84 px on the right for the stamp, no claim button.
                float cx = 92, cwid = cw - 8 - 92 - (a.claimed ? 84 : 14);
                int lines = Mathf.Clamp(Mathf.CeilToInt(a.desc.Length * 13 * .55f / cwid), 1, 2);
                float total = 20 + 5 + lines * 16.5f + 5 + 38, ty = (134 - total) / 2;
                T(card.transform, a.title, cx, ty, cwid, 20, 18, Ink);
                T(card.transform, a.desc, cx, ty + 25, cwid, lines * 16.5f, 13, BodyInk, TextAnchor.UpperLeft, false);
                float ry = ty + 25 + lines * 16.5f + 5;
                if (a.claimed)
                {
                    InkBar(card.transform, cx, ry + 12, cwid, 14, (float)a.prog / a.target, Hex(a.color));
                    DoneFade(card);
                    DoneStamp(card.transform, cw - 8 - 14 - 78, (142 - 8 - 78) / 2f, 78, "CLAIMED");
                    continue;
                }
                string label = a.ready ? "Claim" : a.prog + "/" + a.target;
                float bw2 = Mathf.Max(84, label.Length * 15 * .58f + 24 + 6);
                InkBar(card.transform, cx, ry + 12, cwid - bw2 - 8, 14, (float)a.prog / a.target, Hex(a.color));
                var av = a;
                var b = Btn(card.transform, label, a.ready ? "yellow" : "white", cx + cwid - bw2, ry, bw2, 38, 15, () => ClaimAward(av), false);
                b.name = "Claim " + a.id;
            }
        }

        // ------------------------------------------------------------------ 13 · Memory Album
        static readonly string[] AlbumColors = { "#FF7A6B", "#2EC4B6", "#FFC93C", "#B48CF2", "#6CC24A", "#FF7A6B" };
        static readonly string[] AlbumPatterns = { "polka", "stripes", "gingham", "polka", "stripes", "gingham" };
        void AlbumPic(Transform p, DemoLevel l, int i, float x, float y, float w, float h, bool has, float pad)
        {
            if (!has) { Pill(p, "Empty picture", x, y, w, h, Hex("#EFEAFB"), Hex("#C9B8E8"), 12, 3); return; }
            var box = Pill(p, "Picture", x, y, w, h, Hex(AlbumColors[i % 6]), Ink, 12, 3);
            var fill = box.transform.Find("Fill").GetComponent<Image>(); fill.gameObject.AddComponent<Mask>();
            var pat = GckArt.Image(fill.transform, "Candy/patterns/" + AlbumPatterns[i % 6], 0, 0, (w - 6) * K, (h - 6) * K); pat.type = Image.Type.Tiled; pat.pixelsPerUnitMultiplier = 1.8f; pat.color = new Color(1, 1, 1, .55f); pat.raycastTarget = false;
            var art = ArtOf(l.id);
            if (art != null) { var im = Pic(box.transform, art, pad, pad, w - 6 - 2 * pad, h - 6 - 2 * pad); im.preserveAspect = true; }
            else PreviewLevel(box.transform, l, (pad + 3) * K, (pad + 3) * K, (w - 6 - 2 * pad) * K, (h - 6 - 2 * pad) * K, true, false);
        }

        void DrawAlbumCandy()
        {
            CandyBackdrop("workshop_room", .22f);
            SubHeader("Memory Album", "berry", false);
            RoundRect(page, "Book drop", 30, 110, 1226, 600, Ink, 34);
            var book = Pill(page, "Album book", 30, 100, 1226, 600, Hex("#C2185B"), Ink, 34, 5);
            // Every level, grouped by the game's chapters (Chapters / ChapterNames from levels.json). albumSel = level id.
            var byChapter = Chapters.Select(ids => ids.Select(id => levels.FirstOrDefault(l => l.id == id)).Where(l => l != null).ToList()).ToList();
            if (byChapter.Count == 0) byChapter.Add(levels.ToList());
            bool Mended(DemoLevel l) => l != null && save.Data.completed.Contains(l.id);
            var selLevel = levels.FirstOrDefault(l => l.id == albumSel);
            if (!Mended(selLevel)) { selLevel = levels.FirstOrDefault(Mended); albumSel = selLevel != null ? selLevel.id : -1; }
            if (albumTab < 0 || albumTab >= byChapter.Count) albumScroll = 0;
            if (albumTab < 0 || albumTab >= byChapter.Count) albumTab = selLevel != null ? Mathf.Max(0, byChapter.FindIndex(c => c.Contains(selLevel))) : 0;
            var shown = byChapter[albumTab];

            var left = Pill(book.transform, "Album left page", 16, 16, 590, 558, Cream, Ink, 22, 4);
            T(left.transform, "Mended memories", 24, 20, 330, 29, 24, Ink);
            T(left.transform, levels.Count(Mended) + " / " + levels.Count + " mended", 360, 24, 198, 22, 15, Sub, TextAnchor.MiddleRight, false);
            // Chapter tabs: the chapter's colour when active, cream otherwise.
            float tabW = (590 - 8 - 48 - (byChapter.Count - 1) * 8) / byChapter.Count;
            for (int c = 0; c < byChapter.Count; c++)
            {
                int tab = c; bool on = c == albumTab;
                string label = c < ChapterNames.Length ? ChapterNames[c] : "Chapter " + (c + 1);
                var tabImg = Pill(left.transform, "Chapter tab " + (c + 1), 24 + c * (tabW + 8), 56, tabW, 34, on ? Hex(PieceColors[c % PieceColors.Length]) : Cream, Ink, -1, 3);
                if (on) Out(tabImg.transform, label, 0, -1, tabW - 6, 28, 15); else T(tabImg.transform, label, 0, -1, tabW - 6, 28, 15, Ink, TextAnchor.MiddleCenter);
                if (!on) Tap(tabImg, () => { feel.Sound("page", 1.1f, .6f); albumTab = tab; albumScroll = 0; var first = byChapter[tab].FirstOrDefault(Mended); if (first != null) albumSel = first.id; Show(13); });
            }
            // 3-column grid of the chapter's cards, always at the old square-ish size (167 x 155).
            // When a chapter has more than 3 rows (10 orders per chapter) the grid scrolls down inside the page
            // instead of squashing the cards: drag, mouse wheel or the little candy scrollbar on the right.
            int rows = Mathf.Max(1, Mathf.CeilToInt(shown.Count / 3f));
            const float gridTop = 100, viewX = 10, viewBottom = 540, gapY = 16, cardH = 155, padT = 10, padB = 18;
            float viewH = viewBottom - gridTop + padT, picH = cardH - 8 - 8 - 18 - 8 - 5;
            float cw = (590 - 8 - 48 - 32) / 3f;
            float contentH = padT + rows * cardH + (rows - 1) * gapY + padB;
            bool scrolls = contentH > viewH + .5f;
            float viewW = 590 - 2 * viewX - (scrolls ? 4 : 0);
            var view = R(left.transform, "Memory grid view", viewX, gridTop - padT, viewW, viewH);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0); // catches drags on the gaps between cards
            var content = R(view, "Memory grid", 0, 0, viewW, Mathf.Max(contentH, viewH));
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0, 1);
            float maxScroll = Mathf.Max(0, contentH - viewH);
            albumScroll = Mathf.Clamp(albumScroll, 0, maxScroll);
            content.anchoredPosition = new Vector2(0, albumScroll * K);
            float[] tilt = { -2, 1.5f, -1, 2, -1.5f, 1 };
            for (int i = 0; i < shown.Count; i++)
            {
                var l = shown[i]; bool has = Mended(l); int id = l.id;
                int li = levels.IndexOf(l);
                float x = 24 - viewX + (i % 3) * (cw + 16), y = padT + (i / 3) * (cardH + gapY);
                var holder = R(content, "Memory " + l.id, x, y, cw, cardH, tilt[i % 6]);
                if (id == albumSel) SelRing(holder, 0, 0, cw, cardH, 16, 3);
                var card = Tile(holder, "Card", 0, 0, cw, cardH, Color.white, 16, 5);
                AlbumPic(card.transform, l, li, 8, 8, cw - 8 - 16, picH, has, 6);
                T(card.transform, has ? l.name : "???", 2, 8 + picH + 6, cw - 12, 18, 15, Ink, TextAnchor.MiddleCenter);
                // Not mended yet: an empty picture slot and "???" (locked orders are a little fainter still).
                if (!has) { float fade = Unlocked(l) ? .85f : .6f; foreach (var g in holder.GetComponentsInChildren<Graphic>()) { var c = g.color; c.a *= fade; g.color = c; } }
                else Tap(card, () => { albumSel = id; feel.Sound("page", 1.1f, .6f); Show(13); });
            }
            if (scrolls)
            {
                var sr = view.gameObject.AddComponent<ScrollRect>();
                sr.content = content; sr.viewport = view; sr.horizontal = false; sr.vertical = true;
                sr.movementType = ScrollRect.MovementType.Elastic; sr.elasticity = .12f; sr.inertia = true; sr.decelerationRate = .12f;
                sr.scrollSensitivity = 40;
                // Candy scrollbar: a soft lilac track with an ink-edged berry thumb.
                float trackX = 590 - 4 - 16, trackY = gridTop + 4, trackH = viewBottom - gridTop - 8;
                var track = Pill(left.transform, "Album scroll track", trackX, trackY, 12, trackH, Hex("#EFEAFB"), Hex("#C9B8E8"), -1, 2);
                track.raycastTarget = true;
                var area = R(track.transform, "Sliding area", 0, 0, 8, trackH - 4);
                var thumb = RoundRect(area, "Album scroll thumb", 0, 0, 8, trackH - 4, Ink, -1); thumb.raycastTarget = true;
                var trt = thumb.rectTransform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.sizeDelta = Vector2.zero; trt.anchoredPosition = Vector2.zero;
                var berry = Fill(thumb.transform, "Fill", 2, 2, 4, 4, Hex("#F78FC4")); Shape(berry, -1, 2 * K);
                var brt = berry.rectTransform; brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = new Vector2(2 * K, 2 * K); brt.offsetMax = new Vector2(-2 * K, -2 * K);
                var bar = track.gameObject.AddComponent<Scrollbar>();
                bar.direction = Scrollbar.Direction.BottomToTop; bar.handleRect = trt; bar.targetGraphic = thumb; bar.transition = Selectable.Transition.None;
                sr.verticalScrollbar = bar; sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
                sr.onValueChanged.AddListener(_ => albumScroll = Mathf.Clamp(content.anchoredPosition.y / K, 0, maxScroll));
            }
            else albumScroll = 0;
            RoundRect(book.transform, "Spine", 606, 10, 14, 570, Ink, 7);
            var right = Pill(book.transform, "Album right page", 620, 16, 586, 558, Cream, Ink, 22, 4);
            var clip = R(right.transform, "Right page clip", 0, 0, 578, 550); clip.gameObject.AddComponent<RectMask2D>();
            if (selLevel != null && Mended(selLevel))
            {
                var l = selLevel; var story = StoryBook.For(l.id);
                AlbumPic(clip, l, levels.IndexOf(l), 28, 24, 150, 150, true, 8);
                bool two = l.name.Length * 28 * .55f > 280;
                T(clip, l.name, 196, 24, 280, two ? 60 : 30, 28, Ink, TextAnchor.UpperLeft);
                float fy = 24 + (two ? 60 : 30) + 8;
                Face(clip, "Face", FaceOf(story.client), 196, fy, 46, 3, ClientBg(story.client));
                T(clip, "For " + (story.client == "Granny Lanh" ? "Granny" : story.client), 196 + 46 + 8, fy, 220, 46, 15, Sub, TextAnchor.MiddleLeft, false);
                Fill(clip, "Dashes", 28, 186, 330, 3, Hex("#F4B9A6"));
                var mem = T(clip, StoryBook.Memory(l.id), 28, 201, 330, 120, 16, BodyInk, TextAnchor.UpperLeft, false); mem.lineSpacing = 1.2f;
                var ks = KeepsakeOf(l.id);
                if (ks != null)
                {
                    float kw = Mathf.Min(300, ks.Length * 15 * .56f + 90 + 24 + 6);
                    var chip = Pill(clip, "Keepsake", 28, 330, kw, 52, Color.white, Ink, 16, 3);
                    Pic(chip.transform, KeepsakeIcon(l.id), 8, 4, 38, 38).name = "Keepsake icon";
                    T(chip.transform, "Keepsake: " + ks, 52, 0, kw - 60, 46, 15, Ink);
                }
            }
            else T(clip, "Mend your first order to start the album.", 40, 200, 320, 80, 20, Sub, TextAnchor.MiddleCenter);
            // The selected memory's client stands at the corner (Granny with her quilt when they have no painted pose).
            string albumPose = selLevel != null && Mended(selLevel) ? StoryBook.ClientFor(selLevel.id)?.pose : null;
            Pose(clip, albumPose ?? "Candy/poses/granny_quilt", 578 + 210 - 551, 550 + 78 - 579, 551, 579, true);
        }

        // ------------------------------------------------------------------ 21 · Letters
        sealed class Letter { public string subject, from, body, gift, face; public int coins; public string fabric; }
        static readonly Letter[] Letters =
        {
            new Letter { subject = "A new order!", from = "Granny", body = "Dear little stitcher,\nMr. Tung dropped by with his old curtain. The sun has faded one corner. Could you have a look when you have a moment?", gift = "30 coins", coins = 30, face = "Candy/poses/granny_surprised" },
            new Letter { subject = "Fresh stock in!", from = "Mr. Bao", body = "Ho ho! A crate of Gingham just arrived from the city. I saved one roll for you. Come by before it is gone!", gift = "Gingham swatch", fabric = "gingham", face = "Candy/poses/bao_laugh" },
            new Letter { subject = "Thank you!!", from = "Little Bin", body = "My teddy can hear again!! He says thank you too. I drew you a picture but Mum says it looks like a potato.", gift = "15 coins", coins = 15, face = "Candy/stickers/sticker_bin" },
            new Letter { subject = "My old curtain", from = "Mr. Tung", body = "The morning light dances through my window again. My late wife picked that cloth. Thank you for keeping it alive, young lady.", gift = "25 coins", coins = 25, face = "Candy/stickers/sticker_tung" },
            new Letter { subject = "Sewing tips", from = "Granny", body = "Remember, dear: there is no rush. If a patch feels wrong, unpick it and try again. Every quilt has a few do-overs.", gift = "10 coins", coins = 10, face = "Candy/poses/granny_book" },
            new Letter { subject = "Tea party", from = "Mr. Bao", body = "Granny is baking her famous coconut cookies on Sunday. Bring your best smile, and maybe a spare thimble.", gift = "20 coins", coins = 20, face = "Candy/poses/bao_toss" },
        };
        int UnreadLetters => Enumerable.Range(0, Letters.Length).Count(i => !save.Data.ownedItems.Contains("letter_" + i + "_read"));

        void CollectLetter(int i)
        {
            string key = "letter_" + i + "_got"; if (save.Data.ownedItems.Contains(key)) return;
            var l = Letters[i];
            save.Data.ownedItems.Add(key); shownCoins = save.Data.coins; save.Data.coins += l.coins;
            if (l.fabric != null && !save.Data.ownedItems.Contains("fabric_" + l.fabric)) save.Data.ownedItems.Add("fabric_" + l.fabric);
            if (!save.Save()) { save.Data.ownedItems.Remove(key); save.Data.coins -= l.coins; Toast("Couldn't save the gift."); return; }
            feel.Sound("coin"); Show(LettersScreen); FlyCoins(new Vector2(700, 640), l.coins); Toast("Collected: " + l.gift + "!");
        }

        void DrawLettersCandy()
        {
            CandyBackdrop("workshop_room", .22f);
            lettersSel = Mathf.Clamp(lettersSel, 0, Letters.Length - 1);
            string readKey = "letter_" + lettersSel + "_read";
            if (!save.Data.ownedItems.Contains(readKey)) { save.Data.ownedItems.Add(readKey); save.Save(); }
            var sel = Letters[lettersSel];
            SubHeader("Letters", "yellow");
            var box = Box(page, "Candy/ui/panel_cream", 30, 100, 390, 596); box.name = "Mailbox";
            T(box.transform, "Mailbox", 24, 18, 300, 27, 22, Ink);
            string[] env = { "#FFC93C", "#2EC4B6", "#F78FC4", "#6CC24A", "#B48CF2", "#FF7A6B" };
            for (int i = 0; i < Letters.Length; i++)
            {
                int index = i; var l = Letters[i];
                // Gift collected (and not the open letter): done look, content padded 52 px right, a check-only stamp.
                bool done = i != lettersSel && save.Data.ownedItems.Contains("letter_" + i + "_got");
                var row = done ? DoneTile(box.transform, "Letter " + i, 18, 57 + i * 81, 344, 65, 18, 4)
                               : Tile(box.transform, "Letter " + i, 18, 57 + i * 81, 344, 65, i == lettersSel ? Hex("#FFE8A3") : Color.white, 18, 4);
                var e = Pill(row.transform, "Envelope", 12, 10.5f, 46, 36, Hex(env[i]), Ink, 6, 3);
                Pic(e.transform, "Candy/menu/env_flap", -3, -3, 46, 36);
                float tw = done ? Mathf.Min(220, 344 - 8 - 70 - 52) : 220;
                T(row.transform, l.subject, 70, 9, tw, 20, 17, Ink);
                T(row.transform, "From " + l.from, 70, 30, tw, 18, 13, Sub, TextAnchor.MiddleLeft, false);
                if (!save.Data.ownedItems.Contains("letter_" + i + "_read")) Pill(row.transform, "Unread", 344 - 8 - 12 - 16, 20.5f, 16, 16, Hex("#FF4D6D"), Color.white, -1, 3);
                Tap(row, () => { lettersSel = index; feel.Sound("page", 1.2f, .6f); Show(LettersScreen); });
                if (done) { DoneFade(row); DoneStamp(row.transform, 344 - 8 - 8 - 50, (65 - 8 - 50) / 2f, 50, "", -10); }
            }
            var holder = R(page, "Letter paper", 498, 105, 560, 576, -1);
            RoundRect(holder, "Paper drop", 0, 10, 560, 576, Ink, 10);
            var paper = Pill(holder, "Paper", 0, 0, 560, 576, Hex("#FFFBF2"), Ink, 10, 5);
            for (float ly = 33; ly < 566; ly += 35) Fill(paper.transform, "Line", 0, ly, 550, 2, Hex("#E8DCF5"));
            var tape = Pill(paper.transform, "Tape", 215, -14, 120, 28, new Color(1, .79f, .24f, .8f), Ink, 0.5f, 3); tape.rectTransform.localRotation = Quaternion.Euler(0, 0, -2);
            T(paper.transform, sel.subject, 40, 34, 470, 34, 30, Ink);
            int lines = sel.body.Split('\n').Sum(part => Mathf.Max(1, Mathf.CeilToInt(part.Length * 18 * .52f / 470)));
            var body = T(paper.transform, sel.body, 40, 81, 470, lines * 35, 18, Hex("#3A3566"), TextAnchor.UpperLeft, false);
            body.resizeTextForBestFit = false; body.lineSpacing = 35f / (18 * 1.16f); body.verticalOverflow = VerticalWrapMode.Overflow;
            T(paper.transform, "— " + sel.from, 240, 81 + lines * 35 + 14, 230, 26, 20, Hex("#C2185B"), TextAnchor.MiddleRight);
            float gw = ("Gift: " + sel.gift).Length * 20 * .55f + 28 + 8 + 28 + 8;
            bool got = save.Data.ownedItems.Contains("letter_" + lettersSel + "_got");
            var gift = got ? Pill(paper.transform, "Gift", 40, 480, gw, 48, DoneFace, DoneRim, 16, 4) : Pill(paper.transform, "Gift", 40, 480, gw, 48, Hex("#FFE8A3"), Ink, 16, 4);
            Pill(gift.transform, "Coin", 14, 6, 28, 28, Hex("#FFC93C"), Ink, -1, 3);
            var giftText = T(gift.transform, "Gift: " + sel.gift, 50, 0, gw - 58, 40, 20, Ink);
            if (got) { Strike(gift.transform, giftText, 50, 0, gw - 58, 40); DoneFade(gift); }
            const string cl = "Collect"; float cbw = cl.Length * 21 * .56f + 60 + 8;
            if (!got)
            {
                var cb = Btn(paper.transform, cl, "yellow", 510 - cbw, 476, cbw, 56, 21, () => CollectLetter(lettersSel), false);
                cb.name = "Collect letter";
            }
            // The sender leans in at the paper's corner (inside the tilted letter, flipped).
            Pose(paper.transform, sel.face, 448, 134, 310, 470, true);
            // Collected: a 96 px "COLLECTED" stamp sits where the Collect button was, on top of the sender.
            if (got) DoneStamp(paper.transform, 510 - cbw / 2 - 48, 476 + 28 - 48, 96, "COLLECTED");
        }

        // ------------------------------------------------------------------ 15 · How to Sew
        static readonly (string title, string text, string granny, string mai, string cells)[] GuideSteps =
        {
            ("Pick a thread", "Tap any spool on the shelf. Every colour is free, so use as many as you like!", "Pick any colour you love, dear.", "Sunflower or teal… hmm!", "....|....|...."),
            ("Paint the cloth", "Drag across touching squares. Squares of the same colour that touch become one patch.", "Drag gently, like stroking a kitten.", "Ooh, it makes a little bar!", "YYY.|....|...."),
            ("Follow my card", "Every patch must be one of the shapes on my order card. Turned or flipped is fine!", "Bars, squares, crosses… only what is on the card.", "So I can turn the shapes around?", "YYYT|CC.T|CC.T"),
            ("Show Granny", "Cover all the cloth, then press Show Granny. Wrong patches get a stripy wobble: snip them with Unpick (with a mouse, just right-click one).", "And then you bring it to me!", "I think I've got it!", "YYYT|CCsT|CCsT"),
        };

        void DrawGuideCandy()
        {
            CandyBackdrop("workshop_room", .22f);
            guideStep = Mathf.Clamp(guideStep, 0, GuideSteps.Length - 1);
            var st = GuideSteps[guideStep];
            SubHeader("How to Sew", "lilac", false);
            Pose(page, "Candy/poses/granny_book", -10, 240, 340, 480);
            Speech(page, "“" + st.granny + "”", 30, 112, 270);
            var panel = Box(page, "Candy/ui/panel_cream", 330, 100, 640, 596); panel.name = "Guide sheet";
            float iw = 640 - 10;
            T(panel.transform, "Step " + (guideStep + 1) + " of 4", 0, 26, iw, 20, 16, Sub, TextAnchor.MiddleCenter);
            T(panel.transform, st.title, 34, 62, iw - 68, 36, 34, Ink, TextAnchor.MiddleCenter);
            float bx = (iw - 338) / 2, by = 114;
            var tray = Pill(panel.transform, "Guide board", bx, by, 338, 194, Hex("#F3E6CF"), Ink, 26, 5);
            var rows = st.cells.Split('|');
            for (int r = 0; r < rows.Length; r++) for (int c = 0; c < rows[r].Length; c++)
            {
                char v = rows[r][c]; float x = 20 + 48 + c * 48, y = 20 + r * 48;
                if (v == '.') { Pill(tray.transform, "Guide cell", x - 1.5f, y - 1.5f, 51, 51, Hex("#FFFBF2"), Hex("#D8C3A5"), 0.5f, 3); continue; }
                Color col = v == 'Y' ? Hex("#FFC93C") : v == 'T' ? Hex("#2EC4B6") : v == 'C' ? Hex("#FF7A6B") : Hex("#B48CF2");
                var cell = Pill(tray.transform, "Guide cell", x - 1.5f, y - 1.5f, 51, 51, col, Ink, 0.5f, 3);
                if (v == 's') { var f = cell.transform.Find("Fill").GetComponent<Image>(); f.gameObject.AddComponent<Mask>(); var stp = GckArt.Image(f.transform, "Candy/patterns/stripes", 0, 0, 45 * K, 45 * K); stp.type = Image.Type.Tiled; stp.color = new Color(.12f, .1f, .3f, .5f); stp.pixelsPerUnitMultiplier = 2f; stp.raycastTarget = false; }
            }
            T(panel.transform, st.text, (iw - 500) / 2, by + 194 + 16, 500, 76, 17, BodyInk, TextAnchor.UpperCenter, false).lineSpacing = 1.2f;
            float rowY = 596 - 10 - 26 - 56;
            Btn(panel.transform, "Back", "cream", 34, rowY, 104, 56, 20, () => { if (guideStep > 0) { guideStep--; Show(15); } else Back(); }, false);
            float nw = guideStep < 3 ? 116 : 172;
            float midL = 34 + 104 + 16, midR = iw - 34 - nw - 16, dx = (midL + midR) / 2 - (4 * 16 + 3 * 10) / 2f;
            for (int i = 0; i < 4; i++) Pill(panel.transform, "Step dot", dx + i * 26, rowY + 20, 16, 16, i == guideStep ? Hex("#FFC93C") : Color.white, Ink, -1, 3);
            if (guideStep < 3) Btn(panel.transform, "Next", "yellow", iw - 34 - nw, rowY, nw, 56, 20, () => { guideStep++; feel.Sound("page"); Show(15); }, false);
            else Btn(panel.transform, "Let's sew!", "teal", iw - 34 - nw, rowY, nw, 56, 20, () => { guideStep = 0; Show(12); }, false);
            Pose(page, "Candy/poses/mai_think", 916, 77, 422, 629, true);
            Speech(page, st.mai, 1002, 212, 250, 15);
            Btn(page, "Replay intro", "cream", 1036, 640, 210, 52, 19, () => ShowStory(true), false).name = "Replay intro";
            // Replay any of the three first lessons (Journey: "replay any time from How to Sew").
            Out(page, "Replay a lesson", 1036, 548, 210, 26, 18);
            for (int n = 1; n <= 3; n++)
            {
                int id = n;
                Btn(page, n.ToString(), "yellow", 1036 + (n - 1) * 74, 578, 62, 50, 22, () =>
                {
                    int li = levels.FindIndex(l => l.id == id);
                    if (li < 0) return;
                    if (!Unlocked(levels[li])) { Toast("Finish the order before it first."); return; }
                    SetFlag("lesson_replay:" + id); save.Save(); StartPuzzle(li);
                }, false).name = "Replay lesson " + id;
            }
        }

        // ------------------------------------------------------------------ 8 · Fabric Shop (Shop.dc.html)
        void DrawShopCandy()
        {
            CandyBackdrop("bao_counter", 0);
            // Mr. Bao stands behind the counter: left -66, bottom 43, 560 × 611, clip-path inset(0 0 150px 0).
            var behind = R(page, "Behind counter", -120, 0, 640, 720 - 43 - 150); behind.gameObject.AddComponent<RectMask2D>();
            Pose(behind, shopCheer ? "Candy/poses/bao_laugh" : "Candy/poses/bao_present", -66 + 120, 720 - 43 - 611, 560, 611, true);
            SubHeader("Fabric Shop", "yellow", true, true, 38, 40, 58, 26);
            Speech(page, shopCheer ? lastShopLine : shopTab == 0 ? "Patterns, patterns! Every patch you sew can wear one of these." : "Feel these textures! Bumpy, fluffy, shiny… all the finest.", 22, 99, 290);
            string[] tabs = { "Patterns", "Textures" };
            Tabs(page, tabs, shopTab, 350, 110, 0, 54, t => { shopTab = t; shopCheer = false; Show(8); });
            var items = Fabrics.All.Where(f => !f.hidden && f.kind + "s" == tabs[shopTab]).ToList();
            float cw = (906 - 40) / 3f;
            for (int i = 0; i < items.Count && i < 6; i++)
            {
                var f = items[i]; bool owned = Fabrics.Owned(save.Data, f), can = save.Data.coins >= f.price;
                float x = 350 + (i % 3) * (cw + 20), y = 180 + (i / 3) * (242 + 20);
                var card = Box(page, "Candy/ui/card_cream", x, y, cw, 242); card.name = "Shop " + f.id;
                FabricSwatch(card.transform, Fabrics.IndexOf(f.id), 12, 12, 118, 208, true);
                float col = cw - 10 - 142 - 12;
                bool twoLines = f.name.Length * 21 * .55f > col;
                float ny = 12, nh = twoLines ? 46 : 24;
                T(card.transform, f.name, 142, ny, col, nh, 21, Ink, TextAnchor.UpperLeft);
                float ty = ny + nh + 6;
                float tw = f.kind.Length * 13 * .6f + 16 + 6;
                var tag = Pill(card.transform, "Kind tag", 142, ty, tw, 22, Hex(f.kind == "Pattern" ? "#FFE8A3" : "#BFEDE8"), Ink, 10, 3);
                T(tag.transform, f.kind, 0, -1, tw - 6, 16, 13, Ink, TextAnchor.MiddleCenter);
                T(card.transform, f.desc, 142, ty + 22 + 6, col, 174 - (ty + 28) - 4, 13, BodyInk, TextAnchor.UpperLeft, false).lineSpacing = 1.1f;
                var item = f;
                var b = Btn(card.transform, owned ? "Owned" : f.price + " coins", owned ? "teal" : can ? "yellow" : "disabled", 142, 174, col, 46, 18, () => BuyFabricCandy(item), !owned);
                b.name = "Shop action " + f.id;
                if (owned) b.GetComponentInChildren<Text>().color = Color.white;
                if (!owned && !can) b.GetComponentInChildren<Text>().color = Sub;
            }
            if (CouponDue) { couponSel = -1; ShowCoupon(); } // first visit after order 04: the welcome coupon
        }
        bool shopCheer; string lastShopLine;
        void BuyFabricCandy(Fabrics.Item f)
        {
            if (modal != null || Fabrics.Owned(save.Data, f)) return;
            if (save.Data.coins < f.price) { Toast("Not enough coins yet. Mend orders and finish daily tasks to earn more."); feel.Sound("tick", .8f); return; }
            if (!save.PurchaseItem("fabric_" + f.id, f.price)) { Toast("Couldn't save the purchase. Your coins are safe."); return; }
            shownCoins = save.Data.coins + f.price; shopCheer = true; lastShopLine = f.name + "! Fine choice. It's in your fabric box now.";
            feel.Sound("coin"); feel.Sound("sparkle", 1.1f, .7f);
            Show(8);
            Tw.Delay(page, .1f, () => feel.Confetti(page, 30));
        }

        // ------------------------------------------------------------------ 5 · Thread Sets (Threads.dc.html)
        int threadsSel = -1; string threadsLine;
        void DrawThreadsCandy()
        {
            CandyBackdrop("workshop_room", .22f);
            SubHeader("Thread Sets", "coral");
            var sets = Palettes.All;
            string usingId = Palettes.Equipped(save.Data);
            int usingIdx = Array.FindIndex(sets, p => p.id == usingId);
            if (threadsSel < 0 || threadsSel >= sets.Length) threadsSel = usingIdx;
            var sel = sets[threadsSel];

            // Left: the shelf the player sews from, previewing the picked set.
            var left = Box(page, "Candy/ui/panel_cream", 30, 100, 520, 596); left.name = "Shelf sheet";
            T(left.transform, "On your shelf", 26, 22, 300, 29, 24, Ink);
            T(left.transform, sel.name, 26, 26, 458, 22, 14, Sub, TextAnchor.MiddleRight, false);
            var shelf = Pill(left.transform, "Shelf", 26, 65, 458, 196, Hex("#F3E6CF"), Ink, 22, 4);
            var sf = shelf.transform.Find("Fill").GetComponent<Image>(); sf.gameObject.AddComponent<Mask>();
            float colW = 52, gap = (450 - 36 - 5 * colW) / 4;
            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < 5; i++)
                {
                    float x = 18 + i * (colW + gap), y = 14 + row * 88 + 6;
                    var c = sel.colors[(row * 5 + i) % sel.colors.Length];
                    Pill(shelf.transform, "Cap", x, y, 52, 12, Hex("#C98B5A"), Ink, 5, 3);
                    var body = Fill(shelf.transform, "Spool", x + 5, y + 12, 42, 44, Ink);
                    var bodyIn = U.Panel(body.transform, "Thread", 3 * K, 0, 36 * K, 44 * K, c, false);
                    for (float sy = 2; sy < 44; sy += 6) U.Panel(bodyIn.transform, "Wind", 0, sy * K, 36 * K, 2 * K, new Color(30 / 255f, 27 / 255f, 75 / 255f, .18f), false);
                    Pill(shelf.transform, "Cap", x, y + 56, 52, 12, Hex("#C98B5A"), Ink, 5, 3);
                }
                var plank = Fill(shelf.transform, "Plank", -4, 14 + 74 + row * 88, 458, 14, Ink);
                U.Panel(plank.transform, "Wood", 0, 4 * K, 458 * K, 6 * K, Hex("#9A6B4F"), false);
            }
            var quilt = Pill(left.transform, "Quilt preview", 26, 275, 212, 144, Ink, Ink, 16, 4);
            var qf = quilt.transform.Find("Fill").GetComponent<Image>(); qf.gameObject.AddComponent<Mask>();
            int[] qp = { 0, 1, 1, 2, 2, 3, 0, 4, 1, 5, 2, 3, 6, 4, 7, 5, 8, 9, 6, 6, 7, 7, 8, 9 };
            for (int i = 0; i < 24; i++)
            {
                var cell = U.Panel(qf.transform, "Patch", (i % 6) * 34 * K, (i / 6) * 34 * K, 34 * K, 34 * K, sel.colors[qp[i] % sel.colors.Length], false);
                var o = cell.gameObject.AddComponent<Outline>(); o.effectColor = new Color(30 / 255f, 27 / 255f, 75 / 255f, .35f); o.effectDistance = new Vector2(1.5f, -1.5f);
            }
            T(left.transform, "Quilt preview", 254, 290, 230, 26, 20, Ink);
            T(left.transform, "Every spool is free to sew with. A set only changes the shades on your shelf.", 254, 322, 230, 84, 14, BodyInk, TextAnchor.UpperLeft, false).lineSpacing = 1.1f;
            var chip = Pill(left.transform, "Sewing with", 26, 514, 458, 50, Hex("#E4DCF7"), Ink, 18, 4);
            Pill(chip.transform, "Dot", 14, 8, 26, 26, Hex("#2EC4B6"), Ink, -1, 3);
            T(chip.transform, "Sewing with: " + sets[usingIdx].name, 50, 0, 380, 42, 17, Ink);

            // Right: the four sets.
            var right = Box(page, "Candy/ui/panel_cream", 580, 100, 676, 596); right.name = "Sets sheet";
            T(right.transform, "Pick a set", 24, 22, 300, 29, 24, Ink);
            float cw = (676 - 10 - 48 - 16) / 2f;
            for (int i = 0; i < sets.Length; i++)
            {
                var set = sets[i]; int index = i;
                bool own = Palettes.Owned(save.Data, set.id), use = i == usingIdx, picked = i == threadsSel;
                float x = 24 + (i % 2) * (cw + 16), y = 65 + (i / 2) * (174 + 16);
                if (picked) SelRing(right.transform, x, y, cw, 174, 22, 3);
                var card = Tile(right.transform, "Set " + set.id, x, y, cw, 174, picked ? Hex("#FFE8A3") : Color.white, 22, 5);
                var bar = Pill(card.transform, "Stripes", 14, 14, cw - 8 - 28, 58, Ink, Ink, 14, 4);
                var bf = bar.transform.Find("Fill").GetComponent<Image>(); bf.gameObject.AddComponent<Mask>();
                float sw = (cw - 8 - 28 - 8) / set.colors.Length;
                for (int k = 0; k < set.colors.Length; k++) U.Panel(bf.transform, "Stripe", k * sw * K, 0, sw * K + 1, 50 * K, set.colors[k], false);
                string tag = use ? "In use" : own ? "Owned" : set.price + " coins";
                float tw = tag.Length * 14 * .58f + 20 + 6;
                var tg = Pill(card.transform, "Tag", cw - 8 - 14 - tw, 84, tw, 22, use ? Hex("#2EC4B6") : own ? Color.white : Hex("#FFE8A3"), Ink, -1, 3);
                T(tg.transform, tag, 0, -1, tw - 6, 16, 14, use ? Color.white : Ink, TextAnchor.MiddleCenter);
                T(card.transform, set.name, 14, 82, cw - 8 - 28 - tw - 8, 26, 22, Ink);
                T(card.transform, set.desc, 14, 117, cw - 8 - 28, 36, 13, BodyInk, TextAnchor.UpperLeft, false);
                Tap(card, () => { threadsSel = index; threadsLine = null; feel.Sound("tick"); Show(5); });
            }
            bool selOwn = Palettes.Owned(save.Data, sel.id), selUse = threadsSel == usingIdx, can = save.Data.coins >= sel.price;
            Face(right.transform, "Bao", "Candy/stickers/avatar_bao", 24, 478, 86, 4, Hex("#FFC93C"));
            string label = selUse ? "In use" : selOwn ? "Use this set" : "Buy · " + sel.price;
            float bw = Mathf.Max(210, label.Length * 22 * .56f + 60 + 8);
            string line = threadsLine ?? (selUse ? "Lovely choice! Those spools suit your hands." : selOwn ? "You own that one. Put it on your shelf?" : "Fresh from the city! Shall I wrap it up for you?");
            T(right.transform, "“" + line + "”", 124, 478, 676 - 10 - 24 - bw - 14 - 124, 86, 15, Ink, TextAnchor.MiddleLeft, false);
            var act = Btn(right.transform, label, selUse ? "teal" : selOwn || can ? "yellow" : "disabled", 676 - 10 - 24 - bw, 491, bw, 60, 22, () =>
            {
                if (selUse) return;
                if (!selOwn)
                {
                    if (!can) { threadsLine = "Hmm, a few more coins first. Mend an order or two!"; feel.Sound("tick", .8f); Show(5); return; }
                    bool ok = sel.id == "warm" ? save.PurchaseThread(sel.price) : save.PurchaseItem(sel.id, sel.price);
                    if (!ok) { Toast("Couldn't save the purchase. Your coins are safe."); return; }
                    shownCoins = save.Data.coins + sel.price; feel.Sound("coin"); feel.Sound("sparkle", 1.1f, .7f);
                    threadsLine = sel.name + "! Fine choice. Tap again to sew with it."; Show(5); return;
                }
                threadsLine = null; EquipPalette(sel.id);
            }, false);
            act.name = "Thread equipment action";
            if (selUse) act.GetComponentInChildren<Text>().color = Color.white;
            if (!selOwn && !can) act.GetComponentInChildren<Text>().color = Sub;
        }

        // ------------------------------------------------------------------ 16 · Profile (Profile.dc.html)
        int profileLine; Text profileSpeech;
        sealed class ProfileView { public string name, role, color, tag, face, pose, book, since, bio, levelTitle, levelNote, linkLabel; public float level; public string[] lines; public (string v, string l, string c)[] stats; public int link; }
        ProfileView ProfileOf(int who)
        {
            var d = save.Data;
            int got = 0, all = 0; for (int t = 0; t < 3; t++) foreach (var a in AwardViews(t)) { all++; if (a.claimed) got++; }
            float orders = levels.Count == 0 ? 0 : (float)d.completed.Count / levels.Count;
            if (who == 1) return new ProfileView { name = "Granny Lanh", role = "Shop owner", color = "#B48CF2", tag = "#FFC93C", face = "Candy/stickers/avatar_granny", pose = "Candy/poses/granny_knit",
                book = "Granny's recipe book", since = "Sewing for 52 years", bio = "Runs the Memory Mending shop. Knows a story for every stitch and a cookie for every visitor.",
                lines = new[] { "A slow stitch is a strong stitch, dear.", "Tea first, then thread.", "Every quilt remembers the hands that made it." },
                stats = new[] { ("1,204", "Quilts mended", "#FF7A6B"), ("52", "Years sewing", "#2EC4B6"), (d.quests.Count.ToString(), "Orders today", "#B48CF2"), ("∞", "Cookies baked", "#FFC93C"), ("17", "Thimbles lost", "#6CC24A"), ("1", "Apprentice", "#F78FC4") },
                levelTitle = "Teaching Mai", levelNote = d.completed.Count + " of " + levels.Count + " lessons", level = orders, linkLabel = "See her orders", link = 12 };
            if (who == 2)
            {
                int sold = Fabrics.All.Count(f => f.price > 0 && d.ownedItems.Contains("fabric_" + f.id));
                return new ProfileView { name = "Mr. Bao", role = "Fabric seller", color = "#FFC93C", tag = "#2EC4B6", face = "Candy/stickers/avatar_bao", pose = "Candy/poses/bao_toss",
                    book = "Bao's stock list", since = "Next door since forever", bio = "Sells the finest fabrics in town and tells the loudest jokes. Always saves one roll for Mai.",
                    lines = new[] { "Ho ho! Fresh gingham today!", "Bumpy, fluffy, shiny… the finest!", "For you, a special price!" },
                    stats = new[] { (Fabrics.All.Count(f => !f.hidden).ToString(), "Fabrics in stock", "#FF7A6B"), (sold.ToString(), "Sold to Mai", "#2EC4B6"), (Palettes.All.Length.ToString(), "Thread sets", "#B48CF2"), ("230", "Coins earned", "#FFC93C"), ("9", "Jokes today", "#6CC24A"), ("1", "Lucky spool", "#F78FC4") },
                    levelTitle = "Friendship", levelNote = sold > 2 ? "Best customer!" : "Good customer", level = Mathf.Clamp01(.3f + sold * .12f), linkLabel = "Visit his shop", link = 8 };
            }
            return new ProfileView { name = "Mai", role = "Apprentice", color = "#2EC4B6", tag = "#FF7A6B", face = "Candy/stickers/avatar_mai", pose = "Candy/poses/mai_proud",
                book = "Mender's notebook", since = "Lv " + Rank + " · since spring", bio = "The newest mender in the shop. Clumsy fingers, sharp eyes, endless patience.",
                lines = new[] { "Every scrap of fabric has its place.", "One more patch, then tea!", "I sewed my sleeve again… shh!" },
                stats = new[] { (d.completed.Count + " / " + levels.Count, "Orders mended", "#FF7A6B"), (d.totalPlacements.ToString(), "Patches placed", "#2EC4B6"), (Clock(d.playSeconds), "Time sewing", "#B48CF2"),
                    (d.fastestClear > 0 ? Clock(d.fastestClear) : "—", "Fastest order", "#FFC93C"), (d.pureClears.ToString(), "Without hints", "#6CC24A"), (got + " / " + all, "Awards", "#F78FC4") },
                levelTitle = "Lv " + Rank + " · Apprentice", levelNote = d.completed.Count + " / " + levels.Count + " orders to master", level = orders, linkLabel = "Change outfit", link = 6 };
        }

        void DrawProfileCandy()
        {
            CandyBackdrop("workshop_room", .22f);
            SubHeader("Profile", "indigo");
            int who = Mathf.Clamp(actorRole, 0, 2);
            var w = ProfileOf(who);
            for (int i = 0; i < 3; i++)
            {
                int index = i; var p = ProfileOf(i);
                float x = 40 + i * 84;
                if (i == who) SelRing(page, x, 104, 72, 72, 22, 3);
                var tab = Tile(page, "Profile " + i, x, 104, 72, 72, Hex(p.color), 22, 5);
                Face(tab.transform, "Face", p.face, 3, 3, 58, 3, Hex(p.color));
                if (i != who) foreach (var g in tab.GetComponentsInChildren<Graphic>()) { var c = g.color; c.a *= .75f; g.color = c; }
                Tap(tab, () => { actorRole = index; profileLine = 0; feel.Sound("tick"); Show(16); });
            }
            RoundRect(page, "Card drop", 40, 206, 480, 500, Ink, 30);
            var card = Pill(page, "Character card", 40, 196, 480, 500, Hex(w.color), Ink, 30, 5);
            var cf = card.transform.Find("Fill").GetComponent<Image>(); cf.gameObject.AddComponent<Mask>();
            var dots = GckArt.Image(cf.transform, "Candy/patterns/polka", 0, 0, 470 * K, 490 * K); dots.type = Image.Type.Tiled; dots.color = new Color(1, 1, 1, .4f); dots.pixelsPerUnitMultiplier = 1.5f; dots.raycastTarget = false;
            Pose(card.transform, w.pose, 35, 490 - 64 - 420, 400, 420);
            float tagW = w.name.Length * 28 * .55f + 32 + 8;
            var nameTag = Pill(card.transform, "Name tag", 14, 430, tagW, 46, Hex(w.tag), Ink, 14, 4);
            Out(nameTag.transform, w.name, 0, -1, tagW - 8, 38, 28);
            float rw = w.role.Length * 16 * .55f + 28;
            var rolePill = RoundRect(card.transform, "Role", 470 - 14 - rw, 440, rw, 27, Ink);
            T(rolePill.transform, w.role, 0, 0, rw, 27, 16, Cream, TextAnchor.MiddleCenter);
            profileSpeech = Speech(page, "“" + w.lines[profileLine % w.lines.Length] + "”", 300, 184, 210, 16);

            var book = Box(page, "Candy/ui/panel_cream", 560, 100, 696, 596); book.name = "Notebook";
            for (float ly = 38; ly < 580; ly += 40) Fill(book.transform, "Rule", 20, ly, 650, 2, Hex("#EADCF5"));
            float ringGap = (586 - 80 - 8 * 14) / 7f;
            for (int i = 0; i < 8; i++) Pill(book.transform, "Ring", 11, 35 + i * (14 + ringGap), 26, 14, Cream, Ink, -1, 4);
            T(book.transform, w.book, 58, 22, 400, 31, 26, Ink);
            T(book.transform, w.since, 360, 26, 300, 22, 14, Sub, TextAnchor.MiddleRight, false);
            T(book.transform, w.bio, 58, 67, 560, 48, 16, BodyInk, TextAnchor.UpperLeft, false).lineSpacing = 1.15f;
            float sw = (602 - 28) / 3f;
            for (int i = 0; i < 6; i++)
            {
                var st = w.stats[i];
                var box = Tile(book.transform, "Stat", 58 + (i % 3) * (sw + 14), 128 + (i / 3) * 98, sw, 84, Color.white, 20, 4);
                Pill(box.transform, "Dot", 14, 20, 36, 36, Hex(st.c), Ink, 12, 4);
                T(box.transform, st.v, 62, 12, sw - 8 - 62 - 10, 28, 26, Ink);
                T(box.transform, st.l, 62, 44, sw - 8 - 62 - 10, 18, 13, BodyInk, TextAnchor.MiddleLeft, false);
            }
            T(book.transform, w.levelTitle, 58, 324, 300, 22, 18, Ink);
            T(book.transform, w.levelNote, 360, 324, 300, 22, 16, Sub, TextAnchor.MiddleRight);
            InkBar(book.transform, 58, 352, 602, 22, w.level, Hex(w.color));
            var hello = Btn(book.transform, "Say hello", "cream", 58, 506, 170, 58, 21, () =>
            {
                profileLine++; var lines = ProfileOf(Mathf.Clamp(actorRole, 0, 2)).lines;
                if (profileSpeech != null) { profileSpeech.text = "“" + lines[profileLine % lines.Length] + "”"; Tw.Punch(profileSpeech.transform.parent, .08f, .25f); }
                feel.Sound("pop", 1.1f, .7f);
            }, false);
            hello.name = "Say hello";
            float lw = w.linkLabel.Length * 21 * .56f + 60 + 8; int link = w.link;
            Btn(book.transform, w.linkLabel, "yellow", 58 + 602 - lw, 506, lw, 58, 21, () => Show(link), false).name = "Profile link";
        }

        // ------------------------------------------------------------------ 17 · Pause
        void DrawPauseCandy()
        {
            var bg = GckArt.Image(page, "Candy/bg/sewing_table", 0, 0, 1600, 900); bg.name = "Pause table"; bg.raycastTarget = true;
            Tap(U.Panel(page, "Pause shade", 0, 0, 1600, 900, new Color(30 / 255f, 27 / 255f, 75 / 255f, .55f), false), () => Show(2)).name = "Keep mending";
            Pose(page, "Candy/poses/mai_oops", 750, 288, 380, 460, false, false);
            var sp = Speech(page, "Taking a tea break? I'll keep your needle right here!", 915, 229, 230, 15);
            // Pause.dc.html: Keep mending (yellow, 72, play triangle), then Start over / Settings / Back to workshop, gap 18.
            float ph = 5 + 62 + 72 + 18 + 3 * 60 + 3 * 18 + 20 + 36 + 5;
            var panel = Box(page, "Candy/ui/panel_cream", 430, 120, 420, ph); panel.name = "Pause sheet";
            RibbonTitle(panel.transform, "Paused", "coral", 420, 36);
            float bw = 420 - 10 - 80, y0 = 62 + 72 + 18;
            var keep = Btn(panel.transform, "   Keep mending", "yellow", 40, 62, bw, 72, 28, () => Show(2), false); keep.name = "Keep mending button";
            var tri = U.Panel(keep.transform, "Play icon", 0, 0, 22, 24, Ink, false); tri.sprite = MapArt.Get("tri"); tri.raycastTarget = false;
            var kl = keep.GetComponentInChildren<Text>(); if (kl != null) { tri.rectTransform.anchorMin = tri.rectTransform.anchorMax = kl.rectTransform.anchorMin; tri.rectTransform.anchoredPosition = kl.rectTransform.anchoredPosition + new Vector2(-104, 0); }
            Btn(panel.transform, "Start over", "cream", 40, y0, bw, 60, 22, () => StartPuzzle(activeLevelIndex), false);
            Btn(panel.transform, "Settings", "cream", 40, y0 + 78, bw, 60, 22, () => OpenSettings(18), false).name = "Pause settings";
            Btn(panel.transform, "Back to workshop", "coral", 40, y0 + 156, bw, 60, 22, () => Show(4), false).name = "Back to workshop";
            string status = level != null && board != null ? OrderNo(level) + " · " + level.name + " · " + board.Validate().filled + "/" + level.board.Count + " mended" : "";
            T(panel.transform, status, 20, y0 + 234, 420 - 50, 20, 15, Sub, TextAnchor.MiddleCenter, false);
        }
        /// <summary>Ribbon that straddles a panel's top edge (CSS: top -34, centred, border 5, radius 22, padding 4px 40px).</summary>
        void RibbonTitle(Transform panel, string title, string tint, float panelW, float size)
        {
            float w = title.Length * size * .56f + 80 + 10, h = size * 1.2f + 8 + 10;
            var drop = RoundRect(panel, "Ribbon drop", (panelW - 10 - w) / 2, -34 + 7, w, h, Ink, 22);
            var rib = Pill(panel, "Ribbon", (panelW - 10 - w) / 2, -34, w, h, TintColor(tint), Ink, 22, 5);
            Out(rib.transform, title, 0, -1, w - 10, h - 10, size);
        }

        /// <summary>
        /// Result.dc.html word-art: one sticker letter per glyph, each tilted its own way, cream "ORDER" (76 px) over
        /// sunflower/orange "COMPLETE!" (96 px), 11 px ink stroke + 8 px ink drop, popping up and down in a wave.
        /// </summary>
        void WordArt(string word, float top)
        {
            var root = R(page, "Order complete!", 0, top, 1280, 120);
            int[] tilt = { -7, 5, -4, 6, -3, 4, -6, 3 };
            string[] fills = { "#FFC93C", "#FF9A3C", "#FFC93C", "#FFE08A" };
            var letters = new List<(Text t, float w, float size, int i, int k)>();
            float total = 0; int k2 = 0;
            for (int i = 0; i < word.Length; i++)
            {
                char ch = word[i];
                if (ch == ' ') { letters.Add((null, 22 * K, 0, i, -1)); total += 22 * K; continue; }
                bool first = i < 5; float size = first ? 76 : 96;
                var t = U.Label(root, ch.ToString(), 0, 0, 200, 140, Mathf.RoundToInt(size * K), first ? Cream : Hex(fills[k2 % 4]), TextAnchor.LowerCenter);
                t.font = U.HeadingFont ?? U.Font; t.fontStyle = FontStyle.Bold; t.fontSize = Mathf.RoundToInt(size * K);
                t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
                t.name = "Letter " + ch;
                ThickOutline.Add(t, 5.5f * K, 8 * K);
                float w = t.preferredWidth;
                if (w < 1) w = size * K * .62f;
                letters.Add((t, w, size, i, k2)); total += w + 2 * K; k2++;
            }
            float x = 800 - total / 2, baseY = 112 * K;
            foreach (var (t, w, size, i, k) in letters)
            {
                if (t == null) { x += w; continue; }
                var rt = t.rectTransform; rt.sizeDelta = new Vector2(w + 40, 150);
                rt.anchoredPosition = new Vector2(x + w / 2, -(baseY - 75));
                rt.localRotation = Quaternion.Euler(0, 0, -tilt[k % 8]);
                x += w + 2 * K;
                if (Tw.Instant) continue;
                Tw.ScaleFrom(rt, Vector3.one * .1f, .45f, Ease.OutBack, .15f + i * .05f);
                var home = rt.anchoredPosition; float delay = i * .07f;
                void Pop() { if (rt == null) return; Tw.Run(rt, Tw.ChMove, 1.6f, Ease.Linear, q => rt.anchoredPosition = home + new Vector2(0, 15 * (1 - Mathf.Cos(q * Mathf.PI * 2)) / 2), Pop); }
                Tw.Delay(rt, .8f + delay, Pop);
            }
        }

        // ------------------------------------------------------------------ 3 · Order complete
        void DrawResultCandy()
        {
            var item = level ?? levels[selectedLevel];
            var story = StoryBook.For(item.id);
            CandyBackdrop("workshop_room", 0);
            // Headline (Result.dc.html). The game never grades an order (no stars): finishing it is the win, so the
            // words themselves celebrate: a slowly spinning sunburst, confetti and big bouncy sticker-letter word-art.
            var burst = GckArt.Image(page, "Candy/items/star", 0, 0, 10, 10); burst.sprite = CandyDraw.Sunburst; burst.name = "Sunburst"; burst.raycastTarget = false;
            Place(burst.rectTransform, (640 - 350) * K, (90 - 350) * K, 700 * K, 700 * K); burst.color = new Color(1, .79f, .24f, .42f);
            if (!Tw.Instant) Tw.Run(burst.rectTransform, Tw.ChRotate, 30, Ease.Linear, k => { if (burst != null) burst.rectTransform.localRotation = Quaternion.Euler(0, 0, -k * 360); });
            string[] confCols = { "#FFC93C", "#FF7A6B", "#2EC4B6", "#B48CF2", "#F78FC4", "#6CC24A" };
            int[,] spots = { { 180, 40 }, { 250, 120 }, { 330, 22 }, { 960, 30 }, { 1040, 110 }, { 1110, 46 }, { 150, 170 }, { 1130, 170 }, { 420, 150 }, { 880, 150 }, { 560, 190 }, { 740, 186 }, { 1210, 100 }, { 70, 90 } };
            for (int i = 0; i < spots.GetLength(0); i++)
            {
                float cw = i % 3 != 0 ? 14 : 20, chh = i % 2 != 0 ? 14 : 8;
                var bit = R(page, "Confetti", spots[i, 0], spots[i, 1], cw, chh, i * 37 % 90 - 45);
                Pill(bit, "Bit", 0, 0, cw, chh, Hex(confCols[i % 6]), Ink, i % 3 != 0 ? 3 : -1, 3).raycastTarget = false;
                if (!Tw.Instant)
                {
                    var brt = bit; var home = brt.anchoredPosition; float period = 1.8f + i % 4 * .35f, phase = i * .37f;
                    void Float() { if (brt == null) return; Tw.Run(brt, Tw.ChMove, period, Ease.Linear, k => brt.anchoredPosition = home + new Vector2(Mathf.Sin((k + phase) * Mathf.PI * 2) * 4, (1 - Mathf.Cos((k + phase) * Mathf.PI * 2)) * 6), Float); }
                    Float();
                }
            }
            WordArt("ORDER COMPLETE!", 14);
            {
                string thing = story.item ?? "order";
                foreach (var pre in new[] { "her ", "his ", "the " }) if (thing.StartsWith(pre)) { thing = thing.Substring(pre.Length); break; }
                string line = story.client + "'s " + thing + " is good as new!";
                float lw = line.Length * 20 * .5f + 44 + 8, lh = 20 * 1.2f + 8 + 8;
                var tagRoot = R(page, "Good as new", 640 - lw / 2, 134, lw, lh + 5, -1.5f);
                RoundRect(tagRoot, "Tag drop", 0, 5, lw, lh, Ink);
                var tag = Pill(tagRoot, "Tag", 0, 0, lw, lh, Hex("#FF7A6B"), Ink, -1, 4);
                ThickOutline.Add(Out(tag.transform, line, 0, -1, lw - 8, lh - 8, 20), 3.2f);
                if (!Tw.Instant) Tw.ScaleFrom(tagRoot, Vector3.one * .2f, .45f, Ease.OutBack, .9f);
            }
            var holder = R(page, "Mended item", 250, 214, 380, 380, -3);
            // The mended item twirls once to show itself off, then settles at its tilt.
            if (!Tw.Instant) Tw.Run(holder, Tw.ChRotate, .9f, Ease.OutCubic, k => holder.localRotation = Quaternion.Euler(0, 0, 3 + 360 * (1 - k)), null, .35f);
            RoundRect(holder, "Frame drop", 0, 10, 380, 380, Ink, 34);
            var frame = Pill(holder, "Frame", 0, 0, 380, 380, Hex("#2EC4B6"), Ink, 34, 5);
            var inner = Pill(frame.transform, "Cloth", 26, 26, 318, 318, Hex("#F3E6CF"), Ink, 20, 4);
            var cf = inner.transform.Find("Fill").GetComponent<Image>(); cf.gameObject.AddComponent<Mask>();
            var dots = GckArt.Image(cf.transform, "Candy/patterns/polka", 0, 0, 310 * K, 310 * K); dots.type = Image.Type.Tiled; dots.color = new Color(1, .48f, .42f, .3f); dots.pixelsPerUnitMultiplier = 1.6f; dots.raycastTarget = false;
            var art = ArtOf(item.id);
            if (art != null) Pic(inner.transform, art, 10, 10, 290, 290).preserveAspect = true;
            else PreviewLevel(inner.transform, item, (10 + 4) * K, (10 + 4) * K, 290 * K, 290 * K, true, false);

            float ph = 5 + 26 + 120 + 16 + 60 + 16 + 6 + 66 + 30 + 5;
            var panel = Box(page, "Candy/ui/panel_cream", 662, 214, 400, ph); panel.name = "Result sheet";
            var face = Face(panel.transform, "Customer", FaceOf(story.client), 30, 26, 120, 4, ClientBg(story.client));
            Tw.Delay(face, .5f, () => Juice.Hop(face, 16, 3, .36f)); // the customer jumps for joy
            T(panel.transform, "“" + story.thanks + "”", 168, 26, 192, 96, 18, Ink, TextAnchor.LowerLeft, false).lineSpacing = 1.15f;
            T(panel.transform, "— " + story.client, 168, 124, 192, 20, 14, Sub, TextAnchor.MiddleLeft, false);
            if (!completionSaved)
            {
                T(panel.transform, "Couldn't save yet", 30, 168, 330, 60, 22, Ink, TextAnchor.MiddleCenter);
                Btn(panel.transform, "Try saving again", "yellow", 30, 168 + 60 + 16 + 6, 330, 66, 22, () => { PersistCompletion(); Show(3); }, false); return;
            }
            float cy = 26 + 120 + 16;
            var c1 = Pill(panel.transform, "Coins reward", 30, cy, 120, 60, Hex("#FFE8A3"), Ink, 20, 4);
            Pill(c1.transform, "Coin", 14, 10, 32, 32, Hex("#FFC93C"), Ink, -1, 3);
            T(c1.transform, firstReward ? "+" + DemoLevels.Reward(item.id) : "+0", 56, 0, 56, 52, 24, Ink);
            var ks = KeepsakeOf(item.id) ?? "Memory page";
            var c2 = Pill(panel.transform, "Keepsake reward", 30 + 120 + 12, cy, 198, 60, Hex("#E4DCF7"), Ink, 20, 4);
            if (KeepsakeOf(item.id) != null) Pic(c2.transform, KeepsakeIcon(item.id), 6, 4, 38, 44).name = "Keepsake icon";
            else Pill(c2.transform, "Keepsake icon", 14, 10, 20, 32, Hex("#FF7A6B"), Ink, 6, 3);
            T(c2.transform, ks, 44, 0, 146, 52, 20, Ink);
            float by = cy + 60 + 16 + 6;
            Btn(panel.transform, "Replay", "cream", 30, by, 119, 66, 22, () => StartPuzzle(activeLevelIndex), false).name = "Replay";
            Btn(panel.transform, DemoLevels.Next(item.id).HasValue ? "Next order" : "See the album", "yellow", 30 + 119 + 12, by, 199, 66, 24, NextOrder, false).name = "Next order";
            var mai = Pose(page, "Candy/poses/mai_cheer", -20, 330, 280, 390, false, false);
            // The happy customer stands on the right when they have a painted pose; otherwise Granny with her quilt.
            var granny = Pose(page, StoryBook.ClientFor(item.id)?.pose ?? "Candy/poses/granny_quilt", 1280 - 260, 350, 260, 370, true, false);
            if (mai != null) Tw.Delay(mai, .6f, () => Juice.Hop(mai.rectTransform, 34, 2, .4f));
            if (granny != null) Tw.Delay(granny, 1f, () => Juice.Hop(granny.rectTransform, 18, 1, .45f));
            Tw.Delay(page, .25f, () => feel.Confetti(page, 40));
            MaybeShowUnlocks(1.6f); // "Feature unlocked" after the celebration, first completion only
        }
    }
}
