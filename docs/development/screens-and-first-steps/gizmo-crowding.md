# Fewer buttons on the bar: folding and merging our gizmos (15 Dec 2026)

**Status (31 Dec 2026):** the six cards are answered. **Built:** the counting tool (gb-s1), the count in the game (gb-s2), switches
on the Dashboard with their presets (gb-s3, gb-s6), one attack runs tile (gb-s4), and tiles by family for vehicles and the world map
(gb-s7). **Not built:** stations, masts, storage and growing zones (gb-s10). **Waits on:** a count in the owner's game before the bar
itself is looked at again (gb-s9), and a go for gb-s10.

Asked for by the owner on 15 Dec 2026, answering card `ig-gizmo` of the in-game guide ([in-game-guide.md](in-game-guide.md), IG15):
"some method of either hiding gizmos under other gizmos, merging gizmos of similar functionality together with minimal loss of
features, or some mix thereof. I have been considering this for sometime anyway." The owner plays with about 360 mods.

**Reopened by the owner on 30 Dec 2026**, with a picture of a parked V-22 Osprey under five rows of buttons: "We really need to do
something about the gizmo overload. I therefore propose a research and record purview for possible solutions, since what might work
for one thing could have a better solution for another." And: "This affects so many vehicles too, mainly because of our mods in
particular." By card the same day [O]: **reopen all eight old answers**; **ours first, with a fix of the bar itself researched as a
separate card**; judge by **a counting tool** and **a mock-up page**.

## As built (31 Dec 2026)

Framework 0.1035.0, Signals and Society 0.624.0, D'thorga Patches 0.72.0. The owner's words: "How about we start the command bar build, but as a new session?"

### How the cards were answered

| Card | Answer | In the owner's words |
| --- | --- | --- |
| `gb-switches` | On the Dashboard, one tile on the bar | "The chosen choice is the default but the user should always be given settings to customize how this is provided in manners like this, given just how much of other authored work we are trespassing over." |
| `gb-presets` | Yes, and I can save my own | "If it turns out to be too messy of a thing to manage in practice, simply go with the option, 'Yes, a few'." |
| `gb-weapons` | One Attack runs tile | |
| `gb-flight-orders` | Folders by family | Pages (GB15) and by state (GB13) were not chosen |
| `gb-bar-level` | Look again after ours are done | |
| `gb-first-build` | Everything chosen, in one build | |

Three more were asked in the session, with every option offered:

| Question | Chosen | The others |
| --- | --- | --- |
| How should the switches look on the Dashboard? | **Pictures with names**: three columns, a picture, a name and a mark each | Small pictures as before, coloured by state, the name on hover; let the player choose between the two |
| How far should the tiles reach in this build? | **Vehicles and the world map** | Vehicles on the map only; everything, stations and storage too |
| How fine should the settings be? | **One choice per group, plus pins** | One on/off setting, plus pins; per group, pins and each kind of vehicle keeping its own |

### What was built

- **A tile patches nothing.** Each button is wrapped in `Command_PhobosFolded` as it is made, through one extension,
  `gizmo.In(family, "id")`; the game itself merges buttons of one group into one tile, across several selected things too.
- **Fourteen families, each a Def** (`PhobosBarFamilyDef`, in `CommandBar.xml`), so another mod may add one or change a name.
- **A tile opens a list** with each button's picture, name, tooltip and tick; a greyed one stays, with its reason.
- **A preset presses the switches that differ, each by its own order**, so a refusal still holds and is counted in the message.
- **A count in the game** (GB10): dev mode's "Command bar: count buttons" writes every button of the selection to the log, with the
  mod that made it and the tile it is in. `python scripts/gizmo-count.py game` reads the latest.

| Tile | Holds |
| --- | --- |
| Switches | every switched load, windows and doors, idle to charge, transponder, bluffs, automatic chaff, smoke when hit, searchlight aim, a convoy's standing orders; under Jobs, a service, a diagnosis, a field fix, a refit |
| Attack runs | a run for each weapon, how runs are flown, stores loaded and dropped |
| Flight planning | missions, rounds, circles, stands, taxi, cut engines, dump fuel; hold, scout and escort on the world map |
| Drops and lines | parachute drops, low passes, ropes, the hoist, the fire tank and bucket |
| Cargo and loading | move cargo, ramps, chains, casualties, the sling's lift, bulk loading |
| Radio and radar | link, calls, cover, camera, radar scope, jamming, marking |
| Errands | supply runs, loops, following, gathering, delivering, mech link, a control station |
| Working gear | the tool arm, the winch, the generator's lead, a jammer mast, the rig's target, fuel cross-feed |
| Tank | compartment, contents, pumping, selling, dumping |
| Road work | bore, test hole, quarry, mast, relay, tipping, halts |
| Business here | contracts, trade, help, mail, depots, a boat's anchorage |
| Camp, Aboard, Workshop | bunks and sides; her window, rooms, watches and captain; fittings, bay, upgrade queue, purge |

**What stays on the bar** (GB3): take off, land, fly to, hold, set up, pack up, every Stop, Cancel and Break off, every emergency
(chaff and flares, put out fire, Mayday, medevac, smoke), and any button with a key of its own, since the game hears a key only for
a button it draws.

### Before and after

From `python scripts/gizmo-count.py`: the most our code could ever show on each, conditions not weighed.

| Host | Before | After |
| --- | --- | --- |
| An aircraft's flight orders | 36 | 17 |
| Any vehicle's systems (its loads came on top before, 6 to 14 of them; they are in the Switches tile now) | 21 | 9 |
| A convoy on the world map | 14 | 7 |
| An aircraft in flight on the world map: HF radio | 14 | 7 |
| An aircraft in flight on the world map: systems | 14 | 8 |
| A convoy's radio | 11 | 4 |
| A carried radar | 8 | 4 |
| A relay mast; a radio station; a relay post (gb-s10) | 12; 10; 7 | as before |

**These replace the figures of 30 Dec below.** The tool followed a method of the same name in another class, so it said 19 for a
convoy, 15 for flight HF and 14 for a carried radar. The parked Osprey's 60 tiles should come to about 27, an estimate by hand; the
count in the game settles it.

### The Dashboard, line by line

Held to the seven lines of phobos-modkit `rules/designs.md`; drawn with `tools/Previews/CommandBarScenes.cs` and looked at.

1. Its parts are named: **Switches** and **Jobs and windows**, beside the parts it had.
2. Nothing rests on colour: a tick is on, a dash is on but waiting, a cross is off, and the tooltip says it in words.
3. It has no figure but a count. A name too long for its cell ends in dots, and its tooltip has it whole; the drawing showed every name whole.
4. No steps, so no fourth line to meet. A preset says at once how many switches it changed and how many it could not.
5. A switch has one name in the tile's list, on the Dashboard and in a pin.
6. No keys of its own. A button with a key is never gathered.
7. A vehicle with no switch shows neither heading. Another faction's shows them to look at, and says whose it is.

**The four questions.** It lets the player see the few orders that matter, reach the rest in one more click, and set twenty switches
in one. It stops a bar where Take off is lost among heaters. It changes single-click reach for what moved, which a pin or a setting
gives back. Nothing outside notices: no save, no world, no other mod's button.

**Another faction's vehicle**: its switches are shown and cannot be pressed. A captured one is the player's like any other.

**Agent's choices, for the owner to revise**: the fourteen families, their names, order and reused pictures; the list of what stays on
the bar; the presets' names and what each touches (as parked keeps a fridge, a cold box and the night heater; all off does not);
presets never touch standing orders or jobs; pins are for every vehicle, not one kind; the Dashboard's width.

**Left**: stations, masts, power lines, storage and growing zones (gb-s10, with GB2's tapes and papers and GB5's pairs); pictures of
their own for the tiles; the bar itself, once a count is in (gb-s9).

## What to know first

- **The parked Osprey shows 60 tiles in five rows** (counted by hand from the owner's picture; seven sit under a tooltip and are
  not named). Nine are the game's, Vehicle Framework's or Combat Extended's (fuel, Start Engine, Launch, Deconstruct, Select
  similar, Cancel, three guns). **44 of those named are ours**, well past the 25 to 30 this record counted on 15 Dec.
- **About 22 of ours are switches**: 14 electrical loads (lights, heaters, radars, the fridge, the jamming pod) and eight more
  (automatic chaff, Diagnose, Service when possible, Idle to charge, Transponder, Refuel from cargo, Come home when out of
  ammunition, Systems schematic). A folder suits a switch badly: two clicks each time, and its state out of sight.
- **Every load's switch is already on the vehicle's Dashboard tab** (`ITab_VehicleDashboard.cs:262`, with Service and Fittings
  beside them), coloured by state and with the same click. The bar's copies are a second way in. **Taking them off the bar loses
  nothing but the single click**, and needs no new screen.
- **One answer for everything was the first design's weakness.** A switch, an order with a target, a per-item list and a Stop want
  different homes. The catalogue below gives each kind its own.
- **Counts are of two sorts, and only one is exact.** `python scripts/gizmo-count.py` reads our code: 421 places make a button (24
  dev-only), and each host's figure is the most it could ever show. What one vehicle really shows depends on its fittings and the
  conditions the game weighs, so **only a count taken in the running game is exact** (GB10, built 31 Dec 2026).
- **"What is possible stays in view" holds for every candidate** (phobos-modkit `rules/designs.md`): a button moved to a panel,
  a folder or a page is still listed there, greyed with its reason when it cannot be used.
- **No Workshop mod solves this on 1.7**, and five of the owner's mods already patch the bar's drawing. See
  [Other mods](#other-mods-30-dec-2026) and [The bar itself](#the-bar-itself-other-mods-buttons-too).

## The count (30 Dec 2026)

From `python scripts/gizmo-count.py` (our code only; worst case; dev-only left out of hosts).

| Kind | Places in our code |
| --- | --- |
| Switch (a toggle) | 72 |
| Action | 187 |
| Opens a menu | 53 |
| Opens a window | 44 |
| Asks for a target | 18 |
| Stop of something running | 17 |
| Emergency | 6 |
| Dev-only | 24 |
| Made one per item, inside a loop (no upper limit) | 14 |

**Switches our Defs declare come on top**: 58 loads with a switch, in 26 Defs (`gizmo-count.py loads`). Each loadout for aircraft,
boats and land vehicles declares six or seven (lights, work lamps, cab heater, climate control, air conditioner, night heater), and
14 fittings add one each (radar, searchlight, fridge, power outlet, direction finder, jamming pod, stereo, reading light).

| Host (one vehicle carries several) | Ours at most | Switches | Windows and menus | Actions |
| --- | --- | --- | --- | --- |
| An aircraft's flight orders (`CompPhobosFlight`) | 36 | 3 | 8 | 25 |
| Any vehicle's systems (`CompPhobosVehicleSystems`), before its loads | 22 | 12 | 2 | 8 |
| A convoy (`WorldObjectComp_PhobosVehicleCaravan`) | 19 | 1 | 3 | 15 |
| An aircraft in flight on the world map: HF radio | 15 | 3 | 6 | 6 |
| A carried radar | 14 | 3 | 4 | 7 |
| An aircraft in flight on the world map: systems | 14 | 2 | 1 | 11 |
| A relay mast | 12 | 0 | 5 | 7 |
| A convoy's radio | 11 | 0 | 5 | 6 |
| A radio station (`CompRadio`), before its window buttons from services | 10 | 1 | 5 | 4 |
| Power lines on the world map | 10 | 0 | 3 | 7 |
| A line pump, a transformer | 9 each | 0 | 4 | 5 |

**An aircraft is the worst because it stacks hosts**: flight orders, systems, loads, a carried radar, the sling, litters, the radio
and each gun's attack run. `gizmo-count.py host NAME` lists a host's buttons with the condition that shows each, file and line.

**The tool's limits** (it prints them): conditions are not weighed; other mods' and the game's buttons are not seen; a call it cannot
follow by name is missed (27 places are in no button method it could trace).

## The catalogue: a home for each kind

Each candidate says what it costs the player, what it needs built and whether it patches anything. None patches the bar but GB16.

| Row | Candidate | Suits | Costs the player | Needs |
| --- | --- | --- | --- | --- |
| GB11 | **Switches live on the Dashboard**, off the bar. One "Switches" tile stays, its corner saying how many are on, opening the Dashboard; a switch can be pinned back (GB4) | Loads and the other standing switches: about 22 of the Osprey's tiles become 1 | One more click for a switch; hotkeys never applied to these | Almost nothing: the Dashboard has them. Add the eight standing switches to it, and the tile |
| GB14 | **Presets for switches**: "Night running", "All off", "As parked", set in one click from the Switches tile's right-click or the Dashboard | Switches as a group; how they are really used | Nothing; it adds | A small rule and three or four presets a loadout may name. "Go quiet" is already one of this kind |
| GB12 | **One tile per gun**: its attack run, the runs' settings and "from the circle" in the gun tile's right-click and corner, not tiles of their own | Weapons: "Run: Nose gun", "Run: Belly gun", "Runs: short and dense" (one per gun, no limit) | A right-click to start a run, or one "Attack runs" tile with a menu | Our run buttons merged into one menu button; the corner mark (GB5) if on the gun's own tile, which is Vehicle Framework's, so the menu button is the patch-free way |
| GB1 | **A folder button per family** (the first design) | Errands, workshop, road work, business in town, mast fitting: buttons used now and then | One more click; a count in the corner | `Command_PhobosFolder` |
| GB2 | **One button with a list, in place of one per item** (the first design) | Tapes, papers, shops, mailbags, repairs by vehicle | None worth naming | Per case, small |
| GB13 | **By state**: a parked aircraft shows parked things, one in flight shows flight orders. Within the hide rule's "a state, its partner shown": a flight-only order is already hidden on the ground; this extends it to planning buttons in flight and to parked-only services | Aircraft: flight orders (36 at most) and parked services never needed together | Nothing, when the states are honest | A read of each button's states; mostly conditions |
| GB15 | **Pages on the bar, made of our own tiles**: Flight, Systems, Cargo, Weapons; the chosen page's buttons show, the rest fold to their page tile | A vehicle with several roles | A click to change page; what is on another page is out of sight | A page-tile class and a page for each button. More to build than folders, and the nearest to a strategy game's command card |
| GB5 | **Mode cycles and corner toggles** (the first design) | Pairs: automatic chaff in the corner of Chaff and flares; Aim searchlight and Searchlight ahead as one | None | The corner mark, built for the guide's "?" |
| GB17 | **A command window with search**, on a key: every button of the selection listed, typed to filter | Everything, as a second way in; the keyboard (the owner prefers it) | Nothing; it adds | One window reading the same buttons |
| GB4, GB6 | **Pins, and the squeeze to small icons** (the first design) | Whatever stays on the bar | Small icons lose their labels | As designed below |
| GB16 | **The bar itself**: scroll, pages or search for every mod's buttons | Other mods' buttons | See below | A patch beside five mods' |

**What stays on the bar** is still the first design's GB3: the main action, the Stop of anything running, an emergency, a hotkey, a
pin.

### What it would make of the parked Osprey

Worked from the picture's buttons by name, for the owner to judge on the mock-up page; never a measurement of the game.

| Step | Tiles |
| --- | --- |
| Today | 60 |
| Switches to the Dashboard (GB11) | 39 |
| Aim searchlight beside its switch on the panel | 38 |
| One tile for attack runs (GB12) | 36 |
| Four folders: flight planning, cargo and sling, radio and radar, workshop (GB1) | 27 |

Of the 27, nine are not ours, seven are the ones the picture hides, and 11 are ours. The figures are the mock-up page's own
(a private page of the owner's; its link is in the session's reply, not here).

### Which thing takes which

| Thing | Its crowd | Proposed [A] |
| --- | --- | --- |
| Every vehicle with a loadout | 6 to 14 load switches and up to 8 standing ones | GB11, GB14 |
| An aircraft | flight orders, runs for each gun, sling, radar | GB13, GB12, then GB1 for what is rare |
| A tanker, a rig or survey truck | tank and rig buttons, routes | GB1 (Tank, Set, Errands), GB5 for the pump modes |
| A convoy at a mast or a town | one per item, fitting buttons | GB2, GB1 |
| A radio station | about 13 window buttons | GB1 ("Radio room"), or one window with tabs where two already share a screen |
| Storage, growing zones | three toggles; up to six | The first design's one button with ticks |
| Transformer, line pump, jammer, bottle tap | 4 to 9 | GB5 |

## The bar itself: other mods' buttons too

The owner's card: research it honestly, apart from the rest.

- **Who is there now** (`scripts/query-patches.py who "GizmoGridDrawer.*"`, 30 Dec 2026): eight patches from five of the owner's
  mods. LFS UI Rethemed Main Bar (two prefixes and a finalizer on `DrawGizmoGrid`), LFS UI Rethemed Notifications (a transpiler on
  it), Dubs Mint Menus (a prefix on its click handling), Blueprints Forked and LFS UI Rethemed Architect (`DrawGizmoGridFor`).
- **What a fix would be**: a prefix on `DrawGizmoGrid` that takes the list of buttons and hands the game a shorter one (a page, a
  scroll window, or other mods' buttons gathered into folders by the mod that made them).
- **The cost**: it sits beside a transpiler and a scaler we do not own; each update of those mods or of the game can break it, and
  when it breaks, **the whole bar breaks, for every mod**. A fault there is the kind our rules call extreme.
- **The gain**: on the Osprey, about nine tiles. Our own are the crowd.
- **Agent's lean**: no. Mend ours first; look again only if the bar is still crowded after, and then as a small optional mod of
  its own, so removing it restores the bar.

## Other mods (30 Dec 2026)

Read with `scripts/workshop-research.py report`; none is in the owner's list. Named for what they show can be done, not suggested.

| Mod | What it does | State |
| --- | --- | --- |
| Scrollable Gizmos (Workshop 2838035829) | Scrolls the bar | Tagged to 1.6, last updated Jul 2025; five players asked for 1.7 since Nov 2026, with no reply from the uploader among the 50 newest comments |
| UI Not Included: Customizable UI Overhaul (2588873455) | A wide UI overhaul with a designator bar | Tagged to 1.6; the uploader wrote in Apr 2026 they were only taking notes |
| Gizmo Begone! (2021234555) | Hides chosen buttons | 1.2, on hiatus since Dec 2020 by its uploader's word |
| Spellbook | Said to gather some buttons into a second menu with search | **Unverified**: a web search's summary only; its page was not read |

## What real cockpits and other games do

Inspiration, labelled as such; nothing here is a fact about RimWorld.

- **A panel of switches, quiet when all is normal.** Airbus describes its "dark cockpit": lights show on the overhead systems panel
  only where an action is needed ([Airbus, A330neo cockpit paper](https://www.airbus.com/sites/g/files/jlcbta136/files/2021-10/A330neo-cockpit-commonality-with-A350-innovations.pdf);
  the link is as a web search returned it and was not opened by us). **Our inference**: switches belong together on a panel
  (GB11), and the one tile left on the bar should say only what is not as usual, as its corner count does.
- **A command card with pages**: strategy games give a unit a small fixed grid and put the rest one page down (our description of
  a common pattern, no source cited). GB15 is that.
- **A command palette**: editors list every command in one searchable window on a key. GB17 is that.

## Rows added on 30 Dec 2026

| Row | What | Slice |
| --- | --- | --- |
| GB9 | The counting tool, `scripts/gizmo-count.py` | gb-s1, **built** |
| GB10 | A count taken in the game: a dev-mode action that writes every button the bar shows for the selection, with the mod that made each, for the tool to read | gb-s2, **built** |
| GB11 | Switches live on the Dashboard; one Switches tile | gb-s3, **built** |
| GB12 | One tile for attack runs | gb-s4, **built** |
| GB13 | Buttons by state on aircraft | gb-s5, not chosen |
| GB14 | Presets for switches | gb-s6, **built** |
| GB15 | Pages on the bar | gb-s8, not chosen |
| GB16 | The bar itself | gb-s9 |
| GB17 | A command window with search | gb-s8, not chosen |

The first design's rows GB1, GB3, GB4 and GB6 are slice gb-s7; GB2, GB5 and GB8 are gb-s10. **Slices are in `config/designs/gb.json`.** GB10 comes first [A]: it
gives every later slice a true before and after.

**What a next game needs**: the report's shape (a thing, its state, its buttons by kind and by who made them) is game-free; only
the reader of the code and the in-game count are RimWorld's. The tool moves to phobos-modkit when a second game wants it.

**The four questions, for the catalogue as a whole.** It lets the player see what a thing is mostly used for, and reach the rest
in one more click from a place that makes sense for its kind. It stops a bar of five rows where Take off is lost among heaters.
It changes single-click reach for what moves, never whether it can be done. Nothing outside notices: it is drawing only, with
pins and the on/off choice kept in the mod's settings.

**Agent's choices here, for the owner to revise**: every row and slice number, the leans on the six cards, the estimate for the
Osprey, and the order (the count in the game first).

## The first design (15 Dec 2026), reopened

Kept whole. Its folders, per-item lists, pins, corner mark and squeeze are candidates in the catalogue above; its eight answers
stand as history until the new cards are answered.

### Read this first (15 Dec 2026)

- **Our mods are the crowd, on the things players use most.** Our code creates 315 buttons (22 of them dev-only). A player's aircraft
  in flight can show **about 25 to 30 of ours at once**, a tanker truck 22 to 28, a convoy at a relay mast 25 or more, a radio station
  15 or 16, before any other mod adds its own. Full counts are in [What we add today](#what-we-add-today).
- **Folding is not hiding.** The shared rule "what is possible stays in view" (phobos-modkit `rules/designs.md`) still holds: every
  folded button is still listed in its folder's menu, **greyed out with its reason** when it cannot be used, and the folder's tooltip
  names what it holds. Only buttons the rule already lets us hide (gear not fitted, a state's partner, a setting switched off) stay
  hidden, inside a folder as on the bar.
- **We never patch the button bar itself.** Two of the owner's mods already do: LFS UI Rethemed Main Bar scales it (two prefixes and
  a finalizer on `GizmoGridDrawer.DrawGizmoGrid`), and LFS UI Rethemed Notifications rewrites it (a transpiler). Blueprints Forked and
  LFS Architect patch `DrawGizmoGridFor`. Everything proposed here lives **inside our own button classes**, which those mods already
  draw like any other (read with `scripts/query-patches.py who`, 15 Dec 2026).
- **The game already has every piece we need**, read from its 1.7 code with `scripts/query-code.py`:
  - a **right-click menu on any button** (`Gizmo.RightClickFloatMenuOptions`; vanilla uses it on the hide-zone toggles and the
    mechanitor's control group);
  - **one button acting for a whole selection** (`Gizmo.ProcessGroupInput`; Odyssey's atmospheric heater uses it);
  - **merging the same button across several selected things** (`Command.GroupsWith`: same label, icon, hotkey and `groupKey`, or a
    shared `groupKeyIgnoreContent`);
  - **squeezing to small icons** when the bar passes two rows (`Command.shrinkable`; only abilities use it in vanilla);
  - **float-menu entries that keep an icon, a tooltip, a greyed reason and a drawn tick** (`FloatMenuOption.iconTex`, `tooltip`,
    `Disabled`, `extraPartOnGUI`).
- **Performance**: a folder builds its menu only when clicked. Each frame it does what our buttons do today, and draws one tile where
  it used to draw many, so it should cost slightly less. A real recording decides (the radio rule "performance first" applies to
  the radio families).
- **What it cannot fix**: other mods' buttons. Vanilla's shrink (GB6) squeezes theirs only if they opt in.

## The four questions

- **What it lets the player do**: see the few buttons a thing is mostly used for at a glance, reach the rest in one more click from
  a labelled folder, and choose which folded buttons to pin back on the bar.
- **What it stops**: a bar of three or four rows where the one button wanted (Land, Stop, Put out fire) is lost among switches.
- **What it changes**: buttons that live in a folder lose their tile, their single-click reach and their hotkey slot. The design
  keeps on the bar anything a hotkey, a fight or an emergency needs (GB3).
- **What outside it notices**: nothing in the world and nothing in the save. Folding is drawing only. Pins are kept in the mod's
  settings, so removing the mod leaves saves untouched.

## How the game and other mods group buttons

| Way | Where it is used | What it does | Fits us? |
| --- | --- | --- | --- |
| Same button over a selection (`groupKey`, default label and icon match) | Every vanilla command | Select ten heaters, see one "temperature" button acting on all | Already happens for most of ours. Buttons with a label per item (one per load, per wallet) never merge |
| One action for a whole group (`ProcessGroupInput`) | Odyssey atmospheric heater | One click runs once for the group, not once per thing | For "Request service" and the like over many vehicles |
| Right-click extras on a main button | Hide-zone toggles, mechanitor control group | Left click does the usual thing; right click lists the rest | Hidden unless the player knows: needs a corner mark |
| A button that opens a menu | Vanilla fuel target, our camp sides, radar jam mode, computer jobs | One tile, many choices | **Yes: our folder** |
| A mode-cycle button | Our Yagi aiming, transformer modes, camp side | One tile steps through states | Yes, for pairs and small radio groups |
| A small toggle drawn inside another button | Vanilla Expanded Framework's "integrated toggle" (a transpiler on `Command.GizmoOnGUIInt`, for weapon auto-use) | Two buttons share one tile | **Yes, without patching**: our own command class can draw its corner itself |
| Squeeze to small icons when the bar overflows (`shrinkable`) | Vanilla abilities | Past two rows, they become 36-pixel icons without labels | **Yes**, always on, for our folders and pinned buttons (GB6) |
| Nested menus | Float Sub-Menus (kathanon), in the owner's list; Searchable Menus adds a search box | Menus within menus; type to filter | Only as an optional extra: players without it must lose nothing |

No mod in the owner's list, or among the 30 public sources we keep, folds another mod's buttons. A general "gizmo folder" for every mod
would mean patching the bar the LFS mods already patch, so this record keeps to our own.

## The proposal

### GB1 · A folder button, one per family

One command class of ours, `Command_PhobosFolder` (PhobosFramework, the shared library every mod of ours loads). It holds a list
of our ordinary commands and draws one tile:

- the family's own icon and label ("Switches", "Errands", "Radio room", "Workshop", "Road work", "Business in town");
- a count in the top-right corner (`TopRightLabel`): how many inside can be used now, out of how many it holds;
- a tooltip listing every button inside, with greyed ones and their reasons;
- left click opens a float menu: each entry with its own icon, label and tooltip. **A greyed one stays, with its reason**; a toggle
  shows its tick (`extraPartOnGUI`); an entry that targets (aim the searchlight) starts its targeter as the button did;
- the folder greys only when everything inside is greyed, and says why; it never vanishes while any entry inside would show.

Folders merge over a selection like any button: select three trucks and "Errands" acts on all three, as their separate buttons did.

### GB2 · One button in place of one per item

Buttons made one per held item have no upper limit. These become one button opening a list, the per-item choices inside:

| Today | One per | Becomes |
| --- | --- | --- |
| Tapes on a bookcase (`PhobosTapes.cs:132`) | tape wallet | "Tapes" opening the tape window at that shelf |
| Papers on a bookcase (`Window_PapersAndFolders.cs:339`) | folder | "Papers" opening the papers window at that shelf |
| World post at a town (`WorldPost.cs:529`), code books (`CodeBooks.cs:191`), mailbags (`Mailbags.cs:142`), contract cargo (`WorldObjectComp_PhobosContract.cs:136`), town shops (`TownShops.cs:144`) | affair, book, bag, cargo, shop | "Business in town" |
| Caravan repair (`CaravanComp.cs:147`) | vehicle | "Repair" listing the vehicles |
| Electrical loads (`CompPhobosVehicleSystems.cs:4289`) | load | inside "Switches" |
| Radar job pictures (`RadarJobView`) | picture | "Pictures" |

### GB3 · What stays on the bar

A button stays on its own tile, never in a folder, when it is:

1. **the thing's main action** (Take off on a parked aircraft; Fly to and Land in flight; Set up on a camp vehicle);
2. **the Stop of something running** (the errand, the round, the winch, the pour), so a player can always halt it in one click;
3. **for an emergency or a fight** (Put out fire, Salvo, Dive, Pop smoke, Medevac);
4. **bound to a hotkey**, or vanilla's own (copy and paste settings, flick);
5. **pinned by the player** (GB4).

Everything else of ours goes in its family's folder. Families, from the inventory (file and line are in the inventory below):

| Folder | Holds | On |
| --- | --- | --- |
| Switches | electrical loads, windows, idle-to-charge, searchlight, transponder, IFF bluff, emission control, auto-salvo, smoke when hit | every vehicle with a loadout |
| Workshop | field fix, diagnose, request service, fit, go to bay, jump-start, purge, fire-tank fill | vehicles |
| Errands | routes (6), supply runs (3), rounds, field run, gather, deliver, drive back, remote drive, mech link (the running one's Stop stays out) | vehicles |
| Flight orders | hold, circle, circle settings, cut engines, water pass, rope, hoist, stop lines | aircraft in flight (Fly to and Land stay out) |
| Drops | drop pass, LAPES, drop here | aircraft with an airdrop kit |
| Tank | compartment, contents, the three pump modes (as one mode cycle inside), treatment | tankers |
| Set | generator lead, battery drive, jam mode; rig overdrive, long range, target | generator and rig trucks |
| Road work | bore, test hole, quarry, tip, grit, survey halt, mast, survey | convoys |
| Radio room | calls, mail, joint research, sky map, telescopes, band places, air zone, passive scope, orders, unplug (signal bars and the rare call stay out) | radio stations |
| Fit to mast / Take from mast | backbone, data relays, second radios, generators, ground stations, mail places, pulse | a convoy at a relay mast |
| Business in town | GB2's town items, joint journeys and asks, client states, identity return, bulk sale and order | a convoy at a town |
| Who may take | belts may take, vehicles may load, vehicles may unload | every storage building and stockpile |
| Field care | machine-worked, hands may help, mulch, feed, lime, test | every growing zone |

Small pairs become one mode cycle or one button with right-click extras instead of a folder: the bottle tap's two plus-and-minus pairs,
the jammer's turn left and right, the transformer's three cycles, the unplug pair.

### GB4 · The player's own choice

- **Pin**: right-click an entry in a folder and choose "Keep on the bar"; right-click a pinned button and choose "Put back in the
  folder". Pins are kept per kind of button (not per thing), in the mod's settings.
- **One setting**, "Fold our buttons into groups", on by default: off lays every button out as today.

### GB5 · The small corner mark

A tile of ours may carry one small second button in its corner, drawn by our own command class (no patch; VE Framework's integrated
toggle shows players already read it). It has two uses: **the Guide** (GB7), and a toggle that belongs with its action
(auto-salvo in the corner of Salvo).

### GB6 · Vanilla's squeeze, always on

Our folders and pinned buttons are marked `shrinkable` (the owner's answer: always on), so once the bar passes two rows vanilla draws
them as 36-pixel icons without labels; their tooltips still say what they hold. Free and patch-free. **Buttons GB3 keeps on the bar
for a crisis (the main action, a Stop, an emergency) are never marked**, so they keep their full tile and label when it matters most
(agent's default). With folding switched off (GB4), every other button of ours is marked instead.

### GB7 · Where the Guide goes

The planned Guide (in-game guide IG15, the owner's yes for the dozen most complex machines) takes **no tile of its own**: a small
"?" in the corner of that machine's main button or first folder (GB5), opening the D'thorga Guide at that machine's page. The key
press and the info-card button (IG6, IG7) stay the other ways in.

### GB8 · Where it lives, and what a next game needs

The folder, the corner mark and the pin store are RimWorld engine code, so they go in PhobosFramework (this game's library), not
phobos-modkit. **What a next game needs**: the GB3 rules and the family table as data (a small JSON beside each mod), and its own
folder widget; a check in the kit could then report any thing showing more than a set number of our buttons at once.

## What we add today

From a read of every button in `src/` (15 Dec 2026). "Ours at once" is the worst realistic case in normal play, before any other mod.

| # | Thing | Ours at once | Notes |
| --- | --- | --- | --- |
| 1 | A player aircraft flying on the map (any mod's, with a loadout) | about 25-30 | systems block, about 12 flight orders, rounds, sling, litter, radar, radio |
| 2 | A tanker truck with a route kit | about 22-28 | systems block, hitch, camp, six tank buttons, supply runs, up to six route buttons |
| 3 | A convoy at a relay mast (world map) | 25 or more | repairs per vehicle, road work, radio, up to about 12 mast buttons |
| 4 | A radio base, HF or coast station | 15-16 | about 13 window buttons, upgrades, tapes |
| 5 | A survey or rig truck | about 18-22 | rig and generator buttons |
| 6 | A convoy visiting a town | 10-20, no upper limit | one per shop, cargo, affair, code book and mailbag |
| 7 | A truck with a generator set and jammer | about 18 | |
| 8 | A growing zone (vanilla's) | up to 6 | |
| 9 | A transformer | 5 | |
| 10 | Jammer, bottle tap, recon satellite | 4-5 each | |

**Added to things that are not ours**, so they stack on other mods' buttons: every pawn (patient preferences, handheld radio, laptop,
tapes), every vehicle with a loadout (VVE's and others'), every storage building (three toggles), every stockpile and growing zone,
every bookcase (one per wallet and folder), every humanlike corpse, every building that takes bodies, and settlements and caravans on
the world map.

**Already grouped**: the Yagi and transformer mode cycles, jam mode, ground station and mast generator fitting, field-run areas,
computer jobs, tape playing, camp sides and the waste trailer's "empty at". **No button of ours sets `groupKey`** or overrides
`GroupsWith`; two opt out of merging (`TankGizmos.cs:62`, `ParkedRadio.cs:73`).

## Rows

| Row | What | Slice |
| --- | --- | --- |
| GB1 | `Command_PhobosFolder`: one tile, a menu keeping icons, ticks and greyed reasons | 1 |
| GB2 | One button in place of one per item | 1 |
| GB3 | The rules for what stays on the bar, and the family table | 1 (vehicles), 2 (world map, radio), 3 (the rest) |
| GB4 | Pins and the one setting | 1 |
| GB5 | The corner mark | 2 |
| GB6 | `shrinkable` always on, for folders and pinned buttons | 1 |
| GB7 | The Guide in the corner | **built** in Framework 0.870.0, at the top left ([as built](in-game-guide.md#easy-to-find-as-built)) |
| GB8 | Family data, and a kit report of crowded things | 3 |

## Slices

1. **The folder, pins, per-item buttons and the squeeze** (GB1, GB2, GB4, GB6), first on vehicles, the most crowded (GB3's vehicle families).
2. **World map and radio**: convoys at towns and masts, radio stations; the corner mark (GB5).
3. **Everything else**, the family data and the crowding report (GB8).

## The owner's answers (15 Dec 2026, by card)

| Card | Question | Answer |
| --- | --- | --- |
| `gz-approach` | How should our mods cut their buttons? | **Folders, one per family** (GB1) |
| `gz-per-item` | One button with a list in place of one per item? | **Yes, one button each** (GB2) |
| `gz-on-the-bar` | Which buttons stay on the bar? | **Main action, Stops, emergencies, hotkeys and pins** (GB3) |
| `gz-player-choice` | How much say does the player get? | **Pins plus one on/off setting** (GB4) |
| `gz-shrink` | Vanilla's squeeze to small icons? | **Always on** (GB6), not the agent's lean of a setting off by default |
| `gz-guide` | Where does the Guide go? | **A small "?" in the corner of the main button** (GB7) |
| `gz-storage` | One "Who may take" button on every storage building? | **One button with three ticks** (GB3) |
| `gz-first-slice` | Which things first? | **Vehicles** (slice 1) |

**What the answers change** (agent's reading): only GB6. It is always on and moves into slice 1, since it costs nothing to build;
crisis buttons are left out of it so they keep their labels. The rest match the design as written.

**Agent defaults not asked**: the folder names in GB3, the count in the folder's corner, leaving crisis buttons out of the squeeze
(GB6), and keeping vanilla's own buttons (copy, paste, flick) untouched.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (23 Dec 2026):** only GB7, the guide's "?" in a main button's corner, is built (Framework 0.870.0); the rest is not. The owner answered all eight cards the same day ([below](#the-owners-answers-15-dec-2026-by-card));
the rest waits for the owner's go.
