"""What the first half of slice 2 of factions that plan their attacks saves loads as before (docs/development/faction-attacks.md, the record's
seventh test: "what is saved here must never need changing later"; docs/development/faction-attacks-slice-2-handoff.md).

Framework 0.701.0 saves the wrongs the colony did to other factions (FA12, FA15; the owner's card "A ledger of their own") on the wars' store,
GameComponent_PhobosWars, and a short account of each raid from a town (FA82) on the operations' store, GameComponent_PhobosOperations, with
room from the first for a plan, its stages and a commander. Saves name the classes, keys and kinds, so none may ever be renamed. This test reads the C# as text and holds, against a
synthetic save (tests/fixtures/attack-reasons-save/wars.xml and operations.xml):

- each class a save names is still declared, by that name, in that namespace;
- each store saves its list under the key saves hold, and each wrong and each account saves exactly its keys;
- every kind a save can hold is still a member of its enum, by name;
- every key and kind in the fixture is one the code reads.
"""
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
WARS = ROOT / 'src' / 'PhobosFramework.World' / 'WorldMap' / 'WorldWars.cs'
ACCOUNTS = ROOT / 'src' / 'PhobosFramework.World' / 'Operations' / 'RaidAccounts.cs'
FIXTURE = ROOT / 'tests' / 'fixtures' / 'attack-reasons-save' / 'wars.xml'
ACCOUNTS_FIXTURE = ROOT / 'tests' / 'fixtures' / 'attack-reasons-save' / 'operations.xml'
LOOK = re.compile(r'Scribe_\w+\.Look\(\s*ref\s+\w+\s*,\s*"(\w+)"')

# Framework 0.701.0. Never to change.
LEDGER_KEY = 'PhobosWars_ColonyWrongs'
COLONY_WRONG_KEYS = {'faction', 'kind', 'tick', 'tile'}
# Added since, each with a default, so a save from before loads as it did. Framework 0.973.0: the place's name, for a strike.
COLONY_WRONG_KEYS_ADDED = {'about'}
COLONY_WRONG_KINDS = {'PartyAttacked', 'ShipBoarded', 'ShotDown', 'TownAttacked'}
ACCOUNTS_KEY = 'PhobosOperations_Accounts'
ACCOUNT_KEYS = {'faction', 'town', 'townName', 'reason', 'cause', 'begun', 'ended', 'end', 'map', 'lords', 'plan', 'stages', 'stageTicks',
                'commander',
                # Framework 0.709.0 (FA82's "what the colony saw"). Never to change.
                'PhobosKnewWhat', 'PhobosKnewWays', 'PhobosKnewSince'}
RAID_ENDS = {'UnderWay', 'BeatenOff', 'Left', 'Unknown'}


def class_body(text, name):
    start = text.index(f'class {name}')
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


class AttackReasonSaveKeys(unittest.TestCase):
    def setUp(self):
        self.wars = WARS.read_text(encoding='utf-8')
        self.accounts = ACCOUNTS.read_text(encoding='utf-8')

    def test_the_classes_a_save_names_are_still_there(self):
        self.assertRegex(self.wars, r'(?m)^namespace\s+Phobos\.Framework\.WorldMap\s*;')
        self.assertRegex(self.wars, r'public sealed class PhobosColonyWrong\s*:\s*IExposable')
        self.assertRegex(self.wars, r'public sealed partial class GameComponent_PhobosWars\b')
        self.assertRegex(self.accounts, r'(?m)^namespace\s+Phobos\.Framework\.Operations\s*;')
        self.assertRegex(self.accounts, r'public sealed class PhobosRaidAccount\s*:\s*IExposable')
        self.assertRegex(self.accounts, r'public sealed class GameComponent_PhobosOperations\s*:\s*GameComponent')

    def test_the_store_saves_the_ledger_under_its_key(self):
        store = class_body(self.wars, 'GameComponent_PhobosWars')
        self.assertIn(LEDGER_KEY, LOOK.findall(store))
        # Framework 0.710.0 adds the plans beside the accounts (tests/test_attack_plan_save_keys.py pins them).
        self.assertIn(ACCOUNTS_KEY, set(LOOK.findall(class_body(self.accounts, 'GameComponent_PhobosOperations'))))

    def test_a_wrong_saves_exactly_its_keys(self):
        self.assertEqual(COLONY_WRONG_KEYS | COLONY_WRONG_KEYS_ADDED, set(LOOK.findall(class_body(self.wars, 'PhobosColonyWrong'))))
        self.assertEqual(ACCOUNT_KEYS, set(LOOK.findall(class_body(self.accounts, 'PhobosRaidAccount'))))

    def test_every_kind_a_save_holds_is_still_a_kind(self):
        self.assertTrue(COLONY_WRONG_KINDS <= enum_members(self.wars, 'PhobosColonyWrongKind'))
        self.assertTrue(RAID_ENDS <= enum_members(self.accounts, 'PhobosRaidEnd'))

    def test_the_fixture_holds_only_what_the_code_reads(self):
        root = ET.parse(FIXTURE).getroot()
        ledger = root.find(LEDGER_KEY)
        self.assertIsNotNone(ledger, 'the fixture has no ledger')
        wrongs = list(ledger)
        self.assertTrue(wrongs, 'the fixture ledger is empty')
        for wrong in wrongs:
            self.assertEqual(COLONY_WRONG_KEYS, {child.tag for child in wrong})
            self.assertIn(wrong.findtext('kind'), COLONY_WRONG_KINDS)
        accounts = ET.parse(ACCOUNTS_FIXTURE).getroot().find(ACCOUNTS_KEY)
        self.assertIsNotNone(accounts, 'the fixture has no accounts')
        self.assertTrue(list(accounts), 'the fixture accounts are empty')
        for account in accounts:
            self.assertTrue({child.tag for child in account} <= ACCOUNT_KEYS)
            self.assertIn(account.findtext('end') or 'UnderWay', RAID_ENDS)


if __name__ == '__main__':
    unittest.main()
