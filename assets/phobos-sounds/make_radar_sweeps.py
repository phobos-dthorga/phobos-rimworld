"""The over-the-horizon radar's sound, made by arithmetic with ffmpeg and no model (docs/development/radio-over-the-horizon.md, "Its sound").

    python assets/phobos-sounds/make_radar_sweeps.py

What an HF receiver set for speech hears of a radar that sweeps: each sweep crosses the few kilohertz it listens to in a moment, so it comes out as a short falling
chirp, twelve times a second. The rate is measured from the owner's own recording of a real one on the 20 m band (12.0 sweeps a second, 4 Dec 2026); no part of that
recording is used. The rest is authored: a chirp of 14 ms from 2,700 to 350 Hz, the same chirp again a little later by a longer way through the sky, the slow
fading of a signal that comes by the sky, and the band's own hiss under it.

It writes the master (generated/radar-sweeps/radar-sweeps.flac) with its record. Then: python scripts/art/export_sound.py assets/phobos-sounds/exports.json --only RadarSweeps
"""
import hashlib
import json
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import sound_review  # noqa: E402

OUT = ROOT / 'assets' / 'phobos-sounds' / 'generated' / 'radar-sweeps' / 'radar-sweeps.flac'
RATE, SECONDS = 48000, 3.4
SWEEPS = 12.0                       # A second, as measured.
CHIRP, HIGH, LOW = 0.014, 2700, 350  # Seconds, and Hz from and to.
ECHO, ECHO_SHARE = 0.0031, 0.45     # How much later the second way through the sky is, in seconds, and how strong.


def chirp(late):
    """One falling chirp each sweep, so many seconds late, as an ffmpeg expression of t."""
    at = f'mod(t+{1 / SWEEPS - late:.6f},{1 / SWEEPS:.8f})'
    fall = (HIGH - LOW) / CHIRP / 2
    return f'lt({at},{CHIRP})*pow(abs(sin(PI*{at}/{CHIRP})),0.6)*sin(2*PI*({HIGH}*{at}-{fall:.3f}*{at}*{at}))'


def main():
    exe = sound_review.find_ffmpeg()
    if exe is None:
        print('ffmpeg was not found: set FFMPEG, or install it (winget install Gyan.FFmpeg)', file=sys.stderr)
        return 2
    OUT.parent.mkdir(parents=True, exist_ok=True)
    fading = '(0.72+0.2*sin(2*PI*0.41*t+1)+0.08*sin(2*PI*1.3*t))'
    sweeps = f"aevalsrc='0.5*{fading}*({chirp(0)}+{ECHO_SHARE}*{chirp(ECHO)})':s={RATE}:d={SECONDS}"
    hiss = f'anoisesrc=r={RATE}:d={SECONDS}:c=pink:a=0.10:seed=12'
    graph = (f'[0:a][1:a]amix=inputs=2:normalize=0,highpass=f=280:p=2,lowpass=f=2800:p=2,'
             f'afade=t=in:d=0.25,afade=t=out:st={SECONDS - 0.7}:d=0.7,aformat=channel_layouts=stereo[out]')
    sound_review.run_ffmpeg(exe, ['-f', 'lavfi', '-i', sweeps, '-f', 'lavfi', '-i', hiss, '-filter_complex', graph, '-map', '[out]', '-c:a', 'flac', str(OUT)])
    OUT.with_suffix('.json').write_text(json.dumps({
        'kind': 'synthesis', 'file': OUT.name, 'sha256': hashlib.sha256(OUT.read_bytes()).hexdigest(),
        'script': 'assets/phobos-sounds/make_radar_sweeps.py',
        'how': f'{SWEEPS:g} falling chirps a second ({HIGH} to {LOW} Hz in {CHIRP * 1000:g} ms), each again {ECHO * 1000:g} ms later, with slow fading and pink noise',
        'after': "the rate of the owner's own recording of a real radar on the 20 m band; no part of the recording is used",
    }, indent=2) + '\n', encoding='utf-8')
    print('wrote', OUT.relative_to(ROOT).as_posix())
    return 0


if __name__ == '__main__':
    sys.exit(main())
