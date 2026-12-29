"""scripts/query-code.py: which source trees it names, and a query through it on a made-up tree."""
import importlib.util
import io
import os
from pathlib import Path
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]


def load():
    spec = importlib.util.spec_from_file_location('query_code', ROOT / 'scripts' / 'query-code.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


class Script(unittest.TestCase):
    def test_corpora_are_the_decompiled_folder_when_present_and_our_source(self):
        module = load()
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            elsewhere = root / 'clones'
            kept = root / '.local' / 'decompiled'
            self.assertEqual(module.corpus_arguments(root, elsewhere, kept), ['--default-corpus', f'ours={root / "src"}'])
            kept.mkdir(parents=True)
            self.assertEqual(module.corpus_arguments(root, elsewhere, kept)[:2], ['--default-each-in', str(kept)])

    def test_the_decompiles_folder_is_a_setting(self):
        # 29 Dec 2026: the owner keeps decompiles on another drive. The environment comes before any settings file, so this
        # reads the same on every machine.
        module = load()
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            moved = root / 'another drive' / 'decompiled'
            moved.mkdir(parents=True)
            (root / '.local' / 'decompiled').mkdir(parents=True)
            os.environ['PHOBOS_DECOMPILED'] = str(moved)
            try:
                self.assertEqual(module.decompiled_folder(root), moved)
                self.assertEqual(module.corpus_arguments(root, root / 'clones')[:2], ['--default-each-in', str(moved)])
            finally:
                del os.environ['PHOBOS_DECOMPILED']
            self.assertEqual(module.decompiled_folder(root, root / 'named'), root / 'named')

    def test_source_clones_kept_elsewhere_are_indexed_too(self):
        module = load()
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / '.local' / 'decompiled').mkdir(parents=True)
            (root / 'clones').mkdir()
            kept = root / '.local' / 'decompiled'
            arguments = module.corpus_arguments(root, root / 'clones', kept)
            self.assertEqual(arguments[2:4], ['--default-each-in', str(root / 'clones')])
            self.assertEqual(module.corpus_arguments(root, kept, kept).count('--default-each-in'), 1)

    def test_a_query_finds_our_own_code(self):
        module = load()
        with tempfile.TemporaryDirectory() as tmp:
            out = io.StringIO()
            os.environ['PHOBOS_MODKIT_CACHE'] = tmp
            try:
                code = module.main(['find', 'CompPhobosVehicleSystems', '--in', 'ours', '--kind', 'class'], out=out)
            finally:
                del os.environ['PHOBOS_MODKIT_CACHE']
        self.assertEqual(code, 0)
        self.assertIn('Phobos.VehicleSystems.CompPhobosVehicleSystems', out.getvalue())

    def test_a_tree_given_replaces_the_defaults(self):
        # Kit 1.141.1: a --corpus on the command line is read in place of the decompiled folder, the clones and our source,
        # so a question about one tree builds one index, not every one.
        module = load()
        with tempfile.TemporaryDirectory() as tmp:
            tree = Path(tmp) / 'made'
            tree.mkdir()
            (tree / 'Thing.cs').write_text('namespace N { public class MadeUpThing { } }\n', encoding='utf-8')
            out = io.StringIO()
            os.environ['PHOBOS_MODKIT_CACHE'] = str(Path(tmp) / 'cache')
            try:
                code = module.main(['find', 'MadeUpThing', '--corpus', f'made={tree}'], out=out)
            finally:
                del os.environ['PHOBOS_MODKIT_CACHE']
        self.assertEqual(code, 0)
        self.assertIn('N.MadeUpThing', out.getvalue())
        self.assertNotIn('ours', out.getvalue())

    def test_compare_finds_the_local_decompiler_and_the_game_unless_named(self):
        module = load()
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            game = root / 'game'
            game.mkdir()
            tool = root / '.local/tools/ilspy/.store/ilspycmd/1.0/ilspycmd.win-x64/1.0/tools/any/win-x64/ilspycmd.exe'
            tool.parent.mkdir(parents=True)
            tool.write_bytes(b'')
            self.assertEqual(module.compare_arguments((), root, game),
                             ['--decompiler', str(tool), '--reference', str(game)])
            self.assertEqual(module.compare_arguments(['--decompiler', 'x', '--reference', 'y'], root, game), [])
            self.assertEqual(module.compare_arguments((), root / 'nothing', root / 'absent'), [])

    def test_compare_through_the_script_on_made_up_trees(self):
        module = load()
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            for name, value in (('old', 1), ('new', 2)):
                (root / name).mkdir()
                (root / name / 'Thing.cs').write_text(
                    f'namespace N {{ public class Thing {{ public int Size() {{ return {value}; }} }} }}\n', encoding='utf-8')
            out = io.StringIO()
            os.environ['PHOBOS_MODKIT_CACHE'] = str(root / 'cache')
            try:
                code = module.main(['compare', str(root / 'old'), str(root / 'new')], out=out)
            finally:
                del os.environ['PHOBOS_MODKIT_CACHE']
        self.assertEqual(code, 0)
        self.assertIn('N.Thing.Size | values only', out.getvalue())


if __name__ == '__main__':
    unittest.main()
