"""Check the indexes of the design records: every record in its subject's folder, listed exactly once, each entry one short line.

By 17 Nov 2026 the index's entries had grown to paragraphs (39 of 110 over 350 characters), one was cut off mid-sentence and
glued onto another, and one record was listed twice with opposite status. Each entry is now one line: the record, its date,
what it is and its status, with the detail in the record itself.

On 30 Dec 2026 the 228 records that lay in one flat folder were sorted by subject (docs/development/archive/records-sorted.md). So:

- docs/development/README.md lists the pages kept current for the whole project, and each folder; a folder's README lists its own;
- a new record goes in its subject's folder, never beside the pages of TOP_LEVEL;
- **a record's file name is its name for good.** Code comments and changelogs name records by an older path, and a name must lead to
  one file, so no two records share one, and a name that is gone (merged into another record) is in config/moved-records.json.

    python scripts/check-doc-index.py               check
    python scripts/check-doc-index.py find NAME     where a record is now, by its name or any older path

No network or game installation.
"""
from pathlib import Path
import json
import re
import subprocess
import sys

DEVELOPMENT = "docs/development"
MOVED = "config/moved-records.json"
MAX_LENGTH = 160
ENTRY = re.compile(r"^- \[[^\]]+\]\(([^)#]+)(?:#[^)]*)?\)")
LINKED = re.compile(r"\]\(([^)#]+\.md)(?:#[^)]*)?\)")
# Living pages of the whole project; several are read by tools at this path (the test list, the open work, the registers).
TOP_LEVEL = {
    "README", "analysis-tooling", "architecture", "building", "in-game-test-pass", "outstanding-work", "owner-mod-list",
    "player-language", "project-direction", "reference-site", "rimworld-modding-reference", "settings-reference",
    "temporary-patches", "third-party-sources", "tie-in-register",
}
# Folders with an index of their own making: their entries may take two lines or appear under two subjects.
OWN_INDEX = {"archive", "systems", "decisions"}
NAMED = re.compile(r"docs/development/((?:[A-Za-z0-9_-]+/)*)([A-Za-z0-9_.-]+)\.md")
# Folders of code and data that name records in their comments.
NAMING = ("src", "mods", "scripts", "tests", "tools", "config")
# Names in a script's help or a test's fixture that stand for no record.
EXAMPLES = {"new-mods-review-DATE", "x", "NAME"}
OWN_TEST = "tests/test_doc_index.py"


def folders(root):
    """The subject folders: every folder of docs/development that holds Markdown."""
    return sorted(p for p in (Path(root) / DEVELOPMENT).iterdir() if p.is_dir() and any(p.glob("*.md")))


def records(root):
    """Every design record's name and the files that carry it (the living pages of systems/ and decisions/ are not records)."""
    found = {}
    base = Path(root) / DEVELOPMENT
    for folder in [base, *(f for f in folders(root) if f.name not in ("systems", "decisions"))]:
        for path in folder.glob("*.md"):
            if path.name != "README.md":
                found.setdefault(path.stem, []).append(path.relative_to(root).as_posix())
    return found


def moved(root):
    """Names that are no longer a file: {name: {"now": path, "part": anchor or null}}."""
    path = Path(root) / MOVED
    return json.loads(path.read_text(encoding="utf-8"))["records"] if path.is_file() else {}


def find(root, name):
    """Where a record is now, or None."""
    name = Path(name.strip()).name.removesuffix(".md")
    here = records(root).get(name)
    if here:
        return here[0]
    gone = moved(root).get(name)
    return gone and gone["now"] + (f"#{gone['part']}" if gone.get("part") else "")


def index_faults(folder, root):
    """The faults of one folder's README."""
    readme = folder / "README.md"
    shown = readme.relative_to(root).as_posix()
    if not readme.is_file():
        return [f"{shown} is missing: every folder of records has an index"]
    lines = readme.read_text(encoding="utf-8-sig").splitlines()
    names = sorted(p.name for p in folder.glob("*.md") if p.name != "README.md")
    if folder.name in OWN_INDEX:
        linked = set(LINKED.findall("\n".join(lines)))
        return [f"{shown}: {name} is not listed" for name in names if name not in linked]
    faults, listed = [], {}
    for number, line in enumerate(lines, 1):
        match = ENTRY.match(line)
        if not match:
            if line.startswith("  ") and number > 1 and lines[number - 2].startswith("- ["):
                faults.append(f"{shown}:{number}: an entry runs onto a second line; keep it to one")
            continue
        if len(line) > MAX_LENGTH:
            faults.append(f"{shown}:{number}: entry is {len(line)} characters (most {MAX_LENGTH}); the detail belongs in the record")
        if "/" not in match.group(1):
            listed.setdefault(match.group(1), []).append(number)
    for name, numbers in sorted(listed.items()):
        if len(numbers) > 1:
            faults.append(f"{shown}: {name} is listed {len(numbers)} times (lines {', '.join(map(str, numbers))})")
    faults.extend(f"{shown}: {name} is not listed" for name in names if name not in listed)
    return faults


def named_in_code(root):
    """(file, path as written, name) for every record the code and data name; nothing outside a git repository."""
    run = subprocess.run(["git", "grep", "-IoE", r"docs/development/([A-Za-z0-9_-]+/)*[A-Za-z0-9_.-]+\.md", "--", *NAMING],
                         cwd=root, capture_output=True, text=True, encoding="utf-8", stdin=subprocess.DEVNULL)
    for line in sorted(set(run.stdout.splitlines())):
        file, _, path = line.partition(":")
        match = NAMED.fullmatch(path)
        if match and file != OWN_TEST:
            yield file, path, match.group(2)


def check(root):
    """Return the indexes' faults."""
    root = Path(root).resolve()
    base = root / DEVELOPMENT
    faults = index_faults(base, root)
    top = (base / "README.md").read_text(encoding="utf-8-sig")
    for folder in folders(root):
        faults.extend(index_faults(folder, root))
        if f"]({folder.name}/README.md)" not in top:
            faults.append(f"{DEVELOPMENT}/README.md: the folder {folder.name}/ is not listed")
    for path in sorted(base.glob("*.md")):
        if path.stem not in TOP_LEVEL:
            faults.append(f"{DEVELOPMENT}/{path.name}: a record belongs in its subject's folder, not beside the pages kept for all")
    here, gone = records(root), moved(root)
    for name, paths in sorted(here.items()):
        if len(paths) > 1:
            faults.append(f"{name}: two records share this name ({', '.join(paths)}); code names a record by its name alone")
        if name in gone:
            faults.append(f"{MOVED}: {name} is a file again ({paths[0]}); take its line out")
    for name, entry in sorted(gone.items()):
        if not (root / entry["now"]).is_file():
            faults.append(f"{MOVED}: {name} leads to {entry['now']}, which is not there")
    living = {p.name for f in ("systems", "decisions") for p in (base / f).glob("*.md")} | {"README.md"}
    for file, path, name in named_in_code(root):
        if file.startswith("config/") and file != MOVED and not (root / path).is_file() and name not in EXAMPLES:
            faults.append(f"{file}: {path} is not there; tools open the paths in config/ (now: {find(root, name) or 'nowhere'})")
        elif name not in here and name not in gone and f"{name}.md" not in living and name not in EXAMPLES:
            faults.append(f"{file}: names {path}, and no record has that name; add it to {MOVED} if it was merged or renamed")
    return faults


def main(arguments):
    root = Path(__file__).resolve().parents[1]
    if arguments[:1] == ["find"] and len(arguments) == 2:
        place = find(root, arguments[1])
        print(place or f"No record is or was called {arguments[1]}.")
        return 0 if place else 1
    faults = check(root)
    for fault in faults:
        print(fault)
    print(f"Development indexes: {len(faults)} faults.")
    return 1 if faults else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
