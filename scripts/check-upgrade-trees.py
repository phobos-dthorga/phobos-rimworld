"""Check our vehicles' upgrade trees without the game, print them, and keep their diagrams current.

    python scripts/check-upgrade-trees.py              check every tree and its diagram (part of the gate)
    python scripts/check-upgrade-trees.py show [TREE]  every tree (or those matching TREE) as text: links, exclusions, tie-ins
    python scripts/check-upgrade-trees.py --write      rewrite every diagram from its tree

Owner, 17 Nov 2026 (src/PhobosFramework.Vehicles/AGENTS.md, "Upgrade trees"): two upgrades are linked only when one does nothing, or makes no physical sense,
without the other. Reads every Vehicles.UpgradeTreeDef in mods/ and every PatchOperationAdd into one's nodes (a tie-in node, from a
Mods/<Other>/ folder), with our "any one of" links (Phobos.VehicleSystems.PhobosUpgradeAnyOf). Fails on what the game would accept
silently or find only in play: a key used twice, an exclusion written on one side only or naming no node, a prerequisite or any-of
parent that does not exist, a node of ours that needs a tie-in node (it would be unfittable without that mod), a node that both needs
and excludes another, a loop of prerequisites, two nodes on one grid cell, and a tree with no diagram, or a stale one, in
docs/development. A diagram sits under a marker line, <!-- upgrade-tree: DEFNAME -->, followed by its ```mermaid block. Since 30 Dec 2026
every diagram is on one page, docs/development/vehicles/upgrade-trees.md, so that a finished design record can go to the archive.

Also fails a layout that has drifted (owner's go-ahead, 20 Nov 2026, after five trees ran below Vehicle Framework's tab as kits were
added under them): a node drawn past the tab, a first row that does not start at the top, two nodes with no gap between them, and a
band of empty rows inside a tree, such as a row holding only a tie-in upgrade, which is blank without that mod (tie-ins go last).
Also fails a node whose icon or overlay names a picture of ours (a path under Phobos/) that no mod of ours ships (22 Nov 2026, after the
Busbar's jammer mast was given an icon still to be drawn): Vehicle Framework draws a missing icon as nothing and throws, so the Upgrades
tab stops drawing at that node and every node after it vanishes. Leave graphicOverlays out until the overlay's art exists, and give the
node a borrowed icon until its own is drawn.
Also fails a tree that fits a gun (a Vehicles.TurretUpgrade with turrets) on a vehicle of ours whose Def has no
Vehicles.CompProperties_VehicleTurrets (28 Dec 2026, after the C-27J's gun kit and the survey truck's smoke dischargers, and the Osprey's
three guns on 19 Nov before them): Vehicle Framework holds every gun in that comp, so without it the upgrade throws as it is fitted, the
node still counts as fitted, and the vehicle has no gun and no button for one.
Exit code 1 when anything is wrong.
"""
import argparse
import re
import sys
import xml.etree.ElementTree as ET
from dataclasses import dataclass, field
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
TREE_TAG = 'Vehicles.UpgradeTreeDef'
ANY_OF_CLASS = 'Phobos.VehicleSystems.PhobosUpgradeAnyOf'
VEHICLE_TAG = 'Vehicles.VehicleDef'
TREE_COMP = 'Vehicles.CompProperties_UpgradeTree'
TURRETS_COMP = 'Vehicles.CompProperties_VehicleTurrets'
TURRET_UPGRADE = 'Vehicles.TurretUpgrade'
COMPS_XPATH = re.compile(r'VehicleDef\[defName="([^"]+)"\]/comps\s*$')
NODES_XPATH = re.compile(r'UpgradeTreeDef\[defName="([^"]+)"\]/nodes\s*$')
TIE_IN_FOLDER = re.compile(r'[\\/]Mods[\\/]([^\\/]+)[\\/]')
MARKER = re.compile(r'^<!-- upgrade-tree: (\S+) -->\s*$')
# Pictures of ours: a path under this is checked against every mod's Textures folder. Other paths (the game's, another author's) are
# not ours to check.
OUR_PICTURES = 'Phobos/'
PICTURE_SUFFIXES = ('.png', '.dds', '.jpg', '.jpeg', '.psd')
# A Graphic_Vehicle or Graphic_Multi path names <path>_north and so on (and <path>_northm for a paint mask).
FACINGS = ('_north', '_south', '_east', '_west')

# Vehicle Framework's Upgrades tab (ITab_Vehicle_Upgrades, read in its 1.7 build of 18 Nov 2026): a fixed 880 by 520 with no scroll view
# of its own. A node's centre is drawn at GridOrigin + GridSpacing * cell - GridSpacing / 2 (30 + 20 * cell - 10), 20 lower for the
# tab's title; the tree's area is the tab under that title, 5 in from each edge. A node's drawSize defaults to 40 by 40.
GRID_SPACING = 20
GRID_ORIGIN = 30
TITLE_HEIGHT = 20
TAB_AREA = (5, 25, 875, 515)  # left, top, right, bottom
DEFAULT_SIZE = (40.0, 40.0)
# Our layout (agent's choice, 20 Nov 2026): the first row at row 2, just under the title; one grid step clear between any two nodes;
# rows no more than seven apart, the widest spacing a tree of ours uses (the seabed crawler's).
TOP_ROW = 2
MAX_ROW_STEP = 7
# A tree of ours that cannot fit the tab, and why. D'thorga Framework's UpgradeTabScrollPatch scrolls one that does not fit, but a tree
# that fits shows every upgrade at once.
MAY_SCROLL = {
    # The owner's card of 23 Nov 2026: its pressure vessels push its armour columns a row lower than the other trucks', so of the two fire
    # suppression nodes (Framework 0.241.0, FR10) only the engine's fits under the armoured cab; the crew's sits a row lower.
    'Phobos_Tanker_UpgradeTree': "the tanker's crew fire suppression, a row below the tab (the owner's choice, 23 Nov 2026)",
}


@dataclass
class Node:
    key: str
    label: str
    coord: str
    prereqs: list
    excludes: list
    source: str
    tie_in: str | None  # the Mods/<Other> folder that adds it, or None for a node of the tree itself
    size: tuple = DEFAULT_SIZE  # drawSize, in pixels
    pictures: list = field(default_factory=list)  # (what, path): its icon and each overlay's texPath
    fits_gun: bool = False  # a Vehicles.TurretUpgrade of its adds a turret


@dataclass
class AnyOf:
    node: str
    parents: list
    holds: bool


@dataclass
class Tree:
    name: str
    source: str
    nodes: dict = field(default_factory=dict)
    duplicates: list = field(default_factory=list)
    any_of: list = field(default_factory=list)


def _items(element, tag):
    return [li.text.strip() for li in element.findall(f'{tag}/li') if li.text and li.text.strip()]


def _node(element, source, tie_in):
    excludes = _items(element, 'disableIfUpgradeNodesEnabled')
    single = (element.findtext('disableIfUpgradeNodeEnabled') or '').strip()
    if single:
        excludes.append(single)
    return Node(key=(element.findtext('key') or '').strip(), label=(element.findtext('label') or '').strip(),
                coord=re.sub(r'\s', '', element.findtext('gridCoordinate') or ''), prereqs=_items(element, 'prerequisiteNodes'),
                excludes=excludes, source=source, tie_in=tie_in, size=_pair(element.findtext('drawSize')) or DEFAULT_SIZE,
                pictures=_pictures(element), fits_gun=_fits_gun(element))


def _fits_gun(element):
    return any(upgrade.get('Class') == TURRET_UPGRADE and upgrade.find('turrets/li') is not None
               for upgrade in element.findall('upgrades/li'))


def _pictures(element):
    found = []
    icon = (element.findtext('icon') or '').strip()
    if icon:
        found.append(('icon', icon))
    for overlay in element.findall('graphicOverlays/li'):
        path = (overlay.findtext('graphicData/texPath') or '').strip()
        if path:
            found.append(('overlay', path))
    return found


def textures(mods):
    """Every picture name our mods ship, as a Def would name it: each file's path under its Textures folder without the extension,
    the same without a facing (and paint-mask) suffix, and each folder holding pictures (a Graphic_Random's path)."""
    known = set()
    for path in mods.rglob('*'):
        if path.suffix.lower() not in PICTURE_SUFFIXES or 'Textures' not in path.parts:
            continue
        parts = path.parts
        rel = '/'.join(parts[len(parts) - parts[::-1].index('Textures'):])
        name = rel.rsplit('.', 1)[0]
        known.add(name)
        known.add(name.rsplit('/', 1)[0])
        for facing in FACINGS:
            for suffix in (facing, facing + 'm'):
                if name.endswith(suffix):
                    known.add(name[:-len(suffix)])
    return known


def check_pictures(tree, known):
    """Each node's icon and overlay that names a picture of ours no mod of ours ships."""
    problems = []
    for node in tree.nodes.values():
        for what, path in node.pictures:
            if not path.startswith(OUR_PICTURES) or path in known:
                continue
            if what == 'icon':
                problems.append(f'{tree.name}: {node.key}\'s icon {path} is not a picture any mod of ours ships: Vehicle Framework stops '
                                'drawing the Upgrades tab at this node; borrow an existing icon until its own is drawn')
            else:
                problems.append(f'{tree.name}: {node.key}\'s overlay {path} is not a picture any mod of ours ships: leave its '
                                'graphicOverlays out until the art exists')
    return problems


def _pair(text):
    """A Def's "(x, y)" as a pair of numbers, or None."""
    match = re.fullmatch(r'\(?\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*\)?', (text or '').strip())
    return (float(match.group(1)), float(match.group(2))) if match else None


def _rect(node):
    """The node's (left, top, right, bottom) in the tab, as Vehicle Framework draws it, or None without a grid cell."""
    cell = _pair(node.coord)
    if cell is None:
        return None
    cx = GRID_ORIGIN + GRID_SPACING * cell[0] - GRID_SPACING / 2
    cy = GRID_ORIGIN + GRID_SPACING * cell[1] - GRID_SPACING / 2 + TITLE_HEIGHT
    w, h = node.size
    return cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2


def check_layout(tree):
    """Where the tree's layout has drifted: drawn past the tab, not starting at the top, nodes touching, or an empty band of rows."""
    problems = []
    placed = [(node, _rect(node)) for node in tree.nodes.values()]
    placed = [(node, rect) for node, rect in placed if rect]
    if tree.name not in MAY_SCROLL:
        left, top, right, bottom = TAB_AREA
        for node, (x0, y0, x1, y1) in placed:
            edges = [name for name, past in (('bottom', y1 > bottom), ('right', x1 > right), ('top', y0 < top), ('left', x0 < left)) if past]
            if edges:
                problems.append(f'{tree.name}: {node.key} at {node.coord} is drawn past the {" and ".join(edges)} of Vehicle Framework\'s '
                                'Upgrades tab: lay the tree out to fit, or name it in MAY_SCROLL with the reason')
    rows = sorted({int(_pair(node.coord)[1]) for node, _ in placed if node.tie_in is None})
    if rows and rows[0] != TOP_ROW:
        problems.append(f'{tree.name}: its first row is row {rows[0]}; start it at row {TOP_ROW}, just under the tab\'s title')
    for upper, lower in zip(rows, rows[1:]):
        if lower - upper > MAX_ROW_STEP:
            problems.append(f'{tree.name}: rows {upper} and {lower} have empty rows between them (no more than {MAX_ROW_STEP} apart); '
                            'a row of tie-in upgrades goes after every row of ours, or it is blank without that mod')
    gap = GRID_SPACING / 2
    for i, (a, ra) in enumerate(placed):
        for b, rb in placed[i + 1:]:
            if a.coord == b.coord:
                continue  # reported as a shared cell
            if ra[0] - gap < rb[2] + gap and rb[0] - gap < ra[2] + gap and ra[1] - gap < rb[3] + gap and rb[1] - gap < ra[3] + gap:
                problems.append(f'{tree.name}: {a.key} at {a.coord} and {b.key} at {b.coord} touch or overlap: '
                                f'leave {GRID_SPACING} pixels (one grid step) between them')
    return problems


@dataclass
class Vehicle:
    name: str
    source: str
    tree: str | None  # the upgrade tree its Def names, its own or a parent's
    holds_guns: bool  # it, a parent of ours or a patch of ours gives it Vehicle Framework's turret comp


def vehicles(mods):
    """Every vehicle Def of ours with the upgrade tree it names and whether it can hold a gun. A comp counts when the Def lists it, a
    parent of ours does (comps are inherited), or a patch of ours adds it to that Def's comps. A parent of another author's is not
    read: Vehicle Framework's own base vehicle has neither comp."""
    elements, patched = [], set()
    for path in sorted(mods.rglob('*.xml')):
        try:
            root = ET.parse(path).getroot()
        except ET.ParseError:
            continue
        rel = path.relative_to(mods.parent).as_posix()
        elements.extend((element, rel) for element in root.findall(VEHICLE_TAG))
        for operation in root.iter('Operation'):
            match = COMPS_XPATH.search(operation.findtext('xpath') or '')
            if match and any(li.get('Class') == TURRETS_COMP for li in operation.findall('value/li')):
                patched.add(match.group(1))
    named = {element.get('Name'): element for element, _ in elements if element.get('Name')}

    def chain(element):
        seen = set()
        while element is not None and id(element) not in seen:
            seen.add(id(element))
            yield element
            element = named.get(element.get('ParentName'))

    found = []
    for element, rel in elements:
        name = (element.findtext('defName') or '').strip()
        if not name or element.get('Abstract', '').lower() == 'true':
            continue
        comps = [li for link in chain(element) for li in link.findall('comps/li')]
        tree = next(((li.findtext('def') or '').strip() for li in comps if li.get('Class') == TREE_COMP), None)
        found.append(Vehicle(name=name, source=rel, tree=tree or None,
                             holds_guns=name in patched or any(li.get('Class') == TURRETS_COMP for li in comps)))
    return found


def check_guns(trees, found):
    """Each vehicle of ours whose tree fits a gun while its Def has no comp to hold one."""
    problems = []
    for vehicle in found:
        tree = trees.get(vehicle.tree)
        if tree is None or vehicle.holds_guns:
            continue
        guns = [node.key for node in tree.nodes.values() if node.fits_gun]
        if guns:
            problems.append(f'{tree.name}: {", ".join(guns)} fit{"s" if len(guns) == 1 else ""} a gun, but {vehicle.name} '
                            f'({vehicle.source}) has no {TURRETS_COMP}: Vehicle Framework throws as the node is fitted, counts it as '
                            f'fitted and adds no gun; add <li Class="{TURRETS_COMP}" /> to its comps')
    return problems


def gather(mods):
    """Every tree of ours with its tie-in nodes, keyed by defName. Files that are not XML Defs or patches are skipped."""
    trees, patches = {}, []
    for path in sorted(mods.rglob('*.xml')):
        try:
            root = ET.parse(path).getroot()
        except ET.ParseError:
            continue
        rel = path.relative_to(mods.parent).as_posix()
        for element in root.findall(TREE_TAG):
            tree = Tree(name=(element.findtext('defName') or '').strip(), source=rel)
            for li in element.findall('nodes/li'):
                _add(tree, _node(li, rel, None))
            for ext in element.findall('modExtensions/li'):
                if ext.get('Class') == ANY_OF_CLASS:
                    for link in ext.findall('links/li'):
                        tree.any_of.append(AnyOf(node=(link.findtext('node') or '').strip(), parents=_items(link, 'anyOf'),
                                                 holds=(link.findtext('holdsParent') or '').strip().lower() == 'true'))
            trees[tree.name] = tree
        for operation in root.iter('Operation'):
            match = NODES_XPATH.search(operation.findtext('xpath') or '')
            if match:
                folder = TIE_IN_FOLDER.search(rel)
                patches.append((match.group(1), rel, folder.group(1) if folder else 'a patch', operation.findall('value/li')))
    for name, rel, tie_in, items in patches:
        if name in trees:  # a patch into another author's tree is not ours to check
            for li in items:
                _add(trees[name], _node(li, rel, tie_in))
    return trees


def _add(tree, node):
    if node.key in tree.nodes:
        tree.duplicates.append(node.key)
    tree.nodes[node.key] = node


def check_tree(tree):
    problems = []
    nodes = tree.nodes

    def say(text):
        problems.append(f'{tree.name}: {text}')

    for key in tree.duplicates:
        say(f'the key {key} is used twice')
    cells = {}
    for node in nodes.values():
        if node.coord:
            if node.coord in cells:
                say(f'{node.key} and {cells[node.coord]} share the grid cell {node.coord}')
            cells.setdefault(node.coord, node.key)
        for other in node.excludes:
            if other not in nodes:
                say(f'{node.key} excludes {other}, which no tree or tie-in defines')
            elif node.key not in nodes[other].excludes:
                say(f'{node.key} excludes {other}, but {other} does not exclude {node.key}: write the exclusion on both')
        for other in node.prereqs:
            if other not in nodes:
                say(f'{node.key} needs {other}, which no tree or tie-in defines')
            elif node.tie_in is None and nodes[other].tie_in is not None:
                say(f'{node.key} needs {other}, a tie-in node: without that mod it could never be fitted')
            if other in node.excludes:
                say(f'{node.key} both needs and excludes {other}')
    for link in tree.any_of:
        if link.node not in nodes:
            say(f'an any-of link names {link.node}, which no tree or tie-in defines')
            continue
        if not link.parents:
            say(f'the any-of link for {link.node} names no parents')
            continue
        missing = [p for p in link.parents if p not in nodes]
        for parent in missing:
            say(f'the any-of link for {link.node} names {parent}, which no tree or tie-in defines')
        present = [p for p in link.parents if p in nodes]
        if nodes[link.node].tie_in is None and present and all(nodes[p].tie_in is not None for p in present):
            say(f'{link.node} needs any one of tie-in nodes only: without those mods it could never be fitted')
        for parent in present:
            if parent in nodes[link.node].excludes:
                say(f'{link.node} both needs any one of, and excludes, {parent}')
    problems.extend(f'{tree.name}: {loop}' for loop in _loops(nodes))
    return problems


def _loops(nodes):
    found, state = [], {}

    def visit(key, path):
        state[key] = 1
        for other in nodes[key].prereqs:
            if other not in nodes:
                continue
            if state.get(other) == 1:
                found.append('the prerequisites loop: ' + ' -> '.join(path[path.index(other):] + [other]))
            elif other not in state:
                visit(other, path + [other])
        state[key] = 2

    for key in nodes:
        if key not in state:
            visit(key, [key])
    return found


def _implied(tree, a, b):
    """True when a node's exclusion of another follows from what it needs (compartments need a liquid tank, and every liquid tank
    already excludes the gas vessels), so a diagram need not draw it."""
    nodes = tree.nodes
    for prereq in nodes[a].prereqs:
        if prereq in nodes and b in nodes[prereq].excludes:
            return True
    for link in tree.any_of:
        present = [p for p in link.parents if p in nodes]
        if link.node == a and present and all(b in nodes[p].excludes for p in present):
            return True
    return False


def _cliques(tree):
    """Groups of nodes that all exclude one another (alternatives), largest first; each node in one group at most."""
    nodes, groups, used = tree.nodes, [], set()
    for key in nodes:
        if key in used:
            continue
        group = [key]
        for other in nodes[key].excludes:
            if other in nodes and other not in used and all(other in nodes[g].excludes and g in nodes[other].excludes for g in group):
                group.append(other)
        if len(group) > 1:
            groups.append(group)
            used.update(group)
    return groups


def _label(node):
    text = node.label or node.key
    if node.tie_in:
        text += f' (tie-in: {node.tie_in})'
    return text.replace('"', '#quot;')


def mermaid(tree):
    """The tree as a Mermaid flowchart: alternatives boxed together, prerequisites as arrows, any-of links through a small joint (one
    joint for every link with the same parents and the same hold), holds on in bold, exclusions not implied by those as crossed lines,
    tie-in nodes dashed."""
    nodes = tree.nodes
    lines = ['flowchart TB']
    grouped = set()
    for index, group in enumerate(_cliques(tree), start=1):
        lines.append(f'  subgraph alt{index} ["Only one of these"]')
        lines.extend(f'    {key}["{_label(nodes[key])}"]' for key in group)
        lines.append('  end')
        grouped.update(group)
    lines.extend(f'  {key}["{_label(node)}"]' for key, node in nodes.items() if key not in grouped)
    for key, node in nodes.items():
        lines.extend(f'  {p} --> {key}' for p in node.prereqs if p in nodes)
    joints = {}
    for link in tree.any_of:
        parents = tuple(p for p in link.parents if p in nodes)
        if link.node in nodes and parents:
            joints.setdefault((parents, link.holds), []).append(link.node)
    for index, ((parents, holds), children) in enumerate(joints.items(), start=1):
        joint = f'any{index}'
        lines.append(f'  {joint}(("any one"))')
        lines.extend(f'  {p} -.- {joint}' for p in parents)
        lines.extend(f'  {joint} {"==>|holds it on|" if holds else "-->"} {child}' for child in children)
    drawn = set()
    in_group = {key: i for i, group in enumerate(_cliques(tree)) for key in group}
    for key, node in nodes.items():
        for other in node.excludes:
            pair = tuple(sorted((key, other)))
            if other not in nodes or pair in drawn:
                continue
            drawn.add(pair)
            if key in in_group and in_group.get(other) == in_group[key]:
                continue
            if _implied(tree, key, other) or _implied(tree, other, key):
                continue
            lines.append(f'  {key} x--x {other}')
    tie_ins = [key for key, node in nodes.items() if node.tie_in]
    if tie_ins:
        lines.append('  classDef tiein stroke-dasharray: 5 5')
        lines.append(f'  class {",".join(tie_ins)} tiein')
    return '\n'.join(lines)


def _rel(path):
    try:
        return path.resolve().relative_to(ROOT).as_posix()
    except ValueError:
        return path.as_posix()


def diagrams(docs):
    """Every diagram marker in docs/development, but for the archive's: (path, defName, line index of the marker)."""
    found = []
    for path in sorted(p for p in docs.rglob('*.md') if 'archive' not in p.relative_to(docs).parts):
        for index, line in enumerate(path.read_text(encoding='utf-8').split('\n')):
            match = MARKER.match(line)
            if match:
                found.append((path, match.group(1), index))
    return found


def _block(lines, marker_index):
    """The (start, end) line indices of the ```mermaid block after a marker, end exclusive, or None."""
    start = marker_index + 1
    if start >= len(lines) or lines[start].strip() != '```mermaid':
        return None
    for end in range(start + 1, len(lines)):
        if lines[end].strip() == '```':
            return start, end + 1
    return None


def check_diagrams(trees, docs, write):
    problems = []
    found = diagrams(docs)
    for name in sorted(set(trees) - {n for _, n, _ in found}):
        problems.append(f'{name}: no diagram in {_rel(docs)} (add "<!-- upgrade-tree: {name} -->" to '
                        'vehicles/upgrade-trees.md there and run with --write)')
    by_path = {}
    for path, name, index in found:
        by_path.setdefault(path, []).append((name, index))
    for path, entries in by_path.items():
        lines = path.read_text(encoding='utf-8').split('\n')
        changed = False
        for name, index in sorted(entries, key=lambda e: -e[1]):  # from the bottom, so earlier indices stay right
            rel = _rel(path)
            if name not in trees:
                problems.append(f'{rel}: a diagram names {name}, which is not one of our upgrade trees')
                continue
            wanted = ['```mermaid', *mermaid(trees[name]).split('\n'), '```']
            block = _block(lines, index)
            current = lines[block[0]:block[1]] if block else None
            if current == wanted:
                continue
            if write:
                start, end = block if block else (index + 1, index + 1)
                lines[start:end] = wanted
                changed = True
            else:
                problems.append(f'{rel}: the diagram of {name} is {"stale" if block else "missing under its marker"} '
                                '(run python scripts/check-upgrade-trees.py --write)')
        if changed:
            path.write_text('\n'.join(lines), encoding='utf-8', newline='')
            print(f'Wrote {_rel(path)}')
    return problems


def show(trees, pattern):
    for name in sorted(trees):
        if pattern and pattern.lower() not in name.lower():
            continue
        tree = trees[name]
        print(f'## {name}  ({tree.source})')
        for key, node in tree.nodes.items():
            parts = [f'{key} "{node.label}" at {node.coord or "?"}']
            if node.tie_in:
                parts.append(f'with {node.tie_in}')
            if node.prereqs:
                parts.append('needs all of ' + ', '.join(node.prereqs))
            for link in tree.any_of:
                if link.node == key:
                    parts.append('needs any one of ' + ', '.join(link.parents) + (' (holds it on)' if link.holds else ''))
            if node.excludes:
                parts.append('not with ' + ', '.join(node.excludes))
            print('- ' + '; '.join(parts))
        print()


def main(argv=None):
    parser = argparse.ArgumentParser(description='Check, print and draw our vehicles\' upgrade trees.')
    parser.add_argument('command', nargs='?', default='check', choices=['check', 'show'])
    parser.add_argument('pattern', nargs='?', help='show only trees whose defName contains this')
    parser.add_argument('--write', action='store_true', help='rewrite every diagram from its tree')
    parser.add_argument('--mods', default=str(ROOT / 'mods'))
    parser.add_argument('--docs', default=str(ROOT / 'docs' / 'development'))
    args = parser.parse_args(argv)
    trees = gather(Path(args.mods))
    if args.command == 'show':
        show(trees, args.pattern)
        return 0
    known = textures(Path(args.mods))
    problems = [p for tree in trees.values() for p in check_tree(tree) + check_layout(tree) + check_pictures(tree, known)]
    problems += check_guns(trees, vehicles(Path(args.mods)))
    problems += check_diagrams(trees, Path(args.docs), args.write)
    for problem in problems:
        print(problem)
    print(f'{len(trees)} upgrade tree(s), {len(problems)} problem(s).')
    return 1 if problems else 0


if __name__ == '__main__':
    sys.exit(main())
