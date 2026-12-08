using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace MemoryShop.Presentation
{
    /// <summary>Loads artwork from Resources/Gck. Old cozy-kit paths are redirected to the Candy Quilt kit so every
    /// screen picks up the new look; Resources/Gck/Candy holds the new art (Tools/ui.py, items.py, stickers.py).</summary>
    public static class GckArt
    {
        static readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
        static readonly Dictionary<string,string> alias=new Dictionary<string,string>
        {
            {"Kit/frame","Candy/ui/panel_cream"},{"Kit/sheet_linen","Candy/ui/panel_cream"},{"Play/panel_paper","Candy/ui/panel_cream"},
            {"Play/panel_dark","Candy/ui/panel_indigo"},{"Play/panel_dark_hi","Candy/ui/panel_indigo"},
            {"Kit/card","Candy/ui/card_white"},{"Kit/card_hi","Candy/ui/card_yellow"},{"Kit/card_off","Candy/ui/card_cream"},
            {"Kit/btn_primary","Candy/ui/btn_yellow"},{"Kit/btn_secondary","Candy/ui/btn_cream"},{"Kit/btn_sage","Candy/ui/btn_teal"},
            {"Kit/btn_disabled","Candy/ui/btn_disabled"},{"Kit/btn_round","Candy/ui/round_cream"},{"Kit/btn_start","Candy/ui/btn_yellow"},
            {"Kit/banner","Candy/ui/ribbon_coral"},{"Kit/ribbon","Candy/ui/ribbon_coral"},
            {"Kit/bar2_track","Candy/ui/bar_track"},{"Kit/bar2_fill","Candy/ui/bar_fill"},{"Play/bar_track","Candy/ui/bar_track"},{"Play/bar_fill","Candy/ui/bar_fill"},
            {"Play/bubble","Candy/ui/bubble"},{"Play/bubble_tail","Candy/ui/bubble_tail"},{"Play/badge_red","Candy/ui/badge"},
            {"Kit/portrait","Candy/stickers/avatar_mai"},{"Workshop/WorkshopRoom","Candy/bg/workshop_room"},{"Brand/logo","Candy/brand/logo"},
            {"Items/coins","Candy/items/coin"},{"Items/thimble","Candy/items/thimble"},{"Items/thread_gold","Candy/items/spool"},
            {"Items/satchel","Candy/items/gift"},{"Items/quilt","Candy/items/quilt"},{"Items/measuring_tape","Candy/items/tape"},
            {"Items/needles","Candy/items/hint_needle"},
        };
        /// <summary>The path actually loaded for an old or new name.</summary>
        public static string Resolve(string path)
        {
            if (alias.TryGetValue(path, out var a)) return a;
            if (path.StartsWith("Kit/icon_")) return "Candy/icons/" + path.Substring(9) + "_ink";
            // The old wooden kit was removed (Backups/OldArt_2026-11-25): old names still used by older pages land on Candy art.
            if (path == "Play/button_swatch") return "Candy/ui/round_cream";
            if (path.StartsWith("Items/thread_")) return "Candy/items/spool";
            if (path.StartsWith("Items/fabric_")) return "Candy/items/quilt";
            switch (path)
            {
                case "Items/embroidery_hoop": return "Candy/ui/hoop";
                case "Items/scissors": return "Candy/items/seam_ripper";
                case "Items/sewing_box": return "Candy/items/chest";
                case "Items/sewing_machine": return "Candy/items/gift";
            }
            return path;
        }
        public static Sprite Load(string path)
        {
            if(cache.TryGetValue(path,out var s))return s;
            string real=Resolve(path);
            s=Resources.Load<Sprite>("Gck/"+real);
            if(s==null&&real!=path)s=Resources.Load<Sprite>("Gck/"+path);
            if(s==null){var t=Resources.Load<Texture2D>("Gck/"+real);if(t!=null)s=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),100);}
            if(s==null)Debug.LogWarning("GckArt: missing sprite Gck/"+real);
            cache[path]=s;return s;
        }
        public static Image Image(Transform parent,string path,float x,float y,float w,float h,bool preserve=false)
        {
            var r=UIFactory.Rect(parent,path,x,y,w,h);var im=r.gameObject.AddComponent<Image>();im.sprite=Load(path);im.preserveAspect=preserve;im.raycastTarget=false;return im;
        }
    }
}
