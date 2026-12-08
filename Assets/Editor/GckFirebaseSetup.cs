using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Firebase helper for Dear Threads.
/// 1) After FirebaseAnalytics.unitypackage is imported it switches on the MEMORYSHOP_FIREBASE define for Android/iOS,
///    so Services/FirebaseAnalyticsBridge.cs starts compiling (Windows builds stay Firebase-free).
/// 2) Raises Android "Minimum API Level" to 24, which Firebase Unity SDK 14+ needs.
/// 3) Menu "Memory Shop > Firebase > Check Setup" lists what is still missing.
/// </summary>
[InitializeOnLoad]
static class GckFirebaseSetup
{
    const string Define = "MEMORYSHOP_FIREBASE";
    const string Package = "com.huong.dearthreads";
    static readonly NamedBuildTarget[] Targets = { NamedBuildTarget.Android, NamedBuildTarget.iOS };

    static GckFirebaseSetup() { EditorApplication.delayCall += Sync; }

    static bool SdkPresent() => AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "Firebase.Analytics");

    static bool HasDefine(NamedBuildTarget t) => PlayerSettings.GetScriptingDefineSymbols(t).Split(';').Contains(Define);

    static void Sync()
    {
        bool sdk = SdkPresent();
        foreach (var t in Targets)
        {
            var list = PlayerSettings.GetScriptingDefineSymbols(t).Split(';').Where(s => s.Length > 0).ToList();
            bool has = list.Contains(Define);
            if (sdk == has) continue;
            if (sdk) list.Add(Define); else list.Remove(Define);
            PlayerSettings.SetScriptingDefineSymbols(t, string.Join(";", list));
            Debug.Log("[Firebase setup] " + (sdk ? "Firebase SDK found: added " : "Firebase SDK missing: removed ") + Define + " for " + t.TargetName + ".");
        }
        if (sdk && PlayerSettings.Android.minSdkVersion < AndroidSdkVersions.AndroidApiLevel24)
        {
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            Debug.Log("[Firebase setup] Android Minimum API Level raised to 24 (needed by Firebase).");
        }
    }

    [MenuItem("Memory Shop/Firebase/Check Setup")]
    static void Check()
    {
        Sync();
        var lines = new System.Collections.Generic.List<string>();
        bool ok = true;
        void Row(bool good, string text) { lines.Add((good ? "OK   " : "TODO ") + text); ok &= good; }

        Row(SdkPresent(), "Firebase Analytics SDK imported (Assets > Import Package > FirebaseAnalytics.unitypackage)");
        var json = Directory.GetFiles(Application.dataPath, "google-services.json", SearchOption.AllDirectories);
        Row(json.Length > 0, "google-services.json is inside Assets/");
        if (json.Length > 0)
        {
            var m = Regex.Match(File.ReadAllText(json[0]), "\"package_name\"\\s*:\\s*\"([^\"]+)\"");
            Row(m.Success && m.Groups[1].Value == Package, "google-services.json is for " + Package + (m.Success ? " (file says " + m.Groups[1].Value + ")" : ""));
        }
        string id = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
        Row(id == Package, "Player Settings > Android > Package Name = " + Package + " (now: " + id + ")");
        Row(PlayerSettings.Android.minSdkVersion >= AndroidSdkVersions.AndroidApiLevel24, "Android Minimum API Level >= 24 (now: " + PlayerSettings.Android.minSdkVersion + ")");
        Row(HasDefine(NamedBuildTarget.Android), "Scripting define " + Define + " on Android");
        Row(EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android, "Build platform switched to Android (File > Build Settings)");

        string text = string.Join("\n", lines);
        Debug.Log("[Firebase setup]\n" + text);
        EditorUtility.DisplayDialog(ok ? "Firebase: ready to build" : "Firebase: a few steps left", text, "OK");
    }
}
