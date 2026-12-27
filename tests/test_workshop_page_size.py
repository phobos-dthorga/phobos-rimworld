"""Every mod's Workshop page fits its size budget as an upload sends it (workshop/README.md, the page rules).

A page is measured with its pictures' addresses at the version's tag, so raising a version makes it a little longer, and Framework's
and Patches' pages once went over unseen until the owner came to upload them (27 Dec 2026), holding back every mod that needs them.
The kit's own page check is asked, so the budget and the measuring stay in one place.
"""
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
KIT = ROOT / 'external' / 'phobos-modkit' / 'python'
if str(KIT) not in sys.path:
    sys.path.insert(0, str(KIT))

from phobos_modkit.games import publish_adapters  # noqa: E402
from phobos_modkit.steam.publish import notes  # noqa: E402
from phobos_modkit.steam.publish.project import Project  # noqa: E402


class PageSize(unittest.TestCase):
    def test_every_page_passes_the_uploads_own_check(self):
        project = Project.load(ROOT, publish_adapters())
        self.assertTrue(project.mods)
        for mod in sorted(project.mods):
            with self.subTest(mod):
                info = project.info(mod)
                page = project.path('page', mod).read_text(encoding='utf-8-sig')
                self.assertEqual(notes.page_problems(project, mod, info.title, info.version, page), [])


if __name__ == '__main__':
    unittest.main()
