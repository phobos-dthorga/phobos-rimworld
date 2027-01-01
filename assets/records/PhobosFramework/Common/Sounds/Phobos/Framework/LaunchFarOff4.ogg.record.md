# LaunchFarOff4.ogg

**S350: a launch heard from another map close by (one of four, at random).** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-24 |
| Master | assets/phobos-sounds/generated/n44-launch-far-valley/n44-launch-far-valley-442.flac (sha256 204ed83e46d6bdebb28d7a6bdb37d862fc4f21455e0d63a898b46d21791d3bc6) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 442, 8 steps, guidance 1.0 |
| Prompt | Distant heavy rocket engines roaring across a vast empty valley, sub-bass thunder that swells slowly, rumbles and booms in long overlapping echoes, then dies away in a deep reverberant tail. Immense, low and far off. No voices, no music. Not alarming. Length: 18 seconds |
| Made into | oneshot, mono, 44100 Hz, Ogg Vorbis quality 5; filter alimiter=limit=0.5:attack=5:release=120:level=false, levelled_by loudness, to -23.12 LUFS, gain_db 2.08 |
| Levelled against | the game's Thunder_OffMap (effective -39.6 LUFS) +0 dB, through volume 15 |
| Result | -23.2 LUFS, true peak -4.0 dBTP, 16.62 s; flags: none |
| File | sha256 5e4f917edf3264047889af29ef3789f3a2bcb879c4812a1c8a25a63769a991ff, made 2027-01-02 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |
