using System.Collections.Generic;
using System.Linq;
using MemoryShop.Core;
using MemoryShop.Data;
using UnityEngine;
using UnityEngine.UI;
using U = MemoryShop.Presentation.UIFactory;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// 12 · Quilt Map (Orders design board, v2). One chapter quilt piece at a time: 5 × 2 squares in snake order, a
    /// thread trail through the order buttons, Mai's sticker on the selected order, arrows to the other chapters and
    /// the selected order's card at the bottom. Demo pixels (1280 × 720) × K, like every Candy page.
    /// </summary>
    public sealed partial class GckGameApp
    {
        static readonly string[] PieceColors = { "#FF7A6B", "#2EC4B6", "#FFC93C", "#B48CF2" };
        static readonly string[] DifficultyColors = { "#6CC24A", "#3FB0F0", "#FFC93C", "#FF7A6B", "#B48CF2" };
        // Done squares: fabric colour + white motif (yellow dots, blue diagonal stripes, lilac gingham, pink small dots, green pinstripes).
        static readonly (string bg, string pattern, float tile, float alpha)[] MapFabrics =
        {
            ("#FFC93C", "dots", 26, .7f), ("#8FD8F0", "diag", 22, .55f), ("#C9A8F7", "gingham", 24, .45f),
            ("#FF9AC1", "smalldots", 14, .7f), ("#9BDB7A", "vstripes", 12, .5f),
        };
        static readonly Color MapLockedSquare = Hex("#EEEAF7");
        static readonly Dictionary<string, Material> mapFadeMats = new Dictionary<string, Material>();

        int MapCurrent() => board != null && !won ? activeLevelIndex : NextOrderIndex();
        int LevelIndexOf(int id) => levels.FindIndex(l => l.id == id);

        void BuildJourney(bool animate)
        {
            int current = MapCurrent();
            if (journeyBody != null) Destroy(journeyBody.gameObject);
            journeyCards.Clear(); journeyRings.Clear(); journeyNodes.Clear(); journeyAt.Clear(); journeyInfo = null; journeyMarker = null;
            journeyBody = U.Rect(page, "Quilt map", 0, 0, 1600, 900);
            var map = journeyBody;
            int chapters = Chapters.Length;
            if (journeyChapter < 0 || journeyChapter >= chapters)
                journeyChapter = journeySelected >= 0 && journeySelected < levels.Count ? ChapterOf(levels[journeySelected].id) : 0;

            MapTopBar(map);
            if (chapters > 0) MapPiece(map, journeyChapter, current, animate);
            if (chapters > 1)
            {
                MapArrow(map, "Previous chapter", 26, 330, -1);
                MapArrow(map, "Next chapter", 1196, 330, 1);
            }
            BuildJourneyInfo(false);
            if (chapters > 0) MaybeBonusCoach(map, journeyChapter); // Level 6: legend pulse + the dashed BONUS square, once
        }

        // ------------------------------------------------------------------ top bar
        void MapTopBar(Transform map)
        {
            // Title: white Fredoka 46 with an 8 px navy outline, tilted -2°.
            var title = T(map, "Quilt Map", 104, 20, 250, 58, 46, Color.white);
            title.name = "Map title"; title.rectTransform.localRotation = Quaternion.Euler(0, 0, 2);
            ThickOutline.Add(title, 8);

            // Only the coin pill on the right (the stars counter is gone).
            string coins = save.Data.coins.ToString();
            const float ch = 54, disc = 34;
            float cw = 4 + 8 + disc + 8 + coins.Length * 22 * .58f + 18 + 4;
            float cx = 1280 - 20 - cw;

            // Legend (Orders.dc.html .legend): cream pill, icon dot + name for the five difficulties and the bonus tag
            // (Fredoka 600 13, ink, no wrapping, 5 px between dot and name). Names are measured with the real font; if
            // the row would not fit between the title and the wallet, the gaps tighten, then the font steps down to 11.
            string[] names = { "Easy", "Gentle", "Medium", "Tricky", "Expert", "Bonus · can skip" };
            const float h = 40, icon = 24, between = 5, lx = 359, pad = 4 + 10;
            float maxW = cx - 24 - lx, size = 13, gap = 14, w = 0;
            var ink = Hex("#1E1B4B");
            var probe = LineText(map, "Legend probe", 0, 0, 18, size, ink, true);
            float[] widths;
            while (true)
            {
                probe.fontSize = Mathf.RoundToInt(size * K);
                widths = names.Select(n => MeasureDemo(probe, n)).ToArray();
                w = 2 * pad + widths.Sum() + names.Length * (icon + between) + (names.Length - 1) * gap;
                if (w <= maxW) break;
                if (gap > 6) gap -= 2; else if (size > 11) { size -= 1; gap = 10; } else break;
            }
            DestroyImmediate(probe.gameObject);
            RoundRect(map, "Legend drop", lx, 34 + 4, w, h, Ink).raycastTarget = false;
            var bar = Pill(map, "Order badges", lx, 34, w, h, Cream, Ink, -1, 4);
            float x = pad - 4;
            for (int i = 0; i < names.Length; i++)
            {
                Pic(bar.transform, i < 5 ? DifficultyBadge(i + 1) : "Candy/menu/diff_bonus", x, (h - 8 - icon) / 2, icon, icon).name = "Legend icon " + names[i];
                // LineText: no Truncate box (the old 18 px box hid the Baloo line entirely), no wrap.
                var t = LineText(bar.transform, "Legend " + names[i], x + icon + between, (h - 8 - 20) / 2, 20, size, ink, true);
                t.text = names[i];
                x += icon + between + widths[i] + gap;
            }
            var wallet = Pill(map, "Wallet", cx, 22, cw, ch, Ink, Cream);
            Pill(wallet.transform, "Coin", 8, (ch - 8 - disc) / 2, disc, disc, Hex("#FFC93C"), Color.white, -1, 3);
            T(wallet.transform, coins, 8 + disc + 8, 0, cw - 8 - (8 + disc + 8), ch - 8, 22, Cream);
            walletRt = wallet.rectTransform; walletAt = new Vector2((cx + 4 + 8 + disc / 2) * K, (22 + ch / 2) * K);
            shownCoins = save.Data.coins;
        }

        /// <summary>Map back button: 66 px cream rounded square (radius 20) with a navy chevron.</summary>
        void MapBackButton()
        {
            var root = R(page, "Back holder", 20, 18, 66, 70);
            RoundRect(root, "Back drop", 0, 4, 66, 66, Ink, 20).raycastTarget = false;
            var face = Pill(root, "Back", 0, 0, 66, 66, Cream, Ink, 20, 4); // "Back": validation looks for this name
            Chevron(face.transform, 29, 29, 11, -1, 5);
            Tap(face, Back);
        }

        void MapArrow(Transform map, string name, float x, float y, int dir)
        {
            var root = R(map, name, x, y, 58, 62);
            RoundRect(root, name + " drop", 0, 4, 58, 58, Ink).raycastTarget = false;
            var face = Pill(root, name + " face", 0, 0, 58, 58, Cream, Ink, -1, 4);
            Chevron(face.transform, 25, 25, 10, dir, 5);
            Tap(face, () =>
            {
                int n = Chapters.Length;
                journeyChapter = ((journeyChapter + dir) % n + n) % n;
                // The selection follows the page (it used to stay on the old chapter, so no sticker was drawn here):
                // the order Mai is up to if it is in this chapter, otherwise the chapter's first order. Never a placeholder.
                int cur = MapCurrent(); var ids = Chapters[journeyChapter];
                if (cur >= 0 && cur < levels.Count && ids.Contains(levels[cur].id)) journeySelected = cur;
                else foreach (int id in ids) { int li = LevelIndexOf(id); if (li >= 0) { journeySelected = li; break; } }
                feel.Sound("page", 1.1f, .6f);
                BuildJourney(true);
            });
        }

        /// <summary>A chevron centred on (cx, cy) inside p (demo px): two round navy bars, pointing left (-1) or right (1).</summary>
        void Chevron(Transform p, float cx, float cy, float half, int dir, float stroke)
        {
            var tip = new Vector2(cx + dir * half * .5f, cy);
            MapBar(p, new Vector2(cx - dir * half * .5f, cy - half), tip, stroke, Ink);
            MapBar(p, new Vector2(cx - dir * half * .5f, cy + half), tip, stroke, Ink);
        }

        Image MapBar(Transform p, Vector2 a, Vector2 b, float stroke, Color c)
        {
            Vector2 mid = (a + b) / 2, dv = b - a; float len = dv.magnitude + stroke;
            var bar = RoundRect(p, "Bar", mid.x - len / 2, mid.y - stroke / 2, len, stroke, c);
            bar.rectTransform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(dv.y, dv.x) * Mathf.Rad2Deg);
            bar.raycastTarget = false;
            return bar;
        }

        // ------------------------------------------------------------------ the chapter quilt piece
        /// <summary>Snake order: first row left → right, second row right → left. Returns the cell's top-left (demo px).</summary>
        static Vector2 MapCell(int k) { int row = k / 5, col = row % 2 == 0 ? k % 5 : 4 - k % 5; return new Vector2(19 + col * 208, 21 + row * 200); }
        static Vector2 MapNodeAt(int k) { var c = MapCell(k); return new Vector2(c.x + 104, c.y + 100); }

        void MapPiece(Transform map, int ch, int current, bool animate)
        {
            var ids = Chapters[ch]; bool open = ChapterOpen(ch);
            Color col = Hex(PieceColors[ch % PieceColors.Length]);
            var piece = R(map, "Chapter piece " + (ch + 1), 101, 132, 1078, 456, -.6f);
            RoundRect(piece, "Piece drop", 0, 10, 1078, 456, Ink, 30).raycastTarget = false;
            var body = Pill(piece, "Piece", 0, 0, 1078, 456, col, Ink, 30, 5);
            switch (ch % 4)
            {
                case 0: Patterned(body, 1068, 446, "dots", 30, Hex("#FFB3A8")); break;
                case 1: Patterned(body, 1068, 446, "diag", 28, new Color(1, 1, 1, .28f)); break;
                case 2: Patterned(body, 1068, 446, "dots", 30, new Color(1, 1, 1, .4f)); break;
                default: Patterned(body, 1068, 446, "diag", 28, new Color(1, 1, 1, .28f)); break;
            }
            var inner = R(piece, "Inner", 5, 5, 1068, 446);
            DashedRect(inner, "Stitch border", 8, 8, 1068 - 16, 446 - 16, 22, 3, new Color(1, 1, 1, .85f), 10, 7);

            // Squares, then the thread, then the order buttons on top.
            int selK = -1, curK = -1;
            for (int k = 0; k < ids.Length && k < 10; k++)
            {
                int li = LevelIndexOf(ids[k]); if (li < 0) continue;
                if (li == journeySelected) selK = k;
                if (li == current) curK = k;
                MapSquare(inner, ch, k, li, li == current);
            }
            int n = Mathf.Min(ids.Length, 10);
            // A short chapter still shows the whole 5 × 2 piece: the unused spots are empty, folded squares.
            for (int k = n; k < 10; k++) MapEmptySquare(inner, k);
            bool allDone = ids.Length > 0 && ids.All(id => save.Data.completed.Contains(id));
            MapTrail(inner, n, allDone ? n - 1 : curK);
            for (int k = 0; k < n; k++)
            {
                int li = LevelIndexOf(ids[k]); if (li < 0) continue;
                MapNode(inner, k, li, li == current, animate);
            }

            // Flags: chapter name (left) and mended count (right), half over the top edge.
            string flag = "Chapter " + (ch + 1) + " · " + ChapterNames[ch];
            float fw = flag.Length * 21 * .56f + 40, fh = 46;
            RoundRect(piece, "Chapter flag drop", 24, -24 + 4, fw, fh, Ink, 14).raycastTarget = false;
            var left = Pill(piece, "Chapter flag", 24, -24, fw, fh, col, Ink, 14, 4);
            Out(left.transform, flag, 0, -1, fw - 8, fh - 8, 21);
            int mended = ids.Count(id => save.Data.completed.Contains(id));
            string count = mended + " / " + ids.Length + " mended";
            float rw = count.Length * 18 * .55f + 36;
            var right = Pill(piece, "Mended flag", 1078 - 24 - rw, -24, rw, fh, Ink, Ink, 14, 4);
            T(right.transform, count, 0, 0, rw - 8, fh - 8, 18, Cream, TextAnchor.MiddleCenter);

            if (!open)
            {
                var veil = RoundRect(piece, "Folded", 0, 0, 1078, 456, new Color(Ink.r, Ink.g, Ink.b, .45f), 30); veil.raycastTarget = true;
                const float cw = 540, chh = 140;
                float x = (1078 - cw) / 2, y = (456 - chh) / 2;
                RoundRect(piece, "Folded card drop", x, y + 8, cw, chh, Ink, 24).raycastTarget = false;
                var card = Pill(piece, "Folded card", x, y, cw, chh, Cream, Ink, 24, 5);
                Pic(card.transform, "Candy/items/lock", 22, (chh - 10 - 72) / 2, 72, 72);
                T(card.transform, "Chapter " + (ch + 1) + " is still folded", 110, 30, cw - 10 - 130, 32, 24, Ink);
                T(card.transform, "Finish Chapter " + ch + " to open it.", 110, 70, cw - 10 - 130, 22, 15, BodyInk, TextAnchor.MiddleLeft, false);
            }

            // Mai's sticker on the selected order (only when it is in this chapter), on the very top layer: built last,
            // in its own layer over the piece (same origin as the squares), so no square, picture, label or ring covers it.
            if (selK >= 0 && journeyAt.ContainsKey(journeySelected))
            {
                var top = R(piece, "Top layer", 5, 5, 1068, 446);
                var mk = journeyMarker = R(top, "You are here", 0, 0, 60, 57);
                var pin = GckArt.Image(mk, "Candy/stickers/pin_mai", 0, 0, 60 * K, 57 * K, true); pin.name = "Mai pin"; pin.raycastTarget = false;
                MoveMarker(journeySelected, false);
                Juice.Repivot(pin.rectTransform, new Vector2(.5f, 0));
                if (!feel.ReducedMotion) pin.gameObject.AddComponent<Bobber>();
            }
        }

        /// <summary>One order's square: fabric by state, dashed 3 px border, client face, name (or "? ? ?").</summary>
        void MapSquare(Transform inner, int ch, int k, int li, bool here)
        {
            var item = levels[li]; var story = StoryBook.For(item.id);
            bool done = save.Data.completed.Contains(item.id), locked = !Unlocked(item), sel = li == journeySelected;
            var c = MapCell(k); float x = c.x + 5, y = c.y + 5, w = 198, h = 190;
            // Selected: inner 4 px cream ring and outer 4 px navy ring.
            var ring = R(inner, "Selected ring " + item.id, x - 8, y - 8, w + 16, h + 16);
            RoundRect(ring, "Navy ring", 0, 0, w + 16, h + 16, Ink, 26).raycastTarget = false;
            RoundRect(ring, "Cream ring", 4, 4, w + 8, h + 8, Cream, 22).raycastTarget = false;
            ring.gameObject.SetActive(sel);
            journeyRings[li] = ring.gameObject;

            var sq = R(inner, "Square " + item.id, x, y, w, h);
            Image face;
            if (done)
            {
                var f = MapFabrics[(k * 2 + ch) % MapFabrics.Length];
                face = RoundRect(sq, "Fabric", 0, 0, w, h, Hex(f.bg), 18);
                Patterned(face, w, h, f.pattern, f.tile, new Color(1, 1, 1, f.alpha), false);
            }
            else if (locked)
            {
                face = RoundRect(sq, "Fabric", 0, 0, w, h, MapLockedSquare, 18);
                Patterned(face, w, h, "diag", 18, new Color(185 / 255f, 180 / 255f, 214 / 255f, .35f), false);
            }
            else
            {
                face = RoundRect(sq, "Fabric", 0, 0, w, h, Hex("#FFF1C2"), 18);
                var pat = Patterned(face, w, h, "dots", 22, new Color(1, .79f, .24f, .3f), false);
                if (here && !feel.ReducedMotion) { var g = face.gameObject.AddComponent<MapGlow>(); g.targets = new Graphic[] { face, pat }; }
            }
            // Bonus orders: 4 px coral dashes instead of the normal 3 px border.
            if (item.optional) DashedRect(sq, "Bonus dashes", 0, 0, w, h, 18, 4, Hex("#FF4D6D"), 11, 7);
            else DashedRect(sq, "Dashes", 0, 0, w, h, 18, 3, locked ? Hex("#B9B4D6") : new Color(Ink.r, Ink.g, Ink.b, .45f), 9, 6);

            var portrait = ClientPortrait(sq, "Client", story.client, 8 * K, 8 * K, 40 * K, 3 * K);
            if (locked) { var mat = MapFade(MapLockedSquare); foreach (var g in portrait.GetComponentsInChildren<Graphic>(true)) g.material = mat; }

            // Number pill right of the face: difficulty dot (bonus: coral tag) + two-digit order number.
            string no = item.id.ToString("00");
            var pillLabel = LineText(sq, "Number", 0, 0, 22, 15, locked ? Sub : Ink, true);
            float numW = MeasureDemo(pillLabel, no);
            float pw = 3 + 3 + 20 + 4 + numW + 9 + 3;
            var pill = Pill(sq, "Number pill", 52, 14, pw, 28, locked ? Hex("#DCD8EC") : Color.white, Ink, -1, 3);
            var dot = Pic(pill.transform, item.optional ? "Candy/menu/diff_bonus" : DifficultyBadge(item.difficulty), 3, 1, 20, 20); dot.name = "Difficulty dot";
            if (locked) dot.material = MapFade(Hex("#DCD8EC"), .7f);
            pillLabel.text = no; pillLabel.transform.SetParent(pill.transform, false);
            var pr = pillLabel.rectTransform; pr.anchoredPosition = new Vector2((3 + 3 + 20 + 4) * K + pr.sizeDelta.x / 2, -(3 + 11) * K);

            T(sq, locked ? "? ? ?" : item.name, 8, h - 9 - 20, w - 16, 20, 15, locked ? Hex("#9C98B8") : Ink, TextAnchor.MiddleCenter);
            face.raycastTarget = true;
            var b = face.gameObject.AddComponent<Button>(); b.targetGraphic = face; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => PickOrder(li));
        }

        /// <summary>Placeholder square (no order yet): locked fabric and dashed border only. No node, face or label; not clickable.</summary>
        void MapEmptySquare(Transform inner, int k)
        {
            var c = MapCell(k); float w = 198, h = 190;
            var sq = R(inner, "Empty square " + (k + 1), c.x + 5, c.y + 5, w, h);
            var face = RoundRect(sq, "Fabric", 0, 0, w, h, MapLockedSquare, 18);
            Patterned(face, w, h, "diag", 18, new Color(185 / 255f, 180 / 255f, 214 / 255f, .35f), false);
            DashedRect(sq, "Dashes", 0, 0, w, h, 18, 3, Hex("#B9B4D6"), 9, 6);
            foreach (var g in sq.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        }

        /// <summary>The thread: cream running stitches through every order, solid coral up to the current one.</summary>
        void MapTrail(Transform inner, int n, int doneTo)
        {
            if (n < 2) return;
            // Through each node, bowing ±14 px between neighbours (alternating sides), smoothed Catmull-Rom style.
            var q = new List<Vector2>();
            for (int k = 0; k < n; k++)
            {
                var a = MapNodeAt(k) * K; q.Add(a);
                if (k + 1 < n)
                {
                    var b = MapNodeAt(k + 1) * K; var d = (b - a).normalized;
                    q.Add((a + b) / 2 + new Vector2(-d.y, d.x) * 14 * K * (k % 2 == 0 ? 1 : -1));
                }
            }
            ThreadPath.Create(inner, "Trail", CatmullRom(q, q.Count - 1), 6 * K, Cream, 12 * K, 9 * K);
            if (doneTo > 0) ThreadPath.Create(inner, "Trail done", CatmullRom(q, Mathf.Min(q.Count - 1, doneTo * 2)), 7 * K, Hex("#FF4D6D"));
        }

        static List<Vector2> CatmullRom(List<Vector2> q, int upTo, int samples = 12)
        {
            var pts = new List<Vector2> { q[0] };
            for (int i = 0; i < upTo; i++)
            {
                Vector2 p0 = q[Mathf.Max(0, i - 1)], p1 = q[i], p2 = q[i + 1], p3 = q[Mathf.Min(q.Count - 1, i + 2)];
                for (int s = 1; s <= samples; s++)
                {
                    float t = s / (float)samples, t2 = t * t, t3 = t2 * t;
                    pts.Add(.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3));
                }
            }
            return pts;
        }

        /// <summary>
        /// Order "node": the level's item picture (150 × 112, contain) on a soft 5 px drop. Done = after picture + teal check
        /// badge; current = before picture, bobbing, with a "NEEDS MENDING" ribbon; locked = a flat dark silhouette.
        /// Levels without item art (21-23) keep the round numbered button.
        /// </summary>
        void MapNode(Transform inner, int k, int li, bool here, bool animate)
        {
            var item = levels[li];
            string after = ArtOf(item.id);
            if (after == null || GckArt.Load(after) == null) { MapRoundNode(inner, k, li, here, animate); return; }
            bool done = save.Data.completed.Contains(item.id), locked = !Unlocked(item);
            const float w = 150, h = 112; var at = MapNodeAt(k);
            var node = R(inner, "Order node " + item.id, at.x - w / 2, at.y - h / 2, w, h + 8);
            journeyNodes[li] = node; journeyAt[li] = at;
            bool current = here && !done;
            string pic = current ? (BeforeArtOf(item.id) ?? after) : after;
            if (!locked)
            {
                var shadow = Pic(node, pic, 0, 5, w, h); shadow.name = "Picture shadow";
                shadow.material = MapFade(Ink, 0); shadow.color = new Color(1, 1, 1, .35f);   // flat navy silhouette, 35 %
            }
            var main = Pic(node, pic, 0, 0, w, h); main.name = "Item picture"; main.raycastTarget = true;
            if (locked) { main.material = MapFade(Color.black, 0); main.color = new Color(1, 1, 1, .28f); }
            if (current && !feel.ReducedMotion) { var bob = main.gameObject.AddComponent<Bobber>(); bob.period = 1.6f; bob.height = 8 * K; }

            if (done)
            {
                // 30 px teal check badge at the picture's bottom-right (right 4, bottom 2).
                float bx = w - 4 - 30, by = h - 2 - 30;
                RoundRect(node, "Check drop", bx, by + 3, 30, 30, Ink).raycastTarget = false;
                var badge = Pill(node, "Done badge", bx, by, 30, 30, Hex("#2EC4B6"), Ink, -1, 3);
                MapBar(badge.transform, new Vector2(6.5f, 12.5f), new Vector2(10.5f, 16.5f), 3.4f, Color.white);
                MapBar(badge.transform, new Vector2(10.5f, 16.5f), new Vector2(18f, 7.5f), 3.4f, Color.white);
            }
            else if (current)
            {
                // "NEEDS MENDING" ribbon centred under the picture (bottom −6), tilted −3°.
                var lbl = LineText(node, "Ribbon text", 0, 0, 18, 13, Color.white, true);
                float tw = MeasureDemo(lbl, "NEEDS MENDING"), rw = 3 + 10 + tw + 10 + 3, rh = 24;
                var rib = R(node, "Needs mending", (w - rw) / 2, h + 6 - rh, rw, rh + 3, -3);
                RoundRect(rib, "Ribbon drop", 0, 3, rw, rh, Ink, 10).raycastTarget = false;
                var face = Pill(rib, "Ribbon", 0, 0, rw, rh, Hex("#FF4D6D"), Ink, 10, 3);
                lbl.text = "NEEDS MENDING"; lbl.transform.SetParent(face.transform, false);
                var lr = lbl.rectTransform; lr.anchoredPosition = new Vector2((3 + 10) * K + lr.sizeDelta.x / 2, -(rh / 2) * K);
            }

            var b = node.gameObject.AddComponent<Button>(); b.targetGraphic = main; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => PickOrder(li));
            journeyCards.Add((b, li));
            if (animate && !Tw.Instant) Tw.ScaleFrom(node, Vector3.one * .3f, .35f, Ease.OutBack, .03f * k);
        }

        /// <summary>Fallback for levels without item art: circle (bonus: dashed rounded square), state colour and number.</summary>
        void MapRoundNode(Transform inner, int k, int li, bool here, bool animate)
        {
            var item = levels[li];
            bool done = save.Data.completed.Contains(item.id), locked = !Unlocked(item), bonus = item.optional;
            float s = here ? 72 : 58; var at = MapNodeAt(k);
            var node = R(inner, "Order node " + item.id, at.x - s / 2, at.y - s / 2, s, s);
            journeyNodes[li] = node; journeyAt[li] = at;
            Color fill = done ? Hex("#2EC4B6") : here ? Hex("#FFC93C") : locked ? Hex("#7A75C0") : Hex("#FFC93C");
            RoundRect(node, "Node drop", 0, 6, s, s, Ink, bonus ? 18 : -1).raycastTarget = false;
            Image disc;
            if (bonus)
            {
                disc = RoundRect(node, "Node", 0, 0, s, s, fill, 18);
                DashedRect(node, "Bonus dashes", 0, 0, s, s, 18, 5, Ink, 9, 6);
            }
            else disc = Pill(node, "Node", 0, 0, s, s, fill, Ink, -1, 5);
            disc.raycastTarget = true;
            var num = T(node, item.id.ToString(), 0, 0, s, s, here ? 30 : 24, locked ? Hex("#D4D0F0") : Color.white, TextAnchor.MiddleCenter);
            num.name = "Number";
            if (!locked) ThickOutline.Add(num, 5);
            // (The difficulty now sits in the square's number pill, so the node has no badge.)

            var b = node.gameObject.AddComponent<Button>(); b.targetGraphic = disc; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => PickOrder(li));
            journeyCards.Add((b, li));
            if (animate && !Tw.Instant) Tw.ScaleFrom(node, Vector3.one * .3f, .35f, Ease.OutBack, .03f * k);
        }

        void PickOrder(int li)
        {
            if (modal != null) return;
            if (!Unlocked(levels[li]))
            {
                Toast("Finish the order before it first."); feel.Sound("tick", .8f);
                if (journeyNodes.TryGetValue(li, out var nd)) Juice.Wobble(nd, 10);
                return;
            }
            SelectJourney(li);
        }

        /// <summary>The selected order gets the cream + navy rings around its square.</summary>
        void RaiseNode(int index, bool up, bool animate)
        {
            if (journeyRings.TryGetValue(index, out var ring) && ring != null) ring.SetActive(up);
            if (up && animate && !Tw.Instant && journeyNodes.TryGetValue(index, out var node)) Tw.Punch(node, .12f, .3f);
        }

        /// <summary>Mai's sticker sits up-right of the selected order's picture (centre at node + (36, −86)) and hops there with a small overshoot.</summary>
        void MoveMarker(int index, bool animate)
        {
            if (journeyMarker == null) return;
            if (!journeyAt.TryGetValue(index, out var at)) { journeyMarker.gameObject.SetActive(false); return; }
            journeyMarker.gameObject.SetActive(true);
            var target = new Vector2((at.x + 36) * K, -(at.y - 86) * K);
            if (!animate || Tw.Instant) { journeyMarker.anchoredPosition = target; return; }
            var mk = journeyMarker;
            Tw.Move(mk, target, .38f, Ease.OutBack, () => { if (mk != null) feel.Sound("pop", 1.25f, .5f); });
        }

        // ------------------------------------------------------------------ bottom card
        void BuildJourneyInfo(bool animate)
        {
            if (journeyInfo != null) Destroy(journeyInfo.gameObject);
            if (journeyBody == null) return;
            journeyInfo = R(journeyBody, "Journey info", 240, 612, 800, 104);
            var panel = journeyInfo;
            if (journeySelected >= 0 && journeySelected < levels.Count)
            {
                var item = levels[journeySelected]; var story = StoryBook.For(item.id);
                bool inProgress = board != null && !won && journeySelected == activeLevelIndex, done = save.Data.completed.Contains(item.id), playable = Unlocked(item);
                RoundRect(panel, "Card drop", 0, 8, 800, 96, Ink, 26).raycastTarget = false;
                var card = Pill(panel, "Selected order", 0, 0, 800, 96, Cream, Ink, 26, 5); card.raycastTarget = true;
                const float innerW = 790, innerH = 86;
                // Face, name and quote all come from the same level's story entry.
                ClientPortrait(card.transform, "Customer", story.client, (5 + 8) * K, (5 + (innerH - 76) / 2) * K, 76 * K, 3 * K);

                // Right side, laid out from the right edge: CTA, keepsake, difficulty chip.
                float right = innerW - 12;
                string label = !playable ? "Locked" : inProgress ? "Continue" : done ? "Replay" : "Mend!";
                float bw = Mathf.Max(140, label.Length * 24 * .55f + 34 + 40);
                float bx = right - bw;
                var play = Btn(card.transform, label, playable ? "yellow" : "disabled", bx, (innerH - 62 - 6) / 2, bw, 62, 24, () =>
                {
                    if (!Unlocked(levels[journeySelected])) return;
                    if (inProgress) { selectedLevel = activeLevelIndex; Show(2); }
                    else { selectedLevel = journeySelected; Show(1); }
                });
                play.name = "Play order";
                var playLabel = play.GetComponentInChildren<Text>();
                if (!playable) { play.interactable = false; if (playLabel != null) playLabel.color = Sub; }
                else if (playLabel != null)
                {
                    // Play triangle in front of the word.
                    playLabel.alignment = TextAnchor.MiddleCenter;
                    var lr = playLabel.rectTransform; lr.anchoredPosition += new Vector2(12 * K, 0);
                    var tri = U.Panel(play.transform, "Play icon", 0, 0, 16 * K, 18 * K, Ink, false); tri.sprite = MapArt.Get("tri"); tri.raycastTarget = false;
                    float textW = label.Length * 24 * .5f;
                    tri.rectTransform.anchoredPosition = lr.anchoredPosition + new Vector2(-(textW / 2 + 14) * K, 0);
                    tri.rectTransform.anchorMin = tri.rectTransform.anchorMax = lr.anchorMin; tri.rectTransform.pivot = new Vector2(.5f, .5f);
                }

                float textRight = bx - 12;
                if (playable)
                {
                    string keep = KeepsakeOf(item.id) != null ? KeepsakeIcon(item.id) : "Candy/items/gift";
                    var ki = Pic(card.transform, keep, bx - 12 - 62, (innerH - 62) / 2, 62, 62); ki.name = "Keepsake";
                    string dn = DifficultyName(item.difficulty) + (item.optional ? " · Bonus" : "");
                    float dw = 3 + 10 + 12 + 6 + dn.Length * 14 * .56f + 12 + 3;
                    float dx = bx - 12 - 62 - 12 - dw;
                    var chip = Pill(card.transform, "Difficulty", dx, (innerH - 34) / 2, dw, 34, Color.white, Ink, -1, 3);
                    RoundRect(chip.transform, "Dot", 10, (28 - 12) / 2f, 12, 12, Hex(DifficultyColors[Mathf.Clamp(item.difficulty, 1, 5) - 1]));
                    T(chip.transform, dn, 10 + 12 + 6, 0, dw - 6 - 28, 28, 14, Ink);
                    textRight = dx - 12;
                }

                // Title line, left-aligned at the quote's x: "07 · Name" (Fredoka 23) + stars (done) + " · Client" (14 px).
                // Fixed sizes, no Best Fit and no vertical truncation (Baloo's tall line box made Unity drop the title),
                // each part measured and shortened with "…" if the line would run into the right-hand controls.
                float tx = 8 + 76 + 14, tw = Mathf.Max(60, textRight - tx);
                float starsW = done ? 3 * 19 + 4 : 0;
                var title = LineText(card.transform, "Order title", tx, 12, 28, 23, Ink, true);
                var who = LineText(card.transform, "Client", tx, 16, 22, 14, Sub, false);
                string whoText = " · " + story.client;
                float whoW = MeasureDemo(who, whoText);
                title.text = FitText(title, OrderNo(item) + " · " + item.name, tw - starsW - Mathf.Min(whoW, 70) - 8);
                float x = tx + MeasureDemo(title, title.text) + 6;
                if (done)
                    for (int i = 0; i < 3; i++)
                    {
                        var st = U.Panel(card.transform, "Star", 0, 0, 18 * K, 18 * K, Hex("#FF7A6B"), false); st.sprite = MapArt.Get("star"); st.raycastTarget = false;
                        Place(st.rectTransform, (5 + x) * K, (5 + 12 + 5) * K, 18 * K, 18 * K);
                        x += 19;
                    }
                who.text = FitText(who, whoText, tx + tw - x);
                var wr = who.rectTransform; wr.anchoredPosition = new Vector2((5 + x) * K + wr.sizeDelta.x / 2, wr.anchoredPosition.y);
                var quote = T(card.transform, "“" + story.opening + "”", tx, 48, tw, 22, 14, BodyInk, TextAnchor.MiddleLeft, false);
                quote.name = "Quote"; quote.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            if (animate && !Tw.Instant) { var g = journeyInfo.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0; Tw.Fade(g, 1, .18f, Ease.OutQuad); }
        }

        /// <summary>One-line label: fixed size, never wraps, never truncated vertically, left-aligned at (x, y) inside p (demo px).</summary>
        Text LineText(Transform p, string name, float x, float y, float h, float size, Color c, bool heading)
        {
            var t = T(p, "", x, y, 400, h, size, c, TextAnchor.MiddleLeft, heading);
            t.name = name; t.resizeTextForBestFit = false; t.fontSize = Mathf.RoundToInt(size * K);
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>Width of s drawn with this label's font and size, in demo px.</summary>
        static float MeasureDemo(Text label, string s)
        {
            var set = label.GetGenerationSettings(new Vector2(100000, 1000)); set.scaleFactor = 1;
            set.resizeTextForBestFit = false; set.horizontalOverflow = HorizontalWrapMode.Overflow; set.verticalOverflow = VerticalWrapMode.Overflow;
            return new TextGenerator().GetPreferredWidth(s, set) / K;
        }

        /// <summary>s, shortened with "…" until it fits in maxW demo px.</summary>
        static string FitText(Text label, string s, float maxW)
        {
            if (MeasureDemo(label, s) <= maxW) return s;
            for (int n = s.Length - 1; n > 1; n--) { string t = s.Substring(0, n).TrimEnd() + "…"; if (MeasureDemo(label, t) <= maxW) return t; }
            return "…";
        }

        // Painted portraits exist only for Granny Lanh, Little Bin and Mr. Tung. Every other client gets a monogram disc
        // (their initial on their own colour) instead of borrowing Granny's face, so face, name and quote always match.
        // Faces and portrait colours come from StoryBook's client table (all ten clients have a painted face now).
        static string ClientFace(string client) => StoryBook.ClientOf(client)?.face;
        static readonly string[] MonogramColors = { "#FFC93C", "#2EC4B6", "#B48CF2", "#FF9AC1", "#9BDB7A", "#8FD8F0", "#FF7A6B" };
        static Color ClientColor(string client)
        {
            var known = StoryBook.ClientOf(client); if (known != null) return Hex(known.color);
            int h = 0; foreach (char c in client ?? "") h = h * 31 + c;
            return Hex(MonogramColors[Mathf.Abs(h) % MonogramColors.Length]);
        }
        static string ClientInitial(string client)
        {
            var words = (client ?? "?").Split(' ').Where(w => w.Length > 0 && w != "family" && w != "mom").ToArray();
            return words.Length == 0 ? "?" : words[words.Length - 1].Substring(0, 1).ToUpperInvariant();
        }

        /// <summary>Client face in a round frame (design px like CandyDraw.Portrait); monogram when there is no painting.</summary>
        RectTransform ClientPortrait(Transform p, string name, string client, float x, float y, float size, float ring)
        {
            string pic = ClientFace(client);
            if (pic != null)
                return CandyDraw.Portrait(p, name, pic, x, y, size, ring, ClientColor(client), client == "Little Bin" || client == "Mr. Tung" ? 1.02f : 1.05f, .04f);
            var root = U.Rect(p, name, x, y, size, size);
            CandyDraw.RoundRect(root, "Disc", ring * .5f, ring * .5f, size - ring, size - ring, ClientColor(client)).raycastTarget = false;
            var edge = U.Panel(root, "Ring", 0, 0, size, size, CandyDraw.Ink, false); edge.sprite = CandyDraw.Ring(1 - 2 * ring / size); edge.type = Image.Type.Simple; edge.raycastTarget = false;
            var t = U.Label(root, ClientInitial(client), 0, 0, size, size, Mathf.RoundToInt(size * .5f), Color.white, TextAnchor.MiddleCenter);
            t.font = U.HeadingFont ?? U.Font; t.fontStyle = FontStyle.Bold; t.fontSize = Mathf.RoundToInt(size * .5f); t.raycastTarget = false; t.name = "Initial";
            t.verticalOverflow = VerticalWrapMode.Overflow;
            ThickOutline.Add(t, Mathf.Max(2, size * .05f));
            return root;
        }

        // ------------------------------------------------------------------ drawing helpers
        /// <summary>Width a label really draws at (Best Fit included), in demo px.</summary>
        static float TextWidthDemo(Text label)
        {
            var gen = new TextGenerator();
            var set = label.GetGenerationSettings(label.rectTransform.rect.size); set.scaleFactor = 1;
            if (set.resizeTextForBestFit) { gen.Populate(label.text, set); if (gen.fontSizeUsedForBestFit > 0) set.fontSize = gen.fontSizeUsedForBestFit; }
            set.resizeTextForBestFit = false; set.horizontalOverflow = HorizontalWrapMode.Overflow;
            return gen.GetPreferredWidth(label.text, set) / K;
        }

        /// <summary>Tiled motif clipped to a rounded shape. withFill: the shape is a Pill (pattern goes on its "Fill").</summary>
        Image Patterned(Image shape, float w, float h, string kind, float tileDemo, Color motif, bool withFill = true)
        {
            var host = withFill ? shape.transform.Find("Fill").GetComponent<Image>() : shape;
            if (host.GetComponent<Mask>() == null) host.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var im = U.Panel(host.transform, "Pattern", 0, 0, w * K, h * K, motif, false);
            im.sprite = MapArt.Get(kind); im.type = Image.Type.Tiled; im.raycastTarget = false;
            im.pixelsPerUnitMultiplier = MapArt.Size / (tileDemo * K);
            return im;
        }

        /// <summary>Dashed rounded border drawn inside the box (CSS border: dashed), demo px.</summary>
        void DashedRect(Transform p, string name, float x, float y, float w, float h, float r, float width, Color c, float dash, float gap)
        {
            float half = width / 2;
            var pts = RoundedRectPath((x + half) * K, (y + half) * K, (w - width) * K, (h - width) * K, Mathf.Max(1, r - half) * K, 8);
            ThreadPath.Create(p, name, pts, width * K, c, dash * K, gap * K).name = name;
        }

        /// <summary>UI material that greys a graphic and fades it toward a background colour (UIDoneFade shader).</summary>
        static Material MapFade(Color face, float amount = .45f)
        {
            string key = ColorUtility.ToHtmlStringRGB(face) + amount;
            if (mapFadeMats.TryGetValue(key, out var m) && m != null) return m;
            var sh = Resources.Load<Shader>("Gck/Shaders/UIDoneFade"); if (sh == null) return null;
            m = new Material(sh) { name = "Map fade" }; m.SetColor("_Face", face); m.SetFloat("_Amount", amount);
            mapFadeMats[key] = m; return m;
        }
    }

    /// <summary>The order Mai is up to glows softly (CSS brightness pulse, 1.6 s).</summary>
    public sealed class MapGlow : MonoBehaviour
    {
        public Graphic[] targets; public float period = 1.6f, amount = .45f;
        Color[] baseColors;
        void Start() { baseColors = targets.Select(t => t != null ? t.color : Color.white).ToArray(); }
        void LateUpdate()
        {
            if (baseColors == null || Tw.Instant) return;
            float k = (1 - Mathf.Cos(Time.unscaledTime / period * Mathf.PI * 2)) / 2 * amount;
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null) continue;
                var c = Color.Lerp(baseColors[i], Color.white, k); c.a = baseColors[i].a; targets[i].color = c;
            }
        }
    }

    /// <summary>Small white tiles drawn in code for the map: motifs (tinted by the Image colour), a star and a play triangle.</summary>
    static class MapArt
    {
        public const int Size = 64;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string kind)
        {
            if (cache.TryGetValue(kind, out var s) && s != null) return s;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = kind == "star" || kind == "tri" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "Map " + kind };
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float cover = 0;
                    for (int sy = 0; sy < 4; sy++) for (int sx = 0; sx < 4; sx++) cover += Inside(kind, (x + (sx + .5f) / 4) / Size, (y + (sy + .5f) / 4) / Size);
                    px[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(cover / 16 * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            s.name = tex.name; cache[kind] = s; return s;
        }

        /// <summary>Coverage (0..1) of the motif at u, v in one tile (v up).</summary>
        static float Inside(string kind, float u, float v)
        {
            switch (kind)
            {
                case "dots": return Dist(u - .5f, v - .5f) < .16f ? 1 : 0;
                case "smalldots": return Dist(u - .5f, v - .5f) < .2f ? 1 : 0;
                case "diag": return Mathf.Repeat(u + v, 1) < .5f ? 1 : 0;
                case "vstripes": return u < .35f ? 1 : 0;
                case "gingham": { bool a = u < .5f, b = v < .5f; return a && b ? 1 : a || b ? .5f : 0; }
                case "tri": return u > .12f && u < .92f && Mathf.Abs(v - .5f) < (.92f - u) * .55f ? 1 : 0;
                case "star":
                {
                    float x = u - .5f, y = v - .52f, r = Dist(x, y), a = Mathf.Atan2(y, x) - Mathf.PI / 2; // a tip points straight up
                    float seg = Mathf.PI * 2 / 5, t = Mathf.Abs(Mathf.Repeat(a, seg) - seg / 2) / (seg / 2);
                    float edge = Mathf.Lerp(.47f, .2f, 1 - t); // outer tip .47, inner notch .2 (straight-ish edges)
                    return r < edge ? 1 : 0;
                }
            }
            return 0;
        }
        static float Dist(float x, float y) => Mathf.Sqrt(x * x + y * y);
    }
}
