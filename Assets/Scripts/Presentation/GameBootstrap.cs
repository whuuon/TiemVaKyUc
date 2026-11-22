using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MemoryShop.Presentation
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            Application.targetFrameRate = 60;
            if(FindObjectOfType<AudioListener>()==null)gameObject.AddComponent<AudioListener>();
            UIFactory.Font = Resources.Load<Font>("Fonts/Interface") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasObject = new GameObject("Memory Shop Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=canvasObject.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1600,900); scaler.matchWidthOrHeight=.5f;
            if(FindObjectOfType<EventSystem>()==null) new GameObject("Event System",typeof(EventSystem),typeof(StandaloneInputModule));
            UIFactory.Panel(canvasObject.transform,"Letterbox",0,0,3000,2000,new Color(.12f,.10f,.08f),false);
            var frame = new GameObject("Safe Layout",typeof(RectTransform),typeof(AspectRatioFitter)); var rt=frame.GetComponent<RectTransform>(); rt.SetParent(canvasObject.transform,false);
            var fitter=frame.GetComponent<AspectRatioFitter>(); fitter.aspectMode=AspectRatioFitter.AspectMode.FitInParent; fitter.aspectRatio=16f/9;
            var root=new GameObject("Design 1600 x 900",typeof(RectTransform)); var rootRT=root.GetComponent<RectTransform>(); rootRT.SetParent(frame.transform,false); rootRT.sizeDelta=new Vector2(1600,900);
            var resize=frame.AddComponent<ReferenceSize>(); resize.design=rootRT;
            var feel=gameObject.AddComponent<FeelService>(); var app=gameObject.AddComponent<GckGameApp>(); app.Initialize(rootRT,feel);
        }
    }
    public sealed class ReferenceSize : MonoBehaviour
    {
        public RectTransform design;
        private void LateUpdate() { if(design!=null) design.localScale=Vector3.one*(((RectTransform)transform).rect.width/1600f); }
    }
}
