// Dear Threads - app icon setup (2026-12-08)
// Sets the Mai sticker icon as the Default icon and Android Legacy / Round / Adaptive icons.
// Runs once automatically after import; re-run any time via menu: Gck > App Icon > Apply.
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

[InitializeOnLoad]
public static class GckAppIconSetup
{
    const string Dir = "Assets/AppIcon/";
    const string DefaultPath = Dir + "icon_default.png";
    const string RoundPath = Dir + "icon_round.png";
    const string BgPath = Dir + "icon_adaptive_bg.png";
    const string FgPath = Dir + "icon_adaptive_fg.png";
    const string DoneKey = "Gck.AppIcon.Applied.20261208";

    static GckAppIconSetup()
    {
        if (EditorPrefs.GetBool(DoneKey, false)) return;
        EditorApplication.delayCall += () =>
        {
            if (Apply()) EditorPrefs.SetBool(DoneKey, true);
        };
    }

    [MenuItem("Gck/App Icon/Apply")]
    public static void ApplyMenu()
    {
        if (Apply()) EditorUtility.DisplayDialog("App Icon", "Mai sticker icon applied (Default + Android Legacy/Round/Adaptive).", "OK");
    }

    static Texture2D Prep(string path, bool alpha)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { Debug.LogError("[AppIcon] Missing " + path); return null; }
        bool dirty = false;
        if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; dirty = true; }
        if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
        if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; dirty = true; }
        if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
        if (imp.maxTextureSize != 1024) { imp.maxTextureSize = 1024; dirty = true; }
        if (imp.alphaIsTransparency != alpha) { imp.alphaIsTransparency = alpha; dirty = true; }
        if (dirty) imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    public static bool Apply()
    {
        var def = Prep(DefaultPath, false);
        var round = Prep(RoundPath, true);
        var bg = Prep(BgPath, false);
        var fg = Prep(FgPath, true);
        if (def == null || round == null || bg == null || fg == null) return false;

        // Default icon (used by every platform that has no override)
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { def });

        var android = NamedBuildTarget.Android;
        SetAll(android, AndroidPlatformIconKind.Legacy, def, null);
        SetAll(android, AndroidPlatformIconKind.Round, round, null);
        SetAll(android, AndroidPlatformIconKind.Adaptive, bg, fg);

        AssetDatabase.SaveAssets();
        Debug.Log("[AppIcon] Applied Mai sticker icon: Default + Android Legacy/Round/Adaptive.");
        return true;
    }

    static void SetAll(NamedBuildTarget target, PlatformIconKind kind, Texture2D a, Texture2D b)
    {
        var icons = PlayerSettings.GetPlatformIcons(target, kind);
        foreach (var icon in icons)
        {
            if (b != null) icon.SetTextures(a, b); // adaptive: [0]=background, [1]=foreground
            else icon.SetTexture(a);
        }
        PlayerSettings.SetPlatformIcons(target, kind, icons);
    }
}
#endif
