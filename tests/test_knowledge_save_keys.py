"""What other factions know of the colony loads as before (FA116 in docs/development/faction-attacks.md; step 1 of the knowledge kit's
hand-off, docs/development/faction-attacks-handoff.md).

Three stores held it before the knowledge kit: radars heard (SkyHeard, in D'thorga Framework's skies), satellite pictures (WatcherSighting, in
Signals and Society's watchers) and found emitters (EmitterHunt, on each jammer, radar and station). Saves name their classes and keys, so
moving them onto the kit must never rename one. This test reads the C# as text and holds, against a synthetic save
(tests/fixtures/knowledge-save/stores.xml):

- each class a save names is still declared, by that name, in that namespace;
- each store saves exactly the keys saves have held, and each comp gives the hunt the four names it always gave;
- every key in the fixture is one the code reads.
"""
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SKIES = ROOT / 'src' / 'PhobosFramework.World' / 'Skies' / 'WorldComponent_PhobosSkies.cs'
SIGHTINGS = ROOT / 'src' / 'PhobosRadio' / 'Space' / 'WatcherSightings.cs'
WATCHERS = ROOT / 'src' / 'PhobosRadio' / 'Space' / 'Watchers.cs'
HUNT = ROOT / 'src' / 'PhobosRadio' / 'Services' / 'EmitterHunt.cs'
COMPS = ROOT / 'src' / 'PhobosRadio' / 'Comps'
FIXTURE = ROOT / 'tests' / 'fixtures' / 'knowledge-save' / 'stores.xml'
LOOK = re.compile(r'Scribe_\w+\.Look\(\s*ref\s+\w+\s*,\s*"(\w+)"')

# The four names each comp gives its hunt, in the order EmitterHunt.Expose takes them (trail, hunter, told, fixed until), as saves have held them
# since Radio 0.327.0 (jammers) and 0.334.0 (radars, stations). Never to change. The hunter's has no "Hunt" in it.
HUNT_KEYS = {
    'CompJammer.cs': ('PhobosJammerHuntTrail', 'PhobosJammerHunter', 'PhobosJammerHuntTold', 'PhobosJammerHuntFixedUntil'),
    'CompRadar.cs': ('PhobosRadarHuntTrail', 'PhobosRadarHunter', 'PhobosRadarHuntTold', 'PhobosRadarHuntFixedUntil'),
    'CompRadio.cs': ('PhobosRadioHuntTrail', 'PhobosRadioHunter', 'PhobosRadioHuntTold', 'PhobosRadioHuntFixedUntil'),
}
# A picture's inner keys (Radio 0.414.0) and a hearing's (Framework, slice 11 of 6 Dec 2026). Never to change.
SIGHTING_KEYS = {'faction', 'map', 'taken', 'things'}
HEARD_KEYS = {'faction', 'thing', 'until'}
# The knowledge kit's (Framework 0.700.0). Never to change.
KIT = ROOT / 'src' / 'PhobosFramework.World' / 'Knowledge' / 'GameComponent_PhobosKnowledge.cs'
RULE = ROOT / 'src' / 'PhobosFramework.World' / 'Rules' / 'KnowledgeRule.cs'
FACT_KEYS = {'PhobosKnowerKind', 'PhobosKnower', 'PhobosSubjectKind', 'PhobosSubject', 'PhobosWay', 'PhobosLearned', 'PhobosUntil', 'PhobosSure',
             'PhobosDetail', 'PhobosFrom'}
KINDS = {'KnowerKind': ['Faction', 'Town', 'Site', 'Colony'], 'SubjectKind': ['Thing', 'WorldObject', 'Map', 'Tile', 'Kind', 'Plan']}


def class_body(text, name):
    start = text.index(f'class {name}')
    depth, i = 0, text.index('{', start)
    for j in range(i, len(text)):
        depth += {'{': 1, '}': -1}.get(text[j], 0)
        if depth == 0:
            return text[i:j + 1]
    raise AssertionError(f'{name} has no end')


def hunt_names(text):
    m = re.search(r'hunt\.Expose\(([^)]*)\)', text)
    assert m, 'no hunt.Expose call'
    return tuple(re.findall(r'"(\w+)"', m.group(1)))


class KnowledgeSaveKeys(unittest.TestCase):
    def setUp(self):
        self.skies = SKIES.read_text(encoding='utf-8')
        self.sightings = SIGHTINGS.read_text(encoding='utf-8')
        self.watchers = WATCHERS.read_text(encoding='utf-8')
        self.hunt = HUNT.read_text(encoding='utf-8')
        self.fixture = ET.parse(FIXTURE).getroot()

    def test_the_classes_saves_name_are_still_there(self):
        self.assertRegex(self.skies, r'(?m)^namespace\s+Phobos\.Framework\.Skies\s*;')
        self.assertRegex(self.skies, r'public sealed class WorldComponent_PhobosSkies\b')
        self.assertRegex(self.skies, r'public sealed class SkyHeard\s*:\s*IExposable')
        for text in (self.sightings, self.watchers):
            self.assertRegex(text, r'(?m)^namespace\s+Phobos\.Radio\.Recon\s*;')
        self.assertRegex(self.sightings, r'public class WatcherSighting\s*:\s*IExposable')
        self.assertRegex(self.watchers, r'class GameComponent_PhobosWatchers\b')

    def test_a_hearing_saves_its_keys(self):
        self.assertEqual(HEARD_KEYS, set(LOOK.findall(class_body(self.skies, 'SkyHeard'))))
        self.assertRegex(class_body(self.skies, 'WorldComponent_PhobosSkies'), r'Scribe_Collections\.Look\(\s*ref\s+heard\s*,\s*"PhobosSky_Heard"\s*,\s*LookMode\.Deep')

    def test_a_picture_saves_its_keys(self):
        self.assertEqual(SIGHTING_KEYS, set(LOOK.findall(class_body(self.sightings, 'WatcherSighting'))))
        self.assertRegex(class_body(self.watchers, 'GameComponent_PhobosWatchers'), r'Scribe_Collections\.Look\(\s*ref\s+sightings\s*,\s*"PhobosWatchSightings"\s*,\s*LookMode\.Deep')
        # A list of the class's own type: a save writes no class name for an element, so the class may never be subclassed into the list.
        self.assertRegex(self.watchers, r'List<WatcherSighting>\s+sightings\b')

    def test_each_comp_gives_the_hunt_its_four_names(self):
        for file, names in HUNT_KEYS.items():
            self.assertEqual(names, hunt_names((COMPS / file).read_text(encoding='utf-8')), f'{file} saves its hunt under other names than saves hold')

    def test_the_hunt_saves_only_under_the_names_it_is_given(self):
        body = class_body(self.hunt, 'EmitterHunt')
        self.assertEqual([], LOOK.findall(body), 'the hunt must save by the names its comp gives, never a fixed one')
        expose = re.search(r'void Expose\(string (\w+), string (\w+), string (\w+), string (\w+)\)', body)
        self.assertIsNotNone(expose)
        for field, key in zip(('trail', 'hunter', 'told', 'fixedUntil'), expose.groups()):
            self.assertRegex(body, r'Scribe_\w+\.Look\(\s*ref\s+' + field + r'\s*,\s*' + key + r'\s*\)', f'the hunt saves {field} under {key} no more')

    def test_every_key_in_the_fixture_is_read(self):
        things = self.fixture.find('things')
        comps = {'Phobos.Radio.CompJammer': 'CompJammer.cs', 'Phobos.Radio.CompRadar': 'CompRadar.cs', 'Phobos.Radio.CompRadio': 'CompRadio.cs'}
        self.assertEqual(set(comps), {t.get('Comp') for t in things})
        for thing in things:
            read = set(HUNT_KEYS[comps[thing.get('Comp')]])
            for child in thing:
                self.assertIn(child.tag, read, f'{thing.get("Comp")} holds {child.tag}, which nothing reads')
        components = {c.get('Class'): c for c in self.fixture.findall('component')}
        for li in components['Phobos.Radio.Recon.GameComponent_PhobosWatchers'].find('PhobosWatchSightings'):
            self.assertEqual(SIGHTING_KEYS, {child.tag for child in li})
        for li in components['Phobos.Framework.Skies.WorldComponent_PhobosSkies'].find('PhobosSky_Heard'):
            self.assertEqual(HEARD_KEYS, {child.tag for child in li})

    def test_the_kit_keeps_its_names(self):
        """Framework 0.700.0: the knowledge kit's component, its fact and their keys, and the kinds a fact saves by name. Saves hold them from the
        kit's first version: never to change."""
        kit = KIT.read_text(encoding='utf-8')
        self.assertRegex(kit, r'(?m)^namespace\s+Phobos\.Framework\.Knowledge\s*;')
        self.assertRegex(kit, r'public sealed class GameComponent_PhobosKnowledge\s*:\s*GameComponent')
        self.assertRegex(kit, r'public sealed class PhobosKnownFact\s*:\s*KnownFact,\s*IExposable')
        self.assertEqual({'PhobosKnowledge_Facts'}, set(LOOK.findall(class_body(kit, 'GameComponent_PhobosKnowledge'))))
        self.assertEqual(FACT_KEYS, set(LOOK.findall(class_body(kit, 'PhobosKnownFact'))))
        # The list is of the fact's own class, so a save writes no class name for an element.
        self.assertRegex(kit, r'List<PhobosKnownFact>\s+facts\b')
        rule = RULE.read_text(encoding='utf-8')
        for enum, names in KINDS.items():
            body = class_body(rule.replace(f'enum {enum}', f'class {enum}'), enum)
            self.assertEqual(names, re.findall(r'(?m)^\s+(\w+),', body), f'{enum} saves by these names, in this order')
        for li in self.fixture.find('kit').find('PhobosKnowledge_Facts'):
            self.assertTrue({child.tag for child in li} <= FACT_KEYS)
            self.assertIn(li.findtext('PhobosKnowerKind'), KINDS['KnowerKind'])
            self.assertIn(li.findtext('PhobosSubjectKind'), KINDS['SubjectKind'])

    def test_the_moved_stores_keep_their_fronts_and_hand_over(self):
        """Step 4 on (Framework 0.700.0): each store moved answers by its old names from the kit, and hands what an older save held to it once."""
        skies = class_body(self.skies, 'WorldComponent_PhobosSkies')
        self.assertRegex(skies, r'public bool NoteHeard\(Faction faction, Thing thing, int ticks\)')
        self.assertRegex(skies, r'public bool HeardLately\(Faction faction, Thing thing\)')
        self.assertRegex(skies, r'HandOverHeard\(kit\);[^}]*KnowledgeDefOf\.PhobosFramework_WayRadarHeard')
        self.assertRegex(skies, r'heard\.Clear\(\);')
        # Step 5 (Radio 0.485.0): satellite pictures.
        watchers = class_body(self.watchers, 'GameComponent_PhobosWatchers')
        self.assertRegex(watchers, r'public IReadOnlyList<WatcherSighting> Sightings\b')
        self.assertRegex(watchers, r'internal void Saw\(WatcherSighting sighting\)')
        self.assertRegex(watchers, r'void HandOver\(GameComponent_PhobosKnowledge kit\)[\s\S]{0,400}RadioKnowledgeDefOf\.PhobosRadio_WayPictured')
        self.assertRegex(watchers, r'sightings\.Clear\(\);')
        self.assertRegex(class_body(self.sightings, 'WatcherSightings'), r'internal static WatcherSighting\? Fresh\(Faction faction, Map map\)')
        # Step 6 (Radio 0.485.0): found emitters, the fix only. The trail, the hunter and "told" stay on the comp; the fix is handed over once,
        # and goes when its emitter is destroyed.
        hunt = class_body(self.hunt, 'EmitterHunt')
        for field in ('internal float trail;', 'internal Faction? hunter;', 'internal bool told;'):
            self.assertIn(field, hunt)
        self.assertRegex(hunt, r'void HandOver\(GameComponent_PhobosKnowledge kit, Thing emitter\)[\s\S]{0,300}fixedUntil = 0;')
        self.assertRegex(hunt, r'static PhobosWayOfLearningDef Way => RadioKnowledgeDefOf\.PhobosRadio_WayFixedBySignal;')
        for file in HUNT_KEYS:
            comp = (COMPS / file).read_text(encoding='utf-8')
            self.assertRegex(comp, r'public override void PostDestroy\(DestroyMode mode, Map previousMap\)\s*\{\s*base\.PostDestroy\(mode, previousMap\);\s*hunt\.Gone\(parent\);',
                             f'{file}: a destroyed emitter takes its fix with it')

    def test_the_check_sees_a_renamed_key(self):
        renamed = (COMPS / 'CompRadar.cs').read_text(encoding='utf-8').replace('"PhobosRadarHunter"', '"PhobosRadarHuntHunter"')
        self.assertNotEqual(HUNT_KEYS['CompRadar.cs'], hunt_names(renamed))


if __name__ == '__main__':
    unittest.main()
