# Coordinating many agent sessions at once: where its design record is (30 Dec 2026)

**Status (31 Dec 2026):** sc-s1 to sc-s8 and sc-s10 to sc-s14 are **built** (phobos-modkit 1.363.0 to 1.384.0, D'thorga Companion 0.235.0 to
0.246.0): claims that know their session, a line for the PC's heavy run, questions turned back while the owner is away, landing as one command,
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
