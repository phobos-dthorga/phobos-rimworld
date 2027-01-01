# LaunchFarOff1.ogg

**S350: a launch heard from another map close by (one of four, at random).** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-24 |
| Master | assets/phobos-sounds/generated/n44-launch-far-thunder/n44-launch-far-thunder-442.flac (sha256 db6828747ccb2bc96447e5f12a12c2fd9448982e488c2da5d97dbace7ed17993) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 442, 8 steps, guidance 1.0 |
| Prompt | A giant rocket launching many kilometres away, heard as rolling thunder: a very deep, chest-shaking bass rumble with slow heavy crackling, echoing off distant mountains, a huge long reverberation rolling on and on as it fades. No voices, no music. Not alarming. Length: 18 seconds |
| Made into | oneshot, mono, 44100 Hz, Ogg Vorbis quality 5; filter alimiter=limit=0.5:attack=5:release=120:level=false, levelled_by loudness, to -23.12 LUFS, gain_db 2.68 |
| Levelled against | the game's Thunder_OffMap (effective -39.6 LUFS) +0 dB, through volume 15 |
| Result | -23.2 LUFS, true peak -3.3 dBTP, 15.56 s; flags: none |
| File | sha256 fee1318141b7860c0f3591478e143188b28ef561cf083d121acd0cd78ed7a3fc, made 2027-01-02 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |
