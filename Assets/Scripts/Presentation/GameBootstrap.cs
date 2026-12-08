using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MemoryShop.Presentation
{
    [ExecuteAlways]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [HideInInspector] public int editorPreviewScreen = 4; // kept for old scene data; the preview is always the title screen
#if UNITY_EDITOR
        private const string PreviewName = "Editor UI Preview (not gameplay)";
        private int renderedPreview = -1;
        private void OnEnable() { if(Application.isPlaying)GameDisplay.EnsureCamera();else QueuePreview(); }
        private void OnValidate() { QueuePreview(); }
        private void OnDisable() { UnityEditor.EditorApplication.delayCall -= RefreshEditorPreview; }
        private void QueuePreview()
        {
            if (Application.isPlaying) return;
            UnityEditor.EditorApplication.delayCall -= RefreshEditorPreview;
            UnityEditor.EditorApplication.delayCall += RefreshEditorPreview;
        }
        private const int PreviewVersion = 101;
        public void RefreshEditorPreview()
        {
            if (this == null || Application.isPlaying || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
            // Only scene instances: never modify a prefab or the prefab isolation stage.
            if (!gameObject.scene.IsValid() || gameObject.scene.path != "Assets/Scenes/Main.unity") return;
            var existing = transform.Find(PreviewName);
            if (existing != null && renderedPreview == PreviewVersion) return;
            bool first = existing == null;
            if (existing != null) DestroyImmediate(existing.gameObject);
            // Edit Mode shows the game's real start-up screen (the Candy Quilt title), filling the Game view.
            var room = GckArt.Load("Candy/bg/title_clean");
            if (room == null) { Debug.LogWarning("Editor preview: artwork is still importing.", this); return; }
            var preview = new GameObject(PreviewName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            preview.transform.SetParent(transform, false);
            preview.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = preview.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f;
            var stage = BuildStage(preview.transform, room);
            GameUi.LoadFonts();
            // Same layout as GckGameApp.ShowTitle (Play Mode builds the live, animated version).
            GckArt.Image(stage, "Candy/bg/title_clean", 0, 0, 1600, 900);
            GckArt.Image(stage, "Brand/logo", 530, 4, 540, 236, true);
            const float bw = 470, bh = 112, bx = (1600 - bw) / 2, by = 752;
            GameUi.Sliced(stage, "Candy/ui/btn_yellow", bx, by, bw, bh, 70).raycastTarget = false;
            GckArt.Image(stage, "Candy/icons/play_ink", bx + 52, by + 24, 52, 52, true);
            var label = GameUi.Heading(stage, "TAP TO START", bx + 110, by + 6, bw - 150, bh - 30, 40);
            label.horizontalOverflow = HorizontalWrapMode.Overflow; label.text = "TAP TO START";
            var version = UIFactory.Label(stage, "Demo build v1.0", 1300, 856, 280, 32, 18, Color.white, TextAnchor.MiddleRight);
            GameUi.Outlined(version, 2);
            // Rebuilt automatically in Edit Mode; excluded from saved scene and player build.
            foreach (var node in preview.GetComponentsInChildren<Transform>(true)) node.gameObject.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            renderedPreview = PreviewVersion;
            Canvas.ForceUpdateCanvases();
            UnityEditor.SceneView.RepaintAll();
            if (first) FrameEditorPreview();
        }
        public void FrameEditorPreview()
        {
            var preview = transform.Find(PreviewName); if (preview == null) return;
            var image = preview.Find("Safe Layout") as RectTransform; if (image == null) return;
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4]; image.GetWorldCorners(corners);
            var bounds = new Bounds(corners[0], Vector3.zero); foreach (var corner in corners) bounds.Encapsulate(corner);
            if (UnityEditor.SceneView.lastActiveSceneView != null) UnityEditor.SceneView.lastActiveSceneView.Frame(bounds, true);
            UnityEditor.SceneView.RepaintAll();
        }
        private void RemoveEditorPreview()
        {
            var preview = transform.Find(PreviewName);
            if (preview != null) { preview.gameObject.SetActive(false); DestroyImmediate(preview.gameObject); }
        }
#endif
        private void Awake()
        {
            if (!Application.isPlaying) return;
#if UNITY_EDITOR
            RemoveEditorPreview();
#endif
            Application.targetFrameRate = 60;
            GameDisplay.EnsureCamera();
            if(FindObjectOfType<AudioListener>()==null)gameObject.AddComponent<AudioListener>();
            GameUi.LoadFonts();
            var canvasObject = new GameObject("Memory Shop Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=canvasObject.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1600,900); scaler.matchWidthOrHeight=.5f;
            if(FindObjectOfType<EventSystem>()==null) new GameObject("Event System",typeof(EventSystem),typeof(StandaloneInputModule));
            var rootRT=BuildStage(canvasObject.transform,GckArt.Load("Candy/bg/workshop_room"));
            var feel=gameObject.AddComponent<FeelService>(); var app=gameObject.AddComponent<GckGameApp>(); app.Initialize(rootRT,feel);
        }

        /// <summary>The 16:9 design stage (1600 × 900, scaled to fit) over a full-bleed Candy room, so a Game view of any
        /// shape is filled with the new art instead of black bars. Returns the design root.</summary>
        private static RectTransform BuildStage(Transform canvas, Sprite backdrop)
        {
            var bleed=new GameObject("Letterbox",typeof(RectTransform),typeof(AspectRatioFitter));
            var bleedRT=bleed.GetComponent<RectTransform>();bleedRT.SetParent(canvas,false);
            var envelope=bleed.GetComponent<AspectRatioFitter>();envelope.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;envelope.aspectRatio=16f/9;
            var room=UIFactory.Panel(bleedRT,"Letterbox room",0,0,0,0,Color.white,false);room.sprite=backdrop;
            var roomRT=room.rectTransform;roomRT.anchorMin=Vector2.zero;roomRT.anchorMax=Vector2.one;roomRT.offsetMin=roomRT.offsetMax=Vector2.zero;
            var shade=UIFactory.Panel(bleedRT,"Letterbox shade",0,0,0,0,new Color(30/255f,27/255f,75/255f,.55f),false).rectTransform;
            shade.anchorMin=Vector2.zero;shade.anchorMax=Vector2.one;shade.offsetMin=shade.offsetMax=Vector2.zero;
            var frame = new GameObject("Safe Layout",typeof(RectTransform),typeof(AspectRatioFitter)); var rt=frame.GetComponent<RectTransform>(); rt.SetParent(canvas,false);
            var fitter=frame.GetComponent<AspectRatioFitter>(); fitter.aspectMode=AspectRatioFitter.AspectMode.FitInParent; fitter.aspectRatio=16f/9;
            var root=new GameObject("Design 1600 x 900",typeof(RectTransform)); var rootRT=root.GetComponent<RectTransform>(); rootRT.SetParent(frame.transform,false); rootRT.sizeDelta=new Vector2(1600,900);
            var resize=frame.AddComponent<ReferenceSize>(); resize.design=rootRT;
            Canvas.ForceUpdateCanvases();resize.Apply();
            return rootRT;
        }
    }
    [ExecuteAlways]
    public sealed class ReferenceSize : MonoBehaviour
    {
        public RectTransform design;
        public void Apply()
        {
            if (design == null) return;
            // Only touch the transform when the window size changed: a write every frame dirties the whole canvas.
            float s = ((RectTransform)transform).rect.width / 1600f;
            if (!Mathf.Approximately(design.localScale.x, s)) design.localScale = Vector3.one * s;
        }
        private void LateUpdate() { Apply(); }
    }
}
