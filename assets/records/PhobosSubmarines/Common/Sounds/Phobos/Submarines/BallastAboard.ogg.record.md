# BallastAboard.ogg

**S355: her ballast tanks venting, heard aboard.** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-24 |
| Master | assets/phobos-sounds/generated/n44-ballast-vent-low/n44-ballast-vent-low-441.flac (sha256 86b537ebd0304467052e91d2541f5ed9ddcfdeee5737e50bf83b5636c370d2f4) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 441, 8 steps, guidance 1.0 |
| Prompt | A long low breath of compressed air let out into deep water, a dull rumbling whoosh with soft heavy gurgling beneath it, fading away. Deep bass, warm and muffled, no ringing, no metallic tone, no splashing in a small tub. No voices, no music. Not alarming. Length: 8 seconds |
| Made into | oneshot, mono, 44100 Hz, Ogg Vorbis quality 5; filter adeclip, levelled_by loudness, to -25.84 LUFS, gain_db -8.64 |
| Levelled against | the game's MechGestatorCycle_Started (effective -29.3 LUFS) -7 dB, through volume 30 |
| Result | -25.8 LUFS, true peak -8.5 dBTP, 6.47 s; flags: none |
| File | sha256 5895e75952b18aa65a74a1523ea990bd661f15c0fa2f8f2097e9d220b65f08db, made 2027-01-02 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |
