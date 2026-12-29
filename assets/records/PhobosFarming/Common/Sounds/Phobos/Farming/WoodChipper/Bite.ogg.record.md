# Bite.ogg

**S249: a wood chipper's knives biting into a log, a loud woody crunch.** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/art-and-sound/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-12 |
| Master | assets/phobos-sounds/generated/chipper-bite/chipper-bite-250.flac (sha256 cc4b4412d1df3328b8a432c2425b1233a97c7e5649b013d4bc394948eb4762b0) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 250, 8 steps, guidance 1.0 |
| Prompt | A log being fed into a spinning drum wood chipper outdoors: the drum's whir drops in pitch as it bites, a hard, rapid crunching and splintering of wood for about a second, then a dry rattle of wood chips blown out of a metal chute onto a pile, and the whir rising back. Low and mid pitched, mellow, no screech, no voices. Not alarming. Length: 3 seconds |
| Made into | oneshot, mono, 44100 Hz, Ogg Vorbis quality 5; levelled_by loudness, to -20.94 LUFS, gain_db 3.6 |
| Levelled against | the game's ChemfuelFiredGenerator_Ambience (effective -36.5 LUFS) +2 dB, through volume 21 |
| Result | -23.4 LUFS, true peak -1.3 dBTP, 1.6 s; flags: spiky |
| File | sha256 6f62dcb1b7edd8db2bc41dcc5107ea8670100a4f97bd651c19ed583f557c2bff, made 2026-12-12 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |
