using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using U = MemoryShop.Presentation.UIFactory;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// Screen transitions, built on the motion lectures (Thiết kế UI động 1 + 2):
    ///
    /// 1. Same-place moves (hub ↔ menus, menu ↔ menu): "old content leaves → background → new content arrives in
    ///    groups" (part 2 slide 19). The background stays put or cross-fades; only the content moves, so the player
    ///    never loses their place (visual continuity, part 1 slides 44-45). Elements both screens share (wallet,
    ///    profile plaque, back button) do not move at all.
    /// 2. Big scene changes (workshop ↔ quilt map ↔ sewing table, title → workshop): a quilt-patch wipe. Patches of
    ///    fabric sew themselves over the screen in a wave and lift off again: a game-specific symbol instead of a
    ///    generic fade (part 2 slides 12-14, 36), with no fake loading wait (part 1 slide 27).
    ///
    /// New content enters as region groups in a fixed order: header from the top, side items from their side,
    /// main content in the direction of travel (forward = from the right, back = from the left: part 2 slide 39),
    /// footer from the bottom, and the one focal button last with a bounce (part 2 slides 32-35). Nothing ever blocks
    /// input once the new screen is visible (part 1 slides 29-30).
    /// </summary>
    public sealed partial class GckGameApp
    {
        static readonly HashSet<string> SharedChrome = new HashSet<string> { "Wallet", "Profile plaque", "Back", "Open settings", "Status" };
        static readonly HashSet<string> FocalNames = new HashSet<string> { "Main action holder", "Play order", "Start mending", "Next order", "Let's sew!", "Sew with it" };

        bool wipeNext, wipeCovering, wipeHidden, entranceQueued;
        RectTransform activeWipe;   // the quilt while it is on screen: new pages are slipped in underneath it
        CanvasGroup wipeFresh;      // the page waiting (invisible) under the closing quilt
        float navDir = 1;
        readonly HashSet<string> keepNames = new HashSet<string>();

        // ------------------------------------------------------------------ page swap

        /// <summary>Called by ClearPage with the old page and the freshly made (empty) new one.</summary>
        void SwapPages(RectTransform old, RectTransform fresh, CanvasGroup freshGroup, bool fade)
        {
            keepNames.Clear();
            if (activeWipe != null) fresh.SetSiblingIndex(activeWipe.GetSiblingIndex());
            if (activeWipe != null && wipeHidden)
            {
                // The quilt is still closing over an earlier screen: this one waits underneath as well.
                if (old != null) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
                freshGroup.alpha = 0; freshGroup.blocksRaycasts = false; wipeFresh = freshGroup;
                return;
            }
            bool motion = fade && old != null && !Tw.Instant && !feel.ReducedMotion;
            if (old == null) { if (fade) feel.Fade(freshGroup); return; }
            if (!motion) { old.gameObject.SetActive(false); Destroy(old.gameObject); if (fade) feel.Fade(freshGroup); return; }
            if (wipeNext)
            {
                // Old screen stays until the quilt covers it; the new one waits underneath, invisible.
                Retire(old);
                freshGroup.alpha = 0; freshGroup.blocksRaycasts = false; wipeFresh = freshGroup;
                wipeCovering = wipeHidden = true; entranceQueued = false;
                activeWipe = QuiltWipe(root, new Vector2(800, 450), false, navDir,
                    () =>
                    {
                        wipeHidden = false;
                        if (old != null) Destroy(old.gameObject);
                        if (wipeFresh != null) { wipeFresh.alpha = 1; wipeFresh.blocksRaycasts = true; }
                        wipeFresh = null;
                    },
                    () =>
                    {
                        wipeCovering = false;
                        if (entranceQueued && page != null) PlayEntrance(page, navDir, false, screen != 2 && screen != 17);
                        entranceQueued = false;
                    });
                return;
            }
            // Same place: remember what both screens share, then let the old content leave.
            foreach (Transform t in old) if (SharedChrome.Contains(t.name)) keepNames.Add(t.name + "@" + Vector2Int.RoundToInt(((RectTransform)t).anchoredPosition));
            ExitPage(old, navDir);
        }

        /// <summary>The leaving screen keeps drawing but no longer answers to anything (input, lookups by name, the puzzle loop).</summary>
        static void Retire(RectTransform old)
        {
            foreach (var t in old.GetComponentsInChildren<Transform>(true)) t.name = "~" + t.name;
            var g = old.GetComponent<CanvasGroup>(); if (g == null) g = old.gameObject.AddComponent<CanvasGroup>();
            g.interactable = false; g.blocksRaycasts = false;
            foreach (var view in old.GetComponentsInChildren<PuzzleView>(true)) view.enabled = false;
        }

        /// <summary>"Before" half of the transition: content drifts out against the direction of travel and fades
        /// (quick ease-in), while the old background cross-fades into the new one underneath.</summary>
        void ExitPage(RectTransform old, float dir)
        {
            var kids = new List<RectTransform>();
            foreach (Transform t in old) if (t is RectTransform r && t.gameObject.activeSelf) kids.Add(r);
            Retire(old);
            if (activeWipe != null) old.SetSiblingIndex(activeWipe.GetSiblingIndex()); else old.SetAsLastSibling();
            foreach (var c in kids)
            {
                string bare = c.name.TrimStart('~');
                if (SharedChrome.Contains(bare) && keepNames.Contains(bare + "@" + Vector2Int.RoundToInt(c.anchoredPosition))) { c.gameObject.SetActive(false); continue; }
                var g = c.GetComponent<CanvasGroup>(); if (g == null) g = c.gameObject.AddComponent<CanvasGroup>();
                if (IsBackdrop(c, bare))
                {
                    Tw.Run(c, Tw.ChValue, MotionSpec.Fade, Ease.Linear, k => g.alpha = 1 - Tw.Evaluate(Ease.OutQuad, k));
                    continue;
                }
                var from = c.anchoredPosition; var to = from - new Vector2(dir * MotionSpec.Drift * .8f, 0);
                Tw.Run(c, Tw.ChValue, MotionSpec.Exit, Ease.Linear, k =>
                {
                    float e = Tw.Evaluate(MotionSpec.ExitEase, k);
                    c.anchoredPosition = Vector2.LerpUnclamped(from, to, e); g.alpha = 1 - e;
                });
            }
            Tw.Delay(old, MotionSpec.Fade + .02f, () => { if (old != null) Destroy(old.gameObject); });
        }

        // ------------------------------------------------------------------ entrance choreography

        void AnimateMenuEntrance()
        {
            if (Tw.Instant || feel.ReducedMotion || page == null) return;
            if (wipeCovering) { entranceQueued = true; return; } // plays when the quilt lifts
            PlayEntrance(page, navDir, true, screen != 2 && screen != 17); // the sewing table keeps its own cell pop-in
        }

        bool IsBackdrop(RectTransform c, string name)
        {
            if (Backdrops.Contains(name)) return true;
            var r = c.rect;
            return r.width >= 1500 && r.height >= 800 && (c.GetComponent<Image>() != null || c.GetComponent<RawImage>() != null);
        }

        static bool FullSize(RectTransform c) => c.rect.width >= 1500 && c.rect.height >= 800;

        /// <summary>"After" half: the background is already there; content arrives region by region, focal button last.</summary>
        void PlayEntrance(RectTransform pg, float dir, bool fadeBackdrop, bool deep)
        {
            if (pg == null || Tw.Instant) return;
            var items = new List<RectTransform>();
            var decor = new List<RectTransform>();
            Collect(pg, items, decor, fadeBackdrop, deep, 0);

            // Sort items into regions by where they sit on the 1600 × 900 stage.
            var header = new List<RectTransform>(); var left = new List<RectTransform>(); var right = new List<RectTransform>();
            var content = new List<RectTransform>(); var footer = new List<RectTransform>(); var focal = new List<RectTransform>();
            foreach (var c in items)
            {
                if (FocalNames.Contains(c.name)) { focal.Add(c); continue; }
                var p = StagePoint(pg, c);
                if (p.y < 170) header.Add(c);
                else if (p.y > 745) footer.Add(c);
                else if (p.x < 380) left.Add(c);
                else if (p.x > 1220) right.Add(c);
                else content.Add(c);
            }
            // Focal buttons that live inside a card get their own accent after the card has landed.
            foreach (var c in items)
                foreach (var b in c.GetComponentsInChildren<Button>())
                    if (FocalNames.Contains(b.name) && b.transform != c && !focal.Contains((RectTransform)b.transform)) focal.Add((RectTransform)b.transform);

            const float H = 0f, Side = .06f, Main = .10f, Foot = .16f;
            float end = 0;
            foreach (var c in decor) end = Mathf.Max(end, Enter(c, Vector2.zero, 1, Main, MotionSpec.Fade, MotionSpec.EnterEase));
            for (int i = 0; i < header.Count; i++) end = Mathf.Max(end, Enter(header[i], new Vector2(0, MotionSpec.EdgeDrift), 1, H + i * MotionSpec.Stagger * .5f, MotionSpec.Enter, MotionSpec.EnterEase));
            for (int i = 0; i < left.Count; i++) end = Mathf.Max(end, Enter(left[i], new Vector2(-MotionSpec.EdgeDrift * 1.4f, 0), 1, Side + i * MotionSpec.Stagger, MotionSpec.Enter, MotionSpec.EnterEase));
            for (int i = 0; i < right.Count; i++) end = Mathf.Max(end, Enter(right[i], new Vector2(MotionSpec.EdgeDrift * 1.4f, 0), 1, Side + i * MotionSpec.Stagger, MotionSpec.Enter, MotionSpec.EnterEase));
            for (int i = 0; i < content.Count; i++) end = Mathf.Max(end, Enter(content[i], new Vector2(dir * MotionSpec.Drift, 0), MotionSpec.ContentScale, Main + Mathf.Min(i * MotionSpec.Stagger, .14f), MotionSpec.Enter, MotionSpec.EnterEase));
            for (int i = 0; i < footer.Count; i++) end = Mathf.Max(end, Enter(footer[i], new Vector2(0, -MotionSpec.EdgeDrift), 1, Foot + i * MotionSpec.Stagger, MotionSpec.Enter, MotionSpec.EnterEase));
            // The thing to press next moves last and bounces: the last mover gets the most attention.
            float accentAt = Mathf.Min(Mathf.Max(end - .1f, .22f), .34f);
            foreach (var c in focal) Enter(c, Vector2.zero, MotionSpec.AccentScale, accentAt, MotionSpec.Accent, MotionSpec.AccentEase);
            if (items.Count > 0) feel.Sound("page", 1, .5f);
            if (focal.Count > 0) Tw.Delay(pg, accentAt + .05f, () => feel.Sound("pop", 1.2f, .45f));
        }

        void Collect(RectTransform container, List<RectTransform> items, List<RectTransform> decor, bool fadeBackdrop, bool deep, int depth)
        {
            var kids = new List<RectTransform>();
            foreach (Transform t in container) if (t is RectTransform r && t.gameObject.activeSelf) kids.Add(r);
            foreach (var c in kids)
            {
                if (keepNames.Contains(c.name + "@" + Vector2Int.RoundToInt(c.anchoredPosition))) continue; // shared chrome stays still
                if (c.name == "Motion group" || Tw.IsRunning(c, Tw.ChScale)) continue; // already has its own pop-in
                if (IsBackdrop(c, c.name)) { if (fadeBackdrop && depth == 0) decor.Add(c); continue; }
                if (FullSize(c))
                {
                    bool container2 = c.GetComponent<Graphic>() == null;
                    if (container2 && deep && depth < 2) Collect(c, items, decor, fadeBackdrop, deep, depth + 1);
                    else if (!container2) decor.Add(c); // full-screen drawing (thread paths, sparkles): just fade in
                    continue;
                }
                items.Add(c);
            }
        }

        /// <summary>Where the centre of c sits on the stage, in design px from the top-left.</summary>
        static Vector2 StagePoint(RectTransform stage, RectTransform c)
        {
            var lp = stage.InverseTransformPoint(c.TransformPoint(c.rect.center));
            var r = stage.rect;
            return new Vector2(lp.x - r.xMin, r.yMax - lp.y);
        }

        /// <summary>
        /// Moves c in from an offset/scale/alpha to where it was built. The motion is done on a temporary wrapper the
        /// size of c's parent, so c's own position stays free for hover, sway and hop effects; the wrapper is removed
        /// when the entrance ends. Returns the time it finishes.
        /// </summary>
        static float Enter(RectTransform c, Vector2 offset, float fromScale, float delay, float duration, Ease ease)
        {
            if (c == null) return 0;
            var parent = c.parent as RectTransform; if (parent == null) return 0;
            var w = new GameObject("Motion group", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            w.SetParent(parent, false);
            w.SetSiblingIndex(c.GetSiblingIndex());
            var lp = parent.InverseTransformPoint(c.TransformPoint(c.rect.center)); var pr = parent.rect;
            w.anchorMin = Vector2.zero; w.anchorMax = Vector2.one;
            w.pivot = new Vector2(pr.width > 0 ? (lp.x - pr.xMin) / pr.width : .5f, pr.height > 0 ? (lp.y - pr.yMin) / pr.height : .5f);
            w.sizeDelta = Vector2.zero; w.anchoredPosition = Vector2.zero; w.localScale = Vector3.one;
            var ap = c.anchoredPosition;
            c.SetParent(w, false); c.anchoredPosition = ap;
            var g = w.GetComponent<CanvasGroup>();
            g.alpha = 0; w.anchoredPosition = offset; w.localScale = Vector3.one * fromScale;
            Tw.Run(w, Tw.ChValue, duration, Ease.Linear, k =>
            {
                float e = Tw.Evaluate(ease, k);
                w.anchoredPosition = Vector2.LerpUnclamped(offset, Vector2.zero, e);
                w.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, 1, e);
                g.alpha = Mathf.Clamp01(k * 2.5f);
            }, () => Unwrap(w, c), delay);
            return delay + duration;
        }

        static void Unwrap(RectTransform w, RectTransform c)
        {
            if (w == null) return;
            if (c != null && c.parent == w)
            {
                var ap = c.anchoredPosition;
                c.SetParent(w.parent, false); c.SetSiblingIndex(w.GetSiblingIndex()); c.anchoredPosition = ap;
            }
            Destroy(w.gameObject);
        }

        // ------------------------------------------------------------------ quilt wipe

        static readonly string[] PatchColors = { "#FF7A6B", "#2EC4B6", "#FFC93C", "#B59CF5", "#FF4D6D", "#7BD389" };
        static readonly string[] PatchPatterns = { "polka", "stripes", "gingham" };

        /// <summary>
        /// Fabric patches sew themselves over the screen in a wave (each lands with a little overshoot and untwists:
        /// follow-through), hold for a beat, then lift off in the same wave with a small pull-back first (anticipation).
        /// radial: the wave spreads from origin (design px) — used when a tap starts it, so cause and effect line up.
        /// Otherwise it sweeps diagonally in the direction of travel. Input is blocked only while the screen is covered.
        /// </summary>
        RectTransform QuiltWipe(Transform layer, Vector2 origin, bool radial, float dir, Action covered, Action reveal)
        {
            var w = U.Rect(layer, "Quilt wipe", 0, 0, 1600, 900); w.SetAsLastSibling();
            var cg = w.gameObject.AddComponent<CanvasGroup>();
            var blocker = U.Panel(w, "Wipe blocker", 0, 0, 1600, 900, new Color(0, 0, 0, 0), false); blocker.raycastTarget = true;
            const int cols = 8, rows = 5; const float cw = 200, ch = 180, pad = 3;
            var cream = new Color(1, .97f, .89f, .9f);
            var patches = new List<(RectTransform rt, float t, float spin)>();
            float maxD = 1;
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++)
                maxD = Mathf.Max(maxD, Vector2.Distance(new Vector2(c * cw + cw / 2, r * ch + ch / 2), origin));
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    float x = c * cw - pad, y = r * ch - pad, pw = cw + 2 * pad, ph = ch + 2 * pad;
                    var holder = U.Rect(w, "Patch", x, y, pw, ph);
                    ColorUtility.TryParseHtmlString(PatchColors[(c * 2 + r * 3) % PatchColors.Length], out var face);
                    var cloth = CandyDraw.Pill(holder, "Cloth", 0, 0, pw, ph, face, CandyDraw.Ink, 22, 4); cloth.raycastTarget = false;
                    var pat = GckArt.Image(holder, "Candy/patterns/" + PatchPatterns[(c + r * 2) % PatchPatterns.Length], 10, 10, pw - 20, ph - 20);
                    pat.type = Image.Type.Tiled; pat.pixelsPerUnitMultiplier = 2f; pat.color = new Color(1, 1, 1, .26f); pat.raycastTarget = false;
                    ThreadPath.Create(holder, "Stitch", RoundedRectPath(16, 16, pw - 32, ph - 32, 12), 3, cream, 11, 8);
                    float t = radial
                        ? Vector2.Distance(new Vector2(c * cw + cw / 2, r * ch + ch / 2), origin) / maxD
                        : ((dir >= 0 ? c : cols - 1 - c) / (cols - 1f)) * .75f + (r / (rows - 1f)) * .25f;
                    float spin = UnityEngine.Random.Range(-14f, 14f);
                    holder.localScale = Vector3.zero; holder.localRotation = Quaternion.Euler(0, 0, spin);
                    patches.Add((holder, t, spin));
                }
            feel.Sound("page", .9f, .7f);
            // Cover: patches land in a wave.
            foreach (var (rt, t, spin) in patches)
            {
                var h = rt; float s = spin;
                Tw.Run(h, Tw.ChScale, MotionSpec.WipeIn, Ease.Linear, k =>
                {
                    float e = Tw.Evaluate(MotionSpec.AccentEase, k);
                    h.localScale = Vector3.one * e; h.localRotation = Quaternion.Euler(0, 0, s * (1 - e));
                }, null, t * MotionSpec.WipeSpread);
            }
            float coveredAt = MotionSpec.WipeSpread + MotionSpec.WipeIn + .02f;
            Tw.Delay(w, coveredAt, () =>
            {
                try { covered?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
                // Hold for a beat, then lift off in the same direction: the eye follows one continuous wave.
                Tw.Delay(w, .06f, () =>
                {
                    cg.blocksRaycasts = false; blocker.raycastTarget = false; // the new screen answers straight away
                    feel.Sound("pop", 1.15f, .45f);
                    try { reveal?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
                    foreach (var (rt, t, spin) in patches)
                    {
                        var h = rt; float s = -spin * .6f;
                        Tw.Run(h, Tw.ChScale, MotionSpec.WipeOut, Ease.Linear, k =>
                        {
                            float e = Tw.Evaluate(MotionSpec.LiftEase, k);
                            h.localScale = Vector3.one * Mathf.Max(0, 1 - e); h.localRotation = Quaternion.Euler(0, 0, s * e);
                        }, null, t * MotionSpec.WipeSpread);
                    }
                    Tw.Delay(w, MotionSpec.WipeSpread + MotionSpec.WipeOut + .03f, () => { if (w != null) Destroy(w.gameObject); });
                });
            });
            return w;
        }

        /// <summary>Rounded-rectangle outline as a closed point list (design px, parent's top-left origin).</summary>
        static List<Vector2> RoundedRectPath(float x, float y, float w, float h, float r, int perCorner = 6)
        {
            var pts = new List<Vector2>();
            var corners = new[] { new Vector2(x + w - r, y + r), new Vector2(x + w - r, y + h - r), new Vector2(x + r, y + h - r), new Vector2(x + r, y + r) };
            float[] start = { -90, 0, 90, 180 };
            for (int c = 0; c < 4; c++)
                for (int i = 0; i <= perCorner; i++)
                {
                    float a = (start[c] + 90f * i / perCorner) * Mathf.Deg2Rad;
                    pts.Add(corners[c] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            pts.Add(pts[0]);
            return pts;
        }
    }
}
