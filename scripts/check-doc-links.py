"""Check relative Markdown file links (inline and reference-style) and their #anchors; no network or game installation.

Checks tracked and untracked (non-ignored) Markdown. Fenced examples are ignored. Remote URLs are not
validated. An anchor into a Markdown file must name one of its headings as GitHub spells them (or an
explicit <a id> / <a name>); two links to a heading renamed away survived until 17 Nov 2026 because
anchors went unchecked.

It reads through phobos-modkit's tree (kit 1.235.0): the working tree, or what is staged when the commit guard runs it again
("atCommit" in config/gate.json), so a link to a file the commit leaves out is refused before CI sees it (nine CI failures of
7-12 Dec 2026 were links and keys that held only because of files never committed; docs/development/gate-improvements.md, item 3).
"""
from pathlib import Path
import re
import sys
from urllib.parse import unquote, urlsplit

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _modkit  # noqa: E402  (the shared tools' import path)

_modkit.ensure()
from phobos_modkit.gate import tree  # noqa: E402

# Link text may run onto the next line (wrapped prose); a link left pointing at a merged-away record hid that way.
LINK = re.compile(r"\[[^\]]{0,400}\]\((<[^>]+>|[^\s)]+)(?:\s+\"[^\"]*\")?\)")
# Reference-style definitions, `[label]: target`, as the decision logs use; one left pointing at an archived record hid until
# 23 Nov 2026 because only inline links were read.
REFERENCE = re.compile(r"^[ \t]{0,3}\[[^\]\n]+\]:[ \t]*(<[^>]+>|\S+)")


def references(content):
    """Reference definitions as Markdown reads them: one cannot continue a paragraph, so it counts only at the start, after a
    blank line or after another definition (a wrapped line of prose that starts "[A]: the ..." is not one)."""
    found, may_start = [], True
    for line in content.split("\n"):
        match = REFERENCE.match(line) if may_start else None
        if match:
            found.append(match)
        may_start = bool(match) or not line.strip()
    return found
FENCE = re.compile(r"(?ms)^```.*?^```[^\n]*")
HEADING = re.compile(r"^#{1,6}[ \t]+(.+?)[ \t#]*$", re.M)
HTML_ANCHOR = re.compile(r"<a\s+(?:id|name)=\"([^\"]+)\"", re.I)


def slug(heading):
    """GitHub's anchor for a heading: inline links reduced to their text, lower case, punctuation dropped, spaces to hyphens."""
    text = re.sub(r"\[([^\]]*)\]\([^)]*\)", r"\1", heading)
    text = re.sub(r"<[^>]+>", "", text).lower()
    text = "".join(ch for ch in text if ch.isalnum() or ch in " -_")
    return text.replace(" ", "-")


def anchors(content):
    """Every anchor a Markdown file offers, with GitHub's -1, -2 suffixes for repeated headings."""
    found, seen = set(), {}
    for match in HEADING.finditer(content):
        base = slug(match.group(1))
        count = seen.get(base, 0)
        seen[base] = count + 1
        found.add(base if count == 0 else f"{base}-{count}")
    found.update(HTML_ANCHOR.findall(content))
    return found


class Named:
    """Only the files named, read from disk: the tests' folders, which are not repositories."""

    def __init__(self, root, names):
        self.root, self.names = Path(root), set(names)

    def files(self):
        return sorted(self.names)

    def is_file(self, name):
        return name in self.names and (self.root / name).is_file()

    def exists(self, name):
        listed = name in ("", ".") or name in self.names or any(other.startswith(name + "/") for other in self.names)
        return listed and (self.root / name).exists()

    def read_text(self, name, encoding="utf-8"):
        return (self.root / name).read_text(encoding=encoding)


def check(root, names=None, files=None):
    """Return (links checked, failures) for the Markdown files of a tree: the one phobos-modkit's tree.at gives (the working tree,
    or what is staged at commit), or only the files named."""
    root = Path(root).resolve()
    files = files or (Named(root, names) if names is not None else tree.at(root))
    documents = [name for name in files.files() if name.endswith(".md")]
    if hasattr(files, "prefetch"):
        files.prefetch(documents)
    failures = []
    checked = 0
    offered = {}

    def anchors_of(relative):
        if relative not in offered:
            offered[relative] = anchors(FENCE.sub("", files.read_text(relative, "utf-8-sig")))
        return offered[relative]

    for name in documents:
        path = root / name
        if not files.is_file(name):
            continue
        content = FENCE.sub("", files.read_text(name, "utf-8-sig"))
        for match in [*LINK.finditer(content), *references(content)]:
            link = match.group(1).strip("<>")
            parsed = urlsplit(link)
            if parsed.scheme or parsed.netloc:
                continue
            if not parsed.path:
                if parsed.fragment:
                    checked += 1
                    if unquote(parsed.fragment).lower() not in anchors_of(name):
                        failures.append(f"{name}: no heading for {link}")
                continue
            if parsed.path.startswith("/"):
                target = root / unquote(parsed.path.lstrip("/"))
            else:
                target = path.parent / unquote(parsed.path)
            checked += 1
            try:
                relative = target.resolve().relative_to(root).as_posix()
            except ValueError:
                failures.append(f"{name}: {link} points outside the repository")
                continue
            if not files.exists(relative):
                failures.append(f"{name}: missing {link}")
            elif parsed.fragment and relative.endswith(".md") and files.is_file(relative):
                if unquote(parsed.fragment).lower() not in anchors_of(relative):
                    failures.append(f"{name}: no heading for {link}")
    return checked, failures


if __name__ == "__main__":
    checked, failures = check(Path(__file__).resolve().parents[1])
    for failure in failures:
        print(failure)
    print(f"Checked {checked} relative file links and anchors; {len(failures)} broken. External URLs not checked.")
    sys.exit(bool(failures))
