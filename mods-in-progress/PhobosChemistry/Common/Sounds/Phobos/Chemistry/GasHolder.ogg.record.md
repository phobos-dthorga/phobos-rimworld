# GasHolder.ogg

**S185: a gas holder's bell moving, now and then.** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-04 |
| Master | assets/phobos-sounds/generated/n22-gas-holder/n22-gas-holder-223.flac (sha256 73606b477e19e719732cfd0d77c80b45f519b87f0542ac7ecdbf6e58af00d92d) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 223, 8 steps, guidance 1.0 |
| Prompt | An old iron gas holder bell floating in its water tank as it slowly rises: two or three long, low, soft metal creaks and a little water lapping against iron. Deep and calm, spacious, no squeal, nothing else. Not loud, not alarming. Length: 8 seconds |
| Made into | oneshot, mono, 44100 Hz, Ogg Vorbis quality 5; filter lowpass=f=8000,lowpass=f=8000,lowpass=f=8000,lowpass=f=8000, levelled_by true peak, to -16.66 dBTP, gain_db -0.36 |
| Levelled against | the game's Metal_Drop (effective peak -22.7 dB) -6 dB, through volume 25 |
| Result | -39.6 LUFS, true peak -17.3 dBTP, 6.44 s; flags: highs, spiky |
| File | sha256 3880489e0261bfdc48aeeb6885490c3cee4631fc110df902eb8b715b426a30ac, made 2026-12-04 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |

Not yet tested in game.
