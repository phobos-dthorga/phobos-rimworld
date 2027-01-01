# LaunchFarOff2.ogg

**S350: a launch heard from another map close by (one of four, at random).** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-24 |
| Master | assets/phobos-sounds/generated/n44-launch-far-thunder/n44-launch-far-thunder-441.flac (sha256 7e164c08eed58becfa587509c9c7674e98bc1c8af928922548257fa0be08b44e) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 441, 8 steps, guidance 1.0 |
| Prompt | A giant rocket launching many kilometres away, heard as rolling thunder: a very deep, chest-shaking bass rumble with slow heavy crackling, echoing off distant mountains, a huge long reverberation rolling on and on as it fades. No voices, no music. Not alarming. Length: 18 seconds |
| Made into | oneshot, mono, 44100 Hz, Ogg Vorbis quality 5; filter alimiter=limit=0.5:attack=5:release=120:level=false, levelled_by loudness, to -23.12 LUFS, gain_db 1.68 |
| Levelled against | the game's Thunder_OffMap (effective -39.6 LUFS) +0 dB, through volume 15 |
| Result | -23.1 LUFS, true peak -4.0 dBTP, 15.55 s; flags: none |
| File | sha256 c3034cfe4fe6d7a0839f9ee7cf28e66554e8d4d4c9b9f2cde8c9de0f5f5d98ca, made 2027-01-02 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |
