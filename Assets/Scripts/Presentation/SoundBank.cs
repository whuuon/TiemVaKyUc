using System;
using System.Collections.Generic;

namespace MemoryShop.Presentation
{
    /// <summary>
    /// Dear Threads sound bank. Sound effects (2026-12-01): cute, cheerful toy instruments (bubbles, xylophone,
    /// glockenspiel, music box, toy piano, slide whistle, harp). Background music is normally the recorded track in
    /// Resources/Audio/music_main; the synthesised loops below ("a quiet afternoon of knitting", 2026-11-28) are the fallback.
    /// Everything here is synthesised in code (no audio files, nothing to license). Pure C# (no UnityEngine) so it can run on a
    /// worker thread and be tested outside Unity; FeelService turns the float arrays into AudioClips.
    /// Since 2026-12-08 every effect is a recorded clip from the "Cozy SFX" pack (Resources/Audio/SFX, see
    /// Docs/AUDIO_SFX_MAP.md); BuildEffects only runs as a fallback when a clip file is missing.
    /// </summary>
    public static class SoundBank
    {
        // ================================================================ DSP toolkit
        const double TwoPi = Math.PI * 2;

        sealed class Rng
        {
            uint s;
            public Rng(uint seed) { s = seed == 0 ? 1u : seed; }
            public float Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xFFFFFF) / 16777216f; }
            public float Signed() => Next() * 2 - 1;
        }

        static float Midi(double note) => (float)(440 * Math.Pow(2, (note - 69) / 12.0));

        static void Add(float[] buf, int i, float v, bool loop)
        {
            if (i < 0) return;
            if (i >= buf.Length) { if (!loop) return; i %= buf.Length; }
            buf[i] += v;
        }

        /// <summary>Felt piano: slightly stretched partials, soft hammer, high partials die fast, gentle felt thump.</summary>
        static void Piano(float[] buf, int rate, double start, float hz, float gain, Rng rng, bool loop = false, double length = 0)
        {
            double pitchFactor = Math.Max(.5, Math.Min(2.2, 523.25 / hz));     // low notes ring longer
            if (length <= 0) length = 2.6 * Math.Sqrt(pitchFactor);
            int s0 = (int)(start * rate), n = (int)(length * rate);
            const double B = .00035;                                              // string stiffness
            double[] amp = { 1, .32, .1, .04, .015 };
            double[] dec = { 1.5, .7, .35, .2, .12 };
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)rate; double v = 0;
                for (int p = 0; p < amp.Length; p++)
                {
                    int k = p + 1;
                    double f = hz * k * Math.Sqrt(1 + B * k * k);
                    if (f > rate * .45) break;
                    v += Math.Sin(TwoPi * f * t + p) * amp[p] * Math.Exp(-t / (dec[p] * pitchFactor));
                }
                double attack = Math.Min(t / .012, 1);                          // felt: no sharp hammer click
                double release = Math.Min(1, (n - i) / (rate * .25));
                Add(buf, s0 + i, (float)(v * attack * release) * gain, loop);
            }
            // felt thump: a whisper of low-passed noise under the onset
            float low = 0;
            int m = (int)(.03 * rate);
            for (int i = 0; i < m; i++) { low += (rng.Signed() - low) * .05f; Add(buf, s0 + i, low * (1 - i / (float)m) * gain * .5f, loop); }
        }

        /// <summary>Karplus-Strong string. bright 0..1, sustain ~.99..0.999 (lower = muted / pizzicato).</summary>
        static void Pluck(float[] buf, int rate, double start, float hz, float gain, double length, float bright, float sustain, Rng rng, bool loop = false)
        {
            // tuned with a first-order all-pass so high notes stay in tune with the piano
            double P = rate / (double)hz, loopDelay = .5 * bright;
            int period = Math.Max(2, (int)Math.Floor(P + loopDelay));
            double frac = P - (period - loopDelay);
            if (frac < .1 && period > 2) { period--; frac += 1; }
            float C = (float)((1 - frac) / (1 + frac)), apX = 0, apY = 0;
            var line = new float[period];
            float lp = 0;
            for (int i = 0; i < period; i++) { lp += (rng.Signed() - lp) * (.15f + .5f * bright); line[i] = lp; } // soft fingertip, not a pick
            // remove DC of the excitation so the string does not thump
            float mean = 0; for (int i = 0; i < period; i++) mean += line[i]; mean /= period;
            for (int i = 0; i < period; i++) line[i] -= mean;
            int s0 = (int)(start * rate), n = (int)(length * rate), idx = 0;
            float prev = 0, att = rate * .004f;
            for (int i = 0; i < n; i++)
            {
                float cur = line[idx];
                int nx = (idx + 1) % period;
                float avg = (cur + line[nx]) * .5f;
                float x = (bright * avg + (1 - bright) * (avg + prev) * .5f) * sustain;
                apY = C * x + apX - C * apY; apX = x;
                line[idx] = apY;
                prev = avg; idx = nx;
                float env = Math.Min(1f, i / att) * Math.Min(1f, (n - i) / (rate * .05f));
                Add(buf, s0 + i, cur * gain * env, loop);
            }
        }

        static void Nylon(float[] b, int r, double at, float hz, float g, Rng rng, bool loop = false, double len = 2.2) => Pluck(b, r, at, hz, g, len, .3f, .9965f, rng, loop);
        static void Muted(float[] b, int r, double at, float hz, float g, Rng rng, bool loop = false) => Pluck(b, r, at, hz, g, .5, .2f, .985f, rng, loop);
        static void Pizz(float[] b, int r, double at, float hz, float g, Rng rng, bool loop = false) => Pluck(b, r, at, hz, g, .7, .15f, .99f, rng, loop);

        /// <summary>Resonant band-pass noise burst: wood, felt, paper. Optional moving centre and grain.</summary>
        static void Noise(float[] buf, int rate, double start, double length, float gain, float hz, float hzEnd, float res,
                          double attack, double decay, Rng rng, bool lowPass = false, float grain = 0, bool halfSine = false, bool loop = false)
        {
            int s0 = (int)(start * rate), n = (int)(length * rate);
            float low = 0, band = 0, g = 1, gTarget = 1;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)rate;
                float centre = hz + (hzEnd - hz) * i / n;
                var f = (float)(2 * Math.Sin(Math.PI * Math.Min(centre, rate / 6f) / rate));
                low += f * band; float high = rng.Signed() - low - band / res; band += f * high;
                float env = halfSine ? (float)Math.Sin(Math.PI * i / n) : (float)(Math.Min(t / attack, 1) * Math.Exp(-t / decay));
                if (grain > 0) { if (i % 90 == 0) gTarget = 1 - grain * rng.Next(); g += (gTarget - g) * .02f; env *= g; } // fibres catching
                Add(buf, s0 + i, (lowPass ? low : band) * env * gain, loop);
            }
        }

        /// <summary>Wooden button / hoop tap: short resonant knock plus a tiny body tone.</summary>
        static void Wood(float[] buf, int rate, double at, float hz, float gain, Rng rng, bool loop = false)
        {
            Noise(buf, rate, at, .05, gain, hz, hz, 7, .0015, .012, rng, false, 0, false, loop);
            int s0 = (int)(at * rate), n = (int)(.06 * rate);
            for (int i = 0; i < n; i++) { double t = i / (double)rate; Add(buf, s0 + i, (float)(Math.Sin(TwoPi * hz * .5 * t) * Math.Min(t / .002, 1) * Math.Exp(-t / .015)) * gain * .5f, loop); }
        }

        /// <summary>Soft sine with exponential glide (cushioned taps).</summary>
        static void Glide(float[] buf, int rate, double start, float hzA, float hzB, double glide, float gain, double attack, double decay, double length)
        {
            int s0 = (int)(start * rate), n = (int)(length * rate); double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)rate, k = Math.Min(t / glide, 1);
                phase += TwoPi * hzA * Math.Pow(hzB / hzA, k) / rate;
                Add(buf, s0 + i, (float)(Math.Sin(phase) * Math.Min(t / attack, 1) * Math.Exp(-t / decay)) * gain, false);
            }
        }

        /// <summary>Muted brass bell (shop door).</summary>
        static void Bell(float[] buf, int rate, double at, float hz, float gain)
        {
            int s0 = (int)(at * rate), n = (int)(1.0 * rate);
            double[] r = { 1, 2.0, 2.76, 4.1 }, a = { 1, .3, .12, .04 }, d = { .45, .25, .12, .06 };
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)rate, v = 0;
                for (int p = 0; p < r.Length; p++) v += Math.Sin(TwoPi * hz * r[p] * t) * a[p] * Math.Exp(-t / d[p]);
                Add(buf, s0 + i, (float)(v * Math.Min(t / .006, 1)) * gain, false);
            }
        }

        /// <summary>Warm small room. passes = 2 gives a seamless loop tail.</summary>
        static void Reverb(float[] buf, int rate, float wet, float size = 1, float damp = .5f, int passes = 1)
        {
            int[] combMs = { 297, 371, 411, 437 }; float[] fb = { .78f, .76f, .74f, .72f };
            var combs = new float[4][]; var ci = new int[4]; var cl = new float[4];
            for (int c = 0; c < 4; c++) combs[c] = new float[Math.Max(1, (int)(combMs[c] * size * rate / 10000))];
            int[] apMs = { 50, 17 }; var aps = new float[2][]; var ai = new int[2];
            for (int a = 0; a < 2; a++) aps[a] = new float[Math.Max(1, apMs[a] * rate / 10000)];
            var dry = (float[])buf.Clone();
            for (int pass = 0; pass < passes; pass++)
                for (int i = 0; i < buf.Length; i++)
                {
                    float x = dry[i] * .25f, y = 0;
                    for (int c = 0; c < 4; c++)
                    {
                        float o = combs[c][ci[c]]; cl[c] = o * (1 - damp) + cl[c] * damp;
                        combs[c][ci[c]] = x + cl[c] * fb[c]; ci[c] = (ci[c] + 1) % combs[c].Length; y += o;
                    }
                    for (int a = 0; a < 2; a++)
                    {
                        float o = aps[a][ai[a]], v = y + o * .5f; aps[a][ai[a]] = v; y = o - v * .5f; ai[a] = (ai[a] + 1) % aps[a].Length;
                    }
                    if (pass == passes - 1) buf[i] = dry[i] + y * wet;
                }
        }

        /// <summary>One-pole low-pass over the whole buffer (takes the edge off; "warm").</summary>
        static void Warm(float[] buf, int rate, float hz, bool loop = false)
        {
            float a = (float)(1 - Math.Exp(-TwoPi * hz / rate)), y = loop ? buf[buf.Length - 1] : 0;
            int passes = loop ? 2 : 1;
            for (int p = 0; p < passes; p++) for (int i = 0; i < buf.Length; i++) { y += (buf[i] - y) * a; if (p == passes - 1) buf[i] = y; }
        }

        static float[] Finish(float[] buf, float peak, bool loop = false)
        {
            float max = 1e-6f;
            for (int i = 0; i < buf.Length; i++) max = Math.Max(max, Math.Abs(buf[i]));
            const float drive = .6f; float pre = drive / max, post = peak / (float)Math.Tanh(drive);
            for (int i = 0; i < buf.Length; i++) buf[i] = (float)Math.Tanh(buf[i] * pre) * post;
            if (loop) return buf;
            int f = Math.Min(128, buf.Length / 4);
            for (int i = 0; i < f; i++) { float k = i / (float)f; buf[i] *= k; buf[buf.Length - 1 - i] *= k; }
            return buf;
        }

        // ================================================================ sound effects
        /// <summary>Additive tone: partials as (ratio, gain, decay s). Optional glide to hzEnd and vibrato.</summary>
        static void Tone(float[] buf, int rate, double start, float hz, float gain, double[] partials, double length,
                         float hzEnd = 0, double glide = .05, float vibHz = 0, float vibDepth = 0, double attack = .003)
        {
            int s0 = (int)(start * rate), n = (int)(length * rate);
            var phase = new double[partials.Length / 3];
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)rate;
                double f = hzEnd > 0 ? hz * Math.Pow(hzEnd / hz, Math.Min(t / glide, 1)) : hz;
                if (vibHz > 0) f *= 1 + vibDepth * Math.Sin(TwoPi * vibHz * t) * Math.Min(t / .05, 1);
                double v = 0;
                for (int p = 0; p < phase.Length; p++)
                {
                    phase[p] += TwoPi * f * partials[p * 3] / rate;
                    v += Math.Sin(phase[p]) * partials[p * 3 + 1] * Math.Exp(-t / partials[p * 3 + 2]);
                }
                Add(buf, s0 + i, (float)(v * Math.Min(t / attack, 1) * Math.Min(1, (n - i) / (rate * .01))) * gain, false);
            }
        }

        // little instrument palette (ratio, gain, decay)
        static readonly double[] Bubble = { 1, 1, .06, 2, .15, .03 };
        static readonly double[] GlockP = { 1, 1, .7, 2.76, .25, .15, 5.4, .08, .05 };
        static readonly double[] XyloP = { 1, 1, .18, 3.0, .3, .05, 6.0, .08, .02 };
        static readonly double[] ToyPianoP = { 1, 1, .5, 2.01, .45, .25, 3.9, .3, .12, 6.1, .1, .05 };
        static readonly double[] MusicBoxP = { 1, 1, .9, 2, .2, .4, 4.07, .25, .12, 6.3, .08, .05 };
        static readonly double[] WhistleP = { 1, 1, 10, 2, .08, 10 };
        static readonly double[] ChimeP = { 1, 1, 1.4, 2.4, .35, .6, 3.9, .15, .25 };

        /// <summary>
        /// Cute, cheerful, playful one-shots (2026-12-01 pass): each action has its own little instrument so
        /// nothing sounds samey. Keys: click, tick, pop, pick, place, stamp, flip, stitch, oops, back, snip,
        /// page, coin, sparkle, keepsake, complete, bell (+ the intro story sounds below). Repeated actions stay short and soft; the order-complete
        /// jingle is the loudest.
        /// </summary>
        public static Dictionary<string, float[]> BuildEffects(int rate)
        {
            var d = new Dictionary<string, float[]>();
            var rng = new Rng(20261201);
            Func<double, float[]> B = sec => new float[(int)(sec * rate)];

            // Button: a round bubbly "pip" that bounces upward.
            var click = B(.12); Tone(click, rate, 0, 760, 1, Bubble, .11, 1180, .03);
            Reverb(click, rate, .08f, .5f); d["click"] = Finish(click, .2f);

            // Tab / small choice: a tiny xylophone tap (FeelService picks one of three happy notes).
            var tick = B(.22); Tone(tick, rate, 0, Midi(84), 1, XyloP, .2);
            Reverb(tick, rate, .1f, .5f); d["tick"] = Finish(tick, .15f);

            // Pop: a water-drop "bloop" (buttons appearing, Mai's pin landing, coins flying in).
            var pop = B(.14); Tone(pop, rate, 0, 380, 1, Bubble, .13, 1500, .045, 0, 0, .002);
            Reverb(pop, rate, .1f, .5f); d["pop"] = Finish(pop, .18f);

            // Pick up a patch: quick kalimba grace note up, "bi-ding!".
            var pick = B(.4); Tone(pick, rate, 0, Midi(79), .6f, MusicBoxP, .3); Tone(pick, rate, .05, Midi(84), 1, MusicBoxP, .35);
            Reverb(pick, rate, .15f, .6f); d["pick"] = Finish(pick, .2f);

            // Place a patch: a soft marimba "boop" third + a tiny sparkle on top, "it fits!".
            var place = B(.6);
            Tone(place, rate, 0, Midi(67), 1, XyloP, .4); Tone(place, rate, 0, Midi(71), .6f, XyloP, .4);
            Tone(place, rate, .0, 220, .5f, Bubble, .12, 330, .04);
            Tone(place, rate, .07, Midi(91), .2f, GlockP, .45);
            Reverb(place, rate, .15f, .7f); d["place"] = Finish(place, .24f);

            // Stamp on the order card: a springy cartoon "boing" with a wooden thock.
            var stamp = B(.55); Tone(stamp, rate, 0, 330, 1, Bubble, .5, 0, .05, 11, .08f, .002);
            for (int i = 0; i < stamp.Length; i++) stamp[i] *= (float)Math.Exp(-i / (rate * .22));
            Wood(stamp, rate, 0, 800, .5f, rng);
            Reverb(stamp, rate, .12f, .6f); d["stamp"] = Finish(stamp, .26f);

            // Flip / shape fits: a slide-whistle "fwip!" upward.
            var flip = B(.2); Tone(flip, rate, 0, 620, 1, WhistleP, .18, 1350, .15, 0, 0, .01);
            for (int i = 0; i < flip.Length; i++) flip[i] *= (float)Math.Sin(Math.PI * i / flip.Length);
            Reverb(flip, rate, .1f, .5f); d["flip"] = Finish(flip, .15f);

            // One stitch: a toy-glockenspiel "tink". Painting strokes play it up a happy scale.
            var stitch = B(.45); Tone(stitch, rate, 0, Midi(79), 1, GlockP, .42, 0, .05, 0, 0, .002);
            Noise(stitch, rate, 0, .02, .08f, 7000, 7000, 2, .001, .005, rng);
            Reverb(stitch, rate, .14f, .6f); d["stitch"] = Finish(stitch, .17f);

            // Oops (wrong placement): a friendly "uh-oh", two soft notes sliding down. Never scolding.
            var oops = B(.55); Tone(oops, rate, 0, Midi(76), .9f, ToyPianoP, .22, Midi(75), .1);
            Tone(oops, rate, .17, Midi(72), 1, ToyPianoP, .35, Midi(70), .2, 6, .01f);
            Reverb(oops, rate, .12f, .6f); d["oops"] = Finish(oops, .22f);

            // Back / close / undo: a little whistle swooping down.
            var back = B(.22); Tone(back, rate, 0, 1100, 1, WhistleP, .2, 560, .16, 0, 0, .008);
            for (int i = 0; i < back.Length; i++) back[i] *= (float)Math.Sin(Math.PI * i / back.Length);
            Reverb(back, rate, .1f, .5f); d["back"] = Finish(back, .14f);

            // Unpick: two tiny scissor "snip-snip" chirps.
            var snip = B(.28);
            for (int k = 0; k < 2; k++) { Tone(snip, rate, k * .09, 2400 - k * 300, .8f, Bubble, .05, 1800 - k * 300, .03, 0, 0, .001); Noise(snip, rate, k * .09, .02, .25f, 6000, 6000, 3, .0005, .004, rng); }
            Reverb(snip, rate, .1f, .5f); d["snip"] = Finish(snip, .17f);

            // Page / screen change: light paper swish with a twinkle at the end.
            var page = B(.45); Noise(page, rate, 0, .26, .9f, 1200, 3200, 1, 0, 0, rng, false, .3f, true);
            Tone(page, rate, .2, Midi(96), .25f, GlockP, .25);
            Reverb(page, rate, .12f, .6f); d["page"] = Finish(page, .12f);

            // Coin: bright two-note "cha-ching!" on glockenspiel.
            var coin = B(.8); Tone(coin, rate, 0, Midi(83), .8f, GlockP, .7); Tone(coin, rate, .08, Midi(88), 1, GlockP, .7);
            Reverb(coin, rate, .18f, .7f); d["coin"] = Finish(coin, .26f);

            // Sparkle (awards, unlocks): a harp glissando up a major chord with fairy dust.
            var sparkle = B(1.3); int[] gl = { 72, 76, 79, 84, 88, 91, 96 };
            for (int k = 0; k < gl.Length; k++) Pluck(sparkle, rate, k * .045, Midi(gl[k]), .5f, 1.1, .45f, .997f, rng);
            for (int k = 0; k < 5; k++) Tone(sparkle, rate, .25 + k * .07, Midi(96 + (k % 3) * 3), .12f, GlockP, .5);
            Reverb(sparkle, rate, .3f, 1); d["sparkle"] = Finish(sparkle, .26f);

            // Keepsake / gift: music-box "ta-da" of three notes.
            var keep = B(1.1); Tone(keep, rate, 0, Midi(79), .8f, MusicBoxP, 1); Tone(keep, rate, .12, Midi(84), .8f, MusicBoxP, 1);
            Tone(keep, rate, .24, Midi(88), 1, MusicBoxP, 1); Tone(keep, rate, .24, Midi(76), .4f, MusicBoxP, 1);
            Reverb(keep, rate, .25f, .9f); d["keepsake"] = Finish(keep, .28f);

            // Order complete: a bouncy little fanfare: toy piano + pizzicato + glock, ending on a sparkly chord.
            var done = B(2.2); double beat = .13;
            int[] tune = { 72, 76, 79, 84, 79, 84 }; double[] beatAt = { 0, 1, 2, 3, 4.2, 5 };
            for (int k = 0; k < tune.Length; k++)
            {
                double s = beatAt[k] * beat;
                Tone(done, rate, s, Midi(tune[k]), k == 5 ? 1 : .8f, ToyPianoP, k == 5 ? 1.5 : .5);
                Pluck(done, rate, s, Midi(tune[k] - 24), .35f, .4, .3f, .99f, rng);
            }
            double end = 5 * beat;
            foreach (var p in new[] { 60, 64, 67, 72 }) Pluck(done, rate, end + (p - 60) * .004, Midi(p), .3f, 1.4, .4f, .997f, rng);
            for (int k = 0; k < 4; k++) Tone(done, rate, end + .1 + k * .08, Midi(91 + k * 2 + (k > 1 ? 1 : 0)), .15f, GlockP, .7);
            Reverb(done, rate, .25f, 1); d["complete"] = Finish(done, .42f);

            // Shop door: a sweet "ding-dong" chime.
            var bell = B(1.3); Tone(bell, rate, 0, Midi(84), .9f, ChimeP, 1.2); Tone(bell, rate, .25, Midi(79), .9f, ChimeP, 1.05);
            Reverb(bell, rate, .25f, .9f); d["bell"] = Finish(bell, .24f);


            // ---- Intro story, one sound per comic panel (as quiet as the button click or softer).
            // Panel 1, Mai arrives at the shop: a small, light door-bell ding-dong, then three soft footsteps on the
            // cobbles with a tiny suitcase knock (~1.1 s).
            var arrive = B(1.15); Bell(arrive, rate, 0, Midi(84), .55f); Bell(arrive, rate, .16, Midi(81), .45f);
            double[] stepAt = { .46, .66, .86 }; float[] stepHz = { 260f, 240f, 255f };
            for (int st = 0; st < stepAt.Length; st++)
            {
                double at = stepAt[st]; float hz = stepHz[st];
                Noise(arrive, rate, at, .07, .55f, 380, 260, 1, .004, .02, rng, true, .3f); // felt-soft heel on stone
                Wood(arrive, rate, at + .01, hz, .22f, rng);
            }
            Wood(arrive, rate, .95, 180, .25f, rng);                                         // suitcase set down
            Reverb(arrive, rate, .15f, .8f); Warm(arrive, rate, 3200); d["story_arrive"] = Finish(arrive, .15f);

            // Panel 2, tired Granny and the pile of orders: cloth settling on the pile (soft low rustle) under one
            // gentle falling low tone, like a quiet sigh without a voice (~0.9 s).
            var sigh = B(.95); Noise(sigh, rate, 0, .55, .8f, 650, 300, 1, 0, 0, rng, true, .5f, true);
            Noise(sigh, rate, .32, .3, .35f, 420, 260, 1, .02, .12, rng, true, .3f);
            Glide(sigh, rate, .05, 233, 175, .6f, .35f, .08, .35, .85);
            Warm(sigh, rate, 2200); d["story_sigh"] = Finish(sigh, .12f);

            // Panel 3, Granny offers the golden thimble and Mai jumps "YES!!": a tiny bright thimble "ting" and a happy
            // three-note felt-piano rise (~1.0 s).
            var yes = B(1.2); Bell(yes, rate, 0, Midi(96), .25f);
            Piano(yes, rate, .08, Midi(72), .6f, rng, false, .6); Piano(yes, rate, .2, Midi(76), .65f, rng, false, .6); Piano(yes, rate, .32, Midi(79), .75f, rng, false, .8);
            Wood(yes, rate, .32, 700, .18f, rng);
            Reverb(yes, rate, .2f, .8f); Warm(yes, rate, 4000); d["story_yes"] = Finish(yes, .16f);

            return d;
        }

        // ================================================================ music
        public enum Track { Workshop, Mending, Album }

        /// <summary>A note in a hand-written score: bar (0-based), beat (0-based, may be fractional), MIDI pitch, length in beats.</summary>
        struct N { public int bar; public double beat, len; public int pitch; public N(int b, double bt, int p, double l) { bar = b; beat = bt; pitch = p; len = l; } }

        static int[] Chord(string name)
        {
            // root (MIDI, octave 3) + chord tones as semitones
            var roots = new Dictionary<string, int> { { "C", 48 }, { "D", 50 }, { "E", 52 }, { "F", 53 }, { "G", 55 }, { "A", 57 }, { "Bb", 58 }, { "B", 59 } };
            bool minor = name.EndsWith("m");
            int root = roots[minor ? name.Substring(0, name.Length - 1) : name];
            return new[] { root, root + (minor ? 3 : 4), root + 7 };
        }

        /// <summary>
        /// Seamless loops. Workshop (title + shop, 68 BPM, ~71 s): felt piano tune with room between phrases over
        /// fingerpicked nylon guitar and a little pizzicato. Mending (puzzle, 62 BPM, ~93 s): sparse piano, muted
        /// guitar plucks, an occasional wooden tick. Album (memory album + letters, 64 BPM, ~53 s): the guitar asks,
        /// the piano answers.
        /// </summary>
        public static float[] BuildMusic(Track track, int rate)
        {
            switch (track)
            {
                case Track.Workshop: return Workshop(rate);
                case Track.Mending: return Mending(rate);
                default: return Album(rate);
            }
        }

        static float[] Render(int rate, double bpm, int bars, Action<float[], Func<int, double, double>, Rng> score, float wet)
        {
            double spb = 60 / bpm;
            var buf = new float[(int)(bars * 4 * spb * rate)];
            var rng = new Rng((uint)(bpm * 1000 + bars));
            score(buf, (bar, beat) => (bar * 4 + beat) * spb, rng);
            Warm(buf, rate, 3800, true);
            Reverb(buf, rate, wet, 1.1f, .5f, 2);
            return Finish(buf, .5f, true);
        }

        static float[] Workshop(int rate)
        {
            string[] prog = { "C", "Am", "F", "G", "C", "Em", "F", "G", "Am", "F", "C", "G", "F", "G", "Em", "Am", "Dm", "G", "C", "G" };
            var tune = new[] {
                new N(0,0,76,1), new N(0,1,79,1), new N(0,2,76,2),
                new N(1,0,72,2), new N(1,2,74,1.5),
                new N(2,0,69,2), new N(2,2,72,2),
                new N(3,0,71,3),
                new N(4,0,76,1), new N(4,1,79,1), new N(4,2,84,2),
                new N(5,0,83,2), new N(5,2,79,2),
                new N(6,0,81,1), new N(6,1,79,1), new N(6,2,77,1), new N(6,3,76,1),
                new N(7,0,74,3),
                new N(8,0,72,1), new N(8,1,76,2),
                new N(9,0,77,2), new N(9,2,81,2),
                new N(10,0,79,3),
                new N(12,0,81,1), new N(12,1,79,1), new N(12,2,77,2),
                new N(13,0,74,2), new N(13,2,71,2),
                new N(14,0,76,3),
                new N(15,0,72,1), new N(15,1,76,2),
                new N(16,0,77,2), new N(16,2,74,2),
                new N(17,0,71,2), new N(17,2,74,1),
                new N(18,0,72,4),
                new N(19,3,67,1) };
            return Render(rate, 68, prog.Length, (buf, T, rng) =>
            {
                for (int b = 0; b < prog.Length; b++)
                {
                    var c = Chord(prog[b]);
                    // fingerpicked nylon guitar: bass, 3rd, 5th, 3rd, bass(5th), 3rd, octave, 3rd (eighths)
                    int[] pat = { c[0], c[1] + 12, c[2] + 12, c[1] + 12, c[2], c[1] + 12, c[0] + 12, c[1] + 12 };
                    for (int e = 0; e < 8; e++)
                    {
                        bool bass = e == 0 || e == 4;
                        Nylon(buf, rate, T(b, e * .5), Midi(pat[e]), bass ? .2f : .1f, rng, true, bass ? 2.4 : 1.6);
                    }
                    // a little warm pizzicato from bar 5
                    if (b >= 4) Pizz(buf, rate, T(b, 0), Midi(c[0] - 12), .22f, rng, true);
                    if (b >= 12 && b < 16) Pizz(buf, rate, T(b, 2), Midi(c[2] - 12), .16f, rng, true);
                }
                foreach (var n in tune) Piano(buf, rate, T(n.bar, n.beat), Midi(n.pitch), .3f, rng, true, Math.Max(1.6, n.len * .9 + .8));
            }, .26f);
        }

        static float[] Mending(int rate)
        {
            string[] prog = { "F", "Am", "Bb", "F", "Dm", "Bb", "C", "C", "F", "Am", "Bb", "F", "Gm", "Bb", "C", "F", "Dm", "Am", "Bb", "F", "Gm", "C", "Bb", "C" };
            var tune = new[] {
                new N(0,0,81,3), new N(2,0,77,2), new N(2,2,74,2), new N(4,0,77,3), new N(6,0,79,2), new N(6,2,76,2),
                new N(8,0,81,3), new N(10,0,82,2), new N(10,2,81,2), new N(12,0,79,3), new N(14,0,76,2), new N(14,2,79,2),
                new N(16,0,77,3), new N(18,0,74,2), new N(18,2,77,2), new N(20,0,79,3), new N(22,0,77,2), new N(23,0,72,3) };
            return Render(rate, 62, prog.Length, (buf, T, rng) =>
            {
                for (int b = 0; b < prog.Length; b++)
                {
                    var c = Chord(prog[b]);
                    // muted nylon plucks: low root, a quiet dyad on the "and" of 2, the fifth on 3
                    Muted(buf, rate, T(b, 0), Midi(c[0]), .2f, rng, true);
                    Muted(buf, rate, T(b, 1.5), Midi(c[1] + 12), .09f, rng, true);
                    Muted(buf, rate, T(b, 1.5) + .02, Midi(c[2] + 12), .08f, rng, true);
                    Muted(buf, rate, T(b, 2), Midi(c[2]), .13f, rng, true);
                    // occasional soft wooden tick
                    if (b % 4 == 3) Wood(buf, rate, T(b, 3), 950, .05f, rng, true);
                }
                foreach (var n in tune) Piano(buf, rate, T(n.bar, n.beat), Midi(n.pitch), .2f, rng, true, 2.8);
            }, .3f);
        }

        static float[] Album(int rate)
        {
            string[] prog = { "F", "C", "Dm", "Bb", "F", "C", "Bb", "C", "Dm", "Am", "Bb", "F", "Gm", "C" };
            // the piano answers in the even bars (1, 3, 5 ...), like remembering a small happy moment
            var answer = new[] {
                new N(1,0,79,1), new N(1,1,76,2),
                new N(3,0,77,1), new N(3,1,74,1), new N(3,2,70,2),
                new N(5,0,76,1), new N(5,1,79,1), new N(5,2,84,2),
                new N(7,0,82,1), new N(7,1,81,1), new N(7,2,79,2),
                new N(9,0,84,1), new N(9,1,81,2),
                new N(11,0,81,1), new N(11,1,79,1), new N(11,2,77,2),
                new N(13,0,76,1), new N(13,1,79,3) };
            return Render(rate, 64, prog.Length, (buf, T, rng) =>
            {
                for (int b = 0; b < prog.Length; b++)
                {
                    var c = Chord(prog[b]);
                    if (b % 2 == 0)
                    {
                        // the guitar asks: a slow rising arpeggio left to ring
                        int[] up = { c[0], c[2], c[0] + 12, c[1] + 12, c[2] + 12 };
                        for (int k = 0; k < up.Length; k++) Nylon(buf, rate, T(b, k * .5), Midi(up[k]), k == 0 ? .2f : .12f, rng, true, 3);
                    }
                    else Nylon(buf, rate, T(b, 0), Midi(c[0]), .14f, rng, true, 3);
                }
                foreach (var n in answer) Piano(buf, rate, T(n.bar, n.beat), Midi(n.pitch), .26f, rng, true, 2.4);
            }, .32f);
        }
    }
}
