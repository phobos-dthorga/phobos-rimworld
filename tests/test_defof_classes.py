"""Every class of ours marked ``[DefOf]`` holds Def fields only, and every class named ``...DefOf`` is marked.

The game fills a ``[DefOf]`` class's static fields by name, for the class the attribute sits on. In Radio 0.458.0 a class of
text constants (``WarStage``) was put in between the attribute and ``GazetteDefOf``: the game then tried to bind thirteen strings
("System.String is not a Def", 26 errors at every start-up) and never bound the newspaper's nine Defs, so every action that named
one met a null (the fault-read of 16 Dec 2026, L1; fixed in Signals and Society 0.501.1).

This test reads our C# as text. A class marked ``[DefOf]`` may hold only static fields whose type ends in ``Def`` (and its static
constructor); a class whose static Def fields wait to be filled (``= null!``) must carry the attribute. A class that looks its
Defs up lazily by name (``RadarWatchDefOf``) needs no attribute.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CLASS = re.compile(r'((?:\[[^\]]*\]\s*)*)(?:public|internal)\s+static\s+class\s+(\w+)\s*\{')
WAITING = re.compile(r'(?:public|internal)\s+static\s+\w*Def\??\s+\w+\s*=\s*null!\s*;')
# A field, static or a constant (a C# constant is never written "static").
FIELD = re.compile(r'(?:public|internal|private)\s+(?:static\s+)?(?:readonly\s+)?(const\s+)?([\w.<>?]+)\s+(\w+)\s*[=;,]')


def strip_comments(text):
    text = re.sub(r'/\*.*?\*/', '', text, flags=re.S)
    return re.sub(r'(?<!:)//[^\n]*', '', text)


def body_at(text, open_brace):
    depth = 0
    for i in range(open_brace, len(text)):
        if text[i] == '{':
            depth += 1
        elif text[i] == '}':
            depth -= 1
            if depth == 0:
                return text[open_brace + 1:i]
    return text[open_brace + 1:]


def top_level(body):
    """The body's text outside nested braces, so a method's locals are never read as fields."""
    out, depth = [], 0
    for ch in body:
        if ch == '{':
            depth += 1
        elif ch == '}':
            depth -= 1
        elif depth == 0:
            out.append(ch)
    return ''.join(out)


def defof_classes():
    for path in (ROOT / 'src').rglob('*.cs'):
        if any(part in ('bin', 'obj') for part in path.parts):
            continue
        text = strip_comments(path.read_text(encoding='utf-8-sig'))
        for match in CLASS.finditer(text):
            marked = re.search(r'\[(?:RimWorld\.)?DefOf\]', match.group(1)) is not None
            yield path, match.group(2), marked, top_level(body_at(text, match.end() - 1))


class DefOfClasses(unittest.TestCase):
    def test_marked_classes_hold_defs_only(self):
        wrong = []
        for path, name, marked, body in defof_classes():
            if not marked:
                continue
            for field in FIELD.finditer(body):
                const, kind, field_name = field.groups()
                if const or not kind.rstrip('?').endswith('Def'):
                    wrong.append(f'{path.relative_to(ROOT)}: {name}.{field_name} ({kind})')
        self.assertEqual([], wrong, 'a [DefOf] class may hold only Def fields; move the attribute or the field')

    def test_classes_waiting_for_defs_are_marked(self):
        unmarked = [f'{path.relative_to(ROOT)}: {name}' for path, name, marked, body in defof_classes()
                    if not marked and WAITING.search(body)]
        self.assertEqual([], unmarked, 'a class of Def fields left null for the game needs [DefOf] on the line above it, or the game never binds it')


if __name__ == '__main__':
    unittest.main()
