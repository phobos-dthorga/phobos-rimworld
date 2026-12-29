# Duplicator.ogg

**S254: a stencil duplicator's drum cranked by hand, paper fed through and stacked.** Made with generative AI: ComfyUI 0.41.0, local, Stable Audio 3 Small SFX, distilled (Stability AI, Stability AI Community License; Comfy-Org packaging), run locally, prompted by the Phobos art scripts, then prepared by scripts/art/export_sound.py. The model's outputs belong to their maker under the Stability AI Community License; shipping them needs no notice (docs/development/art-and-sound/sound-generation.md).

| | |
| --- | --- |
| Picked by | the owner, 2026-12-12 |
| Master | assets/phobos-sounds/generated/gazette-duplicator/gazette-duplicator-272.flac (sha256 bcceb1ffe8d9cf4b1b8577f2da649836d292c315d213879d276d0106bcf3296a) |
| Model | stable_audio_3_small_sfx.safetensors (sha256 ed9cf1b6172f1a8c2921a9560c21109ff3239524563ced9dce6dcdef41e2f515), seed 272, 8 steps, guidance 1.0 |
| Prompt | An old hand-cranked office stencil duplicator printing steadily in a quiet room, heard from a couple of metres away: a heavy metal drum turning with a soft rhythmic whirr and clunk at every turn, the slap and swish of a paper sheet fed through and dropping onto a tray, the creak of a crank handle. Mechanical, even, calm, no voices, no music. Not alarming. Length: 8 seconds |
| Made into | oneshot, mono, 44100 Hz, Ogg Vorbis quality 5; levelled_by loudness, to -19.48 LUFS, gain_db 2.9 |
| Levelled against | the game's Recipe_Smith (effective -34.9 LUFS) -3 dB, through volume 12 |
| Result | -31.9 LUFS, true peak -1.4 dBTP, 5.78 s; flags: highs, spiky |
| File | sha256 f61ad12b573d817cfa38cd20ea3d1fef6237fb3fef8f481f3ca60fc1ebb124b8, made 2026-12-12 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |
