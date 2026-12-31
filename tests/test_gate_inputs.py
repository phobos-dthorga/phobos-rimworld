"""A slow gate step is left out while the files it names are unchanged, so each names everything it reads (slice sc-s16).

A file left out of a list is a change the gate passes without looking. The lists in config/gate.json are therefore held here to what the
project files, the tests and the check scripts name. GitHub's run remembers nothing, and so runs every step.
"""
import ast
import importlib.util
import json
from pathlib import Path, PurePosixPath
import re
import tempfile
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
STEPS = {step['name']: step for stage in json.loads((ROOT / 'config' / 'gate.json').read_text(encoding='utf-8'))['stages']
         for step in stage['steps']}
MODS, TOOLS, EXAMPLES, TESTS = 'build {stem}', 'build tool {stem}', 'build example {stem}', 'test {stem}'
# What opens another mod's files or the game's, and so must ask scripts/gate-state.py for them.
INSTALLED = ('Def check', 'member targets')
BUILT = ('Def check', 'member targets', 'vehicle schemas', 'check {dir}', EXAMPLES)      # what opens a DLL that a build step made
CHECKS = {'member targets': 'scripts/check-targets.py', 'vehicle schemas': 'scripts/check-vehicle-schemas.py',
          'check {dir}': 'scripts/check-vehicle-schemas.py', 'reference summaries': 'scripts/reference-site.py'}
PATHS = re.compile(r'(?:Include|Project|Exclude|HintPath)="([^"]+)"|<HintPath>([^<]+)</HintPath>')
OURS = '$(MSBuildThisFileDirectory)'
FOLDERS = {p.name for p in ROOT.iterdir() if p.is_dir()}


def spec(name):
    spec = importlib.util.spec_from_file_location(name.replace('-', '_'), ROOT / 'scripts' / f'{name}.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def covered(path, step):
    """Whether a step's inputs name this path; a submodule is named whole."""
    path = PurePosixPath(path)
    return any(path.full_match(pattern) or path.is_relative_to(pattern) for pattern in STEPS[step]['inputs'])


def projects(step):
    found = sorted(p for p in ROOT.glob(STEPS[step]['each']))
    assert found, step
    return found


def property_of(project, name):
    found = ET.parse(project).getroot().find(f'.//{name}')
    return (found.text or '') if found is not None else ''


class GateInputTests(unittest.TestCase):
    def test_every_build_test_and_check_of_built_files_names_its_inputs(self):
        slow = {name for name, step in STEPS.items() if step['run'][0] == 'dotnet'} | set(BUILT) | set(CHECKS) | {'reference site'}
        self.assertLessEqual({MODS, TOOLS, EXAMPLES, TESTS}, slow)
        self.assertEqual({name for name in slow if not STEPS[name].get('inputs')}, set())
        # They read anything, documents too, so they always run.
        for name in ('python tests', 'doc links', 'doc tables', 'in-game guide', 'in-game guide coverage', 'words'):
            self.assertNotIn('inputs', STEPS[name], name)

    def test_a_page_alone_runs_none_of_them(self):
        """The point of it: a document, a record, a decision or a design list reaches no build, no C# test and no check of built files."""
        pages = ('docs/player-guide/README.md', 'docs/development/README.md', 'AGENTS.md', 'config/decisions.json', 'config/designs/sc.json',
                 'config/doc-budget.json', 'workshop/PhobosFramework/page.bbcode', 'mods/PhobosFramework/CHANGELOG.md')
        for name, step in STEPS.items():
            if step.get('inputs') and name != 'reference site':
                self.assertEqual([page for page in pages if covered(page, name)], [], name)

    def test_what_a_project_takes_in_is_named(self):
        named = set(spec('gate-state').properties(ROOT)) | {'DthorgaMods'}
        for step in (MODS, TOOLS, EXAMPLES, TESTS):
            for project in projects(step):
                files = [(project, project.parent), (ROOT / 'Directory.Build.targets', ROOT), (ROOT / 'Directory.Build.props', ROOT)]
                files += [(shared, shared.parent) for shared in (ROOT / 'src').glob('*.props')]
                for file, folder in files:
                    self.assertTrue(covered(file.relative_to(ROOT).as_posix(), step), f'{step}: {file.name}')
                    for match in PATHS.finditer(file.read_text(encoding='utf-8')):
                        path = (match[1] or match[2]).replace('\\', '/').removeprefix(OURS)
                        if path.startswith('$('):       # another mod's folder, which gate-state.py reads, or our own built mods
                            self.assertIn(path[2:path.index(')')], named, f'{file.name}: {path}')
                        elif '/' in path or path.endswith('.cs'):
                            whole = (folder / re.sub(r'\$\([^)]*\)', 'Any', path).replace('*', 'Any')).resolve().relative_to(ROOT.resolve())
                            self.assertTrue(covered(whole.as_posix(), step), f'{step}: {file.name} takes {path}')

    def test_a_built_dll_is_where_its_step_says(self):
        for project in projects(MODS):
            self.assertEqual(property_of(project, 'AssemblyName') or project.stem, project.stem)
            folder = property_of(project, 'ModFolder')
            self.assertTrue(folder, project.name)
            made = PurePosixPath('mods', folder, property_of(project, 'TieInFolder'), '1.7/Assemblies', f'{project.stem}.dll')
            self.assertTrue(any(made.full_match(p.replace('{stem}', project.stem)) for p in STEPS[MODS]['outputs']), made)
        for project in projects(EXAMPLES):
            self.assertEqual((property_of(project, 'AssemblyName'), property_of(project, 'OutputPath'), project.parents[1].name),
                             (project.stem, '../1.7/Assemblies/', project.stem))
            for name in re.findall(r'HintPath="\$\(DthorgaMods\)/([^"]+)"', project.read_text(encoding='utf-8')):
                self.assertIn(f'mods/{name}', STEPS[EXAMPLES]['builtInputs'])
        for project in projects(TOOLS):
            self.assertEqual((property_of(project, 'OutputPath'), property_of(project, 'TargetFramework')), ('bin/', 'net10.0'))
        for step in (MODS, TOOLS, EXAMPLES):
            self.assertTrue(STEPS[step]['outputs'], step)

    def test_the_folders_and_kinds_of_file_the_csharp_tests_open_are_named(self):
        for file in sorted((ROOT / 'tests').rglob('*.cs')):
            if {'obj', 'bin'} & set(file.parts):
                continue
            text = file.read_text(encoding='utf-8')
            if not re.search(r'\b(File|Directory|XDocument|XElement)\.(Read|Load|Open|Get|Enumerate)', text):
                continue
            opened = {word for word in re.findall(r'"([^"\s]+)"', text) if word.split('/')[0] in FOLDERS}
            self.assertLessEqual({word.split('/')[0] for word in opened}, {'mods', 'mods-in-progress'}, file.name)
            # AGENTS.md is only looked for, to find the repository's top.
            for kind in re.findall(r'"[^"\s/{}]*\.(xml|bin|json|txt|md|csv|png|cs|bbcode)"', text.replace('"AGENTS.md"', '')):
                if 'Path.GetTempPath' in text or f'+ ".{kind}"' in text:      # a file the test itself writes
                    continue
                self.assertTrue(covered(f'mods/Any/Any.{kind}', TESTS), f'{file.name} reads .{kind} files')

    def test_a_check_names_its_scripts_and_lists(self):
        for step, script in CHECKS.items():
            read, waiting = set(), [script]
            while waiting:
                name = waiting.pop()
                if name in read:
                    continue
                read.add(name)
                text = (ROOT / name).read_text(encoding='utf-8')
                for node in ast.walk(ast.parse(text)):
                    modules = [a.name for a in node.names] if isinstance(node, ast.Import) else \
                        [node.module or ''] if isinstance(node, ast.ImportFrom) else []
                    waiting += [f'scripts/{m}.py' for m in modules if (ROOT / 'scripts' / f'{m}.py').is_file()]
            self.assertEqual({name for name in read if not covered(name, step)}, set(), step)
            self.assertTrue(covered('external/phobos-modkit', step), step)
        self.assertTrue(covered('config/update-check.json', 'member targets'))
        self.assertTrue(covered('config/reference-site.json', 'reference summaries'))
        self.assertTrue(covered('config/def-check.json', 'Def check'))
        for step in ('Def check', 'vehicle schemas', 'check {dir}'):
            self.assertTrue(covered('mods/Any/Mods/Any/Languages/English/Keyed/Any.xml', step), step)
            self.assertTrue(covered('src/PhobosFramework.Vehicles/Schema/Any.cs', step), step)
        self.assertEqual(len(list(ROOT.glob(STEPS['check {dir}']['each']))), len([p for p in (ROOT / 'examples').iterdir() if p.is_dir()]))

    def test_built_files_and_what_is_outside_count_too(self):
        for name in BUILT:
            self.assertTrue(STEPS[name].get('builtInputs'), name)
        for name in INSTALLED:
            self.assertEqual(STEPS[name]['state'], ['{python}', 'scripts/gate-state.py', 'mods'], name)
        for name in (MODS, TOOLS, EXAMPLES, TESTS):
            self.assertEqual(STEPS[name]['state'], ['{python}', 'scripts/gate-state.py', 'builds'], name)
        for name, step in STEPS.items():
            if step.get('state'):
                self.assertTrue(covered('scripts/gate-state.py', name), name)


class GateStateTests(unittest.TestCase):
    """What the state says of a stand-in Workshop folder and game; no test reads the real ones."""

    def setUp(self):
        scratch = tempfile.TemporaryDirectory()
        self.addCleanup(scratch.cleanup)
        self.top, self.state = Path(scratch.name), spec('gate-state')

    def put(self, name, text):
        path = self.top / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text, encoding='utf-8')

    def builds(self):
        return self.state.builds(ROOT, {'WorkshopRoot': str(self.top)}, which=lambda _name: None)

    def test_an_updated_or_new_dll_of_a_mod_we_build_against_changes_the_answer(self):
        self.assertIn('3014915404: not installed', self.builds())
        self.put('3014915404/1.6/Assemblies/Vehicles.dll', 'one')
        first = self.builds()
        self.assertEqual(self.builds(), first)
        self.put('3014915404/1.6/Assemblies/Vehicles.dll', 'two')
        second = self.builds()
        self.assertNotEqual(second, first)
        self.put('3014915404/1.7/Assemblies/Vehicles.dll', 'two')
        self.assertNotEqual(self.builds(), second)
        self.put('2890901044/Assemblies/CombatExtended.dll', 'one')
        self.assertTrue(any(line.startswith('2890901044/Assemblies/CombatExtended.dll ') for line in self.builds()))

    def test_every_folder_the_build_file_names_is_looked_at(self):
        named = self.state.properties(ROOT)
        text = (ROOT / 'Directory.Build.targets').read_text(encoding='utf-8')
        self.assertEqual(set(re.findall(r'<(\w+Assemblies) Condition', text)) | {'WorkshopRoot'}, set(named))

    def test_the_mod_list_and_any_installed_mod_change_the_answer(self):
        self.put('game/Data/Core/Defs/A.xml', '<Defs />')
        self.put('workshop/1/Assemblies/A.dll', 'one')
        self.put('config/ModsConfig.xml', 'a')
        environ = {'RIMWORLD_PATH': str(self.top / 'game'), 'RIMWORLD_WORKSHOP_PATH': str(self.top / 'workshop'),
                   'RIMWORLD_CONFIG_PATH': str(self.top / 'config')}

        def answer():
            return self.state.mods(None, environ)
        seen = [answer()]
        self.assertEqual(len(seen[0]), 3)
        for name, text in (('config/ModsConfig.xml', 'a, b'), ('workshop/1/Assemblies/A.dll', 'longer'), ('game/Data/Core/Defs/B.xml', '<Defs />')):
            self.put(name, text)
            self.assertNotIn(answer(), seen, name)
            seen.append(answer())
        self.assertEqual(self.state.mods(None, {**environ, 'RIMWORLD_PATH': str(self.top / 'none')}), ['no game here'])


if __name__ == '__main__':
    unittest.main()
