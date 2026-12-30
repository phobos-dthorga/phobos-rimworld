# Coordinating many agent sessions at once: where its design record is (30 Dec 2026)

**Status (30 Dec 2026):** sc-s1 to sc-s4 are **built** (phobos-modkit 1.363.0 to 1.366.0, D'thorga Companion 0.235.0): claims that know their
session, a line for the PC's heavy run, and a report of whose each changed file is. **Waiting for the owner's go:** questions while the
owner is away, landing as one command, the Sessions page, and putting a session next (sc-s5 to sc-s8); two sketches.

**The record is in phobos-companion**, `docs/session-coordination.md` (SC1 to SC59), since the work is the Companion's and the tool kit's:
[read it there](https://github.com/phobos-dthorga/phobos-companion/blob/main/docs/session-coordination.md).

Its slices are kept here, in [`config/designs/sc.json`](../../../config/designs/sc.json), beside the Companion's other design lists.

**What it changes in this repository:**

- `scripts/AGENTS.md`, `AGENTS.md` and the shared rules: a session runs its gate through `claims run` (sc-s3), and asks `claims files`
  whose an uncommitted change is (sc-s4).
- `config/landing.json`, once built: how finished work of this repository is joined and landed (sc-s6).
