# The C-130's hold and airdrops beside ours (22 Dec 2026)

**Status (22 Dec 2026):** a study; no code or Def changed. The two holds and the two airdrops do not clash. One fault of ours was found
(HD1) and one small one of the author's (HD2). Four cards wait for the owner.

The owner asked for it on 22 Dec 2026: "Go ahead and study the C-130's airdrops beside ours but as a new session". It answers row NM3 of
the [new-mods review](new-mods-review-2026-12-07.md).

**How to read it:** **[code]** read in code on 22 Dec 2026 with `scripts/query-code.py` and `scripts/query-patches.py`; **[I]** our
inference. Nothing here was watched in the game. Decompiles stay in `.local/` and are described in our own words.

- **The mods:** Transport Aircraft: C-130 Hercules (`potemkinvillager.c130hercules`, Workshop 3852203901, build of 18 Dec 2026), which
  also holds the C-295, and Supplemental Framework for VTOL Vehicle (`potemkinvillager.vtolsupplemental`, 3850384375, build of
  22 Dec 2026, labelled 05i).
- **Ours:** the [hold and its tab](vehicle-hold-tab.md), the [airdrops](airdrop.md), and the loadouts in
  `mods/PhobosVehicles/Mods/C130Hercules`.

## Read this first

- **Nothing is lost, doubled or refused between his hold and ours.** NM3 inferred that both change Vehicle Framework's crew and cargo
  lists. They do not: no method where both change the same list was found.
- **There is no LAPES drop in his mods.** NM3 said there was; that was wrong. Our LAPES accident rule has nothing of his to apply to.
- **HD1, a fault of ours: a vehicle in his hold weighs nothing in our engine model.** The C-130 and C-295 have flown as if the hold were
  empty since our loadouts gave them engines (Vehicles 0.160.0, 17 Dec 2026). The C-17 had the same fault, and its loadout fixes it.
- **Our Hold tab does not appear on his aircraft.** Do not simply switch it on: its Unload button does not know his flight, and would
  set the vehicle on the ground under an aircraft in the air. No player can meet this today, since the tab is not there.
- **His drops are kinder than ours**: no wind, free parachutes, and a healthy person is never hurt.
- **His drops work only over an open map.** Ours can also drop on the world map, so ours could be added there without touching his.

## Which copy of his code runs [code]

The Supplemental Framework now carries its own copy of the C-130's hold and airdrop. At start-up it removes the C-130 mod's own patches
and swaps its components, so the running ones are `VTOLSupplemental.Roles.CompVehicleBay` and `CompAirdrop`. With that switched off in the
framework's settings they are `C130Hercules.CompVehicleBay` and `CompAirdrop`. Both save under the same keys. **Anything we add must name
both.** The framework's copy is new in the build of 22 Dec; the builds of 7 and 17 Dec did not have it.

## His hold [code]

| | C-130 | C-295 |
| --- | --- | --- |
| Needs the upgrade | Cargo Configuration and Vehicle Airlift | Its own upgrade of the same name |
| Takes | One player vehicle, 2 by 6 cells | One player vehicle, 2 by 4 cells |
| Weight limit | Spare cargo capacity, by Vehicle Framework's own mass figure | The same |

- A framework setting, off by default, allows vehicles three cells wide.
- It refuses aircraft, launchers, a vehicle with a bay of its own, and one towing a RimThunder trailer.
- The vehicle is driven or winched up the ramp. **Its crew stay in their seats inside it.**
- The held vehicle's mass, cargo and people come off the aircraft's cargo capacity.
- If the aircraft is destroyed on a map, the vehicle is put down beside it (and destroyed too if the aircraft was killed). Off a map it
  goes with the aircraft, as ours does.
- **It weighs by Vehicle Framework's figure, not ours.** That was NM3's added question. Our own holds use real kilograms since
  [LL16](vehicle-low-loader.md). A Fossor is 21,300 kg to us and 760 to him, so by weight his hold takes one with ease.

## His airdrop [code]

- **Where:** over an open map only, flying on his own on-map flight. The player drags a line and the aircraft makes its passes, with a
  loadmaster aboard. Cargo, people (prisoners too) and the vehicle are chosen separately. The C-295 also drops flares.
- **Parachutes** are a switch, free and unlimited. Switched off, cargo falls free, loses 20 to 60% of its condition and crushes what it
  lands on; prisoners are pushed out, and about three in four die.
- **Landing places:** never on roofs or in fog. A vehicle looks for clear ground within 12 cells. If there is none it is placed where it
  came down, which could overlap a wall.
- **If the map closes during a fall:** the game counts people inside a falling load, so they keep the map open. Cargo falling alone goes
  with the map, as cargo lying on the ground would.
- **Guns against parachutes:** his falling loads are plain skyfallers, so Combat Extended's and InterRim Ballistic Missile's close-in guns
  do not shoot at them. The aircraft itself can be shot.

### His drop beside ours

| | His | Ours |
| --- | --- | --- |
| Wind | None; lands within 2 cells | Drifts with the wind; crews release upwind; scatter grows with the drift |
| Parachutes | Free, unlimited, a picture that fades | Packed at a rigger's table, recovered, repacked |
| People hurt | Only if Moving is under 75%: 25% chance of a leg injury | 5.3 in 1,000, raised by night, wind, heavy kit and first jumps |
| Vehicles | Always land safely | 2 in 100 land hard |
| Crew inside a dropped vehicle | Always allowed | A setting, off by default |
| LAPES | None | Yes, from our own flight |
| World map | No | A map, a caravan, a depot, or a gift |

## Methods both sides patch [code]

| Vehicle Framework or game method | His | Ours | Clash? |
| --- | --- | --- | --- |
| `VehiclePawn.TryAddPawn` | Refuses his aircraft in the air | Refuses aircraft on our flight; makes room for a visitor | No: different aircraft |
| `VehiclePawn.DisembarkPawn` | Refuses in the air on his flight | Submarines only | No |
| `VehiclePawn.DisembarkAll` | His safe version in the air | Watches only, for the log | No |
| `Pawn.GetChildHolders` | Not patched | Lists our own sling, litter, hitch and hold | No: his bay is not in it |
| `PawnsFinder`, caravans and transporters | Adds people inside the held vehicle | Adds passengers booked on a passage | No: different people, and he checks for repeats |
| `LaunchProtocol.GetArrivalOptions` | Rebuilds a fixed-wing aircraft's list | Adds attack, land-here and airdrop choices | **Partly**, below |
| `VehiclePawn.GetGizmos` | His buttons | A claim button on others' vehicles | No |
| `VehiclePawn.Destroy`, `Kill` | Puts the held vehicle out | Hulls, our own vehicles, access | No |

Only his mods patch `VehiclePawn.GetStatValue` (cargo capacity) and `VehicleRole.Slots`. Nobody patches `VehiclePawn.RemovePawn`,
`AllPawnsAboard` or `VehiclePawn.GetChildHolders`.

- **The one overlap:** his framework rebuilds the list of places a fixed-wing aircraft may fly to, keeping only its own kinds. Our
  [attack and land-here choices](aircraft-destinations.md) are added earlier, so they drop out for his aircraft **[I]**. His own sortie,
  raid and visit choices cover the same ground. Our airdrop choices are added last, so they would survive.
- **Never add his bay to our `Pawn.GetChildHolders` patch.** People in a held vehicle would then be on two of the game's lists, and could
  be counted twice **[I]**.
- **One gap in theory:** his drop takes a person from their seat before putting them in the parachute load. If that failed in the air,
  they could not be seated again. Nothing was found that makes it fail.

## What our Hold tab shows [code]

Nothing: the tab is added only where a design has our hold, or names another mod's in its airdrop extension or loadout. His own button
and inspect line show the vehicle.

**HD1 and the tab share one switch.** Naming both of his bay types in the loadout's `heldMassComps`, as the C-17's does, makes the engine
model weigh the vehicle and also shows the tab. A fix therefore needs three parts together:

1. Both bay names in the two loadouts.
2. `VehicleHolds.UnloadRefusal` asking `OnMapFlight.Airborne`, which knows his flight. Today it asks only about ours.
3. `Powertrain.MaxGrossKg` ignoring what his bay takes off the cargo capacity. It uses the capacity left after his cut, so a held vehicle
   already lowers our heaviest weight for the aircraft by his small figure. With the real weight added, it would count twice.

**What the player would notice:** a heavy vehicle burns more fuel and lowers the cruising height, and a very heavy one could be refused a
leg over high mountains. Empty C-130, half its fuel and a Fossor come to about 66 tonnes, against our heaviest of about 64. How his on-map
flight behaves at such a weight was not studied.

**Our own trailers:** a vehicle driven into his bay takes along the trailer of ours it tows, held by the hitch, and sets it down when it
comes out. It is not lost, but his limit does not count it **[I]**. Our own hold refuses this.

## Could our rules apply to his drops?

| Rule | Possible? | What it needs |
| --- | --- | --- |
| Wind | Yes | One patch on the private method that releases each load, moving where it lands. In 13 knots a jumper would scatter about 7 cells, against his 2 **[I]** |
| Landing injuries, hard landings | Yes | Patches on his two landing methods, and parts of our landing code opened up |
| Packed parachutes | Yes, with more work | Counting and using them from the cargo, and refusing a drop without them |
| LAPES accidents | **No** | He has no LAPES |

The wind and landing hooks must name both copies of his code, and he changes that code often: three framework builds in our archive for
December. Each update could break them.

**Our world-map drops** onto a tile, a depot or a town need no flight of ours, so they could sit beside his map drops with no load handled
twice. "Airdrop on" an open map must stay his, since that needs our own on-map flight. Two things to settle first: our drop would throw out
his **loadmaster** (that role counts as a passenger to us), and it uses packed parachutes.

## The four design questions

For the parts recommended here: the hold weighed and shown, then world-map drops.

| Question | Answer |
| --- | --- |
| What does it let the player do? | See and unload a held vehicle in the same tab as every other aircraft; supply a caravan, depot or friendly town from a C-130 |
| What does it stop? | Hauling a heavy machine at no cost in fuel or height; dropping on the world map without packed parachutes |
| How does it change what they do? | Weight and route matter when airlifting; the C-130 becomes a supply aircraft away from home |
| What outside it notices? | Fuel use and route planning; a town receives a gift; a depot or caravan appears on the world map |

**Risk:** weighing the hold is low. World-map drops carry our existing landing risk, which already has its setting.

## Faults found

| # | Whose | Fault | Suggested |
| --- | --- | --- | --- |
| HD1 | Ours | A vehicle in the C-130's or C-295's hold weighs nothing in our engine model | Fix, with the three parts above (card `hd-weigh-hold`) |
| HD2 | His | With both of the C-295's Anomaly upgrades fitted it has 7 passenger seats instead of 8: the seat patch is in both of his mods, and his framework's take-over does not remove the first | **Left to him** (owner, 22 Dec 2026, card `hd-seat-report`: "Leave it"): no report is drafted |

## Options

| | Option | Gains | Costs |
| --- | --- | --- | --- |
| A | **Leave his drops to the author** | Nothing to maintain; his balance stays his | No wind; free parachutes |
| B | Our wind and landing rules on his drops, behind a setting that starts off | His drops feel like ours | Hooks on private code he often changes |
| C | Replace his drop with ours | One set of rules | Loses his passes, prisoner drops and flares; two flight systems on one aircraft |
| D | Add our world-map drops beside his | Something new, with no overlap | The loadmaster and parachute questions above |

**Recommended [agent's choice]:** fix HD1, keep A for his map drops, and take D as a later slice.

## What a next game would need

The method carries over: list the methods each mod patches, then compare only the ones both touch. `query-patches` is RimWorld's; the rule
that a held vehicle must weigh something in its carrier is any game's.

## Questions for the owner

In `config/decisions.json`: `hd-weigh-hold`, `hd-his-map-drops`, `hd-world-drops`. Answered and done: `hd-seat-report` (row HD2).
