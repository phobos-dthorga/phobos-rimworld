"""Which field of joint research every project in the owner's game is in, worked out offline as the radio framework does, and how well.

Reads the patched-Defs file D'thorga Framework writes (dev mode, then a restart; see query-defs.py) and the fields in
mods/PhobosRadioFramework/Common/Defs/Radio/JointFields.xml. Writes nothing. Two ways of sorting:

- score: the way Radio sorts since 0.473.0 (JointFields.cs; docs/development/radio-data-links.md, DL89): every kind of evidence
  casts one vote of its own weight, shared between the fields it points to, and the field with most votes wins. The kinds: what it
  unlocks; the architect tabs and thing categories of what it unlocks, learned from the pinned projects' things; its name; its
  description; its neighbours in the tree; the other projects on its research tab. Too little evidence, and it is general. Its weights are JointFieldVoteFigures' defaults
  (src/PhobosFramework/Rules/EvidenceVoteRule.cs); tests/test_joint_fields.py holds the two together.
- cascade: the way Radio sorted before 0.473.0, kept for comparison: a pin by name; else what it unlocks, or its own name and its
  tab's; else its neighbours in the tree; else its tab's, where four in ten of the tab share one.

Pinned projects (the game's, its expansions' and ours) are the answers both are graded against: each is sorted as if it had no pin.

    python scripts/joint-fields.py                      grades of both, and where they disagree on projects with no pin
    python scripts/joint-fields.py explain PhobosResearch_CrudeDistillation    every vote for one project
    python scripts/joint-fields.py --set name=2 --set least=1                  try other weights

The game's own flags (is it food, a weapon, a work table) are read from the XML as closely as it allows: an approximation,
labelled as such in the report. An offline sorting is not an in-game test.
"""
import argparse
from collections import Counter, defaultdict
import copy
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(Path(__file__).resolve().parent))
import _modkit  # noqa: E402  (the shared tools' import path)

FIELDS_FILE = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Defs' / 'Radio' / 'JointFields.xml'
PATCHED_DEFS = ('PhobosPatchedDefs', 'PatchedDefs.xml')
TAB_LENDS_FROM = 0.4   # the old cascade's JointFields.TabLendsFrom
# JointFieldVoteFigures' defaults [A]: each is the whole of one kind of evidence's vote; least is what the winner needs, learnFrom what a tab needs to lean.
WEIGHTS = {'unlocks': 2.0, 'learned': 1.5, 'name': 2.5, 'description': 1.5, 'neighbours': 0.75, 'tab': 0.5, 'least': 0.75, 'learnFrom': 3}
THING_TAGS = ('ThingDef', 'Vehicles.VehicleDef', 'Vehicles.VehicleBuildDef')


# ---- The Defs ----

class Defs:
    """The patched Defs, merged with their parents on asking."""

    def __init__(self, path):
        root = ET.parse(path).getroot()
        self.named, self.by_type = {}, defaultdict(dict)
        for element in root:
            if not isinstance(element.tag, str):
                continue
            if element.get('Name'):
                self.named[(element.tag, element.get('Name'))] = element
                self.named.setdefault(('*', element.get('Name')), element)
            name = (element.findtext('defName') or '').strip()
            if name and element.get('Abstract', '').lower() != 'true':
                self.by_type[element.tag][name] = element
        self.cache = {}

    def merged(self, tag, name):
        key = (tag, name)
        if key not in self.cache:
            element = self.by_type[tag].get(name)
            self.cache[key] = None if element is None else self.merge(element)
        return self.cache[key]

    def merge(self, element):
        chain, at, seen = [element], element, set()
        while at.get('ParentName') and at.get('ParentName') not in seen:
            seen.add(at.get('ParentName'))
            parent = self.named.get((at.tag, at.get('ParentName')))
            if parent is None:
                parent = self.named.get(('*', at.get('ParentName')))
            if parent is None:
                break
            chain.insert(0, parent)
            at = parent
        from phobos_modkit.games.rimworld.def_lookup import merge
        return merge(chain) if len(chain) > 1 else copy.deepcopy(element)

    def things(self):
        for tag in THING_TAGS:
            for name in self.by_type[tag]:
                yield tag, name, self.merged(tag, name)


def text(element, path):
    return (element.findtext(path) or '').strip() if element is not None else ''


def items(element, path):
    found = element.find(path) if element is not None else None
    return [] if found is None else [(li.text or '').strip() for li in found.findall('li') if (li.text or '').strip()]


def words_of(*names):
    """Small letters, a space before every word: "SolarGenerator" is " solar generator " (JointFields.WordsOf)."""
    out = [' ']
    for name in names:
        before = ' '
        for each in name or '':
            new_word = each.isupper() and before.islower()
            if (not each.isalpha() or new_word) and out[-1] != ' ':
                out.append(' ')
            if each.isalpha():
                out.append(each.lower())
            before = each
        out.append(' ')
    return ''.join(out)


# ---- The fields ----

class Test:
    def __init__(self, li):
        self.kinds = items(li, 'kinds')
        self.categories = set(items(li, 'categories'))
        self.designations = set(items(li, 'designations'))
        self.words = items(li, 'words')
        self.whole_words = items(li, 'wholeWords')
        self.weight = float(text(li, 'weight') or 1)

    def says(self, words):
        """A word from its start ("pump" finds "pumps"); a whole word only as itself ("engine" never finds "engineering")."""
        return any(' ' + word in words for word in self.words) or any(' ' + word + ' ' in words for word in self.whole_words)


class Field:
    def __init__(self, element):
        self.name = text(element, 'defName')
        self.label = text(element, 'label')
        self.order = int(text(element, 'order') or 0)
        self.projects = items(element, 'projects')
        self.tests = [Test(li) for li in element.find('tests').findall('li')] if element.find('tests') is not None else []


def read_fields(path=FIELDS_FILE):
    fields = [Field(element) for element in ET.parse(path).getroot()]
    return sorted(fields, key=lambda field: (field.order, field.name))


# ---- What a thing is, by the game's flags, read from XML (approximate) ----

def is_true(element, path):
    return text(element, path).lower() == 'true'


def kind_of(tag, thing, kind):
    if tag == 'TerrainDef':
        return kind == 'Floor'
    if tag == 'RecipeDef':
        return kind == 'Surgery' and re.search(r'Surgery|Install|Remove|Implant|Administer', text(thing, 'workerClass')) is not None
    ingestible, drug = thing.find('ingestible'), text(thing, 'ingestible/drugCategory') not in ('', 'None')
    cls = thing.get('Class') or ''
    return {
        'Plant': thing.find('plant') is not None,
        'Food': ingestible is not None and not drug and thing.find('plant') is None and (float(text(thing, 'statBases/Nutrition') or 0) > 0),
        'Medicine': thing.find('statBases/MedicalPotency') is not None,
        'Drug': drug,
        'BodyPart': is_true(thing, 'isTechHediff'),
        'Weapon': text(thing, 'category') == 'Item' and (thing.find('verbs') is not None or thing.find('tools') is not None) and thing.find('apparel') is None,
        'Turret': thing.find('building/turretGunDef') is not None,
        'Apparel': thing.find('apparel') is not None,
        'Power': any(li.get('Class') == 'CompProperties_Battery' or 'PowerPlant' in text(li, 'compClass') for li in thing.findall('comps/li')),
        'Bench': 'WorkTable' in text(thing, 'thingClass'),
        'Vehicle': tag != 'ThingDef' or cls.split('.')[-1].startswith('Vehicle'),
    }.get(kind, False)


class World:
    """Every shareable project, what each unlocks, the categories, and the fields."""

    def __init__(self, defs, fields):
        self.fields = fields
        self.order = {field.name: index for index, field in enumerate(fields)}
        self.pins = {}
        for field in fields:
            for name in field.projects:
                self.pins.setdefault(name, field.name)
        self.projects = {}
        for name, element in defs.by_type['ResearchProjectDef'].items():
            merged = defs.merged('ResearchProjectDef', name)
            if float(text(merged, 'baseCost') or 0) > 0 and merged.find('knowledgeCategory') is None:
                self.projects[name] = merged
        self.tabs = {name: text(defs.merged('ResearchTabDef', name), 'label') for name in defs.by_type['ResearchTabDef']}
        self.category_parent = {name: text(defs.merged('ThingCategoryDef', name), 'parent') for name in defs.by_type['ThingCategoryDef']}
        self.unlocks = defaultdict(list)   # project -> [(tag, thing)]
        for tag, name, thing in defs.things():
            for project in items(thing, 'researchPrerequisites') + items(thing, 'plant/sowResearchPrerequisites'):
                self.unlocks[project].append((tag, thing))
            maker = thing.find('recipeMaker')
            if maker is not None:   # the recipes the game makes from a thing's own recipe maker
                for project in items(maker, 'researchPrerequisites') + ([text(maker, 'researchPrerequisite')] if text(maker, 'researchPrerequisite') else []):
                    self.unlocks[project].append((tag, thing))
        for name in defs.by_type['TerrainDef']:
            floor = defs.merged('TerrainDef', name)
            for project in items(floor, 'researchPrerequisites'):
                self.unlocks[project].append(('TerrainDef', floor))
        for name in defs.by_type['RecipeDef']:
            recipe = defs.merged('RecipeDef', name)
            needed = items(recipe, 'researchPrerequisites') + ([text(recipe, 'researchPrerequisite')] if text(recipe, 'researchPrerequisite') else [])
            if not needed:
                continue
            products = recipe.find('products')
            made = [] if products is None else [defs.merged('ThingDef', child.tag) for child in products if isinstance(child.tag, str)]
            for project in needed:
                if made:
                    self.unlocks[project].extend(('ThingDef', thing) for thing in made if thing is not None)
                elif kind_of('RecipeDef', recipe, 'Surgery'):
                    self.unlocks[project].append(('RecipeDef', recipe))
        for project, found in self.unlocks.items():
            seen = set()
            self.unlocks[project] = [(tag, thing) for tag, thing in found if id(thing) not in seen and not seen.add(id(thing))]
        self.by_tab = defaultdict(list)
        for name, project in self.projects.items():
            self.by_tab[text(project, 'tab')].append(name)
        self.followers = defaultdict(list)
        for name, project in self.projects.items():
            for needed in self.needs(name):
                self.followers[needed].append(name)
        self.own = {name: self.work_out(name) for name in self.projects}
        self.learned = self.learn()

    def needs(self, name):
        project = self.projects.get(name)
        return items(project, 'prerequisites') + items(project, 'hiddenPrerequisites') if project is not None else []

    def categories(self, thing):
        out = set()
        for category in items(thing, 'thingCategories'):
            seen = set()
            while category and category not in seen:
                seen.add(category)
                out.add(category)
                category = self.category_parent.get(category, '')
        return out

    def best(self, field, tag, thing, words):
        best = 0.0
        for test in field.tests:
            if test.weight <= best:
                continue
            passes = any(kind_of(tag, thing, kind) for kind in test.kinds)
            passes = passes or (test.designations and text(thing, 'designationCategory') in test.designations)
            passes = passes or (tag != 'TerrainDef' and tag != 'RecipeDef' and bool(test.categories & self.categories(thing)))
            if passes or test.says(words):
                best = test.weight
        return best

    def unlock_scores(self, name):
        scores = Counter()
        for tag, thing in self.unlocks.get(name, []):
            words = words_of(text(thing, 'defName'), text(thing, 'label'))
            for field in self.fields:
                score = self.best(field, tag, thing, words)
                if score > 0:
                    scores[field.name] += score
        return scores

    def word_scores(self, words):
        scores = Counter()
        for field in self.fields:
            score = sum(test.weight for test in field.tests if test.says(words))
            if score > 0:
                scores[field.name] = score
        return scores

    def top(self, scores):
        if not scores:
            return None
        return min(scores, key=lambda field: (-scores[field], self.order[field]))

    def work_out(self, name):
        scores = self.unlock_scores(name)
        if not scores:
            project = self.projects[name]
            scores = self.word_scores(words_of(name, text(project, 'label')) + words_of(text(project, 'tab'), self.tabs.get(text(project, 'tab'), '')))
        return self.top(scores)

    def settled(self, name, hide=None):
        return (self.pins.get(name) if name != hide else None) or self.own.get(name)

    def most(self, fields):
        found = Counter(field for field in fields if field)
        return self.top(found)

    # -- the cascade --

    def cascade(self, name, hide=None):
        if name != hide and name in self.pins:
            return self.pins[name], 'pin'
        if self.own.get(name):
            return self.own[name], 'own'
        near = self.most(self.settled(each, hide) for each in self.needs(name) + self.followers.get(name, []))
        if near:
            return near, 'neighbours'
        tab = text(self.projects[name], 'tab')
        fields = [self.settled(each, hide) for each in self.projects if text(self.projects[each], 'tab') == tab]
        fields = [field for field in fields if field]
        lent = self.most(fields)
        if lent and fields.count(lent) >= TAB_LENDS_FROM * len(fields):
            return lent, 'tab'
        return None, 'general'

    # -- the score --

    def learn(self):
        """Which field each architect tab and thing category leans to, from the things pinned projects unlock."""
        learned = defaultdict(Counter)
        for name, field in self.pins.items():
            for key in self.keys_of(name):
                learned[key][field] += 1
        return learned

    def keys_of(self, name):
        keys = []
        for tag, thing in self.unlocks.get(name, []):
            if text(thing, 'designationCategory'):
                keys.append(('tab', text(thing, 'designationCategory')))
            keys.extend(('category', category) for category in self.categories(thing))
        return keys

    @staticmethod
    def shares(scores):
        total = sum(scores.values())
        return {field: value / total for field, value in scores.items()} if total > 0 else {}

    def votes(self, name, weights, hide=None):
        """Each kind of evidence's vote, shared between the fields it points to."""
        project = self.projects[name]
        own_keys = Counter(self.keys_of(name)) if name == hide else Counter()
        learned = Counter()
        for key in self.keys_of(name):
            counts = self.learned.get(key, Counter()).copy()
            if name == hide and name in self.pins:
                counts[self.pins[name]] -= own_keys[key]   # never learn from the project being graded
            counts = +counts
            if sum(counts.values()) >= weights['learnFrom']:
                for field, share in self.shares(counts).items():
                    learned[field] += share
        near = Counter(self.settled(each, hide) for each in self.needs(name) + self.followers.get(name, []))
        near.pop(None, None)
        tab = Counter(self.settled(each, hide) for each in self.by_tab.get(text(project, 'tab'), []) if each != name)
        tab.pop(None, None)
        evidence = {
            'unlocks': self.unlock_scores(name),
            'learned': learned,
            'name': self.word_scores(words_of(name, text(project, 'label'))),
            'description': self.word_scores(words_of(text(project, 'description'))),
            'neighbours': near,
            'tab': tab,
        }
        return {kind: {field: share * weights[kind] for field, share in self.shares(scores).items()} for kind, scores in evidence.items()}

    def score(self, name, weights, hide=None):
        if name != hide and name in self.pins:
            return self.pins[name], 'pin'
        total = Counter()
        for vote in self.votes(name, weights, hide).values():
            total.update(vote)
        best = self.top(total)
        return (best, 'score') if best and total[best] >= weights['least'] else (None, 'general')


# ---- Reports ----

def label(world, field):
    return next((each.label for each in world.fields if each.name == field), 'general')


def grade(world, weights, out):
    groups = {'the game and its expansions': [n for n in world.pins if n in world.projects and not n.startswith('Phobos')],
              'ours': [n for n in world.pins if n in world.projects and n.startswith('Phobos')]}
    out.write('# Joint research fields, worked out offline\n\n')
    out.write(f'{len(world.projects)} shareable projects; {sum(len(v) for v in groups.values())} pinned. Each pinned project is sorted as if it had no pin, '
              'and graded against its pin. The game\'s flags are read from XML, an approximation.\n\n')
    out.write('| Pinned projects | How many | Cascade right | Score right | Cascade general | Score general |\n| --- | --- | --- | --- | --- | --- |\n')
    misses = []
    for group, names in groups.items():
        right_c = right_s = general_c = general_s = 0
        for name in names:
            c, _ = world.cascade(name, hide=name)
            s, _ = world.score(name, weights, hide=name)
            right_c += c == world.pins[name]
            right_s += s == world.pins[name]
            general_c += c is None
            general_s += s is None
            if s != world.pins[name]:
                misses.append((name, world.pins[name], c, s))
        out.write(f'| {group} | {len(names)} | {right_c} | {right_s} | {general_c} | {general_s} |\n')
    unpinned = [name for name in world.projects if name not in world.pins]
    differ, general_c, general_s = [], 0, 0
    for name in sorted(unpinned):
        c, how = world.cascade(name)
        s, _ = world.score(name, weights)
        general_c += c is None
        general_s += s is None
        if c != s:
            differ.append((name, text(world.projects[name], 'label'), c, how, s))
    out.write(f'\n**Other mods\' projects, with no pin: {len(unpinned)}.** General (no field): {general_c} by the cascade, {general_s} by the score. '
              f'They differ on {len(differ)}.\n\n')
    out.write('## Pinned projects the score gets wrong\n\n| Project | Pinned | Cascade | Score |\n| --- | --- | --- | --- |\n')
    for name, pin, c, s in sorted(misses):
        out.write(f'| {name} | {label(world, pin)} | {label(world, c)} | {label(world, s)} |\n')
    out.write('\n## Unpinned projects where the two differ\n\n| Project | Label | Cascade (how) | Score |\n| --- | --- | --- | --- |\n')
    for name, text_label, c, how, s in differ:
        out.write(f'| {name} | {text_label} | {label(world, c)} ({how}) | {label(world, s)} |\n')


def explain(world, name, weights, out):
    if name not in world.projects:
        out.write(f'{name} is not a shareable project in this game.\n')
        return
    out.write(f'# {name} ({text(world.projects[name], "label")})\n\n')
    out.write(f'Pinned: {label(world, world.pins.get(name))}. Cascade without its pin: {label(world, world.cascade(name, hide=name)[0])} '
              f'({world.cascade(name, hide=name)[1]}). Score without its pin: {label(world, world.score(name, weights, hide=name)[0])}.\n\n')
    out.write(f'Unlocks: {", ".join(text(thing, "label") or text(thing, "defName") for _, thing in world.unlocks.get(name, [])) or "nothing a test can read"}.\n\n')
    out.write('| Evidence | Votes |\n| --- | --- |\n')
    for kind, vote in world.votes(name, weights, hide=name).items():
        shown = ', '.join(f'{label(world, field)} {value:.2f}' for field, value in sorted(vote.items(), key=lambda pair: -pair[1])) or 'none'
        out.write(f'| {kind} | {shown} |\n')


def main(argv=None):
    parser = argparse.ArgumentParser(description='Joint research fields, worked out offline from the patched Defs.')
    parser.add_argument('report', nargs='?', default='grade', choices=('grade', 'explain'))
    parser.add_argument('project', nargs='?', help='for explain: a project\'s defName')
    parser.add_argument('--dump', help='the patched-Defs file (default: where D\'thorga Framework writes it)')
    parser.add_argument('--set', action='append', default=[], metavar='NAME=NUMBER', help=f'a weight of the score: {", ".join(WEIGHTS)}')
    args = parser.parse_args(argv)
    _modkit.ensure()
    if hasattr(sys.stdout, 'reconfigure'):
        sys.stdout.reconfigure(encoding='utf-8', errors='replace')
    weights = dict(WEIGHTS)
    for pair in args.set:
        key, _, value = pair.partition('=')
        if key not in weights:
            parser.error(f'no weight {key}')
        weights[key] = float(value)
    if args.dump:
        dump = Path(args.dump)
    else:
        import deploy
        from phobos_modkit.games.rimworld import paths
        dump = Path(paths.config_path(None, None, deploy.SETTINGS_FILE)).parent.joinpath(*PATCHED_DEFS)
    if not dump.is_file():
        print(f'No patched-Defs file at {dump}: have the game write one (dev mode, D\'thorga Framework\'s settings, then a restart).', file=sys.stderr)
        return 2
    world = World(Defs(dump), read_fields())
    if args.report == 'explain':
        explain(world, args.project or '', weights, sys.stdout)
    else:
        grade(world, weights, sys.stdout)
    return 0


if __name__ == '__main__':
    sys.exit(main())
