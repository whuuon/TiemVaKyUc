using System;
using System.Collections.Generic;
using System.Linq;
using MemoryShop.Data;
using MemoryShop.Services;
using UnityEngine;
using UnityEngine.UI;
using U = MemoryShop.Presentation.UIFactory;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// Design v3, phase 1 (design pack 2026-11-27): Intro story (board 28), Feature unlocked popup + NEW badges +
    /// Workshop tiles locked until their level (27), Coin shop (20, MOCK: no real payments, buying only adds coins),
    /// Welcome coupon (24) and the My Fabrics equip screen (21). Demo px × K like every Candy page.
    /// Small save flags live in ProgressData.ownedItems as keys ("seen_intro_story", "new:album", "equip_pattern:polka"…).
    /// </summary>
    public sealed partial class GckGameApp
    {
        public const int MyFabricsScreen = 22;

        // ------------------------------------------------------------------ save flags (no schema change)
        bool Flag(string k) => save.Data.ownedItems.Contains(k);
        void SetFlag(string k, bool on = true) { if (on) { if (!Flag(k)) save.Data.ownedItems.Add(k); } else save.Data.ownedItems.Remove(k); }
        string FlagValue(string prefix) { var s = save.Data.ownedItems.FirstOrDefault(x => x.StartsWith(prefix, StringComparison.Ordinal)); return s?.Substring(prefix.Length); }
        void SetFlagValue(string prefix, string v) { save.Data.ownedItems.RemoveAll(x => x.StartsWith(prefix, StringComparison.Ordinal)); if (v != null) save.Data.ownedItems.Add(prefix + v); }

        /// <summary>Tap handler that also works inside a modal (the page-level Tap ignores taps while a modal is open).</summary>
        Button MTap(Graphic g, Action a)
        {
            var b = g.gameObject.AddComponent<Button>(); b.targetGraphic = g; g.raycastTarget = true; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => a());
            g.gameObject.AddComponent<ButtonFeel>().feel = feel;
            return b;
        }

        /// <summary>Navy overlay root for a full-screen popup (the page underneath stops reacting).</summary>
        RectTransform OpenPopup(string name, string room, float wash)
        {
            CloseModal();
            modal = U.Rect(root, name, 0, 0, 1600, 900);
            if (room != null) { var bg = GckArt.Image(modal, "Candy/bg/" + room, 0, 0, 1600, 900); bg.raycastTarget = true; bg.name = "Room"; }
            var shade = U.Panel(modal, "Shade", 0, 0, 1600, 900, new Color(30 / 255f, 27 / 255f, 75 / 255f, wash), false); shade.raycastTarget = true;
            if (page != null) { var group = page.GetComponent<CanvasGroup>(); if (group != null) group.interactable = false; }
            return modal;
        }

        /// <summary>White Fredoka words with a thick navy outline (CSS -webkit-text-stroke), demo px.</summary>
        Text Outlined(Transform p, string s, float x, float y, float w, float h, float size, Color c, float stroke, TextAnchor a = TextAnchor.MiddleCenter)
        {
            var t = T(p, s, x, y, w, h, size, c, a); ThickOutline.Add(t, stroke); return t;
        }

        /// <summary>CSS .panel: cream, 5 px navy border, radius 30, 10 px navy drop, dashed peach stitch inset 9.</summary>
        Image CandyPanel(Transform p, string name, float x, float y, float w, float h, float drop = 10)
        {
            RoundRect(p, name + " drop", x, y + drop, w, h, Ink, 30).raycastTarget = false;
            var panel = Pill(p, name, x, y, w, h, Cream, Ink, 30, 5); panel.raycastTarget = true;
            DashedRect(panel.transform, "Stitch", 9, 9, w - 18, h - 18, 22, 3, Hex("#F4B9A6"), 10, 7);
            return panel;
        }

        // ================================================================== 28 · Intro story
        static readonly (float x, float y, float w, float h, float r, string art, string caption, string bubble, float bx, float by, string sfx, float sx, float sy)[] StoryPanels =
        {
            (30, 92, 390, 520, -2, "Candy/intro/intro_panel_1", "Summer holidays. Mai arrives at Granny’s little mending shop.", "Granny! I’m here!", 14, 120, "DING-DONG!", 190, 56),
            (445, 112, 390, 520, 1.5f, "Candy/intro/intro_panel_2", "But Granny’s hands are tired… and the orders keep piling up.", "Oh dear, so much to mend!", 176, 46, null, 0, 0),
            (860, 92, 390, 520, -1.5f, "Candy/intro/intro_panel_3", "Granny has an idea.", "Will you be my apprentice, dear?", 16, 54, "YES!!", 250, 118),
        };

        /// <summary>First launch only (no progress yet, story not seen): the story plays after the title, before Level 1.</summary>
        bool NeedsStory => !Flag("seen_intro_story") && save.Data.completed.Count == 0;

        /// <summary>The sound each panel makes when it appears (SoundBank): door bell + footsteps, cloth + sigh, thimble + "yes!".</summary>
        static readonly string[] StoryPanelSounds = { "story_arrive", "story_sigh", "story_yes" };

        /// <summary>Three comic panels, one per tap; Skip shows them all; "Start mending!" opens Level 1 (replay: closes).
        /// The backdrop (cream paper + lilac dots) is completely still: no tweens, no press effect, and the workshop page
        /// underneath (drifting watermark, sparkles) is switched off while the story is open.</summary>
        void ShowStory(bool replay)
        {
            var m = OpenPopup("Intro story", null, 0);
            var under = page; if (under != null) under.gameObject.SetActive(false);
            storyHiddenPage = under; // CloseModal (Back key, reset, any other path) switches it back on
            var paper = U.Panel(m, "Story page", 0, 0, 1600, 900, Cream, false); paper.raycastTarget = true;
            var dots = U.Panel(m, "Dots", 0, 0, 1600, 900, new Color(180 / 255f, 140 / 255f, 242 / 255f, .25f), false);
            dots.sprite = MapArt.Get("dots"); dots.type = Image.Type.Tiled; dots.pixelsPerUnitMultiplier = MapArt.Size / (22 * K); dots.raycastTarget = false;
            var layer = R(m, "Panels", 0, 0, 1280, 720);
            int shown = 0; RectTransform start = null; Text tap = null;
            void Finish()
            {
                SetFlag("seen_intro_story"); save.Data.welcomed = true; save.Save();
                if (under != null) under.gameObject.SetActive(true);
                storyHiddenPage = null;
                CloseModal();
                if (replay) return;
                int first = levels.FindIndex(l => l.id == 1); if (first < 0) first = 0;
                if (levels.Count > 0) StartPuzzle(first);
            }
            void Next(bool sound)
            {
                if (shown >= StoryPanels.Length) return;
                StoryPanel(layer, StoryPanels[shown]);
                if (sound) feel.Sound(StoryPanelSounds[shown]); // replaces the old page-turn sound; silent when skipping
                shown++;
                if (shown < StoryPanels.Length) return;
                if (tap != null) tap.gameObject.SetActive(false);
                float bw = 15 * 28 * .52f + 88;
                start = R(m, "Start holder", 640 - bw / 2, 720 - 24 - 66, bw, 72);
                var sb = Btn(start, "Start mending! ›", "yellow", 0, 0, bw, 66, 28, Finish, false); sb.name = "Start mending";
                if (!Tw.Instant) { Tw.ScaleFrom(start, Vector3.one * .4f, .4f, Ease.OutBack); Tw.Pulse(sb.transform, .04f, 1.3f); }
            }
            // Tap anywhere to continue: a plain button on the still paper (no jelly press effect on the background).
            var tapAll = paper.gameObject.AddComponent<Button>(); tapAll.targetGraphic = paper; tapAll.transition = Selectable.Transition.None;
            tapAll.onClick.AddListener(() => Next(true));
            var skip = Btn(m, "Skip", "white", 1280 - 22 - 96, 20, 96, 46, 16, () => { while (shown < StoryPanels.Length) Next(false); }, false); skip.name = "Skip story";
            tap = T(m, "Tap to continue ›", 1280 - 30 - 220, 720 - 30 - 26, 220, 26, 20, Sub, TextAnchor.MiddleRight);
            if (!Tw.Instant) Tw.Pulse(tap.transform, .1f, 1.2f);
            Next(true);
        }

        RectTransform storyHiddenPage;

        void StoryPanel(Transform layer, (float x, float y, float w, float h, float r, string art, string caption, string bubble, float bx, float by, string sfx, float sx, float sy) p)
        {
            var holder = R(layer, "Story panel", p.x, p.y, p.w, p.h, p.r);
            RoundRect(holder, "Panel drop", 0, 10, p.w, p.h, Ink, 18).raycastTarget = false;
            var frame = Pill(holder, "Panel", 0, 0, p.w, p.h, Hex("#2E2A7A"), Ink, 18, 6);
            var fill = frame.transform.Find("Fill").GetComponent<Image>(); fill.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            if (GckArt.Load(p.art) != null) Cover(fill.transform, p.art, 0, 0, p.w - 12, p.h - 12);
            if (p.sfx != null)
            {
                var sfx = Outlined(frame.transform, p.sfx, p.sx, p.sy, 220, 44, 34, Hex("#FFE14D"), 7, TextAnchor.MiddleLeft);
                sfx.rectTransform.localRotation = Quaternion.Euler(0, 0, 8); sfx.horizontalOverflow = HorizontalWrapMode.Overflow; sfx.resizeTextForBestFit = false;
            }
            // Yellow caption tag (left −10, top −18, max width 300, Nunito 900 15, tilted −2°).
            float cw = Mathf.Min(300, p.caption.Length * 15 * .53f + 32); int cl = Mathf.CeilToInt(p.caption.Length * 15 * .53f / (cw - 32)); float chh = cl * 20 + 16;
            var cap = R(holder, "Caption", -10, -18, cw, chh + 4, -2);
            RoundRect(cap, "Caption drop", 0, 4, cw, chh, Ink, 10).raycastTarget = false;
            var capBox = Pill(cap, "Caption tag", 0, 0, cw, chh, Hex("#FFE14D"), Ink, 10, 4);
            var ct = T(capBox.transform, p.caption, 12 - 4, 4 - 4 + 2, cw - 24, chh - 8 - 4, 15, Ink, TextAnchor.MiddleLeft, false); ct.lineSpacing = 1.05f;
            // White speech bubble in the picture's empty corner (max width 220, Fredoka 20).
            float bw = Mathf.Min(220, p.bubble.Length * 20 * .5f + 36); int bl = Mathf.CeilToInt(p.bubble.Length * 20 * .5f / (bw - 36)); float bh = bl * 23 + 24;
            RoundRect(holder, "Bubble drop", p.bx, p.by + 4, bw, bh, Ink, 22).raycastTarget = false;
            var bubble = Pill(holder, "Bubble", p.bx, p.by, bw, bh, Color.white, Ink, 22, 4);
            T(bubble.transform, p.bubble, 14 - 4, 8 - 4, bw - 28, bh - 16, 20, Ink, TextAnchor.MiddleLeft).lineSpacing = .95f;
            if (!Tw.Instant)
            {
                var home = holder.anchoredPosition;
                holder.anchoredPosition = home + new Vector2(0, -50 * K);
                Tw.Run(holder, Tw.ChMove, .5f, Ease.OutBack, k => holder.anchoredPosition = Vector2.LerpUnclamped(home + new Vector2(0, -50 * K), home, k));
                Tw.ScaleFrom(holder, Vector3.one * .85f, .5f, Ease.OutBack);
            }
        }

        // ================================================================== 27 · Feature unlocked
        sealed class Feature
        {
            public string key, name, color, what, where, cta, who, line, icon, tile, tileName; public int level, screen;
        }
        // Board data table (Unlock.dc.html): after which level, what it is, where it lives, who announces it.
        // Speaker poses and icons follow PoseSheet.dc.html (blob ids → project sprites).
        static readonly Feature[] Features =
        {
            new Feature { key = "album", level = 3, name = "Memory Album", color = "#FF7A6B", what = "Every item you mend and every keepsake you get is saved here, with its story.",
                where = "Workshop · Album tile", cta = "Open the Album", who = "Candy/poses/granny_quilt", line = "“Our memories, all in one book. Isn’t that lovely?”",
                icon = "Candy/items/tassel", tile = "#FFD3CC", tileName = "Album", screen = 13 },
            new Feature { key = "shop", level = 4, name = "Mr. Bao’s Shop", color = "#FFC93C", what = "Spend coins on new patterns and textures for your patches.",
                where = "Workshop · Shop tile", cta = "Visit the shop", who = "Candy/poses/bao_present", line = "“Psst! First visit gets a little welcome gift…”",
                icon = "Candy/poses/bao_toss", tile = "#FFE8A3", tileName = "Shop", screen = 8 },
            new Feature { key = "daily", level = 5, name = "Daily Rewards", color = "#2EC4B6", what = "Pop in once a day for coins and goodies. Seven days in a row means a big treat!",
                where = "Workshop · Daily tile", cta = "Claim today’s gift", who = "Candy/poses/bao_thumbs", line = "“Come by every day, I’ll have something for you!”",
                icon = "Candy/poses/mai_cheer", tile = "#BFEDE8", tileName = "Daily", screen = 0 },
            new Feature { key = "letters", level = 5, name = "Letters", color = "#B48CF2", what = "Customers you helped write back. Each letter has a little gift inside.",
                where = "Workshop · Letters tile", cta = "Read the letter", who = "Candy/poses/granny_surprised", line = "“A letter! Someone remembered you, dear.”",
                icon = "Candy/album/item_06_pouch", tile = "#E4DCF7", tileName = "Letters", screen = LettersScreen },
            new Feature { key = "bonus", level = 6, name = "Bonus Orders", color = "#FF4D6D", what = "Dashed squares on the map are bonus orders. Skip them if you like, or sew them for extra coins.",
                where = "Quilt Map · dashed squares", cta = "See the map", who = "Candy/poses/granny_point", line = "“Extra work, extra coins. Only if you want to!”",
                icon = "Candy/album/picnic", tile = "#FFD3DC", tileName = null, screen = 12 },
            new Feature { key = "threads", level = 7, name = "Thread Sets", color = "#3FB0F0", what = "Swap in a new colour family for your threads. Same fun, fresh colours.",
                where = "Workshop · Thread Sets chip", cta = "Pick a set", who = "Candy/poses/mai_proud", line = "“Ooh, new colours! Which one first?”",
                icon = "Candy/stickers/pin_mai", tile = "#D9F2EF", tileName = "Spools", screen = 5 },
        };

        bool FeatureOpen(Feature f) => teacher || save.Data.completed.Contains(f.level);

        /// <summary>Called when a level is finished for the first time: its features get a popup (pending) and a NEW badge.
        /// Saves that were already past the level never come through here, so they get no popup.</summary>
        void QueueUnlocks(int levelId)
        {
            bool any = false;
            foreach (var f in Features.Where(x => x.level == levelId))
            {
                SetFlag("unlock_pending:" + f.key); SetFlag("new:" + f.key); any = true;
                analytics.Log("feature_unlock", ("feature", f.key), ("after_level", levelId));
                if (f.key == "bonus") SetFlag("coach_bonus_due"); // the map points out the dashed bonus square once
            }
            if (any) save.Save();
        }

        /// <summary>Opening a feature's screen clears its NEW badge (Show hook).</summary>
        void ClearNewBadges(int screenId)
        {
            bool changed = false;
            foreach (var f in Features.Where(x => x.screen == screenId)) if (Flag("new:" + f.key)) { SetFlag("new:" + f.key, false); changed = true; }
            if (changed) save.Save();
        }

        /// <summary>Shows the next pending unlock popup, if any (Result screen and Workshop).</summary>
        void MaybeShowUnlocks(float delay = 1.2f)
        {
            if (modal != null) return;
            var f = Features.FirstOrDefault(x => Flag("unlock_pending:" + x.key));
            if (f == null || page == null) return;
            var owner = page;
            Tw.Delay(owner, delay, () => { if (owner == null || modal != null || !Flag("unlock_pending:" + f.key)) return; SetFlag("unlock_pending:" + f.key, false); save.Save(); ShowUnlock(f); });
        }

        // ------------------------------------------------------------------ Journey coaching outside the sewing table
        /// <summary>After the Level 3 lesson, back at the workshop: spotlight on Granny's Orders (the Quilt Map), then the
        /// Album unlock popup. Returns true when the spotlight takes over (the popup follows it).</summary>
        bool MaybeWorkshopCoach()
        {
            if (!Flag("coach_workshop_due") || modal != null) return false;
            SetFlag("coach_workshop_due", false); save.Save();
            var owner = page;
            Tw.Delay(owner, .8f, () => SpotCoachWhenReady(owner, 4, () => questSign != null && questSign.gameObject.activeInHierarchy,
                new Rect(700, 150, 330, 210), "Your Quilt Map", "Every order lives on the map. Tap Granny’s Orders to pick the next one.", () => MaybeShowUnlocks(.3f)));
            return true;
        }

        /// <summary>Level 6: once, on the map, the difficulty legend pulses and Granny points at the dashed BONUS square.</summary>
        void MaybeBonusCoach(Transform map, int chapter)
        {
            if (!Flag("coach_bonus_due") || modal != null) return;
            var ids = Chapters[chapter]; int k = -1;
            for (int i = 0; i < ids.Length && i < 10; i++) { var l = levels.FirstOrDefault(x => x.id == ids[i]); if (l != null && l.optional) { k = i; break; } }
            if (k < 0) return;
            SetFlag("coach_bonus_due", false); save.Save();
            var legend = map.Find("Order badges"); if (legend != null && !Tw.Instant) Tw.Punch(legend, .12f, .6f);
            var c = MapCell(k); var rect = new Rect(101 + 5 + c.x + 5, 132 + 5 + c.y + 5, 198, 190);
            var owner = page;
            Tw.Delay(owner, .7f, () => SpotCoachWhenReady(owner, 12, () => map != null && map.gameObject.activeInHierarchy,
                rect, "Bonus orders", "Dashed squares are bonus orders. Skip them if you like, or sew them for extra coins!", null));
        }

        /// <summary>
        /// Shows a spotlight only when its target is really there: the screen is still up, nothing else is open and the
        /// target is on the stage. Not ready → one retry a moment later, then it gives up (and runs <paramref name="after"/>),
        /// so a missing target never leaves a dim layer behind.
        /// </summary>
        void SpotCoachWhenReady(RectTransform owner, int screenId, Func<bool> ready, Rect r, string title, string text, Action after, bool retried = false)
        {
            if (owner == null || screen != screenId) { Debug.Log("[Coach] spotlight \"" + title + "\": screen changed, not shown."); return; }
            if (modal != null) { Debug.Log("[Coach] spotlight \"" + title + "\": another popup is open, not shown."); return; }
            bool ok = false;
            try { ok = ready() && r.width > 4 && r.height > 4 && r.xMax > 0 && r.yMax > 0 && r.xMin < 1280 && r.yMin < 720; } catch { ok = false; }
            if (ok) { Debug.Log("[Coach] spotlight \"" + title + "\" shown."); ShowSpotCoach(r, title, text, after); return; }
            if (!retried) { Tw.Delay(owner, .05f, () => SpotCoachWhenReady(owner, screenId, ready, r, title, text, after, true)); return; }
            Debug.LogWarning("[Coach] spotlight \"" + title + "\": target missing, skipped.");
            after?.Invoke();
        }

        /// <summary>Granny's spotlight (Tutorial board look) over a screen: dark around the target (demo px), yellow dashed
        /// outline, tapping hand, bubble with title + one line; tap anywhere to continue.</summary>
        void ShowSpotCoach(Rect r, string title, string text, Action after)
        {
            try { BuildSpotCoach(r, title, text, after); }
            catch (Exception e)
            {
                // Never leave a half-built dim on the screen.
                Debug.LogWarning("[Coach] spotlight \"" + title + "\" failed (" + e.Message + "); closed.");
                CloseModal(); after?.Invoke();
            }
        }

        void BuildSpotCoach(Rect r, string title, string text, Action after)
        {
            CloseModal();
            modal = U.Rect(root, "Spot coach", 0, 0, 1600, 900);
            var shade = new Color(30 / 255f, 27 / 255f, 75 / 255f, .62f);
            void Part(float x, float y, float w, float h) { if (w > 0 && h > 0) U.Panel(modal, "Shade", x * K, y * K, w * K, h * K, shade, false).raycastTarget = true; }
            Part(0, 0, 1280, r.yMin); Part(0, r.yMax, 1280, 720 - r.yMax); Part(0, r.yMin, r.xMin, r.height); Part(r.xMax, r.yMin, 1280 - r.xMax, r.height);
            var hole = U.Panel(modal, "Hole", r.x * K, r.y * K, r.width * K, r.height * K, new Color(0, 0, 0, 0), false); hole.raycastTarget = true;
            DashedRect(modal, "Spot outline", r.x - 8, r.y - 8, r.width + 16, r.height + 16, 22, 4, Hex("#FFE14D"), 12, 8);
            PuzzleView.BuildHand(modal, new List<Vector2> { r.center * K }, true);
            // Shared FaceBubble layout (design px), below the target, else above, 20 px clear of the dashed ring.
            const float bw = 700, contentH = 100, portrait = 84;
            float bh = Mathf.Max(contentH, portrait) + 2 * (6.25f + 15) + 6.25f;
            var ring = new Rect((r.x - 10) * K, (r.y - 10) * K, (r.width + 20) * K, (r.height + 20) * K);
            // Same placement helper as the lessons: 30 px from the edges, 20 px clear of the ring, crossing none of the
            // screen's framed tiles if possible (the dim layer above already covers whatever it still overlaps).
            var obstacles = CandyDraw.Obstacles(page); float useW = bw, best = float.MaxValue; Vector2 at = Vector2.zero;
            foreach (float tryW in new[] { bw, 560f, 480f })
            {
                var p = CandyDraw.PlaceBubble(new Vector2(tryW, bh), ring, obstacles, out float score);
                if (score < best - 1) { best = score; at = p; useW = tryW; }
                if (score <= 0) break;
            }
            var L = CandyDraw.FaceBubble(modal, "Coach bubble", at.x, at.y, useW, contentH, "Candy/stickers/avatar_granny", portrait);
            var bubble = L.bubble; L.face.name = "Granny";
            var tt = GameUi.Heading(bubble.transform, title, L.textX, L.textY - 2, L.textW, 34, 26); tt.text = title; tt.alignment = TextAnchor.MiddleLeft;
            tt.resizeTextForBestFit = true; tt.resizeTextMinSize = 18; tt.resizeTextMaxSize = tt.fontSize; tt.verticalOverflow = VerticalWrapMode.Truncate;
            var body = U.Label(bubble.transform, text, L.textX, L.textY + 32, L.textW, 46, 18, Ink, TextAnchor.UpperLeft);
            body.fontStyle = FontStyle.Bold; body.resizeTextForBestFit = true; body.resizeTextMinSize = 13; body.resizeTextMaxSize = 18; body.verticalOverflow = VerticalWrapMode.Truncate;
            var hint = U.Label(bubble.transform, "› Tap anywhere to continue", L.textX, L.textY + 78, L.textW, 22, 15, Sub, TextAnchor.MiddleLeft); hint.fontStyle = FontStyle.Bold;
            var all = U.Panel(modal, "Continue", 0, 0, 1600, 900, new Color(0, 0, 0, 0), false); all.raycastTarget = true;
            var b = all.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { feel.Sound("tick", 1.1f, .6f); CloseModal(); after?.Invoke(); });
            if (!Tw.Instant) Tw.ScaleFrom(L.root, Vector3.one * .7f, .35f, Ease.OutBack);
        }

        void ShowUnlock(Feature f)
        {
            var m = OpenPopup("Feature unlocked", "workshop_room", .62f);
            var burst = GckArt.Image(m, "Candy/items/star", 0, 0, 10, 10); burst.sprite = CandyDraw.Sunburst; burst.name = "Sunburst"; burst.raycastTarget = false;
            Place(burst.rectTransform, (592 - 450) * K, (409 - 450) * K, 900 * K, 900 * K); burst.color = new Color(1, .96f, .89f, .32f);
            if (!Tw.Instant) Tw.Run(burst.rectTransform, Tw.ChRotate, 22, Ease.Linear, k => { if (burst != null) burst.rectTransform.localRotation = Quaternion.Euler(0, 0, -k * 360); });

            const float cw = 560, chh = 372;
            var holder = R(m, "Unlock card", 360, 188, cw, chh + 10);
            var card = CandyPanel(holder, "Card", 0, 0, cw, chh);
            // Medal: 160 px disc in the feature colour, poking out of the top, icon inside.
            RoundRect(holder, "Medal drop", cw / 2 - 80, -70 + 8, 160, 160, Ink).raycastTarget = false;
            var medal = Pill(holder, "Medal", cw / 2 - 80, -70, 160, 160, Color.white, Ink, -1, 6);
            var medalFace = medal.transform.Find("Fill").GetComponent<Image>(); medalFace.color = new Color(1, 1, 1, .5f);
            RoundRect(medal.transform, "Medal face", 8, 8, 132, 132, Hex(f.color));
            Pic(medal.transform, f.icon, (148 - 112) / 2f, (148 - 112) / 2f, 112, 112).name = "Feature icon";
            // NEW! ribbon (top −26, right −22), gently pulsing.
            float nw = 104, nh = 42;
            RoundRect(holder, "New drop", cw + 22 - nw, -26 + 5, nw, nh, Ink, 16).raycastTarget = false;
            var neu = Pill(holder, "New ribbon", cw + 22 - nw, -26, nw, nh, Hex("#FF4D6D"), Ink, 16, 5);
            Outlined(neu.transform, "NEW!", 0, -1, nw - 10, nh - 10, 26, Color.white, 6);
            if (!Tw.Instant) Tw.Pulse(neu.transform, .08f, 1.2f);
            T(card.transform, "UNLOCKED", 0, 96 - 5, cw - 10, 16, 13, Sub, TextAnchor.MiddleCenter, false);
            var nm = Outlined(card.transform, f.name, 10, 96 - 5 + 22, cw - 30, 46, 40, Hex(f.color), 8); nm.name = "Feature name";
            T(card.transform, f.what, (cw - 10 - 440) / 2, 96 - 5 + 74, 440, 48, 17, Ink, TextAnchor.UpperCenter, false).lineSpacing = 1.1f;
            float ww = f.where.Length * 14 * .56f + 12 + 18 + 8 + 10;
            var where = Pill(card.transform, "Where", (cw - 10 - ww) / 2, 96 - 5 + 128, ww, 34, Hex("#EFEAFB"), Ink, 14, 3);
            RoundRect(where.transform, "Pin", 10, (28 - 12) / 2f, 12, 12, BodyInk);
            T(where.transform, f.where, 10 + 12 + 8, 0, ww - 6 - 30 - 8, 28, 14, BodyInk, TextAnchor.MiddleLeft, false);
            // Later + CTA.
            float laterW = 120, ctaW = f.cta.Length * 24 * .52f + 68, rowW = laterW + 14 + ctaW, rx = (cw - 10 - rowW) / 2, ry = chh - 10 - 26 - 58;
            Btn(card.transform, "Later", "white", rx, ry, laterW, 58, 20, () => { CloseModal(); MaybeShowUnlocks(.3f); }, false).name = "Later";
            var cta = Btn(card.transform, f.cta, "yellow", rx + laterW + 14, ry, ctaW, 58, 24, () => { CloseModal(); Show(f.screen); }, false); cta.name = "Feature go";
            if (!Tw.Instant) Tw.Pulse(cta.transform, .03f, 1.3f);
            // The character who tells you, bottom-left of the card, with their line above.
            float lw = 300; int ll = Mathf.CeilToInt(f.line.Length * 15 * .55f / (lw - 36)); float lh = ll * 20 + 28;
            float whoBottom = 188 + chh + 40;
            var who = Pose(m, f.who, 110 + 20, whoBottom - 270, 260, 270);
            RoundRect(m, "Line drop", 110, whoBottom - 270 - 8 - lh + 5, lw, lh, Ink, 20).raycastTarget = false;
            var lineBox = Pill(m, "Line", 110, whoBottom - 270 - 8 - lh, lw, lh, Cream, Ink, 20, 4);
            T(lineBox.transform, f.line, 14 - 4, 10 - 4, lw - 28, lh - 20, 15, Ink, TextAnchor.MiddleLeft, false).lineSpacing = 1.1f;
            if (!Tw.Instant) { Tw.ScaleFrom(holder, Vector3.one * .6f, .45f, Ease.OutBack); if (who != null) Juice.Hop(who.rectTransform, 18, 1, .4f); }
            feel.Sound("sparkle", 1.1f, .8f);
        }

        /// <summary>Workshop: tiles of features not unlocked yet are locked (faded, padlock, a hint on tap); freshly unlocked ones wear NEW.</summary>
        void ApplyFeatureGates()
        {
            foreach (var f in Features)
            {
                if (f.tileName == null) continue;
                var t = page.Find(f.tileName) as RectTransform; if (t == null) continue;
                float w = t.rect.width / K, h = t.rect.height / K;
                if (!FeatureOpen(f))
                {
                    foreach (var g in t.GetComponentsInChildren<Graphic>(true)) { var c = g.color; c.a *= .5f; g.color = c; }
                    var block = U.Panel(t, "Locked", 0, 0, t.rect.width, t.rect.height, new Color(0, 0, 0, 0), false);
                    var br = block.rectTransform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero; br.pivot = new Vector2(.5f, .5f);
                    block.raycastTarget = true;
                    var bb = block.gameObject.AddComponent<Button>(); bb.transition = Selectable.Transition.None; int lv = f.level;
                    bb.onClick.AddListener(() => { if (modal != null) return; feel.Sound("tick", .8f); Toast("Opens after order " + lv.ToString("00") + "."); Juice.Wobble(t, 8); });
                    float ls = Mathf.Min(40, Mathf.Min(w, h) * .55f);
                    var lk = Pic(t, "Candy/items/lock", (w - ls) / 2, (Mathf.Min(h, w) - ls) / 2, ls, ls); lk.name = "Padlock";
                }
                else if (Flag("new:" + f.key))
                {
                    var badge = R(t, "New badge", w - 34, -12, 52, 24, -8);
                    var pill = Pill(badge, "New", 0, 0, 52, 24, Hex("#FF4D6D"), Ink, -1, 3);
                    T(pill.transform, "NEW", 0, -1, 46, 18, 13, Color.white, TextAnchor.MiddleCenter);
                    foreach (var g in badge.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                    if (!Tw.Instant) Tw.Pulse(badge, .12f, 1.2f);
                }
            }
        }

        // ================================================================== 20 · Coin shop (MOCK)
        // Prices are shown as in the design, but there is NO store integration: confirming only adds the coins.
        static readonly (string name, int amount, string price, string bonus, string tag)[] CoinPacks =
        {
            ("Handful", 100, "$0.99", "", ""), ("Coin Pouch", 550, "$4.99", "+10% bonus", ""), ("Coin Jar", 1200, "$9.99", "+20% bonus", "Most popular"),
            ("Coin Chest", 2600, "$19.99", "+30% bonus", ""), ("Treasure Trunk", 7000, "$49.99", "+40% bonus", "Best value"),
        };
        static readonly int[][] PileRows = { new[] { 3 }, new[] { 4, 3 }, new[] { 5, 4, 3 }, new[] { 5, 4, 3, 2 }, new[] { 6, 5, 4, 3, 2 } };
        bool coinShopRestored;

        void OpenCoinShop() { coinShopRestored = false; DrawCoinShop("list", 2, 0, null); }

        void CoinPile(Transform p, int k, float x, float y, float w = 150)
        {
            var rows = PileRows[Mathf.Clamp(k, 0, PileRows.Length - 1)];
            for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < rows[r]; c++)
                {
                    float cx = w / 2 + (c - (rows[r] - 1) / 2f) * 24 - 19, cy = 84 - r * 17;
                    var coin = Pill(p, "Coin", x + cx, y + cy, 38, 26, Hex("#FFC93C"), Ink, -1, 3);
                    RoundRect(coin.transform, "Rim", 2, 13, 28, 6, Hex("#E0A21C")).raycastTarget = false;
                }
        }

        void DrawCoinShop(string step, int sel, int gained, string thanksLine)
        {
            var m = OpenPopup("Coin shop", "workshop_room", .62f);
            // Wallet (display only).
            string coins = save.Data.coins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            float ww = 4 + 8 + 34 + 8 + Mathf.Max(56, coins.Length * 24 * .58f) + 8 + 4;
            var wallet = Pill(m, "Wallet", 1280 - 22 - ww, 24, ww, 56, Ink, Cream);
            Pill(wallet.transform, "Coin", 8, (48 - 34) / 2f, 34, 34, Hex("#FFC93C"), Color.white, -1, 3);
            T(wallet.transform, coins, 8 + 34 + 8, 0, ww - 66, 48, 24, Cream);

            const float px = 120, py = 96, pw = 1040, ph = 590;
            var holder = R(m, "Coin popup", px, py, pw, ph + 10);
            var panel = CandyPanel(holder, "Popup", 0, 0, pw, ph);
            float tw = 14 * 38 * .55f + 80;
            var title = R(holder, "Title", (pw - tw) / 2, -34, tw, 66, -2);
            RoundRect(title, "Title drop", 0, 8, tw, 58, Ink, 22).raycastTarget = false;
            var tb = Pill(title, "Title ribbon", 0, 0, tw, 58, Hex("#FFC93C"), Ink, 22, 5);
            Outlined(tb.transform, "Get more coins", 0, -1, tw - 10, 48, 38, Color.white, 6);
            // Close (coral round button, white X).
            RoundRect(holder, "Close drop", pw - 60 + 22, -22 + 6, 60, 60, Ink).raycastTarget = false;
            var close = Pill(holder, "Close", pw - 60 + 22, -22, 60, 60, Hex("#FF7A6B"), Ink, -1, 4);
            MapBar(close.transform, new Vector2(17, 17), new Vector2(35, 35), 4.5f, Color.white);
            MapBar(close.transform, new Vector2(35, 17), new Vector2(17, 35), 4.5f, Color.white);
            MTap(close, CloseModal).name = "Close coin shop";

            float ix = 28 - 5, iw = pw - 10 - 56;
            // ---- Starter Basket row
            bool starter = Flag("starter_basket");
            var row = Pill(panel.transform, "Starter basket", ix, 58 - 5, iw, 118, Hex("#FF4D6D"), Ink, 22, 4);
            var rowFill = Patterned(row, iw - 8, 110, "diag", 26, new Color(1, 1, 1, .16f));
            var sun = GckArt.Image(rowFill.transform.parent, "Candy/items/star", 0, 0, 10, 10); sun.sprite = CandyDraw.Sunburst; sun.raycastTarget = false; sun.name = "Row burst";
            Place(sun.rectTransform, -44 * K, -44 * K, 200 * K, 200 * K); sun.color = new Color(1, .96f, .89f, .35f);
            if (!Tw.Instant) Tw.Run(sun.rectTransform, Tw.ChRotate, 14, Ease.Linear, k => { if (sun != null) sun.rectTransform.localRotation = Quaternion.Euler(0, 0, -k * 360); });
            // -57% starburst (two rotated squares make an 8-point star).
            var star = R(holder, "Sale burst", ix - 14, 58 - 12, 132, 132);
            foreach (var (rot, col, inset) in new[] { (0f, Ink, 0f), (45f, Ink, 0f), (0f, Hex("#FFE14D"), 6f), (45f, Hex("#FFE14D"), 6f) })
            {
                var sq = RoundRect(star, "Point", 19 + inset, 19 + inset, 94 - 2 * inset, 94 - 2 * inset, col, 8); sq.raycastTarget = false;
                sq.rectTransform.localRotation = Quaternion.Euler(0, 0, rot);
            }
            T(star, "-57%", 0, 38, 132, 36, 34, Hex("#E0263F"), TextAnchor.MiddleCenter);
            T(star, "SALE", 0, 74, 132, 18, 16, Ink, TextAnchor.MiddleCenter);
            if (!Tw.Instant) Tw.Pulse(star, .05f, 1.4f);
            // Basket picture: velvet swatch + coin.
            var basket = R(row.transform, "Basket", 120 - 4, (110 - 96) / 2f, 96, 96);
            var vel = Pill(basket, "Velvet", 6, 14, 64, 64, Hex("#C2185B"), Ink, 14, 4); vel.rectTransform.localRotation = Quaternion.Euler(0, 0, 10);
            var bc = Pill(basket, "Coin", 96 - 4 - 46, 96 - 6 - 46, 46, 46, Hex("#FFC93C"), Ink, -1, 4);
            T(bc.transform, "¢", 0, 0, 38, 38, 20, Hex("#B07A00"), TextAnchor.MiddleCenter);
            if (!Tw.Instant) basket.gameObject.AddComponent<Bobber>().period = 2f;
            float tx = 120 + 96 + 18 - 4;
            Outlined(row.transform, "Starter Basket", tx, 8, 260, 38, 30, Color.white, 6, TextAnchor.MiddleLeft);
            var once = Pill(row.transform, "One time only", tx + 250, 14, 140, 26, Cream, Ink, 10, 3);
            T(once.transform, "ONE TIME ONLY", 0, -1, 134, 20, 14, Ink, TextAnchor.MiddleCenter);
            var left = DateTime.Today.AddDays(1) - DateTime.Now;
            var timer = Pill(row.transform, "Timer", tx, 46, 170, 24, Ink, Ink, -1, 0);
            T(timer.transform, "Ends in " + left.ToString(@"hh\:mm\:ss"), 10, 0, 150, 24, 15, Hex("#FFE14D"), TextAnchor.MiddleCenter);
            var what = T(row.transform, "500 coins + Velvet fabric + 1 Thread Set", tx, 74, 400, 24, 16, Color.white, TextAnchor.MiddleLeft, false);
            what.gameObject.AddComponent<Shadow>().effectColor = Ink;
            float bx = iw - 8 - 18 - 150;
            var buy = Btn(row.transform, starter ? "Owned" : "$2.99", starter ? "teal" : "yellow", bx, (110 - 76) / 2f - 3, 150, 76, 30, () =>
            {
                if (Flag("starter_basket")) return;
                // MOCK purchase: grant the basket contents, no payment.
                SetFlag("starter_basket"); shownCoins = save.Data.coins; save.Data.coins += 500;
                if (!save.Data.ownedItems.Contains("fabric_velvet")) save.Data.ownedItems.Add("fabric_velvet");
                var set = Palettes.All.FirstOrDefault(ps => !Palettes.Owned(save.Data, ps.id));
                if (set != null) { if (set.id == "warm") save.Data.ownsThread = true; else save.Data.ownedItems.Add(set.id); }
                save.Save(); feel.Sound("coin");
                DrawCoinShop("thanks", 0, 500, "Velvet fabric and a Thread Set are in your Fabric Box too!");
            }, false);
            buy.name = "Buy starter";
            T(buy.transform, starter ? "THANK YOU" : "ONLY", 0, 6, 150 - 12, 14, 12, starter ? Color.white : Ink, TextAnchor.MiddleCenter);
            if (!starter && !Tw.Instant) Tw.Pulse(buy.transform, .05f, 1.1f);
            Outlined(row.transform, "$6.99", bx - 26 - 18 - 86, 46, 86, 34, 26, Color.white, 5);
            T(row.transform, "WAS", bx - 26 - 18 - 86, 26, 86, 16, 11, Hex("#FFE0E6"), TextAnchor.MiddleCenter, false);
            var strike = RoundRect(row.transform, "Struck", bx - 26 - 18 - 86 + 4, 60, 78, 5, Hex("#FFE14D")); strike.rectTransform.localRotation = Quaternion.Euler(0, 0, 14);
            MapBar(row.transform, new Vector2(bx - 18 - 26, 55), new Vector2(bx - 18 - 4, 55), 4, Color.white);
            MapBar(row.transform, new Vector2(bx - 18 - 12, 47), new Vector2(bx - 18 - 4, 55), 4, Color.white);
            MapBar(row.transform, new Vector2(bx - 18 - 12, 63), new Vector2(bx - 18 - 4, 55), 4, Color.white);

            // ---- five coin packs
            float gy = 58 - 5 + 118 + 5 + 22, cw = (iw - 4 * 14) / 5f;
            for (int k = 0; k < CoinPacks.Length; k++)
            {
                var pk = CoinPacks[k]; int index = k; float x = ix + k * (cw + 14);
                if (k == 2 || k == 4) RoundRect(panel.transform, "Highlight", x - 7, gy - 7, cw + 14, 330 + 14, k == 2 ? Hex("#FF4D6D") : Hex("#2EC4B6"), 29).raycastTarget = false;
                RoundRect(panel.transform, "Pack drop", x, gy + 6, cw, 330, Ink, 22).raycastTarget = false;
                var card = Pill(panel.transform, "Pack " + pk.name, x, gy, cw, 330, k == 2 ? Hex("#FFE8A3") : k == 4 ? Hex("#D9F2EF") : Color.white, Ink, 22, 4);
                CoinPile(card.transform, k, (cw - 8 - 150) / 2, 6);
                T(card.transform, pk.name, 0, 132, cw - 8, 18, 16, Sub, TextAnchor.MiddleCenter);
                Outlined(card.transform, pk.amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), 0, 154, cw - 8, 40, 34, Color.white, 6);
                string bonus = pk.bonus.Length > 0 ? pk.bonus : "Starter size";
                float bw2 = bonus.Length * 14 * .55f + 26;
                var chip = Pill(card.transform, "Bonus", (cw - 8 - bw2) / 2, 200, bw2, 24, pk.bonus.Length > 0 ? Hex("#BFEDE8") : Hex("#EFEAFB"), Ink, -1, 3);
                T(chip.transform, bonus, 0, -1, bw2 - 6, 18, 14, pk.bonus.Length > 0 ? Ink : Sub, TextAnchor.MiddleCenter);
                Btn(card.transform, pk.price, "yellow", 8, 330 - 8 - 12 - 50 - 6, cw - 8 - 24, 50, 22, () => DrawCoinShop("confirm", index, 0, null), false).name = "Buy " + pk.name;
                MTap(card, () => DrawCoinShop("confirm", index, 0, null));
                if (pk.tag.Length > 0)
                {
                    float tgw = pk.tag.Length * 14 * .56f + 30;
                    var tg = R(panel.transform, "Tag", x + (cw - tgw) / 2, gy - 16, tgw, 26, -3);
                    var tgp = Pill(tg, "Tag", 0, 0, tgw, 26, k == 2 ? Hex("#FF4D6D") : Hex("#2EC4B6"), Ink, 10, 3);
                    T(tgp.transform, pk.tag, 0, -1, tgw - 6, 20, 14, Color.white, TextAnchor.MiddleCenter);
                }
            }
            float fy = gy + 330 + 6 + 14;
            T(panel.transform, "Payments go through your app store. Coins never expire.", ix + 6, fy, 600, 20, 13, Sub, TextAnchor.MiddleLeft, false);
            var restore = T(panel.transform, coinShopRestored ? "Nothing to restore ✓" : "Restore purchases", ix + iw - 6 - 240, fy - 2, 240, 22, 15, Hex("#4B47C4"), TextAnchor.MiddleRight);
            MTap(restore, () => { coinShopRestored = true; DrawCoinShop("list", sel, 0, null); }).name = "Restore purchases";

            if (step == "confirm" || step == "thanks")
            {
                var veil = RoundRect(holder, "Sheet veil", 0, 0, pw, ph, new Color(30 / 255f, 27 / 255f, 75 / 255f, .55f), 30); veil.raycastTarget = true;
                if (step == "confirm")
                {
                    var pk = CoinPacks[sel]; const float sw = 480, sh = 352;
                    var sheet = CandyPanel(holder, "Confirm", (pw - sw) / 2, (ph - sh) / 2, sw, sh, 10);
                    T(sheet.transform, "Buy the " + pk.name + "?", 0, 20, sw - 10, 36, 28, Ink, TextAnchor.MiddleCenter);
                    CoinPile(sheet.transform, sel, (sw - 10 - 150) / 2, 62);
                    T(sheet.transform, pk.amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " coins for <color=#E0584A>" + pk.price + "</color>", 0, 190, sw - 10, 26, 18, Ink, TextAnchor.MiddleCenter, false).supportRichText = true;
                    T(sheet.transform, "Your app store will ask you to confirm.", 0, 218, sw - 10, 18, 13, Sub, TextAnchor.MiddleCenter, false);
                    float bw = 130, cw2 = pk.price.Length * 22 * .55f + 100, rx = (sw - 10 - bw - 14 - cw2) / 2;
                    Btn(sheet.transform, "Not now", "white", rx, 252, bw, 56, 20, () => DrawCoinShop("list", sel, 0, null), false);
                    Btn(sheet.transform, "Buy " + pk.price, "yellow", rx + bw + 14, 252, cw2, 56, 22, () =>
                    {
                        // MOCK purchase: adds the coins, nothing is charged.
                        shownCoins = save.Data.coins; save.Data.coins += pk.amount; save.Save(); feel.Sound("coin");
                        DrawCoinShop("thanks", sel, pk.amount, "Thank you kindly! Your " + pk.name + " is in your coin purse.");
                    }, false).name = "Confirm buy";
                    if (!Tw.Instant) Tw.ScaleFrom(sheet.transform, Vector3.one * .6f, .3f, Ease.OutBack);
                }
                else
                {
                    const float sw = 460, sh = 392;
                    var sheet = CandyPanel(holder, "Thanks", (pw - sw) / 2, (ph - sh) / 2, sw, sh, 10);
                    Pose(sheet.transform, "Candy/poses/bao_laugh", (sw - 10 - 170) / 2, 20, 170, 150, false, false, true);
                    Outlined(sheet.transform, "+" + gained.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), 0, 176, sw - 10, 52, 44, Hex("#FFC93C"), 8);
                    T(sheet.transform, thanksLine, 20, 236, sw - 50, 46, 17, Ink, TextAnchor.MiddleCenter, false);
                    Btn(sheet.transform, "Yay!", "teal", (sw - 10 - 150) / 2, 296, 150, 56, 24, () => DrawCoinShop("list", sel, 0, null), false).name = "Yay";
                    if (!Tw.Instant)
                    {
                        Tw.ScaleFrom(sheet.transform, Vector3.one * .5f, .35f, Ease.OutBack);
                        for (int i = 0; i < 10; i++)
                        {
                            var c = Pill(holder, "Rising coin", 300 + (i * 97) % 440, 330 + (i * 53) % 120, 34, 24, Hex("#FFC93C"), Ink, -1, 3); c.raycastTarget = false;
                            var crt = c.rectTransform; var home = crt.anchoredPosition; var cg = c.gameObject.AddComponent<CanvasGroup>();
                            Tw.Run(crt, Tw.ChMove, .9f + (i % 4) * .2f, Ease.OutQuad, k2 => { crt.anchoredPosition = home + new Vector2(0, 140 * K * k2); crt.localScale = Vector3.one * (1 - .4f * k2); cg.alpha = 1 - k2; }, null, i * .08f);
                        }
                    }
                }
            }
            else if (!Tw.Instant) Tw.ScaleFrom(holder, Vector3.one * .6f, .35f, Ease.OutBack);
        }

        // ================================================================== 24 · Welcome coupon
        static readonly (string id, string kind, string bg)[] CouponFabrics = { ("flowers", "PATTERN", "#FF9AC1"), ("tartan", "PATTERN", "#2EC4B6"), ("denim", "TEXTURE", "#4B6CE0") };
        int couponSel = -1;

        /// <summary>Shown once, on the first Shop visit after order 04.</summary>
        bool CouponDue => !Flag("coupon_done") && (save.Data.completed.Contains(4) || teacher);

        void ShowCoupon()
        {
            bool claimed = Flag("coupon_done");
            var m = OpenPopup("Welcome coupon", "bao_counter", .55f);
            string giftName = couponSel >= 0 ? Fabrics.All[Fabrics.IndexOf(CouponFabrics[couponSel].id)].name : "";
            Pose(m, claimed ? "Candy/poses/bao_laugh" : "Candy/poses/bao_present", -60, 720 + 30 - 560, 470, 560, true);
            string line = claimed ? giftName + "! Excellent eye. It’s waiting in your Fabric Box. Go on, try it on!" : couponSel < 0 ? "First visit? Welcome, welcome! Take a fabric. My treat!" : "Ooh, " + giftName + "! Tap Claim and it’s yours.";
            int ll = Mathf.CeilToInt(line.Length * 18 * .53f / (330 - 46)); float lh = ll * 24 + 28 + 10;
            RoundRect(m, "Line drop", 40, 40 + 7, 330, lh, Ink, 24).raycastTarget = false;
            var bubble = Pill(m, "Bao line", 40, 40, 330, lh, Cream, Ink, 24, 5);
            T(bubble.transform, line, 18 - 5, 14 - 5, 330 - 36, lh - 28, 18, Ink, TextAnchor.MiddleLeft, false).lineSpacing = 1.1f;

            const float cx = 400, cy = 70, cw = 850, ch = 600;
            var holder = R(m, "Coupon", cx, cy, cw, ch + 10);
            RoundRect(holder, "Coupon drop", 0, 10, cw, ch, Ink, 28).raycastTarget = false;
            var coupon = Pill(holder, "Coupon card", 0, 0, cw, ch, Hex("#FFFBF2"), Ink, 28, 5); coupon.raycastTarget = true;
            DashedRect(holder, "Coupon stitch", 14, 14, cw - 28, ch - 28, 20, 3, Hex("#F4B9A6"), 10, 7);
            // Ticket notches (half circles cut into both sides).
            foreach (float nx in new[] { -27f, cw - 27 }) { var notch = Pill(holder, "Notch", nx, ch / 2 - 27, 54, 54, Hex("#3A3570"), Ink, -1, 5); notch.raycastTarget = false; }
            float rw = 15 * 36 * .55f + 68;
            var rib = R(holder, "Title", (cw - rw) / 2, -30, rw, 62, -2);
            RoundRect(rib, "Title drop", 0, 7, rw, 54, Ink, 22).raycastTarget = false;
            var rb = Pill(rib, "Title ribbon", 0, 0, rw, 54, Hex("#FF4D6D"), Ink, 22, 5);
            Outlined(rb.transform, "Welcome Coupon", 0, -1, rw - 10, 44, 36, Color.white, 6);
            T(holder, "Pick one fabric. It’s on the house!", 0, 46, cw, 30, 24, Ink, TextAnchor.MiddleCenter);
            T(holder, "One per customer · good for your very first visit", 0, 78, cw, 20, 15, Sub, TextAnchor.MiddleCenter, false);
            float gw = (cw - 96 - 44) / 3f;
            for (int i = 0; i < CouponFabrics.Length; i++)
            {
                var o = CouponFabrics[i]; int fi = Fabrics.IndexOf(o.id); if (fi < 0) continue;
                var fab = Fabrics.All[fi]; bool chosen = couponSel == i, dim = claimed && !chosen; int index = i;
                float x = 48 + i * (gw + 22), y = 130 - (chosen ? 6 : 0);
                if (chosen) RoundRect(holder, "Chosen ring", x - 8, y - 8, gw + 16, 330 + 16, Hex("#FFC93C"), 32).raycastTarget = false;
                RoundRect(holder, "Option drop", x, y + 6, gw, 330, Ink, 24).raycastTarget = false;
                var card = Pill(holder, "Option " + fab.name, x, y, gw, 330, chosen ? Hex("#FFE8A3") : Color.white, Ink, 24, 4);
                var tag = Pill(card.transform, "Kind", 10, 10, o.kind.Length * 12 * .62f + 22, 22, o.kind == "PATTERN" ? Hex("#FFE8A3") : Hex("#BFEDE8"), Ink, 8, 3);
                T(tag.transform, o.kind, 0, -1, tag.rectTransform.rect.width / K - 6, 16, 12, Ink, TextAnchor.MiddleCenter);
                RoundRect(card.transform, "Swatch drop", (gw - 8 - 150) / 2, 40 + 5, 150, 150, Ink, 24).raycastTarget = false;
                FabricSwatch(card.transform, fi, (gw - 8 - 150) / 2, 40, 150, 150);
                T(card.transform, fab.name, 0, 204, gw - 8, 26, 22, Ink, TextAnchor.MiddleCenter);
                T(card.transform, fab.desc, 12, 234, gw - 32, 36, 13, BodyInk, TextAnchor.UpperCenter, false);
                string price = fab.price + " coins";
                var pt = T(card.transform, price, (gw - 8) / 2 - 92, 280, 90, 26, 16, Hex("#9C98B8"), TextAnchor.MiddleRight);
                RoundRect(card.transform, "Price strike", (gw - 8) / 2 - 92 + 90 - price.Length * 16 * .5f, 291, price.Length * 16 * .5f, 3, Hex("#FF4D6D"));
                var free = Pill(card.transform, "Free", (gw - 8) / 2 + 6, 280, 62, 28, Hex("#2EC4B6"), Ink, 10, 3);
                T(free.transform, "FREE", 0, -1, 56, 22, 18, Color.white, TextAnchor.MiddleCenter);
                if (chosen)
                {
                    var tick = Pill(holder, "Chosen", x + gw - 30, y - 14, 44, 44, Hex("#FFC93C"), Ink, -1, 4);
                    MapBar(tick.transform, new Vector2(10, 18), new Vector2(15.5f, 23.5f), 4, Ink); MapBar(tick.transform, new Vector2(15.5f, 23.5f), new Vector2(26, 12), 4, Ink);
                    if (!Tw.Instant) Tw.ScaleFrom(tick.transform, Vector3.one * .3f, .25f, Ease.OutBack);
                }
                if (dim) foreach (var g in card.GetComponentsInChildren<Graphic>()) { var c = g.color; c.a *= .4f; g.color = c; }
                if (!claimed) MTap(card, () => { couponSel = index; feel.Sound("tick"); ShowCoupon(); });
            }
            var later = Btn(holder, claimed ? "Close" : "Later", "white", cw - 34 - 110, 26, 110, 46, 18, () => { feel.Sound("back"); CloseModal(); }, false);
            later.name = "Close coupon"; // not claimed yet: Mr. Bao offers it again on the next visit
            if (!claimed)
            {
                string label = couponSel < 0 ? "Pick one first" : "Claim " + giftName + "!";
                float bw = label.Length * 26 * .52f + 88;
                var claim = Btn(holder, label, couponSel < 0 ? "disabled" : "yellow", (cw - bw) / 2, ch - 34 - 68, bw, 68, 26, () =>
                {
                    if (couponSel < 0) return;
                    var id = CouponFabrics[couponSel].id;
                    if (!save.Data.ownedItems.Contains("fabric_" + id)) save.Data.ownedItems.Add("fabric_" + id);
                    SetFlag("coupon_done"); SetFlagValue("coupon_gift:", id); save.Save();
                    feel.Sound("sparkle"); ShowCoupon();
                }, false);
                claim.name = "Claim coupon";
                if (couponSel < 0) { var l2 = claim.GetComponentInChildren<Text>(); if (l2 != null) l2.color = Sub; }
                else if (!Tw.Instant) Tw.Pulse(claim.transform, .04f, 1.3f);
            }
            else
            {
                const string go = "Put it on in My Fabrics ›"; float bw = go.Length * 26 * .5f + 80;
                var put = Btn(holder, go, "yellow", (cw - bw) / 2, ch - 34 - 68, bw, 68, 26, () =>
                {
                    var gift = FlagValue("coupon_gift:"); CloseModal();
                    myFabricsCoach = gift; var f = Fabrics.All[Mathf.Max(0, Fabrics.IndexOf(gift))];
                    myFabricsTab = f.kind == "Texture" ? 1 : 0; Show(MyFabricsScreen);
                }, false);
                put.name = "Put it on";
                if (!Tw.Instant) Tw.Pulse(put.transform, .04f, 1.3f);
                DoneStamp(holder, cw - 60 - 150, 26, 150, "CLAIMED", -12);
            }
            if (!Tw.Instant && !claimed && couponSel < 0) Tw.ScaleFrom(holder, Vector3.one * .6f, .4f, Ease.OutBack);
        }

        // ================================================================== 21 · My Fabrics
        int myFabricsTab, myFabricsTry; string myFabricsCoach, myFabricsSelP, myFabricsSelT;
        static readonly string[] TryColors = { "#FF7A6B", "#2EC4B6", "#FFC93C", "#B48CF2", "#FF9AC1", "#6CC24A" };
        static readonly string[] PatternIds = { "plain", "polka", "stripes", "gingham", "flowers", "tartan", "stars", "hearts" };
        static readonly string[] TextureIds = { "smooth", "corduroy", "velvet", "denim", "knit", "quilted", "lace", "felt" };

        string EquippedPattern => FlagValue("equip_pattern:") ?? "plain";
        string EquippedTexture => FlagValue("equip_texture:") ?? "smooth";

        /// <summary>The fabric new patches start with on the sewing table: the equipped pattern, else the equipped texture.
        /// (The table paints one fabric per patch, so pattern and texture are not combined on the cloth yet.)</summary>
        int EquippedFabricIndex()
        {
            int p = Fabrics.IndexOf(EquippedPattern), t = Fabrics.IndexOf(EquippedTexture);
            if (p > 0 && Fabrics.Owned(save.Data, Fabrics.All[p])) return p;
            if (t > 0 && Fabrics.Owned(save.Data, Fabrics.All[t])) return t;
            return 0;
        }

        (string name, string desc, int price, bool owned, bool soon) FabricInfo(string id)
        {
            if (id == "plain") return ("Plain", "No pattern. Lets the thread colour shine.", 0, true, false);
            if (id == "smooth") return ("Smooth", "Plain cotton. Soft and simple.", 0, true, false);
            if (id == "hearts") return ("Hearts", "Coming soon to Mr. Bao’s shop.", -1, false, true);
            if (id == "felt") return ("Felt", "Coming soon to Mr. Bao’s shop.", -1, false, true);
            int i = Fabrics.IndexOf(id); if (i < 0) return (id, "", -1, false, true);
            var f = Fabrics.All[i]; return (f.name, f.desc, f.price, Fabrics.Owned(save.Data, f), false);
        }

        /// <summary>Thread colour with the chosen pattern and texture laid over it (preview cells and swatches), demo px.</summary>
        Image FabricLook(Transform p, string name, float x, float y, float w, float h, Color thread, string pattern, string texture, float r, float bw, bool faded = false)
        {
            var box = Pill(p, name, x, y, w, h, thread, faded ? Hex("#9C98B8") : Ink, r, bw);
            var fill = box.transform.Find("Fill").GetComponent<Image>(); fill.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            foreach (var id in new[] { texture, pattern })
            {
                if (id == null || id == "plain" || id == "smooth" || id == "hearts" || id == "felt") continue; // no art for "coming soon" ones
                if (GckArt.Load("Candy/patterns/" + id) == null) continue;
                var pat = GckArt.Image(fill.transform, "Candy/patterns/" + id, 0, 0, (w - 2 * bw) * K, (h - 2 * bw) * K); pat.type = Image.Type.Tiled; pat.raycastTarget = false;
                pat.pixelsPerUnitMultiplier = 2.2f; pat.color = new Color(1, 1, 1, id == texture ? .55f : .8f);
            }
            if (faded) foreach (var g in box.GetComponentsInChildren<Graphic>()) { var c = g.color; c.a *= .55f; g.color = c; }
            return box;
        }

        void DrawMyFabricsCandy()
        {
            CandyBackdrop("workshop_room", .28f);
            SubHeader("My Fabrics", "teal", false);
            // Coin pill with the yellow + (opens the coin shop).
            string coins = save.Data.coins.ToString();
            float ww = 4 + 8 + 34 + 8 + Mathf.Max(56, coins.Length * 24 * .58f) + 8 + 30 + 8 + 4;
            var wallet = Pill(page, "Wallet", 1280 - 22 - ww, 24, ww, 56, Ink, Cream);
            Pill(wallet.transform, "Coin", 8, (48 - 34) / 2f, 34, 34, Hex("#FFC93C"), Color.white, -1, 3);
            T(wallet.transform, coins, 8 + 34 + 8, 0, ww - 8 - 8 - 34 - 8 - 30 - 16, 48, 24, Cream);
            var plus = Pill(wallet.transform, "Get coins", ww - 8 - 8 - 30, 9, 30, 30, Hex("#FFC93C"), Cream, -1, 3);
            RoundRect(plus.transform, "Bar", 6, 10.5f, 12, 3, Ink); RoundRect(plus.transform, "Stem", 10.5f, 6, 3, 12, Ink);
            walletRt = wallet.rectTransform; walletAt = new Vector2((1280 - 22 - ww + 4 + 8 + 17) * K, (24 + 28) * K);
            Tap(wallet, OpenCoinShop);

            if (myFabricsSelP == null) myFabricsSelP = EquippedPattern;
            if (myFabricsSelT == null) myFabricsSelT = EquippedTexture;
            if (!string.IsNullOrEmpty(myFabricsCoach))
            {
                if (PatternIds.Contains(myFabricsCoach)) { myFabricsTab = 0; if (myFabricsSelP == EquippedPattern && EquippedPattern != myFabricsCoach) myFabricsSelP = myFabricsCoach; }
                else { myFabricsTab = 1; if (myFabricsSelT == EquippedTexture && EquippedTexture != myFabricsCoach) myFabricsSelT = myFabricsCoach; }
            }
            string selP = myFabricsSelP, selT = myFabricsSelT;
            string prevP = myFabricsTab == 0 ? selP : EquippedPattern, prevT = myFabricsTab == 1 ? selT : EquippedTexture;
            Color tryCol = Hex(TryColors[myFabricsTry % TryColors.Length]);

            // ---------------------------------------------------------- left: live preview
            var left = Box(page, "Candy/ui/panel_cream", 30, 104, 470, 592); left.name = "Patch look";
            T(left.transform, "Your patch look", 22, 18, 400, 30, 24, Ink);
            const float fw = 470 - 10 - 44;
            RoundRect(left.transform, "Preview drop", 22, 60 + 5, fw, 300, Ink, 22).raycastTarget = false;
            var frame = Pill(left.transform, "Preview", 22, 60, fw, 300, Hex("#4B47C4"), Ink, 22, 4);
            var grid = Patterned(frame, fw - 8, 292, "gingham", 26, new Color(1, 1, 1, .06f));
            var pieces = new Dictionary<(int, int), int> { { (0, 0), 0 }, { (1, 0), 0 }, { (2, 0), 0 }, { (0, 1), 0 }, { (3, 1), 1 }, { (4, 1), 1 }, { (5, 1), 1 }, { (4, 2), 1 }, { (1, 2), 2 }, { (2, 2), 2 }, { (1, 3), 2 }, { (2, 3), 2 }, { (3, 3), 3 }, { (3, 4), 3 }, { (4, 4), 3 } };
            float gx = (fw - 8 - 6 * 44) / 2, gyy = (292 - 5 * 44) / 2;
            for (int yy = 0; yy < 5; yy++)
                for (int xx = 0; xx < 6; xx++)
                {
                    if (!pieces.TryGetValue((xx, yy), out int k)) { Pill(frame.transform, "Empty cell", gx + xx * 44 + 1, gyy + yy * 44 + 1, 42, 42, Hex("#FFFBF2"), Hex("#D8C3A5"), 6, 2); continue; }
                    FabricLook(frame.transform, "Cell", gx + xx * 44 - 1, gyy + yy * 44 - 1, 46, 46, Hex(TryColors[(k + myFabricsTry) % 6]), prevP, prevT, 6, 3);
                }
            T(frame.transform, "Preview · thread colours change as you sew", fw - 8 - 12 - 300, 292 - 10 - 16, 300, 16, 12, Hex("#E4E0FF"), TextAnchor.MiddleRight, false);
            // PATTERN / TEXTURE slots (what is equipped now).
            float sw = (fw - 12) / 2;
            for (int s = 0; s < 2; s++)
            {
                int slot = s; string id = s == 0 ? EquippedPattern : EquippedTexture; var info = FabricInfo(id);
                float x = 22 + s * (sw + 12), y = 60 + 300 + 5 + 12;
                RoundRect(left.transform, "Slot drop", x, y + 4, sw, 76, Ink, 18).raycastTarget = false;
                var card = Pill(left.transform, s == 0 ? "Pattern slot" : "Texture slot", x, y, sw, 76, myFabricsTab == s ? Hex("#FFE8A3") : Color.white, Ink, 18, 4);
                FabricLook(card.transform, "Slot swatch", 10 - 4, (68 - 52) / 2f, 52, 52, tryCol, s == 0 ? id : null, s == 1 ? id : null, 14, 4);
                T(card.transform, s == 0 ? "PATTERN" : "TEXTURE", 72, 12, sw - 84, 14, 11, Sub, TextAnchor.MiddleLeft, false);
                T(card.transform, info.name, 72, 30, sw - 84, 24, 18, Ink);
                Tap(card, () => { if (myFabricsTab != slot) { myFabricsTab = slot; feel.Sound("tick"); Show(MyFabricsScreen); } });
            }
            // Try-on colours.
            float ty = 60 + 300 + 5 + 12 + 76 + 4 + 16;
            T(left.transform, "Try on", 22, ty + 6, 70, 24, 13, BodyInk, TextAnchor.MiddleLeft, false);
            for (int c = 0; c < TryColors.Length; c++)
            {
                int ci = c; float x = 22 + 74 + c * 46;
                if (c == myFabricsTry) RoundRect(left.transform, "Try ring", x - 6, ty - 6, 48, 48, Hex("#FFC93C")).raycastTarget = false;
                var dot = Pill(left.transform, "Try colour " + (c + 1), x, ty, 36, 36, Hex(TryColors[c]), Ink, -1, 4);
                Tap(dot, () => { myFabricsTry = ci; feel.Sound("tick", 1.1f, .6f); Show(MyFabricsScreen); });
            }

            // ---------------------------------------------------------- right: the fabric wardrobe
            var right = Box(page, "Candy/ui/panel_cream", 528, 104, 728, 592); right.name = "Fabric wardrobe";
            string[] tabs = { "Patterns", "Textures" }; float tx = 22;
            for (int i = 0; i < 2; i++)
            {
                int tab = i; float tw = tabs[i].Length * 20 * .56f + 48 + 8;
                var b = Btn(right.transform, tabs[i], i == myFabricsTab ? "teal" : "white", tx, 18, tw, 50, 20, () => { if (myFabricsTab != tab) { myFabricsTab = tab; feel.Sound("tick"); Show(MyFabricsScreen); } }, i == myFabricsTab);
                b.name = "Tab " + tabs[i]; tx += tw + 10;
            }
            var ids = myFabricsTab == 0 ? PatternIds : TextureIds;
            string selId = myFabricsTab == 0 ? selP : selT, onId = myFabricsTab == 0 ? EquippedPattern : EquippedTexture;
            T(right.transform, ids.Count(i => FabricInfo(i).owned) + " / " + ids.Length + " owned", 728 - 10 - 22 - 200, 30, 200, 24, 16, Sub, TextAnchor.MiddleRight);
            string gift = FlagValue("coupon_gift:");
            float gcw = (728 - 10 - 44 - 42) / 4f;
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i]; var info = FabricInfo(id); bool on = id == onId, sel = id == selId;
                float x = 22 + (i % 4) * (gcw + 14), y = 86 + (i / 4) * (138 + 14);
                if (sel) RoundRect(right.transform, "Selected", x - 6, y - 6, gcw + 12, 138 + 12, Hex("#FFC93C"), 26).raycastTarget = false;
                RoundRect(right.transform, "Card drop", x, y + 4, gcw, 138, info.owned ? Ink : Hex("#9C98B8"), 20).raycastTarget = false;
                var card = Pill(right.transform, "Fabric " + id, x, y, gcw, 138, sel ? Hex("#FFE8A3") : info.owned ? Color.white : Hex("#F1EEF8"), info.owned ? Ink : Hex("#9C98B8"), 20, 4);
                FabricLook(card.transform, "Swatch", (gcw - 8 - 76) / 2, 10, 76, 76, tryCol, myFabricsTab == 0 ? id : null, myFabricsTab == 1 ? id : null, 14, 4, !info.owned);
                T(card.transform, info.name, 4, 92, gcw - 16, 20, 15, info.owned ? Ink : Sub, TextAnchor.MiddleCenter);
                if (!info.owned)
                {
                    string pr = info.soon ? "Soon" : info.price + " ¢"; float pw = pr.Length * 13 * .6f + 34;
                    var lockChip = Pill(card.transform, "Price", (gcw - 8 - pw) / 2, 40, pw, 22, Ink, Ink, -1, 0);
                    Pic(lockChip.transform, "Candy/items/lock", 6, 2, 16, 18);
                    T(lockChip.transform, pr, 24, 0, pw - 28, 22, 13, Cream, TextAnchor.MiddleLeft);
                }
                if (id == gift && !on) Badge(card.transform, "NEW · GIFT", -10, -12, -6, Hex("#FF4D6D"));
                if (on) Badge(card.transform, "ON ✓", gcw - 8 - 56 + 10, -12, 6, Hex("#2EC4B6"));
                Tap(card, () =>
                {
                    if (myFabricsTab == 0) myFabricsSelP = id; else myFabricsSelT = id;
                    feel.Sound("tick"); Show(MyFabricsScreen);
                });
            }
            // Selected fabric: swatch, name, description, Equip / Equipped / Get it.
            Fill(right.transform, "Dashes", 22, 592 - 10 - 22 - 70 - 16, 728 - 10 - 44, 3, Hex("#F4B9A6"));
            var si = FabricInfo(selId); float by = 592 - 10 - 22 - 70;
            FabricLook(right.transform, "Selected swatch", 22, by, 70, 70, tryCol, myFabricsTab == 0 ? selId : null, myFabricsTab == 1 ? selId : null, 14, 4, !si.owned);
            T(right.transform, si.name, 22 + 70 + 16, by + 4, 360, 30, 24, Ink);
            T(right.transform, si.desc, 22 + 70 + 16, by + 36, 360, 36, 14, BodyInk, TextAnchor.UpperLeft, false);
            float bx = 728 - 10 - 22;
            if (si.owned && selId != onId)
            {
                var eq = Btn(right.transform, "Equip", "yellow", bx - 150, by + 5, 150, 60, 24, () =>
                {
                    if (myFabricsTab == 0) SetFlagValue("equip_pattern:", selId); else SetFlagValue("equip_texture:", selId);
                    bool coachDone = myFabricsCoach == selId; save.Save(); feel.Sound("sparkle");
                    if (coachDone) { myFabricsCoach = null; SetFlagValue("coupon_gift:", null); save.Save(); Show(MyFabricsScreen); LookingSharp(selId); }
                    else Show(MyFabricsScreen);
                }, false);
                eq.name = "Equip";
                if (myFabricsCoach == selId && !Tw.Instant) Tw.Pulse(eq.transform, .06f, 1f);
            }
            else if (si.owned) { var e2 = Btn(right.transform, "Equipped ✓", "teal", bx - 200, by + 5, 200, 60, 22, () => { }, false); e2.name = "Equipped"; }
            else if (!si.soon) Btn(right.transform, "Get it · " + si.price + " coins", "coral", bx - 230, by + 5, 230, 60, 20, () => Show(8), false).name = "Get it";

            // Coach (after the welcome coupon): Mr. Bao points at the gift and the Equip button.
            if (!string.IsNullOrEmpty(myFabricsCoach))
            {
                var gi = FabricInfo(myFabricsCoach);
                string title = selId == myFabricsCoach ? "Now tap Equip!" : "Pick your " + gi.name;
                // Fabrics.dc.html coach: dim everything but the target (the gift's card, then the Equip button) with a dashed
                // yellow ring; the dim lets taps through (pointer-events: none on the board). The bubble is placed by the
                // shared helper: 30 px from the edges, 20 px clear of the ring, crossing as little framed UI as possible.
                var target = page.GetComponentsInChildren<RectTransform>().FirstOrDefault(n => n.name == (selId == myFabricsCoach ? "Equip" : "Fabric " + myFabricsCoach));
                var dimLayer = U.Rect(page, "Coach dim", 0, 0, 1600, 900);
                Rect? ring = null;
                var shade = new Color(30 / 255f, 27 / 255f, 75 / 255f, .55f);
                if (target != null)
                {
                    var tr = CandyDraw.StageRect(page, target); tr = new Rect(tr.x - 8, tr.y - 8, tr.width + 16, tr.height + 16);
                    void Part(float x, float y, float w, float h) { if (w > 0 && h > 0) U.Panel(dimLayer, "Shade", x, y, w, h, shade, false).raycastTarget = false; }
                    Part(0, 0, 1600, tr.yMin); Part(0, tr.yMax, 1600, 900 - tr.yMax); Part(0, tr.yMin, tr.xMin, tr.height); Part(tr.xMax, tr.yMin, 1600 - tr.xMax, tr.height);
                    DashedRect(dimLayer, "Spot outline", tr.x / K - 6, tr.y / K - 6, tr.width / K + 12, tr.height / K + 12, 22, 4, Hex("#FFE14D"), 12, 8);
                    ring = new Rect(tr.x - 10, tr.y - 10, tr.width + 20, tr.height + 20);
                }
                else Debug.LogWarning("[Coach] My Fabrics: target for \"" + title + "\" not found; showing the tip without a dim.");
                const float contentH = 82, portrait = 88;
                float cbh = Mathf.Max(contentH, portrait) + 2 * (6.25f + 15) + 6.25f, cw = 600, cbest = float.MaxValue; Vector2 cat = Vector2.zero;
                var cobs = CandyDraw.Obstacles(page, dimLayer);
                foreach (float tryW in new[] { 600f, 520f, 460f })
                {
                    var p = CandyDraw.PlaceBubble(new Vector2(tryW, cbh), ring, cobs, out float score);
                    if (score < cbest - 1) { cbest = score; cat = p; cw = tryW; }
                    if (score <= 0) break;
                }
                var L = CandyDraw.FaceBubble(dimLayer, "Coach", cat.x, cat.y, cw, contentH, "Candy/stickers/avatar_bao", portrait);
                L.face.name = "Bao face";
                float ctw = L.textW - 120; // room for Skip on the right
                var ct = GameUi.Heading(L.bubble.transform, title, L.textX, L.textY - 2, ctw, 32, 25); ct.text = title; ct.alignment = TextAnchor.MiddleLeft;
                ct.resizeTextForBestFit = true; ct.resizeTextMinSize = 18; ct.resizeTextMaxSize = ct.fontSize; ct.verticalOverflow = VerticalWrapMode.Truncate;
                var cbody = U.Label(L.bubble.transform, "Your new " + gi.name + " is right here. Look at the preview on the left, then put it on!", L.textX, L.textY + 32, ctw, 50, 18, Ink, TextAnchor.UpperLeft);
                cbody.fontStyle = FontStyle.Bold; cbody.resizeTextForBestFit = true; cbody.resizeTextMinSize = 13; cbody.resizeTextMaxSize = 18; cbody.verticalOverflow = VerticalWrapMode.Truncate;
                foreach (var g in dimLayer.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                // Skip (the only tappable part of the coach): ends the tip; the gift stays owned.
                float inset = 6.25f + 15;
                var cskip = GameUi.Button(L.bubble.transform, "Skip", cw - inset - 110, L.height - inset - 48, 110, 48, () =>
                {
                    feel.Sound("back"); Debug.Log("[Coach] My Fabrics tip skipped.");
                    myFabricsCoach = null; SetFlagValue("coupon_gift:", null); save.Save(); Show(MyFabricsScreen);
                }, feel, false, 18);
                cskip.name = "Skip coach";
                L.bubble.raycastTarget = false;
            }
        }

        void Badge(Transform p, string text, float x, float y, float rot, Color bg)
        {
            float w = text.Length * 13 * .6f + 24;
            var holder = R(p, "Badge " + text, x, y, w, 27, rot);
            RoundRect(holder, "Badge drop", 0, 3, w, 24, Ink).raycastTarget = false;
            var pill = Pill(holder, "Badge", 0, 0, w, 24, bg, Ink, -1, 3);
            T(pill.transform, text, 0, -1, w - 6, 18, 13, Color.white, TextAnchor.MiddleCenter);
            foreach (var g in holder.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        /// <summary>"Looking sharp!" after equipping the coupon gift: Stay here / Try it in an order.</summary>
        void LookingSharp(string id)
        {
            var m = OpenPopup("Looking sharp", null, .55f);
            const float w = 520, h = 330;
            var panel = CandyPanel(m, "Sharp", (1280 - w) / 2, (720 - h) / 2, w, h);
            Outlined(panel.transform, "Looking sharp!", 0, 20, w - 10, 44, 36, Hex("#2EC4B6"), 7);
            FabricLook(panel.transform, "Look", (w - 10 - 110) / 2, 72, 110, 110, Hex(TryColors[myFabricsTry % 6]), PatternIds.Contains(id) ? id : EquippedPattern, TextureIds.Contains(id) ? id : EquippedTexture, 22, 4);
            T(panel.transform, "Every patch you sew now wears <b>" + FabricInfo(id).name + "</b>.", 20, 192, w - 50, 26, 16, Ink, TextAnchor.MiddleCenter, false).supportRichText = true;
            T(panel.transform, "Change your look here any time.", 20, 218, w - 50, 20, 14, Sub, TextAnchor.MiddleCenter, false);
            float rx = (w - 10 - 160 - 12 - 250) / 2;
            Btn(panel.transform, "Stay here", "white", rx, 252, 160, 56, 20, CloseModal, false);
            Btn(panel.transform, "Try it in an order ›", "yellow", rx + 172, 252, 250, 56, 22, () => { CloseModal(); Show(12); }, false);
            if (!Tw.Instant) Tw.ScaleFrom(panel.transform, Vector3.one * .6f, .35f, Ease.OutBack);
        }
    }
}
