"""The D'thorga UI kit stays apart from the rest of D'thorga Framework, so it can be lifted into a mod of its own in one move.

The owner's card of 6 Dec 2026 ("in the Framework, kept separable"; docs/development/ui-kit-2026-12-06.md): the kit lives in
``src/PhobosFramework/Kit`` and the namespace ``Phobos.Framework.Kit``, and uses nothing else of the Framework but two small pieces a
lifted kit would carry with it: the game-free rules (``Phobos.Framework.Rules``, for the screen guard's fault latch) and the log
(``Phobos.Framework.Logging``). This test reads the kit's C# as text and refuses:

- a ``using`` of any other namespace of ours;
- a name written out in full from another namespace of ours (``Phobos.Framework.Interface.X``);
- a type from the Framework's own root namespace, which the kit's code could reach without any ``using`` because the kit's namespace sits
  inside it (``FrameworkMod``, ``Seen``).
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
KIT = ROOT / 'src' / 'PhobosFramework' / 'Kit'
FRAMEWORK = ROOT / 'src' / 'PhobosFramework'
ALLOWED = ('Phobos.Framework.Kit', 'Phobos.Framework.Rules', 'Phobos.Framework.Logging', 'Phobos.Logging')
USING = re.compile(r'^\s*using\s+(?:static\s+)?([\w.]+)\s*;', re.M)
QUALIFIED = re.compile(r'\bPhobos\.[\w.]+')
TYPE = re.compile(r'\b(?:class|struct|interface|enum|record)\s+(\w+)')


def strip_comments_and_strings(text):
    text = re.sub(r'/\*.*?\*/', '', text, flags=re.S)
    text = re.sub(r'//[^\n]*', '', text)
    return re.sub(r'"(?:\\.|[^"\\])*"', '""', text)


def allowed(name):
    return any(name == root or name.startswith(root + '.') for root in ALLOWED)


def root_namespace_types():
    """The types declared in the Framework's own root namespace, Phobos.Framework."""
    names = set()
    for path in FRAMEWORK.rglob('*.cs'):
        relative = path.relative_to(ROOT).as_posix()
        if '/obj/' in relative or '/bin/' in relative:
            continue
        text = path.read_text(encoding='utf-8')
        if re.search(r'^namespace\s+Phobos\.Framework\s*[;{]', text, re.M):
            names.update(TYPE.findall(strip_comments_and_strings(text)))
    return names


def offences(text, forbidden_types):
    code = strip_comments_and_strings(text)
    found = [f'using {name}' for name in USING.findall(code) if name.startswith('Phobos') and not allowed(name)]
    body = USING.sub('', code)
    found += [name for name in QUALIFIED.findall(body) if not allowed(name.rsplit('.', 1)[0]) and not allowed(name)]
    found += [name for name in sorted(forbidden_types) if re.search(r'\b' + re.escape(name) + r'\b', code)]
    return found


class UiKitApart(unittest.TestCase):
    def test_the_kit_uses_nothing_else_of_the_framework(self):
        forbidden = root_namespace_types()
        problems = []
        for path in sorted(KIT.rglob('*.cs')):
            text = path.read_text(encoding='utf-8')
            self.assertTrue(re.search(r'^namespace\s+Phobos\.Framework\.Kit\s*;', text, re.M), f'{path.name} is in the kit folder but not its namespace')
            problems += [f'{path.relative_to(ROOT).as_posix()}: {offence}' for offence in offences(text, forbidden)]
        self.assertEqual([], problems, 'The UI kit may use only the game, the game-free rules and the log:\n' + '\n'.join(problems))

    def test_the_kit_folder_has_code(self):
        self.assertTrue(any(KIT.glob('*.cs')))

    def test_the_check_sees_a_using_of_another_part(self):
        self.assertEqual(['using Phobos.Framework.Interface'], offences('using Phobos.Framework.Interface;\nclass A {}', set()))

    def test_the_check_sees_a_root_type_reached_without_a_using(self):
        self.assertEqual(['FrameworkMod'], offences('bool on = FrameworkMod.Settings.markWhatIsNew;', {'FrameworkMod'}))

    def test_the_check_allows_the_rules_and_the_log(self):
        sample = 'using Phobos.Framework.Rules;\nstatic readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("x");'
        self.assertEqual([], offences(sample, {'FrameworkMod'}))

    def test_a_comment_or_string_is_not_an_offence(self):
        self.assertEqual([], offences('// FrameworkMod and Phobos.Framework.Interface\nstring s = "Seen";', {'FrameworkMod', 'Seen'}))


if __name__ == '__main__':
    unittest.main()
