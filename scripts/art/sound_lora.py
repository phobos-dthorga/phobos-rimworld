"""Compare a sound LoRA against no LoRA, on the base and the distilled model (docs/development/sound-lora-pilot.md).

    python scripts/art/sound_lora.py assets/phobos-sounds/lora/compare-aircraft-v1.json --stop-at 07:00
    python scripts/art/sound_lora.py assets/phobos-sounds/lora/compare-aircraft-v1.json --dry-run

The comparison file names the LoRA's checkpoint (under the LoRA work folder), the arms (a model, its steps and guidance, and a LoRA
strength, 0 for none), and the subjects (a prompt, a length, seeds, and the comb a real machine makes). Every arm gets the same
prompts and seeds; the trigger word is put in front only where the LoRA is on. ComfyUI is not known to load these LoRAs, so this drives
Stability's own tools, in their own Python environment (stableAudioPath), with the weights kept at hfHomePath.

Each sound is a FLAC with a record beside it, in the layout sound_review.py reads (one folder per arm and subject), under the LoRA work
folder: private, never committed. The listening page is made at the end, and a table of how often each arm turned at the real rate.
Uses the graphics card: only on the owner's go, and it stops when RimWorld starts, at the stop time, or when a disk runs short.
"""
import argparse
import datetime as _dt
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import subprocess
import sys
import time

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
MODELS = ('small-sfx', 'small-sfx-base')


def jobs(spec):
    """Every sound to make, in an order that loads each model once and puts its LoRA on once: no LoRA first."""
    out = []
    for arm in sorted(spec['arms'], key=lambda a: (MODELS.index(a['model']), a['strength'])):
        for subject in spec['subjects']:
            for seed in subject['seeds']:
                prompt = subject['prompt'] if not arm['strength'] else f'{spec["trigger"]}, {subject["prompt"]}'
                folder = f'{subject["name"]}--{arm["name"]}'
                out.append({'arm': arm['name'], 'model': arm['model'], 'steps': arm['steps'], 'cfg': arm['cfg'], 'strength': arm['strength'],
                            'subject': subject['name'], 'prompt': prompt, 'seconds': subject['seconds'], 'seed': seed,
                            'loop': bool(subject.get('loop')), 'comb': subject.get('comb'), 'file': f'{folder}/{folder}-{seed}.flac'})
    return out


def record(job, spec, data):
    """What sound_review.py reads, and what a shipped sound's record would have to carry."""
    out = {'file': Path(job['file']).name, 'sha256': hashlib.sha256(data).hexdigest(), 'date': _dt.datetime.now().isoformat(timespec='seconds'),
           'generator': f'Stability AI stable-audio-3, local, {job["model"]}', 'engine': f'stable-audio-3 {job["model"]}', 'prompt': job['prompt'],
           'seed': job['seed'], 'steps': job['steps'], 'cfg': job['cfg'], 'seconds_asked': job['seconds'], 'loop': job['loop'],
           'arm': job['arm'], 'ai_disclosure': 'Made with generative AI: Stable Audio 3 Small SFX (Stability AI), run locally.'}
    if job['strength']:
        out.update(lora=spec['checkpoint'], lora_strength=job['strength'], lora_trained_on=spec['set'])
    if job['comb']:
        out['comb'] = job['comb']
    return out


def comb_table(spec, reviewed):
    """Per arm, over the subjects with a known beat: how many tries turn at the real rate, and how many carry another flag."""
    combs = {s['name'] for s in spec['subjects'] if s.get('comb')}
    rows = {}
    for path, item in reviewed.items():
        subject, arm = path.replace('\\', '/').split('/')[0].split('--')
        codes = {flag['code'] for flag in item.get('flags', [])}
        row = rows.setdefault(arm, {'sounds': 0, 'other_flags': 0, 'with_comb': 0, 'comb_right': 0})
        row['sounds'] += 1
        row['other_flags'] += bool(codes - {'nocomb', 'wrongcomb'})
        if subject in combs:
            row['with_comb'] += 1
            row['comb_right'] += not codes & {'nocomb', 'wrongcomb'}
    return rows


def worker(plan_path):
    """Runs in Stability's own environment: makes each job's WAV, one line printed for each."""
    import torch
    import torchaudio
    from stable_audio_3 import StableAudioModel
    plan = json.loads(Path(plan_path).read_text(encoding='utf-8'))
    model, name, lora_on = None, None, False
    for job in plan['jobs']:
        if job['model'] != name:
            model = None
            torch.cuda.empty_cache()
            model, name, lora_on = StableAudioModel.from_pretrained(job['model']), job['model'], False
        if job['strength'] and not lora_on:
            model.load_lora([plan['checkpoint']])
            lora_on = True
        if lora_on:
            model.set_lora_strength(job['strength'])
        audio = model.generate(prompt=job['prompt'], duration=job['seconds'], steps=job['steps'], cfg_scale=job['cfg'], seed=job['seed'])
        out = Path(plan['wav']) / (job['file'].replace('/', '__') + '.wav')
        torchaudio.save(str(out), audio[0].float().cpu(), model.model.sample_rate)
        print(f'made {job["file"]}', flush=True)


def main(argv=None):
    if argv is None and sys.argv[1:2] == ['worker']:
        return worker(sys.argv[2])
    sys.path.insert(0, str(HERE))
    import art_paths
    import safeguards
    from sound_review import find_ffmpeg
    parser = argparse.ArgumentParser(description=__doc__.split('\n\n')[0])
    parser.add_argument('spec')
    parser.add_argument('--stop-at', default='07:00')
    parser.add_argument('--dry-run', action='store_true')
    args = parser.parse_args(argv)
    spec = json.loads(Path(args.spec).read_text(encoding='utf-8'))
    home = Path(art_paths.lora_work_root()) / spec['set']
    todo = [job for job in jobs(spec) if not (home / spec['name'] / job['file']).is_file()]
    print(f'{len(todo)} sounds to make in {home / spec["name"]}')
    checkpoint = home / spec['checkpoint']
    if args.dry_run or not todo:
        return 0
    if not checkpoint.is_file():
        print(f'no LoRA at {checkpoint}: train it first')
        return 2
    loader = importlib.util.spec_from_file_location('art_run', ROOT / 'scripts' / 'art-run.py')
    art_run = importlib.util.module_from_spec(loader)
    loader.loader.exec_module(art_run)
    clone, out_dir = Path(art_paths.stable_audio_root()), home / spec['name']
    wav = out_dir / 'wav'
    wav.mkdir(parents=True, exist_ok=True)
    stop = art_run.make_checker(safeguards.parse_stop_at(args.stop_at, _dt.datetime.now()), safeguards.DEFAULT_MIN_FREE_GB, [clone, out_dir],
                                safeguards.GAME_PROCESSES)
    reason = stop()
    if reason:
        print(f'not starting: {reason}')
        return art_run.NOT_STARTED
    plan = out_dir / 'plan.json'
    plan.write_text(json.dumps({'checkpoint': str(checkpoint), 'wav': str(wav), 'jobs': todo}), encoding='utf-8')
    env = dict(os.environ, HF_HOME=str(art_paths.hf_home()), PYTHONIOENCODING='utf-8')
    with open(out_dir / 'worker.log', 'ab') as log:
        process = subprocess.Popen([str(clone / '.venv' / 'Scripts' / 'python.exe'), str(Path(__file__).resolve()), 'worker', str(plan)],
                                   cwd=str(clone), env=env, stdout=log, stderr=subprocess.STDOUT)
        while process.poll() is None:
            reason = stop()
            if reason:
                process.terminate()
                process.wait()
                break
            time.sleep(1)
    exe, made = find_ffmpeg(), 0
    for job in todo:
        source, target = wav / (job['file'].replace('/', '__') + '.wav'), out_dir / job['file']
        if not source.is_file():
            continue
        target.parent.mkdir(exist_ok=True)
        done = subprocess.run([exe, '-v', 'error', '-y', '-i', str(source), '-c:a', 'flac', str(target)])
        if done.returncode:  # The last file of a stopped run may be cut short: made again next time.
            target.unlink(missing_ok=True)
            continue
        target.with_suffix('.json').write_text(json.dumps(record(job, spec, target.read_bytes()), indent=1, ensure_ascii=False), encoding='utf-8')
        source.unlink()
        made += 1
    print(f'made {made} of {len(todo)}' + (f'; stopped: {reason}' if reason else f'; the worker ended with {process.returncode}'))
    if made:
        subprocess.run([sys.executable, str(HERE / 'sound_review.py'), str(out_dir)], check=False)
        reviewed = json.loads((out_dir / 'sound-review.json').read_text(encoding='utf-8'))['candidates']
        print('| Arm | Turns at the real rate | Other flags |\n| --- | --- | --- |')
        for arm, row in comb_table(spec, reviewed).items():
            print(f'| {arm} | {row["comb_right"]} of {row["with_comb"]} | {row["other_flags"]} of {row["sounds"]} |')
    return 0 if made == len(todo) else 1


if __name__ == '__main__':
    sys.exit(main())
