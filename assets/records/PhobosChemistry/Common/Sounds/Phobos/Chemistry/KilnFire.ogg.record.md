# KilnFire.ogg

**S172: a lime kiln burning.** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-04 |
| Master | assets/phobos-sounds/generated/n22-kiln-fire/n22-kiln-fire-223.flac (sha256 9d217528516ae48e9ed5e681b80eaf278402063c939bb999069546fd50a38e95) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 223, 8 steps, guidance 1.0 |
| Prompt | A wood and charcoal fire burning steadily in the brick fire box of an old lime kiln: a deep, soft, even roar of draught with small muffled crackles behind a closed iron door and now and then a stone settling, heard from a few metres away. Low pitched, steady and unbroken, no wind, no voices. Not loud, not alarming. Length: 10 seconds |
| Made into | loop, mono, 44100 Hz, Ogg Vorbis quality 5; loop_span_s [0.2, 9.4328], loop_match 0.22, loop_crossfade_s 1.0, loop_curve equal power, loop_seam_dip_db 0.0, levelled_by loudness, to -20.78 LUFS, gain_db 7.9 |
| Levelled against | the game's WoodFiredGenerator_Ambience (effective -35.5 LUFS) -3 dB, through volume 13 |
| Result | -20.9 LUFS, true peak -0.9 dBTP, 8.23 s; flags: none |
| File | sha256 88fae20676d8eb62943916a259a8309cc34ad1b90368b461a04e2ad8d9231321, made 2026-12-04 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |

Not yet tested in game.
