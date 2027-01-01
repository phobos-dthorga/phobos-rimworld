# D'thorga Medical changelog

Maintained from 7 November 2026, when five mods were merged into this one; their histories follow the new entries, each under its
former name. Draft entries record preparation, not Steam publication; nothing is published yet. unless an
entry says the owner tested it.

## [Unreleased]

## [0.66.1] - 2027-01-01 - Draft

Older pictures cut out again from the same paintings: 10 of this mod's pictures, of 157 in nine mods, on the owner's yes of 1 Jan 2027 after seeing each before and after (scripts/art/recut.py). Nothing was painted again. No setting is added, removed or given a new default.

### Fixed

- **Ten pictures have clean edges**: the ventilator, the oxygen trolley, the anaesthesia machine, the electrolyser, the nebuliser, the safety shower, the kits and dressings. The pale line round them is gone.

### Save compatibility

- Safe to update mid-game, and to go back. Every picture keeps its size and place.

## [0.66.0] - 2027-01-01 - Draft

The dead brought back by standing order, with Altered Carbon 2: slice sv-s24.1 and slice sv-s24.2 (docs/development/medical/the-dead-brought-back.md), on the owner's card of 1 Jan 2027, "Pieces 1 and 2, then look". Every row starts at never, so nothing happens until you choose it. The words, the hour at the body, the six hours' wait and two operations at once are the agent's, for the owner to revise. No setting is added, removed or given a new default. Needs D'thorga Framework 0.1066.0.

### Added

- **With Altered Carbon 2, your people can come back from the dead without your orders.** On the Healthcare page, give a row yes or ask me under Brought back. Whoever of it dies with a neural stack has it taken out, a body found, and the operation done.
- **They can wake in their own body.** A doctor with Medicine 8 or better takes the stack out with care, in about an hour, and leaves the head on, so that a sleeve gestator can mend the body. Until now the head was always cut off, and the gestator refuses a body without one.
- **If their body can't be mended, they get another**: an empty sleeve you have ready, the nearest to what they were, or a new one grown.
- **They get their life back**: their work priorities, their bed if it is still free, and the memories that have not faded.
- **A list of who is coming back**, and what each of them waits for: a doctor, a gestator, power, neutroamine or a bed. Click a line to go to them or to change your mind.
- **A letter asks you, where you chose ask me**, and where only a copy of somebody's mind is left. It waits for your answer.
- **The careful operation by hand**: select a doctor and right-click any dead body with a stack in it.

### Changed

- **A body that is kept to bring somebody back stays safe.** Nobody buries it, butchers it or burns it, and it is carried to freezing storage where you have some that takes dead bodies. Click the body to see for whom it is kept.
- **Altered Carbon's Extract stack now says what it costs**: the head comes off, and the body can't be mended after it.
- **An empty sleeve in a bed is no longer counted as a guest** on the Healthcare page, and the doctors order nothing for it.

### Save compatibility

- Safe to add mid-game: it starts with the next death. Somebody who died before this version is not on the list; bring them back by hand as before.
- Going back is safe. What was kept of the dead is then lost, and whoever was on their way has to be finished by hand.

## [0.65.0] - 2027-01-01 - Draft

Care is called Healthcare: slice sv-s26.7 (docs/development/medical/care-sheet.md), on the owner's card of 1 Jan 2027, "Healthcare everywhere". One setting has a new name and keeps your choice: Show the Healthcare button on the bottom bar. No setting is added, removed or given a new default.

### Changed

- **Care is now called Healthcare**, on the bottom bar, on its page and in every menu. It does what it did. Where the bar is too crowded for the whole word, the button says Health.
- **The care menu on anyone's health tab** opens it with Open Healthcare.

### Save compatibility

- Safe to update or go back mid-game. Your groups, your answers and the key you chose are kept.

## [0.64.0] - 2026-12-31 - Draft

The care sheet: slice sv-s26.1 and slice sv-s26.2 (docs/development/medical/care-sheet.md), on the owner's cards of 31 Dec 2026, "The sheet and your own groups", "Yes, shown at first", "Colonists and slaves" and "Missing parts as colonists, the rest as guests". The words on the page, the order of the rows and how often it reads the map are the agent's, for the owner to revise. One setting is added: Show the Care button on the bottom bar, on to start. Needs D'thorga Framework 0.1042.0.

### Added

- **One page for what your doctors do without orders.** Press Care on the bottom bar. Operations, new parts, the grade of part and, with Altered Carbon 2, neural stacks are there for everybody at once. Click a cell to see its answers, click an answer to set it, and Undo takes the last change back.
- **Who waits, and what you are short of.** The page says how many neural stacks are missing, who waits for an operation or a stack, and why: next in line, still healing, no doctor good enough. Click a line to select those people on the map.
- **Groups of your own.** Make one from the people you have selected or drafted, those in one apparel policy or kept to one area, your doctors, or everyone. A group is served first and can have answers of its own; where you give none, its people go by the colonists' or slaves' row.
- **A row for people staying a while**, a quest's guests and people lent to you.
- **More ways in**: Open the care sheet in the care menu on anyone's health tab, and a key you can set in the game's controls.

### Changed

- **People who are only staying with you no longer take your upgrades home.** The doctors still replace a part they have lost as they would for a colonist, but cures and better parts now follow what you chose for guests. Change it on the care sheet, or with the button on the person.
- **"Parts as for" on a person is now shown only where you used it already.** A group of your own does the same for many people, and what you had chosen still counts.

### For modders

- **A new column is a PhobosCareOrderDef and a small class**, a CareOrderWorker: docs/modding/medical.md shows one. Its answers are saved by number and its defName by name.
- CareSheet.AnswerFor says what is to be done for a person and who decided it: they themselves, their group, or the row of what they are.

### Save compatibility

- Safe to add to a save in progress. Nothing is saved and your settings rule, as before, until your first change on the page; from then on that colony keeps its own sheet, and the settings are for new colonies.
- Safe to take out as before: the sheet and its groups go with the mod.

## [0.63.0] - 2026-12-31 - Draft

This mod's part of the settings pages made plainer: slice wz-s3 (docs/development/screens-and-first-steps/wizard-guide-settings-audit.md), from the owner's card of 31 Dec 2026 ("Split and grey"). No setting is added, removed or given a new default. Needs D'thorga Framework 0.1039.0.

### Changed

- **What does nothing is grey, and says why.** With doctors' own operations, medicines or the radiation model switched off, everything beneath each is grey instead of open to change to no effect. The parts of tox gas are shown grey where they were hidden.
- **The order of work and the messages stand by themselves** on the Triage page, since they go on when doctors order nothing.
- **Round figures as buttons** under the highest chance of death the doctors may accept: 0%, 5%, 10% and 25%.

### Save compatibility

- Safe to add to or take out of a save in progress: nothing it keeps has changed, and every setting holds what you chose.

## [0.62.0] - 2026-12-31 - Draft

How much doctors decide, as one choice: slice wz-s4 (docs/development/screens-and-first-steps/wizard-guide-settings-audit.md), from the owner's card of 31 Dec 2026 ("Four presets"). The four answers are the owner's; which settings each one sets beyond the card, and every word, are the agent's, for the owner to revise. No setting is added, removed or given a new default, and what you chose stays.

### Added

- **How much may doctors decide without your orders?** Four answers at the top of the Triage settings, and in the setup wizard: only on my orders, to save a life, keep people whole, or take care of everything. Each sets the choices beneath it for you, and you can still change any of them. If you have a mix of your own, it asks before it changes anything.

### Changed

- **The Triage page goes by whose doctors they are.** Your colonists, slaves, prisoners and guests each have their operations, parts, grade of part and neural stack together.
- **The setup wizard asks one question on doctors' orders** where it asked four, and it now settles the grade of part too. Before, a yes to curing a cataract still found no eye good enough.
- **The highest chance of death stops at whole percents.**

### Save compatibility

- Safe to update or go back mid-game.

## [0.61.1] - 2026-12-31 - Draft

The settings looked at whole: this mod's part of slice wz-s2 (docs/development/screens-and-first-steps/wizard-guide-settings-audit.md), from the owner's cards of 31 Dec 2026. No setting is added, removed or given a new default. Slaves and Guests may take painkillers are now named **may take medicine from your stock**, which is what they always did.

### Changed

- **The page on tox gas is shown only with Biotech**, which brings the gas.

### Fixed

- **Settings say what they really do.** Doctors giving medication covers cures, vaccines and preventives as well as painkillers; tox gas in the lungs and throat says what else it needs; and a rare tool is one worth 300 silver or more.
- **The setup wizard's list of settings names whose they are**: how far doctors may go for slaves, for prisoners, and parts for colonists.

### Save compatibility

- Safe to update or go back mid-game.

## [0.61.0] - 2026-12-31 - Draft

The setup wizard, looked at whole: this mod's part of slice wz-s1 (docs/development/screens-and-first-steps/wizard-guide-settings-audit.md), from the owner's cards of 31 Dec 2026. No setting is added, removed or given a new default.

### Added

- **What we found says that our heat round fires steps back** with Atmosphere Overhaul or Celsius, which work out the air's heat themselves.

### Changed

- **One question on smoke and carbon monoxide**, with three answers: neither, smoke only, or both. There was one on smoke alone, and none on the gas that can kill a sleeper.
- **One question on fires heating the air**, for the open and for large rooms together.
- **Fire, gas and radiation have a page of their own** in the setup wizard, apart from doctors and care.
- **The nearest helper and fallout dust are no longer asked.** Both settings stay, as you set them.

### Fixed

- **The question on doctors giving medicine says what they give**: every medicine a condition calls for, not painkillers alone.

### Save compatibility

- Safe to update or go back mid-game.

### Compatibility and limits

- Needs D'thorga Framework 0.1037.0 or newer.

## [0.60.0] - 2026-12-30 - Draft

For a colony of sixty and more: a person's care choices set for many people at once, and one button on the health tab. No setting is added or changed.

### Added

- **Care choices can be set for many people at once.** Select several people and press a care button: the answer goes to everybody among them who has that choice, and the button says how many. One person was set before, whichever you had pressed last.
- **As their group is the first line in each of these menus.** It takes back an answer of their own, so that person follows Triage's settings again.

### Changed

- **The health tab has one care button beside the medicine choice.** It lists every choice for that person. There was a small button for each before, and four of them lay over the words Allow medicine.

### Fixed

- **Somebody lent to you by a client state counts as a guest for neural stacks**, since they go home with it. They counted as a colonist before.

### Save compatibility

- Safe to update or go back mid-game. Answers you gave each person stay.

### Compatibility and limits

- Needs D'thorga Framework 0.1030.0 or newer.

## [0.59.0] - 2026-12-30 - Draft

The owner's request of 30 December 2026, a tie-in with Altered Carbon 2 for a colony of sixty and more: slice sv-s23 (docs/development/medical/stacks-and-standing-care.md). Settings, shown only with that mod: Neural stacks for the living,
a tick each for your colonists, slaves, prisoners and guests, all off; and People waiting for a neural stack at once, 2. Shown to everyone: Lowest chance of success for operations nobody needs, 85%. No default of an older setting changes.

### Added

- **With Altered Carbon 2, the doctors can fit empty neural stacks by themselves.** Tick a group in Triage's settings and everybody in it who has no stack is given one from your stock, colonists first, then slaves, prisoners and guests. It is off for everyone until you choose.
- **A button on each person makes an exception either way**, such as one trusted slave, or a colonist you want left alone. It shows only on someone who could be given a stack.
- **You set how many people wait for a stack at once**, 2 to start, so your hospital keeps its beds. This is on top of the number for cures and upgrades.
- **You set how sure a doctor must be before operating on someone healthy**, 85% to start, about Medicine 9. It holds for cures and upgrades with a new part, and for neural stacks: they are ordered only while you have a doctor that good, and ask for a doctor of that Medicine level.
- **Someone who is hurt gets no neural stack until they are well**, so nobody is operated on again right after one that failed.

### Changed

- **Cures and upgrades now wait for a good enough doctor.** Any doctor with the skill the operation asks for did them before. Set the new slider to 0% to have that back.
- **A cure or an upgrade is taken back while it cannot be done**, because its part, the medicine or the good doctor is gone, and ordered again once all are there. It stayed before, and kept that person in bed.

### Fixed

- **A body purist is given no artificial part by the doctors on their own.** Only a person's beliefs were asked before, never the trait itself. Switching off Respect beliefs against artificial parts lets them have one, as before.
- **Two good doctors no longer wait in bed for each other.** A doctor who waits for such an operation is not counted on to do somebody else's.
- **An operation the doctors ordered is withdrawn when you set that person to no medicine**, if it needs some. It stayed before, and kept them in bed waiting for it.

### Save compatibility

- Safe to add, update or go back mid-game. Going back keeps every stack already fitted, and loses only the new settings.

### Compatibility and limits

- Only ordinary empty stacks are used, never an archotech one, and never a stack that holds somebody's mind. An empty sleeve is never given one.
- Your own operation on somebody's neck goes first, so a person you mean to give a neural receiver is left to you. Someone who has a receiver is left as they are.
- Someone staying with you for a quest counts as a guest, since they take the stack with them. Anyone whose beliefs despise stacks is left out while beliefs against artificial parts are respected.

### For modders

- An operation of your own that fits an empty stack can be marked with PhobosStackOperationExtension; the medical page of the modding guide shows how.

## [0.58.0] - 2026-12-30 - Draft

The owner's seven cards of 30 December 2026, after a colonist's cataracts showed that the doctors acted on no condition whose only cure is a new part (docs/development/medical/doctors-better-parts.md). Settings: the four
switches Replacement parts for each group become choices of four steps, still off; The lowest grade of part they may fit becomes a grade for each group, each starting at the grade it had; People waiting for a cure or an
upgrade at once is new, 2. Implants are left out.

### Added

- **Doctors can cure a failing part with a new one, and swap healthy parts for better ones.** A cataract, asthma, a blocked artery, a bad back or an old scar is cured by fitting a part from your stock in place of the failing one. One step further, a healthy natural part, or a worse artificial one, is swapped for a better part. Both are off for everyone until you choose them, in Triage's settings by group or with the button on each person.
- **Each group has its own grade of part, and your colonists are served first.** Colonists, slaves, prisoners and guests each get a grade in Triage's settings. Where two people want the same part, colonists come first, then slaves, prisoners and guests. Once someone's parts are switched on, a second button moves that one person to another group's grade and turn.
- **You set how many people wait for a cure or an upgrade at once**, 2 to start, so the hospital never fills with them. Parts that are gone and operations that save a life are never held back.

### Changed

- **The button for missing parts now has four steps**: never, where one is gone, where one is gone or failing, and also better ones for healthy parts. Anyone you had set to yes is at where one is gone, as before.
- **One part in stock is promised to one person.** With one leg in stock and two people missing one, only the person served first gets a bill. Both got one before.

### Save compatibility

- Safe to update or go back mid-game. Your settings carry over: a group that was on replaces missing parts as before, and the grade you had set becomes every group's. Going back keeps the buttons you set, and loses the new settings.

### Compatibility and limits

- A cure or an upgrade never uses a part above the person's grade, never takes out anything else fitted there, and never replaces a part with one that works no better. Implants, which replace no part, are left to you.

## [0.57.5] - 2026-12-30 - Draft

The owner's colonist Aryn'dythyrn had a cataract on each of two artificial eyes. Radiation's late effects never asked whether a part was still flesh. Their save held two such cataracts, both hers, and no such
tumour. No setting is added, removed or given a new default.

### Fixed

- **Radiation no longer gives cataracts or tumours to artificial parts.** An artificial eye could cloud over years after a dose, and a tumour could form in an artificial organ. Only parts of flesh get them now.

### Save compatibility

- Safe to update or go back mid-game. Nothing new is saved. On loading, a cataract or tumour sitting on an artificial part is taken away, with a line in the log naming whose.

## [0.57.4] - 2026-12-30 - Draft

The owner asked why so many colonists had burn shock. Their save held 15 with it: 14 with no burn at all and one with a trace of one, the youngest 43. The score adds age to the burned percentage, and nothing
stopped it once the burns had healed. No setting is added, removed or given a new default.

### Fixed

- **Burn shock ends once the burns have healed.** Colonists in their forties and older kept it for life after one bad burn, because their age alone was enough to hold it. Doctors went on treating it, and the oldest could be
  slowed by it for good. Once less than 15% of the body is burned it now fades by itself, in three days at most.

### Save compatibility

- Safe to update or go back mid-game. Nothing new is saved. Colonists who have it with no burns lose it within about a day of play.

## [0.57.3] - 2026-12-30 - Draft

NF5 of docs/development/archive/new-mods-review-2026-12-07.md (docs/development/outstanding-work.md, row LB156), read in the code. As it was written down it is no fault: what lies in the freezer rightly does not feel a fire outside it.
A smaller fault beside it is mended. No setting is added, removed or given a new default.

### Fixed

- **Nobody takes refuge from a fire at a freezer beside it.** This was with the mod LTS Furnishing, which gives the spot where its freezer stands the cold of the freezer's inside. Somebody running from burning hot air could pick that spot, right beside the flames, and stay there. People and animals go by the air around them now. Food in the freezer keeps as it did.

### Save compatibility

- Safe to update or go back mid-game. Nothing new is saved.

## [0.57.2] - 2026-12-28 - Draft

Found by the audit the owner called on 28 Dec 2026, with the savings the owner asked for beside it. The change is the agent's choice, for the owner to revise. No setting is added, removed or
given a new default.

### Changed

- **Cheaper path finding while nobody has been turned back from a protected zone.** Each cell a path looked at asked the zones whether that colonist had lately been turned back; it now asks
  only while a turning back is still in force for anyone. Nothing changes in play.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.57.1] - 2026-12-28 - Draft

Needs D'thorga Framework 0.957.0. This is slice fh-s5.4 of docs/development/framework-homes.md, on the owner's direction of 28 Dec 2026: the vitamin D rule, which only this mod uses, moved here from the
Framework's core. No setting is added, removed or given a new default.

### Changed

- **Built for D'thorga Framework 0.957.0.** The sum behind vitamin D from sunlight is this mod's own now. Nothing changes in play.

### For modders

- VitaminDRule ships in this mod's code file, under the same name and namespace (Phobos.Framework.Rules), in the Sunlight part.

### Save compatibility

- Safe to update mid-game. Update D'thorga Framework to 0.957.0 at the same time: this mod's older build looks for the rule in the Framework, where it no longer is.

## [0.57.0] - 2026-12-28 - Draft

The owner's direction of 28 Dec 2026 ("The Framework mod has become the dumping ground for all new code in general and we need to change that"), with D'thorga Framework 0.948.0: slice fh-s4
(docs/development/framework-homes.md). No setting is added, removed or given a new default.

### Changed

- **Protective-gear lines are now this mod's own.** Control points and controlled areas work as before. Their code moved here from D'thorga Framework, where only this mod used it.

### For modders

- The classes of Phobos.Framework.Protection, and ProtectionRule, ship in this mod's code file from now on, under the same names. A mod that adds a kind of line in XML needs D'thorga Medical.

### Save compatibility

- Safe to update mid-game. Update D'thorga Framework to 0.948.0 at the same time.

## [0.56.1] - 2026-12-22 - Draft

The owner's go of 22 Dec 2026, after the licence check of other authors' mods (THIRD_PARTY_NOTICES.md): the acute smoke condition's stages and
figures were close to Combat Extended's, and are now our own. Every figure is the agent's, for the owner to revise. No setting is new.

### Balance

- **Acute smoke inhalation has new stages.** Smoke now stings the eyes first, then brings coughing, wheezing and a shortage of oxygen, and
  last collapse. Sight and speech suffer, the heart no longer does, and nobody vomits from it. It builds and clears as fast as before. With
  Combat Extended's smoke running, that mod's condition is still the one you see.

### Save compatibility

- Safe to update mid-game. Anyone with smoke in their lungs moves to the new stages at once.

## [0.56.0] - 2026-12-20 - Draft

More of slice sub-pe-s7 (docs/development/strategic-submarine-people.md, PE36), on the owner's answers of 20 Dec 2026 to its cards: pe-vd-fish
("Fish counts") is built here, and pe-vd-bones ("Leave it out") keeps healing as it was. No setting is new: fish counts only with **Vitamin D
without sun** on. Counting every fish alike, oily or not, is the agent's simplification, for the owner to revise.

### Added

- **Fish counts as the day's vitamin D.** With **Vitamin D without sun** on, eating raw fish, or a meal with a fish among its ingredients,
  keeps vitamin D up for the day, as a tablet does. Fish are what the game files as fish, so other mods' fish count too.

### Changed

- **The day's dose reads "vitamin D today"** on the Health tab, as it now comes from a tablet or from fish.

### Save compatibility

- Safe to update mid-game. A dose taken before keeps its day.

## [0.55.0] - 2026-12-20 - Draft

Slice sub-pe-s7 of the strategic submarine's people (docs/development/strategic-submarine-people.md, PE36), on the owner's go of 16 Dec 2026 and
their card pe-vitamin-d ("Also a slow Vitamin D condition, gated behind a main menu setting or something enabled via our wizard"), with D'thorga
Framework 0.838.0. One setting is new: **Vitamin D without sun**, off unless chosen, and asked on this mod's setup card. Its rates, stages, the
tablet's cost and the hour of sun a day are the agent's figures, for the owner to revise; the tablet's picture is the game's penoxycyline, tinted.

### Added

- **Low vitamin D, for anyone who goes weeks without sun.** With **Vitamin D without sun** on, a day without an hour under open sky in daylight
  takes a person a little lower; after about four weeks their rest falls faster, after about six and a half they move a little slower. It is
  never deadly. A week of an hour's sun a day puts it right, and a lamp or a daylight panel does nothing for it, as it gives no ultraviolet.
- **Vitamin D tablets**, made ten from one neutroamine at a drug lab and sold by medical traders. One a day, scheduled in a drug policy as
  penoxycyline is, keeps vitamin D from falling, sun or none.
- **A closed room's people come out as low as their days there left them**, as aboard the strategic submarine, each taking a tablet a day
  from what the room held while there are any.

### Save compatibility

- Safe mid-game; with the setting off nothing changes. Turned off later, the condition stays as it is and no longer changes: the mod's
  "remove every condition" button takes it away.
## [0.54.1] - 2026-12-20 - Draft

One of the code merges the mid-work review of 20 Dec 2026 found worth gathering into one place, done on the owner's answer "Gather it
now" to card rv-merge-def-workers (docs/development/mid-work-review-2026-12-20.md, "Worth gathering into one place", item 4), with
D'thorga Framework 0.812.1, where the shared piece lives. Nothing changes in play. No setting is new or has a new default.

### For modders

- For modders: a care need's worker is made through D'thorga Framework's DefWorkers.Made, as before falling back to the base
  CareNeedWorker when its class is missing or cannot be made.

### Save compatibility

- Safe mid-game: nothing saved changed.

## [0.54.0] - 2026-12-20 - Draft

Needs D'thorga Framework 0.810.0. Slice fx-s1 of docs/development/more-effects.md, on the owner's go of 20 Dec 2026 ("What slices can be run in unison? If you can propose them as new sessions") and their cards fx-s1-scope ("All of it, FX1 to FX11") and fx-vent-look ("Honest, and always something"). Looks only; no setting is new, and D'thorga
Framework's Building effects governs them.

### Added

- **A gas alarm flashes while it sounds**: twice a second, red for carbon monoxide and white for smoke, so a bad room can be seen without
  the message, as alarms made for deaf people flash as well as sound.
- **Liquid oxygen boils off as cold fog**: a low white fog rolls off a store that has lost its power, drifting downwind, beside its frost.
- **The pressure chamber vents**: a puff of white at it as it seals and as it lets down.

## [0.53.0] - 2026-12-19 - Draft

The setup wizard catches up with this mod's settings. Of 76 settings it never knew, the twelve that shape how a colony goes are now
asked; the other 64 stay in the settings window, each with its reason. No setting is new or has a new default. Players who finished the
wizard before are asked only the new questions.

### Added

- **The setup wizard asks twelve more questions**, under Health: whether breathing smoke harms the lungs, whether fires heat the
  air around them in large rooms, whether doctors give painkillers and sedatives on their own, who gives a cure in stock, who gives a
  preventive when a disease strikes, how far doctors may go for your slaves and for your prisoners without orders, whether doctors fit
  a replacement part to a colonist who lost one, whether the nearest helper goes to someone hurt, whether radiation sickness runs its
  real course, and, if so, how harsh radiation is and whether fallout dust settles on skin and clothes. The Gentle style leaves smoke,
  fire heat and fallout dust off, lets doctors go further for slaves and prisoners, fits parts, and picks gentle radiation; the Harsh
  style leaves doctors' own doses and cures to your orders, gives preventives by doctors only, keeps doctors from operating on slaves
  and prisoners without orders, and picks harsh radiation. These leanings are the agent's choice, for the owner to revise.

### For modders

- For modders: every saved setting of burns and smoke, dosing, triage and radiation is now registered for the wizard or listed in
  config/setup-coverage.json with its reason, so the setup coverage test holds none of them in its backlog.

## [0.52.1] - 2026-12-17 - Draft

No setting is new or changed. The other machines are drawn from the front and wait on side pictures (docs/development/buildings-turn-2026-12-17.md).

### Fixed

- **The safety shower can be turned**: press the rotate key while placing it.

### Save compatibility

- Safe both ways. Buildings already built face north, as they always did, and stay as they are; an older version draws a turned one facing north.

## [0.52.0] - 2026-12-14 - Draft

No setting is new or changed. Needs D'thorga Framework 0.688.0, which holds the traders' stock lines.

### Added

- **Traders now sell medical supplies and equipment**: outlander towns, exotic trade ships and imperial traders carry them, and
  outlander exotic caravans carry the supplies, not the machines (the owner's cards of 14 Dec 2026; docs/development/trade-stock.md).

### Changed

- **Tribal traders no longer sell vaccines or radiation drugs**: every good of this mod now has a tech level, Industrial, so a tribal
  shaman or war merchant no longer stocks them. Industrial traders and up still do.

### Save compatibility

- Safe both ways: traders' stock is drawn again at their next visit.

## [0.51.0] - 2026-12-14 - Draft

No setting is new or changed. Needs D'thorga Framework 0.683.0. Agent-authored text in this version: the first-steps letter, for the owner's review.

### Added

- **A new colony's first-steps letter says what is worth knowing in the first days**: the carbon monoxide and smoke alarm for bedrooms.

### Save compatibility

- Safe both ways. Only a new colony gets the letter.

## [0.50.0] - 2026-12-10 - Draft

### Changed

- **The setup wizard says how this mod works with More Injuries, Search and Rescue, Useful Marks and Combat Extended**, one line for
  each, and no longer lists the piped-oxygen equipment Vanilla Gravship Expanded brings: that is an addition, kept in the README.

## [0.49.0] - 2026-12-10 - Draft

### Changed

- **Its setup page is now four questions** in the setup wizard: how far doctors may go without your orders, people in pain
  fetching their own painkillers, tox gas acting fast, and fires heating the air in the open. With Vanilla Gravship Expanded
  loaded, the wizard names the piped-oxygen equipment that comes with it. Its questions need D'thorga Framework 0.571.0.

## [0.48.1] - 2026-12-08 - Draft

### Fixed

- **A burning field oxygen kit goes off again**: its wick lit but never burned down, since the
  kit had no tick, and the game said so at start. It now ticks as the game's mortar shells do.

### Changed

- **The burns and radiation chapters open with a painted scene** (the owner's picks, 5 Dec 2026). Docs only.
- **The README opens with the mod's picture** (the player docs refresh, 5 Dec 2026), the one the game's mod list shows.
  Nothing in play changes.
- **The art and sound records no longer ship in the mod's folder** (the owner's choice of 23 Nov 2026, in the docs rewrite).
  The notes saying how each picture and sound was made moved to the repository's assets folder, so installing the mod no longer
  copies them into the game's Mods folder; the next install leaves the old copies in its backup. Nothing a player sees changes.
- **The exporters' records no longer ship in the mod's folder either** (the owner's word of 23 Nov 2026). The notes saying
  what each picture was cut from moved beside the art records, in the repository's assets folder; nothing a player sees
  changes.
- **The README's links point to the archived records' new places** (docs rewrite, 23 Nov 2026). Nothing in play changes.
- **The README is slimmer**: real gotchas, what it adds, the full settings table and links. Each part's notes for modders,
  parked in the design records since 17 November, are gathered on one modders' page with the checks done. Nothing in play
  changes.
- **The README's version line names every test passed so far**, as its gotchas already did. Nothing in play changes.

## [0.48.0] - 2026-12-06 - Draft

Oxygen on a vehicle's litters. No setting is new. The design is docs/development/vehicle-fittings-depth.md (FDP7).

### Added

- **Litter patients breathe from a vehicle's cabin oxygen** (FDP7, slice 27 of the 6 Dec 2026 round): with D'thorga Framework's vehicles, a patient on an aircraft's litter who needs oxygen is put on the oxygen treatment while the aircraft's cabin oxygen works, by the same rule as a bed's oxygen supply, and with no cylinder to empty.

## [0.47.0] - 2026-12-06 - Draft

The UI kit and a third code tidy, built over several commits; this entry grows as they land. No setting is new. The design is docs/development/ui-kit-2026-12-06.md.

### Fixed

- **Seen-in-play notes carry what they were seen on** (6 Dec 2026): notes for testing now pass the thing, its case and its figures, as the Radio's and the vehicles' do, so each is written once per thing rather than again and again. Only with D'thorga Framework's seen-in-play setting on; nothing else in play changes.
- **A worker class that cannot be made is named at load** (6 Dec 2026): a Def naming one now says so in the game's config errors and falls back to its default worker, where some failed with a bare error in play. Only another mod's or a broken Def is affected.

## [0.46.2] - 2026-12-05 - Draft

### Dependencies

- **The game's mod list opens D'thorga Framework's Steam page when the Framework is missing**, instead of GitHub, and Steam lists the
  Framework under Required items from this version's upload. Nothing changes in play.

## [0.46.1] - 2026-12-05 - Draft

Texts put right, found by the new check of every text a player reads. No setting is new, and nothing is saved.

### Fixed

- **The setting for the least medical care that is dosed now names the choices as the game does**: "doctor care, but no medicine", where it
  said "No medicine", which no choice is called.
- **Two care needs no longer end in a version number** (vacuum, and toxins that are still around).

## [0.46.0] - 2026-12-04 - Draft

For the reports between your homes. Needs D'thorga Framework 0.442.0, and D'thorga Radio Framework 0.189.0 to carry them.

### Added

- **Another home's report tells what its care lacks**, and for whom, as the alert there does.

## [0.45.0] - 2026-12-03 - Draft

The owner's answer of 3 December 2026 on replacement parts

### Changed

- **The grade you set decides which replacement part the doctors fit.** They fit the best you have of that grade, and use a better grade
  only when you have none of it. Set to bionic, with a bionic leg and an archotech leg in stock, they fit the bionic one. It was the
  likeliest to go well, then the cheapest, whatever its grade.

## [0.44.0] - 2026-12-03 - Draft

The owner's answers of 3 December 2026

### Added

- **Animals get burned throats and tightening limbs**, as people do, and the tracheotomy and the escharotomy work on them. A message
  tells you when one of your own needs either; order it on the animal's health tab. Covered by the setting for animals and insects.

### Changed

- **The button for replacing missing parts is on every patient**, beside the one for operations, so you can set someone before they lose
  a part. It showed only on someone missing one.

## [0.43.0] - 2026-12-02 - Draft

Animals and insects in fires

### Added

- **Animals and insects suffer too**: animals take lung injury, carbon monoxide poisoning and burn shock as people do, the smallest the
  soonest, and insects choke on thick smoke and used-up air, so a fire can smoke out a hive. A setting, on.

### Dependencies

- **Needs D'thorga Framework 0.403.0**, whose new rule keeps people out of the smoke and carbon monoxide this mod makes harmful.

### Compatibility and limits

- **Airway burns, eschar and tox gas stay people only**: their operations and washing are made for people.

## [0.42.0] - 2026-12-02 - Draft

The nearest helper goes (the owner's report of 2 December 2026)

### Added

- **Nobody crosses the map for a patient who has help beside them**: someone more than 50 cells away leaves a rescue or tending to a
  person clearly nearer who does the same work. In an emergency that person drops ordinary work or recreation and goes. If nobody
  nearer comes within half an hour in game, or sooner for someone bleeding to death, anyone may go. Three settings on the Triage page;
  your own orders are never refused.

### Compatibility and limits

- With Search and Rescue, its field responders follow the same rule when they treat, capture and carry. More Injuries' own work, our
  doses and field kits, and supply runs are not covered. Needs D'thorga Framework 0.402.0.

## [0.41.0] - 2026-12-01 - Draft

Round two of the code tidy (the owner's cards of 1 December 2026)

### Changed

- **Bedside machines leave alone a patient set to no care** (the owner's card, "machines respect No care"): the oxygen supply, the
  ventilator, the burn unit bed and the nebuliser, and any machine built on them, no longer treat someone whose medical care is set to
  no care, as the doctors already did. Their inspect text names who they leave alone, and why.
- **Radiation medicine is never handed to someone raging**: a pill may still go to someone up and about, as before.
- **Colonists without a flesh body no longer fetch their own painkillers** (the owner's card, "self-care rule"): every dose someone
  takes for themself (painkillers, preventives, vaccines, protection from toxins and vacuum, long-term needs) now asks one rule of who
  may, where six checks each wrote their own; the preventives already left such colonists out. Someone caught in vacuum still takes
  what they carry even in bed, and never during your direct order.
- **A doctor gives radiation medicine from their own pack first** (the owner's card, "medicine searches"), as doses and devices
  already did, before walking for a stack. Doses, devices and radiation medicine now find their item through one search, in D'thorga
  Framework 0.399.0, which holds the item the same way its check asked.
- **The doctors' jobs, work and bed machines share their common parts** (the owner's card, "pure tidy"): the dose, radiation medicine,
  device and rinse jobs; the five kinds of doctor work that go to a patient; prevention's and vaccination's lists of who takes their own;
  and the four bed machines' pass, sound and inspect text. Each keeps its own rules. Nothing changes in play.
- **Every treatment asks one patient rule** (D'thorga Framework 0.399.0): who the patient is, where they lie, their care setting and
  not raging, so doses, devices, the rinse, the pressure chamber, radiation medicine and the bed machines answer alike. Otherwise
  nothing changes in play.

### Fixed

- **The game's own surgeons respect every reason an operation must wait**, as Triage does: the check moved to D'thorga Framework
  (0.399.0), which asks every registered reason, where ours asked only the pressure chamber's. Only the chamber registers one so far,
  so nothing changes in play yet.
- **No doctor fetches a device or radiation medicine from a burning stack**, as doses already avoided.
- **Ordering a doctor to rinse a patient by right-click works while another doctor is caring for them on the ground**, as every
  other right-click medical order does; before, the other doctor's hold refused it.

## [0.40.0] - 2026-12-01 - Draft

Doctors replace missing body parts (the owner's cards of 1 December 2026)

### Added

- **Doctors can fit a replacement part where a body part is missing**, from what is in stock, once you switch it on by group in
  Triage's settings or with the new button on someone missing a part. Off for everyone by default. They fit the cheapest part at or
  above the lowest grade you set (prosthetic by default), only where the part is actually gone, and natural organs count too.
  Details in the [player guide](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/player-guide/medical.md#triage).
- **Beliefs against artificial parts are respected**: a body purist gets only natural parts, unless you switch that off.

### Compatibility and limits

- Works with Medical System Expansion 2's parts, found by what each operation does. A bill of ours is withdrawn if the part grows
  back, such as from a regeneration serum, but one queued just as it regrows could still reach a doctor in the seconds between
  checks.

## [0.39.1] - 2026-11-30 - Draft

The Geiger check is shared

### Changed

- **Whether the colony has radiation detectors is now read by D'thorga Framework** (0.390.0), which shows the new fallout overlay
  only once Dubs Rimatomics' Portable radiation detectors research is done. The doctor's estimate before that research works as it
  did; nothing in play changes here.

## [0.39.0] - 2026-11-28 - Draft

The owner's second round of cards (28 November 2026)

### Changed

- **A mild case of radiation sickness eases off over its days as before**: only a case that was once worse ends early, once it has
  eased back to mild.
- **For modders: an acid burn that deepens by itself on another mod's condition can destroy its body part** if left untreated long
  enough, as any wound that reaches a part's health does.

### Save compatibility

- Safe for saves: nothing saved changed.

## [0.38.0] - 2026-11-28 - Draft

What writing the modders' page found, decided by the owner's cards of 28 November 2026

### Fixed

- **With Dubs Bad Hygiene, the oxygen electrolyser uses water only while it makes oxygen**: it had drawn water while idle with its
  store full.
- **Radiation sickness ends once it has eased to a mild level**, as its rules always said, rather than lingering down to nothing; and
  the radiation exposure condition shows from its rules' smallest dose. An illness whose height stays under that level now ends at its
  height.
- **For modders: the acid deepening effect, used on another condition, deepens only that burn**, not every acid burn on the person. Our
  acid on the skin works as before.
- **For modders: supplied oxygen speeds the clearing only of conditions that ask for it** (carbon monoxide does), not of any condition
  that clears over time.
- **For modders: a rise-and-fall condition with timings that would remove it at once reports a load error** naming it.

### Balance

- **Caesium from fallout stays in the body 80 days, and about 26 on Prussian blue** (it was 110, and about 36): both figures now come
  from the same table of the drug's label, the Goiania patients (Radiogardase prescribing information, section 14.1). Children clear it
  faster; the model does not.

### Save compatibility

- Safe for saves: no saved field changed. Caesium already inside someone clears on the new schedule, and an illness already below the
  new end ends at its next check.

## [0.37.1] - 2026-11-28 - Draft

The anaesthesia machine's bellows

### Fixed

- **The anaesthesia machine's bellows sound while a doctor operates beside it**: its sound listened on a tick the machine was never
  given, so it had stayed silent since 0.14.0. Found while writing the modders' page, from the code.

## [0.37.0] - 2026-11-28 - Draft

Rimatomics' fallout stands down where ours lies

### Changed

- **Rimatomics' fallout stands down where ours lies**: on a map with D'thorga Framework's fallout (after a strike, a Mini-Nuke or a
  nuclear boiler), Dubs Rimatomics' own fallout gives no dose, so nobody is dosed twice; its sky, plants and rot stay. Our fallout leaves
  its dust on skin and clothes, as Rimatomics' does.

## [0.36.0] - 2026-11-28 - Draft

A setup wizard page

### Added

- **A page in D'thorga Framework's setup wizard** (the owner's cards of 28 November 2026): tox gas acting fast, people fetching their own painkillers, fires heating the air in the open, how far the doctors may go without orders for colonists, and the display mode. Nothing in play changes.

## [0.35.0] - 2026-11-27 - Draft

Vaccines of our own, and cleanliness against worms

### Added

- **Four vaccines, one per kind of disease** (bacterial, viral, protozoan, worms), made at the drug lab after the new "vaccines"
  research. A vaccine lasts a year and does not make anyone immune: if a disease of its kind takes hold, the body starts fighting it a
  third of the way there, so most people win. Anyone without a vaccine's protection is given it when one is in stock, about once a
  year: doctors for people in bed, and people on their feet take their own ("Who gives a vaccine", Settings, Emergency dosing; doctors
  and self by default). The preventives' reserve is kept.
- **With Dubs Bad Hygiene, clean people catch worms less**: up to half the chance at full hygiene. Food poisoning stays Dubs Bad
  Hygiene's own, through the cook.

### Save compatibility

- Safe with an existing save. One new setting.

## [0.34.0] - 2026-11-27 - Draft

Care for bonded animals, and mechanoid doctors

### Added

- **Doctors care for the colony's bonded animals and those with a master**: cures, drugs against a disease that is winning,
  protection from toxins, and relief from extreme pain. Never anything addictive, and nothing their kind cannot swallow. On; switch it
  off with "Doctors care for bonded animals" (Settings, Emergency dosing).
- **Mechanoids with Doctor work do all of this mod's medical work**, as they do the game's own: doses, bedside devices and kits,
  rinsing, the pressure chamber, radiation medicine and triage's operations. A mechanoid counts its fixed skill where a kit asks for a
  Medicine level.

### Save compatibility

- Safe with an existing save. One new setting, on.

## [0.33.0] - 2026-11-27 - Draft

Sharper dosing: the mildest painkiller that works, drugs matched to the disease, and the healer serum for the dying

### Added

- **Diseases have classes** (bacterial, viral, protozoan, worms, mechanites), and a drug for fighting disease may say which it acts on:
  Vanilla Races Expanded - Genie's antibiotics are now given for bacteria only, never for flu. A drug that names no class, and a disease
  nobody has classed, are as before.
- **Triage may give a healer mech serum to someone dying whom nothing else can save**, through the game's own operation, and only
  while the serum would mend that very condition. A letter says when. Off until you turn it on (Settings, Triage, "May give a healer
  serum to the dying").

### Changed

- **Doctors give the mildest painkiller that does the job**: the one with the least cost that brings pain under the point where they
  step in, and the strongest only when nothing milder can. People who take their own do the same.

### Save compatibility

- Safe with an existing save. One new setting, off.

### Compatibility and limits

- A painkiller's relief is read as one share of the pain, an approximation of how the game adds pain up.

## [0.32.1] - 2026-11-27 - Draft

The toxic controlled area's own icons

### Fixed

- **The toxic controlled area's paint tools have their own pictures**: a skull and crossbones on a round badge, with a plus to paint
  and a minus to clear, matching the radiation area's pair. They showed the game's home-area pictures since 0.30.0. Not yet seen in
  game.

## [0.32.0] - 2026-11-27 - Draft

Care needs: antibiotics, draughts, and what rare medicines are worth

### Added

- **Vanilla Races Expanded - Genie's antibiotics are given for a disease that is winning**, like the game's own drugs for fighting
  disease.
- **Medieval draughts are given and taken by rule** (Vanilla Factions Expanded - Medieval 2): the painkiller draught for pain, the
  immunization draught for a disease that is winning, and the antitox draught against toxins, each weighed with the toxic buildup it
  leaves.
- **A dev action lists every care list with what each item is worth** and whether the rare mark holds it back.

### Changed

- **Toxic buildup a medicine leaves no longer stops the next dose** as if the medicine were still working; someone close to dangerous
  toxic buildup is still refused.

### Balance

- **Glittertech's addiction remover is held back at the default rare mark**: the game prices it at about 534 silver, so it is kept for
  saving a life and addictol is used alone. Lower the mark in Settings, Emergency dosing, to change that.

### Save compatibility

- Safe with an existing save. No new settings.

### Compatibility and limits

- What the antibiotics and draughts do is read from their mods' code by name: a rename there stops them being found until the rules
  follow.

## [0.31.0] - 2026-11-26 - Draft

Long-term care: strain, addiction, old wounds, missing parts and biogel

### Added

- **Five long-term needs, each off until you turn it on** (the owner's choice of 26 November 2026), in Settings, Emergency dosing,
  Long-term care: nobody, doctors, or doctors and self.
- **Steadying someone close to a major break**: clozapine, from Medicines+, when mood falls below the major break threshold.
- **Easing an addiction being quit**: when the person's drug policy no longer lets any drug of that kind feed the addiction, addictol
  (Medicines+, slightly addictive itself) or Glittertech's addiction remover, the gentler first, never of the same kind. Never
  luciferium. The remover clears every addiction at once.
- **Healing old wounds**: Hydra (Medicines+) for a scar or chronic condition that hurts or weakens; it heals one at random every few
  weeks.
- **Regrowing a missing part**: The Dead Man's Switch's combat regeneration serum, where no artificial part replaces it.
- **Refilling biogel**: Neuroglue for The Dead Man's Switch's bionics, once a whole dose fits.

### Save compatibility

- Safe with an existing save. Five new settings, all off.

### Compatibility and limits

- What these items do is read from their mods' code by name: a rename in those mods stops them being found until the rules follow.

## [0.30.0] - 2026-11-26 - Draft

Protection while exposed: toxins, vacuum, and a toxic controlled area

### Added

- **People taking in toxins take something that keeps them out.** Someone whose toxic buildup has begun and who is still in its
  source (polluted ground, tox gas, outdoors in toxic fallout) takes whatever in stock keeps toxins out, such as AntiTox, again as it
  wears off; doctors give it to those down or in bed there. It keeps the preventives' reserve. A setting: nobody, doctors, or doctors
  and self (the default).
- **A toxic controlled area**, painted from the zone tab: colonists stop at its edge, take AntiTox if it is in reach, put on masks
  until they are protected enough, and take the masks off on the way out. Its paint tools show the game's home-area pictures for now.
- **Someone caught in vacuum takes a vacuum medicine they carry**, such as vacsop, at once, before going to find air. Nobody fetches
  one from the shelf and no doctor goes in. With Odyssey; a setting, on.

### Changed

- **A dose at any protective-gear line keeps the reserve and the dosing rules**: nobody is sent for one they will not take, while
  overdosed or while the last still works, and the last five on the shelf stay there. That includes potassium iodide at the
  radiation line.

### Dependencies

- Needs D'thorga Framework 0.327.0 or later.

### Save compatibility

- Safe with an existing save. Two new settings start at their defaults; a painted toxic controlled area is saved with the map.

### Compatibility and limits

- Our own caustic gas is not counted as a toxic source: the game's toxic resistances do not govern it.

## [0.29.0] - 2026-11-26 - Draft

A breathing rescue, and the rare-medicine mark as a setting

### Added

- **A stimulant for someone who can barely breathe.** A patient down or in bed with breathing at 30% or less is given whatever in
  stock adds to breathing (smelling salts, from a mod that has them), again as it wears off: time bought until oxygen or an
  operation, not a cure. It is looked for before anything else, and not given where something caps the patient's breathing. A
  setting: nobody, or doctors (the default). The Medicine needed alert covers it.
- **The mark from which a medicine is rare is a setting** (the owner's answer of 26 November 2026): a slider from 0 to 2,000
  silver, 300 by default; at zero no medicine is kept back.

### Changed

- **More Injuries' epinephrine stays out of automatic dosing.** Its adrenaline adds to breathing, but its risk is applied in More
  Injuries' own code, and it is kept for cardiac arrest, where Search and Rescue's responders give it. Orders of your own are
  untouched.

### Save compatibility

- Safe with an existing save. Two new settings start at their defaults.

### Compatibility and limits

- Blood loss is left to More Injuries, whose doctors transfuse blood bags and hemogen packs on their own; nothing of ours acts on
  it.
- Nobody is woken with a stimulant: only breathing is read.

## [0.28.0] - 2026-11-26 - Draft

Cures and prevention by rule: the first care needs

### Added

- **Doctors give a cure that is in stock.** A patient down or in bed with a condition something removes outright (a plague
  antiserum, from a mod that has one) is given it, the gentlest first, before anything else. A setting: nobody, or doctors (the
  default).
- **Prevention when a disease strikes.** While someone in the colony has a disease that strikes groups, the unprotected take what
  in stock makes a person immune to it (penoxycyline, a vaccine): people on their feet their own, those in bed from a doctor.
  Diseases do not pass between people in the game by itself, so this protects against the next strike, not this one. A setting:
  nobody, doctors, or doctors and self (the default).
- **A reserve for preventives.** Prevention never takes a preventive below the number kept in stock: 5 by default, or 0, 10 or 20.
  Treatment may always use the last one.
- **A Medicine needed alert** names anyone in severe pain, losing to a disease, with a curable condition or needing a radiation
  medicine while none of what would help is in stock, for things the colony knows how to make. A setting, on.
- **For modders: care needs are Defs.** Each reason for a dose is a row with a worker class; an item can declare what it cures or
  prevents; the rules name other mods' outcome classes that remove conditions. The modders' page has the detail.

### Changed

- **The reasons for a dose are one table now**: pain relief, the drug against a disease that is winning and the radiation
  medicines are rows beside the two new ones, with their old switches kept. Their choices are meant to be as before, held by the
  rule tests. Two rules now apply to every row (the owner's choices of 26 November 2026): an item worth 300 silver or more is kept
  for saving a life, and nothing that begins a dependency that kills when it stops is given by rule.

### Save compatibility

- Safe with an existing save. Four new settings start at their defaults; nothing new is saved in a game.

### Compatibility and limits

- A cure is found when a mod's own outcome class is named in the rules (Ushanka's Biological Warfare's antiserums are) or the item
  declares it. Vanilla Races Expanded - Genie's antibiotics are still not read.
- Prevention uses only what already prevents a disease, and nothing addictive.

## [0.27.0] - 2026-11-26 - Draft

The drip stand's fluids, seen in play

### Added

- **A seen-in-play note when a drip stand gives burn-shock fluids**, so a tester can see that it works. Written only with D'thorga Framework's seen-in-play setting
  on; nothing in play changes.

## [0.26.2] - 2026-11-25 - Draft

Fixes from the fault-read of 25 November 2026

### Fixed

- **Turning the radiation model off ends a sickness in progress** (F2): anyone part-way through a course kept their early sickness or
  illness for good, vomiting or at a life-threatening stage. Their dose is kept for if it is turned on again.
- **Rimatomics' doses cost less** (F3): each dose, every few ticks for each radioactive thing near someone, worked out their whole
  course at once; it now waits for the next regular look, a few seconds on.
- **Smaller fixes**: the dev action to remove radiation takes our late effects and medicines too (F8); clothes are not shown dusty
  while the radiation model is off (F9).

## [0.26.1] - 2026-11-24 - Draft

Radiation sickness no longer comes back with no new dose

### Fixed

- **A second course of radiation sickness no longer starts with no new dose.** The body repairs a dose slowly, so when a
  course ended the remaining dose was often still over the threshold (after 3 Gy, about 1.2 Gy seven weeks on; from 7 Gy, for
  life), and the sickness started again, over and over. Now, once a course has ended, another starts only when the doses taken
  since, by themselves, reach 0.7 Gy; the old damage still makes that new course worse (the owner's choice of 24 Nov 2026).

### Save compatibility

- Safe with an existing save. Someone loaded out of a course whose dose once reached the threshold counts as having had a course
  that ended at that load, so an old dose alone does not make them sick again.

## [0.26.0] - 2026-11-23 - Draft

Slaves wait for a doctor unless you let them fetch their own painkillers

### Added

- **Slaves may take painkillers from your stock**, a new setting on the Emergency dosing page, off by default (the owner's
  choice of 23 Nov 2026). On, a slave who is up and about and in serious pain fetches a painkiller as a colonist does, by their
  own drug policy.

### Fixed

- **Slaves no longer fetch their own painkillers unasked.** The game counts a slave who is not rebelling or escaping as a free
  colonist, so since self-medication came in they did it, although it was meant for free colonists only. Off by default now;
  doctors still treat slaves in bed as before.

### Save compatibility

- Safe with an existing save. The new setting starts off.

## [0.25.0] - 2026-11-23 - Draft

The hyperbaric chamber takes a hospital bed's medical facilities

### Added

- **The hyperbaric chamber takes the medical facilities other mods give the hospital bed** (the owner's choice of 23 November 2026: medical only). Whatever betters tending or immunity links to it, such as Vanilla Furniture Expanded - Medical Module's IV drip and vitals centre; comfort furniture and surgical tools do not, since nothing is operated on inside a sealed vessel.

### Dependencies

- Needs D'thorga Framework 0.259.0 or later.

## [0.24.1] - 2026-11-23 - Draft

The burn unit bed takes what a hospital bed takes

### Fixed

- **The burn unit bed now takes every bedside facility a hospital bed takes** (the owner's report of 23 November 2026 that it gave less than a hospital bed). Other mods add their facilities to the hospital bed by its name, so the burn unit bed missed Vanilla Furniture Expanded - Medical Module's IV drip and vitals centre, Medieval 2's surgical tools, Ushanka's luciferium pump and simulator, and the royal dressers and wardrobes; with Biotech it also lacked the hospital bed's birth quality bonus. It now takes them from whatever mods are loaded, through D'thorga Framework 0.257.0, and keeps its own better figures.

### Dependencies

- Needs D'thorga Framework 0.257.0 or later.

## [0.24.0] - 2026-11-22 - Draft

Radiation, slice 3: what is worn, contamination and three medicines

### Added

- **What is worn shields a little against radiation from outside** (the owner's choice of 22 November 2026, docs/development/radiation-model.md, RM17): by its weight, as real mass does, most over the chest and belly where most of the blood-forming marrow lies. About 650 kg a square metre cuts gamma rays to a tenth (Glasstone and Dolan), so heavy plate armour cuts about a sixth and a parka almost nothing; Combat Extended's heavier, truer masses count by themselves. It applies to the strike's flash and to Dubs Rimatomics' leaks and fallout, never to dust breathed in. A setting, What is worn shields a little, on by default.
- **Fallout dust on skin and clothes**: outdoors in Dubs Rimatomics' fallout, dust settles on clothes and bare skin and keeps giving a small dose until washed off, fading as fallout does; dusty clothes say so. Breathed without a mask, it gives a dose from inside the body over weeks (caesium's half-life in the body, about 110 days) and its iodine goes to the thyroid, bringing a chance of thyroid cancer years later, far greater in children, unless potassium iodide was taken first, its real role. A suit keeps the dust off the skin and a mask keeps it out of the lungs; neither stops the radiation from the ground. Any wash clears the skin (a safety shower, Dubs Bad Hygiene's shower or bath); its washing machine cleans clothes. A setting, Fallout dust on skin and clothes, on by default.
- **Dusty colonists strip and wash**, a setting, off by default (the owner's choice, as caustic strip and rinse): a dusty colonist goes to a safety shower, leaves dusty clothes there, forbidden, and washes.
- Dev action: Radiation: dust selected pawns as 1 Gy of fresh fallout would. The dose log now shows dust, the dose from inside and the thyroid's.

- **Three radiation medicines, made at the drug lab, which doctors give by themselves** (two research projects; Prussian blue from steel and neutroamine). **Anti-sickness tablets** (research Radiation medicine; a neutroamine makes two) ease the early sickness for about half a day: no vomiting, eating again. **Prussian blue capsules** (Radiation medicine; a steel and a neutroamine make two) clear radioactive dust from inside the body about three times as fast for three days (Radiogardase label). **The marrow stimulant** (research Marrow stimulants, after Radiation medicine and Vitals monitor; three neutroamine), started within a day of the sickness beginning, raises the dose a person survives by half a gray, after filgrastim (Neupogen label); later it is too late. A doctor gives each to whoever needs it, the marrow stimulant once a dose of 2 Gy or more is measured or estimated from early vomiting; all three can also be given by hand or by drug policy.

### Changed

- **Potassium iodide now guards the thyroid** while the radiation model is on, and no longer takes radiation sickness down: it never could (US FDA, 2001). The radiation control line now guards against contamination, not the dose; its rule is unchanged.

## [0.23.0] - 2026-11-22 - Draft

Radiation's late effects

### Added

- **Radiation can return long after: cancer, cataracts, sterility**. Every gray taken over a life adds a chance of leukaemia (a new condition, from about a month after) or the game's carcinoma (from about two and a half game years), 5.5 % a gray at full strength. From half a gray, a chance of the game's cataracts in both eyes, certain at 5 Gy, sooner the larger the dose. A man is sterile for a while from 0.15 Gy, longer the larger the dose; past a limit of his own (3.5 to 6 Gy), or hers (2.5 to 6, lower with age), sterility is the game's own and for good. They come at a quarter of the real time, as a gameplay choice. Who is affected is fixed by who they are, never rolled at the time.
- **With Biotech, a dose in pregnancy reaches the child** (the owner's choice: all three). From 0.1 Gy in the first two weeks (under a day of a Biotech pregnancy), or half a gray later, a pregnancy may be lost, through the game's own miscarriage, with a letter. A child dosed while its body forms may be born with weaker movement and hands; dosed while its brain develops, with slower learning and thinking (40 % a gray in weeks 8 to 15, 15 % in weeks 16 to 25, the CDC's figures). It is born carrying its dose, and so its own chance of cancer.
- **Six new settings on the Radiation page**, all on by default: Cancer, Cataracts, Sterility, Loss of a pregnancy, Harm to a child before birth, A child's own cancer risk. How strong they are follows How harsh radiation is: Gentle none, Moderate half their real chance, Realistic and Harsh the real chance.
- Dev actions: Radiation: bring late effects due now for selected pawns; the dose log now names each late effect coming and when.

### Save compatibility

- **Safe on a running colony.** People already dosed have their late effects worked out at the next look, from their lifetime dose. Carcinoma, cataracts and sterilized are the game's own conditions and stay if the mod is removed; leukaemia, temporary sterility and the two conditions of a child harmed before birth are ours and are cleared by the mod's remove button.

### Compatibility and limits

- The fetus takes the mother's dose, a simplification: the CDC says it tends to be lower. Growth restriction, which the sources also name, has no fitting game condition and is left out.
- Contamination, potassium iodide's real role, worn armour's shielding and the three new medicines come next.

## [0.22.0] - 2026-11-22 - Draft

Dev actions to give and remove radiation

### Added

- **Dev actions to give and take away radiation** (the owner's request of 22 November 2026), in the D'thorga section of the dev menu, for the selected people: Radiation: give a dose to selected pawns, with buttons from 0.25 to 50 Gy, so each stage of the course can be reached; Radiation: remove all radiation from selected pawns, which also clears Dubs Rimatomics' radiation conditions so none convert back; and Radiation: log the dose of selected pawns, with the course, the care counted and the dose that would kill that person.

## [0.21.0] - 2026-11-22 - Draft

Radiation sickness that runs its real course

0.20.0 was held by another piece of work and is skipped.

### Added

- **Radiation is a dose the body repairs, and a large one brings radiation sickness in its real course** (the owner's choices of 22 November 2026, docs/development/radiation-model.md). Each person keeps a dose in grays. The body repairs most of it over weeks, a tenth never, so a dose spread over days counts for less than one taken at once (the 1962 equivalent residual dose). From about 0.7 Gy comes the course: nausea and vomiting, sooner the larger the dose; a spell of feeling well, from about three weeks down to none above 9 Gy; then the illness, which the marrow, then the gut, then the brain bring on. It rises to a height and recedes, or kills.
- **Care decides who lives.** A doctor's tending, bed rest, a clean room, fluids and medicine that speeds immunity each raise the dose a person can survive, while they are ill. Who is more sensitive is fixed by who they are, never rolled at the time.
- **A doctor's estimate, or the exact dose.** Until Dubs Rimatomics' portable radiation detectors are researched, or without Rimatomics, a dose shows as a doctor's estimate from how soon the person vomited, closer after two days in a hospital bed. After the research it shows exactly, with the person's exposure category (0 to 3).
- **Dubs Rimatomics' radiation, for people, comes to this model** (a setting, on by default). Its doses are taken as grays, its own radiation setting honoured. Suits and masks no longer cut the dose (they stop dust, not radiation: walls, earth and distance do); its fallout fades as real fallout does, a tenth after a week. The Geiger click stays. Robots keep Rimatomics' own radiation. Off, Rimatomics' radiation runs as before.
- **A new settings page, Radiation**: the model on or off; how harsh radiation is (Gentle, **Moderate**, Realistic, Harsh: half of those dosed die at 6, 5, 4 or 3.5 Gy without care, and full care moves that by 3, 2.5, 2 or 1.5); and the doctor's estimate.

### Save compatibility

- **Existing Rimatomics radiation converts once** (the owner's choice): the first time the model looks at someone carrying Rimatomics' radiation sickness, fatal exposure or buildup, each becomes a dose in this model and is removed. One-way: switching the model off later does not bring Rimatomics' conditions back.
- **Removing D'thorga Medical leaves people with no radiation at all**: its button clears our conditions, and Rimatomics' do not come back.

### Compatibility and limits

- Late effects (cancer, cataract, sterility, pregnancy) and contamination, with potassium iodide's real role and three new medicines, come in the next versions, as the record says.
- With D'thorga Patches 0.35.0, the nuclear strike gives its dose in grays to this model.

## [0.19.1] - 2026-11-21 - Draft

Medical's own Architect tab, and art records cleaned

### Changed

- **The medical equipment is in its own Medical tab, inside the Architect's D'thorga tab** (the owner's choice of 21 November 2026), out of the game's crowded Misc tab: the nebulisers, oxygen concentrator, bedside oxygen stand and trolley, ventilator, anaesthesia machine, steriliser, gas alarm, safety shower and the radiation control point. The oxygen electrolyser and liquid oxygen store stay in Vanilla Gravship Expanded's vacuum tab, beside its oxygen equipment.

### Dependencies

- Needs D'thorga Framework 0.205.0, installed with it.

### Compatibility and limits

- A layout change only. Safe with a running save.

### Fixed

- **Art records no longer hold a path from the developer's PC.** The export records beside some textures named the full folder they were made in; they now name the file within the project. Nothing a player sees changes.

## [0.19.0] - 2026-11-20 - Draft

A settings page for each part, with search

### Changed

- **The settings window has a page for each part** (owner's choice, 20 Nov 2026): General (how much to show, and the medical equipment's line), Burns and smoke, Caustic gas, Emergency dosing, Triage, Colonies saved before More Injuries, and Removing. Caustic gas, with its eleven settings, has a page of its own, its parts indented under its main tick. With D'thorga Framework 0.184.0's search box, Changed only tick and a reset for each page.
- **Also apply this mod's smoke inhalation with Combat Extended** is shown only while Combat Extended is active, the only time it does anything.

### Dependencies

- Needs D'thorga Framework 0.184.0 or later.

### Save compatibility

- Safe to add to a save. Every setting keeps its saved value.

## [0.18.2] - 2026-11-19 - Draft

Its research projects moved on the D'thorga tab

### Changed

- **The medical research projects sit in their own columns at the top of the D'thorga tab**, so the vehicle projects below them can be laid out with no line crossing another project. Positions only: research done stays done, and nothing else changes.

### Compatibility and limits

- Safe with a running save.

## [0.18.1] - 2026-11-18 - Draft

The triage tag's own picture

### Changed

- **The triage tag has its own picture** (the owner's pick of 18 November 2026): a disc with the medical cross, tinted by the tag's colour as before, with its outline drawn from the new picture so a black tag still reads on a dark map.
- The README's dated checks note that RimWorld 1.6 was retired on 8 November 2026. No change in play.
- The README is one guide again instead of five: today's gotchas, the parts linking the player guide, the settings and links for modders; version notes live in this changelog. No change in play.
- A comment in the oxygen chain's Defs names the design record its electrolysis source now lives in. No change in play.
- Comments in the second equipment set's Defs no longer call its art a placeholder: the real pictures shipped in 0.14.1. No change in play.

### Compatibility and limits

- Pictures only; no change in play. Safe with a running save.

## [0.18.0] - 2026-11-17 - Draft

Field care gives way to the carry to a bed

### Fixed

- **Downed people on the ground are no longer held back from the carry to a bed by our doctors.** A doctor setting off to give a
  painkiller, work a hand pump, fit a kit or rinse acid off claimed the patient before walking to fetch the item, and kept the claim
  until done. Anyone coming to carry the patient to a bed, the game's carriers and Search and Rescue's alike, found them claimed and
  gave up, to try again a few seconds later. On one map, downed prisoners lay in the field until they bled out,
  died of thirst or froze, while carry jobs were handed out and ended again. Now a doctor's claim on a patient on the ground only keeps
  other doctors from doubling up: a carrier lifts the patient regardless, the doctor's job ends, and care goes on at the bed. In a bed,
  claims work as before.

### Changed

- **A dose against a disease waits for the bed.** It works over days, so no doctor walks out to someone on the ground the carrier is
  about to lift. Painkillers, breathing and fluid kits and rinsing are still given where the patient lies.
- The hand pump gives way too: only a bed with oxygen fixes what it holds off (agent default, for the owner to revise).

### Compatibility and limits

- No Harmony and no change to Search and Rescue or More Injuries. Search and Rescue also puts its own treatment before the carry; if
  prisoners still lie in the field after this, its dev action Dump scheduler state names the reason for each patient, and its setting
  Treatment before transport priority is the dial for it.
- No settings were added or changed. One seen-in-play note was added for testing. Needs D'thorga Framework 0.126.0.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.17.1] - 2026-11-17 - Draft

Doctors looking for work cost less with many wounded on the map

### Fixed

- **A doctor looking for work no longer recalculates every patient's breathing from the whole body.** Each check of whether a patient
  needs oxygen, a hand pump or a ventilator did that calculation afresh, for every kit, every patient and every doctor, and again for
  each of the three kit jobs with Search and Rescue. A patient with no breathing treatment on them now uses the figure the game already
  keeps, which is the same number. Patients on oxygen, a hand pump or a ventilator are still measured in full, as before.
- **Painkiller and disease dosing is decided once for all doctors, not once per doctor.** A patient in pain whose last dose is still
  working, or whom the safety rules hold back, used to be weighed again by every doctor each time they looked for work, against every
  pain-relieving item in the game. The patient list now holds only patients someone may dose right now. It is rebuilt every 250 ticks
  as before, so a patient can wait up to that long after a dose wears off, as they already could after falling ill.
- **A doctor looks for one item, not all of them.** The best allowed item is chosen first and only that one is looked for; the next
  best is tried only if the first is out of reach. The choice is the same one as before. Self-medication works the same way.
- **The triage pass asks for each surgeon's success chance once per operation and pass**, not once per patient and condition.
- Refusal text for dosing is built only for a right-click, where it is shown.

### Compatibility and limits

- Found by reading the code against a save with 25 downed people, 16 of them prisoners, on one map. No
  timing was measured in play, so how much of the slow-down this removes is not known; other mods' doctoring work is not changed.
- No settings were added or changed. Two seen-in-play notes were added for testing.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.17.0] - 2026-11-16 - Draft

Search and Rescue's field responders use our kits where a colonist fell

### Added

- **With Search and Rescue, its field responders use our hand-held kits in the field.** Its own treatments never included them, and its
  field rescue work comes before Doctor work, so a responder at a casualty stopped the bleeding and never reached for the kit beside
  them. Two jobs now sit inside Field rescue in the Work tab: airway and breathing devices (intubation kit, hand pump, needle
  decompression kit) just before its own treatment, and oxygen and fluids kits after its paramedic rescue. The responder also needs
  Doctor work switched on, as for its own treatment, and the skill each kit asks for. A kit the responder carries is used first.

### Compatibility and limits

- Search and Rescue is not changed and nothing of it is patched; the jobs load only while it is active.
- Its restocking does not fetch our kits: give medics kits to carry (a Combat Extended loadout, or their inventory).
- Carrying a casualty to a parked vehicle's litters is not included: Search and Rescue chooses where to evacuate from a list inside
  its code.
- The two priorities (just above its treatment; after its paramedic rescue) are gameplay choices, read against its build of 6 November 2026.
- No settings were added or changed.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.16.0] - 2026-11-13 - Draft

Drip stands give burn-shock fluids, and potassium iodide before the radiation line

### Added

- **With VFE Medical, its intravenous drip stand keeps a burn-shock patient on fluids** while they lie in the hospital bed it serves, as if tended with fluids of quality 0.7, unless better fluids are already running. A hung fluids kit (0.9) stays the better care, so doctors still hang one. The stand needs no bags of its own, as its own immunity bonus needs none.
- **With Dubs Rimatomics, colonists take potassium iodide before going into a radiation controlled area**, if one is in their pockets or in reach outside it and they are not already on it, then suit up as before. In Rimatomics the tablet takes radiation sickness down for about five days, so a worker going in on it sheds what they pick up. None in reach stops nobody. For fallout over the whole map, a drug policy that schedules iodide is the game's own way.

### Compatibility and limits

- Another mod's drip stand, or another drug that gives the iodide condition, can be added in XML; drugs are found by the condition they give, never by name.
- The drip's quality of 0.7 is our choice.

## [0.15.1] - 2026-11-13 - Draft

Clean backgrounds on three equipment pictures

### Fixed

- White left where background should be is gone from the nebuliser's tube loop, the medical equipment category's cable loop and the decompression kit. The gas alarm's white ring is paint and stays.

### Changed

- The README no longer calls the medical equipment's pictures placeholders or says the liquid oxygen store's frost is not drawn. Documentation only; nothing changes in play.

### Save compatibility

- Safe to add to a running game: only pictures change.

### Compatibility and limits

- Each picture was checked by eye on dark ground before and after.

## [0.15.0] - 2026-11-12 - Draft

The liquid oxygen store frosts over.

### Added

- **Frost on the liquid oxygen store** (owner's wish, after Dead Man's Switch's frosting pressure chamber): while the store holds liquid oxygen and its cooler has power, frost gathers over about an hour, thickest on the finned vaporiser and the pipework, as on a real store, with a little rime at the tank's foot. When it stops it melts away over about three hours. The times are authored.

### Compatibility and limits

- The frost is our own picture, drawn in code from the store's outline; nothing of Dead Man's Switch's is used.

### Save compatibility

- Safe to update mid-game. Nothing new is saved: after a load the frost shows as the store's state calls for.

### Dependencies

- Needs D'thorga Framework 0.100.0 or later.

## [0.14.1] - 2026-11-12 - Draft

Every medical machine and item that still wore a drawing made in code now has its own picture, chosen by the owner on 12 November 2026.

### Changed

- **New pictures** for the ventilator, safety shower and eyewash, oxygen cylinder trolley, nebuliser, anaesthesia machine, steriliser, carbon monoxide and smoke alarm, bronchodilator vials, needle decompression kit, fluids kit, intubation kit, electrolyser and pressure chamber. Nothing changes in play.
- The pressure chamber is now drawn straight from above in all three facings, where the earlier picture was a flat outline.
- The mod's description and README now carry the spelling dthorga beside D'thorga, so a search without the apostrophe finds it. The description says it is community-created by House D'thorga.

### Compatibility and limits

- Made with generative AI (FLUX.2 Klein with a private style model trained on the game's own sprites), and each passed the check against copying the game's art. The first vial picture failed that check, so the next one ships. The record beside each picture says how it was made.
- The liquid oxygen store's frost is still to come, as a shader rather than a picture (owner, 12 November 2026).

### Save compatibility

- Safe on an existing save: only pictures change.

## [0.14.0] - 2026-11-11 - Draft

The medical machines, devices and coughs make their own sounds (owner, 11 November 2026: the gas alarm a soft tone, coughing yes but never doubled with another mod's, the steriliser left for now; every one of the agent's shortlist picks taken).

### Added

- **Machines**: the ventilator breathes and the nebuliser hums while they treat someone; the anaesthesia machine's bellows sound while a doctor operates on the patient beside it; the burn unit bed's blower runs while powered; the pressure chamber seals its door as treatment starts, then hums.
- **The oxygen chain** (with Vanilla Gravship Expanded): the electrolyser bubbles and the liquid oxygen store's cooler cycles while powered; without power, the store hisses as its oxygen boils off.
- **Rinsing**: the safety shower, and a shower from Dubs Bad Hygiene used for rinsing, drench with running water; rinsing a patient sounds as a bucket poured.
- **Devices**: the manual resuscitator squeezed in rhythm while it is worked; intubation, the fluids kit, needle decompression (with More Injuries) and the field oxygen kit's valve (with Vanilla Gravship Expanded) each their own.
- **The gas alarm sounds one soft tone** as it starts to warn.
- **Coughing**: someone with acute smoke inhalation (ours or Combat Extended's) coughs now and then, and someone with an airway burn or irritable airways coughs and wheezes; the worse the condition, the more often, and never one cough on top of another. Each cough varies a little in pitch.
- A setting, **Coughing** (on), under Burns and smoke. It stands down by itself while another active mod already gives pawns cough sounds, and the settings window and the load line say which mod.

### Compatibility and limits

- Made with generative AI (Stable Audio 3 Small SFX), picked from a shortlist, and levelled against a comparable sound of the game's own; the record beside each sound file says how. The liquid oxygen boil-off is evened out at export so its loop holds a steady level.
- The burn unit bed, the electrolyser and the liquid oxygen store's cooler sound whenever they are powered, as the oxygen concentrator does, even with nobody in the bed or nothing to make.
- None of the mods checked had a cough sound, so with them coughs play.

### Save compatibility

- Safe on an existing save: nothing new is saved.

### Dependencies

- Needs D'thorga Framework 0.82.0 or later.

## [0.13.1] - 2026-11-11 - Draft

Storage category icons of their own (owner, 11 November 2026: picked with the vehicle pictures).

### Changed

- The clinical supplies category shows an open first-aid box with a bandage roll, and the medical equipment category a heart monitor, instead of two items' pictures.

### Compatibility and limits

- The icons were made with OpenAI's image model; each one's record sits beside it.

### Save compatibility

- Safe on an existing save: only pictures change.

## [0.13.0] - 2026-11-10 - Draft

The oxygen regulator's sound (owner, 10 November 2026).

### Added

- **The bedside oxygen stand and the cylinder trolley hiss softly while they give someone oxygen**, and fall quiet when nobody needs it. D'thorga Framework's sounds volume setting scales it.

### Compatibility and limits

- Made with generative AI (Stable Audio 3 Small SFX), taken from a shortlist, levelled under the game's small hiss; the record beside the sound file says how. The field oxygen kit's sound waits for the device sounds.

### Dependencies

- Needs D'thorga Framework 0.75.0 or later.

### Save compatibility

- Safe on an existing save: nothing new is saved.

## [0.12.1] - 2026-11-10 - Draft

The radiation control line no longer stalls the game (owner's report, 10 November 2026, with the profiler). **The owner's profiler shows the stall gone.**

### Fixed

- **A colonist stopped at the radiation control line stalled the whole game**, re-planning the same refused step every tick; the fix is in D'thorga Framework 0.72.1, and this mod's two line patches are unchanged. A turned-back colonist whose route only crosses the area now stops short and waits a few seconds before taking other work, as when a path fails, and one sent for gear three times in an hour who is still unprotected is turned back. The README says so.

### Dependencies

- Needs D'thorga Framework 0.72.1 or later, for the fix.

### Compatibility and limits

- Measured in game with the profiler: this mod's patches fell from 38% of every frame to 0.14%.

## [0.12.0] - 2026-11-10 - Draft

The oxygen concentrator's sound (owner, 10 November 2026).

### Added

- **The oxygen concentrator hums while it is powered**, quietly: a little under the game's hemopump, as it sits beside sleeping patients. It stops when switched off or when the power fails. D'thorga Framework's sounds volume setting scales it.

### Compatibility and limits

- The hum was made with generative AI (Stable Audio 3 Small SFX) and picked from several, then levelled against the game's hemopump; the record beside the sound file says how.

### Dependencies

- Needs D'thorga Framework 0.71.0 or later, for its volume setting.

### Save compatibility

- Safe on an existing save: nothing new is saved. Concentrators already built start humming when powered.

## [0.11.2] - 2026-11-10 - Draft

Storage categories (owner, 10 November 2026).

### Changed

- Clinical kits, the bronchodilator vial and the field oxygen kit are filed under **clinical supplies** inside Manufactured, and packed-up hospital and safety equipment under **medical equipment** inside Buildings, so each can be stored in one click. Their icons borrow the fluids kit's and the oxygen concentrator's pictures for now.

### Save compatibility

- Safe on an existing save: shelves and stockpiles keep accepting exactly what they did, because a storage filter remembers items, not categories. A new shelf set to the parent category takes these too.

## [0.11.1] - 2026-11-10 - Draft

The owner's picks for the radiation control pictures.

### Changed

- The radiation control point, and the zone tab's tools to paint and clear a radiation controlled area, have painted pictures in the game's look, in place of the ones drawn in code. No change in play.

## [0.11.0] - 2026-11-10 - Draft

Radiation control for Rimatomics, from the owner's idea of 10 November 2026. **Tested in game by the owner, 11 November 2026, on Medical 0.12.1 and later: the radiation zone "is working VERY well".** The turn-back of a colonist with no gear in reach, and the alert for the unprotected (D'thorga Framework 0.70.0), were not reported on separately.

### Added

- With Rimatomics: a radiation control point, a sign from the Misc tab that closes off the room it faces, and a radiation controlled area to paint from the zone tab. Colonists stop at the line and put on radiation gear before going in, and take it off just outside on the way out. It takes 75 percent toxic environment resistance, which is how Rimatomics cuts radiation: its suit and mask give 40 percent each, so both, or gear as good. Without gear in reach a colonist won't go in, and says so. Drafted colonists go as they are.
- The sign and the area's two tools have pictures drawn in code, with the international radiation symbol.

### Changed

- The Workshop preview is a new picture, a field hospital tent at dusk, with the name added by script. No change in play.

### Dependencies

- Needs D'thorga Framework 0.63.0 or later. Rimatomics stays optional: without it, nothing of this part loads.

### Save compatibility

- Safe to add to an existing save, and to remove: the signs go with the game's one-time warning, and a painted area is forgotten.

### Compatibility and limits

- Patches the game's step into the next cell (as Field Tents and others do) and its allowed-area check; on a map with no line each costs a field read. Rimatomics++ was not checked for other radiation gear; any that raises toxic environment resistance counts.

## [0.10.0] - 2026-11-10 - Draft

The research tree, at the owner's request (docs/development/research-tree.md). Every cost is authored, a gameplay choice to tune in play.

### Added

- Clinical equipment, respiratory care, bronchodilators, anaesthesia and burn care each have research on the D'thorga research tab, and piped oxygen does too with Vanilla Gravship Expanded. With More Injuries active, two of them also ask for its research.

### Save compatibility

- Safe on an existing save. The first time a colony loads this version, each project is finished for free if the research it replaces was already done, so you keep everything you could build. Things already built stay.
- Needs D'thorga Framework 0.61.0 or later. If this mod is removed, the first load logs a one-time error for each of its research projects, and the next save is clean.

## [0.9.0] - 2026-11-09 - Draft

From the owner's rule of 9 November 2026: anything that takes water or piping has its own pipes beneath it.

### Added

- With Dubs Bad Hygiene, the oxygen electrolyser and the safety shower have their own plumbing beneath them, so a pipe touching any side connects and a run passes through. Needs D'thorga Framework 0.57.0.

### Save compatibility

- Safe on an existing save, which converts by itself at the next load. Pipes already there are left alone. If this mod is removed later, what it laid stays as ordinary hidden pipe.

## [0.8.2] - 2026-11-09 - Draft

### Changed

- A second gassing is as serious as the first (owner's decision): gas met after 4 hours or more in clear air starts the delayed harm over. The lungs are harmed only for what the new exposure adds. Replaces the limit noted in 0.8.1.
- Once an escharotomy has released a limb, the eschar does not come back while that limb's burns stay deep (owner's decision). Replaces the limit noted in 0.8.1.

## [0.8.1] - 2026-11-09 - Draft

### Fixed

- An escharotomy was undone within seconds: the eschar grew straight back on a limb that was still burned. It now stays gone while the cuts are open, about four days.
- Plants in dense tox gas now wilt: the setting did nothing, because the scorch was marked as doing no harm.
- Oxygen machines no longer stop serving a patient they are helping: they judged the need with the oxygen already counted.
- A fluids kit is no longer hung a second time straight after the first: the game's own scatter on a tend's quality read as a poor kit.
- Switching off caustic gas or eschars removes what is already on a pawn, where it stayed for good or kept tightening.
- A bionic or other replaced eye no longer takes caustic eye injuries.
- A doctor told to rinse a patient or take one to a pressure chamber says why they cannot, when there is no station or free chamber.
- Loading a second game without closing RimWorld no longer keeps the previous game's maps and pawns in memory.

### Compatibility and limits

- A second gassing within 72 hours of the first does less than the first did: one dose runs on one clock. Left as it is for now.
- An eschar can form again on a limb still deeply burned once the escharotomy cuts have healed, about four days on.

### Changed

- Dates in this mod's records that were written a day ahead now read 8 November 2026. Text only; nothing in game changes.

## [0.8.0] - 2026-11-08 - Draft

The rest of the caustic gas, from the owner's answers of 8 November 2026. Design: docs/development/caustic-gas.md.

### Added

- A badly burned eye leaves a scarred cornea once it heals: sight through it stays dimmed for good, more after a worse burn (faint, clouded, dense). A replacement eye or a healer mech serum puts it right. Its own setting, on by default.
- Plants and crops in dense tox gas are scorched hour by hour and die if it lingers; corpses are left alone. Its own setting, on by default.
- Supplied oxygen now speeds the recovery of chemical lung injury, from smoke or caustic gas, by half as much again as tending alone. It already eased low breathing.
- Dev actions: heal caustic eye injuries of selected pawns now (to see the scarring), scorch plants in tox gas now.
- With Dubs Bad Hygiene: its showers and baths serve as safety showers (anyone with acid on the skin runs to the nearest and rinses, drawing the water from the plumbing), and taking a shower or a bath, a hot tub, a swim, or a wash at a water cell or a wash bucket washes acid and caustic residue off as a rinse does.
- Strip and rinse (setting, off by default, when the shower alone is enough): clothes worn in tox gas soak it up, are shown as contaminated, and keep burning the skin while worn. A gassed colonist goes to a shower, strips them (left forbidden) and rinses. They clear in about four days, or at once in Dubs Bad Hygiene's washing machine. New apparel policies and stockpiles leave contaminated clothes out.

### Dependencies

- Needs D'thorga Framework 0.21.0 or later.

### Save compatibility

- Safe to add. Eye injuries already healing remember their worst from now on, so one already past its worst before the update may leave no scar.
- Strip and rinse saves each garment's residue with it. Removing the mod drops that, with no error.

### Compatibility and limits

- The sauna does not wash.
- Apparel policies and stockpiles made before this version allow contaminated clothes until the filter is unticked, so stripped clothes are dropped forbidden.
- The washing machine clears residue through one Harmony prefix on its unloading, which never skips it.

## [0.7.1] - 2026-11-08 - Draft

No change in play on 1.7.

### Compatibility and limits

- RimWorld 1.7 only: the 1.6 build, its load folder and 1.6 in the About file are gone (owner, 8 November 2026: 1.6 is a dying version). Players on 1.6 keep the last version that had it.

## [0.7.0] - 2026-11-07 - Draft

The owner's answers of 7 November 2026 to every open question (docs/development/outstanding-work.md).

### Balance

- Emergency dosing: doctors give pain relief from 40% pain, where the game's severe label starts, instead of 60%. A patient in bed between 40% and 60% no longer goes without.
- Emergency dosing: a disease counts as winning the race when immunity would arrive within two days of the lethal mark, instead of one, so doctors give a disease-fighting drug sooner. A patient had been lost by under one point of immunity.

### Added

- Triage: each patient's triage tag shows as a small icon by their name on the map, coloured as in field triage: red immediate, yellow urgent, green delayed, white minor, black expectant. With Useful Marks active it is one of Useful Marks' marks, through its own way for other mods to add marks; without it, the icon sits just right of the name. The icon is a stand-in drawn in code.
- Triage: the choice of how far the doctors may go is also a small button on the health tab, beside the game's medicine setting, with the same menu as the button on the person.
- Triage, with More Injuries: its mechanite therapy for brain damage is found for the five conditions it treats. It uses glitterworld medicine, so a colonist set to any repair may have it queued.

- Burns: fires heat the cells around them in large rooms too, on top of the room's own temperature, with its own setting: nothing extra in a room of 30 cells or fewer, which the game already heats through, then the share the game's even spread misses (a quarter in a 40-cell room, nine tenths in a 300-cell hangar). Figures authored.
- Burns: people and animals not drafted sprint out of air near a fire that is hot enough to burn them, to the nearest cooler spot within 12 cells, reading moving away from the heat. Firefighters beating a fire stay at it, as does anyone ordered there. Uses the game's own burn threshold, 150 degrees over the top of a person's comfortable range, so clothing counts. Its own setting.
- Burns: an arm or leg whose open burns reach 60% of its health grows a constricting eschar that tightens over about half a day, with its own setting. An escharotomy on that limb releases it; its incisions heal in about four days. Left tight, the limb is starved: with More Injuries it can turn gangrenous through More Injuries' own handlers, otherwise it takes ischaemic damage until it is lost (about three days for a human leg). The eschar goes once the limb's burns heal below the mark. The 60% is a chosen figure; the rest is authored.
- Burns, with More Injuries: a bill to give fluids for burn shock with one of its saline bags, offered only during burn shock. It counts as tending the shock at the best quality while it lasts.
- Equipment: a ventilator, a bedside machine (200 W) that breathes for one patient whose breathing has failed, holding it up to a safe level (0.6, authored) but only through a breathing tube. The first piece of the second equipment set.
- Equipment: an intubation kit. A doctor with Medicine 4 or better uses it by themselves, as a quick job, on a patient whose airway is swelling shut or who lies at a working ventilator waiting for a tube (owner's choice: a doctor job). The tube takes the place of a swollen, burned airway, which goes, comes out after two days, and stops the patient talking meanwhile. A doctor without the skill is told why when you right-click.
- Burns: an acid burn leaves acid on the skin for about three hours, deepening the acid burns by 2 an hour at first (authored), unless it is rinsed off. Matched by a Def extension on the game's acid burn, so other mods' chemical burns can join. Its own setting.
- Equipment: a safety shower and eyewash, the second piece of the second set. Anyone who can walk runs to the nearest one by themselves and rinses for a quarter of an hour; doctors draw water there and rinse patients who can't walk. Rinsing stops the acid and the cool water eases burn pain for a few hours. Each rinse uses the ANSI Z358.1 figure, about 1,100 litres, or 23 for eyes alone, from Dubs Bad Hygiene's plumbing when it is active; without it water is assumed.
- Equipment: a carbon monoxide and smoke alarm, the third piece of the second set: a 5 W ceiling fixture that warns once, naming the room, when smoke or carbon monoxide passes its level, wakes anyone asleep in the room (owner's choice), and stays on until the gas falls to half its level. Separate from the hydrogen detector planned with the vents (owner's choice). Levels authored.
- Equipment, with Vanilla Gravship Expanded: an oxygen cylinder trolley, the fourth piece of the second set. Unlike the bedside stand it needs no bed: it serves one patient lying in any cell beside it, in a bed or on the floor, holds 40 canisters and is quick to pick up and set down, so it goes to a casualty (agent choice). For modders, any oxygen machine can do this with one comp setting.
- Equipment: a nebuliser, the fifth piece of the second set: a 60 W bedside machine that gives a bronchodilator mist (breathing up 0.15 to at most normal, authored) to one patient whose airways tightened after smoke, our acute smoke inhalation or Combat Extended's. It burns bronchodilator vials, a new drug-lab item, 4 from 1 neutroamine, about one per four hours of treatment. For modders, any bedside machine can treat conditions by a tag in XML.
- Equipment: an anaesthesia machine, the sixth piece: a 150 W bedside facility that adds 8% to surgery success in its bed through the game's own surgery factor (authored; the vitals monitor adds 5%).
- Equipment, with More Injuries: a needle decompression kit, the seventh piece. A doctor with Medicine 5 or better uses it by themselves on a collapsed lung under pressure, taking 0.5 off it (about a day), never clearing it, so the operation is still needed.
- Equipment: a steriliser, the last piece: an unpowered autoclave whose cleanliness counts toward its room's, lowering infection and helping surgery the game's way (cleanliness 4, about seven sterile tiles, authored).
- Burns: tox gas is a caustic gas. On top of the game's own stinging and toxic buildup, three doses (eyes, lungs, skin) grow in the gas and drive delayed harm: eye injury, a roll for an airway burn, chemical lung injury, the game's chemical burns on the skin, weakened immunity after a heavy dose, and irritable airways after severe lung injury (lasting, by chance, after critical). Slow-acting by default (harm from about 4 hours, over two or three days); a setting makes it fast-acting. Gas masks protect eyes and lungs, not skin; only a sealed suit protects everything; a safety shower washes the skin's dose off. A toggle per track. Every figure authored.
- Dosing: fussing. An awake patient in extreme pain (from 80%, the game's label) is tended 10% worse, falling to 25% worse at full pain (authored), through one Harmony postfix on the game's tend quality. Pain relief keeps patients below it; anyone asleep or anaesthetised doesn't fuss. Its own setting, on by default.
- Equipment: a fluids kit for burn shock, made at a drug lab. Doctors use it by themselves on burn shock with no fluids yet or poorer ones, as care of quality 0.9 (authored), through the same fluids care as More Injuries' saline bill, which counts as 1. More Injuries' saline is used when it is active, ours otherwise; both work.
- Equipment: placeholder art for every new piece of the second set and the fluids kit, drawn in code, with records.
- Equipment: the one-time letter about Vanilla Gravship Expanded names the new pieces, and calls the mod D'thorga Medical rather than its name before the merge.
- Equipment, with More Injuries: supplied oxygen helps its hypoxia heal, on top of its own healing: organ hypoxia by 4 a day, cerebral hypoxia by 2 (authored; the benefit to the brain is less certain), twice that in the hyperbaric chamber. Permanent damage never heals.

### Changed

- Burns: smoke-damaged lungs are now called chemical lung injury, and acid on the skin chemical on the skin, since caustic gas causes both. Names only; nothing in play changes.
- Burns, with More Injuries: its own fire inhalation setting decides again, rather than this mod removing that feature (owner's choice). With it on, this mod's smoke damage to the lungs stands down while a person is on fire, so the lungs are never damaged twice; the settings window shows which way it is set.
- The tracheotomy's surgery class now checks the operated part, so the escharotomy can tell an eschar on one limb from one on another. No change for the tracheotomy.
- Triage keeps queuing fracture repairs under save life or a limb, rather than leaving fractures to More Injuries' splints. No change in play: it is kept as it was.
- Emergency dosing: a masochist, or anyone else for whom pain is no hardship (the game's own pain mood is cancelled for them, as by a belief in idealised pain), no longer fetches their own painkillers. Doctors still treat them in bed. Read from the game's pain thought, not from the trait's name, so a modded trait that does the same counts too.

### Dependencies

- D'thorga Framework 0.8.0 or later, for the shared menu of a person's care choices, healing on oxygen and reading More Injuries' setting. Useful Marks is optional; with it, triage tags join its marks.

### Compatibility and limits

- People move away from heat through a patch to the game's constant behaviour for people and animals, next to its own fleeing from explosions and danger. A mod that rebuilt those leaves this out without an error. Mechanoids never move away, as heat does not burn them.
- Fire heat in rooms changes what heaters and coolers near a fire read for their own cell, as fire heat in the open already did.

## [0.6.0] - 2026-11-07 - Draft

Owner's decision (7 November 2026): fewer, broader mods before anything is published. D'thorga Burns and Smoke, Emergency Dosing, Triage, Medical Equipment and Medical Save Bridge become one mod, D'thorga Medical; the owner chose to include the save bridge, behind a question on load. The version continues above the highest of the five (Medical Equipment and Burns and Smoke, 0.5.0) with a middle-number step, because the question is new. Agent-authored text in this version: two refusal messages, for the owner's review.

### Added

- Loading a colony saved before More Injuries, or before another mod that adds body parts, asks first: Convert now, Not now, or Never for this save. It asks only when converting would change something. Escape goes back without loading. Saves marked never can be asked about again from the mod settings.
- The settings of the five old mods are read once, on the first start, so every choice carries over.
- An error in the log, at load, names any of the five old mods still switched on beside this one.

### Changed

- One mod, D'thorga Medical (package ID PhobosDthorga.Medical), with one settings window in sections, one load line per part and one button that removes every condition the mod adds.
- One display mode for every part, carried over from Medical Equipment's setting; the other four parts' display mode settings are gone.
- The save bridge's log lines start with D'thorga Medical: save bridge, and say HELD when the player chose not to convert.
- The one-time letter recommending Vanilla Gravship Expanded records that it was shown through the merged settings.
- The burns dev action that removed burn conditions now removes every condition this mod adds.

### Fixed

- No copy of D'thorga Framework's assembly ships in the Dubs Bad Hygiene folder any more. Medical Equipment's build had placed one there since 0.5.0; the shared build rules now stop every such copy.

### Dependencies

- Harmony, D'thorga Framework and Vanilla Expanded Framework, as Medical Equipment needed. The save bridge no longer needs a mod of its own.

### Save compatibility

- Every class, condition, building, item, job and saved key keeps its name, so a save made with the five mods loads with this one. Switch the five off when switching this on; the About file lists them as incompatible.
- Safe to add to a running colony. Before removing it, use the remove button in its settings, deconstruct the machines and burn unit beds, then save.

### Compatibility and limits

- as one mod. The parts' own in-game reports, from before the merge, are in their histories below.
- A load started by another mod without the load menu is not asked about, and converts as the save bridge always did.
- The Workshop preview keeps the background of Medical Equipment, with the new name added by script.

## D'thorga Medical Equipment history

### [0.5.0] - 2026-11-07 - Draft

The owner's choice (7 November 2026): with Dubs Bad Hygiene, the electrolyser needs real water.

#### Added

- With Dubs Bad Hygiene active, the oxygen electrolyser draws its water from the plumbing (a pipe under it or against its side),
  about half a litre an in-game hour. Without water it stops making oxygen, drops to its idle power draw and says why: no pipe, or
  the water towers are empty. Without Dubs Bad Hygiene, or in its lite mode, water stays assumed as before.

#### Balance

- Half a litre an hour is our arithmetic from the reaction: one canister of oxygen an hour is about 0.43 kg of oxygen, which takes
  about 0.48 kg of water to split. Water quality is ignored (a real electrolyser needs pure water; a simplification).

#### Dependencies

- D'thorga Framework 0.5.0 or later, for its shared plumbing reader. The water part loads only while Dubs Bad Hygiene is active.

### [0.4.3] - 2026-11-07 - Draft

No change in play.

#### Changed

- The breathing devices and the chamber transfer use D'thorga Framework's shared check of who counts as a patient, instead of their
  own.

#### Dependencies

- D'thorga Framework 0.4.2 or later.

### [0.4.2] - 2026-11-07 - Draft

A fix from the owner's game.

#### Fixed

- Right-clicking a vehicle with a doctor selected offered a line saying the doctor couldn't use a breathing device on it because
  it was "breathing well enough" (seen on a tank on 0.4.1). Vehicles are a kind of pawn to
  the game. The line is now shown only for a real patient, lying down, and only when the reason is worth knowing: the airway is
  shut, no device is within reach, or the patient is already on oxygen. A healthy colonist gets no line either.

### [0.4.1] - 2026-11-07 - Draft


#### Fixed

- The hyperbaric chamber tells other mods why its patient can't be operated on, through D'thorga Framework's new surgery check, so
  D'thorga Triage can hold the operation and say why instead of reporting it queued (once Triage reads it).

#### Dependencies

- D'thorga Framework 0.4.0 or later.

### [0.4.0] - 2026-11-07 - Draft

The owner's answers of 7 November 2026 for the pieces added in 0.3.0. Harmony comes into this mod, for three small postfixes.

#### Added

- Doctors carry a downed patient who needs oxygen to a free, ready hyperbaric chamber instead of the nearest bed. With none free,
  the game's own rescue goes on as before. Patients already in a bed stay where they are.
- A one-time letter, the first time a colony starts or loads without Vanilla Gravship Expanded, says which five pieces need it and
  what works without it. It is shown once per install. The settings window says the same.

#### Changed

- No operation is done on a patient lying in a hyperbaric chamber; the bill waits, and the chamber says which patient to move.
- A liquid oxygen store without power takes in no more oxygen. It still gives out what it holds, boils off as before, and says so.
- The Workshop preview's lettering has a thin dark edge, so it reads on light backgrounds too.

#### Dependencies

- Harmony, for the three postfixes: the pipe network's storage check is not overridable, a medical bill's readiness has no
  extension point, and the letter needs the game's start-up step without saving anything in the game.

#### Save compatibility

- Safe on a save from 0.3.0: nothing new is saved in the game. The letter's "shown" flag is in the mod settings.

#### Compatibility and limits

- With D'thorga Triage, a patient lying in a chamber may still have an operation queued, and Triage still says it is queued while
  no doctor starts it; the chamber's inspect line says to move them. Fixed in 0.4.1 with the Framework's shared check.

### [0.3.0] - 2026-11-07 - Draft

The rest of the oxygen kit and the field kit the owner asked for (7 November 2026): a pressure chamber, two devices doctors use by
themselves, a burn dressing, and an electrolyser and a liquid store to make and keep oxygen.

#### Added

- Hyperbaric chamber: a bed for one patient, 1 by 3, that runs on oxygen canisters or an oxygen pipe. A patient who needs oxygen
  gets it under pressure: breathing eased and carbon monoxide cleared with a half-life of about 22 minutes, against about 75 on a mask.
- Field oxygen kit: a small cylinder, regulator and mask made from an oxygen canister. Doctors fit it by themselves to a patient
  lying down who needs oxygen and isn't on it; it lasts about an hour and is used up.
- Manual resuscitator: a bag and mask that doctors pump by themselves for a patient lying down whose breathing is under half. It
  holds breathing up while they pump, for up to an hour at a time, and is kept. It can't help an airway that is shut, and says so.
- Silver burn dressing: a medicine made at a drug lab from cloth, silver and neutroamine, between herbal and industrial medicine.
  Doctors use it for any tend; a better tend lowers infection through the game's own rule.
- Oxygen electrolyser: splits water into oxygen and hydrogen on 3000 W and puts one canister's worth of oxygen an hour into an
  oxygen pipe. Water is assumed. Meant for vacuum and thin air, where the oxygen harvester can't run.
- Liquid oxygen store: holds 2000 units of oxygen on an oxygen pipe, four times a gas tank of the same size. Without power for its
  cooler about 2% boils off each day. A badly damaged store bursts into a fireball. It can be drained into canisters like a tank.
- Doctors right-clicking a patient are told why no device is used: the airway is shut, none is within reach, the patient is already
  on oxygen, or breathes well enough.

#### Changed

- An oxygen machine that is itself a bed serves whoever lies in it, and a machine can give its own, stronger treatment condition.
- The oxygen conditions now check the patient's breathing by themselves, so the kit and the hand pump never lower breathing that is
  already above normal, as the machines never did.
- The oxygen tooltip works out how many times faster carbon monoxide clears from each treatment's own half-life, instead of a fixed
  four times.
- The hyperbaric chamber is 1 by 3, not the 2 by 3 first proposed: a bed holds as many patients as it is wide.

#### Balance

- All new costs, power draws, work, the 6 canisters an hour in the chamber, the boil-off and the breathing figures are authored. The
  electrolyser's 3000 W follows real electrolysis (about 3 to 3.6 kW for one patient's oxygen, our arithmetic from a published
  range), which is far hungrier than Vanilla Gravship Expanded's harvester by that mod's own balance. The half-lives are sourced.

#### Dependencies

- The chamber, the field kit, the electrolyser and the store need Vanilla Gravship Expanded, like the bedside stand, and load only
  with it. They join its oxygen network instead of a second network of our own.
- References Vanilla Expanded Framework's PipeSystem assembly from the installed mod, for the store's boil-off; nothing of it is
  copied.

#### Save compatibility

- Safe to add to a running colony. The new treatment conditions live with the core Defs, so a save still loads cleanly if Vanilla
  Gravship Expanded is taken out while a patient has one; each lapses within the hour. Its buildings and kits would be dropped.

#### Compatibility and limits

- Art: the store and the three items are generated art (references only, no private model). The electrolyser and the chamber
  are scripted placeholders until generated art replaces them, and the store's frost is not drawn yet.
- A chamber does not stop surgery on its patient, and patients are not sent to it in preference to other medical beds.

### [0.2.3] - 2026-11-07 - Draft

The owner's art picks, and the README brought up to date. No change in play.

#### Changed

- The oxygen concentrator has generated art in place of its hand-drawn placeholder, redrawn from that placeholder's layout (the owner's
  pick, 7 November 2026). No private model was used for it: only the placeholder and the game's vitals monitor as references.
- The bedside oxygen stand has new generated art, a slim pole with a flowmeter and a coil of tubing (the owner's pick, 7 November
  2026). No private model either: the game's vitals monitor and oxygen pump were its references.
- The mod has a Workshop preview picture: a generated hospital ward, with the name added by script.
- Both textures are now 128 px (the concentrator was 64), for detail when zoomed in. Each passed the near-copy check; the record beside each
  texture says how it was made.

#### Fixed

- The uninstall button's description now names the burn unit beds as well as the machines. README brought up to date: the burn
  unit bed in the opening line, Framework 0.3.0 or later, the bed report, the burn-care extension for modders.

### [0.2.2] - 2026-11-06 - Draft

No change in play.

#### Changed

- The lapsing treatment condition and the "who was treated, who was left alone" pass now live in D'thorga Framework's health
  layer, shared with D'thorga Triage. The time a treatment lingers after the machine's last pass (600 ticks, unchanged) moved
  from this mod's rules Def onto the condition's comp in the hediff Defs.

#### Dependencies

- D'thorga Framework 0.3.0 or later.

#### Save compatibility

- The treatment comp keeps its saved key, and the game saves no class name for a condition's comps, so saves made on 0.2.1 load
  unchanged (read from the code).

### [0.2.1] - 2026-11-06 - Draft

Fixes after the owner's first test of the burn unit bed: what the machines say, and oxygen that cut above-normal breathing.

#### Fixed

- An oxygen machine with a patient who breathes well enough now names them and says why it gives them nothing, instead of waiting in
  silence. Oxygen still goes only to a patient with weak breathing, or with smoke, fumes or carbon monoxide in the lungs.
- A burn unit bed now names an occupant with no open burns, and says it gives them no air-cell care.
- Oxygen no longer lowers a patient whose breathing is above normal, such as a pawn with bionic lungs treated for carbon monoxide. Its
  ceiling at normal used to cut them down to it; now oxygen raises only breathing below normal, and leaves the rest alone.

#### Save compatibility

- An oxygen condition saved by an earlier version is replaced with the new kind on the machine's next pass. Nothing else changes.

#### Compatibility and limits

- In game on 0.2.0, the burn unit bed looks right and gives a burned patient air-cell care. A report that oxygen did not start was a patient breathing at full strength, so the machine was right to hold back; it now says so.

### [0.2.0] - 2026-11-05 - Draft

A burn unit bed, the owner's go after their Burns and Smoke results.

#### Added

- Burn unit bed: a hospital bed with an air-cell mattress and a blower. While it has power, a patient with an open burn gets the on air
  cells condition: wounds heal 25% faster and pain falls by 15%. It works by itself and lapses soon after the patient leaves or the power
  stops. Its better tend quality lowers infection through the game's own rule, powered or not.
- Burns from the game's four kinds and Combat Extended's incendiary burn count. Other mods can mark their own in XML.
- The art is AI-generated, by a model trained in private on 60 of the game's sprites; the record beside it has the
  details. North and east are the south view turned, as it is drawn from directly above.

#### Changed

- The uninstall button now removes every treatment condition, and its wording says so.

#### Fixed

- The load line said 0.1.0 in version 0.1.1. It now matches.

#### Balance

- All the bed's figures are authored: healing, pain, tend quality, comfort, power and cost. None has a clinical source.

#### Compatibility and limits

- The healing speeds all of the patient's wounds, not only the burns.

#### Save compatibility

- Safe to add to a running colony. Before removing the mod, deconstruct the beds as well as the machines.

### [0.1.1] - 2026-11-05 - Draft

New art for the bedside oxygen stand, picked by the owner. The owner reports that a patient's breathing improves on the oxygen concentrator (tested on 0.1.0).

#### Changed

- The bedside oxygen stand has generated art in place of its placeholder. It is AI-generated, by a model trained in private on 60 of the
  game's sprites; Ludeon's EULA does not settle whether that is allowed. The record beside the texture has the
  details. The sprite passed the near-copy check. The oxygen concentrator keeps its hand-drawn placeholder.

#### Save compatibility

- Art only. Safe in a running colony.

### [0.1.0] - 2026-11-05 - Draft

The first pieces of the owner's medical equipment idea: oxygen at the bedside. Labels, descriptions and the
placeholder art are agent-authored and held for the owner's review.

#### Added

- Oxygen concentrator: a one-tile bedside facility that needs only power, for up to two patients.
- Bedside oxygen stand, only while Vanilla Gravship Expanded is active: burns its oxygen canisters, and fills from its oxygen pipes
  through Vanilla Expanded Framework's own linking. One canister per patient per in-game hour.
- Both link to any bed that accepts a vitals monitor, found by that and not by name, and are built against the bed in the same way.
- Treatment is automatic (owner's choice): a patient in a linked bed with a condition oxygen helps, or with breathing under 80%, gets
  the on oxygen condition with no job. The worst breathing is served first. It lapses soon after the supply stops.
- On oxygen raises breathing by 20 points up to normal. With D'thorga Burns and Smoke, carbon monoxide's half-life falls to 75 minutes.
- Each machine's inspect text says what it is doing or waiting for. Machines have the game's power switch.
- Settings: the display mode and an uninstall button. A dev action logs a pawn's oxygen need.

#### Balance

- Power, cost, work, the patient limit, the canister rate and the breathing figures are authored. The 75 minutes is sourced.

#### Dependencies

- D'thorga Framework 0.2.0 or later and Vanilla Expanded Framework (required; the latter is the owner's choice, for the pipes
  this mod will need, though this version uses its linking only through Vanilla Gravship Expanded). Burns and Smoke 0.4.0, Vanilla
  Gravship Expanded, Combat Extended and More Injuries are optional and used when present.

#### Save compatibility

- Safe to add mid-game. To remove: deconstruct the machines, press the settings button, save, then switch the mod off.

#### Compatibility and limits

- Oxygen does not repair lungs, does not treat More Injuries' hypoxia directly beyond easing breathing, and cannot help a closed airway.
- A patient on oxygen in a room full of carbon monoxide still breathes it in, a simplification. Move them.
- The art is a scripted placeholder with one view. Only beds are served: no field use yet.
- Game-free rules pass their unit tests and it builds for 1.7 and 1.6.

## D'thorga Burns and Smoke history

### [Unreleased at the merge] - Draft

Not yet in a version of its own; carried into D'thorga Medical 0.6.0.

#### Added

- A Workshop preview picture: a generated background, with the name added by script. No change in play. It is a stand-in for a better one.

#### Compatibility and limits

- Correction to 0.5.0: the fire heat's map component is saved by name, so removing the mod prints one harmless line per map on
  the next load. The README now says so, names the Framework versions it needs, and how the other medical mods work beside it.
- In game (on 0.4.2, before 0.5.0): burn numbers, how conditions progress, and the More Injuries and Organ Failure tie-ins work.
  Faster carbon monoxide clearing on oxygen is an inference, not an observation. The tracheotomy is unproven.

### [0.5.0] - 2026-11-06 - Draft

The owner's observation of 6 November 2026: fires in the open were never hot, the air beside a blaze read as the weather.

#### Added

- Fire heat in the open. The game gives a fire's heat to its room and throws it away outdoors; now each fire in the open heats the
  cells around it, hottest at the flame and fading within five cells, and the game's own heatstroke, hot-air burns, hot thoughts, plant
  growth, food spoiling and the Alt cell inspector respond to it. A full-size fire adds about 600 degrees at its own cell, 150 one
  cell away, 67 at two, 24 at four; smaller fires less; several fires add up to a cap of 900. The peak is authored and approximate,
  from the 600 to 1000 degree range of wood flames; the falloff, radius and cap are authored. Setting: Fires heat the air around
  them in the open, on by default.
- Dev action: Burns: log fire heat at the mouse cell.

#### Dependencies

- Harmony, loaded before this mod. It carries the one patch, a postfix on the game's cell-temperature lookup; every other mod's
  answer comes first and ours is added to it.

#### Compatibility and limits

- Rooms keep the game's own heating; the zones apply only to cells whose air is the outdoor air. Fires spread exactly as before;
  the zones never start a fire.
- With Atmosphere Overhaul or Celsius active the fire heat stands down by itself, so heat is never counted twice; the load line
  says so. The list of such mods lives in the rules Def for others to add to.
- Vanilla Temperature Expanded, Dubs Central Heating, Dubs Bad Hygiene and Combat Extended were read and leave the outdoor
  answer of that lookup alone; VTE's own proximity heat adds on top where its heaters stand.
- The zones are rebuilt every 150 ticks, the game's own fire cadence, so a cell can stay hot for up to two and a half seconds after
  its fire goes out.
- Combat Extended's loose fire and the game's own fire are the same Thing, so both count.

#### Save compatibility

- Nothing saved. Safe to add to a running colony; removing the mod leaves nothing behind from this feature.

### [0.4.2] - 2026-11-05 - Draft

No change in play.

#### Changed

- Tooltips now read their figures from the Defs: the shock threshold, the score marks and treatment terms in Engineer mode, the carbon
  monoxide half-lives and the lung recovery rates. Tuning those in XML now changes the text too.
- Messages use named placeholders, so translators can see what each one means.
- Moved into the rules Def, at the same values: burn shock's starting and leaving severities, and the airway burn's chance at the
  reference damage and its lightest peak.

#### Save compatibility

- Nothing saved changes.

### [0.4.1] - 2026-11-05 - Draft

The owner's rule of 5 November 2026: text a player reads in game stays in the game world. Wording agreed with the owner.

#### Changed

- Combat Extended's smoke inhalation now says in its tooltip what follows from it: scarred lungs, and carbon monoxide from fires in
  closed rooms. Each sentence shows only while its effect is switched on. Combat Extended's own description is untouched.
- Our own acute condition is now labelled acute smoke inhalation, so two conditions never share a name when both are switched on.
- The smoke-damaged lungs tooltip opens with what caused them, in Operator and Engineer modes.

#### Fixed

- The carbon monoxide tooltip named the mod's internals as its source. That line now appears only in the log.

#### Save compatibility

- Text only, plus a tooltip comp that saves nothing. Safe to add and remove as before.

### [0.4.0] - 2026-11-05 - Draft

#### Added

- Supplied oxygen clears carbon monoxide faster: a half-life of about 75 minutes against about 320 on room air, from any mod's
  treatment that the framework reports (D'thorga Medical Equipment's first). Carbon monoxide, smoke-damaged lungs, pneumonia and
  smoke inhalation now count as conditions oxygen helps.

#### Dependencies

- D'thorga Framework 0.2.0 or later.

#### Changed

- The description now carries the disclaimer in the wording Ludeon's EULA requires. It said only that the mod is not official and not endorsed. No behaviour change.

### [0.3.0] - 2026-11-04 - Draft

Two owner decisions of 4 November 2026, after the first results from play.

#### Added

- Burn area by kind. A burn's severity is its depth, as before (pain, healing, losing the part); its area now comes from the
  kind of burn, so fire and an armour-piercing incendiary round come out differently (owner's choice). Fire, chemical and
  acid burns cover a whole part at 12 points of damage; an electrical burn or Combat Extended's incendiary and laser burn is
  deep but covers at most a third of a part, 40 points for the whole. Other mods set both numbers in the same extension.
- Fluids by medicine. Tending the shock lowers its target in proportion to the tend quality the game records, so the medicine
  used matters: with burns tended and bed rest, industrial medicine holds the worst scores at the shock stage, out of the
  death clocks, and glitterworld medicine brings them to compensated; herbal or none leaves them life-threatening (owner's
  choice: playable without a burn ward). Fluids wear off after 12 hours as before.

#### Changed

- The modder extension's single weight is replaced by areaPerDamage and maxArea. No saves hold it.
- Tended burns and bed rest now take 20% and 15% off the untreated target instead of 60% and 30%; fluids take up to 45.5%.
- The Engineer tooltip shows the fluids quality; the Plain tooltip says better medicine helps more.

#### Balance

- Ten seconds on fire (four hits) is about a fifth of the body burned: serious, and over the shock threshold. A brief catch
  on one arm is under 2% and shows nothing. Burns from fire now count about three times what they did in 0.2.1, because area
  is no longer read against the part's full health. All authored.

#### Compatibility and limits

- Game-free rules pass 19 unit tests.

### [0.2.1] - 2026-11-04 - Draft

#### Fixed

- Old burn scars counted as burned skin. With the 0.2.0 skin shares a scar on the torso or a leg could hold a healed pawn in
  burn shock for life. Scars no longer count, and a pawn with only scars or healed stumps is no longer recomputed.
- Corrected the 0.2.0 entry, the README and the design record, which said burn amputations do not bleed. They do: the game
  bleeds any fresh lost part until it is tended or 1.5 days old, whatever destroyed it. No behaviour changes with this.

#### Compatibility and limits

- A stump 1.5 days old counts as tended even if nobody tended it, because the game cannot tell the two apart once it stops
  being fresh. A labelled simplification.
- Game-free rules pass 18 unit tests; the scar check lives in the game-facing service and has no unit test.

### [0.2.0] - 2026-11-04 - Draft

The owner's first look at 0.1.0 in game (an incendiary raid on 7 September 5512: pawns with limbs, a jaw and a head burned
off, burns on head, neck, torso and shoulders) found every one of them at "burns (minor)" or with no burns condition at all,
and never in burn shock. The mod ran without errors; it was counting almost nothing.

#### Fixed

- Skin shares: the mod subtracted child parts from a game figure that already leaves them out, so the torso, neck, head and
  both shoulders counted as zero skin and only arms, legs and feet ever added up. Shares now come from the including-children
  coverage and sum to 1 (torso 0.405, each leg 0.126, each arm 0.080, head 0.028), as the design record intended.
- Parts burned off counted for nothing, and the burns on them vanished with them, so the worst-burned pawns showed the least.
  A part burned off now counts as its whole skin burned while the stump is fresh.
- The load line threw at startup through the framework (D'thorga Framework 0.1.1 fixes it).
- The burns condition said burn shock starts past a fifth of the body; the rule is 15%. The wording now says about a sixth.

#### Changed

- Burn shock always shows its compensated stage once 15% of the body is burned, even for a young pawn whose Baux score is
  below the no-death mark, so the fluids job is visible; the death clocks are still Baux-driven.

#### Balance

- A tended stump fades out of the burned fraction over 15 days (authored).

#### Dependencies

- D'thorga Framework 0.1.1 or later.

#### Compatibility and limits

- Burn amputations bleed by the game's own rule until tended or 1.5 days old. Dead pawns are not recomputed; a corpse keeps
  the condition it died with.
- Game-free rules pass 18 unit tests.

### [0.1.0] - 2026-11-04 - Draft

The owner's request after an incendiary raid showed burns and smoke doing almost nothing beside More Injuries' wounds. Every condition's labels and descriptions are agent-authored and held for the owner's review.

#### Added

- Burned body fraction: every burn on the skin, weighted by the part's share of the skin from the game's body coverage,
  recomputed every 300 ticks. Stages bring pain, cold sensitivity, hunger, rest loss and strain on the heart.
- Burn shock from 15% burned, heading for a target set by the revised Baux score (age plus percent burned plus 17 with an
  inhalation injury), lowered by tended burns and bed rest; tendable, so tending it stands in for fluids. Death clocks at the
  severe and terminal stages.
- Airway burns after burning or burns to the head and neck: swelling rises to a peak at 8 hours, holds to 24 and resolves by
  48; the top stage stops breathing. A tracheotomy surgery removes it and leaves a tracheostomy for five days.
- Smoke read from D'thorga Framework (Combat Extended's own inhalation while its smoke runs, otherwise the game's smoke):
  lasting lung damage that invites pneumonia, and an acute smoke condition when Combat Extended's is not running.
- Carbon monoxide from the framework's room gas, which fires make in closed rooms; it clears with a half-life of 5.3 hours
  under a roof and 3 in the open, and ignores filter masks. Without the framework's gas it is inferred from smoke in an
  enclosed space.
- Settings: a toggle per condition, the display mode, the Combat Extended acute-smoke option, and an uninstall button.
- Dev actions: log a pawn's burn load and shock readout, start an airway burn, remove every condition.

#### Dependencies

- D'thorga Framework 0.1.0 (required). More Injuries, More Injuries: Organ Failure and Combat Extended optional.
- Built twice: against the 1.7.4998 reference on .NET 10, which leads, and against the 1.6 reference; the game loads its own
  version's folder (1.7/Assemblies or 1.6/Assemblies).

#### Save compatibility

- Safe to add mid-game: the conditions are derived from the burns a pawn already has. To remove, press the settings button,
  save, then switch the mod off.

#### Compatibility and limits

- With More Injuries: its fire-inhalation worker is removed from its worker list (owner's choice), carbon monoxide and a
  closing airway feed its hypoxia and brain damage through its own XML handlers, and the tracheotomy waits for Emergency
  Medicine. With Organ Failure, a closed airway runs into its respiratory-failure chain instead of killing outright.
- Humanlike pawns only in this version. Combat Extended's burn from incendiary ammunition counts as a burn.
- Game-free rules pass 14 unit tests.

## D'thorga Emergency Dosing history

### [Unreleased at the merge] - Draft

Not yet in a version of its own; carried into D'thorga Medical 0.6.0.

#### Added

- A Workshop preview picture: a generated background, with the name added by script. No change in play.

#### Compatibility and limits

- README brought up to date: Framework 0.3.0 or later, slaves are dosed too, the setting's current name,
  and how it works beside D'thorga Triage.
- Doctors' dosing worked in game on 0.3.0, in one case with penicillin and ketamine.
- A drug that gives its condition through its own mod's custom ingestion code is not read by the index. Vanilla Races Expanded's antibiotics are one, so doctors do not give them
  on their own.

### [0.3.1] - 2026-11-06 - Draft

No change in play.

#### Changed

- Who counts as the player's patient, the care-level test, the severity-rate sum and the danger reader now come from D'thorga
  Framework's health layer, which D'thorga Triage shares; the patient cache is the framework's. Same answers as before.

#### Dependencies

- D'thorga Framework 0.3.0 or later.

### [0.3.0] - 2026-11-05 - Draft

Two additions the owner approved on 5 November 2026. New text is agent-authored and held for the owner's review.

#### Added

- Doctors give drugs that help fight disease: a patient down or in bed with a disease that can kill them, when it is winning the race against their immunity, gets a medical drug
  that adds at least 10% to immunity gain speed. Drugs are found by their effects, as painkillers are. The race is read from the game's own severity and immunity rates, and a
  patient already winning gets nothing, so stock lasts. Only doctors give these. A setting switches it off.
- A bleeding hold: a patient bleeding at 30% a day or more waits for a painkiller until that is under control, because some painkillers raise bleeding in ways this mod cannot
  see. A sedative in extreme pain and a drug for fighting disease do not wait. It applies to self-medication too.
- A refusal message for the hold, and a dev action listing the drugs for fighting disease.

#### Changed

- The doctor's job now reads giving medication rather than pain relief, in the work giver, the job report and the main setting.

#### Balance

- The 30% hold, the 10% least gain and the one day of margin in the race are authored, all in the rules Def.

#### Compatibility and limits

- Medical drugs only: no teas or other drinks, and nothing that gives a disease, such as Biological Warfare's malaria pills. Drugs that prevent a disease, such as vaccines and
  penoxycyline, are not included: those are for the healthy, and penoxycyline can already be scheduled in a drug policy.
- Real antibiotics kill bacteria and do nothing for a virus. The game's immunity stat is a stand-in, so these drugs help against any disease, which is a gameplay simplification.
- Effects a mod applies through other means, such as stats by severity, are not read.
- Game-free rules pass 23 unit tests. The reading of a patient's disease and rates is game-facing and has no unit test.

### [0.2.0] - 2026-11-05 - Draft

The owner's idea: someone above a pain threshold would seek out a painkiller on their own. Settings text is
agent-authored and held for the owner's review.

#### Added

- Self-medication: an adult colonist who is up and about at 40% pain or more goes and takes the best painkiller their drug policy allows, for
  joy or on a schedule, through the game's own ingest job. Medical drugs come before recreational ones. The doctors' safety rules apply,
  with a higher floor so a dose cannot drop a pawn on their feet (consciousness and breathing stay at 40% or more), and any painkiller still
  working blocks the next.
- Chemical interest and fascination lower the threshold to 30% and 20% and ignore the policy, as they do for joy in the game. Teetotalers and
  children never self-medicate, and sedatives are never taken by choice.
- A setting to switch it off, on by default, and a setting to let guests do the same, off by default, for mods such as Hospitality. The game gives
  guests no drug policy, so they take medical painkillers only.
- A dev action that logs what a selected pawn would take and why.

#### Balance

- The 40% pain mark, the two trait offsets and the 40% capacity floor are authored figures.

#### Compatibility and limits

- A pawn in bed or under medical rest, which includes anyone with a tended wound still healing, is left to the doctors, who step in from 60%.
- Addiction and overdose follow from the drug taken, by design. Check drug policies before enabling this on an existing colony.
- Uses a think-tree hook, no Harmony. Nothing is saved.
- Game-free rules pass 17 unit tests. The eligibility checks and the item search are game-facing and have no unit test.

### [0.1.3] - 2026-11-05 - Draft

No change in play.

#### Changed

- Refusal messages use a named placeholder for the drug, so translators can see what it means.
- The share of the bleed weight that counts while a patient is not bleeding moved into the rules Def, at the same value.

### [0.1.2] - 2026-11-05 - Draft

#### Changed

- Two refusal messages spoke of settings rather than the world, so text a player reads in game now stays in the game world. No behaviour change.
- The description now carries the disclaimer in the wording Ludeon's EULA requires. It said only that the mod is not official and not endorsed. No behaviour change.

### [0.1.1] - 2026-11-05 - Draft

Found by reading the load line 0.1.0 printed in the owner's game, then auditing the mod against the game's code. New refusal messages are agent-authored and held for the owner's review.

#### Fixed

- Epinephrine would have been given for pain: its small relief was enough to index it, and doctors carry it for cardiac arrest.
  A drug must now take away at least 30% of the pain and score above zero to count at all, read from its effects, so relief as a
  side effect no longer qualifies. On a large mod list the index falls from 40 items.
- Recreational drugs outranked medical ones once their setting was on: go-juice and heroin score higher than morphine because
  they cost no consciousness. They are now a last resort, after medical painkillers and sedatives.
- Two different painkillers could stack, because only the item's own last dose was checked. A medical painkiller still working
  now blocks every other painkiller. A sedative may still follow in extreme pain.
- The load line listed recreational drugs as if they might be given. It now names medical and recreational relief apart and
  says the second is never given while the setting is off.
- The right-click gave no reason when the care setting or a mental state blocked a patient, and offered nothing at all when the
  cached patient list was empty or up to 250 ticks old. It now checks directly and names the reason, for patients in need only.
- A doctor with no working hands could take the job; it now needs Manipulation, as tending and feeding do. Babies are no longer
  dosed. An ingestible that is not a drug was always refused by the game's drug check; it is now simply taken.
- Path searches ran for every indexed item on every check. The rules now run first and reach is tested only for an item the rules
  allow.
- Wording: 60% is not the game's severe band, which starts at 40%; and 80% is described as extreme pain.

#### Compatibility and limits

- Game-free rules pass 12 unit tests; the stacking check, the right-click reasons and the reach order live in game-facing code
  and have no unit test.

### [0.1.0] - 2026-11-05 - Draft

The owner's request after finding that no doctor ever gives a painkiller or sedative on their own, Search and Rescue or not.
Settings text and refusal messages are agent-authored and held for the owner's review.

#### Added

- Doctor work "give pain relief": a resting patient (down or in bed) in severe pain gets the painkiller with the strongest
  relief net of side effects, from the doctor's inventory first, then the nearest stack; past the pain-shock band a sedative
  when nothing lighter can be given. The patient takes it through the game's own toils, so the item's effects apply exactly
  as its mod wrote them.
- An index of every pain-relieving ingestible, built from the Defs at startup (owner's rule: effects, not names): pain,
  consciousness, breathing and bleeding from the outcome condition's stage at the dose, addictiveness and category from the
  drug comp. Any mod's drugs qualify; a mod can opt an item out with PhobosDosingExtension.
- Safety: no second dose while the first still works, none during an overdose, none that reaches a dangerous stage of its
  own condition, none whose offsets leave consciousness or breathing under 15%, none to a patient under "no medicine",
  recreational drugs only by setting, and the game's own willingness check (teetotalers, precepts) unless overridden for
  medical drugs.
- Settings: on or off, the minimum medical care level, recreational drugs for pain, drugs for patients who refuse them, the
  display mode. Two dev actions: log the index, log the decision for selected pawns.
- Every refusal says why, in the right-click menu.

#### Dependencies

- D'thorga Framework 0.1.1 or later (required). No other mod. Built twice: against the 1.7.4998 reference on .NET 10, which
  leads, and against the 1.6 reference.

#### Save compatibility

- Nothing is saved. Safe to add or remove at any time.

#### Compatibility and limits

- Effects a mod applies from its own code rather than its XML are invisible: the bleed increase of More Injuries' morphine (a
  linked condition) is not seen.
- A pawn up and working in pain is not dosed. Mechs do not dose. Search and Rescue's and More Injuries' doctors are not
  interrupted: a reserved patient is skipped.
- Game-free rules pass unit tests.

## D'thorga Triage history

### [0.2.0] - 2026-11-07 - Draft

Operations wait while something holds the patient from surgery.

#### Added

- A patient that another mod says can't be operated on for now (D'thorga Medical Equipment 0.4.1's hyperbaric chamber is the
  first) is held: nothing new is queued for them, a bill already there stays, and doctors taking the worst case first skip them.
  Their inspect line and one message per condition say the operation must wait and why, in the words of whatever holds them,
  such as moving them to a bed. A held patient is tagged by their clock, never expectant (agent choice, 7 November 2026).
- A Workshop preview picture: a generated background, with the name added by script. No change in play.

#### Dependencies

- D'thorga Framework 0.4.0 or later, for its surgery holds.

#### Compatibility and limits

- Closes the limit D'thorga Medical Equipment 0.4.0 recorded: Triage queued an operation for a patient in the chamber and said it
  was queued while no doctor could start it. The game's own operate giver may still look at a held patient; Medical Equipment's
  rule refuses the job.

### [0.1.2] - 2026-11-07 - Draft

The care-choice button gets its own icon.

#### Changed

- The "Doctors may operate" button on a patient shows a scalpel across a red cross, in place of the game's industrial medicine
  icon (generated art; it passed the near-copy check). If the texture is ever missing, the button falls back to the medicine icon, never the red error cross.

#### Dependencies

- D'thorga Framework 0.3.1 or later, unchanged: the icon goes through its existing icon setting.

### [0.1.1] - 2026-11-06 - Draft

Fixes found in a documentation review the same day, before any play.

#### Fixed

- A dying patient whose condition no operation removes (carbon monoxide poisoning, burn shock, a widespread burn) was tagged
  expectant, and a message said nobody could operate. Such a condition is now tagged by its clock like any other, nothing is
  queued and no message is sent: oxygen, tending and time are its treatment, not a bill.
- "For any repair" did the same as "to save life or a limb". It now also queues an operation for a condition that neither kills
  nor cripples, when one removes it.
- Drug addictions and gene-driven chemical dependencies are left out entirely: never operated on, tagged or named in a message
  (owner, 6 November 2026, after first-start messages about psychite dependency on 0.1.0). Found by what the game says the
  condition is, an addiction or a chemical dependency, never by name; a rules Def flag turns it off.
- The rules Def's urgentHours was never read. It is now the score's time scale: within a tag, a patient with that many hours
  left gets half the urgency of one with none (24 hours, as before).

#### Save compatibility

- Nothing saved changes. The map component the mod adds is saved by name, so removing the mod prints one harmless line per map
  on the next load, besides the one about its game component; 0.1.0's notes said only the latter.

### [0.1.0] - 2026-11-06 - Draft

The owner's ask of 6 November 2026: doctors should take over life-saving surgery on their own when given the agency, with
settings, and a triage score should decide which bills are done first.

#### Added

- Doctors queue the operation a killing condition needs, by what the condition does and what each recipe removes, never by
  name: the operation most likely to succeed among those the colony can do, with a skilled doctor free, the ingredients in
  stock, the care level allowing the medicine, and a chance of death on the table within the setting. Bills the doctors queue
  are withdrawn once the condition is gone; the player's bills are never touched.
- A button on each colonist, slave, prisoner and guest: how far the doctors may go without orders (never, to save life, to save
  life or a limb, for any repair). Defaults by group in the settings: life-saving for colonists, slaves and prisoners, never for
  guests.
- Triage tags (immediate, urgent, delayed, minor, expectant) on the inspect line, from how soon each condition kills and how
  far the vital functions have fallen, and a copy of the game's operate work giver that takes the worst case first.
- Messages when an operation is queued and, once per person and condition, when nobody can do a needed one and why.
- Settings: on or off, the defaults by group, the highest chance of death accepted, rare tools, violations on other factions'
  people, messages, the order of work, the display mode.
- Dev actions: log the operations indexed, log the triage of selected pawns, run the planner now.

#### Dependencies

- D'thorga Framework 0.3.0 or later (its health layer and patient comp). No Harmony.

#### Save compatibility

- Saves only the list of bills it queued, by reference. Safe to add to a running colony; safe to remove, the bills it queued
  staying as ordinary bills, with one line about a missing game component on the next load.

#### Compatibility and limits

- Operations are found through recipes that set removesHediff or carry this mod's extension; a recipe whose worker removes a
  condition another way is not seen until its author or a patch adds the extension.
- Field care (tending, tourniquets, transfusions, CPR, airways) is left to Search and Rescue and More Injuries; this mod only
  queues operations and orders surgical work. Search and Rescue's rescue lanes and reservations are respected through the
  game's own reservation checks.
- A condition's hours to death are an estimate: a death clock's mean, the climb to a lethal severity at today's rate, or the
  game's bleed-out figure, whichever is soonest.
- The doctors' order of work is read from the 1.7 code; the 1.6 job giver's body could not be read and is assumed the same.

## D'thorga Medical Save Bridge history

### [Unreleased at the merge] - Draft

Not yet in a version of its own; carried into D'thorga Medical 0.6.0.

#### Changed

- The description now carries the disclaimer in the wording Ludeon's EULA requires. It said only that the mod is not official and not endorsed. No behaviour change.

#### Compatibility and limits

- README: gains a Checks done section and a diagram of one load.

### [0.1.2] - 2026-11-04 - Draft

A native RimWorld 1.7 build, which now leads (owner, 4 November 2026); the 1.6 build stays as the minimum backwards support
until 1.6 is retired. No behaviour change.

#### Changed

- The assembly is built twice, against the 1.7.4998 reference on .NET 10 with Harmony 3 and against the 1.6 reference as before;
  the game loads its own version's folder (1.7/Assemblies or 1.6/Assemblies). Until now 1.7 loaded the 1.6 build.

#### Compatibility and limits

- Harmony 3 on 1.7 accepted every patch at build time; whether each still applies in play is unchecked.

### [0.1.1] - 2026-11-03 - Draft

Follows the owner's first load in game, which showed the one gap below. **Tested in game by the owner on 3 November 2026**:
the same copy of the live colony loaded again with 0.1.1, and the load report added 92 hediffs upgraded from the game's Hediff
to HediffWithComps, MSE2 re-installed nothing, and the error list was identical to the 0.1.0 load. The owner then saved and reloaded: the bridge logged INERT, every failure
pattern stayed at zero and no new error group appeared.

#### Fixed

- Blood loss and hypothermia carried over from the save keep their severity. More Injuries re-classes those two vanilla hediff
  defs to the game's HediffWithComps so they can carry its comps, and 0.1.0 only upgraded classes that came from a newly added
  mod, so it left them to Medical System Expansion 2, which re-makes such hediffs from scratch: in one large load, 79 blood-loss
  and 8 hypothermia hediffs came back fresh, their severity gone. The bridge now upgrades any carried-over hediff whose def's class
  has since become a subclass of the saved one, whichever mod the class belongs to.

#### Compatibility and limits

- Without MSE2, 0.1.0 left those hediffs on the plain class, without More Injuries' comps, until they healed. Now they load as
  More Injuries expects on either setup.

### [0.1.0] - 2026-11-03 - Draft

Owner's request, from a handoff investigating why More Injuries (Continued) broke the PG17 colony when added to a save that
runs Medical System Expansion 2.

**Tested in game by the owner on 3 November 2026**, first load only: a copy of the live colony (an autosave of PG17, RimWorld
1.7.4995, about 330 mods, Combat Extended, MSE2) loaded with More Injuries, both its add-ons and No More Lethal Damage Threshold
switched on in the same step. The log said ACTIVE with Human (8 new parts), 3,811 parts re-numbered, 1,687 injuries and 1,071
missing parts upgraded, 517 wipes prevented, no hediff on a part newer than the save, no added part off its recipe's parts, and
none of the failure patterns; the error list matched the control run without More Injuries. The owner reported the colony
playing well, with More Injuries' own migration dialogs and new surgeries in place. Save-and-reload and the new-colony check
are still to run.

#### Added

- The bridge itself: on the first load of a save written without More Injuries (or any other mod that adds body parts), every
  saved body part reference is re-numbered from the old part list to the new one, so wounds, missing parts, prosthetics, bionics,
  MSE2 modules and surgery bills keep the part they had. Nothing is written to disk until the player saves.
- Old wounds and missing parts are created as More Injuries' own classes on that load, carrying the bleeding state a live wound
  would, so Medical System Expansion 2 has nothing to re-install and no lost limb throws an error.
- More Injuries' first-load clean-up, which removes every wound and missing part from every pawn and sets dead pawns back to
  Mobile, is held off on that load by clearing its flag as it is set.
- A load report in the log: the ACTIVE or INERT decision and why, counts of what was done, then a check of every pawn, dead or
  alive, for hediffs sitting on parts the save never had and for added parts sitting off the parts their recipes allow.
- Two dev-mode actions under D'thorga: log body part indices (each part's old number, or the mod it is new from), and check every
  pawn's parts.

#### Dependencies

- Harmony. Load after More Injuries and Medical System Expansion 2; neither is required, and the bridge references neither
  assembly. Without More Injuries it only re-numbers parts for whatever other part-adding mod the save lacked.

#### Save compatibility

- Safe to add; it saves nothing. Safe to remove at any time. After one save with More Injuries it is inert for that colony.

#### Compatibility and limits

- A mod that moves or deletes an existing body part, rather than adding one, is beyond the re-numbering rule.
- A newly added mod that inserts records of vanilla part defs (a second kidney, say) is not seen as new, because the bridge tells
  new parts by the mod that defines the part def.
- More Injuries' add-ons (Organ Failure, Medieval Solutions) were not studied. Keep them off for the first load.
- The bleeding-state defaults written for upgraded wounds were read from More Injuries 1.6.0.2. A later version that renames them
  loads such wounds with its own defaults instead, as it would without the bridge.
- Built for RimWorld 1.6, loaded on 1.7 too. The hooks it uses exist in both; a missing one switches that part off with a log line.
