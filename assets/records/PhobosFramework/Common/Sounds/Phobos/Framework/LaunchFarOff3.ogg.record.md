# LaunchFarOff3.ogg

**S350: a launch heard from another map close by (one of four, at random).** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-24 |
| Master | assets/phobos-sounds/generated/n44-launch-far-valley/n44-launch-far-valley-443.flac (sha256 25b26eb4ece695ce32ee3120c012bdc7a7ec4ca534dd14e605151d5b95a9de55) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 443, 8 steps, guidance 1.0 |
| Prompt | Distant heavy rocket engines roaring across a vast empty valley, sub-bass thunder that swells slowly, rumbles and booms in long overlapping echoes, then dies away in a deep reverberant tail. Immense, low and far off. No voices, no music. Not alarming. Length: 18 seconds |
| Made into | oneshot, mono, 44100 Hz, Ogg Vorbis quality 5; filter alimiter=limit=0.5:attack=5:release=120:level=false, levelled_by loudness, to -23.12 LUFS, gain_db 0.78 |
| Levelled against | the game's Thunder_OffMap (effective -39.6 LUFS) +0 dB, through volume 15 |
| Result | -23.2 LUFS, true peak -5.6 dBTP, 16.54 s; flags: none |
| File | sha256 e937ee65fe23e7eb4f65d9dd8e193278c4aeea2cb8a805fde15ca7e878df5f5b, made 2027-01-02 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |
