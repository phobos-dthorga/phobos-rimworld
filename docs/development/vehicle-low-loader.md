# The low loader trailer (19 Dec 2026)

**Status (19 Dec 2026):** the trailer is a design only. Built apart from it: **LL16**, the aircraft holds weighing a vehicle by our own
figures (D'thorga Framework 0.797.1), which `ll-s1` reuses. Three slices (`ll-s1`, `ll-s2`, `ll-s3`) in `config/designs/ll.json`.
The owner answered all nine first cards the same day ([their choices](#the-owners-choices)), and the name card `ll-brand` after them: **Haulwright**.
Every slice waits on a go.

**Where it came from:** the owner chose "All four" sketches beside the Fossor, the low loader among them, by card on 18 Dec 2026
([the Fossor's choices](vehicle-excavator.md#the-owners-choices)) [O]. The Fossor's record recommended it straight after the Fossor's first
slice [A]. The owner's brief of 19 Dec 2026 asked for this record, and set its one hard requirement [O]: **the trailer holds its machine off the
map, as a held vehicle, so that the tracks wear nothing**.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]**
general knowledge, unsourced; **[S]** a named source, linked; **[code]** read in our code, the game's or another mod's, in our own words.

## The owner's choices

By card, 19 Dec 2026 (`ll-brand` the same day, after the first nine). Every option offered is listed; where the owner picked two, both are shown.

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

## Read this first

- **The machine aboard is held, never spawned** [O]. On the map and off it, a machine on the deck is taken off the map into the trailer's
  holder, as a vehicle in an aircraft's hold already is. Our tracks count a vehicle that is neither spawned nor in a caravan as **carried**,
  and carried wears nothing (`Input_TrackTravel` gives 0; [tracks as built](vehicle-working-machines.md#tracks-as-built-18-dec-2026)) [code]. A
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
| **LL4** | The machine drawn on its deck | Held, so not on the map; drawn on the deck by Vehicle Framework's own drawing of that vehicle, as the sling draws a held load (`SlingDrawing`, by `VehiclePawn.DrawAt`) [code], turned with the trailer's heading while towed. **To find in slice 1** [A]: whether that drawing also draws our overlays (the Fossor's house and its arm); if not, the arm's comp draws them, with the arm tucked for travel. The trailer's own picture shows its ramps up while towed and down while loading |
| **LL5** | Weighed as the hitch weighs | What it holds weighs `CompPhobosSling.LoadKilograms`: our empty figure, cargo, crew and carried loads (a Fossor with fuel about 21,400 kg) [code], through `IVehicleCarriedLoad`, so the truck's engine and the caravan feel it at once (`CarriedLoads.Changed`) [code]. Card `ll-weight` |
| **LL6** | The tow | No new rule: the hitch's forecast before coupling, its speed cap while towing, and its weight on the world map (hitch slice 3) [code]. A laden trailer behind a Talus: 5,500 + 21,400 = **about 27,000 kg**, nearly three times the truck [A]. The forecast says so plainly first, as for any over-heavy tow (Framework 0.185.0) [code] |
| **LL7** | Loading | The machine's driver drives it up the ramps at a crawl; at the top it is taken aboard. **A machine that cannot move** (no fuel, a thrown track, wrecked) is pulled aboard by the truck's recovery winch where one is fitted (`ll-s2`). Card `ll-loading` |
| **LL8** | Chaining down | Four chains, front and rear, as the guide asks of a tracked machine [S]; work while loading [A]. No load shifts by chance: an unchained load is simply not allowed to leave (the honest-data rule). Card `ll-chains` |
| **LL9** | The crew | **The player chooses at loading** (the owner picked both, `ll-crew`) [O]: **stay in the machine**, held with it on the deck, or **get down**, into the truck's cab if a seat is free, as a real operator rides with the driver [C], else on foot beside it. The aircraft hold seats its crew in the carrier, which a trailer has none of [code]. **To find in slice 1** [A]: whether people inside a held vehicle still eat, sleep and count as the caravan's own; if not, the low loader makes sure they do, since a crew frozen in the machine for a long trip would be a fault |
| **LL10** | Telling other mods it moved | The owner's answer [O]: Vehicle Framework's "this vehicle was moved" notice where the hitch sets a towed vehicle's place (`CompPhobosHitch`, `TowTravel`), for every towed vehicle, not only this trailer, and towing checked again afterwards |
| **LL11** | Unloading | Ramps down; the machine is put out on clear ground behind the ramps (the hold's `VehicleHolds.RampCell` and its search for a clear spot) [code], with its driver aboard if near. The button stays in view and greyed while there is no room behind, or the trailer moves (the shared rule) |
| **LL12** | Destroyed with a machine aboard | As the hold: the machine is put out beside it [code]. It takes what destroyed the trailer as it would standing there, no more [A] |
| **LL13** | The logbook | The machine's trips log records the distance it was carried, apart from the distance it drove (`ll-s2`) [A] |
| **LL14** | Contracts and mines | Fossor slice F5's contracts and world industry's mines reckon a machine's journey at the trailer's speed when one is on hand (`ll-s2`) [A] |
| **LL15** | A prime mover and a low loader on a fifth wheel | A tractor unit of our own, a gooseneck semitrailer whose front rests on it, part of the load's weight on its driven axles as grip, as an articulated rear half's is today (`drivenAxle`) [code]. Wanted by the owner (`ll-coupling`: both) [O]; slice `ll-s3`, after the tag trailer. The honest home of the sketch's "weight passed to the tractor". Its figures, and whether its gooseneck comes off so a machine drives on from the front, are planned when that slice is opened [A] |
| **LL16** | The aircraft holds weigh by our figures | The owner's answer to `ll-aircraft-hold-weight` [O]: "Yes, as a change of its own". The holds weigh a vehicle by `CompPhobosSling.LoadKilograms`, as the hitch does, instead of `Airdrop.VehicleKg`. **Not a slice of this project**: a fix of its own in D'thorga Framework, with its own changelog entry, which `ll-s1` then reuses. **Done** (Framework 0.797.1): `Airdrop.VehicleKg` now returns `CompPhobosSling.LoadKilograms`, so every caller weighs by our figures: the hold's limit and its tab, the carrier's own weight, the drop platforms' limits (parachutes), and a low extraction's; a code guard (`vehicle-weight-our-figure`) refuses a new use of the mass stat; test row 2773 [code] |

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

**Speed, as a check.** The Fossor's own move speed is 4 against the Talus's 11 [code]. On the world map a caravan moves at its slowest member [C],
so a Fossor in a caravan holds the convoy to its crawl. On the trailer it is no member at all, as a towed trailer is not [code], and the convoy
moves at the truck's laden pace instead [A].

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
| **ll-s1** | The trailer: a held machine on a tri-axle tag trailer, driven on and off, chained, drawn on its deck, weighed as the hitch weighs; towed vehicles tell other mods they moved | LL1-LL12 | A go; the trailer's picture (a paid pick). The aircraft holds' weighing fix (LL16), which it reuses, is done | A Fossor rides to another tile with its tracks' wear unchanged |
| **ll-s2** | A machine that cannot move, winched aboard; the logbook's carried distance; contracts and mines that reckon the trailer's speed | LL7, LL13, LL14 | `ll-s1`; a go; Fossor slice F5 for the contracts | A Fossor with a thrown track is brought home |
| **ll-s3** | A prime mover and a gooseneck low loader on its fifth wheel, the load's weight on its driven axles | LL15 | `ll-s1`; a go; its own plan and cards when opened; two pictures (the prime mover, the low loader) | A Fossor crosses the world behind our own prime mover, faster up hills than behind a Talus |

Built in D'thorga Framework (the hold on a trailer, the weighing, the drawing, the moved notice) and D'thorga Vehicles (the trailer itself) [A].
Each new item gets a row in `config/trade-stock.json` when it is built.

## Questions for the owner

Every card is answered ([the owner's choices](#the-owners-choices)); none is open. The last, `ll-brand`, asked which maker's name the
low loader and, later, the gooseneck carry, and the owner chose **Haulwright** (19 Dec 2026) [O]: the **Haulwright HW30 tag low loader** and the
**Haulwright HW50 gooseneck low loader**. Corbel and Tarsus were the other two offered. The agent's lean was Haulwright: it reads as a maker
("wright", as in wainwright and shipwright), says it hauls, and leaves the plain words "low loader" after it [A].

**The names were checked on 19 Dec 2026** [A]: none is a Def name, a label or a mod name among the owner's active mods (`scripts/query-defs.py`),
and a web search found no trailer maker using any of them. Corbel (a stone bracket that carries a load) and Tarsus (an ankle, as the Talus is an
ankle bone) keep the family of our other names; Haulwright sounds the most like a company, which the owner asked for.

## Who chose what

- **Owner**: the low loader among the Fossor's sketches; the held-machine requirement; other mods told of towed moves the next time towing is
  worked on; the nine answers above (19 Dec 2026), among them the tag trailer and the gooseneck both, the crew's choice at loading, and a
  commercial-like brand name, then **Haulwright** of the three offered (`ll-brand`).
- **Agent**: the tri-axle tag trailer as the first of the two, every figure in the rows, the slices and their order, the loading order, the
  reading of the two crew answers as a choice at loading, and the three brand names offered.

## What a next game would need

The rules here are game-free: a held vehicle weighs what the tow weighs, carried distance wears no running gear, a load must be secured before it
leaves. A next game brings its own way of holding one vehicle inside another, of drawing it there, and of telling the engine it moved.

**Linked from [keeping the F-35B](vehicle-f35b-keeping.md)** (23 Dec 2026, design only): JK16: a jet that cannot fly, or her wreck, may be carried home on the trailer.
