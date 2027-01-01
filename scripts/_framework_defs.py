"""Which Defs and which code of a part of D'thorga Framework are one mod's, with the part's own Defs read (framework-homes.py defs).

`framework-homes.py sort` reads code alone: a class the part's own Defs name stays with the part, whoever those Defs are for. This
reads the Defs as well (docs/development/tools-and-code/framework-homes.md, slice fh-s10). It answers in two strengths:

- **alone**: every Def and every file that reaches it, step by step, is one mod's. It could go as it stands.
- **by data**: every Def that reaches it is one mod's, but the part's shared code names it too. It could go only once those files reach
  it another way; they are counted and named.

What a Def reaches is every other Def and every class it names, in its tags, its values and its attributes; the words a player reads
(a label, a description) are left out. A Def is the part's own, and everything it names stays, when it reaches players with nobody naming
it: a loadout that suits vehicles by what they are, a fitting in every vehicle's window, a building on the build menu. The table says which
kinds of Def do so ("defs" of the part, in config/framework-homes.json): "offered" kinds reach everybody unless one of the fields given
there ties them to something one mod alone provides (a fitting for a role only one mod's loadouts give a vehicle). "byThemselves" kinds
act with nobody naming them (a work giver, a research project, a log entry), so they say nothing about whose a thing is.

It is a report: it says what could move, never what should. Its known limits are in its own closing lines."""
from collections import defaultdict
import re
import xml.etree.ElementTree as ET

WORD = re.compile(r"[A-Za-z_][A-Za-z0-9_]*")
FULL_NAME = re.compile(r"Phobos(?:\.[A-Za-z0-9_]+)+")
NAMESPACE = re.compile(r"^\s*namespace\s+([A-Za-z0-9_.]+)", re.M)
PARTIAL = re.compile(r"\bpartial\s+(?:class|struct|interface|record)\s+([A-Z][A-Za-z0-9_]*)")
# What a player reads: a word there names nothing.
READ_BY_PLAYERS = {"label", "description", "jobString", "reportString", "letterText", "text"}
# The labels of a use that is no mod's: each keeps what it reaches in the part. Said in this order of a Def that stays.
OFFERED, MENU, ITSELF, CODE, TIE_IN, THE_CORE = (
    "offered to everything it suits", "on the build menu, or made at a bench", "works with nobody naming it",
    "named by the part's own code alone", "used by the part's own tie-ins or patches", "used by the Framework's core")
KEEPS = (OFFERED, MENU, TIE_IN, THE_CORE, ITSELF, CODE)
SEVERAL = "named by several mods"
QUIET = "(by itself)"   # a "byThemselves" Def nobody names: no mod's, and no reason to stay either


def elements(root):
    return [each for each in root if isinstance(each.tag, str)]


def words_of(element):
    found = set()
    for each in element.iter():
        if not isinstance(each.tag, str) or each.tag in READ_BY_PLAYERS:
            continue
        found.add(each.tag)
        for value in (each.text or "", *each.attrib.values()):
            found.update(WORD.findall(value))
    return found


def full_names(element):
    found = set()
    for each in element.iter():
        if isinstance(each.tag, str):
            for value in (each.tag, each.text or "", *each.attrib.values()):
                found.update(FULL_NAME.findall(value))
    return found


def short(tag):
    return tag.rsplit(".", 1)[-1]


class Defs:
    """A part's Defs and files as one graph: who names each, and so whose each is. Built on framework-homes.py's own reading."""

    def __init__(self, files, reading, rules, strip, family_of, own):
        self.reading = reading
        self.rules = rules
        self.own = own          # framework-homes.py's word for a part's own tie-ins
        self.types = defaultdict(set)       # Def -> its kinds
        self.elements = defaultdict(list)   # Def -> its elements
        self.labels = defaultdict(set)      # node -> mods that name it themselves, or why it stays
        self.by_def = defaultdict(set)      # node -> the part's Defs that name it
        self.by_code = defaultdict(set)     # node -> the part's files that name it
        self.in_xml = defaultdict(set)      # file -> the XML files that name its classes
        self.halves = {}                    # file -> the first file of its class, where a class is written in several
        self._read_xml(files)
        self._read_code(files, strip, family_of)
        self._label()

    # Nodes: a file by its path in the part, a Def by "def NAME". A class written in several files is one node.
    def node(self, rel):
        return self.halves.get(rel, rel)

    def _label_of(self, family):
        """A user's label: a mod's name, or why what it uses stays (None is the part's own XML)."""
        if family in (None, self.own, self.reading.part):
            return TIE_IN
        return THE_CORE if family in ("core", self.reading.table["coreMod"]) else family

    def lines(self, node):
        return sum(count for rel, count in self.reading.lines.items() if self.node(rel) == node)

    def files_of(self, node):
        return sorted(rel for rel in self.reading.lines if self.node(rel) == node)

    def _classes(self, element):
        for full in full_names(element):
            namespace, _, kind = full.rpartition(".")
            yield from self.reading.declared.get((namespace, kind), ())

    def _read_xml(self, files):
        self.trees = []
        for name in files.glob("mods/**/*.xml", "examples/**/*.xml"):
            if "/Languages/" in name or "/About/" in name:
                continue
            root = ET.fromstring(files.read_text(name, encoding="utf-8-sig").encode("utf-8"))
            family = self.reading._xml_family(name)     # None: the part's own
            self.trees.append((name, family, root))
            if family is None and root.tag == "Defs":
                for each in elements(root):
                    for known in {each.findtext("defName"), each.get("Name")} - {None}:
                        self.types[known].add(short(each.tag))
                        self.elements[known].append(each)

    def _read_code(self, files, strip, family_of):
        reading = self.reading
        groups = defaultdict(list)
        texts = {}
        source = reading.table.get("source", "src").rstrip("/") + "/"
        for name in files.glob(source + "**/*.cs", "examples/**/*.cs"):
            if "/obj/" in name or "/bin/" in name:
                continue
            code = strip(files.read_text(name, encoding="utf-8-sig"))
            texts[name] = code
            if name.startswith(reading.core):
                match = NAMESPACE.search(code)
                for kind in PARTIAL.findall(code):
                    groups[(match.group(1) if match else "", kind)].append(name[len(reading.core):])
        for members in groups.values():
            members.sort(key=lambda rel: (rel.count("."), rel))     # CompX.cs before CompX.Orders.cs
            first = self.node(members[0])
            for rel in members:
                self.halves[rel] = first
        for name, code in texts.items():
            named = set(WORD.findall(code)) & self.types.keys()
            if not named:
                continue
            if name.startswith(reading.core):
                for known in named:
                    self.by_code["def " + known].add(self.node(name[len(reading.core):]))
                continue
            family = family_of(name[len(source):].split("/")[0], reading.table) if name.startswith(source) else "examples"
            for known in named:
                self.labels["def " + known].add(self._label_of(family))

    def _label(self):
        reading = self.reading
        for rel in reading.lines:
            node = self.node(rel)
            for family in reading.users.get(rel, {}):
                self.labels[node].add(self._label_of(family))
            self.by_code[node] |= {self.node(other) for other in reading.file_users.get(rel, ())} - {node}
        for name, family, root in self.trees:
            for rel in self._classes(root):
                self.in_xml[self.node(rel)].add(name)
            if family is None and root.tag == "Defs":
                for each in elements(root):
                    me = each.findtext("defName") or each.get("Name")
                    for known in words_of(each) & self.types.keys():
                        if known != me:
                            self.by_def["def " + known].add("def " + str(me))
                    for rel in self._classes(each):
                        self.by_def[self.node(rel)].add("def " + str(me))
                continue
            for known in words_of(root) & self.types.keys():
                self.labels["def " + known].add(self._label_of(family))
            if family is None:
                for rel in self._classes(root):
                    self.labels[self.node(rel)].add(TIE_IN)
        given = self._given()
        offered, quiet = self.rules.get("offered", {}), set(self.rules.get("byThemselves", {}))
        for known, kinds in self.types.items():
            node = "def " + known
            real = [each for each in self.elements[known] if each.get("Abstract", "").lower() != "true"]
            if not real:
                continue        # a base nobody meets: it is whoever builds on it
            if any(each.findtext("designationCategory") or each.find("recipeMaker") is not None for each in real):
                self.labels[node].add(MENU)
            limits = [offered[kind] for kind in kinds if kind in offered]
            if limits:
                for who in self._tied(real, limits[0], given) or {OFFERED}:
                    self.labels[node].add(who)
            elif not self.labels[node] and not self.by_def[node]:
                if self.by_code[node]:
                    self.labels[node].add(CODE)
                else:
                    self.labels[node].add(QUIET if kinds <= quiet else ITSELF)
        self.nodes = {self.node(rel) for rel in reading.lines} | {"def " + known for known in self.types}
        self.data = self._spread({}, code=False)
        self.whole = self._spread({}, code=True)

    def _given(self):
        """Who gives what an offered Def may be tied to: field of the table ("partRoles/li/role") -> value -> the mods giving it."""
        wanted = {path for limits in self.rules.get("offered", {}).values() for path in limits.values()}
        given = {path: defaultdict(set) for path in wanted}
        for _name, family, root in self.trees:
            who = family or self.reading.part
            for path in wanted:
                steps = path.split("/")
                if root.tag == "Defs":
                    for each in elements(root):
                        for found in each.findall(path):
                            given[path][(found.text or "").strip()].add(who)
                elif len(steps) > 1:    # a patch that adds to the list: its xpath names the list, its value holds the rows
                    for operation in root.iter():
                        where = operation.findtext("xpath") if isinstance(operation.tag, str) else None
                        if where and steps[0] in where:
                            for found in operation.iter(steps[-1]):
                                given[path][(found.text or "").strip()].add(who)
        return given

    def _tied(self, real, limits, given):
        """The mods that alone provide what this Def is tied to, by its first field that says so; nothing when it suits anything."""
        for field, path in limits.items():
            values = []
            for each in real:
                held = each.find(field)
                if held is not None:
                    values += [(item.text or "").strip() for item in held] or [(held.text or "").strip()]
            who = set().union(*(given[path].get(value, set()) for value in values)) if values else set()
            if who and self.reading.part not in who:
                return who
        return set()

    def _spread(self, forced, code):
        """Each node's labels with those of everything that names it, step by step. A node in `forced` keeps the one label given.
        With the code followed, "named by code alone" says nothing more: the code that names a Def (a job, a sound) speaks for it."""
        dropped = {CODE} if code else set()
        found = {node: {forced[node]} if node in forced else self.labels[node] - dropped for node in self.nodes}
        named_by = {node: (self.by_def[node] | self.by_code[node] if code else self.by_def[node]) & self.nodes
                    for node in self.nodes if node not in forced}
        changed = True
        while changed:
            changed = False
            for node, others in named_by.items():
                for other in others:
                    if not found[other] <= found[node]:
                        found[node] |= found[other]
                        changed = True
        return found

    def mod_of(self, labels):
        """The one mod these labels are, or None."""
        if any(label in labels for label in KEEPS):
            return None
        mods = self.reading.standing_alone({label for label in labels if label != QUIET})
        return next(iter(mods)) if len(mods) == 1 else None

    def why(self, labels):
        mods = self.reading.standing_alone({label for label in labels if label not in KEEPS and label != QUIET})
        if len(mods) > 1:
            return SEVERAL
        return next((label for label in KEEPS if label in labels), "a work giver, a log entry and the like, acting by itself")

    def report(self):
        """Mod -> its Defs, its code alone, its code by data with what else would go along, and who in the part still names each."""
        mods = defaultdict(lambda: {"defs": [], "alone": [], "byData": [], "along": [], "defsAlong": []})
        stays = defaultdict(lambda: defaultdict(int))
        for known in sorted(self.types):
            node = "def " + known
            mod = self.mod_of(self.data[node])
            kind = "/".join(sorted(self.types[known]))
            if mod is None:
                stays[kind][self.why(self.data[node])] += 1
                continue
            mods[mod]["defs"].append({"name": known, "kind": kind, "alone": self.mod_of(self.whole[node]) == mod,
                                      "code": sorted(self.by_code[node])})
        named = {mod: {each["name"] for each in row["defs"]} for mod, row in mods.items()}
        seeds = defaultdict(list)
        for node in sorted(self.nodes):
            if node.startswith("def "):
                continue
            alone = self.mod_of(self.whole[node])
            if alone:
                mods[alone]["alone"].append(self._file(node))
            by_data = self.mod_of(self.data[node]) if self.in_xml[node] else None
            if by_data:
                seeds[by_data].append(node)
        for mod in {*seeds, *mods}:
            nodes = seeds.get(mod, [])
            labels = self._spread(dict.fromkeys(nodes, mod), code=True)
            along = [node for node in sorted(self.nodes) if not node.startswith("def ") and node not in nodes and self.mod_of(labels[node]) == mod]
            group = set(nodes) | set(along)
            for node in nodes:
                if self.mod_of(self.whole[node]) != mod:
                    mods[mod]["byData"].append({**self._file(node), "calledBy": sorted(self.by_code[node] - group)})
            mods[mod]["defsAlong"] = [{"name": node[4:], "kind": "/".join(sorted(self.types[node[4:]]))} for node in sorted(self.nodes)
                                      if node.startswith("def ") and node[4:] not in named.get(mod, ()) and self.mod_of(labels[node]) == mod]
            mods[mod]["along"] = [self._file(node) for node in along if self.mod_of(self.whole[node]) != mod]
        for row in mods.values():
            row["byData"].sort(key=lambda each: (len(each["calledBy"]), each["file"]))
        return {"defs": len(self.types), "files": len(self.reading.lines), "mods": dict(mods),
                "stays": {kind: dict(reasons) for kind, reasons in stays.items()}}

    def explain(self, name):
        """Each Def, and each code file, of this name: whose it is by data and altogether, and what names it directly."""
        wanted = name.lower()
        rows = []
        for node in sorted(self.nodes):
            plain = node[4:] if node.startswith("def ") else name_of(node)
            if plain.lower() != wanted:
                continue
            rows.append({"what": node, "byData": self.mod_of(self.data[node]) or self.why(self.data[node]),
                         "altogether": self.mod_of(self.whole[node]) or self.why(self.whole[node]),
                         "itself": sorted(self.labels[node]),
                         "defs": {other[4:]: self.mod_of(self.data[other]) or self.why(self.data[other]) for other in sorted(self.by_def[node])
                                  if other in self.nodes},
                         "code": sorted(self.by_code[node])})
        return rows

    def _file(self, node):
        return {"file": node, "files": len(self.files_of(node)), "lines": self.lines(node)}


def name_of(path):
    return path.rsplit("/", 1)[-1].removesuffix(".cs")


def print_why(rows, name):
    if not rows:
        print(f"The part has no Def and no code file named {name}.")
        return 1
    for row in rows:
        print(f"# {row['what']}\n")
        print(f"- **By data**: {row['byData']}\n- **With the code that names it**: {row['altogether']}")
        print(f"- **Named directly by, or stays since**: {', '.join(row['itself']) or '-'}")
        print(f"- **Defs of the part that name it** ({len(row['defs'])}): " + ("; ".join(f"{d} ({w})" for d, w in row["defs"].items()) or "-"))
        print(f"- **Code of the part that names it** ({len(row['code'])}): " + (", ".join(name_of(path) for path in row["code"]) or "-") + "\n")
    return 0


def print_report(found, part, only=None):
    mods = {mod: row for mod, row in found["mods"].items() if not only or only.lower() in mod.lower()}
    print(f"# The Framework's {part}, with its own Defs read\n")
    print(f"{found['defs']} Defs and {found['files']} code files. **Alone**: everything that reaches it is that mod's. **By data**: every Def that "
          "reaches it is that mod's, and shared code of the part names it too. What could move, never what should.\n")
    print("| For | Its Defs | Of them, no shared code names | Code alone: files, lines | Code by data: files, lines | Goes along: files, lines |")
    print("| --- | ---: | ---: | ---: | ---: | ---: |")
    total = lambda rows: f"{sum(row['files'] for row in rows)}, {sum(row['lines'] for row in rows)}"
    for mod, row in sorted(mods.items(), key=lambda kv: (-len(kv[1]["defs"]), kv[0])):
        print(f"| {mod} | {len(row['defs'])} | {sum(each['alone'] for each in row['defs'])} | {total(row['alone'])} | {total(row['byData'])} | "
              f"{total(row['along'])} |")
    for mod, row in sorted(mods.items()):
        print(f"\n## {mod}\n")
        kinds = defaultdict(list)
        for each in row["defs"]:
            kinds[each["kind"]].append(each["name"] + ("" if each["alone"] else "*"))
        for kind, names in sorted(kinds.items()):
            print(f"- **{kind}** ({len(names)}): {', '.join(names)}")
        if kinds:
            print("\n`*`: shared code of the part names it, or the code that names it, too.")
        if row["alone"]:
            print("\n**Code alone**: " + ", ".join(f"{name_of(each['file'])} ({each['lines']})" for each in row["alone"]))
        if row["byData"]:
            print("\n| Code by data | Lines | Shared files that name it | Which |\n| --- | ---: | ---: | --- |")
            for each in row["byData"]:
                callers = each["calledBy"]
                print(f"| {each['file']}{' and its other parts' if each['files'] > 1 else ''} | {each['lines']} | {len(callers)} | "
                      f"{', '.join(name_of(path) for path in callers[:5])}{' ...' if len(callers) > 5 else ''} |")
        if row["defsAlong"]:
            print("\n**Defs only that code names**: " + ", ".join(f"{each['name']} ({each['kind']})" for each in row["defsAlong"]))
        if row["along"]:
            print("\n**Goes along** (only the code above names it): " + ", ".join(f"{name_of(each['file'])} ({each['lines']})" for each in row["along"]))
    if only:
        return
    reasons = defaultdict(int)
    for each in found["stays"].values():
        for reason, count in each.items():
            reasons[reason] += count
    print("\n## The Defs that stay, and why\n\n| Why | Defs |\n| --- | ---: |")
    for reason, count in sorted(reasons.items(), key=lambda kv: -kv[1]):
        print(f"| {reason} | {count} |")
    print("\nNot seen: a Def whose name code puts together from pieces, and mods that are not ours. One mod's loadouts may be for another "
          "author's vehicles; they count as that mod's.")
