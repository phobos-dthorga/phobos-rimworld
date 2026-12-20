"""Every field a saving class of ours holds is saved, or says why not (gate review item 7, 13 Dec 2026;
docs/development/gate-improvements.md).

A class of ours that saves (it has ExposeData, PostExposeData or CompExposeData) and holds a field its save never names
loses that field at every load: a timer starts again, work done is lost, a state falls back to its default. Nothing shows it
until a player loads a save and something is quietly not as it was.

A field is taken as saved when the save method, or any method or property of the same type that it reaches (a helper it
calls, a property it reads), passes it by ref (as every Scribe_*.Look does) or calls its own ExposeData. Only naming it there
is not enough: a save that only reads a field, or a helper that only uses one, saves nothing. It is taken as not meant to be saved when:

- it is static or const;
- it carries Verse's [Unsaved] attribute;
- its comment, or the comment over the group of fields it is declared in (fields straight under one another, with no blank
  line), says so: "not saved", "never kept", "a cache", "worked out again", "made again" and the like;
- config/saved-fields.json lists it, or its whole type (one saved some other way), with why.

A readonly field is checked too: a readonly list is usually filled by the save, which names it.

It also counts a field the save copies into a local it saves (a dictionary saved as a list of lines), and a field with a helper
of its own that saves it (hunt.Expose(...)).

The C# is read with phobos-modkit's declaration scanner (phobos_modkit.code.scan), not a compiler, so a field is found by
the words of its declaration. Not checked: a subclass that adds fields without a save method of its own, and a field saved
under another name by a helper in another type (the config's types are for those).

A next game would need its own save method names and marker (Unity's [NonSerialized], say): SAVERS, MARKER and SAYS below.
"""
import json
import re
import sys
import unittest
from collections import defaultdict
from dataclasses import dataclass
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'scripts'))
import _modkit  # noqa: E402  (the shared tools' import path)

_modkit.ensure()
from phobos_modkit.code import scan  # noqa: E402

CONFIG = ROOT / 'config' / 'saved-fields.json'
SAVERS = ('ExposeData', 'PostExposeData', 'CompExposeData')
MARKER = re.compile(r'\[\s*(?:Verse\.)?Unsaved\b')
SAYS = re.compile(r"(?i)\b(?:not|never|nor|isn't|aren't)\b[^.;]{0,50}\b(?:saved|kept|stored)\b|\bunsaved\b|\bcache[ds]?\b"
                  r"|\bworked out (?:again|anew)|\bmade again\b|\brebuilt\b|\bremade\b|\btransient\b")
STATIC = re.compile(r'\b(?:static|const)\b')
NAME = re.compile(r'@?([A-Za-z_]\w*)')
STATEMENT = re.compile(r'^(?:foreach|for|if|while|return|switch|using|lock|var|yield)\b')
COMMENT = re.compile(r'^\s*(?://|/\*|\*|\[)')
# How a save names what it saves: by ref (every Scribe_*.Look, and a helper given the field), or the field's own save called.
SAVED_BY = re.compile(r'\bref\s+(?:this\s*\.\s*)?@?(\w+)')
EXPOSED = re.compile(r'\b(\w+)\s*\??\s*\.\s*(?:Post)?Expose\w*\s*\(')
# A local the save fills from fields before saving it ("lines = places.Values.Select(ToLine).ToList();"), or a field filled back
# from one after a load ("places = lines.ToDictionary(...)").
ASSIGNED = re.compile(r'(?:\bvar\s+|\b[\w<>,\[\]?. ]+\s+)?\b(\w+)\s*(?:\?\?)?=(?![=>])\s*([^;]+);')


@dataclass(frozen=True)
class Unsaved:
    type: str           # the type's own name, nested types as Outer.Inner's last part
    field: str
    file: str
    line: int

    @property
    def key(self):
        return f'{self.type}.{self.field}'

    def __str__(self):
        return f'{self.file}:{self.line}  {self.key}'


def short(owner):
    return owner.rsplit('.', 1)[-1]


def _depth_split(text, at=','):
    """text split at `at` outside brackets."""
    parts, depth, start = [], 0, 0
    for index, char in enumerate(text):
        if char in '<([{':
            depth += 1
        elif char in '>)]}':
            depth = max(0, depth - 1)
        elif char == at and depth == 0:
            parts.append(text[start:index])
            start = index + 1
    parts.append(text[start:])
    return parts


def field_names(declaration_text):
    """Every name one field declaration declares ("int a = 1, b;" declares a and b)."""
    text = scan.ATTRIBUTES.sub('', ' '.join(declaration_text.split())).rstrip(';').strip()
    names = []
    for part in _depth_split(text):
        head = _depth_split(part, '=')[0]
        found = NAME.findall(scan.outside_brackets(head))
        if found:
            names.append(found[-1])
    return names


def _comment_over(raw, start, field_lines):
    """The comment and attributes over a field's line, through the group of fields straight above it, and its own trailing
    comment."""
    said, index = [], start - 2
    own = raw[start - 1]
    if '//' in own:
        said.append(own.split('//', 1)[1])
    while index >= 0:
        line = raw[index]
        if not line.strip():
            break
        if COMMENT.match(line):
            said.append(line)
        elif index + 1 in field_lines:
            if '//' in line:
                said.append(line.split('//', 1)[1])
        else:
            break
        index -= 1
    return ' '.join(said)


def unsaved_fields(files, listed_types=frozenset(), listed_fields=frozenset()):
    """Every field of a saving type in files ({path: text}) that nothing saves or excuses."""
    members = defaultdict(list)        # owner -> [(declaration, path, raw lines, blanked lines)]
    field_lines = defaultdict(set)     # path -> lines a field declaration starts on
    for path, text in files.items():
        raw = text.split('\n')
        blanked = scan.blank(text).split('\n')
        for declaration in scan.declarations(text):
            members[declaration.owner].append((declaration, path, raw, blanked))
            if declaration.kind == 'field':
                field_lines[path].update(range(declaration.start, declaration.end + 1))
    found = []
    for owner, declared in members.items():
        bodies, properties = defaultdict(str), {}
        for declaration, _, _, blanked in declared:
            if declaration.kind in ('method', 'property', 'indexer'):
                bodies[declaration.name] += '\n'.join(blanked[declaration.start - 1:declaration.end]) + '\n'
            if declaration.kind == 'property':
                properties[declaration.name] = '\n'.join(blanked[declaration.start - 1:declaration.end])
        if not any(saver in bodies for saver in SAVERS) or short(owner) in listed_types:
            continue
        reached, waiting, saved = set(), [s for s in SAVERS if s in bodies], ''
        while waiting:
            name = waiting.pop()
            if name in reached:
                continue
            reached.add(name)
            saved += bodies[name]
            waiting += [word for word in set(re.findall(r'\b\w+\b', bodies[name])) if word in bodies and word not in reached]
        said_words = set(SAVED_BY.findall(saved)) | set(EXPOSED.findall(saved))
        # Followed until nothing new is said: the saving bodies are joined in set order, which changes with Python's hash seed, so
        # one pass found a chain (a saved field set from another, set from a third) only when its links came in order.
        assignments = [(target, set(re.findall(r'\b\w+\b', value))) for target, value in ASSIGNED.findall(saved)]
        grew = True
        while grew:
            grew = False
            for target, words in assignments:
                if target in said_words and not words <= said_words:
                    said_words |= words
                    grew = True
        # A property saved (Book.ExposeData(), ref through a property's field) stands for the fields its getter names.
        for name in [word for word in said_words if word in properties]:
            said_words |= set(re.findall(r'\b\w+\b', properties[name]))
        for declaration, path, raw, blanked in declared:
            if declaration.kind != 'field':
                continue
            text = '\n'.join(blanked[declaration.start - 1:declaration.end])
            head = _depth_split(scan.ATTRIBUTES.sub('', ' '.join(text.split())), '=')[0]
            if STATIC.search(head) or STATEMENT.match(head.strip()):
                continue
            attributes = '\n'.join(raw[declaration.start - 1:declaration.end])
            over = _comment_over(raw, declaration.start, field_lines[path])
            if MARKER.search(attributes) or MARKER.search(over) or SAYS.search(over):
                continue
            for name in field_names(text):
                if name in said_words or f'{short(owner)}.{name}' in listed_fields:
                    continue
                found.append(Unsaved(short(owner), name, path, declaration.start))
    return sorted(found, key=lambda each: (each.file, each.line, each.field))


def code_files(root=ROOT):
    return {path.relative_to(root).as_posix(): path.read_text(encoding='utf-8-sig')
            for path in sorted((root / 'src').rglob('*.cs')) if not {'obj', 'bin'} & set(path.relative_to(root).parts)}


def config(path=CONFIG):
    data = json.loads(path.read_text(encoding='utf-8'))
    return data.get('types', {}), data.get('fields', {})


class SavedFields(unittest.TestCase):
    def test_every_field_of_a_saving_class_is_saved_or_says_why_not(self):
        types, fields = config()
        found = unsaved_fields(code_files(), frozenset(types), frozenset(fields))
        self.assertFalse(found, 'A field of a class that saves is never named by its save, so it is lost at every load. Save it '
                         '(Scribe_Values.Look(ref field, "name") and the like), or, when it is worked out again after a load, '
                         'mark it [Unsaved] or say "not saved" in its comment, or list it in config/saved-fields.json with '
                         'why:\n' + '\n'.join(f'  {each}' for each in found))

    def test_every_listed_field_and_type_still_excuses_something(self):
        types, fields = config()
        everything = unsaved_fields(code_files())
        open_types = {each.type for each in everything}
        open_fields = {each.key for each in everything}
        stale = sorted([name for name in types if name not in open_types] + [key for key in fields if key not in open_fields])
        self.assertFalse(stale, 'config/saved-fields.json lists what is now saved, marked or gone; take it out:\n  '
                         + '\n  '.join(stale))

    def test_every_entry_says_why(self):
        types, fields = config()
        empty = sorted(name for name, why in {**types, **fields}.items() if not str(why).strip())
        self.assertFalse(empty, 'An entry of config/saved-fields.json with no reason: ' + ', '.join(empty))


SAMPLE = '''
namespace Ours;
public class Box : IExposable
{
    int kept;
    float lost;
    [Unsaved] Material? material;
    /// <summary>The figures, worked out again after a load.</summary>
    float power = 1f;
    float fuel = 1f;

    bool alone;
    static int count;
    const int Most = 3;
    public int a = 1, b;
    readonly List<int> list = new();
    int helped; // not saved: asked of the map each hour
    Dictionary<int, string> places = new();
    Hunt hunt = new();
    public void ExposeData()
    {
        Scribe_Values.Look(ref kept, "kept");
        Scribe_Values.Look(ref a, "a");
        Helper();
        List<string> lines = places.Values.ToList();
        Scribe_Collections.Look(ref lines, "places", LookMode.Value);
        hunt.Expose("hunt");
        if (Scribe.mode == LoadSaveMode.PostLoadInit && alone) { }
    }
    void Helper() => Scribe_Collections.Look(ref list, "list");
}
public class Plain
{
    int never;
}
'''


class SavedFieldRules(unittest.TestCase):
    def found(self, text=SAMPLE, **listed):
        return [each.key for each in unsaved_fields({'src/Box.cs': text}, **listed)]

    def test_a_field_its_save_never_names_is_found(self):
        self.assertEqual(['Box.lost', 'Box.alone', 'Box.b'], self.found())

    def test_a_helper_the_save_calls_counts_as_the_save(self):
        self.assertNotIn('Box.list', self.found())
        self.assertNotIn('Box.hunt', self.found())

    def test_a_field_saved_through_a_local_copy_counts(self):
        self.assertNotIn('Box.places', self.found())

    def test_a_comment_covers_the_fields_straight_under_it_up_to_a_blank_line(self):
        found = self.found()
        self.assertNotIn('Box.power', found)
        self.assertNotIn('Box.fuel', found)
        self.assertIn('Box.alone', found)

    def test_marks_statics_and_classes_that_never_save_are_left_alone(self):
        found = self.found()
        for left in ('Box.material', 'Box.count', 'Box.Most', 'Box.helped', 'Plain.never'):
            self.assertNotIn(left, found)

    def test_the_list_excuses_a_field_or_a_whole_type(self):
        self.assertEqual(['Box.alone', 'Box.b'], self.found(listed_fields=frozenset({'Box.lost'})))
        self.assertEqual([], self.found(listed_types=frozenset({'Box'})))

    def test_a_comp_saves_in_post_expose_data(self):
        text = ('public class CompX : ThingComp\n{\n    int ticks;\n    int lost;\n    public override void PostExposeData()\n'
                '    {\n        Scribe_Values.Look(ref ticks, "t");\n    }\n}\n')
        self.assertEqual(['CompX.lost'], self.found(text))


if __name__ == '__main__':
    if sys.argv[1:] == ['list']:
        for each in unsaved_fields(code_files()):
            print(each)
    else:
        unittest.main()
