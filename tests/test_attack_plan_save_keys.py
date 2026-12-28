"""What slice 3 of factions that plan their attacks saves loads as before (docs/development/faction-attacks.md, the record's seventh test:
"what is saved here must never need changing later").

Framework 0.710.0 saves the plans of attack (FA1, FA2) on the operations' store, GameComponent_PhobosOperations, beside the raids' accounts,
with room from the first for a campaign and a commander. Saves name the classes, keys and stages, so none may ever be renamed. This test reads
the C# as text and holds, against a synthetic save (tests/fixtures/attack-reasons-save/plans.xml):

- the plan's class is still declared, by that name, in that namespace;
- the store saves its plans and the next plan's number under the keys saves hold, and each plan saves exactly its keys;
- every stage a save can hold is still a member of its enum, by name;
- every key and stage in the fixture is one the code reads.
"""
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PLANS = ROOT / 'src' / 'PhobosFramework.World' / 'Operations' / 'AttackPlans.cs'
STORE = ROOT / 'src' / 'PhobosFramework.World' / 'Operations' / 'RaidAccounts.cs'
RULE = ROOT / 'src' / 'PhobosFramework.World' / 'Rules' / 'AttackPlanRule.cs'
FIXTURE = ROOT / 'tests' / 'fixtures' / 'attack-reasons-save' / 'plans.xml'
LOOK = re.compile(r'Scribe_\w+\.Look\(\s*ref\s+\w+\s*,\s*"(\w+)"')

# Framework 0.710.0, and the motor pools from 0.799.0 (FA37). Never to change.
STORE_KEYS = {'PhobosOperations_Accounts', 'PhobosOperations_Plans', 'PhobosOperations_NextPlan', 'PhobosOperations_MotorPools'}
POOL_KEYS = {'PhobosPoolTown', 'PhobosPoolDefs', 'PhobosPoolFull', 'PhobosPoolHome', 'PhobosPoolBackSince', 'PhobosPoolVehicleRaidMade',
             'PhobosPoolAircraftMade',
             # Framework 0.856.0: the clock of a town's next trade.
             'PhobosPoolTradeSince'}
POOLS = ROOT / 'src' / 'PhobosFramework.World' / 'WorldMap' / 'MotorPools.cs'
PLAN_KEYS = {'PhobosPlanId', 'PhobosPlanFaction', 'PhobosPlanTown', 'PhobosPlanTownName', 'PhobosPlanTargetKind', 'PhobosPlanTarget',
             'PhobosPlanReason', 'PhobosPlanCause', 'PhobosPlanStage', 'PhobosPlanSince', 'PhobosPlanTiles', 'PhobosPlanStages',
             'PhobosPlanStageTicks', 'PhobosPlanCampaign', 'PhobosPlanCommander',
             # Framework 0.802.0 (FA29, slice fa-s4 step 4): the means a plan gathered, and the share its town still had.
             'PhobosPlanMeansFighters', 'PhobosPlanMeansVehicles', 'PhobosPlanMeansLeft'}
# Framework 0.861.0 (FA30, FA31, slice fa-s5): a held raid's place on the road, the raid while it is fought there, and that fight.
HOLDS = ROOT / 'src' / 'PhobosFramework.World' / 'Incidents' / 'RaidHolds.cs'
COLUMNS = ROOT / 'src' / 'PhobosFramework.World' / 'WorldMap' / 'RaidColumns.cs'
HELD_KEYS = {'def', 'map', 'faction', 'points', 'fireTick', 'PhobosHome', 'PhobosPlan', 'PhobosKnown', 'PhobosRoad', 'PhobosMet', 'PhobosMetLeft'}
FIGHT_KEYS = {'PhobosMet_Raiders', 'PhobosMet_CameWith', 'PhobosMet_Settled'}
STAGES = {'Look', 'Gather', 'Ripe', 'Struck', 'StoodDown'}


def class_body(text, name):
    start = re.search(r'class\s+' + name + r'\b', text).start()
    depth, i = 0, text.index('{', start)
    for j in range(i, len(text)):
        depth += {'{': 1, '}': -1}.get(text[j], 0)
        if depth == 0:
            return text[i:j + 1]
    raise AssertionError(f'{name} has no end')


def enum_members(text, name):
    m = re.search(r'enum\s+' + name + r'\s*\{(.*?)\}', text, re.S)
    assert m, f'no enum {name}'
    body = re.sub(r'///[^\n]*', '', m.group(1))
    return {each.strip() for each in body.split(',') if each.strip()}


class AttackPlanSaveKeys(unittest.TestCase):
    def setUp(self):
        self.plans = PLANS.read_text(encoding='utf-8')
        self.store = STORE.read_text(encoding='utf-8')
        self.rule = RULE.read_text(encoding='utf-8')

    def test_the_class_a_save_names_is_still_there(self):
        self.assertRegex(self.plans, r'(?m)^namespace\s+Phobos\.Framework\.Operations\s*;')
        self.assertRegex(self.plans, r'public sealed class PhobosAttackPlan\s*:\s*IExposable')

    def test_the_store_saves_exactly_its_keys(self):
        self.assertEqual(STORE_KEYS, set(LOOK.findall(class_body(self.store, 'GameComponent_PhobosOperations'))))

    def test_a_plan_saves_exactly_its_keys(self):
        self.assertEqual(PLAN_KEYS, set(LOOK.findall(class_body(self.plans, 'PhobosAttackPlan'))))

    def test_a_motor_pool_saves_exactly_its_keys(self):
        pools = POOLS.read_text(encoding='utf-8')
        self.assertRegex(pools, r'(?m)^namespace\s+Phobos\.Framework\.WorldMap\s*;')
        self.assertRegex(pools, r'public sealed class PhobosMotorPool\s*:\s*IExposable')
        self.assertEqual(POOL_KEYS, set(LOOK.findall(class_body(pools, 'PhobosMotorPool'))))

    def test_a_held_raid_saves_exactly_its_keys(self):
        holds = HOLDS.read_text(encoding='utf-8')
        self.assertRegex(holds, r'public sealed class PhobosHeldRaid\s*:\s*IExposable')
        self.assertEqual(HELD_KEYS, set(LOOK.findall(class_body(holds, 'PhobosHeldRaid'))))

    def test_the_road_a_save_names_is_still_there(self):
        columns = COLUMNS.read_text(encoding='utf-8')
        self.assertRegex(columns, r'(?m)^namespace\s+Phobos\.Framework\.WorldMap\s*;')
        self.assertRegex(columns, r'public sealed class WorldObject_PhobosRaidColumn\s*:\s*WorldObject_PhobosRoadTraveller')
        self.assertEqual(FIGHT_KEYS, set(LOOK.findall(class_body(columns, 'WorldObject_PhobosColumnFight'))))

    def test_every_stage_a_save_holds_is_still_a_stage(self):
        self.assertTrue(STAGES <= enum_members(self.rule, 'PlanStage'))

    def test_the_fixture_holds_only_what_the_code_reads(self):
        root = ET.parse(FIXTURE).getroot()
        self.assertEqual(STORE_KEYS - {'PhobosOperations_Accounts'}, {child.tag for child in root} - {'PhobosOperations_Accounts'})
        plans = list(root.find('PhobosOperations_Plans'))
        self.assertTrue(plans, 'the fixture has no plans')
        for plan in plans:
            self.assertTrue({child.tag for child in plan} <= PLAN_KEYS)
            self.assertIn(plan.findtext('PhobosPlanStage') or 'Look', STAGES)
            stages = plan.find('PhobosPlanStages')
            for stage in stages if stages is not None else []:
                self.assertIn(stage.text, STAGES)
        for pool in root.find('PhobosOperations_MotorPools'):
            self.assertTrue({child.tag for child in pool} <= POOL_KEYS)


if __name__ == '__main__':
    unittest.main()
