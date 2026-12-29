# Typewriter.ogg

**S253: an office typewriter's keys, carriage and bell, typing an issue of the colony's paper.** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/art-and-sound/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-12 |
| Master | assets/phobos-sounds/generated/gazette-typewriter/gazette-typewriter-263.flac (sha256 365dec0fa2c54245126416a288ea040e8b55cc837378dba5985f95478ab5f703) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 263, 8 steps, guidance 1.0 |
| Prompt | An old manual office typewriter being typed on steadily in a quiet room, heard from a couple of metres away: crisp mechanical clacks of the keys in quick uneven bursts, the soft thud of the typebars, a small bright bell ding near the end of a line, then the ratcheting zip of the carriage being returned. Mid pitched, dry, calm, no voices, no music. Not alarming. Length: 8 seconds |
| Made into | oneshot, mono, 44100 Hz, Ogg Vorbis quality 5; levelled_by loudness, to -20.48 LUFS, gain_db 8.3 |
| Levelled against | the game's Recipe_Smith (effective -34.9 LUFS) -4 dB, through volume 12 |
| Result | -30.3 LUFS, true peak -1.4 dBTP, 5.91 s; flags: highs, spiky |
| File | sha256 65fedcd53eb6999aaefe80edcca25e7c82212c85d58e408c13112f49ebcd8039, made 2026-12-12 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |
