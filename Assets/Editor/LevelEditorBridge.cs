using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using MemoryShop.Core;
using MemoryShop.Data;
using MemoryShop.Presentation;
using MemoryShop.Services;
using UnityEditor;
using UnityEngine;

namespace MemoryShop.EditorTools
{
    /// <summary>
    /// Bridge between the HTML level editor (Tools/LevelEditor/LevelEditor.html) and Unity:
    /// opens the editor, and play-tests one level straight from levels.json (all orders unlocked,
    /// throw-away save so the real progress and coins are untouched).
    /// </summary>
    [InitializeOnLoad]
    public sealed class LevelEditorBridge : EditorWindow
    {
        const string JsonAsset = "Assets/Resources/LevelData/levels.json";
        const string TestKey = "GckTestLevelId";
        Vector2 scroll;
        List<DemoLevel> levels;

        [MenuItem("Memory Shop/Level Editor (HTML)", false, 100)]
        static void OpenHtml()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tools", "LevelEditor", "LevelEditor.html"));
            if (!File.Exists(path)) { EditorUtility.DisplayDialog("Level Editor", "Not found:\n" + path, "OK"); return; }
            Application.OpenURL("file:///" + path.Replace('\\', '/'));
        }

        [MenuItem("Memory Shop/Test Level...", false, 101)]
        static void OpenWindow() { var w = GetWindow<LevelEditorBridge>("Test Level"); w.minSize = new Vector2(360, 300); w.Reload(); }

        void Reload()
        {
            AssetDatabase.ImportAsset(JsonAsset, ImportAssetOptions.ForceUpdate);
            levels = DemoLevels.Create();
        }

        void OnGUI()
        {
            if (levels == null) Reload();
            EditorGUILayout.HelpBox((DemoLevels.FromJson ? "Reading " : "levels.json not used, built-in levels. ") + DemoLevels.LoadMessage +
                "\nSave in the HTML editor, then press Reload. Play starts the game on that level with every order unlocked and a throw-away save.", MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Reload levels.json")) Reload();
                if (GUILayout.Button("Open HTML editor")) OpenHtml();
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var l in levels)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    string tag = GckGameApp.DifficultyName(l.difficulty) + (l.optional ? " · Bonus" : "");
                    GUILayout.Label(l.id.ToString("00") + "  " + l.name + "   (" + tag + ", " + l.board.Count + " cells, " + l.bank.Count + " shapes)");
                    if (GUILayout.Button("Solve?", GUILayout.Width(60)))
                    {
                        var r = DemoEngine.Solve(l, new DemoState(), 500000);
                        ShowNotification(new GUIContent("Level " + l.id + ": " + r.status + " (" + r.nodes + " steps)"));
                    }
                    if (GUILayout.Button("Play", GUILayout.Width(60))) Play(l.id);
                }
            }
            EditorGUILayout.EndScrollView();
        }

        static int pending;
        static void Play(int id)
        {
            pending = id;
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false; // stop first, Begin waits for it
            Begin();
        }

        static void Begin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Begin; return; }
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != "Assets/Scenes/Main.unity")
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            AssetDatabase.ImportAsset(JsonAsset, ImportAssetOptions.ForceUpdate);
            SessionState.SetInt(TestKey, pending); frames = 0;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }

        static int frames;
        static LevelEditorBridge() { if (SessionState.GetInt(TestKey, 0) != 0) EditorApplication.update += Tick; }

        static void Tick()
        {
            int id = SessionState.GetInt(TestKey, 0);
            if (id == 0) { EditorApplication.update -= Tick; return; }
            if (!EditorApplication.isPlaying) return;
            var app = UnityEngine.Object.FindObjectOfType<GckGameApp>();
            if (app == null || ++frames < 5) return;
            SessionState.EraseInt(TestKey); EditorApplication.update -= Tick;
            try
            {
                const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
                var t = typeof(GckGameApp);
                var save = new SaveService(Path.Combine(Path.GetTempPath(), "DearThreadsLevelTest_" + Guid.NewGuid().ToString("N")));
                save.Data.welcomed = true;
                t.GetField("save", F).SetValue(app, save);
                t.GetField("analytics", F).SetValue(app, new AnalyticsService(save));
                t.GetField("teacher", F).SetValue(app, true);
                t.GetMethod("SkipIntro", F)?.Invoke(app, null);
                var list = (List<DemoLevel>)t.GetField("levels", F).GetValue(app);
                int index = list.FindIndex(l => l.id == id);
                if (index < 0) { Debug.LogWarning("[Test Level] level " + id + " is not in the game's list."); return; }
                t.GetMethod("StartPuzzle", F).Invoke(app, new object[] { index });
                Debug.Log("[Test Level] Playing level " + id + " (" + list[index].name + "). Instructor mode is on (F9), progress is not saved.");
            }
            catch (Exception e) { Debug.LogError("[Test Level] " + e); }
        }
    }
}
