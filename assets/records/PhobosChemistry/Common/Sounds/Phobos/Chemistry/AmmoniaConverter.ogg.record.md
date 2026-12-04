# AmmoniaConverter.ogg

**S176: an ammonia converter sending its gas round.** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-04 |
| Master | assets/phobos-sounds/generated/n22-ammonia-converter/n22-ammonia-converter-223.flac (sha256 f5644501391213b6853e06f31497467a068c251ad4ba1e50221ba4b6c1dd009b) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 223, 8 steps, guidance 1.0 |
| Prompt | A slow, heavy reciprocating gas compressor with a big iron flywheel: a deep, regular piston thump and turning flywheel with gas rushing softly through thick pipes, heard from a few metres away. Very low pitched, even and unbroken, no high whine, no rattling. Not loud, not alarming. Length: 10 seconds |
| Made into | loop, mono, 44100 Hz, Ogg Vorbis quality 5; loop_span_s [0.5, 9.3664], loop_match 0.164, loop_crossfade_s 1.0, loop_curve equal power, loop_seam_dip_db 0.28, filter volume=volume='pow(10,-0.05*t)':eval=frame, levelled_by loudness, to -18.78 LUFS, gain_db 11.52 |
| Levelled against | the game's ChemfuelFiredGenerator_Ambience (effective -36.5 LUFS) +0 dB, through volume 13 |
| Result | -18.9 LUFS, true peak -4.7 dBTP, 7.87 s; flags: none |
| File | sha256 8d26c3cc67b7fc4a4d0fb1a0c37cb403c1af128377a057839af9797ee3cc9cd4, made 2026-12-04 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |

Not yet tested in game.
