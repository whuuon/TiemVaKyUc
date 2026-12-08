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
    public sealed partial class GckGameApp
    {
        readonly Stack<int> navigation = new Stack<int>();
        bool goingBack;
        int inventoryPage;
        readonly Dictionary<int, Dictionary<Vector2Int, Color>> solvedColors = new Dictionary<int, Dictionary<Vector2Int, Color>>();

        // One centred sheet for every menu page: a character column on the left, content on the right.
        const float FrameX = 152, FrameY = 140, FrameW = 1296, FrameH = 612, Column = 276;

        void Back()
        {
            if (modal != null) { CloseModal(); return; }
            if (screen == 17) { Show(pausedScreen); return; }
            if (screen == 2) { Pause(); return; }
            if (screen == 4) { SetCharacterMenu(false); return; }
            feel.Sound("back");
            int destination = navigation.Count > 0 ? navigation.Pop() : 4;
            goingBack = true; try { Show(destination); } finally { goingBack = false; }
        }

        void DrawNavigation()
        {
            WorkshopNavigation();
            if (screen == 17) return;
            if (screen != 12) DrawPlayerHud();
            // Menu pages close from the sheet's own corner (it is also the "Back" control).
            if (screen == 12) MapBackButton(); // Quilt Map: 66 px cream rounded square (Orders board v2)
            else if (screen != 4) GameUi.Icon(page, "close", "Back", FrameX + FrameW - 50, FrameY - 30, 74, Back, feel);
        }

        /// <summary>Profile plaque: Mai's avatar, level and progress on a navy chip. On the hub it opens the profile menu.</summary>
        void DrawPlayerHud()
        {
            if (screen == 3) return;
            var root = U.Rect(page, "Profile plaque", 18, 14, 380, 96);
            var card = GameUi.Sliced(root, "Candy/ui/chip_dark", 40, 12, 336, 74, 40); card.name = "Plaque card"; card.raycastTarget = true;
            var b = root.gameObject.AddComponent<Button>(); b.targetGraphic = card;
            b.onClick.AddListener(() => { if (modal != null) return; feel.Sound("click"); if (screen == 4) SetCharacterMenu(characterMenuInput == null || !characterMenuInput.activeSelf); else Profile(0); });
            root.gameObject.AddComponent<ButtonFeel>().feel = feel;
            GckArt.Image(root, "Kit/portrait", 0, 0, 96, 96).raycastTarget = false;
            int rank = Mathf.Min(levels.Count, save.Data.completed.Count + 1);
            var name = GameUi.Heading(root, "Lv " + rank + " · Apprentice", 108, 20, 250, 30, 22); name.alignment = TextAnchor.MiddleLeft; name.color = GameUi.Linen; name.raycastTarget = false;
            float ratio = levels.Count == 0 ? 0 : Mathf.Clamp01(save.Data.completed.Count / (float)levels.Count);
            GameUi.Sliced(root, "Candy/ui/bar_track", 106, 54, 240, 22, 11).raycastTarget = false;
            if (ratio > 0) { var fill = GameUi.Sliced(root, "Candy/ui/bar_fill", 106, 54, Mathf.Max(26, 240 * ratio), 22, 11); fill.name = "Progress fill"; fill.color = GameUi.Sage; fill.raycastTarget = false; }
        }

        /// <summary>The centred sheet. role ≥ 0 puts that character in the left column (with an optional speech line).
        /// Returns the 1005 × 612 content area, so page layouts keep their own coordinates.</summary>
        RectTransform MenuFrame(string title, int role = -1, string pose = "idle", string line = null, float footer = 0)
        {
            var frame = GameUi.Frame(page, title, FrameX, FrameY, FrameW, FrameH);
            float contentX = role >= 0 ? Column : (FrameW - 1005) / 2;
            if (role >= 0)
            {
                // Soft column backdrop so the character has a stage of its own.
                var stage = GameUi.Sliced(frame, "Kit/card_off", 40, 40, Column - 46, FrameH - 80, 40); stage.name = "Character stage"; stage.color = new Color(1, 1, 1, .55f);
                float top = line != null ? 168 : 56;
                Poses.Show(frame, role, pose, new Rect(40, top - 50, Column - 46, FrameH - top + 12 - footer), feel.ReducedMotion);
                if (line != null)
                {
                    var bubble = GameUi.Bubble(frame, "Character line", 40, 34, Column - 48, 128, Column * .55f, true);
                    var t = U.Label(bubble.Find("Bubble"), line, 14, 10, Column - 76, 108, 19, GameUi.Ink, TextAnchor.MiddleCenter);
                    t.fontStyle = FontStyle.Bold;
                    t.resizeTextForBestFit = true; t.verticalOverflow = VerticalWrapMode.Truncate; t.resizeTextMinSize = 12; t.resizeTextMaxSize = 19;
                    t.lineSpacing = .9f;
                    if (!Tw.Instant) Tw.ScaleFrom(bubble, Vector3.one * .6f, .3f, Ease.OutBack, .35f);
                }
            }
            var content = U.Rect(frame, title + " content", contentX, 0, 1005, FrameH);
            return content;
        }

        Button MenuButton(Transform parent, string title, float x, float y, float w, float h, Action action, bool primary = false, int size = 24)
            => GameUi.Button(parent, title, x, y, w, h, () => { if (modal == null) action(); }, feel, primary, size);
        Text Body(Transform parent, string text, float x, float y, float w, float h, int size = 26)
        {
            var t = U.Label(parent, text, x, y, w, h, size, GameUi.Parchment, TextAnchor.UpperLeft);
            t.resizeTextForBestFit = true; t.verticalOverflow = VerticalWrapMode.Truncate; t.resizeTextMinSize = Mathf.Min(18, size); t.resizeTextMaxSize = size;
            return t;
        }
        string Story(DemoLevel item) => StoryBook.Memory(item.id);
        static string OrderNo(DemoLevel item) => item.id.ToString("00");

        void DrawMenuPage(int id)
        {
            switch (id)
            {
                case 0: DrawQuestPage(); break;
                case 12: DrawJourneyPage(); break;
                case 1: DrawOrderPage(); break;
                case 3: DrawCompletionPage(); break;
                case 5: DrawEquipmentPage(); break;
                case 6: DrawOutfitPage(); break;
                case 7: DrawAchievementPage(); break;
                case 8: DrawShopPage(); break;
                case 9: DrawPurchasePage(); break;
                case 10: DrawPurchasedPage(); break;
                case 11: DrawInventoryPage(); break;
                case 13: DrawAlbumPage(); break;
                case 14: DrawMemoryPage(); break;
                case 15: DrawTutorialPage(); break;
                case 16: DrawProfilePage(); break;
                case 17: DrawPausePage(); break;
            }
        }

        void Pager(Transform panel, int page_, int pages, Action previous, Action next)
        {
            MenuButton(panel, "Previous", 40, 514, 210, 62, previous).interactable = page_ > 0;
            GameUi.Heading(panel, (page_ + 1) + " / " + pages, 390, 520, 225, 45, 24);
            MenuButton(panel, "Next", 755, 514, 210, 62, next).interactable = page_ + 1 < pages;
        }

        /// <summary>Order shape on paper; finished orders show their fabric. well=false draws straight onto the parent.</summary>
        void PreviewLevel(Transform parent, DemoLevel item, float x, float y, float width, float height, bool finished = false, bool well = true, bool locked = false)
        {
            Transform host;
            if (well) host = GameUi.Sliced(parent, "Kit/card", x, y, width, height, 40).transform;
            else host = U.Rect(parent, "Preview", x, y, width, height);
            float pad = well ? 22 : 6;
            float size = Mathf.Min((width - pad * 2) / item.width, (height - pad * 2) / item.height);
            float ox = (width - item.width * size) / 2, oy = (height - item.height * size) / 2;
            var colorsMap = new Dictionary<Vector2Int, int>(); var pieceOf = new Dictionary<Vector2Int, int>();
            if (finished)
            {
                var pieces = board != null && level == item && board.Won ? board.State.pieces.Select(p => (p.cells, p.color)).ToList()
                    : item.solution.Select((p, i) => (p, i)).ToList();
                int pi = 0;
                foreach (var (cells, color) in pieces) { foreach (var c in cells) { colorsMap[c] = color; pieceOf[c] = pi; } pi++; }
            }
            // The whole quilt pops in as one piece, so its outline never breaks apart mid-animation.
            var quilt = U.Rect(host, "Quilt", 0, 0, width, height);
            var boardSet = new HashSet<Vector2Int>(item.board);
            foreach (var c in item.board)
            {
                var r = new Rect(ox + c.x * size, oy + c.y * size, size, size);
                if (finished && colorsMap.TryGetValue(c, out var col))
                {
                    // Flat squares edge to edge (no per-square outline): the seams are drawn once below.
                    // Soft-edged squares, overlapping by a hair, so a tilted quilt stays smooth (no stair steps).
                    var cellImage = CandyDraw.SoftEdge(U.Panel(quilt, "Fabric", r.x - .8f, r.y - .8f, r.width + 1.6f, r.height + 1.6f, PuzzleView.ThreadColor(col), false));
                    CandyDraw.SoftEdge(U.Panel(cellImage.transform, "Sheen", size * .08f, size * .08f, size * .84f, size * .18f, new Color(1, 1, 1, .22f), false));
                }
                else CandyDraw.SoftEdge(U.Panel(quilt, "Empty cell", r.x + 1, r.y + 1, r.width - 2, r.height - 2,
                    locked ? new Color(.36f, .28f, .22f, .55f) : new Color(.87f, .80f, .68f), false));
            }
            if (finished)
            {
                // Continuous ink seams: one line per edge where two patches meet or the cloth ends, each stretched by half
                // its thickness at both ends so corners close cleanly.
                float t = Mathf.Max(2.5f, size * .07f);
                foreach (var c in item.board)
                {
                    if (!pieceOf.TryGetValue(c, out var mine)) continue;
                    foreach (var d in new[] { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down })
                    {
                        var n = c + d;
                        bool other = !boardSet.Contains(n) || !pieceOf.TryGetValue(n, out var theirs) || theirs != mine;
                        if (!other) continue;
                        if (boardSet.Contains(n) && pieceOf.ContainsKey(n) && (d == Vector2Int.left || d == Vector2Int.down)) continue; // shared seams drawn once
                        float x0 = ox + c.x * size, y0 = oy + c.y * size;
                        if (d == Vector2Int.right) CandyDraw.SoftEdge(U.Panel(quilt, "Seam", x0 + size - t / 2, y0 - t / 2, t, size + t, GameUi.Ink, false));
                        else if (d == Vector2Int.left) CandyDraw.SoftEdge(U.Panel(quilt, "Seam", x0 - t / 2, y0 - t / 2, t, size + t, GameUi.Ink, false));
                        else if (d == Vector2Int.up) CandyDraw.SoftEdge(U.Panel(quilt, "Seam", x0 - t / 2, y0 + size - t / 2, size + t, t, GameUi.Ink, false));
                        else CandyDraw.SoftEdge(U.Panel(quilt, "Seam", x0 - t / 2, y0 - t / 2, size + t, t, GameUi.Ink, false));
                    }
                }
                if (!Tw.Instant) Tw.ScaleFrom(quilt, Vector3.one * .6f, .4f, Ease.OutBack, .2f);
            }
        }

        // ------------------------------------------------------------------ 12 · Granny's orders (journey)
        // Chapters, their names and the map spots come from levels.json (Level Editor), see DemoLevels.
        static int[][] Chapters => DemoLevels.Chapters;
        static string[] ChapterNames => DemoLevels.ChapterNames;
        static readonly string[] ChapterRewards = { "five_orders", "quilt", "mechanics" };
        int journeyChapter = -1, journeySelected = -1;

        int ChapterOf(int levelId) { for (int c = 0; c < Chapters.Length; c++) if (Chapters[c].Contains(levelId)) return c; return 0; }
        bool ChapterOpen(int c) => Chapters[c].Length > 0 && levels.Any(l => l.id == Chapters[c][0] && Unlocked(l));

        // Quilt Map: each chapter is a patch of a giant quilt, a thread runs through every order.
        static Vector2[] MapNodes => DemoLevels.MapNodes;
        RectTransform journeyMarker;
        readonly Dictionary<int, GameObject> journeyRings = new Dictionary<int, GameObject>();
        readonly Dictionary<int, RectTransform> journeyNodes = new Dictionary<int, RectTransform>();
        readonly Dictionary<int, Vector2> journeyAt = new Dictionary<int, Vector2>();

        // Five difficulty steps, each with its own badge (Orders.dc.html ICONS), plus the bonus mark for optional orders.
        static readonly string[] DifficultyNames = { "Easy", "Gentle", "Medium", "Tricky", "Expert" };
        static readonly string[] DifficultyIcons = { "leaf", "waves", "star", "flame", "crown" };
        public static string DifficultyName(int d) => DifficultyNames[Mathf.Clamp(d, 1, 5) - 1];
        public static string DifficultyBadge(int d) => "Candy/menu/diff_" + DifficultyIcons[Mathf.Clamp(d, 1, 5) - 1];
        static Color MapHex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        void DrawJourneyPage()
        {
            int next = NextOrderIndex();
            int current = board != null && !won ? activeLevelIndex : next;
            // Every visit starts on the order Mai is up to; tapping another order moves her sticker there.
            journeySelected = current >= 0 ? current : Mathf.Max(0, levels.Count - 1);
            journeyChapter = -1; // show the chapter of that order
            journeyPanel = page; journeyFrame = page;
            BuildJourney(false);
        }

        RectTransform journeyFrame, journeyPanel, journeyColumn, journeyBody, journeyInfo;
        readonly List<(Button card, int index)> journeyCards = new List<(Button, int)>();

        int MapSlot(int levelIndex)
        {
            int id = levels[levelIndex].id, slot = 0;
            for (int c = 0; c < Chapters.Length; c++) for (int i = 0; i < Chapters[c].Length; i++) { if (Chapters[c][i] == id) return slot; slot++; }
            return -1;
        }

        void FlipChapter(int delta) { }

        /// <summary>Select an order on the map: its button rises, Mai's sticker hops over to it and the card below refreshes.</summary>
        void SelectJourney(int index)
        {
            if (index == journeySelected) { if (journeyNodes.TryGetValue(index, out var same)) Tw.Punch(same, .1f, .3f, 1.12f); return; }
            journeySelected = index;
            feel.Sound("tick", 1.15f, .6f);
            foreach (var kv in journeyNodes) RaiseNode(kv.Key, kv.Key == index, true);
            MoveMarker(index, true);
            BuildJourneyInfo(true);
        }

        // Map drawing (BuildJourney, BuildJourneyInfo, RaiseNode, MoveMarker) lives in GckGameApp.Map.cs.

        // ------------------------------------------------------------------ 1 · order story
        void DrawOrderPage()
        {
            var item = levels[selectedLevel]; var story = StoryBook.For(item.id);
            var panel = MenuFrame("Order " + OrderNo(item), 1, "explain", story.opening);
            PreviewLevel(panel, item, 30, 90, 330, 340);
            GameUi.Heading(panel, item.name, 390, 80, 580, 60, 33).alignment = TextAnchor.MiddleLeft;
            var from = U.Label(panel, "From " + story.client + "  ·  " + story.item, 392, 140, 580, 34, 22, GameUi.Terracotta, TextAnchor.MiddleLeft);
            from.fontStyle = FontStyle.Bold;
            string rule = DemoLevels.RuleText(item);
            Body(panel, rule + "\nPatterns can be reused, rotated and flipped. Colours never change the answer." + (teacher ? "\n[Brief] " + item.title + " — " + item.brief : ""), 392, 190, 570, 200, 23);
            Body(panel, "Level " + item.difficulty + (item.optional ? " · bonus" : "") + "  •  " + item.bank.Count + (item.bank.Count == 1 ? " pattern" : " patterns") + "  •  " + item.board.Count + " cells", 392, 400, 570, 40, 21);
            MenuButton(panel, "All orders", 30, 514, 300, 62, () => Show(12));
            MenuButton(panel, "Start mending", 545, 514, 420, 62, () => StartPuzzle(selectedLevel), true, 28).interactable = Unlocked(item);
        }

        // ------------------------------------------------------------------ 3 · completion
        void DrawCompletionPage()
        {
            var item = level ?? levels[selectedLevel];
            var story = StoryBook.For(item.id);
            var panel = MenuFrame("Memory Mended", 1, "happy", "“" + story.thanks + "”");
            PreviewLevel(panel, item, 30, 90, 315, 330, true);
            GameUi.Heading(panel, item.name, 375, 80, 590, 56, 31).alignment = TextAnchor.MiddleLeft;
            var body = Body(panel, "", 380, 144, 580, 230, 23);
            body.resizeTextForBestFit = false;
            string text = Story(item);
            if (!Tw.Instant)
                Tw.Run(body, Tw.ChValue, Mathf.Clamp(text.Length * .02f, .6f, 3f), Ease.Linear, k => body.text = text.Substring(0, Mathf.Clamp(Mathf.RoundToInt(text.Length * k), 0, text.Length)), null, .5f);
            else body.text = text;
            if (!completionSaved)
            {
                GameUi.Heading(panel, "Couldn't save yet", 380, 400, 580, 60, 28);
                MenuButton(panel, "Try saving again", 545, 514, 420, 62, () => { PersistCompletion(); Show(3); }, true); return;
            }
            var reward = U.Rect(panel, "Reward", 380, 378, 580, 70);
            if (firstReward)
            {
                var coin = GckArt.Image(reward, "Items/coins", 0, 4, 64, 64, true);
                var amount = GameUi.Heading(reward, "+0 coins", 70, 6, 260, 60, 34); amount.alignment = TextAnchor.MiddleLeft;
                amount.color = GameUi.HoneyText;
                coin.transform.localScale = Vector3.zero;
                Tw.Delay(reward, .9f, () =>
                {
                    if (coin == null) return;
                    Tw.Scale(coin.transform, Vector3.one, .35f, Ease.OutBack);
                    feel.Sound("coin");
                    Tw.Run(amount, Tw.ChValue, .8f, Ease.OutCubic, k => amount.text = "+" + Mathf.RoundToInt(DemoLevels.Reward(item.id) * k) + " coins", () => { Tw.Punch(amount.transform, .25f, .35f); feel.Sound("sparkle"); });
                });
            }
            else GameUi.Heading(reward, "Saved to the memory quilt", 0, 6, 580, 60, 24).alignment = TextAnchor.MiddleLeft;
            var statLine = U.Label(panel, "Time " + Clock(lastSeconds) + "   ·   " + lastPlacements + " patches   ·   " + lastHints + " hints", 380, 452, 420, 34, 20, GameUi.Sub, TextAnchor.MiddleLeft);
            statLine.fontStyle = FontStyle.Bold;
            if (newRecord && level == item)
            {
                var tag = U.Panel(panel, "Record tag", 810, 452, 150, 34, GameUi.Terracotta);
                GameUi.OnColor(GameUi.Heading(tag.transform, "New record!", 0, 0, 150, 33, 17));
                Tw.Pulse(tag.transform, .06f, 1);
            }
            MenuButton(panel, "Workshop", 30, 514, 300, 62, () => Show(4));
            MenuButton(panel, DemoLevels.Next(item.id).HasValue ? "Next order" : "See the quilt", 545, 514, 420, 62, NextOrder, true);
            Tw.Delay(panel, .25f, () => feel.Confetti(page, 40));
        }

        // ------------------------------------------------------------------ 6 · outfits
        void DrawOutfitPage()
        {
            var panel = MenuFrame("Outfits", 0, "shy", "This apron has a patch for every order I've mended!");
            Row(panel, "Outfit card", 30, 80, 440, 420, true);
            GckArt.Image(panel, "Items/satchel", 170, 120, 160, 160, true);
            GameUi.Heading(panel, "Apprentice", 30, 300, 440, 50, 30);
            Body(panel, "Work shirt, thread pouch and an embroidery hoop. Every patch on the apron is an early order.", 60, 356, 380, 120, 22);
            var locked = Row(panel, "Locked outfit", 510, 80, 455, 420);
            locked.sprite = GckArt.Load("Kit/card_off");
            GameUi.Heading(locked.transform, "More outfits", 0, 150, 455, 50, 28);
            U.Label(locked.transform, "Coming with the next chapter", 0, 205, 455, 34, 20, GameUi.Sub, TextAnchor.MiddleCenter);
            MenuButton(panel, "Wearing", 545, 514, 420, 62, () => Toast("You're wearing the Apprentice outfit."));
        }

        // ------------------------------------------------------------------ 14 · memory page
        void DrawMemoryPage()
        {
            var item = levels[selectedLevel]; bool complete = save.Data.completed.Contains(item.id);
            var panel = MenuFrame("Memory", 1, "hug");
            PreviewLevel(panel, item, 30, 90, 330, 340, complete);
            GameUi.Heading(panel, item.name, 390, 84, 575, 60, 31).alignment = TextAnchor.MiddleLeft;
            if (complete) U.Label(panel, StoryBook.For(item.id).client + " · " + StoryBook.For(item.id).item, 392, 144, 570, 34, 21, GameUi.Terracotta, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            Body(panel, complete ? Story(item) : "Mend this order to bring its story back.", 392, 190, 570, 260, 24);
            MenuButton(panel, "Memory quilt", 30, 514, 300, 62, () => Show(13));
            MenuButton(panel, complete ? "Mend again" : "Go to order", 545, 514, 420, 62, () => StartPuzzle(selectedLevel), true, 26).interactable = Unlocked(item);
        }

        // ------------------------------------------------------------------ 15 · guide
        void DrawTutorialPage()
        {
            var panel = MenuFrame("How to Play", 1, "teach", "Four little tricks, dear. That's all you need.");
            string[] titles = { "Pick & place", "Rotate & flip", "Paint & seams", "Erase · Undo · Check" };
            string[] text = {
                "Choose a pattern in the tray (reuse it as often as you like) and tap the frame. You can also drag it in.",
                "Rotate turns the pattern 90°, Flip mirrors it. A ghost shows where it will land.",
                "Paint: swipe across cells and release to make a patch. Seam: tap a cell edge to add or remove a seam.",
                "Erase removes a whole patch. Undo, Redo, Restart and Zoom are always there. Check points out the first problem." };
            string[] icons = { "place", "rotate", "paint", "check" };
            for (int i = 0; i < 4; i++)
            {
                var card = Row(panel, "Step " + (i + 1), 30, 76 + i * 108, 935, 98);
                var n = GckArt.Image(card.transform, "Play/button_swatch", 18, 18, 62, 62); n.color = GameUi.Terracotta;
                GckArt.Image(n.transform, "Kit/icon_" + icons[i], 14, 14, 34, 34, true).color = Color.white;
                GameUi.Heading(card.transform, titles[i], 100, 10, 800, 34, 23).alignment = TextAnchor.MiddleLeft;
                Body(card.transform, text[i], 100, 44, 815, 50, 20);
            }
            MenuButton(panel, "Let's sew!", 545, 514, 420, 62, () => { int next = NextOrderIndex(); StartPuzzle(next >= 0 ? next : 0); }, true, 28);
        }

        // ------------------------------------------------------------------ 17 · pause
        void DrawPausePage()
        {
            var panel = GameUi.Frame(page, "Paused", 545, 180, 510, 540);
            MenuButton(panel, "Keep mending", 55, 115, 400, 74, () => Show(pausedScreen), true, 28);
            MenuButton(panel, "Start over", 55, 215, 400, 66, ConfirmRestart, false, 24);
            MenuButton(panel, "Settings", 55, 305, 400, 66, () => OpenSettings(18));
            MenuButton(panel, "Back to workshop", 55, 395, 400, 66, ConfirmLeave);
            if (level != null) U.Label(panel, level.name + " · " + (board != null ? board.Validate().filled + "/" + level.board.Count : ""), 40, 478, 430, 36, 20, GameUi.Sub, TextAnchor.MiddleCenter);
        }
    }
}
