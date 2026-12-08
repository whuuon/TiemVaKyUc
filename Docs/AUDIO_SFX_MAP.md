# Sound effects: Cozy SFX pack (2026-12-08)

All game SFX are recorded clips from the **Cozy SFX v1.5.6** pack (`Downloads/Cozy SFX v1.5.6/Cozy SFX/Audio/Sound Effects`).
Files: `Assets/Resources/Audio/SFX/sfx_<cue>.ogg` (mono, 44.1 kHz, Vorbis). FeelService loads them; the SoundBank synth
only runs if a file is missing. Background music (`Audio/music_main.ogg`) is unchanged.

Every clip was DC-cleaned, trimmed (no silence before the hit), and loudness-matched to the old synth set
(loudest 30 ms ≈ old peak − 3 dB, peaks ≤ −1 dBFS), so the balance with the music stays as before.
The pack ships no licence file: check the store page licence before publishing the game.

| Cue | Where it plays | Pack file(s) | Reel time |
|---|---|---|---|
| click | every button | milkshake_3 (small bubble pop), +3.5 dB with a soft limiter (fix 2026-12-08) | 0:00 |
| tick | tabs, small choices (game picks one of 4 happy pitches) | jellybean_9 (short tonal pluck) | 0:00.7 |
| pop | things appearing, coins flying in (rising) | milkshake_1 (bloop) | 0:01.4 |
| pick | pick up a thread / patch | milkshake_5 (quick rising bubble) | 0:02.2 |
| place | a patch fits | milkshake_6 (round boop) + crumbs_15 (soft ting, 25%) | 0:02.9 |
| stamp | stamp on the order card | milkshake_10 (soft low thock) | 0:03.7 |
| flip | swish / shape turns | jellybean_7 (short rising zip) | 0:04.4 |
| stitch | each painted square (climbs a scale) | crumbs_20 (steady short tone, pitches well) | 0:05.1 |
| oops | wrong shape / undo | crumbs_19 (gentle falling tone) | 0:05.9 |
| back | back / close | milkshake_3 a fourth lower, 2 dB quieter (was crumbs_17: too loud and hissy, fix 2026-12-08) | 0:06.8 |
| snip | Unpick | crumbs_12 (two quick snips) | 0:07.6 |
| page | screen / page change | jellybean_5 (airy swish) | 0:08.4 |
| coin | coins earned | crumbs_14 (bright "ching") | 0:09.2 |
| sparkle | awards, unlocks | jellybean_8 (shimmer) | 0:09.9 |
| keepsake | gift / keepsake | crumbs_18 ×3 as a rising chord + jellybean_8 | 0:11.1 |
| complete | order complete (loudest) | crumbs_18 ×6 as a little fanfare, milkshake_6 bass, jellybean_8 + crumbs_16 at the end | 0:12.6 |
| bell | shop door | crumbs_18 twice: "ding-dong" (second a major third lower) | 0:14.5 |
| story_arrive | intro panel 1 | crumbs_18 ding-dong, milkshake_9 ×3 footsteps, milkshake_10 suitcase | 0:15.7 |
| story_sigh | intro panel 2 | jellybean_1 lowered (cloth), crumbs_19 an octave down (sigh) | 0:17.4 |
| story_yes | intro panel 3 | crumbs_15 ting + crumbs_20 rising three notes | 0:18.7 |

Previews: `Docs/audio_preview_cozy/cozy_all_cues.mp3` (the cues in the table order, times above) and
`old_vs_new.mp3` (each cue: old synth, then the new clip).

## Swapping a sound
Edit the `CUES` table in `Backups/audio_cozy_2026-12-08/build_cozy_sfx.py` and run
`py -I build_cozy_sfx.py "<pack>/Sound Effects" <out ogg folder> <temp wav folder>` (needs ffmpeg + numpy),
then copy the .ogg files into `Assets/Resources/Audio/SFX/`. Or just drop any `sfx_<cue>.ogg` there by hand.

## Backup
`Backups/audio_cozy_2026-12-08/`: SoundBank.cs / FeelService.cs / GckAudioImporter.cs before the change, and
`old_synth_wav/` with every old synthesised effect rendered to WAV.

## Mobile polish (2026-12-08, second pass)
- Import (GckAudioImporter v2): SFX = Decompress On Load, PCM (ADPCM measured ~24 dB SNR = audible hiss), Force To Mono, 32 kHz, preloaded; music = Streaming Vorbis 0.6, load in background.
- Playback (FeelService): 10 pooled AudioSources; per-cue cooldown (50 ms, 30 ms for stitch/pop runs, 250 ms for big moments);
  max copies at once (1 for complete/keepsake/bell/story, 2 for sparkle/coin/oops, 3 otherwise); ±5% pitch and slight volume wobble;
  music ducks under complete / sparkle / keepsake / coin / bell.
- Channels (code-side mixer): Sound = master (also scales music; at 65% music is unchanged), Music, Effects (game sounds),
  Buttons (click, tick, back, page). Settings has a slider for each; dragging plays a sample. Saved as sfxVolume / uiVolume.
- Backup of this pass: Backups/audio_polish_2026-12-08/.
