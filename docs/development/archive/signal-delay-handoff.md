# Hand-off: signal delay, LT1 and LT2 (14 Dec 2026)

**Status (14 Dec 2026):** done: LT1 and LT2 built in Radio Framework 0.461.0 (rows 2481 and 2482); what the build found is in the record. Build rows **LT1** (the delay sum) and **LT2** (showing it) of [signal delay](../radio/signal-delay.md).
The owner asked for this hand-off (14 Dec 2026): "A handoff for another session to start on LT1 and LT2 then, please?"

From the phobos-rimworld session that wrote the signal delay record and put its two cards, both answered the same day.

## Read this first (gotchas)

- **Read the rules before starting**: `src/PhobosRadio/AGENTS.md` (the radio: **performance first**, one link-budget service, decibels,
  every rule visible), `src/AGENTS.md` (C#), `mods/AGENTS.md` (changelog, versions, language files) and
  `external/phobos-modkit/rules/words.md` (texts players read). Then read [signal delay](../radio/signal-delay.md) whole: its "Read this first"
  is the owner's guidance, and every row here answers to it.
- **The owner's guidance: delay must not hurt play too much** (14 Dec 2026). **LT1 and LT2 change no outcome at all.** They work out the
  delay and show it. Nothing may aim, land, fly, fail or slow down because of them; that is LT3, later, on the owner's word.
- **The owner's answers, by card (14 Dec 2026)**: delay is felt as **"Mostly slower, a little less accurate"** (LT3's business, not
  yours), and **"No setting: physics"**. **Add no mod setting.** The curve's figures go in `RadioRulesDef`, as the radio's starting values do.
- **Work it out only when it is shown** [the record's agent, for this session to confirm]: until LT3 nothing in play reads the delay,
  so the cheapest correct form is to work it out **when the link sheet is drawn**, from figures the evaluation already holds, and
  never in the background. That makes LT1 and LT2 cost nothing in play. If you find it must sit in the link evaluation itself, write
  its cost in the record first (the radio's rule: no feature is built without its cost written), and ask the owner before any
  `perf.py` recording.
- **One speed of light.** `EmeRule.SpeedOfLight` (`src/PhobosRadio/Physics/EmeRule.cs`) already holds 299,792,458 m/s. Use it, or move it to
  one place both read; never type it again. `python -m phobos_modkit code guards --root ../../..` (from `external/phobos-modkit/python`)
  checks for copies.
- **Nothing on one map, or between nearby tiles, may show a delay worth reading.** They come to under 1 ms. In Plain, a delay is said
  only over `delayFeltSeconds` (0.2 s); in Operator and Engineer the round trip is a line like any other. The display modes change only
  what is shown, never the outcome (the radio's rule).
- **It's a new feature, so the middle number goes up**: D'thorga Radio Framework only, unless the code finds otherwise. **Take a claim
  for the version** (`python -m phobos_modkit claims take "D'thorga Radio Framework 0.x.0" --by <your session>`), fetch just before
  committing, and release the claim afterwards. The changelog entry, with its "Save compatibility" line (nothing saved, so safe), goes in
  the same commit as the code, with test rows in `docs/development/in-game-test-pass.md`.
- **Never write "untested"** anywhere (the shared rule). Say what the unit tests check, and leave the game to the owner's test rows.

## LT1: the delay sum

**What**: a pure, game-free arithmetic class, `src/PhobosRadio/Physics/LinkDelay.cs` (named in
[autonomous aircraft](../aircraft/autonomous-aircraft.md), UA24's "where the code goes"), unit-tested in `tests/PhobosRadio.Physics.Tests`.

- **Light time per hop** = that hop's distance ÷ the speed of light. The distances are already worked out where each hop is evaluated:
  - between world tiles, `LinkBudgetService.EvaluateWorld(..., distanceMetres, ...)` (`src/PhobosRadio/Services/LinkBudgetService.cs`);
  - to a satellite, `SpacePath.SlantMetres(a, b, rules)` (`src/PhobosRadio/Space/SpacePath.cs`), up and down as two legs;
  - on one map, the cells times `metresPerCell` (effectively nothing).
- **A frame's time** = frame bits ÷ the speed of the link that would carry hands-on control. That's **the picture link's speed** (`PictureRule.FullBps`,
  `src/PhobosRadio/Physics/PictureRule.cs`), because hands-on is only allowed with a picture (the record, "The figures"). The frame is
  64 bytes [A, from UA24]: a new `RadioRulesDef` figure, `controlFrameBytes`, in `mods/PhobosRadioFramework/Common/Defs/Radio/Rules.xml`,
  marked authored in its comment.
- **Which hops add a frame's time** [A, physics; the record's refinement of UA24]: a relay that **rebuilds the signal digitally**
  (takes a whole frame in before sending it on) adds a frame's time; a relay that **repeats as it hears**, a satellite transponder (a "bent
  pipe") or a voice repeater, adds light time only. **Go through each relay source** in `RelayNodes` (`src/PhobosRadio/Services/RelayNodes.cs`:
  `RelayMastSource`, `HomeStationRelaySource`, `RelayPostSource`, `SatelliteRelaySource` in `src/PhobosRadio/Space/Satellites.cs`, and any
  registered later), decide which kind each is from what it models, and **write each choice in the record as [A]** for the owner to revise.
- **Both directions; the round trip is their sum.** A relay chain (`RelayRule.Chain`, at most three relays, `maxRelayHops`) adds every
  hop. A crosslink between satellites is a hop like any other.
- **Unit tests that must hold** (figures from the record's table, arithmetic):

  | Case | Expected |
  | --- | --- |
  | Geostationary overhead, ground to ground, one way | about 0.239 s |
  | Low orbit, 400 km overhead, ground to ground, one way | about 2.7 ms |
  | Low orbit at the edge of a pass, 2,290 km slant each side, one way | about 15.3 ms |
  | Moonbounce echo, 384,400 km there and back | about 2.56 s |
  | A 64-byte frame at 1,200 bit/s / at 158 kbit/s | about 0.427 s / about 3.2 ms |
  | A bent-pipe satellite | light time only, no frame time |
  | Any link on one map | under 1 ms |

## LT2: showing it

- **Where**: the link sheet (`src/PhobosRadio/UI/Dialog_LinkBudget.cs`, drawing `LinkBudget` from `src/PhobosRadio/Physics/LinkSheet.cs`), and
  wherever a relay chain's sheet is shown. Find every place the sheet is drawn before choosing; `python scripts/query-code.py` helps.
- **What**: one line, "Round trip", in seconds or milliseconds as suits the size, naming **the hop that adds most** (in the way
  `LargestLoss` names the worst loss for Plain). Example: "Round trip 0.48 s, most of it the geostationary relay".
- **Plain mode**: nothing until the round trip passes `delayFeltSeconds` (0.2 s, a new `RadioRulesDef` figure, authored, from the record's
  sources). **Operator and Engineer**: always shown.
- **Words**: in-world, never naming a mod (the owner's rule), in the radio's Keyed language file beside the sheet's other lines. Run
  `python -m phobos_modkit words list --root ../../.. --shown-by src/PhobosRadio/UI/Dialog_LinkBudget.cs` (from
  `external/phobos-modkit/python`) on the files you changed, and read what it says.
- **A figure the UI shows must affect an outcome somewhere** (the radio's rule). This one does from LT3. Say so in the changelog entry:
  "shown now, felt from a later version, when aiming by hand through long links".
- **The player guide**: the radio chapter in `docs/player-guide/` gains a short line on the round trip, since players now see it (the
  docs rule: a change to what a player sees updates its chapter in the same commit).

## When done

- **Update [signal delay](../radio/signal-delay.md)**: its status line (LT1 and LT2 built, in which version), the [A] choice per relay source,
  and anything found that differs from the design. Update this hand-off's status line to done.
- **Tell the owner**: what's committed and pushed, the version, and that it's **ready for them in Companion** (they compile and install
  everything there; never offer an install). Also say that the new `RadioRulesDef` figures (`controlFrameBytes`, `delayFeltSeconds`)
  are Def figures, not settings, so no setting changed.
- **The next step is LT7's mock-up** (the worst cases, running the real rules), then LT3 to LT5 together, each on the owner's word.
