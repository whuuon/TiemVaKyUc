using MemoryShop.Presentation;
using UnityEditor;
using UnityEngine;

namespace MemoryShop.EditorTools
{
    [CustomEditor(typeof(GameBootstrap))]
    public sealed class GameBootstrapInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("Edit Mode: Game view hiện màn hình mở đầu Candy Quilt (Dear Threads). Play Mode: toàn bộ UI tương tác được tạo khi game chạy.", MessageType.Info);
            var bootstrap = (GameBootstrap)target;
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                if (GUILayout.Button("Hiện giao diện trong Scene")) { bootstrap.RefreshEditorPreview(); bootstrap.FrameEditorPreview(); }
            }
        }
        [MenuItem("Memory Shop/Show Main UI Preview")]
        public static void ShowMainPreview()
        {
            var bootstrap = Object.FindObjectOfType<GameBootstrap>();
            if (bootstrap == null) { Debug.LogWarning("Mở Assets/Scenes/Main.unity trước."); return; }
            Selection.activeGameObject = bootstrap.gameObject; bootstrap.RefreshEditorPreview(); bootstrap.FrameEditorPreview();
        }
    }
}
