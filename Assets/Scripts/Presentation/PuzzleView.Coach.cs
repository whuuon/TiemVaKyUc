using System;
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
    /// New-player lessons on the sewing table (design v3 phase 2: Journey / Tutorial / Lesson2 / FillLesson boards).
    /// Granny is the only teacher: a dark spotlight with a cut-out and a yellow dashed outline, an animated hand and a
    /// bubble with step pips (title, at most two lines, a hint line). One new idea per level, skippable, replayable from
    /// How to Sew. The lessons run on the real level boards (the design boards use their own small demo boards).
    /// Tools unlock per level: L1 Needle, L2 Unpick + Undo, L3 Fill. Later levels only get gentle nudges.
    /// All positions are design px (1600 × 900, top-left).
    /// </summary>
    public sealed partial class PuzzleView
    {
        /// <summary>Should this level's lesson run (new player, or a replay asked for in How to Sew)?</summary>
        public static Func<int, bool> LessonDue = _ => false;
        /// <summary>The lesson was finished or skipped.</summary>
        public static Action<int> LessonDone = _ => { };
        /// <summary>Highest finished level id (tools stay unlocked for players past a lesson).</summary>
        public static Func<int> MaxCompleted = () => 999;
        /// <summary>Leave the sewing table for the workshop (the Fill lesson's finale card).</summary>
        public static Action LessonExit = () => { };
        /// <summary>False while the table is only shown behind another screen (Pause): no lesson then, and any running
        /// coach is removed (it restarts from step 1 when the table is shown for real again).</summary>
        public static Func<bool> CoachAllowed = () => true;

        sealed class CoachStep
        {
            public string title, text, hint; public bool tap, final;
            /// <summary>free: the dim does not block anything (open play: the player may do whatever fixes the cloth).</summary>
            public bool free;
            public Func<Rect?> spot; public Func<bool> done; public Action enter;
            public Func<List<Vector2>> hand; public bool handTap, handFaded;
            /// <summary>Cells the player should use now: the spotlight follows exactly these squares (bare ones glow).</summary>
            public Func<List<Vector2Int>> cells;
            /// <summary>A concrete example (ordered drag path) drawn as a dashed ghost with the hand dragging along it.</summary>
            public Func<List<Vector2Int>> example;
            /// <summary>Other controls usable in this step (spool shelf, tools, Undo): not dimmed, clickable.</summary>
            public Func<List<Rect>> extra;
            /// <summary>Sewing step: the hint names the thread in the needle and the number of squares to drag across.</summary>
            public bool sew;
        }

        readonly List<Text> toolLabels = new List<Text>();
        List<CoachStep> coachSteps; int coachIndex = -1; RectTransform coachLayer; bool lessonOn, finaleShown, coachThreadPicked;
        Rect? lastSpot; string lastHint;
        int mistakes; bool nudgeTipShown, fillGlowed; float lastInput;
        RectTransform toolGlow;
        bool toolsForced;      // Skip / end of a lesson: every tool is shown, whatever the level
        float stepSince;       // watchdog: when the current step started

        bool UndoAllowed => toolsForced || level.id >= 2 || MaxCompleted() >= 1;
        bool UnpickAllowed => UndoAllowed;
        bool FillAllowed => toolsForced || level.id >= 3 || MaxCompleted() >= 2;

        // ------------------------------------------------------------------ setup / hooks
        void CoachSetup()
        {
            lastInput = Time.unscaledTime;
            ApplyToolGates();
            if (!session.Won && level.id >= 1 && level.id <= 3 && CoachAllowed() && LessonDue(level.id)) StartLesson();
        }

        /// <summary>Removes the coach without marking the lesson done (screen hidden behind Pause, app reset…).</summary>
        void AbortLesson(string why)
        {
            if (!lessonOn && coachLayer == null) return;
            Debug.Log("[Coach] level " + level.id + " lesson stopped (" + why + "); it starts again from step 1 next time.");
            lessonOn = false; coachSteps = null; coachIndex = -1;
            if (coachLayer != null) Destroy(coachLayer.gameObject); coachLayer = null;
            ClearToolGlow();
        }

        /// <summary>Hide tools the player has not met yet (only new players: anyone past the lesson keeps them all).</summary>
        void ApplyToolGates()
        {
            ShowTool(Tool.Unpick, UnpickAllowed);
            ShowTool(Tool.Fill, FillAllowed);
            if (undoButton != null) undoButton.gameObject.SetActive(UndoAllowed);
        }
        void ShowTool(Tool t, bool on)
        {
            int i = (int)t;
            if (i < toolButtons.Count && toolButtons[i] != null) toolButtons[i].gameObject.SetActive(on);
            if (i < toolLabels.Count && toolLabels[i] != null) toolLabels[i].gameObject.SetActive(on);
        }

        void CoachMistake() { mistakes++; }
        void CoachStrokeEnded()
        {
            if (!lessonOn || coachIndex < 0 || coachSteps == null) return;
            var st = coachSteps[coachIndex];
            if (st.title.StartsWith("Sew your first", StringComparison.Ordinal) && !st.done()) SetMessage("Keep holding and drag across all the glowing squares!", false);
        }

        // ------------------------------------------------------------------ geometry (design px)
        Rect BoardRect => new Rect(gx, gy, level.width * cell, level.height * cell);
        Rect CellsRect(IEnumerable<Vector2Int> cells)
        {
            var list = cells.ToList(); if (list.Count == 0) return BoardRect;
            var rs = list.Select(CellRect).ToList();
            float x0 = rs.Min(r => r.xMin), y0 = rs.Min(r => r.yMin), x1 = rs.Max(r => r.xMax), y1 = rs.Max(r => r.yMax);
            return new Rect(x0, y0, x1 - x0, y1 - y0);
        }
        Rect OrderRect => orderCard != null ? new Rect(30 * K, 218 * K - 14 * K, orderCard.sizeDelta.x, orderCard.sizeDelta.y + 14 * K) : new Rect(30, 260, 320, 300);
        static Rect ToolRect(Tool t) => new Rect(1276 + (int)t * 102, 400, 86, 86);
        static readonly Rect UndoRect = new Rect(1270, 540, 200, 72), CheckRect = new Rect(1280, 282, 280, 72);
        List<Vector2> Centres(IEnumerable<Vector2Int> cells) => cells.Select(c => CellRect(c).center).ToList();
        bool Painted(Vector2Int c) => session.PaintMap().ContainsKey(c);
        bool Covered { get { var r = session.Validate(); return r.filled >= r.total; } }
        bool PlacedExact(List<Vector2Int> cells)
        {
            int i = session.PieceAt(cells[0]); if (i < 0) return false;
            var p = session.State.pieces[i].cells; return p.Count == cells.Count && cells.All(p.Contains);
        }
        string CardShape => level.bank.Count > 0 ? ShapeName(DemoEngine.Normalize(level.bank[0])) : "patch";

        /// <summary>A bare gap that is exactly one shape on the order card (the Fill tool's moment), else null.</summary>
        List<Vector2Int> FindGap(bool onlyLast = false)
        {
            var map = session.PaintMap();
            var bare = level.board.Where(c => !map.ContainsKey(c)).ToList();
            if (bare.Count == 0) return null;
            var cards = new HashSet<string>(level.bank.Select(DemoEngine.Canonical));
            var seen = new HashSet<Vector2Int>();
            foreach (var c in bare)
            {
                if (seen.Contains(c)) continue;
                var region = session.RegionAt(c); foreach (var r in region) seen.Add(r);
                if (onlyLast && region.Count != bare.Count) continue;
                if (region.Count > 0 && cards.Contains(DemoEngine.Canonical(region))) return region;
            }
            return null;
        }

        // ------------------------------------------------------------------ lessons
        CoachStep Step(string title, string text, bool tap, string hint, Func<Rect?> spot, Func<bool> done = null) =>
            new CoachStep { title = title, text = text, tap = tap, hint = hint, spot = spot, done = done };

        // ------------------------------------------------------------------ what the player should touch now
        /// <summary>A sewing step: the spotlight follows <paramref name="target"/> (the squares to sew), a dashed ghost
        /// shows <paramref name="example"/> with the hand dragging along it, and the spools + usable tools stay lit.</summary>
        void SewAlong(CoachStep st, Func<List<Vector2Int>> target, Func<List<Vector2Int>> example, bool allTools)
        {
            st.sew = true; st.cells = target; st.example = example;
            st.extra = () => SewingKit(allTools);
            st.hand = () => { var ex = CurrentExample(); return ex != null && ex.Count > 0 ? Centres(ex) : null; };
            st.handTap = false; st.handFaded = false;
        }

        /// <summary>Spool shelf + the tools the player has right now (Needle always; Undo / Unpick / Fill when unlocked).</summary>
        List<Rect> SewingKit(bool allTools)
        {
            var list = new List<Rect> { ShelfRect }; list.AddRange(ToolAreas(Tool.Needle));
            if (!allTools) return list;
            if (UnpickAllowed) list.AddRange(ToolAreas(Tool.Unpick));
            if (FillAllowed) list.AddRange(ToolAreas(Tool.Fill));
            if (UndoAllowed) list.Add(new Rect(UndoRect.x - 4, UndoRect.y - 4, UndoRect.width + 8, UndoRect.height + 12));
            return list;
        }
        /// <summary>A tool button and its label underneath.</summary>
        static Rect ToolArea(Tool t) { var r = ToolRect(t); return new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 44); }
        /// <summary>Tight cut-outs for a tool: the round button and its name tag (no box of background around them).</summary>
        static IEnumerable<Rect> ToolAreas(Tool t)
        {
            var r = ToolRect(t);
            yield return new Rect(r.x + 4, r.y - 2, r.width - 8, r.height + 4);
            yield return new Rect(r.x - 2, r.y + 4, r.width + 4, r.height - 8);
            yield return new Rect(r.x - 4, r.yMax + 3, r.width + 8, 30);
        }

        /// <summary>Desktop / editor with a mouse (right-click unpick is mentioned only there; phones keep the Unpick tool).</summary>
        static bool MouseInput => Input.mousePresent && !Application.isMobilePlatform;

        List<Vector2Int> BareCells() => level.board.Where(c => !Painted(c)).ToList();

        // The example is recomputed only when the cloth changes (not every frame).
        string exampleKey; List<Vector2Int> exampleCells;
        List<Vector2Int> CurrentExample()
        {
            if (coachSteps == null || coachIndex < 0 || coachIndex >= coachSteps.Count) return null;
            var st = coachSteps[coachIndex]; if (st.example == null) return null;
            string key = coachIndex + "|" + PaintKey();
            if (key != exampleKey) { exampleKey = key; try { exampleCells = OrderedPath(st.example()); } catch { exampleCells = null; } }
            return exampleCells;
        }
        string PaintKey() => string.Join(";", session.PaintMap().Keys.OrderBy(c => c.x).ThenBy(c => c.y).Select(DemoEngine.Key));

        /// <summary>
        /// One valid placement of a card shape on the bare cloth, by the real puzzle rules: a still-bare piece of the
        /// level's solution if there is one, else the solver's answer from the current cloth (correct patches kept),
        /// else any orientation of a card shape that fits the bare squares without crossing a wall.
        /// <paramref name="keepLastGap"/>: lesson 3 saves the last gap for Fill, so it is not offered as the example.
        /// </summary>
        List<Vector2Int> ExampleFit(bool keepLastGap)
        {
            var bare = new HashSet<Vector2Int>(BareCells());
            if (bare.Count == 0) return null;
            bool Ok(List<Vector2Int> p) => p != null && p.Count > 0 && p.All(bare.Contains) && !(keepLastGap && p.Count == bare.Count);
            foreach (var p in level.solution) if (Ok(p)) return p;
            try
            {
                var cards = new HashSet<string>(level.bank.Select(DemoEngine.Canonical));
                var st = session.State.Copy();
                st.pieces.RemoveAll(p => !cards.Contains(DemoEngine.Canonical(p.cells)) || DemoEngine.Components(p.cells).Count != 1);
                var sol = DemoEngine.Solve(level, st, 20000);
                if (sol != null && sol.solution != null) foreach (var p in sol.solution) if (Ok(p)) return p;
            }
            catch { }
            foreach (var template in level.bank)
            {
                var s = DemoEngine.Normalize(template);
                for (int r = 0; r < 4; r++, s = DemoEngine.Rotate(s))
                    foreach (var variant in new[] { s, DemoEngine.Flip(s) })
                        foreach (var at in bare)
                        {
                            var cells = DemoEngine.Anchored(variant, at);
                            if (!Ok(cells)) continue;
                            var set = new HashSet<Vector2Int>(cells);
                            if (level.walls.Any(w => set.Contains(w.a) && set.Contains(w.b))) continue;
                            return cells;
                        }
            }
            return null;
        }

        /// <summary>The cells in drag order: one stroke from an end, through the middle, to the other end.</summary>
        static List<Vector2Int> OrderedPath(List<Vector2Int> cells)
        {
            if (cells == null || cells.Count < 2) return cells;
            var set = new HashSet<Vector2Int>(cells);
            int Degree(Vector2Int c) => Sides.Count(d => set.Contains(c + d));
            List<Vector2Int> best = null;
            void Walk(List<Vector2Int> path)
            {
                if (best != null) return;
                if (path.Count == cells.Count) { best = new List<Vector2Int>(path); return; }
                foreach (var d in Sides)
                {
                    var n = path[path.Count - 1] + d;
                    if (!set.Contains(n) || path.Contains(n)) continue;
                    path.Add(n); Walk(path); path.RemoveAt(path.Count - 1);
                }
            }
            foreach (var start in cells.OrderBy(Degree).ThenBy(c => c.y).ThenBy(c => c.x)) { Walk(new List<Vector2Int> { start }); if (best != null) return best; }
            return cells.OrderBy(c => c.y).ThenBy(c => c.x).ToList(); // branching shapes (Tee, Cross): reading order
        }

        /// <summary>The card row of the lesson's shape pops once when a sewing step starts.</summary>
        void PulseShapeRows()
        {
            if (Tw.Instant) return;
            foreach (var row in shapeRows)
            {
                if (row.mini != null) Tw.Punch(row.mini, .35f, .5f);
                if (row.label != null) Tw.Punch(row.label, .25f, .5f);
            }
        }

        void StartLesson()
        {
            lessonOn = true; coachSteps = new List<CoachStep>();
            string shape = CardShape;
            if (level.id == 1)
            {
                var first = level.solution[0];
                coachSteps.Add(Step("Welcome to the shop, dear!", "Grandpa’s picnic blanket has a worn spot. The cream squares are bare cloth we need to cover.", true, "Tap anywhere to continue", () => BoardRect));
                coachSteps.Add(Step("This is my order card", "Every patch you sew must be a shape from this card. Today it’s just the " + shape + ".", true, "Tap anywhere to continue", () => OrderRect));
                var pick = Step("Pick a thread", "Tap any spool you like. Every colour is free!", false, "Tap a thread spool", () => ShelfRect, () => coachThreadPicked);
                pick.enter = () => coachThreadPicked = false; pick.hand = () => new List<Vector2> { new Vector2(ShelfRect.center.x, ShelfRect.y + 60) }; pick.handTap = true;
                coachSteps.Add(pick);
                var sew = Step("Sew your first " + shape, "Hold and drag across these " + first.Count + " squares in one go. That makes one " + shape + "!", false, "Drag across the glowing squares", () => CellsRect(first), () => PlacedExact(first));
                SewAlong(sew, () => first, () => first, false); coachSteps.Add(sew);
                coachSteps.Add(Step("A fresh thread!", "After every stroke your thread changes colour by itself, so two patches never stick together.", true, "Tap anywhere to continue", () => ShelfRect));
                var turn = Step("Your turn!", "Cover the rest of the cloth with " + shape + "s. The dotted outline shows one that fits!", false, "Drag across the bare squares", () => BoardRect, () => Covered || session.Won);
                SewAlong(turn, BareCells, () => ExampleFit(false), true); turn.free = true;
                coachSteps.Add(turn);
            }
            else if (level.id == 2)
            {
                var a = level.solution[0]; var demo = level.solution[level.solution.Count - 1];
                var pair = demo.Take(2).ToList(); var dot = demo.Skip(2).ToList();
                coachSteps.Add(Step("Shapes can turn", "Only the " + shape + " today. You can turn or flip it any way you like!", true, "Tap anywhere to continue", () => OrderRect));
                var sew = Step("Sew a " + shape, "Drag over these " + a.Count + " squares in one go. A " + shape + " can face any way!", false, "Drag across the glowing squares", () => CellsRect(a), () => PlacedExact(a));
                SewAlong(sew, () => a, () => a, false); coachSteps.Add(sew);
                var oops = Step("Oops! Watch this…", "These little patches aren’t on my card. When you Show Granny, wrong patches wobble with stripes.", true, "Tap anywhere to continue", () => CellsRect(demo));
                oops.enter = () =>
                {
                    // Granny plays the mistake: a 2-square patch and a 1-square patch (two strokes, so Undo has something to take back).
                    if (pair.Count > 0) PaintPiece(pair);
                    if (dot.Count > 0) PaintPiece(dot);
                    Check();
                };
                coachSteps.Add(oops);
                var undo = Step("Undo takes it back", "Undo removes your last stroke. Tap it!", false, "Tap Undo", () => UndoRect, () => dot.Count == 0 || !dot.Any(Painted));
                undo.hand = () => new List<Vector2> { UndoRect.center }; undo.handTap = true; coachSteps.Add(undo);
                var unpick = Step("Unpick snips squares", "Pick Unpick, then tap each stripy square to snip it away.", false, "Tap Unpick",
                    () => tool == Tool.Unpick ? CellsRect(pair) : ToolRect(Tool.Unpick), () => !pair.Any(Painted));
                unpick.cells = () => tool == Tool.Unpick ? pair.Where(Painted).ToList() : null;
                // With a mouse the stripy squares stay reachable too: a right click unpicks the whole patch.
                unpick.extra = () => MouseInput && tool != Tool.Unpick ? pair.Where(Painted).Select(CellRect).ToList() : null;
                unpick.hand = () => tool == Tool.Unpick ? Centres(pair.Where(Painted).Take(1)) : new List<Vector2> { ToolRect(Tool.Unpick).center };
                unpick.handTap = true; coachSteps.Add(unpick);
                var finish = Step("Now finish with " + shape + "s", "Cover all the bare cloth with " + shape + "s. The dotted outline shows one that fits!", false, "Drag across the bare squares", () => BoardRect, () => Covered || session.Won);
                SewAlong(finish, BareCells, () => ExampleFit(false), true); finish.free = true; coachSteps.Add(finish);
            }
            else
            {
                List<Vector2Int> gap = null;
                coachSteps.Add(Step("Fill the gaps", "Sew patches as usual. When a bare gap is exactly a shape from my card, I’ll show you a trick!", true, "Tap anywhere to continue", () => BoardRect));
                var sew = Step("Sew the curtain", "Cover the cloth with " + shape + "s, but leave the last gap for me! The dotted outline shows one that fits.", false, "Sew patches with the Needle", () => BoardRect,
                    () => (gap = FindGap(true)) != null || session.Won);
                SewAlong(sew, BareCells, () => ExampleFit(true), true); sew.free = true; coachSteps.Add(sew);
                coachSteps.Add(Step("Almost done, dear!", "Look at this last bare gap. That’s exactly a " + shape + " from my card!", true, "Tap anywhere to continue", () => gap != null ? CellsRect(gap) : BoardRect));
                var meet = Step("Meet Fill!", "Fill covers a whole bare gap in one tap. Pick it from your tools.", false, "Tap the Fill tool", () => ToolRect(Tool.Fill), () => tool == Tool.Fill);
                meet.enter = () => GlowTool(Tool.Fill, true); meet.hand = () => new List<Vector2> { ToolRect(Tool.Fill).center }; meet.handTap = true; coachSteps.Add(meet);
                var tapGap = Step("Now tap the gap", "Tap any square inside the gap. Fill sews the whole " + shape + " at once!", false, "Tap one of the glowing squares", () => gap != null ? CellsRect(gap) : BoardRect, () => gap == null || gap.All(Painted) || session.Won);
                tapGap.cells = () => gap; tapGap.example = () => gap; tapGap.extra = () => { var k = new List<Rect> { ShelfRect }; k.AddRange(ToolAreas(Tool.Fill)); return k; };
                tapGap.hand = () => gap != null ? Centres(gap.Take(1)) : null; tapGap.handTap = true; coachSteps.Add(tapGap);
                coachSteps.Add(Step("One tap, one patch!", "Fill only helps when the gap is a shape on my card. If it isn’t, sew it with the Needle instead.", true, "Tap anywhere to continue", () => BoardRect));
            }
            var last = Step("All covered!", "No bare cloth left. Show it to me!", false, "Tap Show Granny!", () => celebrated ? CheckRect : CheckRect, () => false);
            last.final = true; last.free = true; last.hand = () => new List<Vector2> { CheckRect.center }; last.handTap = true;
            last.extra = () => { var k = SewingKit(true); k.Add(BoardRect); return k; }; // fixing a wrong patch is still possible
            // "All covered" can still hold a wrong patch: the step is free, so Undo / Unpick / repainting all work.
            coachSteps.Add(last);
            coachIndex = -1; Advance();
        }

        void Advance()
        {
            if (!lessonOn) return;
            coachIndex++;
            // Skip steps that are already done (e.g. the player covered everything early).
            while (coachIndex < coachSteps.Count - 1 && !coachSteps[coachIndex].tap && coachSteps[coachIndex].done != null && coachSteps[coachIndex].done() && coachSteps[coachIndex].enter == null) coachIndex++;
            if (coachIndex >= coachSteps.Count) { EndLesson(); return; }
            var st = coachSteps[coachIndex];
            stepSince = Time.unscaledTime;
            Debug.Log("[Coach] level " + level.id + " step " + (coachIndex + 1) + "/" + coachSteps.Count + ": " + st.title);
            host.Track("tutorial_step", st.title, coachIndex + 1);
            try { st.enter?.Invoke(); }
            catch (Exception e) { Debug.LogWarning("[Coach] step setup failed (" + e.Message + "); ending the lesson so the table stays playable."); EndLesson(true); return; }
            if (st.final && session.Won) { OnLessonWon(); return; }
            RenderStep();
            if (st.sew || st.title.StartsWith("Shapes can turn", StringComparison.Ordinal) || st.title.StartsWith("This is my order", StringComparison.Ordinal)) PulseShapeRows();
        }

        /// <summary>Ends the lesson (Skip, the last step, or the watchdog): marks it done and leaves a fully playable table.</summary>
        void EndLesson(bool skipped = false)
        {
            Debug.Log("[Coach] level " + level.id + " lesson " + (skipped ? "skipped" : "ended") + " at step " + (coachIndex + 1) + ".");
            host.Track(skipped ? "tutorial_skip" : "tutorial_complete", "", coachIndex + 1);
            lessonOn = false; coachSteps = null; coachIndex = -1;
            LessonDone(level.id);
            if (coachLayer != null) Destroy(coachLayer.gameObject); coachLayer = null;
            ClearToolGlow();
            if (skipped) { toolsForced = true; ApplyToolGates(); } // Skip: every tool is there, nothing left hidden
            if (message != null && !celebrated) SetMessage("Your turn! Cover every bare square with shapes from the card.", false);
        }

        /// <summary>
        /// Watchdog (every frame while a lesson runs): a step whose target is gone / off the stage, or a blocking act
        /// step nobody finished for 45 s, moves on by itself, so the dim can never trap the player.
        /// </summary>
        bool CoachStuck(CoachStep st, Rect? spot)
        {
            if (spot.HasValue)
            {
                var r = spot.Value;
                bool bad = float.IsNaN(r.x) || float.IsNaN(r.y) || r.width <= 1 || r.height <= 1 || r.xMax < 0 || r.yMax < 0 || r.xMin > 1600 || r.yMin > 900;
                if (bad) { Debug.LogWarning("[Coach] step \"" + st.title + "\": target is off the stage; moving on."); return true; }
            }
            if (!st.tap && !st.free && Time.unscaledTime - stepSince > 45f) { Debug.LogWarning("[Coach] step \"" + st.title + "\" waited 45 s; moving on."); return true; }
            return false;
        }

        /// <summary>Per frame (from Update): advance act steps, follow moving targets, and the later-level nudges.</summary>
        void CoachTick()
        {
            // The tutorial layer (dim + bubble + hand) always stays on top of everything the table adds later.
            // The table is hidden behind another screen (Pause sheet, result…): drop the lesson, never leave it on top.
            if ((lessonOn || coachLayer != null) && !CoachAllowed() && !finaleShown) { AbortLesson("table not on screen"); return; }
            if (coachLayer != null && coachLayer.GetSiblingIndex() != coachLayer.parent.childCount - 1) coachLayer.SetAsLastSibling();
            if (lessonOn)
            {
                if (celebrated && !finaleShown) { OnLessonWon(); return; }
                if (coachSteps == null || coachIndex < 0 || coachIndex >= coachSteps.Count || finaleShown) return;
                var st = coachSteps[coachIndex];
                bool done;
                try { done = !st.tap && st.done != null && st.done(); }
                catch (Exception e) { Debug.LogWarning("[Coach] step check failed (" + e.Message + "); ending the lesson."); EndLesson(true); return; }
                if (done) { Advance(); return; }
                Rect? spot;
                try { spot = st.spot?.Invoke(); } catch { spot = null; }
                if (CoachStuck(st, spot)) { if (st.final) EndLesson(true); else Advance(); return; }
                string hint = HintFor(st);
                // Re-draw when the target moves, the hint changes, or the cloth changed (new bare squares / new example);
                // never in the middle of a stroke.
                if (!stroking && (spot != lastSpot || hint != lastHint || CellsKey(st) != lastCellsKey)) RenderStep();
                else if (coachExample != null) { bool show = ExampleVisible(); if (coachExample.gameObject.activeSelf != show) coachExample.gameObject.SetActive(show); }
                return;
            }
            float idle = Time.unscaledTime - lastInput;
            // Later levels: Fill only glows after 20 s idle, when a gap is exactly a card shape.
            if (level.id > 3 && FillAllowed && !fillGlowed && idle > 20 && tool != Tool.Fill && !celebrated && FindGap() != null) { fillGlowed = true; GlowTool(Tool.Fill, false); }
            // Level 7+: no hand, just a tip after 2 mistakes or 20 s idle (once per order).
            if (level.id >= 7 && !nudgeTipShown && !celebrated && (mistakes >= 2 || idle > 20))
            {
                nudgeTipShown = true;
                ShowTipBubble(mistakes >= 2 ? "Patches keep going wrong? Undo or Unpick them, then try the shape another way round."
                    : host.HintUnlocked ? "Stuck? Tap HINT and I'll show you where a patch fits." : "Look at my order card: every patch must be one of those shapes.");
            }
        }

        string HintFor(CoachStep st)
        {
            if (st.title == "Unpick snips squares")
                return (tool == Tool.Unpick ? "Tap each stripy square" : st.hint) + (MouseInput ? ". Tip: right-click a patch to unpick it" : "");
            if (!st.sew) return st.hint;
            // One concrete action, and the thread that is in the needle right now.
            var ex = CurrentExample(); string thread = threadIndex >= 0 && threadIndex < Threads.Length ? Threads[threadIndex].name : "your";
            string what = ex != null && ex.Count > 0 ? "the " + ex.Count + " " + (st.free ? "dotted" : "glowing") + " squares" : "the bare squares";
            return "Using " + thread + " thread. Drag across " + what;
        }

        void OnLessonWon()
        {
            finaleShown = true; LessonDone(level.id); ClearToolGlow();
            host.Track("tutorial_complete", "", coachSteps != null ? coachSteps.Count : 0);
            if (level.id == 3) { ShowFillFinale(); return; }
            // Levels 1-2: point at "Hand it over" and let the normal result screen take over.
            coachSteps = new List<CoachStep> { new CoachStep { title = "Wonderful, dear!", text = "Every patch is just right. Hand it over to me!", hint = "Tap Hand it over", spot = () => CheckRect, final = true, free = true,
                hand = () => new List<Vector2> { CheckRect.center }, handTap = true } };
            coachIndex = 0; RenderStep();
            lessonOn = false; // the step stays on screen until the page closes; nothing more to track
        }

        // ------------------------------------------------------------------ drawing
        void RenderStep()
        {
            if (coachSteps == null || coachIndex < 0 || coachIndex >= coachSteps.Count) return;
            var st = coachSteps[coachIndex];
            if (coachLayer != null) Destroy(coachLayer.gameObject);
            coachLayer = U.Rect(page, "Coach", 0, 0, 1600, 900); coachLayer.SetAsLastSibling();
            if (message != null) message.text = ""; // Granny's bubble does the talking; no table message peeking out behind it
            Rect? spot; try { spot = st.spot?.Invoke(); } catch { spot = null; }
            lastSpot = spot; lastHint = HintFor(st);
            if (st.tap)
            {
                var catcher = U.Panel(coachLayer, "Tap to continue", 0, 0, 1600, 900, new Color(0, 0, 0, 0), false); catcher.raycastTarget = true;
                var b = catcher.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { if (Time.unscaledTime - stepSince < .25f) return; feel.Sound("tick", 1.1f, .6f); Advance(); }); // a fast double tap reads one bubble, not two
            }
            List<Vector2Int> cells = null; try { cells = st.cells?.Invoke(); } catch { cells = null; }
            if (cells != null && cells.Count == 0) cells = null;
            List<Rect> extra = null; try { extra = st.extra?.Invoke(); } catch { extra = null; }
            lastCellsKey = CellsKey(st);
            bool block = !st.tap && !st.free;
            Rect? focus = cells != null ? CellsRect(cells) : spot; // what the bubble keeps clear of
            if (cells != null || (extra != null && extra.Count > 0))
            {
                // Cut-outs: exactly the squares to use now (+ the spools / tools this step allows), all else dimmed.
                var holes = new List<Rect>();
                if (cells != null) holes.AddRange(cells.Select(CellRect)); else if (spot.HasValue) holes.Add(spot.Value);
                if (extra != null) holes.AddRange(extra);
                ShadeExcept(coachLayer, holes, block);
                if (cells != null) { CellOutline(coachLayer, cells); GlowCells(coachLayer, cells); }
                else if (spot.HasValue) { float o = 8; ThreadPath.Create(coachLayer, "Spot outline", RoundRectPoints(spot.Value.xMin - o, spot.Value.yMin - o, spot.Value.width + 2 * o, spot.Value.height + 2 * o, 16), 5, PHex("#FFE14D"), 14, 9); }
                if (extra != null && extra.Any(r => r.Overlaps(ShelfRect))) MarkCurrentSpool(coachLayer);
            }
            else if (spot.HasValue) Spotlight(coachLayer, spot.Value, block);
            // The example: a dashed ghost of one patch that fits, with the hand dragging along it (hidden while sewing).
            coachExample = null;
            var example = CurrentExample();
            if (example != null && example.Count > 0)
            {
                coachExample = U.Rect(coachLayer, "Coach example", 0, 0, 1600, 900);
                Ghost(coachExample, example);
                var h = BuildHand(coachExample, Centres(example), st.handTap && example.Count == 1 || st.title == "Now tap the gap");
                if (st.handFaded) h.GetComponent<CoachHand>().baseAlpha = .6f;
                coachExample.gameObject.SetActive(ExampleVisible());
            }
            else
            {
                var path = st.hand?.Invoke();
                if (path != null && path.Count > 0) { var h = BuildHand(coachLayer, path, st.handTap); if (st.handFaded) h.GetComponent<CoachHand>().baseAlpha = .6f; }
            }
            CoachBubble(coachLayer, st, coachSteps.Count, coachIndex, focus);
        }

        RectTransform coachExample; string lastCellsKey;
        /// <summary>Shown when the step starts and again after 4 s without input; hidden while the player is sewing.</summary>
        bool ExampleVisible() => !stroking && (lastInput < stepSince || Time.unscaledTime - lastInput > 4f);
        string CellsKey(CoachStep st)
        {
            if (st.cells == null && st.example == null) return "";
            List<Vector2Int> c = null; try { c = st.cells?.Invoke(); } catch { }
            var ex = CurrentExample();
            return (c == null ? "-" : string.Join(";", c.Select(DemoEngine.Key))) + "#" + (ex == null ? "-" : string.Join(";", ex.Select(DemoEngine.Key)));
        }

        static readonly Color ShadeColor = new Color(30 / 255f, 27 / 255f, 75 / 255f, .62f);

        /// <summary>Navy shade over everything except the union of <paramref name="holes"/> (band by band, so any
        /// shape of squares stays exactly lit). <paramref name="block"/>: the shade eats taps outside the holes.</summary>
        static void ShadeExcept(RectTransform layer, List<Rect> holes, bool block)
        {
            var rs = holes.Select(r => Rect.MinMaxRect(Mathf.Clamp(r.xMin, 0, 1600), Mathf.Clamp(r.yMin, 0, 900), Mathf.Clamp(r.xMax, 0, 1600), Mathf.Clamp(r.yMax, 0, 900)))
                          .Where(r => r.width > 0 && r.height > 0).ToList();
            var ys = new SortedSet<float> { 0, 900 };
            foreach (var r in rs) { ys.Add(r.yMin); ys.Add(r.yMax); }
            var yl = ys.ToList();
            for (int i = 0; i + 1 < yl.Count; i++)
            {
                float y0 = yl[i], y1 = yl[i + 1]; if (y1 - y0 < .01f) continue;
                var spans = rs.Where(r => r.yMin <= y0 + .01f && r.yMax >= y1 - .01f).Select(r => (r.xMin, r.xMax)).OrderBy(s => s.xMin).ToList();
                float x = 0;
                foreach (var (a, b) in spans) { if (a > x) Band(x, a); x = Mathf.Max(x, b); }
                if (x < 1600) Band(x, 1600);
                void Band(float x0, float x1) { var p = U.Panel(layer, "Shade", x0, y0, x1 - x0, y1 - y0, ShadeColor, false); p.raycastTarget = block; }
            }
        }

        /// <summary>Yellow outline that follows the outer edge of a set of squares (never a box around other cells).</summary>
        void CellOutline(RectTransform layer, List<Vector2Int> cells)
        {
            var set = new HashSet<Vector2Int>(cells); var gold = PHex("#FFE14D"); const float th = 6;
            var holder = U.Rect(layer, "Spot outline", 0, 0, 1600, 900);
            foreach (var c in cells)
            {
                var r = CellRect(c);
                foreach (var d in Sides)
                {
                    if (set.Contains(c + d)) continue;
                    Image im;
                    if (d == Vector2Int.right) im = U.Panel(holder, "Edge", r.xMax - th / 2, r.y - th / 2, th, r.height + th, gold, false);
                    else if (d == Vector2Int.left) im = U.Panel(holder, "Edge", r.x - th / 2, r.y - th / 2, th, r.height + th, gold, false);
                    else if (d == Vector2Int.up) im = U.Panel(holder, "Edge", r.x - th / 2, r.yMax - th / 2, r.width + th, th, gold, false);
                    else im = U.Panel(holder, "Edge", r.x - th / 2, r.y - th / 2, r.width + th, th, gold, false);
                    im.raycastTarget = false;
                }
            }
        }

        /// <summary>Bare squares of the target glow softly (pulsing while the step waits; steady under Gentle motion).</summary>
        void GlowCells(RectTransform layer, List<Vector2Int> cells)
        {
            foreach (var c in cells)
            {
                var r = CellRect(c);
                var g = U.Panel(layer, "Cell glow", r.x + 3, r.y + 3, r.width - 6, r.height - 6, new Color(1, .88f, .3f, .22f), false); g.raycastTarget = false;
                if (!Tw.Instant) g.gameObject.AddComponent<CoachPulse>();
            }
        }

        /// <summary>The example patch: faint fill in the thread now in the needle, dashed ink outline round it.</summary>
        void Ghost(RectTransform layer, List<Vector2Int> cells)
        {
            var set = new HashSet<Vector2Int>(cells); var col = ThreadColor(threadIndex);
            foreach (var c in cells)
            {
                var r = CellRect(c);
                U.Panel(layer, "Ghost fill", r.x + 6, r.y + 6, r.width - 12, r.height - 12, new Color(col.r, col.g, col.b, .45f), false).raycastTarget = false;
            }
            foreach (var c in cells)
            {
                var r = CellRect(c); float inset = 9;
                foreach (var d in Sides)
                {
                    if (set.Contains(c + d)) continue;
                    if (d == Vector2Int.right) DashLine(layer, r.xMax - inset, r.y + inset * .5f, r.height - inset, true);
                    else if (d == Vector2Int.left) DashLine(layer, r.x + inset, r.y + inset * .5f, r.height - inset, true);
                    else if (d == Vector2Int.up) DashLine(layer, r.x + inset * .5f, r.yMax - inset, r.width - inset, false);
                    else DashLine(layer, r.x + inset * .5f, r.y + inset, r.width - inset, false);
                }
            }
        }
        static void DashLine(RectTransform layer, float x, float y, float len, bool vertical)
        {
            const float dash = 10, gap = 7, th = 4;
            for (float t = 0; t < len; t += dash + gap)
            {
                float l = Mathf.Min(dash, len - t);
                var p = vertical ? U.Panel(layer, "Ghost dash", x - th / 2, y + t, th, l, CandyDraw.Ink, false) : U.Panel(layer, "Ghost dash", x + t, y - th / 2, l, th, CandyDraw.Ink, false);
                p.raycastTarget = false;
            }
        }

        /// <summary>A yellow ring round the spool in the needle, so it is clear which thread is in use.</summary>
        void MarkCurrentSpool(RectTransform layer)
        {
            if (threadIndex < 0 || threadIndex >= spools.Count || spools[threadIndex] == null) return;
            var r = CandyDraw.StageRect(page, spools[threadIndex]);
            var ring = ThreadPath.Create(layer, "Current spool", RoundRectPoints(r.x - 8, r.y - 8, r.width + 16, r.height + 16, 14), 4, PHex("#FFE14D"), 0, 0);
        }

        /// <summary>Navy .62 everywhere except the target, which gets a yellow dashed outline (6 px out).</summary>
        static void Spotlight(RectTransform layer, Rect r, bool blockOutside)
        {
            var shade = new Color(30 / 255f, 27 / 255f, 75 / 255f, .62f);
            void Part(float x, float y, float w, float h) { if (w <= 0 || h <= 0) return; var p = U.Panel(layer, "Shade", x, y, w, h, shade, false); p.raycastTarget = blockOutside; }
            Part(0, 0, 1600, r.yMin); Part(0, r.yMax, 1600, 900 - r.yMax); Part(0, r.yMin, r.xMin, r.height); Part(r.xMax, r.yMin, 1600 - r.xMax, r.height);
            float o = 8, rad = 16;
            ThreadPath.Create(layer, "Spot outline", RoundRectPoints(r.xMin - o, r.yMin - o, r.width + 2 * o, r.height + 2 * o, rad), 5, PHex("#FFE14D"), 14, 9);
        }

        static List<Vector2> RoundRectPoints(float x, float y, float w, float h, float r)
        {
            var pts = new List<Vector2>();
            var corners = new[] { new Vector2(x + w - r, y + r), new Vector2(x + w - r, y + h - r), new Vector2(x + r, y + h - r), new Vector2(x + r, y + r) };
            float[] start = { -90, 0, 90, 180 };
            for (int c = 0; c < 4; c++) for (int i = 0; i <= 6; i++) { float a = (start[c] + 15f * i) * Mathf.Deg2Rad; pts.Add(corners[c] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
            pts.Add(pts[0]); return pts;
        }

        /// <summary>
        /// Granny's bubble (shared FaceBubble layout: portrait fully inside with padding, text column after it): title
        /// (1 line), text (max 2 lines), hint line, step pips and Skip. Sits at the top, but moves clear of the spotlight
        /// ring (20 px) when they would meet.
        /// </summary>
        void CoachBubble(RectTransform layer, CoachStep st, int steps, int index, Rect? spot)
        {
            const float contentH = 34 + 46 + 26, portrait = 92, right = 150; // right column: pips + Skip
            // Placement: 30 px (24 demo) from every screen edge, 20 px clear of the spotlight ring, and crossing none of the
            // framed things on the table (HUD buttons, cards, hoop ring, board, shelf, tools). Narrower widths are tried
            // if the wide bubble cannot fit anywhere free; otherwise the least-overlap spot wins (the dim sits under it).
            float bh = contentH + 2 * (6.25f + 15) + 6.25f;
            Rect? ring = spot.HasValue ? new Rect(spot.Value.xMin - 10.5f, spot.Value.yMin - 10.5f, spot.Value.width + 21, spot.Value.height + 21) : (Rect?)null;
            var obstacles = CandyDraw.Obstacles(page, layer);
            float w = 980; Vector2 at = Vector2.zero; float best = float.MaxValue;
            foreach (float tryW in new[] { 980f, 860f, 760f })
            {
                var p = CandyDraw.PlaceBubble(new Vector2(tryW, bh), ring, obstacles, out float score);
                if (score < best - 1) { best = score; at = p; w = tryW; }
                if (score <= 0) break;
            }
            var L = CandyDraw.FaceBubble(layer, "Coach bubble", at.x, at.y, w, contentH, "Candy/stickers/avatar_granny", portrait);
            var bubble = L.bubble; bubble.raycastTarget = true; L.face.name = "Granny";
            float tx = L.textX, ty = L.textY, tw = L.textW - right;
            var title = GameUi.Heading(bubble.transform, st.title, tx, ty - 2, tw, 36, 28); title.alignment = TextAnchor.MiddleLeft; title.text = st.title;
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 20; title.resizeTextMaxSize = title.fontSize; title.horizontalOverflow = HorizontalWrapMode.Wrap; title.verticalOverflow = VerticalWrapMode.Truncate;
            var text = U.Label(bubble.transform, st.text, tx, ty + 34, tw, 46, 18, CandyDraw.Ink, TextAnchor.UpperLeft);
            text.fontStyle = FontStyle.Bold; text.resizeTextForBestFit = true; text.resizeTextMinSize = 13; text.resizeTextMaxSize = 18; text.verticalOverflow = VerticalWrapMode.Truncate;
            if (!string.IsNullOrEmpty(st.hint))
            {
                var hint = U.Label(bubble.transform, "› " + HintFor(st), tx, ty + 34 + 46, tw, 26, 16, st.tap ? GameUi.Sub : PHex("#E0584A"), TextAnchor.MiddleLeft);
                hint.fontStyle = FontStyle.Bold; hint.resizeTextForBestFit = true; hint.resizeTextMinSize = 12; hint.resizeTextMaxSize = 16;
                if (!Tw.Instant && !st.tap) Tw.Pulse(hint.transform, .04f, 1.2f);
            }
            float inset = 6.25f + 15;
            for (int i = 0; i < steps && !st.final; i++)
            {
                var pip = CandyDraw.Pill(bubble.transform, "Pip", w - inset - (steps - i) * 20, inset, 15, 15, i < index ? PHex("#2EC4B6") : i == index ? PHex("#FFC93C") : Color.white, CandyDraw.Ink, -1, 3);
                pip.raycastTarget = false;
            }
            // Skip is on every step, the last one too: it always ends the lesson and leaves the whole table usable.
            var skip = GameUi.Button(bubble.transform, st.final ? "Close" : "Skip", w - inset - 120, L.height - inset - 50, 120, 50, () => { feel.Sound("back"); EndLesson(true); }, feel, false, 20);
            skip.name = "Skip lesson";
            if (!Tw.Instant && (index == 0 || st.final)) Tw.ScaleFrom(L.root, Vector3.one * .85f, .3f, Ease.OutBack);
            if (!Tw.Instant) Juice.Hop(L.face, 8, 1, .3f);
        }
        /// <summary>White cartoon hand (finger + palm + knuckles, navy rim). Taps in place or drags along the path.</summary>
        public static RectTransform BuildHand(Transform parent, List<Vector2> path, bool tap)
        {
            var root = U.Rect(parent, "Coach hand", 0, 0, 64, 70);
            root.pivot = new Vector2(16f / 64f, 1 - 4f / 70f);
            var ink = CandyDraw.Ink;
            CandyDraw.RoundRect(root, "Hand shadow", 10, 30, 50, 40, new Color(ink.r, ink.g, ink.b, .35f), 16).raycastTarget = false;
            foreach (var (x, y, w, h) in new[] { (22f, 22f, 15f, 26f), (34f, 26f, 15f, 24f), (45f, 31f, 13f, 20f) })
                CandyDraw.Pill(root, "Knuckle", x, y, w, h, Color.white, ink, 7, 3.5f).raycastTarget = false;
            CandyDraw.Pill(root, "Palm", 6, 30, 50, 36, Color.white, ink, 15, 3.5f).raycastTarget = false;
            CandyDraw.Pill(root, "Finger", 8, 0, 17, 44, Color.white, ink, 8.5f, 3.5f).raycastTarget = false;
            root.localRotation = Quaternion.Euler(0, 0, 12);
            var anim = root.gameObject.AddComponent<CoachHand>(); anim.path = path; anim.tap = tap;
            return root;
        }

        /// <summary>A yellow glow ring behind a tool (and a NEW! tag during the lesson).</summary>
        void GlowTool(Tool t, bool newTag)
        {
            ClearToolGlow();
            var r = ToolRect(t);
            toolGlow = U.Rect(page, "Tool glow", r.x - 14, r.y - 14, r.width + 28, r.height + 28);
            var ring = CandyDraw.RoundRect(toolGlow, "Glow", 0, 0, r.width + 28, r.height + 28, new Color(1, .88f, .3f, .85f)); ring.raycastTarget = false;
            int i = (int)t; if (i < toolButtons.Count && toolButtons[i] != null) toolGlow.SetSiblingIndex(toolButtons[i].transform.GetSiblingIndex());
            if (!Tw.Instant) Tw.Pulse(toolGlow, .1f, 1f);
            if (newTag)
            {
                var tag = U.Rect(page, "New tag", r.xMax - 40, r.y - 18, 64, 30); tag.SetParent(toolGlow, true);
                var p = CandyDraw.Pill(tag, "New", 0, 0, 64, 30, PHex("#FF4D6D"), CandyDraw.Ink, -1, 3.5f); p.raycastTarget = false;
                var tt = GameUi.Heading(p.transform, "NEW!", 0, -1, 64, 30, 17); tt.color = Color.white; tt.text = "NEW!"; tt.raycastTarget = false;
                tag.localRotation = Quaternion.Euler(0, 0, -8);
            }
            if (!Tw.Instant && i < toolButtons.Count && toolButtons[i] != null) Tw.Punch(toolButtons[i].transform, .2f, .5f);
        }
        void ClearToolGlow() { if (toolGlow != null) Destroy(toolGlow.gameObject); toolGlow = null; }

        /// <summary>FillLesson.dc.html finale: "Curtain mended!" with the first keepsake and the Memory Album note.</summary>
        void ShowFillFinale()
        {
            if (coachLayer != null) Destroy(coachLayer.gameObject);
            coachLayer = U.Rect(page, "Coach", 0, 0, 1600, 900); coachLayer.SetAsLastSibling();
            var shade = U.Panel(coachLayer, "Shade", 0, 0, 1600, 900, new Color(30 / 255f, 27 / 255f, 75 / 255f, .62f), false); shade.raycastTarget = true;
            var story = StoryBook.For(level.id);
            const float w = 700, h = 520, x = 800 - w / 2, y = 450 - h / 2;
            var holder = U.Rect(coachLayer, "Finale", x, y, w, h + 12);
            CandyDraw.RoundRect(holder, "Card drop", 0, 12, w, h, CandyDraw.Ink, 37.5f).raycastTarget = false;
            var card = CandyDraw.Pill(holder, "Card", 0, 0, w, h, GameUi.Linen, CandyDraw.Ink, 37.5f, 6.25f); card.raycastTarget = true;
            var title = GameUi.Heading(card.transform, (level.name.Contains("Curtain") ? "Curtain" : level.name) + " mended!", 0, 22, w, 64, 50);
            title.text = (level.name.Contains("Curtain") ? "Curtain" : level.name) + " mended!"; title.color = PHex("#2EC4B6"); ThickOutline.Add(title, 8);
            var label = U.Label(card.transform, "FIRST KEEPSAKE", 0, 96, w, 26, 17, GameUi.Sub, TextAnchor.MiddleCenter); label.fontStyle = FontStyle.Bold;
            var disc = CandyDraw.Pill(card.transform, "Keepsake disc", w / 2 - 90, 128, 180, 180, PHex("#FFE8A3"), CandyDraw.Ink, -1, 6.25f);
            if (story.keepsakeIcon != null) { var im = GckArt.Image(disc.transform, story.keepsakeIcon, 22, 22, 124, 124, true); im.raycastTarget = false; if (!Tw.Instant) Juice.Hop(im.rectTransform, 16, 2, .4f); }
            var kn = GameUi.Heading(card.transform, story.keepsake ?? "Keepsake", 0, 318, w, 44, 30); kn.text = story.keepsake ?? "Keepsake";
            var note = CandyDraw.Pill(card.transform, "Album note", 80, 370, w - 160, 50, PHex("#EFEAFB"), CandyDraw.Ink, 18, 4);
            GckArt.Image(note.transform, "Candy/icons/album_ink", 12, 6, 38, 38, true).raycastTarget = false;
            var nt = U.Label(note.transform, "It’s saved in your Memory Album, with its story.", 58, 0, w - 160 - 70, 50, 18, CandyDraw.Ink, TextAnchor.MiddleLeft); nt.fontStyle = FontStyle.Bold;
            var go = GameUi.Button(card.transform, "Back to the workshop ›", w / 2 - 190, 436, 380, 66, () => { feel.Sound("click"); LessonExit(); }, feel, true, 26);
            go.name = "Back to the workshop";
            if (!Tw.Instant) { Tw.ScaleFrom(holder, Vector3.one * .5f, .45f, Ease.OutBack); Tw.Pulse(go.transform, .03f, 1.3f); }
            feel.Sound("sparkle", 1f, .9f);
        }

        /// <summary>Small cream tip bubble inside the hoop (above the cloth), gone on tap or after 7 s.</summary>
        void ShowTipBubble(string tip)
        {
            // Shared FaceBubble layout, placed by the same helper: 30 px from the screen edges and crossing none of the
            // table's framed parts if possible (the board counts triple, so a tip never sits on the cloth).
            const float contentH = 48, portrait = 50;
            float bh = Mathf.Max(contentH, portrait) + 2 * (6.25f + 15) + 6.25f, w = 680; Vector2 at = Vector2.zero; float best = float.MaxValue;
            var obstacles = CandyDraw.Obstacles(page, coachLayer);
            foreach (float tryW in new[] { 680f, 560f, 460f })
            {
                var p = CandyDraw.PlaceBubble(new Vector2(tryW, bh), null, obstacles, out float score);
                if (score < best - 1) { best = score; at = p; w = tryW; }
                if (score <= 0) break;
            }
            var L = CandyDraw.FaceBubble(page, "Tip bubble", at.x, at.y, w, contentH, "Candy/stickers/avatar_granny", portrait);
            var holder = L.root; var bubble = L.bubble; bubble.raycastTarget = true;
            var t = U.Label(bubble.transform, tip, L.textX, L.textY, L.textW, contentH, 18, CandyDraw.Ink, TextAnchor.MiddleLeft);
            t.fontStyle = FontStyle.Bold; t.resizeTextForBestFit = true; t.resizeTextMinSize = 13; t.resizeTextMaxSize = 18; t.verticalOverflow = VerticalWrapMode.Truncate; t.raycastTarget = false;
            var cg = holder.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = true;
            bool gone = false;
            void Dismiss()
            {
                if (gone || holder == null) return; gone = true;
                cg.blocksRaycasts = false;
                if (Tw.Instant) { Destroy(holder.gameObject); return; }
                Tw.Fade(cg, 0, .25f, Ease.OutQuad, () => { if (holder != null) Destroy(holder.gameObject); });
            }
            var b = bubble.gameObject.AddComponent<Button>(); b.targetGraphic = bubble; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(Dismiss);
            if (!Tw.Instant) Tw.ScaleFrom(holder, Vector3.one * .6f, .35f, Ease.OutBack, .6f + IntroDelay);
            var timer = holder.gameObject.AddComponent<TipTimer>(); timer.at = Time.unscaledTime + 7f + IntroDelay; timer.done = Dismiss;
        }
    }

    /// <summary>Animates the coach hand: a tap (press in, 1 s) or a drag along the path (2 s, fading at the end).
    /// Under Gentle motion it simply rests on the first point.</summary>
    public sealed class CoachHand : MonoBehaviour
    {
        public List<Vector2> path; public bool tap; public float baseAlpha = 1;
        RectTransform rt; CanvasGroup cg; float t0;
        void OnEnable() { rt = (RectTransform)transform; t0 = Time.unscaledTime; }
        void Put(Vector2 p) { rt.anchoredPosition = new Vector2(p.x, -p.y); }
        void Update()
        {
            if (path == null || path.Count == 0) return;
            if (cg == null) { cg = GetComponent<CanvasGroup>(); if (cg == null) cg = gameObject.AddComponent<CanvasGroup>(); }
            cg.blocksRaycasts = false; cg.alpha = baseAlpha;
            if (Tw.Instant) { Put(path[0]); rt.localScale = Vector3.one; return; }
            if (tap || path.Count == 1)
            {
                float k = ((Time.unscaledTime - t0) / 1f) % 1f;
                Put(path[0]);
                float s = k < .45f ? Mathf.Lerp(1, .8f, k / .45f) : Mathf.Lerp(.8f, 1, (k - .45f) / .55f);
                rt.localScale = Vector3.one * s;
                return;
            }
            float u = ((Time.unscaledTime - t0) / 2f) % 1f, move = Mathf.Clamp01((u - .1f) / .65f);
            float total = 0; for (int i = 1; i < path.Count; i++) total += Vector2.Distance(path[i - 1], path[i]);
            float want = move * total; Vector2 at = path[0];
            for (int i = 1; i < path.Count; i++)
            {
                float seg = Vector2.Distance(path[i - 1], path[i]);
                if (want <= seg || i == path.Count - 1) { at = Vector2.Lerp(path[i - 1], path[i], seg <= 0 ? 1 : Mathf.Clamp01(want / seg)); break; }
                want -= seg;
            }
            Put(at);
            rt.localScale = Vector3.one * (u < .1f ? Mathf.Lerp(1, .85f, u / .1f) : .85f);
            cg.alpha = baseAlpha * (u > .85f ? 1 - (u - .85f) / .15f : 1);
        }
    }
}

namespace MemoryShop.Presentation
{
    /// <summary>Soft pulse for the coach's glowing squares (alpha between .12 and .38, unscaled time).</summary>
    public sealed class CoachPulse : UnityEngine.MonoBehaviour
    {
        UnityEngine.UI.Image img; float t0;
        void OnEnable() { img = GetComponent<UnityEngine.UI.Image>(); t0 = UnityEngine.Time.unscaledTime; }
        void Update()
        {
            if (img == null) return;
            float k = .5f + .5f * UnityEngine.Mathf.Sin((UnityEngine.Time.unscaledTime - t0) * 4f - UnityEngine.Mathf.PI / 2);
            var c = img.color; c.a = .12f + .26f * k; img.color = c;
        }
    }
}
