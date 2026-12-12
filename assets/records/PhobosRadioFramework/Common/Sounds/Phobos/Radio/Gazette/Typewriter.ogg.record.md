# Typewriter.ogg

**S253: an office typewriter's keys, carriage and bell, typing an issue of the colony's paper.** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-12 |
| Master | assets/phobos-sounds/generated/gazette-typewriter/gazette-typewriter-262.flac (sha256 8eb1757c8063ca1eb8716589b6e3efe1342a655baf5377dab1be23f4f8d92af7) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 262, 8 steps, guidance 1.0 |
| Prompt | An old manual office typewriter being typed on steadily in a quiet room, heard from a couple of metres away: crisp mechanical clacks of the keys in quick uneven bursts, the soft thud of the typebars, a small bright bell ding near the end of a line, then the ratcheting zip of the carriage being returned. Mid pitched, dry, calm, no voices, no music. Not alarming. Length: 8 seconds |
| Made into | oneshot, mono, 44100 Hz, Ogg Vorbis quality 5; levelled_by loudness, to -20.48 LUFS, gain_db 7.5 |
| Levelled against | the game's Recipe_Smith (effective -34.9 LUFS) -4 dB, through volume 12 |
| Result | -27.6 LUFS, true peak -0.9 dBTP, 5.58 s; flags: highs, spiky |
| File | sha256 a08184de0f48dc0151efaf2585b2a1a46be1a0177c018946963c0e06b812eecf, made 2026-12-12 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |
