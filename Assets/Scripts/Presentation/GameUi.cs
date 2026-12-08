using System;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryShop.Presentation
{
    /// <summary>Authored frames with real controls, shared spacing and game typography.
    /// Frames and buttons are 9-sliced so the wood and bolts never stretch.</summary>
    public static class GameUi
    {
        // Candy Quilt palette: navy ink outlines, cream sheets, sunflower for the main action, coral ribbons, teal for "done".
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        public static readonly Color Ink = Hex("#1E1B4B");
        public static readonly Color Parchment = Hex("#3A3566");      // body text on cream
        public static readonly Color Sub = Hex("#77729F");            // secondary text
        public static readonly Color Linen = Hex("#FFF6E3");
        public static readonly Color Honey = Hex("#FFC93C");
        public static readonly Color HoneyText = Hex("#C98400");
        public static readonly Color Terracotta = Hex("#FF7A6B");
        public static readonly Color Sage = Hex("#2EC4B6");
        public static readonly Color Sky = Hex("#3FB0F0");
        public static readonly Color Lilac = Hex("#B48CF2");
        public static readonly Color Night = Hex("#2E2A7A");

        public static void LoadFonts()
        {
            // Headings: Baloo 2 (its Vietnamese diacritics stay readable). Body copy: Nunito, like the Candy Quilt demo.
            UIFactory.HeadingFont = Resources.Load<Font>("Fonts/GameBody") ?? Resources.Load<Font>("Fonts/Interface") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            UIFactory.Font = Resources.Load<Font>("Fonts/Nunito-Bold") ?? UIFactory.HeadingFont;
        }

        /// <summary>ALL-CAPS strings become sentence case ("ORDER BOOK" → "Order book"); mixed-case text is left alone.</summary>
        public static string Nice(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            bool letters = false;
            foreach (char c in text) { if (char.IsLower(c)) return text; if (char.IsLetter(c)) letters = true; }
            if (!letters) return text;
            var lower = text.ToLowerInvariant().ToCharArray();
            for (int i = 0; i < lower.Length; i++) if (char.IsLetter(lower[i])) { lower[i] = char.ToUpperInvariant(lower[i]); break; }
            return new string(lower);
        }

        public static Text Heading(Transform parent, string text, float x, float y, float w, float h, int size = 32)
        {
            var label = UIFactory.Label(parent, Nice(text), x, y, w, h, Mathf.RoundToInt(size * 1.08f), Ink, TextAnchor.MiddleCenter);
            label.font = UIFactory.HeadingFont ?? UIFactory.Font;
            label.fontStyle = FontStyle.Bold;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        /// <summary>Cream lettering for ribbons, badges and coloured tags.</summary>
        public static Text OnColor(Text label)
        {
            if (label == null) return null;
            label.color = Color.white;
            Outlined(label, 2.6f);
            return label;
        }

        /// <summary>Thick navy outline around a label (the candy "sticker" lettering).</summary>
        public static Text Outlined(Text label, float width = 3f)
        {
            if (label == null) return null;
            foreach (var old in label.GetComponents<Shadow>()) UnityEngine.Object.Destroy(old);
            // Two offset outlines read as one thick, round stroke.
            var a = label.gameObject.AddComponent<Outline>(); a.effectColor = Ink; a.effectDistance = new Vector2(width, -width);
            var b = label.gameObject.AddComponent<Outline>(); b.effectColor = Ink; b.effectDistance = new Vector2(width * .7f, width * .7f);
            var drop = label.gameObject.AddComponent<Shadow>(); drop.effectColor = Ink; drop.effectDistance = new Vector2(0, -width * 1.6f);
            return label;
        }

        /// <summary>Image drawn 9-sliced. Borders come from the importer; multiplier shrinks them for small rects.</summary>
        public static Image Sliced(Transform parent, string path, float x, float y, float w, float h, float borderPixels)
        {
            var image = GckArt.Image(parent, path, x, y, w, h);
            var sp = image.sprite;
            if (sp != null && sp.border.sqrMagnitude > 0)
            {
                image.type = Image.Type.Sliced;
                image.fillCenter = true;
                if (sp.name.StartsWith("panel_") || sp.name.StartsWith("ribbon_") || sp.name.StartsWith("btn_") || sp.name.StartsWith("tab_") ||
                    sp.name.StartsWith("bar_") || sp.name == "chip_dark" || sp.name.StartsWith("card_") || sp.name.StartsWith("square_") ||
                    sp.name == "bubble" || sp.name == "order_card" || sp.name == "shelf")
                {
                    // Candy kit: keep the art's own proportions. Strips (buttons, ribbons, bars) scale with their height;
                    // boxes only shrink when the rect is too small for the corners.
                    var b = sp.border; bool strip = b.y + b.w < 1 || sp.name.StartsWith("btn_");
                    float m = strip ? sp.rect.height / Mathf.Max(h, 1) : 1;
                    m = Mathf.Max(m, (b.x + b.z) / Mathf.Max(w * .96f, 1), (b.y + b.w) / Mathf.Max(h * .96f, 1));
                    if (sp.name.StartsWith("panel_") && Mathf.Min(w, h) > 260) m = Mathf.Max(m, 1.15f);
                    image.pixelsPerUnitMultiplier = Mathf.Max(.35f, m);
                    // Stitched edges repeat instead of stretching.
                    if (sp.name.StartsWith("panel_") || sp.name.StartsWith("ribbon_")) image.type = Image.Type.Tiled;
                }
                else
                {
                    float needed = borderPixels * 2 / Mathf.Max(Mathf.Min(h, w) * .9f, 1);
                    image.pixelsPerUnitMultiplier = Mathf.Max(1, needed);
                }
            }
            return image;
        }

        /// <summary>Linen sheet with a stitched edge, a soft shadow and a terracotta ribbon carrying the title.</summary>
        public static RectTransform Frame(Transform parent, string title, float x, float y, float w, float h)
        {
            var frame = Sliced(parent, "Kit/frame", x, y, w, h, 96);
            frame.name = title + " panel"; frame.raycastTarget = true;
            string nice = Nice(title);
            float rh = 92, rw = Mathf.Clamp(nice.Length * 20f + 120, 330, Mathf.Min(w * .8f, 640));
            var ribbon = Sliced(frame.transform, "Kit/banner", (w - rw) / 2, -46, rw, rh, 110);
            ribbon.name = "Title plate"; ribbon.rectTransform.localRotation = Quaternion.Euler(0, 0, 1.2f);
            var label = OnColor(Heading(ribbon.transform, nice, 30, 2, rw - 60, rh * .82f, h < 450 ? 31 : 34));
            label.resizeTextForBestFit = true; label.verticalOverflow = VerticalWrapMode.Truncate; label.resizeTextMinSize = 18; label.resizeTextMaxSize = label.fontSize;
            return frame.rectTransform;
        }

        static Sprite disabledSprite;
        public static Button Button(Transform parent, string text, float x, float y, float w, float h, Action action,
            FeelService feel, bool primary = false, int size = 25)
        {
            var image = Sliced(parent, primary ? "Kit/btn_primary" : "Kit/btn_secondary", x, y, w, h, 46);
            image.name = text; image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            // Locked buttons switch to grey cloth instead of a muddy tint.
            if (disabledSprite == null) disabledSprite = GckArt.Load("Kit/btn_disabled");
            button.transition = Selectable.Transition.SpriteSwap;
            var states = button.spriteState; states.disabledSprite = disabledSprite; button.spriteState = states;
            // The fabric has a 10% lip at the bottom: centre the label on the face, not on the whole sprite.
            float lip = h * .17f;
            var label = Heading(image.transform, text, 12, 2, w - 24, h - lip - 4, Mathf.Max(size, 19));
            label.resizeTextForBestFit = true; label.verticalOverflow = VerticalWrapMode.Truncate; label.resizeTextMinSize = Mathf.Min(15, label.fontSize); label.resizeTextMaxSize = label.fontSize;
            button.onClick.AddListener(() => { feel?.Sound("click"); action?.Invoke(); });
            if (feel != null) image.gameObject.AddComponent<ButtonFeel>().feel = feel;
            return button;
        }

        /// <summary>Sage "confirm/claim" variant of a button.</summary>
        public static Button SageButton(Button button)
        {
            if (button == null) return null;
            var image = button.targetGraphic as Image; if (image != null) image.sprite = GckArt.Load("Kit/btn_sage");
            if (image != null) image.pixelsPerUnitMultiplier = image.sprite != null ? image.sprite.rect.height / Mathf.Max(image.rectTransform.rect.height, 1) : 1;
            OnColor(button.GetComponentInChildren<Text>());
            return button;
        }

        /// <summary>Small stitched icon glyph (Kit/icon_*) on a cream fabric button.</summary>
        public static Button IconButton(Transform parent, string icon, string name, float x, float y, float w, float h, Action action, FeelService feel, string caption = null)
        {
            var b = Button(parent, "", x, y, w, h, action, feel);
            b.name = name;
            var sq = b.targetGraphic as Image; if (sq != null) { sq.sprite = GckArt.Load("Candy/ui/square_cream"); sq.type = Image.Type.Sliced; sq.pixelsPerUnitMultiplier = Mathf.Max(1, 84f / Mathf.Max(Mathf.Min(w, h) * .96f, 1)); }
            float face = h * .86f, s = caption == null ? Mathf.Min(w, face) * .56f : Mathf.Min(w, face) * .40f;
            var glyph = GckArt.Image(b.transform, "Kit/icon_" + icon, (w - s) / 2, caption == null ? (face - s) / 2 : face * .12f, s, s, true);
            glyph.name = "Icon";
            if (caption != null)
            {
                var t = UIFactory.Label(b.transform, caption, 2, face * .50f, w - 4, face * .50f, 17, Ink, TextAnchor.MiddleCenter);
                t.fontStyle = FontStyle.Bold; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.font = UIFactory.HeadingFont ?? UIFactory.Font;
            }
            return b;
        }

        /// <summary>Round cream fabric button with a honey rim and a stitched icon (back, close, gear, pause…).</summary>
        public static Button RoundButton(Transform parent, string icon, string name, float x, float y, float size, Action action, FeelService feel, string tint = "cream")
        {
            var image = GckArt.Image(parent, "Candy/ui/round_" + tint, x, y, size, size); image.name = name; image.raycastTarget = true;
            var b = image.gameObject.AddComponent<Button>(); b.targetGraphic = image;
            var c = b.colors; c.highlightedColor = new Color(1, .97f, .88f); c.pressedColor = new Color(.86f, .8f, .7f); c.fadeDuration = .08f; b.colors = c;
            float s = size * .44f;
            bool light = tint == "indigo" || tint == "coral" || tint == "teal" || tint == "lilac";
            var glyph = GckArt.Image(image.transform, "Candy/icons/" + icon + (light ? "_white" : "_ink"), (size - s) / 2, size * .43f - s / 2, s, s, true); glyph.name = "Icon"; glyph.raycastTarget = false;
            b.onClick.AddListener(() => { feel?.Sound("click"); action?.Invoke(); });
            if (feel != null) image.gameObject.AddComponent<ButtonFeel>().feel = feel;
            return b;
        }

        /// <summary>Fabric button with a picture on the left of its label (pictures are Resources/Gck paths).</summary>
        public static Button PictureButton(Transform parent, string label, string picture, float x, float y, float w, float h, Action action, FeelService feel, bool primary = false, int size = 24)
        {
            var b = Button(parent, label, x, y, w, h, action, feel, primary, size);
            float face = h * .9f, s = face * .62f;
            var t = b.GetComponentInChildren<Text>(); if (t != null) t.rectTransform.offsetMin += new Vector2(s * .95f, 0);
            var pic = GckArt.Image(b.transform, picture, 16, (face - s) / 2, s, s, true); pic.name = "Picture"; pic.raycastTarget = false;
            return b;
        }

        public static Button Icon(Transform parent, string asset, string name, float x, float y, float size, Action action, FeelService feel)
            => RoundButton(parent, asset == "close" ? "close" : asset == "back" ? "back" : asset, name, x, y, size, action, feel);

        /// <summary>Cream paper speech bubble with a stitched border and a painted tail.</summary>
        public static RectTransform Bubble(Transform parent, string name, float x, float y, float w, float h, float tailX, bool tailDown)
        {
            var root = UIFactory.Rect(parent, name, x, y, w, h);
            var tail = GckArt.Image(root, "Play/bubble_tail", tailX - 24, tailDown ? h - 10 : -34, 48, 40);
            tail.name = "Bubble tail";
            if (!tailDown) tail.rectTransform.localScale = new Vector3(1, -1, 1);
            var body = Sliced(root, "Play/bubble", 0, 0, w, h, 44);
            body.name = "Bubble"; body.raycastTarget = true;
            return root;
        }

        public static Slider Volume(Transform parent, string name, float x, float y, float w, float h, float value, Action<float> changed)
        {
            var rt = UIFactory.Rect(parent, name, x, y, w, h); var hit = rt.gameObject.AddComponent<Image>(); hit.color = Color.clear; hit.raycastTarget = true;
            var slider = rt.gameObject.AddComponent<Slider>(); slider.targetGraphic = hit; slider.transition = Selectable.Transition.None;
            var rail = UIFactory.Panel(rt, "Rail", 0, h * .32f, w, h * .36f, Ink); rail.raycastTarget = false;
            var fillArea = UIFactory.Rect(rt, "Fill area", 7, h * .32f + 5, w - 14, h * .36f - 10);
            var fill = UIFactory.Panel(fillArea, "Fill", 0, 0, w - 14, h * .36f - 10, Sage);
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            var travel = UIFactory.Rect(rt, "Handle travel", h * .28f, 0, w - h * .56f, h);
            var knob = UIFactory.Panel(travel, "Knob", 0, h * .15f, h * .56f, h * .70f, Linen);
            knob.rectTransform.pivot = new Vector2(.5f, .5f); knob.rectTransform.anchoredPosition = Vector2.zero;
            knob.rectTransform.sizeDelta = new Vector2(h * .56f, -h * .30f);
            knob.raycastTarget = false; var ko = knob.gameObject.AddComponent<Outline>(); ko.effectColor = Ink; ko.effectDistance = new Vector2(3, -3);
            slider.fillRect = fill.rectTransform; slider.handleRect = knob.rectTransform; slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0; slider.maxValue = 1; slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v => changed(v)); return slider;
        }
    }
}

namespace MemoryShop.Presentation
{
    /// <summary>Keeps a sheet's shadow in step with the sheet's entrance scale tween.</summary>
    public sealed class FollowScale : MonoBehaviour
    {
        public Transform target;
        void LateUpdate() { if (target == null) { Destroy(gameObject); return; } if (transform.localScale != target.localScale) transform.localScale = target.localScale; if (!target.gameObject.activeInHierarchy) gameObject.SetActive(false); }
    }
}
