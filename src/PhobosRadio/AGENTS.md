# Radio framework rules

Moved from the repository's `AGENTS.md` on 18 Nov 2026 (owner's go-ahead), text unchanged; that file points here. **The radio is
open again** (owner, 23 Nov 2026), after its time on the back burner from 9 Nov 2026. The design is
`docs/development/radio/radio-framework-design.md`; the pictures it was reopened for are `docs/development/archive/radio-visuals.md`.

## Performance first

- **Performance is this mod's first concern** (owner, 23 Nov 2026, reopening the radio for its map pictures: "I can see these kinds
  of features becoming a bit of a performance hog if we don't treat them with due care", and "performance is our outmost concern
  for this mod"). Where a feature's look, detail or realism would cost frame time, the cheaper form wins, and one that cannot be
  made cheap is not built. **The four points below are the agent's reading of that, for the owner to revise.**
- **A design states its cost before it is built**: what it touches (cells, things, links), how often, and what makes it run
  again. A feature with no cost written in its design record is not built.
- **Nothing runs every tick or every frame for a whole map.** Work happens when something changes (a wall, a roof, an antenna, a
  noise source, a radio put on or taken off), is spread over ticks where it is large, and is kept until the next change. A picture
  that is switched off, or whose thing is not selected, costs nothing.
- **Measured, never assumed**: anything that draws or recomputes is recorded with `python scripts/perf.py` before and after, on
  the owner's colony (ask first, as for every recording), and its design record keeps the figures. The owner's PC is a best case
  for players.
- **A costly picture is the player's choice**: it starts switched off, and a coarser, cheaper form is offered where one exists.

## Phases and the design

- **Phase 1 of the radio framework is open** (owner, 19 October 2026): local VHF/UHF on one map, as the
  design's roadmap lists it. Each later phase waits for its gate and an explicit owner go-ahead; the
  design's "refined during play" still applies to everything beyond the open phase. Research,
  verification and design records are welcome at any time.
- **Phase 3 is open** (owner, 27 Nov 2026: "Open Phase 3 and start the jamming-as-noise slice"): links, security, microwave and
  electronic warfare. Its work follows `docs/development/signals-and-defence/electronic-warfare.md`, a slice at a time in that record's order, each slice
  on the owner's word. The radar simulation has its own record since 28 Nov 2026 (the owner asked for one):
  `docs/development/signals-and-defence/radar-and-air-defence.md`, **research only: no slice of it is built without the owner's word**, in that record's
  order.
- The living design doc on claude.ai is the master copy; `docs/development/radio/radio-framework-design.md` is
  a dated snapshot of it. Refresh the snapshot when the owner asks, keeping its text as written and its
  diagrams as Mermaid. Notes from play go in the living doc's "Notes from play" table. Decisions that
  answer the design's open questions are recorded in `docs/development/project-direction.md`.
- Reference figures the design marks as unverified stay unverified until a record shows a source
  (`docs/development/radio/radio-reference-checks.md`); a Def may carry a figure with a secondary source if
  its description says "approximate", and never one with no source at all.

## Radio framework rules

- **Every letter nobody asked for draws on its home's one budget** (owner, 29 Dec 2026, card `rw-budget-rule`; RW28 in
  `docs/development/mail-and-data/research-letters-and-payback.md`): "How busy the mail is" says how much, for the colony's every home. Code that would
  write unasked asks `MailBudget.Room(home)` first and sends with `MailBudget.Deliver(letter)`, or goes through the world's post
  (`WorldPost.Happened`). What finds no room **waits**, is **told another way** (news), or **goes anyway because it has a clock** (a warning),
  and each kind says which. **An answer to the colony's own letter never draws on it.** The code guard "radio-unasked-mail" holds this:
  a file that puts mail straight in the box is listed there with why nobody can call it unasked.
- **One link-budget service decides every contact.** Plain, Operator and Engineer modes change only what
  the UI shows, never the outcome.
- **Decibels everywhere.** Gains and losses add in dB; distance follows the inverse-square law (doubling
  it costs 6 dB). Every figure in a Def names its source or says it is authored. The rules Def
  (`RadioRulesDef`) holds the starting values the design says to tune in play; player preferences
  (display mode, `metresPerCell`, the thought) are mod settings, never physics. **One setting is the exception** (owner, 3 Dec 2026, by
  card: "Yes, that one setting"): **How fast a data link runs** (`dataSpeed`) also decides how deeply a link is worked out, from simple
  rules to Shannon's limit, so hard-core players and those who want an easier game both have theirs. No other setting may.
- **Channels are capacity, never physics** (owner, 24 Nov 2026: the channel ledger, after the BVR system's). The link budget
  decides every contact; a station's channels (25 kHz each on VHF and UHF, 3 kHz on HF: the owner, 30 Nov 2026, "on HF, that is [...]
  humongous"; shared by radios taking turns) only decide which of those it can hear it serves. A new use of the radio (a caravan call, a data link) is a kind in the ledger with its own mode, never a second system
  of frequencies.
- **A link is two-way.** The link budget evaluates both directions and the worse one decides; the sheet
  names the limiting direction. Antenna height matters through ray clearance over walls
  (`docs/development/project-direction.md`); a figure the UI shows must affect an outcome somewhere.
- **Realism is a feel, not a hidden calculation.** Use the simplest model that produces the right
  behaviour, and make every rule visible to a player who wants to see it.
- **Physics sets the kit, the kit sets the play**: wavelength drives antenna size, which drives
  portability, power draw and siting. Don't hand out kit that physics says is impossible.
- **Cross-link repeaters and relays as we go** (owner, 28 Nov 2026: "We should be adding the appropriate 'cross-links' between
  repeaters and relays as we go", and "Maybe make it an AGENTS rule too for this mod"). A design record, row or feature that leans on
  repeaters (reach, channels on a repeater, a call reaching a listener) links to the section of
  `docs/development/radio/radio-advice-and-relays.md` that records them and says what it needs from them; in the same change, that record's
  "Relays" section gains a line linking back. Where a problem is one of reach, **the right repeater or upgrade is the first
  answer, before a setting** (the owner's answer of the same day, on calls nobody hears).
- **Players read "repeater", never "relay"** (owner, 15 Dec 2026, on Hiddensoul's point that "repeater" is much more fitting of the
  amateur radio feel). The convoy's mast is a **repeater mast**, the staffed outpost a **repeater site**, the modem fitted there a
  **data repeater**, and a station's own upgrade stays the **repeater**. **Names a save or a setting holds keep "Relay"**: defNames,
  C# types, language keys, `radio.relayMastLosses`, texture paths, and dated records such as `radio-advice-and-relays.md`. "Relay"
  stays right as a verb for a person passing a message on (traffic, as in the Radio Relay League), never for a machine.

- **A feature that needs someone at a radio desk calls the best colonist to one** (owner, 9 Dec 2026: "if a pawn is required to be present
  at a radio station for a particular feature to work, then a request is to be made for the most appropriate pawn as determined by our
  code to come to said radio station"). "Nobody is at the desk" is never a refusal by itself: our code picks the most appropriate free
  colonist (able to talk and hear, the feature's skill first, then the nearest), sends them to the nearest working desk whose route passes,
  and the feature's step runs when they sit, with a message saying who was asked and why. Refusals that remain still say why (nobody able,
  no working desk, out of reach). One shared helper does this: `RadioDeskCall` (Radio 0.346.0), held by the `radio-desk-call` code guard.

## Moved here from the root AGENTS.md (21 Nov 2026)

- **Worn apparel is never spawned.** A hand-held worn by a pawn has `Spawned == false`; find radios by
  enumerating `map.mapPawns` and `pawn.apparel.WornApparel` at recompute time, never through spawn hooks.
