# The strategic submarine: a hub record (15 Dec 2026)

**Status (30 Dec 2026):** being built; this page is the hub. **Built:** her hull, rooms, plant, people, tubes, yard, what others
make of her, and buying her. **Not built:** escape, rescue and raising her (`sub-ls-s2` to `sub-ls-s5`), other factions' boats at
sea (`sub-s11.3`, `sub-s11.4`), her masts, a repeater in the air and her fix (SB44 to SB46), chlorine (SB27). **Waits on:**
pictures for the rescue chambers and the suit.

**Out of date below** (found by reading, 30 Dec 2026; mend each when you next work here, then take its line out):

- Territories as "designed": built.
- Part G's ELF line as waiting on cards: built (`sub-s5`).

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code today (with
`scripts/query-code.py`, the game's 1.7 build), **[S]** a source says so ([sources](#sources)), **[I]** the agent's inference.

**This is a hub.** Every row is at overview depth. Each part gets a record of its own when it is taken up, as the satellites and
computers records did; this one stays the map of what waits on what.

## Where it came from

The owner, 15 Dec 2026 [O]: "I wish to introduce a very large, strategic-weapon capable, nuclear submarine into the game of Rimworld
via our mods. You'll have the capability to enter it via the pocket room functionality and it'll be decked out as such, according to the
player's own whims and what necessitates as functionally required for the sub to operate, through custom objects and paid artwork
created by us, plus possible interoperability with other, third-party mods and perhaps vanilla functionality at that. In order to save
performance, like when travelling long-distances, the pocket room will be minimized/closed and certain assumptions about the vehicle
itself and the pawns inside will be made instead." And: "strictly a research and record purview", with the expectation that "it will
have further, downstream effects onto the rest of our Rimworld mods and how we work".

Later the same day [O]: "this is going to be such an AWESOME feature, an accumulation of everything we have achieved so far", and "We
need to look a few generations ahead".

## Read this first

- **She cannot be life-size on a map.** A real missile boat is some 170 metres long ([the boats](#the-real-boats)); the largest ordinary
  map is 325 cells, and the owner's own sea loses a stretch to a hull 11 cells wide
  ([measured for the workboat](working-boats.md#how-large-she-can-be)). She is modest outside and large inside.
- **An open room is a whole map, and every installed mod runs on it too.** The game ticks every map, pocket maps among them, whether
  anyone looks or not [C: `TickManager.DoSingleTick`]. Our own mods alone bring 40 map components [C: `src/`]. That is why the room
  closes, and why the whole design starts from the closed boat.
- **She may be open at any time, under way too** (the owner's answer, SB74), so a room of about 1,500 cells open for a whole
  patrol is the case to measure. Closing stays the player's way to save performance.
- **No room of her size is measured.** The Osprey's little cabin "uses next-to-no resources" (the owner, 23 Dec 2026, from their own
  recordings), which closed row CB0 of [outstanding work](../outstanding-work.md); a room of 1,500 cells is another size.
- **Removing a pocket map reports the player's people still on it as lost** [C: `PocketMapUtility.DestroyPocketMap`,
  `MapDeiniter.PassPawnsToWorld`]. Closing therefore moves everyone and everything off first, and checks, before the map goes.
- **A map holds more than things**: zones, areas, floors, roofs, room temperatures, gases, designations. The game's own gravship
  carries all of those when it lifts off [C]; ours must too (SB5).
- **People do not walk between maps by themselves.** A second room needs explicit bridges of ours (SB20). Rooms beyond the main deck
  are for a watch or a job, never for living.
- **It reverses a rule of the owner's for this boat.** "Submarines get no walkable gravship-style interior, because of its
  performance cost" (10 Nov 2026). On 22 Nov the owner reopened it as a thought ("engineer with that performance constraint in mind
  and take the hit in realism with grace"); today's request is that engineering.
- **She stands on unfinished things**: rooms that close ([WB35](working-boats.md#rooms-that-close-wb35), designed), a large hull
  (unmeasured), the later slices of [the machine model](../machines-and-chemistry/machine-systems.md), and other factions' boats that think (not designed).
  [The order of slices](#the-order-of-slices) builds each on land or on a smaller boat first.
- **Nothing of ours shoots down a ballistic or cruise missile today** [C: [radar and air defence](../signals-and-defence/radar-and-air-defence.md): the
  SAMs fire at aircraft, pods and held air raids]. The CIWS and interceptors in the owner's game are other authors'. It bears on the
  one card the owner left open (SB61).
- **She needs a coast.** An inland colony gets her land pieces (the power station, the silo, the VLF station) and no boat; the mod's
  page must say so.

## The four questions, for the whole

| | |
| --- | --- |
| **What it lets the player do** | Build, fit out and crew a great boat of their own; live in her and walk her decks; send her out for a season; keep a peace by being known to have her; and, if it comes to it, strike anywhere on the planet |
| **What it stops them doing** | Having it for nothing: she takes a coast, a dry dock, a crew the colony must spare for months, and a plant that fits her five budgets (SB15). Firing costs what the world then thinks of them |
| **How it changes the way they play** | The colony gains a second home that leaves. Whom to send, what to build aboard and when to bring her back become the season's questions. Wars are weighed against a weapon nobody wants used |
| **Who else notices** | Every faction that learns of her (SB52), their hunters, the trust ledger and the treaties, towns she calls at, the living economy while she is built, recon satellites, the radar picture, the crew's families by mail, and the colony's own moods |

## The owner's choices (15 Dec 2026)

**By card**, every option offered recorded:

| Card | Offered | The owner chose |
| --- | --- | --- |
| **Her hull on a colony map** | A scaled hull at a berth (the lean); offshore only, never on a colony map; as large as the game bears | **"Scaled hull at a berth"** [O]: about 9 by 45 cells [A, to be measured], larger inside than outside, anchoring offshore where a coast cannot take her |
| **Fitting out her inside** | A fixed hull with free decks (the lean); a fixed plan with only furniture the game can pack; wholly free like a gravship | **"Fixed hull, free decks"** [O]: her pressure hull, bulkheads and tubes come from her plan; all other floor is the player's, for any building |
| **Another faction's boat firing on the player** | A setting, off at first (the lean); never; only in a World War of ours; at allies and clients but never home | **Left open, in the owner's words** [O]: "We'll weigh-up the negatives and positives as we approach them, because given the conflict presented now, we do have such alternatives as CIWS and SAM, for instance. So the player does have the opportunity to fight back. We've got to measure the 'overall' risk, I suppose, and whether the average player is going to take the appropriate precautions to prepare themselves or not. We can't always be holding their hand" (SB61) |
| **Real basis** | Our own design, Typhoon-inspired (the lean); the Typhoon as she was; the Ohio as she was; our own from the best of each | **"Our own, Typhoon-inspired"** [O]: two hulls side by side, tubes ahead of the sail, a pool and a sauna, patrols under ice |

**In conversation:**

- **A room of its own for the plant** [O]: "we could have the nuclear reactor in one pocket map, and just a simplification of it (i.e.
  exterior) when viewing it inside the hull view pocket map". Then: "the 'reactor' pocket map can be literally anything the player
  decides it to be, a Rimatomics reactor, a bunch of chemfuel generators to simulate a diesel sub, etc." (SB17, SB21 to SB27).
- **Her own mod** [O]: "we should make this sub its own, fully dedicated, mod, that pulls from our other mods and third-party ones as
  necessary, either as soft or hard dependencies" ([her own mod](#her-own-mod)).
- **Her own things, heavily** [O]: the mod "would benefit HEAVILY from custom artwork/furniture/objects/etc in many places, just maybe
  not so heavily in the engine room as much anymore, now that we are moving forward with a more genericized approach there"
  ([her own things](#her-own-things)).
- **Nine more cards, answered on the Decisions page the same day** [O]: [the cards](#the-cards) has each with every option. One went
  against the agent's lean: she may be open **"Always, under way too"** (SB74).
- **A deep-diving hull for later** [O]: "Add a deep-diving hull like Komsomolets to the generations ahead"
  ([generations ahead](#generations-ahead)).
- **The VLF station and the ELF line as two things** [O]: asked whether the far lower band should be its own row, a place on the
  world map and not a building, the owner said "Yes, split SB43 into VLF station and ELF line!" (SB43, SB73).

## What is there already

| What | Where | State |
| --- | --- | --- |
| Diving, being spotted, the reserve, stale air, the listening array, active sonar | [The submersibles framework](../archive/submarine-framework.md); `src/PhobosFramework.Vehicles/Systems/CompPhobosSubmersible.cs` | Built; set aside 20 Nov 2026 |
| Walk-in cabins on pocket maps, opened on demand and removed when empty | `src/PhobosFramework.Vehicles/Cabins/VehicleCabins.cs`; [the cabins' record](../archive/vehicle-cabins.md) | Built for the Osprey. A cabin already stays open while its aircraft is off every map, in flight [C: `VehicleCabins.RareLook`] |
| Rooms that close: a ship's rooms held as a list, the map only a view | [Working boats, WB35](working-boats.md#rooms-that-close-wb35) | Designed for the 9 by 25 workboat |
| Life aboard without a map: bunks, meals, water, watches at the wheel | [Camping and life aboard](../systems/camping-and-life-aboard.md) | Built |
| One model for a vehicle's and a building's systems, with shedding | [Machine systems](../machines-and-chemistry/machine-systems.md) | Slices 1 and 2 built. **No reactor of ours exists, and none will** [O, 15 Dec 2026]; the RTG and the diesel set do |
| Leaving a map by our own code, straight up | [Striking another map](../archive/cross-map-strikes.md) | Research |
| Silos, hatches, cold and hot launches, propellants | [The launch kit](../archive/launch-kit.md) | LK1 to LK10 built |
| What a strike does: blast, dose, fallout with a plume, the pulse and the radio blackout | [Strike effects](../world/nuclear-strike-effects.md), [radiation bursts](../archive/radiation-bursts.md), [ground fallout](../world/nuclear-strike-effects.md#fallout-in-the-ground-29-nov-2026), [the pulse](../world/nuclear-pulse-and-radio.md) | Mostly built |
| Wars, treaties, the trust ledger, client states | [Client states, wars and diplomacy](../world/client-states-wars-diplomacy.md) | Built to diplomacy step 1 |
| Land, with 2 tiles of coastal water | [Territories](../archive/territories.md) | Designed |
| Radar with one picture of contacts; SAMs; recon satellites with dated marks on the world map | [Radar and air defence](../signals-and-defence/radar-and-air-defence.md), [recon satellites](../space/recon-satellites.md) | Built in part. No VLF band ([designed](submarine-signals.md)), no navigation satellite |
| The sea at any tile and hour; harbours; a sinking of our own | [Working boats](working-boats.md) | Part built |
| The Seabed Crawler, a research submarine | [Its record](../archive/vehicle-seabed-crawler.md) | Built; off the build menu since 20 Nov 2026 |

**On the Workshop** (the search for "submarine", read in the owner's browser on 15 Dec 2026): 19 items, none of them named for
submarines and none, by its title, a submarine on Vehicle Framework. Titles only were read; "Ocean Overhaul – Vehicles" and "Ocean Floor"
are the nearest and are to be read before a name is fixed. The gap found on 9 Nov 2026
([the research record](../archive/military-vehicles-research.md)) still looks open.

## The idea in one picture

**The boat is a ledger of what she holds. A pocket map is a way to look at it and walk about in it.** [A]

```mermaid
flowchart LR
    subgraph Closed["Closed: nothing of hers ticks but her sums"]
        L[The ledger: every thing, person, zone and floor she holds]
        C[The census: what those things add up to]
        S[Her sums, each game hour: power, air, food, quiet, posts]
        L --> C --> S
    end
    subgraph Open["Open: one small map"]
        M[Her main deck, walked and worked]
    end
    Closed -- "open her: set everything out, then settle up" --> Open
    Open -- "close her: lift everything off, check, count" --> Closed
    S -- "the same sums run her either way" --> M
    E[Another faction's boat] -. "only ever the closed side" .-> Closed
```

## Part A: closed first (SB1 to SB8, and SB74)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| SB1 | **The ledger** [A] | She holds her rooms as a saved list: every thing and person with its place, and what the map held that is no thing (SB5). It has a version number and conversions from its first save | **Lets** her cost nothing of her own while closed. **Stops** nothing. **Changes** where her state lives: on her, never on a map. **Noticed by** saves, and `query-save.py` | None |
| SB2 | **The census** [A] | At closing, and at each look while open, what the player built is counted by what it does: berths, meals a day, stores, benches, air made and cleaned, watts, noise, weight. Counted by effect, never by a thing's name, so another mod's bed is a bed | **Lets** the assumptions come from the player's own boat. **Stops** a boat with a poor galley feeding her crew well by being closed. **Changes** what is worth building aboard. **Noticed by** her window (SB8) | None |
| SB3 | **Her sums** [A] | Closed, she runs once a game hour on the census: power made and used, air, food and water, who stands which watch, her quiet. Game-free rules in the Framework's `Rules/`, with tests | **Lets** a season at sea pass at the cost of a caravan. **Stops** nothing. **Noticed by** moods, stores, the reserve | None |
| SB4 | **Settling up** [A] | At opening, what happened while closed is applied to the real things: food eaten and spoilt, fuel burnt, stores used, crops grown, wear, dirt. A stated list of what is settled and what is frozen | **Lets** nothing be had free by closing, and nothing be lost by it. **Stops** a closed room being a free freezer. **Noticed by** whoever opens her after a patrol | Low: a figure settled wrongly is a fault, found by SB6 |
| SB5 | **Everything a map holds** [C for the game's list] | The game's gravship carries, besides things and people: roofs, floors and their colours, floor designations, gases, room temperatures, power switches, wire connections, stockpiles, growing zones, allowed areas, the home and roof areas, storage groups, and blueprints and frames [C: `RimWorld.Planet.Gravship`, `MoveableAreas`, `ShouldBringOnGravship`]; it repoints bills afterwards [C: `GravshipUtility.UpdateBillDestinations`]. Ours carries the same list, in our own code | **Lets** a layout come back exactly. **Stops** a silent loss of zones or areas. **Noticed by** nobody, if it works | Low |
| SB6 | **The round trip** [A, from WB35] | A full boat is closed and opened a hundred times on the owner's own mod list and compared, thing by thing. `game-runs.py` can run it; **no release waits for it** (the owner, 23 Dec 2026: ["Drop it"](../archive/rooms-that-close.md#two-checks-dropped-23-dec-2026)) | **Lets** the owner trust closing. **Noticed by** the gate | None |
| SB7 | **The closed boat is the other side's boat** [A] | Another faction's boat is only ever a ledger and its sums, made from a plan. She gets a map only when someone boards her (SB59) | **Lets** several hostile boats cost almost nothing. **Stops** the player seeing inside a boat their people have not entered. **Noticed by** the rule "design every submarine mechanic for enemy submarines" | None |
| SB8 | **Her window** [A] | Closed is most of her life, so this is her main screen: a cutaway with her compartments, who is at which post, the five budgets (SB15), her plant, the plot of contacts. Built on [the vehicle schematic](../archive/vehicle-schematic.md). Every action a visible button; every sound cue a sight cue as well | **Lets** her be run without opening her. **Stops** nothing. **Changes** how often she needs opening: for pleasure and for trouble, not for every order. **Noticed by** the player | None |
| SB74 | **Open whenever the player wishes, under way too** [O, by card: "Always, under way too"; the agent's lean was only while stopped] | She may be opened and walked at her berth, at anchor, stopped or sailing, surfaced or deep. **Closing is the player's order**, and stays the way to save performance, as the owner first asked. Open and under way, her decks are a real map: people eat real meals and work real benches, and the census still feeds her hull its figures at each look (power, weight, quiet) [A]. Our Osprey's cabin already stays open while its aircraft is off every map [C]. A hit lands on the real things at once (SB42). Her window says plainly that she is open and for how long [A]. A standing order of the player's may close her when the last person looking leaves [A: off unless chosen] | **Lets** battle stations, a chase and a whole patrol's life be walked and seen. **Stops** nothing. **Changes** closing from a rule into a choice of performance. **Noticed by** the player's frame time: every installed mod runs on her map for as long as it is open, which may now be weeks | None to the player's things. **The cost is the price, and it is unmeasured**: a room of about 1,500 cells open for a whole patrol is now the case to measure before any build |

**What is lifted off, and how [A].** Things and people are taken off the map and held, as the gravship does it [C: `Thing.PreSwapMap`,
`DeSpawn(DestroyMode.WillReplace)`, then `PostSwapMap` on setting down], not packed into boxes. So **any building may stand on her free
floor**, the game's or another mod's, which WB35's "only furniture the game can pack" could not allow. Held things do not tick: the
game's gravship does not tick what it carries either [C: `Gravship.TickInterval`]. A thing whose Def says it is not brought along on a
gravship (`bringAlongOnGravship`) is refused on her floor with that reason [A].

**What is settled and what is frozen [A]**, to be completed in the part's own record:

| Settled at opening | Frozen while closed (a stated limit) |
| --- | --- |
| Food eaten, by our life-aboard rules; spoiling, from the hours closed and whether the cold room had power | Another mod's machine with its own inner state: it is as it was left (SB26) |
| Fuel burnt and battery charge, from the plant's sums | Plants, unless a sunlamp room was counted in the census |
| Stores used by posts that work closed (bench bills, medicine) | Art, books and other slow things with no figure in the census |
| Dirt, wear on her own machines, people's needs and skills | Anything the census does not know. The window lists these by name, so nothing is frozen in secret |

## Part B: the hull and her rooms (SB9 to SB20)

**Its own record: [her hull and her rooms](../archive/strategic-submarine-hull.md)** (16 Dec 2026; the measuring hull built in D'thorga
Submarines 0.1.0; SH1 to SH29, its six `sh-` cards answered the same day): her size and look outside, the measuring hull, one deck of two hulls and a middle,
her plan as a Framework Def, her fixed pieces, her free floor, the five budgets with what each does when short, her berth, and her
pictures. It found that **the image service cannot draw her whole at the size the art rule asks** (card `sh-outside-drawing`).

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| SB9 | **The hull outside** [O for the kind; the figures A] | A Sea vehicle of Vehicle Framework, about **9 by 45 cells**, to the [vehicle standard](../vehicles/vehicle-standard.md), with the submersible comp she already has a framework for. 9 wide is what the owner's sea takes; the length is to be measured on a plain hull before any picture is paid for | **Lets** her lie at the colony, seen. **Stops** at rivers, coves and small coasts: she is refused a map that cannot take her, before she sails. **Noticed by** raiders, recon satellites, anyone looking at the harbour | The large hull's cost on a map is unmeasured |
| SB10 | **Her berth and basin** [A] | She moors at a jetty of [the harbour](working-boats.md#part-six-harbours-passage-and-work-wb16-to-wb19-wb32-wb33) long enough for her, on shore power and shore pipes. The mooring shows her berth, her basin and her way out, and refuses a bad place | **Lets** her be a building with a hull at home. **Changes** where a coastal colony builds. **Noticed by** the power net | None |
| SB11 | **Anchoring off** [O] | Where a coast cannot take her she lies off it in deep water, a place on the world map, as WB39's ship does. A ship's boat or a helicopter is the way ashore | **Lets** her visit any coast. **Stops** her crew walking ashore. **Noticed by** the town whose bay it is | None |
| SB12 | **One deck, two hulls** [A] | Her inside is **one continuous floor**: two long pressure hulls side by side, joined by cross passages, with the tubes standing between them forward and the control room amidships. It is the Typhoon's own shape [S] and it means **nobody needs a ladder**: the game's path finder has no step that jumps within a map [I], and people change maps only by a job (SB20). About 21 by 62 cells [A], on a map of 23 by 64 with its wall | **Lets** people live aboard by the game's own ways. **Stops** a second deck. **Changes** nothing else | None |
| SB13 | **Her fixed pieces** [O] | From her plan, never moved by the player: the pressure hull's wall, the bulkheads and watertight doors, the tubes, the torpedo tubes, the control room's stations, the main switchboard (SB22), the hatches | **Lets** her always be able to sail and dive. **Stops** a boat with no helm. **Noticed by** her look | None |
| SB14 | **Her free floor** [O] | Everything else is the player's: any building, zone and stockpile, ours or another mod's. Each place on the plan says what it is for (living, stores, working), as advice and never a rule [A] | **Lets** "the player's own whims". **Stops** only what the five budgets stop (SB15). **Noticed by** the census | None |
| SB15 | **Five budgets** [A] | **Weight and trim, power, cooling, air, and quiet**, each worked out from what is built and shown where the player builds, before they pay. Over weight she dives slowly or not at all; short of air her crew cannot all be aboard below; short of cooling her plant is held back | **Lets** freedom mean something. **Stops** an impossible boat, with the figure and the reason. **Changes** what "a good layout" is. **Noticed by** her dive control, her reserve, her finders | Low |
| SB16 | **Quiet comes from what is built** [A] | Each machine adds to her noise while it runs. "Silent running" is the machine model's shedding, ordered by noise instead of by charge: the workshop, the galley and the laundry stop; the plant is held low | **Lets** the player choose between comfort and not being found. **Stops** a floating factory being a quiet boat. **Noticed by** SB40 | None |
| SB17 | **Her rooms** [O] | The main deck, and **a room of its own for her plant** (the owner's idea), "with the option to add further ones in the future as need be" [O, by card]. So a host holds a list of rooms from its first save, never a fixed two [A]. Each room is a ledger of its own, open or closed by itself | **Lets** the plant be open for a repair while the decks stay closed, or the other way. **Stops** nothing. **Noticed by** her window | The bridges (SB20) |
| SB18 | **Walk-in machines** [O for the idea; the rest A] | A machine of ours may have an inside: in the room where it stands it is one block, drawn from outside with its state shown; its inside is laid out fresh from a Def each time someone goes in, as the Osprey's cabin is, and removed when they leave. Its state lives on the machine model, so nothing inside needs saving. First: our own reactor (SB25) | **Lets** work inside a machine be seen and walked: where a person stands and for how long. **Stops** nothing: the machine runs the same, opened or not. **Noticed by** dose, repairs | Per machine |
| SB19 | **Siblings, and one at a time** [A; C for the reason] | The game takes any map as a pocket map's source [C: `PocketMapUtility.GeneratePocketMap`], but looks only one level up for threat points, transport ships and wealth [C: the uses of `PocketMapParent.sourceMap`]. So no room hangs from another room: every room of hers hangs from the same real map, and only its door stands in the room beside it. One room besides the main deck is open at a time [A: a default for the owner to revise as rooms are added], and she does not close while someone is in one: she waits, and says why | **Lets** the game's own code keep working. **Stops** two or three maps running for one boat. **Noticed by** the cost | None |
| SB20 | **Three bridges between rooms** [A] | **A watch bill**: a job of ours takes a person to their post in the other room and home again. **A trunk**: goods hauled to it arrive in the other room, as the game's own portal already does [C: `PortalContainerProxy.TryAdd`, `WorkGiver_HaulToPortal`]. **A bus**: power, and later pipes, by the census (SB22). Nothing else crosses | **Lets** a second room work. **Stops** general reaching between rooms, which another framework needs about 375 patches for ([weighed here](working-boats.md#vehicle-map-framework-weighed)). **Noticed by** whoever hauls fuel | The watch bill is new work-giving, the hardest code in this part |

**Why the hull is not bigger [A].** The outside is what Vehicle Framework must move and every map must make room for; the inside is
only a map's size. So the outside stays at what the owner's sea takes, and the inside is where "very large" lives. A real boat of her
kind is about four times as long as ours is drawn [S].

## Part C: her plant (SB21 to SB27)

**The owner's rule [O]: the plant's room is whatever the player builds in it.**

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| SB21 | **She is electric drive** [A] | Whatever makes watts moves her: her motors take power from her switchboard, and her speed comes from the watts given to them. It is the one rule under which any mod's generator can drive her. Real boats have been built so [S: diesel-electric boats] | **Lets** another mod's reactor, chemfuel generators, our radioisotope generators or anything else be her plant. **Stops** a plant too small moving her fast. **Changes** nothing for a player who builds none: she lies at her berth on shore power | None |
| SB22 | **The census is the cable** [A] | Power does not cross maps. At each look the plant room's net is counted (watts spare, fuel burnt an hour, charge held) and the fixed switchboard on the main deck gives out that figure. Closed, the same figure runs her | **Lets** two rooms share power, open or closed. **Stops** nothing. **Noticed by** every machine aboard | Low: a look is a rare tick, so a change shows a few seconds late |
| SB23 | **Her reserve is her real batteries** [A] | The dive reserve of [the submersibles record](../archive/submarine-framework.md) becomes the charge in the batteries the player built, as that record's next slice 2 asked. Things shed themselves before she is flat, comforts first, what starts the plant last (the shared rule on stored charge) | **Lets** a bigger battery well buy a longer silence. **Stops** a boat with no batteries staying down without a plant that needs no air. **Noticed by** the reserve bar | None |
| SB24 | **Fire needs air** [O, by card 15 Dec 2026: "Yes, as real boats"; the rest A] | A generator that burns fuel runs surfaced, or at periscope depth with the snorkel mast up. Deeper it is held off, and says so. Told by a mark in XML on the generator, first guessed from what it burns [I: to be tried on the owner's list with `query-defs.py`]. Run anyway by order, it eats the boat's air: stale air comes fast | **Lets** "a bunch of chemfuel generators" be an honest diesel boat [O]. **Stops** a diesel boat staying deep for weeks. **Changes** a patrol into dives between charges. **Noticed by** SB40: a snorkel is a mast, and masts are seen | Moderate, on: stale air has stages and warnings |
| SB25 | **Our own reactor: dropped** [O, 15 Dec 2026] | The owner: "nuclear power in the modding community for Rimworld is already well accounted for. RTGs, not so much though." No reactor of ours is made, for her or on land. A reactor in her plant room is another mod's (SB26). The rules written for ours (decay heat, the xenon wait) were taken out in Framework 0.712.0 | **Lets** the player's own nuclear mod be her plant. **Stops** a second, lesser reactor beside Rimatomics | None |
| SB26 | **Another mod's plant, as it was left** [A] | Rimatomics' reactor, or any other, works in her plant room as it does on land while that room is open. Closed, we can count its output and fuel but not its inner state (heat, wear of its rods): it is frozen as it was left, and the window says so. A tie-in of ours for one such mod may settle more | **Lets** the player use what they own [O]. **Stops** nothing. **Noticed by** the window's list of what is frozen | Low: a stated limit, never a surprise |
| SB27 | **What a plant can do to her** [A; the cases S in part] | Hydrogen from charging batteries [S]; chlorine when seawater reaches them [S for the event (USS S-4, S-5, K-56); the mechanism disputed]; a fire in a sealed hull. **Built but for chlorine** (Framework 0.832.0; [SP22 to SP29](../archive/strategic-submarine-plant.md#what-a-plant-can-do-to-her-hydrogen-chlorine-a-fire-in-a-sealed-hull-sp22-to-sp29-the-hubs-sb27-20-dec-2026)); chlorine waits for flooding (card `sb27-chlorine-flooding`). Each is a chain with warnings and a way out, on [our gases](../systems/gases-and-air.md), never one roll | **Lets** damage control be play. **Stops** ignoring the air monitor. **Noticed by** the sick bay | Each graded in [the settings](#settings-with-their-risk) |

## Part D: air, water and food (SB28 to SB31)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| SB28 | **Air made and air cleaned** [A; the machines S] | Machines of ours on the free floor: an electrolyser makes oxygen from water, a scrubber takes carbon dioxide out, a burner deals with the rest. Each takes power and gives the air budget a number of people. The one figure for the whole boat stays our stale air; no model of gases by pressure (the rule in `src/AGENTS.md`) | **Lets** a boat with a plant that needs no air stay down as long as her food lasts. **Stops** more people aboard below than her air plant serves. **Noticed by** stale air, the window | Moderate, on: stale air's stages |
| SB29 | **Air for a bad day** [A; S] | Chlorate candles give oxygen and lithium hydroxide takes carbon dioxide, with no power at all, for some days. Both are goods that [D'thorga Chemistry](../machines-and-chemistry/chemistry.md) could make, and both are carried in lockers. A candle that meets oil is a fire [S] | **Lets** a boat with a dead plant live long enough to be reached. **Stops** nothing. **Noticed by** the rescuers' clock (SB64) | Low |
| SB30 | **Water** [A] | A still makes fresh water from the sea with power, for drinking, washing and the electrolyser. With Dubs Bad Hygiene or D'thorga Water Tap it feeds their tanks; without, it is one figure | **Lets** months away. **Noticed by** the power budget | None |
| SB31 | **Food is the clock** [A] | With air and water made aboard, a patrol ends when the stores do. Real patrols run 70 to 90 days [S]; that food is what ends them is unverified. The cold room, the stores lockers and the galley set the figure; the census reads them | **Lets** a patrol's length be the player's to plan. **Stops** a patrol longer than her stores. **Changes** what a long-range boat is: a pantry with a hull. **Noticed by** the galley, moods, the window's "days left" | Low: hunger has stages and the way home is known |

## Part E: her people (SB32 to SB37)

**Its own record: [her people](strategic-submarine-people.md)** (18 Dec 2026, design only; PE1 to PE36, its ten `pe-` cards answered by the owner the same day):
posts and three watches of eight hours, with a Watch hour in the game's schedule and the watch bill as sums while closed; a named
captain for the standing order; her comforts; holding her riders to her deck's daylight, a daylight room, and air on the casing;
settling lines for outdoors, rest, recreation and dated memories, so closing her is no holiday; who may be aboard; letters from
what happened at home, 60 words a week, bad news held, answers at periscope depth; a worsening condition holding her open, and
sickness in shared air by exposure hours; and, by the owner's own answer, a slow vitamin D condition behind a setting, off unless chosen. It found that **the game cures the outdoors need in anyone not on a map**, and that
**the game's sun lamp does nothing for it** [C].

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| SB32 | **Posts and watches** [A; [her people](strategic-submarine-people.md#posts-and-watches-sb32-and-the-watch-bill-sb20), PE1 to PE12] | Posts at the fixed stations: the helm, the planes and ballast, sonar, the plant, signals. A watch bill shares them round the clock; [the night watches](../systems/camping-and-life-aboard.md#driving-through-the-night) are its start. Four on watch to sail her deep, two in harbour; upgrades cut posts, never to none | **Lets** her sail on while people sleep. **Stops** two people taking her across an ocean. **Changes** whom the colony can spare for a season. **Noticed by** the empty beds at home | None |
| SB33 | **Who may be aboard** [A; [her people](strategic-submarine-people.md#who-may-be-aboard-sb33), PE25] | Anyone a caravan may carry. The record's own part says what each means closed: children, animals, prisoners (a brig is a room on the free floor), guests, and crew who do not breathe and so cost the air budget nothing. Births, deaths and operations happen while closed by the same rules a caravan has; an operation under way holds her open, as in WB35 | **Lets** her be a home. **Stops** nothing. **Noticed by** the census | Low |
| SB34 | **Months without daylight** [C for the game's need; the rest A; [her people](strategic-submarine-people.md#months-without-daylight-sb34), PE17 to PE21] | On her decks the game's own need for the outdoors falls as it does under any roof [C: `Need_Outdoors.NeedInterval`]. But the game **raises** that need for anyone not on a map, as if they stood under open sky [C: the same method], so a closed boat would cure it. Ours holds it to what her decks would give. A sunlamp room is the cure aboard; surfacing with the hatch open is the cure at sea | **Lets** a long patrol weigh on a crew honestly. **Stops** closing her being a holiday. **Changes** who likes going. **Noticed by** moods | Low: one need, with its own warnings |
| SB35 | **Mail that cannot be answered** [A; S; [her people](strategic-submarine-people.md#mail-that-cannot-be-answered-sb35), PE26 to PE30] | Deep, she receives and cannot send (SB43). [Radio mail](../archive/radio-mail-answers.md) reaches her crew a few lines at a time, as the real "familygrams" did [S]; answers wait for periscope depth, and are heard (SB40) | **Lets** the colony stay in the crew's days. **Stops** a chat. **Noticed by** moods on both sides, the mail window | None |
| SB36 | **Comforts** [A; S; [her people](strategic-submarine-people.md#comforts-sb36), PE13 to PE16] | The real boat she is drawn from had a pool and a sauna for patrols of months [S]. Ours are things on the free floor, each moving a need that the census counts. A pool is left to other mods (Dubs Bad Hygiene above all), whose own can be built aboard [O, 23 Dec 2026]. Space is the price: a sauna is floor a bunk could stand on | **Lets** a happy boat be a choice with a cost. **Noticed by** moods, the weight budget | None |
| SB37 | **Sick at sea** [A; [her people](strategic-submarine-people.md#sick-at-sea-sb37), PE31 to PE35] | The sick bay berth and [D'thorga Medical](../systems/medical-injuries-and-care.md)'s care work aboard as on land. A sickness that spreads does so faster in shared air [A: one factor, authored]. There is no hospital to send for | **Lets** a doctor aboard matter. **Changes** who must go. **Noticed by** the watch bill, when half of it is in bed | Moderate, on |

## Part F: depth, being found, being hit (SB38 to SB42)

**Its own record: [depth, being found and being hit](../archive/submarine-finding-and-depth.md)** (15 Dec 2026; the ladder and finding by sums built in Framework 0.729.0, the rest on sf- cards; SF1 to SF24, seven
`sf-` cards): the depth ladder in data and the reserve from real batteries, finding any vessel by the sonar equation as a world service
of the Framework, the one picture of contacts, and damage by compartment. It found that **the game's sea is never deeper than 500
metres** [C], which bears on generation 2's deep-diving hull. **The owner answered its seven cards on 16 Dec 2026**: the game's
depths as they are, the ladder first, flooding on (and in the setup wizard), and speed by a slider.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| SB38 | **Depth, as a short ladder** [A] | Surfaced; periscope depth (masts up: she can send, fix her place, run a snorkel, and be seen by radar); launch depth; deep (quiet; the VLF station reaches her only by a wire or buoy trailed up toward the surface, and the ELF line's bell at every rung: SB43, SB73). Data, not code, so another boat may have other rungs. The submersibles record's yes-or-no dive becomes its first and last rungs, and its slice 5 | **Lets** each thing she does have a depth it is done at. **Stops** sending from deep, or hiding at periscope depth. **Changes** a patrol into a rhythm of going up and down. **Noticed by** SB40, SB43, SB49 | None |
| SB39 | **Under the ice** [A; S] | Where the world has sea ice she can lie under it [S: the real boats did]. Nothing in the air finds her there. To launch or to send she must find thin ice and come up through it, which takes time and is heard | **Lets** the safest patrol there is. **Stops** a quick answer from under ice. **Noticed by** hunters, who must come under too | Moderate: a boat in trouble under ice cannot simply surface |
| SB40 | **Found by sums, never by a roll** [A] | On the world map each listener within reach adds up what she gives away each hour: her noise at her speed (SB16), masts up, every transmission, every launch. She is found when the sum passes what that listener can hear at that range; it fades when she is quiet. A world service of the Framework for **any** vessel, hers and theirs. **Sending the mail counts** as a transmission when this is built (the owner's answer to card `pe-mail-heard`, 20 Dec 2026: "When SB40 is built"; the mail of PE29) | **Lets** the player see why she was found, and have avoided it. **Stops** hiding while doing everything. **Noticed by** every hunter, and by the player's own listeners for the other side's boats | Honest data: no dice. The older on-map spotting chance follows this when it is next touched |
| SB41 | **One picture of contacts** [A] | What sonar hears, what radar sees and what a recon satellite marked are the same kind of contact, on the plot the radar already draws. Never a fourth model of "what we know is where" | **Lets** a bearing from her and a bearing from home make a place. **Noticed by** the radar console, her window | None |
| SB42 | **Damage both ways** [A] | The hull's parts outside map to compartments inside. A hit while closed lands in a compartment and on things the ledger lists there; opened, the damage is there to see and mend. A compartment can be shut off by its watertight doors, at the cost of what is in it | **Lets** a fight at sea leave marks the crew then live with. **Stops** closing her wiping damage away. **Noticed by** the weight budget (water is heavy), the sick bay | With SB63 |

## Part G: signals and knowing where she is (SB43 to SB46, and SB73)

**Its own record: [signals and knowing where she is](submarine-signals.md)** (15 Dec 2026, VL1 to VL20; its eight cards answered by
the owner on 16 Dec 2026; **slices 1 to 3 built 16 Dec 2026**, Signals and Society 0.496.0 and 0.497.0: the band, both stations, the
receivers, the broadcast and letters, ice and filler; the ELF line and the boat's rows wait on cards): the VLF band as part of the radio's link-budget kit, with a first station that sends Morse and a great station after North West
Cape (30,000 W [O]), one-way broadcasts and mail, and ties to numbers stations; the ELF line, whose bell reaches **hundreds of metres
down, not any depth** [O], about 300 m over the best rock [O, by card], and which carries code groups and slow letters, the slowest mail
there is [O, by card]; and her masts, a repeater in the air and her fix. One rule gives both bands their
depths: under water the sky's noise sinks with the signal, until it falls to the receiver's own.

All of it through D'thorga Signals and Society, on its own performance rules. Every figure will be labelled source, approximation or
authored, as the radio's rules ask.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| SB43 | **The VLF station** [O for the split; the rest A; S] | A new band, the very low frequencies. A land building of the radio's: a ring of tall masts round a taller one, over a mat of copper buried beneath, taking about a megawatt [S: Australia's own at North West Cape has 13 towers, the tallest 387 metres, and 386 km of buried copper]. A boat with a wire or a buoy trailed behind her hears it down to about 30 metres, as slow text (about 300 bits a second), and cannot answer [S]. The colony's orders, the news and the mail reach her so. Useful with no boat at all, for its reach [A] | **Lets** a boat on patrol be commanded. **Stops** a conversation with her. **Changes** how orders are written: short, and trusted to be carried out. **Noticed by** [signal delay](../radio/signal-delay.md), the mail, and anyone who strikes the station | None |
| SB73 | **The ELF line** [O for the split; the rest A; S] | **Not a building: a place on the world map.** A line many kilometres long, earthed at both ends, so the ground between is part of the antenna [S]. It works only over rock that conducts badly [S]; here, a tile whose rock is a hard kind such as granite [A: an authored stand-in; C: the game gives each tile two or three kinds of rock, fixed by the tile, `World.NaturalRockTypesIn`]. It takes megawatts and radiates a few watts [S: the real one took 2.6 megawatts and radiated about 8 watts]. **It carries a bell, never a message**: one short code group, slow to send [S: reportedly 15 minutes for three letters; our time authored], heard at every rung of her ladder and under ice [A: a simplification; the real waves reach hundreds of metres into the sea, a missile boat's working depth, S; a boat built to go far deeper would be beyond even the bell]. The code means "come up and listen"; the text then comes by SB43. Its pictures: a mark on the world map and a hut at each end [A]. Built after the station, as a later slice | **Lets** a deep boat stay deep without being deaf. **Stops** nothing: with no line, a boat comes up to listen by her own timetable. **Changes** where a faction that wants one must hold land ([territories](../archive/territories.md)). **Noticed by** the towns whose land it crosses, who may object, from honest data (whose land, and their trust): the first real design, over two-fifths of an American state, was stopped by the people who would have lived on it [S]. Also by the power budget, by a recon satellite (a line that long is seen), and by anyone who cuts it | None to the player's things |
| SB44 | **Masts at periscope depth** [A] | HF, VHF and the satellite dome work with a mast up, as on any vehicle of ours. Each minute of mast is exposure (SB40), and each transmission can be given a bearing | **Lets** her answer. **Stops** answering for nothing. **Noticed by** direction finders, radar | None |
| SB45 | **A repeater in the air** [A; S; players read "repeater", the radio's naming rule] | One of our aircraft with a long trailed wire can stand in for the shore station when it is gone or out of reach, as real ones do [S] | **Lets** command survive the loss of the station. **Noticed by** air defences | None |
| SB46 | **Where she thinks she is** [A; S] | Her navigation drifts with the hours and the distance since her last fix [S]. A fix needs a mast and a satellite, or a star sight on the surface. How far a missile lands from its mark follows from that drift along the track she really sailed: no roll [A: our own reasoning; the real link is unverified] | **Lets** care before a launch be rewarded. **Stops** firing well after a month deep without a fix. **Noticed by** the strike's place on the target map | None |

## Part H: her tubes (SB47 to SB51)

**Part H has its own record, [her tubes, our missile and a missile defence](../archive/strategic-submarine-tubes.md)** (17 Dec 2026, TB1 to TB27,
with SB62): a tube is one launch bay of the Framework's core, a land silo another, and the land half is built first.

**Her tubes on one screen with the land silos** is [launch control](../space/launch-control.md#lc-s7-as-built) (LC24 to LC31, built
22 Dec 2026): each tube a pad, her depth, keys, ice and damage as lamps, and a launch planned from her patrol box or where she is. Her fix
(SB46) shows as not modelled yet.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| SB47 | **A tube is a bay** [A] | Eight tubes [A; the real boat had twenty, S], each a bay of the vehicle standard that takes one load. What a tube may hold is a Def, so another mod can add a load in XML | **Lets** one boat be several, by what she carries. **Stops** her carrying everything at once. **Noticed by** the weight budget, and anyone who counts tubes (SB54) | None |
| SB48 | **Our own missile first** [A, the rule of 19 Nov 2026 on mounts] | A missile of ours built on [the launch kit](../archive/launch-kit.md), with our own warheads, plain ones first. An installed mod's warhead (InterRim Ballistic Missile's, The Dead Man's Switch's) is an optional load, never needed | **Lets** a player with only our mods arm her. **Noticed by** [the strike's effects](../world/nuclear-strike-effects.md), which are already ours | With the warhead |
| SB49 | **Launch from the world, in our own code** [A, from [striking another map](../archive/cross-map-strikes.md)] | At launch depth, on the world map or on a map, the missile leaves straight up and is handed to the world by us, never through a projectile's landing. Her hatch, the water and the smoke are the launch kit's. Every launch is exposure (SB40) and is seen on radar by whoever has one [C: [our radar already sees such missiles](../signals-and-defence/air-defence-tie-ins.md)] **Where no map is open, the strike is settled by sums on the town's record** [O, by card]: for our living region's towns, people, stores and buildings lost are written to the record; an open map is struck as it stands | **Lets** her strike any tile in reach. **Stops** a launch from deep, from under thick ice, or with no fix worth having (SB46). **Changes** the hour after: she must be gone from where she fired. **Noticed by** every radar, the target, the trust ledger | The strike's own |
| SB50 | **Two keys, and a letter** [A; S] | A launch needs the order (by SB43 or given aboard) and two people at the panel agreeing, as real crews must [S]. Before she sails the player writes **her standing order for a silent home**: retaliate, hold fire, the captain's judgement, or put herself under an ally, the four choices of the real letters of last resort [S]. It is read only if home falls silent for a set time | **Lets** a deterrent work when the colony is gone, which is its point. **Stops** one person, or one mental break, firing her. **Changes** what is decided in peace. **Noticed by** the two at the panel, whose traits may weigh on them afterwards | None: it only ever does what the player wrote |
| SB51 | **Other loads** [A; S] | A cruise missile; a chamber that lets a landing party out below the surface (the framework's "nobody lands while under" gets its one exception); a small satellite for [the satellite kit](../archive/satellite-kit.md), as real boats have launched [S]; a decoy. The four American boats rebuilt this way carry 154 cruise missiles and up to 66 troops [S] | **Lets** a boat with no war still earn her keep. **Noticed by** the coast she lands people on, orbit | Per load |

## Part I: what the world makes of her (SB52 to SB57)

**Part I has its own record, [what the world makes of her](../archive/strategic-submarine-world.md)** (18 Dec 2026, WM1 to WM38; all of it built, 29 Dec 2026):
what each faction knows on the knowledge kit, deterrence on hope, a treaty kind that counts launchers, the stages of being caught in
another's water, port calls and the ports that refuse, and whom a strike is laid to. **The owner answered its eight `wm-` cards on 18 Dec 2026**
(deterrence on hope, shown live; dived passage under a passage treaty; a strike laid by what was seen), and its three later cards too, all as the agent leaned.

**Each row is named for what really happened** (the owner's wish for parallels from real periods). The parallels are our reading of the
sources, and the figures are authored.

| # | Row | The real parallel [S] | What it is here [A] | Lets · Stops · Changes · Who notices |
| --- | --- | --- | --- | --- |
| SB52 | **What each faction knows** | Boats were found by seabed arrays, patrol aircraft and by being trailed; one was followed for 44 days ([Part I's record](../archive/strategic-submarine-world.md#real-practice-briefly): the 47 days once given here has no citation) | Each faction holds what it has seen of her, with its date: her hull at her berth in a recon picture, a launch on radar, a port call, a transmission. No faction knows what it never saw | **Lets** secrecy be played. **Stops** a secret weapon deterring anyone. **Noticed by** SB53, the gazette |
| SB53 | **Deterrence** [O, by card: "Only at sea and unfound"] | A boat at sea was valued as the part of a force that survives a first blow. Britain keeps one at sea at all times and needs four boats to do it | A faction that knows of her, and cannot find her, is less ready for war with the colony: a part in [war tension](../world/client-states-wars-diplomacy.md) of its own. **Only while she is at sea and unfound**; at her berth she is a target. One boat cannot be out all year (stores, wear, her crew), so the gap is real | **Lets** a peaceful colony build her for peace. **Stops** her deterring from the harbour. **Changes** what her patrols are for. **Noticed by** every war that did not begin |
| SB54 | **Treaties that count tubes** | The first such treaty set limits on launch tubes and missile boats, each side checking the other by satellite, with a rule against interfering or hiding | A treaty kind for the Diplomacy page: a limit on tubes. It is checked by what each side's recon satellites see. Hiding her under a roof, or dazzling their satellite, is a breach in the trust ledger | **Lets** an arms race be ended on paper. **Stops** quiet cheating being free. **Noticed by** the trust ledger, both sides' satellites |
| SB55 | **Caught in someone's water** | A Soviet boat ran aground near a Swedish base in 1981: guns were manned, radiation measured outside her hull said she probably carried nuclear arms, and she was towed off and left ten days later (that her captain was questioned is widely told but unconfirmed: [Part I's record](../archive/strategic-submarine-world.md#real-practice-briefly)) | A boat found or aground within a faction's coastal water ([territories](../archive/territories.md), 2 tiles) is an incident with stages: challenged, held, questioned, returned, each with what it costs in trust. Without a passage treaty, being there at all is the breach | **Lets** spying on a coast be a risk with a price. **Stops** treating others' water as empty. **Noticed by** that faction, the trust ledger, the news |
| SB56 | **Port calls, and ports that refuse** | Navies visit ports to send a message. New Zealand barred nuclear ships in 1984 and refused one whose navy would not say what she carried; an alliance cooled over it | Calling at a friendly town shows her (SB52) and warms that town. A town or faction may hold that such ships are not welcome and refuse her a berth; the player may decline to say what she carries, and be refused for that | **Lets** her be shown on purpose. **Changes** which friends she may visit. **Noticed by** towns, goodwill |
| SB57 | **After a strike** | (none sought: our own records) | What a strike does is already ours: [the blast and dose](../world/nuclear-strike-effects.md), [fallout with a plume](../world/nuclear-strike-effects.md#fallout-in-the-ground-29-nov-2026), [the pulse and the quiet towns](../world/nuclear-pulse-and-radio.md). New here: who it was laid to (SB52: whoever saw the launch), what every other faction then thinks, and a town's lost harvests in [the living economy](../world/living-region.md) | **Lets** the last resort exist. **Stops** it being used lightly, by its price and never by a rule. **Noticed by** the whole world |

**More parallels kept for the parts' own records [S]:** a navy told it was being tracked by the sound of its propellers improved them
(quiet as research, SB16); a boat's officers refused to fire in 1962 when one of three would not agree (SB50); peace camps stood for
years outside missile boat bases (a camp of visitors at the colony's gate, from honest data, never a threat); a neighbour called a
rival's first such boat "a matter of concern" (tension rises with those who learn of her and are not friends).

## Part J: other factions' boats (SB58 to SB62)

**Its first slice has a record of its own**: [other factions' boats](strategic-submarine-other-boats.md) (20 Dec 2026, OB1 to OB14): who keeps
one, her berth at their town, taken or lost, and her maker's grade. SB58's boats at sea and hunters, SB59's boarding at sea and SB60 wait there.

Under the rule that every submarine mechanic is designed for other factions' boats, and the storyteller rule: **no boat exists to
balance the game**. A faction has one because it has a coast, the research and the means, by the living region's own figures [A].

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| SB58 | **Patrols and hunters** [A] | Another faction's boat is a ledger on the world map (SB7), found by the same sums (SB40). Its attack boats, patrol aircraft and listening posts hunt ours by those sums too. How such a boat decides (when to dive, trail, settle, come up) is a design of its own, not yet begun | **Lets** the sea be contested. **Stops** nothing by itself. **Noticed by** the plot | With SB63 |
| SB59 | **Boarding and capture** [A; O for boarding maps, [WB](working-boats.md#part-eleven-ships-that-call-ships-taken-and-ransoms-wb48-to-wb57)] | A boat that is boarded gets her map then, made from her ledger. Taken, she is ours to refit or return. One standing at a base we attack can be taken or wrecked at her berth. The other side may board ours at the pier | **Lets** the best prize in the game be won. **Stops** nothing. **Noticed by** her faction, the trust ledger | High for the player's boat at her berth; its switch follows the rule |
| SB60 | **A crew that changes sides** [A; S for the caution] | From honest data only: a faction losing a war, with towns in hard times, may have a boat whose crew will talk. The famous real case was a mutiny for reform at home, not a defection [S], so the offer here is rare and never certain | **Lets** a story nobody planned. **Noticed by** both factions | None to the player |
| SB61 | **Firing on the player: left open** [O] | The owner's words are [above](#the-owners-choices-15-dec-2026): weigh it as it comes, measure the overall risk, and do not always hold the player's hand. [Both sides are set out below](#firing-on-the-player-both-sides) for that day | — | To be measured |
| SB62 | **A missile defence of ours** [A] | Today our SAMs fire at aircraft, pods and held air raids; nothing of ours stops a ballistic or a cruise missile [C]. A battery that can, on our radar's picture, with the warning time following from how far off the launch was [S: a boat close to a coast gives little]. A treaty kind may limit such batteries, as a real treaty did [S] | **Lets** the player fight back with our mods alone. **Stops** nothing. **Changes** SB61's answer more than anything else. **Noticed by** every launch at the colony, the Diplomacy page | None |

### Firing on the player: both sides

| For allowing it | Against |
| --- | --- |
| The owner: the player can fight back, and should not always be led by the hand [O] | The storyteller rule: our mods never add a threat without a strong reason, the owner's word and a setting |
| Deterrence means little if the other side can never fire | With only our mods, the player cannot stop a missile today (SB62) |
| A launch is seen on radar and a warning follows from honest sums: there is time to act, more of it the further off the boat | Losing a colony's heart at once is the highest risk grade, so by the shared rule its setting would start off |
| It would come only from a faction at war with the colony that has such a boat and has not been deterred | A player who never built a radar would get no warning |

**What would settle it [A]:** SB62 built; a recording of what warning a colony really gets; and a count, from the owner's own saves,
of how often a faction would have had the boat, the war and the wish.

## Part K: loss, escape and salvage (SB63 to SB65)

**In the loss record:** [Part K](strategic-submarine-loss.md), LS1 to LS34: five ways she is lost, all from data; a collapse depth from her hull's health; a forced close so nobody vanishes; air clocks per dry compartment; two rescue chambers, suits to 183 m and the lockout chamber; a bell from the large workboat; the wreck as a ledger, lifted in calm weather to the dry dock. The owner answered all nine `ls-` cards on 18 Dec 2026, each as the agent leaned. **LS1 to LS9 are built** (Framework 0.880.0, Submarines 0.26.0).

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| SB63 | **She can be lost** [O, 10 Nov 2026: extreme decisions have their full price] | Found and hit, flooded past her trim, or kept down past her air by order: she goes, by [a sinking of our own](working-boats.md#part-four-a-sinking-of-our-own-wb40-to-wb44) with its chain of warnings and choices | **Lets** the stakes be real. **Stops** nothing. **Noticed by** the colony, for good ([LS1 to LS9](strategic-submarine-loss.md#how-she-is-lost-sb63)) | High: its switch follows the rule, unless the owner says "on", as for the sea |
| SB64 | **Escape and rescue** [A; S] | Escape chambers beside her sail that carry the crew up, as the real boat had [S]. A boat on the bottom in shallow enough water can be reached while her candles and canisters last (SB29) | **Lets** a lost boat not be a lost crew. **Changes** what is packed before a patrol. **Noticed by** the large workboat, the rescuer ([LS13 to LS21](strategic-submarine-loss.md#escape-sb64); the Crawler stays out of view, card `ls-rescuer`) | None |
| SB65 | **Raising her** [A; S] | A lost boat stays where she lies, with her ledger. Recovery is work for a heavy lift barge and the workboat, in stages, and can fail in part: the real attempt on a sunk Soviet boat in 1974 brought up only part of her, accounts differing on how much [S] ([LS22 to LS30](strategic-submarine-loss.md#the-wreck-and-raising-her-sb65)) | **Lets** a loss become later play. **Noticed by** whoever else wants what she carried | None |

## Part L: building her, keeping her, and the tools (SB66 to SB72)

**Part L has its own record, [her yard: building her, keeping her, and the tools](../archive/strategic-submarine-yard.md)** (17 Dec 2026, YD1 to YD34;
the owner answered its eleven `yd-` cards the same day). **All of it is built** (28 Dec 2026, to Framework 0.945.0 and D'thorga Submarines 0.34.0); the pictures of her stages are to come. Each row below names its part of it.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| SB66 | **A dry dock, and a build in stages** [A] | A harbour building that takes her whole length. Hull sections, then her fixed pieces, then fitting out: each stage is work for many hands at once (the rule of 7 Dec 2026), and each is drawn **In the yard record:** [the yard record, part one](../archive/strategic-submarine-yard.md#part-one-the-dry-dock-and-a-build-in-stages-sb66-yd1-to-yd10): an 11 by 49 dry dock, six stages, she becomes a vehicle at stage 4, trials before she counts. | **Lets** her be the colony's great work, seen growing. **Stops** a boat by next week. **Noticed by** every visitor and every recon satellite | None |
| SB67 | **Parts and research** [A] | Her shell in her own cost; everything else a [parts bill by role](../systems/upgrades-and-fittings.md#parts-the-parts-bench-and-parts-bills), ours first, another mod's part where it suits. Her research joins the Submarines tab and a field of [joint research](../archive/radio-data-links.md) (which field, or a new one for strategic weapons, is for that part's own record), so towns that share research learn of it **In the yard record:** [part two](../archive/strategic-submarine-yard.md#part-two-parts-and-research-sb67-yd11-to-yd16): a hull shop, her own parts, three research steps. | **Lets** other mods' parts be used. **Changes** what neighbours know before she is launched (SB52) | None |
| SB68 | **Keeping her** [A] | Stores, fuel or a plant's upkeep, wear on her machines by the machine model, a refit between patrols **In the yard record:** [part three](../archive/strategic-submarine-yard.md#part-three-keeping-her-sb68-yd17-to-yd23): wear, hull fatigue, refits at her berth and in the dock, two crews. | **Stops** a boat at sea for ever. **Noticed by** SB53's gap | None |
| SB69 | **Who sells what** [the shared rule on trade] | Every new item gets its row in `config/trade-stock.json` when it is made: candles and canisters at ordinary traders, parts at shipwrights, missiles and warheads sold by nobody **In the yard record:** [part four](../archive/strategic-submarine-yard.md#part-four-who-sells-what-sb69-yd24-to-yd26): her sections made only, in the lean. | **Noticed by** the gate's trade stock step | None |
| SB70 | **What building her does to a region** [A] | The steel, parts and food she takes are bought somewhere. The [living economy](../world/living-region.md) shows it, and so learns that something large is being built **In the yard record:** [part five](../archive/strategic-submarine-yard.md#part-five-what-building-her-does-to-a-region-sb70-yd27-to-yd29): her steel moves prices; how the world learns of the build. **Built 28 Dec 2026** (Framework 0.937.0, Signals and Society 0.567.0). | **Noticed by** prices, and SB52 | None |
| SB71 | **Tools** [A] | A patrol replay over a save's past, as `sea-replay.py` is for coasters, to set SB40's figures from the owner's own world; her ledger read by `query-save.py`, with checks for states it must never hold; SB6's round trip in `game-runs.py`; a page in D'thorga Companion. All game-free where they can be, in phobos-modkit **In the yard record:** [part six](../archive/strategic-submarine-yard.md#part-six-tools-sb71-yd30-yd31): save reading and checks, a bill tree, stage pictures, a Companion page. | **Lets** figures be set from data before the owner plays them | None |
| SB72 | **A contract for other authors** [A] | Hull plans, compartments, tube loads, walk-in machines and census marks are Defs and extensions in XML, their names promised on the [stability page](../../modding/stability.md) once she is public **In the yard record:** [part seven](../archive/strategic-submarine-yard.md#part-seven-a-contract-for-other-authors-sb72-yd32-to-yd34): a frame's stages, a dock and a ship that names its frame, built 28 Dec 2026 with [a guide](../../modding/ships-in-a-dock.md) and an example mod; their names are not promised yet. | **Lets** another author add a boat, a load or a machine without code | None |

## Part M: buying her whole

**Part M has its own record, [buying her whole](strategic-submarine-order.md)** (29 Dec 2026, SO1 to SO29): one bought from a faction that keeps
one, or built to order in its yard in 60 days. Written on the owner's question of that day, "Where and how can I just outright buy one?". The owner
answered its eight `so-` cards the same day; and `sub-so-s1` to `sub-so-s4` are built since; only the later ideas (`sub-so-s5`) are left.

## Her own things

The owner [O]: custom artwork, furniture and objects "in many places", less so in the plant's room.

**What makes a thing of ours worth making [A]:**

- **Space is the scarce thing aboard, so ours are narrow.** A triple bunk in the room of one bed; a mess table that folds away. That
  is the player's reason to build ours, and it feeds the five budgets.
- **Each does something the game's furniture cannot**: fits the hull's curve, runs by known figures while she is closed, or does a job
  only a submarine has. None is decoration alone.
- **The game's and other mods' furniture stay welcome** on the free floor, counted by what they do, never by their names.
- **Her fixed pieces carry her look**: they come from her plan, so they must be ours.
- **What is fitted is drawn, and seen before paying** (the shared rule on upgrades and their pictures).

| Place | Ours [A, a first list] |
| --- | --- |
| **Outside** | The bare hull and an overlay for each visible upgrade (masts, the towed array's fairing, a sail strengthened for ice, open tube hatches); her berth and the dry dock's stages; her mark on the world map; her dark shape when found |
| **Her structure inside** | The curved hull wall, bulkheads, watertight doors, hatches, deck plating |
| **Control room** | Helm and planes, the periscope stand, the plotting table, sonar consoles, fire control, the navigation cabinet, radio racks and the VLF receiver, the ballast panel, the two-key panel |
| **Between the hulls** | The tubes as columns people walk between, their access doors, the handling gear |
| **Torpedo room** | Tubes, racks, bunks among the racks |
| **Living** | Triple bunks, the captain's cabin, folding mess tables, the galley range, a cold room, stores lockers, washrooms, a sick bay berth; and the comforts: a sauna, a gym corner, a sunlamp room, a shelf of books |
| **Air and water** | The electrolyser, the scrubber, the burner, the candle furnace, lithium hydroxide lockers, the still, the air monitor |
| **Damage control** | Lockers, pumps, breathing points, the escape chambers |
| **The plant's room (few)** | Only what must be ours: the switchboard that is the cable between rooms, her motors and shaft, battery cells denser than the game's, the snorkel valve, the stores trunk and pipe joints that bring goods in ([rooms that close](../archive/rooms-that-close.md), RL12 to RL15). The rest is the player's, a reactor among it |
| **Things carried** | Chlorate candles, lithium hydroxide canisters, breathing sets, escape suits, missiles, torpedoes, decoys |
| **Screens and sounds** | Her window's cutaway; buttons and icons; sounds, each with a sight cue |

**By the art rules** ([`assets/AGENTS.md`](../../../assets/AGENTS.md)): what is seen in the world goes the paid route, two tries each, one
card each for the owner's pick; icons and buttons are made locally. **About seventy pictures in the world [A, counted from this
list]**; going by the harbour's nine for about US$0.92, perhaps US$10 to 20 in all, to be set by dry runs. The hull and her structure
come first in the order, so she is whole at her first test (the owner's wish of 18 Nov 2026). **Nothing is generated or bought by this
record.**

## Her own mod

The owner [O]: "its own, fully dedicated, mod, that pulls from our other mods and third-party ones as necessary, either as soft or
hard dependencies." The rule on [fewer, broader mods](../archive/mod-consolidation.md) asks a new mod for its reason: **different hard
dependencies, and a weight of art and code that players of the other mods should not carry.**

| | The owner's answers [O] where marked; the rest the agent's lean [A], for the owner to revise |
| --- | --- |
| **Name** | **D'thorga Submarines** [O, by card]: plain, and room for generation 2's boats. The Workshop's search of 15 Dec 2026 showed no mod of that name; folder `mods/PhobosSubmarines`, package ID `PhobosDthorga.Submarines` |
| **Needs** | Harmony; D'thorga Framework; Vehicle Framework; **D'thorga Vehicles** (the harbour and her berth) [O: "there's nothing stopping us from making D'thorga Vehicles a hard dependency. I only see it being an issue when it's the other way around", so D'thorga Vehicles never needs her]; **D'thorga Signals and Society** [O, by card: "Needs it"]: signals, the picture of contacts, treaties and deterrence are her point. It brings Vanilla Expanded Framework with it |
| **Works with, never needs** | D'thorga Medical (dose), Chemistry (air and fuels), Water Tap, Weather, Patches; Rimatomics, InterRim Ballistic Missile, The Dead Man's Switch, Combat Extended, Hospitality; every DLC |
| **What does not go into it** | **Anything another mod could use goes to D'thorga Framework's core**, by the rules in `src/AGENTS.md`: rooms that close, the ledger and census, walk-in machines, the bridges between rooms, finding a vessel. The submersible code stays where it is |
| **The Seabed Crawler** | Stays in D'thorga Vehicles for now: saves hold it. Moving it is a later question |
| **The land pieces** | The VLF station and the ELF line are the radio's. The silo is the launch kit's. **The generator hall** ([walk-in machines](../archive/walk-in-machines.md)) is in D'thorga Framework, beside our radioisotope generators ([there since 0.441.0](../archive/rtg.md)). No reactor of ours [O, 15 Dec 2026] |
| **Made (16 Dec 2026, Submarines 0.1.0)** | By `rules/builds.md`, `licences.md` and `brand.md`: the project (`src/PhobosSubmarines`), the About file with the needs above, the products list, the release constants and a README opening with "dthorga". **Still to come**, with her first buildable thing: a Workshop page with its cards, and a chapter in the player guide |

## The order of slices

**Every part is first a thing on land or on a smaller boat [A]**, so each slice gives players something by itself, inland players get
most of it, and the boat is the last assembly. **First, by the owner's answer: rooms that close, on the workboat** [O], after the measurement. Each slice still waits for the owner's go.
**Second, walk-in machines and a generator hall of ours** ([its record](../archive/walk-in-machines.md), 15 Dec 2026) [A, the owner's go the
same day]: chosen over the bridges between rooms, which need a host with two rooms, and none exists until the large workboat is
built. It was "walk-in machines and our reactor" until the owner dropped the reactor. **No recording of the hall's open inside is waited for** (the owner, 30 Dec 2026: dropping the cabin's "covers the
generator hall too, to an extent"); its cost is read from an ordinary recording when one has a hall open [A].

```mermaid
flowchart TD
    M0["Measure an open room: the Osprey's cabin, row CB0 (asked for first)"]
    R1["Rooms that close: the ledger, census and round trip, on the workboat's quarters (WB35)"]
    R2["Walk-in machines, and a generator hall of ours"]
    R3["The bridges between rooms: watch bill, trunk, bus"]
    V1["The VLF band and shore station"]
    E1["The ELF line"]
    T1["Our missile in a land silo; a missile defence of ours"]
    W1["Finding a vessel by sums; one picture of contacts"]
    H1["The large hull, measured plain"]
    D1["Depth as a ladder; the reserve from real batteries"]
    B["The boat: her plan, her things, her window"]
    P["What the world makes of her: knowledge, deterrence, treaties"]
    E["Other factions' boats that think"]
    M0 --> R1 --> R3 --> B
    R1 --> R2 --> B
    H1 --> B
    D1 --> B
    V1 --> E1 --> B
    T1 --> B
    W1 --> P
    B --> P --> E
```

## Generations ahead

The owner [O]: "We need to look a few generations ahead". This record designs the first and names the rest, so today's choices do
not block them.

| Generation | What it is [A] | What it reuses |
| --- | --- | --- |
| **1. The boat** | This record | Everything above |
| **2. Her family and her hunters** | **A deep-diving boat** [O: "a deep-diving hull like Komsomolets"]: a costly hull that goes far below the rest, under most hunters and beyond even the ELF line's bell (SB73), so she is deaf while down there and must come up to hear anything [S: the Soviet K-278 Komsomolets reached 1,020 metres on 4 August 1984, against a Typhoon's test depth of 400; our hull, its material and its price authored]. A smaller attack boat; her own refit to cruise missiles and landing parties; torpedoes; other factions' boats that think; a missile defence of ours; a satellite that sees a launch by its heat [S: such satellites exist] | The same rooms at another size; the tubes as bays; the satellite kit |
| **3. The sea as a theatre** | Covered pens under a mountain, where no recon satellite sees her; the large workboat as her tender; forward berths at client towns; listening arrays laid on the seabed by the Crawler [S: the real arrays]; patrol aircraft with buoys that listen [S] | Working boats, client states, autonomous aircraft, the picture of contacts |
| **4. The world order** | Silos and bombers as the other two legs; treaties checked by satellite; inspectors aboard; such weapons spreading through trade and joint research; years of poor harvests after a strike | The launch kit, treaties and trust, recon satellites, the living economy, ground fallout |
| **5. The ledger everywhere** | Far camps and second maps put to sleep the same way; a crewed station in orbit; a bunker; and other games | "A place is a ledger, a map is a view", as game-free rules |

**Choices made now so those stay cheap [A]:**

- **Rooms that close take any host and any size**: a vehicle or a building, its plan as data. Nothing in the service names a submarine.
- **The ledger has a version number and conversions from its first save.**
- **Compartments, walk-in machines and tube loads are Defs**; a tube is a general bay.
- **Depth is a ladder in data** (so a deep-diving hull is one more rung and a hull's own limit, with no new code), and **finding a vessel is a world service for any vessel**, feeding the one picture of contacts.
- **The sums are game-free**, in the Framework's `Rules/` with tests: census, settling up, the plant, trim, quiet, deterrence.
- **For another game** (the shared rule on building for every game): the census and settling-up rules need only a list of what a
  place holds and what each thing does; a game's adapter would supply that list and the hours passed. Lifting things off a map and
  setting them back is RimWorld's own and stays here.

## What it changes elsewhere

The owner expected "downstream effects onto the rest of our Rimworld mods and how we work". The agent's list [A], each a proposal:

| Where | The change |
| --- | --- |
| **Every interior of ours** | Designed closed first. The Osprey's cabin, the workboat's rooms, the proposed crew room and flying hospital (CB1, CB2) all become users of one service |
| **Far camps and second maps** | The same ledger could put a mining camp or an outpost map to sleep and settle it on return: the largest performance gain in reach for a player with several maps. Its own record is [places that sleep](../world/places-that-sleep.md) (16 Dec 2026, design only): a place may **rest** with its map kept, as Custom Base Framework already rests its dungeon levels, or **sleep** into a ledger; the agent's lean is rest first |
| **The living region** | A town is already a place that exists as sums with no map. A closed room is the same idea from the player's side; in time one service could describe both |
| **The machine model** | Gains walk-in machines, shedding by noise, and a plant counted across rooms |
| **The radio** | Gains a band, a one-way link, and a reason for the slowest mail there is |
| **Diplomacy** | Gains treaties that are checked by what satellites see, and knowledge that each faction holds with a date |
| **The rules** | The line "submarines get no walkable interior" now has one exception, in design (`src/PhobosFramework.Vehicles/AGENTS.md`). If rooms that close prove themselves, "every interior is designed closed first" is a rule to propose |
| **How records are kept** | A hub with a map of what waits on what, and a record for each part, for any design that crosses this many mods |
| **The kit** | A round-trip check and a replay for any game whose places can be put to sleep. **Built** (phobos-modkit 1.274.0, 16 Dec 2026): `place-trips` compares a place's print before and after, judges a run of many trips, and follows places through a series of saves (`query-save.py places --history`, the RimWorld part as data in `config/place-trips.json`); `game-runs` kinds may list `trips`, for SB6 |

## Other factions' boats, by the vehicle rule

The rule of 11 Nov 2026 asks what each mechanic does on a vehicle in a raid on us, on one parked at a base we attack, and on one we
capture.

| Mechanic | In a raid on us | At a base we attack | Captured |
| --- | --- | --- | --- |
| Diving, depth, being found (SB38, SB40) | Hers as ours: the same sums both ways | Surfaced at her berth; she may try to leave | Ours to use |
| Rooms and the ledger (SB1 to SB7) | No map: a ledger made from a plan | The same, until boarded | Her ledger becomes ours, with what her crew built |
| Her plant, air and stores (Parts C, D) | Sums only | Sums only | As found: perhaps low on food, perhaps damaged |
| Her tubes (Part H) | Whatever SB61 decides | Loaded tubes are a prize, and a danger if she is wrecked | Hers to refit; other factions learn of it (SB52) |
| Cost with several about | One sum each a game hour; unmeasured | The same | A second boat of ours |

## Cost to run

Stated first; **nothing here is measured.**

| Work | How often [A] |
| --- | --- |
| A closed boat's sums | Once a game hour, a few dozen figures |
| Finding a vessel (SB40) | Once a game hour for each listener within reach of each vessel; nothing when none is at sea |
| An open main deck | **One map of about 1,500 cells, for as long as it is open, which may be a whole patrol** [O: SB74]. Every mod's map parts run on it; ours are to be listed and made to stand down there (40 of them [C]) |
| A second open room | The same again, smaller. One at a time (SB19) |
| Closing or opening | Once: lifting a few hundred things off or setting them down, in one go, with the game's own pause for a long job |
| The census while open | A rare tick's count of one room |
| Her hull on a colony map | As [the workboat's](working-boats.md#what-vehicle-framework-does-with-a-hull-this-size-code): finding a way costs as any boat's; moving costs by her cells |
| The world's picture, treaties, knowledge | When something changes, and once a game hour |
| Nobody owns one, nobody is at sea | **Nothing at all** |

**To be measured first, in this order, each asked for before anything attaches to the owner's game:** the Osprey's cabin with someone
in it (CB0); the same on a 23 by 64 room; a plain 9 by 45 hull crossing a map (the measuring hull, D'thorga Submarines 0.1.0,
[its record](../archive/strategic-submarine-hull.md#the-measuring-hull)). **CB0 was recorded on 16 Dec 2026**: the cabin open
with one person in it, the game at 27 and 31 ticks a second with two maps, and nothing of the cabin's among the busiest work; but a
recording cannot tell the cabin's share from the colony's, so it gave no figure for it ([what was found](../archive/rooms-that-close.md#the-first-recording-cb0-16-dec-2026)).
**The owner closed CB0 on 23 Dec 2026**: the cabin "uses next-to-no resources", from their own regular recordings.

## Settings with their risk

Grades are the agent's proposals until the owner confirms them (the shared rule: a behaviour that puts the player's things or people
at risk has its own switch, on unless the risk is high). **Built so far:** flooding's, below (Framework 0.833.0), and the ice's ([Part F's record](../archive/submarine-finding-and-depth.md#settings-with-their-risk)).

| Behaviour | What can be lost, and how it is seen coming | Grade [A] | Starts |
| --- | --- | --- | --- |
| Stale air, hunger, months without daylight | Health and mood, slowly, with stages | Low to moderate | On |
| Faults in her plant; battery gases; a tube's leak | A compartment, someone's health; a chain with warnings and a way out | Moderate | On; **battery hydrogen has no switch** (built 20 Dec 2026): leaking and burning need none in RimWorld [O, 16 Dec 2026] |
| Her plant or a tube can sink her | The boat and those aboard | High | Off, by the rule |
| Hit and flooded (SB42) | The boat and those aboard; seen coming by her window's water line, and she blows her tanks by herself | High | **On** [O, card `sf-flood-risk`]: **built**, "Hulls can flood and be lost below their depth" (Framework 0.833.0), asked in the setup wizard |
| Found and sunk by hunters (SB63) | The boat and those aboard; warned by the plot | High | Off by the rule; the owner chose "everything on" for the sea on 4 Dec 2026 and may here too |
| Boarded at her berth (SB59) | The boat | High | Off, by the rule |
| Held in another's water (SB55) | The boat for a while, trust | Moderate | On |
| Another faction firing on the player (SB61) | A colony's heart | Highest | **Open, on the owner's word** |
| A launch refused at the panel (SB50) | Nothing of the player's | None | No switch |

## Saves and removal

- **Safe to add** to a running colony: nothing exists until she is built.
- **Her ledger is saved on her**, with a version number. Things and people held in it are saved as the game's gravship saves its own.
- **Removal is not safe while she is crewed or stocked**: her people and goods are held in her. The uninstall sweep sets everyone
  ashore and unloads her first, and the README says so plainly. With the mod gone, the Framework still knows how to empty a ledger [A],
  so a boat's people are not lost with her Def.
- **Rooms that close, in the Framework**, must load a save whose host mod has gone: the ledger empties to the nearest map of the
  player's, with a letter.

## The cards

**All nine are answered** (the owner, on the Decisions page, 15 Dec 2026). Every option offered is kept here, with the agent's lean
and what the owner chose.

| Card | Options offered | The agent's lean [A] | The owner chose [O] |
| --- | --- | --- | --- |
| **How many rooms she is** (SB17) | One deck with the plant aft on the same floor; the main deck and a room for the plant; every compartment its own room | The main deck and a room for the plant | **"Main deck and a plant room, with the option to add further ones in the future as need be."** So a host takes a list of rooms from the first save, never a fixed two |
| **When she may be open** (SB74) | Only at a berth or at anchor; whenever she is stopped, at sea too; always, under way too | Whenever she is stopped | **"Always, under way too"**: against the lean. Row SB74 is its design |
| **What our reactor's room is for** (SB25) | Routine work at the hatch by sums, the room for large repairs and accidents; all work inside the room | Routine work at the hatch | **"Routine work at the hatch"** |
| **Where our reactor's building lives** | D'thorga Framework, beside the radioisotope generators; the new mod; Factory Additions | D'thorga Framework | **"D'thorga Framework"** |
| **Must she have Signals and Society?** | Needs it; works with it | Needs it | **"Needs it"** |
| **Her mod's name** | D'thorga Submarines; D'thorga Naval; D'thorga Undersea | D'thorga Submarines | **"D'thorga Submarines, and there's nothing stopping us from making D'thorga Vehicles a hard dependency. I only see it being an issue when it's the other way around."** So she needs D'thorga Vehicles, and D'thorga Vehicles never needs her |
| **Deterrence** (SB53) | Only at sea and unfound (Britain's "continuous at-sea deterrence"); any boat owned counts; no effect on war tension | Only at sea and unfound | **"Only at sea and unfound"** |
| **A strike on a place with no map open** (SB49) | Settled by sums on the town's own record; only where a map is open; a map is made for it | By sums, for our living region's towns | **"Settled by sums on the town's record"** |
| **Which slice first** | Rooms that close, on the workboat; our reactor as a land power station; the VLF station; our missile in a silo | Rooms that close, after the measurement | **"Rooms that close, on the workboat"**. It still waits for the owner's go, and for the measurement |
| **What our reactor is for, beside Rimatomics** (later cards, 15 Dec 2026) | Both offered; ours hidden with Rimatomics; a tie-in instead; ours always | Both | **"There are plenty of nuclear-related mods within the game as-is, I feel that we don't need to provide any of our own."** So SB25 is dropped, and the reactor rows of the second slice with it; the two cards above on our reactor's room and building no longer apply |
| **Fire needs air** (SB24) | As real boats; a setting, off; no | As real boats | **"Yes, as real boats"** |
| **How goods reach a closed room** (RL12 to RL15) | The hatch's loading; a stores trunk; pipes through the bulkhead; fed from the host's tanks | The hatch first | **All four** |

**Not a card, by the owner's word:** another faction's boat firing on the player (SB61).

## Who chose what

- **The owner (15 Dec 2026):** the boat itself and her purpose; a pocket room fitted out by the player, closed for long distances;
  research and record only; a scaled hull at a berth; a fixed hull with free decks; a Typhoon-inspired design of our own; SB61 left
  open; a room of its own for the plant, holding whatever the player builds; her own mod; her own things heavily; to look
  generations ahead; the VLF station and the ELF line as two things; a deep-diving hull among the later boats. **By card the same
  day:** the main deck and a plant room, with more rooms possible later; open at any time, under way too; routine reactor work at
  the hatch and our reactor's building in D'thorga Framework (both later overtaken: no reactor of ours, by the owner's later answer
  the same day); burning plants only surfaced or snorkelling; all four ways for goods into a room; she needs Signals and Society and D'thorga Vehicles; the name D'thorga
  Submarines; deterrence only at sea and unfound; a strike with no map open settled by sums; rooms that close as the first slice.
- **The owner, earlier, kept here:** no walkable interiors for submarines (10 Nov), reopened as a thought (22 Nov); every submarine
  mechanic designed for other factions' boats (10 Nov); extreme decisions have their full price (10 Nov); our own rooms, not Vehicle
  Map Framework's (3 Dec, card 15 of working boats); honest data, not dice (9 Dec); parallels from real history (15 Dec).
- **The agent's, for the owner to revise:** everything marked [A]: the ledger, census and settling up; lifting things off as the
  gravship does; one deck; the five budgets; quiet from the census; siblings and one room at a time; the three bridges; electric
  drive; the census as the cable; fire needs air; the depth ladder; finding by sums; the standing order; every figure (9 by 45,
  21 by 62, eight tubes, four on watch); the dependency list; the order of slices; the generations; every risk grade.

## Limits and unknowns

- **No cost is measured.** The whole design rests on a figure nobody has.
- **Other mods' buildings, lifted off and set down**: the game's gravship does it to them in any Odyssey game, which is the best
  evidence there is [I]; a mod that never met a gravship may still misbehave. SB6 is the answer, on the owner's list.
- **A jump within a map**: we found none in the game's path finder by what we know of it [I]; not read line by line.
- **Whether a room may stay open with its boat on the world map** is shown only by our own cabin in flight [C]; a room of 1,500
  cells with twenty people is another matter.
- **How well "burns fuel" can be told from a generator's Def** is untried.
- **Vehicle Framework and a hull 45 cells long**: its author's own caution is that hulls past 6 or 7 are not officially supported
  ([quoted here](working-boats.md#how-large-she-can-be)).
- **How other factions' boats decide** is not designed.
- **Twenty or more people as one vehicle's riders** has never been tried with our life-aboard rules.
- **The Workshop was read by titles only**, on one search.
- **The game has no geology beyond each tile's own rock**: a tile's kinds are drawn from its own seed [C], so rock that suits an ELF
  line (SB73) is scattered, not a continuous shield as on Earth. Which kinds count is authored.
- **Sources marked "not opened" or "unverified" below** are not to be cited as fact until someone opens them.

## The real boats

All from the sources below; "about" where sources differ. Ours is drawn from the first, at about a quarter of her length [A].

| | Typhoon (Project 941) | Ohio | Borei | Vanguard |
| --- | --- | --- | --- | --- |
| Length by beam, metres | about 172 by 23 | 170 by 13 | 170 by 13.5 | 149.9 by 12.8 |
| Crew | 150 to 160 | 155 | 107 | 135 |
| Tubes | 20 | 24 (20 since 2017) | 16 | 16 |
| Reactors | 2 | 1 | 1 | 1 |
| Patrol | 90 to 120 days and more | 70 to 90 days | not read | not read |
| Test depth | 400 metres | more than 240 metres | not read | not read |
| Of note | Two main hulls side by side, five habitable hulls and 19 compartments in all; tubes in two rows ahead of the sail, between the hulls; a sail shaped to break ice; two escape chambers; a gym, a pool and a sauna | Four rebuilt to carry 154 cruise missiles and up to 66 troops, two tubes as chambers for swimmers | | Britain's boat at sea at all times since 1969 is one of four |

## Sources

Read on 15 Dec 2026 unless marked. "Wikipedia" is a secondary source and is named as such; nothing here implies any of these authors
endorses our design. Our figures are authored unless a row says otherwise.

**The boats.** Typhoon: [Federation of American Scientists, Project 941](https://nuke.fas.org/guide/russia/slbm/941.htm) (hulls,
compartments, tubes, the sail); [H I Sutton, Covert Shores](https://www.hisutton.com/The-20REAL-20Red-20October-20-20Typhoon-20SSBN.html)
(the three centre-line hulls, escape chambers, gym, pool and sauna);
[Wikipedia, Typhoon-class submarine](https://en.wikipedia.org/wiki/Typhoon-class_submarine). A solarium and an aviary are claimed
only by an enthusiasts' site and are **unverified**. [Wikipedia, Ohio-class submarine](https://en.wikipedia.org/wiki/Ohio-class_submarine)
and [FAS, SSGN-726](https://man.fas.org/dod-101/sys/ship/ssgn-726.htm) (the rebuilt four);
[Wikipedia, Borei-class submarine](https://en.wikipedia.org/wiki/Borei-class_submarine);
[Wikipedia, Vanguard-class submarine](https://en.wikipedia.org/wiki/Vanguard-class_submarine).

**The plant.** No reactor of ours is made (SB25, dropped), so the sources read for one are not kept here. Diesel boats, the snorkel and their short reach submerged:
[Wikipedia, Submarine snorkel](https://en.wikipedia.org/wiki/Submarine_snorkel),
[Type XXI submarine](https://en.wikipedia.org/wiki/Type_XXI_submarine).

**Air.** Electrolysis, the amine scrubber, the burner, candles and lithium hydroxide:
[Wikipedia, Submarine](https://en.wikipedia.org/wiki/Submarine). Candle chemistry:
[Wikipedia, Chemical oxygen generator](https://en.wikipedia.org/wiki/Chemical_oxygen_generator). HMS Tireless, 2007 (a candle
contaminated with oil): [UK Ministry of Defence release, on WiredGov](https://www.wired-gov.net/wg/wg-news-1.nsf/0/EE7AA5BE508462CC80257466004C4B98);
[NASA Engineering and Safety Center bulletin 09-05](https://www.nasa.gov/wp-content/uploads/2015/04/nesctechbulscog09-05final.pdf).
Carbon dioxide limits aboard: [National Research Council, 2007, hosted by NIOSH](https://www.cdc.gov/niosh/docket/archive/pdfs/NIOSH-125/125-NationalAcademyofSciences2007.pdf).
Hydrogen from batteries is supported by the Submarine page (its catalyst recombines it). Chlorine from seawater on batteries: the event is now sourced (the plant record, SP29); **the mechanism is
unverified** (search results only, and the mechanism is disputed).

**Signals and navigation.** VLF (3 to 30 kHz, reaching about 30 metres into the sea, one way) and ELF (reaching hundreds of metres, a few characters a minute):
[Wikipedia, Communication with submarines](https://en.wikipedia.org/wiki/Communication_with_submarines),
[Project Sanguine](https://en.wikipedia.org/wiki/Project_Sanguine) (the first design of 1968: 6,000 miles of buried cable over 22,500
square miles, two-fifths of Wisconsin, stopped by protests and cost; as built, 84 miles of line at two sites on 76 Hz, 2.6 megawatts
in and about 8 watts radiated, earthed lines over rock that conducts badly, reportedly 15 minutes for a three-letter group; running
1989 to 2004). Australia's station at North West Cape (19.8 kHz, 1 MW, 13 towers, a central tower of 387 metres, 386 km of buried
copper): [Wikipedia, Naval Communication Station Harold E. Holt](https://en.wikipedia.org/wiki/Naval_Communication_Station_Harold_E._Holt);
no Australian government page was opened. Aircraft with trailed wires: [Wikipedia, TACAMO](https://en.wikipedia.org/wiki/TACAMO).
Familygrams: [Wikipedia, Familygram](https://en.wikipedia.org/wiki/Familygram). Navigation that must be updated:
[Wikipedia, Submarine navigation](https://en.wikipedia.org/wiki/Submarine_navigation); that a boat's position error becomes her
missile's is **unverified** (search results only), and no drift figure was found.

**The deepest boat.** 1,020 metres in the Norwegian Sea on 4 August 1984, with a safe test depth of 1,000 metres:
[Wikipedia, Soviet submarine K-278 Komsomolets](https://en.wikipedia.org/wiki/Soviet_submarine_K-278_Komsomolets). Test depths of
the Typhoon and the Ohio are from their pages above.

**Accidents and people.** [K-219](https://en.wikipedia.org/wiki/Soviet_submarine_K-219),
[Kursk](https://en.wikipedia.org/wiki/Kursk_submarine_disaster), [Thresher](https://en.wikipedia.org/wiki/USS_Thresher_(SSN-593)),
[K-19](https://en.wikipedia.org/wiki/Soviet_submarine_K-19) (all Wikipedia). Satellites launched from a boat:
[Wikipedia, Shtil'](https://en.wikipedia.org/wiki/Shtil%27). Watches:
[The Day, New London, 25 Oct 2015, hosted by the State of Connecticut](https://portal.ct.gov/oma/in-the-news/2015-news/submariners-on-new-24-hour-watch-schedule?archived=true).
That food sets a patrol's length is **unverified** (a search result only); the patrol lengths above are sourced.

**The Cold War.** Survivable forces and the two-crew system: [Wikipedia, Ballistic missile submarine](https://en.wikipedia.org/wiki/Ballistic_missile_submarine).
Britain's boat always at sea, and four to keep one out:
[UK Government, Successor submarine programme factsheet](https://www.gov.uk/government/publications/successor-submarine-programme-factsheet/successor-submarine-programme-factsheet).
Bastions under the ice: [Wikipedia, Bastion (naval)](https://en.wikipedia.org/wiki/Bastion_(naval)). Seabed arrays:
[Wikipedia, SOSUS](https://en.wikipedia.org/wiki/SOSUS); propellers improved after a spy's reports:
[Wikipedia, John Anthony Walker](https://en.wikipedia.org/wiki/John_Anthony_Walker); buoys:
[Wikipedia, Sonobuoy](https://en.wikipedia.org/wiki/Sonobuoy); trailed for 47 days:
[Wikipedia, USS Lapon](https://en.wikipedia.org/wiki/USS_Lapon_(SSN-661)) (no citation on that sentence; Part I uses the cited 44 days of USS *Batfish*, 1978); satellites that see a launch:
[Wikipedia, Defense Support Program](https://en.wikipedia.org/wiki/Defense_Support_Program). That a launch from below gives a boat's
place away was **not found**; SB40 counts it by our own reasoning. Treaties:
[Arms Control Association, agreements at a glance](https://www.armscontrol.org/factsheets/us-russian-nuclear-arms-control-agreements-glance);
[US Department of State, Office of the Historian, SALT](https://history.state.gov/milestones/1969-1976/salt);
[Wikipedia, National technical means of verification](https://en.wikipedia.org/wiki/National_technical_means_of_verification);
[Wikipedia, Anti-Ballistic Missile Treaty](https://en.wikipedia.org/wiki/Anti-Ballistic_Missile_Treaty). Sweden, 1981:
[Wikipedia, Soviet submarine S-363](https://en.wikipedia.org/wiki/Soviet_submarine_S-363). Two keys:
[Wikipedia, Two-man rule](https://en.wikipedia.org/wiki/Two-man_rule); the letters:
[Wikipedia, Letters of last resort](https://en.wikipedia.org/wiki/Letters_of_last_resort); 1962:
[National Security Archive, George Washington University](https://nsarchive.gwu.edu/briefing-book/russia-programs/2022-10-03/soviet-submarines-nuclear-torpedoes-cuban-missile-crisis).
The mutiny of 1975: [Wikipedia, Soviet frigate Storozhevoy](https://en.wikipedia.org/wiki/Soviet_frigate_Storozhevoy). The raising of
1974: [Wikipedia, Project Azorian](https://en.wikipedia.org/wiki/Project_Azorian). New Zealand:
[Wikipedia, New Zealand nuclear-free zone](https://en.wikipedia.org/wiki/New_Zealand_nuclear-free_zone),
[ANZUS](https://en.wikipedia.org/wiki/ANZUS). A neighbour's concern: [Dawn, 8 Nov 2018](https://www.dawn.com/news/1444377). Peace
camps: [Wikipedia, Faslane Peace Camp](https://en.wikipedia.org/wiki/Faslane_Peace_Camp). Short flights from close to a coast:
[Gronlund and Wright, Science and Global Security 3, 1992](https://scienceandglobalsecurity.org/archive/1992/06/depressed_trajectory_slbms_a_t.html)
(the abstract only; no figure in minutes was found).

**Code.** The game's 1.7 build and Vehicle Framework by SmashPhil, read with `scripts/query-code.py` from decompiles kept in
`.local/`, never committed, and described in our own words. Vehicle Map Framework by OELS as weighed in
[working boats](working-boats.md#vehicle-map-framework-weighed).

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV8 and SV46: no cast reaches a dived boat; her dead may come home as people. Two notes for slice `sub-ls-s4` are in her loss record.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (16 Dec 2026):** **the owner opened her for building, toward feature-complete** (16 Dec 2026: "I really wish to get my
Typhoon-like submarine mod as feature-complete as soon as possible"): later slices no longer wait for a separate go, and each part's
open questions still become cards in `config/decisions.json`. **Her window (SB8) and her sister sailed by other factions are built** (20 Dec
2026, Framework 0.804.0, D'thorga Submarines 0.11.0; [Part B](../archive/strategic-submarine-hull.md#as-built-her-window-20-dec-2026),
[Part J](strategic-submarine-other-boats.md)). **SB2 to SB4 are built as one game-free service** (Framework 0.728.0,
`src/PhobosFramework/Settling/` and `Rules/SettleUpRule.cs`, shared with [places that sleep](../world/places-that-sleep.md#what-slice-2-built)): the
census by effect (food, feed and animals added to RL4's), the hourly sums' frame, and settling up with its settled and waiting list.
**Parts C and D are built** (Framework 0.734.0, D'thorga Submarines 0.2.0; [her plant, air, water and food](../archive/strategic-submarine-plant.md),
SP1 to SP20): a net's sums over hours across rooms, her air plant (electrolyser, scrubber, burner, still, candles, lithium hydroxide) and
days left by whatever runs out first, with Part F's reserve from real batteries, shedding and rig for quiet; her machines stand on no
build menu until her deck; **SB27 (what a plant can do to her) is built but for chlorine** (20 Dec 2026, Framework 0.832.0, Submarines 0.16.0; SP22 to SP29), and her air plant is now on the build menu, aboard only. **SB20's trunk and hatch are built** (Framework 0.733.0,
[rooms that close](../archive/rooms-that-close.md) as built); the watch bill waits for her posts (SB32) and the bus is her plant's sums (the owner's answers to `br-watch-bill` and `br-bus`, 16 Dec 2026). On 15 Dec 2026: the first slice, rooms that close, is being built in D'thorga Framework's core: its game-free rules and the
ledger service are built (Framework 0.706.0; [rooms that close](../archive/rooms-that-close.md), RL1 to RL11), and
the Osprey's cabin is its first host since Framework 0.713.0 (step 3: Close cabin and Open cabin), built without waiting for the
recording (CB0) by the owner's word.
Step 6 (the ledger in a save's checks) and step 4's spoilage rule are built too (kit 1.264.0, Framework 0.711.0). **There is no
reactor of ours** (the owner, 15 Dec 2026: nuclear power is "already well accounted for" by other mods; "RTGs, not so much"): SB25
is dropped, and her plant room holds whatever plant the player builds. **The second slice is [walk-in machines, and a generator hall
of ours](../archive/walk-in-machines.md)**, with the owner's go. **Part B has its own record, [her hull and her rooms](../archive/strategic-submarine-hull.md)** (16 Dec 2026, SH1 to SH29,
its six `sh-` cards answered): **D'thorga Submarines 0.1.0 exists** (`mods/PhobosSubmarines`) with a plain 9 by 45 measuring hull on no build
menu, and her outside and structure wait as a paid request for the owner. The boat herself (SB9 to SB73) is otherwise not begun:
no Def of hers, picture or setting exists. The owner's
four card answers and four directions of 15 Dec 2026 are recorded [below](#the-owners-choices-15-dec-2026), and so are the nine answers from the
Decisions page ([the cards](#the-cards)); the last card (`sb-first-host`) answered the same day: the large workboat is not built, so rooms that close are proved first on the Osprey's cabin. **The owner gave the go for the first slice, rooms that close** (15 Dec 2026: "continue with the start of the implementation"), and is measuring the Osprey's cabin; [the hand-off](../archive/strategic-submarine-handoff.md) says where to begin. Since 16 Dec 2026 every later slice is open too. Other submarine building (the Seabed Crawler) stays set aside (20 Nov 2026). **Since 19 Dec 2026 her slices and how far each has come are kept in `config/designs/sub.json`** (slice dp-s5), which `design-progress list` reads; this line stays for a person.
