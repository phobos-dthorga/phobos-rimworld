"""Small checks of our Defs that the game only shows in play (gate review item 9, 13 Dec 2026; docs/development/gate-improvements.md).

Each guards a fault that once reached the owner:

- **Every inspect tab of ours is listed somewhere**: in a Def's or patch's inspectorTabs, or added by our code (its name beside
  inspectorTabs or InspectTabManager). The HF station's bands tab was left off its list (Radio Framework 0.64.0).
- **A building a player places can be turned**: the QSL wall could not be (Radio Framework 0.113.1). Until 17 Dec 2026 only one that
  is not square or has an interaction cell was held to it, and the tank farm's tanks and seventy other square ones slipped by
  (owner, 17 Dec 2026: "Check for anything else in our mods that cannot be rotated and should be able to be rotated").
  **And a building that turns turns its upgrade looks too**: the fifteen made to turn on 13 Dec 2026 had looks drawn one way.
- **Nothing is offered twice**: a fitting that names the upgrade nodes it replaced (replacesUpgradeNodes) while a tree still offers
  one, or a fitting with the same name as an upgrade node. The remote control kit was both on five trucks (Vehicles 0.136.2).
- **No trader stocks an empty crate**: a Def buildings pack into (a minifiedDef) that names a trade tag or a thing category can be
  picked as stock by itself, and the game makes it with nothing inside. The packed wire antenna did (Signals and Society 0.559.1).

A Def that is right anyway is listed in config/def-checks.json with why. The Defs are read with our patches applied and XML
inheritance resolved, through phobos-modkit's RimWorld XML readers, from every mod's 1.7 load folders.
"""
import json
import re
import sys
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'scripts'))
import _modkit  # noqa: E402  (the shared tools' import path)

_modkit.ensure()
from phobos_modkit.games.rimworld.loading import load_folders_by_version  # noqa: E402
from phobos_modkit.games.rimworld.mod_xml import ModXml, resolve_defs, text  # noqa: E402
from phobos_modkit.games.rimworld.xml_patches import Patcher  # noqa: E402

CONFIG = ROOT / 'config' / 'def-checks.json'
GAME_VERSION = '1.7'
TAB_CLASS = re.compile(r'\bclass\s+(ITab\w*)\b')
NAMESPACE = re.compile(r'^\s*namespace\s+([\w.]+)', re.M)
ABSTRACT = re.compile(r'\babstract\s+class\s+(ITab\w*)\b')


def read_defs(root=ROOT):
    """Every Def of our mods for the game version, patched by our patches and resolved: {tag: [node]}, and every inspectorTabs
    item written anywhere (a Def, an abstract one, a patch's value)."""
    document, owner, mods = ET.Element('Defs'), {}, []
    for folder in sorted((root / 'mods').iterdir()):
        if not (folder / 'About' / 'About.xml').is_file():
            continue
        sets = load_folders_by_version(folder)
        if GAME_VERSION not in sets:
            continue
        mod = ModXml(folder, folder.name, sets[GAME_VERSION])
        mods.append(mod)
        for node, _ in mod.defs:
            document.append(node)
            owner[id(node)] = folder.name
    tabs = {(li.text or '').strip() for node in document for list_ in node.iter('inspectorTabs') for li in list_.findall('li')}
    patcher = Patcher(document, lambda xpath: True)
    for mod in mods:
        for patch, source in mod.patches:
            tabs.update((li.text or '').strip() for list_ in patch.iter('inspectorTabs') for li in list_.findall('li'))
            patcher.apply(patch, source)
    nodes = [(node, '') for node in document if isinstance(node.tag, str)]
    for node, _ in nodes:
        owner.setdefault(id(node), 'patched')
    resolved = resolve_defs(nodes, owner)[0]
    return {tag: [node for node, _ in defs] for tag, defs in resolved.items()}, tabs


def accepted(section):
    return json.loads(CONFIG.read_text(encoding='utf-8')).get(section, {})


def code_files(root=ROOT):
    return [p for p in (root / 'src').rglob('*.cs') if 'obj' not in p.parts and 'bin' not in p.parts]


def tab_problems(code, listed):
    """{tab's full name: its file} for each tab class of ours (not abstract) that no Def lists and no code adds. code is {file: text}."""
    everything = '\n'.join(code.values())
    problems = {}
    for name, source in code.items():
        namespace = NAMESPACE.search(source)
        abstract = set(ABSTRACT.findall(source))
        for short in TAB_CLASS.findall(source):
            full = f'{namespace.group(1)}.{short}' if namespace else short
            if short in abstract or full in listed or short in listed:
                continue
            added = re.search(r'(inspectorTabs|InspectTabManager)[^\n;]*\b' + short + r'\b|\b' + short + r'\b[^\n;]*(inspectorTabs|InspectTabManager)',
                              everything)
            if not added:
                problems[full] = name
    return problems


def worth_turning(node):
    """A building a player places, from the architect menu or by installing it, whose picture is its own and not joined to its
    neighbours' (a pipe, a cable or a wall has no facing): a player turns it to fit a room, a wall or a run of pipe. Square ones too
    (owner, 17 Dec 2026); one set out only by code, as a camp's pieces are, is never placed by hand."""
    placed = text(node, 'designationCategory') is not None or text(node, 'minifiedDef') is not None
    linked = text(node, 'graphicData/linkType', 'None') != 'None'
    return placed and not linked


def unturnable(things):
    """defNames of buildings a player places that are set not to rotate."""
    return [text(node, 'defName') for node in things if text(node, 'rotatable') == 'false' and worth_turning(node)]


def looks_that_stay(things):
    """'defName: texPath' of the upgrade looks on a building that turns (of those the check above asks to turn), drawn the one way whichever way it faces (neither <turns>true</turns> nor, from Framework 0.675.0, <sides>true</sides>)."""
    found = []
    for node in things:
        if text(node, 'rotatable') == 'false' or not worth_turning(node):
            continue
        for extension in node.findall('modExtensions/li'):
            if not (extension.get('Class') or '').endswith('PhobosUpgradeLooksExtension'):
                continue
            for look in extension.findall('looks/li'):
                if text(look, 'turns') != 'true' and text(look, 'sides') != 'true':
                    found.append(f"{text(node, 'defName')}: {text(look, 'texPath')}")
    return found


def crates_for_sale(things):
    """The Defs buildings pack into that a trader's stock line could pick as goods: those with trade tags or thing categories. The game
    makes stock with ThingMaker, so a crate picked for itself holds nothing, and adding the next crate of its kind to the stock throws.
    The building inside carries the tags instead."""
    crates = {text(node, 'minifiedDef') for node in things} - {None}
    return [text(node, 'defName') for node in things
            if (text(node, 'defName') in crates or node.get('ParentName') == 'MinifiedThing')
            and any(node.find(f'{group}/li') is not None for group in ('tradeTags', 'thingCategories'))]


def words(label):
    return re.sub(r'[^a-z0-9]+', ' ', (label or '').lower()).strip()


def offered_twice(defs):
    """(replaced nodes still offered, as 'fitting: key in tree'; fittings named like an upgrade node, as {fitting: node keys})."""
    nodes = {}
    for tag, trees in defs.items():
        if tag.endswith('UpgradeTreeDef'):
            for tree in trees:
                for li in tree.findall('nodes/li'):
                    nodes.setdefault(text(li, 'key'), []).append((text(tree, 'defName'), words(text(li, 'label'))))
    by_words = {}
    for key, places in nodes.items():
        for _, label in places:
            by_words.setdefault(label, set()).add(key)
    replaced, named = [], {}
    for tag, fittings in defs.items():
        if not tag.endswith('PhobosVehicleFittingDef'):
            continue
        for fitting in fittings:
            name = text(fitting, 'defName')
            for li in fitting.findall('replacesUpgradeNodes/li'):
                for tree, _ in nodes.get((li.text or '').strip(), []):
                    replaced.append(f'{name}: {li.text.strip()} in {tree}')
            same = by_words.get(words(text(fitting, 'label')))
            if same:
                named[name] = sorted(same)
    return replaced, named


class DefChecks(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.defs, cls.tabs = read_defs()

    def test_every_tab_of_ours_is_listed_or_added(self):
        code = {p.relative_to(ROOT).as_posix(): p.read_text(encoding='utf-8-sig') for p in code_files()}
        self.assertEqual({}, tab_problems(code, self.tabs),
                         'inspect tabs that no Def lists in its inspectorTabs and no code of ours adds: players never see them')

    def test_a_building_a_player_places_turns(self):
        allowed = accepted('notRotatable')
        found = unturnable(self.defs.get('ThingDef', []))
        self.assertEqual([], sorted(set(found) - set(allowed)),
                         'buildings a player places, set <rotatable>false</rotatable>: a player cannot turn them to fit a room or a '
                         'run of pipe (the QSL wall; the tank farm). Let them turn, or list them in config/def-checks.json\'s '
                         'notRotatable with why')
        self.assertEqual([], sorted(set(allowed) - set(found)), 'listed in notRotatable, and now turning or gone: take them out')

    def test_a_turning_building_turns_its_upgrade_looks(self):
        self.assertEqual([], looks_that_stay(self.defs.get('ThingDef', [])),
                         'upgrade looks on a building that turns, drawn north whichever way it faces: give each <turns>true</turns>, or <sides>true</sides> with side pictures '
                         '(the fifteen buildings made to turn, 13 Dec 2026)')

    def test_no_trader_can_stock_an_empty_crate(self):
        self.assertEqual([], crates_for_sale(self.defs.get('ThingDef', [])),
                         'crates a building packs into, with trade tags or thing categories of their own: a trader could stock one with '
                         'nothing inside, which breaks the shop. Put them on the building, and say "nobody" for the crate in '
                         'config/trade-stock.json')

    def test_nothing_is_offered_both_as_a_fitting_and_an_upgrade(self):
        replaced, named = offered_twice(self.defs)
        self.assertEqual([], replaced, 'a fitting replaced these upgrade nodes, and a tree still offers them (the remote control kit)')
        allowed = accepted('sameNameAsUpgrade')
        self.assertEqual([], sorted(set(named) - set(allowed)),
                         'fittings named like an upgrade node: if both can reach one vehicle it is offered twice. Retire one, or '
                         'list the fitting in config/def-checks.json\'s sameNameAsUpgrade with why they never meet')
        self.assertEqual([], sorted(set(allowed) - set(named)), 'listed in sameNameAsUpgrade, and no longer named like a node')


class DefCheckRules(unittest.TestCase):
    """The rules on made-up Defs and code, so each check is known to find what it is for."""

    def test_a_tab_nobody_lists_or_adds_is_found(self):
        code = {'a.cs': 'namespace Mod;\npublic class ITab_Left : ITab {}\npublic class ITab_Listed : ITab {}\n'
                        'public abstract class ITab_Base : ITab {}\npublic class ITab_Added : ITab {}\n'
                        'static class Add { void A(ThingDef d) { d.inspectorTabs.Add(typeof(ITab_Added)); } }\n'}
        self.assertEqual({'Mod.ITab_Left': 'a.cs'}, tab_problems(code, {'Mod.ITab_Listed'}))

    def test_an_unturnable_building_a_player_places_is_found(self):
        menu, fixed = '<designationCategory>Misc</designationCategory>', '<rotatable>false</rotatable>'
        things = [ET.fromstring(f'<ThingDef><defName>{name}</defName>{body}</ThingDef>') for name, body in (
            ('Oblong', fixed + menu + '<size>(2,1)</size>'),
            ('Square', fixed + menu + '<size>(2,2)</size>'),
            ('Installed', fixed + '<minifiedDef>MinifiedThing</minifiedDef>'),
            ('Pipe', fixed + menu + '<graphicData><linkType>Basic</linkType></graphicData>'),
            ('SetOutByCode', fixed + '<size>(1,1)</size>'),
            ('Turns', menu + '<size>(3,1)</size>'))]
        self.assertEqual(['Oblong', 'Square', 'Installed'], unturnable(things))

    def test_a_crate_a_trader_could_stock_is_found(self):
        tags, group = '<tradeTags><li>Radios</li></tradeTags>', '<thingCategories><li>BuildingsMisc</li></thingCategories>'
        things = [ET.fromstring(f'<ThingDef{parent}><defName>{name}</defName>{body}</ThingDef>') for name, parent, body in (
            ('Antenna', '', tags + group + '<minifiedDef>TaggedCrate</minifiedDef>'),
            ('Dish', '', tags + '<minifiedDef>PlainCrate</minifiedDef>'),
            ('TaggedCrate', '', tags),
            ('PlainCrate', '', ''),
            ('GroupedCrate', ' ParentName="MinifiedThing"', group),
            ('Radio', '', tags + group))]
        self.assertEqual(['TaggedCrate', 'GroupedCrate'], crates_for_sale(things))

    def test_a_replaced_node_still_offered_and_a_namesake_are_found(self):
        tree = ET.fromstring('<Vehicles.UpgradeTreeDef><defName>T</defName><nodes><li><key>Kit</key><label>Remote kit</label></li>'
                             '</nodes></Vehicles.UpgradeTreeDef>')
        fitting = ET.fromstring('<Phobos.VehicleSystems.PhobosVehicleFittingDef><defName>F</defName><label>remote  kit</label>'
                                '<replacesUpgradeNodes><li>Kit</li></replacesUpgradeNodes></Phobos.VehicleSystems.PhobosVehicleFittingDef>')
        replaced, named = offered_twice({'Vehicles.UpgradeTreeDef': [tree], 'Phobos.VehicleSystems.PhobosVehicleFittingDef': [fitting]})
        self.assertEqual((['F: Kit in T'], {'F': ['Kit']}), (replaced, named))


if __name__ == '__main__':
    unittest.main()
