# MissileWarning.ogg

**S247: the warning receiver's tone when a guided missile is launched at the player's own aircraft.** Made by arithmetic, by `assets/phobos-sounds/make_missile_warning.py` with ffmpeg, then prepared by scripts/art/export_sound.py. No model made it, and it holds no part of any recording.

| | |
| --- | --- |
| Picked by | the agent, for the owner to revise (made by arithmetic, as the over-the-horizon radar's sweeps were), 2026-12-06 |
| Master | assets/phobos-sounds/generated/missile-warning/missile-warning.flac (sha256 e0d578b5836f8d4c4fad87f1b793cfbed47aead36371c2fe9a2446c7e77cfe8f); run the script to make it again |
| How | 10 soft pulses a second of a 1150 Hz tone with 0.18 of its second harmonic, 60 ms each, for 1.5 s |
| Modelled on | the agent's own shape of a warning receiver's launch tone; nothing recorded is used |
| Made into | oneshot, mono, 44100 Hz, Ogg Vorbis quality 5; levelled_by loudness, to -26.58 LUFS, gain_db -9.48 |
| Levelled against | the game's TinyBell (effective -47.5 LUFS) +0 dB, through volume 9 |
| Result | -26.5 LUFS, true peak -18.3 dBTP, 1.46 s; flags: none |
| File | sha256 5b78f63ec0c13d2df4f55bc0b264abf813e704f9af15c5a65625ece48e9c916e, made 2026-12-06 with ffmpeg version 9.0.2-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers |

Not yet tested in game.
