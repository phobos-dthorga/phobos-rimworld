"""The warning receiver's missile-launch tone, made by arithmetic with ffmpeg and no model (docs/development/aircraft-countermeasures.md, ACM7; S247).

    python assets/phobos-sounds/make_missile_warning.py

A warning receiver tells its crew of a missile launched at them by a fast-pulsed high tone in the headset. The shape here is authored [A],
not measured from any real set: soft pulses of a 1,150 Hz tone with a little of its second harmonic, ten a second for one and a half
seconds, so it is plainly a warning without being shrill. It is played quietly, under the game's letter bell (TinyBell).

It writes the master (generated/missile-warning/missile-warning.flac) with its record. Then: python scripts/art/export_sound.py
assets/phobos-sounds/exports.json --only MissileWarning
"""
import hashlib
import json
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import sound_review  # noqa: E402

OUT = ROOT / 'assets' / 'phobos-sounds' / 'generated' / 'missile-warning' / 'missile-warning.flac'
RATE, SECONDS = 48000, 1.5
PULSES, ON = 10.0, 0.06          # A second, and how long each sounds, in seconds.
TONE, HARMONIC = 1150, 0.18      # Hz, and how strong its second harmonic is.


def main():
    exe = sound_review.find_ffmpeg()
    if exe is None:
        print('ffmpeg was not found: set FFMPEG, or install it (winget install Gyan.FFmpeg)', file=sys.stderr)
        return 2
    OUT.parent.mkdir(parents=True, exist_ok=True)
    at = f'mod(t,{1 / PULSES:.6f})'
    gate = f'lt({at},{ON})*pow(abs(sin(PI*{at}/{ON})),0.7)'
    tone = f'(sin(2*PI*{TONE}*t)+{HARMONIC}*sin(4*PI*{TONE}*t))'
    source = f"aevalsrc='0.45*{gate}*{tone}':s={RATE}:d={SECONDS}"
    graph = (f'highpass=f=300:p=2,lowpass=f=4000:p=2,afade=t=in:d=0.02,afade=t=out:st={SECONDS - 0.15}:d=0.15,'
             f'aformat=channel_layouts=stereo')
    sound_review.run_ffmpeg(exe, ['-f', 'lavfi', '-i', source, '-af', graph, '-c:a', 'flac', str(OUT)])
    OUT.with_suffix('.json').write_text(json.dumps({
        'kind': 'synthesis', 'file': OUT.name, 'sha256': hashlib.sha256(OUT.read_bytes()).hexdigest(),
        'script': 'assets/phobos-sounds/make_missile_warning.py',
        'how': f'{PULSES:g} soft pulses a second of a {TONE} Hz tone with {HARMONIC:g} of its second harmonic, {ON * 1000:g} ms each, for {SECONDS:g} s',
        'after': "the agent's own shape of a warning receiver's launch tone; nothing recorded is used",
    }, indent=2) + '\n', encoding='utf-8')
    print('wrote', OUT.relative_to(ROOT).as_posix())
    return 0


if __name__ == '__main__':
    sys.exit(main())
