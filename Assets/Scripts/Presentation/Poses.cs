using System.Collections.Generic;
using MemoryShop.Data;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// Character poses. A page asks for a mood (role + word such as "cheer", "think", "buy"); the table below picks the
    /// painted pose (Resources/Gck/Poses/{Role}_{file}.png), its body language and the emote that pops beside the head.
    /// "base" means the animated puppet (blinking, breathing). Add a PNG with a new name and map a mood to it here.
    /// </summary>
    public static class Poses
    {
        public static readonly string[] RoleNames = { "Seamstress", "Grandma", "Merchant" };
        static readonly string[] Prefix = { "mai", "granny", "bao" };

        struct Look { public string file, motion, emote; }
        static Look L(string file, string motion, string emote) => new Look { file = file, motion = motion, emote = emote };

        // Candy Quilt poses (Resources/Gck/Candy/poses/{prefix}_{file}.png), one painted image per mood.
        static readonly Dictionary<string, Look> Table = new Dictionary<string, Look>
        {
            // Mai, the apprentice
            { "Seamstress_idle", L("proud", "sway", null) },
            { "Seamstress_proud", L("proud", "sway", "sparkle") },
            { "Seamstress_wave", L("wave", "wave", "note") },
            { "Seamstress_checklist", L("wave", "bounce", "bang") },
            { "Seamstress_cheer", L("cheer", "hop", "sparkle") },
            { "Seamstress_happy", L("cheer", "hop", "heart") },
            { "Seamstress_think", L("think", "ponder", "question") },
            { "Seamstress_shy", L("oops", "sway", "heart") },
            { "Seamstress_oops", L("oops", "sway", "bang") },
            { "Seamstress_pose", L("proud", "sway", "sparkle") },
            // Granny
            { "Grandma_idle", L("quilt", "sway", null) },
            { "Grandma_explain", L("point", "nod", "bang") },
            { "Grandma_orders", L("point", "nod", "note") },
            { "Grandma_happy", L("quilt", "hop", "heart") },
            { "Grandma_hug", L("quilt", "rock", "heart") },
            { "Grandma_teach", L("book", "nod", "sparkle") },
            { "Grandma_surprised", L("surprised", "bounce", "bang") },
            { "Grandma_knit", L("knit", "rock", null) },
            // Mr. Bao, the merchant
            { "Merchant_idle", L("present", "sway", null) },
            { "Merchant_present", L("present", "lean", "coin") },
            { "Merchant_buy", L("laugh", "bounce", "coin") },
            { "Merchant_happy", L("thumbs", "hop", "sparkle") },
            { "Merchant_wave", L("toss", "wave", "note") },
            { "Merchant_wink", L("wink", "sway", "heart") },
        };

        public static string PathFor(int role, string pose)
        {
            role = Mathf.Clamp(role, 0, 2);
            var look = Table.TryGetValue(RoleNames[role] + "_" + pose, out var f) ? f : Table[RoleNames[role] + "_idle"];
            return "Candy/poses/" + Prefix[role] + "_" + look.file;
        }

        public static GameObject Show(Transform parent, int role, string pose, Rect area, bool reducedMotion)
        {
            role = Mathf.Clamp(role, 0, 2);
            string key = RoleNames[role] + "_" + pose;
            Look look = Table.TryGetValue(key, out var found) ? found : Table[RoleNames[role] + "_idle"];
            string path = "Candy/poses/" + Prefix[role] + "_" + look.file;
            Sprite sprite = GckArt.Load(path);
            if (sprite == null) return null;
            float aspect = sprite.rect.width / sprite.rect.height;
            float h = Mathf.Min(area.height, area.width / aspect), w = h * aspect;
            float cx = area.x + area.width / 2, bottom = area.y + area.height;
            var img = GckArt.Image(parent, path, 0, 0, w, h, true);
            img.name = "Pose " + RoleNames[role] + " " + pose; img.raycastTarget = false;
            var rt = img.rectTransform; rt.pivot = new Vector2(.5f, 0); rt.anchoredPosition = new Vector2(cx, -bottom);
            var go = img.gameObject;
            if (!reducedMotion && !Tw.Instant) Motion(rt, look.motion);
            if (look.emote != null) Emote(parent, look.emote, new Vector2(cx + w * .36f, bottom - h * .92f), reducedMotion);
            return go;
        }

        /// <summary>Body language: entrance pop, then a loop that matches the mood.</summary>
        static void Motion(RectTransform rt, string motion)
        {
            if (rt == null) return;
            Vector2 home = rt.anchoredPosition;
            float tilt = .8f, hop = 0, lean = 0, period = 2.8f, squash = .012f;
            switch (motion)
            {
                case "hop": hop = 12; period = 1.05f; squash = .03f; break;
                case "bounce": hop = 5; period = 1.4f; squash = .02f; break;
                case "wave": tilt = 2.2f; period = 1.3f; break;
                case "ponder": tilt = 2.6f; period = 3.6f; break;
                case "nod": tilt = 1.4f; period = 2.2f; squash = .018f; break;
                case "rock": tilt = 2.4f; period = 3.2f; break;
                case "lean": lean = -2.5f; tilt = 1; period = 3f; break;
            }
            Tw.Run(rt, Tw.ChMove, .45f, Ease.OutBack, k => rt.anchoredPosition = home + new Vector2(0, -40 * (1 - k)));
            void Loop()
            {
                if (rt == null) return;
                Tw.Run(rt, Tw.ChRotate, period, Ease.Linear, k =>
                {
                    float s = Mathf.Sin(k * Mathf.PI * 2), b = Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2));
                    rt.localRotation = Quaternion.Euler(0, 0, lean + tilt * s);
                    rt.anchoredPosition = home + new Vector2(0, hop * b);
                    float q = squash * Mathf.Sin(k * Mathf.PI * 4);
                    rt.localScale = new Vector3(1 - q * .6f, 1 + q, 1);
                }, Loop);
            }
            Tw.Delay(rt, .45f, Loop);
        }

        /// <summary>A little speech puff (heart, !, ?, note, sparkle, coin) that pops beside the head every few seconds.</summary>
        static void Emote(Transform parent, string emote, Vector2 at, bool reducedMotion)
        {
            if (GckArt.Load("Candy/menu/emote_" + emote) == null) return;
            var img = GckArt.Image(parent, "Candy/menu/emote_" + emote, at.x - 34, at.y - 34, 68, 68, true);
            img.name = "Emote " + emote; img.raycastTarget = false;
            var t = img.transform;
            if (reducedMotion || Tw.Instant) return;
            t.localScale = Vector3.zero;
            void Cycle()
            {
                if (t == null) return;
                Tw.Scale(t, Vector3.one, .32f, Ease.OutBack, () =>
                    Tw.Delay(t, 1.8f, () => { if (t != null) Tw.Scale(t, Vector3.zero, .2f, Ease.InBack, () => Tw.Delay(t, 2.4f, Cycle)); }));
            }
            Tw.Delay(t, .8f, Cycle);
        }

        /// <summary>Every pose on the page waves hello (puppets play their reaction, painted poses bounce).</summary>
        public static void Greet(Transform page)
        {
            foreach (var img in page.GetComponentsInChildren<Image>())
                if (img.name.StartsWith("Pose ")) Tw.Punch(img.transform, .08f, .4f);
        }
    }
}
