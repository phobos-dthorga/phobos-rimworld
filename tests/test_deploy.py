"""Offline checks for scripts/deploy.py. Nothing here touches the RimWorld installation."""
import contextlib
import importlib.util
import json
import os
import sys
from pathlib import Path
import tempfile
import re
import unittest

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
# Nothing here reads the owner's own central settings file (D'thorga Companion's settings.json).
NO_CENTRAL = {'PHOBOS_SETTINGS': os.path.join(tempfile.gettempdir(), 'phobos-no-central-settings.json')}


# Nor does an install here reach the owner's history log: deploy writes "installed" there through the kit (19 Nov 2026, when two
# test installs did). The log and the central file point into a folder of this module's own while its tests run.
_SAVED = {}


def setUpModule():
    folder = tempfile.mkdtemp(prefix='phobos-deploy-tests-')
    for name, value in (('PHOBOS_HISTORY', os.path.join(folder, 'history')), ('PHOBOS_SETTINGS', os.path.join(folder, 'settings.json'))):
        _SAVED[name] = os.environ.get(name)
        os.environ[name] = value
    _SAVED['folder'] = folder


def tearDownModule():
    import shutil
    shutil.rmtree(_SAVED.pop('folder'), ignore_errors=True)
    for name, value in _SAVED.items():
        if value is None:
            os.environ.pop(name, None)
        else:
            os.environ[name] = value
    _SAVED.clear()


def load(relative, name):
    spec = importlib.util.spec_from_file_location(name, os.path.join(ROOT, relative))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


deploy = load('scripts/deploy.py', 'deploy')


def fake_repo(root):
    """A repository with one mod, including files that must not ship."""
    mod = Path(root) / 'mods' / 'Example'
    (mod / 'About').mkdir(parents=True)
    (mod / 'About' / 'About.xml').write_text('<ModMetaData />', encoding='utf-8')
    (mod / 'README.md').write_text('# Example\n', encoding='utf-8')
    (mod / '1.6' / 'Assemblies').mkdir(parents=True)
    (mod / '1.6' / 'Assemblies' / 'Example.dll').write_bytes(b'\0')
    (mod / '1.6' / 'Assemblies' / 'Example.pdb').write_bytes(b'\0')
    (mod / 'Common' / 'Defs').mkdir(parents=True)
    (mod / 'Common' / 'Defs' / 'Things.xml').write_text('<Defs />', encoding='utf-8')
    (mod / 'Common' / '__pycache__').mkdir()
    (mod / 'Common' / '__pycache__' / 'x.pyc').write_bytes(b'\0')
    return mod


class PackageTests(unittest.TestCase):
    def test_ships_everything_except_build_clutter(self):
        with tempfile.TemporaryDirectory() as root:
            fake_repo(root)
            files = deploy.package('Example', root)
        self.assertEqual(sorted(files), ['1.6/Assemblies/Example.dll', 'About/About.xml', 'Common/Defs/Things.xml', 'README.md'])

    def test_a_sync_conflict_copy_never_ships(self):
        with tempfile.TemporaryDirectory() as root:
            fake_repo(root)
            folder = Path(root) / 'mods' / 'Example' / '1.6' / 'Assemblies'
            (folder / 'Example_DiskStation_Nov-09-2352-2026_DownloadConflict_1.dll').write_bytes(b'old')
            said = []
            files = deploy.package('Example', root, log=said.append)
            self.assertFalse(any('Conflict' in name for name in files))
            self.assertEqual(1, len(said))

    def test_unknown_mod_is_an_error(self):
        with tempfile.TemporaryDirectory() as root:
            with self.assertRaises(FileNotFoundError):
                deploy.package('Missing', root)

    def test_the_real_mod_packages(self):
        files = deploy.package('PhobosRadioFramework')
        self.assertIn('About/About.xml', files)
        self.assertIn('LoadFolders.xml', files)


class AllModsTests(unittest.TestCase):
    def test_every_folder_with_an_about_file_counts(self):
        with tempfile.TemporaryDirectory() as root:
            fake_repo(root)
            (Path(root) / 'mods' / 'NotAMod').mkdir()
            (Path(root) / 'mods' / 'README.md').write_text('# Mods\n', encoding='utf-8')
            self.assertEqual(['Example'], deploy.all_mods(root))

    def test_the_real_repository_lists_every_mod(self):
        mods = deploy.all_mods()
        for expected in ('PhobosFramework', 'PhobosMedical', 'PhobosRadioFramework', 'PhobosFactoryAdditions',
                         'PhobosPatches', 'PhobosWaterTap'):
            self.assertIn(expected, mods)
        # Every project builds into a real mod; tie-in projects share their mod's folder. A mod with no project is XML only
        # (D'thorga Vehicles 0.1.0), so it must load no version folder, where an assembly would be.
        folders = {re.search(r'<ModFolder>\s*([^<\s]+)', project.read_text(encoding='utf-8')).group(1) for project in deploy.projects()}
        self.assertLessEqual(folders, set(mods))
        for mod in set(mods) - folders:
            load_folders = Path(ROOT, 'mods', mod, 'LoadFolders.xml')
            text = load_folders.read_text(encoding='utf-8') if load_folders.exists() else ''
            self.assertNotRegex(text, r'<li[^>]*>\s*(Mods/[^<]*/)?1\.\d\s*</li>', mod + ' has no code but loads a version folder')

    def test_build_runs_one_dotnet_build_of_a_solution_inside_the_lock(self):
        calls = []

        class Result:
            def __init__(self, code):
                self.returncode, self.stdout, self.stderr = code, 'out', 'err'

        solutions = []

        def run(cmd, **kwargs):
            calls.append(cmd)
            solutions.append(Path(cmd[2]).read_text(encoding='utf-8'))
            return Result(1)

        held = []

        @contextlib.contextmanager
        def locked(root, purpose, log=None):
            held.append(purpose)
            yield

        with self.assertRaises(RuntimeError):
            deploy.build(run=run, log=lambda s: None, locked=locked)
        self.assertEqual(['an install (deploy.py)'], held, 'the build runs inside the repository build lock')
        self.assertEqual(1, len(calls), 'one dotnet run for every project')
        self.assertEqual(['dotnet', 'build'], calls[0][:2])
        self.assertTrue(calls[0][2].endswith('.slnx'))
        self.assertFalse(Path(calls[0][2]).exists(), 'the solution file is deleted after the run')
        self.assertEqual(len(deploy.projects()), solutions[0].count('<Project Path='))

    def test_projects_for_takes_the_named_mods_and_everything_they_reference(self):
        graph = {Path('/r/A/A.csproj'): ('ModA', [Path('/r/F/F.csproj')]),
                 Path('/r/F/F.csproj'): ('Framework', [Path('/r/L/L.csproj')]),
                 Path('/r/L/L.csproj'): ('Lib', []),
                 Path('/r/B/B.csproj'): ('ModB', [Path('/r/F/F.csproj')])}
        self.assertEqual(['A', 'F', 'L'], [p.stem for p in deploy.projects_for(['ModA'], graph=graph)])
        self.assertEqual(['L'], [p.stem for p in deploy.projects_for(['Lib'], graph=graph)])
        self.assertEqual([], deploy.projects_for(['XmlOnly'], graph=graph))

    def test_the_real_framework_brings_only_itself_and_a_mod_brings_the_framework(self):
        framework = [p.stem for p in deploy.projects_for(['PhobosFramework'])]
        self.assertIn('PhobosFramework', framework)
        self.assertTrue(all(stem.startswith('PhobosFramework') for stem in framework), framework)
        stems = [p.stem for p in deploy.projects_for(['PhobosWaterTap'])]
        self.assertIn('PhobosFramework', stems)
        self.assertNotIn('PhobosRadio', stems)

    def test_an_install_skips_the_build_when_nothing_it_needs_is_out_of_date(self):
        lines = []
        built = deploy.build(mods=['PhobosWaterTap'], run=lambda *a, **kw: self.fail('built'), log=lines.append,
                             check=lambda chosen, root: [], locked=lambda *a, **kw: self.fail('locked'))
        self.assertEqual([], built)
        self.assertIn('nothing to build', lines[-1])

    def test_an_install_builds_all_it_needs_when_one_project_is_out_of_date(self):
        class Result:
            returncode, stdout, stderr = 0, '', ''

        calls = []

        @contextlib.contextmanager
        def locked(root, purpose, log=None):
            yield

        built = deploy.build(mods=['PhobosWaterTap'], run=lambda cmd, **kw: calls.append(Path(cmd[2]).read_text(encoding='utf-8'))
                             or Result(), log=lambda s: None, check=lambda chosen, root: chosen[:1], locked=locked)
        self.assertEqual(1, len(calls))
        self.assertEqual(len(built), calls[0].count('<Project Path='))
        self.assertIn('PhobosFramework.csproj', calls[0])

    def test_out_of_date_reads_the_kits_build_states_and_counts_an_unknown_project(self):
        states = {'M': [{'project': 'Fresh', 'needsBuild': False}, {'project': 'Old', 'needsBuild': True}]}
        chosen = [Path('/r/Fresh/Fresh.csproj'), Path('/r/Old/Old.csproj'), Path('/r/New/New.csproj')]
        self.assertEqual(['Old', 'New'], [p.stem for p in deploy.out_of_date(chosen, states=states)])

    def test_all_flag_previews_every_mod_without_a_name(self):
        seen = []
        original = deploy.deploy
        deploy.deploy = lambda mod, game, apply, **kw: seen.append((mod, apply)) or 0
        try:
            deploy.main(['--all', '--game', 'nowhere'])
        finally:
            deploy.deploy = original
        self.assertEqual(sorted(deploy.all_mods()), [mod for mod, _ in seen])
        self.assertTrue(all(not apply for _, apply in seen))


class GamePathTests(unittest.TestCase):
    def test_precedence(self):
        with tempfile.TemporaryDirectory() as folder:
            settings = Path(folder) / 'install-settings.json'
            settings.write_text(json.dumps({'rimworldPath': 'C:/FromSettings'}), encoding='utf-8')
            self.assertEqual(Path('C:/Explicit'), deploy.game_path('C:/Explicit', {'RIMWORLD_PATH': 'C:/FromEnv'}, settings))
            self.assertEqual(Path('C:/FromEnv'), deploy.game_path(None, {'RIMWORLD_PATH': 'C:/FromEnv'}, settings))
            self.assertEqual(Path('C:/FromSettings'), deploy.game_path(None, NO_CENTRAL, settings))
            self.assertEqual(deploy.DEFAULT_GAME_PATH, deploy.game_path(None, NO_CENTRAL, Path(folder) / 'absent.json'))
            central = Path(folder) / 'central.json'
            central.write_text(json.dumps({'rimworldPath': 'C:/FromCentral'}), encoding='utf-8')
            self.assertEqual(Path('C:/FromSettings'), deploy.game_path(None, {'PHOBOS_SETTINGS': str(central)}, settings))
            self.assertEqual(Path('C:/FromCentral'), deploy.game_path(None, {'PHOBOS_SETTINGS': str(central)},
                                                                       Path(folder) / 'absent.json'))


class DeployTests(unittest.TestCase):
    def test_preview_copies_nothing(self):
        with tempfile.TemporaryDirectory() as root, tempfile.TemporaryDirectory() as game:
            fake_repo(root)
            (Path(game) / 'Mods').mkdir()
            count = deploy.deploy('Example', game, apply=False, root=root, running=lambda: True, log=lambda s: None)
            self.assertEqual(4, count)
            self.assertFalse((Path(game) / 'Mods' / 'Example').exists())

    def test_refuses_while_the_game_runs(self):
        with tempfile.TemporaryDirectory() as root, tempfile.TemporaryDirectory() as game:
            fake_repo(root)
            (Path(game) / 'Mods').mkdir()
            with self.assertRaises(RuntimeError):
                deploy.deploy('Example', game, apply=True, root=root, running=lambda: True, log=lambda s: None)

    def test_apply_copies_and_backs_up_the_previous_install(self):
        with tempfile.TemporaryDirectory() as root, tempfile.TemporaryDirectory() as game, tempfile.TemporaryDirectory() as backups:
            fake_repo(root)
            target = Path(game) / 'Mods' / 'Example'
            (target / 'Common').mkdir(parents=True)
            (target / 'Common' / 'Old.xml').write_text('<Defs />', encoding='utf-8')
            (Path(game) / 'Mods' / 'ModsConfig.xml').write_text('untouched', encoding='utf-8')
            deploy.deploy('Example', game, apply=True, root=root, backups=backups, running=lambda: False, log=lambda s: None)
            self.assertTrue((target / 'About' / 'About.xml').is_file())
            self.assertTrue((target / '1.6' / 'Assemblies' / 'Example.dll').is_file())
            self.assertFalse((target / 'Common' / 'Old.xml').exists())
            self.assertEqual(1, len(list(Path(backups).glob('Example-*/Common/Old.xml'))))
            self.assertEqual('untouched', (Path(game) / 'Mods' / 'ModsConfig.xml').read_text(encoding='utf-8'))
            self.assertEqual([], list(Path(game).glob('Example-deploying-*')))

    def test_the_owners_own_files_are_laid_over_the_install_and_never_packaged(self):
        with tempfile.TemporaryDirectory() as root, tempfile.TemporaryDirectory() as game:
            fake_repo(root)
            own = Path(root) / deploy.OWN / 'Example' / 'Common' / 'Patches'
            own.mkdir(parents=True)
            (own / 'Own.xml').write_text('<Patch />', encoding='utf-8')
            (Path(game) / 'Mods').mkdir()
            self.assertNotIn('Common/Patches/Own.xml', deploy.package('Example', root))
            deploy.deploy('Example', game, apply=True, root=root, running=lambda: False, log=lambda s: None)
            self.assertEqual('<Patch />', (Path(game) / 'Mods' / 'Example' / 'Common' / 'Patches' / 'Own.xml').read_text(encoding='utf-8'))
            self.assertEqual({}, deploy.own_files('Other', root))

    def test_apply_writes_the_install_record_into_the_installed_copy_only(self):
        with tempfile.TemporaryDirectory() as root, tempfile.TemporaryDirectory() as game:
            mod = fake_repo(root)
            (mod / 'About' / 'About.xml').write_text('<ModMetaData><modVersion>1.2.3</modVersion></ModMetaData>', encoding='utf-8')
            (Path(root) / 'config').mkdir()
            (Path(root) / 'config' / 'installs.json').write_text(json.dumps(
                {'schemaVersion': 1, 'game': 'rimworld', 'mods': 'mods', 'backups': '.local/deploy-backups'}), encoding='utf-8')
            (Path(game) / 'Mods').mkdir()
            deploy.deploy('Example', game, apply=True, root=root, running=lambda: False, log=lambda s: None)
            record = json.loads((Path(game) / 'Mods' / 'Example' / 'InstallRecord.json').read_text(encoding='utf-8'))
            self.assertEqual((record['format'], record['mod'], record['version']), (1, 'Example', '1.2.3'))
            self.assertIn('installed', record)
            self.assertFalse((mod / 'InstallRecord.json').exists())

    def test_a_record_that_cannot_be_written_is_reported_not_raised(self):
        with tempfile.TemporaryDirectory() as root, tempfile.TemporaryDirectory() as game:
            fake_repo(root)
            (Path(game) / 'Mods').mkdir()
            lines = []
            deploy.deploy('Example', game, apply=True, root=root, running=lambda: False, log=lines.append)
            self.assertTrue(any('install record could not be written' in line for line in lines))
            self.assertTrue((Path(game) / 'Mods' / 'Example' / 'About' / 'About.xml').is_file())

    @unittest.skipUnless(sys.platform == 'win32', 'Windows refuses to rename a folder holding an open file')
    def test_an_open_file_stops_it_before_anything_changes(self):
        with tempfile.TemporaryDirectory() as root, tempfile.TemporaryDirectory() as game, tempfile.TemporaryDirectory() as backups:
            fake_repo(root)
            target = Path(game) / 'Mods' / 'Example'
            (target / 'Common').mkdir(parents=True)
            old = target / 'Common' / 'Old.xml'
            old.write_text('<Defs />', encoding='utf-8')
            with open(old, 'rb'), self.assertRaises(RuntimeError):
                deploy.deploy('Example', game, apply=True, root=root, backups=backups, running=lambda: False, log=lambda s: None)
            self.assertEqual(['Common/Old.xml'], [p.relative_to(target).as_posix() for p in target.rglob('*') if p.is_file()])
            self.assertEqual([], list(Path(backups).glob('Example-*')))

    def test_apply_needs_a_mods_folder(self):
        with tempfile.TemporaryDirectory() as root, tempfile.TemporaryDirectory() as game:
            fake_repo(root)
            with self.assertRaises(FileNotFoundError):
                deploy.deploy('Example', game, apply=True, root=root, running=lambda: False, log=lambda s: None)


class HeldFolderTests(unittest.TestCase):
    def test_a_free_install_passes_the_check_and_stays_where_it_was(self):
        with tempfile.TemporaryDirectory() as game:
            target = Path(game) / 'Mods' / 'Example'
            (target / 'About').mkdir(parents=True)
            deploy.check_movable(['Example', 'NotInstalled'], game, windows=lambda: [], log=lambda s: None)
            self.assertTrue((target / 'About').is_dir())
            self.assertEqual(['Mods'], [p.name for p in Path(game).iterdir()])

    @unittest.skipUnless(sys.platform == 'win32', 'Windows refuses to rename a folder holding an open file')
    def test_a_held_install_stops_every_mod_and_names_the_explorer_window(self):
        with tempfile.TemporaryDirectory() as game:
            free = Path(game) / 'Mods' / 'Free'
            free.mkdir(parents=True)
            held = Path(game) / 'Mods' / 'Held'
            (held / 'Defs').mkdir(parents=True)
            open_file = held / 'Defs' / 'Things.xml'
            open_file.write_text('<Defs />', encoding='utf-8')
            with open(open_file, 'rb'), self.assertRaises(RuntimeError) as caught:
                deploy.check_movable(['Free', 'Held'], game, windows=lambda: [held / 'Defs'], log=lambda s: None)
            message = str(caught.exception)
            self.assertIn('File Explorer window is open inside it', message)
            self.assertIn(str(held / 'Defs'), message)
            self.assertIn('Nothing was changed', message)
            self.assertTrue(free.is_dir())

    def test_the_message_without_a_window_names_the_usual_holders(self):
        message = deploy.held_message(Path('C:/Game/Mods/Example'), 'Access is denied', [Path('C:/Elsewhere')])
        self.assertIn('terminal or editor', message)
        self.assertIn('RimSort', message)
        self.assertNotIn('Close RimWorld', message)

    def test_inside_matches_the_folder_and_below_only(self):
        self.assertTrue(deploy.inside(Path('C:/Game/Mods/Example/Defs'), Path('C:/game/mods/example')))
        self.assertTrue(deploy.inside(Path('C:/Game/Mods/Example'), Path('C:/Game/Mods/Example')))
        self.assertFalse(deploy.inside(Path('C:/Game/Mods/ExampleTwo'), Path('C:/Game/Mods/Example')))

    def test_apply_checks_every_mod_before_deploying_any_and_tidies_after(self):
        calls = []
        originals = deploy.deploy, deploy.check_movable, deploy.game_running, deploy.tidy_backups
        deploy.deploy = lambda mod, game, apply, **kw: calls.append(('deploy', mod)) or 0
        deploy.check_movable = lambda mods, game, **kw: calls.append(('check', tuple(mods)))
        deploy.game_running = lambda *a, **kw: False
        deploy.tidy_backups = lambda mods, **kw: calls.append(('tidy', tuple(mods))) or []
        try:
            deploy.main(['--apply', '--game', 'nowhere', 'A', 'B'])
        finally:
            deploy.deploy, deploy.check_movable, deploy.game_running, deploy.tidy_backups = originals
        self.assertEqual([('check', ('A', 'B')), ('deploy', 'A'), ('deploy', 'B'), ('tidy', ('A', 'B'))], calls)

    def test_tidy_backups_reports_a_failure_and_never_raises(self):
        with tempfile.TemporaryDirectory() as folder:
            lines = []
            self.assertEqual([], deploy.tidy_backups(['A'], root=folder, log=lines.append))
            self.assertEqual(1, len(lines))
            # phobos-modkit 1.96.0: tidying packs backups as zips too, so its failure says the backups were not all tidied.
            self.assertIn('were not all tidied', lines[0])


def installed_mod_with_textures(game, mod='Example', pngs=('Textures/A.png', 'Mods/Other/Common/Textures/B.png')):
    folder = Path(game) / 'Mods' / mod
    for rel in pngs:
        path = folder / rel
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(b'\x89PNG')
    (folder / 'About').mkdir(parents=True, exist_ok=True)
    (folder / 'About' / 'Preview.png').write_bytes(b'\x89PNG')
    return folder


class TestRowsTests(unittest.TestCase):
    """The test-moment message's rows (seen-in-play checks, E8), from the real test list and evidence map."""

    def setUp(self):
        self.lines = [l for l in deploy.test_rows_text().splitlines() if l and not l.startswith('#')]

    def test_every_line_is_five_fields_with_a_row_and_a_key(self):
        self.assertTrue(self.lines)
        for line in self.lines:
            fields = line.split('\t')
            self.assertEqual(len(fields), 5, line)
            self.assertTrue(fields[0] and fields[2], line)

    def test_only_rows_still_waiting_are_written(self):
        rows = {l.split('\t')[0] for l in self.lines}
        self.assertNotIn('24', rows)      # passed on 10 Nov 2026
        self.assertIn('149', rows)

    def test_a_detail_wildcard_reaches_the_game(self):
        # Any row still waiting whose evidence is narrowed by a detail wildcard: a named row (140 until 19 Nov 2026) drops out of the file
        # once the owner passes it, which is the file working, not failing.
        self.assertTrue(any(l.split('\t')[4].startswith('*') for l in self.lines),
                        'no waiting row with a detail wildcard reached the file')

    def test_installing_the_framework_writes_the_file_into_the_installed_copy_only(self):
        with tempfile.TemporaryDirectory() as folder:
            target = Path(folder)
            self.assertGreater(deploy.write_test_rows(target, log=lambda *_: None), 0)
            self.assertTrue((target / deploy.TEST_ROWS_FILE).is_file())
        self.assertFalse((Path(ROOT) / 'mods' / deploy.TEST_ROWS_MOD / deploy.TEST_ROWS_FILE).exists())


class WelcomeFilesTests(unittest.TestCase):
    """The welcome kit's news and card features (kit 1.244.0), written into the installed copy at install, never committed."""

    def test_every_mod_gets_its_news_and_its_card_features(self):
        for mod in deploy.all_mods():
            files = deploy.welcome_files(mod)
            # Framework 0.718.0: the in-game guide rides with them, its pages and their pictures, for a mod that ships pages.
            guide = [f for f in files if f == 'Defs/PhobosGuide.xml' or f.startswith('Textures/PhobosGuide/')]
            self.assertEqual(sorted(set(files) - set(guide)), ['Defs/PhobosSetupFeatures.xml', 'Defs/PhobosWorkshopNews.xml'], mod)
            self.assertIn(b'Phobos.Framework.News.PhobosNewsDef', files['Defs/PhobosWorkshopNews.xml'], mod)
            if guide:
                self.assertIn(b'Phobos.Framework.Guide.PhobosGuideDef', files['Defs/PhobosGuide.xml'], mod)

    def test_the_files_go_into_the_installed_copy_never_the_repository(self):
        with tempfile.TemporaryDirectory() as folder:
            target = Path(folder)
            made = lambda mod, root: {'Defs/PhobosWorkshopNews.xml': b'<Defs/>'}
            self.assertEqual(deploy.write_welcome_files(target, 'PhobosWeather', log=lambda *_: None, make=made), 1)
            self.assertEqual((target / 'Defs' / 'PhobosWorkshopNews.xml').read_bytes(), b'<Defs/>')
        for mod in deploy.all_mods():
            self.assertFalse((Path(ROOT) / 'mods' / mod / 'Defs' / 'PhobosWorkshopNews.xml').exists(), mod)
            self.assertFalse((Path(ROOT) / 'mods' / mod / 'Defs' / 'PhobosSetupFeatures.xml').exists(), mod)

    def test_the_install_comparison_leaves_the_files_out(self):
        # The Mods page showed both files as "removed" from every mod after an install (the owner's screen note of 14 Dec 2026):
        # every file only an install writes must be named in config/installs.json's installOnly, which matches by file name.
        # A pattern with a "/" matches the path in the mod (kit 1.266.0), as the in-game guide's pictures need.
        import json
        from phobos_modkit.install_checks import install_only_matches
        install_only = json.loads((Path(ROOT) / 'config' / 'installs.json').read_text(encoding='utf-8'))['installOnly']
        for mod in deploy.all_mods():
            for path in deploy.welcome_files(mod):
                self.assertTrue(install_only_matches(path, install_only), f'{mod}: {path}')
        self.assertTrue(install_only_matches(deploy.TEST_ROWS_FILE, install_only))

    def test_a_failure_is_reported_and_the_install_stands(self):
        lines = []
        def broken(mod, root):
            raise ValueError('no catalogue')
        self.assertEqual(deploy.write_welcome_files(Path('.'), 'PhobosWeather', log=lines.append, make=broken), 0)
        self.assertIn('no catalogue', lines[0])


class ToddsTests(unittest.TestCase):
    """deploy encodes the installed mods' textures with RimSort's todds and RimSort's own preset (owner, 13 Nov 2026)."""

    def test_the_preset_is_rimsorts_optimized_one(self):
        # RimSort/RimSort app/utils/todds/wrapper.py, "optimized", with RimSort's overwrite off (-on): the flip matters.
        self.assertEqual(('-f', 'BC1', '-af', 'BC7', '-on', '-vf', '-fs', '-ss', 'Textures', '-t', '-p'), deploy.RIMSORT_OPTIMIZED)

    def test_todds_is_called_with_the_preset_and_the_installed_folder(self):
        calls = []

        class Result:
            returncode = 0
            stdout = stderr = ''

        with tempfile.TemporaryDirectory() as game:
            folder = installed_mod_with_textures(game)
            count = deploy.encode_textures(folder, Path('C:/fake/todds.exe'), run=lambda cmd, **kw: calls.append(cmd) or Result(),
                                           log=lambda s: None, clock=iter([0.0, 1.5]).__next__)
        self.assertEqual(2, count, 'only PNG files under a Textures path count, not About/Preview.png')
        self.assertEqual([[str(Path('C:/fake/todds.exe')), *deploy.RIMSORT_OPTIMIZED, str(folder)]], calls)

    def test_todds_is_not_run_when_every_picture_has_a_newer_dds(self):
        with tempfile.TemporaryDirectory() as game:
            folder = installed_mod_with_textures(game)
            for png in folder.rglob('*.png'):
                png.with_suffix('.dds').write_bytes(b'DDS ')
            self.assertEqual(0, deploy.textures_to_encode(folder))
            self.assertEqual(0, deploy.encode_textures(folder, Path('todds.exe'), run=lambda *a, **kw: self.fail('called todds'),
                                                       log=lambda s: None))

    def test_an_install_keeps_the_dds_of_unchanged_pictures_and_copies_it_from_the_backup(self):
        with tempfile.TemporaryDirectory() as root, tempfile.TemporaryDirectory() as game, tempfile.TemporaryDirectory() as backups:
            mod = fake_repo(root)
            (mod / 'Textures').mkdir()
            (mod / 'Textures' / 'Same.png').write_bytes(b'same picture')
            (mod / 'Textures' / 'Changed.png').write_bytes(b'new picture')
            target = Path(game) / 'Mods' / 'Example'
            (target / 'Textures').mkdir(parents=True)
            for name, data in (('Same', b'same picture'), ('Changed', b'old picture')):
                (target / 'Textures' / f'{name}.png').write_bytes(data)
                (target / 'Textures' / f'{name}.dds').write_bytes(b'DDS ' + data)
                os.utime(target / 'Textures' / f'{name}.dds', (1_000_000, 1_000_000))
            lines = []
            deploy.deploy('Example', game, apply=True, root=root, backups=backups, running=lambda: False, log=lines.append)
            self.assertEqual(b'DDS same picture', (target / 'Textures' / 'Same.dds').read_bytes())
            self.assertFalse((target / 'Textures' / 'Changed.dds').exists(), 'a changed picture is encoded again')
            self.assertGreater((target / 'Textures' / 'Same.dds').stat().st_mtime, (target / 'Textures' / 'Same.png').stat().st_mtime)
            self.assertEqual(1, deploy.textures_to_encode(target))
            backup = next(Path(backups).glob('Example-*'))
            self.assertTrue((backup / 'Textures' / 'Same.dds').is_file(), 'the backup keeps its own copy')
            self.assertTrue(any('kept 1 encoded textures' in line for line in lines))

    def test_after_todds_the_mip_chains_waylith_would_unpack_are_shortened(self):
        class Result:
            returncode = 0
            stdout = stderr = ''

        class Trimmed:
            trimmed, left_whole, failed = ['Textures/Truck.dds'], ['Textures/Nacelle.dds'], []

        trimmed, lines = [], []
        with tempfile.TemporaryDirectory() as game:
            folder = installed_mod_with_textures(game)
            deploy.encode_textures(folder, Path('todds.exe'), run=lambda cmd, **kw: Result(), log=lines.append,
                                   clock=iter([0.0, 1.0]).__next__, trim=lambda f: trimmed.append(f) or Trimmed())
        self.assertEqual([folder], trimmed)
        self.assertIn('shortened 1 mip chains', lines[-1])
        self.assertIn('1 left whole', lines[-1])

    def test_a_mod_without_textures_never_calls_todds(self):
        with tempfile.TemporaryDirectory() as game:
            folder = Path(game) / 'Mods' / 'XmlOnly'
            folder.mkdir(parents=True)
            self.assertEqual(0, deploy.encode_textures(folder, Path('todds.exe'), run=lambda *a, **kw: self.fail('called todds'),
                                                       log=lambda s: None))

    def test_a_todds_failure_is_reported_not_raised(self):
        class Result:
            returncode = 3
            stdout = ''
            stderr = 'bad file'

        lines = []
        with tempfile.TemporaryDirectory() as game:
            folder = installed_mod_with_textures(game)
            count = deploy.encode_textures(folder, Path('todds.exe'), run=lambda *a, **kw: Result(), log=lines.append)
        self.assertEqual(0, count)
        self.assertIn('PNG files', lines[0])

    def test_missing_todds_is_a_note_not_a_failure(self):
        lines = []
        self.assertEqual(0, deploy.encode_installed(['Example'], 'nowhere', find=lambda explicit: None,
                                                    encode=lambda *a, **kw: self.fail('encoded'), log=lines.append))
        self.assertIn('todds was not found', lines[0])

    def test_only_the_deployed_mods_are_encoded(self):
        seen = []
        with tempfile.TemporaryDirectory() as game:
            installed_mod_with_textures(game, 'Ours')
            installed_mod_with_textures(game, 'SomeoneElses')
            deploy.encode_installed(['Ours'], game, find=lambda explicit: Path('todds.exe'),
                                    encode=lambda folder, todds, **kw: seen.append(Path(folder).name) or 1, log=lambda s: None)
        self.assertEqual(['Ours'], seen)

    def test_todds_path_precedence(self):
        with tempfile.TemporaryDirectory() as folder:
            explicit, env, configured = (Path(folder) / name for name in ('a.exe', 'b.exe', 'c.exe'))
            for path in (explicit, env, configured):
                path.write_bytes(b'')
            settings = Path(folder) / 'install-settings.json'
            settings.write_text(json.dumps({'toddsPath': str(configured)}), encoding='utf-8')
            self.assertEqual(explicit, deploy.todds_path(str(explicit), {'RIMSORT_TODDS': str(env)}, settings))
            self.assertEqual(env, deploy.todds_path(None, {'RIMSORT_TODDS': str(env)}, settings))
            self.assertEqual(configured, deploy.todds_path(None, NO_CENTRAL, settings))
            self.assertIsNone(deploy.todds_path(str(Path(folder) / 'absent.exe'), NO_CENTRAL, settings))

    def test_no_dds_skips_the_step(self):
        calls = []
        originals = deploy.deploy, deploy.check_movable, deploy.game_running, deploy.encode_installed, deploy.tidy_backups
        deploy.deploy = lambda mod, game, apply, **kw: 0
        deploy.check_movable = lambda mods, game, **kw: None
        deploy.game_running = lambda *a, **kw: False
        deploy.encode_installed = lambda mods, game, explicit=None, **kw: calls.append((tuple(mods), explicit)) or 0
        deploy.tidy_backups = lambda mods, **kw: []
        try:
            deploy.main(['--apply', '--no-dds', '--game', 'nowhere', 'A'])
            deploy.main(['--apply', '--todds', 'X:/todds.exe', '--game', 'nowhere', 'A'])
        finally:
            deploy.deploy, deploy.check_movable, deploy.game_running, deploy.encode_installed, deploy.tidy_backups = originals
        self.assertEqual([(('A',), 'X:/todds.exe')], calls)


class GameRunningTests(unittest.TestCase):
    def test_tasklist_finds_rimworld_1_6_and_1_7(self):
        for image in ('RimWorld.exe', 'RimWorldWin64.exe', 'rimworld.EXE'):
            out = f'"svchost.exe","1","Services","0","1 K"\n"{image}","8404","Console","1","10,734,748 K"\n'
            self.assertTrue(deploy.listed_in_tasklist(out), image)

    def test_tasklist_ignores_other_programs(self):
        self.assertFalse(deploy.listed_in_tasklist('"RimSort.exe","27984","Console","1","1 K"\n'))


if __name__ == '__main__':
    unittest.main()
