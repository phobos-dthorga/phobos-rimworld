"""A satellite in a save loads as before (SK9 in docs/development/satellite-kit.md).

A save holds each satellite by its class's full name and its values by key. Since Radio Framework 0.387.0 the Radio's satellite derives from
D'thorga Framework's satellite kit (WorldObject_PhobosSpaceThing), which saves its orbit under the names the deriving class gives it. This test
reads the C# as text and holds, against a synthetic save of four kinds (tests/fixtures/satellite-save/satellites.xml):

- the class a save names is still declared, by that name, in that namespace, and the world object Def still names it;
- the keys the satellite saves, its own and the kit's under the names it gives, are exactly the keys saves have always held;
- the kit's own names are none of those, so nothing is saved twice or read under another meaning;
- every key and every kind in the fixture is one the code reads and one the mod defines.
"""
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RADIO = ROOT / 'src' / 'PhobosRadio' / 'Space' / 'Satellites.cs'
KIT = ROOT / 'src' / 'PhobosFramework' / 'Space' / 'WorldObject_PhobosSpaceThing.cs'
DEFS = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Defs' / 'Satellites.xml'
RECON_DEFS = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Defs' / 'Recon.xml'
RECON = ROOT / 'src' / 'PhobosRadio' / 'Recon'
FIXTURE = ROOT / 'tests' / 'fixtures' / 'satellite-save' / 'satellites.xml'
CLASS = 'Phobos.Radio.Services.WorldObject_PhobosSatellite'

# The keys saves have held since Radio 0.101.0 to 0.235.0, as a save of 10 Dec 2026 showed them. Never to change.
SAVED = {'PhobosSatU', 'PhobosSatV', 'PhobosSatLaunched', 'PhobosSatTurnFrom', 'PhobosSatCall', 'PhobosSatPayload', 'PhobosSatBattery',
         'PhobosSatLife', 'PhobosSatDishOpens', 'PhobosSatListening'}
# What the game's own WorldObject saves.
GAME = {'def', 'tile', 'ID', 'tickDelta', 'faction', 'creationGameTicks', 'questTags', 'comps'}
# ReconKnown.Look saves a list of the things a mark knows under the key it is given (Radio 0.591.0).
LOOK = re.compile(r'(?:Scribe_\w+|ReconKnown)\.Look\(\s*ref\s+\w+!?\s*,\s*"(\w+)"')


def class_body(text, name):
    start = text.index(f'class {name}')
    depth, i = 0, text.index('{', start)
    for j in range(i, len(text)):
        depth += {'{': 1, '}': -1}.get(text[j], 0)
        if depth == 0:
            return text[i:j + 1]
    raise AssertionError(f'{name} has no end')


def keys_record(text, field):
    """The six names a SpaceSaveKeys record is made with: new("U", "V", "Launched", "TurnFrom", "Battery", "Life") (four before Framework
    0.601.0, when the satellite's ageing moved into the kit, saved under the names the record gives)."""
    m = re.search(field + r'\s*=\s*new\s*(?:SpaceSaveKeys)?\(([^)]*)\)', text)
    assert m, f'no SpaceSaveKeys {field}'
    names = re.findall(r'"(\w+)"', m.group(1))
    assert len(names) == 6, f'SpaceSaveKeys {field} names {len(names)}, not 6'
    return names


def plan_keys(body):
    """The keys a plans class saves: its own Scribe calls, the names in a keys record it is made with (SavedKeys = new(...)), and the list names it
    gives (PlacesKey => "...")."""
    keys = set(LOOK.findall(body))
    record = re.search(r'SavedKeys\s*=\s*new\s*\(([^)]*)\)', body)
    if record:
        keys |= set(re.findall(r'"(\w+)"', record.group(1)))
    keys |= set(re.findall(r'\b(?:PlacesKey|LaunchesKey)\s*=>\s*"(\w+)"', body))
    return keys


class SatelliteSaveKeys(unittest.TestCase):
    def setUp(self):
        self.radio = RADIO.read_text(encoding='utf-8')
        self.kit = KIT.read_text(encoding='utf-8')
        self.satellite = class_body(self.radio, 'WorldObject_PhobosSatellite')

    def saved_keys(self):
        own = set(LOOK.findall(self.satellite))
        return own | set(keys_record(self.satellite, 'SatelliteKeys'))

    def test_the_class_a_save_names_is_still_there(self):
        self.assertRegex(self.radio, r'(?m)^namespace\s+Phobos\.Radio\.Services\s*;')
        self.assertRegex(self.radio, r'public class WorldObject_PhobosSatellite\b')
        defs = ET.parse(DEFS).getroot()
        found = [d.findtext('worldObjectClass') for d in defs.iter('WorldObjectDef') if d.findtext('defName') == 'PhobosRadio_SatelliteInOrbit']
        self.assertEqual([CLASS], found)
        # Radio 0.398.0: the recon satellite has a world object of its own, for its camera part, of the same class.
        # Radio 0.413.0: other factions' recon satellites are a class of their own (RS19), and are not read here.
        recon = [d.findtext('worldObjectClass') for d in ET.parse(RECON_DEFS).getroot().iter('WorldObjectDef') if d.findtext('defName') == 'PhobosRadio_ReconSatelliteInOrbit']
        self.assertEqual([CLASS], recon)

    def test_it_saves_exactly_the_keys_saves_hold(self):
        self.assertEqual(SAVED, self.saved_keys())

    def test_the_kit_saves_its_orbit_only_under_the_names_it_is_given(self):
        base = class_body(self.kit, 'WorldObject_PhobosSpaceThing')
        self.assertEqual([], LOOK.findall(base), 'the kit base must save by SaveKeys, never a fixed name')
        self.assertEqual(6, len(re.findall(r'Scribe_Values\.Look\(\s*ref\s+\w+\s*,\s*keys\.\w+', base)))
        self.assertRegex(self.satellite, r'protected override SpaceSaveKeys SaveKeys => SatelliteKeys;')

    def test_the_kits_own_names_are_none_of_the_old_ones(self):
        self.assertFalse(set(keys_record(self.kit, 'Kit')) & SAVED)

    def test_every_satellite_in_the_fixture_is_read(self):
        thing_defs = {d.findtext('defName') for d in ET.parse(DEFS).getroot() if d.tag == 'ThingDef'}
        satellites = ET.parse(FIXTURE).getroot().findall('li')
        self.assertEqual(4, len(satellites))
        kinds = set()
        for li in satellites:
            self.assertEqual(CLASS, li.get('Class'))
            for child in li:
                self.assertIn(child.tag, GAME | self.saved_keys(), f'{li.findtext("PhobosSatCall")} holds {child.tag}, which nothing reads')
            kinds.add(li.findtext('PhobosSatPayload'))
        self.assertTrue(kinds <= thing_defs, kinds - thing_defs)
        self.assertEqual({'PhobosRadio_Satellite', 'PhobosRadio_SatelliteLinear', 'PhobosRadio_SatelliteGeo', 'PhobosRadio_SatelliteBigDish'}, kinds)

    def test_the_silo_keeps_the_name_its_load_is_saved_under(self):
        silo = (ROOT / 'src' / 'PhobosRadio' / 'Space' / 'CompSatelliteSilo.cs').read_text(encoding='utf-8')
        self.assertRegex(silo, r'saveKey\s*=\s*"PhobosSiloLoaded"')
        launcher = class_body((ROOT / 'src' / 'PhobosFramework' / 'Space' / 'SpaceLaunch.cs').read_text(encoding='utf-8'), 'CompPhobosLauncher')
        self.assertEqual([], LOOK.findall(launcher), 'the kit launcher must save by its saveKey, never a fixed name')
        self.assertRegex(launcher, r'Scribe_Defs\.Look\(\s*ref\s+loaded\s*,\s*Props\.saveKey\s*\)')
        # Framework 0.617.0: the upgrades fitted to what is loaded, under their own name, and the same on the thing in orbit.
        self.assertRegex(launcher, r'Scribe_Collections\.Look\(\s*ref\s+loadedFitted\s*,\s*Props\.fittedSaveKey\s*,')
        self.assertRegex((ROOT / 'src' / 'PhobosFramework' / 'Space' / 'SpaceLaunch.cs').read_text(encoding='utf-8'),
                         r'public string fittedSaveKey = "PhobosLauncherLoadedFitted";')
        # Launch control's first slice (LC1, LC6a): the pad's number and name, and what the silo takes, each under a name of its own.
        self.assertRegex(launcher, r'Scribe_Values\.Look\(\s*ref\s+number\s*,\s*Props\.numberSaveKey\s*\)')
        self.assertRegex(launcher, r'Scribe_Values\.Look\(\s*ref\s+padName\s*,\s*Props\.nameSaveKey\s*\)')
        props = (ROOT / 'src' / 'PhobosFramework' / 'Space' / 'SpaceLaunch.cs').read_text(encoding='utf-8')
        self.assertRegex(props, r'public string numberSaveKey = "PhobosLauncherNumber";')
        self.assertRegex(props, r'public string nameSaveKey = "PhobosLauncherName";')
        self.assertEqual({'PhobosSiloTakes'}, set(LOOK.findall(class_body(silo, 'CompSatelliteSilo'))))
        base = class_body(self.kit, 'WorldObject_PhobosSpaceThing')
        self.assertRegex(base, r'protected virtual string FittedSaveKey => "PhobosSpaceFitted";')
        self.assertRegex(base, r'Scribe_Collections\.Look\(\s*ref\s+fitted\s*,\s*FittedSaveKey\s*,')

    def test_each_satellite_item_names_its_own_kind_in_the_orbit_it_flew(self):
        """Radio 0.390.0, the owner's card: one kind for each satellite item; the two geostationary items still fly geostationary."""
        roots = [ET.parse(DEFS).getroot(), ET.parse(RECON_DEFS).getroot()]
        kinds = {d.findtext('defName'): d.get('ParentName') for defs in roots for d in defs.iter('Phobos.Framework.Space.PhobosSpaceKindDef') if d.findtext('defName')}
        named = {}
        for thing in (t for defs in roots for t in defs.iter('ThingDef')):
            for li in thing.iter('li'):
                if li.get('Class') == 'Phobos.Radio.Services.PhobosSatellitePayload':
                    named[thing.findtext('defName')] = li.findtext('kind')
        self.assertEqual(7, len(named))
        self.assertEqual(len(named), len(set(named.values())), 'each satellite item has a kind of its own')
        for item, kind in named.items():
            self.assertIn(kind, kinds, f'{item} names {kind}, which is not defined')
        geo = {item for item, kind in named.items() if kinds[kind] == 'PhobosRadio_SpaceKindGeoBase'}
        self.assertEqual({'PhobosRadio_SatelliteGeo', 'PhobosRadio_SatelliteBigDish'}, geo)

    def test_the_planners_saved_plans_keep_their_names(self):
        """SK10: the planner's plans and launches load as before. Their classes stay in the Radio by name, in the namespace saves know (a list
        saves an element's class when it is not the list's own), and every key is the one saves have held since Radio 0.239.0 and 0.240.0."""
        plans = (ROOT / 'src' / 'PhobosRadio' / 'Space' / 'SatellitePlans.cs').read_text(encoding='utf-8')
        self.assertRegex(plans, r'(?m)^namespace\s+Phobos\.Radio\.Services\s*;')
        expected = {
            'WorldComponent_PhobosSatellitePlans': {'PhobosSatPlan_Places', 'PhobosSatPlan_Launches',
                                                     'PhobosLaunchCtl_Filter', 'PhobosSat_MapShows'},  # The filter, new in Radio 0.540.0 (LC56).
            'PlannedLaunch': {'PhobosSatLaunch_Kind', 'PhobosSatLaunch_Silo', 'PhobosSatLaunch_Heading', 'PhobosSatLaunch_Slot',
                              'PhobosSatLaunch_Tick', 'PhobosSatLaunch_Order', 'PhobosSatLaunch_Lettered'},
            'PlannedPlace': {'PhobosSatPlace_Tile', 'PhobosSatPlace_Label', 'PhobosSatPlace_Voice', 'PhobosSatPlace_Data'},
        }
        for name, keys in expected.items():
            self.assertRegex(plans, r'public sealed class ' + name + r'\b', f'{name} must stay, by name, where saves find it')
            self.assertEqual(keys, plan_keys(class_body(plans, name)), f'{name} saves other keys than saves hold')
        # Since Radio 0.395.0 they are built on the satellite kit's bases (SK10), which save only under the names they are given.
        bases = (ROOT / 'src' / 'PhobosFramework' / 'Space' / 'SpacePlans.cs').read_text(encoding='utf-8')
        for base in ('SpacePlannedLaunch', 'SpacePlannedPlace', 'WorldComponent_PhobosSpacePlans'):
            self.assertEqual([], LOOK.findall(class_body(bases, base)), f'the kit\'s {base} must save by the names it is given, never a fixed one')
        # The lists are of the Radio's own classes, so a save writes no class name for an element, as before.
        self.assertRegex(plans, r'WorldComponent_PhobosSatellitePlans\s*:\s*WorldComponent_PhobosSpacePlans<PlannedLaunch,\s*PlannedPlace>')

    def test_the_filters_switches_keep_their_saved_names(self):
        """LC56 in docs/development/launch-control.md: each switch is saved under its enum name, so a renamed one would forget the player's choice."""
        text = (ROOT / 'src' / 'PhobosRadio' / 'Space' / 'LaunchControlFilter.cs').read_text(encoding='utf-8')
        names = [name.strip() for name in re.search(r'enum OrbitSwitch \{([^}]*)\}', text).group(1).split(',')]
        for name in ('Ours', 'Others', 'WornOut', 'FaintElsewhere', 'GlobeTracks', 'GlobeFootprints', 'FlatTracks', 'FlatFootprints'):
            self.assertIn(name, names)
        self.assertIn('"PhobosLaunchCtl_Filter" + which', text)
        self.assertIn('"PhobosLaunchCtl_FilterHiddenKinds"', text)

    def test_a_plans_unknown_parts_stay_unknown(self):
        """LC4 in docs/development/launch-control.md: a plan from before parts were kept has no such key and loads as null (unknown, any package of
        its kind will do), which is not an empty list (nothing fitted). So the list is saved as it is and never filled in on load."""
        launch = class_body((ROOT / 'src' / 'PhobosFramework' / 'Space' / 'SpacePlans.cs').read_text(encoding='utf-8'), 'SpacePlannedLaunch')
        self.assertRegex(launch, r'public List<string>\? fitted;')
        self.assertRegex(launch, r'protected virtual string FittedKey => "PhobosSpaceLaunch_Fitted";')
        self.assertRegex(launch, r'Scribe_Collections\.Look\(\s*ref\s+fitted\s*,\s*FittedKey\s*,')
        plans = (ROOT / 'src' / 'PhobosRadio' / 'Space' / 'SatellitePlans.cs').read_text(encoding='utf-8')
        for text in (launch, class_body(plans, 'PlannedLaunch')):
            self.assertNotRegex(text, r'\bfitted\s*(?:\?\?=|=\s*new|=\s*\[)')

    def test_the_recon_pictures_keep_their_names(self):
        """Radio 0.398.0 (docs/development/recon-satellites.md, RS6, RS9 and RS11): a recon satellite's pictures and asks are saved with its camera
        part, and the pictures at home and the marks with the satellite mail's game component. Each class by name in its namespace, each key exactly
        as first published: never to change."""
        expected = {
            ('ReconCamera.cs', 'WorldObjectComp_ReconCamera'): {'PhobosReconAboard', 'PhobosReconTasks', 'PhobosReconSweep', 'PhobosReconOff',
                                                                       # Radio 0.415.0 (RS24): turns off its track used.
                                                                       'PhobosReconTurns',
                                                                       # Radio 0.611.0: whether it follows up what is heard.
                                                                       'PhobosReconFollowsHeard',
                                                                       # Radio 0.633.0 (PR11): the region it maps.
                                                                       'PhobosReconRegion'},
            ('ReconCamera.Region.cs', 'ReconRegion'): {'PhobosReconRegionCentre', 'PhobosReconRegionRadius', 'PhobosReconRegionAll', 'PhobosReconRegionLeft'},
            ('ReconPicture.cs', 'ReconSeen'): {'PhobosReconKind', 'PhobosReconLabel', 'PhobosReconFaction', 'PhobosReconTown', 'PhobosReconBesieged',
                                               'PhobosReconHardship',
                                               # Radio 0.402.0 (RS3, RS4): metal to a radar, and what a signals log heard.
                                               'PhobosReconMetal', 'PhobosReconHeardOn', 'PhobosReconHeard',
                                               # Radio 0.448.0 (track prediction): a thing on the move's ID and tile.
                                               'PhobosReconThing', 'PhobosReconAt'},
            ('ReconPicture.cs', 'ReconPicture'): {'PhobosReconId', 'PhobosReconTile', 'PhobosReconPlace', 'PhobosReconTaken', 'PhobosReconLook',
                                                  'PhobosReconSharpness', 'PhobosReconTasked', 'PhobosReconBy', 'PhobosReconQuickDown', 'PhobosReconDown',
                                                  'PhobosReconQuick', 'PhobosReconHome', 'PhobosReconSeen',
                                                  # Radio 0.402.0: what took it.
                                                  'PhobosReconSense',
                                                  # Radio 0.569.0 (JS9): taken by an aircraft's camera.
                                                  'PhobosReconFromAircraft',
                                                  # Radio 0.609.0 (signals intelligence SI8): the calls a signals payload heard on that pass.
                                                  'PhobosReconCalls',
                                                  # Radio 0.633.0 (PR11): the tiles of ground a strip of a region shows.
                                                  'PhobosReconGround',
                                                  # Radio 0.635.0 (files and sizes DF7): kept for good by the player.
                                                  'PhobosReconKept'},
            ('ReconPicture.cs', 'ReconTask'): {'PhobosReconTaskTile', 'PhobosReconTaskAsked'},
            ('ReconPicture.cs', 'ReconMark'): {'PhobosReconMarkTile', 'PhobosReconMarkPlace', 'PhobosReconMarkTaken', 'PhobosReconMarkRead',
                                               'PhobosReconMarkReader', 'PhobosReconMarkFirst', 'PhobosReconMarkQuick', 'PhobosReconMarkLines',
                                               'PhobosReconMarkSense',
                                               # Radio 0.591.0 (signals intelligence SI57): what the place is known to hold, and what is still to be told.
                                               'PhobosReconMarkKnown', 'PhobosReconMarkTold', 'PhobosReconMarkNews', 'PhobosReconMarkReads',
                                               'PhobosReconMarkToldOf', 'PhobosReconMarkHome'},
            # Radio 0.591.0: one of the things a mark knows, under a picture's own keys and two for a town's state.
            ('ReconPicture.cs', 'ReconKnown'): {'PhobosReconKind', 'PhobosReconLabel', 'PhobosReconFaction', 'PhobosReconThing', 'PhobosReconMetal',
                                                'PhobosReconSiege', 'PhobosReconHardTimes'},
            ('ReconPictures.cs', 'ReconPictures'): {'PhobosReconWaiting', 'PhobosReconMarks', 'PhobosReconNextId'},
            # Radio 0.448.0 (track prediction): the sightings and predictions, saved with the pictures.
            ('ReconTracks.cs', 'ReconTracks'): {'PhobosTrackSightings', 'PhobosTracks'},
            ('ReconTracks.cs', 'ReconSighting'): {'PhobosTrackThing', 'PhobosTrackTile', 'PhobosTrackTaken', 'PhobosTrackLabel', 'PhobosTrackFaction'},
            ('ReconTracks.cs', 'ReconTrack'): {'PhobosTrackThing', 'PhobosTrackLabel', 'PhobosTrackEarlier', 'PhobosTrackLast', 'PhobosTrackLastSeen',
                                               'PhobosTrackPace', 'PhobosTrackMargin', 'PhobosTrackRoad', 'PhobosTrackGoal', 'PhobosTrackGoalTile',
                                               'PhobosTrackArrives', 'PhobosTrackComing',
                                               # Radio 0.591.0 (SI60): whose it is, and since when and at which home it waits for the recon report.
                                               'PhobosTrackFaction', 'PhobosTrackUntold', 'PhobosTrackHome'},
        }
        for (file, name), keys in expected.items():
            text = (RECON / file).read_text(encoding='utf-8')
            self.assertRegex(text, r'(?m)^namespace\s+Phobos\.Radio\.Recon\s*;')
            self.assertEqual(keys, set(LOOK.findall(class_body(text, name))), f'{name} saves other keys than saves hold')
        # The kinds of thing a picture holds are saved by name: never renamed.
        rule = (ROOT / 'src' / 'PhobosRadio' / 'Physics' / 'ReconRule.cs').read_text(encoding='utf-8')
        for name in ('Town', 'Camp', 'Convoy', 'Fight', 'Wreck', 'Ruin', 'Wide', 'Close', 'Standard', 'Narrow', 'Broad',
                     # Radio 0.402.0: the senses and how strongly a station was heard.
                     'Light', 'Heat', 'Radar', 'Signals', 'Faint', 'Clear', 'Strong'):
            self.assertRegex(rule, r'(?m)^\s+' + name + ',')
        # Radio 0.591.0: what is known of a town's siege and hard times, saved by name too.
        news = (ROOT / 'src' / 'PhobosRadio' / 'Physics' / 'ReconNewsRule.cs').read_text(encoding='utf-8')
        for name in ('Unknown', 'No', 'Yes'):
            self.assertRegex(news, r'(?m)^\s+' + name + ',')
        # The satellite's own keys stay as they were: the camera adds none to it.
        self.assertEqual(SAVED, self.saved_keys())

    def test_others_satellites_and_the_missile_keep_their_names(self):
        """Radio 0.413.0 to 0.421.0 (docs/development/recon-satellites.md, RS19 to RS23): others' satellites, their savings, what they pictured, and
        the missiles fired at them, each class by name in its namespace and each key exactly as first published: never to change. The launch kit's
        hatch saves two ticks (Framework 0.634.0)."""
        space = ROOT / 'src' / 'PhobosRadio' / 'Space'
        expected = {
            ('Watchers.cs', 'WorldObject_PhobosWatcherSatellite'): {'PhobosWatchNumber'},
            ('Watchers.cs', 'WatcherSavings'): {'saved', 'savedOn', 'launches'},
            ('Watchers.cs', 'GameComponent_PhobosWatchers'): {'PhobosWatchFactions', 'PhobosWatchSightings',
                                                              # Radio 0.421.0: missiles on their way up.
                                                              'PhobosWatchShots'},
            # Radio 0.605.0 (docs/development/things-in-orbit.md): a place aimed at, its warning's end, and the order that waits for a yes.
            ('SatelliteMissile.cs', 'CompSatelliteMissileLauncher'): {'PhobosMissileTarget', 'PhobosMissileWarnedUntil', 'PhobosMissileAwaited'},
            ('SatelliteMissile.cs', 'SatelliteMissileShot'): {'satellite', 'from', 'arrives', 'what', 'warned'},
        }
        for (file, name), keys in expected.items():
            text = (space / file).read_text(encoding='utf-8')
            self.assertRegex(text, r'(?m)^namespace\s+Phobos\.Radio\.Recon\s*;')
            self.assertEqual(keys, set(LOOK.findall(class_body(text, name))), f'{name} saves other keys than saves hold')
        hatch = (ROOT / 'src' / 'PhobosFramework' / 'Launch' / 'CompPhobosHatch.cs').read_text(encoding='utf-8')
        self.assertRegex(hatch, r'(?m)^namespace\s+Phobos\.Framework\.Launch\s*;')
        self.assertEqual({'PhobosHatchOpenFrom', 'PhobosHatchShutFrom'}, set(LOOK.findall(class_body(hatch, 'CompPhobosHatch'))))

    def test_the_check_sees_a_renamed_key(self):
        renamed = self.satellite.replace('"PhobosSatCall"', '"PhobosSpaceCall"')
        self.assertNotEqual(SAVED, set(LOOK.findall(renamed)) | set(keys_record(renamed, 'SatelliteKeys')))


if __name__ == '__main__':
    unittest.main()
