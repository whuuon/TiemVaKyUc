using System;
using System.Collections.Generic;
using System.Linq;
using MemoryShop.Core;
using MemoryShop.Data;
using MemoryShop.Services;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using U = MemoryShop.Presentation.UIFactory;

namespace MemoryShop.Presentation
{
    /// <summary>What the puzzle screen needs from the app shell.</summary>
    public interface IPuzzleHost
    {
        bool InputLocked { get; }
        bool HintUnlocked { get; }
        /// <summary>Hint button label: "Hint" while free hints are left in this chapter, "Hint · 20" when the next one costs coins.</summary>
        string HintLabel { get; }
        /// <summary>Pays for one hint (free hint or coins, saved atomically). False = no hint; refusal is Granny's line.</summary>
        bool TryPayHint(out string refusal);
        void OnSolved();
        void OnCelebrationDone();
        void OnPauseRequested();
        void OnRestartRequested();
        void Track(string eventName, string action, int value);
        /// <summary>True only the first time this key is asked for in this save (one-off tips).</summary>
        bool FirstTime(string key);
    }

    /// <summary>
    /// The Candy Quilt sewing table. The frame sits in an oval embroidery hoop; the player picks any thread on the
    /// spool shelf and paints cells. Touching cells of one colour form a patch, and every patch must be one of the
    /// shapes on Granny's order card (shown, never counted). Walls split patches; ≠ / = threads compare neighbours.
    /// </summary>
    public sealed partial class PuzzleView : MonoBehaviour
    {
        // Layout in design pixels (1600 × 900).
        static readonly Rect HoopRect = new Rect(392, 56, 846, 662);
        static readonly Rect BoardArea = new Rect(500, 168, 630, 420);
        static readonly Rect ShelfRect = new Rect(392, 742, 846, 140);

        /// <summary>Kept for previews elsewhere (memory pages): set by the app from the equipped shop item.</summary>
        public static Color[] Palette =
        {
            new Color32(0x79, 0xb2, 0x6a, 255), new Color32(0xe5, 0x8c, 0x8f, 255), new Color32(0x5f, 0xa0, 0xcf, 255),
            new Color32(0xef, 0xc0, 0x5a, 255), new Color32(0xa6, 0x8b, 0xd0, 255), new Color32(0xe0, 0x7a, 0x52, 255)
        };
        /// <summary>The ten threads on the shelf. Every colour is always free.</summary>
        public static readonly (string name, Color color)[] Threads =
        {
            ("Sunflower", Hex("#FFC93C")), ("Leaf", Hex("#6CC24A")), ("Teal", Hex("#2EC4B6")), ("Orange", Hex("#FF9A3C")), ("Coral", Hex("#FF7A6B")),
            ("Sky", Hex("#3FB0F0")), ("Cherry", Hex("#E8484F")), ("Plum", Hex("#8E4FC4")), ("Blueberry", Hex("#3D5BD9")), ("Rose", Hex("#F78FC4")),
        };
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static readonly Color[] DefaultThreads = Threads.Select(t => t.color).ToArray();
        /// <summary>The equipped thread set re-dyes the ten spools (null = the candy defaults).</summary>
        public static void UseThreadSet(Color[] colors)
        {
            for (int i = 0; i < Threads.Length; i++)
                Threads[i] = (Threads[i].name, colors != null && colors.Length > 0 ? colors[i % colors.Length] : DefaultThreads[i]);
        }
        public static Color ThreadColor(int i) => Threads[((i % 16) % Threads.Length + Threads.Length) % Threads.Length].color;
        /// <summary>Paint values pack the fabric in the high bits: value = fabric * 16 + thread.</summary>
        public static int FabricOf(int value) => value / 16;
        public static Func<int, bool> FabricOwned = _ => true;
        /// <summary>Fabric index equipped in My Fabrics (new patches start with it).</summary>
        public static Func<int> EquippedFabric = () => 0;
        int fabric;
        readonly List<(Image frame, int index)> fabricChips = new List<(Image, int)>();

        enum Tool { Needle, Fill, Unpick }
        static readonly string[] ToolNames = { "Needle", "Fill", "Unpick" };
        static readonly string[] ToolIcons = { "needle", "fill", "unpick" };

        RectTransform page, boardLayer, lineLayer, markLayer, hintLayer, fxLayer;
        // Live views: painting redraws only the touched cells and the stitches around them.
        readonly Dictionary<Vector2Int, Image> cellViews = new Dictionary<Vector2Int, Image>();
        readonly Dictionary<Vector2Int, RectTransform> edgeViews = new Dictionary<Vector2Int, RectTransform>();
        HashSet<Vector2Int> boardSet;
        // Order card rows (mini shape + name) so a finished patch can wink at its shape.
        readonly List<(Transform mini, Transform label, string canon)> shapeRows = new List<(Transform, Transform, string)>();
        // Press-and-hold on a painted square picks up its thread.
        const float HoldTime = .35f;
        Vector2Int? holdCell; float holdStart; Image holdRing;
        RectTransform orderCard, grannyFace;
        Vector2Int? lastPainted; int strokeNote;
        FeelService feel; IPuzzleHost host; DemoSession session; DemoLevel level;
        float cell, gx, gy;
        Tool tool = Tool.Needle;
        int threadIndex;
        bool stroking, celebrated, intro;
        Vector2Int? lastCell;
        HashSet<int> badPieces = new HashSet<int>();
        // UI
        Text coverText, grannyText, message; RectTransform coverFill, needle; Image coverTrack;
        // progress track geometry inside the "Cloth covered" box (design px)
        float trackX, trackY, trackW, trackH;
        readonly List<RectTransform> spools = new List<RectTransform>();
        readonly List<Button> toolButtons = new List<Button>();
        Button undoButton, hintButton, checkButton; RectTransform handOver; Text hintLabel;
        float idleSince;

        static readonly string[] GoodLines = { "Lovely stitching, dear!", "Neat and tidy!", "What a pretty patch!", "Keep going, little stitcher!" };
        static readonly string[] IdleLines = { "Hold a painted square to pick up its thread.", "Pick a thread, then drag across the cloth.", "Turned or flipped shapes still count.", "Use different colours side by side to keep patches apart." };

        /// <summary>Extra wait before the cells pop in (set while a quilt wipe still covers the screen).</summary>
        public static float IntroDelay;

        public static PuzzleView Create(RectTransform page, DemoSession session, FeelService feel, IPuzzleHost host, bool intro)
        {
            var view = page.gameObject.AddComponent<PuzzleView>();
            view.intro = intro;
            view.Init(page, session, feel, host);
            return view;
        }

        public DemoSession Session => session;

        void Init(RectTransform page, DemoSession session, FeelService feel, IPuzzleHost host)
        {
            this.page = page; this.session = session; this.level = session.Level; this.feel = feel; this.host = host;
            threadIndex = session.Color % 16 % Threads.Length;
            // Table
            // The room of this order's story chapter (parlour, market, school, Winter Fair); falls back to the table photo.
            string room = "Candy/bg/" + StoryBook.RoomFor(level.id);
            var bg = GckArt.Image(page, GckArt.Load(room) != null ? room : "Candy/bg/sewing_table", 0, 0, 1600, 900); bg.name = "Patching table"; bg.raycastTarget = true;
            // (no navy dim over the table: the design keeps the sewing table bright, as before)
            // Hoop + cloth
            var hoop = GckArt.Image(page, "Candy/ui/hoop", HoopRect.x, HoopRect.y, HoopRect.width, HoopRect.height); hoop.name = "Embroidery hoop";
            cell = Mathf.Min(BoardArea.width / level.width, BoardArea.height / level.height, 86);
            gx = BoardArea.x + (BoardArea.width - level.width * cell) / 2;
            gy = BoardArea.y + (BoardArea.height - level.height * cell) / 2;
            boardSet = new HashSet<Vector2Int>(level.board);
            BuildRim();
            hintLayer = U.Rect(page, "Hints", 0, 0, 1600, 900);
            boardLayer = U.Rect(page, "Cloth cells", 0, 0, 1600, 900);
            lineLayer = U.Rect(page, "Stitches", 0, 0, 1600, 900);
            markLayer = U.Rect(page, "Special threads", 0, 0, 1600, 900);
            boardSet = new HashSet<Vector2Int>(level.board);
            var catcher = U.Panel(page, "Board input", gx - 6, gy - 6, level.width * cell + 12, level.height * cell + 12, new Color(0, 0, 0, 0), false);
            catcher.raycastTarget = true;
            var relay = catcher.gameObject.AddComponent<PointerRelay>();
            relay.down = BoardDown;
            var title = GameUi.Sliced(page, "Candy/ui/ribbon_coral", 410, 14, Mathf.Clamp(level.name.Length * 16 + 150, 330, 560), 70, 110); title.name = "Order title";
            title.rectTransform.localRotation = Quaternion.Euler(0, 0, -2);
            GameUi.OnColor(GameUi.Heading(title.transform, level.id.ToString("00") + " · " + level.name, 24, 2, title.rectTransform.sizeDelta.x - 48, 54, 26));
            {
                string client = StoryBook.For(level.id).client;
                string face = StoryBook.ClientOf(client)?.face ?? "Candy/stickers/avatar_granny";
                float cx = 410 + title.rectTransform.sizeDelta.x + 18;
                var forChip = GameUi.Sliced(page, "Candy/ui/card_cream", cx, 22, 290, 58, 40); forChip.name = "Order for";
                var fimg = GckArt.Image(forChip.transform, face, 6, 2, 54, 54, true); fimg.raycastTarget = false;
                var ft = GameUi.Heading(forChip.transform, "For " + client, 64, 2, 218, 54, 21); ft.text = "For " + client; ft.alignment = TextAnchor.MiddleLeft;
                ft.resizeTextForBestFit = true; ft.resizeTextMinSize = 14; ft.resizeTextMaxSize = ft.fontSize;
            }
            message = GameUi.Heading(page, "", HoopRect.x + 60, 640, HoopRect.width - 120, 40, 24); message.name = "Table message"; message.color = GameUi.Terracotta;

            BuildLeft();
            BuildShelf();
            BuildRight();
            fxLayer = U.Rect(page, "Effects", 0, 0, 1600, 900);

            DrawBoard(false);
            Refresh();
            idleSince = Time.unscaledTime;
            if (intro)
            {
                Say(StoryBook.For(level.id).opening);
                foreach (var img in cellViews.Values)
                    Tw.ScaleFrom(img.transform, Vector3.zero, .3f, Ease.OutBack, .1f + IntroDelay + (img.rectTransform.anchoredPosition.x - img.rectTransform.anchoredPosition.y) * .0005f);
            }
            else Say("Shall we carry on, dear?");
            if (session.Won) celebrated = true;
            ShowFirstTimeTip();
            CoachSetup(); // tool gating + the new-player lesson for levels 1-3 (PuzzleView.Coach.cs)
        }

        // One-off gameplay tips (they used to be the client's opening line). Shown the first time the level is played.
        static string TipFor(int levelId) =>
            levelId == 9 ? "Stuck? Tap HINT and I'll show you where a patch fits." :
            levelId == 11 ? "See the golden seams? They're walls. A patch can't be sewn across them." : null;

        /// <summary>
        /// Small cream bubble from Granny inside the hoop, above the cloth (board area starts at y 168, the spool shelf at
        /// 742, so it covers neither): non-blocking, goes away on tap or after 7 seconds.
        /// </summary>
        void ShowFirstTimeTip()
        {
            string tip = TipFor(level.id);
            if (tip == null || session.Won || !host.FirstTime("tip_level_" + level.id)) return;
            nudgeTipShown = true; // one tip per order: no level 7+ nudge on top of this one
            ShowTipBubble(tip); // same bubble as the later-level nudges (PuzzleView.Coach.cs)
        }

        static Color PHex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        const float K = 1.25f; // demo px → design px

        /// <summary>
        /// Puzzle.dc.html "puffy padded rim": every cloth cell carries rounded halos (shadow, ink, lilac padding, light
        /// lip) whose union follows the cloth's silhouette, so the frame reads as a soft quilted cushion, not a thin line.
        /// </summary>
        void BuildRim()
        {
            var rim = U.Rect(page, "Puffy rim", 0, 0, 1600, 900);
            float f = Mathf.Clamp(cell / (50 * K), .55f, 1f) * K;
            var layers = new (float spread, float radius, Color color, float dy)[]
            {
                (22, 20, Color.Lerp(GameUi.Linen, GameUi.Ink, .55f), 10), // drop shadow
                (22, 20, GameUi.Ink, 0),                                   // ink outline
                (17, 16, GameUi.Lilac, 0),                                 // lilac padding
                (8, 10, PHex("#E4DCF7"), 0),                               // light inner lip
            };
            foreach (var (spread, radius, color, dy) in layers)
                foreach (var c in level.board)
                {
                    var r = CellRect(c); float sp = spread * f;
                    var im = CandyDraw.RoundRect(rim, "Rim", r.x - sp, r.y - sp + dy * f, r.width + 2 * sp, r.height + 2 * sp, color, (radius + spread) * f);
                    im.raycastTarget = false;
                }
        }

        // ------------------------------------------------------------------ left column: pause, progress, order card
        void BuildLeft()
        {
            GameUi.RoundButton(page, "pause", "Pause", 28, 20, 84, () => { if (!host.InputLocked) host.OnPauseRequested(); }, feel, "yellow");

            // Progress (Puzzle.dc.html: navy box, cream 4 px rim, radius 22; header row + thread track inside the padding,
            // so nothing spills over the rim).
            float bx = 24 * K, by = 98 * K, bw = 262 * K, rimW = 4 * K, padX = 14 * K, padT = 10 * K, padB = 14 * K;
            float headH = 28 * K, gap = 9 * K, th = 24 * K;
            float bh = rimW * 2 + padT + headH + gap + th + padB;
            CandyDraw.RoundRect(page, "Cloth covered drop", bx, by + 6 * K, bw, bh, new Color(GameUi.Ink.r, GameUi.Ink.g, GameUi.Ink.b, .6f), 22 * K).raycastTarget = false;
            var box = CandyDraw.Pill(page, "Cloth covered", bx, by, bw, bh, GameUi.Ink, GameUi.Linen, 22 * K, rimW);
            float ix = rimW + padX, iy = rimW + padT, iw = bw - 2 * (rimW + padX);
            GckArt.Image(box.transform, "Candy/items/spool", ix - 4, iy, headH, headH, true).raycastTarget = false;
            var lbl = GameUi.Heading(box.transform, "Cloth covered", ix + headH + 6, iy - 2, 170, headH + 4, 20); lbl.alignment = TextAnchor.MiddleLeft; lbl.color = GameUi.Linen; lbl.text = "Cloth covered";
            float pillW = 96, pillH = 30;
            var pill = CandyDraw.Pill(box.transform, "Covered count", ix + iw - pillW, iy + (headH - pillH) / 2, pillW, pillH, GameUi.Honey, GameUi.Linen, -1, 3.5f);
            coverText = GameUi.Heading(pill.transform, "0/0", 0, -1, pillW, pillH, 18);
            coverText.resizeTextForBestFit = true; coverText.resizeTextMinSize = 12; coverText.resizeTextMaxSize = coverText.fontSize;
            // track: cream rim, ink ring, cream bed with a dashed seam; the teal thread fills it from the left
            trackX = ix; trackY = iy + headH + gap; trackW = iw; trackH = th;
            var track = CandyDraw.Pill(box.transform, "Progress track", trackX, trackY, trackW, trackH, GameUi.Linen, GameUi.Linen, -1, 3.75f);
            coverTrack = track;
            CandyDraw.Pill(track.transform, "Ink ring", 3.75f, 3.75f, trackW - 7.5f, trackH - 7.5f, GameUi.Linen, GameUi.Ink, -1, 2.5f).raycastTarget = false;
            for (float dx = 12; dx < trackW - 14; dx += 12) U.Panel(track.transform, "Seam", dx, trackH / 2 - 1.25f, 7, 2.5f, PHex("#D8C3A5"), false);
            var fill = CandyDraw.RoundRect(box.transform, "Progress fill", trackX + 3.75f, trackY + 3.75f, trackH - 7.5f, trackH - 7.5f, GameUi.Ink);
            var fillFace = CandyDraw.RoundRect(fill.transform, "Thread", 0, 0, 10, 10, GameUi.Sage);
            var ff = fillFace.rectTransform; ff.anchorMin = Vector2.zero; ff.anchorMax = Vector2.one; ff.offsetMin = new Vector2(2.5f, 2.5f); ff.offsetMax = new Vector2(-2.5f, -2.5f);
            coverFill = fill.rectTransform;
            var n = GckArt.Image(box.transform, "Candy/icons/needle_ink", trackX - 15, trackY - 10 * K, 34 * K, 34 * K, true); n.raycastTarget = false; needle = n.rectTransform;

            // Granny's order note (Puzzle.dc.html): cream card, ink border 5, radius 12, pinned at the top with a red pin
            // and swaying on it (rotate -5° ↔ 1.5° around the pin, 4 s). It lists the allowed shapes, never how many.
            int rows = level.bank.Count;
            float cw = 250 * K, bord = 5 * K, padTop = 26 * K, pad = 18 * K, rowGap = 10 * K, grid = 52 * K, rowTop = 10 * K, line = 3 * K;
            float titleH = 23 * K * 1.25f, subH = 13 * K * 1.5f;
            float listTop = bord + padTop + titleH + subH + 10 * K;
            float ch = listTop + rows * (line + rowTop + grid) + Mathf.Max(0, rows - 1) * rowGap + pad + bord;
            float cx = 30 * K, cy = 218 * K;
            var pin = U.Rect(page, "Order pin", cx, cy, cw, ch);
            pin.pivot = new Vector2(.5f, 1); pin.anchoredPosition = new Vector2(cx + cw / 2, -cy);
            var cardRoot = U.Rect(pin, "Granny's order", 0, 0, cw, ch); orderCard = cardRoot;
            CandyDraw.RoundRect(cardRoot, "Note drop", 0, 8 * K, cw, ch, GameUi.Ink, 12 * K).raycastTarget = false;
            var card = CandyDraw.Pill(cardRoot, "Note", 0, 0, cw, ch, GameUi.Linen, GameUi.Ink, 12 * K, bord);
            var t = GameUi.Heading(card.transform, "Granny's order", 0, bord + padTop - 6, cw, titleH + 6, 26); t.text = "Granny's order";
            var sub = U.Label(card.transform, "Only these shapes may be sewn", 0, bord + padTop + titleH, cw, subH, 15, GameUi.Sub, TextAnchor.MiddleCenter); sub.fontStyle = FontStyle.Bold;
            float y = listTop;
            var stitchPts = new List<Vector2>();
            for (int i = 0; i < rows; i++)
            {
                var shape = DemoEngine.Normalize(level.bank[i]);
                // dashed rose seam above each row (anti-aliased, it tilts with the card)
                stitchPts.Clear(); stitchPts.Add(new Vector2(bord + pad, y + line / 2)); stitchPts.Add(new Vector2(cw - bord - pad, y + line / 2));
                ThreadPath.Create(card.transform, "Row stitch", stitchPts, line, PHex("#F4B9A6"), 9, 5);
                float gy0 = y + line + rowTop;
                int sw = shape.Max(c => c.x) + 1, sh = shape.Max(c => c.y) + 1;
                float g2 = 2 * K, sq = Mathf.Min(16 * K, (grid - g2 * (Mathf.Max(sw, sh) - 1)) / Mathf.Max(sw, sh));
                var mini = U.Rect(card.transform, "Shape " + i, bord + pad, gy0, grid, grid);
                float ox = (grid - (sw * sq + (sw - 1) * g2)) / 2, oy = (grid - (sh * sq + (sh - 1) * g2)) / 2;
                foreach (var c in shape)
                    CandyDraw.Pill(mini, "Square", ox + c.x * (sq + g2), oy + c.y * (sq + g2), sq, sq, GameUi.Honey, GameUi.Ink, 4 * K * sq / (16 * K), 2 * K).raycastTarget = false;
                var name = GameUi.Heading(card.transform, ShapeName(shape), bord + pad + grid + 14 * K, gy0, cw - (bord + pad + grid + 14 * K) - pad, grid, 21);
                name.alignment = TextAnchor.MiddleLeft; name.text = ShapeName(shape);
                shapeRows.Add((mini, name.transform, DemoEngine.Canonical(level.bank[i])));
                y = gy0 + grid + rowGap;
            }
            var pinHead = CandyDraw.Pill(pin, "Pin", cw / 2 - 14 * K, -14 * K, 28 * K, 28 * K, PHex("#FF4D6D"), GameUi.Ink, -1, 4 * K); pinHead.raycastTarget = false;
            CandyDraw.RoundRect(pinHead.transform, "Shine", 8, 7, 9, 6, new Color(1, 1, 1, .6f)).raycastTarget = false;
            if (!Tw.Instant && !feel.ReducedMotion)
            {
                void Sway() { if (pin == null) return; Tw.Run(pin, Tw.ChRotate, 4f, Ease.Linear, k => pin.localRotation = Quaternion.Euler(0, 0, 5 - 6.5f * (1 - Mathf.Cos(k * Mathf.PI * 2)) / 2), Sway); }
                Sway();
            }
            else pin.localRotation = Quaternion.Euler(0, 0, 4);
        }

        static string ShapeName(List<Vector2Int> shape)
        {
            int n = shape.Count, w = shape.Max(c => c.x) + 1, h = shape.Max(c => c.y) + 1;
            if (n == 1) return "Dot";
            if (n == 2) return "Pair";
            if (w == 1 || h == 1) return n == 3 ? "Bar" : "Long bar";
            if (n == 4 && w == 2 && h == 2) return "Square";
            if (n == 3) return "Corner";
            if (n == 5 && w == 3 && h == 3 && shape.Contains(new Vector2Int(1, 1)) && !shape.Contains(Vector2Int.zero)) return "Cross";
            if (n == 4)
            {
                var cols = shape.GroupBy(c => c.x).Select(g => g.Count()).ToList();
                var rws = shape.GroupBy(c => c.y).Select(g => g.Count()).ToList();
                if (cols.Contains(3) || rws.Contains(3)) return shape.Any(c => shape.Count(o => o.y == c.y) == 3 && c.x == 1 && shape.Any(z => z.x == 1 && z.y != c.y)) ? "Tee" : "Ell";
                return "Zigzag";
            }
            return n + "-patch";
        }

        // ------------------------------------------------------------------ shelf
        void BuildShelf()
        {
            // Puzzle.dc.html tray: one rounded wooden box (border 5, radius 26, ink drop 8). Same rounding inside and out.
            CandyDraw.RoundRect(page, "Spool shelf drop", ShelfRect.x, ShelfRect.y + 10, ShelfRect.width, ShelfRect.height, GameUi.Ink, 32.5f).raycastTarget = false;
            var shelf = CandyDraw.Pill(page, "Spool shelf", ShelfRect.x, ShelfRect.y, ShelfRect.width, ShelfRect.height, PHex("#C98B5A"), GameUi.Ink, 32.5f, 6.25f);
            CandyDraw.RoundRect(shelf.transform, "Lip", 6.25f + 10, 6.25f + 6, ShelfRect.width - 12.5f - 20, 8, new Color(1, 1, 1, .16f)).raycastTarget = false;
            float sw = 62, gap = (ShelfRect.width - 60 - Threads.Length * sw) / (Threads.Length - 1);
            for (int i = 0; i < Threads.Length; i++)
            {
                int index = i;
                var root = U.Rect(page, Threads[i].name + " thread", ShelfRect.x + 30 + i * (sw + gap), ShelfRect.y + 18, sw, 88);
                var img = GckArt.Image(root, "Candy/ui/spool_tint", 0, 0, sw, 88); img.raycastTarget = true; img.color = Color.white;
                // Only the thread part takes the colour: a clipped, tinted copy over the white thread.
                var clip = U.Rect(root, "Thread", sw * 22 / 120f, 88 * 34 / 168f, sw * 76 / 120f, 88 * 100 / 168f); clip.gameObject.AddComponent<RectMask2D>();
                var tint = GckArt.Image(clip, "Candy/ui/spool_tint", -sw * 22 / 120f, -88 * 34 / 168f, sw, 88); tint.color = Threads[i].color; tint.raycastTarget = false;
                var b = root.gameObject.AddComponent<Button>(); b.targetGraphic = img; b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { PickThread(index, true); coachThreadPicked = true; });
                spools.Add(root);
            }
            PickThread(threadIndex, false);
        }

        int strokePainted;
        /// <summary>After a patch is finished, switch to a random thread, preferring colours not yet on the cloth.</summary>
        void NextThread()
        {
            if (Threads.Length < 2) return;
            var onCloth = new HashSet<int>(session.PaintMap().Values.Select(v => v % 16));
            var fresh = Enumerable.Range(0, Threads.Length).Where(i => i != threadIndex && !onCloth.Contains(i)).ToList();
            if (fresh.Count == 0) fresh = Enumerable.Range(0, Threads.Length).Where(i => i != threadIndex).ToList();
            int pick = fresh[UnityEngine.Random.Range(0, fresh.Count)];
            // Never swap the spool in the middle of a new stroke that started within this short delay.
            Tw.Delay(page, .08f, () => { if (page != null && !stroking) PickThread(pick, true); });
        }

        void PickThread(int index, bool sound)
        {
            threadIndex = index; session.Color = index;
            for (int i = 0; i < spools.Count; i++)
            {
                var target = new Vector2(spools[i].anchoredPosition.x, -(ShelfRect.y + 18 + (i == index ? -16 : 0) + 44));
                if (Tw.Instant || !sound) spools[i].anchoredPosition = target;
                else { var rt = spools[i]; var from = rt.anchoredPosition; Tw.Run(rt, Tw.ChMove, .18f, Ease.OutBack, k => rt.anchoredPosition = Vector2.LerpUnclamped(from, target, k)); }
                spools[i].localScale = Vector3.one * (i == index ? 1.12f : 1f);
            }
            if (tool == Tool.Unpick) SetTool(Tool.Needle);
            if (sound) { feel.Sound("tick", 1.1f + index * .03f, .8f); Juice.Wobble(spools[index], 16); } // the new spool spins on its axle
            MarkActive();
        }

        // ------------------------------------------------------------------ right column: Granny, tools
        void BuildRight()
        {
            var card = GameUi.Sliced(page, "Candy/ui/card_cream", 1262, 20, 316, 352, 40); card.name = "Granny card";
            var gav = GckArt.Image(card.transform, "Candy/stickers/avatar_granny", 16, 16, 96, 96); gav.raycastTarget = false; gav.name = "Granny face";
            grannyFace = gav.rectTransform; Juice.Breathe(grannyFace, .025f, 2.6f);
            var name = GameUi.Heading(card.transform, "Granny", 122, 22, 180, 40, 28); name.alignment = TextAnchor.MiddleLeft;
            var role = U.Label(card.transform, "is watching you sew", 124, 62, 180, 30, 17, GameUi.Sub, TextAnchor.MiddleLeft); role.fontStyle = FontStyle.Bold;
            grannyText = U.Label(card.transform, "", 20, 122, 276, 130, 19, GameUi.Ink, TextAnchor.UpperLeft);
            grannyText.fontStyle = FontStyle.Bold; grannyText.resizeTextForBestFit = true; grannyText.resizeTextMinSize = 14; grannyText.resizeTextMaxSize = 19; grannyText.verticalOverflow = VerticalWrapMode.Truncate;
            checkButton = GameUi.Button(card.transform, "Show Granny!", 18, 262, 280, 72, Check, feel, true, 26); checkButton.name = "Show Granny";
            var over = GameUi.Button(card.transform, "Hand it over ›", 18, 262, 280, 72, () => host.OnCelebrationDone(), feel, true, 24);
            GameUi.SageButton(over); over.name = "Hand it over"; handOver = (RectTransform)over.transform; handOver.gameObject.SetActive(false);

            for (int i = 0; i < 3; i++)
            {
                var t = (Tool)i;
                var b = GameUi.RoundButton(page, ToolIcons[i], ToolNames[i] + " tool", 1276 + i * 102, 400, 86, () => SetTool(t), feel, "cream");
                toolButtons.Add(b);
                toolLabels.Add(GameUi.OnColor(GameUi.Heading(page, ToolNames[i], 1262 + i * 102, 488, 114, 30, 19)));
            }
            undoButton = GameUi.Button(page, "Undo", 1270, 540, 200, 72, Undo, feel, false, 24); undoButton.name = "Undo";
            GckArt.Image(undoButton.transform, "Candy/icons/undo_ink", 22, 14, 36, 36, true).raycastTarget = false;
            var restart = GameUi.RoundButton(page, "restart", "Restart", 1484, 536, 82, () => { if (!host.InputLocked) host.OnRestartRequested(); }, feel, "coral");
            hintButton = GameUi.Button(page, "Hint", 1270, 628, 296, 72, Hint, feel, false, 24); hintButton.name = "Hint";
            hintLabel = hintButton.GetComponentInChildren<Text>(); if (hintLabel != null) hintLabel.text = host.HintLabel;
            GckArt.Image(hintButton.transform, "Candy/icons/hint_ink", 60, 14, 38, 38, true).raycastTarget = false;
            // Fabric picker: owned fabrics from Mr. Bao's shop.
            var fl = GameUi.OnColor(GameUi.Heading(page, "Fabric", 1270, 708, 120, 30, 20)); fl.alignment = TextAnchor.MiddleLeft;
            int shown = 0;
            for (int f = 0; f < Fabrics.All.Length && shown < 5; f++)
            {
                if (!FabricOwned(f)) continue;
                int index = f;
                var chip = U.Rect(page, "Fabric " + Fabrics.All[f].id, 1270 + shown * 60, 740, 54, 54);
                var bgc = GameUi.Sliced(chip, "Candy/ui/card_mask", 0, 0, 54, 54, 40); bgc.color = GameUi.Linen; bgc.raycastTarget = true;
                bgc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                if (f > 0) { var pat = GckArt.Image(bgc.transform, "Candy/patterns/" + Fabrics.All[f].id, 0, 0, 54, 54); pat.type = Image.Type.Tiled; pat.color = GameUi.Sky; pat.pixelsPerUnitMultiplier = 2.2f; }
                var fr = GameUi.Sliced(chip, "Candy/ui/card_frame", 0, 0, 54, 54, 40); fr.raycastTarget = false;
                var b = chip.gameObject.AddComponent<Button>(); b.targetGraphic = bgc; b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => PickFabric(index));
                fabricChips.Add((fr, index));
                shown++;
            }
            int equipped = EquippedFabric();
            PickFabric(equipped > 0 && equipped < Fabrics.All.Length && FabricOwned(equipped) ? equipped : 0);
            // Difficulty
            var diff = GameUi.Sliced(page, "Candy/ui/chip_dark", 1300, 812, 278, 66, 40); diff.name = "Difficulty";
            GckArt.Image(diff.transform, GckGameApp.DifficultyBadge(level.difficulty), 14, 9, 48, 48, true).raycastTarget = false;
            string dname = GckGameApp.DifficultyName(level.difficulty) + (level.optional ? " · Bonus" : "");
            var dl = GameUi.Heading(diff.transform, dname, 70, 8, 196, 48, 22); dl.color = GameUi.Linen; dl.text = dname;
            dl.resizeTextForBestFit = true; dl.resizeTextMinSize = 14; dl.resizeTextMaxSize = dl.fontSize;
            SetTool(Tool.Needle);
        }

        void PickFabric(int index)
        {
            fabric = index;
            foreach (var (frame, i) in fabricChips) { frame.color = i == index ? GameUi.Honey : Color.white; frame.transform.parent.localScale = Vector3.one * (i == index ? 1.1f : 1f); }
            if (tool == Tool.Unpick) SetTool(Tool.Needle);
            MarkActive();
        }

        void SetTool(Tool t)
        {
            tool = t;
            for (int i = 0; i < toolButtons.Count; i++)
            {
                var img = toolButtons[i].targetGraphic as Image;
                if (img != null) img.sprite = GckArt.Load(i == (int)t ? "Candy/ui/round_yellow" : "Candy/ui/round_cream");
                toolButtons[i].transform.localScale = Vector3.one * (i == (int)t ? 1.08f : 1f);
            }
            MarkActive();
        }

        void Say(string line)
        {
            if (grannyText == null) return;
            grannyText.text = "“" + line + "”";
            if (!Tw.Instant) Tw.Punch(grannyText.transform, .05f, .25f);
            Juice.Hop(grannyFace, 10, 1, .3f); // Granny bobs whenever she talks
        }

        // ------------------------------------------------------------------ board drawing
        Rect CellRect(Vector2Int c) => new Rect(gx + c.x * cell, gy + c.y * cell, cell, cell);
        static void Clear(RectTransform layer) { for (int i = layer.childCount - 1; i >= 0; i--) Destroy(layer.GetChild(i).gameObject); }

        /// <summary>Full redraw (changed == null: start, undo, check) or just the changed cells and their stitches.</summary>
        void DrawBoard(bool pop, IEnumerable<Vector2Int> changed = null)
        {
            var map = session.PaintMap();
            var pieceOf = new Dictionary<Vector2Int, int>();
            for (int i = 0; i < session.State.pieces.Count; i++) foreach (var c in session.State.pieces[i].cells) pieceOf[c] = i;
            if (changed == null || cellViews.Count == 0)
            {
                Clear(boardLayer); Clear(lineLayer); Clear(markLayer); cellViews.Clear(); edgeViews.Clear();
                foreach (var c in level.board) DrawCell(c, map, pieceOf, false);
                foreach (var c in level.board) DrawEdges(c, map);
                foreach (var m in level.marks) Mark(m);
                return;
            }
            var set = new HashSet<Vector2Int>(changed);
            var owners = new HashSet<Vector2Int>();
            foreach (var c in set)
            {
                if (!boardSet.Contains(c)) continue;
                DrawCell(c, map, pieceOf, pop);
                // c owns its right/up stitches; its left and down neighbours own the other two.
                owners.Add(c); owners.Add(c + Vector2Int.left); owners.Add(c + Vector2Int.down);
            }
            foreach (var o in owners) if (boardSet.Contains(o)) DrawEdges(o, map);
        }

        void DrawCell(Vector2Int c, Dictionary<Vector2Int, int> map, Dictionary<Vector2Int, int> pieceOf, bool pop)
        {
            if (cellViews.TryGetValue(c, out var old) && old != null) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
            var r = CellRect(c);
            bool painted = map.TryGetValue(c, out var col);
            var img = U.Panel(boardLayer, "Cell " + c.x + "," + c.y, r.x, r.y, r.width, r.height, painted ? ThreadColor(col) : new Color(1, .985f, .95f), false);
            cellViews[c] = img;
            if (!painted) return;
            // a soft highlight band makes each square read as padded cloth
            U.Panel(img.transform, "Sheen", 4, 4, r.width - 8, r.height * .18f, new Color(1, 1, 1, .22f));
            int fab = FabricOf(col);
            if (fab > 0 && fab < Fabrics.All.Length)
            {
                var pat = GckArt.Image(img.transform, "Candy/patterns/" + Fabrics.All[fab].id, 0, 0, r.width, r.height); pat.type = Image.Type.Tiled; pat.raycastTarget = false;
                // keep the pattern lined up across a patch
                pat.pixelsPerUnitMultiplier = 128f / Mathf.Max(cell, 1) * .9f;
            }
            if (pieceOf.TryGetValue(c, out var pi) && badPieces.Contains(pi))
            {
                var stripes = GckArt.Image(img.transform, "Candy/patterns/stripes", 0, 0, r.width, r.height); stripes.type = Image.Type.Tiled; stripes.color = new Color(.12f, .1f, .3f, .55f); stripes.name = "Wrong patch";
                if (!Tw.Instant) Tw.Run(img.rectTransform, Tw.ChShake, .4f, Ease.Linear, k => img.rectTransform.anchoredPosition = new Vector2(r.center.x + Mathf.Sin(k * 40) * 4 * (1 - k), -r.center.y));
            }
            if (pop && !Tw.Instant) Tw.ScaleFrom(img.transform, Vector3.one * .7f, .18f, Ease.OutBack);
        }

        static readonly Vector2Int[] Sides = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };
        /// <summary>Ink where patches meet or the cloth ends, dashed stitches inside a patch / on bare cloth.</summary>
        void DrawEdges(Vector2Int c, Dictionary<Vector2Int, int> map)
        {
            if (edgeViews.TryGetValue(c, out var old) && old != null) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
            var group = U.Rect(lineLayer, "Stitches " + c.x + "," + c.y, 0, 0, 1600, 900);
            edgeViews[c] = group;
            foreach (var d in Sides)
            {
                var n = c + d; bool inside = boardSet.Contains(n);
                if (inside && (d == Vector2Int.left || d == Vector2Int.down)) continue; // shared edges drawn once
                int caa = map.TryGetValue(c, out var ca) ? ca : -1;
                int cb = inside && map.TryGetValue(n, out var nb) ? nb : -1;
                bool wall = inside && session.Walled(c, n);
                bool boundary = !inside || caa != cb || wall;
                var r = CellRect(c);
                float x0, y0, len = cell; bool vertical;
                if (d == Vector2Int.right) { x0 = r.xMax; y0 = r.y; vertical = true; }
                else if (d == Vector2Int.left) { x0 = r.x; y0 = r.y; vertical = true; }
                else if (d == Vector2Int.up) { x0 = r.x; y0 = r.yMax; vertical = false; }
                else { x0 = r.x; y0 = r.y; vertical = false; }
                if (wall) Line(group, x0, y0, len, vertical, 9, GameUi.Honey, true);
                else if (boundary) Line(group, x0, y0, len, vertical, 5, GameUi.Ink, false);
                else Dashes(group, x0, y0, len, vertical, caa < 0 ? new Color(.85f, .76f, .62f) : new Color(1, 1, 1, .6f));
            }
        }

        static void Line(RectTransform layer, float x, float y, float len, bool vertical, float thick, Color color, bool outline)
        {
            var im = vertical ? U.Panel(layer, "Edge", x - thick / 2, y - thick / 2, thick, len + thick, color, false)
                              : U.Panel(layer, "Edge", x - thick / 2, y - thick / 2, len + thick, thick, color, false);
            if (outline) { var o = im.gameObject.AddComponent<Outline>(); o.effectColor = GameUi.Ink; o.effectDistance = new Vector2(2, -2); }
        }

        static void Dashes(RectTransform layer, float x, float y, float len, bool vertical, Color color)
        {
            for (float t = len * .15f; t < len * .9f; t += len * .28f)
            {
                float l = len * .14f;
                if (vertical) U.Panel(layer, "Stitch", x - 1.2f, y + t, 2.4f, l, color, false);
                else U.Panel(layer, "Stitch", x + t, y - 1.2f, l, 2.4f, color, false);
            }
        }

        /// <summary>≠ thread: the two patches must be different shapes. = thread: the same shape.</summary>
        void Mark(EdgeMark m)
        {
            var ra = CellRect(m.a); var rb = CellRect(m.b);
            var mid = (ra.center + rb.center) / 2;
            var badge = U.Panel(markLayer, "Special thread", mid.x - 20, mid.y - 20, 40, 40, m.type == "delta" ? GameUi.Terracotta : GameUi.Sky);
            badge.sprite = GckArt.Load("Candy/ui/round_cream"); badge.color = m.type == "delta" ? GameUi.Terracotta : GameUi.Sky;
            GameUi.OnColor(GameUi.Heading(badge.transform, m.type == "delta" ? "≠" : "=", 0, 0, 40, 34, 24));
        }

        // ------------------------------------------------------------------ state → UI
        void Refresh()
        {
            var r = session.Validate();
            int filled = r.filled, total = Mathf.Max(1, r.total);
            if (coverText != null) coverText.text = filled + "/" + total;
            if (coverFill != null)
            {
                float inner = trackW - 7.5f, h = trackH - 7.5f, w = Mathf.Max(h, inner * filled / total);
                coverFill.sizeDelta = new Vector2(w, h); coverFill.anchoredPosition = new Vector2(trackX + 3.75f + w / 2, -(trackY + 3.75f + h / 2));
                if (needle != null) needle.anchoredPosition = new Vector2(Mathf.Min(trackX + 3.75f + w, trackX + trackW - 6), needle.anchoredPosition.y);
            }
            if (undoButton != null) undoButton.interactable = session.CanUndo && !celebrated;
            if (hintButton != null) hintButton.interactable = host.HintUnlocked && !celebrated;
            if (hintLabel != null) hintLabel.text = host.HintLabel;
            if (checkButton != null) checkButton.gameObject.SetActive(!celebrated);
            if (handOver != null) handOver.gameObject.SetActive(celebrated);
        }

        void SetMessage(string text, bool good)
        {
            if (message == null) return;
            message.text = text; message.color = good ? GameUi.Sage : GameUi.Terracotta;
            if (!Tw.Instant) Tw.Punch(message.transform, .12f, .3f);
        }

        void MarkActive() { idleSince = Time.unscaledTime; lastInput = Time.unscaledTime; fillGlowed = false; }
        bool Blocked => celebrated || host.InputLocked;

        // ------------------------------------------------------------------ input
        bool PointerCell(Vector2 screen, out Vector2Int c)
        {
            c = default;
            var canvas = page.GetComponentInParent<Canvas>();
            var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(page, screen, cam, out var local)) return false;
            // page pivot is centre: convert to top-left design pixels
            var p = new Vector2(local.x + page.rect.width / 2, page.rect.height / 2 - local.y);
            int x = Mathf.FloorToInt((p.x - gx) / cell), y = Mathf.FloorToInt((p.y - gy) / cell);
            c = new Vector2Int(x, y);
            return boardSet.Contains(c);
        }

        void BoardDown(PointerEventData e)
        {
            if (Blocked) return;
            if (!PointerCell(e.position, out var c)) return;
            // Right mouse button: unpick the whole patch under the pointer (any tool); dragging unpicks every patch it
            // passes. Only once Unpick is unlocked (from lesson 2). Middle button: nothing.
            if (e.button == PointerEventData.InputButton.Right)
            {
                if (!UnpickAllowed) return;
                MarkActive();
                session.BeginStroke(); rightStroking = true; lastCell = null;
                UnpickPatchAt(c);
                return;
            }
            if (e.button != PointerEventData.InputButton.Left) return;
            MarkActive();
            if (tool == Tool.Fill)
            {
                var region = session.RegionAt(c);
                if (Apply(region, fabric * 16 + threadIndex))
                {
                    feel.Sound("sparkle", 1.2f, .5f); host.Track("paint", "", 1); host.Track("fill", "", 1);
                    if (!celebrated) { FinishPatch(c); NextThread(); }
                }
                return;
            }
            session.BeginStroke(); stroking = true; lastCell = null; lastPainted = null; strokePainted = 0; strokeNote = 0;
            // Pressing a painted square with the needle: hold it (or drag away from it) to pick up that thread and
            // keep sewing in it; a quick tap repaints it with the current spool.
            if (tool == Tool.Needle && session.PaintMap().ContainsKey(c)) { BeginHold(c); return; }
            PaintAt(c);
        }

        // Pentatonic steps: a stroke climbs like a little tune instead of repeating one tick.
        static readonly int[] StrokeScale = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24 };
        static float NotePitch(int step) => .9f * Mathf.Pow(2, StrokeScale[Mathf.Min(step, StrokeScale.Length - 1)] / 12f);

        void PaintAt(Vector2Int c)
        {
            if (lastCell == c) return;
            lastCell = c;
            bool unpick = tool == Tool.Unpick;
            int oldColor = -1;
            if (unpick && !session.PaintMap().TryGetValue(c, out oldColor)) return;
            if (Apply(new[] { c }, unpick ? -1 : fabric * 16 + threadIndex))
            {
                if (unpick) { feel.Sound("snip", UnityEngine.Random.Range(.95f, 1.1f), .8f); UnpickFx(c, ThreadColor(oldColor)); }
                else { feel.Sound("tick", NotePitch(strokeNote++), .75f, true); strokePainted++; lastPainted = c; Ripple(c); }
            }
        }

        /// <summary>Right click: snip away the whole patch under the pointer, like the Unpick tool does square by square
        /// (same snip sound and falling squares; the stroke it belongs to is one Undo step). Bare cloth: nothing.</summary>
        bool rightStroking;
        void UnpickPatchAt(Vector2Int c)
        {
            if (lastCell == c) return;
            lastCell = c;
            int index = session.PieceAt(c); if (index < 0) return;
            var cells = session.State.pieces[index].cells.ToList();
            var map = session.PaintMap();
            var colors = cells.ToDictionary(x => x, x => map.TryGetValue(x, out var v) ? v : 0);
            if (!Apply(cells, -1)) return;
            feel.Sound("snip", UnityEngine.Random.Range(.95f, 1.1f), .8f);
            foreach (var x in cells) UnpickFx(x, ThreadColor(colors[x]));
            feel.Vibrate(FeelService.Buzz.Light);
        }

        // ------------------------------------------------------------------ hold to pick up a thread
        void BeginHold(Vector2Int c)
        {
            holdCell = c; holdStart = Time.unscaledTime; lastCell = c;
            var r = CellRect(c);
            holdRing = U.Panel(fxLayer, "Hold ring", r.x - 6, r.y - 6, r.width + 12, r.height + 12, new Color(1, 1, 1, 0));
            var ring = holdRing;
            if (!Tw.Instant) Tw.Run(ring, Tw.ChValue, HoldTime, Ease.OutQuad, k =>
            {
                ring.color = new Color(1, 1, 1, .45f * k);
                ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, k);
            });
        }

        void EndHold() { if (holdRing != null) Destroy(holdRing.gameObject); holdRing = null; holdCell = null; }

        /// <summary>Moved away or let go before the hold finished: paint the pressed square as a normal stroke.</summary>
        void CancelHold()
        {
            if (!holdCell.HasValue) return;
            var start = holdCell.Value; EndHold();
            lastCell = null; PaintAt(start);
        }

        void PickFromCell(Vector2Int c, bool announce = true)
        {
            EndHold();
            if (!session.PaintMap().TryGetValue(c, out var value)) return;
            int fab = FabricOf(value), thread = value % 16 % Threads.Length;
            if (fab != fabric && fab >= 0 && fab < Fabrics.All.Length && FabricOwned(fab)) PickFabric(fab);
            PickThread(thread, true);
            feel.Sound("pick", 1.1f, .8f); feel.Vibrate(FeelService.Buzz.Light);
            if (cellViews.TryGetValue(c, out var view) && view != null && !Tw.Instant) Tw.Punch(view.transform, .18f, .3f);
            var r = CellRect(c);
            if (announce) feel.FloatText(fxLayer, Threads[thread].name + "!", new Vector2(r.center.x, r.y - 10), GameUi.Linen, 26, 50);
            lastCell = c; // keep stroking from here with the picked-up thread
        }

        // ------------------------------------------------------------------ patch feedback
        /// <summary>A stroke just ended: if the patch under it matches a shape on the order card, celebrate it a little.</summary>
        void FinishPatch(Vector2Int at)
        {
            int index = session.PieceAt(at); if (index < 0) return;
            var piece = session.State.pieces[index];
            string canon = DemoEngine.Canonical(piece.cells);
            var row = shapeRows.FirstOrDefault(s => s.canon == canon);
            if (row.mini == null)
            {
                // Still able to grow into a card shape: stay quiet. A dead end: Granny says so, kindly.
                if (CanGrowIntoCardShape(piece.cells)) feel.Sound("swish", .9f, .5f);
                else WrongShape(piece);
                return;
            }
            Juice.Hop(grannyFace, 14, 1, .32f);
            feel.Sound("place", 1.05f, .9f);
            feel.Vibrate(FeelService.Buzz.Light);
            Vector2 sum = Vector2.zero;
            foreach (var c in piece.cells)
            {
                sum += CellRect(c).center;
                if (!Tw.Instant && cellViews.TryGetValue(c, out var v) && v != null) Tw.Punch(v.transform, .12f, .3f);
            }
            feel.Sparks(fxLayer, sum / piece.cells.Count, ThreadColor(piece.color), 10, .7f);
            if (!Tw.Instant) { Tw.Punch(row.mini, .3f, .4f); Tw.Punch(row.label, .2f, .4f); }
        }

        /// <summary>The cloth gives under the needle: the four neighbours dip a little.</summary>
        void Ripple(Vector2Int c)
        {
            if (Tw.Instant) return;
            foreach (var d in Sides)
                if (cellViews.TryGetValue(c + d, out var v) && v != null && !Tw.IsRunning(v.transform, Tw.ChScale))
                    Tw.Run(v.transform, Tw.ChScale, .22f, Ease.Linear, k => { if (v != null) v.transform.localScale = Vector3.one * (1 - Mathf.Sin(k * Mathf.PI) * .07f); });
        }

        /// <summary>True if some card shape (turned or flipped), placed on the cloth, could still contain all these cells.</summary>
        bool CanGrowIntoCardShape(List<Vector2Int> cells)
        {
            var p0 = cells[0];
            foreach (var template in level.bank)
            {
                var shape = DemoEngine.Normalize(template);
                for (int o = 0; o < 8; o++)
                {
                    if (o == 4) shape = DemoEngine.Flip(shape);
                    if (shape.Count >= cells.Count)
                        foreach (var s in shape)
                        {
                            var t = p0 - s;
                            var placed = new HashSet<Vector2Int>(shape.Select(q => q + t));
                            if (cells.All(placed.Contains) && placed.All(boardSet.Contains)) return true;
                        }
                    shape = DemoEngine.Rotate(shape);
                }
            }
            return false;
        }

        /// <summary>The patch can no longer become any card shape: wobble it, nudge the order card, and let Granny explain.</summary>
        void WrongShape(DemoPiece piece)
        {
            feel.Sound("error", 1.15f, .55f); feel.Vibrate(FeelService.Buzz.Double); CoachMistake();
            SetMessage("That shape isn't on my order card!", false);
            Say("Oh dear, that patch isn't one of my shapes. Unpick a square or paint over it.");
            Juice.Hop(grannyFace, 12, 2, .25f);
            if (!Tw.Instant)
            {
                foreach (var c in piece.cells)
                    if (cellViews.TryGetValue(c, out var v) && v != null)
                    {
                        var rt = v.rectTransform; var home = rt.anchoredPosition;
                        Tw.Run(rt, Tw.ChShake, .45f, Ease.Linear, k => rt.anchoredPosition = home + new Vector2(Mathf.Sin(k * 38) * 6 * (1 - k), 0), () => { if (rt != null) rt.anchoredPosition = home; });
                        var flash = U.Panel(v.transform, "Wrong flash", 0, 0, v.rectTransform.sizeDelta.x, v.rectTransform.sizeDelta.y, new Color(1, 1, 1, .7f), false);
                        Tw.Run(flash, Tw.ChFade, .5f, Ease.OutQuad, k => flash.color = new Color(1, .3f, .35f, .7f * (1 - k)), () => { if (flash != null) Destroy(flash.gameObject); });
                    }
                if (orderCard != null) Juice.Wobble(orderCard, 5, .5f);
            }
        }

        /// <summary>Unpick: the square shrinks and drops away while a few loose threads fall.</summary>
        void UnpickFx(Vector2Int c, Color color)
        {
            if (Tw.Instant || fxLayer == null) return;
            var r = CellRect(c);
            var ghost = U.Panel(fxLayer, "Unpicked", r.x + 2, r.y + 2, r.width - 4, r.height - 4, color, false);
            var g = ghost.rectTransform; var home = g.anchoredPosition; float spin = UnityEngine.Random.Range(-30f, 30f);
            Tw.Run(g, Tw.ChMove, .32f, Ease.InQuad, k =>
            {
                g.localScale = Vector3.one * Mathf.Lerp(1, .25f, k);
                g.localRotation = Quaternion.Euler(0, 0, spin * k);
                g.anchoredPosition = home + new Vector2(0, -36 * k);
                ghost.color = new Color(color.r, color.g, color.b, 1 - k);
            }, () => { if (g != null) Destroy(g.gameObject); });
            for (int i = 0; i < 3; i++)
            {
                float len = r.width * UnityEngine.Random.Range(.35f, .6f);
                var strand = U.Panel(fxLayer, "Loose thread", r.center.x - 2, r.center.y - len / 2, 4, len, color, false);
                var s = strand.rectTransform; var start = s.anchoredPosition;
                float drift = UnityEngine.Random.Range(-40f, 40f), turn = UnityEngine.Random.Range(-200f, 200f), life = UnityEngine.Random.Range(.5f, .75f);
                Tw.Run(s, Tw.ChMove, life, Ease.Linear, k =>
                {
                    s.anchoredPosition = start + new Vector2(drift * k + Mathf.Sin(k * 9) * 6, -160 * k * k);
                    s.localRotation = Quaternion.Euler(0, 0, turn * k);
                    strand.color = new Color(color.r, color.g, color.b, 1 - k * k);
                }, () => { if (s != null) Destroy(s.gameObject); });
            }
        }

        bool Apply(IEnumerable<Vector2Int> cells, int color)
        {
            var list = cells.ToList();
            if (!session.PaintCells(list, color)) return false;
            badPieces.Clear(); ClearHint();
            if (message != null) message.text = "";
            AfterChange(list);
            return true;
        }

        /// <summary>Paints one whole patch with a colour none of its neighbours use (tools and tests).</summary>
        public string PaintPiece(List<Vector2Int> cells)
        {
            if (session.Won) return "already solved";
            var map = session.PaintMap(); var set = new HashSet<Vector2Int>(cells);
            var used = new HashSet<int>();
            foreach (var c in cells) foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                if (!set.Contains(c + d) && map.TryGetValue(c + d, out var col)) used.Add(col);
            int pick = Enumerable.Range(0, Threads.Length).Select(i => (threadIndex + i) % Threads.Length).First(i => !used.Contains(i));
            session.EndStroke();
            if (!session.PaintCells(cells, pick)) return "nothing to paint";
            badPieces.Clear(); ClearHint();
            AfterChange(cells);
            return null;
        }

        /// <summary>Kept for older callers: paints the selected template at an anchor.</summary>
        public string PlaceAt(Vector2Int anchor) => PaintPiece(session.Anchored(anchor));

        void AfterChange(IEnumerable<Vector2Int> changed)
        {
            DrawBoard(true, changed);
            Refresh();
            if (session.Won && !celebrated) { Celebrate(); return; }
            var r = session.Validate();
            if (r.filled == r.total) Say("All covered! Show me when you're ready, dear.");
            else if (UnityEngine.Random.value < .06f) Say(GoodLines[UnityEngine.Random.Range(0, GoodLines.Length)]);
        }

        void Update()
        {
            if (session == null) return;
            if (!session.Won && !host.InputLocked) session.Elapsed += Time.unscaledDeltaTime;
            if (rightStroking)
            {
                // Right-drag: every sewn patch the pointer passes is unpicked (one Undo step for the whole drag).
                if (Input.GetMouseButton(1) && !Blocked) { if (PointerCell(Input.mousePosition, out var rc)) UnpickPatchAt(rc); }
                else { rightStroking = false; lastCell = null; session.EndStroke(); }
            }
            if (stroking)
            {
                if (Input.GetMouseButton(0) || Input.touchCount > 0)
                {
                    Vector2 pos = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
                    Vector2Int c = default; bool on = !Blocked && PointerCell(pos, out c);
                    if (holdCell.HasValue)
                    {
                        if (on && c == holdCell.Value) { if (Time.unscaledTime - holdStart >= HoldTime) PickFromCell(c); }
                        // Dragging off a painted square carries ITS thread along (no need to wait for the hold), so the
                        // patch keeps growing in the same colour instead of turning into the current spool.
                        else if (!Blocked) { PickFromCell(holdCell.Value, false); if (on) PaintAt(c); }
                    }
                    else if (on) PaintAt(c);
                }
                else
                {
                    if (holdCell.HasValue && !Blocked) CancelHold(); // a quick tap on a painted square repaints it
                    EndHold();
                    stroking = false; session.EndStroke();
                    if (session.Painted > 0) host.Track("paint", "", 1);
                    // Lifting the finger finishes a patch: hand the player a fresh thread for the next one.
                    CoachStrokeEnded();
                    if (strokePainted > 0 && !session.Won && !celebrated)
                    {
                        if (lastPainted.HasValue) FinishPatch(lastPainted.Value);
                        NextThread();
                    }
                    strokePainted = 0; lastPainted = null;
                }
            }
            if (!celebrated && !host.InputLocked && Time.unscaledTime - idleSince > 18)
            {
                idleSince = Time.unscaledTime;
                Say(IdleLines[UnityEngine.Random.Range(0, IdleLines.Length)]);
            }
            if (!host.InputLocked && !celebrated)
            {
                if (UndoAllowed && Input.GetKeyDown(KeyCode.Z) && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))) Undo();
                if (Input.GetKeyDown(KeyCode.Escape)) host.OnPauseRequested();
            }
            CoachTick(); // lessons (levels 1-3), Fill glow after 20 s idle, level 7+ tips
        }

        // ------------------------------------------------------------------ actions
        public void SelectTemplate(int index, bool sound) => session.SelectTemplate(index);
        public void Rotate() { session.Rotate(); }
        public void Flip() { session.Flip(); }

        public void Undo()
        {
            if (Blocked || !session.Undo()) return;
            host.Track("undo", "", session.Undos);
            feel.Sound("back"); badPieces.Clear(); ClearHint();
            DrawBoard(false); Refresh(); MarkActive();
        }

        public void Redo()
        {
            if (Blocked || !session.Redo()) return;
            host.Track("redo", "", 1);
            feel.Sound("click"); DrawBoard(false); Refresh();
            if (session.Won && !celebrated) Celebrate();
        }

        void Check()
        {
            if (Blocked) return;
            session.Checking = true; session.Checks++;
            host.Track("check", "", 1);
            var r = session.Validate();
            badPieces = session.BadPieces();
            DrawBoard(false); Refresh();
            if (badPieces.Count > 0)
            {
                feel.Sound("error"); feel.Vibrate(FeelService.Buzz.Double);
                string text = badPieces.Count == 1 ? "1 patch isn't on my order card." : badPieces.Count + " patches aren't on my order card.";
                SetMessage(text, false); Say("Hmm, not quite. Look at the stripy patches, dear."); CoachMistake();
            }
            else if (r.filled < r.total)
            {
                feel.Sound("tick", .9f);
                SetMessage((r.total - r.filled) + " bits of cloth still bare", false); Say("Every patch so far is lovely. Cover the rest of the cloth!");
            }
            else { SetMessage("Perfect patchwork!", true); feel.Sound("sparkle"); }
        }

        List<List<Vector2Int>> reference;
        public void Hint()
        {
            if (!host.HintUnlocked || session.Won || celebrated) return;
            if (reference == null)
            {
                var solve = DemoEngine.Solve(level, new DemoState(), 500000);
                reference = solve.status == "solved" ? solve.solution : level.solution;
            }
            var have = new HashSet<string>(session.State.pieces.Select(p => DemoEngine.Signature(p.cells) + "@" + p.cells.Min(c => c.x) + "," + p.cells.Min(c => c.y)));
            var cells = reference.FirstOrDefault(p => !have.Contains(DemoEngine.Signature(p) + "@" + p.Min(c => c.x) + "," + p.Min(c => c.y)));
            if (cells == null) { Say("Everything is in place, dear. Show me!"); return; }
            // 3 free hints per chapter, then each costs coins (paid only when there is a patch to show).
            if (!host.TryPayHint(out var refusal)) { feel.Sound("back"); Say(refusal); return; }
            if (hintLabel != null) hintLabel.text = host.HintLabel;
            session.HintsUsed++;
            ClearHint();
            var marker = U.Rect(hintLayer, "Hint destination", 0, 0, 1600, 900);
            foreach (var c in cells)
            {
                var r = CellRect(c);
                var g = U.Panel(marker, "Hint square", r.x - 4, r.y - 4, r.width + 8, r.height + 8, new Color(1, .82f, .25f, .85f));
                g.raycastTarget = false; if (!Tw.Instant) Tw.Pulse(g.transform, .06f, .9f);
            }
            feel.Sound("sparkle");
            Say("Paint the glowing squares in one colour. That's a patch!");
            host.Track("hint_used", "", 0);
        }

        void ClearHint() { if (hintLayer != null) Clear(hintLayer); }

        // ------------------------------------------------------------------ win
        void Celebrate()
        {
            celebrated = true; stroking = false; EndHold(); ClearHint(); badPieces.Clear();
            host.OnSolved();
            Refresh();
            feel.Sound("win"); feel.Vibrate(FeelService.Buzz.Long);
            SetMessage("Perfect patchwork!", true);
            Say("Oh, it's perfect, dear! Every patch just right.");
            var tiles = cellViews.Values.Where(g => g != null).ToList();
            float min = tiles.Count > 0 ? tiles.Min(t => t.rectTransform.anchoredPosition.x - t.rectTransform.anchoredPosition.y) : 0;
            foreach (var img in tiles)
            {
                var target = img;
                float delay = (target.rectTransform.anchoredPosition.x - target.rectTransform.anchoredPosition.y - min) * .0012f;
                Tw.Delay(target, delay, () => { if (target != null) Tw.Punch(target.transform, .2f, .35f); });
            }
            var area = new Rect(gx, gy, level.width * cell, level.height * cell);
            Tw.Delay(this, .35f, () => { if (this != null) { feel.Confetti(fxLayer, 80); feel.Sparks(fxLayer, area.center, GameUi.Honey, 26, 1.6f); } });
            Tw.Delay(this, Tw.Instant ? 0 : 2.6f, () => host.OnCelebrationDone());
        }

        // ------------------------------------------------------------------ fabric (memory previews)
        /// <summary>One cell of fabric for previews: a flat candy colour with a soft sheen.</summary>
        public static Graphic Fabric(Transform parent, int pattern, float x, float y, float w, float h, Vector2Int cellPos, Color color)
        {
            var im = U.Panel(parent, "Fabric", x, y, w, h, color, false);
            U.Panel(im.transform, "Sheen", 3, 3, w - 6, h * .18f, new Color(1, 1, 1, .22f));
            var o = im.gameObject.AddComponent<Outline>(); o.effectColor = GameUi.Ink; o.effectDistance = new Vector2(1.5f, -1.5f);
            return im;
        }
    }

    /// <summary>Calls done once, after an unscaled real-time moment (independent of tween speed and Gentle motion).</summary>
    public sealed class TipTimer : MonoBehaviour
    {
        public float at; public System.Action done;
        void Update() { if (Time.unscaledTime < at) return; enabled = false; done?.Invoke(); }
    }
}
