using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MemoryShop.Presentation
{
    public sealed class FeelService : MonoBehaviour
    {
        public bool ReducedMotion;
        public float Volume = .65f;
        private AudioSource audioSource;
        private AudioClip soft, place, error, win;
        private void Awake()
        {
            audioSource = gameObject.AddComponent<AudioSource>(); audioSource.playOnAwake = false;
            soft = Tone(480, .06f, .12f); place = Tone(660, .12f, .22f); error = Tone(180, .10f, .12f); win = Tone(880, .45f, .18f, true);
        }
        private static AudioClip Tone(float hz, float duration, float volume, bool chord = false)
        {
            int count = (int)(44100 * duration); var data = new float[count];
            for (int i = 0; i < count; i++) { float t = i / 44100f; float envelope = Mathf.Min(t / .008f, 1) * Mathf.Pow(1 - t / duration, 2); data[i] = Mathf.Sin(2 * Mathf.PI * hz * t) * envelope * volume; if (chord) data[i] += Mathf.Sin(2 * Mathf.PI * hz * 1.25f * t) * envelope * volume * .4f; }
            var clip = AudioClip.Create("Soft stitch", count, 1, 44100, false); clip.SetData(data, 0); return clip;
        }
        public void Sound(string kind)
        {
            if (Volume <= 0) return;
            audioSource.PlayOneShot(kind == "place" ? place : kind == "error" ? error : kind == "win" ? win : soft, Volume);
        }
        public void Pop(Transform target, float strength = .06f) { if (!ReducedMotion && target != null) StartCoroutine(PopRoutine(target, strength)); }
        private IEnumerator PopRoutine(Transform t, float strength)
        {
            for (float time = 0; time < .22f && t != null; time += Time.unscaledDeltaTime) { t.localScale = Vector3.one * (1 + Mathf.Sin(time / .22f * Mathf.PI) * strength); yield return null; }
            if (t != null) t.localScale = Vector3.one;
        }
        public void Fade(CanvasGroup group)
        {
            if (ReducedMotion) return; StartCoroutine(FadeRoutine(group));
        }
        private IEnumerator FadeRoutine(CanvasGroup group)
        {
            group.alpha = 0;
            for (float time = 0; time < .18f && group != null; time += Time.unscaledDeltaTime) { group.alpha = Mathf.SmoothStep(0, 1, time / .18f); yield return null; }
            if (group != null) group.alpha = 1;
        }
        private void OnDestroy() { Destroy(soft); Destroy(place); Destroy(error); Destroy(win); }
    }
    public sealed class ButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public FeelService feel;
        public void OnPointerEnter(PointerEventData e) { if (GetComponent<Button>().interactable && !feel.ReducedMotion) transform.localScale = Vector3.one * 1.025f; }
        public void OnPointerExit(PointerEventData e) => transform.localScale = Vector3.one;
        public void OnPointerDown(PointerEventData e) { if (GetComponent<Button>().interactable && !feel.ReducedMotion) transform.localScale = Vector3.one * .975f; }
        public void OnPointerUp(PointerEventData e) => transform.localScale = Vector3.one;
    }
}
