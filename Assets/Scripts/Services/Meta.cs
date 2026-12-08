using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MemoryShop.Services
{
    /// <summary>Thread palettes sold in the shop. Purely cosmetic: colour never decides the answer.</summary>
    public static class Palettes
    {
        public sealed class Item
        {
            public string id, name, desc, icon; public int price; public Color[] colors;
        }
        static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        public static readonly Item[] All =
        {
            new Item { id = "classic", name = "Homespun", price = 0, icon = "thread_cream", desc = "The shop's own bright threads. Cheerful for every quilt.",
                colors = new[] { C("#FFC93C"), C("#6CC24A"), C("#2EC4B6"), C("#FF9A3C"), C("#FF7A6B"), C("#3FB0F0"), C("#E8484F"), C("#8E4FC4"), C("#3D5BD9"), C("#F78FC4") } },
            new Item { id = "warm", name = "Sunny Day", price = 80, icon = "thread_gold", desc = "Warm yellows and corals, like a summer picnic.",
                colors = new[] { C("#FFC93C"), C("#FF7A6B"), C("#8BC34A"), C("#FFE08A"), C("#F06292"), C("#B07A3A"), C("#FFB74D"), C("#FF8A65"), C("#AED581"), C("#FFF176") } },
            new Item { id = "sea", name = "Seaside", price = 120, icon = "thread_blue", desc = "Cool blues and sea-glass greens.",
                colors = new[] { C("#3D7FD9"), C("#9FD3E6"), C("#2A7F8F"), C("#D9C9A0"), C("#5ED3A8"), C("#E07A5F"), C("#1E5AA8"), C("#B3E5FC"), C("#4DB6AC"), C("#F2E6C9") } },
            new Item { id = "blossom", name = "Blossom", price = 150, icon = "thread_red", desc = "Pinks and lilacs for gentle quilts.",
                colors = new[] { C("#F78FC4"), C("#F8C8D8"), C("#C2185B"), C("#9CCC65"), C("#FFE08A"), C("#B48CF2"), C("#E1BEE7"), C("#F48FB1"), C("#CE93D8"), C("#FFCDD2") } },
        };

        public static Item Get(string id) => All.FirstOrDefault(p => p.id == id) ?? All[0];
        public static bool Owned(ProgressData d, string id) => id == "classic" || (id == "warm" ? d.ownsThread : d.ownedItems.Contains(id));
        public static string Equipped(ProgressData d) => d.threadEquipped && d.ownsThread ? "warm" : Owned(d, d.palette) && d.palette != "warm" ? d.palette : "classic";
        public static void Equip(ProgressData d, string id)
        {
            if (id == "warm") { d.threadEquipped = true; return; }
            d.threadEquipped = false; d.palette = id;
        }
    }

    public sealed class QuestDef { public string id, title, icon; public int target, reward; }

    /// <summary>Three small daily goals, chosen deterministically from the date so they are stable all day.</summary>
    /// <summary>Fabrics sold by Mr. Bao. A fabric is a pattern or texture laid over any thread colour.</summary>
    public static class Fabrics
    {
        public sealed class Item { public string id, name, kind, desc, bg = "#B48CF2"; public int price; public bool hidden; }
        public static readonly Item[] All =
        {
            new Item { id = "plain", name = "Plain Cotton", kind = "Pattern", price = 0, hidden = true, desc = "Soft and simple. Lets the colour shine." },
            new Item { id = "polka", name = "Polka Dots", kind = "Pattern", price = 0, desc = "Dotty and cheerful. A shop classic!" },
            new Item { id = "stripes", name = "Candy Stripes", kind = "Pattern", price = 0, desc = "Sweet diagonal stripes." },
            new Item { id = "gingham", name = "Gingham", kind = "Pattern", price = 60, desc = "Picnic checks, just like Granny's." },
            new Item { id = "flowers", name = "Tiny Flowers", kind = "Pattern", price = 90, desc = "Little blooms scattered everywhere." },
            new Item { id = "tartan", name = "Tartan", kind = "Pattern", price = 120, desc = "Cosy crossing plaid lines." },
            new Item { id = "stars", name = "Starry Night", kind = "Pattern", price = 150, bg = "#4B47C4", desc = "Twinkling dots for dreamy quilts." },
            new Item { id = "corduroy", name = "Corduroy", kind = "Texture", price = 0, desc = "Bumpy ribs you can feel. Warm and sturdy." },
            new Item { id = "denim", name = "Denim", kind = "Texture", price = 80, bg = "#4B6CE0", desc = "Tough woven twill for hard-working patches." },
            new Item { id = "knit", name = "Chunky Knit", kind = "Texture", price = 110, desc = "Soft bumpy loops like a winter sweater." },
            new Item { id = "quilted", name = "Quilted", kind = "Texture", price = 140, desc = "Puffy diamonds sewn into the fabric." },
            new Item { id = "velvet", name = "Velvet", kind = "Texture", price = 180, bg = "#C2185B", desc = "Smooth with a soft shine." },
            new Item { id = "lace", name = "Lace", kind = "Texture", price = 240, bg = "#FFF6E3", desc = "Delicate holes and frilly edges." },
        };
        public static int IndexOf(string id) => Array.FindIndex(All, f => f.id == id);
        public static Item Get(int index) => All[Mathf.Clamp(index, 0, All.Length - 1)];
        public static bool Owned(ProgressData d, Item f) => f.price == 0 || d.ownedItems.Contains("fabric_" + f.id);
    }

    public static class Quests
    {
        public static readonly QuestDef[] Pool =
        {
            new QuestDef { id = "clear2", title = "Mend 2 orders", target = 2, reward = 10, icon = "quilt" },
            new QuestDef { id = "place12", title = "Paint 12 patches", target = 12, reward = 10, icon = "fabric_red" },
            new QuestDef { id = "paint1", title = "Paint your first patch", target = 1, reward = 10, icon = "embroidery_hoop" },
            new QuestDef { id = "seam1", title = "Use the Fill bucket once", target = 1, reward = 10, icon = "needles" },
            new QuestDef { id = "nohint", title = "Mend 1 order without hints", target = 1, reward = 20, icon = "thimble" },
            new QuestDef { id = "noundo", title = "Mend 1 order without undo", target = 1, reward = 20, icon = "scissors" },
            new QuestDef { id = "check1", title = "Show Granny your work", target = 1, reward = 10, icon = "measuring_tape" },
        };

        public static QuestDef Def(string id) => Pool.FirstOrDefault(q => q.id == id);

        public static bool Refresh(ProgressData d, DateTime now)
        {
            string day = now.ToString("yyyy-MM-dd");
            if (d.questDay == day && d.quests.Count == 3 && d.quests.All(q => Def(q.id) != null)) return false;
            d.questDay = day;
            int seed = now.Year * 372 + now.Month * 31 + now.Day;
            var rng = new System.Random(seed);
            // "clear2" is always offered: it keeps the daily loop tied to the story orders.
            var rest = Pool.Where(q => q.id != "clear2").OrderBy(_ => rng.Next()).Take(2);
            d.quests = new[] { Def("clear2") }.Concat(rest).Select(q => new QuestState { id = q.id }).ToList();
            return true;
        }

        public static void Add(ProgressData d, string id, int amount = 1)
        {
            foreach (var q in d.quests)
            {
                if (q.id != id || q.claimed) continue;
                var def = Def(id); if (def == null) continue;
                q.progress = Mathf.Min(def.target, q.progress + amount);
            }
        }

        public static bool Done(QuestState q) { var def = Def(q.id); return def != null && q.progress >= def.target; }
        public static int Claimable(ProgressData d) => d.quests.Count(q => !q.claimed && Done(q));
    }

    public sealed class AchievementDef
    {
        public string id, title, desc, icon, color = "#FFC93C"; public int target, reward, tab;
        public Func<ProgressData, int> progress;
    }

    /// <summary>
    /// Awards (Awards.dc.html, design v3): three tabs of six (Sewing, Collecting, Friends), 25 coins each.
    /// Ids that kept the same meaning as before keep their old id (so earlier claims still count); the others are new.
    /// </summary>
    public static class Achievements
    {
        static int Count(ProgressData d, params int[] ids) => ids.Count(d.completed.Contains);
        static AchievementDef A(int tab, string id, string title, string desc, int target, string color, Func<ProgressData, int> progress)
            => new AchievementDef { tab = tab, id = id, title = title, desc = desc, target = target, color = color, reward = 25, icon = "star", progress = progress };

        public static readonly AchievementDef[] All =
        {
            // Sewing
            A(0, "first_stitch", "First Stitch", "Mend your very first order.", 1, "#FF7A6B", d => d.completed.Count),
            A(0, "busy_bee", "Busy Bee", "Mend 10 orders.", 10, "#FFC93C", d => d.completed.Count),
            A(0, "perfectionist", "Perfectionist", "Get 3 stars on 5 orders.", 5, "#2EC4B6", d => d.perfectClears),     // 3 stars = no hints, no undo
            A(0, "no_takebacks", "No Take-backs", "Finish an order without Undo.", 1, "#B48CF2", d => d.cleanClears),
            A(0, "rainbow_hands", "Rainbow Hands", "Use 8 thread colours in one order.", 8, "#F78FC4", d => d.maxColoursInOrder),
            A(0, "chapter_champ", "Chapter Champ", "Finish Granny's Parlour.", 5, "#6CC24A", d => Count(d, 1, 2, 3, 4, 5)), // the parlour = orders 1-5
            // Collecting
            A(1, "fabric_fan", "Fabric Fan", "Own 5 fabrics.", 5, "#FF7A6B", d => Fabrics.All.Count(f => !f.hidden && Fabrics.Owned(d, f))),
            A(1, "bumpy_lover", "Bumpy Lover", "Buy a texture fabric.", 1, "#9A6B4F", d => Fabrics.All.Count(f => f.kind == "Texture" && d.ownedItems.Contains("fabric_" + f.id))),
            A(1, "shopaholic", "Shopaholic", "Spend 500 coins.", 500, "#FFC93C", d => d.coinsSpent),
            A(1, "dress_up", "Dress Up", "Wear 3 outfit items.", 3, "#2EC4B6", d => d.worn.Count),
            A(1, "keepsake_collector", "Collector", "Get 5 keepsakes.", 5, "#B48CF2", d => d.completed.Count(id => id >= 1 && id <= 20)), // orders 1-20 each give a keepsake
            A(1, "big_saver", "Big Saver", "Hold 1000 coins at once.", 1000, "#6CC24A", d => Mathf.Max(d.bestCoins, d.coins)),
            // Friends
            A(2, "granny_pet", "Granny's Pet", "Read 5 letters from Granny.", 5, "#B48CF2", d => d.ownedItems.Count(i => i.StartsWith("letter_") && i.EndsWith("_read"))),
            A(2, "regular_streak", "Regular", "Log in 7 days in a row.", 7, "#FFC93C", d => Mathf.Max(d.bestLoginStreak, d.loginStreak)),
            A(2, "night_owl", "Night Owl", "Sew after midnight.", 1, "#3D5BD9", d => d.nightClears),
            A(2, "helpful_hands", "Helpful Hands", "Help 4 different neighbours.", 4, "#FF7A6B", d => d.completed.Select(id => MemoryShop.Data.StoryBook.For(id).client).Distinct().Count()),
            A(2, "storyteller", "Storyteller", "Fill 6 Album pages.", 6, "#2EC4B6", d => d.completed.Count),
            A(2, "thread_master", "Thread Master", "Reach apprentice level 10.", 10, "#E8484F", d => d.completed.Count + 1), // the workshop's "Lv N · Apprentice"
        };
        public static IEnumerable<AchievementDef> InTab(int tab) => All.Where(a => a.tab == tab);

        public static bool Claimed(ProgressData d, AchievementDef a) => d.achievementsClaimed.Contains(a.id) || (a.id == "first_stitch" && d.firstStitchClaimed);
        public static int Progress(ProgressData d, AchievementDef a) => Mathf.Clamp(a.progress(d), 0, a.target);
        public static bool Ready(ProgressData d, AchievementDef a) => !Claimed(d, a) && Progress(d, a) >= a.target;
        public static int Claimable(ProgressData d) => All.Count(a => Ready(d, a));
    }
}
