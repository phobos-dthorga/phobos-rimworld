"""Run art work unattended, with the safeguards: one command from a request file to a review page and a report.

Ends at the stop time, the moment RimWorld starts, or before a drive falls under the free-space floor. Requests for the paid
"openai" engine also need --max-usd (or "max_usd" in a night step), never start ComfyUI, and do not stop for the game, since
they use none of the graphics card; the run ends before any image that could pass the cap. However it ends, it
frees the graphics memory, stops any server it started, and writes a report. Keeps Windows awake only while it runs. If ComfyUI
dies or hangs it starts a fresh one and tries that image again. Every picture is checked for near-copies of the game's textures kept on
this PC, whatever drew it, and of its references; a check that could not run is said in the report.
Sound requests (a Stable Audio 3 engine) run the same way, and scripts/art/sound_review.py then writes their listening page.

--cpu runs local engines on the processor instead (owner's request, 10 Nov 2026, so small models can run while the game is
played): its own ComfyUI on port 8189 with no graphics card visible, at below-normal priority, held to the processors away
from the game (on a Ryzen X3D, those without the 3D V-cache; --cpu-cores to choose) and one thread per core there. It does not
stop for the game, but it does stop before free memory falls under --min-free-ram-gb. Slow: meant for small sound models.

    python scripts/art-run.py generate assets/phobos-medical/requests/first-batch.json --stop-at 07:00
    python scripts/art-run.py generate assets/phobos-medical/requests/first-batch.json --dry-run
    python scripts/art-run.py train C:/AI/lora-experiments/vanilla/config.yaml --stop-at 07:00
    python scripts/art-run.py night .local/art/night.json --stop-at 07:00

After a night's last step, scripts/safe-copies.py run-all copies what cannot be made again (trainings, style models, plans, and
every other list on the owner's games list) to the folders and private repository the owner chose, then checks every copy, and the
summary says how it went (owner, 21 Nov 2026); --no-safe-copies skips it.

A night plan is a JSON list run in order under one stop time. A failed step does not end the night; a later step that needs its
work fails in turn and says so. Each step is one of:

    {"generate": "request file", "near_copy_against": ["extra source folder"], "max_usd": 0.50}
    {"train": "ai-toolkit config, or a Stable Audio training file (train.json, docs/development/sound-lora-pilot.md)"}
    {"run": ["scripts/art/some_tool.py", "arguments"]}
"""
import argparse
import ctypes
import datetime as _dt
import importlib.util
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import time
import urllib.error

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import safeguards  # noqa: E402
import art_paths  # noqa: E402

_spec = importlib.util.spec_from_file_location('generate_art', ROOT / 'scripts' / 'generate-art.py')
art = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(art)

AI_TOOLKIT = art_paths.ai_toolkit_root()   # PHOBOS_AI_TOOLKIT, then the aiToolkitPath setting, then C:\AI\ai-toolkit
POLL_SECONDS = 5
ES_CONTINUOUS, ES_SYSTEM_REQUIRED = 0x80000000, 0x00000001
NOT_STARTED = 3  # The exit code for a run that a safeguard refused to start.
NIGHT_STEPS = ('generate', 'train', 'run')
# Kit 1.71.0: every list on the owner's games list (this repository's art, every game's saves and settings, the notes about the
# owner), then every copy hashed again against its record (22 Nov 2026), so a damaged copy is found before it is needed.
SAFE_COPIES = [sys.executable, str(ROOT / 'scripts' / 'safe-copies.py'), 'run-all', '--verify']


def stay_awake(on):
    """Ask Windows not to sleep while this process runs. Ends with the process; changes no setting."""
    if hasattr(ctypes, 'windll'):
        ctypes.windll.kernel32.SetThreadExecutionState(ES_CONTINUOUS | (ES_SYSTEM_REQUIRED if on else 0))


def read_processes():
    """Lower-case process names, or None if they cannot be read (which stops the run: see safeguards.stop_reason)."""
    try:
        listing = subprocess.run(['tasklist', '/FO', 'CSV', '/NH'], capture_output=True, text=True, timeout=30, check=True)
    except (OSError, subprocess.SubprocessError):
        return None
    return safeguards.parse_tasklist(listing.stdout)


def free_gb(paths):
    """Free space by drive, so a folder that does not exist yet (or a mistyped one) cannot crash the check."""
    drives = {Path(path).resolve().anchor for path in paths}
    return {drive: shutil.disk_usage(drive).free / 1e9 for drive in drives}


def make_checker(stop_at, min_free_gb, watch_paths, game_names, min_free_ram_gb=None):
    """The should_stop callback. It reads the process list and the disks (and, for a processor run, free memory) at most once
    per POLL_SECONDS."""
    state = {'next': 0.0, 'reason': None}

    def should_stop():
        if time.monotonic() >= state['next'] and not state['reason']:
            state['next'] = time.monotonic() + POLL_SECONDS
            ram = {} if min_free_ram_gb is None else {'free_ram_gb': free_ram_gb(), 'min_free_ram_gb': min_free_ram_gb}
            state['reason'] = safeguards.stop_reason(_dt.datetime.now(), stop_at, read_processes(), free_gb(watch_paths), min_free_gb,
                                                     game_names, **ram)
        return state['reason']
    return should_stop


CPU_PORT = 8189
BELOW_NORMAL_PRIORITY_CLASS = 0x00004000
PROCESS_SET_INFORMATION, PROCESS_QUERY_LIMITED_INFORMATION = 0x0200, 0x1000


class _MemoryStatus(ctypes.Structure):
    _fields_ = [('dwLength', ctypes.c_ulong), ('dwMemoryLoad', ctypes.c_ulong), ('ullTotalPhys', ctypes.c_ulonglong),
                ('ullAvailPhys', ctypes.c_ulonglong), ('ullTotalPageFile', ctypes.c_ulonglong), ('ullAvailPageFile', ctypes.c_ulonglong),
                ('ullTotalVirtual', ctypes.c_ulonglong), ('ullAvailVirtual', ctypes.c_ulonglong), ('ullAvailExtendedVirtual', ctypes.c_ulonglong)]


def free_ram_gb():
    """Free physical memory in GB, from Windows; None where it cannot be read, which the floor then ignores."""
    if not hasattr(ctypes, 'windll'):
        return None
    status = _MemoryStatus()
    status.dwLength = ctypes.sizeof(status)
    return status.ullAvailPhys / 1e9 if ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(status)) else None


def read_l3_groups():
    """(size in bytes, affinity mask) for each L3 cache, from Windows' processor information; [] where it cannot be read.
    The layout is CACHE_RELATIONSHIP after the 8-byte entry header: level at byte 0, size at 4, type at 8, 18 reserved
    bytes, the group count at 30 and the first group's mask at 32."""
    if not hasattr(ctypes, 'windll'):
        return []
    kernel32, relation_cache = ctypes.windll.kernel32, 2
    size = ctypes.c_ulong(0)
    kernel32.GetLogicalProcessorInformationEx(relation_cache, None, ctypes.byref(size))
    buffer = ctypes.create_string_buffer(size.value)
    if not size.value or not kernel32.GetLogicalProcessorInformationEx(relation_cache, buffer, ctypes.byref(size)):
        return []
    raw, offset, groups = buffer.raw, 0, []
    while offset + 8 <= size.value:
        entry_size = int.from_bytes(raw[offset + 4:offset + 8], 'little')
        body = offset + 8
        if entry_size <= 0:
            break
        if raw[body] == 3:
            groups.append((int.from_bytes(raw[body + 4:body + 8], 'little'), int.from_bytes(raw[body + 32:body + 40], 'little')))
        offset += entry_size
    return groups


def set_affinity(process, mask):
    """Hold a started process to the processors in mask. Every thread it has or makes keeps within the mask."""
    if not hasattr(ctypes, 'windll'):
        return
    kernel32 = ctypes.windll.kernel32
    handle = kernel32.OpenProcess(PROCESS_SET_INFORMATION | PROCESS_QUERY_LIMITED_INFORMATION, False, process.pid)
    if not handle:
        raise OSError(f'could not open process {process.pid} to set its processors')
    try:
        if not kernel32.SetProcessAffinityMask(handle, ctypes.c_size_t(mask)):
            raise OSError(f'Windows refused processors {safeguards.describe_mask(mask)} for process {process.pid}')
    finally:
        kernel32.CloseHandle(handle)


def cpu_plan(spec=None):
    """The processors (mask) and thread count of a processor run: --cpu-cores if given, else safeguards.pick_cpu_mask.
    One thread per physical core, taking each core's two logical processors as a pair."""
    mask = safeguards.parse_cpu_list(spec) if spec else safeguards.pick_cpu_mask(read_l3_groups(), os.cpu_count() or 1)
    return mask, max(1, bin(mask).count('1') // 2)


# Hides every graphics card from CUDA. An empty value does not: Windows keeps it as empty and torch still sees the card (found
# 12 Nov 2026; until then only ComfyUI's own --cpu kept processor runs off the card).
NO_GPU = '-1'


def cpu_env(threads):
    """The environment of a processor-only run: no graphics card visible to CUDA, and one thread per physical core given."""
    return {**os.environ, 'CUDA_VISIBLE_DEVICES': NO_GPU, 'OMP_NUM_THREADS': str(threads), 'MKL_NUM_THREADS': str(threads)}


def cpu_launcher(comfy, mask, threads):
    """A function that starts a processor-only ComfyUI: no graphics card visible, below-normal priority, held to mask."""
    env = cpu_env(threads)
    flags = BELOW_NORMAL_PRIORITY_CLASS if os.name == 'nt' else 0
    return lambda: art.start_server(comfy, ['--cpu'], env=env, creationflags=flags, on_start=lambda process: set_affinity(process, mask))


OWN_ART = ('mods', 'assets', '.local/art')


def near_copy_sources(requests, extra=()):
    """The game's textures kept on this PC, always; the folders holding a batch's references, and any named by hand, each once. The
    textures are compared with even where every reference is ours (29 Dec 2026: such a batch was compared with nothing, and one of its
    four pictures would have been flagged). Our own art is left out: it lives in the
    repository, which never holds game art, or in .local/art, which holds only the owner's picks from our own generations (the
    game's art extracted for reference lives in .local/references and stays a source). Looking like our own art is the point of
    using it as a reference; before this, a pick used as a reference flagged every image drawn from it and itself."""
    folders = [ROOT / ref if not Path(ref).is_absolute() else Path(ref) for req in requests for ref in art.reference_paths(req)]
    folders = [path for path in folders if not any(path.is_relative_to(ROOT / own) for own in OWN_ART)]
    named = [*(str(path.parent) for path in folders), *(str(Path(path)) for path in extra)]
    # A folder inside the game textures is compared with the rest of them.
    return list(dict.fromkeys([*(folder for folder in named if not _of_the_game(folder)), str(art_paths.GAME_TEXTURES)]))


def _of_the_game(folder):
    return Path(folder).resolve().is_relative_to(art_paths.GAME_TEXTURES.resolve())


def check_near_copies(python, generated, sources, folders):
    """Returns (near_copy.py's report, or None when the check did not run, and the problem). Only this batch's
    request folders are checked: the generated folder holds every earlier batch too. A flagged image is a finding, not a failure of
    the check, and the tool exits 1 for both, so what tells them apart is whether it wrote its results."""
    results = generated / 'near-copy.json'
    results.unlink(missing_ok=True)
    only = [argument for name in folders for argument in ('--only', name)]
    try:
        done = subprocess.run([python, '-I', str(ROOT / 'scripts' / 'art' / 'near_copy.py'), *only, str(generated), *sources],
                              capture_output=True, text=True, check=False)
    except OSError as error:
        return None, f'near_copy.py: {error}'
    if not results.is_file():
        return None, f'near_copy.py: {done.stderr.strip()[-400:]}'
    return json.loads(results.read_text(encoding='utf-8')), None


def _likeness(entry):
    return f'  - {entry["output"]}: too close to {entry["source"]} (structure {entry["ssim"]}, hash distance {entry["hash_distance"]})'


def near_copy_lines(report):
    """The report's near-copy section, for a batch that has pictures: what was found, then what they were compared with. Likenesses to
    our own art (a folder marked sort_rules.OWN_ART_MARKER, such as a style model's dataset of our picks) come after, apart: they
    never stop a pick. Neither does one found in a picture the mods already ship, which is for the owner to hear of."""
    if report is None:
        return ['- **The check did not run, so pick nothing from this batch until it has.**']
    flags, shipped, own, compared = (report.get(key, []) for key in ('flagged', 'already_shipped', 'close_to_own', 'compared_with'))
    if not flags:
        lines = ['- Nothing flagged. A slightly tilted copy can still pass, so your eye is the last check.']
    else:
        lines = [f'- **{len(flags)} flagged; do not pick these:**'] + [_likeness(entry) for entry in flags]
    if own:
        lines += [f'- {len(own)} close to our own art only: fine to pick and to archive, as no one else\'s art is in them; a close '
                  'match to a training picture may mean the model repeated it.'] + [_likeness(entry) for entry in own]
    if shipped:
        lines += [f'- **{len(shipped)} found in pictures the mods already ship, so nothing was marked. Tell the owner:**'] + [_likeness(entry) for entry in shipped]
    seen = [entry for entry in compared if entry['pictures']]
    if not any(_of_the_game(entry['folder']) for entry in seen):
        lines.insert(0, f"- **Not compared with the game's textures: none are kept in {art.display_path(art_paths.GAME_TEXTURES)} on this PC.**")
    lines += [f'- **Nothing to compare with was found in {entry["folder"]}.**' for entry in compared if not entry['pictures'] and not _of_the_game(entry['folder'])]
    lines += ['- Compared with ' + ', '.join(f'{entry["pictures"]} pictures in {art.display_path(Path(entry["folder"]))}' for entry in seen) + '.'] if seen else []
    return lines


def timing_lines(timings):
    """Seconds per image by request. The first of each is apart because it may include loading the model."""
    groups = {}
    for item in timings:
        groups.setdefault((item['request'], item['engine'], item['steps']), []).append(item['seconds'])
    lines = []
    for (request, engine, steps), seconds in groups.items():
        rest = seconds[1:]
        later = f', then {sum(rest) / len(rest):.0f} s each for {len(rest)} more' if rest else ''
        lines.append(f'- {request} ({engine}, {steps} steps): first image {seconds[0]:.0f} s{later}')
    return lines


def post_process(comfy, generated, folders, sources):
    """Sort, sheet, near-copy check and review page. A failure here is reported; it must not hide the run's own result.
    Returns the problems and the lines for the report's near-copy section."""
    python = str(Path(comfy) / 'python_embeded' / 'python.exe')
    tools = ROOT / 'scripts' / 'art'
    problems = []
    existing = [name for name in dict.fromkeys(folders) if (generated / name).is_dir() and any((generated / name).glob('*.png'))]
    steps = []
    if existing:
        steps.append([python, '-I', str(tools / 'sort_candidates.py'), *[str(generated / name) for name in existing]])
        steps += [[python, '-I', str(tools / 'contact_sheet.py'), str(generated), name] for name in existing]
    for step in steps:
        problems += _run_tool(step)
    near_copy = []  # A batch with no picture, such as one of sounds, has nothing to compare and says nothing of it.
    if existing:
        report, problem = check_near_copies(python, generated, sources, existing)
        near_copy = near_copy_lines(report)
        if problem:
            problems.append(problem)
    problems += _run_tool([sys.executable, '-I', str(tools / 'review_page.py'), str(generated)])
    if any((generated / name).is_dir() and any((generated / name).glob('*' + art.AUDIO_SUFFIX)) for name in dict.fromkeys(folders)):
        problems += _run_tool([sys.executable, '-I', str(tools / 'sound_review.py'), str(generated)])
    return problems, near_copy


def _run_tool(step):
    try:
        done = subprocess.run(step, capture_output=True, text=True, check=False)
    except OSError as error:
        return [f'{Path(step[2]).name}: {error}']
    return [f'{Path(step[2]).name}: {done.stderr.strip()[-400:]}'] if done.returncode else []


def stop_process(process):
    process.terminate()
    try:
        process.wait(timeout=60)
    except subprocess.TimeoutExpired:
        process.kill()


def free_gpu(process):
    """Ask ComfyUI to unload everything, then stop the server if this run started it. Returns what happened, in words."""
    notes = []
    try:
        if art.server_up():
            art.post_json('/free', {'unload_models': True, 'free_memory': True})
            notes.append('asked ComfyUI to unload its models and free memory')
    except (urllib.error.URLError, OSError, ValueError) as error:
        notes.append(f'the free-memory call failed: {error}')
    if process is not None:
        stop_process(process)
        notes.append('stopped the ComfyUI server this run started')
    else:
        notes.append('left running the ComfyUI server that was already up')
    return notes


def write_report(folder, kind, source, started, stop_at, result, notes, problems, near_copy=()):
    finished = _dt.datetime.now()
    folder.mkdir(parents=True, exist_ok=True)
    stamp = started.strftime('%Y%m%d-%H%M')
    lines = [f'# Art run {stamp}', '',
             f'- **Kind:** {kind}, from {art.display_path(source)}',
             f'- **Started:** {started:%Y-%m-%d %H:%M}; **finished:** {finished:%Y-%m-%d %H:%M}; **stop time:** {stop_at:%Y-%m-%d %H:%M}',
             f'- **Ended because:** {result.get("stopped") or "the work finished"}']
    if result.get('ran_on'):
        lines.append(f'- **Ran on:** {result["ran_on"]}')
    for key, label in (('made', 'Images made'), ('skipped', 'Already there, skipped'), ('exit_code', 'Exit code')):
        if key in result:
            lines.append(f'- **{label}:** {result[key]}')
    if 'spent_usd' in result:
        lines.append(f'- **Spent:** about US${result["spent_usd"]:.3f} of the US${result["max_usd"]:.2f} cap, worked out from '
                     f'the token counts OpenAI returned (each image\'s record has its own figure)')
    if result.get('failures'):
        lines += ['', '## Failures', ''] + [f'- {item["image"]}: {item["error"]}' for item in result['failures']]
    if result.get('restarts'):
        lines += ['', '## ComfyUI restarted', ''] + [f'- {item}' for item in result['restarts']]
    if near_copy:
        lines += ['', '## Near-copy check', ''] + list(near_copy)
    if result.get('timings'):
        lines += ['', '## Time per image', ''] + timing_lines(result['timings'])
    lines += ['', '## Graphics memory', ''] + [f'- {note}' for note in notes]
    if problems:
        lines += ['', '## Review tools that failed', ''] + [f'- {problem}' for problem in problems]
    if (folder / 'review.html').is_file():
        lines += ['', f'Review page: {art.display_path(folder / "review.html")}']
    if (folder / 'sound-review.html').is_file():
        lines += ['', f'Listening page: {art.display_path(folder / "sound-review.html")}']
    path = folder / f'run-{stamp}.md'
    path.write_text('\n'.join(lines) + '\n', encoding='utf-8')
    print(f'report: {path}')
    return path


def generate(args, stop_at, game_names):
    request_file = Path(args.source)
    images = art.plan(request_file, args.only)
    generated = art.output_root(request_file)
    missing = [item for item in images if not item[2].exists()]
    print(f'{len(images)} images asked for, {len(missing)} still to make')
    requests = list({item[0]['name']: item[0] for item in images}.values())
    any_paid = any(art.is_paid(req) for req in requests)
    any_local = any(not art.is_paid(req) for req in requests)
    paid_problems = art.paid_problems(requests)
    estimate = art.paid_estimate(images)
    graphs = art.preview_graphs(request_file, args.only)
    comfy = Path(args.comfy)
    launch, ran_on = (lambda: art.start_server(comfy)), 'the graphics card'
    if args.cpu:
        art.use_port(CPU_PORT)
        mask, threads = cpu_plan(args.cpu_cores)
        launch = cpu_launcher(comfy, mask, threads)
        ran_on = (f'the processor only: logical processors {safeguards.describe_mask(mask)}, below-normal priority, '
                  f'{threads} threads, ComfyUI on port {CPU_PORT}')
        game_names = ()  # The graphics card is left alone, so the game may run; the memory floor guards it instead.
    if args.dry_run:
        if any_local:
            print(f'local engines would run on {ran_on}')
        for req in requests:
            engine = art.ENGINES[req.get('engine', 'schnell')]
            how = f'{req.get("steps", engine["steps"])} steps'
            if art.is_paid(req):
                try:
                    how = f'{art.provider(req).describe(req)}, up to US${art.provider(req).estimate_usd(req):.3f} an image'
                except (KeyError, TypeError):
                    how = 'cannot be priced: see what is refused below'
            print(f'  {req["name"]}: {req.get("engine", "schnell")}, {how}, '
                  f'{len(req["seeds"])} seeds, {len(art.reference_paths(req))} references, {art.describe_size(req)}')
        if any_paid:
            print(f'paid images still to make should cost at most about US${estimate:.2f}')
        for problem in paid_problems:
            print(f'  REFUSED: {problem}')
        return (2 if paid_problems else 0), None
    if any_paid:
        if paid_problems:
            print('not starting: the paid requests would be refused, so nothing was sent:\n  ' + '\n  '.join(paid_problems))
            return NOT_STARTED, None
        if args.max_usd is None:
            print(f'not starting: paid requests need a spending cap; pass --max-usd (these should cost at most about US${estimate:.2f})')
            return NOT_STARTED, None
        if art.missing_keys(requests):
            print(f'not starting: the {" and ".join(art.missing_keys(requests))} environment variable is not set')
            return NOT_STARTED, None
    budget = art.paid.Budget(args.max_usd) if any_paid else None
    if not any_local:
        game_names = ()  # Every image is made on OpenAI's servers: the game can have the graphics card meanwhile.

    watch = [comfy, generated.parent]
    should_stop = make_checker(stop_at, args.min_free_gb, watch, game_names, args.min_free_ram_gb if args.cpu else None)
    reason = should_stop()
    if reason:
        print(f'not starting: {reason}')
        return 3, None
    server = {'process': None}
    started = _dt.datetime.now()
    result = {'made': 0, 'skipped': 0, 'failures': [], 'restarts': [], 'timings': [], 'folders': [], 'stopped': None}
    notes, problems, near_copy = [], [], []
    sources = near_copy_sources((item[0] for item in images), args.near_copy_against)

    def restart_server():
        """A fresh server, if that is possible. A running one this run did not start belongs to someone else, so it stays."""
        if server['process'] is None and art.server_up():
            return False
        try:
            if server['process'] is not None:
                stop_process(server['process'])
            server['process'] = None
            server['process'] = launch()
        except (RuntimeError, OSError) as error:
            print(f'could not restart ComfyUI: {error}', flush=True)
            return False
        return True

    stay_awake(True)
    try:
        invalid = []
        if any_local:
            if not art.server_up():
                server['process'] = launch()
            info = art.get_json('/object_info')
            invalid = [f'{name}: {problem}' for name, graph in graphs.items() for problem in art.validate_graph(graph, info)]
        if invalid:
            result['stopped'] = 'the graphs failed their check, so no image was attempted'
            result['failures'] = [{'image': 'graph check', 'error': problem} for problem in invalid]
        else:
            result = art.run(request_file, args.only, comfy, False, should_stop, keep_going=True, restart_server=restart_server,
                             budget=budget)
    except (RuntimeError, urllib.error.URLError, OSError, ValueError, FileNotFoundError) as error:
        result['stopped'] = f'the run failed: {art.paid.redact(error)}'
    finally:
        if budget is not None:
            result['spent_usd'], result['max_usd'] = round(budget.spent_usd, 4), budget.max_usd
        if any_local:
            result['ran_on'] = ran_on
        notes = free_gpu(server['process']) if any_local else ['none used: every image was made on OpenAI\'s servers']
        if args.cpu and any_local:
            notes.insert(0, 'none used: this run had the processor only, with no graphics card visible to ComfyUI')
        problems, near_copy = post_process(comfy, generated, result['folders'] or [item[0]['name'] for item in images], sources)
        stay_awake(False)
        report = write_report(generated, 'generate', request_file, started, stop_at, result, notes, problems, near_copy)
    print(json.dumps({key: result.get(key) for key in ('made', 'skipped', 'stopped')}))
    return (1 if result['failures'] and not result['made'] else 0), report


def train(args, stop_at, game_names):
    """Run an ai-toolkit config under the same safeguards. The toolkit saves checkpoints as it goes and resumes from the
    newest, so a stop loses at most the steps since the last save."""
    config = Path(args.source).resolve()
    python = AI_TOOLKIT / 'venv' / 'Scripts' / 'python.exe'
    command, cwd, env, tool = [str(python), 'run.py', str(config)], AI_TOOLKIT, None, AI_TOOLKIT
    if config.suffix == '.json':
        tool = art_paths.stable_audio_root()
        python = tool / '.venv' / 'Scripts' / 'python.exe'
        command, cwd = stable_audio_command(python, json.loads(config.read_text(encoding='utf-8')), config.parent), tool
        env = dict(os.environ, HF_HOME=str(art_paths.hf_home()))
    if args.dry_run:
        print(f'would run {" ".join(command)}')
        return 0, None
    if not python.is_file():
        print(f'the trainer is not installed at {tool}')
        return 2, None
    should_stop = make_checker(stop_at, args.min_free_gb, [tool, config.parent], game_names)
    reason = should_stop()
    if reason:
        print(f'not starting: {reason}')
        return 3, None
    started = _dt.datetime.now()
    stay_awake(True)
    result = {'stopped': None}
    with open(config.parent / f'train-{started:%Y%m%d-%H%M}.log', 'ab') as log:
        process = subprocess.Popen(command, cwd=str(cwd), env=env, stdout=log, stderr=subprocess.STDOUT)
        try:
            while process.poll() is None:
                reason = should_stop()
                if reason:
                    result['stopped'] = reason
                    process.terminate()
                    try:
                        process.wait(timeout=120)
                    except subprocess.TimeoutExpired:
                        process.kill()
                    break
                time.sleep(POLL_SECONDS)
        finally:
            stay_awake(False)
    result['exit_code'] = process.returncode
    report = write_report(config.parent, 'train', config, started, stop_at, result, ['training ended, which released its graphics memory'], [])
    return (0 if result['stopped'] or process.returncode == 0 else 1), report


STABLE_AUDIO_TRAIN_KEYS = ('model', 'rank', 'adapter_type', 'lr', 'steps', 'batch_size', 'duration', 'checkpoint_every', 'seed',
                           'lora_checkpoint')


def stable_audio_command(python, spec, folder):
    """Stability's train_lora.py for a training file: {"trainer": "stable-audio-3", "model": "small-sfx-base", "data_dir": ...}.
    Only the named settings pass, so a file cannot slip in another; save_dir defaults to the file's own folder."""
    if spec.get('trainer') != 'stable-audio-3':
        raise ValueError('a .json training file needs "trainer": "stable-audio-3"')
    command = [str(python), 'scripts/train_lora.py', '--data_dir', str(Path(spec['data_dir'])),
               '--save_dir', str(Path(spec.get('save_dir', folder / 'checkpoints'))), '--logger', 'csv', '--num_workers', '0',
               '--name', spec.get('name', folder.name)]
    for key in STABLE_AUDIO_TRAIN_KEYS:
        if key in spec:
            command += [f'--{key}', str(spec[key])]
    return command


def night_problems(steps):
    """Everything wrong with a night plan, found before the night starts rather than at three in the morning."""
    if not isinstance(steps, list) or not steps:
        return ['a night plan is a list with at least one step']
    problems = []
    for index, step in enumerate(steps, 1):
        kinds = [kind for kind in NIGHT_STEPS if isinstance(step, dict) and kind in step]
        if len(kinds) != 1:
            problems.append(f'step {index} needs exactly one of {", ".join(NIGHT_STEPS)}')
            continue
        unknown = set(step) - {kinds[0], 'near_copy_against', 'max_usd', 'cpu'}
        generate_only = [key for key in ('near_copy_against', 'max_usd', 'cpu') if key in step and kinds[0] != 'generate']
        if unknown or generate_only:
            problems.append(f'step {index} has settings it cannot use: {sorted(unknown) or generate_only}')
        if kinds[0] == 'run':
            script = step['run'][0].replace('\\', '/') if step['run'] else ''
            if not script.startswith('scripts/') or '..' in script or not (ROOT / script).is_file():
                problems.append(f'step {index} runs {script or "nothing"}: only a script in this repository\'s scripts folder may run')
    return problems


def step_command(step, stop_at, args):
    """The command for one night step. All of them share the night's one stop time."""
    if 'run' in step:
        return [sys.executable, str(ROOT / step['run'][0]), *step['run'][1:]]
    kind = 'generate' if 'generate' in step else 'train'
    command = [sys.executable, str(Path(__file__).resolve()), kind, step[kind], '--comfy', args.comfy, '--min-free-gb', str(args.min_free_gb)]
    command += ['--dry-run'] if args.dry_run else ['--stop-at', stop_at.isoformat(timespec='seconds')]
    for name in args.also_stop_on:
        command += ['--also-stop-on', name]
    for folder in step.get('near_copy_against', []):
        command += ['--near-copy-against', folder]
    if 'max_usd' in step:
        command += ['--max-usd', str(step['max_usd'])]
    if kind == 'generate' and (step.get('cpu') or getattr(args, 'cpu', False)):
        command += ['--cpu', '--min-free-ram-gb', str(getattr(args, 'min_free_ram_gb', safeguards.DEFAULT_MIN_FREE_RAM_GB))]
        if getattr(args, 'cpu_cores', None):
            command += ['--cpu-cores', args.cpu_cores]
    return command


def run_step(command):
    """Run a step, passing its output through. Returns its exit code and the report it named, if any."""
    report = None
    with subprocess.Popen(command, cwd=str(ROOT), stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, errors='replace') as process:
        for line in process.stdout:
            print(line, end='', flush=True)
            if line.startswith('report: '):
                report = line[len('report: '):].strip()
    return process.returncode, report


def describe_step(step):
    kind = next(kind for kind in NIGHT_STEPS if kind in step)
    return f'{kind}: {" ".join(step[kind]) if kind == "run" else step[kind]}'


def safe_copies_rows():
    """Copies what the night made that cannot be made again (owner, 21 Nov 2026: automatically, every night), with every other
    list (kit 1.71.0's run-all), then checks every copy: disk work only, so it runs after the last step whatever the stop time,
    and a failure is a line in the summary, never the night's."""
    rows = []
    for label, command in (('safe copies of everything', SAFE_COPIES),):
        began = _dt.datetime.now()
        print(f'--- {label}', flush=True)
        code, report = run_step(command)
        ended = 'copied; its report says what' if code == 0 else f'problems, exit code {code}; its report or the output above says which'
        rows.append(f'| {label} | {began:%H:%M} | {(_dt.datetime.now() - began).total_seconds() / 60:.0f} | {ended} | {report or ""} |')
    return rows


def night(args, stop_at, _game_names):
    """Each step in order, whatever became of the one before. The safeguards live in the steps, so a game started at midnight
    also refuses every later one. Writes one summary beside the plan, pointing at each step's own report."""
    plan_file = Path(args.source).resolve()
    steps = json.loads(plan_file.read_text(encoding='utf-8'))
    problems = night_problems(steps)
    if problems:
        print('the night plan was refused:\n  ' + '\n  '.join(problems))
        return 2, None
    if args.dry_run:
        for index, step in enumerate(steps, 1):
            print(f'step {index}, {describe_step(step)}')
            target = step.get('generate')
            if target and Path(target).is_file():
                run_step(step_command(step, stop_at, args))
            elif target:
                print('  an earlier step has to make this file first')
        return 0, None
    started = _dt.datetime.now()
    lines = [f'# Art night {started:%Y%m%d-%H%M}', '', f'- **Plan:** {art.display_path(plan_file)}', f'- **Stop time:** {stop_at:%Y-%m-%d %H:%M}', '',
             '| Step | Started | Minutes | How it ended | Report |', '| --- | --- | --- | --- | --- |']
    stay_awake(True)
    try:
        for step in steps:
            began = _dt.datetime.now()
            if began >= stop_at:
                lines.append(f'| {describe_step(step)} | | | not started: the stop time was reached | |')
                continue
            print(f'--- {describe_step(step)}', flush=True)
            code, report = run_step(step_command(step, stop_at, args))
            ended = {0: 'finished or stopped safely; its report says which', NOT_STARTED: 'a safeguard refused to start it'}.get(code, f'failed, exit code {code}')
            lines.append(f'| {describe_step(step)} | {began:%H:%M} | {(_dt.datetime.now() - began).total_seconds() / 60:.0f} | {ended} | {report or ""} |')
        if not getattr(args, 'no_safe_copies', False):
            lines.extend(safe_copies_rows())
    finally:
        stay_awake(False)
        path = plan_file.parent / f'night-{started:%Y%m%d-%H%M}.md'
        path.write_text('\n'.join(lines) + '\n', encoding='utf-8')
        print(f'night summary: {path}', flush=True)
    return 0, path


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('kind', choices=('generate', 'train', 'night'))
    parser.add_argument('source', help='request file, an ai-toolkit config for train, or a plan for night')
    parser.add_argument('--stop-at', help='HH:MM (its next occurrence) or a full ISO date and time; required unless --dry-run')
    parser.add_argument('--only', help='generate only the request with this name')
    parser.add_argument('--comfy', default=str(art.DEFAULT_COMFY), help='ComfyUI portable folder')
    parser.add_argument('--min-free-gb', type=float, default=safeguards.DEFAULT_MIN_FREE_GB)
    parser.add_argument('--also-stop-on', action='append', default=[], metavar='NAME.exe', help='another process that ends the run, such as another game')
    parser.add_argument('--near-copy-against', action='append', default=[], metavar='FOLDER',
                        help="check candidates against this folder too, beside the game's textures and the references' folders")
    parser.add_argument('--max-usd', type=float, help='spending cap in US dollars for paid engines (openai, fal); required when any request is paid')
    parser.add_argument('--dry-run', action='store_true', help='print the work, and what paid images could cost, without touching ComfyUI, the GPU or any paid service')
    parser.add_argument('--cpu', action='store_true', help='run local engines on the processor, beside the game: slow, for small sound models')
    parser.add_argument('--cpu-cores', metavar='LIST', help='with --cpu, the logical processors to use, such as 16-31 (default: those away from the game)')
    parser.add_argument('--min-free-ram-gb', type=float, default=safeguards.DEFAULT_MIN_FREE_RAM_GB,
                        help='with --cpu, end the run before free memory falls under this')
    parser.add_argument('--no-safe-copies', action='store_true', help='night: skip the safe copies made after the last step')
    args = parser.parse_args(argv)
    if args.cpu and args.kind == 'train':
        parser.error('--cpu is for generate and night; training needs the graphics card')
    if not args.stop_at and not args.dry_run:
        parser.error('--stop-at is required: an unattended run must have an end')
    now = _dt.datetime.now()
    stop_at = safeguards.parse_stop_at(args.stop_at, now) if args.stop_at else now
    names = (*safeguards.GAME_PROCESSES, *args.also_stop_on)
    code, _ = {'generate': generate, 'train': train, 'night': night}[args.kind](args, stop_at, names)
    return code


if __name__ == '__main__':
    sys.exit(main())
