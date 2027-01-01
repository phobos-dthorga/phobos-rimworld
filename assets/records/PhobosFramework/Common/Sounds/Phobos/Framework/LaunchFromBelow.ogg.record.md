# LaunchFromBelow.ogg

**S349: a launch heard from the rooms beneath it.** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-23 |
| Master | assets/phobos-sounds/generated/n41-launch-below/n41-launch-below-412.flac (sha256 4100da7a92ea9069a32e5b51e1ba18359ca93824ffffb39b0853360588bbb341) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 412, 8 steps, guidance 1.0 |
| Prompt | A missile leaving its silo heard from a bunker underground: a muffled rising roar shaking concrete, then falling silence and dust settling. Dry and clean, no voices, no music. Not loud, not alarming. Length: 12 seconds |
| Made into | oneshot, mono, 44100 Hz, Ogg Vorbis quality 5; filter lowpass=f=9000,lowpass=f=9000,lowpass=f=9000,lowpass=f=9000, levelled_by loudness, to -21.12 LUFS, gain_db -0.62 |
| Levelled against | the game's Thunder_OffMap (effective -39.6 LUFS) +2 dB, through volume 15 |
| Result | -21.2 LUFS, true peak -4.0 dBTP, 11.59 s; flags: none |
| File | sha256 84e24dcd7e4b4ff661975dad1f9650ad64c2aa80272f8d1f4ba5cbc3f7a0577b, made 2027-01-02 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |
