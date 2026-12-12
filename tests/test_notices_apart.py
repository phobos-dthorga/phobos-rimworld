"""The notice layer sits under the mail, never on it (docs/development/notices.md, NT1; the owner's card of 13 Dec 2026, "a layer under the mail").

``src/PhobosFramework/Notices`` is the layer: every system of ours sends its notices there, and the mail keeps them by setting itself as the
layer's keeper (``Phobos.Framework.Mail.MailNotices``). So the layer may use the game and the Framework's game-free rules, and nothing of the mail
or the radio: the computers kit, which may not use the mail, can send notices all the same.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
LAYER = ROOT / 'src' / 'PhobosFramework' / 'Notices'
FORBIDDEN = re.compile(r'\bPhobos\.(Framework\.Mail|Radio)\b|\bPhobosMail\b|\bPhobosMessage\b|\bMailSender\b')


class NoticesApart(unittest.TestCase):
    def test_the_layer_uses_nothing_of_the_mail_or_the_radio(self):
        files = sorted(LAYER.glob('*.cs'))
        self.assertTrue(files)
        problems = []
        for path in files:
            text = path.read_text(encoding='utf-8')
            self.assertTrue(re.search(r'^namespace\s+Phobos\.Framework\.Notices\s*;', text, re.M), f'{path.name} is not in the layer\'s namespace')
            code = re.sub(r'//[^\n]*', '', text)
            problems += [f'{path.name}: {match.group(0)}' for match in FORBIDDEN.finditer(code)]
        self.assertEqual([], problems)


if __name__ == '__main__':
    unittest.main()
