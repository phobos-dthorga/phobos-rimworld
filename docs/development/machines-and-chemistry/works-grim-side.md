# The bone works, and the works as a prize: the design of slice hm-s13 (30 Dec 2026)

**Status (31 Dec 2026):** rows HM470 to HM486, slice hm-s13 in four pieces. **Built:** a great works as a prize (hm-s13.3: Framework 0.1034.0), and the bone works with its tallow and
bone meal (hm-s13.1: Framework 0.1046.0, Chemistry 0.43.0). **Also built:** the human dead by the player's own order (hm-s13.2: Framework 0.1047.0, Chemistry 0.44.0).
**Waits on:** attacks on far places (fa-s7) for the last piece.

**What this is:** the full design of "The grim side" in
[Huge machines and process machinery](huge-machines-and-process-machinery.md) (rows HM71 and HM74 there). The mercury cell is in
[the cell hall](cell-hall.md), and the furnace that must not go cold in [the blast furnace](blast-furnace.md).

**The marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[S]** a
named source, in [Sources](#sources); **[code]** read in our code, Defs or records on 30 Dec 2026; **[C]** general knowledge,
unsourced; **[mine]** the agent's arithmetic.

## Read this first

- **It is an ordinary, useful works first.** Animals are its feed, and a farm with no use for old carcasses gets fat for soap and
  phosphate for fields.
- **The human dead: a setting, on at first** [O, by card]. Nothing in it takes a human body unless the player allows it on that
  machine's own bill.
- **The owner's dealings rules hold and are not asked again** ([part four there](chemistry-fine-chemicals.md#part-four-dealings)): the
  decent way always exists and costs more; a deed is known only by who truly saw it; no roll.
- **Phosphate is what the fields lack** [code]: "phosphorus comes only from biosolids so far", so without Dubs Bad Hygiene there is none.
- **No bone, fat, tallow, soap or phosphate item of ours existed** before hm-s13.1 [code].

## The bone works (hm-s13.1; HM470 to HM477)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM470 | **A cooker of 3 x 4 with a press** [A], worked in steps: load, cook, drain, press, grind. A real batch cooker is a steam-jacketed drum with a stirrer, ending at 121 to 135 °C after an hour and a half to two and a half [S]. **Bills load it, and steps run it** [O, card `hm-bone-works-kind`, 31 Dec 2026: "Bills to load it, steps to run it"]: a bill says which bodies go in, as at the butcher's table; then it works by itself, with a window that shows its steps, as the leaching tank has. The loading is new code, since a machine's hatch takes named goods and every race's corpse is a good of its own [code] | **Lets** a carcass be worth something when nobody will eat it | Low |
| HM471 | **It takes any animal's body, fresh or rotten**, whole. The freezer is not needed | **Stops** heaps of the dead rotting after a manhunting pack or a blight of the herd. **Changes** a mess into a season's fertiliser | None |
| HM472 | **Two goods: tallow and bone meal** [A], and no more: the rest of the dry matter is burnt under the cooker, and most of a body is water. Of a whole dead cow 12 parts in 100 are fat; of a hog, 30 [S] | **Stops** five small goods where two will do | None |
| HM473 | **So a 100 kg pig gives** about 25 kg of tallow and 8 of bone meal; a cow of 400 kg about 40 and 35 [A, from those shares with a loss, and an authored share for bone] | None | None |
| HM474 | **Heat**: low steam from the main where there is one (its 130 °C is just enough), else its own fire, which burns its own leavings | **Lets** it join a works, or stand alone on a farm | None |
| HM475 | **It stinks.** The vapours are its known fault, and real works burn or wash them [S]. It is a smoky unit (HM414): stand it away, give it a stack, or fit a scrubber. **The smell needs the stack, hm-s12.2, which is not built** [code]: built before it, the works says nothing of a smell | **Changes** where it is built. **Noticed by** anybody who sleeps near | None |
| HM476 | **Sold or not**: tallow and bone meal by bulk goods traders and outlander towns. A row each in `config/trade-stock.json` | **Lets** a colony without a herd buy them | None |
| HM477 | **Meal is not fed to animals** [A], and the pane says so: feeding cattle to cattle is how a brain disease spread in life [C]. No such illness is built | None | None |

**As built (hm-s13.1, 31 Dec 2026; the choices are the agent's [A]):**

- **A body is four things**: its fat, its bone, and of the rest 78 parts in 100 water and 22 of dry matter (`BodyRule`). A lean animal is 10 parts fat and 8.5
  bone; a pig 25 and 8; bears, the megasloth, the boar, ducks and geese stand between, by a mod extension any mod may add. Insects give little.
- **The bill leaves fresh bodies alone** until the player allows them.
- **A batch is 50 kg or more, up to about 250.** The drum stays near 100 degrees until its water is gone, as a real one does.
- **The fire burns its leavings whether the drum wants heat or not**, since that is how the works is rid of them. Wood makes up the rest, and
  low steam spares both.
- **Grease** [HM479]: tallow makes engine service kits in place of chemfuel, as a bill of its own at the parts bench. Services that take raw chemfuel do not
  take it.
- **It has its own research**, rendering, after Machining.

## What they are for (hm-s13.1; HM478 to HM480)

| Row | Good | Use |
| --- | --- | --- |
| HM478 | **Bone meal** | Spread on fields as it is, slow phosphate and a little nitrogen: 20 to 28 parts in 100 of phosphorus pentoxide when raw [S]. The soil rules take a good by data [code, `PhobosSoilGoodExtension`]. Later, with sulphuric acid, superphosphate (CH12), as John Bennet Lawes patented in 1842 [S] |
| HM479 | **Tallow** | The soap kettle's fat (FP10) when it is built, and biodiesel's (CH15). **From the first day**: a fuel for the works boiler and generators that burn "any fuel our fuel model knows", and grease in place of chemfuel where a service asks for it |
| HM480 | **Neither is ever required** | By the "no factory floors" test: each stands in for something that already works |

## The human dead (hm-s13.2; HM481 to HM484)

After Waterloo, historians at Glasgow think, most of the fallen were dug up and sold for fertiliser. In 1822 a newspaper told of more than a
million bushels of "human and inhuman bones" landed at Hull [S].

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM481 | **A tick on the bill: "allow the human dead"**, off on every new bill, there only while the setting is on. Beside it stands what it will mean: who may see, and what they may do | **Lets** the dead of a raid feed the fields, at once and for nothing. **Stops** it ever happening by accident | Low to people; heavy to standing |
| HM482 | **The colony's own dead are asked for one by one** [A]: a colonist, a friend's soldier or a guest is never taken by a bill, only by an order on that body. Their belongings are laid aside first, as at any burial [code] | **Stops** somebody's sister going in with the raiders | None |
| HM483 | **Who saw it, knows** (FC42): the person who loaded it; anybody in the room; a prisoner later freed; a visitor on the map with a line of sight. Those who knew the dead take it worst. Another faction that learns its own were used has it in its trust ledger as a desecration | **Changes** who is sent to do it, and when. **Noticed by** people, their factions, the colony's own paper | - |
| HM484 | **The goods bear no mark.** Meal is meal. So nobody learns it from a sack | **Lets** it stay a secret, if it was kept | - |

**As built (hm-s13.2, 31 Dec 2026; the choices are the agent's [A]):**

- **A bill takes enemies and people of no side.** The colony's own, its guests (not its prisoners) and the dead of a side at peace go in only by
  right-clicking the body, with a question first. A bill takes a person fresh or not: "fresh" on the list is for the butcher's sake.
- **Seeing it**: awake, not downed, with sight, and in the same closed room or within 20 cells with nothing between. Mood: 5 lost for six days, 8 for
  eight days for whoever loaded them, and 16 for twenty days for one who was family or thought well of the dead. The game's own butcher's thought, which
  everybody in a colony has at once, is not used, since it is known by nobody who did not see.
- **Telling it**: when a witness of another side has left the map alive and free, their side knows. A side at peace loses 30 goodwill where the dead
  were its own, 8 otherwise. The trust ledger takes 20 for a desecration, and others who hear of it book a fifth. The paper prints it then.
  A witness who dies here, or joins the colony, tells nobody. The player is told by a letter whenever it gets out.
- **A bill made before 0.44.0 has no tick**: it is removed and added again.
- **A neural stack comes out first** (Framework 0.1060.0, 1 Jan 2027), with Altered Carbon 2, and lies beside the works: the person in it is not
  bone. [The dead brought back](../medical/the-dead-brought-back.md), once built, has a bill pass over a body promised to somebody (SV170), and
  is the second user of who-saw-it (SV172), so that code moves to the Framework's core then.

**The decent way**: burial or cremation, which cost land, wood and a day; and animals for the works, which cost a herd. **The gain is
speed and nothing else**: the meal is no better. **On beliefs** [A]: how each ideology sees it is the game's own matter for butchering
and bodies; nothing new is added, as with the neutroamine made from human meat, where the owner said "chemistry is not eating" [code].

## The works as a prize and a target (hm-s13.3, HM485; hm-s13.4, HM486)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM485 | **A great works is a kind of prize**: a Def in the attack kit's own list, for factions that live by raiding, who have truly seen it or its plume (HM420). They come for what is in its stores: steel, billet, cement, chemicals. No row names a works there today [code] | **Lets** hiding and guarding a works matter. **Stops** nothing by itself: **the storyteller keeps the clock**, and a prize only says which raid it would have been | As that design grades it |
| HM486 | **Far works, pits and belts as targets** join when attacks on far places are built (fa-s7), by its rule: "only disabled, nothing is destroyed for good", and its setting, off | **Changes** nothing until then | As there |

**As built (hm-s13.3, 31 Dec 2026).** The owner's yes of that day was to the choice "Yes, for a great works they made out" [O]; the figures and
the rest are the agent's [A]:

- **It is one more cause in the attack kit's list**, "a great works seen" (`PhobosFramework_ReasonWorksSeen`), as strong as a prize. Only
  factions that live by raiding hold it, and only while they remember: ten days from the last sight (HM420).
- **They must have made it out**, so a town or a party of theirs was within half the distance the plume shows for. Further off they know
  only that something burns, and that is no cause.
- **Great means three large machines or more in the open**, each covering nine cells or more, worth 2,000 silver together. Its share grows with
  that worth and is whole at 10,000. **A lime kiln by itself is never a cause.**
- **A roof hides**: a machine more than half roofed is not counted. Nor is what a tank or a hopper holds, which nobody sees from there.
- **The colony is told once**, when raiders make it out, and the raid's own letter names it as what they came for.
- **What it changes**: which of their towns a raid sets out from, and whether they gather for it where the colony can notice, as for any
  prize. **It never makes a raid, or sets its size or its day** [O].
- **Not built, and not asked**: raiders who aim at the works itself once here. They go where that raid would have gone.

**The four questions, for this piece.** *Lets*: a works be hidden, by roofs, clean fires and distance, or shown as bait behind guns.
*Stops*: nothing. *Changes*: whether a works is spread in the open. *Who notices*: only those who live by raiding.

## The four questions, for the whole

- **Lets:** turn carcasses into soap, light and wheat; and the enemy into wheat, if the player will.
- **Stops:** heaps of rotting dead; a dark act by accident.
- **Changes:** where a farm's waste goes, and who may be let near one shed.
- **Who notices:** noses, the fields, witnesses, and those whose dead they were.

## Screens

No new window. The pane names **In the cooker**, **Tallow**, **Bone meal**, **Air** ("smells to 10 cells: no stack"). Seven lines: 1 to 3 by names,
words beside colours, and kilograms; 4, ticking HM481 shows its whole consequence in one sentence before it takes; 5, "bone works", "tallow" and
"bone meal" are one name each; 6, no keys; 7, empty says "bring it any dead animal, fresh or not".

## Settings

| Setting [A for the words] | What it does | Default | Why |
| --- | --- | --- | --- |
| The bone works may take the human dead | HM481; off, the tick is not there | On | The owner's card |

## Pictures

One ordinary picture of the works, and two item pictures: a cask of tallow, a sack of meal. Nothing in any picture shows a body.

## Checked against the other designs

| Record | How it meets this | What changed there |
| --- | --- | --- |
| `farming/farming-soil.md` | "A phosphate of our own" is not built | Nothing: HM478 is one, and the guide for modders already sketches bone meal |
| `farming/farming-production.md` FP10 | Tallow for soap | Nothing |
| `chemistry.md` CH12, CH15 | Bone for superphosphate; fat for biodiesel | Nothing: both point to the hub's HM71 |
| `chemistry-fine-chemicals.md` FC36 to FC45 | The dealings | Nothing: another session holds that record. HM483 uses FC42's witnesses, and **whichever is built first makes them** |
| `world/faction-attacks.md` | Prizes, targets, one gate | Built as a Def for its list, beside FA16's prize |
| `archive/vfe-factory-additions.md` | Tallow through that mod's machines | Nothing: a tie-in later, by its own recipes |

## Thought through ahead

- **Speed.** One look; a batch.
- **Strangers.** Works alone. Another mod's fat or bones may be taken by a tag in XML.
- **Other mods that act when a body goes**: a body is ended by the game's own call, so whoever listens hears of it [A, to be read when built].
- **Other games.** Steps, witnesses and "the decent way costs more" hold no game.
- **Leaving a save.** The works and its goods go with the mod.

## Sources

- **Rendering.** [AP-42, section 9.5.3, Meat Rendering Plants](https://19january2021snapshot.epa.gov/sites/static/files/2020-10/documents/c9s05-3.pdf),
  United States Environmental Protection Agency, 1995 (the batch cooker, its heat and hours, the shares of fat, the smell).
- **Bone meal.** [Bonemeal](https://en.wikipedia.org/wiki/Bonemeal), Wikipedia, read as a search summary.
- **Superphosphate.** [The history of Rothamsted Research](https://www.rothamsted.ac.uk/history-rothamsted-research), Rothamsted Research.
- **Waterloo and Hull.** [The University of Glasgow's news of June 2022](https://www.gla.ac.uk/news/headline_854908_en.html) on Professor Tony Pollard's
  study, which argues from newspapers and from how few bodies have been found: likely, not proven.

Every share, size and price in the game is authored for play. None of these sources endorses our mods.
