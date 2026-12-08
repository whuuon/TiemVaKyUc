using System;
using System.Collections.Generic;
using MemoryShop.Services;
using UnityEngine;
using UnityEngine.UI;
using U = MemoryShop.Presentation.UIFactory;

namespace MemoryShop.Presentation
{
    /// <summary>The workshop is drawn from separate pieces of the painted scene: a clean room plus
    /// cut-out signs, plaques and buttons. Every control is a real object that reacts to the pointer
    /// (glow on hover, squash on press, signs sway on their chains) instead of a hit zone over a flat picture.</summary>
    public sealed partial class GckGameApp
    {
        // Design-space boxes measured from the authored mockup (x, y, width, height).
        static readonly Dictionary<string, Rect> WorkshopBoxes = new Dictionary<string, Rect>
        {
            { "sign_quest", new Rect(150, 160, 245, 130) },
            { "sign_char", new Rect(585, 120, 255, 130) },
            { "sign_shop", new Rect(1215, 130, 255, 120) },
            { "title", new Rect(632, 4, 336, 117) },
            { "hud", new Rect(104, 4, 318, 108) },
            { "btn_back", new Rect(6, 8, 102, 100) },
            { "btn_settings", new Rect(1362, 14, 116, 98) },
            { "btn_sound", new Rect(1477, 14, 113, 98) },
            { "nav_orders", new Rect(390, 752, 155, 113) },
            { "nav_quilt", new Rect(592, 752, 188, 113) },
            { "nav_bag", new Rect(818, 752, 180, 113) },
            { "nav_help", new Rect(1032, 752, 181, 113) },
            { "char_menu", new Rect(798, 200, 391, 386) },
        };
        const float GlowPadding = 18; // source pixels around each *_glow sprite

        RectTransform questSign, characterSign; Transform dailyPlank;

        RectTransform heroPanel; Image heroPose; Text heroLine; int heroPoseIndex;
        static readonly (string pose, string line)[] HeroPoses =
        {
            ("proud", "Morning! Granny left a new order on the counter."),
            ("wave", "Hi hi! Ready to stitch something lovely?"),
            ("think", "Hmm… which thread would Granny like best?"),
            ("cheer", "Orders in a row! I'm on a roll!"),
            ("oops", "Oops… I sewed my sleeve to the curtain again."),
        };

        /// <summary>Blurred shop backdrop with a dotted candy overlay. On the main menu it also builds the hub.</summary>
        void WorkshopBackdrop(bool interactive)
        {
            GckArt.Image(page, "Workshop/WorkshopRoom", 0, 0, 1600, 900).name = "Workshop room";
            if (!interactive) return;
            BuildMainMenu();
        }

        /// <summary>Character hub: Mai in a big comic panel, a slanted "MENU" of picture panels, side shortcuts and the MEND! button.</summary>
        void BuildMainMenu()
        {
            // Side shortcuts
            SideButton("Daily", "Daily", "checklist", "yellow", 34, 150, () => Show(0), Quests.Claimable(save.Data));
            SideButton("Album", "Album", "album", "teal", 34, 282, () => Show(13), 0);
            SideButton("Guide", "Guide", "book", "lilac", 34, 414, () => Show(15), 0);
            SideButton("Letters", "Letters", "mail", "coral", 34, 546, () => Show(LettersScreen), UnreadLetters);

            // Hero: Mai, tap her to change pose.
            heroPanel = PicturePanel("Mai hero", 182, 122, 500, 748, GameUi.Sage, null, "", "", null, -1.5f);
            heroPose = GckArt.Image(heroPanel.Find("Window"), "Candy/poses/mai_proud", 0, 0, 600, 600, true); heroPose.name = "Hero pose";
            heroPose.rectTransform.pivot = new Vector2(.5f, 0); heroPose.rectTransform.anchoredPosition = new Vector2(250, -720);
            var heroButton = heroPanel.gameObject.AddComponent<Button>(); heroButton.transition = Selectable.Transition.None;
            heroButton.targetGraphic = heroPanel.Find("Window").GetComponent<Image>();
            heroButton.onClick.AddListener(() => { if (modal == null) NextHeroPose(); });
            var tag = GameUi.Sliced(heroPanel, "Candy/ui/ribbon_coral", 18, 664, 330, 70, 110); tag.name = "Hero name";
            GameUi.OnColor(GameUi.Heading(tag.transform, "Mai · Apprentice", 22, 2, 286, 58, 28));
            var bubble = GameUi.Bubble(page, "Hero line", 600, 150, 280, 150, 30, true);
            bubble.localRotation = Quaternion.Euler(0, 0, 2);
            heroLine = U.Label(bubble.Find("Bubble"), "", 18, 10, 244, 128, 21, GameUi.Ink, TextAnchor.MiddleCenter);
            heroLine.fontStyle = FontStyle.Bold; heroLine.lineSpacing = .9f;
            heroPoseIndex = (save.Data.completed.Count) % HeroPoses.Length;
            SetHeroPose(heroPoseIndex, false);
            if (!feel.ReducedMotion && !Tw.Instant) Tw.Pulse(bubble, .02f, 2.4f);

            // MENU panels
            var menu = GameUi.OnColor(GameUi.Heading(page, "MENU", 880, 92, 260, 86, 60)); menu.alignment = TextAnchor.MiddleLeft;
            menu.rectTransform.localRotation = Quaternion.Euler(0, 0, 3); menu.name = "Menu title"; menu.text = "MENU";
            questSign = PicturePanel("Quests", 880, 186, 410, 262, GameUi.Lilac, "Candy/poses/granny_point", "Granny's Orders", "coral", () => Show(12), -2, .04f, 1.45f);
            PicturePanel("Shop", 1308, 186, 262, 262, GameUi.Honey, "Candy/poses/bao_toss", "Shop", "yellow", () => Show(8), 2, .03f, 1.5f);
            PicturePanel("Wardrobe", 880, 470, 218, 190, GameUi.Sage, "Candy/poses/mai_wave", "Wardrobe", "teal", () => Show(6), -2, .04f, 1.6f);
            PicturePanel("Bag", 1116, 470, 218, 190, GameUi.Linen, null, "Bag", "lilac", () => Show(11), 1.5f, 0, 1, "Candy/items/gift");
            characterSign = PicturePanel("Awards", 1352, 470, 218, 190, GameUi.Terracotta, null, "Awards", "yellow", () => Show(7), -1.5f, 0, 1, "Candy/items/medal");
        }

        void SetHeroPose(int index, bool animate)
        {
            heroPoseIndex = (index % HeroPoses.Length + HeroPoses.Length) % HeroPoses.Length;
            var p = HeroPoses[heroPoseIndex];
            if (heroPose != null) { heroPose.sprite = GckArt.Load("Candy/poses/mai_" + p.pose); heroPose.name = "Pose Seamstress " + p.pose; }
            if (heroLine != null && heroLine.text != p.line)
            {
                heroLine.text = p.line;
                // Re-fit the speech card to the new line, like the demo's auto-height bubble.
                var card = heroLine.transform.parent as RectTransform;
                if (card != null && card.GetComponent<Image>() != null)
                {
                    int lines = Mathf.Max(1, Mathf.CeilToInt(p.line.Length * 16 * .56f / (210 - 36)));
                    float h = lines * 16 * 1.35f + 32;
                    float top = 128;
                    Fit(card.GetComponent<Image>(), 470 * K, top * K, 210 * K, h * K);
                    origins[card] = Fit(card.GetComponent<Image>(), 470 * K, top * K, 210 * K, h * K);
                    var o = origins[card];
                    heroLine.rectTransform.sizeDelta = new Vector2(heroLine.rectTransform.sizeDelta.x, (h - 30) * K);
                    heroLine.rectTransform.anchoredPosition = new Vector2(heroLine.rectTransform.anchoredPosition.x, -(o.y + 11 * K) - (h - 30) * K / 2);
                }
            }
            for (int i = 0; i < heroDots.Count; i++) if (heroDots[i] != null) heroDots[i].color = i == heroPoseIndex ? Hex("#FFC93C") : Cream;
            if (animate && heroPose != null && !Tw.Instant) { Tw.ScaleFrom(heroPose.transform, new Vector3(.92f, 1.08f, 1), .3f, Ease.OutBack); feel.Sound("pop", 1.1f, .6f); Juice.Hop(heroPose.rectTransform, 24); }
        }
        void NextHeroPose() => SetHeroPose(heroPoseIndex + 1, true);

        /// <summary>Square candy shortcut with an icon and an outlined caption.</summary>
        Button SideButton(string name, string label, string icon, string tint, float x, float y, Action action, int badge)
        {
            var root = U.Rect(page, name, x, y, 96, 124);
            var plate = GameUi.Sliced(root, "Candy/ui/square_" + tint, 4, 0, 88, 92, 40); plate.raycastTarget = true; plate.name = "Plate";
            var glyph = GckArt.Image(plate.transform, "Candy/icons/" + icon + "_ink", 20, 16, 48, 48, true); glyph.raycastTarget = false;
            var t = GameUi.OnColor(GameUi.Heading(root, label, -10, 92, 116, 32, 19)); t.raycastTarget = false;
            var b = root.gameObject.AddComponent<Button>(); b.targetGraphic = plate;
            b.onClick.AddListener(() => { if (modal != null) return; feel.Sound("click"); action(); });
            root.gameObject.AddComponent<ButtonFeel>().feel = feel;
            Badge(root, 70, -10, badge, name + " badge");
            return b;
        }

        /// <summary>Comic-book panel: coloured card, art clipped inside, ink frame on top and a ribbon tag. Clickable when action is set.</summary>
        RectTransform PicturePanel(string name, float x, float y, float w, float h, Color bg, string art, string label, string tagTint, Action action,
            float tilt = 0, float artTop = .05f, float artScale = 1.4f, string icon = null)
        {
            var root = U.Rect(page, name, x, y, w, h);
            root.localRotation = Quaternion.Euler(0, 0, tilt);
            var window = GameUi.Sliced(root, "Candy/ui/card_mask", 0, 0, w, h, 40); window.name = "Window"; window.color = bg; window.raycastTarget = true;
            window.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var dots = GckArt.Image(window.transform, "Candy/patterns/polka", 0, 0, w, h); dots.type = Image.Type.Tiled; dots.color = new Color(1, 1, 1, .45f); dots.pixelsPerUnitMultiplier = 1.6f; dots.name = "Pattern";
            if (art != null)
            {
                float aw = w * artScale;
                var pic = GckArt.Image(window.transform, art, (w - aw) / 2, h * artTop, aw, aw, true); pic.name = "Art"; pic.raycastTarget = false;
            }
            if (icon != null) { var ic = GckArt.Image(window.transform, icon, w / 2 - 52, 18, 104, 104, true); ic.raycastTarget = false; ic.name = "Icon"; }
            var frame = GameUi.Sliced(root, "Candy/ui/card_frame", 0, 0, w, h, 40); frame.name = "Frame"; frame.raycastTarget = false;
            if (!string.IsNullOrEmpty(label))
            {
                float tw = Mathf.Clamp(label.Length * 15 + 70, 170, w - 20), th = 58;
                var tag = GameUi.Sliced(root, "Candy/ui/ribbon_" + tagTint, 12, h - th - 12, tw, th, 110); tag.name = "Tag";
                GameUi.OnColor(GameUi.Heading(tag.transform, label, 14, 1, tw - 28, th - 12, 23));
            }
            if (action != null)
            {
                var b = root.gameObject.AddComponent<Button>(); b.targetGraphic = window; b.transition = Selectable.Transition.ColorTint;
                var c = b.colors; c.highlightedColor = new Color(1, .97f, .9f); c.pressedColor = new Color(.85f, .82f, .9f); c.fadeDuration = .08f; b.colors = c;
                b.onClick.AddListener(() => { if (modal != null) return; feel.Sound("click"); action(); });
                root.gameObject.AddComponent<ButtonFeel>().feel = feel;
                var relay = root.gameObject.AddComponent<PointerRelay>();
                relay.enter = _ => { feel.Sound("tick", 1.25f, .25f); Tw.Punch(root, .035f, .25f); };
            }
            return root;
        }

        /// <summary>Bottom tab bar: one fabric tab per page, the open page's tab is honey.</summary>
        Button NavTab(string name, string label, string icon, float x, int target, Action action)
        {
            var b = GameUi.PictureButton(page, label, "Kit/icon_" + icon, x, 788, 214, 92, () => { if (modal == null) action(); }, feel, screen == target, 27);
            b.name = name;
            return b;
        }

        /// <summary>A cut-out piece of the workshop. With an action it becomes a button with hover glow and press squash.</summary>
        GameObject Prop(string key, string name, Action action, bool hanging, Transform parent = null)
        {
            var box = WorkshopBoxes[key];
            var root = U.Rect(parent != null ? parent : page, name, box.x, box.y, box.width, box.height);
            if (hanging)
            {
                // Pivot on the top edge so the sign swings from its chains.
                root.pivot = new Vector2(.5f, 1);
                root.anchoredPosition = new Vector2(box.x + box.width / 2, -box.y);
            }
            Image glow = null;
            if (action != null)
            {
                var sprite = GckArt.Load("Workshop/" + key);
                float k = sprite != null ? box.width / sprite.rect.width : 1, pad = GlowPadding * k;
                glow = GckArt.Image(root, "Workshop/" + key + "_glow", -pad, -pad, box.width + pad * 2, box.height + pad * 2);
                glow.name = "Glow"; glow.color = new Color(1, 1, 1, 0);
            }
            var art = GckArt.Image(root, "Workshop/" + key, 0, 0, box.width, box.height);
            art.name = "Art";
            if (hanging) Sway(root, key.GetHashCode());
            if (action == null) return root.gameObject;

            art.raycastTarget = true;
            var button = root.gameObject.AddComponent<Button>(); button.targetGraphic = art;
            var colors = button.colors; colors.normalColor = Color.white; colors.highlightedColor = new Color(1, .97f, .88f);
            colors.pressedColor = new Color(.86f, .8f, .7f); colors.selectedColor = Color.white; colors.fadeDuration = .08f; button.colors = colors;
            button.onClick.AddListener(() => { if (modal != null) return; feel.Sound("click"); action(); });
            root.gameObject.AddComponent<ButtonFeel>().feel = feel;
            var relay = root.gameObject.AddComponent<PointerRelay>();
            relay.enter = _ => { if (glow != null) Tw.Fade(glow, .7f, .14f); feel.Sound("tick", 1.25f, .25f); };
            relay.exit = _ => { if (glow != null) Tw.Fade(glow, Highlighted(key) ? .45f : 0, .2f); };
            if (Highlighted(key)) glow.color = new Color(1, 1, 1, .45f);
            return root.gameObject;
        }

        /// <summary>The nav plank for the page that is open stays lit.</summary>
        bool Highlighted(string key) =>
            (key == "nav_orders" && screen == 0) || (key == "nav_quilt" && screen == 13) ||
            (key == "nav_bag" && screen == 11) || (key == "nav_help" && screen == 15);

        void Sway(RectTransform target, int seed)
        {
            if (feel.ReducedMotion || Tw.Instant) return;
            var random = new System.Random(seed);
            float period = 3.4f + (float)random.NextDouble() * 1.4f, amplitude = .9f + (float)random.NextDouble() * .5f;
            float phase = (float)random.NextDouble();
            void Loop()
            {
                if (target == null) return;
                Tw.Run(target, Tw.ChRotate, period, Ease.Linear,
                    t => target.localRotation = Quaternion.Euler(0, 0, Mathf.Sin((t + phase) * Mathf.PI * 2) * amplitude), Loop);
            }
            Loop();
        }

        /// <summary>Tab bar and the settings button, shared by the workshop and every menu page.</summary>
        void WorkshopNavigation()
        {
            // Only the pause sheet needs a corner back button; menu sheets close from their own corner.
            if (screen == 17) GameUi.RoundButton(page, "back", "Back", 16, 12, 100, Back, feel);
            if (screen != 12) GameUi.RoundButton(page, "gear", "Open settings", 1484, 14, 96, () => OpenSettings(18), feel, "indigo"); // the map shows only coins top-right
            if (screen == 17 || screen == 4 || screen == 12) return; // the hub and the map have their own controls
            float x0 = (1600 - (4 * 214 + 3 * 22)) / 2f;
            dailyPlank = NavTab("Daily", "Daily", "checklist", x0, 0, () => Show(0)).transform;
            NavTab("Quilt", "Quilt", "quilt", x0 + 236, 13, () => Show(13));
            NavTab("Bag", "Bag", "bag", x0 + 472, 11, () => Show(11));
            NavTab("Guide", "Guide", "book", x0 + 708, 15, () => Show(15));
            Badge(dailyPlank, 186, -14, Quests.Claimable(save.Data), "Daily badge");
        }

        /// <summary>Profile popover: a small stitched frame with four picture buttons.</summary>
        void BuildCharacterMenu()
        {
            characterMenuInput = U.Rect(page, "Character menu input", 0, 0, 1600, 900).gameObject;
            var input = characterMenuInput.transform;
            // Tapping anywhere else in the room closes the menu (top bar and tabs stay usable).
            var outside = U.Panel(input, "Outside character menu", 0, 0, 1600, 900, new Color(0, 0, 0, 0), false);
            outside.raycastTarget = true;
            var dismiss = outside.gameObject.AddComponent<Button>(); dismiss.transition = Selectable.Transition.None;
            dismiss.onClick.AddListener(() => SetCharacterMenu(false));
            const float px = 24, py = 126, pw = 380, ph = 470;
            var panel = GameUi.Sliced(input, "Kit/frame", px, py, pw, ph, 96); panel.name = "Character menu panel"; panel.raycastTarget = true;
            panel.rectTransform.pivot = new Vector2(.5f, 1); panel.rectTransform.anchoredPosition = new Vector2(px + pw / 2, -py);
            var head = GameUi.Sliced(panel.transform, "Kit/banner", 20, -40, pw - 40, 96, 110); head.name = "Menu banner";
            GameUi.OnColor(GameUi.Heading(head.transform, "Apprentice", 80, 4, pw - 200, 66, 28));
            var rows = new (string name, string pic, Action act)[] {
                ("Profile", "Kit/portrait", () => Profile(0)), ("Threads", "Items/thread_gold", () => Show(5)),
                ("Outfits", "Items/satchel", () => Show(6)), ("Awards", "Items/thimble", () => Show(7)) };
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                var b = GameUi.PictureButton(panel.transform, r.name, r.pic, 46, 74 + i * 92, pw - 92, 84, () => { if (modal == null) r.act(); }, feel, false, 26);
                b.name = r.name;
            }
            GameUi.RoundButton(panel.transform, "close", "Close profile menu", pw - 60, -24, 76, () => SetCharacterMenu(false), feel);
            Badge(panel.transform, pw - 80, 74 + 3 * 92 - 10, Achievements.Claimable(save.Data), "Achievement row badge");
        }

        void MenuRow(Transform parent, string name, float x, float y, float w, float h, Action action)
        {
            var im = U.Panel(parent, name, x, y, w, h, Color.white); im.raycastTarget = true;
            var b = im.gameObject.AddComponent<Button>(); b.targetGraphic = im;
            var c = b.colors; c.normalColor = new Color(1, 1, 1, 0); c.highlightedColor = new Color(1, .9f, .6f, .16f);
            c.pressedColor = new Color(1, .82f, .4f, .3f); c.selectedColor = new Color(1, 1, 1, 0); c.fadeDuration = .08f; b.colors = c;
            b.onClick.AddListener(() => { if (modal != null) return; feel.Sound("click"); action(); });
            im.gameObject.AddComponent<ButtonFeel>().feel = feel;
        }

        void SetCharacterMenu(bool open) => SetCharacterMenuState(open, false);
        void SetCharacterMenuState(bool open, bool instant)
        {
            if (screen != 4) return;
            if (!open)
            {
                if (characterMenuInput != null && characterMenuInput.activeSelf && !instant) feel.Sound("page", .9f, .5f);
                if (characterMenuInput != null) characterMenuInput.SetActive(false);
                return;
            }
            if (characterMenuInput == null) BuildCharacterMenu();
            if (characterMenuInput.activeSelf) return;
            characterMenuInput.SetActive(true);
            characterMenuInput.transform.SetAsLastSibling();
            if (instant) return;
            feel.Sound("page", 1.1f, .7f);
            var panel = characterMenuInput.transform.Find("Character menu panel");
            if (panel != null) Tw.ScaleFrom(panel, new Vector3(.6f, .6f, 1), .26f, Ease.OutBack);
            if (characterSign != null) Tw.Punch(characterSign, .06f, .25f);
        }

        /// <summary>Red counter dot pinned to a sign (so it swings with it).</summary>
        void Badge(Transform parent, float x, float y, int count, string name)
        {
            if (count <= 0 || parent == null) return;
            var dot = GckArt.Image(parent, "Play/badge_red", x, y, 40, 40);
            dot.name = name;
            GameUi.OnColor(GameUi.Heading(dot.transform, count.ToString(), 0, 1, 40, 36, 20));
            Tw.Pulse(dot.transform, .1f, .9f);
        }
    }
}
