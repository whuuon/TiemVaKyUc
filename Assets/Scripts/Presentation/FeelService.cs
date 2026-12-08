using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// Game feel: recorded sound effects (Resources/Audio/SFX, Cozy SFX pack; SoundBank synth as fallback), the background track from Resources/Audio/music_main, pitch variation,
    /// and UI juice helpers (sparks, floating text, confetti). Respects volume and reduced motion.
    /// </summary>
    public sealed class FeelService : MonoBehaviour
    {
        bool reducedMotion;
        public bool ReducedMotion { get => reducedMotion; set { reducedMotion = value; Tw.Instant = value; } }
        public float Volume = .65f;
        AudioSource[] voices;
        int nextVoice;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly HashSet<string> recorded = new HashSet<string>(); // keys replaced by a real file in Resources/Audio
        const int Rate = 44100, MusicRate = 22050;
        static readonly string[] SfxKeys = { "click", "tick", "pop", "pick", "place", "stamp", "flip", "stitch", "oops", "back", "snip", "page", "coin", "sparkle", "keepsake", "complete", "bell", "story_arrive", "story_sigh", "story_yes" };
        static readonly string[] MusicKeys = { "workshop", "mending", "album" };

        // Sounds and music are synthesised by SoundBank on a worker thread (a couple of seconds of maths),
        // then turned into AudioClips on the main thread in Update(). Until then Sound() is silent.
        Dictionary<string, float[]> pendingFx;
        float[][] pendingMusic;
        readonly AudioClip[] recordedMusic = new AudioClip[3];
        readonly object gate = new object();

        void Awake()
        {
            voices = new AudioSource[10];
            voiceKind = new string[voices.Length]; voiceEnd = new float[voices.Length];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>(); voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0; voices[i].priority = 64; // 2D UI sounds, above default priority so the music never steals them
            }
            // Sound effects (2026-12-08): recorded clips from the "Cozy SFX" pack in Assets/Resources/Audio/SFX/sfx_<key>
            // (picked and loudness-matched per cue; mapping in Docs/AUDIO_SFX_MAP.md). Any key without a file falls back
            // to the SoundBank synth. Music: music_workshop / music_mending / music_album / music_main in Resources/Audio/.
            foreach (var key in SfxKeys)
            {
                var c = Resources.Load<AudioClip>("Audio/SFX/sfx_" + key);
                if (c == null) c = Resources.Load<AudioClip>("Audio/sfx_" + key);
                if (c != null) { c.LoadAudioData(); clips[key] = c; recorded.Add(key); } // load now so the first play has no delay
            }
            for (int i = 0; i < MusicKeys.Length; i++) recordedMusic[i] = Resources.Load<AudioClip>("Audio/music_" + MusicKeys[i]);
            // Background music (2026-12-01): one recorded track for the whole game, softened offline
            // ("Adventures in Adventureland", Kevin MacLeod, CC BY 4.0, credited in Docs/AUDIO_NOTES.md).
            mainMusic = Resources.Load<AudioClip>("Audio/music_main");
            synthMusic = mainMusic == null;
            if (mainMusic != null) StartMainMusic();
#if UNITY_WEBGL && !UNITY_EDITOR
            BuildAll(); // no threads on WebGL
#else
            new System.Threading.Thread(BuildAll) { IsBackground = true, Name = "Dear Threads sound bank" }.Start();
#endif
        }

        void BuildAll()
        {
            try
            {
                if (recorded.Count < SfxKeys.Length) // synthesise only when some cue has no recorded file
                {
                    var fx = SoundBank.BuildEffects(Rate);
                    lock (gate) pendingFx = fx;
                }
                if (!synthMusic) return; // the recorded main track is used instead
                var music = new float[3][];
                for (int i = 0; i < 3; i++) if (recordedMusic[i] == null) music[i] = SoundBank.BuildMusic((SoundBank.Track)i, MusicRate);
                lock (gate) pendingMusic = music;
            }
            catch (Exception e) { Debug.LogWarning("[Audio] Sound bank failed: " + e.Message); }
        }

        static AudioClip Clip(string name, float[] data, int rate)
        {
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Plays a named sound (cute set, 2026-12-01). Call sites keep their names; each action has its own
        /// little instrument: click (bubble pip), tick (xylophone, one of four happy notes), pop (water drop),
        /// pick (music-box grace note), place (marimba boop + twinkle), stamp (boing), swish → flip (slide whistle),
        /// paint-stroke ticks → stitch (glockenspiel up the scale), error → oops, back → back (whistle down),
        /// snip, page, coin, flying coins → rising pops, sparkle (harp glissando), keepsake, win → complete, bell.
        /// "hover" is silent on purpose.
        /// </summary>
        static readonly float[] HappyNotes = { 1f, 1.1225f, 1.2599f, 1.4983f }; // do re mi sol
        public void Sound(string kind, float pitch = 1, float gain = 1, bool exact = false)
        {
            if (Volume <= 0 || voices == null) return;
            switch (kind)
            {
                case "hover": return;
                case "tick":
                    if (exact) { kind = "stitch"; pitch = Mathf.Clamp(pitch, .5f, 2.2f); } // paint strokes climb a scale
                    else { pitch *= HappyNotes[UnityEngine.Random.Range(0, HappyNotes.Length)]; exact = true; }
                    break;
                case "place": if (pitch <= .85f) kind = "stamp"; pitch = 1; break;
                case "swish": kind = "flip"; break;
                case "error": case "undo": kind = "oops"; pitch = 1; break;
                case "snip": pitch = Mathf.Clamp(pitch, .9f, 1.15f); break;
                case "coin": if (exact) { kind = "pop"; gain *= .8f; } break; // coins flying into the purse, rising
                case "win": kind = "complete"; pitch = 1; break;
                case "pick": pitch = Mathf.Clamp(pitch, .95f, 1.25f); break;
            }
            if (!clips.TryGetValue(kind, out var clip)) return;

            // Channels (a code-side mixer): Sound slider = master over everything, then Effects or Buttons.
            float channel = IsUi(kind) ? UiVolume : SfxVolume;
            if (channel <= 0) return;

            // Anti-spam: the same cue can't restart within its cooldown, and only a few copies ring at once,
            // so fast tapping or fast painting never turns into a harsh pile-up.
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(kind, out var last) && now - last < Cooldown(kind)) return;
            int playing = 0, max = MaxCopies(kind);
            for (int i = 0; i < voices.Length; i++) if (voiceKind[i] == kind && voiceEnd[i] > now) playing++;
            if (playing >= max) return;
            lastPlayed[kind] = now;

            if (kind == "complete") Duck(.3f, 2.2f);
            else if (kind == "sparkle" || kind == "keepsake") Duck(.55f, 1.2f);
            else if (kind == "coin" || kind == "bell") Duck(.7f, .7f);

            int slot = FreeVoice(now);
            var v = voices[slot];
            // exact: keep the pitch; otherwise a small playful wobble so repeats never sound identical.
            v.pitch = exact ? pitch : pitch * UnityEngine.Random.Range(.95f, 1.05f);
            float wobble = UnityEngine.Random.Range(.92f, 1f); // ±~4% loudness so repeats breathe
            v.PlayOneShot(clip, Volume * channel * gain * wobble * SfxGain);
            voiceKind[slot] = kind; voiceEnd[slot] = now + clip.length / Mathf.Max(.1f, Mathf.Abs(v.pitch));
        }

        /// <summary>Effects channel volume (0..1) and Buttons channel volume (0..1), both under the master Volume.</summary>
        public float SfxVolume = 1, UiVolume = 1;
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        string[] voiceKind; float[] voiceEnd;

        static bool IsUi(string kind) => kind == "click" || kind == "tick" || kind == "back" || kind == "page";

        static float Cooldown(string kind)
        {
            switch (kind)
            {
                case "stitch": case "pop": return .03f;          // painting strokes and flying coins come in quick runs
                case "complete": case "keepsake": case "sparkle": case "bell": return .25f;
                default: return .05f;
            }
        }

        static int MaxCopies(string kind)
        {
            switch (kind)
            {
                case "complete": case "keepsake": case "bell": case "story_arrive": case "story_sigh": case "story_yes": return 1;
                case "sparkle": case "coin": case "oops": return 2;
                default: return 3;
            }
        }

        /// <summary>Round-robin over the pooled AudioSources, skipping one that is still ringing if a quiet one exists.</summary>
        int FreeVoice(float now)
        {
            for (int k = 0; k < voices.Length; k++)
            {
                int i = (nextVoice + k) % voices.Length;
                if (voiceEnd[i] <= now) { nextVoice = (i + 1) % voices.Length; return i; }
            }
            int pick = nextVoice; nextVoice = (nextVoice + 1) % voices.Length; return pick;
        }

        /// <summary>Kept for ButtonFeel; hover is silent in the "knitting afternoon" palette.</summary>
        public void Hover() { }

        // ---------------------------------------------------------------- music
        // Three loops (SoundBank): Workshop (title, hub, map, shop), Mending (while a puzzle is on screen),
        // Album (Memory Album + Letters). They cross-fade, duck under the order-complete phrase, and the shop
        // door bell rings when the shop opens.
        readonly AudioSource[] music = new AudioSource[3];
        float musicVolume, duckLevel = 1, duckUntil, moodCheck;
        int mood, lastScreen = -1;
        GckGameApp app; System.Reflection.FieldInfo screenField;
        const float MusicGain = .3f, MainMusicGain = 1f, PuzzleMusicLevel = .75f;
        AudioClip mainMusic; AudioSource mainSource; bool synthMusic = true;
        const float SfxGain = .8f;
        const int ShopScreen = 8, AlbumScreen = 13;

        /// <summary>Music volume from Settings (0..1). Safe to call every frame from a slider.</summary>
        public void SetMusic(float volume) { musicVolume = Mathf.Clamp01(volume); }

        /// <summary>The Sound (master) slider also scales the music; at the default 65% the music plays exactly as before.</summary>
        float MasterForMusic => Mathf.Clamp(Volume / .65f, 0, 1.5f);

        void Duck(float level, float seconds) { duckLevel = Mathf.Min(duckLevel, level); duckUntil = Time.unscaledTime + seconds; }

        int CurrentScreen()
        {
            if (app == null)
            {
                app = GetComponent<GckGameApp>(); if (app == null) app = FindObjectOfType<GckGameApp>();
                if (app != null) screenField = typeof(GckGameApp).GetField("screen", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            }
            if (app == null || screenField == null) return -1;
            try { return (int)screenField.GetValue(app); } catch { return -1; }
        }

        void Update()
        {
            if (pendingFx != null || pendingMusic != null)
            {
                Dictionary<string, float[]> fx; float[][] tunes;
                lock (gate) { fx = pendingFx; tunes = pendingMusic; pendingFx = null; pendingMusic = null; }
                if (fx != null) foreach (var kv in fx) if (!recorded.Contains(kv.Key)) clips[kv.Key] = Clip(kv.Key, kv.Value, Rate);
                if (tunes != null) StartMusic(tunes);
            }

            float now = Time.unscaledTime;
            if (now >= moodCheck)
            {
                moodCheck = now + .25f;
                int screen = CurrentScreen();
                var puzzle = FindObjectOfType<PuzzleView>(); // ignores inactive objects
                mood = puzzle != null && puzzle.isActiveAndEnabled ? 1 : screen == AlbumScreen || screen == GckGameApp.LettersScreen ? 2 : 0;
                if (screen == ShopScreen && lastScreen >= 0 && lastScreen != ShopScreen) Sound("bell");
                lastScreen = screen;
            }
            if (now > duckUntil && mainSource != null) duckLevel = Mathf.MoveTowards(duckLevel, 1, Time.unscaledDeltaTime / 1.5f);
            if (mainSource != null)
            {
                // one track everywhere; a little quieter while a puzzle is on screen so the player can think
                float target = musicVolume * MasterForMusic * MainMusicGain * duckLevel * (mood == 1 ? PuzzleMusicLevel : 1);
                float rate = now <= duckUntil ? 3f : .4f;
                mainSource.volume = Mathf.MoveTowards(mainSource.volume, target, Time.unscaledDeltaTime * rate * Mathf.Max(musicVolume, .05f));
                if (musicVolume * MasterForMusic <= .001f) { if (mainSource.isPlaying) mainSource.Pause(); }
                else if (!mainSource.isPlaying) { if (mainSource.time > 0) mainSource.UnPause(); else mainSource.Play(); }
                return;
            }
            if (music[0] == null) return;
            if (now > duckUntil) duckLevel = Mathf.MoveTowards(duckLevel, 1, Time.unscaledDeltaTime / 1.5f);
            float baseVol = musicVolume * MasterForMusic * MusicGain * duckLevel;
            float speed = now <= duckUntil ? 6f : 1 / 2f; // duck fast, cross-fade over ~2 s
            float step = Time.unscaledDeltaTime * speed * Mathf.Max(musicVolume * MusicGain, .05f);
            bool want = musicVolume * MasterForMusic > .001f;
            for (int i = 0; i < music.Length; i++)
            {
                var m = music[i];
                m.volume = Mathf.MoveTowards(m.volume, i == mood ? baseVol : 0, step);
                bool audible = want && (i == mood || m.volume > .0005f);
                if (!audible) { if (m.isPlaying) m.Pause(); }
                else if (!m.isPlaying) { if (m.time > 0) m.UnPause(); else m.Play(); }
            }
        }

        void StartMainMusic()
        {
            mainSource = gameObject.AddComponent<AudioSource>();
            mainSource.clip = mainMusic; mainSource.loop = true; mainSource.playOnAwake = false; mainSource.volume = 0; mainSource.priority = 0;
        }

        void StartMusic(float[][] tunes)
        {
            string[] names = { "Workshop theme", "Mending theme", "Album theme" };
            for (int i = 0; i < 3; i++)
            {
                var m = gameObject.AddComponent<AudioSource>();
                m.clip = recordedMusic[i] != null ? recordedMusic[i] : Clip(names[i], tunes[i], MusicRate);
                m.loop = true; m.playOnAwake = false; m.volume = 0; m.priority = 0;
                music[i] = m;
            }
        }

        // ---------------------------------------------------------------- haptics
        /// <summary>Vibration on phones (Settings › Vibration). Ignored on desktop and in the Editor.</summary>
        public bool Haptics = true;
        public enum Buzz { Light, Double, Long }
        public void Vibrate(Buzz kind)
        {
            if (!Haptics) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    if (vibrator == null) return;
                    long[] pattern = kind == Buzz.Light ? new long[] { 0, 18 } : kind == Buzz.Double ? new long[] { 0, 35, 70, 35 } : new long[] { 0, 60, 80, 140 };
                    if (version.GetStatic<int>("SDK_INT") >= 26)
                        using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                        using (var wave = effect.CallStatic<AndroidJavaObject>("createWaveform", pattern, -1))
                            vibrator.Call("vibrate", wave);
                    else vibrator.Call("vibrate", pattern, -1);
                }
            }
            catch { if (kind == Buzz.Long) Handheld.Vibrate(); } // also makes Unity add the VIBRATE permission
#elif UNITY_IOS && !UNITY_EDITOR
            if (kind == Buzz.Long) Handheld.Vibrate(); // iOS only has the long buzz without a native plugin
#endif
        }

        // ---------------------------------------------------------------- legacy helpers
        public void Pop(Transform target, float strength = .06f) { if (target != null) Tw.Punch(target, strength * 2, .3f); }
        public void Fade(CanvasGroup group)
        {
            if (group == null || ReducedMotion) return;
            group.alpha = 0;
            Tw.Fade(group, 1, .2f);
        }

        // ---------------------------------------------------------------- juice
        /// <summary>Burst of small fabric fibres / sparkles from a point (design coordinates of parent).</summary>
        public void Sparks(RectTransform parent, Vector2 center, Color color, int count = 12, float power = 1)
        {
            if (parent == null || ReducedMotion) return;
            for (int i = 0; i < count; i++)
            {
                float size = UnityEngine.Random.Range(5f, 11f) * Mathf.Sqrt(power);
                var img = UIFactory.Panel(parent, "Spark", center.x - size / 2, center.y - size / 2, size, size,
                    Color.Lerp(color, Color.white, UnityEngine.Random.Range(.1f, .7f)));
                var rt = img.rectTransform;
                float angle = UnityEngine.Random.Range(0, Mathf.PI * 2);
                float speed = UnityEngine.Random.Range(160f, 420f) * power;
                var vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                var start = rt.anchoredPosition;
                float life = UnityEngine.Random.Range(.45f, .8f);
                float spin = UnityEngine.Random.Range(-540f, 540f);
                Tw.Run(rt, Tw.ChMove, life, Ease.Linear, t =>
                {
                    float time = t * life;
                    rt.anchoredPosition = start + vel * time * (1 - t * .45f) + new Vector2(0, -520 * time * time);
                    rt.localRotation = Quaternion.Euler(0, 0, spin * time);
                    rt.localScale = Vector3.one * (1 - t * .7f);
                    var c = img.color; c.a = 1 - t * t; img.color = c;
                }, () => { if (rt != null) Destroy(rt.gameObject); });
            }
        }

        /// <summary>Text that rises and fades ("Perfect fit!", "+50 coins").</summary>
        public Text FloatText(RectTransform parent, string text, Vector2 center, Color color, int size = 34, float rise = 70)
        {
            if (parent == null) return null;
            var label = GameUi.Heading(parent, text, center.x - 200, center.y - 30, 400, 60, size);
            label.color = color;
            label.raycastTarget = false;
            var rt = label.rectTransform;
            var start = rt.anchoredPosition;
            rt.localScale = Vector3.one * .4f;
            Tw.Run(rt, Tw.ChMove, 1.1f, Ease.Linear, t =>
            {
                float pop = t < .18f ? Tw.Evaluate(Ease.OutBack, t / .18f) : 1;
                rt.localScale = Vector3.one * Mathf.LerpUnclamped(.4f, 1, pop);
                rt.anchoredPosition = start + new Vector2(0, Tw.Evaluate(Ease.OutCubic, t) * rise);
                var c = label.color; c.a = t < .65f ? 1 : 1 - (t - .65f) / .35f; label.color = c;
            }, () => { if (rt != null) Destroy(rt.gameObject); });
            return label;
        }

        /// <summary>Paper confetti falling over the whole design area.</summary>
        public void Confetti(RectTransform parent, int count = 70)
        {
            if (parent == null || ReducedMotion) return;
            Color[] palette = { new Color(.86f, .42f, .38f), new Color(.95f, .74f, .32f), new Color(.52f, .66f, .42f), new Color(.45f, .58f, .8f), new Color(.96f, .92f, .83f), new Color(.72f, .5f, .74f) };
            for (int i = 0; i < count; i++)
            {
                float w = UnityEngine.Random.Range(8f, 16f), h = UnityEngine.Random.Range(12f, 22f);
                float x = UnityEngine.Random.Range(0f, 1600f);
                var img = UIFactory.Panel(parent, "Confetti", x, -40, w, h, palette[i % palette.Length], false);
                var rt = img.rectTransform;
                var start = rt.anchoredPosition;
                float fall = UnityEngine.Random.Range(1.8f, 3.2f);
                float sway = UnityEngine.Random.Range(20f, 70f);
                float phase = UnityEngine.Random.Range(0f, 6f);
                float spin = UnityEngine.Random.Range(-360f, 360f);
                float delay = UnityEngine.Random.Range(0f, .6f);
                Tw.Run(rt, Tw.ChMove, fall, Ease.Linear, t =>
                {
                    rt.anchoredPosition = start + new Vector2(Mathf.Sin(t * 9 + phase) * sway, -t * 1000);
                    rt.localRotation = Quaternion.Euler(0, 0, spin * t * 3);
                    rt.localScale = new Vector3(Mathf.Cos(t * 14 + phase), 1, 1);
                }, () => { if (rt != null) Destroy(rt.gameObject); }, delay);
            }
        }

        void OnDestroy()
        {
            foreach (var kv in clips) if (kv.Value != null && !recorded.Contains(kv.Key)) Destroy(kv.Value);
            for (int i = 0; i < music.Length; i++) if (music[i] != null && music[i].clip != null && music[i].clip != recordedMusic[i]) Destroy(music[i].clip);
            // mainMusic is an asset from Resources: never Destroy it
        }
    }

    /// <summary>Hover / press response for every real button: lift, squash and a soft tick.</summary>
    public sealed class ButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public FeelService feel;
        public float rest = 1;
        Selectable selectable;
        bool hovered;
        void Awake() { selectable = GetComponent<Selectable>(); }
        bool Active => selectable == null || selectable.IsInteractable();
        public void OnPointerEnter(PointerEventData e)
        {
            hovered = true;
            if (!Active) return;
            Tw.Scale(transform, Vector3.one * rest * 1.04f, .14f, Ease.OutQuad);
        }
        public void OnPointerExit(PointerEventData e) { hovered = false; Tw.Scale(transform, Vector3.one * rest, .14f, Ease.OutQuad); }
        public void OnPointerDown(PointerEventData e)
        {
            if (!Active) { if (feel != null) feel.Sound("tick", .7f, .6f); return; }
            // Jelly: squash wide and short under the finger.
            Tw.Scale(transform, new Vector3(rest * 1.08f, rest * .86f, 1), .08f, Ease.OutQuad);
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (!Active) return;
            // ...then spring back: stretch tall, overshoot and wobble to rest.
            var tr = transform; float end = rest * (hovered ? 1.04f : 1);
            Tw.Run(tr, Tw.ChScale, .5f, Ease.Linear, k =>
            {
                float w = Mathf.Sin(k * Mathf.PI * 3.2f) * (1 - k) * (1 - k) * .14f;
                tr.localScale = new Vector3(end * (1 - w), end * (1 + w), 1);
            }, () => { if (tr != null) tr.localScale = Vector3.one * end; });
        }
        void OnDisable() { transform.localScale = Vector3.one * rest; }
    }
}
