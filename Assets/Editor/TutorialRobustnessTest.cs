using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using MemoryShop.Presentation;
using MemoryShop.Services;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MemoryShop.EditorTools
{
    /// <summary>
    /// Tutorial soft-lock test (Play mode, works with -batchmode). For every step of lessons 1-3 it does things out of
    /// order — taps outside the target, double-taps the target, Undo / Unpick while hidden, Escape (pause) and back,
    /// finishing the order early, Skip — and after each one checks, with real UI raycasts, that the player can still act:
    /// no full-screen blocker without a reachable Skip, tools usable after the lesson, Pause / tools answering taps.
    /// Also checks the spotlights and popups outside the table. Uses a throwaway save; player progress is untouched.
    /// Menu: Memory Shop ▸ Test Tutorial Robustness. Command line:
    /// Unity.exe -batchmode -projectPath . -executeMethod MemoryShop.EditorTools.TutorialRobustnessTest.Run
    /// → prints TUTORIAL_ROBUSTNESS_PASS / TUTORIAL_ROBUSTNESS_FAIL and writes Docs/TutorialRobustness.txt.
    /// </summary>
    [InitializeOnLoad]
    public static class TutorialRobustnessTest
    {
        const string Key = "TutorialRobustnessTest";
        static IEnumerator routine; static int wait; static GckGameApp app;
        static readonly List<string> failures = new List<string>(); static readonly StringBuilder log = new StringBuilder(); static int checks;

        static TutorialRobustnessTest() { if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick; }

        [MenuItem("Memory Shop/Test Tutorial Robustness")]
        public static void Run()
        {
            if (!EditorApplication.isPlaying && UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != "Assets/Scenes/Main.unity")
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            SessionState.SetBool(Key, true);
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            routine = null; failures.Clear(); log.Clear(); checks = 0;
            if (!EditorApplication.isPlaying) EditorApplication.isPlaying = true;
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            if (app == null) app = UnityEngine.Object.FindObjectOfType<GckGameApp>();
            if (app == null) return;
            if (routine == null) { routine = Main(); wait = 5; }
            if (wait > 0) { wait--; return; }
            try
            {
                if (!routine.MoveNext()) { Finish(); return; }
                if (routine.Current is int n) wait = n;
            }
            catch (Exception e) { failures.Add("exception: " + e.GetBaseException()); Finish(); }
        }

        // ------------------------------------------------------------------ the scenarios
        static IEnumerator Main()
        {
            var save = new SaveService(Path.Combine(Path.GetTempPath(), "MemoryShopTutorialTest_" + Guid.NewGuid().ToString("N")));
            save.Data.soundVolume = 0; save.Data.musicVolume = 0; save.Data.welcomed = true; save.Data.ownedItems.Add("seen_intro_story");
            SetField(app, "save", save);
            SetField(app, "analytics", new AnalyticsService(save));
            SetField(app, "teacher", true); // levels 2-3 open without finishing 1-2 (the lessons themselves are what we test)
            Call(app, "ApplySettings");
            Tw.Instant = true; Call(app, "SkipIntro"); Call(app, "CloseModal");
            yield return 3;

            for (int lesson = Environment.GetEnvironmentVariable("TUTORIAL_TEST_QUICK") == "1" ? 4 : 1; lesson <= 3; lesson++)
            {
                int steps = 0;
                foreach (var _ in StartLesson(lesson)) yield return _;
                var list = (IList)GetField(View, "coachSteps"); steps = list != null ? list.Count : 0;
                if (steps == 0) { Fail("L" + lesson, "lesson did not start"); continue; }
                Note("Lesson " + lesson + ": " + steps + " steps");

                for (int s = 0; s < steps; s++)
                {
                    string tag = "L" + lesson + " step " + (s + 1);
                    // 1. Off-script taps, Undo / Unpick while hidden, Escape + back, then Skip.
                    foreach (var _ in GoToStep(lesson, s)) yield return _;
                    if (Coach == null) { Note(tag + ": step already passed by itself (done condition true)"); }
                    TapOutsideTarget(); yield return 2; Responsive(tag + " · tap outside target");
                    TapTargetTwice(); yield return 2; Responsive(tag + " · target tapped twice fast");
                    Tap(D(1370, 576)); Tap(ToolCentre(1)); yield return 1; try { View.Undo(); } catch (Exception e) { Fail(tag, "Undo threw " + e.Message); } yield return 2;
                    Responsive(tag + " · Undo / Unpick while hidden");
                    Call(app, "Back"); yield return 3; // Escape / Android Back = Pause
                    PauseOk(tag + " · Escape → pause");
                    Call(app, "Back"); yield return 3; // back to the table
                    ResumeOk(tag + " · back from pause");
                    // Pause through the on-screen button too, when the coach lets it through.
                    var pause = Find(Page, "Pause");
                    if (pause != null && IsTop(pause)) { Tap(Centre(pause)); yield return 3; PauseOk(tag + " · Pause button"); Call(app, "Back"); yield return 3; ResumeOk(tag + " · resume"); }
                    // Skip at this step (re-enter the step first: pausing restarted the lesson).
                    foreach (var _ in GoToStep(lesson, s)) yield return _;
                    var skip = Coach != null ? Find(Coach, "Skip lesson") : null;
                    if (Coach != null && skip == null) Fail(tag, "coach on screen without a Skip button");
                    if (skip != null)
                    {
                        if (!IsTop(skip)) Fail(tag, "Skip is covered by something else");
                        Tap(Centre(skip)); yield return 3;
                        // Buttons switched on this frame become hit-testable once the canvas has drawn them (batch mode
                        // does not draw every frame): give them a few frames before judging.
                        var undoBtn = View != null ? GetField(View, "undoButton") as Component : null;
                        for (int i = 0; i < 15 && undoBtn != null && undoBtn.gameObject.activeInHierarchy && !IsTop((RectTransform)undoBtn.transform); i++) yield return 1;
                        SkippedOk(tag + " · Skip", lesson);
                    }

                    // 2. Finish the order early at this step.
                    foreach (var _ in GoToStep(lesson, s)) yield return _;
                    foreach (var _ in FinishOrder()) yield return _;
                    FinishedOk(tag + " · finished early", lesson);
                }
            }

            // Right click unpicks a whole sewn patch (lesson 2 on, any tool); in lesson 1 (Unpick not met yet) it does nothing.
            var keepCompleted = app.Progress.Data.completed.ToList(); app.Progress.Data.completed.Clear(); // a brand-new player
            foreach (var _ in GoToStep(1, 0)) yield return _;
            {
                CallView("AbortLesson", "test"); yield return 2; // the board itself, without the lesson dim in the way
                var s1 = app.CurrentSession; var p1 = s1.Level.solution[0]; app.CurrentPuzzle.PaintPiece(p1); yield return 2;
                bool allowed = (bool)typeof(PuzzleView).GetProperty("UnpickAllowed", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(View);
                RightTap(p1[0]); yield return 3;
                bool kept = p1.All(c => s1.PaintMap().ContainsKey(c));
                Check("right click · level 1", allowed ? !kept : kept, allowed ? "right click did not unpick (Unpick is unlocked for this save)" : "right click unpicked in lesson 1 (Unpick is not unlocked yet)");
                Note("right click on level 1 with Unpick " + (allowed ? "unlocked (save past level 1)" : "locked") + ": " + (kept ? "kept" : "unpicked"));
            }
            app.Progress.Data.completed.AddRange(keepCompleted);
            foreach (var _ in GoToStep(2, 3)) yield return _; // after Granny's demo mistake: the Undo step
            {
                CallView("AbortLesson", "test"); yield return 2;
                var s2 = app.CurrentSession; var piece = s2.State.pieces.OrderByDescending(p => p.cells.Count).First().cells.ToList();
                int before = s2.PaintMap().Count;
                RightTap(piece[0]); yield return 3;
                Check("right click · unpick", piece.All(c => !s2.PaintMap().ContainsKey(c)) && s2.PaintMap().Count == before - piece.Count, "right click did not unpick exactly that patch");
                View.Undo(); yield return 2;
                Check("right click · undo", piece.All(c => s2.PaintMap().ContainsKey(c)), "Undo did not bring the unpicked patch back");
                var bare = s2.Level.board.First(c => !s2.PaintMap().ContainsKey(c)); int n0 = s2.PaintMap().Count;
                RightTap(bare); yield return 2;
                Check("right click · bare cloth", s2.PaintMap().Count == n0, "right click on bare cloth changed something");
                Responsive("after right clicks");
            }

            // Leaving the table mid-lesson (Workshop) and coming back restarts at step 1.
            foreach (var _ in GoToStep(1, 3)) yield return _;
            Call(app, "Show", 4); yield return 3;
            Check("leave table mid-lesson", FindAll("Coach").Count == 0, "coach left behind on the Workshop");
            foreach (var _ in StartLesson(1, false)) yield return _;
            Check("re-enter after leaving", Coach == null || (int)GetField(View, "coachIndex") == 0, "lesson resumed mid-way instead of from step 1");
            Responsive("re-enter after leaving");

            // Spotlights outside the table: Quilt Map spotlight (target there / gone), the bonus spotlight, the unlock queue.
            Call(app, "Show", 4); yield return 2;
            save.Data.ownedItems.Add("coach_workshop_due"); Call(app, "Show", 4); yield return 4;
            var spot = FindAll("Spot coach").FirstOrDefault();
            Check("Quilt Map spotlight", spot != null, "spotlight did not show");
            if (spot != null)
            {
                var cont = Find(spot, "Continue"); Check("Quilt Map spotlight", cont != null && IsTop(cont), "no way to continue");
                Call(app, "Back"); yield return 2;
                Check("Quilt Map spotlight · Back", FindAll("Spot coach").Count == 0 && GetField(app, "modal") == null, "spotlight stayed after Back");
            }
            // Target missing: the questSign is gone → one retry, then skip without a dim.
            Call(app, "Show", 4); yield return 2;
            Call(app, "SpotCoachWhenReady", Page, 4, (Func<bool>)(() => false), new Rect(700, 150, 330, 210), "Test spot", "Target is missing.", null, false);
            yield return 4;
            Check("Quilt Map spotlight · target missing", FindAll("Spot coach").Count == 0, "dim shown although the target is missing");
            Call(app, "CloseModal"); yield return 1;
            // Unlock popups: each can be closed (Later) and the queue never leaves a blocker.
            foreach (var k in new[] { "album", "shop", "daily" }) save.Data.ownedItems.Add("unlock_pending:" + k);
            for (int i = 0; i < 4; i++)
            {
                Call(app, "Show", 4); yield return 3;
                var modal = GetField(app, "modal") as RectTransform;
                if (modal == null) break;
                var later = Find(modal, "Later");
                Check("unlock popup " + i, later != null && IsTop(later), "unlock popup without a reachable Later");
                if (later != null) Tap(Centre(later)); else Call(app, "CloseModal");
                yield return 3;
                var next = GetField(app, "modal") as RectTransform; if (next != null) { Call(app, "Back"); yield return 2; }
            }
            Check("unlock queue", GetField(app, "modal") == null, "a popup is still open after closing the queue");
            // Coupon: has a visible way out.
            Call(app, "Show", 8); yield return 2; Call(app, "ShowCoupon"); yield return 2;
            var coupon = GetField(app, "modal") as RectTransform;
            var close = coupon != null ? Find(coupon, "Close coupon") : null;
            for (int i = 0; i < 20 && close != null && !IsTop(close); i++) yield return 1; // a fresh popup is hit-testable once the canvas has drawn it
            Check("coupon", close != null && IsTop(close), "coupon has no reachable close button" + Why(close) + " hits: " + string.Join(" | ", Hits(close != null ? Centre(close) : Vector2.zero).Take(6).Select(h => PathOf(h.gameObject.transform) + " d" + h.depth + " so" + h.sortingOrder + " m" + h.module)) + " at " + (close != null ? Centre(close).ToString() : "-") + " screen " + Screen.width + "x" + Screen.height + " cv " + string.Join(",", UnityEngine.Object.FindObjectsOfType<Canvas>().Select(c => c.name + ":" + c.sortingOrder + ":" + c.renderMode)) + " scr " + app.CurrentScreen + ", modal idx " + (coupon != null ? coupon.GetSiblingIndex() + " parent " + coupon.parent.name : "-") + ", page idx " + Page.GetSiblingIndex() + " siblings " + string.Join(",", Page.parent.Cast<Transform>().Select(x => x.name + (x.gameObject.activeSelf ? "" : "(off)"))));
            if (close != null) { Tap(Centre(close)); yield return 2; }
            Check("coupon close", GetField(app, "modal") == null, "coupon stayed open");
            // My Fabrics coach (Bao): non-blocking, with a working Skip.
            if (!save.Data.ownedItems.Contains("fabric_denim")) save.Data.ownedItems.Add("fabric_denim");
            SetField(app, "myFabricsCoach", "denim"); Call(app, "Show", GckGameApp.MyFabricsScreen); yield return 3;
            var bao = FindAll("Coach dim").FirstOrDefault();
            Check("Bao coach", bao != null, "Bao coach did not show");
            var bskip = bao != null ? Find(bao, "Skip coach") : null;
            Check("Bao coach", bskip != null && IsTop(bskip), "Bao coach has no reachable Skip");
            var back = Find(Page, "Back"); if (back != null) Check("Bao coach", IsTop(back), "Back is blocked by the coach");
            if (bskip != null) { Tap(Centre(bskip)); yield return 3; }
            Check("Bao coach · Skip", FindAll("Coach dim").Count == 0 && GetField(app, "myFabricsCoach") == null, "coach still there after Skip");
            // Intro story closed by Back: the page under it comes back.
            Call(app, "Show", 4); yield return 2; Call(app, "ShowStory", true); yield return 2;
            var hidden = Page; Call(app, "Back"); yield return 2;
            Check("intro story · Back", hidden != null && hidden.gameObject.activeSelf && GetField(app, "modal") == null, "the Workshop stayed hidden after closing the story");
        }

        // ------------------------------------------------------------------ steps
        static IEnumerable<int> StartLesson(int lesson, bool replay = true)
        {
            Call(app, "CloseModal");
            if (replay && !app.Progress.Data.ownedItems.Contains("lesson_replay:" + lesson)) app.Progress.Data.ownedItems.Add("lesson_replay:" + lesson);
            var levels = (IList)GetField(app, "levels");
            int index = 0; for (int i = 0; i < levels.Count; i++) if ((int)levels[i].GetType().GetField("id").GetValue(levels[i]) == lesson) { index = i; break; }
            SetField(app, "board", null); SetField(app, "won", false);
            Call(app, "StartPuzzle", index);
            yield return 4;
        }

        static IEnumerable<int> GoToStep(int lesson, int s)
        {
            foreach (var _ in StartLesson(lesson)) yield return _;
            for (int i = 0; i < s && Coach != null && (bool)GetField(View, "lessonOn"); i++) { CallView("Advance"); yield return 1; }
            yield return 2;
        }

        static IEnumerable<int> FinishOrder()
        {
            var s = app.CurrentSession; if (s == null) yield break;
            // Undo Granny's demo strokes first (lesson 2 paints a mistake), then sew the solution.
            for (int i = 0; i < 6; i++) try { View.Undo(); } catch { }
            yield return 1;
            foreach (var piece in s.Level.solution) { if (s.Won) break; try { app.CurrentPuzzle?.PaintPiece(piece); } catch { } }
            yield return 6;
        }

        // ------------------------------------------------------------------ checks
        static void Responsive(string tag)
        {
            if (app.CurrentScreen != 2 || View == null) { Check(tag, FindAll("Coach").Count == 0, "coach left on a page that is not the table"); return; }
            var coach = Coach;
            if (coach != null)
            {
                var skip = Find(coach, "Skip lesson");
                Check(tag, skip != null, "coach (dim/catcher) on screen without a Skip button");
                if (skip != null) Check(tag, IsTop(skip), "Skip is not reachable (covered)");
                var finale = Find(coach, "Back to the workshop"); if (finale != null) Check(tag, IsTop(finale), "finale button covered");
                return;
            }
            bool won = app.CurrentSession != null && app.CurrentSession.Won;
            var pause = Find(Page, "Pause");
            if (!won) Check(tag, pause != null && IsTop(pause), "no coach, but Pause does not answer taps (blocker?)");
            if (!won) Check(tag, IsTopAt(ToolCentre(0), "Needle") || TopName(ToolCentre(0)) != "Shade", "tools covered by a shade");
        }

        static void PauseOk(string tag)
        {
            Check(tag, app.CurrentScreen == 17 || (app.CurrentSession != null && app.CurrentSession.Won), "Escape did not pause (screen " + app.CurrentScreen + ")");
            Check(tag, FindAll("Coach").Count == 0, "the lesson is still drawn behind / over the Pause sheet");
            var back = Find(Page, "Keep mending button"); if (app.CurrentScreen == 17) Check(tag, back != null && IsTop(back), "Pause sheet Keep mending button is covered" + Why(back));
        }

        static void ResumeOk(string tag)
        {
            if (app.CurrentScreen != 2) { Check(tag, app.CurrentScreen == 3, "did not return to the table (screen " + app.CurrentScreen + ")"); return; }
            if (Coach != null) Check(tag, (int)GetField(View, "coachIndex") == 0 || !(bool)GetField(View, "lessonOn"), "lesson resumed mid-way (should restart at step 1)");
            Responsive(tag);
        }

        static void SkippedOk(string tag, int lesson)
        {
            Check(tag, Coach == null, "coach layer still there after Skip");
            Check(tag, app.Progress.Data.ownedItems.Contains("lesson_done:" + lesson), "Skip did not mark the lesson done");
            var buttons = (IList)GetField(View, "toolButtons");
            for (int i = 0; i < buttons.Count; i++)
            {
                var b = buttons[i] as Component; if (b == null) continue;
                var sel = b.GetComponent<Selectable>();
                Check(tag, b.gameObject.activeInHierarchy && (sel == null || sel.interactable), "tool " + i + " hidden or not interactable after Skip");
            }
            var undo = GetField(View, "undoButton") as Component;
            if (undo != null) Check(tag, undo.gameObject.activeInHierarchy && IsTop((RectTransform)undo.transform), "Undo hidden/covered after Skip" + Why((RectTransform)undo.transform));
            Responsive(tag);
        }

        static void FinishedOk(string tag, int lesson)
        {
            if (app.CurrentScreen == 2 && View != null)
            {
                var coach = Coach;
                if (coach != null)
                {
                    var finale = Find(coach, "Back to the workshop");
                    if (finale != null) { Check(tag, IsTop(finale), "finale button covered"); return; }
                    var skip = Find(coach, "Skip lesson");
                    Check(tag, skip != null && IsTop(skip), "end-of-lesson coach without a reachable Skip/Close");
                    // Hand it over must be tappable (the last step does not block the table).
                    Check(tag, TopName(D(1420, 318)) != "Shade" && TopName(D(1420, 318)) != "Tap to continue", "'Hand it over' is blocked");
                }
                else Responsive(tag);
            }
            else Check(tag, FindAll("Coach").Count == 0, "coach left behind after the order ended");
        }

        // ------------------------------------------------------------------ input helpers (real UI raycasts)
        static PuzzleView View => app.CurrentPuzzle;
        static RectTransform Page => GetField(app, "page") as RectTransform;
        static RectTransform Coach { get { var v = View; if (v == null) return null; var c = GetField(v, "coachLayer") as RectTransform; return c != null ? c : null; } }

        /// <summary>Design px (1600 × 900, top-left) → screen px through the page's corners.</summary>
        static Vector2 D(float x, float y)
        {
            var c = new Vector3[4]; Page.GetWorldCorners(c);
            Vector3 tl = c[1], tr = c[2], bl = c[0];
            var w = tl + (tr - tl) * (x / 1600f) + (bl - tl) * (y / 900f);
            return new Vector2(w.x, w.y);
        }
        static Vector2 Centre(RectTransform rt) { var w = rt.TransformPoint(rt.rect.center); return new Vector2(w.x, w.y); }
        static Vector2 ToolCentre(int i) => D(1276 + i * 102 + 43, 443);

        static List<RaycastResult> Hits(Vector2 p)
        {
            var es = EventSystem.current; var list = new List<RaycastResult>();
            if (es == null) return list;
            Canvas.ForceUpdateCanvases(); // graphics made this frame get their draw depth (unrendered ones are not hit)
            es.RaycastAll(new PointerEventData(es) { position = p }, list);
            return list;
        }
        static GameObject TopHit(Vector2 p) { var h = Hits(p); return h.Count > 0 ? h[0].gameObject : null; }
        static string TopName(Vector2 p) { var g = TopHit(p); return g != null ? g.name : ""; }
        static bool IsTop(RectTransform target) { var g = TopHit(Centre(target)); return g != null && (g.transform == target || g.transform.IsChildOf(target)); }
        static bool IsTopAt(Vector2 p, string name) { var g = TopHit(p); for (var t = g != null ? g.transform : null; t != null; t = t.parent) if (t.name == name) return true; return false; }

        static void Tap(Vector2 p)
        {
            var es = EventSystem.current; var go = TopHit(p); if (go == null || es == null) return;
            var ped = new PointerEventData(es) { position = p, button = PointerEventData.InputButton.Left, pointerPressRaycast = new RaycastResult { gameObject = go }, pointerCurrentRaycast = new RaycastResult { gameObject = go } };
            var down = ExecuteEvents.ExecuteHierarchy(go, ped, ExecuteEvents.pointerDownHandler);
            var up = ExecuteEvents.GetEventHandler<IPointerClickHandler>(go);
            ExecuteEvents.ExecuteHierarchy(go, ped, ExecuteEvents.pointerUpHandler);
            if (up != null) ExecuteEvents.Execute(up, ped, ExecuteEvents.pointerClickHandler);
        }

        /// <summary>A right mouse press + release on a board square (design cell centre), through the real board input.</summary>
        static void RightTap(Vector2Int cell)
        {
            var v = View; if (v == null) return;
            float gx = (float)GetField(v, "gx"), gy = (float)GetField(v, "gy"), size = (float)GetField(v, "cell");
            var p = D(gx + (cell.x + .5f) * size, gy + (cell.y + .5f) * size);
            var es = EventSystem.current; var go = TopHit(p); if (go == null || es == null) return;
            var ped = new PointerEventData(es) { position = p, button = PointerEventData.InputButton.Right, pointerPressRaycast = new RaycastResult { gameObject = go }, pointerCurrentRaycast = new RaycastResult { gameObject = go } };
            ExecuteEvents.ExecuteHierarchy(go, ped, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(go, ped, ExecuteEvents.pointerUpHandler);
        }

        static Rect? Spot() { var v = View; if (v == null) return null; return GetField(v, "lastSpot") as Rect?; }
        static void TapOutsideTarget()
        {
            var spot = Spot();
            foreach (var p in new[] { new Vector2(60, 860), new Vector2(1540, 860), new Vector2(60, 450), new Vector2(800, 60), new Vector2(1540, 120) })
                if (!spot.HasValue || !spot.Value.Contains(p)) { Tap(D(p.x, p.y)); return; }
        }
        static void TapTargetTwice()
        {
            var spot = Spot(); if (!spot.HasValue) return;
            var p = D(spot.Value.center.x, spot.Value.center.y); Tap(p); Tap(p);
        }

        static RectTransform Find(Transform root, string name)
        {
            if (root == null) return null;
            foreach (var t in root.GetComponentsInChildren<RectTransform>(false)) if (t.name == name) return t;
            return null;
        }
        static List<RectTransform> FindAll(string name)
        {
            var canvas = GameObject.Find("Memory Shop Canvas");
            return canvas == null ? new List<RectTransform>() : canvas.GetComponentsInChildren<RectTransform>(false).Where(t => t.name == name).ToList();
        }

        // ------------------------------------------------------------------ bookkeeping
        static void Check(string tag, bool ok, string what) { checks++; if (!ok) Fail(tag, what); }
        static string Why(RectTransform rt) { if (rt == null) return " (missing)"; var g = TopHit(Centre(rt)); return " (active " + rt.gameObject.activeInHierarchy + ", top hit: " + PathOf(g != null ? g.transform : null) + ")"; }
        static string PathOf(Transform t) { var s = ""; for (int i = 0; t != null && i < 4; i++, t = t.parent) s = "/" + t.name + s; return s == "" ? "nothing" : s; }
        static void Fail(string tag, string what) { var line = "FAIL  " + tag + ": " + what; if (!failures.Contains(line)) failures.Add(line); }
        static void Note(string s) { log.AppendLine("      " + s); }

        static object GetField(object o, string name)
        {
            for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public); if (f != null) return f.GetValue(o); }
            throw new Exception("No field " + name);
        }
        static void SetField(object o, string name, object v)
        {
            for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public); if (f != null) { f.SetValue(o, v); return; } }
            throw new Exception("No field " + name);
        }
        static object Call(object o, string name, params object[] args)
        {
            foreach (var m in o.GetType().GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                if (m.Name == name && m.GetParameters().Length == args.Length) return m.Invoke(o, args);
            throw new Exception("No method " + name);
        }
        static void CallView(string name, params object[] args) { var v = View; if (v != null) Call(v, name, args); }

        static void Finish()
        {
            SessionState.SetBool(Key, false); EditorApplication.update -= Tick; Tw.Instant = false;
            var sb = new StringBuilder();
            sb.AppendLine("Tutorial robustness test · " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            sb.AppendLine("checks: " + checks + ", failures: " + failures.Count);
            sb.Append(log);
            foreach (var f in failures) sb.AppendLine(f);
            string verdict = failures.Count == 0 ? "TUTORIAL_ROBUSTNESS_PASS " + checks : "TUTORIAL_ROBUSTNESS_FAIL " + failures.Count + "/" + checks;
            sb.AppendLine(verdict);
            var path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Docs", "TutorialRobustness.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path, sb.ToString());
            Debug.Log(sb.ToString());
            app = null; routine = null;
            if (Application.isBatchMode) EditorApplication.Exit(failures.Count == 0 ? 0 : 1); else EditorApplication.isPlaying = false;
        }
    }
}
