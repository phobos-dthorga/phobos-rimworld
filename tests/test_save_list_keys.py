"""The saved keys that config/save-lists.json reads: phobos-modkit's rimworld-save lists shows a list our mods keep in a save from that data
alone, so a key renamed in C# would make a report read nothing, with no error. Each entry's component, list and paths are looked up in the
C# as text here. Saves hold these keys: none may ever be renamed.
"""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / 'src'
LISTS = json.loads((ROOT / 'config' / 'save-lists.json').read_text(encoding='utf-8'))['lists']
# The file that saves each list's items, and the one that saves the list itself.
ITEMS = {'coming-back': 'PhobosMedical/BroughtBack/ReturnNote.cs', 'shares': 'PhobosRadio/Services/Market/Market.Orders.cs', 'colony-holders': 'PhobosRadio/Services/Market/ColonyShares.cs',
         'bets': 'PhobosRadio/Services/Market/Betting.cs', 'bettors': 'PhobosRadio/Services/Market/BettingPeople.cs', 'care-groups': 'PhobosMedical/CareSheet/GameComponent_PhobosCareSheet.cs', 'waits': 'PhobosRadio/Services/WorldAffair.cs', 'letters': 'PhobosRadio/Services/WorldAffair.cs', 'maydays': 'PhobosRadio/Services/Maydays.cs',
         'boats-bought': 'PhobosSubmarines/Orders/VesselSaleDefs.cs', 'traffic': 'PhobosRadio/Traffic/GameComponent_PhobosTraffic.cs',
         'intercepts': 'PhobosRadio/Traffic/PhobosIntercept.cs', 'nets-heard': 'PhobosRadio/Traffic/PhobosIntercept.cs', 'listened': 'PhobosRadio/Traffic/NetReadings.cs', 'raid-radios': 'PhobosRadio/Services/RaidOperators.cs',
         'town-papers': 'PhobosRadio/Services/TownPapers/TownPapers.cs', 'paper-deeds': 'PhobosRadio/Services/TownPapers/TownPapers.cs'}
SAVED = re.compile(r'Scribe_\w+\.Look\(ref [\w.]+, "(\w+)"')
LIST = re.compile(r'Scribe_Collections\.Look\(ref [\w.]+!?, "(\w+)"')


class SaveListKeys(unittest.TestCase):
    def test_every_list_reads_keys_its_items_save(self):
        self.assertEqual(set(ITEMS), set(LISTS), 'a list in config/save-lists.json needs a row in ITEMS')
        for name, one in LISTS.items():
            saved = set(SAVED.findall((SRC / ITEMS[name]).read_text(encoding='utf-8')))
            paths = {c['read'] for c in one['columns']} | set(one.get('where', {})) | set(one.get('defaults', {}))
            self.assertEqual(set(), {p.split('.')[0] for p in paths} - saved, name)

    def test_every_list_and_its_component_exist(self):
        code = {p: p.read_text(encoding='utf-8') for p in SRC.rglob('*.cs') if 'obj' not in p.parts}
        lists = {key for text in code.values() for key in LIST.findall(text)}
        for name, one in LISTS.items():
            self.assertIn(one['select']['list'], lists, name)
            space, _, cls = one['select']['component'].rpartition('.')
            self.assertTrue(any(re.search(rf'^namespace {re.escape(space)}(;|\s*$)', text, re.M) and f'class {cls} ' in text for text in code.values()), name)

    def test_a_stage_a_list_asks_for_is_one_there_is(self):
        text = (SRC / 'PhobosRadio' / 'Services' / 'WorldAffair.cs').read_text(encoding='utf-8')
        stages = set(re.findall(r'\w+', re.search(r'enum LongStage\s*\{([^}]*)\}', text).group(1)))
        for name, one in LISTS.items():
            self.assertEqual(set(), set(one.get('where', {}).get('PhobosAffairStage', [])) - stages, name)


if __name__ == '__main__':
    unittest.main()
