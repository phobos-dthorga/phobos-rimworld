"""Turn an approved vehicle master (seen from above, north facing, on white) into Vehicle Framework's textures. Free, and never touches
the master: every file it writes is new.

    python scripts/art/export_vehicle.py body MASTER --out DIR --name BulkTanker --cells-long 6 --draw 3 7
    python scripts/art/export_vehicle.py overlay MASTER --like DIR/BulkTanker.transform.json --out DIR --name BulkTanker_LiquidTank \
        --fit 225 560 540 1440

"body" cuts the white away, scales so the vehicle is exactly --cells-long cells long at 128 px a cell, centres it on a drawSize canvas and
writes the north, east and south facings with colour masks (suffix m), a 64 px icon and a transform file. East and south are the north
turned, so they can never drift from it; Vehicle Framework mirrors east for west. "overlay" applies a body's transform to an overlay
drawn on the same canvas, so the two register; --fit first moves and scales the overlay's content into a box given in master pixels,
because a generator's placement is only approximate.

Paint: Vehicle Framework's pattern shader multiplies the texture by the player's colour where the mask is set, so painted areas are made
grey in the texture, as Vanilla Vehicles Expanded's are (measured 8 Nov 2026: saturation about 0 under the mask), and the colour that
reproduces the master is written to the transform file for the Def. Mask red is the main paint, green the accent. Paint is decided a
region at a time, never a pixel at a time (owner, 16 Nov 2026: the Pintle bowser's per-pixel mask was speckled): see region_kinds.
"repaint" makes a body's facings and masks again on its saved transform (scripts/art/repaint_vehicles.py drives it for every body).
"""
import argparse
import colorsys
import datetime as _dt
from fractions import Fraction
import hashlib
import json
from pathlib import Path
import sys

from PIL import Image, ImageChops, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parent))
from export_sprite import ai_background, file_sha256, repo_path, white_to_alpha  # noqa: E402

PIXELS_PER_CELL = 128
ICON_SIZE = 64
FACINGS = {'north': None, 'east': Image.ROTATE_270, 'south': Image.ROTATE_180}
BRIGHTEST_GREY = 235  # The brightest paint in the texture, leaving headroom for the shader.
MARK_COLOUR = (22, 19, 17)  # Damage marks keep only their darkness: soot and holes in near-black, however pale their edges were drawn.
MARK_FLOOR = 14  # Paler than this much darkness is the white background, not a mark.
OUTLINE_VALUE = 0.24  # Darker than this is outline or shadow, never paint.
MIN_SATURATION = 0.16  # Greyer than this is bare metal, glass or rubber, never paint.
GREY_ANY_HUE = 0.04  # For a grey paint: this colourless or less is the paint whatever its hue (authored, 19 Nov 2026).


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def classify(red, green, blue, main_hue, accent_hue, min_saturation=MIN_SATURATION, main_max_saturation=1.0):
    """'main', 'accent' or None for one opaque pixel; hues are in degrees. A greyish paint, such as a grey-blue hull, needs a lower
    min_saturation than the default, which keeps bare metal unpainted. main_max_saturation keeps glass of the paint's own hue out of a
    grey paint (the Osprey, 19 Nov 2026: its airframe at saturation 0.02 to 0.07, its windows of the same hue at 0.27)."""
    hue, saturation, value = colorsys.rgb_to_hsv(red / 255, green / 255, blue / 255)
    if value < OUTLINE_VALUE or saturation < min_saturation:
        return None
    degrees = hue * 360
    # A grey paint (main_max_saturation set): a near-colourless pixel has no hue worth reading, so it is the paint whatever its hue;
    # otherwise the slivers of neutral grey beside seam lines stay unpainted and show as pale flecks (the Osprey, 19 Nov 2026).
    grey = main_max_saturation < 1.0 and saturation <= GREY_ANY_HUE
    if (grey or main_hue[0] <= degrees <= main_hue[1]) and saturation <= main_max_saturation:
        return 'main'
    if accent_hue[0] <= degrees <= accent_hue[1]:
        return 'accent'
    return None


def luminance(red, green, blue):
    return 0.299 * red + 0.587 * green + 0.114 * blue


REGION_STEP = 24  # Neighbours closer than this in every channel are one region: cel shading steps within a panel, not a new panel.
SMALL_REGION = 24  # A region of fewer pixels is a blend at a seam: it is judged by its own mean colour, not by a vote.
REPAIR_MAX = 400   # master pixels: the largest island a parts map may repaint (authored; a fleck in the shipped texture is 12 pixels or fewer)
REPAIR_SURE = 0.8  # the share of a part that must have one paint before an island in it is repainted (as paint_check.PART_SURE)
DARK_SPECK_MAX = 40  # master pixels: a dark speck no larger, wholly inside a sure part, is weathering, not outline (authored)


def thin_lines(image, line):
    """Dark marks too thin to be a panel: seam lines, hatch rims, rivets. line is (value, width): darker than value (0 to 1) and gone
    under an opening of width pixels. A wide dark panel survives the opening, so it is not caught (the Osprey, 19 Nov 2026: its seam
    lines are a lighter, purple-tinted dark than its outline, so some of their pixels were painted and a seam came out speckled).
    region_kinds gives each such mark, its darkest pixels too, the paint of the panels it touches most: left half outline and half
    paint, a hatch rim showed as grey bars among dark red ones."""
    value, width = line
    r, g, b, a = image.convert('RGBA').split()
    brightest = ImageChops.lighter(ImageChops.lighter(r, g), b)
    dark = ImageChops.multiply(brightest.point(lambda v: 255 if v < value * 255 else 0), a.point(lambda v: 255 if v >= 128 else 0))
    wide = dark.filter(ImageFilter.MinFilter(width)).filter(ImageFilter.MaxFilter(width))
    # The silhouette's own outline is as thin as a seam: anything within reach of the clear ground stays outline, as drawn.
    edge = a.point(lambda v: 255 if v < 128 else 0).filter(ImageFilter.MaxFilter(2 * width + 1))
    return ImageChops.subtract(ImageChops.subtract(dark, wide), edge)


def region_kinds(image, main_hue, accent_hue, min_saturation=MIN_SATURATION, parts=None, main_max_saturation=1.0, line=None):
    """The paint of every opaque pixel, decided a region at a time (owner, 16 Nov 2026: the Pintle bowser's per-pixel mask was speckled).
    Our art is cel shaded inside thick dark outlines, so a painted panel is a run of near-alike pixels the outline closes off. Regions
    grow between neighbours closer than REGION_STEP in every channel, never through outline; each region takes the paint most of its
    pixels have, so texture noise and a stray highlight can no longer flip single pixels. A small region (a blend where two colours meet)
    takes the paint of its own mean colour. Outline and clear pixels are never paint. Returns a list of 'main', 'accent' or None, row by row.

    With parts (Segment Anything's map of the master, flattened), a repair follows (owner, 16 Nov 2026: "Yes, repair and show me"): an
    island of up to REPAIR_MAX pixels, ringed on every side by another paint and touching no outline, inside a part at least REPAIR_SURE of
    that paint, takes the part's paint. That is the fleck checker's own test (paint_check.py) at full size, so weathering left unpainted on
    a painted hull is painted, and a bolt head drawn in its own outline is left as drawn."""
    width, height = image.size
    pixels = list(image.get_flattened_data() if hasattr(image, 'get_flattened_data') else image.getdata())
    count = width * height
    label = [-1] * count
    pixel_kind = [None] * count
    candidate = [False] * count
    # With line set, a thin dark mark (a seam, a hatch rim, a rivet) is one region of its own, whatever paint its pixels would get one
    # by one, and takes the paint of the panels it touches most: a seam reads as a darker groove in the paint along its whole length,
    # and a frame between two windows, touching only glass, stays bare (the Osprey, 19 Nov 2026: its seams came out speckled).
    lines = thin_lines(image, line) if line else None
    thin = list(lines.get_flattened_data() if hasattr(lines, 'get_flattened_data') else lines.getdata()) if line else [0] * count
    for index, (red, green, blue, alpha) in enumerate(pixels):
        if alpha >= 128 and (max(red, green, blue) / 255 >= OUTLINE_VALUE or thin[index]):
            candidate[index] = True
            pixel_kind[index] = None if thin[index] else classify(red, green, blue, main_hue, accent_hue, min_saturation,
                                                                    main_max_saturation)

    def neighbours(here):
        x, y = here % width, here // width
        if x > 0:
            yield here - 1
        if x < width - 1:
            yield here + 1
        if y > 0:
            yield here - width
        if y < height - 1:
            yield here + width

    # Regions: alike neighbours with the same paint, never across outline nor across a change of paint (so a stripe's soft end cannot
    # leak into the panel beside it and be outvoted).
    region_kind, region_size, members_of = [], [], []
    for start in range(count):
        if not candidate[start] or label[start] >= 0:
            continue
        region = len(region_kind)
        kind = pixel_kind[start]
        label[start] = region
        members = [start]
        head = 0
        while head < len(members):
            here = members[head]
            head += 1
            red, green, blue, _ = pixels[here]
            for there in neighbours(here):
                if not candidate[there] or label[there] >= 0 or pixel_kind[there] != kind or bool(thin[there]) != bool(thin[here]):
                    continue
                other = pixels[there]
                if abs(other[0] - red) <= REGION_STEP and abs(other[1] - green) <= REGION_STEP and abs(other[2] - blue) <= REGION_STEP:
                    label[there] = region
                    members.append(there)
        region_kind.append(kind)
        region_size.append(len(members))
        members_of.append(members)
    # A small region is a fleck of noise or a blend at a seam: it takes the paint of the large region it touches most. One alone in
    # outline keeps its own.
    final = list(region_kind)
    for region, members in enumerate(members_of):
        if region_size[region] >= SMALL_REGION and not thin[members[0]]:
            continue
        touches = {}
        for member in members:
            for there in neighbours(member):
                other = label[there]
                if other >= 0 and other != region and region_size[other] >= SMALL_REGION and not thin[members_of[other][0]]:
                    touches[region_kind[other]] = touches.get(region_kind[other], 0) + 1
        if touches and thin[members[0]] and None in touches:
            final[region] = None   # A thin mark touching glass or bare metal is its frame: it stays bare, as drawn
        elif touches:
            final[region] = max(touches, key=lambda key: (touches[key], key is None))
    if parts is not None:
        tallies = {}
        for index in range(count):
            if label[index] >= 0 and parts[index]:
                tally = tallies.setdefault(parts[index], {})
                kind = final[label[index]]
                tally[kind] = tally.get(kind, 0) + 1
        sure = {}
        for part, tally in tallies.items():
            kind, most = max(tally.items(), key=lambda item: item[1])
            if most / sum(tally.values()) >= REPAIR_SURE:
                sure[part] = kind
        for region, members in enumerate(members_of):
            if region_size[region] > REPAIR_MAX:
                continue
            votes = {}
            for member in members:
                if parts[member]:
                    votes[parts[member]] = votes.get(parts[member], 0) + 1
            if not votes:
                continue
            part = max(votes, key=votes.get)
            if part not in sure or final[region] == sure[part]:
                continue
            ringed = True
            for member in members:
                for there in neighbours(member):
                    other = label[there]
                    if other == region:
                        continue
                    if other < 0 or parts[there] != part or final[other] != sure[part]:
                        ringed = False
                        break
                if not ringed:
                    break
            if ringed:
                final[region] = sure[part]
    result = [final[label[index]] if label[index] >= 0 else None for index in range(count)]
    if parts is not None:
        # Dark specks: weathering drawn darker than the outline line, so never painted, and blended into half-painted pixels when the
        # picture is shrunk (the fleck checker's finding on the Crawler, 16 Nov 2026). A speck of DARK_SPECK_MAX pixels or fewer, every
        # pixel in one sure part and ringed only by that part's paint, takes it. The outline itself is long and joined up, so it never is.
        seen = [False] * count
        for start in range(count):
            if seen[start] or candidate[start] or pixels[start][3] < 128:
                continue
            seen[start] = True
            speck = [start]
            head = 0
            while head < len(speck) and len(speck) <= DARK_SPECK_MAX:
                here = speck[head]
                head += 1
                for there in neighbours(here):
                    if not seen[there] and not candidate[there] and pixels[there][3] >= 128:
                        seen[there] = True
                        speck.append(there)
            if len(speck) > DARK_SPECK_MAX:
                while head < len(speck):
                    here = speck[head]
                    head += 1
                    for there in neighbours(here):
                        if not seen[there] and not candidate[there] and pixels[there][3] >= 128:
                            seen[there] = True
                            speck.append(there)
                continue
            part = parts[speck[0]]
            if part not in sure or sure[part] is None or any(parts[member] != part for member in speck):
                continue
            members = set(speck)
            ringed = all(there in members or (candidate[there] and parts[there] == part and result[there] == sure[part])
                         for member in speck for there in neighbours(member))
            if ringed:
                for member in speck:
                    result[member] = sure[part]
    return result


import art_paths  # noqa: E402  The art tools' working folder, where Segment Anything's parts maps are (K: on the owner's PC)


def parts_map(master):
    """Segment Anything's parts map of a master (scripts/art/paint_segments.py), or FileNotFoundError."""
    found = art_paths.find('segments', f'{file_sha256(master)}.png')
    if found is None:
        raise FileNotFoundError(f'no parts map for {master}: run scripts/art/paint_segments.py on it first')
    return Image.open(found)


def part_kinds(image, labels, main_hue, accent_hue, min_saturation=MIN_SATURATION):
    """The paint of every opaque pixel, decided a part at a time from Segment Anything's label map (scripts/art/paint_segments.py): a
    part takes the paint most of its pixels have. Pixels in no part, and the outline, fall back to region_kinds. For comparison with the
    region method (owner, 16 Nov 2026: both, side by side)."""
    width, height = image.size
    fallback = region_kinds(image, main_hue, accent_hue, min_saturation)
    pixels = list(image.get_flattened_data() if hasattr(image, 'get_flattened_data') else image.getdata())
    parts = list(labels.get_flattened_data() if hasattr(labels, 'get_flattened_data') else labels.getdata())
    votes = {}
    for index, (red, green, blue, alpha) in enumerate(pixels):
        part = parts[index]
        if part == 0 or alpha < 128 or max(red, green, blue) / 255 < OUTLINE_VALUE:
            continue
        tally = votes.setdefault(part, {'main': 0, 'accent': 0, None: 0})
        tally[classify(red, green, blue, main_hue, accent_hue, min_saturation)] += 1
    decided = {part: max(tally, key=lambda key: (tally[key], key is None)) for part, tally in votes.items()}
    return [decided[parts[index]] if parts[index] in decided and pixels[index][3] >= 128 and max(pixels[index][:3]) / 255 >= OUTLINE_VALUE
            else fallback[index] for index in range(width * height)]


def separate_paint(image, main_hue, accent_hue, min_saturation=MIN_SATURATION, per_pixel=False, labels=None, repair=False,
                   main_max_saturation=1.0, line=None, settle_faint=False, grow=None):
    """(grey-painted texture, mask, default colours). Each paint is scaled on its own, so its grey fills the shader's range and its
    default colour gives the master's tone back. Paint is decided by region (region_kinds) unless per_pixel asks for the old rule, kept
    for comparison only. grow, (kind, hue range, saturation floor, darkest value), runs grow_paint_by_colour last, for a body whose
    one paint is drawn darker than the outline floor at its ends."""
    source = image.load()
    width, height = image.size
    if per_pixel:
        kinds = [None] * (width * height)
        for y in range(height):
            for x in range(width):
                red, green, blue, alpha = source[x, y]
                if alpha >= 128:
                    kinds[y * width + x] = classify(red, green, blue, main_hue, accent_hue, min_saturation, main_max_saturation)
    elif labels is not None and repair:
        flat = list(labels.get_flattened_data() if hasattr(labels, 'get_flattened_data') else labels.getdata())
        kinds = region_kinds(image, main_hue, accent_hue, min_saturation, parts=flat, main_max_saturation=main_max_saturation, line=line)
    elif labels is not None:
        kinds = part_kinds(image, labels, main_hue, accent_hue, min_saturation)
    else:
        kinds = region_kinds(image, main_hue, accent_hue, min_saturation, main_max_saturation=main_max_saturation, line=line)
    if not per_pixel:
        flat_parts = None
        if labels is not None:
            flat_parts = list(labels.get_flattened_data() if hasattr(labels, 'get_flattened_data') else labels.getdata())
            if settle_faint:
                settle_doubtful_paint(image, kinds, flat_parts, min_saturation, None if settle_faint is True else settle_faint)
        absorb_paint_coloured_edges(image, kinds, main_hue, accent_hue, min_saturation, main_max_saturation, flat_parts)
    if grow:
        grow_paint_by_colour(image, kinds, *grow)
    groups = {'main': [], 'accent': []}
    for y in range(height):
        for x in range(width):
            kind = kinds[y * width + x]
            if kind:
                red, green, blue, _ = source[x, y]
                groups[kind].append((red, green, blue))
    gains, defaults = {}, {}
    for kind, pixels in groups.items():
        if not pixels:
            gains[kind], defaults[kind] = 1.0, None
            continue
        lights = sorted(luminance(*pixel) for pixel in pixels)
        gain = BRIGHTEST_GREY / max(lights[int(len(lights) * 0.98)], 1)
        mean = [sum(pixel[channel] for pixel in pixels) / len(pixels) for channel in range(3)]
        mean_grey = sum(lights) / len(lights) * gain
        gains[kind] = gain
        defaults[kind] = [min(255, round(channel / mean_grey * 255)) for channel in mean]
    texture = image.copy()
    mask = Image.new('RGBA', image.size, (0, 0, 0, 255))
    written, marks = texture.load(), mask.load()
    channel_mark = {'main': (255, 0, 0, 255), 'accent': (0, 255, 0, 255)}
    for y in range(height):
        for x in range(width):
            red, green, blue, alpha = source[x, y]
            if alpha < 128:
                continue
            kind = kinds[y * width + x]
            if kind:
                grey = min(255, round(luminance(red, green, blue) * gains[kind]))
                written[x, y] = (grey, grey, grey, alpha)
                marks[x, y] = channel_mark[kind]
    return texture, mask, {'color': defaults['main'], 'colorTwo': defaults['accent']}


PAINT_DOUBT = 0.03  # saturation above the floor: paint this faint is decided by its part (authored, 23 Nov 2026)
PAINT_DOUBT_SHARE = 0.12  # a part carrying less than this share of a paint plainly is not painted with it (the bowser's tank sections
                          # carry 0 to 2 % and the slivers of its shaded edge 6 to 10 %, the hoops with the walkway plates crossing
                          # them 16 to 25 %; 0.05 left red specks on the tank's right side, the owner's review; authored, 23 Nov 2026)


def settle_doubtful_paint(image, kinds, parts, min_saturation, band=None):
    """
    Paint only just above its body's saturation floor is dropped inside a Segment Anything part that plainly is not painted with it (the
    Pintle bowser, 23 Nov 2026: its white tank's warm shaded edge, saturation 0.11 to 0.13, took the olive paint and showed as red dashes
    when the bowser was painted red, while its walkway's pale rails, as faint, belong to the paint). No single floor parts the two; their
    parts do. band: how far above the floor paint is faint (PAINT_DOUBT unless given). Asked for by body (settle_faint): on the generator set it broke up a painted rim that was right as shipped. Changes kinds in place and returns how many pixels lost their paint.
    """
    width = image.size[0]
    source = image.load()
    counts: dict = {}
    for index, part in enumerate(parts):
        tally = counts.setdefault(part, {})
        tally[kinds[index]] = tally.get(kinds[index], 0) + 1
    was = {}
    for index, kind in enumerate(kinds):
        if kind is None:
            continue
        tally = counts[parts[index]]
        if tally.get(kind, 0) / sum(tally.values()) >= PAINT_DOUBT_SHARE:
            continue
        red, green, blue, _ = source[index % width, index // width]
        if colorsys.rgb_to_hsv(red / 255, green / 255, blue / 255)[1] < min_saturation + (PAINT_DOUBT if band is None else band):
            was[index] = kind
            kinds[index] = None
    # A small patch dropped from inside one paint, ringed by it alone, was a plate the parts map lumped with its neighbour (the bowser's
    # walkway where it crosses a tank hoop went speckled without this): it keeps its paint. The tank's shaded edge is long and borders the
    # unpainted tank, so it stays dropped.
    height = image.size[1]
    seen = set()
    for start in list(was):
        if start in seen or start not in was:
            continue
        patch, ring, head = [start], set(), 0
        seen.add(start)
        while head < len(patch):
            here = patch[head]
            head += 1
            x, y = here % width, here // width
            for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                if not (0 <= nx < width and 0 <= ny < height):
                    ring.add(None)
                    continue
                there = ny * width + nx
                if there in was:
                    if there not in seen:
                        seen.add(there)
                        patch.append(there)
                else:
                    ring.add(kinds[there])
        if len(patch) <= PAINT_EDGE_HOLE_MAX and len(ring) == 1 and None not in ring:
            for member in patch:
                kinds[member] = was[member]
                del was[member]
    return len(was)


def grow_paint_by_colour(image, kinds, kind, hues, min_saturation, darkest):
    """Grow one paint through every opaque pixel joined to it, a touching pixel at a time, that has its hue (degrees, lo to hi) and at
    least min_saturation, however dark down to darkest (value, 0 to 1). For a body whose only paint is a strongly coloured line on a
    colourless one (the strategic submarine's rust-red waterline band on her near-black casing, 20 Dec 2026): the band is drawn darker
    than OUTLINE_VALUE where it tapers out at bow and stern and where panel lines cross it, so regions left those pixels unpainted and they
    stayed red under any colour. With nothing else of that hue on the body, joining by colour alone cannot reach her casing, which is why
    no part map limits it. Changes kinds in place and returns how many pixels it painted."""
    width, height = image.size
    source = image.load()
    painted = 0

    def fits(index):
        red, green, blue, alpha = source[index % width, index // width]
        if alpha < 128:
            return False
        hue, saturation, value = colorsys.rgb_to_hsv(red / 255, green / 255, blue / 255)
        return saturation >= min_saturation and value >= darkest and hues[0] <= hue * 360 <= hues[1]

    queue = [index for index, here in enumerate(kinds) if here == kind]
    head = 0
    while head < len(queue):
        here = queue[head]
        head += 1
        x, y = here % width, here // width
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < width and 0 <= ny < height:
                there = ny * width + nx
                if kinds[there] is None and fits(there):
                    kinds[there] = kind
                    painted += 1
                    queue.append(there)
    return painted


PAINT_EDGE_REACH = 3        # master pixels: a paint-coloured pixel this close to paint is the paint's own line or rim
PAINT_EDGE_SATURATION = 0.5  # its share of the paint's saturation floor: panel lines are drawn duller than the panels
PAINT_EDGE_DARKEST = 0.12   # value: darker than this is the drawing's outline, which stays an outline
PAINT_EDGE_LIGHTEST = 0.55  # value: lines and rims are darker than the paint; a lighter pixel of the same hue (a cream roof) is not paint
PAINT_EDGE_PART_SHARE = 0.5  # a part carries a paint when at least this share of its pixels have it
PAINT_EDGE_HOLE_MAX = 40    # master pixels: a gap in a joined line this small, ringed by its paint, is part of the line


def absorb_paint_coloured_edges(image, kinds, main_hue, accent_hue, min_saturation, main_max_saturation, parts=None):
    """
    The paint's own panel lines and rims take the paint (D'thorga Vehicles 0.106.1; the owner's review of 23 Nov 2026: repainted trucks
    looked "rusty"). The region rule leaves thin lines out of a paint region, so they kept the master's own colour: olive-khaki lines and
    rims beside red paint read as rust. A pixel of the paint's hue, a little duller than the floor, within PAINT_EDGE_REACH of that paint
    becomes that paint, so it greys and tints with it, as real panel lines are painted with the panel. The truck's own colours are
    unchanged; near-black outlines stay outlines. Changes kinds in place and returns how many pixels joined.
    """
    width, height = image.size
    source = image.load()
    # With Segment Anything's parts map, a pixel joins only a paint its own part mostly carries: a panel's line belongs to the painted
    # panel, a toolbox's dark edge beside it to the toolbox (a first try without this added flecks to the trailers' masks).
    part_paint: dict = {}
    if parts is not None:
        counts: dict = {}
        for index, part in enumerate(parts):
            tally = counts.setdefault(part, {'main': 0, 'accent': 0, 'all': 0})
            tally['all'] += 1
            if kinds[index]:
                tally[kinds[index]] += 1
        for part, tally in counts.items():
            for kind in ('main', 'accent'):
                if tally['all'] and tally[kind] / tally['all'] >= PAINT_EDGE_PART_SHARE:
                    part_paint[part] = kind
    floor = min_saturation * PAINT_EDGE_SATURATION

    def joins(index, kind):
        red, green, blue, alpha = source[index % width, index // width]
        if alpha < 128:
            return False
        hue, saturation, value = colorsys.rgb_to_hsv(red / 255, green / 255, blue / 255)
        # Darker than the paint, down to just above the outline: lines, rims and the shadowed lip under a panel. A cream roof of the
        # same hue is lighter, and stays unpainted (a first try without this smeared the paint over the roof's edges).
        if not PAINT_EDGE_DARKEST <= value <= PAINT_EDGE_LIGHTEST or saturation < floor or saturation > main_max_saturation:
            return False
        hues = main_hue if kind == 'main' else accent_hue
        if not hues[0] <= hue * 360 <= hues[1]:
            return False
        return parts is None or part_paint.get(parts[index]) == kind

    # Grown out from the paint a touching pixel at a time, PAINT_EDGE_REACH steps at most, so every pixel that joins touches the paint
    # it joins: one across an outline would be a loose island of paint (a first try by distance alone added flecks to the field kitchen).
    joined = 0
    joined_here = set()
    frontier = [index for index, kind in enumerate(kinds) if kind]
    for _ in range(PAINT_EDGE_REACH):
        grown = []
        for index in frontier:
            kind = kinds[index]
            x, y = index % width, index // width
            for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                if 0 <= nx < width and 0 <= ny < height:
                    neighbour = ny * width + nx
                    if kinds[neighbour] is None and joins(neighbour, kind):
                        kinds[neighbour] = kind
                        grown.append(neighbour)
        joined += len(grown)
        frontier = grown
        joined_here.update(grown)
    # A line's pixels just outside the colour window are left as holes in it, ringed by the paint that joined round them (a first try
    # without this left the field kitchen's side line dotted). A hole of PAINT_EDGE_HOLE_MAX pixels or fewer, no outline in it, touching a
    # pixel this rule joined and ringed by one paint only, takes that paint; holes the drawing made on purpose touch nothing joined.
    seen = set()
    for start in list(joined_here):
        x, y = start % width, start // width
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if not (0 <= nx < width and 0 <= ny < height):
                continue
            first = ny * width + nx
            if first in seen or kinds[first] is not None:
                continue
            hole, ring, head, whole = [first], set(), 0, True
            seen.add(first)
            while head < len(hole) and len(hole) <= PAINT_EDGE_HOLE_MAX:
                here = hole[head]
                head += 1
                red, green, blue, alpha = source[here % width, here // width]
                if alpha < 128 or max(red, green, blue) / 255 < PAINT_EDGE_DARKEST:
                    whole = False
                hx, hy = here % width, here // width
                for mx, my in ((hx - 1, hy), (hx + 1, hy), (hx, hy - 1), (hx, hy + 1)):
                    if not (0 <= mx < width and 0 <= my < height):
                        whole = False
                        continue
                    there = my * width + mx
                    if kinds[there] is not None:
                        ring.add(kinds[there])
                    elif there not in seen:
                        seen.add(there)
                        hole.append(there)
            if whole and len(hole) <= PAINT_EDGE_HOLE_MAX and len(ring) == 1:
                kind = ring.pop()
                for member in hole:
                    kinds[member] = kind
                joined += len(hole)
    return joined


def marks_to_alpha(image):
    """Damage marks on white as near-black with alpha from how dark each pixel is, so soot fades into whatever is under it instead of
    keeping a pale halo."""
    grey = image.convert('L')
    alpha = grey.point(lambda value: 0 if 255 - value < MARK_FLOOR else 255 - value)
    result = Image.new('RGBA', image.size, MARK_COLOUR + (0,))
    result.putalpha(alpha)
    return result


MARKS_MASTER_CELLS = 10  # A damage marks master's height is taken as the bulk tanker's 10 cells, so a bullet hole is one size on every vehicle [A]


def damage_marks(master, game_px_per_picture_px, pixels_per_cell=PIXELS_PER_CELL, rotate=False):
    """A damage marks master (the bulk tanker's, our art of 8 Nov 2026) as near-black with alpha, at another picture's scale: so a mark
    laid on that picture, which the export shrinks by game_px_per_picture_px, ends the same size in cells as on the tanker. Turned a
    quarter for a wide part. Shared by the aircraft's damage looks (the Osprey's of 19 Nov 2026, the C-27J's of 27 Nov 2026)."""
    picture = marks_to_alpha(Image.open(master).convert('RGB'))
    factor = MARKS_MASTER_CELLS * pixels_per_cell / picture.height / game_px_per_picture_px   # by the master's own height, before turning
    if rotate:
        picture = picture.transpose(Image.ROTATE_90)
    return picture.resize((round(picture.width * factor), round(picture.height * factor)), Image.LANCZOS)


def clip_marks(marks, part_mask, box, start):
    """Marks over a part's box, from a starting point of their own in the marks, clipped to the part's outline (an L mask the size of
    the picture the part was cut from). A part larger than the marks (the C-27J's 28.7 m wing) takes them mirrored edge to edge, so the
    soot runs on across the join instead of stopping at a straight line."""
    width, height = box[2] - box[0], box[3] - box[1]
    if marks.width < width or marks.height < height:
        across, down = -(-width // marks.width), -(-height // marks.height)
        tiled = Image.new('RGBA', (marks.width * across, marks.height * down), (0, 0, 0, 0))
        for i in range(across):
            for j in range(down):
                tile = marks.transpose(Image.FLIP_LEFT_RIGHT) if i % 2 else marks
                tiled.paste(tile.transpose(Image.FLIP_TOP_BOTTOM) if j % 2 else tile, (i * marks.width, j * marks.height))
        marks = tiled
    x = min(max(0, start[0]), max(0, marks.width - width))
    y = min(max(0, start[1]), max(0, marks.height - height))
    crop = marks.crop((x, y, x + width, y + height))
    crop.putalpha(ImageChops.multiply(crop.getchannel('A'), part_mask.crop(box)))
    return crop


LIGHT_MARK_COLOUR = (236, 240, 244)  # Cracks in glass keep only their lightness: near-white lines and stars, whatever glass was drawn round them.
LIGHT_MARK_FLOOR = 10  # Less than this much brighter than the glass around it is the glass itself, not a crack.
LIGHT_MARK_GAIN = 3  # How quickly a crack turns opaque as it stands out (authored, 23 Nov 2026).
LIGHT_MARK_SPREAD = 41  # The window, in master pixels, that "the glass around it" is judged over: wider than a star's glow, so its centre stays.


def light_marks_to_alpha(image):
    """
    Light marks (cracks in glass, D'thorga Framework 0.238.0) as near-white with alpha from how much brighter each pixel is than the glass
    around it, the mirror of marks_to_alpha: the master's own glass, its shading and its edges all fall away, so the marks lie over the
    vehicle's own glass, which stays as drawn (the owner's choice of 23 Nov 2026, after pasting whole panes left ragged edges).
    """
    grey = image.convert('L')
    around = grey.filter(ImageFilter.MedianFilter(LIGHT_MARK_SPREAD))
    lift = ImageChops.subtract(grey, around)
    alpha = lift.point(lambda value: 0 if value < LIGHT_MARK_FLOOR else min(255, value * LIGHT_MARK_GAIN))
    result = Image.new('RGBA', image.size, LIGHT_MARK_COLOUR + (0,))
    result.putalpha(alpha)
    return result


def place(image, scale, offset, canvas):
    """The image scaled (premultiplied, so no white fringe) and pasted at offset on a clear canvas."""
    size = (round(image.width * scale), round(image.height * scale))
    scaled = image.convert('RGBa').resize(size, Image.LANCZOS).convert('RGBA')
    result = Image.new('RGBA', canvas, (0, 0, 0, 0))
    result.alpha_composite(scaled, tuple(max(0, value) for value in offset), tuple(max(0, -value) for value in offset))
    return result


def place_mask(mask, scale, offset, canvas):
    size = (round(mask.width * scale), round(mask.height * scale))
    scaled = mask.resize(size, Image.LANCZOS)
    result = Image.new('RGBA', canvas, (0, 0, 0, 255))
    result.paste(scaled, offset)
    return result


def write_facings(image, out, name, suffix=''):
    written = []
    for facing, turn in FACINGS.items():
        turned = image if turn is None else image.transpose(turn)
        path = out / f'{name}_{facing}{suffix}.png'
        turned.save(path, optimize=True)
        written.append(path)
    return written


def record(out, name, master, written, details):
    data = {
        'master': repo_path(master), 'master_sha256': sha(master),
        'files': {path.name: sha(path) for path in written},
        'date': _dt.date.today().isoformat(), 'tool': 'scripts/art/export_vehicle.py', **details,
    }
    art_paths.record_path(out / f'{name}.export.json').write_text(json.dumps(data, indent=2), encoding='utf-8')


def export_body(master, out, name, cells_long, draw, main_hue, accent_hue, min_saturation=MIN_SATURATION, holes=(),
                main_max_saturation=1.0, trim=0, paint='regions', line=None):
    """trim takes this many pixels off the silhouette's outer edge, for a master whose outline fades into the white through a ring
    of grey that shows as a pale dotted rim on dark ground (the Osprey, 19 Nov 2026: its outline is about 7 px thick at game size).
    paint 'repaired' repairs the regions' flecks with Segment Anything's parts map of the master (paint_segments.py first)."""
    out.mkdir(parents=True, exist_ok=True)
    background = ai_background(master)
    cut = white_to_alpha(Image.open(master), holes=holes, background=background)
    if trim:
        cut.putalpha(cut.getchannel('A').filter(ImageFilter.MinFilter(2 * trim + 1)))
    left, top, right, bottom = cut.getchannel('A').point(lambda alpha: 255 if alpha >= 128 else 0).getbbox()
    scale = cells_long * PIXELS_PER_CELL / (bottom - top)
    canvas = (round(draw[0] * PIXELS_PER_CELL), round(draw[1] * PIXELS_PER_CELL))   # Whole pixels when the cells are not whole (the C-27J)
    offset = (round(canvas[0] / 2 - (left + right) / 2 * scale), round(canvas[1] / 2 - (top + bottom) / 2 * scale))
    labels = parts_map(master) if paint == 'repaired' else None
    texture, mask, colours = separate_paint(cut, main_hue, accent_hue, min_saturation, labels=labels, repair=labels is not None,
                                            main_max_saturation=main_max_saturation, line=line)
    written = write_facings(place(texture, scale, offset, canvas), out, name)
    written += write_facings(place_mask(mask, scale, offset, canvas), out, name, 'm')
    natural = place(cut, scale, offset, canvas)
    icon = natural.crop(natural.getbbox())
    longest = max(icon.size)
    icon = icon.convert('RGBa').resize((round(icon.width * ICON_SIZE / longest), round(icon.height * ICON_SIZE / longest)), Image.LANCZOS).convert('RGBA')
    square = Image.new('RGBA', (ICON_SIZE, ICON_SIZE), (0, 0, 0, 0))
    square.alpha_composite(icon, ((ICON_SIZE - icon.width) // 2, (ICON_SIZE - icon.height) // 2))
    icon_path = out / f'{name}_icon.png'
    square.save(icon_path, optimize=True)
    written.append(icon_path)
    transform = {'scale': scale, 'offset': list(offset), 'canvas': list(canvas), 'master_size': list(cut.size), 'colours': colours}
    (out / f'{name}.transform.json').write_text(json.dumps(transform, indent=2), encoding='utf-8')
    width_cells = (right - left) * scale / PIXELS_PER_CELL
    record(out, name, master, written, {'kind': 'body', 'cells_long': cells_long, 'draw_size': list(draw), 'width_cells': round(width_cells, 2), 'colours': colours,
                                        'min_saturation': min_saturation, 'main_max_saturation': main_max_saturation, 'trim': trim,
                                        'line': list(line) if line else None,
                                        'main_hue': list(main_hue), 'accent_hue': list(accent_hue),
                                        'holes': [list(point) for point in holes],
                                        'ai_mask': file_sha256(master) if background is not None else None})
    return {'width_cells': width_cells, 'colours': colours, 'files': written, 'transform': transform}


def repaint_body(master, like, out, name, main_hue, accent_hue, min_saturation=MIN_SATURATION, holes=(), paint='regions',
                 main_max_saturation=1.0, settle_faint=False, grow=None):
    """A body's texture and paint mask made again from its master on its own saved transform (scale, offset, canvas), so it registers
    with every overlay already fitted to it. paint is 'regions' (region_kinds), 'repaired' (regions, then flecks repaired by Segment
    Anything's map), 'parts' (that map alone; both need the map made first), 'pixels' (the old per-pixel rule, for comparison) or
    'natural' (the body in its own colours with no paint mask, for one shipped without paint). Writes the facings and masks only; the icon and transform stay."""
    out.mkdir(parents=True, exist_ok=True)
    transform = json.loads(Path(like).read_text(encoding='utf-8'))
    background = ai_background(master)
    cut = white_to_alpha(Image.open(master), holes=holes, background=background)
    if cut.size != tuple(transform['master_size']):
        raise ValueError(f'{master} is {cut.size}, but its transform was made from {transform["master_size"]}')
    if paint == 'natural':
        # In its own colours, with no paint mask, for a body shipped without paint (repaint_vehicles.UNPAINTED).
        scale, offset, canvas = transform['scale'], tuple(transform['offset']), tuple(transform['canvas'])
        written = write_facings(place(cut, scale, offset, canvas), out, name)
        record(out, name, master, written, {'kind': 'body-repaint', 'paint': 'natural', 'like': Path(like).name,
                                            'holes': [list(point) for point in holes],
                                            'ai_mask': file_sha256(master) if background is not None else None})
        return {'colours': None, 'files': written}
    labels = None
    if paint in ('parts', 'repaired'):
        labels = parts_map(master)
    texture, mask, colours = separate_paint(cut, main_hue, accent_hue, min_saturation, per_pixel=paint == 'pixels', labels=labels, repair=paint == 'repaired',
                                            main_max_saturation=main_max_saturation, settle_faint=settle_faint, grow=grow)
    scale, offset, canvas = transform['scale'], tuple(transform['offset']), tuple(transform['canvas'])
    written = write_facings(place(texture, scale, offset, canvas), out, name)
    written += write_facings(place_mask(mask, scale, offset, canvas), out, name, 'm')
    record(out, name, master, written, {'kind': 'body-repaint', 'paint': paint, 'like': Path(like).name, 'colours': colours,
                                        'main_hue': list(main_hue), 'accent_hue': list(accent_hue), 'min_saturation': min_saturation,
                                        'main_max_saturation': main_max_saturation, 'settle_faint': settle_faint, 'grow': list(grow) if grow else None,
                                        'holes': [list(point) for point in holes], 'ai_mask': file_sha256(master) if background is not None else None})
    return {'colours': colours, 'files': written}


def export_overlay(master, like, out, name, fit=None, marks=False, holes=()):
    out.mkdir(parents=True, exist_ok=True)
    transform = json.loads(Path(like).read_text(encoding='utf-8'))
    background = None if marks else ai_background(master)
    cut = marks_to_alpha(Image.open(master).convert('RGB')) if marks else white_to_alpha(Image.open(master), holes=holes, background=background)
    if cut.size != tuple(transform['master_size']):
        raise ValueError(f'{master} is {cut.size}, but the body was made from {transform["master_size"]}: the two would not register')
    if fit:
        content = cut.crop(cut.getchannel('A').point(lambda alpha: 255 if alpha >= 128 else 0).getbbox())
        box_width, box_height = fit[2] - fit[0], fit[3] - fit[1]
        factor = min(box_width / content.width, box_height / content.height)
        size = (round(content.width * factor), round(content.height * factor))
        content = content.convert('RGBa').resize(size, Image.LANCZOS).convert('RGBA')
        cut = Image.new('RGBA', cut.size, (0, 0, 0, 0))
        cut.alpha_composite(content, (fit[0] + (box_width - size[0]) // 2, fit[1] + (box_height - size[1]) // 2))
    written = write_facings(place(cut, transform['scale'], tuple(transform['offset']), tuple(transform['canvas'])), out, name)
    record(out, name, master, written, {'kind': 'marks' if marks else 'overlay', 'like': Path(like).name, 'fit': fit,
                                        'holes': [list(point) for point in holes],
                                        'ai_mask': file_sha256(master) if background is not None else None})
    return {'files': written}


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest='command', required=True)
    body = commands.add_parser('body')
    body.add_argument('master', type=Path)
    body.add_argument('--out', type=Path, required=True)
    body.add_argument('--name', required=True)
    # A fraction such as 20/3 keeps a body's look when only its drawSize grows (the Pintle trailer, 3 x 6 to 4 x 8, 13 Nov 2026).
    body.add_argument('--cells-long', type=lambda text: float(Fraction(text)), required=True, help='a number or a fraction, such as 5 or 20/3')
    body.add_argument('--draw', type=int, nargs=2, required=True, metavar=('X', 'Z'))
    body.add_argument('--main-hue', type=float, nargs=2, default=(38, 95), help='hue range of the main paint, in degrees')
    body.add_argument('--accent-hue', type=float, nargs=2, default=(8, 34), help='hue range of the accent paint, in degrees')
    body.add_argument('--min-saturation', type=float, default=MIN_SATURATION, help='greyer than this is never paint; lower it for a greyish paint')
    body.add_argument('--hole', type=int, nargs=2, action='append', default=[], metavar=('X', 'Y'),
                      help='a point of background enclosed by the vehicle, in master pixels, cleared as the edge is; repeatable')
    overlay = commands.add_parser('overlay')
    overlay.add_argument('master', type=Path)
    overlay.add_argument('--like', type=Path, required=True)
    overlay.add_argument('--out', type=Path, required=True)
    overlay.add_argument('--name', required=True)
    overlay.add_argument('--fit', type=int, nargs=4, metavar=('LEFT', 'TOP', 'RIGHT', 'BOTTOM'))
    overlay.add_argument('--marks', action='store_true', help='damage marks: keep only their darkness, as near-black with alpha')
    overlay.add_argument('--hole', type=int, nargs=2, action='append', default=[], metavar=('X', 'Y'),
                         help='a point of background enclosed by the part, in master pixels, cleared as the edge is; repeatable')
    arguments = parser.parse_args()
    if arguments.command == 'body':
        result = export_body(arguments.master, arguments.out, arguments.name, arguments.cells_long, arguments.draw, arguments.main_hue, arguments.accent_hue,
                             arguments.min_saturation, [tuple(point) for point in arguments.hole])
        print(f'{arguments.name}: {result["width_cells"]:.2f} cells wide; Def colours {result["colours"]}')
    else:
        result = export_overlay(arguments.master, arguments.like, arguments.out, arguments.name, arguments.fit, arguments.marks,
                                [tuple(point) for point in arguments.hole])
    for path in result['files']:
        print(f'  {path}')


if __name__ == '__main__':
    main()
