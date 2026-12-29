# The low loader trailer (19 Dec 2026)

**Status (30 Dec 2026):** partly built. **Built:** the Framework half: holds weigh a vehicle by our figures, a carried vehicle is
drawn whole, and people in a towed one stay with the convoy (LL16 to LL18). **Not built:** the trailer (ll-s1, which has its go),
then ll-s2 and ll-s3. **Waits on:** its paid picture; a go for the later two.

**See also:** a section of a pressure vessel as a load (`ll-s3`) is sketched as HM24 of
[huge machines](../machines-and-chemistry/huge-machines-and-process-machinery.md).

**Where it came from:** the owner chose "All four" sketches beside the Fossor, the low loader among them, by card on 18 Dec 2026
([the Fossor's choices](vehicle-excavator.md#the-owners-choices)) [O]. The Fossor's record recommended it straight after the Fossor's first
slice [A]. The owner's brief of 19 Dec 2026 asked for this record, and set its one hard requirement [O]: **the trailer holds its machine off the
map, as a held vehicle, so that the tracks wear nothing**.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]**
general knowledge, unsourced; **[S]** a named source, linked; **[code]** read in our code, the game's or another mod's, in our own words.

## The owner's choices

By card, 19 Dec 2026 (`ll-brand` the same day, after the first nine; the last four on 24 Dec 2026). Every option offered is listed; where the owner picked two, both are shown.

| Card | Options | Answer [O] | What it changes |
| --- | --- | --- | --- |
| `ll-coupling` | A tri-axle tag trailer · A gooseneck low loader · Tag trailer now, prime mover later | **Both: tag trailer now, prime mover later; and a gooseneck low loader** | `ll-s3`, the prime mover and the gooseneck, is a firm slice, no longer a sketch |
| `ll-weight` | By our own figures · By Vehicle Framework's mass stat | **By our own figures** | LL5 as written |
| `ll-aircraft-hold-weight` | Yes, as a change of its own · Leave them as built · Look when the hold is next touched | **Yes, as a change of its own** | The aircraft holds weigh by our figures too, in a fix apart from this project (LL16) |
| `ll-loading` | Its driver drives it up the ramps · Taken aboard from nearby · Driven up, or winched when it cannot move | **Both: driven up, or winched; and its driver drives it up the ramps** | LL7 as written: driven aboard by its driver, winched only when it cannot move |
| `ll-what` | Any land vehicle within size and weight · Tracked and slow machines only · Our own vehicles only | **Any land vehicle within size and weight** | LL3 as written |
| `ll-chains` | Part of the loading work · A job of its own · No chains | **Part of the loading work** | LL8 as written |
| `ll-crew` | The truck's cab if a seat is free, else on foot · Always on foot · Stays in the machine | **Both: the cab if a seat is free, else on foot; and stays in the machine** | LL9 rewritten: the player chooses at loading |
| `ll-name` | Pintle low loader · Float low loader · Tag low loader · Low loader trailer | **Other: "I would prefer a more, commercial-like brand name."** | A new card, `ll-brand`, offers three brand names |
| `ll-risk` | Low, no setting · Moderate, a setting on by default | **Low, no setting** | No setting of its own |
| `ll-brand` | Haulwright (HW30 tag trailer, HW50 gooseneck) · Corbel (C30, C50) · Tarsus (T30, T50) | **Haulwright** | The maker's name: the **Haulwright HW30 tag low loader** (`ll-s1`) and, later, the **Haulwright HW50 gooseneck low loader** (`ll-s3`). The number is the tonnes it carries, rounded [A] |
| `ll-prime-mover` | Trailer first, and say where it suits · Build both together · Prime mover first | **Trailer first, and say where it suits** | `ll-s3` stays after `ll-s1`; the forecast, the trailer's description and the guide say plainly where it crawls |
| `ll-upgrades` | Hydraulic ramps, rear legs and load binders · Hydraulic ramps and rear legs · Hydraulic ramps only | **Hydraulic ramps, rear legs and load binders** | LL24 as written; the picture set holds all three |
| `ll-hitched` | Yes, until rear legs are fitted · Yes, always · No | **Yes, until rear legs are fitted** | LL25 as written |
| `ll-riders` | They count as part of the convoy · Only for moves on the same map · Nobody stays in it | **They count as part of the convoy** | LL18 as written: they eat, rest and are listed, and get down after about five hours standing |

## Read this first

- **The machine aboard is held, never spawned** [O]. On the map and off it, a machine on the deck is taken off the map into the trailer's
  holder, as a vehicle in an aircraft's hold already is. Our tracks count a vehicle that is neither spawned nor in a caravan as **carried**,
  and carried wears nothing (`Input_TrackTravel` gives 0; [tracks as built](../archive/vehicle-working-machines.md#tracks-as-built-18-dec-2026)) [code]. A
  machine drawn on the trailer while still spawned would wear as if it drove, so **the picture on the deck is only a picture** (LL4).
- **Most of it already exists** [code]. The hitch tows a trailer and takes it off the map with the truck (`Hitch/TowTravel.cs`, slice 3 of
  the hitch); the aircraft hold takes vehicles aboard over a ramp and puts them out again (`Hold/CompPhobosHold.cs`, Framework 0.288.0); the
  sling draws a held vehicle where it hangs (`Sling/SlingDrawing.cs`). The low loader is those three meeting on one trailer.
- **The hold weighs a vehicle the wrong way for a tow** [code]. It weighs what it holds by Vehicle Framework's mass stat (`Airdrop.VehicleKg`),
  which for the Fossor is **760**, while the hitch and the engine weigh a vehicle by our own figures (`CompPhobosSling.LoadKilograms`): the
  Fossor's **21,300 kg**. Reused as it is, the hold would tell the truck it pulls an excavator weighing less than a small car. **The low
  loader weighs its machine as the hitch weighs a towed vehicle** (LL5; the owner's answer to `ll-weight`). **The aircraft holds are fixed too,
  as a change of their own** (the owner's answer to `ll-aircraft-hold-weight`; LL16, **done** in Framework 0.797.1): by weight, a 21-tonne Fossor
  passed the C-27J's 8,600 kg limit. (The Fossor itself was always refused there by size, 3 by 4 cells in a 2 by 5 hold [code]; the fault reached
  every vehicle that fits by size, and the aircraft's own weight, which counted a held vehicle by the same small figure.)
- **No truck of ours is a heavy-haulage prime mover** [code]. Our heaviest is the Talus tipper: 10,000 kg empty, 220 kW. A laden low loader
  behind it is about 27,000 kg (LL6), nearly three times its own weight. The hitch already allows an over-heavy tow and says so plainly first
  (Framework 0.185.0) [code], so the Talus can take it and will be slow on hills. A prime mover of our own, with a gooseneck low loader,
  is slice `ll-s3` (the owner's answer to `ll-coupling`: both).
- **Behind a Talus it is a trailer for roads and firm, level ground** (worked out 24 Dec 2026 with our own towing rules): it keeps the truck's full pace on most
  roads, and **slows to a crawl, slower than the Fossor on its own tracks, on soft ground and in big hills off the road**
  ([the figures](#speed-as-a-check)). The forecast before coupling already warns of it, and the owner chose **the trailer first, saying where it suits** (`ll-prime-mover`) [O].
- **This is towing work, so it carries the owner's answer about other mods** [O, 18 Dec 2026]: towed trailers tell other mods they moved
  "the next time someone works on towing" ([weight and movement](vehicle-weight-and-movement.md#why-not-depend-on-it)). Slice `ll-s1` adds
  Vehicle Framework's own "this vehicle was moved" notice where the hitch sets a towed vehicle's place (`Hitch/CompPhobosHitch.cs`,
  `Hitch/TowTravel.cs`), and checks towing again afterwards, because the same notice also stops a vehicle's own driving (LL10).
- **Not safe to remove the mod with a machine aboard** [A]. The machine lives inside the trailer's holder; removing D'thorga Framework takes
  the holder and the machine with it. When built, the trailer's description and its changelog entry say to unload first. This is an engineering
  fact to report, not a reason to build it differently.

## The four questions

| Question | Answer |
| --- | --- |
| **What does it let the player do?** | Take the Fossor (or any machine or broken vehicle within its size and weight) across the world at a truck's speed, and set it down where the work is |
| **What does it stop?** | A 5.7 km/h machine crawling for days between jobs, wearing its tracks the whole way. It ties up a truck and a trailer for the trip, and the machine cannot work, fight or flee while chained on the deck |
| **What does it change?** | A digger becomes something sent out to a job and brought home, not a fixture of one map. Loading and unloading become a small job of their own, needing room behind the ramps |
| **Who outside it notices?** | The truck's engine and the caravan's speed (the weight is real); the machine's tracks (nothing worn) and its logbook (distance carried, `ll-s2`); Vehicle Framework and other mods, told the trailer moved (LL10); raiders who meet a slow, laden caravan with a prize on its deck; contracts and world industry's mines that call for a machine on site (Fossor slice F5). **Chosen to be left out** [A]: oversize permits, pilot vehicles and night curfews, which a world of no roads authorities has nobody to enforce |

## The real trailer

The figures came through web search summaries on 19 Dec 2026, mostly dealers' listings, and builds differ: **check each on the page before
it is shown to players.**

**What kind** [S]. Two kinds carry a machine of the Fossor's class. A **tag trailer** couples to a truck's drawbar coupling like any trailer;
Australia's regulator files it with semitrailers, since its axle group sits in the rear third of its deck
([NHVR, trailer types](https://www.nhvr.gov.au/road-access/mass-and-dimension/trailer-type);
[NHVR VSG-22, requirements for tag trailers](https://www.nhvr.gov.au/files/201806-0852-vsg22-requirements-for-tag-trailers.pdf)). A
**low loader** in the strict sense (a lowboy, or in Australia a float [C]) is a semitrailer on a prime mover's fifth wheel, often with a
gooseneck that comes off so the machine drives on from the front.

| Figure | Value | Source |
| --- | --- | --- |
| Tandem tag trailer | 21,000 kg aggregate, 5,000 kg empty, 16,000 kg payload; up to 20 t "depending on hitch" | [a Victorian seller's listing](https://www.onlytrailers.com.au/beavertail/tag-trailer/tag-trailer-tandem-axle_1bed5305-c827-4977-842b-e5568657486e) [S], dealer, **unverified** |
| Tandem tag trailer | 20 to 23 t aggregate; 7.5 m deck and 1 m beavertail | [FWR, on Machines4U](https://machines4u.com.au/view/advert/NEW-2024-FWR-Tandem-Axle-Tag-Trailer/489897) [S], dealer, **unverified** |
| Tri-axle tag trailer | 22.5 to 32 t aggregate | [FWR Elite, on Big Rigs](https://bigrigs.com.au/detail/fwr-elite-tri-axle-tag-trailer-594629) [S], dealer, **unverified** |
| Three-axle lowboy semitrailer | about 10,600 kg empty (23,300 lb ± 3 %); 55 short tons in a 12 ft span; deck 18 in (0.46 m) off the ground laden; 25 ft clear deck | [Pitts LB55, on Machinery Trader](https://www.machinerytrader.com/listing/for-sale/228863401/2027-pitts-lb55-22dc) [S], dealer, **unverified** |
| Detachable gooseneck lowboy | deck 22 in (0.56 m) laden, 102 in (2.6 m) wide, three 25,000 lb axles | [Kaufman, 50 ton deluxe](https://kaufmantrailers.com/detachable-gooseneck-trailers/lowboy-trailers/50-ton-detachable-gooseneck-air-ride-trailer-deluxe) [S] |
| Holding the load | restraint for 0.8 g forward, 0.5 g sideways and rearward, and 0.2 g upward where it relies on friction | [NHVR, loading performance standards](https://www.nhvr.gov.au/road-access/loading/loading-performance-standards) [S] |
| Chaining tracked machines | four chains: two at the front angled back at about 45°, two at the rear angled forward at about 30° | the [Load Restraint Guide 2018](https://wws.nhvr.gov.au/files/202112-1285-load-restraint-guide-2018.pdf) (National Transport Commission) [S], the section not confirmed on the page, **unverified** |
| Width | an unladen low loader no wider than 2.5 m; a laden one wider than 2.5 m needs a permit, and a pilot vehicle at night | NHVR notices, as summarised by search, **unverified**: not used in play |
| Ramps | folding steel ramps at the rear, at a shallow slope a tracked machine climbs at a crawl | [C] |
| Who pulls it | a truck and tag carrying a 20 t excavator is ordinary Australian earthmoving practice; heavy-haulage prime movers run at about 350 to 450 kW | [C], **unverified** |

**Our inference** [A]: the Fossor at 21,300 kg is past a tandem tag trailer's payload and inside a tri-axle's. So ours is a **tri-axle tag
trailer**, which fits the hitch we have, and the strict low loader on a fifth wheel, which the owner wants as well, is slice `ll-s3`.

## The design, by row

| Row | What | Detail |
| --- | --- | --- |
| **LL1** | The trailer | A vehicle with no engine and no seats, on our trailer comp (`CompPhobosTrailer`), so the hitch tows it as it tows the flatbed. In D'thorga Vehicles; the comps and rules in D'thorga Framework, so another modder makes a low loader in XML |
| **LL2** | Its figures [A] | 3 by 8 cells: a deck well of 3 by 5, the drawbar ahead and the ramps behind. **5,500 kg empty** (between the tandem tag's 5,000 and the lowboy's 10,600 [S]). **Carries up to 24,000 kg** by our weighing (a tri-axle tag's 27 t payload, less a margin) [A]. Takes one vehicle at most 3 by 5 cells, either way round. Its hitch lengths are measured from its picture once drawn, as the flatbed's were |
| **LL3** | A hold on a trailer | The aircraft hold's comp, made to work on a trailer: taken aboard over the rear ramp, held in the trailer's own holder, saved, found by the game through our holders postfix, put out behind the ramp. The hold today asks the carrier to stand on the ground and not fly; a trailer adds two refusals: **not while it moves**, and **not while it is towed off the map** [A]. What it takes is card `ll-what` |
| **LL4** | The machine drawn on its deck | Held, so not on the map; drawn on the deck by Vehicle Framework's own drawing of that vehicle, as the sling draws a held load (`SlingDrawing`, by `VehiclePawn.DrawAt`) [code], turned with the trailer's heading while towed. **Found** (24 Dec 2026) [code]: as things stand it would be drawn as bare tracks, so LL17 draws the rest. The trailer's own picture shows its ramps up while towed and down while loading |
| **LL5** | Weighed as the hitch weighs | What it holds weighs `CompPhobosSling.LoadKilograms`: our empty figure, cargo, crew and carried loads (a Fossor with fuel about 21,400 kg) [code], through `IVehicleCarriedLoad`, so the truck's engine and the caravan feel it at once (`CarriedLoads.Changed`) [code]. Card `ll-weight` |
| **LL6** | The tow | No new rule: the hitch's forecast before coupling, its speed cap while towing, and its weight on the world map (hitch slice 3) [code]. A laden trailer behind a Talus: 5,500 + 21,400 = **about 27,000 kg**, nearly three times the truck [A]. The forecast says so plainly first, as for any over-heavy tow (Framework 0.185.0) [code] |
| **LL7** | Loading | The machine's driver drives it up the ramps at a crawl; at the top it is taken aboard. **A machine that cannot move** (no fuel, a thrown track, wrecked) is pulled aboard by the truck's recovery winch where one is fitted (`ll-s2`). Card `ll-loading` |
| **LL8** | Chaining down | Four chains, front and rear, as the guide asks of a tracked machine [S]; work while loading [A]. No load shifts by chance: an unchained load is simply not allowed to leave (the honest-data rule). Card `ll-chains` |
| **LL9** | The crew | **The player chooses at loading** (the owner picked both, `ll-crew`) [O]: **stay in the machine**, held with it on the deck, or **get down**, into the truck's cab if a seat is free, as a real operator rides with the driver [C], else on foot beside it. The aircraft hold seats its crew in the carrier, which a trailer has none of [code]. **Found** (24 Dec 2026) [code]: people inside a held vehicle are frozen, and the caravan does not know them, so LL18 makes sure they are counted. Someone on foot slows the convoy, and the choice says so |
| **LL10** | Telling other mods it moved | The owner's answer [O]: Vehicle Framework's "this vehicle was moved" notice where the hitch sets a towed vehicle's place (`CompPhobosHitch`, `TowTravel`), for every towed vehicle, not only this trailer, and towing checked again afterwards. How is LL19 |
| **LL11** | Unloading | Ramps down; the machine is put out on clear ground behind the ramps (the hold's `VehicleHolds.RampCell` and its search for a clear spot) [code], with its driver aboard if near. The button stays in view and greyed while there is no room behind, or the trailer moves (the shared rule) |
| **LL12** | Destroyed with a machine aboard | As the hold: the machine is put out beside it [code]. It takes what destroyed the trailer as it would standing there, no more [A] |
| **LL13** | The logbook | The machine's trips log records the distance it was carried, apart from the distance it drove (`ll-s2`) [A] |
| **LL14** | Contracts and mines | Fossor slice F5's contracts and world industry's mines reckon a machine's journey at the trailer's speed when one is on hand (`ll-s2`) [A] |
| **LL15** | A prime mover and a low loader on a fifth wheel | A tractor unit of our own, a gooseneck semitrailer whose front rests on it, part of the load's weight on its driven axles as grip, as an articulated rear half's is today (`drivenAxle`) [code]. Wanted by the owner (`ll-coupling`: both) [O]; slice `ll-s3`, after the tag trailer. The honest home of the sketch's "weight passed to the tractor". Its figures, and whether its gooseneck comes off so a machine drives on from the front, are planned when that slice is opened [A] |
| **LL16** | The aircraft holds weigh by our figures | The owner's answer to `ll-aircraft-hold-weight` [O]: "Yes, as a change of its own". The holds weigh a vehicle by `CompPhobosSling.LoadKilograms`, as the hitch does, instead of `Airdrop.VehicleKg`. **Not a slice of this project**: a fix of its own in D'thorga Framework, with its own changelog entry, which `ll-s1` then reuses. **Done** (Framework 0.797.1): `Airdrop.VehicleKg` now returns `CompPhobosSling.LoadKilograms`, so every caller weighs by our figures: the hold's limit and its tab, the carrier's own weight, the drop platforms' limits (parachutes), and a low extraction's; a code guard (`vehicle-weight-our-figure`) refuses a new use of the mass stat; test row 2773 [code] |
| **LL17** | Shown whole while carried | **Built** (D'thorga Framework 0.898.1, 24 Dec 2026), for slung vehicles; the deck reuses it. A held vehicle's extra parts (the Fossor's house and arm, its fitted upgrades, its damage) were drawn only for a vehicle standing on the map, and dropped when it left it, so a Fossor under a helicopter hung there as bare tracks [code]. One rule, "on the map, or carried and shown", replaces that test: `CarriedLooks.Shown` and `LayNow` (`CarriedRule`). **To draw a held vehicle, call `CarriedLooks.Draw(vehicle, at, facing, turned)`**: each comp that lays pictures (`ICarriedLook.DrawCarried`) lays them once per carry, the arm drawn in, then Vehicle Framework draws the body. Never its comps' PostDraw: Vehicle Framework's fuel comp reads the map there [code]. Left for ll-s1: the deck's own height above the trailer's overlays |
| **LL18** | People who stay in the machine | **Built** (D'thorga Framework 0.898.1, 24 Dec 2026), for vehicles on the hitch or recovery tow, on the sling, and in an aircraft hold; the deck joins by its comp being an `IPhobosVehicleHolder`. `HeldRiders` finds the people inside vehicles that a caravan's vehicles hold (`In`, a chain too), adds them to the caravan's people after Vehicle Framework lists its own, so they eat, rest and are counted, and keeps their seats running. On a standing map they get down after as long as Vehicle Framework gives any idle crew (12,500 ticks, about five hours): the holder's comp ticks a `HeldRiders.Watch`; the owner's answer to `ll-riders` [O]. **`GetVehicleCaravan` now answers for a held vehicle too; `OwnCaravan` only for one that drives itself.** Also mended [A]: if the last owner in front dies, those behind come forward (Vehicle Framework would delete the convoy), and they get down before a convoy is parked or garaged. **Aircraft holds**: the crew already ride in the carrier's seats, so only people laid in a held vehicle's cargo were frozen. In flight, slung people wait as the pilot does. Other authors' holds are theirs: the C-130's ticks its own [code], the C-17's does not [code] |
| **LL19** | One way to say "moved" | One helper gives Vehicle Framework's notice for every vehicle we place ourselves: a towed one, the tractor making room behind, one pulled by the winch, one pushed. For a towed one it must keep the smooth glide and not end its job; for a jump it resets the picture. A code guard refuses a new place that moves a vehicle without it [code] |
| **LL20** | The deck as data | A Def says what a deck takes: kinds (land vehicles now), size, weight, how many, ramp cells, how long the climb and the chaining take, and where the load sits. The HW50, a boat trailer and another author's float are then XML. What it holds is saved as a list from the first day, so a later deck of two needs no save conversion |
| **LL21** | Ramps and chains are hand work | On the hand set-up our towed plant already uses, open to many hands [code]. Set-up refuses a hitched trailer today, so the deck allows it. **Coupling and driving off are refused, with the reason, while the ramps are down or the load is unchained.** When a caravan is formed the ramps go up and the chains go on as part of packing, so nobody is stranded by a forgotten job |
| **LL22** | Reach | A trailer couples within 8 cells, centre to centre. Two 8-cell vehicles in line are already about 8 apart, so reach is measured from the hitch to the drawbar's eye instead [code] |
| **LL23** | Seen aboard | The world tab, the fleet board and the queue of upgrades list a machine on the deck as "aboard" its trailer. Today they list slung vehicles and miss held ones [code], aircraft holds included |
| **LL24** | Its upgrades | Every vehicle of ours is upgradeable from its first Def, and drawn bare. **Hydraulic ramps** (up and down by a control, not by hand), **rear support legs** (load it without a truck hitched), **ratchet load binders** (chaining takes less work). Free-standing, a row each; `ll-s2` adds a **deck winch**. The owner chose all three (`ll-upgrades`) [O] |
| **LL25** | Tipping | A tag trailer's axles sit well behind its middle, so a heavy machine on its ramps lifts the drawbar unless a truck or legs hold it [C]. Loading and unloading need a truck hitched, or the rear legs down: the owner's answer to `ll-hitched` [O] |
| **LL26** | Frozen while aboard | A machine on the deck burns nothing, wears nothing, keeps its battery, its cargo does not rot, and shots cannot reach it: as in every hold of ours today [code]. Said in the guide as a known simplification |

**How loading goes** [A]:

```mermaid
flowchart LR
    A[Trailer parked,<br/>not moving] --> B[Ramps down]
    B --> C{Machine can move?}
    C -- yes --> D[Driver drives it<br/>up the ramps]
    C -- no --> E[Truck's recovery winch<br/>pulls it aboard, ll-s2]
    D --> F[Held: off the map,<br/>drawn on the deck]
    E --> F
    F --> G[Chained down]
    G --> H[Ramps up: ready to tow]
```

### Speed, as a check

Worked out on 24 Dec 2026 with our own towing rules (`TowRule`, `DrivetrainModel`), for a Talus (220 kW, 10,300 kg, half of it on its driven
wheels) pulling 26,900 kg. **The share of the Talus's own speed it keeps** [code]; hills are our authored grades (small 2%, large 5%, mountains 8%, and
a road halves them):

| Where | Level | Small hills | Large hills | Mountains |
| --- | --- | --- | --- | --- |
| On a road | 100% | 100% | about 100% | about two thirds |
| Off the road, firm (cost 1) | 100% | 68% | 57% | crawl |
| Off the road, ordinary soil (cost 2) | 81% | 66% | crawl | crawl |
| Softer ground (cost 3 and up) | crawl | crawl | crawl | crawl |

- **A crawl is 15%**, a speed of 1.65. The Fossor drives at 4 on its own, so on that ground the trailer is slower than no trailer.
- **Vehicle Framework averages a caravan; it does not go at the slowest member's pace** [code], which this record said until 24 Dec 2026. A Fossor
  driving beside a Talus makes a convoy of 3,400 ticks a tile, against the Talus's 1,700 alone and the Fossor's 5,100. **So the trailer saves time
  while the laden truck keeps more than half its speed; the tracks are saved everywhere.**
- **Empty**, the trailer costs almost nothing: full speed on level ground to cost 3.
- **Ballast or all-wheel drive on the Talus helps little**: power is the next limit. A 400 kW prime mover with 17 t on driven wheels (a sketch of
  `ll-s3`, figures authored) keeps full speed on roads to 5% and on soil to 3%, 97% on level cost 3, and about two thirds on many hills.

A rule test holds these shares when the slice is built, so a later change to the towing rules cannot quietly make the trailer useless.

## The plan for ll-s1

Planned 24 Dec 2026 [A]. Every step is one commit that passes the gate; the first two are worth having even if the trailer waits.

1. **Shown whole while carried** (LL17), for slung vehicles at once. **Done** (Framework 0.898.1).
2. **Moved notices** (LL19) and coupling reach (LL22), with towing checked again.
3. **People in held vehicles** (LL18). **Done** (Framework 0.898.1).
4. **The deck** (LL3, LL5, LL7 to LL9, LL11, LL12, LL20, LL21, LL25), its rules game-free in `Rules/` with tests, and the lists that show it (LL23).
5. **The trailer itself** (LL1, LL2, LL24): figures, parts bill, research (the flatbed's own project, no new one), trade row, upgrade tree, health
   and damage looks for deck, chassis and ramps, guide page (`docs/player-guide/trailers.md`), test rows with claims, and the vehicle standard.

**The picture, a paid pick.** Drawn bare, from above, at half again its size on screen or more, since its deck is seen beside the Fossor's fine
detail. One pilot first; the rest only once the owner likes it. The set: body · ramps up · ramps down · chains · each upgrade drawn · damage
to deck and chassis. The hitch lengths are measured from the picture. **Sounds**: `ramps-down` and `chain-ratchet`, generated locally on 21 Dec 2026 (`n41-`, three takes each), waiting to be picked by ear.

**What it costs a player who never builds one** [A]: nothing each tick. The deck does its work when something changes and draws only when seen;
the people helper looks only at caravans that hold, tow or sling a vehicle.

**Checked against the other designs** (24 Dec 2026): no other firm slice was seen to touch the hitch or the hold.

| Design | What it asks of this slice |
| --- | --- |
| [Keeping the F-35B](../aircraft/vehicle-f35b.md#keeping-the-f-35b-her-ground-her-upkeep-her-pilot-and-her-wreck-23-dec-2026) JK16 | A jet that cannot fly, or her wreck, carried home. The deck refuses aircraft in `ll-s1`, but by its data, not in code (LL20). A wreck is a building, not a vehicle, so the holder must be able to take both before any save holds one |
| [Trailers](vehicle-trailers.md) | A boat trailer is the same deck with "boats" in its data and a slip for ramps |
| [The Fossor](vehicle-excavator.md) F5, F6 | Contracts reckon the trailer's pace (`ll-s2`), from the table above and not a flat speed. Raiders who dig could tow a digger in: the deck works for any faction, and unloads under their own driver |
| [Upgrade queues](../archive/upgrade-queues.md) | A machine aboard keeps its queue, which waits and says why (LL23) |
| The prime mover and HW50 (`ll-s3`) | The deck, chains, ramps, riders and drawing are reused whole; only the coupling and the shared weight are new |

**Generations ahead** [A]: a deck that carries two small vehicles; a machine that works from its deck; a convoy that knows which roads suit
its load; a town that hires out a float. Each needs only that the deck is data, the load is a list, and people aboard are real, which LL18 and LL20 settle now.

## Risk

**Low, so no setting of its own** (the agent's grade, confirmed by the owner's answer to `ll-risk`) [O]. Carrying loses nothing
that driving would not: the machine is safe while held, and put out beside a destroyed trailer as the hold does. The slow, heavy tow is a cost the
forecast states before coupling. The one new exposure is a laden convoy meeting raiders, with a machine that cannot drive off its deck: the player
sees it coming, and it is a loss of time, not of the machine.

## Other factions

- **Raiders and traders bring none** in the first two slices [A]: no faction has a machine to carry yet. When raiders who dig arrive (Fossor slice
  F6), a sapper raid could bring its digger on a low loader, behind that slice's own setting.
- **A base we attack** with a parked, laden low loader is a prize, as the Fossor's record says of a parked excavator: capture the truck and take both.

## Slices [A]

| Slice | What | Rows | Waits on | Done when |
| --- | --- | --- | --- | --- |
| **ll-s1** | The trailer: a held machine on a tri-axle tag trailer, driven on and off, chained, drawn on its deck, weighed as the hitch weighs; towed vehicles tell other mods they moved | LL1-LL12, LL17-LL26 | The trailer's picture (a paid pick, asked for apart). **The go is given** (24 Dec 2026: "Yes, go ahead and build ll-s1 but as a new session") [O]. The aircraft holds' weighing fix (LL16), which it reuses, is done | A Fossor rides to another tile with its tracks' wear unchanged |
| **ll-s2** | A machine that cannot move, winched aboard; the logbook's carried distance; contracts and mines that reckon the trailer's speed | LL7, LL13, LL14 | `ll-s1`; a go; Fossor slice F5 for the contracts | A Fossor with a thrown track is brought home |
| **ll-s3** | A prime mover and a gooseneck low loader on its fifth wheel, the load's weight on its driven axles | LL15 | `ll-s1`; a go; its own plan and cards when opened; two pictures (the prime mover, the low loader) | A Fossor crosses the world behind our own prime mover, faster up hills than behind a Talus |

Built in D'thorga Framework (the hold on a trailer, the weighing, the drawing, the moved notice) and D'thorga Vehicles (the trailer itself) [A].
Each new item gets a row in `config/trade-stock.json` when it is built.

## Questions for the owner

Every card is answered ([the owner's choices](#the-owners-choices)); none is open. The plan's four (24 Dec 2026) each took the agent's lean. The last of the
first ten, `ll-brand`, asked which maker's name the
low loader and, later, the gooseneck carry, and the owner chose **Haulwright** (19 Dec 2026) [O]: the **Haulwright HW30 tag low loader** and the
**Haulwright HW50 gooseneck low loader**. Corbel and Tarsus were the other two offered. The agent's lean was Haulwright: it reads as a maker
("wright", as in wainwright and shipwright), says it hauls, and leaves the plain words "low loader" after it [A].

**The names were checked on 19 Dec 2026** [A]: none is a Def name, a label or a mod name among the owner's active mods (`scripts/query-defs.py`),
and a web search found no trailer maker using any of them. Corbel (a stone bracket that carries a load) and Tarsus (an ankle, as the Talus is an
ankle bone) keep the family of our other names; Haulwright sounds the most like a company, which the owner asked for.

## Who chose what

- **Owner**: the low loader among the Fossor's sketches; the held-machine requirement; other mods told of towed moves the next time towing is
  worked on; the nine answers above (19 Dec 2026), among them the tag trailer and the gooseneck both, the crew's choice at loading, and a
  commercial-like brand name, then **Haulwright** of the three offered (`ll-brand`); on 24 Dec 2026, the trailer before the prime mover, its three
  upgrades, loading only with a truck hitched until rear legs are fitted, people aboard counted with the convoy, and the go for `ll-s1`.
- **Agent**: the tri-axle tag trailer as the first of the two, every figure in the rows, the slices and their order, the loading order, the
  reading of the two crew answers as a choice at loading, and the three brand names offered. On 24 Dec 2026: rows LL17 to LL26, the speed table, the
  plan's order.

## What a next game would need

The rules here are game-free: a held vehicle weighs what the tow weighs, carried distance wears no running gear, a load must be secured before it
leaves. A next game brings its own way of holding one vehicle inside another, of drawing it there, and of telling the engine it moved.

**Linked from [keeping the F-35B](../aircraft/vehicle-f35b.md#keeping-the-f-35b-her-ground-her-upkeep-her-pilot-and-her-wreck-23-dec-2026)** (23 Dec 2026, design only): JK16: a jet that cannot fly, or her wreck, may be carried home on the trailer.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (24 Dec 2026):** the trailer is not built; its first slice, `ll-s1`, is planned and has the owner's go
([the plan](#the-plan-for-ll-s1)). Built apart from it: **LL16**, the aircraft holds weighing a vehicle by our own figures (D'thorga Framework
0.797.1); and **LL17 and LL18**, a carried vehicle drawn whole and people in a towed or slung one kept with the convoy (0.898.1). `ll-s1` reuses all three. Three slices (`ll-s1`, `ll-s2`, `ll-s3`) in `config/designs/ll.json`. The owner answered the first ten cards on
19 Dec 2026 and the plan's four on 24 Dec 2026 ([their choices](#the-owners-choices)); none is open.
