using MemoryShop.Presentation;
using MemoryShop.Services;
using UnityEditor;
using UnityEngine;

namespace MemoryShop.EditorTools
{
    /// <summary>
    /// Memory Shop › Reset Save: start over as a brand-new player (Intro story, Level 1 lesson).
    /// Deletes only the runtime save through SaveService (memory-shop-v1.json + .bak + .tmp in persistentDataPath);
    /// no project file is touched. In Play Mode the running game resets itself and goes back to the Title screen.
    /// </summary>
    public static class ResetSaveMenu
    {
        [MenuItem("Memory Shop/Reset Save", false, 200)]
        static void ResetSave()
        {
            string path = SaveService.DefaultPath;
            if (!EditorUtility.DisplayDialog("Reset save",
                "Start over as a brand-new player?\n\nAll patches, coins and keepsakes will be lost. This deletes the save file:\n" + path +
                (EditorApplication.isPlaying ? "\n\nThe game will go back to the Title screen." : ""),
                "Reset", "Cancel")) return;

            if (EditorApplication.isPlaying)
            {
                var app = Object.FindObjectOfType<GckGameApp>();
                if (app != null) { app.ResetToNewPlayer(); Debug.Log("[Dear Threads] Save reset. Back at the Title screen."); return; }
            }
            bool ok = SaveService.DeleteSaveFiles(path);
            // The game keeps no PlayerPrefs keys of its own today; nothing else to clear.
            Debug.Log(ok ? "[Dear Threads] Save reset: " + path : "[Dear Threads] Save reset: some files could not be deleted (see warnings).");
        }
    }
}
