using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace MemoryShop.Presentation
{
    public static class GckArt
    {
        static readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
        public static Sprite Load(string path)
        {
            if(cache.TryGetValue(path,out var s))return s;
            s=Resources.Load<Sprite>("Gck/"+path);
            if(s==null){var t=Resources.Load<Texture2D>("Gck/"+path);if(t!=null)s=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),100);}
            cache[path]=s;return s;
        }
        public static Image Image(Transform parent,string path,float x,float y,float w,float h,bool preserve=false)
        {
            var r=UIFactory.Rect(parent,path,x,y,w,h);var im=r.gameObject.AddComponent<Image>();im.sprite=Load(path);im.preserveAspect=preserve;im.raycastTarget=false;return im;
        }
    }
}
