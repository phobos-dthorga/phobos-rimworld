"""The "seen in play" notes and the map that ties them to test rows agree (Framework 0.118.0; owner, 17 Nov 2026).

The game writes a note the first time a feature is seen working (``Seen.Note("key", ...)`` in our C#, with the setting on), and
``config/test-evidence.json`` says which rows of ``docs/development/in-game-test-pass.md`` each key stands for. A key in the map that
no code notes would never flag its row; a note no row names would be lost. This reads our C# as text, so a key built at run time is
listed under the map's ``prefixes`` instead.

Since the seen-in-play checks (18 Nov 2026, docs/development/seen-in-play-checks.md) the map may split a row into parts, narrow its
evidence and set rules on the order of notes; it is read through phobos-modkit's test-pass, which refuses a badly written map. A key
with nothing narrowing it that stands for more than one row must be listed under ``shared`` with why (E4): a generic note standing for
two claims is how rows 121 and 124 were once flagged on nothing.

Since kit 1.129.0 (26 Nov 2026, test automation round two) a save check's ``note`` in ``config/checks.json`` writes notes too, one
per thing per save, under a ``check.`` key: those keys count as noted, and each must stand for a row.

It reads through phobos-modkit's tree (kit 1.235.0), so the commit guard can run it again on what is staged ("atCommit" on the
python tests step): a key mapped here and noted only in C# nobody committed, or the other way round, held on the PC and failed on
CI (docs/development/gate-improvements.md, item 3). The two checks that go through other kit readers (products, repeated rows) still
read the working tree.
"""
import json
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'scripts'))
import _modkit  # noqa: E402  (the shared tools' import path)

_modkit.ensure()
from phobos_modkit import products, testpass, testpass_accept  # noqa: E402
from phobos_modkit.gate import tree  # noqa: E402

FILES = tree.at(ROOT)

NOTE = re.compile(r'\bSeen\.(?:Note|Result)\(\s*"([^"]+)"')
ROW = re.compile(r'^\| (\w+) \|', re.M)


def read(name):
    return FILES.read_text(name, 'utf-8-sig')


def code(pattern):
    names = FILES.glob(pattern)
    if hasattr(FILES, 'prefetch'):
        FILES.prefetch(names)
    return [read(name) for name in names]


def noted_keys():
    keys = set()
    for text in code('src/**/*.cs'):
        keys.update(NOTE.findall(text))
    return keys


def arguments(text, at):
    """The arguments of the call whose first one starts at <at>, split at its own commas."""
    found, depth, start, quoted = [], 0, at, False
    for i in range(at, len(text)):
        c = text[i]
        if c == '"' and text[i - 1] != '\\':
            quoted = not quoted
        if quoted:
            continue
        if c in '([{':
            depth += 1
        elif c in ')]}' and depth:
            depth -= 1
        elif c == ')' or c == ',' and not depth:
            found.append(text[start:i].strip())
            start = i + 1
            if c == ')':
                return found
    return found


def keys_named_first():
    """The keys whose every note is given the thing it was seen on and what was seen, so its detail reads "thing: what" (SeenNotes.Detail)."""
    first = {}
    for text in code('src/**/*.cs'):
        for call in NOTE.finditer(text):
            given = [a for a in arguments(text, call.end()) if a]
            if 'Result' in call[0]:
                given = given[1:]
            on = next((a[3:].strip() for a in given if a.startswith('on:')), given[0] if given and not re.match(r'\w+:(?!:)', given[0]) else 'null')
            what = next((a[5:].strip() for a in given if a.startswith('what:')), given[1] if len(given) > 1 and not re.match(r'\w+:(?!:)', given[1]) else 'null')
            first[call[1]] = first.get(call[1], True) and 'null' not in (on, what)
    return {key for key, always in first.items() if always}


def check_note_keys():
    """The keys the save checks' notes write (kit 1.129.0); a key with a {placeholder} counts up to it, as a prefix."""
    checks = json.loads(read('config/checks.json'))['checks']
    return {c['note']['key'].split('{')[0] for c in checks if c.get('note')}


class TestEvidenceMapTests(unittest.TestCase):
    def setUp(self):
        self.map = json.loads(read('config/test-evidence.json'))
        self.mapped = testpass.mapped_keys(self.map)
        self.prefixes = tuple(self.map.get('prefixes', {}))
        self.noted = noted_keys()
        self.checked = check_note_keys()

    def test_every_mapped_key_is_noted_somewhere(self):
        missing = sorted(k for k in self.mapped if k not in self.noted and not any(k.startswith(p) for p in self.prefixes)
                         and not any(k.startswith(c) for c in self.checked))
        self.assertEqual([], missing, 'keys in config/test-evidence.json that no Seen.Note or save check note writes')

    def test_every_save_check_note_has_a_row(self):
        unmapped = sorted(c for c in self.checked if not any(k.startswith(c) for k in self.mapped))
        self.assertEqual([], unmapped, 'save check note keys (config/checks.json) that no row of config/test-evidence.json names')

    def test_every_noted_key_has_a_row(self):
        unmapped = sorted(k for k in self.noted if k not in self.mapped and k not in self.prefixes)
        self.assertEqual([], unmapped, 'Seen.Note keys that no row of config/test-evidence.json names')

    def test_every_prefix_is_used_by_a_row(self):
        for prefix in self.prefixes:
            self.assertTrue(any(k.startswith(prefix) for k in self.mapped), prefix)

    def test_every_row_exists_in_the_test_pass(self):
        rows = set(ROW.findall(read('docs/development/in-game-test-pass.md')))
        named = list(self.map['rows']) + [r['row'] for r in self.map.get('order', []) if r.get('row')]
        self.assertEqual([], sorted(r for r in named if r not in rows), 'rows the test pass does not have')

    def test_a_generic_key_stands_for_one_row_unless_shared_on_purpose(self):
        self.assertEqual([], testpass.map_problems(self.map))

    def test_every_shared_key_is_still_shared(self):
        rows_of = {}
        for row, parts in testpass.parse_mapping(self.map).items():
            for part in parts:
                for item in part.items:
                    if not item.narrowed:
                        rows_of.setdefault(item.key, set()).add(row)
        stale = sorted(k for k in self.map.get('shared', {}) if len(rows_of.get(k, ())) < 2)
        self.assertEqual([], stale, 'keys listed under "shared" that no longer stand for more than one row')

    def test_every_mod_that_writes_notes_has_its_name_in_the_rows(self):
        # Each Seen.cs names its mod where it makes its SeenNotes (Framework 0.475.0): new("Name", ...) or ForAssembly("Name", ...).
        mods = set(re.findall(r'SeenNotes Notes = (?:[\w.]*ForAssembly|new)\("([^"]+)"', ''.join(code('src/**/Seen.cs'))))
        self.assertTrue(mods)
        self.assertEqual([], sorted(mods - set(products.row_names(products.load(ROOT)))),
                         'mods with no inRows in config/products.json: a sighting from before their row changed would not be told apart')

    def test_a_sampled_key_expects_no_figures_and_stands_in_no_order_rule(self):
        """SP19 (Framework 0.863.0): a session notes only the first ten things of a sampled key, so the one left out must never be the
        fault. A figure that must hold every time ("must") counts here beside "expect"."""
        source = read('src/PhobosFramework/Rules/SeenSampleRule.cs')
        sampled = set(re.findall(r'^\s+"([^"]+)",$', source, re.MULTILINE))
        self.assertTrue(sampled)
        figures = {item.key for parts in testpass.parse_mapping(self.map).values() for part in parts for item in part.items if item.expect or item.must}
        ordered = {item.key for rule in testpass.parse_order(self.map) for item in (rule.first, rule.then)}
        self.assertEqual(set(), sampled & (figures | ordered), 'take these off SeenSampleRule.Keys: a note left out could be the fault')
        self.assertEqual(set(), sampled - self.mapped, 'sampled keys no row of config/test-evidence.json names')

    # A sampled key that a row picks by its detail, known and waiting for the owner's answer: the key and the row, and its card in
    # config/decisions.json. Take the line out in the change that acts on the card. None waits now: row 931's radar has a note of its
    # own (radio.radar-noise, Radio 0.580.1).
    SAMPLED_BY_DETAIL: dict = {}

    def test_a_sampled_key_is_not_picked_by_its_detail(self):
        """Framework 0.959.0 (found on 28 Dec 2026): a session notes the first ten things of a sampled key's case, whichever the code
        reaches first, so the one thing a row waits for by the words of its detail may never be among them. Row 931 lost its radar
        that way when radio.machine-noise was sampled on 23 Dec 2026: one machine in about 950."""
        source = read('src/PhobosFramework/Rules/SeenSampleRule.cs')
        sampled = set(re.findall(r'^\s+"([^"]+)",$', source, re.MULTILINE))
        picked = {(item.key, row) for row, parts in testpass.parse_mapping(self.map).items() for part in parts for item in part.items
                  if item.key in sampled and item.detail is not None}
        self.assertEqual(set(), picked - set(self.SAMPLED_BY_DETAIL),
                         'take these off SeenSampleRule.Keys, or give the row a note of its own: its thing may never be among the ten')
        self.assertEqual(set(), set(self.SAMPLED_BY_DETAIL) - picked, 'no longer so: take these out of SAMPLED_BY_DETAIL')
        cards = {card.get('id') for card in json.loads(read('config/decisions.json')).get('decisions', [])}
        self.assertEqual(set(), set(self.SAMPLED_BY_DETAIL.values()) - cards,
                         'a known one whose card is gone from config/decisions.json: act on the answer, then take it out here')

    def test_a_detail_allows_for_the_things_name_before_it(self):
        """Seen.Note writes "thing: what" when it is given both, so a detail asking for the bare "what" fits no note, ever, and says
        nothing (29 Dec 2026: 55 rows, one with 767 notes waiting). A Def's name is never a thing's label, and words with neither a wildcard
        nor a ": " are the whole detail. The report names the rest once a note comes (phobos-modkit's test-pass)."""
        first = keys_named_first()
        self.assertIn('framework.pipe-fed', first)
        self.assertNotIn('health.fallout-laid', first, 'noted with no thing, so nothing stands before its detail')
        bare = sorted({f'{row}: {item.key} "{item.detail}"' for row, parts in testpass.parse_mapping(self.map).items() for part in parts
                       for item in part.items if item.key in first and item.detail is not None and not item.detail.startswith('*')
                       and ': ' not in item.detail and ('_' in item.detail or '*' not in item.detail)})
        self.assertEqual([], bare, 'ask for "*: WORDS": the note puts the name of the thing it was seen on first')

    def test_a_new_row_comes_with_its_claims(self):
        """docs/development/accepting-tests.md, TA8: from the map's claimsFrom on, each thing a row says passes is a part, with what settles it."""
        self.assertIsInstance(self.map.get('claimsFrom'), int)
        rows = testpass.parse_rows(read('docs/development/in-game-test-pass.md'))
        self.assertEqual([], testpass_accept.new_row_problems(self.map, rows))
        self.assertEqual(['31a', 'P1', 'P2', 'P3', 'P4'], sorted({r.id for r in rows if not r.id.isdigit()}), 'only these old rows have no plain number: give a new one the next number')

    def test_the_games_notes_about_itself_are_named_as_it_writes_them(self):
        source = read('src/PhobosFramework/Debug/OwnErrors.cs')
        self.assertEqual({'errors': re.search(r'ErrorKey = "([^"]+)"', source)[1], 'sessions': re.search(r'SessionKey = "([^"]+)"', source)[1]},
                         testpass_accept.parse_watch(self.map))

    def test_no_two_rows_share_a_number(self):
        rows = testpass.parse_rows(read('docs/development/in-game-test-pass.md'))
        self.assertEqual([], testpass.row_problems(rows))

    def test_the_map_names_each_row_once(self):
        self.assertEqual([], testpass.repeated_evidence(ROOT))

    def test_no_part_is_named_like_a_row(self):
        """A row written inside the row above's parts still parses, and is read as a part of it (rows 2181-2182 inside 2180, 10 Dec 2026)."""
        misplaced = [f'{row}: part "{name}"' for row, entry in self.map['rows'].items() if isinstance(entry, dict)
                     for name in entry.get('parts', {}) if re.fullmatch(r'\d+', name)]
        self.assertEqual([], misplaced, 'a row number inside another row\'s parts: close that row\'s "parts" before it')


if __name__ == '__main__':
    unittest.main()
