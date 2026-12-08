using UnityEngine;
using UnityEngine.UI;
using U = MemoryShop.Presentation.UIFactory;

namespace MemoryShop.Presentation
{
    public sealed partial class GckGameApp
    {
        bool settingsOpen;
        int settingsTab = 18;
        Text volumeValue, musicValue, sfxValue, uiValue, motionValue, analyticsValue;

        void OpenSettings(int target)
        {
            if (settingsOpen) { settingsTab = target; return; }
            CloseModal(); settingsTab = target; settingsOpen = true;
            modal = U.Rect(root, "Settings overlay", 0, 0, 1600, 900);
            // Tapping the dimmed table closes the sheet (it is the overlay's back control).
            var shield = U.Panel(modal, "Settings back", 0, 0, 1600, 900, new Color(30 / 255f, 27 / 255f, 75 / 255f, .55f), false); shield.raycastTarget = true;
            var sb = shield.gameObject.AddComponent<Button>(); sb.transition = Selectable.Transition.None; sb.onClick.AddListener(CloseModal);
            if (page != null) { var group = page.GetComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false; }
            // Pause.dc.html settings sheet: left 390, top 110, 500 wide, padding 64/40/34, gap 20.
            // 2026-12-08: four sound channels (Sound = master, Music, Effects, Buttons) at a 64 px row pitch.
            var panel = Box(modal, "Candy/ui/panel_cream", 390, 42, 500, 636); panel.name = "Settings sheet"; panel.raycastTarget = true;
            Tw.ScaleFrom(panel.transform, Vector3.one * .92f, .25f, Ease.OutBack); feel.Sound("page");
            RibbonTitle(panel.transform, "Settings", "teal", 500, 36);
            var o = O(panel.transform);
            void VolumeRow(string label, string name, float y, float value, System.Action<float> set, out Text readout, string preview)
            {
                T(panel.transform, label, 40, y, 300, 27, 22, Ink);
                readout = T(panel.transform, "", 330, y, 120, 27, 18, Sub, TextAnchor.MiddleRight, false);
                float lastPreview = -1;
                GameUi.Volume(panel.transform, name, 40 * K + o.x, (y + 31) * K + o.y, 410 * K, 40, value, v =>
                {
                    set(v); ApplySettings(); RefreshSettingsLabels();
                    // a small sample of the channel while dragging, so the player hears the level they pick
                    if (preview != null && Time.unscaledTime - lastPreview > .18f) { lastPreview = Time.unscaledTime; feel.Sound(preview); }
                });
            }
            VolumeRow("Sound", "Master volume", 60, save.Data.soundVolume, v => save.Data.soundVolume = v, out volumeValue, "pop");
            VolumeRow("Music", "Music volume", 124, save.Data.musicVolume, v => save.Data.musicVolume = v, out musicValue, null);
            VolumeRow("Effects", "Effects volume", 188, save.Data.sfxVolume, v => save.Data.sfxVolume = v, out sfxValue, "stitch");
            VolumeRow("Buttons", "Buttons volume", 252, save.Data.uiVolume, v => save.Data.uiVolume = v, out uiValue, "click");
            T(panel.transform, "Gentle motion", 40, 322, 300, 27, 22, Ink);
            T(panel.transform, "Fewer bounces and wiggles", 40, 349, 300, 18, 14, Sub, TextAnchor.MiddleLeft, false);
            (motionSwitch, motionKnob) = Toggle(panel.transform, "Reduced motion toggle", 322, () => save.Data.reducedMotion = !save.Data.reducedMotion);
            T(panel.transform, "Vibration", 40, 386, 300, 27, 22, Ink);
            T(panel.transform, "A little buzz on phones", 40, 413, 300, 18, 14, Sub, TextAnchor.MiddleLeft, false);
            (buzzSwitch, buzzKnob) = Toggle(panel.transform, "Vibration toggle", 386, () => { save.Data.vibration = !save.Data.vibration; if (save.Data.vibration) feel.Vibrate(FeelService.Buzz.Light); });
            // Reset progress (same row style as the toggles): start over as a brand-new player, after a confirm.
            T(panel.transform, "Reset progress", 40, 450, 300, 27, 22, Ink);
            T(panel.transform, "Start again as a new player", 40, 477, 300, 18, 14, Sub, TextAnchor.MiddleLeft, false);
            Btn(panel.transform, "Reset", "coral", 330, 450, 120, 46, 18, ConfirmResetProgress, false).name = "Reset progress";
            Btn(panel.transform, "Done", "yellow", 40, 526, 410, 66, 26, CloseModal, false).name = "Settings done";
            RefreshSettingsLabels();
        }
        Image motionSwitch, motionKnob, buzzSwitch, buzzKnob;
        /// <summary>Candy on/off switch (84 × 46, knob 32) at the right of a settings row.</summary>
        (Image, Image) Toggle(Transform panel, string name, float y, System.Action flip)
        {
            var sw = Pill(panel, name, 366, y, 84, 46, Hex("#D9D6EA"), Ink, -1, 4);
            var knob = Pill(sw.transform, "Knob", 4, 3, 32, 32, Color.white, Ink, -1, 3);
            var b = sw.gameObject.AddComponent<Button>(); b.targetGraphic = sw; sw.raycastTarget = true;
            b.onClick.AddListener(() => { flip(); ApplySettings(); RefreshSettingsLabels(); feel.Sound("tick"); });
            return (sw, knob);
        }
        void PaintToggle(Image sw, Image knob, bool on)
        {
            if (sw == null) return;
            var f = sw.transform.Find("Fill"); if (f != null) f.GetComponent<Image>().color = on ? Hex("#2EC4B6") : Hex("#D9D6EA");
            if (knob != null) { var rt = knob.rectTransform; rt.anchoredPosition = new Vector2((4 + (on ? 42 : 4) + 16) * K, rt.anchoredPosition.y); }
        }

        void RefreshSettingsLabels()
        {
            if (volumeValue != null) volumeValue.text = Mathf.RoundToInt(save.Data.soundVolume * 100) + "%";
            if (musicValue != null) musicValue.text = Mathf.RoundToInt(save.Data.musicVolume * 100) + "%";
            if (sfxValue != null) sfxValue.text = Mathf.RoundToInt(save.Data.sfxVolume * 100) + "%";
            if (uiValue != null) uiValue.text = Mathf.RoundToInt(save.Data.uiVolume * 100) + "%";
            if (motionValue != null) motionValue.text = save.Data.reducedMotion ? "Reduced" : "Full";
            PaintToggle(motionSwitch, motionKnob, save.Data.reducedMotion);
            PaintToggle(buzzSwitch, buzzKnob, save.Data.vibration);
            if (analyticsValue != null) analyticsValue.text = save.Data.analyticsConsent ? "On" : "Off";
        }

        void CloseModal()
        {
            bool wasSettings = settingsOpen; settingsOpen = false;
            if (modal != null) { modal.gameObject.SetActive(false); Destroy(modal.gameObject); }
            modal = null;
            // The intro story hides the page under it; whichever way the popup closes, the page comes back.
            if (storyHiddenPage != null) { storyHiddenPage.gameObject.SetActive(true); storyHiddenPage = null; }
            if (page != null) { var group = page.GetComponent<CanvasGroup>(); if (group != null) { group.interactable = true; group.blocksRaycasts = true; } }
            if (wasSettings && !save.Save()) Toast("Couldn't save settings. Please try again.");
            volumeValue = musicValue = sfxValue = uiValue = motionValue = analyticsValue = null; motionSwitch = motionKnob = buzzSwitch = buzzKnob = null;
        }
    }
}
