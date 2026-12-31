# D'thorga Factory Additions changelog

Maintained from 28 October 2026. Draft entries record preparation, not Steam publication; nothing is
published yet. unless an entry says the owner tested it.

## [Unreleased]

## [0.24.0] - 2026-12-31 - Draft

A lesson on the automated fabrication bay: this mod's part of slice wz-s7 (docs/development/screens-and-first-steps/wizard-guide-settings-audit.md), from the owner's cards of 31 Dec 2026. Its words are the agent's, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **A lesson in the game's Learning Helper on the automated fabrication bay**: its input cells, and why it waits. It comes once you have built one, with a button to its page in the D'thorga Guide.

### Save compatibility

- Safe to update or go back mid-game.

## [0.23.4] - 2026-12-31 - Draft

The setup wizard, looked at whole: this mod's part of slice wz-s1 (docs/development/screens-and-first-steps/wizard-guide-settings-audit.md), from the owner's cards of 31 Dec 2026. No setting is added, removed or given a new default.

### Changed

- **Its setup question stands on the page about fields and machines**, not before you start.

### Save compatibility

- Safe to update or go back mid-game.

## [0.23.3] - 2026-12-28 - Draft

Found by the audit the owner called on 28 Dec 2026, with the savings the owner asked for beside it. The change is the agent's choice, for the owner to revise. No setting is added, removed or
given a new default.

### Changed

- **Belts cost a little less to run.** A belt looking for the storage beside it reads that cell's things directly, without the game's slower search by kind. Nothing changes in play.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.23.2] - 2026-12-27 - Draft

Vanilla Expanded Framework fixed the lost and repeated batches in its build of 12 Dec 2026, so the output guard is cut back to what that build does not do (row 24 of docs/development/temporary-patches.md; read in its code on 27 Dec 2026). The words are agent-authored. No setting is added, removed or given a new default.

### Changed

- **Machines fill an ordinary output hopper to the last item.** They used to stop while a whole batch would not fit; now what fits goes
  in, and the rest follows as the hopper makes room.
- **A machine whose output hopper is blocked by something else says it is too full.** It used to stand still without a word.

### Fixed

- **A full output hopper keeps what it holds.** A finished weapon or other thing that never stacks was put in all the same, and what
  was there was thrown out beside it, onto a belt if one was near.
- **The rest of a big batch can't come out twice.** If a pipe network took over while a batch was part-way into a hopper, it was given
  the whole batch again.

### Dependencies

- Needs Vanilla Expanded Framework's build of 12 December 2026 or newer, which Steam installs by itself. With an older one, a deep hopper
  takes only one stack of a machine's goods, and the log says so.

### Save compatibility

- Safe to update mid-game. A batch part-way out in your save carries on from where it was and comes out once. Going back to an older
  version while a batch is part-way out can make that one batch again.

## [0.23.1] - 2026-12-24 - Draft

One more thing is noted by itself, for testing (slice ta-s6.1; docs/development/accepting-tests.md; the owner's go of 24 Dec 2026). The words are agent-authored. No setting is added, removed or given a new default, and nothing plays differently.

### Changed

- **With Seen in play on, a machine that takes its ingredient from a stack behind another notes it** in the game's log. It is for testing and off by default: the setting is Note features as they are seen working, in D'thorga Framework.

### Save compatibility

- Safe to update mid-game.

## [0.23.0] - 2026-12-20 - Draft

Needs D'thorga Framework 0.810.0. Slice fx-s1 of docs/development/more-effects.md, on the owner's go of 20 Dec 2026 ("What slices can be run in unison? If you can propose them as new sessions") and their cards fx-s1-scope ("All of it, FX1 to FX11") and fx-vent-look ("Honest, and always something"). Looks only; no setting is new, and D'thorga
Framework's Building effects governs them.

### Added

- **The automated fabrication bay sparks while it works**: welding sparks and a flickering white arc at its working end while a bill is
  under way, and none while it waits.

## [0.22.0] - 2026-12-19 - Draft

No setting is new or changed; two are now asked in D'thorga Framework's setup wizard. The question's wording and how each play style
answers it are the agent's choices of 19 Dec 2026, for the owner to revise (docs/development/first-load-setup-wizard.md).

### Added

- **The setup wizard asks whether factory bills need piped water**, only while Dubs Bad Hygiene is loaded: no water (Gentle), piped water of
  any quality, or piped water with dirty water able to poison the food (Standard and Harsh, as before).

### For modders

- The two settings register with the wizard as factory.waterRequired and factory.dirtyWaterPoisons, and leave the setup coverage test's
  backlog.

## [0.21.0] - 2026-12-18 - Draft

No mod setting is new or changed: the new switch is a button on each machine. The owner's request of 18 December 2026; the design is
docs/development/systems/factory.md, "Bring missing materials".

### Added

- **Haulers can bring a factory machine the materials its hoppers lack**: a "Bring missing materials" button on every factory
  machine that takes from hoppers, VFE Factory's, the fabrication bay and other mods' alike, off to start with. On, haulers carry it
  what its current bill still needs, several at once on a big machine, and never from a hopper on any machine's input cell. A bill
  set to repeat forever still waits until its hoppers hold some of everything.

### Save compatibility

- Safe to add: every machine starts with the button off. Safe to remove, though a hauler caught mid-delivery may log an error at
  the next load and drop what it carries.

## [0.20.1] - 2026-12-17 - Draft

No setting is new or changed.

### Fixed

- **The automated fabrication bay names the ingredient it is really missing**: a bill made from several items (the geostationary
  satellite's plasteel, gold, components and chemfuel) said "Missing inputs: (Gold): 0/120" while it waited for 120 plasteel, as
  VFE's Pipe System named every missing ingredient after the last one loaded on bills that may not mix kinds. Only bills with an
  "any textile" or "any leather" ingredient keep that rule now, where it belongs. VFE Factory's own machining bay bills keep the
  wrong name, as that is VFE's code.

### Save compatibility

- Safe both ways. A bill already queued takes the change at the next load.

## [0.20.0] - 2026-12-14 - Draft

No setting is new or changed. Needs D'thorga Framework 0.683.0. Agent-authored text in this version: the first-steps letter, for
the owner's review.

### Added

- **A new colony's first-steps letter says what is worth knowing in the first days**: the belts switch on storage buildings.

### Save compatibility

- Safe both ways. Only a new colony gets the letter.

## [0.19.1] - 2026-12-12 - Draft

No setting is new.

### Fixed

- **Belts cost less beside a switched-off hopper** (the owner's performance recording of 10 Dec 2026, where a belt's pull took 0.23 ms
  a tick once any hopper anywhere was switched off): the mod now keeps the cells such storage stands on, so a belt beside anything else
  goes straight to VFE Factory's own code. Belts behave exactly as before.
- **Waking stuck belts costs less** (the same recording: 0.12 ms a tick): every belt's tick now reads only its state, and counts its items
  only while it is waiting. Stuck belts are woken as before.

## [0.19.0] - 2026-12-10 - Draft

### Changed

- **The setup wizard says what this mod changes in The Dead Man's Switch and Vanilla Chemfuel Expanded**, one line for each.

## [0.18.0] - 2026-12-10 - Draft

### Changed

- **Its card in the setup wizard** says, with Vanilla Factions Expanded - Factory loaded, what ours does with it. Its questions need D'thorga Framework 0.571.0.

## [0.17.2] - 2026-12-08 - Draft

### Changed

- **The README opens with the mod's picture** (the player docs refresh, 5 Dec 2026), the one the game's mod list shows.
  Nothing in play changes.
- **The README's links to the two design records point to their new place** in the development archive (the docs
  rewrite, 24 Nov 2026); how the mod works now is on a living page beside them. Nothing a player sees changes.
- **The art and sound records no longer ship in the mod's folder** (the owner's choice of 23 Nov 2026, in the docs rewrite).
  The notes saying how each picture and sound was made moved to the repository's assets folder, so installing the mod no longer
  copies them into the game's Mods folder; the next install leaves the old copies in its backup. Nothing a player sees changes.
- **The README is slimmer**: what the mod needs, its real gotchas, what it adds, its settings and links; the notes for modders and
  the checks done are on the repository's modders' page for this mod. The Workshop draft's tested line now names the deep
  hopper's four stacks too. Nothing in play changes.
- **The README's version line names every test passed so far**, as its gotchas already did. Nothing in play changes.

## [0.17.1] - 2026-12-07 - Draft

No setting is new.

### Fixed

- **Belts cost less when nothing of ours concerns them** (the owner's performance recording of 6 Dec 2026, where a belt's pull
  took 0.2 ms a tick, our largest cost while ticking): the mod now counts, as storage is built, removed or switched, the hoppers
  switched off or obeying their filter and the ordinary storage switched on. While there are none, a belt's pull, and a machine's
  input cell, go straight to VFE Factory's own code. Belts behave exactly as before.

## [0.17.0] - 2026-12-06 - Draft

The UI kit and a third code tidy, built over several commits; this entry grows as they land. No setting is new. The design is docs/development/ui-kit-2026-12-06.md.

### Changed

- **Seen-in-play notes go through the Framework's one helper** (6 Dec 2026): sixteen copies of the same code became one. Nothing in play changes.

### Fixed

- **A missing picture shows a mark of ours, never the game's red X** (6 Dec 2026): the belt access button, when VFE Factory's conveyor has no picture. Nothing changes where it has one.

## [0.16.1] - 2026-12-05 - Draft

### Dependencies

- **The game's mod list opens D'thorga Framework's Steam page when the Framework is missing**, instead of GitHub, and Steam lists the
  Framework under Required items from this version's upload. Nothing changes in play.

## [0.16.0] - 2026-11-28 - Draft

The machining bay fills a whole stack

### Changed

- **The machining bay fills its output hopper with a whole stack of anything that stacks** (the owner's report of 28 November 2026: hand-held radios backing the factory up). VFE Factory gives every machining bill an output limit of 1, meant for guns, so the bay stopped with two in the hopper whatever the item; for an item that stacks the limit is now its stack less one batch. Guns and everything else that never stacks keep VFE's limit.

### Save compatibility

- Safe: the limits are set when the game loads and never saved.

## [0.15.0] - 2026-11-28 - Draft

A setup wizard page

### Added

- **A page in D'thorga Framework's setup wizard** (the owner's cards of 28 November 2026): an introduction to the mod and what it changes in Vanilla Furniture Expanded - Factory. Nothing in play changes.

## [0.14.2] - 2026-11-18 - Draft

The deep hopper's testing note costs nothing with testing notes off

### Fixed

- The deep hopper's testing note no longer puts its text together when D'thorga Framework's testing notes are off, as they are by default. Nothing a player sees changes.

### Compatibility and limits

- Safe with a running save.

## [0.14.1] - 2026-11-18 - Draft

A deep hopper holds four stacks of a machine's output

### Fixed

- **A deep factory hopper on a machine's output cell now fills all four of its places.** Machines only ever added to the first stack
  they found, so the automated cannery stopped at 75 canned soups with three places empty (owner's report). A batch now tops up the
  stacks there and starts a new one in a free place, and the machine waits only when the hopper has no room left: 300 canned soups.
  Items that don't stack, such as bionics, fill all four places too, identical ones included. Canned soup's stack limit is unchanged
  everywhere; an ordinary hopper still holds one stack.

### Save compatibility

- Safe to add to a running colony and to remove. Nothing new is saved; a batch caught part-way out uses the remainder the mod already
  keeps for oversized batches.

### Compatibility and limits

- The too-full message still names the bill's limit (max 75 units), which is now per stack in a deep hopper.

## [0.14.0] - 2026-11-17 - Draft

Hoppers shared with The Dead Man's Switch (universal hoppers UH6)

### Added

- **With The Dead Man's Switch, each mod's hoppers feed the other's machines.** VFE Factory's factory hopper and our deep factory hopper
  link to its automatic benches (auto mill, furnace, reaction chamber, machine printer) like its own feed hopper, so a belt can fill a
  hopper that such a bench then draws from with no colonist. Its feed hopper becomes a factory hopper: belts take from it, only what its
  storage settings allow, and VFE Factory's machines read it on an input cell, so its chunks can reach the automated masonry saw and
  smelter.

### Changed

- The README's dated checks note that RimWorld 1.6 was retired on 8 November 2026. No change in play.
- The README is cut to today's gotchas, what each part does linking the player guide's Factory chapter, the settings and links for modders. How to play, with every bill's figures, moved to the guide; the fault diagnosis, the README's modder notes and its dated checks moved to the design record; version notes live in this changelog. No change in play.

### Save compatibility

- Safe to add to a running colony and to remove: XML only, nothing saved. A bench and hopper linked while it was active are simply
  unlinked after removal.

### Compatibility and limits

- Only while The Dead Man's Switch is active. Its plain benches may also link to a factory hopper within 6 cells, which gives them
  nothing. Belts and machines take from its feed hopper whether or not its auger has power; its own benches still need it powered.

## [0.13.0] - 2026-11-13 - Draft

Vehicle parts on the production line

### Added

- **The automated fabrication bay makes vehicle parts**: every part made at D'thorga Framework's vehicle parts bench, kits and assemblies included, as a bill on the bay, so services and fittings are not held up by hand-made parts. Only while Vehicle Framework is active; parts made of a material plus other parts stay at the bench, and the startup log names them.

### Changed

- The Workshop preview is a new picture, a small factory and conveyor at dusk, with the name added by script. No change in play.
- The mod's description and README now carry the spelling dthorga beside D'thorga, so a search without the apostrophe finds it. The description says it is community-created by House D'thorga.

### Compatibility and limits

- VFE Production's assembly bench and RimThunder's assembly platform are not covered: their items come from separate recipes, which the bay's bill maker does not read, and VFE Factory's own assembler already makes components.

## [0.12.2] - 2026-11-10 - Draft

From the owner's ammunition press, which lost nine bills whose recipes were only missing for that session.

### Fixed

- A bill whose recipe does not exist now is set aside instead of removed. Its settings are saved with the machine, and it comes back with a message at the next load where the recipe exists again.

### Save compatibility

- Safe on an existing save. Bills already removed by 0.12.1 and then saved cannot be brought back, because the save no longer holds them. If this mod is removed, set-aside bills are lost and nothing else changes.

## [0.12.1] - 2026-11-10 - Draft

From the owner's ammunition press, whose bills could not be cancelled (10 November 2026). **Tested in game by the owner, 10 November 2026: 9 bills removed, and the press is back to normal.**

### Fixed

- A factory machine holding a bill whose recipe no longer exists, such as one another mod has stopped defining, threw errors every frame and could not have the bill cancelled. Such bills now come off the machine when the colony loads, anything they held is set down beside it, and a message says so.

### Save compatibility

- Safe on an existing save. Bills with no recipe are removed at the next load, and stay gone once you save.

## [0.12.0] - 2026-11-09 - Draft

From the owner's rule of 9 November 2026: anything that takes water or piping has its own pipes beneath it.

### Added

- With Dubs Bad Hygiene, the conveyor oven has its own plumbing beneath it, so a pipe touching any side connects and a run passes through. Needs D'thorga Framework 0.57.0.

### Save compatibility

- Safe on an existing save, which converts by itself at the next load. Pipes already there are left alone. If this mod is removed later, what it laid stays as ordinary hidden pipe.

## [0.11.6] - 2026-11-09 - Draft

### Fixed

- A saved bill whose recipe has since lost an ingredient could not be repaired: the repair threw, the bill never ran, and every batch end on a running bill threw again. It now rebuilds, and the ingredients it held are set down by the machine.

### Changed

- Dates in this mod's records that were written a day ahead now read 8 November 2026. Text only; nothing in game changes.

## [0.11.5] - 2026-11-08 - Draft

No change in play on 1.7.

### Compatibility and limits

- RimWorld 1.7 only: the 1.6 build, its load folder and 1.6 in the About file are gone (owner, 8 November 2026: 1.6 is a dying version). Players on 1.6 keep the last version that had it.

## [0.11.4] - 2026-11-07 - Draft

The owner's report of 7 November 2026 (evening): an automated machining bay seemed to read only the first stack in a deep factory hopper. Read from Pipe System 1.7 and the owner's save.

### Fixed

- A bill saved before its recipe changed is rebuilt from the recipe the first time it ticks after a load (if it has not started) or when it next finishes a batch: counted ingredients are set down beside the machine, the target count is kept, and a message names the bill and the machine. Pipe System built a bill's ingredient list once and never compared it with the recipe again, so after a recipe change the bill asked for the old ingredients for ever.
- An item on an input cell that a bill's saved ingredient list cannot take is skipped instead of throwing. The exception ended the hopper scan before the items behind it on the cell were read, which looked like a hopper read only as far as its first stack.
- A bill's ingredient left marked as being filled by Pipe System's own hopper scan (it marks the ingredient it was called for whenever it takes any item, and unmarks only the one the item went to) is unmarked again. Cosmetic for hopper-fed bills, which pawns never deliver to.

### Compatibility and limits

- Machines still draw only from their input cells, every stack on them; the README now says so, and that pawns never deliver to a hopper-fed machine.

## [0.11.3] - 2026-11-07 - Draft

No change in play intended.

### Changed

- The machines read Dubs Bad Hygiene's plumbing through D'thorga Framework's shared reader, the same code as before, moved so the
  oxygen electrolyser in D'thorga Medical Equipment uses it too.

- The Workshop preview is a generated background, with the name added by script, in place of the placeholder. No change in play.
- The description now carries the disclaimer in the wording Ludeon's EULA requires. It said only that the mod is not official and not endorsed. No behaviour change.

### Dependencies

- **D'thorga Framework is now required**, loaded before this mod. Every D'thorga mod with code depends on it; this one does from
  this version.

### Compatibility and limits

- README brought up to date: the opening names the output fix for every machine and piped water, the gotchas give the supported
  versions instead of a build step, the save note names what 0.11.x saves, the startup log line and switch count are current, the
  bottle tap starts switched on, and a diagram shows how belts, hoppers and machines connect.

## [0.11.2] - 2026-11-04 - Draft

A native RimWorld 1.7 build, which now leads (owner, 4 November 2026); the 1.6 build stays as the minimum backwards support
until 1.6 is retired. No behaviour change.

### Changed

- The assembly is built twice, against the 1.7.4998 reference on .NET 10 with Harmony 3 and against the 1.6 reference as before;
  the game loads its own version's folder (1.7/Assemblies or 1.6/Assemblies, and Mods/DubsBadHygiene/1.7 or 1.6 for the hygiene tie-in). Until now 1.7 loaded the 1.6 build.

### Compatibility and limits

- Vanilla Expanded Framework and Dubs Bad Hygiene ship 1.7 assemblies, which the 1.7 build references; VFE Factory ships only 1.6, so both builds reference that one, as the game itself loads it on 1.7. Harmony 3 accepted every patch at build time; whether each still applies in play is unchecked.

## [0.11.1] - 2026-11-03 - Draft

A corpse now gives its meat once, so the automated mincer no longer makes meat for ever. Owner's report.
in game.

### Fixed

- A batch too big for its output hopper no longer repeats for ever. A mincer's batch is the corpse's meat: 140 for a
  human, 301 for a grizzly. A hopper holds one stack of 75 and a deep hopper four, so 300. Pipe System put down what the output hopper could hold, threw the rest away and
  tried the same batch again, so one corpse went on making meat for as long as belts kept emptying the hopper, and the
  machine never took the next corpse. Read in Pipe System's code, the game's code and a colony's save.
- The batch now comes out in parts. The machine puts down what the hopper can hold, waits and says the output hopper is
  too full, and puts down more as the hopper empties. It takes the next corpse once the whole batch is out: 140 meat
  from a human, whichever hopper is used. This covers every factory bill whose batch can pass one stack.
- Our own 0.5.1 output fix made this worse. Before it, the repeat stopped (destroying the rest of the batch) whenever a
  stack was still on the hopper at the machine's next check. With it, the machine waited for the hopper to empty and
  then repeated the batch every time.
- A machine no longer goes on saying its output hopper is too full after placing a batch in a hopper that has emptied.

### Balance

- Meat from mincers drops to what corpses really hold. Lines that were living on the endless meat, including
  neutroamine from human meat, will now need real corpses. Items already made are left alone.

### Save compatibility

- Safe to add and remove. A mincer stuck in a save puts out that corpse's full meat once more and then carries on.
- While a batch is part-way out, what is left is saved on its bill as two small values. The game ignores them if you
  remove the mod, and the machine goes back to VFE Factory's own behaviour.

### Compatibility and limits

- A different item in the output hopper blocks it, and the machine now says too full. Clear the item and it carries on.
- The number in the too full message is the bill's limit, in Vanilla Expanded's wording, not what the hopper holds: a
  mincer can say max 300 while one stack of 75 fills its hopper.
- With Dubs Bad Hygiene, a food batch split into parts rolls for dirty water once per part, not once per batch. A
  gameplay simplification.
- Items made of a material keep Pipe System's own output step; those bills make one item per batch.

## [0.11.0] - 2026-11-02 - Draft

Factory hoppers get the Belts may take from here switch, so belts can be told to leave one alone. Owner's request. Agent-authored
text in this version: the new texts, for the owner's review.

### Added

- Belts may take from here on every VFE Factory hopper and deep factory hopper. It starts on, so nothing changes until
  you use it. Off, no belt takes from that hopper, whichever side the belt is on.
- A hopper switched off still receives from belts that point into it, still feeds any factory machine whose input cell
  it is on, and still lets colonists take from it under Allow taking. Its inspect text says "Belts may not take from here."
- The same switch on storage flagged as a hopper: the chemfuel tap and the corpse fridge from seobongzu's Fridge mod. It uses the
  same rule, and it answers the corpse fridge's old gotcha that any belt touching it empties it.

### Save compatibility

- Safe to add: hoppers you already have start with the switch on. A hopper's switch is saved only when it is off. If you
  remove the mod, every hopper feeds belts again.

### Compatibility and limits

- Each hopper has its own switch, even in a linked storage group. Select several and click once to set them together.
- A switched-off output hopper fills up and its machine then waits, unless colonists empty it.

## [0.10.0] - 2026-11-02 - Draft

With Dubs Bad Hygiene, the conveyor oven's wet bills need piped water, and contaminated water can poison food. The
owner asked for both, each with its own option, starting with the ovens. Agent-authored text in this version: the option and
inspect texts, for the owner's review.

### Added

- With Dubs Bad Hygiene: Cook simple soup (20 L a batch), Prepare simple soup (40 L), Make mass-produced meals (10 L),
  Make baby food (2 L) and Make pumpkin spice coffee (10 L) draw water as they work. Kibble, pemmican and survival
  meals stay dry.
- A pipe under the oven or against its side feeds it, from any water tower on that plumbing.
- With no water the oven pauses. The batch keeps its ingredients and progress and carries on when water returns, and
  the oven's inspect text says what is missing.
- Food poisoning from contaminated water, using the game's own food poisoning: a batch made entirely with contaminated
  water has a 25% chance of being poisoned, the stack blends it, and the game's message names contaminated water as the
  cause. Soup and mass-produced meals only, because uncooked soup, baby food and coffee can't carry food poisoning.
- Options, under Mod settings, D'thorga Factory Additions: Factory bills need piped water, and Contaminated water can
  poison food. Both start on and take effect at once. The page appears only while Dubs Bad Hygiene is active.
- For modders: Phobos.Factory.Hygiene.WaterUseExtension on a bill and Phobos.Factory.Hygiene.CompFactoryWater on its
  machine make any factory bill use water.

### Balance

- Every litre figure and the 25% are authored. Five soups weigh 2 kg against 1.2 kg of raw food, so at least 0.8 L stays
  in the food; the rest of the 20 L stands for boil-off, rinsing and wash-down.
- Untreated water is safe in these bills because they cook the food. This is a gameplay choice.
- At base speed an oven uses 200 L a day on cooked soup, 125 L on mass-produced meals, 500 L on uncooked soup, about 67 L
  on baby food and 150 L on coffee. A Dubs Bad Hygiene shower uses 50 L and a bath 190 L.

### Save compatibility

- Safe to add. **Ovens on these bills pause until they have water, in colonies you already have**, unless you switch the
  option off.
- Safe to remove as far as plumbing goes: the oven only reads your pipes and changes none of them. Food already poisoned
  stays poisoned, and the game's message then gives a number as the cause, not a name.

### Compatibility and limits

- Dubs Bad Hygiene's lite mode has no plumbing, so bills need no water there.
- A paused oven still uses power, as it does while its output hopper is full.
- Contaminated water in uncooked soup has no effect on the soup a pot makes from it.
- Only the conveyor oven so far. Neutroamine and other wet factory bills come after this has been tested in game.

### Dependencies

- A second assembly, PhobosFactory.Hygiene.dll, loaded only while Dubs Bad Hygiene is active. Nothing changes for
  players without it.

## [0.9.1] - 2026-11-02 - Draft

The stock soup bill no longer makes 16 times the food put in. Owner's decision.

### Balance

- With Vanilla Cooking Expanded: VFE Factory's Prepare simple soup now makes 1 uncooked soup a batch instead of 8.
  40 raw meat and 40 raw plant food hold 4 nutrition, which is what Vanilla Cooking Expanded's own recipe asks for
  one uncooked soup. That soup then makes 10 soups in a pot (8 nutrition) or 10 canned soups in the cannery (9).
- The bill's time and ingredients are unchanged, so a cannery now needs about three ovens to keep it busy. Before,
  one oven kept it busy many times over.

### Save compatibility

- Safe to add. Uncooked soup already made stays and cooks as before, and a batch in progress finishes at the new
  yield. Removing the mod brings back the 8 a batch.

### Compatibility and limits

- If VFE Factory corrects the bill itself, this change steps aside and logs nothing.
- Only the simple soup bill is changed, because VFE Factory has no other. Its mass-produced meals use the same
  formula correctly and are unchanged.

## [0.9.0] - 2026-11-02 - Draft

Soup that comes out of a factory ready to eat. VFE Factory's only soup bill makes uncooked soup, which then needs
an electric pot and a colonist to load it, so it stops an automated line. Owner's request. Agent-authored text in this version: the bill's label
and description, for the owner's review.

### Added

- With Vanilla Cooking Expanded: Cook simple soup, on VFE Factory's conveyor oven. 20 raw meat and 20 raw plant
  food make 5 simple soups in 6,000 ticks. It needs the same research as the stock soup bill (Soup cooking and
  Basic factories). The stock Prepare simple soup bill stays.

### Balance

- The same yield as Vanilla Cooking Expanded's bench and pot: 2 nutrition of raw food makes 5 soups, 4 nutrition of
  food. Mass-produced meals make 3.6 from the same inputs in 4,800 ticks, so soup gets a little more from the food
  and a little less from the machine's time. The 6,000 ticks are authored.
- Five soups and four mass-produced meals are both worth 60 silver, so this bill sells for no more than the oven's
  meals do.
- Much less food per batch than the stock uncooked route, on purpose. The stock bill makes 8 uncooked soups from 80
  raw food, and a pot turns each into 10 soups: 64 nutrition of soup from 4 of raw food, worth 960 silver. It uses
  VFE Factory's meal formula, which looks like an oversight (our reading). The lower yield is a gameplay choice.
- Output limit 5 (soup stacks to 10, a batch is 5), so two batches share a stack and then the oven waits.

### Save compatibility

- Safe to add. Before removing the mod, or Vanilla Cooking Expanded, remove this bill from each conveyor oven's
  Processes tab, as for every bill this mod adds.

### Compatibility and limits

- Simple soup only, because VFE Factory automates no other soup.
- The batch is always 5, whatever the ingredients' nutrition. Most raw food is 0.05 a unit.
- Soup keeps its ingredients, so human or insect meat in the hopper brings the usual thoughts, as in the stock bills.
- A belt from the output hopper waits for ever if the storage ahead refuses simple soup, so tick it in those filters.

## [0.8.0] - 2026-10-31 - Draft

Medicine without cotton: a medicine granulator bill that uses synthread in place of cloth, so a colony that
refines oil can make medicine in every season. Owner's request, for a tundra colony. Agent-authored text in this version: the
bill's label and description, for the owner's review.

### Added

- Make batch of medicine from synthread, on VFE Factory's medicine granulator: 12 synthread, 4 neutroamine and
  4 herbal medicine make 4 medicine in 11,200 ticks. The stock cotton bill stays.
- Draws neutroamine from the machine's pipe as well as from hoppers when Vanilla Races Expanded - Android is
  active, like the other bills.

### Balance

- The same figures as the stock bill with the fabric swapped one for one. Cloth weighs 0.026 kg a unit and
  synthread 0.025 kg (the game's item data), so 12 of either is the same amount of fabric. Authored: the swap
  itself is a gameplay choice.
- Synthread is worth 4 silver a unit against cloth's 1.5, so a batch's inputs are worth 112 silver against the
  cotton bill's 82, for 72 silver of medicine. No profit loop: it buys a steady supply.
- Output limit 21 (medicine stacks to 25, a batch is 4), so a full output hopper makes the machine wait.

### Save compatibility

- Safe to add. Before removing the mod, remove this bill from each granulator's Processes tab, as for every bill
  this mod adds.

### Compatibility and limits

- Herbal medicine is still seasonal outdoors. Healroot also grows in hydroponics basins, which keeps it coming
  all year.
- One Rimefeller synthread refiner makes about 167 synthread a day while its resource console is manned with a
  synthread bill (read from Rimefeller's code, not measured). A granulator at base speed uses about 64 a day,
  overclocked to 3 about 190.

## [0.7.0] - 2026-10-30 - Draft

Stuck conveyor belts start again by themselves, and belts take only what the corpse fridge's or a switched-on
storage's filter allows. Found in the owner's colony, where the human-meat neutroamine line had stopped.

### Added

- For modders: Phobos.Factory.BeltFilterExtension, a marker for a storage Def that VFE Factory treats as a
  factory hopper. Belts then take only what that storage's filter allows. The corpse fridge carries it.
### Changed

- Belts take only what a switched-on storage building's own filter allows. Before, they took everything on it.
  The one switched-on building in the colony checked and all 25 Rimefeller unloading bays allow what they hold (checked in the
  save). This scoping is a gameplay choice.
- Factory hoppers, deep factory hoppers and chemfuel taps are unchanged: belts take whatever is on them. A
  machine puts its output on a hopper whatever the hopper's filter says, and a chemfuel tap in a checked
  save allows nothing yet still makes chemfuel, so obeying those filters would stop working lines. This is a
  gameplay choice.
### Fixed

- A VFE Factory belt stuck empty but waiting now wakes and carries on. Such a belt skipped its whole update,
  never took from the hopper behind it again, and stayed stuck through a reload and Change direction, so the
  only fix was rebuilding it. Belts already stuck in a save wake on their first tick. Covers underground
  entrances and exits too. What makes belts stick is not known yet: each wake is logged with the belt's
  position, up to 10 each time the game runs.
- A stray item on the corpse fridge no longer jams the corpse line. Belts took the first thing on the fridge,
  whatever it was; in one colony a steel slag chunk rode out with the corpses, the mincer's corpse-only
  hopper refused it, and every corpse belt behind it waited for ever. Now belts take only what the fridge's
  storage filter allows (its storage group's filter when linked), and haulers take the rest away.
### Save compatibility

- Nothing new is saved. Safe to add to and remove from a save; belts woken stay woken.

### Compatibility and limits

- A belt holding an item the storage ahead refuses still waits, as in VFE Factory: right-click it with a
  colonist and pick Haul from conveyor.
- Under Combat Extended, Rimefeller lets an unloading bay hold FSX but doesn't tick FSX in a new bay's filter.
  Tick it before switching a bay on, or its belt leaves the FSX.
- Cost, estimated from the code and not measured: two field checks per belt per tick for stuck belts; the filter
  check only when a belt takes from the corpse fridge or switched-on storage; nothing for the fridge check when
  seobongzu's Fridge mod isn't loaded.
- Two new Harmony patches on VFE Factory's belt: a prefix on its tick, and a prefix on its pull that replaces the
  pull for filter-marked storage only. If an update renames what they use, the log says which part switched off.
## [0.6.1] - 2026-10-30 - Draft

Only a belt that points away from switched-on storage takes from it; belts that run past it leave it alone.
Tested in game by the owner on 30 October 2026 (RimWorld 1.7, 0.6.1 installed): "The fix works brilliantly".
Machine input cells on switched-on storage and the switch surviving a save and load are not yet reported.

### Fixed

- A belt that runs past a switched-on storage building no longer takes from it. Only a belt on a cell next to
  the storage that points straight away from it takes, so belts can pass or wrap around switched-on storage
  without emptying it. Before, belts running along a thermostatic
  fridge cabin were all taking its psychoid leaves. 0.6.0 had copied the factory hopper's rule, which feeds
  belts that have the hopper behind them or at either side.
- Corrected 0.6.0's notes: a factory hopper at a belt's side does not go before switched-on storage. VFE Factory
  tries the cell behind a belt first, so storage behind a belt goes first.

### Compatibility and limits

- Factory hoppers, VCHE chemfuel taps and the sbz corpse fridge keep VFE Factory's own rule: a belt with one
  behind it or at either side takes from it.
- A little cheaper: each belt now looks at one cell for switched-on storage about once a second, instead of
  three. An estimate from the code, not measured.

### Save compatibility

- Nothing saved changes. Storage switched on under 0.6.0 stays on.

## [0.6.0] - 2026-10-29 - Draft

Belts and factory machines can take from any storage building once the player switches it on. Tested in game
by the owner on 29 October 2026 (RimWorld 1.7): the switch and its inspect line appear on an Adaptive Storage
fridge, and belts take whole stacks from it, but belts at its sides took from it too (fixed in 0.6.1). Machine
input cells and the switch surviving a save and load were not reported. Agent-authored text in this version: the
switch's message and inspect line, for the owner's review.

### Added

- A Belts may take from here switch on every storage building whose items lie on its cells, from any mod:
  vanilla shelves, VFE furniture storage, Rimefeller's refinery unloading bays, every Adaptive Storage building
  (Warehouse Storage, the sbz mods, Cargo Holds, Adaptive Ideology Storage) and more, about 135 building types
  on a large mod list. One rule in code instead of a patch per building. The design is a switch on each
  storage, rather than flagging every storage or adding a separate loader belt.
- While it is on, a VFE Factory belt with the storage directly behind it or at either side takes one whole
  stack at a time whenever it has room, as it would from a factory hopper, and a factory machine takes
  ingredients from it when it stands on one of the machine's input cells. A factory hopper beside the same belt
  still goes first.
- The switch says what it did: a message when it changes, and a line in the storage's inspect text while it is
  on.

### Compatibility and limits

- Off for every storage, new or already built, so nothing moves until the player switches it on. Everything on
  a switched-on storage can go, whatever the belt's filter says.
- A belt fed from storage looks for a stack every 10 ticks, so it is a little slower than one fed from a factory
  hopper. Storage with the switch off costs nothing; each belt adds a look at three cells about once a second.
  An estimate from the code, not measured.
- Machines still put finished goods only into factory hoppers; the switch is for taking.
- Graves, sarcophagi, growth vats, biosculpter pods, outfit stands, bookcases and sealed crates get no switch:
  they keep their contents inside themselves. Factory hoppers, VCHE chemfuel taps and the sbz corpse fridge
  already feed belts all the time and get no switch.
- Three Harmony postfixes: two on private VFE Factory belt methods, one on Pipe System's input-cell check. If an
  update renames one, only that part switches off, with an error in the log.

### Dependencies

- The assembly now also compiles against VFE Factory's own assembly, referenced from the installed mod and
  never shipped. VFE Factory was already required.

### Save compatibility

- Safe to add mid-game. Each switched-on storage saves one setting (key PhobosFactory_BeltsMayTake); removing
  the mod should drop it without a message (expected, not yet checked) and leaves the items where they are.

## [0.5.1] - 2026-10-29 - Draft

Factory machines stop destroying finished batches, on every machine instead of only the machining bay.

### Fixed

- No factory machine destroys a finished batch any more; it waits until the output hopper has room. A
  read-only scan of a large mod list found 74 of the 134 bills that output to factory hoppers at risk, nearly
  all of them VFE Factory's own (smelter, biofuel refinery, alloy forge, assembler, ammunition press,
  distillery, cannery, autoloom, conveyor oven, masonry saw, mincer, drill platform, medicine granulator,
  neutroamine synthesizer), plus Kimoju's and Munitions Industries' bills and every machining bay bill VFE
  generates. Pipe System adds a batch to a matching stack while that stack holds no more than the bill's
  output limit, but most limits equal the stack limit (150 chemfuel, 75 steel), so a full stack swallowed
  every later batch, and a nearly full one the part that did not fit.
- The fix is a check just before Pipe System's output step: when the batch would not fit on the stack it is
  about to join, the machine waits and its inspect text says the output hopper is too full, as Pipe System
  does when a hopper is above its limit. It covers batches whose size varies (mincing corpses, ovens,
  smelting, mechanoid shredding), which 0.5.0's fixed limits could not.
- Bills with no output limit at all (VFE's stock neutroamine bill, Kimoju's drill and insect and fish
  neutroamine bills) drop a batch that does not fit on a free cell beside the machine, Pipe System's own
  fallback for such bills, instead of losing it.

### Changed

- Replaces 0.5.0's machining-bay-only fix (lowered output limits, and the Phobos.Factory.SafeOutputLimitsExtension
  patched onto the bay), which is removed. Machining bay bills keep VFE's limit of 1, so the inspect text now
  reads "Output factory hopper too full (max 1 units)" instead of 0.5 units.
- The fabrication bay's bills set their output limit to the item's stack limit or 75, whichever is lower.
- Each Harmony patch is applied on its own, so if a Vanilla Expanded update changes the output step, only
  the guard switches off (with an error in the log) and the fabrication bay's bills still work.

### Compatibility and limits

- The check runs in Pipe System's output step for every mod's factory bills, only when a batch would
  otherwise be lost. It reads the output cell and makes one throwaway copy of the item; it does not change
  the game's random numbers (random outputs, such as the drill's metal, come out the same).

### Save compatibility

- Safe to install over 0.5.0 mid-game. Nothing is saved.

## [0.5.0] - 2026-10-29 - Draft

An automated fabrication bay for fabrication bench, bioferrite shaper and Rimatomics machining table items,
and a fix for VFE Factory's machining bay losing finished items. The mod's first code. Agent-authored text in this version: the bill
names and descriptions and the building's description, for the owner's review.

### Added

- Automated fabrication bay (Architect, Factories; Complex factories and Fabrication research): a factory
  machine with a bill for every item made at a fabrication bench (bionic and other artificial body parts,
  spacer guns, spacer armour and helmets; about 135 on a large mod list), with Anomaly every item made at
  a bioferrite shaper (about 18), and with Dubs Rimatomics every item made at its machining table (27). It
  came from noticing that MSE2's bone replacements had machining bay bills and
  bionics did not (VFE Factory automates only machining table items). It covers these three benches, in a
  separate building.
- The bills are built at load from each item's recipe after every mod's changes: its cost as ingredients
  (steel, any textile or any leather for a material, as VFE Factory does), four times the bench's work, the
  bench's research plus the item's own. A bill is offered only while its bench recipe is available, so
  Ideology memes and Rimatomics' own research still gate it. Chemfuel comes from the pipes with Vanilla
  Chemfuel Expanded. The startup log lists how many bills each bench gave and what was skipped.
- The building inherits VFE Factory's machining bay (size, input and output cells, power, heat,
  overclocking, facilities, piped chemfuel, graphics, its two mechanoid shredding bills), so it looks the
  same until it has art of its own.
- A bench bill template Def (Phobos.Factory.BenchBillTemplateDef), so another mod can automate another bench
  in XML; the README shows how.
- The first C# assembly (PhobosFactory.dll, built for 1.6, loaded on 1.7 too) and two Harmony patches: a
  postfix on the game's implied Def generation (where the bills are made, as VFE Factory makes its own) and a
  postfix on Pipe System's Add process menu (hides a bill whose bench recipe is not yet available; Pipe
  System offers no other hook).
- A repository check covers the bench templates' references; game-free unit tests cover the output limit rule.

### Fixed

- VFE Factory's automated machining bay no longer loses a finished item when an identical one is still in
  its output hopper; the machine waits instead (owner's go-ahead, 29 October 2026). Its bills set an output
  limit of 1, and Pipe System adds a finished item to a matching stack while that stack holds no more than
  the limit; the game counts two identical guns as stackable at a stack limit of 1, none of the new one fits,
  and the rest was never placed. Every bill on the machining bay now gets the largest limit that loses
  nothing (0.5 for an item that does not stack, so any identical item makes it wait). Read in Pipe System's
  and the game's 1.7 code; not seen in game. The two mechanoid shredding bills are unchanged: their output
  depends on the mechanoid's size.
- 0.4.0's note that a deep factory hopper holds four finished weapons as an output was wrong for identical
  items (see above); it holds four different ones.

### Balance

- Fabrication bay: 300 steel, 150 plasteel, 12 components, 10 advanced components, 7000 work (machining bay:
  440 steel, 18 components, 5 advanced components, 5000 work). These costs are gameplay choices.
- Bills take four times the bench's work, no skill, normal quality, as VFE Factory's machining bills do.

### Dependencies

- Harmony is now required (VFE Factory already requires it).

### Compatibility and limits

- Not automated: items some machine already makes, buildings (the hologram base), and items made of a
  material plus parts (Pandora's Exopack, ExoHelmet and ExoVisor; Anomaly's ceremonial hood): Pipe System
  gives a finished item the material of the last ingredient it took, so they could come out made of
  components.
- Many spacer items need four to six ingredients and the bay has three input cells: use deep factory hoppers.
- Items that do not stack leave one at a time: the inspect text then reads "Output factory hopper too full
  (max 0.5 units)" until the finished item is taken away.
- Bills follow the installed mods at each start: a mod update that changes a recipe changes its bill.
- The bill counts are estimates from the mods' files before patches; the startup log has the real ones.

### Save compatibility

- Safe to add mid-game. Before removing the mod, take the fabrication bay's bills off, deconstruct every
  fabrication bay, and expect queued bills to be dropped with an error otherwise (not checked). The
  machining bay fix stores nothing.

## [0.4.0] - 2026-10-29 - Draft

A deep factory hopper that holds four stacks.

### Added

- Deep factory hopper (Architect, Factories, beside the factory hopper): holds up to four stacks on its one
  cell instead of one. A machine takes every ingredient it still needs from an input cell, so one deep
  hopper can feed several ingredients, and a belt carrying mixed items keeps filling it instead of stopping
  behind one surplus stack. It came from sharing one ordinary hopper between two ingredients, which
  clogged.
- It inherits everything else from VFE Factory's own hopper (looks, input and output markings, the allow
  taking and allow inserting toggles, storage groups, research), so it follows VFE Factory's updates.
- The repository's patch check also checks that every ParentName in the mod resolves, and that a patch
  adding a Name does not meet one already there.

### Balance

- 35 steel and 1 component, 800 work (the stock hopper: 20 steel, 400 work). Four stacks, one per solid
  ingredient of a four-ingredient bill. These figures are gameplay choices.

### Compatibility and limits

- It looks exactly like the ordinary hopper on the map: VFE Factory's hopper class draws fixed textures.
  Tell them apart by the name when selected.
- Used as an output hopper, it holds up to four different finished items that do not stack. (Corrected in
  0.5.0: this entry first said four of any kind; an identical one was lost until the 0.5.0 fix, and now
  waits.) Items that stack still wait at the bill's output cap, as in an ordinary hopper.

### Save compatibility

- Safe to add mid-game. Before removing the mod, deconstruct every deep factory hopper; the items on it stay
  on the ground.

## [0.3.2] - 2026-10-29 - Draft

Restores two pieces of VFE Factory's own Vanilla Chemfuel Expanded support that a mod clash skips.

### Fixed

- With Vanilla Chemfuel Expanded: its chemfuel tap counts as a factory hopper again, so belts pull chemfuel
  from it and a machine whose input cell lands on it takes chemfuel straight from it. With Vanilla Gravship
  Expanded as well, the automated biofuel refinery's astrofuel bill draws chemfuel from the pipe network
  again. VFE Factory sets both up, but its patch stops at an earlier step when Combat Extended and Vanilla
  Factions Expanded - Deserters are also active (CE removes a shell bill that step edits). Each repair
  checks first and does nothing if the change is already there.

### Save compatibility

- Safe to add mid-game. Nothing saved changes. Chemfuel taps already built become factory hoppers.

## [0.3.1] - 2026-10-29 - Draft

Fixes 0.3.0's bills not appearing on the machines. Tested in game by the owner on 29 October 2026 (RimWorld
1.7, with 0.3.2 installed): the bills now appear on the granulator, the synthesizer (human meat included)
and the refinery.

### Fixed

- The 0.3.0 bills now reach their machines. Seven optional folders each had a patch file called
  Patches/MedicineGranulator.xml, and two had Patches/BiofuelRefinery.xml. RimWorld loads only one file per
  path inside a mod's load folders (the one in the folder listed last) and skips the rest without a message.
  So with a large mod list only glitterworld medicine (still behind its research), the two detergents and
  leaf neutroamine were added; the Medicines+, Deep Pills, Biological Warfare, psycho, potassium iodide,
  hemogen, vacsop and polyamide bills existed but were on no machine. The cause was read in the
  game's loader code.
- The human-meat bill is back in the neutroamine synthesizer's Add process menu. With Farmable Neutroamine
  active, 0.3.0's Patches/NeutroamineSynthesizer.xml for leaf neutroamine replaced the Common one, which
  also dropped the stock bill's human-meat exclusion and its corrected description. Bills already queued
  kept working, because the bill's Def still loaded.
- Every patch file in an optional folder now carries that folder's name (MedicineGranulator_MedicinesPlus.xml
  and so on), so no two files share a path.

### Changed

- The repository checks now know the rule: one refuses any Defs or Patches file
  that shares a path with one in another load folder of the same version, and
  the patch check looks only at the files the game would load. Run against the 0.3.0 files,
  they report the nine skipped patch files and the 41 bills on no machine; on 0.3.1, no errors.

### Save compatibility

- Safe to install over 0.3.0 mid-game. No saved data changes; bills already queued are unaffected.

### Compatibility and limits

- Separate from this mod: with Combat Extended, Vanilla Chemfuel Expanded and Vanilla Factions Expanded -
  Deserters together, VFE Factory's own chemfuel patch stops partway (CE removes a shell bill it patches),
  so its last two steps never run: astrofuel from piped chemfuel, and chemfuel taps as factory hoppers.
  Seen in a player's log; not changed here.

## [0.3.0] - 2026-10-28 - Draft

Drug lab recipes from other mods as factory bills, 44 of them, each loaded only while its mod is active.
Agent-authored text in this version: the bill names and descriptions, for the owner's review.

### Added

- Medicine granulator, with Medicines+: a bill for each of its 14 drugs (aniracetam, AntiTox, clozapine,
  cyanide, heroin, hydra, Joy, addictol, morphine, penicillin, smelling salts, ThornWeed serum, Tyrox,
  Upper), batch of four at four times the lab work, with the mod's own research.
- Medicine granulator, with Medicines+: a penicillin-from-fungus bill (40 raw fungus and 4 neutroamine
  give 4), an authored alternative path; the README gives the reasoning.
- Medicine granulator, with Deep Pills and Medicines+: the three infusions (peyote, opium, thorn weed),
  batch of eight from the x8 lab recipe.
- Medicine granulator, with Ushankas Biological Warfare: a vaccine and an antiserum bill for each of its
  seven diseases, and the malaria and sleeping sickness pills (one at a time, since a sample does not stack).
- Medicine granulator: psycho (Combat Extended), potassium iodide (Dubs Rimatomics), hemogen packs from
  hemofungus (Hemofungus), vacsop from steel and vacsop from vacstone blocks (Complementary Odyssey), and
  glitterworld medicine (Glitterworld Medicine Production) with five input cells for its four ingredients.
- Neutroamine synthesizer, with Farmable Neutroamine: neutroamine from neutroaleaves, 25 leaves to 5.
- Automated biofuel refinery: polyamide (Passive Exoskeletons) and both laundry detergents (Simple Washing
  Machine).
- With Vanilla Chemfuel Expanded, the refinery bills draw chemfuel from the pipe network; with Vanilla
  Races Expanded - Android, the granulator bills that take neutroamine draw it from that network.
- A repository check that reads the installed game and active mods and
  verifies every patch xpath, Def name and output cap in this mod.

### Fixed

- The human-meat bill now sets an output cap of 75. Without one, Pipe System destroys a finished batch
  whose output cell is blocked instead of waiting (code read 28 October 2026; the stock bill has the same
  gap).

### Balance

- Every port follows VFE Factory's own rule for its drug bills: inputs times four, lab work times four per
  unit, no skill requirement. Output caps are set below each product's stack limit (drugs 150, medicine 25,
  hemogen packs 10, vaccines and antiserums 15) so no batch is lost.
- The fungus penicillin ratio (10 raw fungus per unit) is authored, meant to be bulkier than the herbal
  path, not cheaper.

### Dependencies

- No new required mods. Optional: Medicines+, Deep Pills, Ushankas Biological Warfare, Combat Extended,
  Dubs Rimatomics, Hemofungus, Complementary Odyssey, Glitterworld Medicine Production, Farmable
  Neutroamine, Passive Exoskeletons, Simple Washing Machine, Vanilla Races Expanded - Android.

### Save compatibility

- Safe to add mid-save. Before removing, take every bill this mod added off each machine and let batches
  finish (as for 0.1.0).

### Compatibility and limits

- Luciferium Expansion's recipes are not ported (owner's choice). Pathogen samples, the disease sampler,
  flesh-breaker, the rumsuit and the medic bag stay at the drug lab.
- Values were read from the source mods as installed on 28 October 2026; a source mod update can change its
  lab recipe without changing these bills.
- The two extra corner input cells for glitterworld medicine are outside VFE Factory's own convention; a belt
  into one of the three usual cells is the fallback.

## [0.2.0] - 2026-10-28 - Draft

The corpse fridge as a source for belts and machines.

### Added

- With seobongzu's Fridge mod active, its corpse fridge counts as a factory hopper: conveyor belts with
  the fridge behind them or at either side pull corpses out of it, and an automated mincer whose input cell
  lands on the fridge takes corpses straight from it. One Def extension, loaded only while that mod is on.

### Compatibility and limits

- Any belt touching the fridge on the belt's back or sides will empty it whenever the belt has room; the
  belt's own filter does not stop that (stock hopper behaviour).
- Only the corpse fridge is flagged; the mod's other fridges are unchanged.
- Nothing is written to the save; removing the mod only stops the pulling.

## [0.1.0] - 2026-10-28 - Draft

The first slice: human meat as a neutroamine feedstock, as its own bill. Tested in game by the owner on
28 October 2026 (RimWorld 1.7): the human-meat bill works. Agent-authored text in this version: the bill and
description text, for the owner's review.

### Added

- The bill "Synthesize neutroamine from human meat" on VFE Factory's neutroamine synthesizer: 20 human meat
  and 3 chemfuel give 6 neutroamine in 4800 ticks, with the stock bill's input slots, sounds and effects.
  No Ideology thought fires (owner's choice).
- The mod skeleton: About.xml (packageId PhobosDthorga.FactoryAdditions, RimWorld 1.6 and 1.7), load folders,
  a placeholder preview image drawn by a script, this changelog and the README.

### Changed

- The stock "Synthesize neutroamine" bill no longer takes human meat (it took any raw meat by category), and
  its description now says so. Human meat in a hopper feeding the stock bill waits until the new bill is added.

### Balance

- 6 neutroamine per batch against the stock bill's 5 is an authored value: the lore renders fat, and a human
  carcass is far fattier than lean game. The README gives the figures and their sources.

### Dependencies

- Vanilla Expanded Framework and Vanilla Furniture Expanded - Factory, both required.
- Optional: Vanilla Chemfuel Expanded, under which the new bill can draw chemfuel from the pipe network.

### Save compatibility

- Safe to add mid-save. Before removing, take the human-meat bill off every synthesizer and let batches
  finish; the first load without the mod is expected to log one missing-process error otherwise (not checked).

### Compatibility and limits

- Loads beside Kimoju's "VFE Factories: Buffs and tweaks" (insect and fish bills); both add to the same list.
- Another mod that replaces the stock bill's description wins or loses by load order; the exclusion is
  added to an existing exclusion list rather than duplicated.
