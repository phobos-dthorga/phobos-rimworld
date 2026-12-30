# Coordinating many agent sessions at once: where its design record is (30 Dec 2026)

**Status (30 Dec 2026):** designed, waiting for the owner's go. **Built:** two small fixes (sc-s1, phobos-modkit 1.363.0). **Not built:**
claims that know their session, a line for the PC's heavy run, the checkout report, questions while the owner is away, landing as one
command, and the Sessions page (sc-s2 to sc-s8); two sketches.

**The record is in phobos-companion**, `docs/session-coordination.md` (SC1 to SC59), since the work is the Companion's and the tool kit's:
[read it there](https://github.com/phobos-dthorga/phobos-companion/blob/main/docs/session-coordination.md).

Its slices are kept here, in [`config/designs/sc.json`](../../../config/designs/sc.json), beside the Companion's other design lists.

**What it changes in this repository**, once built:

- `config/landing.json`: how finished work of this repository is joined and landed (sc-s6).
- `scripts/AGENTS.md` and the shared rules: how a session waits for the PC's heavy run (sc-s3).
