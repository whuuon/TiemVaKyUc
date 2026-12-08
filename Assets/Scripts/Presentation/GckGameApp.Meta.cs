using System;
using System.Linq;
using MemoryShop.Data;
using MemoryShop.Services;
using UnityEngine;
using UnityEngine.UI;
using U = MemoryShop.Presentation.UIFactory;

namespace MemoryShop.Presentation
{
    /// <summary>Meta-game pages: daily tasks, awards, thread shop, bag, memory quilt and profile.</summary>
    public sealed partial class GckGameApp
    {
        int achievementPage;

        // ------------------------------------------------------------------ shared widgets
        /// <summary>Paper card; a highlighted card (ready to claim, in use) turns pale honey with gold thread.</summary>
        Image Row(Transform parent, string name, float x, float y, float w, float h, bool highlight = false)
        {
            var row = GameUi.Sliced(parent, highlight ? "Kit/card_hi" : "Kit/card", x, y, w, h, 40);
            row.name = name; row.raycastTarget = false;
            return row;
        }

        void Bar(Transform parent, float x, float y, float w, float h, float ratio, Color fill)
        {
            var track = GameUi.Sliced(parent, "Kit/bar2_track", x, y, w, h, 11);
            track.name = "Bar"; track.raycastTarget = false;
            if (ratio <= 0) return;
            var f = GameUi.Sliced(track.transform, "Kit/bar2_fill", 0, 0, Mathf.Max(h, w * Mathf.Clamp01(ratio)), h, 11);
            f.name = "Fill"; f.color = fill; f.raycastTarget = false;
        }

        /// <summary>Thread colours shown as sewing buttons.</summary>
        void Swatches(Transform parent, Color[] colors, float x, float y, float size, int perRow = 6)
        {
            for (int i = 0; i < colors.Length; i++)
            {
                var sw = GckArt.Image(parent, "Play/button_swatch", x + (i % perRow) * (size + 6), y + (i / perRow) * (size + 6), size, size);
                sw.name = "Swatch"; sw.color = colors[i];
            }
        }

        Text CoinText(Transform parent, int amount, float x, float y)
        {
            GckArt.Image(parent, "Items/coins", x, y, 40, 40, true);
            var t = GameUi.Heading(parent, "+" + amount, x + 42, y, 80, 40, 22);
            t.alignment = TextAnchor.MiddleLeft; t.color = GameUi.HoneyText;
            return t;
        }

        // ------------------------------------------------------------------ 0 · daily tasks
        void DrawQuestPage()
        {
            if (Quests.Refresh(save.Data, DateTime.Now)) save.Save();
            var panel = MenuFrame("Daily Tasks", 0, "checklist", "New tasks every morning. Let's tick them off!");
            U.Label(panel, "Refreshes daily  ·  " + DateTime.Now.ToString("MMM d, yyyy"), 30, 44, 600, 30, 19, GameUi.Sub, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            for (int i = 0; i < save.Data.quests.Count && i < 3; i++)
            {
                var q = save.Data.quests[i]; var def = Quests.Def(q.id); if (def == null) continue;
                float y = 86 + i * 112;
                bool done = Quests.Done(q);
                var row = Row(panel, "Quest " + def.id, 30, y, 935, 100, done && !q.claimed);
                GckArt.Image(row.transform, "Items/" + def.icon, 16, 14, 72, 72, true);
                GameUi.Heading(row.transform, def.title, 104, 12, 470, 38, 24).alignment = TextAnchor.MiddleLeft;
                Bar(row.transform, 104, 60, 400, 18, q.progress / (float)def.target, done ? GameUi.Honey : GameUi.Sage);
                U.Label(row.transform, q.progress + " / " + def.target, 516, 52, 80, 32, 20, GameUi.Sub, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
                CoinText(row.transform, def.reward, 610, 30);
                var b = MenuButton(row.transform, q.claimed ? "Claimed" : done ? "Claim" : "In progress", 760, 20, 160, 60, () => ClaimQuest(def.id), done && !q.claimed, 21);
                b.interactable = done && !q.claimed;
                b.name = "Claim " + def.id;
                if (b.interactable) { GameUi.SageButton(b); Tw.Pulse(b.transform, .04f, 1.1f); }
                if (!Tw.Instant) Tw.ScaleFrom(row.transform, Vector3.one * .9f, .3f, Ease.OutBack, .06f * i);
            }
            MenuButton(panel, "Awards", 30, 514, 300, 62, () => Show(7));
            MenuButton(panel, "Granny's orders", 545, 514, 420, 62, () => Show(12), true, 26);
        }

        // ------------------------------------------------------------------ 7 · awards
        void DrawAchievementPage()
        {
            var all = Achievements.All;
            int pages = Mathf.CeilToInt(all.Length / 4f);
            achievementPage = Mathf.Clamp(achievementPage, 0, pages - 1);
            int got = all.Count(a => Achievements.Claimed(save.Data, a));
            var panel = MenuFrame("Awards", 0, "cheer", got == 0 ? "My first award is just one order away!" : "Look at all these! " + got + " so far.");
            U.Label(panel, got + " of " + all.Length + " awards collected", 30, 44, 600, 30, 19, GameUi.Sub, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            for (int i = 0; i < 4 && achievementPage * 4 + i < all.Length; i++)
            {
                var a = all[achievementPage * 4 + i];
                bool claimed = Achievements.Claimed(save.Data, a), ready = Achievements.Ready(save.Data, a);
                int p = Achievements.Progress(save.Data, a);
                float y = 82 + i * 106;
                var row = Row(panel, "Achievement " + a.id, 30, y, 935, 98, ready);
                var icon = GckArt.Image(row.transform, "Items/" + a.icon, 16, 14, 72, 72, true);
                if (!claimed && !ready) icon.color = new Color(.6f, .58f, .55f, .8f);
                GameUi.Heading(row.transform, a.title, 104, 8, 470, 34, 23).alignment = TextAnchor.MiddleLeft;
                U.Label(row.transform, a.desc, 104, 40, 480, 28, 18, GameUi.Parchment, TextAnchor.MiddleLeft);
                Bar(row.transform, 104, 70, 400, 16, p / (float)a.target, claimed ? new Color(.7f, .66f, .6f) : GameUi.Honey);
                U.Label(row.transform, p + " / " + a.target, 516, 62, 80, 30, 18, GameUi.Sub, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
                CoinText(row.transform, a.reward, 610, 30);
                var b = MenuButton(row.transform, claimed ? "Claimed" : ready ? "Claim" : "Not yet", 760, 20, 160, 60, () => ClaimAchievement(a.id), ready, 21);
                b.interactable = ready; b.name = "Claim " + a.id;
                if (ready) { GameUi.SageButton(b); Tw.Pulse(b.transform, .04f, 1.1f); }
            }
            Pager(panel, achievementPage, pages, () => { achievementPage--; Show(7); }, () => { achievementPage++; Show(7); });
        }

        // ------------------------------------------------------------------ 8 · shop
        int shopTab;
        /// <summary>Mr. Bao's fabric shop: patterns and textures to lay over any thread colour.</summary>
        void DrawShopPage()
        {
            var panel = MenuFrame("Fabric Shop", 2, "present", "Finest fabrics in town! Have a look!");
            var purse = GameUi.Sliced(panel, "Candy/ui/chip_dark", 735, 22, 250, 66, 40); purse.name = "Purse";
            GckArt.Image(purse.transform, "Items/coins", 10, 6, 54, 54, true);
            var pt = GameUi.Heading(purse.transform, save.Data.coins.ToString(), 68, 4, 160, 56, 28); pt.color = GameUi.Linen;
            string[] tabs = { "Patterns", "Textures" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int tab = i;
                var tb = GameUi.Button(panel, tabs[i], 24 + i * 200, 26, 184, 62, () => { if (modal == null && shopTab != tab) { shopTab = tab; Show(8); } }, feel, shopTab == i, 24);
                tb.name = "Shop tab " + tabs[i];
            }
            var items = Fabrics.All.Where(f => f.kind + "s" == tabs[shopTab]).ToList();
            for (int i = 0; i < items.Count && i < 6; i++)
            {
                var f = items[i];
                bool owned = Fabrics.Owned(save.Data, f);
                float x = 24 + (i % 3) * 322, y = 108 + (i / 3) * 244;
                var card = GameUi.Sliced(panel, owned ? "Candy/ui/card_teal" : "Candy/ui/card_white", x, y, 306, 228, 40); card.name = "Shop " + f.id;
                var sw = U.Rect(card.transform, "Swatch", 16, 18, 112, 112);
                var bg = GameUi.Sliced(sw, "Candy/ui/card_mask", 0, 0, 112, 112, 40); bg.color = PuzzleView.ThreadColor(Fabrics.IndexOf(f.id) % PuzzleView.Threads.Length);
                bg.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                if (f.id != "plain") { var pat = GckArt.Image(bg.transform, "Candy/patterns/" + f.id, 0, 0, 112, 112); pat.type = Image.Type.Tiled; pat.pixelsPerUnitMultiplier = 1.6f; }
                GameUi.Sliced(sw, "Candy/ui/card_frame", 0, 0, 112, 112, 40);
                var name = GameUi.Heading(card.transform, f.name, 140, 16, 156, 56, 22); name.alignment = TextAnchor.MiddleLeft; name.resizeTextForBestFit = true; name.resizeTextMinSize = 15; name.resizeTextMaxSize = 22;
                var kind = U.Label(card.transform, f.kind, 142, 72, 150, 24, 15, f.kind == "Pattern" ? GameUi.HoneyText : GameUi.Sage, TextAnchor.MiddleLeft); kind.fontStyle = FontStyle.Bold;
                var desc = U.Label(card.transform, f.desc, 142, 96, 152, 56, 15, GameUi.Parchment, TextAnchor.UpperLeft); desc.resizeTextForBestFit = true; desc.resizeTextMinSize = 11; desc.resizeTextMaxSize = 15; desc.verticalOverflow = VerticalWrapMode.Truncate;
                var item = f;
                var b = GameUi.Button(card.transform, owned ? "Owned" : f.price + " coins", 16, 150, 274, 62, () => BuyFabric(item), feel, !owned, 22);
                b.name = "Shop action " + f.id;
                if (owned) GameUi.SageButton(b);
                b.interactable = !owned;
                if (!owned) GckArt.Image(b.transform, "Items/coins", 14, 10, 36, 36, true).raycastTarget = false;
            }
        }

        void BuyFabric(Fabrics.Item f)
        {
            if (modal != null || Fabrics.Owned(save.Data, f)) return;
            if (save.Data.coins < f.price) { Toast("Not enough coins yet. Mend orders and finish daily tasks to earn more."); feel.Sound("tick", .8f); return; }
            if (!save.PurchaseItem("fabric_" + f.id, f.price)) { Toast("Couldn't save the purchase. Your coins are safe."); return; }
            shownCoins = save.Data.coins + f.price;
            feel.Sound("coin"); feel.Sound("sparkle", 1.1f, .7f);
            Show(8);
            Toast(f.name + "! Fine choice. It's in your fabric box now.");
            Tw.Delay(page, .1f, () => feel.Confetti(page, 30));
        }

        // ------------------------------------------------------------------ 9 / 10 · purchase
        void BigPalette(Transform panel, Palettes.Item item)
        {
            Row(panel, "Product", 30, 40, 340, 400, true);
            GckArt.Image(panel, "Items/" + item.icon, 70, 80, 260, 280, true);
            GameUi.Heading(panel, item.name + " threads", 400, 50, 565, 60, 33).alignment = TextAnchor.MiddleLeft;
            Body(panel, item.desc, 402, 116, 560, 80, 24);
            Swatches(panel.transform, item.colors, 402, 210, 50);
        }

        void DrawPurchasePage()
        {
            var item = Palettes.Get(shopItem);
            var panel = MenuFrame("Buy Threads", 2, "buy", "A fine choice! These colours sing on any quilt.");
            BigPalette(panel, item);
            bool owned = Palettes.Owned(save.Data, item.id);
            Body(panel, owned ? "This set is already in your bag." : "Price " + item.price + " coins  •  You have " + save.Data.coins, 402, 300, 560, 50, 26);
            if (!owned && save.Data.coins < item.price) Body(panel, "You need " + (item.price - save.Data.coins) + " more coins. Daily tasks are a quick way to earn them!", 402, 356, 560, 70, 21);
            MenuButton(panel, "Not now", 30, 514, 300, 62, Back);
            MenuButton(panel, "Buy · " + item.price + " coins", 545, 514, 420, 62, Buy, true, 28).interactable = !owned && save.Data.coins >= item.price;
        }

        void DrawPurchasedPage()
        {
            var item = Palettes.Get(shopItem);
            var panel = MenuFrame("Added to Bag", 2, "happy", "Pleasure doing business! Come back soon.");
            BigPalette(panel, item);
            Body(panel, "Your new threads are ready for the next patch.", 402, 300, 560, 60, 26);
            MenuButton(panel, "Open bag", 30, 514, 300, 62, () => Show(11));
            MenuButton(panel, Palettes.Equipped(save.Data) == item.id ? "In use" : "Use now", 545, 514, 420, 62, () => EquipPalette(item.id), true, 28);
            Tw.Delay(panel, .2f, () => { feel.Sparks(page, new Vector2(860, 420), item.colors[0], 26, 1.3f); feel.Sound("sparkle"); });
        }

        // ------------------------------------------------------------------ 5 · my threads
        void DrawEquipmentPage()
        {
            var panel = MenuFrame("My Threads", 2, "present", "Pick the colours you'll sew with.");
            string equipped = Palettes.Equipped(save.Data);
            for (int i = 0; i < Palettes.All.Length; i++)
            {
                var item = Palettes.All[i];
                bool owned = Palettes.Owned(save.Data, item.id), using_ = equipped == item.id;
                float y = 50 + i * 114;
                var row = Row(panel, "Palette " + item.id, 30, y, 935, 104, using_);
                var icon = GckArt.Image(row.transform, "Items/" + item.icon, 14, 12, 80, 80, true);
                if (!owned) icon.color = new Color(.55f, .55f, .55f, .8f);
                GameUi.Heading(row.transform, item.name, 108, 14, 280, 36, 24).alignment = TextAnchor.MiddleLeft;
                U.Label(row.transform, using_ ? "On your frame now" : owned ? "In your bag" : item.price + " coins", 108, 54, 280, 30, 19, GameUi.Sub, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
                Swatches(row.transform, item.colors, 400, 30, 40);
                var id = item.id;
                var b = MenuButton(row.transform, using_ ? "In use" : owned ? "Use" : "Buy", 760, 22, 160, 60, () => EquipPalette(id), !owned, 21);
                b.interactable = !using_;
            }
            MenuButton(panel, "Bag", 30, 514, 300, 62, () => Show(11));
            MenuButton(panel, save.Data.threadEquipped ? "Remove Sunny Day" : save.Data.ownsThread ? "Use Sunny Day" : "Buy Sunny Day", 545, 514, 420, 62, EquipThread, true, 26).name = "Thread equipment action";
        }

        // ------------------------------------------------------------------ 11 · bag
        void DrawInventoryPage()
        {
            var panel = MenuFrame("Bag", 0, "think", "Hmm, what shall I use today?");
            var ids = new[] { "thread_cream", "thread_gold", "thread_blue", "thread_red", "thread_green", "thread_purple", "scissors", "needles", "thimble", "measuring_tape", "fabric_red", "fabric_blue", "fabric_green", "fabric_cream", "quilt", "satchel", "sewing_box", "sewing_machine", "embroidery_hoop", "coins" };
            var labels = new[] { "Homespun", "Sunny Day", "Seaside", "Blossom", "Leaf thread", "Lilac thread", "Scissors", "Needles", "Thimble", "Tape measure", "Red cloth", "Blue cloth", "Leaf cloth", "Cream cloth", "Quilt", "Satchel", "Sewing box", "Sewing machine", "Hoop", "Coins" };
            var notes = new[] { "The shop's original colours.", "Warm golden threads.", "Sea-blue threads.", "Peach-blossom threads.", "The colour of new leaves.", "Rare! Granny keeps it for later.", "Thirty years old and still sharp.", "Small needles for fine stitches.", "Granny's silver thimble, a little big for you.", "Measure twice, cut once.", "Left over from last New Year.", "A piece of Uncle Phuc's old shirt.", "Cool as a banana leaf.", "Plain cloth, the base of every quilt.", "The shop's very first quilt.", "A shoulder bag for sewing kit.", "A lacquered sewing box.", "A treadle machine that still purrs.", "A bamboo embroidery hoop.", "Shop coins. You have " + save.Data.coins + "." };
            string[] paletteOf = { "classic", "warm", "sea", "blossom" };
            inventoryPage = Mathf.Clamp(inventoryPage, 0, 1);
            for (int i = 0; i < 15 && inventoryPage * 15 + i < ids.Length; i++)
            {
                int index = inventoryPage * 15 + i; float x = 30 + i % 5 * 188, y = 48 + i / 5 * 154;
                bool isPalette = index < 4;
                bool owned = !isPalette || Palettes.Owned(save.Data, paletteOf[index]);
                var card = MenuButton(panel, "", x, y, 176, 144, () => { if (isPalette) Show(5); else Toast(labels[index] + " — " + notes[index]); });
                var icon = GckArt.Image(card.transform, "Items/" + ids[index], 44, 8, 88, 84, true);
                if (!owned) icon.color = new Color(.25f, .22f, .2f, .6f);
                var t = U.Label(card.transform, owned ? labels[index] : "Not owned", 6, 92, 164, 36, 18, owned ? GameUi.Parchment : GameUi.Sub, TextAnchor.MiddleCenter);
                t.fontStyle = FontStyle.Bold;
                if (isPalette && Palettes.Equipped(save.Data) == paletteOf[index]) { var tag = U.Panel(card.transform, "Using", 104, 8, 64, 24, GameUi.Sage); GameUi.OnColor(GameUi.Heading(tag.transform, "In use", 0, 0, 64, 24, 12)); }
                if (!Tw.Instant) Tw.ScaleFrom(card.transform, Vector3.one * .85f, .28f, Ease.OutBack, .02f * i);
            }
            Pager(panel, inventoryPage, 2, () => { inventoryPage = 0; Show(11); }, () => { inventoryPage = 1; Show(11); });
        }

        // ------------------------------------------------------------------ 13 · memory quilt
        /// <summary>The first ten orders sewn into one quilt (2 × 5), plus three medallions for the odd threads.</summary>
        void DrawAlbumPage()
        {
            var cycle = levels.Where(l => l.id <= 10).ToList();
            int done = cycle.Count(l => save.Data.completed.Contains(l.id));
            var panel = MenuFrame("Memory Quilt", 1, "hug", done == 10 ? "Our quilt is whole. Thank you, dear." : "Every patch is somebody's memory.");
            float size = 160, gap = 8, ox = (1005 - (5 * size + 4 * gap)) / 2, oy = 52;
            float qw = 5 * size + 4 * gap + 28, qh = 2 * size + gap + 28;
            var quilt = U.Panel(panel, "Quilt backing", ox - 14, oy - 14, qw, qh, new Color(.70f, .42f, .32f));
            quilt.raycastTarget = false;
            U.Stitch(quilt.transform, 0, 0, qw, qh, new Color(1, .93f, .78f, .85f));
            for (int i = 0; i < cycle.Count && i < 10; i++)
            {
                var item = cycle[i]; bool has = save.Data.completed.Contains(item.id);
                int index = levels.IndexOf(item);
                float x = ox + (i % 5) * (size + gap), y = oy + (i / 5) * (size + gap);
                var cellButton = MenuButton(panel, "", x, y, size, size, () => { selectedLevel = index; Show(14); });
                cellButton.interactable = has;
                cellButton.name = "Quilt square " + item.id;
                if (has) PreviewLevel(cellButton.transform, item, 8, 8, size - 16, size - 22, true, false);
                else GameUi.Heading(cellButton.transform, item.id.ToString("00"), 0, -6, size, size, 40).color = new Color(.35f, .3f, .25f, .4f);
            }
            GameUi.Heading(panel, "Odd threads", 30, 418, 260, 40, 22).alignment = TextAnchor.MiddleLeft;
            int[] extra = { 11, 21, 31 }; string[] marks = { "Wall", "Δ Delta", "= Ohm" };
            for (int i = 0; i < extra.Length; i++)
            {
                int id = extra[i]; int index = levels.FindIndex(l => l.id == id); bool has = save.Data.completed.Contains(id);
                var b = MenuButton(panel, has ? marks[i] : "· · ·", 300 + i * 222, 410, 206, 56, () => { selectedLevel = index; Show(14); }, has, 20);
                b.interactable = has && index >= 0;
            }
            GameUi.Heading(panel, done == 10 ? "The quilt is whole!" : done + " / 10 patches sewn", 30, 530, 500, 56, 26).alignment = TextAnchor.MiddleLeft;
            MenuButton(panel, "Granny's orders", 605, 514, 360, 62, () => Show(12));
            if (done == 10) Tw.Delay(panel, .3f, () => feel.Sparks(page, new Vector2(900, 340), new Color(1, .85f, .45f), 20, 1.4f));
        }

        // ------------------------------------------------------------------ 16 · profile
        void DrawProfilePage()
        {
            string[] roles = { "Apprentice", "Granny Lanh", "Uncle Phuc" };
            string[] poses = { "pose", "hug", "wave" };
            string[] quotes = { "“Every scrap of fabric has its place.”", "“Mending clothes mends hearts too, dear.”", "“If it's still loved, it's never junk.”" };
            int role = Mathf.Clamp(actorRole, 0, 2);
            var panel = MenuFrame("Profile", role, poses[role], quotes[role]);
            string[] bios = { "The newest mender in the shop. Clumsy fingers, sharp eyes, endless patience.", "Granny Lanh has mended the whole street's memories for fifty years.", "The jolly shopkeeper who remembers every customer's keepsake." };
            for (int i = 0; i < 3; i++) { int r = i; var b = MenuButton(panel, roles[i], 30, 50 + i * 84, 300, 70, () => Profile(r), role == i, 23); b.name = "Profile " + i; }
            Body(panel, bios[role], 34, 300, 300, 160, 22);
            var card = Row(panel, "Profile card", 360, 48, 605, 452, role == 0);
            if (role == 0)
            {
                var d = save.Data;
                GameUi.Heading(card.transform, "Mender's notebook", 0, 16, 605, 40, 25);
                string[] lines = {
                    "Orders mended", d.completed.Count + " / " + levels.Count,
                    "Patches placed", d.totalPlacements.ToString(),
                    "Time sewing", Clock(d.playSeconds),
                    "Fastest order", d.fastestClear > 0 ? Clock(d.fastestClear) : "—",
                    "Without hints", d.pureClears + (d.pureClears == 1 ? " time" : " times"),
                    "Awards", Achievements.All.Count(a => Achievements.Claimed(d, a)) + " / " + Achievements.All.Length };
                for (int i = 0; i < lines.Length / 2; i++)
                {
                    float y = 70 + i * 64;
                    U.Panel(card.transform, "Divider", 34, y + 58, 537, 2, new Color(.59f, .44f, .29f, .25f), false);
                    U.Label(card.transform, lines[i * 2], 40, y + 10, 330, 40, 21, GameUi.Parchment, TextAnchor.MiddleLeft);
                    GameUi.Heading(card.transform, lines[i * 2 + 1], 330, y + 8, 240, 40, 24).alignment = TextAnchor.MiddleRight;
                }
            }
            else
            {
                GameUi.Heading(card.transform, roles[role], 0, 30, 605, 44, 29);
                Body(card.transform, role == 1 ? "Sits by the sewing table, telling the story behind every order." : "Minds the shop counter, selling threads and tools.", 50, 100, 505, 120, 24).alignment = TextAnchor.UpperCenter;
                GckArt.Image(card.transform, "Items/" + (role == 1 ? "sewing_machine" : "sewing_box"), 200, 240, 200, 180, true);
            }
            MenuButton(panel, "Say hello", 30, 514, 300, 62, () => { feel.Sound("pick", 1.2f); Poses.Greet(page); });
        }
    }
}
