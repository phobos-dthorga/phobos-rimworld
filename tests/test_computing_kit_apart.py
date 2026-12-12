"""The computers kit stays apart from the radio and from the rest of D'thorga Framework (CK36 in docs/development/computers-kit.md).

The owner's card of 10 Dec 2026: the kit goes in D'thorga Framework, usable without the radio, and our own machines ship in the Radio
Framework. The kit lives in ``src/PhobosFramework/Computing`` and the namespace ``Phobos.Framework.Computing``. It may use the game, the
Framework's game-free rules (``Phobos.Framework.Rules``, where heat for any machine lives), the UI kit (``Phobos.Framework.Kit``), the log,
and the shared machine model it runs on (``Phobos.Framework.Machines``, with the model's core types still in ``Phobos.VehicleSystems``: the
owner's rule of 12 Dec 2026, "MUST make use of the unified, one systems model"), the Framework's seen-in-play notes and timing
(``Phobos.Framework.Debug`` and ``Seen``, from Framework 0.637.0: every feature with a test row notes itself, src/AGENTS.md), the
notice layer (``Phobos.Framework.Notices``, from Framework 0.646.0: the owner's card of 13 Dec 2026, one notice layer for all), and **nothing of the radio**: the radio's parts (wireless by its link budget, the way out, noise) reach the kit through its registers. Its
game-free rules (``Computing/Rules``) use nothing of the game either, since the rule tests compile them with no RimWorld. The readers are the
satellite kit's (``test_space_kit_apart``).
"""
import re
import unittest
from pathlib import Path

from test_space_kit_apart import GAME
from test_ui_kit_apart import QUALIFIED, USING, root_namespace_types, strip_comments_and_strings

ROOT = Path(__file__).resolve().parents[1]
KIT = ROOT / 'src' / 'PhobosFramework' / 'Computing'
RULES = KIT / 'Rules'
ALLOWED = ('Phobos.Framework.Computing', 'Phobos.Framework.Rules', 'Phobos.Framework.Kit', 'Phobos.Framework.Logging', 'Phobos.Logging',
           'Phobos.Framework.Machines', 'Phobos.VehicleSystems', 'Phobos.Framework.Debug', 'Phobos.Framework.Notices')
# Of the Framework's root namespace, only the seen-in-play notes.
ALLOWED_ROOT_TYPES = {'Seen'}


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


class ComputingKitApart(unittest.TestCase):
    def test_the_kit_uses_nothing_of_the_radio_or_the_rest_of_the_framework(self):
        forbidden = root_namespace_types() - ALLOWED_ROOT_TYPES
        problems = []
        for path in sorted(KIT.rglob('*.cs')):
            text = path.read_text(encoding='utf-8')
            self.assertTrue(re.search(r'^namespace\s+Phobos\.Framework\.Computing\s*;', text, re.M),
                            f'{path.name} is in the kit folder but not its namespace')
            game_free = RULES in path.parents
            problems += [f'{path.relative_to(ROOT).as_posix()}: {offence}' for offence in offences(text, forbidden, game_free)]
        self.assertEqual([], problems, 'The computers kit may use only the game, the game-free rules, the UI kit and the log:\n'
                         + '\n'.join(problems))

    def test_the_kit_has_its_rules(self):
        self.assertTrue(any(RULES.glob('*.cs')))
        self.assertTrue(any(KIT.glob('*.cs')))

    def test_the_check_sees_the_radio_and_the_space_kit(self):
        self.assertEqual(['using Phobos.Radio.Physics'], offences('using Phobos.Radio.Physics;\nclass A {}', set()))
        self.assertEqual(['using Phobos.Framework.Space'], offences('using Phobos.Framework.Space;\nclass A {}', set()))
        self.assertEqual(['Phobos.Radio.Services.DataLinks.Speed'], offences('var s = Phobos.Radio.Services.DataLinks.Speed;', set()))

    def test_the_check_sees_the_game_in_a_game_free_rule(self):
        self.assertEqual(['using Verse'], offences('using Verse;\nclass A {}', set(), game_free=True))
        self.assertEqual([], offences('using Verse;\nclass A {}', set()))

    def test_the_check_allows_what_the_kit_may_use(self):
        sample = 'using Phobos.Framework.Rules;\nusing Phobos.Framework.Kit;\nvar f = Phobos.Framework.Rules.MachineHeatFigures.Computers;'
        self.assertEqual([], offences(sample, {'FrameworkMod'}))


if __name__ == '__main__':
    unittest.main()
