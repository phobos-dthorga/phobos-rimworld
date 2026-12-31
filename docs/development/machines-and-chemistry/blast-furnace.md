# The blast furnace chain: the design of slice hm-s14 (30 Dec 2026)

**Status (1 Jan 2027):** **built, every piece:** the retort (hm-s14.2: D'thorga Framework 0.1050.0, D'thorga Chemistry 0.46.0), and iron ore, the
furnace, its campaign, its lances and both steelworks (Framework 0.1053.0, Chemistry 0.47.0, D'thorga Industry 0.20.0), as
[built](#as-built-iron-and-steel-1-jan-2027). **Not built:** another mod's coal, which waits for the owner to name a mod.

**What this is:** the full design of the blast furnace chain in
[Huge machines and process machinery](huge-machines-and-process-machinery.md) (rows HM65 to HM70 and HM73 there). The owner
chose the full chain, against the agent's lean of an arc furnace alone [O: "Blast furnace chain too"].

**The marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[S]** a
named source, in [Sources](#sources); **[code]** read in our code, Defs or records on 30 Dec 2026; **[C]** general knowledge,
unsourced; **[mine]** the agent's arithmetic from such a figure.

## Read this first

- **Fuel: charcoal first** [O, card `hm-furnace-fuel`: "All three, charcoal first"], brown coal from the open cut when that is
  built, another mod's coal where loaded. And the owner's note: "We could also use the asphalt (i.e. heavy fuel oil) from our
  D'thorga Chemistry mod and possibly the Bottled Gas all as supporting fuels." Real furnaces inject oil and gas at the tuyeres
  to save solid fuel [C], so this is true to life (HM205).
- **Ore: all three ways** [O, card `hm-furnace-ore`: "All three? ^ ^;;"]: iron ore as a world good, our own ore rock on new
  maps, and mined steel as a charge. By card in this session: the rock lies "By the world's seed", and mined steel is "Same
  weight in, better grade out", so nothing is made from nothing.
- **A furnace gone cold with its charge in it loses its lining** [O, card `hm-cold-furnace`: "Its lining: moderate risk, on at
  first"].
- **Two steelworks, by choice** [O, by card in this session: "Both, by choice"]: an oxygen converter and an open hearth.
- **None of its substances exists today** [code]: carbon, carbon monoxide as a plant substance, iron, its oxide, slag,
  methanol, acetic acid and tar are all new, each through `substance-estimate`.
- **The game's smelter stays as it is** [O, 22 Nov 2026], and mined steel stays steel for every other use. This chain sits
  beside both.
- **Sizes and rates below are authored for play, far smaller than life**, and are checked with `bills tree` and the economy's
  replay before any is built.

## The chemistry

| What | Figure | From |
| --- | --- | --- |
| Wood heated without air | Charcoal, a fuel gas, tar, and a watery acid. For a tonne of air-dry hardwood: about 50 kg of acetic acid, 16 kg of methanol, 190 kg of tars | [S, the Food and Agriculture Organization] |
| Charcoal's share | About a fifth to two fifths of the wood, in one study of 45 species | [S] |
| Making iron | Fe2O3 + 3 CO → 2 Fe + 3 CO2, the carbon monoxide made in the furnace: C + O2 → CO2, then CO2 + C → 2 CO | [C] |
| Ore for a tonne of iron | 1.43 t of pure iron oxide | [mine, from molar masses] |
| Flux | Limestone parts to lime in the furnace, and the lime takes the ore's sand into slag: CaCO3 → CaO + CO2; CaO + SiO2 → CaSiO3 | [C] |
| The hot blast | Three or four stoves heat the blast in turn, fired by the furnace's own gas | [S] |
| The furnace's gas | About 20 to 25% each of carbon monoxide and carbon dioxide, a little hydrogen, the rest nitrogen; about 3.5 to 5 MJ a cubic metre; about 2,000 to 4,500 cubic metres for a tonne of iron | [S, read as search summaries; one source gives a far higher heat value that does not fit this gas and is not used] |
| So its heat, for a tonne of iron | About 12 GJ, or 3.3 MWh | [mine, at 3,000 cubic metres and 4 MJ] |
| Charcoal furnaces | Brazil made about 10 million tonnes of iron in about 153 small charcoal furnaces in 2006; they can run with far less slag than coke furnaces | [S, read as search summaries] |
| A campaign | The hearth's lining ends it; relining a large furnace takes two to three months | [S] |
| Oxygen steelmaking | Oxygen burns the iron's carbon out: 2 C + O2 → 2 CO. It gives heat and needs no fuel; a heat takes under an hour; it takes some scrap to keep cool | [C] |
| The open hearth | Fired by gas, with its air heated by the waste heat; a heat takes many hours; it takes much more scrap | [C] |

**What was looked for and not found:** a sourced figure for charcoal used for each tonne of iron, for slag for each tonne, and
for the blast's temperature. Each is authored below and marked [A].

## New substances and goods (hm-s14.1; HM180 to HM184)

| Row | What | Detail |
| --- | --- | --- |
| HM180 | **Substances for the plant engine** | Carbon (charcoal), carbon monoxide, iron, iron oxide, silica, slag (calcium silicate), methanol, acetic acid, and tar as one stand-in molecule, as residue stands for asphalt [code]. Every figure through `substance-estimate`, with its source for each figure. A room gas of carbon monoxide exists already in the Framework [code]: the furnace's gas, escaped indoors, becomes that |
| HM181 | **Items** | Charcoal, iron ore, pig iron, furnace slag, wood tar, and steel billet (HM214). Steel itself stays the game's |
| HM182 | **Pipes** | Furnace gas and wood gas on gas pipes of their own; methanol and the watery acid on liquid pipes. Iron and slag are never piped: they are tapped into ladles and carried |
| HM183 | **Sold or not** (`rules/trade.md`) | A row for each item in `config/trade-stock.json` in the commit that makes it. Lean [A]: charcoal and iron ore by bulk goods traders and outlander towns; pig iron and billet by bulk traders; slag by nobody (it is a by-product, said in its row); tar by our chemicals trader |
| HM184 | **In the world's goods** | Iron ore and pig iron join the metals family and charcoal the fuels family, each claimed by name, which the sort allows [code, IN10] |

## The charcoal retort (hm-s14.2; HM185 to HM190)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM185 | **A retort, 3 x 5** [A]: wood is sealed in and heated without air; charcoal stays, and gas, tar and a watery acid leave | **Lets** every player make furnace fuel from wood. **Changes** a forest into a fuel store, and wood into four goods | Low |
| HM186 | **A batch, in steps**: charge, heat, hold, cool, discharge, by the machines' stepped work (Framework 0.1022.0), which the leaching tank uses now [code]. **Opened hot, the charcoal burns** [C]: the cool step is there for a reason, and skipping it loses part of the batch | **Lets** patience pay. **Noticed by** whoever opens it | Low: said before the order |
| HM187 | **It fires itself once going**: its own wood gas heats the next batch, so only the first needs other fuel [C] | **Stops** the retort being a net cost in fuel | None |
| HM188 | **Its yields** [A, inside the sourced ranges]: charcoal 30% of the wood; tar 19%; acetic acid 5%; methanol 1.6%; the rest gas and water. The engine's reaction is written to balance atom for atom when built, and the check refuses it otherwise [code] | **Stops** value from nothing | None |
| HM189 | **Where each goes**: charcoal to the furnace and, as carbon, to the boron refining (FC62); wood gas to the works boiler and, later, the generator hall's wood-gas tune the owner kept [O, WR17]; methanol to biodiesel (CH15); acetic acid and tar as goods | **Lets** the fuel works feed four others | None |
| HM190 | **Its smoke is seen and smelt** [code, BS11], and a retort yard at work is a mark on the map | **Noticed by** the map | None |

### As built: the retort (1 Jan 2027)

**The owner's card on its goods** [O, 31 Dec 2026], all four: "Tar and methanol burn (Recommended)", "Acetic acid descales", "Tar seals timber" and "The retort burns them itself".

| Row | As built | Differs from the design |
| --- | --- | --- |
| HM185 | 3 by 5, a building placed whole | - |
| HM186 | Charge, heat, hold, cool, draw: 13.5 hours. Opened hot, 7.6 hours, and more than a quarter of the charcoal burns | - |
| HM187 | Its wood gas gives nearly all the heat; the first batch takes a little wood | - |
| HM188 | From 304 kg of wood: 89.5 kg of charcoal, 57 of tar, 14.8 of acetic acid, 4.9 of methanol [measured in our own tests] | - |
| HM189 | Charcoal burns wherever wood does, piece for piece, and in the works boiler, the boiler house and the rotary kiln. Tar and methanol burn in the same three | **No wood-gas pipe**: the gas only just heats the retort, so none is left to sell. Methanol to biodiesel waits for CH15 |
| HM190 | It smokes as a works does | The map's mark waits for a yard of them to be worth one |

- **By-products kept or burnt** [O]: burnt, they go on the fire under the next batch, and tanks already full empty the same way. A colony that wants only charcoal carries only charcoal.
- **Acetic acid** halves the cleaning in a turnaround of a works boiler, a boiler house or a kiln, where there is some; it is never waited for.
- **Tarred timber** is a wood of its own: 20 logs and 2 tar make 20. Rain never rots an item of it. **The game never rots a building**, so its text claims nothing there.

## Iron ore, three ways (hm-s14.3; HM191 to HM197)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM191 | **A world good** [O]: with D'thorga Industry loaded, a town's metal mine whose ore the world's seed says is iron deals in iron ore as well as steel. Industry's rule that a good is named only where an installed mod has it [code, `world-industry.md`] holds: with Chemistry loaded, one does | **Lets** a furnace be fed by road. **Noticed by** the towns that dig it, and their prices | None |
| HM192 | **The towns' mines keep their names and their steel** [code, built: "its metal is steel, not iron"]. Nothing a save holds changes; ore is one more good in such a mine's ledger | **Stops** an old save's mines changing | None |
| HM193 | **Our own ore rock, on new maps, by the world's seed** [O]: a mineable rock that gives iron ore, placed only on tiles where the seed says iron lies (IN26), in lumps as the game's ores lie. Without Industry: a little on hilly and mountainous tiles [O] | **Lets** where you settle matter: a steel valley is worth a move. **Stops** nothing for old maps, which have none | None |
| HM194 | **Old maps have none, and are told so** [A]: the furnace's pane says where ore can come from on this map: trade, or mined steel | **Stops** a player hunting for rock that is not there | None |
| HM195 | **Mined steel is a charge too: same weight in, the same weight of iron out** [O]. It is rich and needs no reducing, so it takes a third of the fuel ore takes [A], and no flux | **Lets** every player run a furnace from the first day. **Stops** value from nothing: no more metal comes out than went in | None |
| HM196 | **What the gain is, then**: the furnace's iron goes on to the steelworks and comes out as steel billet, the heavy stock the press makes into plate and forgings (hm-s8), which the largest builds ask for [O, intermediate parts]. The smelter cannot make billet | **Changes** what a huge build waits for: a works, not a bigger pile of steel | None |
| HM197 | **A mine of the player's own on a world tile is not designed here.** World industry has four ways to found a hall and no row for a mine of your own [code]. It is noted for wi-s5, and until then far ore is bought | None yet | None |

## The furnace, its stoves and its cast house (hm-s14.4; HM198 to HM204)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM198 | **Three buildings that adjoin** [A, the hub's HM5]: the furnace with its skip hoist (8 x 8), a row of three stoves (9 x 4), and the cast house (8 x 6). Each is its own plant and may fail apart; together about 16 x 12, well inside the owner's guide of about 625 cells | **Lets** new iron be made from ore. **Changes** a colony into one with a works at its heart | None |
| HM199 | **It goes up in stages**: foundations, shell, lining, stoves, top gear, first lighting, by the build in stages every building may use [code, `PhobosStagedBuildExtension`, which the hub called by a name that does not exist]. Many hands at once | **Stops** a furnace appearing in a day. **Noticed by** the region, where the world part is loaded [code, `NoticedWorks`] | None |
| HM200 | **Its heavy parts are loads** [the hub's HM24]: the bell and the shell rings are made or bought, and set by a crane, **or by the far slower way without one** [O, card `hm-crane-role`: "Needed for heavy stages, with a dearer way round"]: jacks, timber, many hands and more days | **Lets** a colony with no crane still build, and feel what it lacks | None |
| HM201 | **In the plant model**: a stack vessel (ore, charcoal and flux in, by the skip), a hearth vessel (iron and slag), a `Burner` at the tuyeres, and the stoves as vessels that take turns: one on blast, the others on gas. Its gas leaves on its own pipe | One look for each of the three buildings | None |
| HM202 | **Its day** [A]: 250 kg of iron from about 360 kg of ore, 130 kg of charcoal and 40 kg of limestone, with about 50 kg of slag. Charcoal near half the iron's weight is [A]; the ore is [mine] | **Changes** steel from a thing counted in tens to a thing counted in tonnes | None |
| HM203 | **Tapping is work**: every few hours a hand opens the tap hole, and iron runs to pigs or a ladle, slag to its pit. A furnace nobody taps fills, and slows its blast by itself before it harms anything [A] | **Lets** the cast house be a place of work, at night as well. **Noticed by** the yard: a tap lights it | Low |
| HM204 | **Nothing is wasted** [the hub's HM69]: about a third of the gas fires the stoves [A]; the rest goes by pipe to the works boiler or the boiler house ([steam and heat](works-heat.md), HM131), or burns at a flare. Slag is sold at first, since nothing of ours takes road base [code], and goes to cement when the kiln is built (hm-s6) | **Lets** the furnace pay the works round it. **Stops** nothing if the kiln never comes: **hm-s14 no longer waits for hm-s6** | None |

## Supporting fuels (hm-s14.6; HM205 to HM207)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM205 | **Asphalt and bottled gas at the tuyeres** [O], each a fitting of the furnace with its own port: either replaces up to a quarter of the charcoal, by its energy [A] | **Lets** the oil works carry part of the iron works. **Changes** bottled gas and asphalt into furnace fuel | Low |
| HM206 | **Never all of it** [C]: the charcoal also holds the charge up and makes the gas that reduces the ore, so a furnace cannot run on oil alone. Its pane says so at the limit | **Stops** a furnace with no charcoal | None |
| HM207 | **Both need Rimefeller today** [code]: asphalt and bottled gas come only from the crude column. Without it the fittings are not offered, since they cannot exist in that game (the rule on what stays in view) | None | None |

## A campaign, and a furnace that must not go cold (hm-s14.5; HM208 to HM213)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM208 | **Lit once and kept**: the lining wears with every tonne, and at its end the furnace is blown out and relined in stages. A campaign of about four years of play [A] | **Changes** a furnace into a thing a colony plans round | Low: seen years ahead |
| HM209 | **Relining is a refit in stages on a building.** The submarine's overhaul is that for a vehicle [code]; no building has one. The same staged work is given to a building's comp, **and the works' turnarounds (hm-s4) use it too** | **Lets** care be planned for a quiet season | None |
| HM210 | **Gone cold with its charge in it, it loses its lining** [O]: iron and slag set solid in the hearth. The next campaign starts with a relining, and the frozen charge is broken out as scrap iron | **Stops** treating the furnace as a machine to switch off. **Noticed by** the whole colony's steel | **Moderate** [O]: a costly repair, seen coming for hours |
| HM211 | **Three guards, each the player's** [O]: standby power for the blowers; the furnace **shed last** of everything on the net; and **banking**: a control that damps the blast and holds the heat for days on a little charcoal [A, six days] | **Lets** a siege or a power cut be ridden out | None |
| HM212 | **Said where the player looks**: its pane shows the hearth's heat and the hours left at this rate; a message at a day left and at six hours [A]; the machines' alert names it | **Stops** a surprise | None |
| HM213 | **Its setting**: **"A furnace gone cold loses its lining"**, **on at first** [O]. Off, a cold furnace only takes days to warm again and loses its charge | The player's choice | As HM210 |

**The grim way to keep it hot** [A, by the dealings rules]: hands who may not leave it. A prisoner or a slave kept at the furnace
through a siege keeps it alive where colonists would be called to the walls; it is the player's own order, shown with what it
costs that person, known only by who saw it. It falls under the dealings' own settings when fc-s12 builds them, and is not
built before.

## The two steelworks (hm-s14.7, hm-s14.8; HM214 to HM221)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM214 | **Steel billet** is what both make: heavy stock for the press (hm-s8). Billet may also be cut down to the game's steel, weight for weight | **Lets** the chain end in something the smelter cannot give | None |
| HM215 | **The oxygen converter, 5 x 5** [A]: iron is poured in and blown with oxygen from our own air plant, by the liquid oxygen pipe that exists [code]. A heat takes under an hour of play [A]; it needs no fuel, and gives much heat | **Lets** the air plant have a great customer. **Changes** oxygen from a rocket's good into a steelworks' | Low |
| HM216 | **Its oxygen** [A]: about 75 kg for a tonne of steel. **Its scrap**: up to a quarter of the charge, which it needs to keep cool [C]. Scrap is the game's steel, slag chunks through the smelter, or the frozen charge of HM210 | **Stops** a converter with no air plant | None |
| HM217 | **Its heat goes to the heat main** as high steam, in bursts: a giver that comes and goes (HM110's kind) | **Noticed by** the works' heat | None |
| HM218 | **The open hearth, 6 x 10** [A]: a long, low furnace fired by the blast furnace's own gas, its air heated by its waste. A heat takes most of a day [A]. It takes up to half its charge as scrap [C] and needs no oxygen | **Lets** a colony with no air plant make steel, and one rich in wrecks melt them. **Changes** furnace gas into the works' most wanted fuel | Low |
| HM219 | **The choice is real** [O: "Both, by choice"]: the converter is fast and needs oxygen and power for the air plant; the hearth is slow and needs gas and hands. Neither is the grim one; a works may have both | **Lets** two colonies build two different works | None |
| HM220 | **Their fumes** are seen from far: the converter's red plume at each blow, the hearth's steady smoke (hm-s12) | **Noticed by** the map | None |
| HM221 | **Their radio noise** is judged by the machine noise layers when their Defs exist. Nothing is claimed here | The colony's receivers | None |

## Later fuels (hm-s14.9; HM222 to HM224)

| Row | What | When |
| --- | --- | --- |
| HM222 | **Brown coal char and briquettes** from the open cut, as a world good first [O] | When hm-s10 is built: the piece comes after it |
| HM223 | **Another mod's coal**, taken where such a mod is loaded, by a tie-in with `MayRequire` [O]. None is in the owner's game today [code], so the first is chosen when one is | With the first such mod the owner names |
| HM224 | **The furnace does not change for either**: each is one more fuel by its carbon and its energy | By design |

## As built: iron and steel (1 Jan 2027)

The owner's go is of 31 Dec 2026, by card. **Their card on tapping** [O, 1 Jan 2027]: "Anybody who does basic work (Recommended)". The figures below were measured in our own tests, not in play.

| Row | As built | Differs from the design |
| --- | --- | --- |
| HM180, HM182 | Carbon, carbon monoxide, iron, its oxide, sand and slag; furnace gas on a pipe and in a holder of its own | No wood gas, methanol or acid pipe: the retort has none to sell |
| HM183 | Iron ore and pig iron: towns, bulk goods caravans and ships. The furnace bell: as the other heavy parts. Slag: nobody | - |
| HM191, HM192 | With D'thorga Industry, a town's mine whose metal is steel deals in iron ore as well | - |
| HM193, HM194 | `GenStep_PhobosSeedOre`, by the world part's ground sheets; without them, by the hills | - |
| HM195 | **Charge: mined steel** in the furnace's window: no limestone, a third less charcoal, 349 kg of iron a day | - |
| HM198, HM201 | **One building of 16 by 12**, with the stoves and the cast house inside it | **Changed** [A]: three that adjoin could be placed where no pipe or cart joins them, and asked for three windows |
| HM199, HM200 | Seven stages. Three shell rings and a bell are rolled in by a gang | No stage asks for a crane, so no dearer way round one is needed |
| HM199 | **Others notice it while it is built, and no raid changes for it** [O, by card, 1 Jan 2027: "They know, and it changes no raid (Recommended)"]: visitors, satellites and traders tell of it, and its pane says who knows | Offered beside it: raiders may aim at it, as at the submarine; nobody notices |
| HM202 | 250 kg of iron from 370 kg of ore, 43 of limestone and **210 of charcoal**, with 4.7 kW and about 50 kg of slag; full on the fifth day | **Charcoal was 130.** The hearth's heat and the gas both come from it, and the sum does not close on less |
| HM203 | A quarter of an hour, about every seven hours; after eight hours untapped it blows softly and takes no ore | - |
| HM204 | About 25 kW of fire in gas is left for others, after the stoves | - |
| HM205 to HM207 | **One fitting, the lances, for either fuel**, chosen in the window: charcoal falls to 161 to 165 a day | One fitting, not one for each [A]: nobody would build both |
| HM208, HM209 | About four years at full blast, then a turnaround of about five days with up to eight builders | - |
| HM210, HM213 | The hearth sets below 1,100 °C. Its iron is broken out over the repair. The setting as designed | - |
| HM211 | "Power it first" on the furnace; a standby blower, an upgrade; banking | **From full blast the hearth lasts about 30 hours without power**; banked, about seven days; banked with power, for as long as there is charcoal, 42 kg a day |
| HM212 | A message at a day and at six hours, a letter once it has set, and the machines' alert | - |
| HM214 to HM217 | The converter: ten billets in **about four hours**, on 26 kg of oxygen, with 63 kg of scrap | **Longer than the hour designed**, with the pouring and a warming on 23 kg of charcoal: our iron is carried in cold |
| HM218 | The open hearth: ten billets in about 14 hours, half of it scrap, on furnace gas alone | - |
| HM221 | No radio noise of their own: they are motors and fire, and no arc | - |
| HM222 | Char, with D'thorga Industry | **Not briquettes** [A]: they crumble, and could not hold the charge up |

**Left open:** another mod's coal (HM223). A prisoner kept at the hearth came with the mercury hall (Framework 0.1056.0; HM172 in [the cell hall](cell-hall.md#as-built-the-mercury-hall-1-jan-2027)).

## The four questions, for the chain as a whole

- **Lets:** make iron from ore and steel from iron, by the tonne; turn wood into fuel and four chemicals; give every other
  unit of the works gas and heat.
- **Stops:** switching a furnace off like a lamp; making metal from nothing; running without charcoal.
- **Changes:** steel stops being only a thing dug up. Where iron lies, where wood grows and where oxygen is made start to
  decide where a colony builds.
- **Who notices:** the power net (blowers and the air plant), the forest, the roads and the towns that sell ore, the night
  (a tap and a blow light the sky), the region, and anyone planning to raid a place that plainly makes steel (fc-s14 and the
  attack kit's rules; nothing new is added here).

## Screens

No new window. The furnace and each steelworks has the plant's own pane [code]. The furnace's names these parts:
**Charge** (ore, fuel, flux, each in kilograms an hour), **Blast** (which stove is on, and its heat), **Hearth** (heat, iron
and slag held, time to the next tap), **Lining** (worn share, days left in the campaign at this rate), **Gas** (made, to the
stoves, to the main, flared). A figure says its unit and its time; state is a word beside any colour; an unlit furnace says
"not lit: it needs charge, a hot stove and somebody to light it" (lines 1, 2, 3, 5 and 7 of the seven for screens). Banking is a
step with its answer: the pane says "banked: holds for 6 days on 40 kg of charcoal" before the order is given (line 4). No keys.

## Settings

| Setting, as the window would show it [A] | What it does | Default | Why |
| --- | --- | --- | --- |
| A furnace gone cold loses its lining | HM210; off, it only takes days to warm | On | The owner's card: moderate risk, on at first |

The owner is told of it in the reply that delivers it. Ore rock on new maps has no setting: it follows the world's seed [O].

## Pictures

The furnace is the third trial of [picturing gargantuan things](huge-pictures.md) (HM91): drawn both ways, the owner picks, and
the way picked is the one built. **They picked the parts on 31 Dec 2026, on trial**: "We'll trial #A and see how that goes". The sheet is
`Things/BlastFurnaceParts`, laid out by `assets/phobos-chemistry/layouts/BlastFurnace.xml`, and the whole is `Things/BlastFurnace`. hm-s14.4 adds the stages
and the glow to its pieces. The retort (3 by 5), converter (5 by 5) and hearth (10 by 6) are ordinary pictures: `Things/CharcoalRetort`,
`Things/SteelConverter` and `Things/OpenHearth`. All four have a cutaway of that name under `Cutaways/`, and the goods are under `Goods/`.
Budgets: [huge-pictures.md](huge-pictures.md).

## Checked against the other designs

| Record | How it meets this | What changed there, in this commit |
| --- | --- | --- |
| `world/world-industry.md` (IN10, IN24 to IN30, and the line that the game has no coal, tin or lime of its own) | Goods are named only where an installed mod has them; mines are towns'; "which ore, from the world's seed" | One line added beside that rule: with D'thorga Chemistry's furnace, iron ore is such a good (HM191), and a mine of the player's own is not designed (HM197) |
| `archive/world-industry-slice-4.md` | "its metal is steel, not iron" | Nothing: HM192 keeps it |
| `chemistry.md` CH15 | Methanol also from wood heated without air | Nothing: it points to the hub already; HM189 is that |
| `chemistry-fine-chemicals.md` FC62, FC17 | Needs carbon; methanol from carbon dioxide and hydrogen | Nothing: HM189 names both uses |
| `archive/walk-in-machines.md` WR17 | The wood-gas tune kept for later | Nothing: the retort's gas is its source when that tune is built |
| `archive/strategic-submarine-yard.md` YD17 to YD23 | The overhaul in stages is a vehicle's | Nothing in the archive; HM209 asks for the same on a building |
| `vehicles/vehicle-low-loader.md`, `vehicle-excavator.md` | A furnace's bell as a load; the crane waits for something heavy | Nothing: both point to the hub's HM24 already. The low loader's record already holds the pointer the hub called owed |
| `machine-systems.md` MS21 | Stepped work has no user yet | Nothing: the leaching tank (fc-s20) is its first user, then the kettle (fc-s2), then the retort |
| The hub | HM65 to HM70, HM73; "hm-s14 after hm-s6" | The `after` on hm-s6 is taken off, with HM204's reason; the three answered cards are recorded |
| `config/designs/hm.json` | hm-s14 firm in nine pieces, after hm-s15 and hm-s1 | hm-s14.9 waits on hm-s10 by its `waits` words |

**Earlier owner choices kept:** the game's smelter (22 Nov 2026); intermediate parts over raw cost (19 Nov); honest data, not
dice (9 Dec): the ore's place is the world's seed, the pans' yield the weather. **Agent's lean not taken:** an arc furnace
alone; it stays hm-s8, a sketch, and melts scrap beside this chain.

## Thought through ahead

- **Speed.** Three looks for the furnace, one for each other unit. Nothing ticks for the lining but its wear at a look.
- **Power cuts.** HM211: the furnace is shed last and says how long it has. The converter stops between heats and loses nothing.
- **Strangers.** Works with no other mod: wood, limestone, mined steel. Rimefeller gives the supporting fuels, Industry the
  ore trade, each optional.
- **Other games.** The balance, the campaign and banking hold no game. A next game needs its own ore and fuel goods.
- **The game changing.** One new mineable rock placed at map making, by the game's own way of placing ores; no patch of its
  smelter or its steel.
- **Leaving a save.** Our rock and goods vanish with the mod; a map then has gaps where ore was, said in the README when built.

## Sources

- **Blast furnaces.** [Hot blast](https://en.wikipedia.org/wiki/Hot_blast), Wikipedia (stoves fired by the furnace's gas).
  ["Operation practices and campaign life of a blast furnace"](https://www.ispatguru.com/?p=3102), IspatGuru, and a review in
  [Metallurgical Research and Technology, 2000](https://www.metallurgical-research.org/10.1051/metal/200097040493) (the hearth
  ends a campaign; two to three months to reline). Read as search summaries.
- **Furnace gas.** [Blast furnace gas](https://www.wikipedia.org/wiki/Blast_furnace_gas), Wikipedia, and
  [a publisher's summary page](https://taylorandfrancis.com/knowledge/Engineering_and_technology/Chemical_engineering/Blast_furnace_gas),
  Taylor and Francis (make-up, heat value, volume for a tonne). Read as search summaries; the sources differ on the heat value.
- **Charcoal furnaces.** A paper in [Revista de Metalurgia](https://revistademetalurgia.revistas.csic.es/index.php/revistademetalurgia/article/download/1299/1312/1317)
  and one in [ISIJ International, 2010](https://www.jstage.jst.go.jp/article/isijinternational/50/1/50_1_81/_article)
  (Brazil's small charcoal furnaces; less slag). Read as search summaries, not in full: **which paper holds which figure was
  not checked**.
- **Wood heated without air.** [Simple technologies for charcoal making, chapter 11](https://www.fao.org/4/x5328E/x5328e0d.htm),
  Food and Agriculture Organization. [A study of 45 Indonesian wood species](https://doaj.org/article/3084c45384e54c2c934c253895540324),
  Jurnal Penelitian Hasil Hutan.

Every size, rate and day's figure in the game is authored for play. None of these sources endorses our mods.
