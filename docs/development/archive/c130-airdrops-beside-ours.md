# The C-130's hold and airdrops beside ours (22 Dec 2026)

**Status (22 Dec 2026):** studied, and **HD1 is fixed** (Framework 0.854.1, Vehicles 0.171.1; [as built](#hd1-as-built)). The two holds and
the two airdrops do not clash. HD2, a small fault of the author's, is left to him. **Our world-map drops
are built** (Framework 0.855.0, Vehicles 0.172.0; [as built](#world-map-drops-as-built)). **Our wind and landings on his map drops are
built**, as a setting that starts off (Framework 0.857.0; [our rules on his drops](#our-rules-on-his-drops)). No answer waits.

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
- **HD1, a fault of ours, fixed: a vehicle in his hold weighed nothing in our engine model.** The C-130 and C-295 flew as if the hold were
  empty from our loadouts gave them engines (Vehicles 0.160.0, 17 Dec 2026) to 0.171.1. The C-17 had the same fault, and its loadout fixes it.
- **Our Hold tab now appears on his aircraft**, and its Unload knows his flight, so nothing is set down under an aircraft in the air.
- **The weight costs less than this study first said**: with every engine running, almost nothing ([the figures](#what-the-weight-costs)).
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
  [LL16](../vehicles/vehicle-low-loader.md). A Fossor is 21,300 kg to us and 760 to him, so by weight his hold takes one with ease.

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

- **The one overlap in the choices:** his framework rebuilds the list of places a fixed-wing aircraft may fly to, keeping only its own kinds. Our
  [attack and land-here choices](aircraft-destinations.md) are added earlier, so they drop out for his aircraft **[I]**. His own sortie,
  raid and visit choices cover the same ground. Our airdrop choices are added last, so they would survive.
- **Never add his bay to our `Pawn.GetChildHolders` patch.** People in a held vehicle would then be on two of the game's lists, and could
  be counted twice **[I]**.
- **One gap in theory:** his drop takes a person from their seat before putting them in the parachute load. If that failed in the air,
  they could not be seated again. Nothing was found that makes it fail.

## What our Hold tab shows [code]

Before the fix, nothing: the tab is added only where a design has our hold, or names another mod's in its airdrop extension or loadout. His own button
and inspect line show the vehicle.

**HD1 and the tab share one switch.** Naming both of his bay types in the loadout's `heldMassComps`, as the C-17's does, makes the engine
model weigh the vehicle and also shows the tab. A fix therefore needs three parts together:

1. Both bay names in the two loadouts.
2. `VehicleHolds.UnloadRefusal` asking `OnMapFlight.Airborne`, which knows his flight. Today it asks only about ours.
3. `Powertrain.MaxGrossKg` ignoring what his bay takes off the cargo capacity. It uses the capacity left after his cut, so a held vehicle
   already lowers our heaviest weight for the aircraft by his small figure. With the real weight added, it would count twice.

### HD1 as built

Built on the owner's card `hd-weigh-hold` of 22 Dec 2026, "Weigh it and show it" (not chosen: weigh it without the tab; leave it).

- **Both loadouts name both bay types.** Only one is ever on an aircraft, so nothing counts twice.
- **`VehicleHolds.UnloadRefusal` asks `OnMapFlight.Airborne`**: our flight first, then his. The Osprey, C-27J and C-17 answer as before.
- **`Powertrain.MaxGrossKg` reads the cargo room from Vehicle Framework's stat handler** [agent's choice, instead of adding his figure
  back]. His cut is a patch on `VehiclePawn.GetStatValue`, which only passes the handler's figure on, and only his two mods patch it
  (`query-patches.py`, 22 Dec 2026). So both copies are covered with nothing of his looked up, and every other aircraft reads as before.
- **Unloading from our tab leaves his bay right** [code]. Every 60 ticks he looks at what the bay holds and corrects the cargo room, so
  after our Unload it is right within a second of play (not while paused). His loading steps cannot clash: while a vehicle is on its way
  in or out, his bay is empty, so our tab has nothing to unload.
- **His on-map flight takes no account of weight** [code], ours or his. A very heavy aircraft takes off, flies and lands as an empty one.
  His launch check compares the cargo with the room left, by Vehicle Framework's figures.
- **Left as it is:** his own button also refuses while the aircraft taxies or its engines spool up or down; ours refuses only in the air.
- `tests/test_named_holds.py` holds the three parts together. Test rows 2975 and 2976.

#### What the weight costs

Our cruising rule with the aircraft's real figures, 250 kg of crew, and the airlift upgrade's 9,000 kg (C-130) or 5,100 kg (C-295) of
cargo room. Both cruise at 6,100 m. A route needs the ceiling 600 m above the highest mountain on it.

| Aircraft, load, fuel | All engines | Half the engines |
| --- | --- | --- |
| C-130, 15 t, full | Ceiling 9,400 m; no extra fuel | 5,965 m; 1% more fuel for the distance |
| C-130, Fossor (21.3 t), half | 9,800 m; none | 6,400 m; none |
| C-130, Fossor, full | 8,800 m; none | 5,300 m; 5% more |
| C-295, 8 t, full | 8,200 m; none | 4,600 m; 8% more |
| C-295, Fossor, full | 4,900 m; 7% more | 1,100 m; 30% more, and most hills close the route |

**This corrects the card and the first version of this record**, which said a heavy vehicle burns more fuel and lowers the cruising height.
It does so only where the ceiling comes below 6,100 m. The Fossor is three cells wide, so it needs his wide-vehicle setting, off by default.

**Our own trailers:** a vehicle driven into his bay takes along the trailer of ours it tows, held by the hitch, and sets it down when it
comes out. It is not lost, but his limit does not count it **[I]**. Our own hold refuses this.

## Could our rules apply to his drops?

The study, before the answer. The first two rows are built: [our rules on his drops](#our-rules-on-his-drops).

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

## World-map drops as built

Option D, on the owner's card `hd-world-drops` of 22 Dec 2026: **"Yes, behind the C-17's setting"** (not chosen: with no setting, after the
weighing fix, which was the agent's lean; no). Framework 0.855.0, Vehicles 0.172.0.

- **Where:** an empty tile (a caravan or a depot), a friendly settlement (a gift), and, as for our own aircraft, a convoy in radio reach.
  Never "Airdrop on" a map: that needs our own on-map flight, which neither aircraft is given.
- **What this study had missed** [code]: his framework refuses every destination that is not a place with a map or able to have one, for
  any fixed-wing aircraft, in a check that runs before any choice is asked for (`Patch_VsfCanTarget17`, on
  `CompVehicleLauncher.CanTarget`). An airdrop extension alone would have offered the gift and nothing else. `Patch_CanTarget_Airdrop`
  passes an empty tile or a convoy only when our drop is on offer there, and otherwise adds why nothing can be dropped to his own words.
  Space stays refused. With the setting off it does nothing.
- **Our choices survive his rebuild** [code]: his runs at the normal priority, ours last. His settlement visits share the last priority,
  and only add to the list, so their order does not matter.
- **The flight** [code]: he keeps the arrival we give and saves it through his take-off; on the world map it is Vehicle Framework's own
  journey. Home again, his own version of the landing takes over and finds a runway.
- **Who stays aboard:** `crewRoles` names the loadmaster, and the C-295's two Anomaly operators, whose seats look like passengers' too.
- **The heaviest vehicle:** C-130 19,051 kg, the 42,000 lb it may airdrop **[P]**
  ([Air Mobility Command](https://www.amc.af.mil/About-Us/Fact-Sheets/Display/Article/2848932/c-130-hercules/)); C-295 8,000 kg, what it may
  drop in one pass **[P]** ([Airbus](https://www.airbus.com/en/products-services/defence/military-aircraft/c295)). Both are for a whole drop;
  taking them as one platform's is the **agent's choice**, since each hold takes one vehicle. No figure for a single platform was found.
- **His cargo room after a drop** [code]: he corrects it every 60 ticks while the aircraft is on a map, so it is right soon after landing.
- **A fault of ours found on the way and fixed:** a vehicle with people inside counted as a load, so with the crew-inside setting off an
  aircraft could fly out and drop nothing, with no word. His hold keeps the crew in the vehicle, so it would have happened often.
- `tests/test_named_holds.py` holds the extension's parts together. Test rows 2978 and 2979.

## Our rules on his drops

Built in Framework 0.857.0 on the owner's answer to card `hd-his-map-drops` of 22 Dec 2026, "Our wind and landings, as a setting" (not
chosen: leave them to the author; replace them with ours). **Off by default.** The setting is **The C-130's and C-295's own drops follow
D'thorga's wind and landings**: D'thorga Framework, Aircraft, Airdrops, shown while his mod is on, and live.

### What it does

- **The wind widens his scatter to ours.** Our crews let go upwind for the drift, and what is left is a scatter that grows with it. His line
  is taken the same way: it is where the loads are meant to land. Nobody is seen drifting (**a simplification**: his loads are drawn
  straight down, and his aircraft flies his line, not one upwind of it).
- **Still air changes nothing.** His own 2 cells stay, and ours is worked out as the total, not added on top.

| Wind | A person | A crate | A vehicle |
| --- | --- | --- | --- |
| Calm | 2 cells, his | 2 cells, his | 2 cells, his |
| 5 kt | 3.5 | 2.1 | 2.6 |
| 13 kt, the limit for parachutes | 6.7 | 3.1 | 4.4 |
| 24.5 kt | 11.3 | 4.4 | 6.9 |

- **A drop zone marker** within 15 cells halves it, less again by day, and puts up its smoke, as for ours.
- **Landings, while "Airdrop landings can hurt and damage" is on too**: people take our injury chance (night, wind, heavy kit, first jumps,
  ankle braces), and get the record and the thought of a jump. A vehicle wears a little and lands hard 2 times in 100. Anyone inside it takes a
  person's chance three times over: his drops always allow a crew inside, so our crew-inside setting does not stop them.
- **It says so**: one message as a drop starts, with the wind and how far loads may land from their aim, since his targeter shows no wind.

**The agent's four choices here were taken by the owner** on 22 Dec 2026 ("I go with your leans"): crates scatter but are never damaged;
a message gives the wind and reach as a drop starts; loads are drawn falling straight down, with only the landing spot moved; and our
crew-inside setting does not stop his drops.

### What stays his

- His passes, loadmaster, choosing, pictures, prisoners set free on landing, and his own chance of a leg injury for someone who walks badly.
- **Free parachutes** (not in the owner's answer), so our packer's skill plays no part. **Flares and anything dropped without a parachute** are
  not touched. **Crates of cargo scatter but are never damaged** [agent's choice, taken by the owner].
- **His ejection seats.** Their canopy is built on his parachute and lands through the same method, so ours looks at the exact kind of load.

### How it hooks in

- **Three hooks, by name, on both copies**: the private `ReleaseOne` moves where a load comes down; `Skyfaller_Parachute.Impact` and
  `Skyfaller_VehicleDrop.Impact` add our risks after his landing. Nothing of his is skipped, nothing is saved, and with the setting off
  each hook returns at once.
- **If an update changes any part we read, all of it stands down**, wind and landings together: one line in the log at start, and a line under
  the setting while it is ticked. `python scripts/check-targets.py` checks all 12 names after an update.
- **The wind never wastes a pass.** A spot with no open ground within his 5 cells, or no room for the vehicle, is not used; the load keeps his.
- **One rule of ours is left out**: a person blown onto a roof is moved by his code, so we cannot double their risk for it as we do on ours.
- The rules are ours and shared: `ParachuteRule`, `ParachuteLanding.LandedByAnother`, and `AuthorDropRule` for what is particular to his.
  `tests/test_author_drops.py` holds the rest. Test rows 2981 and 2982.

### The questions, and the risk

| Question | Answer |
| --- | --- |
| What does it let the player do? | Fly the author's drops under the same weather as our own |
| What does it stop? | Dropping exactly on a line in a strong wind; landing people and vehicles without any risk |
| How does it change what they do? | The wind, the hour, a marker and ankle braces matter before a drop |
| What outside it notices? | The map's wind; a hurt person's record and mood; a message and, by day, a marker's smoke |

**Risk: moderate** [agent's grade]: a person is hurt about 5 times in 1,000 jumps, a vehicle damaged 2 times in 100, and the wind is told
first. It starts off by the owner's answer, since it hooks private code. **Other factions**: his airdrop is an order only the player gives,
so nobody else's drops change.

## The four design questions

For the parts recommended here: the hold weighed and shown, then world-map drops.

| Question | Answer |
| --- | --- |
| What does it let the player do? | See and unload a held vehicle in the same tab as every other aircraft; supply a caravan, depot or friendly town from a C-130 |
| What does it stop? | Hauling a heavy machine over high mountains on failing engines; dropping on the world map without packed parachutes |
| How does it change what they do? | Weight and route matter when airlifting; the C-130 becomes a supply aircraft away from home |
| What outside it notices? | Fuel use and route planning; a town receives a gift; a depot or caravan appears on the world map |

**Risk:** weighing the hold is low. World-map drops carry our existing landing risk, which already has its setting.

## Faults found

| # | Whose | Fault | Suggested |
| --- | --- | --- | --- |
| HD1 | Ours | A vehicle in the C-130's or C-295's hold weighed nothing in our engine model | **Fixed** (Framework 0.854.1, Vehicles 0.171.1) |
| HD2 | His | With both of the C-295's Anomaly upgrades fitted it has 7 passenger seats instead of 8: the seat patch is in both of his mods, and his framework's take-over does not remove the first | **Left to him** (owner, 22 Dec 2026, card `hd-seat-report`: "Leave it"): no report is drafted |

## Options

| | Option | Gains | Costs |
| --- | --- | --- | --- |
| A | **Leave his drops to the author** | Nothing to maintain; his balance stays his | No wind; free parachutes |
| B | Our wind and landing rules on his drops, behind a setting that starts off (**built**) | His drops feel like ours | Hooks on private code he often changes |
| C | Replace his drop with ours | One set of rules | Loses his passes, prisoner drops and flares; two flight systems on one aircraft |
| D | Add our world-map drops beside his | Something new, with no overlap | The loadmaster and parachute questions above |

**Recommended [agent's choice]:** fix HD1, keep A for his map drops, and take D as a later slice. **The owner took B and D**, each behind a setting
that starts off.

## What a next game would need

The method carries over: list the methods each mod patches, then compare only the ones both touch. `query-patches` is RimWorld's; the rule
that a held vehicle must weigh something in its carrier is any game's.

## Questions for the owner

None waits. Answered and done: `hd-weigh-hold` (row HD1), `hd-seat-report` (row HD2), `hd-world-drops` (option D), `hd-his-map-drops`
(option B).
