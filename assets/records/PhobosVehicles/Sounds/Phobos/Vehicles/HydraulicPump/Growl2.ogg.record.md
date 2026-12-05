# Growl2.ogg

**S110: an engine-driven hydraulic pump under load, a low growl of gears in oil (one of three, played in turn).** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-05 |
| Master | assets/phobos-sounds/generated/n24-hydraulic-pump/n24-hydraulic-pump-242.flac (sha256 21b7d2752552923de228a3077c80201440a2b259b2c03142fbf7224fddb2739b) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 242, 8 steps, guidance 1.0 |
| Prompt | A hydraulic power unit working under load in a machine shop: a deep, smooth, steady growl of gears turning in oil, with a soft rush of oil through a hose. Low pitched, even and unbroken, no beeps, no voices, no music. Not loud, not alarming. Length: 10 seconds |
| Made into | oneshot, mono, 44100 Hz, Ogg Vorbis quality 5; levelled_by loudness, to -30.78 LUFS, gain_db -6.58 |
| Levelled against | the game's ChemfuelFiredGenerator_Ambience (effective -36.5 LUFS) -12 dB, through volume 13 |
| Result | -30.8 LUFS, true peak -12.0 dBTP, 9.23 s; flags: none |
| File | sha256 79217e71fa23934cc62151f22ade5c52bd2196443324fc7dd21c75b1657a621f, made 2026-12-05 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |

Not yet tested in game.
