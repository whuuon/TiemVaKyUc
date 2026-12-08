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
    /// <summary>App shell: workshop, menus and the patching table. Screens are rebuilt on navigation,
    /// but the puzzle itself is a persistent <see cref="PuzzleView"/> that animates its own changes.</summary>
    public sealed partial class GckGameApp : MonoBehaviour, IPuzzleHost
    {
        RectTransform root, page; FeelService feel; SaveService save; AnalyticsService analytics;
        List<DemoLevel> levels; DemoLevel level; DemoSession board;
        bool teacher;
        int screen, selectedLevel, actorRole;
        bool won;
        int pageVersion, pausedScreen = 2, orderPage;
        bool completionSaved, firstReward;
        RectTransform modal;
        GameObject characterMenuInput;
        int activeLevelIndex;
        int shownCoins = -1;
        PuzzleView puzzle;
        string shopItem = "warm";
        RectTransform toast; float toastUntil;
        public DemoSession CurrentSession => board;
        public PuzzleView CurrentPuzzle => puzzle;
        public int CurrentScreen => settingsOpen ? settingsTab : screen;
        public SaveService Progress => save;
        readonly string[] names = { "Daily tasks", "Order details", "Patching table", "Complete", "Workshop", "Threads & tools", "Outfits", "Awards", "Shop", "Confirm purchase", "Added to bag", "Bag", "Granny's orders", "Memory quilt", "Memory page", "Guide", "Profile", "Paused", "Settings", "Audio", "Patching table" };

        public void Initialize(RectTransform design, FeelService feedback)
        {
            root = design; feel = feedback; save = new SaveService(); analytics = new AnalyticsService(save);
            levels = DemoLevels.Create();
            if (Quests.Refresh(save.Data, DateTime.Now)) save.Save();
            if (TrackLoginStreak()) save.Save();
            StartAnalytics(); // Firebase (GckGameApp.Analytics.cs); safe without the SDK
            ApplySettings(); Show(4);
            PlayIntro();
        }

        /// <summary>"Regular" award: consecutive days the game was opened (yesterday → +1, a gap → back to 1).</summary>
        bool TrackLoginStreak()
        {
            var d = save.Data; string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (d.lastLoginDay == today) return false;
            string yesterday = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
            d.loginStreak = d.lastLoginDay == yesterday ? d.loginStreak + 1 : 1;
            d.lastLoginDay = today;
            if (d.loginStreak > d.bestLoginStreak) d.bestLoginStreak = d.loginStreak;
            return true;
        }

        void ApplySettings()
        {
            feel.Volume = save.Data.soundVolume; feel.ReducedMotion = save.Data.reducedMotion; feel.Haptics = save.Data.vibration;
            if (save.Data.reducedMotion) Debug.LogWarning("[Dear Threads] Reduced motion is ON in Settings: transitions, bobbing and pop-ins are switched off. Turn it off in Settings > Motion to see them.");
            feel.SetMusic(save.Data.musicVolume); feel.SfxVolume = save.Data.sfxVolume; feel.UiVolume = save.Data.uiVolume;
            PuzzleView.Palette = Palettes.Get(Palettes.Equipped(save.Data)).colors;
            PuzzleView.UseThreadSet(Palettes.Get(Palettes.Equipped(save.Data)).colors);
            PuzzleView.FabricOwned = i => Fabrics.Owned(save.Data, Fabrics.Get(i));
            PuzzleView.EquippedFabric = EquippedFabricIndex; // My Fabrics: patches start in the equipped fabric
            // New-player lessons (levels 1-3): only for players who have not finished that level yet, or a replay
            // asked for in How to Sew. Existing saves past a level are never forced through it.
            PuzzleView.LessonDue = id => Flag("lesson_replay:" + id) || (!save.Data.completed.Contains(id) && !Flag("lesson_done:" + id));
            PuzzleView.LessonDone = id =>
            {
                bool first = !Flag("lesson_done:" + id);
                SetFlag("lesson_done:" + id); SetFlag("lesson_replay:" + id, false);
                if (id == 3 && first) SetFlag("coach_workshop_due"); // back at the workshop: spotlight on the Quilt Map
                save.Save();
            };
            PuzzleView.MaxCompleted = () => save.Data.completed.Count == 0 ? 0 : save.Data.completed.Max();
            PuzzleView.LessonExit = () => Show(4);
            PuzzleView.CoachAllowed = () => screen == 2; // lessons only run on the live table (never behind Pause or another page)
        }

        void ClearPage(bool fade)
        {
            CloseModal();
            puzzle = null;
            if (root.GetComponent<RectMask2D>() == null) root.gameObject.AddComponent<RectMask2D>(); // transitions stay inside the 16:9 stage
            navDir = goingBack ? -1 : 1; // forward = new content from the right, back = from the left
            var old = page;
            page = U.Rect(root, "GCK Screen", 0, 0, 1600, 900);
            var group = page.gameObject.AddComponent<CanvasGroup>();
            SwapPages(old, page, group, fade); // see GckGameApp.Transitions.cs
            wipeNext = false;
            characterMenuInput = null; questSign = characterSign = null; toast = null;
            pageVersion++;
        }

        /// <summary>Big jumps (into or out of the sewing table, hub ↔ map) pass through the loading card so scenes never feel cut.</summary>
        static bool BigJump(int from, int to) =>
            from != to && to != 17 && from != 17 && to != 3 && to < 18 &&
            (to == 2 || from == 2 || from == 3 || (from == 4 && to == 12) || (from == 12 && to == 4) || (from == 12 && to == 1));

        RectTransform curtain;
        void ShowCurtain()
        {
            if (curtain != null) Destroy(curtain.gameObject);
            var c = curtain = U.Rect(root, "Loading curtain", 0, 0, 1600, 900);
            c.SetAsLastSibling();
            var cg = c.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = true;
            GckArt.Image(c, "Candy/bg/workshop_room", 0, 0, 1600, 900).raycastTarget = true;
            U.Panel(c, "Shade", 0, 0, 1600, 900, new Color(30 / 255f, 27 / 255f, 75 / 255f, .45f), false);
            var dots = GckArt.Image(c, "Candy/bg/dots_tile", 0, 0, 1600, 900); dots.type = Image.Type.Tiled; dots.color = new Color(1, 1, 1, .14f); dots.pixelsPerUnitMultiplier = 2f; dots.raycastTarget = false;
            string[] poses = { "Candy/poses/granny_knit", "Candy/poses/mai_wave", "Candy/poses/bao_toss", "Candy/poses/mai_think" };
            var who = GckArt.Image(c, poses[UnityEngine.Random.Range(0, poses.Length)], 600, 170, 400, 420, true); who.raycastTarget = false;
            who.rectTransform.pivot = new Vector2(.5f, 0); who.rectTransform.anchoredPosition = new Vector2(800, -590);
            Tw.ScaleFrom(who.transform, new Vector3(.9f, 1.1f, 1), .35f, Ease.OutBack);
            const float tx = 520, ty = 640, tw = 560, th = 36;
            GameUi.Sliced(c, "Candy/ui/bar_track", tx, ty, tw, th, 11);
            var fill = GameUi.Sliced(c, "Candy/ui/bar_fill", tx, ty, th, th, 11); fill.color = GameUi.Terracotta;
            var spool = GckArt.Image(c, "Candy/items/spool", tx - 30, ty - 14, 62, 62, true);
            var label = GameUi.OnColor(GameUi.Heading(c, "Threading the needle…", tx, ty + 44, tw, 40, 24)); label.text = "Threading the needle…";
            var tipCard = GameUi.Sliced(c, "Candy/ui/card_cream", 420, 760, 760, 62, 40);
            var tip = U.Label(tipCard.transform, Tips[UnityEngine.Random.Range(0, Tips.Length)], 20, 4, 720, 50, 20, GameUi.Ink, TextAnchor.MiddleCenter); tip.fontStyle = FontStyle.Bold;
            Tw.Run(fill, Tw.ChValue, .7f, Ease.OutCubic, k =>
            {
                float w = Mathf.Lerp(th, tw, k);
                fill.rectTransform.sizeDelta = new Vector2(w, th); fill.rectTransform.anchoredPosition = new Vector2(tx + w / 2, -(ty + th / 2));
                spool.rectTransform.anchoredPosition = new Vector2(tx + w - 4, spool.rectTransform.anchoredPosition.y);
                spool.rectTransform.localRotation = Quaternion.Euler(0, 0, -k * 540);
            }, () =>
            {
                if (c == null) return;
                cg.blocksRaycasts = false;
                var home = c.anchoredPosition;
                Tw.Run(c, Tw.ChMove, .4f, Ease.InQuad, k => c.anchoredPosition = home + new Vector2(0, 900 * k), () => { if (c != null) Destroy(c.gameObject); if (curtain == c) curtain = null; });
            });
        }

        /// <summary>Invisible hit area over artwork that already shows the control (workshop signs).</summary>
        Button Hot(string name, float x, float y, float w, float h, Action action)
        {
            var im = U.Panel(page, name, x, y, w, h, Color.white); im.raycastTarget = true; var b = im.gameObject.AddComponent<Button>(); b.targetGraphic = im;
            var c = b.colors; c.normalColor = new Color(1, 1, 1, 0); c.highlightedColor = new Color(1, .86f, .5f, .16f); c.pressedColor = new Color(1, .8f, .3f, .32f); c.selectedColor = new Color(1, 1, 1, 0); c.fadeDuration = .08f; b.colors = c;
            b.onClick.AddListener(() => { if (modal != null) return; feel.Sound("click"); action(); });
            return b;
        }

        void Show(int next)
        {
            if (next == 18 || next == 19) { OpenSettings(next); return; }
            if (next == 20) next = 2; // the alternate table skin was merged into the main table
            if ((screen == 2 || screen == 17) && next != 2 && next != 3 && next != 17) AnalyticsLevelLeft("menu");
            if (next == 3 || (screen == 3 && next == 1)) { navigation.Clear(); navigation.Push(12); }
            else if (next == 2 || next == 4) navigation.Clear();
            else if (page != null && next != screen && !goingBack && next != 17 && screen != 17) navigation.Push(screen);
            bool fade = page == null || next != screen;
            int previous = screen;
            wipeNext = page != null && BigJump(previous, next) && !Tw.Instant && !feel.ReducedMotion;
            PuzzleView.IntroDelay = wipeNext ? MotionSpec.WipeSpread + MotionSpec.WipeIn + .1f : 0; // cells pop in once the quilt lifts
            screen = next; ClearPage(fade && next != 17 && previous != 17);
            ClearNewBadges(next); // opening a freshly unlocked feature removes its NEW badge
            if (next == 4)
            {
                DrawHubCandy();
            }
            else if (next == 2)
            {
                if (board == null)
                {
                    if (selectedLevel >= 0 && selectedLevel < levels.Count && Unlocked(levels[selectedLevel])) StartPuzzle(selectedLevel);
                    else { screen = -1; Show(12); }
                    return;
                }
                puzzle = PuzzleView.Create(page, board, feel, this, previous != 17);
            }
            else if (next == 17 && board != null)
            {
                // The table stays visible (and alive) behind the pause sheet.
                puzzle = PuzzleView.Create(page, board, feel, this, false);
                origins.Clear();
                DrawPauseCandy();
                if (fade && previous != next) AnimateMenuEntrance();
                return;
            }
            else if (IsCandyScreen(next) && next != 17)
            {
                DrawCandy(next);
                if (fade && previous != next) AnimateMenuEntrance();
                return;
            }
            else if (next == 3)
            {
                WorkshopBackdrop(false);
                var tint = U.Panel(page, "View dimmer", 0, 0, 1600, 900, new Color(.12f, .1f, .3f, .55f), false); tint.raycastTarget = true;
                DrawMenuPage(3);
            }
            else if (next == 12)
            {
                // The Quilt Map fills the screen: no dimmer, no sheet.
                var bg = GckArt.Image(page, "Candy/bg/sewing_table", 0, 0, 1600, 900); bg.name = "Workshop room"; bg.raycastTarget = true;
                U.Panel(page, "Map table", 0, 0, 1600, 900, new Color(46 / 255f, 42 / 255f, 122 / 255f, .12f), false); // light, like Orders.dc.html
                DrawMenuPage(next);
            }
            else
            {
                WorkshopBackdrop(false);
                var tint = U.Panel(page, "View dimmer", 0, 0, 1600, 900, new Color(.12f, .1f, .3f, .55f), false); tint.raycastTarget = true;
                DrawMenuPage(next);
            }
            if (next != 2 && next != 4) DrawNavigation();
            if (fade && previous != next) AnimateMenuEntrance();
        }

        static readonly HashSet<string> Backdrops = new HashSet<string> { "Workshop room", "Overlay", "Dots", "Watermark", "Ambient sparkles", "Map table", "View dimmer", "Status" };
        // ------------------------------------------------------------------ workshop
        void DrawHomeCharacters()
        {
            characterMenuInput = null;
            Wallet();
            // Daily patch card
            var daily = GameUi.Sliced(page, "Candy/ui/panel_indigo", 880, 700, 300, 168, 96); daily.name = "Daily patch"; daily.raycastTarget = true;
            daily.rectTransform.localRotation = Quaternion.Euler(0, 0, -1.5f);
            int done = save.Data.quests.Count(q => Quests.Done(q)), total = Mathf.Max(1, save.Data.quests.Count);
            var dt = GameUi.Heading(daily.transform, "Daily patch", 28, 22, 250, 36, 24); dt.color = GameUi.Honey; dt.alignment = TextAnchor.MiddleLeft;
            var ds = U.Label(daily.transform, done + " of " + total + " tasks done", 28, 60, 250, 30, 18, GameUi.Linen, TextAnchor.MiddleLeft); ds.fontStyle = FontStyle.Bold;
            GameUi.Sliced(daily.transform, "Candy/ui/bar_track", 26, 100, 248, 30, 11).raycastTarget = false;
            if (done > 0) { var f = GameUi.Sliced(daily.transform, "Candy/ui/bar_fill", 26, 100, Mathf.Max(34, 248f * done / total), 30, 11); f.color = GameUi.Honey; f.raycastTarget = false; }
            var db = daily.gameObject.AddComponent<Button>(); db.targetGraphic = daily; db.onClick.AddListener(() => { if (modal == null) { feel.Sound("click"); Show(0); } });
            // Main action
            Button cta;
            bool resume = board != null && !won;
            cta = GameUi.Button(page, "", 1208, 700, 366, 168, () => { if (modal != null) return; if (resume) { selectedLevel = activeLevelIndex; Show(2); } else AcceptNextOrder(); }, feel, true, 30);
            cta.name = "Main action"; cta.transform.localRotation = Quaternion.Euler(0, 0, -1.5f);
            var empty = cta.GetComponentInChildren<Text>(); if (empty != null) DestroyImmediate(empty.gameObject);
            var big = GameUi.OnColor(GameUi.Heading(cta.transform, resume ? "CONTINUE" : "MEND!", 20, 14, 326, 80, 62)); big.name = "Main action title"; big.text = resume ? "CONTINUE" : "MEND!";
            int next = NextOrderIndex();
            string sub = resume && level != null ? "Order " + OrderNo(level) + " · " + level.name : next >= 0 ? "Order " + OrderNo(levels[next]) + " · " + levels[next].name : "Replay any order";
            var st = GameUi.Heading(cta.transform, sub, 20, 92, 326, 34, 20); st.resizeTextForBestFit = true; st.resizeTextMinSize = 14; st.resizeTextMaxSize = 20;
            if (Quests.Refresh(save.Data, DateTime.Now)) save.Save();
            Badge(questSign, 374, -14, NextOrderIndex() >= 0 && (board == null || won) ? 1 : 0, "New order badge");
            Badge(characterSign, 182, -14, Achievements.Claimable(save.Data), "Achievement badge");
            Tw.Delay(cta, .6f, () => { if (cta != null) Tw.Pulse(cta.transform, .035f, 1.4f); });
        }

        void TalkToCharacter(int role)
        {
            if (screen != 4 || modal != null) return;
            feel.Sound("click");
            if (role == 0) SetCharacterMenu(true);
            var previous = page.Find("Character conversation"); if (previous != null) { previous.gameObject.SetActive(false); Destroy(previous.gameObject); }
            bool inProgress = board != null && !won;
            var next = NextOrderIndex();
            string line = role == 1 ? (save.Data.completed.Count == 0 ? "I have a memory that needs mending, dear. Shall we begin?" :
                    inProgress ? "Your patchwork is waiting on the frame, dear." :
                    next >= 0 ? StoryBook.For(levels[next].id).client + " just dropped something off. Will you take it?" : "You've mended every order. I'm so proud!") :
                role == 2 ? (save.Data.ownsThread ? "Sunny Day suits you! Come see what else I have." : "Fresh in: the Sunny Day threads, only 80 coins!") :
                inProgress ? "Our patchwork is waiting. Let's keep going!" : "Every stitch mends a story. Let's get started!";
            // Bà Lành's bubble sits below her (tail up) so it never hides the NHIỆM VỤ sign.
            float x = role == 1 ? 870 : role == 2 ? 1120 : 560, y = role == 1 ? 452 : role == 2 ? 452 : 330;
            var bubble = GameUi.Bubble(page, "Character conversation", x, y, 440, 170, role == 2 ? 300 : role == 1 ? 210 : 120, false);
            U.Label(bubble.Find("Bubble"), line, 24, 14, 392, 76, 22, U.Ink, TextAnchor.MiddleCenter).lineSpacing = .9f;
            string actionText = role == 2 ? "Visit shop" : inProgress ? "Continue" : role == 1 ? "See orders" : "Let's sew";
            GameUi.Button(bubble, actionText, 22, 98, 272, 56, () =>
            {
                if (role == 2) Show(8);
                else if (inProgress) { selectedLevel = activeLevelIndex; Show(2); }
                else AcceptNextOrder();
            }, feel, true, 22);
            GameUi.Button(bubble, "Close", 306, 98, 112, 56, () =>
            {
                Tw.Scale(bubble, Vector3.one * .6f, .14f, Ease.InBack, () => { if (bubble != null) Destroy(bubble.gameObject); });
            }, feel, false, 20);
            Tw.ScaleFrom(bubble, Vector3.one * .5f, .3f, Ease.OutBack);
            feel.Sound("page", 1.2f, .7f);
        }

        bool Unlocked(DemoLevel l) => DemoLevels.Unlocked(l.id, save.Data.completed, teacher);
        /// <summary>As in the demo: the first unlocked unfinished main level, otherwise any unlocked unfinished one.</summary>
        int NextOrderIndex()
        {
            int i = levels.FindIndex(l => !l.optional && Unlocked(l) && !save.Data.completed.Contains(l.id));
            return i >= 0 ? i : levels.FindIndex(l => Unlocked(l) && !save.Data.completed.Contains(l.id));
        }

        void AcceptNextOrder()
        {
            int next = NextOrderIndex();
            if (next < 0) { Show(12); Toast("Every order is mended. Pick any one to replay."); return; }
            selectedLevel = next; Show(1);
        }

        void NextOrder()
        {
            if (!completionSaved) return;
            var next = DemoLevels.Next(level.id);
            int index = next.HasValue ? levels.FindIndex(l => l.id == next.Value) : -1;
            if (index < 0) { Show(13); Toast("That's every order in the demo. Your quilt is waiting!"); return; }
            selectedLevel = index; Show(1);
        }

        void EquipThread()
        {
            if (!save.Data.ownsThread) { Show(8); Toast("Buy the thread set in the shop first."); return; }
            bool old = save.Data.threadEquipped; save.Data.threadEquipped = !old;
            if (!save.Save()) { save.Data.threadEquipped = old; Toast("Couldn't save that change."); return; }
            ApplySettings();
            feel.Sound("sparkle"); Show(5);
        }

        void EquipPalette(string id)
        {
            if (!Palettes.Owned(save.Data, id)) { shopItem = id; Show(9); return; }
            bool oldThread = save.Data.threadEquipped; string oldPalette = save.Data.palette;
            Palettes.Equip(save.Data, id);
            if (!save.Save()) { save.Data.threadEquipped = oldThread; save.Data.palette = oldPalette; Toast("Couldn't save that change."); return; }
            ApplySettings();
            feel.Sound("sparkle"); Show(screen);
            Toast("Now using " + Palettes.Get(id).name + ".");
        }

        void ClaimQuest(string id)
        {
            var q = save.Data.quests.FirstOrDefault(x => x.id == id); var def = Quests.Def(id);
            if (q == null || def == null || q.claimed || !Quests.Done(q)) return;
            if (!save.Grant(def.reward, () => q.claimed = true, () => q.claimed = false)) { Toast("Couldn't save the reward."); return; }
            feel.Sound("coin"); shownCoins = save.Data.coins - def.reward; dailySaid = "Well stitched! Here’s your reward."; Show(0); FlyCoins(new Vector2(800, 560), def.reward); Toast(def.title + " · +" + def.reward + " coins!");
        }

        void ClaimAchievement(string id)
        {
            var a = Achievements.All.FirstOrDefault(x => x.id == id);
            if (a == null || !Achievements.Ready(save.Data, a)) return;
            bool first = a.id == "first_stitch";
            if (!save.Grant(a.reward, () => { save.Data.achievementsClaimed.Add(a.id); if (first) save.Data.firstStitchClaimed = true; },
                () => { save.Data.achievementsClaimed.Remove(a.id); if (first) save.Data.firstStitchClaimed = false; })) { Toast("Couldn't save the reward."); return; }
            feel.Sound("coin"); feel.Sound("sparkle", 1.1f, .7f); Show(screen); FlyCoins(new Vector2(800, 450), a.reward); Toast(a.title + " · +" + a.reward + " coins!");
            Tw.Delay(page, .1f, () => feel.Confetti(page, 30));
        }

        void Pause() { if (won) { Show(3); return; } pausedScreen = 2; Show(17); }

        void Confirm(string message, Action action, string yes = "Yes")
        {
            CloseModal(); modal = U.Rect(root, "Confirm", 0, 0, 1600, 900); var shade = U.Panel(modal, "Input shield", 0, 0, 1600, 900, new Color(0, 0, 0, .7f), false); shade.raycastTarget = true;
            var panel = GameUi.Frame(modal, "Are you sure?", 430, 250, 740, 400); U.Label(panel, message, 55, 112, 630, 135, 29, GameUi.Parchment, TextAnchor.MiddleCenter);
            GameUi.Button(panel, "Cancel", 50, 290, 295, 65, CloseModal, feel); GameUi.Button(panel, yes, 395, 290, 295, 65, () => { CloseModal(); action(); }, feel, true).name = "Confirm " + yes;
            GameUi.Icon(modal, "back", "Confirmation back", 10, 9, 105, CloseModal, feel);
            Tw.ScaleFrom(panel, Vector3.one * .9f, .25f, Ease.OutBack);
        }
        /// <summary>Settings › Reset progress: confirm, then start over exactly like a first launch.</summary>
        void ConfirmResetProgress() => Confirm("Start over? All patches, coins and keepsakes will be lost.", ResetToNewPlayer, "Reset");

        /// <summary>
        /// Wipes the save through SaveService (file + .bak + .tmp; runtime data only) and restarts at the Title, so the
        /// Intro story and the Level 1 lesson play as for a brand-new player. Also used by "Memory Shop/Reset Save" in Play Mode.
        /// </summary>
        public void ResetToNewPlayer()
        {
            CloseModal();
            if (!save.ResetAll()) Debug.LogWarning("Reset progress: " + save.LastError);
            board = null; level = null; won = false; completionSaved = firstReward = false;
            selectedLevel = activeLevelIndex = 0; navigation.Clear();
            albumSel = -1; albumTab = -1; bagTab = bagSel = bagPage = 0; lettersSel = 0; guideStep = 0; awardsTab = 0;
            journeyChapter = -1; journeySelected = -1; couponSel = -1; myFabricsTab = myFabricsTry = 0; myFabricsSelP = myFabricsSelT = myFabricsCoach = null;
            Quests.Refresh(save.Data, DateTime.Now); TrackLoginStreak(); save.Save();
            ApplySettings(); Show(4);
            PlayIntro();
        }

        void ConfirmRestart() => Confirm("Clear the frame and start this order over?", () => StartPuzzle(activeLevelIndex));
        void ConfirmLeave() => Confirm("Your patchwork stays on the frame. Take a break in the workshop?", () => Show(4));

        /// <summary>Coins pill: counts up when coins were earned since last shown.</summary>
        void Wallet()
        {
            var pill = GameUi.Sliced(page, "Candy/ui/chip_dark", 1210, 26, 250, 72, 40);
            pill.name = "Wallet";
            var coin = GckArt.Image(pill.transform, "Items/coins", 8, 6, 60, 60, true);
            var label = GameUi.Heading(pill.transform, "", 74, 6, 150, 60, 30); label.color = GameUi.Linen;
            int to = save.Data.coins, from = shownCoins < 0 ? to : shownCoins;
            shownCoins = to;
            label.text = from.ToString();
            if (from != to)
            {
                Tw.Delay(label, .45f, () =>
                {
                    feel.Sound("coin");
                    Tw.Punch(coin.transform, .3f, .4f);
                    Tw.Run(label, Tw.ChValue, .9f, Ease.OutCubic, k => label.text = Mathf.RoundToInt(Mathf.Lerp(from, to, k)).ToString(), () => Tw.Punch(label.transform, .2f, .3f));
                });
            }
        }

        void Buy()
        {
            var item = Palettes.Get(shopItem);
            if (Palettes.Owned(save.Data, item.id)) { Toast(item.name + " is already in your bag."); return; }
            if (save.Data.coins < item.price) { Toast("Not enough coins yet. Finish orders and daily tasks to earn more."); return; }
            bool ok = item.id == "warm" ? save.PurchaseThread(item.price) : save.PurchaseItem(item.id, item.price);
            if (!ok) { Toast("Couldn't save the purchase. Your coins are safe."); return; }
            shownCoins = save.Data.coins + item.price;
            feel.Sound("coin"); Show(10);
        }

        Button ArtButton(string text, float x, float y, float w, float h, Action action, bool primary = false, int fontSize = 24)
            => GameUi.Button(page, text, x, y, w, h, () => { if (modal == null) action(); }, feel, primary, fontSize);

        void Profile(int role) { actorRole = role; Show(16); }

        // ------------------------------------------------------------------ puzzle
        void StartPuzzle(int index)
        {
            if (index < 0 || index >= levels.Count) { Toast("Order not found."); return; }
            if (!Unlocked(levels[index])) { Toast("This order is still locked. Finish the previous one first."); return; }
            AnalyticsLevelLeft(level != null && level.id == levels[index].id ? "restart" : "switch_order");
            selectedLevel = activeLevelIndex = index; level = levels[index];
            board = new DemoSession(level); completionSaved = firstReward = false; won = false;
            AnalyticsLevelStart();
            screen = -1; // force a fresh entrance even when replaying the same order
            Show(2);
        }

        // Thin wrappers kept for tooling (validation drives the game through these).
        /// <summary>Places exactly these cells (selects the matching template/orientation first). Used by tooling.</summary>
        string PlaceCells(List<Vector2Int> cells)
        {
            if (puzzle == null || board == null) return "no puzzle";
            return puzzle.PaintPiece(cells);
        }
        void Rotate() { if (puzzle != null) puzzle.Rotate(); }
        void Flip() { if (puzzle != null) puzzle.Flip(); }
        void Undo() { if (puzzle != null && !won) puzzle.Undo(); }
        void Redo() { if (puzzle != null && !won) puzzle.Redo(); }
        void Hint() { if (puzzle != null && !won) puzzle.Hint(); }

        public bool InputLocked => modal != null || screen != 2;
        public bool HintUnlocked => level != null && DemoLevels.HintAvailable(level.id, save.Data.completed);
        bool NextHintPaid => level != null && save.FreeHintsUsed(DemoLevels.ChapterOf(level.id)) >= DemoLevels.FreeHintsPerChapter;
        public string HintLabel => NextHintPaid ? "Hint · " + DemoLevels.HintPrice : "Hint";
        public bool TryPayHint(out string refusal)
        {
            refusal = null;
            if (level == null) { refusal = "Let's pick an order first, dear."; return false; }
            int chapter = Mathf.Max(0, DemoLevels.ChapterOf(level.id));
            if (NextHintPaid && save.Data.coins < DemoLevels.HintPrice) { refusal = "Out of free hints for this chapter. A hint costs " + DemoLevels.HintPrice + " coins."; return false; }
            if (!save.UseHint(chapter, DemoLevels.FreeHintsPerChapter, DemoLevels.HintPrice, out bool paidCoins))
            {
                refusal = "Oh dear, I couldn't save that. Your coins are safe."; return false;
            }
            lastHintPaid = paidCoins;
            if (paidCoins) { Toast("Hint · -" + DemoLevels.HintPrice + " coins"); feel.Sound("coin"); }
            return true;
        }

        /// <summary>True the first time key is asked for (remembered in the save, e.g. one-off tutorial tips).</summary>
        public bool FirstTime(string key)
        {
            string k = "seen_" + key;
            if (save.Data.ownedItems.Contains(k)) return false;
            save.Data.ownedItems.Add(k); save.Save();
            return true;
        }
        public void OnRestartRequested() { if (modal == null) { feel.Sound("back"); StartPuzzle(activeLevelIndex); } }
        public void OnSolved()
        {
            if (won) return;
            won = true;
            RecordClear();
            PersistCompletion();
            AnalyticsLevelComplete();
        }

        // Last clear, shown on the completion page.
        float lastSeconds; int lastPlacements, lastHints; bool newRecord;

        void RecordClear()
        {
            var d = save.Data; var s = board;
            lastSeconds = s.Elapsed; lastPlacements = s.State.pieces.Count; lastHints = s.HintsUsed;
            var stat = save.Stat(level.id);
            if (stat == null) { stat = new LevelStat { id = level.id }; d.stats.Add(stat); }
            newRecord = stat.clears > 0 && (stat.bestSeconds <= 0 || lastSeconds < stat.bestSeconds);
            if (stat.bestSeconds <= 0 || lastSeconds < stat.bestSeconds) stat.bestSeconds = lastSeconds;
            if (stat.bestPlacements <= 0 || lastPlacements < stat.bestPlacements) stat.bestPlacements = lastPlacements;
            if (stat.fewestHints < 0 || lastHints < stat.fewestHints) stat.fewestHints = lastHints;
            stat.clears++;
            d.totalClears++; d.playSeconds += lastSeconds;
            if (s.HintsUsed == 0) { d.pureClears++; Quests.Add(d, "nohint"); }
            if (s.Undos == 0) { d.cleanClears++; Quests.Add(d, "noundo"); }
            if (d.fastestClear <= 0 || lastSeconds < d.fastestClear) d.fastestClear = lastSeconds;
            // Awards v3: "3 stars" = no hints and no undo; colours used in this order; sewing after midnight.
            if (s.HintsUsed == 0 && s.Undos == 0) d.perfectClears++;
            int colours = s.PaintMap().Values.Select(v => v % 16).Distinct().Count();
            if (colours > d.maxColoursInOrder) d.maxColoursInOrder = colours;
            if (DateTime.Now.Hour < 5) d.nightClears++;
            Quests.Add(d, "clear2");
        }

        static string Clock(float seconds) { int t = Mathf.Max(0, Mathf.RoundToInt(seconds)); return (t / 60).ToString("00") + ":" + (t % 60).ToString("00"); }
        public void OnCelebrationDone() { if (screen == 2 && won) Show(3); }
        public void OnPauseRequested() { if (modal == null) Pause(); }
        public void Track(string eventName, string action, int value)
        {
            var d = save.Data;
            switch (eventName)
            {
                case "patch_place": d.totalPlacements++; Quests.Add(d, "place12"); break;
                case "paint": d.paintedPieces++; d.totalPlacements++; Quests.Add(d, "paint1"); Quests.Add(d, "place12"); break;
                case "seam": case "fill": d.seamsUsed++; Quests.Add(d, "seam1"); break;
                case "check": d.checksUsed++; Quests.Add(d, "check1"); break;
                case "hint_used": d.hintsUsed++; break;
            }
            if (level != null) AnalyticsGameplay(eventName, action, value);
        }

        void PersistCompletion()
        {
            if (completionSaved || level == null) return;
            completionSaved = save.CompleteWithReward(level.id, DemoLevels.Reward(level.id), out firstReward);
            if (completionSaved && firstReward) QueueUnlocks(level.id); // features that open after this order
        }

        void OpenMemory() { int i = levels.FindIndex(l => save.Data.completed.Contains(l.id)); if (i < 0) { Toast("Finish your first order to unlock memories."); return; } selectedLevel = i; Show(14); }

        // ------------------------------------------------------------------ toast
        void Toast(string message)
        {
            if (page == null) return;
            if (toast != null) Destroy(toast.gameObject);
            toast = U.Rect(page, "Status", 400, 108, 800, 58);
            var group = toast.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false;
            var shade = GameUi.Sliced(toast, "Play/panel_dark", 3, 6, 800, 58, 40); shade.color = new Color(0, 0, 0, .35f); shade.name = "Toast shadow";
            var bg = GameUi.Sliced(toast, "Play/panel_dark", 0, 0, 800, 58, 40); bg.name = "Toast";
            U.Label(bg.transform, message, 24, 0, 752, 58, 22, U.Cream, TextAnchor.MiddleCenter);
            toast.localScale = new Vector3(.9f, .9f, 1); group.alpha = 0;
            Tw.Scale(toast, Vector3.one, .25f, Ease.OutBack); Tw.Fade(group, 1, .15f);
            toastUntil = Time.unscaledTime + 3.2f;
        }

        void Update()
        {
            if (toast != null && Time.unscaledTime > toastUntil)
            {
                var t = toast; toast = null;
                var g = t.GetComponent<CanvasGroup>();
                Tw.Fade(g, 0, .25f, Ease.OutQuad, () => { if (t != null) Destroy(t.gameObject); });
            }
            if (intro != null) { if (Input.GetKeyDown(KeyCode.Escape)) SkipIntro(); return; }
            // F9: instructor mode (opens every demo order) without cluttering the player UI.
            if (Input.GetKeyDown(KeyCode.F9)) { teacher = !teacher; Toast(teacher ? "Instructor mode: every order unlocked." : "Instructor mode off."); if (screen != 2) Show(screen); }
            if (modal != null) { if (Input.GetKeyDown(KeyCode.Escape)) CloseModal(); return; }
            if (screen != 2 && Input.GetKeyDown(KeyCode.Escape)) Back();
        }

        void OnApplicationQuit() { save?.Save(); }
        void OnApplicationPause(bool pause) { if (pause) save?.Save(); }
    }
}
