using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using MemoryShop.Core;
using MemoryShop.Presentation;
using MemoryShop.Services;
using UnityEditor;
using UnityEngine;

namespace MemoryShop.EditorTools
{
    /// <summary>Walks every screen in Play Mode and saves a screenshot of each into &lt;project&gt;/Captures.
    /// Used for art reviews (before/after). Maximise the Game view first for sharper captures.</summary>
    public static class GckCapture
    {
        static readonly List<(string name, Action<GckGameApp> show)> plan = new List<(string, Action<GckGameApp>)>();
        static int step, frames;
        static string folder;

        [MenuItem("Memory Shop/Capture All Screens (Play Mode)")]
        public static void Capture()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("Enter Play Mode first, then run Capture All Screens."); return; }
            folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Captures");
            Directory.CreateDirectory(folder);
            // Use a throwaway save so captures never touch the player's progress.
            var app0 = UnityEngine.Object.FindObjectOfType<GckGameApp>();
            var progress = new SaveService(Path.Combine(Path.GetTempPath(), "MemoryShopCapture_" + Guid.NewGuid().ToString("N")));
            progress.Data.soundVolume = 0; progress.Data.coins = 240; progress.Data.welcomed = true;
            progress.Data.completed.Add(1); progress.Data.completed.Add(2);
            typeof(GckGameApp).GetField("save", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(app0, progress);
            typeof(GckGameApp).GetField("analytics", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(app0, new AnalyticsService(progress));
            Call(app0, "SkipIntro"); Call(app0, "ApplySettings");
            plan.Clear();
            plan.Add(("a1_loading", a => Call(a, "PlayIntro")));
            plan.Add(("a2_title", a => Call(a, "ShowTitle")));
            plan.Add(("04_workshop", a => { Call(a, "SkipIntro"); Call(a, "Show", 4); }));
            plan.Add(("04b_character_menu", a => { Call(a, "Show", 4); Call(a, "SetCharacterMenu", true); }));
            plan.Add(("12_journey", a => Call(a, "Show", 12)));
            plan.Add(("01_order", a => Call(a, "AcceptNextOrder")));
            plan.Add(("02_puzzle_empty", a => { Call(a, "StartPuzzle", 2); }));
            plan.Add(("02b_puzzle_half", a =>
            {
                var s = a.CurrentSession; var sol = DemoEngine.Solve(s.Level, new DemoState(), 500000);
                for (int i = 0; i < sol.solution.Count / 2; i++) Call(a, "PlaceCells", sol.solution[i]);
            }));
            plan.Add(("17_pause", a => Call(a, "Show", 17)));
            plan.Add(("03_complete", a =>
            {
                Call(a, "StartPuzzle", 0); var s = a.CurrentSession; var sol = DemoEngine.Solve(s.Level, new DemoState(), 500000);
                foreach (var cells in sol.solution) Call(a, "PlaceCells", cells);
            }));
            plan.Add(("00_quests", a => Call(a, "Show", 0)));
            plan.Add(("07_achievements", a => Call(a, "Show", 7)));
            plan.Add(("08_shop", a => Call(a, "Show", 8)));
            plan.Add(("05_equipment", a => Call(a, "Show", 5)));
            plan.Add(("06_outfit", a => Call(a, "Show", 6)));
            plan.Add(("11_inventory", a => Call(a, "Show", 11)));
            plan.Add(("13_album", a => Call(a, "Show", 13)));
            plan.Add(("21_letters", a => Call(a, "Show", GckGameApp.LettersScreen)));
            plan.Add(("15_tutorial", a => Call(a, "Show", 15)));
            plan.Add(("16_profile", a => Call(a, "Show", 16)));
            plan.Add(("18_settings", a => Call(a, "Show", 18)));
            step = 0; frames = 0;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
        }

        static object Call(GckGameApp app, string name, params object[] args)
        {
            foreach (var m in typeof(GckGameApp).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                if (m.Name == name && m.GetParameters().Length == args.Length) return m.Invoke(app, args);
            throw new Exception("No method " + name);
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
            var app = UnityEngine.Object.FindObjectOfType<GckGameApp>();
            if (app == null) return;
            frames++;
            // frame 1: show the screen; frame 90 (~1.5 s): capture after entrance tweens settle; frame 100: next
            if (frames == 1)
            {
                try { plan[step].show(app); }
                catch (Exception e) { Debug.LogWarning("Capture step " + plan[step].name + " failed: " + e.GetBaseException().Message); }
            }
            else if (frames == 90) ScreenCapture.CaptureScreenshot(Path.Combine(folder, plan[step].name + ".png"));
            else if (frames >= 100)
            {
                frames = 0; step++;
                if (step >= plan.Count) { EditorApplication.update -= Tick; Debug.Log("Captured " + plan.Count + " screens to " + folder); }
            }
        }
    }
}
