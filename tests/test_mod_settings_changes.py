"""Offline checks for `mod-settings.py changes`: settings added, removed or given a new default between two versions of our source.

Every settings class below is synthetic; nothing reads the game's Config folder.
"""
import importlib.util
import io
import json
import os
import unittest

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
spec = importlib.util.spec_from_file_location('mod_settings', os.path.join(ROOT, 'scripts', 'mod-settings.py'))
settings = importlib.util.module_from_spec(spec)
spec.loader.exec_module(settings)


def source(*looks):
    body = '\n'.join(looks)
    return {'src/Test/TestSettings.cs': ('namespace Phobos.Test;\npublic class TestSettings : ModSettings\n{\n    public bool a = true;\n'
                                         '    public bool b;\n    public int c = 3;\n'
                                         f'    public override void ExposeData()\n    {{\n{body}\n    }}\n}}\n')}


def read(sources):
    return {'document': settings.defaults_document(sources=sources), 'paths': settings.class_paths(sources)}


A = '        Scribe_Values.Look(ref a, "PhobosTest_A", true);'
B = '        Scribe_Values.Look(ref b, "PhobosTest_B", false);'
C3 = '        Scribe_Values.Look(ref c, "PhobosTest_C", 3);'
C5 = '        Scribe_Values.Look(ref c, "PhobosTest_C", 5);'


class SettingChangesTests(unittest.TestCase):
    def found(self, old, new):
        return settings.changes(settings.defaults_document(sources=old), settings.defaults_document(sources=new))

    def test_nothing_changed_reports_nothing(self):
        self.assertEqual([], self.found(source(A, C3), source(A, C3)))

    def test_an_added_setting_is_named_with_its_default(self):
        self.assertEqual([('Phobos.Test.TestSettings', 'PhobosTest_B', 'added', None, 'False')], self.found(source(A), source(A, B)))

    def test_a_removed_setting_is_named(self):
        self.assertEqual([('Phobos.Test.TestSettings', 'PhobosTest_B', 'removed', 'False', None)], self.found(source(A, B), source(A)))

    def test_a_new_default_is_named_with_both_values(self):
        self.assertEqual([('Phobos.Test.TestSettings', 'PhobosTest_C', 'default', '3', '5')], self.found(source(C3), source(C5)))

    def test_a_new_settings_class_counts_every_key(self):
        self.assertEqual(2, len(self.found({}, source(A, B))))

    def test_the_report_reads_the_repository_history(self):
        out = io.StringIO()
        self.assertEqual(0, settings.report_changes(['--since', 'HEAD'], out))
        self.assertIn('HEAD', out.getvalue())

    def test_the_defaults_are_told_with_each_settings_label(self):
        kept = settings.read_tree, settings.keyed_texts, settings.window_labels, settings.mods_of_paths
        settings.read_tree = lambda: read(source(A, C3))
        settings.keyed_texts = lambda: {'PhobosTest_SettingC': 'How many'}
        settings.window_labels = lambda: {'Test': {'PhobosTest_A': 'Turn it on'}}
        settings.mods_of_paths = lambda paths: {name: 'Test' for name in paths[0]}
        try:
            out = io.StringIO()
            self.assertEqual(0, settings.main(['defaults', '--json'], out))
        finally:
            settings.read_tree, settings.keyed_texts, settings.window_labels, settings.mods_of_paths = kept
        told, = json.loads(out.getvalue())['classes'].values()
        self.assertEqual(('True', 'Turn it on'), (told['PhobosTest_A']['default'], told['PhobosTest_A']['label']))
        self.assertEqual(('3', 'How many'), (told['PhobosTest_C']['default'], told['PhobosTest_C']['label']))

    def test_a_bad_revision_is_refused(self):
        self.assertEqual(2, settings.report_changes(['--since', 'no-such-revision-anywhere'], io.StringIO()))



class ReadOnceTests(unittest.TestCase):
    """A commit's settings are read once for good, and the working tree's until a C# file changes."""

    def setUp(self):
        import subprocess
        import tempfile
        from unittest import mock
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = settings.Path(self.tmp.name)
        self.code = self.root / 'src' / 'Test' / 'TestSettings.cs'
        self.code.parent.mkdir(parents=True)
        self.write(source(A, C3))

        def git(*args):
            # No file watcher: one that hangs leaves the test waiting for ever (24 Dec 2026).
            subprocess.run(['git', '-c', 'core.fsmonitor=false', '-c', 'user.name=t', '-c', 'user.email=t@example.org', '-c', 'commit.gpgsign=false',
                            '-c', 'core.hooksPath=', *args], cwd=self.root, check=True, capture_output=True)
        git('init', '-q')
        git('add', '-A')
        git('commit', '-q', '-m', 'first')
        self.kept, self.reads = {}, []

        class Store:
            def get(_, question, depends):
                return self.kept.get((question, depends))

            def put(_, question, depends, value):
                self.kept[(question, depends)] = json.loads(json.dumps(value))

        at, now = settings.sources_at, settings.sources_now
        for name, value in (('_reads_store', lambda root=None: Store()),
                            ('sources_at', lambda *a: self.reads.append('commit') or at(*a)),
                            ('sources_now', lambda *a: self.reads.append('tree') or now(*a))):
            patcher = mock.patch.object(settings, name, value)
            patcher.start()
            self.addCleanup(patcher.stop)

    def write(self, sources):
        self.code.write_text(next(iter(sources.values())), encoding='utf-8')

    def found(self):
        return settings.changes(settings.read_commit('HEAD', self.root)['document'], settings.read_tree(self.root)['document'])

    def test_a_second_look_reads_nothing_and_says_the_same(self):
        self.assertEqual([], self.found())
        self.assertEqual([], self.found())
        self.assertEqual(['commit', 'tree'], self.reads)

    def test_an_edit_reads_only_the_tree_again(self):
        self.found()
        self.write(source(A, B, C5))
        self.assertEqual(['PhobosTest_B', 'PhobosTest_C'], sorted(c[1] for c in self.found()))
        self.assertEqual(['commit', 'tree', 'tree'], self.reads)

    def test_a_changed_reader_reads_everything_again(self):
        from unittest import mock
        self.found()
        with mock.patch.object(settings, '_reader_digest', lambda: 'another reader'):
            self.found()
        self.assertEqual(['commit', 'tree', 'commit', 'tree'], self.reads)


class SettingLabelTests(unittest.TestCase):
    def test_the_settings_window_label_is_found_beside_the_saved_key(self):
        texts = {'PhobosFramework_SettingTopUpLevel': 'How full to fill them', 'PhobosTest_BLabel': 'Bees'}
        self.assertEqual('How full to fill them', settings.setting_label('PhobosFramework_TopUpLevel', texts))
        self.assertEqual('Bees', settings.setting_label('PhobosTest_B', texts))
        self.assertIsNone(settings.setting_label('PhobosTest_C', texts))
        self.assertIsNone(settings.setting_label('NoUnderscore', {'NoUnderscore': 'x'}))

    def test_the_window_code_label_comes_first_and_the_naming_only_after(self):
        texts = {'PhobosTest_SettingB': 'Bees by name'}
        self.assertEqual('Bees as drawn', settings.setting_label('PhobosTest_B', texts, {'PhobosTest_B': 'Bees as drawn'}))
        self.assertEqual('Bees by name', settings.setting_label('PhobosTest_B', texts, {'other': 'x'}))
        self.assertEqual('Noise', settings.setting_label('terminalNoise', {}, {'terminalNoise': 'Noise'}))

    def test_window_labels_are_read_once_until_a_source_changes(self):
        import tempfile
        from types import SimpleNamespace
        from unittest import mock
        with tempfile.TemporaryDirectory() as tmp:
            root = settings.Path(tmp)
            (root / 'config').mkdir()
            (root / 'config' / 'doc-tables.json').write_text(json.dumps({'tables': [
                {'kind': 'mod-settings', 'options': {'game': 'rimworld', 'sources': ['src/Test'], 'mod': 'mods/PhobosTest'}}]}),
                encoding='utf-8')
            (root / 'src' / 'Test').mkdir(parents=True)
            code = root / 'src' / 'Test' / 'TestSettings.cs'
            code.write_text('class A {}', encoding='utf-8')
            reads = []

            def reader(where, options):
                reads.append(options['mod'])
                return SimpleNamespace(settings=[SimpleNamespace(key='terminalNoise', label='Noise'),
                                                 SimpleNamespace(key='hidden', label=None)])

            with mock.patch('phobos_modkit.doc_tables.settings_reader', lambda game: reader), \
                    mock.patch.object(settings, '_labels_store', lambda root=None: settings.Path(tmp) / 'labels.json'):
                self.assertEqual({'PhobosTest': {'terminalNoise': 'Noise'}}, settings.window_labels(root))
                settings.window_labels(root)
                self.assertEqual(1, len(reads), 'unchanged sources come from the cache')
                code.write_text('class A { int b; }', encoding='utf-8')
                settings.window_labels(root)
                self.assertEqual(2, len(reads), 'a changed source is read again')

    def test_only_the_named_mods_are_read_and_another_mods_edit_reads_nothing_again(self):
        import tempfile
        from types import SimpleNamespace
        from unittest import mock
        with tempfile.TemporaryDirectory() as tmp:
            root, reads = settings.Path(tmp), []
            (root / 'config').mkdir()
            (root / 'config' / 'doc-tables.json').write_text(json.dumps({'tables': [
                {'kind': 'mod-settings', 'options': {'game': 'rimworld', 'sources': [f'src/{name}', f'src/{name}.*'], 'mod': f'mods/{name}'}}
                for name in ('One', 'Two')]}), encoding='utf-8')
            for folder in ('src/One', 'src/One.Part', 'src/Two', 'mods/One/Languages/English/Keyed', 'mods/Two'):
                (root / folder).mkdir(parents=True)

            def reader(where, options):
                reads.append(options['mod'][5:])
                return SimpleNamespace(settings=[SimpleNamespace(key='k', label=options['mod'][5:])])

            with mock.patch('phobos_modkit.doc_tables.settings_reader', lambda game: reader), \
                    mock.patch.object(settings, '_labels_store', lambda root=None: settings.Path(tmp) / 'labels.json'):
                self.assertEqual({'One': {'k': 'One'}}, settings.window_labels(root, mods={'One', None}))
                self.assertEqual({'One': {'k': 'One'}, 'Two': {'k': 'Two'}}, settings.window_labels(root))
                self.assertEqual(['One', 'Two'], reads)
                (root / 'src' / 'One.Part' / 'A.cs').write_text('class A {}', encoding='utf-8')
                settings.window_labels(root)
                self.assertEqual(['One', 'Two', 'One'], reads)
                (root / 'mods/One/Languages/English/Keyed/A.xml').write_text('<LanguageData/>', encoding='utf-8')
                settings.window_labels(root)
                self.assertEqual(['One', 'Two', 'One', 'One'], reads)

    def test_each_class_is_given_the_mod_its_project_builds_into(self):
        found = settings.class_mods([source(A)], root=ROOT)
        self.assertEqual({}, {k: v for k, v in found.items() if k.endswith('TestSettings')})  # src/Test is no real project
        real = settings.class_mods([settings.sources_now()])
        self.assertEqual('PhobosFramework', real.get('Phobos.Framework.FrameworkSettings'))

if __name__ == '__main__':
    unittest.main()


class SettingsHistoryTests(unittest.TestCase):
    """The history of our settings is put together from each commit's changes, kept per commit; the commits are synthetic here."""

    def setUp(self):
        import tempfile
        from unittest import mock
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.read = []

        def changed_in(commit, root=None):
            self.read.append(commit)
            return [{'mod': 'PhobosTest', 'class': 'Phobos.Test.TestSettings', 'key': f'PhobosTest_{commit}', 'what': 'added',
                     'before': None, 'after': 'True'}]

        store = os.path.join(self.tmp.name, 'history.json')
        for name, value in (('history_commits', lambda root=None: [('aaa', '2026-11-01T10:00:00+11:00', 'first'),
                                                                     ('bbb', '2026-11-02T10:00:00+11:00', 'second')]),
                            ('_changed_in', changed_in),
                            ('_history_store', lambda root=None: settings.Path(store)),
                            ('read_commit', lambda revision, root=None: read(source(A))),
                            ('read_tree', lambda root=None: read(source(A, B))),
                            ('keyed_texts', lambda root=None: {'PhobosTest_SettingB': 'Bees'}),
                            ('window_labels', lambda root=None, progress=None: {'PhobosTest': {'PhobosTest_aaa': 'Ants'}})):
            patcher = mock.patch.object(settings, name, value)
            patcher.start()
            self.addCleanup(patcher.stop)

    def test_each_commit_once_oldest_first_then_what_is_not_committed(self):
        found = settings.settings_history()
        self.assertEqual([c['key'] for c in found], ['PhobosTest_aaa', 'PhobosTest_bbb', 'PhobosTest_B'])
        self.assertEqual([c['commit'] for c in found], ['aaa', 'bbb', None])
        self.assertEqual(found[-1]['label'], 'Bees')
        self.assertEqual(found[0]['label'], 'Ants', "the window's own label, read from its code, for its mod")
        settings.settings_history()
        self.assertEqual(self.read, ['aaa', 'bbb'], 'a commit already read comes from the cache')
