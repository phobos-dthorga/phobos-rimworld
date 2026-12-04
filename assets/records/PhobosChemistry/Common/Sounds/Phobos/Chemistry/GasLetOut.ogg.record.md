# GasLetOut.ogg

**S183: gas let out on purpose, or by a relief valve.** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-04 |
| Master | assets/phobos-sounds/generated/n22-gas-let-out/n22-gas-let-out-222.flac (sha256 ba42c82ede817a88f42a53e5b1b9d3804da703f956cac19d396d728631bbf499) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 222, 8 steps, guidance 1.0 |
| Prompt | Gas let out of a storage tank through a wide vent pipe: a soft, low, airy rush that swells gently and dies away to nothing over a few seconds. Breathy and mellow, no high whistle, no screech. Not loud, not alarming. Length: 5 seconds |
| Made into | oneshot, mono, 44100 Hz, Ogg Vorbis quality 5; filter lowpass=f=10000,lowpass=f=10000,lowpass=f=10000,lowpass=f=10000, levelled_by loudness, to -15.14 LUFS, gain_db 25.8 |
| Levelled against | the game's HissJet (effective -17.1 LUFS) -6 dB, through volume 40 |
| Result | -17.4 LUFS, true peak -0.6 dBTP, 3.8 s; flags: highs |
| File | sha256 67a90f50a4e59c69a8e25734d24fcacee1f88029fd6d6b910810cc1bbb5d7a2c, made 2026-12-04 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |

Not yet tested in game.
