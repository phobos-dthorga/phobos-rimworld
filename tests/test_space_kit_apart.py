"""The satellite kit stays apart from the radio and from the rest of D'thorga Framework (SK4 in docs/development/satellite-kit.md).

The owner's card of 10 Dec 2026: the orbit core goes in D'thorga Framework, as a kit folder like the UI kit, and the Radio keeps what is radio.
The kit lives in ``src/PhobosFramework/Space`` and the namespace ``Phobos.Framework.Space``. It may use the game, the Framework's game-free rules
(``Phobos.Framework.Rules``, where the vector it shares with the galaxy rules lives), the world helpers (``Phobos.Framework.WorldMap``), the kept
answers (``Phobos.Framework.Persistence``, for its cache of passes), the UI kit (``Phobos.Framework.Kit``, which itself stands apart: the planner's
globe is drawn on it since SK10), the launch kit (``Phobos.Framework.Launch``, since Framework 0.636.0: a launcher names the look its rocket rises
with, LK10 in docs/development/launch-kit.md) and the log, and **nothing of the radio**. Its game-free rules
(``Space/Rules``) use nothing of the game either, since the rule tests compile them with no RimWorld. This test reads the kit's C# as text,
with the UI kit's test's readers, and refuses:

- a ``using`` of any other namespace of ours, the radio's above all;
- a name written out in full from another namespace of ours (``Phobos.Radio.Services.X``);
- a type from the Framework's own root namespace, reachable without a ``using`` (``FrameworkMod``, ``Seen``);
- in the game-free rules, a ``using`` of the game (``Verse``, ``RimWorld``, ``UnityEngine``).
"""
import re
import unittest
from pathlib import Path

from test_ui_kit_apart import QUALIFIED, USING, root_namespace_types, strip_comments_and_strings

ROOT = Path(__file__).resolve().parents[1]
KIT = ROOT / 'src' / 'PhobosFramework' / 'Space'
RULES = KIT / 'Rules'
ALLOWED = ('Phobos.Framework.Space', 'Phobos.Framework.Rules', 'Phobos.Framework.WorldMap', 'Phobos.Framework.Persistence',
           'Phobos.Framework.Kit', 'Phobos.Framework.Launch', 'Phobos.Framework.Logging', 'Phobos.Logging')
GAME = ('Verse', 'RimWorld', 'UnityEngine', 'HarmonyLib', 'LudeonTK')


def allowed(name):
    return any(name == root or name.startswith(root + '.') for root in ALLOWED)


def offences(text, forbidden_types, game_free=False):
    code = strip_comments_and_strings(text)
    usings = USING.findall(code)
    found = [f'using {name}' for name in usings if name.startswith('Phobos') and not allowed(name)]
    if game_free:
        found += [f'using {name}' for name in usings if name.split('.')[0] in GAME]
    body = USING.sub('', code)
    found += [name for name in QUALIFIED.findall(body) if not allowed(name.rsplit('.', 1)[0]) and not allowed(name)]
    found += [name for name in sorted(forbidden_types) if re.search(r'\b' + re.escape(name) + r'\b', code)]
    return found


class SpaceKitApart(unittest.TestCase):
    def test_the_kit_uses_nothing_of_the_radio_or_the_rest_of_the_framework(self):
        forbidden = root_namespace_types()
        problems = []
        for path in sorted(KIT.rglob('*.cs')):
            text = path.read_text(encoding='utf-8')
            self.assertTrue(re.search(r'^namespace\s+Phobos\.Framework\.Space\s*;', text, re.M), f'{path.name} is in the kit folder but not its namespace')
            game_free = RULES in path.parents
            problems += [f'{path.relative_to(ROOT).as_posix()}: {offence}' for offence in offences(text, forbidden, game_free)]
        self.assertEqual([], problems, 'The satellite kit may use only the game, the game-free rules, the world helpers, kept answers, the UI kit and the log:\n'
                         + '\n'.join(problems))

    def test_the_kit_has_its_rules_and_its_cache(self):
        self.assertTrue(any(RULES.glob('*.cs')))
        self.assertTrue(any(KIT.glob('*.cs')))

    def test_the_check_sees_the_radio(self):
        self.assertEqual(['using Phobos.Radio.Physics'], offences('using Phobos.Radio.Physics;\nclass A {}', set()))
        self.assertEqual(['Phobos.Radio.Services.Satellites.LapTicks'], offences('var s = Phobos.Radio.Services.Satellites.LapTicks;', set()))

    def test_the_check_sees_the_game_in_a_game_free_rule(self):
        self.assertEqual(['using Verse'], offences('using Verse;\nclass A {}', set(), game_free=True))
        self.assertEqual([], offences('using Verse;\nclass A {}', set()))

    def test_the_check_allows_what_the_kit_may_use(self):
        sample = ('using Phobos.Framework.Rules;\nusing Phobos.Framework.WorldMap;\nusing Phobos.Framework.Persistence;\n'
                  'static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("x");')
        self.assertEqual([], offences(sample, {'FrameworkMod'}))

    def test_a_comment_or_string_is_not_an_offence(self):
        self.assertEqual([], offences('// Phobos.Radio.Services and FrameworkMod\nstring s = "Seen";', {'FrameworkMod', 'Seen'}))


if __name__ == '__main__':
    unittest.main()
