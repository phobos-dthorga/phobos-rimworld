"""Every screen the screens run opens (GR3, config/game-runs.json) names classes, methods and files that exist.

The game passes over a screen it cannot open, with the reason, so a misspelt class would only show as "passed over" the morning after
a night run. This reads our source instead: each `tab`, `open` and class-named `select` is a class of ours in its namespace, an
`open` with a method names a static method of that class, a `mainTab` is a MainButtonDef of ours, a `thing` a ThingDef of ours with the
`stage` it is shown at, and each `code` glob matches a file.
"""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def classes():
    """{full class name: its source text} for every class in src/."""
    found = {}
    for path in (ROOT / 'src').rglob('*.cs'):
        text = path.read_text(encoding='utf-8', errors='replace')
        namespace = re.search(r'^namespace\s+([\w.]+)\s*;', text, re.M)
        for name in re.findall(r'\bclass\s+(\w+)', text):
            full = f'{namespace.group(1)}.{name}' if namespace else name
            found[full] = found.get(full, '') + text
    return found


def things():
    """{defName: how many stages it is built in} for every ThingDef in mods/."""
    found = {}
    for path in (ROOT / 'mods').rglob('*.xml'):
        text = path.read_text(encoding='utf-8', errors='replace')
        if '<ThingDef' not in text:
            continue
        for body in re.findall(r'<ThingDef\b.*?</ThingDef>', text, re.S):
            name = re.search(r'<defName>(\w+)</defName>', body)
            if name:
                staged = re.search(r'PhobosStagedBuildExtension">.*?<stages>(.*?)</stages>', body, re.S)
                found[name.group(1)] = staged.group(1).count('<personDays>') if staged else 0
    return found


class GameRunScreens(unittest.TestCase):
    def test_every_screen_names_what_exists(self):
        config = json.loads((ROOT / 'config' / 'game-runs.json').read_text(encoding='utf-8'))
        kind = next(k for k in config['kinds'] if k['name'] == 'screens')
        known = classes()
        buttons = {m for p in (ROOT / 'mods').rglob('*.xml') for m in re.findall(
            r'<MainButtonDef[^>]*>\s*<defName>(\w+)</defName>', p.read_text(encoding='utf-8', errors='replace'))}
        placed = things()
        problems = []
        for screen in kind['screens']:
            key = screen['key']
            for field in ('tab', 'select', 'open'):
                value = screen.get(field) or ''
                if '.' not in value:
                    continue
                type_name, _, method = value.partition(':')
                if type_name not in known:
                    problems.append(f'{key}: {field} names {type_name}, which is not a class of ours')
                elif method and not re.search(rf'public\s+static\s+[\w<>?,\s]+\s{method}\s*\(', known[type_name]):
                    problems.append(f'{key}: {type_name} has no public static {method}')
            if screen.get('mainTab') and screen['mainTab'] not in buttons:
                problems.append(f'{key}: no MainButtonDef of ours is named {screen["mainTab"]}')
            if screen.get('thing') and screen['thing'] not in placed:
                problems.append(f'{key}: no ThingDef of ours is named {screen["thing"]}')
            elif 'stage' in screen and not 0 <= screen['stage'] < placed.get(screen.get('thing'), 0):
                problems.append(f'{key}: {screen.get("thing")} has no picture with {screen["stage"]} stages standing before it is finished')
            for pattern in screen.get('code') or []:
                if not list(ROOT.glob(pattern)):
                    problems.append(f'{key}: its code {pattern} matches no file')
        self.assertEqual(problems, [], '\n'.join(problems))


if __name__ == '__main__':
    unittest.main()
