# Other factions' boats: Part J of the strategic submarine (20 Dec 2026)

**Status (30 Dec 2026):** partly built. **Built:** who keeps one, her berth at their town, taking or losing her there, her maker's
grade and her class's name (OB1 to OB9, OB14). **Not built:** how such a boat decides at sea, and her hunters (OB10, OB11),
boarding at sea and a crew that changes sides (OB13). **Waits on:** a design for OB10. Whether they may fire on the player (OB12)
stays open for the owner.

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code today (with
`scripts/query-code.py`, the game's 1.7 build and Vehicle Framework's), **[S]** a source says so, **[I]** the agent's inference.

## Read this first

- **The owner's three answers of 20 Dec 2026** [O], by card on the Decisions page:
  - `sh-sister-sails`: **industrial factions with a coast** sail her sister, never tribes (as the agent leaned).
  - `sh-sister-differs`: **by the faction that sails her**: "a richer faction's quieter, a poorer one's louder" (against the lean of her
    look only).
  - `sh-sister-name`: **a class name for both**, which the owner gives (against the lean of "strategic submarine (sister)"). Until then
    both read "strategic submarine", from one line. **The name itself is the colony's first boat's** (card `sh-class-name`, 20 Dec 2026: "After
    the colony's first boat"; [Part B](../archive/strategic-submarine-hull.md#as-built-her-classs-name-20-dec-2026)).
  - `ob-pirates`: **pirates keep one too**, as built (as the agent leaned).
  - `ob-patrols`: **at her berth until her finding is built**, then a design of OB10 (as the agent leaned).
- **Nobody's boat exists to balance the game** (Part J's rule, and the storyteller rule): a faction has one because it has the tech, a
  coast and yards; nothing here adds a raid, a threat or an incident.
- **No faction's boat sails yet, by the owner's choice** (card `ob-patrols`). She lies at her berth. One that patrols, trails ours or fires on anyone waits on OB10 to OB12, on her
  finding by sums, and SB61's firing stays open on the owner's word.
- **Taking her uses Vehicle Framework's own claim** [C: `VehiclePawn.ClaimableBy`]: once no armed person of her faction is left on the
  map, a colonist can claim her as any vehicle. Our code only notices she changed hands.
- **Her figures are still the measuring hull's** (card `sh-her-figures`): her maker's grade moves her **quiet** alone, a few decibels
  against her class, since quiet is the figure the owner's answer named. Her speed, fuel and time under wait for her plant.

## The four questions

| | |
| --- | --- |
| **What it lets the player do** | Find a missile submarine moored at a coastal town of an industrial faction, and take her when they take the town: the best prize in the game (SB59) |
| **What it stops them doing** | Nothing. A town is no harder to attack for her: she has no crew aboard and fires nothing |
| **How it changes the way they play** | A coastal town of a rich, advanced faction is worth more to beat; the player who wants a second boat without a dry dock has a reason to go to sea |
| **Who else notices** | Her faction, which builds another after the build's days; the census and her window, which read her yard's grade |

## The rows

| Row | What [A unless marked] | Built |
| --- | --- | --- |
| **OB1 Who keeps one** [O, `sh-sister-sails`] | A faction of the world's own, humanlike, not hidden, not beaten, at industrial tech or above, with at least one town on a coast (`FactionVesselRule.Keeps`). Never the player's, never tribes or medieval factions. **Pirates are industrial, so they keep one too** [O, card `ob-pirates`, 20 Dec 2026: "Pirates keep one too"] | Framework 0.804.0 |
| **OB2 How many** | One a faction of each kind [A]: a second waits on OB10, when one at sea and one at her berth would mean something | Framework 0.804.0 |
| **OB3 Where** | Her home is the faction's coast town with the most people, the lowest world ID among equals; she stays at her town while it is still theirs on a coast, so a head count never moves her (`FactionVesselRule.Home`) | Framework 0.804.0 |
| **OB4 The ledger** | `WorldComponent_PhobosFactionVessels`: one record a faction and kind (her kind's Def name, her faction, her town's world ID, when built, her grade, home, taken or lost, and when). Saved by names and IDs, so a gone town or Def leaves nothing to resolve. A daily pass and one at each load keep it | Framework 0.804.0 |
| **OB5 Her maker's tech** [O, `sh-sister-differs`] | Each step of tech above industrial gives her 2 dB more quiet, two steps at most (a spacer faction 2 dB, an ultra one 4 dB) [A] | Framework 0.804.0 |
| **OB6 Her maker's fortune** [O, `sh-sister-differs`] | Her faction's towns in a boom, less those in hard times, as a share of its towns (-1 to 1), times 3 dB [A]. From the living economy's last verdict for each town, through the Framework's `TownFortunes` (Signals and Society fills it). **Fixed when she is built**: a faction that falls on hard times keeps a boat built in good ones | Framework 0.804.0 |
| **OB7 Her berth on a map** | On the first tick of a town's map made with her at home, she is set in the nearest open water to the map's middle that takes her 9 by 45 footprint either way round, with a cell of open water round her inside the map (`BerthSpotRule`). Open water is water she may sail by Vehicle Framework's terrain costs for her Def, with no bridge, foundation or building on it. **A town with no such water has her out at sea that day**: nothing is set, and the debug log says so | Framework 0.804.0 |
| **OB8 Taken or lost** | Every 250 ticks while she lies there: claimed by the player, the ledger marks her taken and a message says she is ours; claimed by anyone else, taken; destroyed, lost. Her faction then builds another after **120 days** [A] (`buildDays`) | Framework 0.804.0 |
| **OB9 Her grade stays with her** | Her maker and grade are saved on her hull rooms (`builtBy`, `yardQuietDecibels`) and added to her quiet figure, so a captured sister keeps her maker's yard. Her inspect pane and window say whose yards built her (in Plain mode in words, never a decibel) | Framework 0.804.0 |
| **OB10 At sea** | How such a boat decides: when she leaves her berth, where she patrols as a ledger on the world map, when she dives, trails or comes up (SB58). **A design of its own, waiting for slice `sub-s7`** [O, card `ob-patrols`, 20 Dec 2026: "At her berth until finding is built"]: until her finding by sums is built she stays at her berth, and OB10 is designed after it | No |
| **OB11 Hunters** | Their attack boats, patrol aircraft and listening posts hunting ours by the same sums (SB58). **What flies** (22 Dec 2026) [A]: patrol aircraft have real types now. The C-130 and C-295 have both served as maritime patrol aircraft [from memory, unverified]; both are in the sky traffic and may be in a town's motor pool, and Signals and Society's "looking" flights already fly out, look and report (`SkySorties`). An aircraft hunting her should be one its town keeps, and be missed when it is lost | No |
| **OB12 Firing** | SB61, left open on the owner's word | No |
| **OB13 Boarding at sea and a crew that changes sides** | SB59's boarding away from her berth, and SB60's crew that talks, from honest data only | No |
| **OB14 Her class's name** [O, `sh-sister-name`] | Both boats take one class label, written once in her base Def (`Her.xml`); her sister has no label of her own. **The class takes the name of the colony's first boat** [O, card `sh-class-name`], saved in the world and written into both labels in code ([Part B](../archive/strategic-submarine-hull.md#as-built-her-classs-name-20-dec-2026)) | Submarines 0.11.0, the label; Submarines 0.12.0, the name |

## By the vehicle rule

| Mechanic | In a raid on us | At a base we attack | Captured |
| --- | --- | --- | --- |
| The ledger | Nothing: no raid brings her | She is at her town's berth when its map is made, if water there takes her | Taken in the ledger; her faction builds another |
| Her maker's grade | | On her, read by her census as any hull's quiet | Kept, and shown |
| Cost with several about | A daily pass over the factions and towns | One search of the map when it is made, then a look every 250 ticks | A boat of ours |

## Cost to run

**Nothing here is measured.**

| Work | How often [A] |
| --- | --- |
| The ledger's pass | Once a day and once at a load: each faction's towns are read once a kind |
| Finding her berth | Once, when a town's map is made with her at home: one pass over the map's cells, each kind of water asked of Vehicle Framework once, then a table of sums tests each place in four look-ups (about 200,000 tests on a 325 by 325 map) |
| Watching her | A flag a tick on every map; a look every 250 ticks on a map where she lies |
| Her hull on a map | Her hull's own cost, which the measuring hull's recording is for ([Part B](../archive/strategic-submarine-hull.md#the-measuring-hull)) |

## Saves and removal

- **The ledger's keys** (`PhobosFactionVessels`, `PhobosVessel*`) and **her hull's** (`PhobosHullRooms_BuiltBy`, `PhobosHullRooms_YardQuiet`) are
  saved keys: never renamed.
- **Safe to add to a save**: the first pass gives every faction that keeps one its boat at once, built as the world stands then.
- **Removing D'thorga Submarines** leaves records naming a kind that is gone; the pass drops them. A sister on a map goes with the mod, as
  any vehicle of a removed mod does [I].

## The cards

| Card | Options offered | The agent's lean [A] | The owner chose [O] |
| --- | --- | --- | --- |
| `sh-sister-name` (20 Dec 2026) | Strategic submarine (sister); strategic submarine; a class name for both | As shipped, (sister) | **A class name for both**: against the lean |
| `sh-sister-sails` (20 Dec 2026) | Industrial factions with a coast; hostile factions only; the player too | Industrial with a coast | **Industrial factions with a coast** |
| `sh-sister-differs` (20 Dec 2026) | Her look only; a few figures of her own; by the faction that sails her | Her look only | **By the faction that sails her**: against the lean |
| `sh-class-name` (20 Dec 2026) | Audeamus class; Ryuketsu class; named after the colony's first boat; keep "strategic submarine" | Audeamus class | **After the colony's first boat**: against the lean. **Answered and done** in D'thorga Submarines 0.12.0; its three follow-up cards are in [Part B](../archive/strategic-submarine-hull.md#the-cards) |
| `ob-pirates` (20 Dec 2026) | Pirates keep one too, as built; only factions that are not pirates | As built | **Pirates keep one too**. **Answered and done**: already as built (Framework 0.804.0), recorded in D'thorga Submarines 0.12.0 |
| `ob-patrols` (20 Dec 2026) | At her berth until her finding is built, then a design of OB10; a ledger patrol now, with nothing found; never at sea | At her berth until finding | **At her berth until finding is built**. **Answered and done**: as built; OB10 waits for slice `sub-s7` |

## Who chose what

- **The owner (20 Dec 2026, by card):** industrial factions with a coast; her figures by the faction that built her; one class name for both,
  the colony's first boat's; pirates keep one too; boats at their berths until her finding is built.
- **The agent's, for the owner to revise:** one boat a faction; her home its largest coast town; the grade's figures (2 dB a tech step,
  two at most; 3 dB of fortune); her quiet as the one figure graded; the grade fixed when she is built; 120 days to build another; a
  cell of water round her berth; the map's middle as where her town stands.

## Limits and unknowns

- **She is never crewed at her berth.** Nobody aboard defends her, and nobody sails her off when the town falls [A]: a crew that fights for her
  comes with OB10.
- **A town beaten and left** keeps her in the ledger at home, since she was neither taken nor lost; the map she lay on is gone, so she is set
  again the next time. Damage done to her then is forgotten [I].
- **Her berth is not a berth of posts**: she lies in open water near the town's middle, whatever the town has built. A faction's harbour is
  part of the berths' own slice ([Part B](../archive/strategic-submarine-hull.md#her-berth-and-anchoring-sb10-sb11)).
- **Her fortune is the economy's last verdict**; with no living economy every town reads as ordinary.

**Linked from [the F-35B's stores](../aircraft/vehicle-f35b-stores.md)** (23 Dec 2026, design only): JW19: striking other factions' boats from the air waits for them to sail (piece `sub-s11.3`; the owner's answer of 23 Dec 2026: "Later, with other factions' boats").

**Linked from [buying her whole](strategic-submarine-order.md)** (29 Dec 2026, design only): a faction's boat may be sold to the colony (SO3, SO23), which ends it in the ledger as OB8's taken does, and another is built. **OB10's design must say when a boat at sea can be sold**: at her berth only, as it stands. **Built 29 Dec 2026** (D'thorga Submarines 0.42.0, slice `sub-so-s1`): the ledger's state is `Sold`, added last, and the faction builds another after the same 120 days. A sold boat that already stands berthed on a loaded town map is no longer watched, and since D'thorga Submarines 0.44.0 is handed over where she lies (the owner's card `so-sold-on-a-map`).

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (20 Dec 2026):** **the first two pieces of slice `sub-s11` are built** (Framework 0.804.0, D'thorga Submarines 0.11.0): every
industrial faction with a coast town keeps one of her sisters in a ledger on the world map, graded by its own yards, and she lies moored in
its town's water when the player comes to it, where she can be taken. **How such a boat decides at sea** (OB10 to OB12) **and boarding her at
sea** (OB13) **are not built**: the owner chose for OB10 to wait on finding by sums (card `ob-patrols`, 20 Dec 2026), **which is built since 24 Dec 2026** (`sub-s7`, Framework 0.899.0), so its design can begin; her maker's grade is now heard by those sums. **Pirates keep
one too**, as built (card `ob-pirates`, 20 Dec 2026), and **both boats read by her class's name**, given by the colony's first boat (card
`sh-class-name`; D'thorga Submarines 0.12.0). This record is Part J (SB58 to SB62) of
[the strategic submarine](strategic-submarine.md); rows OB1 to OB14. Her hull and her sister are in [Part B](../archive/strategic-submarine-hull.md).
