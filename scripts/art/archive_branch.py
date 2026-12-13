"""Add art files to an archive branch on GitHub, without touching the working tree or the current branch.

    python scripts/art/archive_branch.py art-masters manifest.json --message "Masters of the 7 Nov picks" [--push]

The owner keeps art that the mods don't ship apart from main (owner, 7 Nov 2026): full-size masters on `art-masters`, drawings and
images kept only as references or for comparison on `art-references`. The manifest is a JSON list of {"source": path, "dest": path
in the branch}. Each run adds one commit on top of the branch's tip (or starts the branch with no history if it doesn't exist), so
the branch only ever grows, and a push is a plain fast-forward, never forced.

Refused, whatever the manifest says: the game's sprites (.local/references), the private style model and its dataset, and model
files. Absolute machine paths inside JSON sidecars are replaced with a note, so no path from this PC is published.
"""
import argparse
import json
import os
import re
import subprocess
import sys
import tempfile
from pathlib import Path

REFUSED = (
    re.compile(r'(^|/)\.local/references(/|$)'),  # The game's own sprites, extracted for reference only.
    re.compile(r'lora-experiments/[^/]+/dataset(/|$)'),  # The private style model's training images.
    re.compile(r'\.(safetensors|ckpt|pt|gguf)$', re.IGNORECASE),  # Model files.
)
ABSOLUTE = re.compile(r'^([A-Za-z]:[\\/]|/(Users|home|c|d)/)')
PRIVATE_NOTE = '(a path on the owner\'s PC, not published)'


def refused(path):
    text = str(path).replace('\\', '/')
    return any(pattern.search(text) for pattern in REFUSED)


def scrub(value):
    """A JSON value with every absolute path string replaced."""
    if isinstance(value, dict):
        return {key: scrub(item) for key, item in value.items()}
    if isinstance(value, list):
        return [scrub(item) for item in value]
    if isinstance(value, str) and ABSOLUTE.match(value):
        return PRIVATE_NOTE
    return value


def content_of(source):
    data = Path(source).read_bytes()
    if Path(source).suffix.lower() == '.json':
        data = (json.dumps(scrub(json.loads(data.decode('utf-8'))), indent=2) + '\n').encode('utf-8')
    return data


def git(args, repo, env=None, data=None):
    result = subprocess.run(['git', *args], cwd=repo, env=env, input=data, capture_output=True, check=False)
    if result.returncode != 0:
        raise SystemExit(f'git {" ".join(args)} failed: {result.stderr.decode("utf-8", "replace").strip()}')
    return result.stdout.decode('utf-8').strip()


def commit_at(repo, ref):
    """The commit a ref names, or None when there is no such ref."""
    result = subprocess.run(['git', 'rev-parse', '--verify', '--quiet', ref], cwd=repo, capture_output=True, check=False)
    return result.stdout.decode('utf-8').strip() if result.returncode == 0 else None


def contains(repo, newer, older):
    """Whether older is in newer's history."""
    return subprocess.run(['git', 'merge-base', '--is-ancestor', older, newer], cwd=repo, capture_output=True, check=False).returncode == 0


def tip(repo, branch):
    """The branch's newest commit: the local branch or the fetched remote, whichever holds the other; None when it has never existed.
    A local branch left behind by another PC's or session's push used to win (13 Dec 2026: the night-30 masters were built on a tip one
    commit behind GitHub's, and the push was refused). Two that have each gone their own way are refused, to be joined by hand."""
    local, remote = commit_at(repo, f'refs/heads/{branch}'), commit_at(repo, f'refs/remotes/origin/{branch}')
    if not local or not remote or local == remote:
        return local or remote
    if contains(repo, remote, local):
        return remote
    if contains(repo, local, remote):
        return local
    raise SystemExit(f'{branch}: the local branch and origin/{branch} have each gone their own way; join them first')


def archive(repo, branch, entries, message):
    """Commit the entries on top of the branch and move the local branch to it. Returns the new commit."""
    for entry in entries:
        if refused(entry['source']):
            raise SystemExit(f'refused: {entry["source"]} is game art, the private model or a model file')
        if not Path(repo, entry['source']).is_file():
            raise SystemExit(f'missing: {entry["source"]}')
    base = tip(repo, branch)
    handle, index = tempfile.mkstemp(prefix='archive-index-')
    os.close(handle)
    os.remove(index)
    env = dict(os.environ, GIT_INDEX_FILE=index)
    try:
        if base:
            git(['read-tree', base], repo, env)
        else:
            git(['read-tree', '--empty'], repo, env)
        for entry in entries:
            blob = git(['hash-object', '-w', '--stdin'], repo, env, content_of(Path(repo, entry['source'])))
            git(['update-index', '--add', '--cacheinfo', f'100644,{blob},{entry["dest"]}'], repo, env)
        tree = git(['write-tree'], repo, env)
    finally:
        if os.path.exists(index):
            os.remove(index)
    if base and git(['rev-parse', f'{base}^{{tree}}'], repo) == tree:
        print(f'{branch}: nothing new')
        return base
    commit = git(['commit-tree', tree, *(['-p', base] if base else []), '-F', '-'], repo, data=message.encode('utf-8'))
    git(['update-ref', f'refs/heads/{branch}', commit, *([old] if (old := commit_at(repo, f'refs/heads/{branch}')) else [])], repo)
    print(f'{branch}: {commit[:7]}, {len(entries)} files')
    return commit


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('branch')
    parser.add_argument('manifest')
    parser.add_argument('--message', required=True)
    parser.add_argument('--push', action='store_true', help='push the branch to origin (a fast-forward, never forced)')
    args = parser.parse_args(argv)
    repo = git(['rev-parse', '--show-toplevel'], '.')
    entries = json.loads(Path(args.manifest).read_text(encoding='utf-8'))
    if args.push:  # The newest tip GitHub has, so the commit goes on top of it; a branch GitHub does not have yet fails here harmlessly.
        subprocess.run(['git', 'fetch', '-q', 'origin', f'refs/heads/{args.branch}:refs/remotes/origin/{args.branch}'], cwd=repo,
                       capture_output=True, check=False)
    archive(repo, args.branch, entries, args.message)
    if args.push:
        git(['push', 'origin', f'refs/heads/{args.branch}:refs/heads/{args.branch}'], repo)
        print(f'pushed {args.branch}')
    return 0


if __name__ == '__main__':
    sys.exit(main())
