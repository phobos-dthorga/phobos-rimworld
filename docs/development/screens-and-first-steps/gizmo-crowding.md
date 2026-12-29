# Fewer buttons on the bar: folding and merging our gizmos (15 Dec 2026)

**Status (30 Dec 2026):** designed; one row built. **Built:** the guide's "?" in the corner of a machine's main button (GB7).
**Not built:** a folder button for each family, one button in place of one for each item, pins, small icons when room is short,
and the crowding report (GB1 to GB6, GB8). All eight cards are answered. **Waits on:** the owner's go; vehicles come first.

Asked for by the owner on 15 Dec 2026, answering card `ig-gizmo` of the in-game guide ([in-game-guide.md](in-game-guide.md), IG15):
"some method of either hiding gizmos under other gizmos, merging gizmos of similar functionality together with minimal loss of
features, or some mix thereof. I have been considering this for sometime anyway." The owner plays with about 360 mods.

## Read this first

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
