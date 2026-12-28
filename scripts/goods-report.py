"""How the goods families sort a mod list's tradeable goods, and the input table its recipes give (docs/development/world-industry.md, IN10 and IN12).

Reads the patched-Defs file D'thorga Framework writes (dev mode, then a restart; see query-defs.py) and the families in
mods/PhobosFramework/Mods/World/Common/Defs/Phobos/WorldIndustry/GoodsFamilies.xml, and runs them through tools/GoodsReport, the program that compiles
the real rules from src/PhobosFramework/Rules (GoodsFamilyRule.cs, GoodsInputRule.cs). The rules are never written a second time here. Writes
nothing.

    python scripts/goods-report.py                      the share sorted, by what placed each good and by family; what is left over; the input table
    python scripts/goods-report.py --left 0             every good left over
    python scripts/goods-report.py --family PhobosGoods_Fuels    the goods of one family, with why each is there
    python scripts/goods-report.py --json               the program's whole answer

What this script adds is how the game's XML says what the game itself works out in play, and each is an approximation, labelled in the report:
which things are goods (tradeability, items and buildings that pack up), the game's implied "make" recipes (from each thing's recipeMaker and
cost list), what a choice of inputs allows (a filter's things and categories), and a thing's worth where its Def gives none (its costs and work,
as the game reckons a market value). In play the framework asks the game for each of these instead (src/PhobosFramework.World/WorldMap/GoodsFamilies.cs).
An offline report is not an in-game test.
"""
import argparse
from collections import Counter, defaultdict
import importlib.util
import json
from pathlib import Path
import re
import subprocess
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(Path(__file__).resolve().parent))
import _modkit  # noqa: E402  (the shared tools' import path)

FAMILIES_FILE = ROOT / 'mods' / 'PhobosFramework' / 'Mods' / 'World' / 'Common' / 'Defs' / 'Phobos' / 'WorldIndustry' / 'GoodsFamilies.xml'
TOOL = ROOT / 'tools' / 'GoodsReport'
FAMILY_TAG = 'Phobos.Framework.WorldMap.PhobosGoodsFamilyDef'
EXTENSION_CLASS = 'Phobos.Framework.WorldMap.PhobosGoodsFamilyExtension'
TECH_LEVELS = ['Undefined', 'Animal', 'Neolithic', 'Medieval', 'Industrial', 'Spacer', 'Ultra', 'Archotech']
TOWN_SIZES = ['Village', 'Town', 'LargeTown', 'City']
VALUE_PER_WORK = 0.0036       # the game's market value for each tick of work (StatWorker_MarketValue)
SMALL_VOLUME = 0.1            # what one unit of a small-volume material counts as (ThingDef.VolumePerUnit)
TRIAL = {'goods': 3171, 'sorted': 3034}   # the trial of 15 Dec 2026, by categories alone


def _patched_defs():
    """joint-fields.py's reader of the patched Defs, merged with their parents on asking: one reader for both reports."""
    spec = importlib.util.spec_from_file_location('joint_fields', Path(__file__).resolve().parent / 'joint-fields.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


# ---- The families ----

def read_families(path=FAMILIES_FILE, extra=()):
    """The families as the rules know them (PhobosGoodsFamilyDef.ToFigures), from our Def file and any family the patched Defs hold."""
    elements = [e for e in ET.parse(path).getroot() if e.tag == FAMILY_TAG and e.get('Abstract', '').lower() != 'true']
    seen = {(e.findtext('defName') or '').strip() for e in elements}
    elements += [e for e in extra if (e.findtext('defName') or '').strip() not in seen]
    families = []
    for e in elements:
        def items(tag):
            found = e.find(tag)
            return [] if found is None else [(li.text or '').strip() for li in found.findall('li') if (li.text or '').strip()]
        stand_ins = {}
        for li in e.findall('standIns/li'):
            stuff, good = (li.findtext('stuff') or '').strip(), (li.findtext('good') or '').strip()
            if stuff and good:
                stand_ins.setdefault(stuff, good)
        families.append({
            'key': (e.findtext('defName') or '').strip(),
            'label': (e.findtext('label') or '').strip(),
            'cargo': (e.findtext('cargo') or 'Made').strip(),
            'categories': items('categories'),
            'weakCategories': items('weakCategories'),
            'stuffCategories': items('stuffCategories'),
            'claims': items('claims'),
            'fuels': (e.findtext('fuels') or '').strip().lower() == 'true',
            'explosives': (e.findtext('explosives') or '').strip().lower() == 'true',
            'buildings': (e.findtext('buildings') or '').strip().lower() == 'true',
            'stuffStandIns': stand_ins,
            'makeShare': float(e.findtext('makeShare') or 0),
            'needShare': float(e.findtext('needShare') or 0),
            'leastPlace': TOWN_SIZES.index((e.findtext('leastPlace') or 'Village').strip()),
            'leastTech': TECH_LEVELS.index((e.findtext('leastTech') or 'Undefined').strip()),
            'groundYields': items('groundYields'),
        })
    return families


# ---- The goods and recipes, from the patched Defs ----

class World:
    """The patched Defs, read as the framework reads the game."""

    def __init__(self, defs, jf, families):
        self.defs, self.jf, self.families = defs, jf, families
        self.things = {name: defs.merged('ThingDef', name) for name in defs.by_type['ThingDef']}
        self.parents = {name: jf.text(defs.merged('ThingCategoryDef', name), 'parent') or None for name in defs.by_type['ThingCategoryDef']}
        self.in_category = defaultdict(set)       # a category, and every thing in it or below it
        for name, thing in self.things.items():
            for category in jf.items(thing, 'thingCategories'):
                seen = set()
                while category and category not in seen:
                    seen.add(category)
                    self.in_category[category].add(name)
                    category = self.parents.get(category)
        self.worths = {}

    def text(self, element, path):
        return self.jf.text(element, path)

    def items(self, element, path):
        return self.jf.items(element, path)

    def is_good(self, name):
        thing = self.things[name]
        thing_class = self.text(thing, 'thingClass')
        tradeable = self.text(thing, 'tradeability') != 'None'
        item = self.text(thing, 'category') == 'Item'
        packs = bool(self.text(thing, 'minifiedDef'))
        corpse = 'Corpse' in thing_class
        wrapper = 'Minified' in thing_class
        return tradeable and (item or packs) and not corpse and not wrapper    # GoodsSort.IsGood

    def stuff(self, name):
        return self.items(self.things[name], 'stuffProps/categories') if name in self.things else []

    def volume(self, name):
        thing = self.things.get(name)
        return SMALL_VOLUME if thing is not None and self.text(thing, 'smallVolume').lower() == 'true' else 1.0

    def number(self, element, path, default=0.0):
        try:
            return float(self.text(element, path) or default)
        except ValueError:
            return default

    def stand_in(self, kinds):
        for kind in kinds:                    # GoodsInputRule.StandInFor
            for family in self.families:
                if kind in family['stuffStandIns']:
                    return family['stuffStandIns'][kind]
        return None

    def stuff_goods(self, kinds):
        return [n for n, t in self.things.items() if set(self.items(t, 'stuffProps/categories')) & set(kinds)]

    def worth(self, name, depth=0):
        """A thing's market value: its Def's, or else its costs and work as the game reckons one, a stuffed thing made of its stand-in. [approximation]"""
        if name in self.worths:
            return self.worths[name]
        thing = self.things.get(name)
        if thing is None or depth > 8:
            return 0.0
        value = self.number(thing, 'statBases/MarketValue', -1.0)
        if value < 0.0:
            value = sum(self.worth(n, depth + 1) * c for n, c in self.cost_list(thing))
            stuff_count = self.number(thing, 'costStuffCount')
            stand_in = self.stand_in(self.items(thing, 'stuffCategories'))
            if stuff_count > 0 and stand_in:
                value += self.worth(stand_in, depth + 1) * stuff_count / self.volume(stand_in)
            work = self.number(thing, 'statBases/WorkToMake') or self.number(thing, 'statBases/WorkToBuild')
            value += work * VALUE_PER_WORK
        self.worths[name] = value
        return value

    def cost_list(self, thing):
        found = thing.find('costList')
        out = []
        for child in [] if found is None else found:
            if isinstance(child.tag, str):
                try:
                    out.append((child.tag, float(child.text or 0)))
                except ValueError:
                    pass
        return out

    def allowed(self, element):
        """What a filter allows: its things and every thing in its categories, less what it forbids. [approximation: special filters are not read]"""
        if element is None:
            return []
        names = set(self.items(element, 'thingDefs'))
        for category in self.items(element, 'categories'):
            names |= self.in_category.get(category, set())
        for category in self.items(element, 'disallowedCategories'):
            names -= self.in_category.get(category, set())
        names -= set(self.items(element, 'disallowedThingDefs'))
        return sorted(n for n in names if n in self.things)

    def inputs(self):
        """What the game's input table needs: every recipe with a product, its benches and its ingredients; the implied "make" recipes; cost lists."""
        recipes, benches, made = [], defaultdict(list), set()
        users = defaultdict(list)
        for name, thing in self.things.items():
            for recipe in self.items(thing, 'recipes'):
                users[recipe].append(name)
        for name in self.defs.by_type['RecipeDef']:
            recipe = self.defs.merged('RecipeDef', name)
            products = recipe.find('products')
            first = next((p for p in ([] if products is None else products) if isinstance(p.tag, str)), None)
            if first is None or first.tag not in self.things:
                continue
            getter = 'nutrition' if 'Nutrition' in self.text(recipe, 'ingredientValueGetterClass') else 'volume'
            ingredients = [{'allowed': self.allowed(li.find('filter')), 'count': self.number(li, 'count'), 'getter': getter}
                           for li in recipe.findall('ingredients/li')]
            recipes.append({'product': first.tag, 'count': float(first.text or 1), 'inputs': ingredients})
            benches[first.tag] += self.items(recipe, 'recipeUsers') + users.get(name, [])
            made.add(first.tag)
        for name, thing in self.things.items():
            maker = thing.find('recipeMaker')
            has_cost = thing.find('costList') is not None or self.number(thing, 'costStuffCount') > 0
            if maker is None and (name in made or not has_cost or not self.is_good(name)):
                continue
            ingredients = [{'allowed': [n], 'count': c, 'getter': 'units' if maker is None else 'volume'} for n, c in self.cost_list(thing)]
            stuff_count = self.number(thing, 'costStuffCount')
            if stuff_count > 0:
                kinds = self.items(thing, 'stuffCategories')
                if maker is None:
                    stand_in = self.stand_in(kinds)
                    if stand_in:
                        ingredients.append({'allowed': [stand_in], 'count': stuff_count / self.volume(stand_in), 'getter': 'units'})
                else:
                    # The material its worth is reckoned with (GoodsFamilies.StuffFor), else the game's choice among them all.
                    stand_in = self.stand_in(kinds)
                    ingredients.append({'allowed': [stand_in] if stand_in else self.stuff_goods(kinds), 'count': stuff_count, 'getter': 'volume'})
            if not ingredients:
                continue
            count = self.number(maker, 'productCount', 1.0) if maker is not None else 1.0
            recipes.append({'product': name, 'count': count or 1.0, 'inputs': ingredients})
            if maker is not None:
                benches[name] += self.items(maker, 'recipeUsers')
        return recipes, benches

    def fuels(self):
        """Every thing some machine burns: in the fuel filter of a refuelable part on a power plant or on something that gives off heat (a
        generator, a stove, a campfire, a heater). Many mods use the refuel part as a loading slot (a missile silo, a satellite launcher), so
        a refuel part alone is not burning. As GoodsFamilies.Burns reads the game."""
        out = set()
        for thing in self.things.values():
            comps = thing.findall('comps/li')
            burns = any('HeatPusher' in (c.get('Class') or '') or
                        ('CompProperties_Power' in (c.get('Class') or '') and 'PowerPlant' in self.text(c, 'compClass')) for c in comps)
            if not burns:
                continue
            for comp in comps:
                if 'Refuelable' in (comp.get('Class') or ''):
                    out.update(self.allowed(comp.find('fuelFilter')))
        return out

    def turret_ammunition(self):
        """Every thing a vehicle's turret loads (Vehicle Framework's VehicleTurretDef ammunition), as GoodsFamilies.TurretAmmunition reads it."""
        out = set()
        for name in self.defs.by_type.get('Vehicles.VehicleTurretDef', {}):
            out.update(self.allowed(self.defs.merged('Vehicles.VehicleTurretDef', name).find('ammunition')))
        return out

    def extension(self, thing):
        for li in thing.findall('modExtensions/li'):
            if li.get('Class') == EXTENSION_CLASS:
                return (li.findtext('family') or '').strip() or None
        return None

    def input(self):
        recipes, benches = self.inputs()
        fuels = self.fuels()
        ammunition = self.turret_ammunition()
        goods = [n for n in self.things if self.is_good(n)]
        wanted = set(goods)
        for recipe in recipes:
            wanted.add(recipe['product'])
            for ingredient in recipe['inputs']:
                wanted.update(ingredient['allowed'])
        return {
            'families': self.families,
            'parents': self.parents,
            'goods': [{
                'name': n,
                'extension': self.extension(self.things[n]),
                'categories': self.items(self.things[n], 'thingCategories'),
                'stuffCategories': self.stuff(n),
                'fuel': n in fuels,
                'explosive': n in ammunition or any('CompProperties_Explosive' in (c.get('Class') or '') for c in self.things[n].findall('comps/li')),
                'building': self.text(self.things[n], 'category') == 'Building',
                'benches': sorted(set(benches.get(n, []))),
            } for n in goods],
            'things': {n: {
                'worth': self.worth(n),
                'mass': self.number(self.things[n], 'statBases/Mass', 1.0),
                'stuff': self.stuff(n),
                'nutrition': self.number(self.things[n], 'statBases/Nutrition'),
                'volume': self.volume(n),
            } for n in sorted(wanted) if n in self.things},
            'recipes': recipes,
        }


# ---- The program, and the report ----

def run_tool(payload):
    """tools/GoodsReport's answer, building it first when it is missing or older than the rules."""
    dll = TOOL / 'bin' / 'net10.0' / 'GoodsReport.dll'
    sources = [TOOL / 'Program.cs', TOOL / 'GoodsReport.csproj', *sorted((ROOT / 'src' / 'PhobosFramework' / 'Rules').glob('Goods*.cs'))]
    if not dll.is_file() or any(s.stat().st_mtime > dll.stat().st_mtime for s in sources):
        built = subprocess.run(['dotnet', 'build', str(TOOL / 'GoodsReport.csproj'), '--nologo', '-v', 'q'], capture_output=True, text=True)
        if built.returncode != 0:
            raise RuntimeError('tools/GoodsReport did not build:\n' + built.stdout[-2000:] + built.stderr[-2000:])
    done = subprocess.run(['dotnet', str(dll)], input=json.dumps(payload), capture_output=True, text=True, encoding='utf-8')
    if done.returncode != 0:
        raise RuntimeError('tools/GoodsReport failed:\n' + done.stderr[-2000:])
    return json.loads(done.stdout)


def share(part, whole):
    return f'{100.0 * part / whole:.1f}' if whole else '0.0'


def report(payload, answer, out, left=40, family=None, dump=None, written=''):
    sorted_goods = answer['sorted']
    labels = {f['key']: f['label'] for f in payload['families']}
    cargo = {f['key']: f['cargo'] for f in payload['families']}
    total = len(sorted_goods)
    placed = [g for g in sorted_goods if g['family']]
    reasons = Counter(g['reason'] for g in sorted_goods)
    firm = sum(reasons[r] for r in ('Extension', 'Claim', 'Category', 'Stuff'))
    print(f'# Goods families over the mod list{f" ({written})" if written else ""}', file=out)
    print('', file=out)
    if dump:
        print(f'From {dump}. Offline: the rules are the real ones, the reading of the Defs an approximation (see the foot).', file=out)
        print('', file=out)
    print(f'**{len(placed)} of {total} tradeable goods sorted ({share(len(placed), total)} in 100)**; {total - len(placed)} left over.', file=out)
    by_categories = firm + reasons['WeakCategory']
    print(f'By the firm means alone (extension, claim, category, material): {firm} ({share(firm, total)} in 100); with the broad '
          f'categories too, as the trial of 15 Dec 2026 counted: {by_categories} ({share(by_categories, total)} in 100), where the trial had '
          f'{TRIAL["sorted"]} of {TRIAL["goods"]} ({share(TRIAL["sorted"], TRIAL["goods"])} in 100).', file=out)
    print('', file=out)
    print('| What placed it | Goods | In 100 |', file=out)
    print('| --- | --- | --- |', file=out)
    for reason in ('Extension', 'Claim', 'Category', 'Stuff', 'Fuel', 'Explosive', 'WeakCategory', 'Bench', 'Building', 'None'):
        if reasons[reason]:
            print(f'| {reason} | {reasons[reason]} | {share(reasons[reason], total)} |', file=out)
    print('', file=out)
    by_family = Counter(g['family'] for g in placed)
    print('| Family | Cargo | Goods | Of which by a broad category or as a building |', file=out)
    print('| --- | --- | --- | --- |', file=out)
    for f in payload['families']:
        weak = sum(1 for g in placed if g['family'] == f['key'] and g['reason'] in ('WeakCategory', 'Building'))
        print(f'| {f["label"]} | {f["cargo"]} | {by_family[f["key"]]} | {weak} |', file=out)
    print('', file=out)
    if family:
        print(f'## {labels.get(family, family)}', file=out)
        print('', file=out)
        for g in sorted((g for g in placed if g['family'] == family), key=lambda g: (g['reason'], g['name'])):
            print(f'- {g["name"]} ({g["reason"]})', file=out)
        print('', file=out)
    goods_by_name = {g['name']: g for g in payload['goods']}
    left_over = [g['name'] for g in sorted_goods if not g['family']]
    print(f'## Left over ({len(left_over)})', file=out)
    print('', file=out)
    by_category = Counter((goods_by_name[n]['categories'] or ['(no category)'])[0] for n in left_over)
    print('By first category: ' + ', '.join(f'{c} {n}' for c, n in by_category.most_common()), file=out)
    print('', file=out)
    shown = left_over if not left else left_over[:left]
    print(', '.join(shown) + ('' if len(shown) == len(left_over) else f', and {len(left_over) - len(shown)} more (--left 0 for all)'), file=out)
    print('', file=out)
    print(f'## The input table ({answer["recipes"]} recipes; {answer["choices"]} inputs were a choice, read as one good)', file=out)
    print('', file=out)
    print('| Family | Recipes | Mostly needs (in 100 of the inputs\' worth) | Weight in to out | Work adds | Silver a kg |', file=out)
    print('| --- | --- | --- | --- | --- | --- |', file=out)
    for row in sorted(answer['table'], key=lambda r: -r['recipes']):
        needs = ', '.join(f'{labels.get(k, "unsorted") if k else "unsorted"} {round(100 * v)}'
                          for k, v in list(row['shares'].items())[:3])
        print(f'| {labels.get(row["family"], row["family"])} | {row["recipes"]} | {needs} | {row["weightInOut"]} | '
              f'{round(100 * row["workShare"])} in 100 | {row["worthPerKilogram"]} |', file=out)
    print('', file=out)
    print('**Approximations**: which things are goods, the implied recipes, what a filter allows and a worth the Def does not give are read '
          'from the XML, as the game would work them out; in play the framework asks the game. Game weights and worths are the game\'s, '
          'not the world\'s. Cargo kinds by family: ' + ', '.join(f'{labels[k]} {v}' for k, v in cargo.items()) + '.', file=out)


def main(argv=None):
    parser = argparse.ArgumentParser(description='How the goods families sort a mod list, from the patched Defs.')
    parser.add_argument('--dump', help='the patched-Defs file (default: where D\'thorga Framework writes it)')
    parser.add_argument('--families', default=str(FAMILIES_FILE), help='the families\' Def file')
    parser.add_argument('--left', type=int, default=40, help='how many goods left over to name (0: all)')
    parser.add_argument('--family', help='list one family\'s goods, by its defName')
    parser.add_argument('--json', action='store_true', help='the program\'s whole answer, as JSON')
    args = parser.parse_args(argv)
    _modkit.ensure()
    if hasattr(sys.stdout, 'reconfigure'):
        sys.stdout.reconfigure(encoding='utf-8', errors='replace')
    if args.dump:
        dump = Path(args.dump)
    else:
        import deploy
        from phobos_modkit.games.rimworld import paths
        dump = Path(paths.patched_defs_path(settings_file=deploy.SETTINGS_FILE))
    if not dump.is_file():
        print(f'No patched-Defs file at {dump}: have the game write one (dev mode, D\'thorga Framework\'s settings, then a restart).', file=sys.stderr)
        return 2
    jf = _patched_defs()
    defs = jf.Defs(dump)
    extra = [defs.merged(FAMILY_TAG, n) for n in defs.by_type.get(FAMILY_TAG, {})]
    families = read_families(Path(args.families), extra)
    payload = World(defs, jf, families).input()
    answer = run_tool(payload)
    if args.json:
        json.dump(answer, sys.stdout, indent=1)
        return 0
    with open(dump, encoding='utf-8', errors='replace') as head:
        found = re.search(r'written="([^"]+)"', head.read(2000))
    written = f'Defs written {found.group(1)}' if found else ''
    report(payload, answer, sys.stdout, left=args.left, family=args.family, dump=dump, written=written)
    return 0


if __name__ == '__main__':
    sys.exit(main())
