using System;
using System.IO;
using System.Reflection;
using MemoryShop.Presentation;
using MemoryShop.Services;
using UnityEditor;
using UnityEngine;

namespace MemoryShop.EditorTools
{
    /// <summary>Command-line screenshots (works with -batchmode): plays the game, renders a few screens through an
    /// off-screen camera at 1600 × 900 and writes them to &lt;project&gt;/Captures/batch. Player progress is untouched.</summary>
    [InitializeOnLoad]
    public static class GckBatchCapture
    {
        static readonly (string name, string method, object arg)[] Plan =
        {
            ("04_workshop", "Show", 4), ("01_order", "AcceptNextOrder", null), ("21_letters", "Show", GckGameApp.LettersScreen),
            ("13_album", "Show", 13), ("08_shop", "Show", 8),
            // Done states (seeded below): claimed login days + one claimed patch, a claimed award, a collected letter.
            ("00_daily", "Show", 0), ("07_awards", "Show", 7), ("12_quilt_map", "Show", 12), ("21b_letter_collected", "Show", GckGameApp.LettersScreen),
            // Bubbles with a character face (shared FaceBubble layout): lesson 1 coach, level 9 tip, workshop spotlight, Bao's Equip coach.
            ("30_coach_lesson1", "StartPuzzle", 0), ("31_tip_level9", "StartPuzzle", 8), ("32_workshop_spot", "Show", 4), ("33_fabrics_coach", "Show", GckGameApp.MyFabricsScreen), ("18_settings", "OpenSettings", 18),
            // The same lesson-1 bubble with ALL animations on (entrance, pop, hop), shot after 1.6 s, at two window shapes.
            ("34_coach_anim_1600x900", "StartPuzzle", 0), ("35_coach_anim_2100x900", "StartPuzzle", 0),
            // Every step of lessons 1-3 (bubble placement check), then lesson 1 step 1 on a wider window.
            ("41_L1_step1", "Lesson", "1:0"), ("41_L1_step2", "Lesson", "1:1"), ("41_L1_step3", "Lesson", "1:2"), ("41_L1_step4", "Lesson", "1:3"), ("41_L1_step5", "Lesson", "1:4"), ("41_L1_step6", "Lesson", "1:5"), ("41_L1_step7", "Lesson", "1:6"), ("42_L2_step1", "Lesson", "2:0"), ("42_L2_step2", "Lesson", "2:1"), ("42_L2_step3", "Lesson", "2:2"), ("42_L2_step4", "Lesson", "2:3"), ("42_L2_step5", "Lesson", "2:4"), ("42_L2_step6", "Lesson", "2:5"), ("42_L2_step7", "Lesson", "2:6"), ("43_L3_step1", "Lesson", "3:0"), ("43_L3_step2", "Lesson", "3:1"), ("43_L3_step3", "Lesson", "3:2"), ("43_L3_step4", "Lesson", "3:3"), ("43_L3_step5", "Lesson", "3:4"), ("43_L3_step6", "Lesson", "3:5"), ("43_L3_step7", "Lesson", "3:6"), ("49_L1_step1_wide", "Lesson", "1:0"),
        };
        static int step, frames;
        static System.Collections.Generic.List<System.Collections.Generic.List<Vector2Int>> lastSolution;
        static GckBatchCapture() { if (SessionState.GetBool("GckBatchCapture", false)) EditorApplication.update += Tick; }

        public static void Run()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != "Assets/Scenes/Main.unity")
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            SessionState.SetBool("GckBatchCapture", true);
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            var app = UnityEngine.Object.FindObjectOfType<GckGameApp>();
            if (app == null) return;
            frames++;
            try
            {
                if (step == 0 && frames == 5)
                {
                    var save = new SaveService(Path.Combine(Path.GetTempPath(), "MemoryShopBatch_" + Guid.NewGuid().ToString("N")));
                    save.Data.soundVolume = 0; save.Data.coins = 266; save.Data.welcomed = true; save.Data.completed.Add(1); save.Data.completed.Add(2);
                    // Something already finished on each screen, so the captures show the "done" look and stamps.
                    save.Data.loginDay = 2; save.Data.loginClaimDay = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
                    Quests.Refresh(save.Data, DateTime.Now);
                    var q0 = save.Data.quests[0]; var qd = Quests.Def(q0.id); if (qd != null) q0.progress = qd.target; q0.claimed = true;
                    if (save.Data.quests.Count > 1) { var q1 = save.Data.quests[1]; var qd1 = Quests.Def(q1.id); if (qd1 != null) q1.progress = qd1.target; }
                    save.Data.achievementsClaimed.Add("first_stitch"); save.Data.firstStitchClaimed = true;
                    foreach (var k in new[] { "letter_1_read", "letter_1_got", "letter_2_read", "letter_2_got" }) save.Data.ownedItems.Add(k);
                    typeof(GckGameApp).GetField("save", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(app, save);
                    typeof(GckGameApp).GetField("analytics", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(app, new AnalyticsService(save));
                    Tw.Instant = true; Call(app, "SkipIntro"); step = 1; frames = 0;
                }
                else if (step >= 1 && step <= Plan.Length)
                {
                    var p = Plan[step - 1];
                    bool animated = p.name.StartsWith("34_") || p.name.StartsWith("35_");
                    if (animated)
                    {
                        // Tweens on, real-time wait until the entrance has finished, then shoot (wider canvas for 35_).
                        if (frames == 1)
                        {
                            Call(app, "CloseModal"); app.Progress.Data.ownedItems.Add("lesson_replay:1"); Tw.Instant = false;
                            capW = p.name.StartsWith("35_") ? 2100 : 1600; t0 = Time.realtimeSinceStartup; aimedAt = -1;
                            Call(app, p.method, p.arg);
                        }
                        else if (aimedAt < 0 && Time.realtimeSinceStartup - t0 >= 1.6f) { Aim(); aimedAt = frames; }
                        else if (aimedAt > 0 && frames >= aimedAt + 4) { Shoot(p.name); Tw.Instant = true; capW = 1600; step++; frames = 0; }
                        return;
                    }
                    if (p.method == "Lesson")
                    {
                        // "lesson:step": step 0 starts the lesson (replay flag), later steps move the coach on one step.
                        if (frames == 1)
                        {
                            var parts = ((string)p.arg).Split(':'); int lesson = int.Parse(parts[0]), st = int.Parse(parts[1]);
                            capW = p.name.EndsWith("_wide") ? 2100 : 1600;
                            if (st == 0)
                            {
                                Call(app, "CloseModal"); app.Progress.Data.ownedItems.Add("lesson_replay:" + lesson);
                                var levels = (System.Collections.IList)typeof(GckGameApp).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(app);
                                int index = 0; for (int i = 0; i < levels.Count; i++) if ((int)levels[i].GetType().GetField("id").GetValue(levels[i]) == lesson) { index = i; break; }
                                Call(app, "StartPuzzle", index);
                            }
                            else PuzzleCall(app.CurrentPuzzle, "Advance");
                        }
                        else if (frames == 4) Aim();
                        else if (frames == 8) { Shoot(p.name); capW = 1600; step++; frames = 0; }
                        return;
                    }
                    if (frames == 1)
                    {
                        if (p.name == "21b_letter_collected") typeof(GckGameApp).GetField("lettersSel", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(app, 1);
                        var owned = app.Progress.Data.ownedItems;
                        if (p.name == "30_coach_lesson1") owned.Add("lesson_replay:1");
                        if (p.name == "31_tip_level9") typeof(GckGameApp).GetField("teacher", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(app, true); // order 09 is still locked in this save
                        if (p.name == "32_workshop_spot") { Call(app, "CloseModal"); owned.Add("coach_workshop_due"); }
                        if (p.name == "33_fabrics_coach")
                        {
                            Call(app, "CloseModal"); if (!owned.Contains("fabric_denim")) owned.Add("fabric_denim");
                            typeof(GckGameApp).GetField("myFabricsCoach", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(app, "denim");
                        }
                        if (p.arg == null) Call(app, p.method); else Call(app, p.method, p.arg);
                    }
                    else if (frames == 4) Aim();
                    else if (frames == 8) { Shoot(p.name); step++; frames = 0; }
                }
                else if (step == Plan.Length + 1)
                {
                    // Sewing table mid-order, then the juice: a finished patch, a picked-up thread and an unpick, caught mid-flight.
                    if (frames == 1) { typeof(GckGameApp).GetField("teacher", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(app, true); Call(app, "StartPuzzle", 3); var s = app.CurrentSession; var sol = MemoryShop.Core.DemoEngine.Solve(s.Level, new MemoryShop.Core.DemoState(), 500000); lastSolution = sol.solution; for (int i = 0; i < sol.solution.Count - 1; i++) Call(app, "PlaceCells", sol.solution[i]); }
                    else if (frames == 4) Aim();
                    else if (frames == 8) Shoot("02_puzzle");
                    else if (frames == 10)
                    {
                        Tw.Instant = false;
                        var view = app.CurrentPuzzle; var pieces = app.CurrentSession.State.pieces;
                        PuzzleCall(view, "FinishPatch", pieces[0].cells[0]);
                        PuzzleCall(view, "UnpickFx", pieces[pieces.Count - 1].cells[0], Color.magenta);
                        PuzzleCall(view, "PickFromCell", pieces[1].cells[0], true);
                    }
                    else if (frames == 12) Aim();
                    else if (frames == 16) { Shoot("02b_puzzle_fx"); Tw.Instant = true; }
                    else if (frames == 18) Call(app, "PlaceCells", lastSolution[lastSolution.Count - 1]); // finish the order: the result screen
                    else if (frames == 22) Aim();
                    else if (frames == 26) { Shoot("03_result"); step++; frames = 0; }
                }
                else if (step > Plan.Length) Finish(0, "MEMORYSHOP_CAPTURE_DONE " + (Plan.Length + 3));
            }
            catch (Exception e) { Finish(1, "MEMORYSHOP_CAPTURE_FAIL " + e.GetBaseException()); }
        }

        static Camera cam; static RenderTexture rt; static int capW = 1600; const int capH = 900; static float t0; static int aimedAt = -1;
        /// <summary>Point the canvas at a 1600 × 900 off-screen camera; the layout settles over the next frames.</summary>
        static void Aim()
        {
            var canvas = GameObject.Find("Memory Shop Canvas").GetComponent<Canvas>();
            rt = new RenderTexture(capW, capH, 24);
            cam = new GameObject("Capture camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.orthographic = true; cam.orthographicSize = 450; cam.targetTexture = rt;
            cam.transform.position = Vector3.zero; cam.nearClipPlane = .1f; cam.farClipPlane = 100;
            // A 1600 × 900 world-space canvas in front of the camera: exact framing whatever the batch-mode screen size is.
            canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = cam;
            var crt = (RectTransform)canvas.transform; crt.sizeDelta = new Vector2(capW, capH); crt.localScale = Vector3.one; crt.rotation = Quaternion.identity; crt.position = new Vector3(0, 0, 10);
        }
        static void Shoot(string name)
        {
            var canvas = GameObject.Find("Memory Shop Canvas").GetComponent<Canvas>();
            Canvas.ForceUpdateCanvases(); canvas.transform.Find("Safe Layout").GetComponent<ReferenceSize>().Apply();
            Canvas.ForceUpdateCanvases(); cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(capW, capH, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, capW, capH), 0, 0); tex.Apply();
            RenderTexture.active = null;
            var dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Captures", "batch"); Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null;
            UnityEngine.Object.DestroyImmediate(cam.gameObject); rt.Release();
        }

        static object Call(GckGameApp app, string name, params object[] args)
        {
            foreach (var m in typeof(GckGameApp).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                if (m.Name == name && m.GetParameters().Length == args.Length) return m.Invoke(app, args);
            throw new Exception("No method " + name);
        }

        static void PuzzleCall(PuzzleView view, string name, params object[] args)
        {
            var m = typeof(PuzzleView).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (m == null) throw new Exception("No PuzzleView method " + name);
            m.Invoke(view, args);
        }

        static void Finish(int code, string message)
        {
            SessionState.SetBool("GckBatchCapture", false); EditorApplication.update -= Tick; Tw.Instant = false; Debug.Log(message);
            if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.isPlaying = false;
        }
    }
}
