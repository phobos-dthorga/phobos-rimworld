# MissileHatch.ogg

**S353: a missile hatch opening.** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-23 |
| Master | assets/phobos-sounds/generated/n41-missile-hatch/n41-missile-hatch-413.flac (sha256 707597ef8ce645e3dee57982af69384910722973ba1203eb5aefc5d83e7bcfef) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 413, 8 steps, guidance 1.0 |
| Prompt | A very large thick missile tube hatch lifting on hydraulic rams: heavy low hum, a creak of steel, a deep final thud. Dry and clean, no voices, no music. Not loud, not alarming. Length: 8 seconds |
| Made into | oneshot, mono, 44100 Hz, Ogg Vorbis quality 5; filter alimiter=limit=0.5:attack=5:release=120:level=false,lowpass=f=9000,lowpass=f=9000,lowpass=f=9000,lowpass=f=9000, levelled_by loudness, to -21.84 LUFS, gain_db 3.36 |
| Levelled against | the game's MechGestatorCycle_Started (effective -29.3 LUFS) -3 dB, through volume 30 |
| Result | -21.9 LUFS, true peak -3.5 dBTP, 6.23 s; flags: none |
| File | sha256 59609224ad2122498102df774df47e83e90064759df804e2fa629c147448d247, made 2027-01-02 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |
