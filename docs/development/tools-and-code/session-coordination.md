# Coordinating many agent sessions at once: where its design record is (30 Dec 2026)

**Status (31 Dec 2026):** sc-s1 to sc-s8, sc-s10 to sc-s14 and sc-s16 are **built** (phobos-modkit 1.363.0 to 1.386.0, D'thorga Companion 0.235.0
to 0.246.0): claims that know their session, a line for the PC's heavy run, questions turned back while the owner is away, landing as one command,
the Sessions page, quick checks before the wait, and slow checks skipped while their files are unchanged. **Left:** sc-s15, a sketch; sc-s9 is
now cc-s7 of [the coordination centre](coordination-centre.md).

**The record is in phobos-companion**, `docs/session-coordination.md` (SC1 to SC66), since the work is the Companion's and the tool kit's:
[read it there](https://github.com/phobos-dthorga/phobos-companion/blob/main/docs/session-coordination.md).

**What a day of landings showed** (31 Dec 2026: why one landing in three fails its check, and five slices, SC67 to SC73) is beside it, in
`docs/landings-measured.md`.

Its slices are kept here, in [`config/designs/sc.json`](../../../config/designs/sc.json), beside the Companion's other design lists.

**What it changes in this repository:**

- `scripts/AGENTS.md`, `AGENTS.md` and the shared rules: a session runs its gate through `claims run` (sc-s3), and asks `claims files`
  whose an uncommitted change is (sc-s4).
- `config/landing.json`: how finished work of this repository is joined and landed (sc-s6).
- `config/gate.json`: a landing of documents alone runs no build, no C# test and no check of built files (sc-s16, below).

## A landing of documents alone (sc-s16, 31 Dec 2026)

The owner's go: "Yes please, create a session for documents-only landings too". It is sc-s12 for this repository. The choices are the agent's,
for the owner to revise.

| Row | Choice |
| --- | --- |
| **SC74** | **Each build, C# test and check of built files names all it reads**, by whole folders rather than by file, so the lists stay short and a new file is in them already. Any change under `src/` therefore builds everything, as before |
| **SC75** | **A build left out must still have what it made.** It names its `outputs`, and is left out only while they are byte for byte as its last pass left them. The Companion builds DLLs from the same folders, and a clean-up may take them away |
| **SC76** | **What git cannot see counts too**, through `scripts/gate-state.py`: the .NET SDK, the other mods' DLLs we build against, and, for the Def check and the member targets, the whole installed game and mod list. After a Steam update those run again |
| **SC77** | **What reads documents always runs**: the Python tests, the doc checks, the doc tables and the in-game guide's checks. The Python tests stay one step: about half of the test files name documents, and which half would be one more list to keep true |

`tests/test_gate_inputs.py` holds the lists to the project files, the C# tests and the scripts. GitHub's own run remembers nothing and runs all of it.
