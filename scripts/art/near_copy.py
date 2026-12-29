"""Compare generated images with the game's textures kept on this PC, and with any other source images named, and flag anything close to
a copy. Every candidate passes through this before the owner sees it as a pick; a flagged image must not ship. Writes near-copy.json
in the output folder and exits 1 if anything is flagged, 2 if there was nothing to compare with. Needs Pillow and NumPy: run it with
ComfyUI's bundled Python where the repository's has neither.

    <ComfyUI python> -I scripts/art/near_copy.py --only hold-mat assets/phobos-vehicles/generated
    <ComfyUI python> -I scripts/art/near_copy.py --only hold-mat assets/phobos-vehicles/generated .local/references <more source folders>

With no source folder named it compares with the game's textures (art_paths.GAME_TEXTURES). scripts/art-run.py runs this by itself after
every batch, whatever drew it and whatever it went by (29 Dec 2026: a paid batch whose references were all ours was compared with
nothing, and its report did not say so), with --only for each request folder the batch wrote to: without it every earlier batch in the
generated folder is compared again (11 Nov 2026: a run of four flagged 38 pictures from other batches). --only reads a folder's own
images, not its subfolders, so review sheets kept beside the attempts are left out.

A picture the mods already ship is never marked: a likeness found in one is reported apart ("already_shipped"), for the owner to judge.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
import sys
from typing import NamedTuple

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import sort_candidates  # noqa: E402
import sort_rules  # noqa: E402

COMPARE_SIZE = 256
WINDOW = 8
C1, C2 = (0.01 * 255) ** 2, (0.03 * 255) ** 2  # The constants from Wang and colleagues' SSIM paper (2004).
NOTHING_TO_COMPARE = 2  # The exit code when no source folder holds a picture, so no answer is ever read as a clean one.


class NothingToCompare(Exception):
    """No source folder holds a picture, so nothing was compared."""


class Windows(NamedTuple):
    """A picture at the one compared size, cut into its windows: one row for each."""
    mean: np.ndarray
    centred: np.ndarray  # Each window's pixels less its mean.
    variance: np.ndarray
    darkest: np.ndarray


class Prepared(NamedTuple):
    """Everything the check needs of one picture, worked out once however many it is compared with."""
    ratio: float
    value: int
    windows: Windows


def flattened_gray(path):
    """On white, because generated images are on white and sources may be transparent. Cropped to the subject, so a sprite
    filling its frame still lines up with the same shape drawn smaller in a 1024 px image."""
    image = Image.open(path).convert('RGBA')
    canvas = Image.new('RGBA', image.size, (255, 255, 255, 255))
    canvas.alpha_composite(image)
    gray = canvas.convert('L')
    box = gray.point(lambda value: 255 if value < sort_candidates.NEAR_WHITE else 0).getbbox()
    return gray.crop(box) if box else gray


def windows_of(gray):
    pixels = np.asarray(gray.resize((COMPARE_SIZE, COMPARE_SIZE), Image.LANCZOS), dtype=np.float64)
    across = COMPARE_SIZE // WINDOW
    rows = pixels.reshape(across, WINDOW, across, WINDOW).swapaxes(1, 2).reshape(across * across, WINDOW * WINDOW)
    mean = rows.mean(axis=1)
    centred = rows - mean[:, None]
    return Windows(mean, centred, (centred ** 2).mean(axis=1), rows.min(axis=1))


def ssim(p, q):
    """Mean structural similarity over non-overlapping windows, at one fixed size, counting only windows where at least one
    picture has something drawn (sort_rules.compares_structure: blank-on-blank windows matched perfectly and flagged a thin
    cable against unrelated sprites, 12 Nov 2026). Every window at once: one by one, the 312 textures took 14 seconds a picture
    (29 Dec 2026), and now under a tenth of one."""
    covariance = np.einsum('ij,ij->i', p.centred, q.centred) / (WINDOW * WINDOW)
    values = ((2 * p.mean * q.mean + C1) * (2 * covariance + C2)) / ((p.mean ** 2 + q.mean ** 2 + C1) * (p.variance + q.variance + C2))
    return float(sort_rules.mean_or_zero(values[sort_rules.compares_structure(p.darkest, q.darkest)]))


def pngs(folder):
    return sorted(p for p in Path(folder).rglob('*.png') if not p.name.endswith('-sheet.png'))


def candidates(outputs, only=()):
    """The images to check: every one under outputs, or only those directly inside the named request folders."""
    if not only:
        return pngs(outputs)
    return [p for name in only for p in sorted((Path(outputs) / name).glob('*.png')) if not p.name.endswith('-sheet.png')]


def compare(outputs, *sources, only=(), own=(), records=None):
    """The report: flags against others' art, those of them in pictures the mods already ship, likenesses to our own art, the closest
    source for each output, and how many pictures each source folder gave. A source folder is our own when it carries
    sort_rules.OWN_ART_MARKER or is named with --own. Raises NothingToCompare when the source folders hold no picture between them.
    `records` is where the shipped files' records are, this repository's unless told."""
    pictures = {folder: pngs(folder) for folder in dict.fromkeys(map(str, sources))}
    # A folder named beside one that holds it gives the same files twice: each is compared once.
    once = {}
    for folder, kept in pictures.items():
        for p in kept:
            once.setdefault(p.resolve(), (p, folder))
    if not once:
        raise NothingToCompare('no picture to compare with in ' + ', '.join(pictures))
    source_data = [(p, sort_rules.is_own_art_folder(folder, own), prepared(p)) for p, folder in once.values()]
    found, closest, checked = [], [], candidates(outputs, only)
    for output in checked:
        drawn = prepared(output)
        best = None
        for source, ours, theirs in source_data:
            distance = sort_rules.hamming(drawn.value, theirs.value)
            similarity = ssim(drawn.windows, theirs.windows)
            alike = sort_rules.same_proportions(drawn.ratio, theirs.ratio)
            entry = {'output': output.name, 'source': source.name, 'hash_distance': distance, 'ssim': round(similarity, 3),
                     'same_proportions': alike, 'own': ours}
            if sort_rules.is_near_copy(distance, similarity, proportions_agree=alike):
                found.append(entry)
            if best is None or similarity > best['ssim']:
                best = entry
        closest.append(best)
    flagged, close_to_own = sort_rules.split_flags(found)
    shipped = shipped_among([p for p in checked if p.name in {entry['output'] for entry in flagged}], records)
    return {'flagged': [entry for entry in flagged if entry['output'] not in shipped],
            'already_shipped': [entry for entry in flagged if entry['output'] in shipped],
            'close_to_own': close_to_own, 'closest_per_output': closest,
            'compared_with': [{'folder': folder, 'pictures': len(kept)} for folder, kept in pictures.items()],
            'sources': [source.name for source, *_ in source_data]}


def shipped_among(pictures, records=None):
    """The names of those pictures a shipped file was made from: their SHA-256 stands in one of the mods' records, whichever exporter
    wrote it. A mark on one would take back a pick the owner made (their word of 29 Dec 2026: never without telling them)."""
    if not pictures:
        return set()
    named = set()
    for record in Path(records or art_paths.RECORDS).rglob('*'):
        if record.suffix in ('.json', '.md'):
            named.update(re.findall(rb'\b[0-9a-f]{64}\b', record.read_bytes()))
    return {p.name for p in pictures if hashlib.sha256(p.read_bytes()).hexdigest().encode() in named}


def mark(report, outputs, only=()):
    """Writes a report's flags into the records of the pictures it checked, leaving alone every one the mods already ship."""
    in_the_mods = {entry['output'] for entry in report['already_shipped']}
    mark_sidecars([p for p in candidates(outputs, only) if p.name not in in_the_mods], report['flagged'], report['sources'])


def mark_sidecars(checked, flagged, sources=None):
    """Writes each checked try's flags against others' art into its own record (the .json beside it), and takes away a mark a
    recheck no longer finds. near-copy.json holds only the latest batch, so a flag must live with the picture itself for the
    picture cards to leave it out later (27 Nov 2026: night 16's two flagged supply-run tries would otherwise have been offered).
    A record with no flag and no old mark is never rewritten, so it stays byte for byte as generated. `sources` names the pictures
    compared with this time: a mark against any other stays, as this check says nothing of it."""
    by_name = {}
    for entry in flagged:
        by_name.setdefault(entry['output'], []).append(
            {'source': entry['source'], 'hash_distance': entry['hash_distance'], 'ssim': entry['ssim']})
    marked = 0
    for picture in checked:
        sidecar = picture.with_suffix('.json')
        if not sidecar.is_file():
            continue
        record = json.loads(sidecar.read_text(encoding='utf-8'))
        unseen = [] if sources is None else [old for old in record.get(sort_rules.NEAR_COPY_RECORD_KEY) or [] if old['source'] not in sources]
        flags = unseen + by_name.get(picture.name, [])
        if flags:
            record[sort_rules.NEAR_COPY_RECORD_KEY] = flags
            marked += 1
        elif sort_rules.NEAR_COPY_RECORD_KEY in record:
            del record[sort_rules.NEAR_COPY_RECORD_KEY]
        else:
            continue
        sidecar.write_text(json.dumps(record, indent=2, ensure_ascii=False) + '\n', encoding='utf-8')
    return marked


def prepared(path):
    """One picture ready to compare: its subject's width to height, its hash and its windows."""
    gray = flattened_gray(path)
    return Prepared(gray.width / gray.height if gray.height else 0.0, sort_candidates.difference_hash(gray), windows_of(gray))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--only', action='append', default=[], metavar='FOLDER',
                        help='check only the images directly inside this request folder of outputs; repeat for more')
    parser.add_argument('--own', action='append', default=[], metavar='FOLDER',
                        help='a source folder holding only our own art: likenesses to it are reported apart and never block a pick')
    parser.add_argument('outputs')
    parser.add_argument('sources', nargs='*', default=[str(art_paths.GAME_TEXTURES)],
                        help="folders of pictures to compare with; the game's textures kept on this PC when none is named")
    args = parser.parse_args()
    try:
        report = compare(args.outputs, *args.sources, only=args.only, own=args.own)
    except NothingToCompare as why:
        print(why, file=sys.stderr)
        sys.exit(NOTHING_TO_COMPARE)
    mark(report, args.outputs, args.only)
    compared = len(report.pop('sources'))  # Their names are for the marks; the report keeps each folder's count.
    report['thresholds'] = {'hash_distance_at_most': sort_rules.NEAR_COPY_DISTANCE, 'ssim_at_least': sort_rules.NEAR_COPY_SSIM,
                            'hash_needs_proportions_within': sort_rules.SAME_PROPORTIONS}
    (Path(args.outputs) / 'near-copy.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
    print(f"{len(report['closest_per_output'])} outputs compared with {compared} pictures, {len(report['flagged'])} near-copy flags, "
          f"{len(report['close_to_own'])} likenesses to our own art")
    for entry in report['already_shipped']:
        print(f"already in the mods, so not marked: {entry['output']} is close to {entry['source']} (structure {entry['ssim']}, "
              f"hash distance {entry['hash_distance']}); tell the owner")
    sys.exit(1 if report['flagged'] else 0)
