# The analyser bench in the wider world (29 Nov 2026)

**Status (30 Dec 2026):** design only. **Exists today:** the bench as a part for the Seabed Crawler, which traders already sell
with other vehicle parts (part of AB5). **Not built:** a way to make it (AB1), the colony's lab building (AB2), a laboratory
fitting and trailer (AB3, AB4), quest and ruin finds, and assaying a batch (AB8). **Waits on:** the owner's word for each slice;
`fc-s2` needs AB1.

**Why.** The owner asked "What's the analyser bench for?", then "Maybe we can make it a part of the normal game world too?" Today the
analyser bench (`PhobosVehicles_AnalyserBench`, D'thorga Vehicles) is one part for the Seabed Crawler's advanced laboratory, and nothing
else. It has its own picture since D'thorga Vehicles 0.135.4 (29 Nov 2026, the docs pictures audit's G3, the owner's pick).

**A further use, proposed 3 Dec 2026:** reading soil and water samples for [D'thorga Chemistry](../machines-and-chemistry/chemistry.md#finding-out-ch24-to-ch27).

## Read this first

- **It cannot be made today.** Its recipe was set aside with the submarine work (`recipeUsers` empty, `Items.xml`), and its research,
  advanced marine science, can only be done inside a vehicle laboratory: a vehicle lab to unlock the part that makes a vehicle lab
  hi-tech. Row AB1 opens an ordinary route.
- **The vehicle laboratory already works on any vehicle** (`CompPhobosFieldLab`, D'thorga Framework): scientists seated aboard research
  while it travels (half speed) or parks; grade 1 is a simple bench, grade 2 a hi-tech bench with its equipment
  (`FieldResearchRule.Lab`). Only the Crawler switches it on, through its own upgrade tree [C, 29 Nov 2026].
- **A fitting cannot give a vehicle a laboratory yet**: fittings scale stats (and the lab's start at 0) and cannot add seats. Row AB3
  needs new code for that.
- **The game's multi-analyzer is the model for the colony building**: a facility beside a hi-tech research bench that adds research
  speed and unlocks projects naming it. A new facility can add speed; it cannot stand in for the multi-analyzer where a project names it.
- **Medicine has no diagnosis yet.** D'thorga Medical has no lab-test mechanic; its systems read only visible conditions [C]. The
  medical part is recorded, to be decided later (the owner's card).
- Submarine work stays on the back burner: nothing here changes the Crawler, which keeps using the bench as it does.

## The owner's cards (29 Nov 2026)

| # | Question | Options, as put | Answer |
| --- | --- | --- | --- |
| 1 | Which parts | Field labs in land vehicles (recommended) · A building in the colony · Traders and loot · Medical tie-in | **All four** |
| 2 | In the colony, beside a research bench | Faster research (recommended) · Faster, and hi-tech on a simple bench · Hi-tech on a simple bench only | **Faster research** |
| 3 | How a vehicle gets a lab | A laboratory fitting (recommended) · The field laboratory trailer · Both | **Both** |
| 4 | Making and unlocking it | New research after multi-analyzer (recommended) · Keep the marine science route | **New research after the multi-analyzer** |
| 5 | Medicine | Record it, decide later (recommended) · Lab tests improve tending · Lab tests reveal hidden conditions | **Record it, decide later** |

## The rows

| # | Row | What it is | Lets · Stops · Changes · Who else notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| AB1 | **Making it** | A research project, "analytical instruments", after the game's multi-analyzer, at an ordinary hi-tech bench [A: its cost]; then the bench is crafted at the fabrication bench from its present ingredients (40 steel, 10 plasteel, 6 components) [as written today]. The Crawler's advanced laboratory keeps using it | **Lets** any colony make it. **Stops** the chicken-and-egg. **Changes** nothing else. **Noticed by** the research tree | XML: a project, a recipe. Nothing runs | None |
| AB2 | **In the colony** | A small lab building made from one analyser bench: set beside a simple or hi-tech research bench, with power (150 W [A]), it adds research speed, +10 % [A], one per bench, as the game's multi-analyzer does (a facility linked by patching both benches' lists, as our medical machines link to beds) | **Lets** a colony research faster with a modest part. **Stops** nothing. **Changes** where power and parts go. **Noticed by** the research benches, the power grid | XML: a ThingDef with the game's facility comp. No code of ours; nothing runs beyond the game's own facility link | None |
| AB3 | **A laboratory fitting** | A fitting for vehicles with room aboard (the Osprey's cabin, the C-27J and C-17 holds, trucks with a cabin or deck [A: the list]): fitted, passengers with Intellectual 7 or more research as the Crawler's scientists do, half speed under way; fitting an analyser bench as well makes it grade 2, hi-tech capable. Its draw is the laboratory load the boats already have, added to land and aircraft loadouts | **Lets** convoys and flights research on the way. **Stops** nothing. **Changes** what an expedition takes and who rides in it. **Noticed by** the research projects, the vehicle's power, the caravan | C#: the laboratory reads a fitting's grant and figures as well as its own stats, and counts seated passengers as scientists when the fitting is in. Cost as today's laboratory: a rare tick a vehicle | None |
| AB4 | **The field laboratory trailer** | The trailer already recorded as [Q10](../vehicles/vehicle-trailers.md) built: a canvas-room laboratory towed behind a truck, set out with a research bench, and with power the analyser bench's link | **Lets** a camp research in the field. **Stops** nothing. **Changes** what a camp brings. **Noticed by** the camp, the research benches | XML and the trailer's own art (paid), on the existing camp and set-out code | None |
| AB5 | **Traders and loot** | Exotic traders (orbital and caravan) sometimes carry one or two; it turns up in ancient complexes and as a quest reward [A: which lists, read from the game before building] | **Lets** a colony find one before it can make one. **Stops** nothing. **Changes** what is worth buying. **Noticed by** traders, quests | XML patches, as D'thorga Farming adds seed to traders | None |
| AB6 | **Medicine (later)** | Recorded for a later decision, the owner's card 5: a lab test at the bench that **speeds diagnosis** (a tend bonus for infections and diseases), that **shows a disease's progress precisely**, or that **reveals conditions other mods hide** until symptoms show (D'thorga Medical's planners would then see them at once) | To be answered when chosen | A record of its own, in D'thorga Medical | To be graded |
| AB7 | **Pictures** | The item's own picture (done: G3, Vehicles 0.135.4), the colony building's (paid, two tries), the trailer's (paid) | | Paid art, one card each, real art before a first test | |
| AB8 | **Assaying a batch (later)** [A, added 24 Dec 2026 from [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md), its FC14; design only] | A sample of a batch from a works, read at the bench: what it is, how much, and what else is in it. The answer is written to the batch's lot | **Lets** the player know a medicine is good before anyone takes it. **Stops** nothing: an unread batch can still be used. **Changes** what the bench is for. **Noticed by** the doctor, a buyer, the batch's record | A bill at the bench; needs AB1, and lots (machine systems' MS23) | None |

**Agent default for the owner to revise: the analyser bench moves to D'thorga Framework's core** as a general part, keeping its defName
`PhobosVehicles_AnalyserBench` so saves and the Crawler's recipe are unchanged, because the colony building, the vehicle labs and
medicine all use it, and not every player runs D'thorga Vehicles.

## The four questions

| Row | Lets | Stops | Changes | Who else notices |
| --- | --- | --- | --- | --- |
| AB1 | Making it anywhere | The chicken-and-egg | Nothing else | The research tree |
| AB2 | Faster research | Nothing | Power and parts | Research benches, the grid |
| AB3 | Research on the move | Nothing | Who rides along | Projects, the vehicle's power, the caravan |
| AB4 | Research in a camp | Nothing | What a camp brings | The camp, research benches |
| AB5 | Finding one | Nothing | What to buy | Traders, quests |

## Risks and settings

Nothing here can lose the player anything: every row adds a choice and takes none away. **No setting is proposed** (grade: none, the
agent's, for the owner to confirm).

## Cost

AB1, AB2 and AB5 are Defs and patches: nothing of ours runs. AB3 adds no new loop: the laboratory's existing rare tick, one a fitted
vehicle. AB4 runs on the camp's existing set-out code.

## An order of slices (agent's default)

| Slice | Rows | Why |
| --- | --- | --- |
| 1 | AB1, AB2 (and AB7's building picture) | The bench can be made, and does something at home |
| 2 | AB5 | It turns up in the world |
| 3 | AB3 | Laboratories in vehicles with room aboard |
| 4 | AB4 | The field laboratory trailer, with its own design pass and art |
| Later | AB6 | When the owner chooses its medical form |

## Sources

- Our code, read 29 Nov 2026: `src/PhobosFramework.Vehicles/Systems/CompPhobosFieldLab.cs`, `src/PhobosFramework/Rules/ResearchRules.cs`
  (`FieldResearchRule.Lab`), `mods/PhobosVehicles/Defs/Phobos/Vehicles/SeabedCrawler/` (`Items.xml`, `Research.xml`,
  `UpgradeTree_SeabedCrawler.xml`), `src/PhobosFramework.Vehicles/Defs/FittingDefs.cs`, `mods/PhobosMedical/Common/Patches/Phobos/Medical/Beds.xml`,
  `mods/PhobosFarming/Common/Patches/Traders_Seed.xml`.
- The game's own Defs, read with `python scripts/query-defs.py show MultiAnalyzer` and `show HiTechResearchBench`.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X9: the bench's findings arrive as pages of the patient's chart.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): no new bench is added for research (rule 4 of that record); a specimen or a sample asked for in joint research would be read on this bench where it exists.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (29 Nov 2026):** design only; nothing is built. The owner chose all four parts and answered four cards the same day
([below](#the-owners-cards-29-nov-2026)); each slice is built on the owner's word, in the [order](#an-order-of-slices-agents-default).
