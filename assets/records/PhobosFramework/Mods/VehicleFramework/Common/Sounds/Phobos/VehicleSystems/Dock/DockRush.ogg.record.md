# DockRush.ogg

**Dry dock: the sea rushing in.** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2027-01-01 |
| Master | assets/phobos-sounds/generated/dock-flood-rush/dock-flood-rush-602.flac (sha256 0419a88f54b59d1f0e1224eefd454277bfc9e2288fdbf201e32b4dc2a3acc8b2) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 602, 8 steps, guidance 1.0 |
| Prompt | A great flow of sea water pouring through open sluices into a long concrete basin, heard from the dockside: a deep, broad, steady rush with low rumbling and churning foam beneath it. Even from start to end, no waves breaking, no music, no voices. Not harsh, no hiss, no shrill high notes. Length: 12 seconds |
| Made into | loop, mono, 44100 Hz, Ogg Vorbis quality 5; loop_span_s [0.9, 8.109], loop_match 0.158, loop_crossfade_s 0.25, loop_curve equal power, loop_seam_dip_db 0.0, filter lowpass=f=9000,lowpass=f=9000,lowpass=f=9000,lowpass=f=9000, levelled_by loudness, to -20.78 LUFS, gain_db 2.32 |
| Levelled against | the game's WoodFiredGenerator_Ambience (effective -35.5 LUFS) -3 dB, through volume 13 |
| Result | -21.0 LUFS, true peak -1.6 dBTP, 6.96 s; flags: none |
| File | sha256 c9c67743d36bf513888fd375243513d53a72f7cc4cdf8117648269c79249f82e, made 2027-01-01 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |
