"""scripts/joint-fields.py: its weights are the game's own, and the vote outweighs a misleading name where the old cascade did not.

Synthetic Defs only; nothing reads the owner's game.
"""
import importlib.util
from pathlib import Path
import re
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'scripts'))
SPEC = importlib.util.spec_from_file_location('joint_fields', ROOT / 'scripts' / 'joint-fields.py')
jf = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(jf)
jf._modkit.ensure()   # the kit's merge of parents, as the script's main does

FIELDS = '''<Defs>
  <Phobos.Radio.JointFieldDef><defName>Food</defName><label>food</label><order>20</order><projects><li>Brewing</li></projects>
    <tests><li><words><li>distill</li><li>brew</li></words><weight>2</weight></li></tests></Phobos.Radio.JointFieldDef>
  <Phobos.Radio.JointFieldDef><defName>Making</defName><label>making</label><order>70</order><projects><li>Smelting</li></projects>
    <tests><li><words><li>smelt</li><li>refin</li><li>chemfuel</li></words><weight>1.2</weight></li></tests></Phobos.Radio.JointFieldDef>
</Defs>'''

DEFS = '''<Defs>
  <ResearchProjectDef><defName>Brewing</defName><label>brewing</label><baseCost>500</baseCost></ResearchProjectDef>
  <ResearchProjectDef><defName>Smelting</defName><label>smelting</label><baseCost>500</baseCost></ResearchProjectDef>
  <ResearchProjectDef><defName>Refining</defName><label>refining</label><baseCost>500</baseCost></ResearchProjectDef>
  <ResearchProjectDef><defName>CrudeDistillation</defName><label>crude distillation</label><baseCost>900</baseCost>
    <description>Crude split by boiling into chemfuel, refined.</description>
    <prerequisites><li>Smelting</li><li>Refining</li></prerequisites></ResearchProjectDef>
  <ThingDef><defName>Smelter</defName><label>smelter</label><designationCategory>Chem</designationCategory><researchPrerequisites><li>Smelting</li></researchPrerequisites></ThingDef>
  <ThingDef><defName>Kiln</defName><label>kiln</label><designationCategory>Chem</designationCategory><researchPrerequisites><li>Smelting</li></researchPrerequisites></ThingDef>
  <ThingDef><defName>Crucible</defName><label>crucible</label><designationCategory>Chem</designationCategory><researchPrerequisites><li>Smelting</li></researchPrerequisites></ThingDef>
  <ThingDef><defName>CrudeColumn</defName><label>crude column</label><designationCategory>Chem</designationCategory><researchPrerequisites><li>CrudeDistillation</li></researchPrerequisites></ThingDef>
</Defs>'''


class JointFieldsTests(unittest.TestCase):
    def test_the_weights_are_the_games_defaults(self):
        source = (ROOT / 'src' / 'PhobosFramework' / 'Rules' / 'EvidenceVoteRule.cs').read_text(encoding='utf-8')
        body = source.split('class JointFieldVoteFigures', 1)[1].split('\n}', 1)[0]
        defaults = {name: float(value) for name, value in re.findall(r'public (?:float|int) (\w+) = ([\d.]+)f?;', body)}
        self.assertEqual(defaults, {key: float(value) for key, value in jf.WEIGHTS.items()})

    def test_the_vote_outweighs_a_name_the_cascade_followed(self):
        # Crude distillation's case: a name with a food word, a column whose own words say nothing, on a build tab full of the pinned smelting's
        # things; a description and neighbours that say making. The cascade read the name alone; the vote weighs it against the rest.
        with tempfile.TemporaryDirectory() as folder:
            (Path(folder) / 'fields.xml').write_text(FIELDS, encoding='utf-8')
            (Path(folder) / 'defs.xml').write_text(DEFS, encoding='utf-8')
            world = jf.World(jf.Defs(Path(folder) / 'defs.xml'), jf.read_fields(Path(folder) / 'fields.xml'))
        self.assertEqual('Food', world.cascade('CrudeDistillation')[0])
        self.assertEqual('Making', world.score('CrudeDistillation', jf.WEIGHTS)[0])
        self.assertEqual('Food', world.score('Brewing', jf.WEIGHTS)[0])   # a pin still wins


if __name__ == '__main__':
    unittest.main()
