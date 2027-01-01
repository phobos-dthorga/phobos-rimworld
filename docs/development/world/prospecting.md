# Finding what the ground holds

**Status (1 Jan 2027):** designed with the owner by card, and all thirteen slices are built: the survey desk, true ore on new maps, areas surveyed on one order, sheets, estimates, the Datum's deep readings and telling satellites apart; then rich and lean ground, ground that stays mined, deep ore in bodies, veins and traces, and no stutter with Realistic Ore Generation. Test rows 4255 to 4273 and 4300 to 4306 wait for the owner. The slices are in `config/designs/pr.json`.

**In one line:** one survey desk that knows, shows and orders every survey, a map picture of any one resource, and ore on a new map that is what the survey said.

- **Mods**: D'thorga Industry (the record, the desk, caravans, sheets), D'thorga Signals and Society (satellites), D'thorga Framework (ground readings, aircraft).
- **Marks**: [O] the owner's choice, [A] an agent's figure or choice, for the owner to revise.

## What was wrong

Found on 1 Jan 2027 in the code and in the owner's own game:

- **1,037 tiles were surveyed and could only be read by clicking each one.** Most came from flights that passed over them.
- **A caravan** surveyed one tile, then had to be told to move and told to survey again.
- **An aircraft** surveyed only the single line of tiles right under it, and said so once, as it set out.
- **A satellite** surveyed one tile for each close look asked for by hand.
- **A survey named the wrong ore.** It read the world seed's own field, and the game then laid ore on the new map by its own dice. Only our iron ore followed the survey.
- **Recon satellites looked like every other satellite**, among 65 of them.

## The owner's cards (1 Jan 2027)

| Question | Chosen [O] | Also offered |
| --- | --- | --- |
| How much each way of looking tells | **Two levels**: from the air or orbit, what is there and whether it is poor, fair or rich, over a wide area; on foot or with the Datum, exact figures. A pit needs the exact survey. The 1,037 tiles stay exact | All the same as now; three levels with a proving test hole |
| Wide orders | **All four**: a caravan surveys an area; survey flights; a satellite maps a region; survey sheets bought from and sold to towns | Each was a separate choice |
| Whether ore follows the survey | **Yes, on new maps**: the amount stays the game's, only which ore changes. Realistic Ore Generation wins where it is installed | Lean half way; leave the game's ore alone |
| Knowing where to look next | **Shade country that could hold it, and estimates** made at a desk between surveys, marked as estimates | Shading only; only what is surveyed |
| Telling satellites apart | **One icon for each kind**, other factions' recon satellites in warning red | Only the recon satellite; letters on shapes |
| Where it is all run from | **One survey desk** with three pages: Finds, Where to look, Satellites | A separate recon window; a page in launch control |
| Hiding satellites on the map | **A button with choices**: all, recon only, mine only, none; kept with the save | On and off; none |
| Painting the icons | "I'm happy to pay for these": the paid route | Drawn by script; the PC's own painter |
| Which pictures | Recon 1, mail 1, desk button 2. **Telescope: both** ("Can we use both, somehow?"), so those launched take one or the other, whichever fewer wear | One telescope alone |

**The second round**, the same day, after the owner asked what Realistic Ore Generation gives them and took three of its ideas with "Yes, let's do them":

| Question | Chosen [O] | Also offered |
| --- | --- | --- |
| How much the amount of ore may change from place to place | **Half to double**, smooth across the world, on new maps only | A quarter to three times; leave the amount to the hills |
| How deep ore runs down | **Bodies, veins and traces, and trace metals everywhere**, after "I feel we should take after how Rimfeller does things", "Maybe Rimfeller for some types of ores, and not for others?" and "Some ores exist as trace quantities no matter how far you seemingly mine them out" | One way for every ore; all of it stops at nothing |
| Whether rested ground fills up again | **No, traces are enough** | Slowly, over years |
| Ground already mined | **Always remembered, no setting**, each ore by itself | A setting; only after a year away |

**That mod itself stays off in the owner's game** on the agent's advice: it draws each tile's ore apart from its neighbours', so a survey would say nothing of the ground next to it.

## Rows

| Row | What | Whose |
| --- | --- | --- |
| PR1 | **Two levels of knowledge.** *Looked at*: what is there, and poor, fair or rich. *Surveyed*: shares, tonnes, years. Looking never lowers a survey | [O] |
| PR2 | **Poor, fair and rich compare with the world's ordinary ground** for that ore: under half is poor, over one and a half times is rich, under a tenth is not mentioned | [A] |
| PR3 | **A caravan's survey also looks at the six tiles round it**: whoever walks the ground sees the next hill | [A] |
| PR4 | **The resource picture**: pick one resource and the world map shows it. Solid colour for what is known, by grade; thin lines for country that could hold it | [O] |
| PR5 | **Country that could hold it** is worked out from what anybody can see on the map: rock, hills, height and rain. It never uses the hidden field | [A] |
| PR6 | **The survey desk**: a window from a small button on the world map. *Finds* lists all that is known of a resource, best first; a click goes there | [O] |
| PR7 | **Ore on a new map follows the ground**: each lump's kind is drawn by the tile's own shares. How many lumps, and how large, stays the game's | [O] |
| PR8 | **A caravan surveys an area on one order**: centre, size, and what it seeks. It chooses its own next tile, and stops for hunger, danger or when done, with one report | [O] |
| PR9 | **A flight looks two tiles either side of its track**, and says at landing what it found | [O], width [A] |
| PR10 | **A survey flight**: pick an area and it flies it back and forth on one order, only as much as its fuel allows with the way home kept | [O] |
| PR11 | **A satellite maps a region**: each pass adds a strip as one picture, which comes down and is read as any other. Light by day, radar at any hour | [O] |
| PR12 | **Survey sheets**: a friendly town sells one of the land it holds, and buys yours of land it does not know | [O] |
| PR13 | **Estimates**: somebody at a research bench fills the gaps between surveys of one resource from what is known near by. Marked as an estimate everywhere, and gone once the ground is looked at | [O] |
| PR14 | **The Datum's deep readings join the same record and picture**, and what it reads is fixed by the ground, never rolled | [O], by the rule on honest data |
| PR15 | **One icon for each kind of satellite**, red for other factions' recon satellites | [O] |
| PR16 | **A button for which satellites the map shows**; it hides icons only, and nothing stops working | [O] |
| PR17 | **The Satellites page**: each recon satellite's memory, what it is asked for, its senses, sweep and region, without finding it on the map | [O] |
| PR18 | **The game's ground scanner finds what lies under the tile**, as the Datum does since PR14, so the two never disagree | [A] |
| PR19 | **Towns' own mines go by the hills as before**, so no town's mine changes | [A] |
| PR20 | **Rich and lean ground**: a field of the world's own, smooth from tile to tile, gives a new map from half to double the lumps its hills usually hold. Over a world it comes to the game's own number | [O] |
| PR21 | **Only a look or a survey tells.** Where to look never uses it. A surveyed tile's text says so once it is fifteen parts in a hundred off ordinary | [A] |
| PR22 | **Ground stays mined.** When a map goes, the share of each ore still standing is kept for its tile. A map made there again holds that share, and never less than traces. A lump a quest promised is never made smaller | [O], traces [A] |
| PR23 | **Deep down, common ores lie in great bodies and precious ones in a few veins.** An ore at least a third as common as the commonest is a body: steel, in the game itself. A Def may name others | [O], the line [A] |
| PR24 | **A body gives less and less over its last third; veins stay as large until they are gone; traces never end.** Finds take longer, and no lump is larger than what is left. A scanner and the tile say how much is left of what was found | [O] |
| PR25 | **What was found and never drilled is in the ground still** when a map goes, so it goes back. A lump a survey halt read comes out of the same store: leaving and coming back finds no second one | [A] |
| PR26 | **Trace metals in a great body**: drilling steel brings up a little of the other metals in those hills, as silver and gold come out of copper mines. Gathered, never by chance | [O], amount [A] |
| PR27 | **With Realistic Ore Generation all of this stands down**, and the desk asks it only of ground already known, one tile at a time | [O] |

**The figures of the wide orders** [A], for the owner to revise:

| What | Figure |
| --- | --- |
| How far out an area reaches | 3, 6, 12 or 20 tiles: 37 to 1,261 tiles |
| When a caravan turns back | With a day's food to spare beyond the way home, or a quarter more fuel than it needs |
| What sends it on to another tile | How much round it nobody has seen, and a look that said fair or rich, against how far off it is |
| How far a crew sees | Two tiles either side, so an area 12 tiles out takes five passes |
| A strip's size aboard a satellite | A wide look's 20 MB shared among the 19 tiles a wide look covers. The largest area is 1,330 MB by the camera, of a memory of 2,000 |
| Which senses show the ground | The camera and the radar, as for a close look. Heat does not |

**The figures of sheets, estimates and deep readings** [A], for the owner to revise:

| What | Figure |
| --- | --- |
| A sheet | 12 silver a tile bought, 6 sold, 3 to 60 tiles; about half a kilobyte a tile; the town takes four hours over it |
| Whose land it shows | What the town's people hold within 12 tiles of it. It buys ground within 20 that they do not hold. Without the holding of land, its own is what lies within 6 |
| Which towns | The nearest 12 within 60 tiles of a home that will talk by radio, not hostile; to buy from, goodwill of nought or more |
| An estimate | Two hours at a bench, and one more for each 500 known tiles, to eight at most. At least five known tiles |
| How far it reaches | A lone known tile speaks for two tiles around it, several together for more, never past six. Each counts the less for being farther off |
| What lies deep | One ore, the one there is most of by the ground, its lump the larger the nearer the heart of its country |

**The figures of rich ground and of what is left** [A], for the owner to revise:

| What | Figure |
| --- | --- |
| How much ordinary ground holds deep down | About 40 ordinary lumps, all ores together: two years of one of the game's scanners that never stops. Rich ground holds more, lean ground less |
| The most veins of one precious ore | 10 ordinary lumps; the fewest of any ore is one |
| Where a body starts to give less | At a third left |
| Traces | Deep down a tenth as often, and a quarter as large. In the hills, a twentieth of the lumps |
| The longest a find can take | Ten times as long as in new ground |
| Trace metals | A twentieth of what the drilled metal is worth, shared by how much of each those hills hold, put down five at a time |

**Two simplifications**: a map from before this is counted as it stands and starts whole, and only drilling brings up trace metals, not digging the hills.

**Three choices made while building them** [A]:

- **An estimate never uses what a look could not see.** Ground only seen from above counts as the middle of its grade, so an estimate gives away no exact figure.
- **A bought sheet cannot be sold on**, or one sheet sold to three towns would pay for itself.
- **What a Datum finds on a map follows the same ground** as its survey halt, or the halt would have named an ore the map then did not give. The game's own ground scanner was left alone at first; since PR18 it follows the ground too.

**Readings made before this keep what they said**, though the ground may now say another ore: the player was told so, and may have built on it.

**Added while building:** another faction's satellite the colony does not know of was drawn on the world map all the same, though the design of 12 Dec 2026 said it would not be. It no longer is.

## The four questions

- **Where does the player see it?** The picture on the world map, the desk, and the tile's own lines.
- **What do they do about it?** Send a caravan, an aircraft or a satellite from the same window; found a pit or a camp; sell the sheet.
- **What does it cost?** Days, food, fuel, a satellite's memory, a reader's time, or silver. A better answer costs a walk.
- **What if they never open it?** All that worked before still works, and ore on a new map is honest.

## What it costs to run

- **Nothing on a tick** for what is known: two lists of tiles, one of them kept as one bit a tile.
- **The picture is made once** for each resource chosen and again only when something was learned, a slice of tiles at a time.
- **A caravan's order** is looked at every 250 ticks, its area's tiles each time it is done with one, and its way home four times a day.
- **A flight and a satellite's region** cost nothing between looks. A region costs one angle for each tile still to picture, at each look.
- **An estimate** goes round ten known tiles a tick once people have done the work: about a hundred ticks for a thousand tiles.
- **The Sheets page** goes over the ground round twelve towns once every ten seconds while it is open, and never otherwise.
- **What is left in the ground** is counted once when a map is made and once when it goes, a walk over its cells of about a millisecond, and at most once an hour while its own tile is looked at. How long a find takes is kept until something is found.
- **An ore reading leaves out the year's temperatures**, which are most of a full ground sheet's cost.

## For another game

The two levels, the grades, the area walk, the passes of a flight, the size of a strip, the estimate, and what is left of a store are sums with no game in them, in `Rules/`. A next game gives its own map of places and neighbours.
