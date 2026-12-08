using UnityEngine;
using UnityEngine.UI;
using U = MemoryShop.Presentation.UIFactory;

namespace MemoryShop.Presentation
{
    /// <summary>Boot flow: loading screen (a spool winds up the progress thread) → title screen → workshop.
    /// The workshop is already built underneath, so leaving the title is instant.</summary>
    public sealed partial class GckGameApp
    {
        RectTransform intro;
        static readonly string[] Tips =
        {
            // Loading.dc.html tips (shown as "Tip: …").
            "Tip: Thread colours are free, so paint with all of them!",
            "Tip: Turned or flipped shapes still count.",
            "Tip: Stuck? A Hint needle shows one right patch.",
            "Tip: Letters from friends often hide little gifts.",
        };

        void PlayIntro()
        {
            if (intro != null) Destroy(intro.gameObject);
            intro = U.Rect(root, "Intro", 0, 0, 1600, 900);
            intro.SetAsLastSibling();
            intro.gameObject.AddComponent<CanvasGroup>();
            var bg = U.Panel(intro, "Loading backdrop", 0, 0, 1600, 900, GameUi.Night, false); bg.raycastTarget = true;
            var room = GckArt.Image(intro, "Candy/bg/workshop_room", 0, 0, 1600, 900); room.name = "Loading room";
            var logo = GckArt.Image(intro, "Brand/logo", 470, 36, 660, 289, true); logo.name = "Loading logo";
            if (!Tw.Instant) Tw.ScaleFrom(logo.transform, Vector3.one * .85f, .6f, Ease.OutBack);
            // Granny knits in her chair while the thread winds up.
            var granny = GckArt.Image(intro, "Candy/poses/granny_knit", 625, 330, 350, 350, true); granny.name = "Loading granny";
            granny.rectTransform.pivot = new Vector2(.5f, 0); granny.rectTransform.anchoredPosition = new Vector2(800, -680);
            if (!Tw.Instant)
            {
                void Knit() { if (granny == null) return; Tw.Run(granny.rectTransform, Tw.ChRotate, 1.6f, Ease.Linear, k => granny.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * 2) * 2.2f), Knit); }
                Knit();
            }

            // Progress: a coral thread winds along the cream track while a teal spool rolls at its tip.
            const float tx = 480, ty = 712, tw = 640, th = 40;
            GameUi.Sliced(intro, "Candy/ui/bar_track", tx, ty, tw, th, 11).name = "Loading track";
            var fill = GameUi.Sliced(intro, "Candy/ui/bar_fill", tx, ty, th, th, 11); fill.name = "Loading thread"; fill.color = GameUi.Terracotta;
            var spool = GckArt.Image(intro, "Candy/items/spool", tx - 32, ty - 14, 68, 68, true); spool.name = "Loading spool";
            var percent = GameUi.OnColor(GameUi.Heading(intro, "Threading the needle… 0%", tx, ty + 46, tw, 40, 24));
            var tipCard = GameUi.Sliced(intro, "Candy/ui/card_cream", 400, 806, 800, 66, 40); tipCard.name = "Tip card";
            var tip = U.Label(tipCard.transform, Tips[Random.Range(0, Tips.Length)], 20, 4, 760, 52, 21, GameUi.Ink, TextAnchor.MiddleCenter);
            tip.fontStyle = FontStyle.Bold;

            // Warm up the textures the next screens need while the thread winds.
            string[] warm = { "Candy/bg/title_clean", "Candy/ui/panel_cream", "Candy/ui/btn_yellow", "Candy/ui/btn_cream", "Candy/poses/mai_proud", "Candy/poses/granny_point", "Candy/poses/bao_toss" };
            foreach (var w in warm) GckArt.Load(w);

            float duration = Tw.Instant ? 0 : 2.2f;
            Tw.Run(fill, Tw.ChValue, Mathf.Max(.01f, duration), Ease.OutCubic, k =>
            {
                float w = Mathf.Lerp(th, tw, k);
                fill.rectTransform.sizeDelta = new Vector2(w, th); fill.rectTransform.anchoredPosition = new Vector2(tx + w / 2, -(ty + th / 2));
                spool.rectTransform.anchoredPosition = new Vector2(tx + w - 6, spool.rectTransform.anchoredPosition.y);
                spool.rectTransform.localRotation = Quaternion.Euler(0, 0, -k * 720);
                percent.text = "Threading the needle… " + Mathf.RoundToInt(k * 100) + "%";
            }, () => { if (intro != null) ShowTitle(); });
        }

        void ShowTitle()
        {
            if (intro == null) return;
            for (int i = intro.childCount - 1; i >= 0; i--) Destroy(intro.GetChild(i).gameObject);
            var room = GckArt.Image(intro, "Candy/bg/title_clean", 0, 0, 1600, 900); room.name = "Title room"; room.raycastTarget = true;
            var logo = GckArt.Image(intro, "Brand/logo", 530, 4, 540, 236, true); logo.name = "Title logo"; // kept above Mai's head and raised hand
            if (!Tw.Instant) { Tw.ScaleFrom(logo.transform, Vector3.one * .7f, .7f, Ease.OutBack); feel.Sound("sparkle", .9f, .7f); }
            BuildStartButton();
            var version = U.Label(intro, "Demo build v1.0", 1300, 856, 280, 32, 18, Color.white, TextAnchor.MiddleRight);
            GameUi.Outlined(version, 2);
            var hit = U.Panel(intro, "Start game", 0, 0, 1600, 900, new Color(0, 0, 0, 0), false); hit.raycastTarget = true;
            var b = hit.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { feel.Sound("page", 1.1f, .8f); LeaveIntro(); });
        }

        // Start button geometry (design px). Demo: 440 × 88 at bottom 34, centred → × 1.25.
        const float StartW = 470, StartH = 112, StartX = (1600 - StartW) / 2, StartY = 752;
        static readonly Vector2 StartCentre = new Vector2(800, StartY + StartH / 2 - 8);
        RectTransform startHolder;

        /// <summary>Stadium (pill) outline through design-px points, centred on c.</summary>
        static System.Collections.Generic.List<Vector2> Stadium(Vector2 c, float w, float h, int perArc = 28)
        {
            var pts = new System.Collections.Generic.List<Vector2>();
            float r = h / 2, half = w / 2 - r;
            for (int i = 0; i <= perArc; i++) { float a = -Mathf.PI / 2 + Mathf.PI * i / perArc; pts.Add(new Vector2(c.x + half + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r)); }
            for (int i = 0; i <= perArc; i++) { float a = Mathf.PI / 2 + Mathf.PI * i / perArc; pts.Add(new Vector2(c.x - half + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r)); }
            pts.Add(pts[0]);
            return pts;
        }

        /// <summary>
        /// Chunky sunflower pill (Title.dc.html .start): it sways and swells, a shine sweeps across it, a stitched
        /// line runs round it, a needle keeps poking it and a ring pulses out behind it, so it reads as "press me".
        /// </summary>
        void BuildStartButton()
        {
            // Pulse ring behind the button (CSS @keyframes ring: scale .9 → 1.25, opacity .8 → 0, 1.8 s).
            var ringHolder = U.Rect(intro, "Start ring", StartCentre.x - 800, StartCentre.y - 450, 1600, 900);
            var ring = ThreadPath.Create(ringHolder, "Ring", Stadium(new Vector2(800, 450), 575, 135), 6.25f, GameUi.Honey);
            var holder = startHolder = U.Rect(intro, "Tap to start", StartX, StartY, StartW, StartH);
            var plate = GameUi.Sliced(holder, "Candy/ui/btn_yellow", 0, 0, StartW, StartH, 70); plate.name = "Start plate"; plate.raycastTarget = false;
            // Running stitches just inside the rim, marching like a sewing machine (CSS stroke-dasharray 14 14, animated).
            var stitchHolder = U.Rect(holder, "Stitches", StartW / 2 - 800, (StartH - 22) / 2 - 450, 1600, 900);
            var stitches = ThreadPath.Create(stitchHolder, "Stitch line", Stadium(new Vector2(800, 450), StartW - 40, StartH - 46), 3.5f, new Color(GameUi.Ink.r, GameUi.Ink.g, GameUi.Ink.b, .35f), 17, 17);
            var clip = U.Rect(holder, "Shimmer clip", 26, 10, StartW - 52, StartH - 32); clip.gameObject.AddComponent<RectMask2D>();
            var shine = U.Panel(clip, "Shimmer", -120, -20, 60, StartH + 20, new Color(1, 1, 1, .55f), false); shine.raycastTarget = false;
            CandyDraw.SoftEdge(shine);
            shine.rectTransform.localRotation = Quaternion.Euler(0, 0, -20);
            var play = GckArt.Image(holder, "Candy/icons/play_ink", 52, 24, 52, 52, true); play.name = "Start play"; play.raycastTarget = false;
            var label = GameUi.Heading(holder, "TAP TO START", 110, 6, StartW - 150, StartH - 30, 40);
            label.horizontalOverflow = HorizontalWrapMode.Overflow; label.raycastTarget = false; label.text = "TAP TO START";
            var needle = GckArt.Image(holder, "Candy/icons/needle_ink", StartW - 76, -6, 52, 52, true); needle.name = "Poking needle"; needle.raycastTarget = false;
            if (Tw.Instant) { ring.gameObject.SetActive(false); return; }

            Tw.ScaleFrom(holder, Vector3.one * .6f, .5f, Ease.OutBack, .5f);
            // bob: rotate -1.5° ↔ 1.5° and scale 1 ↔ 1.06, ease-in-out, 1.8 s
            void Bob()
            {
                if (holder == null) return;
                Tw.Run(holder, Tw.ChRotate, 1.8f, Ease.Linear, k =>
                {
                    float v = (1 - Mathf.Cos(k * Mathf.PI * 2)) / 2;
                    holder.localRotation = Quaternion.Euler(0, 0, 1.5f - 3 * v); // Unity z is counter-clockwise: CSS -1.5° → +1.5
                    if (!Tw.IsRunning(holder, Tw.ChScale)) holder.localScale = Vector3.one * (1 + .06f * v);
                }, Bob);
            }
            Tw.Delay(holder, 1f, Bob);
            void Ring()
            {
                if (ringHolder == null) return;
                Tw.Run(ringHolder, Tw.ChScale, 1.8f, Ease.OutQuad, k =>
                {
                    ringHolder.localScale = Vector3.one * Mathf.Lerp(.9f, 1.25f, k);
                    ring.color = new Color(GameUi.Honey.r, GameUi.Honey.g, GameUi.Honey.b, .8f * (1 - k));
                }, Ring);
            }
            ring.color = new Color(1, 1, 1, 0);
            Tw.Delay(ringHolder, 1f, Ring);
            void March() { if (stitches == null) return; Tw.Run(stitches, Tw.ChValue, 1f, Ease.Linear, k => { stitches.phase = 34 * (1 - k); stitches.SetVerticesDirty(); }, March); }
            March();
            var nrt = needle.rectTransform; var nHome = nrt.anchoredPosition;
            nrt.localRotation = Quaternion.Euler(0, 0, 10);
            void Poke() { if (nrt == null) return; Tw.Run(nrt, Tw.ChMove, .9f, Ease.Linear, k => { float v = (1 - Mathf.Cos(k * Mathf.PI * 2)) / 2; nrt.anchoredPosition = nHome + new Vector2(-7.5f * v, -10 * v); }, Poke); }
            Poke();
            void Sweep()
            {
                if (shine == null) return;
                var rt = shine.rectTransform;
                Tw.Run(rt, Tw.ChMove, 1.1f, Ease.InOutSine, k => rt.anchoredPosition = new Vector2(Mathf.Lerp(-80, StartW + 40, k), rt.anchoredPosition.y),
                    () => Tw.Delay(rt, 1.5f, Sweep));
            }
            Tw.Delay(shine, 1.2f, Sweep);
        }

        /// <summary>
        /// Leaving the title: anticipation squash on the button, then a quilt-patch wipe that grows out of the button
        /// (cause → effect), lifts in the same wave, and the workshop builds up region by region (see Transitions).
        /// </summary>
        void LeaveIntro()
        {
            if (intro == null) return;
            var go = intro; intro = null;
            var group = go.GetComponent<CanvasGroup>(); group.blocksRaycasts = true; // nothing underneath reacts mid-wipe
            System.Action welcome = () =>
            {
                // First launch (no progress, story not seen): the Intro story (Intro.dc.html) plays, then Level 1.
                if (NeedsStory) { Tw.Delay(page, .3f, () => { if (screen == 4 && NeedsStory && modal == null) ShowStory(false); }); return; }
                if (!save.Data.welcomed) Tw.Delay(page, .4f, () => { if (screen == 4 && !save.Data.welcomed) { save.Data.welcomed = true; save.Save(); TalkToCharacter(1); } });
            };
            if (Tw.Instant || feel.ReducedMotion)
            {
                Tw.Fade(group, 0, Tw.Instant ? 0.01f : .35f, Ease.OutQuad, () => { if (go != null) Destroy(go.gameObject); });
                welcome(); return;
            }
            // 1. Anticipation (~100 ms): the button squashes down under the finger, gathering energy...
            var layer = go.parent;
            if (startHolder != null)
            {
                var h = startHolder; Tw.Kill(h);
                var squashed = new Vector3(1.1f, .84f, 1);
                Tw.Run(h, Tw.ChScale, MotionSpec.Tap, Ease.Linear, k => h.localScale = Vector3.LerpUnclamped(Vector3.one, squashed, Tw.Evaluate(Ease.OutQuad, k)),
                    // ...then springs back up past its size (stretch + follow-through) as the quilt bursts out of it.
                    () => { if (h != null) Tw.Run(h, Tw.ChScale, .3f, Ease.Linear, k => h.localScale = Vector3.LerpUnclamped(squashed, Vector3.one, Tw.Evaluate(Ease.OutElastic, k))); });
            }
            feel.Vibrate(FeelService.Buzz.Light);
            // 2. Cause → effect: the quilt spreads out from the button that was pressed, covering the title.
            // 3. Under the quilt the title is removed; the workshop is already built underneath (no fake loading wait).
            // 4. The quilt lifts in the same wave and the workshop's content arrives group by group, MEND last.
            Tw.Delay(go, MotionSpec.Tap, () =>
            {
                if (go == null) return;
                activeWipe = QuiltWipe(layer, StartCentre, true, 1,
                    () => { if (go != null) Destroy(go.gameObject); },
                    () => { navDir = 1; keepNames.Clear(); if (page != null) PlayEntrance(page, 1, false, true); welcome(); });
            });
            feel.Sound("click", .9f, .8f);
        }

        /// <summary>Used by tools and tests that drive the game directly.</summary>
        void SkipIntro() { if (intro != null) { Destroy(intro.gameObject); intro = null; } }
    }
}
