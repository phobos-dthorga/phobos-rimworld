# FirePump.ogg

**S362: an aircraft's fire tank pumped full.** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-23 |
| Master | assets/phobos-sounds/generated/n41-fire-pump/n41-fire-pump-411.flac (sha256 532631503a0445c641ffbf2614f2bad4db5769fa7ebf5686b3e1ab4ebb672164) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 411, 8 steps, guidance 1.0 |
| Prompt | A diesel fire pump running steadily at a pond: a chugging engine and water pulsing in a hose. Continuous. Dry and clean, no voices, no music. Not loud, not alarming. Length: 10 seconds |
| Made into | loop, mono, 44100 Hz, Ogg Vorbis quality 5; loop_span_s [0.2, 9.2467], loop_match 0.426, loop_crossfade_s 0.5, loop_curve equal gain, loop_seam_dip_db 0.0, filter lowpass=f=9000,lowpass=f=9000,lowpass=f=9000,lowpass=f=9000, levelled_by loudness, to -24.78 LUFS, gain_db 2.72 |
| Levelled against | the game's ChemfuelFiredGenerator_Ambience (effective -36.5 LUFS) -6 dB, through volume 13 |
| Result | -24.9 LUFS, true peak -5.8 dBTP, 8.55 s; flags: none |
| File | sha256 ab6aba80dfd7371a0a7ad919351248ae7d906ba312d1fc8a98f1dd2dba07e91d, made 2027-01-02 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |
