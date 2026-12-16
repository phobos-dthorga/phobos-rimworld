# Aircraft destinations on the world map

**Status (10 Dec 2026):** built in D'thorga Framework 0.582.0, whole: attack and land-here for aircraft kept off the ground, and a reason for every refused destination; nothing of the design is left unbuilt.

The owner's report of 10 Dec 2026: the C-17 Globemaster III could be launched
only to camps, the home colony and quest sites; every town and open tile was refused with only the reject sound. The owner's card
the same day chose to add the missing destinations ("Add the choices"), over opening the C-17's ground (which would let it taxi
across the world as a caravan) and over only a better refusal.

## What was found

- **The cause is the aircraft's own world rule** (read from its Def as patched): the C-17 sets `defaultImpassable` to `Biomes` with no
  `customBiomeCosts`, so Vehicle Framework's world path grid closes every tile to it. Vanilla Vehicles Expanded's Warbird and Smuggler
  do the same. It keeps a landed aircraft from driving the world map as a caravan.
- **Vehicle Framework offers two destinations only where that grid is open** (`LaunchProtocol.GetArrivalOptions`, its 1.7 build and
  source of 17 Nov 2026): an attack on a town (`ArrivalAction_AttackSettlement.CanAttack` checks `Passable`) and "Form caravan here" on
  an open tile. Landing in an open map, at a quest site, and visiting, trading with or gifting a friendly town never check it, which
  is why those worked.
- **The refusal was silent because the list was empty**: its world targeter's `CompVehicleLauncher.CanTarget` passes a target with no
  choice and no words (its tooltip is null only for zero choices), and its `Select` then rejects with a sound alone. Every other
  refusal there (range, fuel, our cruise height and refuelling stops) carries a reason.
- Ruled out on the way: the C-17's Airdrop mode (its save held point-to-point; our 0.573.2 refusal was installed and its setting on),
  RimPacts' landing filter (its build of 10 Dec 2026 read again), and the 13 other `CanTarget` and arrival patches in the owner's list,
  which act only on VTOL-class aircraft.

## What it does

- **Attack at a town** (`AircraftDestinationRule.Add`): where a town can be attacked, was not left too lately, its tile is open to the
  world, and the only thing closing it is the aircraft's own rule, Vehicle Framework's own three attack actions are offered (land where
  you pick, when the aircraft can be flown in; at the edge; in the centre). The attack's arrival never checks the grid again.
- **Land here on an open tile**: Vehicle Framework's own landing to a caravan (`ArrivalAction_LandToCaravan`). The caravan stands on a
  tile closed to it, so it cannot drive; it can take off, make camp (D'thorga's vehicle camp) or have its people step out, which Vehicle
  Framework allows on any tile the world itself does not close.
- **Land here at a mark with no map of its own** (Framework 0.681.1; the owner's report of 14 Dec 2026: the C-17 "has nothing it can do
  at Relay mast"): a relay mast, a caravan or a traveller is not a map's place, and Vehicle Framework lands on its tile as on an open one
  ("Form caravan here", only where its grid is open). So this rule offers the same landing there. A mark in space still gets nothing, as
  in Vehicle Framework.
- **Land beside a place with no way in, for every aircraft** (Framework 0.734.2; the owner's report of 16 Dec 2026: the C-17 "has nothing
  it can do at Merchant's guild"). The guild is Vanilla Factions Expanded - Medieval 2's travelling caravan (`VFEMedieval.MerchantGuild`, a
  Vanilla Expanded Framework `MovingBase`, which is a `MapParent` and no `Settlement`). Vehicle Framework offers a map's place with no map
  only a town's choices, or a landing where `AerialVehicleCompatibility.CanLandIn` says yes (quest sites, the escape ship, places in
  space, and types registered with it); anything else gets no choice, and a `MapParent` never gets "Form caravan here" either, so this is
  empty for **every** aircraft, whatever its ground rule. Such a place is `DestinationKind.PlaceNoWayIn`, and the rule adds the same
  landing to a caravan on its tile, under the same setting. The guild trades only with a caravan standing still on its tile, and its
  attack is a caravan button too, so the landed aircraft gets both from the guild itself. Read from Medieval 2's assembly as installed
  (decompiled for this; no public source found) and Vehicle Framework's source of 17 Nov 2026. Limit: the landing aims at the tile, so a
  caravan that moves on during the flight is not followed (Vanilla Expanded Framework's own caravan-following is for caravans on foot).
  Other places of this shape (a destroyed town, other mods' moving bases) get the same landing.
- **Our own town buttons there too** (Framework 0.738.0, Signals and Society 0.504.0; the owner's report of 17 Dec 2026, "missing a few gizmos",
  and their pick the same day): the guild gave the landed caravan only its **Barter** and **Attack**, since every convoy button of ours asked
  for a town. They now ask for a trading place (`TradePlaces`: a town, or another faction's `MapParent` that is an `ITrader`), so the radio
  call and trade by radio, the people's help (cargo, jump-start, refuel, pump, repairs) and a tanker's bulk orders work at the guild,
  and an **Offer gifts** button opens the game's own gift window on it. Our town shops and the post stay with towns (the owner's choice).
  The guild has no radio of its own, so the call reaches it through the convoy's radio only.
- **Never a silent refusal**: where an aircraft of the player's has no choice at a target, the targeter fails with a reason beside the
  mouse (`AircraftDestinationRule.Refusal`): the ground is mountains or water; the place was left too lately; it cannot land on open
  ground; or it has nothing it can do at the place. This holds for every aircraft, whatever made the list empty.
- The added choices come ahead of the other postfixes, so the C-17's Airdrop mode, which replaces the whole list, still replaces them,
  and a fixed-wing mod's filter judges them as it judges Vehicle Framework's.

## The four questions

- **What it lets the player do**: attack towns with these aircraft, and set them down on open ground anywhere the world allows.
- **What it stops**: nothing; with the setting off, the authors' rule stands. The safety net only replaces a sound with words.
- **How it changes the way they play**: a heavy transport becomes an assault and expedition aircraft, not only a shuttle between maps
  already open.
- **What outside the aircraft notices**: the attacked town's faction, through the game's own attack (goodwill, the letter); on open
  ground, nothing until the player makes camp (agent's choice: the landing is Vehicle Framework's own, with its own world object).

## Risk and setting

- **Low** (agent's grade, for the owner to confirm): it adds only choices the player orders, and nothing is lost that the player does
  not choose. So **Aircraft kept off the ground may attack and land** starts **on** (`aircraftLandAnywhere`), and live.
- Gameplay simplification: a heavy jet transport is let down on any open tile, with no runway; how hard the landing is stays with
  D'thorga's landing rules on arrival.

## Other factions' vehicles

None: the destination picker is the player's alone. Raiders' and towns' aircraft never launch through it.

## What a next game would need

Nothing shared: this is about Vehicle Framework's world map, RimWorld only.
