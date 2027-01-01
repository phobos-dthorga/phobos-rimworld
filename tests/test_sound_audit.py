"""The sound audit (scripts/sound-audit.py): made-up Defs, C# and requests, and the real config's own names."""
import importlib.util
import json
from pathlib import Path
import re
import sys
import tempfile
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
SPEC = importlib.util.spec_from_file_location('sound_audit', ROOT / 'scripts' / 'sound-audit.py')
audit = importlib.util.module_from_spec(SPEC)
sys.modules['sound_audit'] = audit
SPEC.loader.exec_module(audit)

CODE = '''namespace Made.Up;

public class CompProperties_Kettle : CompProperties
{
    public SoundDef? boilSound;
    public CompProperties_Kettle() => compClass = typeof(CompKettle);
}

public class CompKettle : ThingComp
{
    public void Lid()
    {
        MadeSoundDefOf.Made_Lid.PlayOneShot(parent);
    }
}

public static class Helper
{
    public static void Ring(Thing at)
    {
        MadeSoundDefOf.Made_Bell.PlayOneShot(at);
    }
}

public class JobDriver_Ring : JobDriver
{
    protected override IEnumerable<Toil> MakeNewToils()
    {
        Helper.Ring(pawn);
    }
}

public class JobDriver_Carry : JobDriver
{
    protected override IEnumerable<Toil> MakeNewToils()
    {
        pawn.jobs.Count();
    }
}
'''

CONFIG = {'handling': ['soundDrop'], 'machineComps': ['CompProperties_Power'], 'homes': {'Made_Fire': ['Kiln']}, 'generic': ['Made_Trip'],
          'elsewhere': {'Gate': ['Made_Bell']}, 'silent': [{'things': ['Pipe*'], 'reason': 'nothing moves'}], 'settled': []}
OURS = {'Made_Fire', 'Made_Trip', 'Made_Lid', 'Made_Bell'}


def machine(name, body=''):
    return ('ThingDef', ET.fromstring(f'<ThingDef><defName>{name}</defName><category>Building</category><comps>'
                                      f'<li Class="CompProperties_Power"/></comps>{body}</ThingDef>'), 'ModA', 'a.xml')


def judged(*nodes):
    return {t.name: t for t in audit.judge(list(nodes), OURS, {'Game_Hum', 'Game_Drop'}, audit.Code([CODE]), CONFIG)}


class States(unittest.TestCase):
    def test_own_borrowed_game_silent_and_accepted(self):
        found = judged(machine('Kiln', '<x>Made_Fire</x>'), machine('Furnace', '<x>Made_Fire</x><y>Made_Trip</y>'), machine('Fan', '<x>Game_Hum</x>'),
                       machine('Box', '<soundDrop>Game_Drop</soundDrop>'), machine('PipeA'), machine('Gate'))
        self.assertEqual({n: t.state for n, t in found.items()},
                         {'Kiln': 'own', 'Furnace': 'borrowed', 'Fan': 'game', 'Box': 'silent', 'PipeA': 'accepted', 'Gate': 'own'})
        self.assertEqual(found['PipeA'].why, 'nothing moves')

    def test_a_machine_takes_the_sounds_of_the_def_it_names(self):
        plant = ('Made.Up.PlantDef', ET.fromstring('<Made.Up.PlantDef><defName>P</defName><s>Made_Fire</s></Made.Up.PlantDef>'), 'ModA', 'a.xml')
        self.assertEqual(judged(plant, machine('Kiln', '<plant>P</plant>'))['Kiln'].sounds, {'Made_Fire'})

    def test_a_comp_s_code_sounds_and_its_empty_field(self):
        kettle = judged(machine('Kettle', '<more><li Class="Made.Up.CompProperties_Kettle"/></more>'))['Kettle']
        self.assertEqual((kettle.sounds, kettle.waiting_fields), ({'Made_Lid'}, {'boilSound'}))

    def test_a_job_sounds_through_a_helper(self):
        jobs = [('JobDef', ET.fromstring(f'<JobDef><defName>{n}</defName><driverClass>Made.Up.JobDriver_{n}</driverClass></JobDef>'), 'ModA', 'a.xml')
                for n in ('Ring', 'Carry')]
        found = judged(*jobs)
        self.assertEqual((found['Ring'].state, found['Carry'].state), ('own', 'silent'))

    def test_a_work_table_sounds_as_its_recipes_do(self):
        table = ('ThingDef', ET.fromstring('<ThingDef><defName>Bench</defName><category>Building</category><thingClass>Building_WorkTable</thingClass></ThingDef>'),
                 'ModA', 'a.xml')
        recipe = ('RecipeDef', ET.fromstring('<RecipeDef><defName>Make</defName><soundWorking>Game_Hum</soundWorking><recipeUsers><li>Bench</li></recipeUsers></RecipeDef>'),
                  'ModA', 'a.xml')
        self.assertEqual(judged(table, recipe)['Bench'].state, 'game')


class Waiting(unittest.TestCase):
    def test_picked_shipped_settled_and_untouched(self):
        with tempfile.TemporaryDirectory() as folder:
            sounds = Path(folder, 'assets', 'phobos-sounds')
            (sounds / 'requests').mkdir(parents=True)
            (sounds / 'exports.json').write_text(json.dumps({'exports': [{'candidate': 'a/a-1.flac'}]}), encoding='utf-8')
            (sounds / 'picks.json').write_text(json.dumps({'picks': [{'candidate': 'a/a-1.flac'}, {'candidate': 'b/b-2.flac', 'use': 'bell'}]}), encoding='utf-8')
            (sounds / 'requests' / 'r.json').write_text(json.dumps([{'name': n} for n in 'abcd']), encoding='utf-8')
            picked, tries = audit.waiting(Path(folder), ['d'])
        self.assertEqual(([p['use'] for p in picked], [t['name'] for t in tries]), (['bell'], ['c']))


class RealConfig(unittest.TestCase):
    def test_every_name_in_the_config_is_still_ours(self):
        config = json.loads((ROOT / 'config' / 'sound-audit.json').read_text(encoding='utf-8'))
        text = '\n'.join(p.read_text(encoding='utf-8-sig') for p in (ROOT / 'mods').rglob('*.xml') if 'SoundDef' in (t := p.read_text(encoding='utf-8-sig')) and t)
        names = set(re.findall(r'<defName>(\w+)</defName>', text))
        wanted = set(config['homes']) | set(config['generic']) | {s for sounds in config['elsewhere'].values() for s in sounds}
        self.assertEqual(wanted - names, set(), 'a sound in config/sound-audit.json that no mod has')


if __name__ == '__main__':
    unittest.main()
