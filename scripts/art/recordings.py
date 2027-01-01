"""Real recordings of a real machine, from their public pages to candidates on the listening page.

    python scripts/art/recordings.py fetch assets/phobos-sounds/recordings/osprey.json [--record]
    python scripts/art/recordings.py import assets/phobos-sounds/recordings/tractors.json [--record]
    python scripts/art/recordings.py build assets/phobos-sounds/recordings/tractors.json
    python scripts/art/recordings.py cut assets/phobos-sounds/recordings/osprey.json
    python scripts/art/sound_review.py <work folder>/recordings/osprey/candidates

The owner's rule of 19 Nov 2026 (assets/AGENTS.md): a real, named machine may sound like itself from real recordings that are public
domain, CC0 or CC BY with credit. A manifest names each source (its page, the file it links, its credit and SHA-256) and each cut
(a role, a start and a length, whether it loops). fetch downloads each source into its own folder under the art tools' working
folder (scripts/art/art_paths.py; K: on the owner's PC), refuses a DVIDS page that does not say PUBLIC DOMAIN, checks the file's
SHA-256 against the manifest (--record writes it there instead, for a new source), and keeps its sound as lossless FLAC. cut writes
each cut as a FLAC with a record beside it, in the folder layout sound_review.py reads (one folder per role), so recordings are
judged on the same page, with the same spectrograms and flags, as generated sounds. Downloads are untrusted data: only ffmpeg reads
them, and nothing in them is run. Uses no graphics card. ffmpeg as sound_review.py finds it.

import (20 Nov 2026, the Thane tractors): a source with "local" names a file the owner downloaded by hand into the set's folder (Freesound
serves originals only to a signed-in account, which agents never use). It is hash-checked and kept as FLAC exactly as fetch does; fetch
passes such a source over. A source may carry its own "licence" (CC0, CC BY 4.0), which its cuts' records carry in place of the set's.

build (20 Nov 2026, the Thane T400): a manifest's "builds" make a candidate from stretches of its sources, each lowered by a factor
(pitch and speed together, as a slower, bigger engine) and mixed at a gain, for a machine no open recording exists of. Its record
credits every source it uses and says it was built, a simplification.

bursts (1 Jan 2027, the AC-130U's guns): a manifest's "bursts" fire real single shots one after another at a gun's own rate, for a gun whose
whole burst no open recording holds, each shot ringing on under the next. Offer the owner these, not only the one shot.

dataset (20 Dec 2026, the sound LoRA pilot, docs/development/sound-lora-pilot.md): a dataset manifest
(assets/phobos-sounds/lora/<name>.json) names cuts already made by cut, each with a caption and an optional ffmpeg repair, and
writes them as a training set for Stability's train_lora.py: each clip as FLAC beside a same-named .txt caption (the trigger word
first, then the caption, then "Length: N seconds"), under the LoRA work folder (loraWorkPath, never synced or committed), with a
manifest.json there giving each clip's hash, source, credit and licence. It refuses a clip whose licence is not public domain or
CC0 (the owner's card sl-own-picks: CC BY may ship as a sound, but no credit can follow a sound into a model's weights), a clip the
listening page flagged as clipped, and a clip whose cut note says to listen for voices (no voice detector is installed).

    python scripts/art/recordings.py dataset assets/phobos-sounds/lora/sound-aircraft-v1.json
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys
import time
import urllib.request

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402
from sound_review import find_ffmpeg  # noqa: E402

USER_AGENT = 'Mozilla/5.0 (compatible; phobos-rimworld recordings tool)'
PUBLIC_DOMAIN = re.compile(r'PUBLIC\s+DOMAIN', re.I)
CHUNK = 1 << 20


def sha256_file(path):
    digest = hashlib.sha256()
    with open(path, 'rb') as handle:
        for block in iter(lambda: handle.read(CHUNK), b''):
            digest.update(block)
    return digest.hexdigest()


def get(url, timeout=120):
    return urllib.request.urlopen(urllib.request.Request(url, headers={'User-Agent': USER_AGENT}), timeout=timeout)


def page_is_public_domain(html):
    """Whether a DVIDS page marks its media PUBLIC DOMAIN (its usage line); a page without it is refused."""
    return bool(PUBLIC_DOMAIN.search(html))


def set_folder(manifest):
    return art_paths.work('recordings', manifest['set'])


def cut_name(cut):
    """A stable file name for a cut: role, source and start in tenths of a second, and "repaired" when it carries a filter."""
    return f'{cut["role"]}-{cut["source"]}-{int(round(float(cut["start"]) * 10)):05d}' + ('-repaired' if cut.get('filter') else '')


def cut_record(manifest, cut):
    """The record written beside a cut: what sound_review.py reads (loop, seconds) and what an export's record must carry."""
    source = manifest['sources'][cut['source']]
    comb = cut.get('comb', manifest.get('comb'))
    record = {'kind': 'recording', 'loop': bool(cut.get('loop')), 'seconds': cut['seconds'], 'start': cut['start'],
            'role': cut['role'], 'note': cut.get('note', ''), 'source_page': source['page'], 'source_title': source['title'],
            'credit': source['credit'], 'licence': source.get('licence', manifest['licence']), 'source_sha256': source.get('sha256', '')}
    if comb:
        record['comb'] = comb  # The comb sound_review.py measures: the set's, unless the cut says false (a wind-down).
    if cut.get('filter'):
        record['filter'] = cut['filter']  # A repair, such as a declip (20 Nov 2026): said in the record, as it changes the recording.
    return record


def fetch(manifest_path, record=False):
    manifest = json.loads(Path(manifest_path).read_text(encoding='utf-8'))
    exe = find_ffmpeg()
    folder = set_folder(manifest)
    changed = False
    for key, source in manifest['sources'].items():
        if source.get('local'):
            print(f'{key}: downloaded by hand, passed over (run import)')
            continue
        html = get(source['page'], 60).read().decode('utf-8', 'replace')
        if not page_is_public_domain(html):
            print(f'{key}: refused, its page does not say PUBLIC DOMAIN ({source["page"]})')
            continue
        target = folder / 'downloads' / key / source['file_url'].rsplit('/', 1)[1]
        target.parent.mkdir(parents=True, exist_ok=True)
        if not target.is_file():
            with get(source['file_url']) as response, open(target, 'wb') as handle:
                for block in iter(lambda: response.read(CHUNK), b''):
                    handle.write(block)
        digest = sha256_file(target)
        if record and source.get('sha256') != digest:
            source['sha256'], changed = digest, True
        elif source.get('sha256') != digest:
            print(f'{key}: refused, SHA-256 {digest} is not the manifest\'s {source.get("sha256")}; --record writes it if the new file is wanted')
            continue
        audio = folder / 'audio' / f'{key}.flac'
        audio.parent.mkdir(parents=True, exist_ok=True)
        if not audio.is_file():
            subprocess.run([exe, '-v', 'error', '-y', '-i', str(target), '-vn', '-c:a', 'flac', str(audio)], check=True)
        print(f'{key}: {target.stat().st_size // 1_000_000} MB, audio at {audio}')
    if changed:
        with open(manifest_path, 'w', encoding='utf-8', newline='\n') as handle:  # The repository's line endings, not Windows'.
            handle.write(json.dumps(manifest, indent=1, ensure_ascii=False) + '\n')
        print(f'wrote the new hashes into {manifest_path}')
    (folder / 'fetched.json').write_text(json.dumps({'when': time.strftime('%Y-%m-%d %H:%M'), 'manifest': str(manifest_path)}),
                                         encoding='utf-8')


def import_local(manifest_path, record=False):
    """The sources the owner downloaded by hand ("local", a file name in the set's folder): hash-checked and kept as FLAC."""
    manifest = json.loads(Path(manifest_path).read_text(encoding='utf-8'))
    exe = find_ffmpeg()
    folder = set_folder(manifest)
    changed = False
    for key, source in manifest['sources'].items():
        if not source.get('local'):
            continue
        target = folder / source['local']
        if not target.is_file():
            print(f'{key}: missing, download {source["page"]} into {folder}')
            continue
        digest = sha256_file(target)
        if record and source.get('sha256') != digest:
            source['sha256'], changed = digest, True
        elif source.get('sha256') != digest:
            print(f'{key}: refused, SHA-256 {digest} is not the manifest\'s {source.get("sha256")}; --record writes it if the new file is wanted')
            continue
        audio = folder / 'audio' / f'{key}.flac'
        audio.parent.mkdir(parents=True, exist_ok=True)
        if not audio.is_file():
            subprocess.run([exe, '-v', 'error', '-y', '-i', str(target), '-vn', '-c:a', 'flac', str(audio)], check=True)
        print(f'{key}: {target.stat().st_size // 1_000_000} MB, audio at {audio}')
    if changed:
        with open(manifest_path, 'w', encoding='utf-8', newline='\n') as handle:  # The repository's line endings, not Windows'.
            handle.write(json.dumps(manifest, indent=1, ensure_ascii=False) + '\n')
        print(f'wrote the new hashes into {manifest_path}')


def build_graph(layers, seconds, rates):
    """The ffmpeg filter graph for a build: each layer to mono, lowered by resampling (asetrate), set to 48 kHz, its gain, trimmed to
    the build's length, then mixed without normalising. rates: each layer's source sample rate. Game-free, so it is tested."""
    parts = []
    for i, layer in enumerate(layers):
        parts.append(f'[{i}:a]aformat=channel_layouts=mono,asetrate={int(rates[i] * float(layer["lower"]))},aresample=48000,'
                     f'volume={float(layer.get("gain_db", 0))}dB,atrim=0:{seconds}[l{i}]')
    if len(layers) == 1:
        return parts[0].replace('[l0]', '[o]')
    return (';'.join(parts) + ';' + ''.join(f'[l{i}]' for i in range(len(layers)))
            + f'amix=inputs={len(layers)}:normalize=0:duration=shortest[o]')


def build_record(manifest, item):
    sources = sorted({layer['source'] for layer in item['layers']})
    credits = '; '.join(f"{manifest['sources'][s]['credit']} ({manifest['sources'][s].get('licence', manifest['licence'])}, "
                        f"{manifest['sources'][s]['page']})" for s in sources)
    return {'kind': 'recording-built', 'loop': bool(item.get('loop')), 'seconds': item['seconds'], 'role': item['role'],
            'note': item.get('note', ''), 'layers': item['layers'], 'credit': credits,
            'licence': ', '.join(sorted({manifest['sources'][s].get('licence', manifest['licence']) for s in sources}))}


def source_rate(exe, path):
    probe = str(Path(exe).with_name(Path(exe).name.replace('ffmpeg', 'ffprobe')))
    out = subprocess.run([probe, '-v', 'error', '-select_streams', 'a:0', '-show_entries', 'stream=sample_rate', '-of', 'csv=p=0',
                          str(path)], capture_output=True, text=True, check=True).stdout.strip()
    return int(out)


def build(manifest_path):
    manifest = json.loads(Path(manifest_path).read_text(encoding='utf-8'))
    exe = find_ffmpeg()
    folder = set_folder(manifest)
    for item in manifest.get('builds', []):
        audio = [folder / 'audio' / f'{layer["source"]}.flac' for layer in item['layers']]
        if not all(a.is_file() for a in audio):
            print(f'{item["name"]}: skipped, a source is missing (run fetch or import first)')
            continue
        out = folder / 'candidates' / item['role'] / f'{item["role"]}-{item["name"]}.flac'
        out.parent.mkdir(parents=True, exist_ok=True)
        args = [exe, '-v', 'error', '-y']
        for layer, path in zip(item['layers'], audio):
            args += ['-ss', str(layer['start']), '-t', str(layer['seconds']), '-i', str(path)]
        graph = build_graph(item['layers'], item['seconds'], [source_rate(exe, a) for a in audio])
        subprocess.run(args + ['-filter_complex', graph, '-map', '[o]', '-c:a', 'flac', str(out)], check=True)
        out.with_suffix('.json').write_text(json.dumps(build_record(manifest, item), indent=1, ensure_ascii=False), encoding='utf-8')
        print(f'built {out.name}')


def burst_times(rounds, per_second):
    """When each round of a burst is fired, in seconds from its start."""
    return [i / float(per_second) for i in range(int(rounds))]


def mix_burst(shots, rounds, per_second, rate, voices=0, last=None):
    """One burst as samples: the shots (mono arrays) fired in turn, each ringing on under those after it. With `voices`, a round falls
    silent when that many later ones have begun, as the game cuts the oldest when a sound reaches its maxVoices. `last` is added once,
    with the last round: the echo a burst leaves behind it. Game-free, so it is tested."""
    import numpy as np  # noqa: PLC0415  (only for bursts)
    times = burst_times(rounds, per_second)
    placed = []
    for i, when in enumerate(times):
        shot = shots[i % len(shots)]
        if voices and i + voices < len(times):
            shot = shot[:int(round((times[i + voices] - when) * rate))]
        placed.append((int(round(when * rate)), shot))
    if last is not None:
        placed.append((int(round(times[-1] * rate)), last))
    out = np.zeros(max(start + len(shot) for start, shot in placed), dtype=np.float64)
    for start, shot in placed:
        out[start:start + len(shot)] += shot
    return out


def shot_samples(exe, folder, layers, rate=48000):
    """One shot as samples: its layers (source, start, seconds, and where wanted filter, lower, gain_db, at, fade), mixed. `fade` is how
    long the end takes to die away, so the background behind a tail does not stop dead; `at` is when a layer comes in."""
    import numpy as np  # noqa: PLC0415
    parts = []
    for layer in layers:
        path = folder / 'audio' / f'{layer["source"]}.flac'
        chain = ['aformat=channel_layouts=mono'] + ([layer['filter']] if layer.get('filter') else [])
        if float(layer.get('lower', 1)) != 1:
            chain.append(f'aresample={rate},asetrate={int(rate * float(layer["lower"]))}')
        chain += [f'aresample={rate}', f'volume={float(layer.get("gain_db", 0))}dB']
        raw = subprocess.run([exe, '-v', 'error', '-ss', str(layer['start']), '-t', str(layer['seconds']), '-i', str(path), '-af', ','.join(chain),
                              '-f', 'f32le', '-ac', '1', '-ar', str(rate), '-'], capture_output=True, check=True).stdout
        samples = np.frombuffer(raw, np.float32).astype(np.float64)
        start = min(len(samples), int(rate * 0.003))
        samples[:start] *= np.linspace(0, 1, start)
        end = min(len(samples), int(rate * float(layer.get('fade', 0.02))))
        samples[len(samples) - end:] *= 0.5 + 0.5 * np.cos(np.linspace(0, np.pi, end))
        parts.append((int(rate * float(layer.get('at', 0))), samples))
    out = np.zeros(max(at + len(samples) for at, samples in parts))
    for at, samples in parts:
        out[at:at + len(samples)] += samples
    return out


def bursts(manifest_path):
    """A manifest's "bursts": a gun's shots fired one after another at its own rate, from real single shots, for a gun whose whole burst no
    open recording holds (1 Jan 2027, the AC-130U's 25 mm Gatling). Each item's "beside" are other counts of rounds to hear next to it."""
    manifest = json.loads(Path(manifest_path).read_text(encoding='utf-8'))
    exe, folder, rate = find_ffmpeg(), set_folder(manifest), 48000
    for item in manifest.get('bursts', []):
        layers = [layer for shot in item['shots'] for layer in shot] + item.get('last', [])
        missing = [layer['source'] for layer in layers if not (folder / 'audio' / f'{layer["source"]}.flac').is_file()]
        if missing:
            print(f'{item["name"]}: skipped, {missing[0]} is missing (run fetch first)')
            continue
        shots = [shot_samples(exe, folder, shot) for shot in item['shots']]
        last = shot_samples(exe, folder, item['last']) if item.get('last') else None
        out = folder / 'candidates' / item['role'] / f'{item["role"]}-{item["name"]}.flac'
        (out.parent / 'beside').mkdir(parents=True, exist_ok=True)
        takes = [(out, item['rounds'])] + [(out.parent / 'beside' / f'{out.stem}-{rounds}.flac', rounds) for rounds in item.get('beside', [])]
        for path, rounds in takes:
            mixed = mix_burst(shots, rounds, item['per_second'], rate, int(item.get('voices', 0)), last)
            mixed = mixed * (10 ** (float(item.get('over_db', 3)) / 20) / max(abs(mixed).max(), 1e-9))
            subprocess.run([exe, '-v', 'error', '-y', '-f', 'f32le', '-ar', str(rate), '-ac', '1', '-i', '-', '-af',
                            'alimiter=level=0:limit=0.85:attack=1:release=60', '-c:a', 'flac', str(path)],
                           input=mixed.astype('<f4').tobytes(), check=True)
            print(f'built {path.name}: {len(mixed) / rate:.1f} s')
        record = {**build_record(manifest, {**item, 'layers': layers, 'seconds': round(len(mix_burst(
            shots, item['rounds'], item['per_second'], rate, int(item.get('voices', 0)), last)) / rate, 2)}),
                  'rounds': item['rounds'], 'per_second': item['per_second'], 'voices': int(item.get('voices', 0))}
        out.with_suffix('.json').write_text(json.dumps(record, indent=1, ensure_ascii=False), encoding='utf-8')


def cut(manifest_path):
    manifest = json.loads(Path(manifest_path).read_text(encoding='utf-8'))
    exe = find_ffmpeg()
    folder = set_folder(manifest)
    made = 0
    for item in manifest['cuts']:
        audio = folder / 'audio' / f'{item["source"]}.flac'
        if not audio.is_file():
            print(f'{cut_name(item)}: skipped, {audio} is missing (run fetch first)')
            continue
        out = folder / 'candidates' / item['role'] / f'{cut_name(item)}.flac'
        out.parent.mkdir(parents=True, exist_ok=True)
        repair = ['-af', item['filter']] if item.get('filter') else []
        subprocess.run([exe, '-v', 'error', '-y', '-ss', str(item['start']), '-t', str(item['seconds']), '-i', str(audio)] + repair
                       + ['-c:a', 'flac', str(out)], check=True)
        out.with_suffix('.json').write_text(json.dumps(cut_record(manifest, item), indent=1, ensure_ascii=False), encoding='utf-8')
        made += 1
    print(f'{made} cuts under {folder / "candidates"}; next: python scripts/art/sound_review.py "{folder / "candidates"}"')


TRAINABLE_LICENCE = re.compile(r'public\s+domain|\bCC0\b', re.I)
UNTRAINABLE_LICENCE = re.compile(r'\bCC[ -]?BY\b', re.I)
VOICE_NOTE = re.compile(r'voice', re.I)


def trainable(licence):
    """Public domain or CC0, and nothing that asks for a credit a model's weights cannot carry (CC BY)."""
    return bool(licence) and bool(TRAINABLE_LICENCE.search(licence)) and not UNTRAINABLE_LICENCE.search(licence)


def dataset_refusal(record, flags):
    """Why a cut may not train, or None. record: the cut's .json; flags: the listening page's flag codes for it."""
    if not trainable(record.get('licence', '')):
        return f'licence "{record.get("licence", "")}" is not public domain or CC0'
    if 'clipped' in flags:
        return 'the listening page flagged it clipped'
    if VOICE_NOTE.search(record.get('note', '')):
        return 'its note says to listen for voices, and no voice detector is installed'
    return None


def caption_text(trigger, caption, seconds):
    return f'{trigger}, {caption.strip().rstrip(".")}. Length: {int(round(float(seconds)))} seconds'


def dataset(manifest_path):
    manifest = json.loads(Path(manifest_path).read_text(encoding='utf-8'))
    exe = find_ffmpeg()
    out_dir = Path(art_paths.lora_work_root()) / manifest['name'] / 'dataset'
    out_dir.mkdir(parents=True, exist_ok=True)
    reviews, written, refused = {}, [], []
    for clip in manifest['clips']:
        folder = art_paths.work('recordings', clip['recording'], 'candidates')
        if clip['recording'] not in reviews:
            review = folder / 'sound-review.json'
            reviews[clip['recording']] = json.loads(review.read_text(encoding='utf-8'))['candidates'] if review.is_file() else {}
        src = folder / clip['candidate']
        record = json.loads(src.with_suffix('.json').read_text(encoding='utf-8'))
        flags = [f['code'] for f in reviews[clip['recording']].get(clip['candidate'], {}).get('flags', [])]
        why = dataset_refusal(record, flags)
        if why:
            refused.append((clip['candidate'], why))
            continue
        stem = src.stem  # role-source-start: already names the aircraft
        out = out_dir / f'{stem}.flac'
        repair = ['-af', clip['filter']] if clip.get('filter') else []
        subprocess.run([exe, '-v', 'error', '-y', '-i', str(src)] + repair + ['-c:a', 'flac', str(out)], check=True)
        text = caption_text(manifest['trigger'], clip['caption'], record['seconds'])
        out.with_suffix('.txt').write_text(text, encoding='utf-8')
        written.append({'clip': out.name, 'sha256': sha256_file(out), 'caption': text, 'from': f'{clip["recording"]}/{clip["candidate"]}',
                        'filter': clip.get('filter', ''), 'source_page': record['source_page'], 'credit': record['credit'],
                        'licence': record['licence'], 'source_sha256': record.get('source_sha256', '')})
    (out_dir.parent / 'manifest.json').write_text(json.dumps({'name': manifest['name'], 'trigger': manifest['trigger'],
        'from': str(manifest_path), 'made': time.strftime('%Y-%m-%d %H:%M'), 'clips': written,
        'refused': [{'candidate': c, 'why': w} for c, w in refused]}, indent=1, ensure_ascii=False), encoding='utf-8')
    for c, w in refused:
        print(f'refused {c}: {w}')
    print(f'{len(written)} clips with captions in {out_dir}; {len(refused)} refused')


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.split('\n\n')[0])
    parser.add_argument('command', choices=('fetch', 'import', 'cut', 'build', 'bursts', 'dataset'))
    parser.add_argument('manifest')
    parser.add_argument('--record', action='store_true', help='fetch: write each file\'s SHA-256 into the manifest')
    args = parser.parse_args(argv)
    if args.command == 'fetch':
        fetch(args.manifest, args.record)
    elif args.command == 'import':
        import_local(args.manifest, args.record)
    elif args.command == 'build':
        build(args.manifest)
    elif args.command == 'bursts':
        bursts(args.manifest)
    elif args.command == 'dataset':
        dataset(args.manifest)
    else:
        cut(args.manifest)


if __name__ == '__main__':
    main()
