using System;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryShop.Presentation
{
    public static class UIFactory
    {
        public static readonly Color Ink = new Color(.23f,.19f,.15f), Cream = new Color(.96f,.92f,.83f), Moss = new Color(.23f,.34f,.28f), Gold = new Color(.81f,.63f,.31f), Wood = new Color(.28f,.19f,.14f);
        private static Sprite rounded;
        public static Font Font;
        public static Font HeadingFont;
        public static Sprite Rounded
        {
            get
            {
                if (rounded != null) return rounded;
                const int n = 64; var texture = new Texture2D(n,n,TextureFormat.RGBA32,false); texture.filterMode = FilterMode.Bilinear; // no mipmaps: Android emulators/GPUs showed blotchy rims texture.wrapMode = TextureWrapMode.Clamp; // mipmapped: small corners stay smooth
                for (int y=0;y<n;y++) for(int x=0;x<n;x++)
                {
                    float dx=Mathf.Max(14-x,0,x-49), dy=Mathf.Max(14-y,0,y-49);
                    texture.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(14-Mathf.Sqrt(dx*dx+dy*dy))));
                }
                texture.Apply(false); rounded=Sprite.Create(texture,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(16,16,16,16)); return rounded;
            }
        }
        public static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var go = new GameObject(name,typeof(RectTransform)); var rt=go.GetComponent<RectTransform>(); rt.SetParent(parent,false);
            rt.anchorMin=rt.anchorMax=new Vector2(0,1); rt.pivot=new Vector2(.5f,.5f); rt.sizeDelta=new Vector2(w,h); rt.anchoredPosition=new Vector2(x+w*.5f,-y-h*.5f); return rt;
        }
        public static Image Panel(Transform parent,string name,float x,float y,float w,float h,Color color,bool round=true)
        {
            var rect=Rect(parent,name,x,y,w,h); var image=rect.gameObject.AddComponent<Image>(); image.color=color;
            if(round) {image.sprite=Rounded; image.type=Image.Type.Sliced;} image.raycastTarget=false; return image;
        }
        public static Text Label(Transform parent,string text,float x,float y,float w,float h,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var rt=Rect(parent,"Text",x,y,w,h); var label=rt.gameObject.AddComponent<Text>(); label.font=Font; label.text=text;
            // Baloo 2 has a small x-height: small sizes get a nudge so captions stay readable on phones.
            label.fontSize=size<22?size+2:size; label.color=color;
            label.alignment=align; label.raycastTarget=false; label.horizontalOverflow=HorizontalWrapMode.Wrap; label.verticalOverflow=VerticalWrapMode.Overflow; return label;
        }
        public static Button Button(Transform parent,string text,float x,float y,float w,float h,Action action,FeelService feel,bool primary=false)
        {
            var image=Panel(parent,"Button "+text,x,y,w,h,primary?Gold:Cream); image.raycastTarget=true;
            var button=image.gameObject.AddComponent<Button>(); button.targetGraphic=image; var colors=button.colors; colors.highlightedColor=new Color(1,.97f,.88f); colors.pressedColor=new Color(.82f,.77f,.65f); colors.disabledColor=new Color(.55f,.54f,.49f,.7f); button.colors=colors;
            Label(image.transform,text,8,0,w-16,h,20,Ink,TextAnchor.MiddleCenter);
            button.onClick.AddListener(()=>{feel.Sound("click");action();}); image.gameObject.AddComponent<ButtonFeel>().feel=feel; return button;
        }
        public static void Stitch(Transform parent,float x,float y,float w,float h,Color color)
        {
            for(float a=10;a<w-8;a+=15) {Panel(parent,"Thread",x+a,y+6,6,1.2f,color,false);Panel(parent,"Thread",x+a,y+h-7,6,1.2f,color,false);}
            for(float b=16;b<h-8;b+=15) {Panel(parent,"Thread",x+6,y+b,1.2f,6,color,false);Panel(parent,"Thread",x+w-7,y+b,1.2f,6,color,false);}
        }
        public static void PatchCell(Transform parent,float x,float y,float size,Color color,bool details=true)
        {
            Panel(parent,"Patch shadow",x+2,y+3,size-3,size-3,new Color(0,0,0,.14f));
            Panel(parent,"Fabric",x+1,y+1,size-4,size-4,color);
            if(details)
            {
                var thread=Color.Lerp(color,Color.white,.48f); Stitch(parent,x+1,y+1,size-4,size-4,thread);
                for(float s=14;s<size-12;s+=13) Panel(parent,"Weave",x+12,y+s,size-26,.7f,new Color(1,1,1,.10f),false);
            }
        }
    }
}
