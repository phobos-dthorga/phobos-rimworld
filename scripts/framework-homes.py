"""Who uses what of D'thorga Framework's core, where each folder of it belongs, and whether new code went to the right mod.

The owner, 28 Dec 2026: "The Framework mod has become the dumping ground for all new code in general and we need to change
that." The core (src/PhobosFramework) is loaded for every player of every mod of ours, so it holds only what two of our mods
or more use; a mod's own code lives in that mod (src/AGENTS.md, "A mod's own code lives in that mod";
docs/development/framework-homes.md). This tool answers the questions that rule asks, from the code itself:

    python scripts/framework-homes.py list                 each folder: its home, its size, and which mods use it
    python scripts/framework-homes.py folder WorldMap      one folder, file by file: who uses each
    python scripts/framework-homes.py rules                the core's game-free rules, sorted by who uses them
    python scripts/framework-homes.py check                the gate's check (config/gate.json, "framework homes")
    python scripts/framework-homes.py check --write        take files that have left the core out of the table's baseline
    python scripts/framework-homes.py list --part "vehicle part"      the same reading of a part of the Framework
    python scripts/framework-homes.py folder Hulls --part "vehicle part"
    python scripts/framework-homes.py rules --part "vehicle part"
    python scripts/framework-homes.py sort --part "vehicle part"      a part's files by the one mod they are for
    python scripts/framework-homes.py defs --part "vehicle part"      the same with the part's own Defs read too
    python scripts/framework-homes.py defs --part "vehicle part" --why CompPhobosSonar      whose one Def or file is, and what names it

A part of the Framework (the vehicle part, the world part, the plants part: the table's "parts") is read as the core is: who
uses each of its files. Its own tie-in projects and its own XML are the part itself, never a second user, and are shown apart.
"defs" reads the part's own Defs as well (scripts/_framework_defs.py says how): which of them one mod's vehicles and buildings alone name,
and so which code is one mod's though the part's own Defs name it. It is a report, and nothing moves by it.
The check is of the core alone; a part's folders have no homes in the table until the owner has chosen them
(docs/development/framework-homes.md, slice fh-s8).

What the check refuses:
- a folder of the core with no row in config/framework-homes.json (give it a home and say why);
- a file new to the core that one mod alone uses, or that sits in a folder whose home is another mod: it goes in that mod;
- a file new to the core that every player would pay for (a game, world or map component, a start-up class, a Harmony
  patch) with no reason given under "shared";
- a baseline entry whose file has gone (run it with --write);
- a folder whose home is another mod while the core's own Defs name its classes, with nothing said of those Defs: what they
  make (a building on every player's menu) would go with the code, which is the owner's choice, never a silent one. The row
  says what becomes of them in "coreDefs".

"Uses" is read from the source: a type of the core counts as used by a file when its name is a word there and the file can see
its namespace (a using, a full name, or a namespace it sits inside), and by a mod's XML when the XML names it in full. The
core's own XML is never a second user, and is shown apart ("Core's own Defs"): it is what every player gets from the core. It is
approximate in one known way: two types of one name in one namespace are not told apart. It reads through phobos-modkit's
tree, so the commit guard can ask it about what is staged ("atCommit").

What a next game would need: the reading is of C# and RimWorld's XML; the table and the rule are game-free. A game with one
shared library (Project Zomboid's PhobosLib) would give its own reader of "who uses this file".
"""
import argparse
from collections import defaultdict
import json
from pathlib import Path
import re
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _framework_defs  # noqa: E402  (a part's own Defs, read with its code)
import _modkit  # noqa: E402  (the shared tools' import path)

_modkit.ensure()
from phobos_modkit.gate import tree  # noqa: E402

ROOT = Path(__file__).resolve().parents[1]
TABLE = "config/framework-homes.json"
CORE = "core"
OWN = "its own tie-ins"   # a part's own tie-in projects, read for that part
ANY = "(nobody)"          # a file nothing outside its own ring of files uses

DECLARED = re.compile(r"\b(?:class|struct|interface|enum|record)\s+([A-Z][A-Za-z0-9_]*)")
NAMESPACE = re.compile(r"^\s*namespace\s+([A-Za-z0-9_.]+)", re.M)
USING = re.compile(r"^\s*(?:global\s+)?using\s+(?:static\s+)?([A-Za-z0-9_.]+)\s*;", re.M)
PROJECT_USING = re.compile(r"<Using\s+Include=\"([A-Za-z0-9_.]+)\"")
WORD = re.compile(r"[A-Za-z_][A-Za-z0-9_]*")
COMMENT = re.compile(r"//[^\n]*|/\*.*?\*/", re.S)
FULL_NAME = re.compile(r"Phobos(?:\.[A-Za-z0-9_]+)+")
# What every player pays for once the assembly is loaded: the game makes one of each component for every game, world or map,
# runs every start-up class, and a Harmony patch changes the game's own method.
ALWAYS_RUNS = re.compile(r":\s*(?:GameComponent|WorldComponent|MapComponent)\b|\[StaticConstructorOnStartup\]|\[HarmonyPatch\b")


class TableError(RuntimeError):
    pass


def load_table(files):
    if not files.is_file(TABLE):
        raise TableError(f"{TABLE} is missing")
    return json.loads(files.read_text(TABLE))


def family_of(project, table):
    """The mod a project of src/ belongs to, by the table's 'families' (first match wins); its own name otherwise."""
    for family, prefixes in table["families"].items():
        if any(project == p or project.startswith(p + ".") for p in prefixes):
            return family
    return project


def strip(text):
    return COMMENT.sub("", text)


class Reading:
    """Everything read once: what the core declares, and who uses each of its files. With a part named, the part is read in
    the core's place: its own tie-in projects and XML are then itself ('its own'), as the core's root XML is the core."""

    def __init__(self, files, table, part=None):
        self.table = table
        self.part = part
        self.core = (table["parts"][part]["path"] if part else table["core"]).rstrip("/") + "/"
        self.name = part or "core"
        self.declared = defaultdict(set)   # (namespace, type) -> core files (relative to the core)
        self.by_name = defaultdict(set)    # type -> namespaces
        self.lines = {}                    # core file -> lines
        self.always = set()                # core files with something every player pays for
        self.users = defaultdict(lambda: defaultdict(int))        # core file -> family -> files using it
        self.core_users = defaultdict(lambda: defaultdict(int))   # core file -> core folder using it -> files
        self.core_defs = defaultdict(set)  # core file -> the core's own XML files that name it (what every player gets)
        self.file_users = defaultdict(set)  # core file -> the other core files that use it
        self._read(files)
        self.own_defs = {rel for rel, names in self.core_defs.items() if names}

    @staticmethod
    def folder(rel):
        return rel.split("/")[0] if "/" in rel else "(root)"

    def _uses(self, text, extra_usings=()):
        code = strip(text)
        visible = set(USING.findall(code)) | set(extra_usings)
        match = NAMESPACE.search(code)
        if match:
            bits = match.group(1).split(".")
            visible.update(".".join(bits[:i]) for i in range(1, len(bits) + 1))
        found = set()
        for word in set(WORD.findall(code)):
            for namespace in self.by_name.get(word, ()):
                if namespace in visible or f"{namespace}.{word}" in code:
                    found.add((namespace, word))
        return found

    def _read(self, files):
        core_texts = {}
        for name in files.glob(self.core + "**/*.cs"):
            rel = name[len(self.core):]
            if rel.startswith(("obj/", "bin/")):
                continue
            text = files.read_text(name, encoding="utf-8-sig")
            core_texts[rel] = text
            self.lines[rel] = text.count("\n") + 1
            code = strip(text)
            if ALWAYS_RUNS.search(code):
                self.always.add(rel)
            match = NAMESPACE.search(code)
            namespace = match.group(1) if match else ""
            for kind in set(DECLARED.findall(code)):
                self.declared[(namespace, kind)].add(rel)
                self.by_name[kind].add(namespace)
        # The core's own files using each other, by folder.
        for rel, text in core_texts.items():
            mine = self.folder(rel)
            for key in self._uses(text):
                for target in self.declared[key]:
                    if target != rel:
                        self.core_users[target][mine] += 1
                        self.file_users[target].add(rel)
        # Every other project of ours, and the example mods other authors copy from.
        source = self.table.get("source", "src").rstrip("/") + "/"
        seen_projects = {}
        for name in files.glob(source + "**/*.cs", "examples/**/*.cs"):
            if name.startswith(self.core) or "/obj/" in name or "/bin/" in name:
                continue
            if name.startswith(source):
                project = name[len(source):].split("/")[0]
                family = family_of(project, self.table)
                if self.part and family == self.part:
                    family = OWN
                if project not in seen_projects:
                    seen_projects[project] = self._project_usings(files, source + project)
                extra = seen_projects[project]
            else:
                family, extra = "examples", ()
            for key in self._uses(files.read_text(name, encoding="utf-8-sig"), extra):
                for target in self.declared[key]:
                    self.users[target][family] += 1
        # XML naming a core class in full: a mod's Defs and patches. The Framework's own root XML is the core itself: never a
        # second user, but kept apart, since a Def there is something every player gets (a building, a job, a map kind).
        for name in files.glob("mods/**/*.xml", "examples/**/*.xml"):
            family = self._xml_family(name)
            text = files.read_text(name, encoding="utf-8-sig")
            if "Phobos." not in text:
                continue
            for full in set(FULL_NAME.findall(text)):
                namespace, _, kind = full.rpartition(".")
                for target in self.declared.get((namespace, kind), ()):
                    if family is None:
                        self.core_defs[target].add(name.rsplit("/", 1)[-1])
                    else:
                        self.users[target][family] += 1

    @staticmethod
    def _project_usings(files, folder):
        found = set()
        for name in files.glob(folder + "/*.csproj"):
            found.update(PROJECT_USING.findall(files.read_text(name, encoding="utf-8-sig")))
        return found

    def _xml_family(self, name):
        bits = name.split("/")
        if bits[0] == "examples":
            return "examples"
        mod = bits[1]
        if mod != self.table["coreMod"]:
            return mod
        if "Mods" in bits[2:5]:
            tie_in = bits[bits.index("Mods", 2) + 1]
            family = self.table.get("coreModParts", {}).get(tie_in, f"{mod} [{tie_in}]")
            # A part's own Defs are the part: what its players get, never a second user.
            return None if self.part and family == self.part else family
        # Read for a part, the core's root XML is another user of it: the core, which must never name a part.
        return "core" if self.part else None

    def home(self, folder):
        if self.part:
            return CORE
        row = self.table["folders"].get(folder)
        return row["home"] if row else None

    def sole_mod(self, rel, seen=None):
        """The one mod a file is for, or None: every direct user is that mod, and every other file of the library that uses it
        is that mod's too. Worked through the files that use it, so a helper only a submarine's files call counts as hers."""
        seen = seen if seen is not None else {}
        if rel in seen:
            return seen[rel]
        seen[rel] = ANY     # a ring of files using each other decides nothing by itself
        mods = set(self.users.get(rel, {}))
        if OWN in mods or "core" in mods or rel in self.own_defs:
            seen[rel] = None
            return None
        mods = self.standing_alone(mods)
        for other in self.file_users.get(rel, ()):
            answer = self.sole_mod(other, seen)
            if answer is None:
                seen[rel] = None
                return None
            if answer is not ANY:
                mods.add(answer)
        mods = self.standing_alone(mods)
        seen[rel] = next(iter(mods)) if len(mods) == 1 else (ANY if not mods else None)
        return seen[rel]

    def standing_alone(self, mods):
        """Of these mods, those that need none of the others: Industry needs Signals and Society, so what only those two use
        is Signals and Society's, not the core's (the table's 'needs')."""
        needs = self.table.get("needs", {})
        return {mod for mod in mods if not any(other in mods for other in needs.get(mod, ()))}

    def interested(self, rel):
        """The mods a core file is there for: those that use it directly, and the homes of the core folders that do; then only
        those of them that stand alone. For a part, its own tie-ins count as the part itself, as its other folders do."""
        mods = set(self.users.get(rel, {}))
        core_homes = OWN in mods
        mods.discard(OWN)
        for folder in self.core_users.get(rel, {}):
            if folder == self.folder(rel):
                continue
            home = self.home(folder)
            if home in (None, CORE):
                core_homes = True
            else:
                mods.add(home)
        return self.standing_alone(mods), core_homes

    def folders(self):
        return sorted({self.folder(rel) for rel in self.lines})

    def folder_core_defs(self, folder):
        """The core's own XML files that name a class of this folder."""
        found = set()
        for rel, names in self.core_defs.items():
            if self.folder(rel) == folder:
                found.update(names)
        return sorted(found)


def check(files, table, reading, write=False):
    problems = []
    folders = reading.folders()
    for folder in folders:
        if folder not in table["folders"]:
            problems.append(f"{reading.core}{folder}/ has no row in {TABLE}: give it a home (\"core\", or the mod it is for) and "
                            "say why. A folder new to the core needs two of our mods using it.")
    for folder, row in table["folders"].items():
        if folder not in folders:
            problems.append(f"{TABLE} has a row for {folder}, which the core no longer holds: take the row out.")
            continue
        names = reading.folder_core_defs(folder)
        if row.get("home") != CORE and names and not row.get("coreDefs"):
            problems.append(f"{TABLE} gives {folder}/ the home {row.get('home')}, and the core's own Defs name its classes "
                            f"({', '.join(names[:4])}{' ...' if len(names) > 4 else ''}): what those Defs make is every player's "
                            "today. Say in the row's \"coreDefs\" what becomes of them (they move with the code, on the owner's "
                            "word, or they stay and the code is reached another way), or give the folder the home \"core\".")
    baseline = set(table["baseline"])
    shared = {row["path"]: row for row in table.get("shared", [])}
    gone = sorted(baseline - set(reading.lines))
    if gone and write:
        table["baseline"] = sorted(baseline - set(gone))
        (ROOT / TABLE).write_text(json.dumps(table, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
        print(f"Took {len(gone)} file(s) that left the core out of the baseline in {TABLE}.")
    elif gone:
        problems.append(f"{len(gone)} file(s) in {TABLE}'s baseline have left the core ({', '.join(gone[:4])}"
                        f"{' ...' if len(gone) > 4 else ''}): run python scripts/framework-homes.py check --write, and commit the table.")
    for path in sorted(shared):
        if path not in reading.lines:
            problems.append(f"{TABLE} lists {path} under \"shared\", and the core does not hold it: take the entry out.")
    for rel in sorted(set(reading.lines) - baseline):
        if rel in shared:
            continue
        folder = reading.folder(rel)
        home = reading.home(folder)
        where = f"{reading.core}{rel}"
        if home not in (None, CORE):
            problems.append(f"{where} is new, and {folder}/ belongs to {home}: put the file in that mod's own code. "
                            f"The core takes only what two of our mods use (src/AGENTS.md). If code still in the core must "
                            f"call it before the folder moves, add it to \"shared\" in {TABLE} saying so.")
            continue
        mods, core_homes = reading.interested(rel)
        if len(mods) == 1 and not core_homes:
            only = next(iter(mods))
            problems.append(f"{where} is new, and only {only} uses it: put it in that mod's own code. If a second mod is about "
                            f"to use it, add it to \"shared\" in {TABLE} with the two mods and why.")
        elif rel in reading.always:
            problems.append(f"{where} is new and every player pays for it (a component the game makes for each game, world or "
                            f"map, a start-up class or a Harmony patch): put it in the mod it is for, or add it to \"shared\" in "
                            f"{TABLE} saying why every mod needs it and what it costs when unused.")
    return problems


def describe(mods):
    return ", ".join(f"{name}:{count}" for name, count in sorted(mods.items(), key=lambda kv: (-kv[1], kv[0]))) or "-"


def folder_rows(reading):
    rows = []
    for folder in reading.folders():
        mine = [rel for rel in reading.lines if reading.folder(rel) == folder]
        mods = defaultdict(int)
        core_folders = defaultdict(int)
        for rel in mine:
            for family in reading.users.get(rel, {}):
                mods[family] += 1
            for other in reading.core_users.get(rel, {}):
                if other != folder:
                    core_folders[other] += 1
        row = reading.table["folders"].get(folder, {}) if not reading.part else {"home": reading.part}
        rows.append({"folder": folder, "home": row.get("home", "?"), "kind": row.get("kind", ""), "why": row.get("why", ""),
                     "files": len(mine), "lines": sum(reading.lines[rel] for rel in mine),
                     "always": sum(1 for rel in mine if rel in reading.always),
                     "mods": dict(mods), "coreFolders": dict(core_folders), "coreDefs": reading.folder_core_defs(folder)})
    return rows


def cmd_list(reading, args):
    rows = sorted(folder_rows(reading), key=lambda row: (row["home"] != CORE, row["home"], -row["lines"]))
    if args.home:
        rows = [row for row in rows if row["home"].lower() == args.home.lower()]
    if args.json:
        print(json.dumps(rows, indent=1))
        return 0
    print(f"# The Framework's {reading.name}, folder by folder\n")
    print("Mods: how many of the folder's files each mod uses. Always: files every player pays for (components, start-up, patches). "
          "Own Defs: the XML files of its own that name the folder's classes, which every player of it gets.\n")
    print("| Folder | Home | Files | Lines | Always | Used by (files) | Own folders using it | Own Defs |")
    print("| --- | --- | ---: | ---: | ---: | --- | --- | --- |")
    for row in rows:
        print(f"| {row['folder']} | {row['home']} | {row['files']} | {row['lines']} | {row['always']} | {describe(row['mods'])} | "
              f"{', '.join(sorted(row['coreFolders'])) or '-'} | {', '.join(row['coreDefs']) or '-'} |")
    totals = defaultdict(lambda: [0, 0])
    for row in rows:
        totals[row["home"]][0] += row["files"]
        totals[row["home"]][1] += row["lines"]
    print("\n| Home | Files | Lines |\n| --- | ---: | ---: |")
    for home, (count, lines) in sorted(totals.items(), key=lambda kv: -kv[1][1]):
        print(f"| {home} | {count} | {lines} |")
    return 0


def cmd_folder(reading, args):
    wanted = [rel for rel in sorted(reading.lines) if reading.folder(rel).lower() == args.name.lower()]
    if not wanted:
        print(f"The {reading.name} has no folder {args.name}. Its folders: {', '.join(reading.folders())}")
        return 1
    row = reading.table["folders"].get(reading.folder(wanted[0]), {}) if not reading.part else {"home": reading.part}
    print(f"# {reading.folder(wanted[0])}: home {row.get('home', '?')}. {row.get('why', '')}\n")
    if row.get("coreDefs"):
        print(f"The core's own Defs that name it: {row['coreDefs']}\n")
    print("| File | Lines | Always | Used by (files) | Own folders using it | Own Defs | For one mod |")
    print("| --- | ---: | --- | --- | --- | --- | --- |")
    seen = {}
    for rel in wanted:
        others = {f: n for f, n in reading.core_users.get(rel, {}).items() if f != reading.folder(rel)}
        sole = reading.sole_mod(rel, seen)
        print(f"| {rel} | {reading.lines[rel]} | {'yes' if rel in reading.always else ''} | {describe(reading.users.get(rel, {}))} | "
              f"{describe(others)} | {', '.join(sorted(reading.core_defs.get(rel, ()))) or '-'} | {sole if sole and sole != ANY else ''} |")
    return 0


def cmd_sort(reading, args):
    """A library's files by the one mod they are for: what could go to that mod, as far as the code tells."""
    seen = {}
    groups = defaultdict(lambda: defaultdict(list))
    for rel in sorted(reading.lines):
        sole = reading.sole_mod(rel, seen)
        key = "(several mods, its own tie-ins or its own Defs)" if sole is None else "(nothing outside itself)" if sole == ANY else sole
        groups[key][reading.folder(rel)].append(rel)
    if args.json:
        print(json.dumps({key: {folder: names for folder, names in folders.items()} for key, folders in groups.items()}, indent=1))
        return 0
    print(f"# The Framework's {reading.name}, by the one mod each file is for\n")
    print("A file is for one mod when every project and Def that uses it is that mod's (or a mod that needs it), and so is every "
          "other file here that uses it. Its own tie-ins and its own Defs keep a file where it is. Read from the code: it says "
          "what could move, never what should.\n")
    print("| For | Files | Lines | Always |\n| --- | ---: | ---: | ---: |")
    for key, folders in sorted(groups.items(), key=lambda kv: -sum(len(v) for v in kv[1].values())):
        names = [rel for rels in folders.values() for rel in rels]
        print(f"| {key} | {len(names)} | {sum(reading.lines[rel] for rel in names)} | {sum(1 for rel in names if rel in reading.always)} |")
    for key, folders in sorted(groups.items()):
        if key.startswith("(several") or (args.mod and args.mod.lower() not in key.lower()):
            continue
        print(f"\n## {key}\n")
        for folder, names in sorted(folders.items()):
            print(f"- **{folder}** ({len(names)}, {sum(reading.lines[rel] for rel in names)} lines): "
                  + ", ".join(rel.rsplit("/", 1)[-1][:-3] for rel in names))
    return 0


def cmd_defs(files, reading, args):
    """A part's Defs and code by the one mod they are for, with the part's own Defs read."""
    rules = reading.table["parts"][reading.part].get("defs", {}) if reading.part else {}
    if not rules:
        print(f"framework homes: {TABLE} says nothing of the Defs of {reading.part or 'the core'}: give a part (--part) with \"defs\", which says "
              "which kinds of Def reach players with nobody naming them.")
        return 1
    read = _framework_defs.Defs(files, reading, rules, strip, family_of, OWN)
    if args.why:
        rows = read.explain(args.why)
        if args.json:
            print(json.dumps(rows, indent=1))
            return 0 if rows else 1
        return _framework_defs.print_why(rows, args.why)
    found = read.report()
    if args.json:
        print(json.dumps(found, indent=1))
    else:
        _framework_defs.print_report(found, reading.name, args.mod)
    return 0


def cmd_rules(reading, args):
    groups = defaultdict(lambda: [0, 0, []])
    for rel in sorted(reading.lines):
        if reading.folder(rel) != "Rules":
            continue
        mods, core_homes = reading.interested(rel)
        key = " + ".join(sorted(mods) + ([reading.name] if core_homes else [])) or "(other rules only, or nothing)"
        group = groups[key]
        group[0] += 1
        group[1] += reading.lines[rel]
        group[2].append(rel[len("Rules/"):-3])
    print(f"# The {reading.name}'s rules, by who they are for\n")
    print("A rule is for the mods that use it, and for the home of each folder beside it that does.\n")
    print("| For | Files | Lines |\n| --- | ---: | ---: |")
    for key, (count, lines, _names) in sorted(groups.items(), key=lambda kv: -kv[1][1]):
        print(f"| {key} | {count} | {lines} |")
    if args.names:
        for key, (_count, _lines, names) in sorted(groups.items(), key=lambda kv: -kv[1][1]):
            if args.names.lower() in key.lower():
                print(f"\n**{key}**: {', '.join(names)}")
    return 0


def cmd_check(files, table, reading, args):
    problems = check(files, table, reading, write=args.write)
    for problem in problems:
        print(problem)
    if problems:
        print(f"\nframework homes: {len(problems)} problem(s). The rule and its reasons: src/AGENTS.md, "
              "\"A mod's own code lives in that mod\"; docs/development/framework-homes.md.")
        return 1
    print(f"framework homes: {len(reading.lines)} core files in {len(reading.folders())} folders, each with a home; "
          f"{len(set(reading.lines) - set(table['baseline']))} new since the baseline, all with two users or a reason.")
    return 0


def main(argv=None):
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    sub = parser.add_subparsers(dest="command", required=True)
    listing = sub.add_parser("list", help="each folder: its home, its size, and which mods use it")
    listing.add_argument("--home", help="only folders with this home")
    listing.add_argument("--json", action="store_true")
    one = sub.add_parser("folder", help="one folder, file by file")
    one.add_argument("name")
    rules = sub.add_parser("rules", help="the core's rules, sorted by who uses them")
    rules.add_argument("--names", help="also name the files of each group whose users contain this word")
    sorting = sub.add_parser("sort", help="a library's files by the one mod they are for")
    sorting.add_argument("--mod", help="only the groups whose mod contains this word")
    sorting.add_argument("--json", action="store_true")
    defs = sub.add_parser("defs", help="a part's files and its own Defs by the one mod they are for")
    defs.add_argument("--mod", help="only the mods whose name contains this word")
    defs.add_argument("--why", metavar="NAME", help="one Def or code file by name: whose it is, and everything that names it")
    defs.add_argument("--json", action="store_true")
    for each in (listing, one, rules, sorting, defs):
        each.add_argument("--part", help="read this part of the Framework in the core's place (the table's 'parts': \"vehicle part\")")
    checking = sub.add_parser("check", help="the gate's check")
    checking.add_argument("--write", action="store_true", help="take files that have left the core out of the baseline")
    args = parser.parse_args(argv)
    files = tree.at(ROOT)
    try:
        table = load_table(files)
    except (TableError, ValueError) as error:
        print(f"framework homes: {error}")
        return 1
    part = getattr(args, "part", None)
    if part and part not in table.get("parts", {}):
        print(f"framework homes: {TABLE} names no part {part!r}. Its parts: {', '.join(table.get('parts', {})) or 'none'}")
        return 1
    reading = Reading(files, table, part)
    if args.command == "list":
        return cmd_list(reading, args)
    if args.command == "folder":
        return cmd_folder(reading, args)
    if args.command == "rules":
        return cmd_rules(reading, args)
    if args.command == "sort":
        return cmd_sort(reading, args)
    if args.command == "defs":
        return cmd_defs(files, reading, args)
    return cmd_check(files, table, reading, args)


if __name__ == "__main__":
    sys.exit(main())
