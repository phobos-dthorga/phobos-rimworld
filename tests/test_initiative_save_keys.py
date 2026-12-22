"""What the initiative kit saves loads as before (world industry slice 3, piece 2: docs/development/world-industry-slice-3.md, "Saves and removal").

Framework 0.820.0 saves the ledger, GameComponent_PhobosInitiatives: one book an actor, each with its work afoot. Saves name the classes and
keys, so none may ever be renamed. This test reads the C# as text and holds:

- the classes a save names are still declared, by those names, in that namespace;
- the ledger, a book and a piece of work each save exactly their keys, every one prefixed Phobos;
- no field of a choice's Def names an incident, a raid or a threat (IN6: a choice is an actor's own work, never a call on the storyteller).
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
FOLDER = ROOT / 'src' / 'PhobosFramework' / 'Initiatives'
LEDGER = FOLDER / 'GameComponent_PhobosInitiatives.cs'
DEF = FOLDER / 'PhobosInitiativeDef.cs'
LOOK = re.compile(r'Scribe_\w+\.Look\(\s*ref\s+\w+\s*,\s*"(\w+)"')

# Framework 0.820.0, with PhobosInitiatives_Began and PhobosInitiativeSubject added in 0.860.0. Never to change.
LEDGER_KEYS = {'PhobosInitiatives_Books', 'PhobosInitiatives_Began'}
BOOK_KEYS = {'PhobosInitiativeActor', 'PhobosInitiativeWork', 'PhobosInitiativeLastStart', 'PhobosInitiativeLastChoice',
             'PhobosInitiativeLastReason', 'PhobosInitiativeLastEnded', 'PhobosInitiativeLastFinished', 'PhobosInitiativeWhyNotChoice',
             'PhobosInitiativeWhyNot', 'PhobosInitiativeShortBy', 'PhobosInitiativeWhyNotAt'}
WORK_KEYS = {'PhobosInitiativeChoice', 'PhobosInitiativeSubject', 'PhobosInitiativeStage', 'PhobosInitiativeSince', 'PhobosInitiativeLevel', 'PhobosInitiativeReason',
             'PhobosInitiativeStartedAt', 'PhobosInitiativeStages', 'PhobosInitiativeStageTicks'}
THREAT_WORDS = re.compile(r'raid|threat|incident|storyteller|attack|assault|siege', re.I)
FIELD = re.compile(r'(?m)^\s*public\s+(?!static|const|override|abstract|virtual|class|sealed|readonly\s+struct)[\w<>?,\[\] .]+?\s+(\w+)\s*(?:=|;)')


def class_body(text, name):
    start = re.search(r'class\s+' + name + r'\b', text).start()
    depth, i = 0, text.index('{', start)
    for j in range(i, len(text)):
        depth += {'{': 1, '}': -1}.get(text[j], 0)
        if depth == 0:
            return text[i:j + 1]
    raise AssertionError(f'{name} has no end')


def without_comments(text):
    return re.sub(r'//[^\n]*', '', text)


class InitiativeSaveKeys(unittest.TestCase):
    def setUp(self):
        self.ledger = LEDGER.read_text(encoding='utf-8')

    def test_the_classes_a_save_names_are_still_there(self):
        self.assertRegex(self.ledger, r'(?m)^namespace\s+Phobos\.Framework\.Initiatives\s*;')
        self.assertRegex(self.ledger, r'public sealed class GameComponent_PhobosInitiatives\s*:\s*GameComponent')
        self.assertRegex(self.ledger, r'public sealed class PhobosInitiativeBook\s*:\s*IExposable')
        self.assertRegex(self.ledger, r'public sealed class PhobosInitiativeWork\s*:\s*IExposable')

    def test_each_saves_exactly_its_keys(self):
        self.assertEqual(LEDGER_KEYS, set(LOOK.findall(class_body(self.ledger, 'GameComponent_PhobosInitiatives'))))
        self.assertEqual(BOOK_KEYS, set(LOOK.findall(class_body(self.ledger, 'PhobosInitiativeBook'))))
        self.assertEqual(WORK_KEYS, set(LOOK.findall(class_body(self.ledger, 'PhobosInitiativeWork'))))

    def test_every_key_is_ours(self):
        for key in LEDGER_KEYS | BOOK_KEYS | WORK_KEYS:
            self.assertTrue(key.startswith('Phobos'), key)

    def test_no_field_of_a_choice_names_a_threat(self):
        text = DEF.read_text(encoding='utf-8')
        fields = []
        for name in ('PhobosInitiativeDef', 'PhobosInitiativeStage'):
            fields += FIELD.findall(without_comments(class_body(text, name)))
        self.assertIn('workerClass', fields, 'the field reader found nothing: fix the test')
        for field in fields:
            self.assertIsNone(THREAT_WORDS.search(field), f'{field}: a choice may never name a raid or a threat (IN6)')


if __name__ == '__main__':
    unittest.main()
