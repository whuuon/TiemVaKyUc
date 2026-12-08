using System.Linq;
using MemoryShop.Core;
using MemoryShop.Data;
using UnityEngine;
using UnityEngine.UI;
using U = MemoryShop.Presentation.UIFactory;

namespace MemoryShop.Presentation
{
    /// <summary>19 · Order details (Order.dc.html): the pre-level card shown after MEND! and before the hoop.
    /// Left: the customer's ticket pinned to the wall. Right: the job (frame, allowed shapes, thank-you gifts).</summary>
    public sealed partial class GckGameApp
    {
        static readonly Color Paper = Hex("#FFFBF2"), Coral = Hex("#FF7A6B"), CoralInk = Hex("#E0584A"), Peach = Hex("#F4B9A6");

        static string FlawOf(int levelId) => StoryBook.For(levelId).flaw ?? "Waiting to be mended";

        void DrawOrderCandy()
        {
            var item = levels[Mathf.Clamp(selectedLevel, 0, levels.Count - 1)];
            var story = StoryBook.For(item.id);
            bool done = save.Data.completed.Contains(item.id), inProgress = board != null && !won && selectedLevel == activeLevelIndex;
            string no = OrderNo(item);

            CandyBackdrop(StoryBook.RoomFor(item.id), .22f); // the order's chapter room, same indigo wash + dots as before
            SubHeader("New order", "coral");

            // ---------------------------------------------------------- left: the order ticket (rotate -2deg)
            var ticket = R(page, "Order ticket", 44, 112, 440, 566, -2);
            RoundRect(ticket, "Ticket drop", 0, 10, 440, 566, Ink, 18).raycastTarget = false;
            var card = Pill(ticket, "Ticket", 0, 0, 440, 566, Paper, Ink, 18, 5);
            const float cx = 28, cy = 26, cw = 440 - 10 - 56;

            var face = Face(card.transform, "Customer", FaceOf(story.client), cx, cy, 92, 4, ClientBg(story.client));
            Tw.Delay(face, .5f, () => Juice.Hop(face, 14, 2, .34f)); // the customer waves hello
            float tx = cx + 92 + 16, ty = cy + (92 - 78) / 2f;
            T(card.transform, "ORDER " + no + " · FROM", tx, ty, cw - 108, 19, 14, Sub, TextAnchor.MiddleLeft, false);
            T(card.transform, story.client, tx, ty + 21, cw - 108, 32, 30, Ink);
            T(card.transform, story.item, tx, ty + 55, cw - 108, 23, 17, CoralInk);

            // Polaroid of the item (rotate 3deg): 4px border, 12px padding, 200px picture, caption.
            const float pw = 300, ph = 8 + 12 + 200 + 8 + 22 + 14;
            var pol = R(card.transform, "Polaroid", cx + (cw - pw) / 2, cy + 92 + 16, pw, ph, 3);
            RoundRect(pol, "Polaroid drop", 0, 6, pw, ph, Ink, 12).raycastTarget = false;
            var polCard = Pill(pol, "Polaroid card", 0, 0, pw, ph, Color.white, Ink, 12, 4);
            var pic = Pill(polCard.transform, "Picture", 12, 12, pw - 8 - 24, 200, Hex("#E4DCF7"), Ink, 8, 3);
            var picFill = pic.transform.Find("Fill").GetComponent<Image>();
            var dots = GckArt.Image(picFill.transform, "Candy/bg/dots_tile", 0, 0, (pw - 8 - 24 - 6) * K, 194 * K);
            dots.type = Image.Type.Tiled; dots.color = new Color(1, 1, 1, .7f); dots.pixelsPerUnitMultiplier = 1.8f; dots.raycastTarget = false;
            // The ticket shows the item as it came in (BEFORE); once mended, the after picture.
            var art = (done ? ArtOf(item.id) : BeforeArtOf(item.id) ?? ArtOf(item.id)) ?? "Candy/items/quilt";
            var artImg = Pic(pic.transform, art, (pw - 8 - 24 - 6 - 250) / 2, (194 - 184) / 2, 250, 184); artImg.name = "Item picture";
            T(polCard.transform, FlawOf(item.id), 0, 12 + 200 + 8, pw - 8, 22, 16, BodyInk, TextAnchor.MiddleCenter);

            // Dashed tear line, then the customer's words.
            float qy = cy + 92 + 16 + ph + 16;
            Dashes(card.transform, cx, qy, cw, true, 3, Peach);
            var quote = T(card.transform, "“" + story.opening + "”", cx, qy + 3 + 14, cw, 566 - 10 - 26 - (qy + 17), 17, Ink, TextAnchor.UpperLeft, false);
            quote.lineSpacing = 1.15f;

            // Washi tape and the stamp hang off the ticket's edges. Order.dc.html: the stamp reads BONUS (pink) for a bonus
            // order, MENDED (teal) once it is done, otherwise ORDER (coral).
            string stampTop = item.optional ? "BONUS" : done ? "MENDED" : "ORDER";
            Color stampCol = item.optional ? Hex("#FF4D6D") : done ? Hex("#1E9E92") : Hex("#E0584A");
            var tape = Pill(ticket, "Tape", 160, -16, 120, 30, new Color(1, 201 / 255f, 60 / 255f, .85f), Ink, .5f, 3);
            tape.rectTransform.localRotation = Quaternion.Euler(0, 0, -3); tape.raycastTarget = false;
            var stamp = R(ticket, "Stamp", 440 + 18 - 96, 18, 96, 96, 14);
            RoundRect(stamp, "Stamp face", 2, 2, 92, 92, new Color(1, 251 / 255f, 242 / 255f, .6f)).raycastTarget = false;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2 / 16, r = 46;
                var dash = R(stamp, "Stamp dash", 48 + Mathf.Cos(a) * r - 2, 48 + Mathf.Sin(a) * r - 6, 4, 12, a * Mathf.Rad2Deg); // tangent to the ring
                var im = dash.gameObject.AddComponent<Image>(); im.color = stampCol; im.raycastTarget = false;
            }
            if (!Tw.Instant) stamp.localScale = Vector3.zero;
            if (!Tw.Instant) Tw.Run(stamp, Tw.ChScale, .35f, Ease.OutBack, k => stamp.localScale = Vector3.one * Mathf.LerpUnclamped(2.2f, 1, k), () => { if (stamp != null) { stamp.localScale = Vector3.one; feel.Sound("place", .8f, .6f); } }, .6f); // thunk!
            T(stamp, stampTop, 0, 26, 96, 16, 13, stampCol, TextAnchor.MiddleCenter);
            T(stamp, no, 26, 44, 44, 24, 22, stampCol, TextAnchor.MiddleCenter);
            Pic(stamp, "Candy/items/star", 14, 48, 15, 15).color = stampCol;
            Pic(stamp, "Candy/items/star", 67, 48, 15, 15).color = stampCol;

            // ---------------------------------------------------------- right: the job
            var panel = Box(page, "Candy/ui/panel_cream", 520, 100, 736, 596); panel.name = "Order sheet";
            var pt = panel.transform;
            DashedFrame(pt, 4, 4, 736 - 10 - 8, 596 - 10 - 8, 22, 3, Peach);
            const float px = 28, py = 24, pcw = 736 - 10 - 56, pch = 596 - 10 - 48;

            T(pt, item.name, px, py, pcw - 120, 38, 38, Ink);
            int diff = Mathf.Clamp(item.difficulty, 1, 3);
            for (int i = 0; i < 3; i++)
            {
                var star = Pic(pt, "Candy/items/star", px + pcw - 98 + i * 34, py + 4, 30, 30);
                if (i >= diff) star.color = new Color(1, 1, 1, .3f);
            }

            string chapter = item.optional ? "Bonus order" : "Chapter " + (1 + levels.Where(l => !l.optional).ToList().IndexOf(item) / 6);
            float chipX = px;
            foreach (var (label, bg) in new[] { (chapter, "#E4DCF7"), (item.board.Count + " squares", "#D9F2EF"), ("No time limit", "#FFE8A3") })
            {
                float w = label.Length * 16 * .55f + 28 + 6;
                var chip = Pill(pt, "Chip " + label, chipX, py + 38 + 16, w, 36, Hex(bg), Ink, -1, 3);
                T(chip.transform, label, 0, -1, w - 6, 30, 16, Ink, TextAnchor.MiddleCenter);
                chipX += w + 10;
            }

            // The frame on a cutting mat.
            float rowY = py + 38 + 16 + 36 + 16;
            T(pt, "The frame", px, rowY, 330, 24, 20, Ink);
            var mat = Tile(pt, "Cutting mat", px, rowY + 32, 330, 300, Hex("#2EC4B6"), 22, 5);
            const float mw = 330 - 8, mh = 300 - 8;
            var gridLine = new Color(1, 1, 1, .18f);
            for (float gx = 24; gx < mw - 18; gx += 24) Fill(mat.transform, "Mat line", gx, 0, 2, mh, gridLine).raycastTarget = false;
            for (float gy = 24; gy < mh - 18; gy += 24) Fill(mat.transform, "Mat line", 0, gy, mw, 2, gridLine).raycastTarget = false;
            int bw = Mathf.Max(1, item.width), bh = Mathf.Max(1, item.height);
            float s = Mathf.Clamp(250f / Mathf.Max(bw, bh), 20, 46);
            float ox = (mw - bw * s) / 2, oy = (mh - bh * s) / 2;
            var tan = Hex("#D8C3A5");
            foreach (var c in item.board)
            {
                float x = ox + c.x * s, y = oy + c.y * s;
                RoundRect(mat.transform, "Cell ink", x - 1, y - 1, s + 2, s + 2, Ink, 2).raycastTarget = false;
                Pill(mat.transform, "Cell", x + 1, y + 1, s - 2, s - 2, Paper, tan, 1, 1.5f).raycastTarget = false;
            }

            // Allowed shapes, then the gifts.
            float rx = px + 330 + 24, rw = pcw - 330 - 24;
            T(pt, "Only these shapes", rx, rowY, rw, 24, 20, Ink);
            int n = item.bank.Count;
            float tile = Mathf.Min(96, (rw - 12 * (n - 1)) / Mathf.Max(1, n));
            for (int i = 0; i < n; i++)
            {
                var shape = DemoEngine.Normalize(item.bank[i]);
                var box = Tile(pt, "Shape " + (i + 1), rx + i * (tile + 12), rowY + 36, tile, tile, Color.white, 18, 4);
                int sw = shape.Max(c => c.x) + 1, sh = shape.Max(c => c.y) + 1;
                float cell = Mathf.Min(18, (tile - 8 - 20) / Mathf.Max(sw, sh) + 3), step = cell - 3;
                float sx = (tile - 8 - (sw * step + 3)) / 2, sy = (tile - 8 - (sh * step + 3)) / 2;
                foreach (var c in shape)
                {
                    RoundRect(box.transform, "Square ink", sx + c.x * step, sy + c.y * step, cell, cell, Ink, 2).raycastTarget = false;
                    Fill(box.transform, "Square", sx + c.x * step + 3, sy + c.y * step + 3, cell - 6, cell - 6, Hex("#B48CF2")).raycastTarget = false;
                }
            }
            float ny = rowY + 36 + tile + 12;
            T(pt, "Turned or flipped is fine. Any thread colour you like!", rx, ny, rw, 42, 15, BodyInk, TextAnchor.UpperLeft, false).lineSpacing = 1.1f;
            float gy0 = ny + 42 + 16;
            T(pt, "Thank-you gifts", rx, gy0, rw, 24, 20, Ink);
            float gx0 = rx, giftY = gy0 + 36;
            string coins = done ? "Mended" : "+" + DemoLevels.Reward(item.id);
            float coinW = 8 + 16 + 32 + 10 + coins.Length * 22 * .55f + 16;
            var coinGift = Pill(pt, "Coin gift", gx0, giftY, coinW, 56, Hex("#FFE8A3"), Ink, 18, 4);
            Pill(coinGift.transform, "Coin", 16, 8, 32, 32, Hex("#FFC93C"), Ink, -1, 3);
            T(coinGift.transform, coins, 16 + 32 + 10, 0, coinW - 8 - 58 - 8, 48, 22, Ink);
            var keepsake = KeepsakeOf(item.id);
            if (keepsake != null)
            {
                float kw = 8 + 16 + 20 + 10 + keepsake.Length * 18 * .55f + 16;
                var kg = Pill(pt, "Keepsake gift", gx0 + coinW + 12, giftY, Mathf.Min(kw, rw - coinW - 12), 56, Hex("#E4DCF7"), Ink, 18, 4);
                Pic(kg.transform, KeepsakeIcon(item.id), 8, 2, 36, 44).name = "Keepsake icon";
                T(kg.transform, keepsake, 16 + 20 + 10, 0, kw - 8 - 46 - 16, 48, 18, Ink);
            }

            // Buttons along the bottom of the sheet.
            float by = py + pch - 70;
            var all = Btn(pt, "All orders", "cream", px, by + 5, 10 * 21 * .55f + 56 + 8, 60, 21, () => Show(12), false);
            all.name = "All orders";
            string go = inProgress ? "Keep mending" : done ? "Mend again" : "Start mending";
            float goW = go.Length * 28 * .55f + 30 + 10 + 80 + 8;
            var start = Btn(pt, go, "yellow", px + pcw - goW, by, goW, 70, 28, () =>
            {
                if (inProgress) { selectedLevel = activeLevelIndex; Show(2); } else StartPuzzle(selectedLevel);
            }, false);
            start.name = "Start mending"; start.interactable = Unlocked(item);
            var lbl = start.GetComponentInChildren<Text>();
            var home = lbl.rectTransform.anchoredPosition;
            lbl.rectTransform.anchoredPosition = home + new Vector2(20 * K, 0);
            var needle = U.Rect(start.transform, "Needle icon", 0, 0, 30 * K, 30 * K);
            needle.anchoredPosition = home + new Vector2(-(go.Length * 28 * .55f / 2 + 10 + 15 - 20) * K, 0);
            var ni = needle.gameObject.AddComponent<Image>(); ni.sprite = GckArt.Load("Candy/icons/needle_ink"); ni.preserveAspect = true; ni.raycastTarget = false;
            if (start.interactable && !done && !Tw.Instant) Tw.Delay(start, .5f, () => { if (start != null) Tw.Pulse(start.transform, .03f, 1.3f); });

            PopIn(ticket); PopIn(panel.transform, .05f);
        }

        // ------------------------------------------------------------------ dashed lines (CSS border-style: dashed)
        static Sprite dashH, dashV;
        /// <summary>16 px period tile: 10 px dash, 6 px gap. Tiled, one image draws a whole dashed edge.</summary>
        static Sprite DashSprite(bool horizontal)
        {
            ref Sprite cached = ref horizontal ? ref dashH : ref dashV;
            if (cached != null) return cached;
            int w = horizontal ? 16 : 4, h = horizontal ? 4 : 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, y, new Color(1, 1, 1, (horizontal ? x : h - 1 - y) < 10 ? 1 : 0));
            tex.Apply(false, true);
            cached = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            return cached;
        }
        /// <summary>A dashed line (demo px) drawn by one tiled image.</summary>
        void Dashes(Transform p, float x, float y, float length, bool horizontal, float thick, Color c)
        {
            var im = horizontal ? Fill(p, "Dashes", x, y, length, thick, c) : Fill(p, "Dashes", x, y, thick, length, c);
            im.sprite = DashSprite(horizontal); im.type = Image.Type.Tiled; im.raycastTarget = false;
            // 16 source px = one 16 demo-px period. The tile is 4 px across, so lines up to 4 px thick are a
            // clipped strip of solid dash.
            im.pixelsPerUnitMultiplier = 1f / K;
        }
        /// <summary>Dashed rounded frame (the .stitch line inside candy panels): four dashed edges, corners left open.</summary>
        void DashedFrame(Transform p, float x, float y, float w, float h, float radius, float thick, Color c)
        {
            Dashes(p, x + radius, y, w - 2 * radius, true, thick, c);
            Dashes(p, x + radius, y + h - thick, w - 2 * radius, true, thick, c);
            Dashes(p, x, y + radius, h - 2 * radius, false, thick, c);
            Dashes(p, x + w - thick, y + radius, h - 2 * radius, false, thick, c);
        }
    }
}
