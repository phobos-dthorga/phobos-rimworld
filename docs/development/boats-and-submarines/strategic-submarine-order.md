# Buying her whole: a missile boat ordered from another faction's yard (29 Dec 2026)

**Status (30 Dec 2026):** built, but for the later ideas. **Built:** buying the boat a faction has, one built to order, her crew
bringing her, and who notices (`sub-so-s1` to `sub-so-s4`). **Not built:** a paid boat becoming a wreck to raise (SO30), and the
later ideas (SO24 to SO29, sketch `sub-so-s5`). **Waits on:** `sub-ls-s4` for SO30; a plan and a go for the sketch.

**The answer first.** You buy her from a faction that already keeps one. **Two ways**: the boat they have, now and worn; or a new one built to
order, in about 60 days (one of the game's years), paid for in four parts. The order is placed from the comms console. **No town needs a D'thorga Industry shipyard for
it**: every such faction's own boat was built somewhere, and that is the yard. A shipyard hall only makes it quicker.

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** read in our code or data on 29 Dec
2026, **[S]** a source says so ([sources](#sources)), **[I]** the agent's inference, **[sum]** worked out by hand.

## Where it came from

On 29 Dec 2026 the owner asked: "Where and how can I just outright buy one?" The true answer was nowhere. A town with a shipyard sells her
parts, but **no town in the owner's world has one**: of the 20 halls towns have built there, none is a shipyard [C, their newest save]. The
console's aircraft sales (JK19 and JK23 of [keeping the F-35B](../aircraft/vehicle-f35b.md#keeping-the-f-35b-her-ground-her-upkeep-her-pilot-and-her-wreck-23-dec-2026)) cover aircraft only.

## Read this first

- **Aircraft are priced by their Def's value, and she can't be** [C]. Her Def says 20,000 silver. The goods in her alone are worth about 38,800,
  and with 293 person-days of work about 70,500 [sum]. By the aircraft's rule she would cost half of her own steel and parts.
- **Buying must not beat building** [A]. All her parts from a town's shipyard, at twice their worth, come to about 98,000 silver [sum], and
  still ask for a dry dock and 170 days of work.
- **She comes with empty tubes.** Missiles and warheads are sold by nobody (SB69), and that stands.
- **What is sold is her sister** (`PhobosSubmarines_SisterBoat`), as good as the yard that built her (OB5, OB6). Your own dock still builds the
  first of the class.
- **Money can be lost here**: war with the seller, their yard's town falling, or a payment missed. Each is said before you sign.

## How real navies did it

| What happened | What a source says | What we take from it [I] |
| --- | --- | --- |
| **Two battleships Britain kept, 1914** | Built in British yards for the Ottoman navy. The payments "for both ships were complete", and a crew of five hundred was waiting in the Tyne, when Britain took them [S: Wikipedia, HMS Agincourt] | A boat on somebody else's slip is theirs until you sail her away (SO12) |
| **China's Golf-class missile boats** | The Soviet Union sold the design in 1959, and one was built. For the second, "due to the Sino-Soviet split, most on-board equipment was not delivered" [S: Wikipedia, Golf-class submarine] | Friends sell such things, and a quarrel ends it half-way (SO1, SO12) |
| **HMAS *Oxley*, 1964 to 1967** | Laid down at Scotts in Greenock in July 1964 and commissioned in March 1967. "After completing sea trials" she sailed to Sydney, arriving that August [S: Wikipedia, HMAS Oxley (S 57)] | The yard proves her, and the buyer's crew sails her home (SO15, SO16) |
| **Canada's four Upholders, 1998** | Bought from the Royal Navy, where they had been laid up; "$610 million was to be paid for the subs themselves", with the lease part of a barter for the use of bases. They "initially suffered from serious electrical problems" [S: Wikipedia, Upholder/Victoria-class submarine] | A boat they already have comes worn, and part of a price may be paid in kind (SO3, SO6) |
| **INS *Chakra*, 2012** | A Russian attack boat leased to India for ten years; Indian crews trained in Russia, then sailed her home [S: Wikipedia, Nerpa (K-152)] | The crew goes to the boat (SO15) |
| **Australia's Attack class, 2021** | Called off by Australia, which settled with the builder for €555 million [S: Prime Minister of Australia, 11 June 2022] | Calling it off costs what was paid (SO11) |

**No source read says that a finished missile submarine was ever sold.** The nearest are China's design, above, and the Polaris agreement, where the
United States supplied missiles and tubes and Britain built its own boats [S: Wikipedia, Polaris Sales Agreement]. This is the game's liberty.

## The four questions

| | |
| --- | --- |
| **What it lets the player do** | Have a missile boat with no dry dock and no season of work, for a great deal of silver and a good friend. Get a second boat, so that one is always at sea (WM14) |
| **What it stops them doing** | Buying one from a stranger, or with no thought for the seller: quarrel with them and you lose her |
| **How it changes the way they play** | Goodwill with a faction that keeps a boat becomes worth something. For a year the seller's wars are your business |
| **Who else notices** | The seller, who knows her sound for good (SO19); every neighbour, by the news and the seas (SO20); any treaty partner who counts launchers (SO22); the seller's own fleet, which is a boat short (SO23) |

## The idea in one picture

```mermaid
flowchart LR
    A["Comms console: who keeps a boat and is a close friend"] --> B{"Which one?"}
    B -->|"the one they have"| C["Pay in full"]
    B -->|"a new one"| D["Sign: pay 30%"]
    D --> E["Day 21, hulls joined: 20%"] --> F["Day 35, afloat: 20%"] --> G["Day 60, finished: 30%"]
    D -.->|"war, or no payment"| X["Held, then lost"]
    C --> H["Handed over at their town"]
    G --> H
    H --> I["Your crew sails her home"]
    H --> J["or their crew brings her"]
```

## Part one: who sells, and what

| # | Row | What it is |
| --- | --- | --- |
| SO1 | **Who sells** [O, card `so-who`] | A faction that keeps a boat of her class at a coast town (the ledger of OB1 to OB4 [C]), and is your **ally or at 75 goodwill or more**, the figure aircraft sales, wars and treaties use [C]. Pirates who keep one count, as the owner chose for OB1. Each seller that qualifies is a row in the window, and so is one that keeps a boat but is not close enough, greyed with the goodwill it lacks |
| SO2 | **What you get** [A] | Her sister, her maker's grade told in words before you sign ("a little quieter than most", OB5 and OB6). Tubes empty, no upgrades fitted, a quarter of her fuel, nobody aboard |
| SO3 | **Two ways** [O, card `so-what-sold`] | **The one they have**: handed over at once, as worn as her age makes her (`HullUpkeep.AsKept` [C]). **A new one**: built to order, unworn. Both cost the same: at once and worn, or later and new |
| SO4 | **The price** [O, card `so-price`] | **105,000 silver.** Her goods and work are worth 70,500; half as much again is what an arms dealer adds to an aircraft (JK23), and lands just above her parts bought one by one |
| SO5 | **What you must know first** [A, after the owner's card `f35-get`: "Research lets you keep one; more research lets you build one"] | **Dry docks** lets you buy one, since a dock is where she is refitted. **Strategic submarine** is needed only to build her |

## Part two: built to order

| # | Row | What it is |
| --- | --- | --- |
| SO6 | **Paid in four parts** [A; goods O, card `so-pay-goods`] | 30% when you sign, 20% when her hulls are joined, 20% when she is afloat, 30% when she is finished: 31,500, 21,000, 21,000 and 31,500 silver, **on days 0, 21, 35 and 60** [sum, from SO8]. **Up to half may be goods the yard can use** [O]: steel, plasteel, components and her own parts from your hull shop, at their market worth, brought to the yard's town. They count as trade with that town, as any delivery does (YD27). **Goods may be brought at any time once you have signed**, and what comes early counts toward the parts still to pay [A]: two of the payments are only 14 days apart, less than many a caravan's journey there |
| SO7 | **How long** [O, card `so-how-long`: against the lean of 120] | **60 days, one of the game's years.** "A yard that works for silver works faster than one that works for its own navy": to replace its own boat the same yard still takes 120 (`buildDays` [C], SO23). A shipyard hall in one of that faction's towns makes it 54, 48 or 42 days, by its size [A]: a tenth, a fifth or three tenths less, the shares the design had at 120 days |
| SO8 | **Her stages are told** | The five stages of your own dock (YD5), each its share of the days by its work there (10, 50, 40, 40 and 30 person-days [C, her yard's table]): about 3, 18, 14, 14 and 11 days, so they end on days 3, 21, 35, 49 and 60 [sum]. **Her hulls are joined at the end of the second, and she is afloat at the end of the third** [A]: a faction's yard floats her out once her outer hull is on and fits her out at the quay, where your own dock floods last. With a shipyard hall every stage is shorter by the same share. The seller reports each by letter. The window shows the stage, the day and what is paid |
| SO9 | **One at a time** [A] | One boat on order in all, and none from a faction whose own boat is lost and being replaced: it builds its own first |
| SO10 | **A payment missed** [A] | Work stops. An alert has counted down to the day since seven days before [A: a quadrum in the first design, which is longer than the 14 days between two of the payments now]. The yard waits 15 days, as an aircraft's seller does [C]; then it finishes her for itself, and what you paid is gone |
| SO11 | **Calling it off** [A] | What you have paid is gone, and you owe nothing more. No goodwill is lost: they have been paid for their trouble |
| SO12 | **You fall out** [O, card `so-war-keeps`] | From the day you are enemies the work stops and **she is held**. Make peace within a year (60 days) and it goes on, with the days lost added. After a year she is theirs, and so is what you paid. The letter says all of it on the first day |
| SO13 | **The yard's town falls** [A] | The hull is lost with the town. If the seller has another coast town it begins again there, at its own cost. If not, it sends back what the stages not yet begun would have cost. If the faction itself is gone, so is your silver |
| SO30 | **A paid boat whose town falls, with nowhere to move her** [O, card `so-paid-boat-town-falls`, against the lean] | Finished, paid for and waiting to be collected, she **becomes a wreck at that place, yours to raise**: nothing comes back, but she lies sunk at the town's tile for a salvage boat. **Waits for raising a wreck, `sub-ls-s4`**; until that is built she is lost with the silver, and the window says so. For its builder: a wreck there is made from no boat of the player's that sailed, so it needs her ledger written from her Def (every room dry or flooded [A], her wear, nobody aboard, no weapons), and a tile whose sea is shallow enough at a town's quay to lie whole (LS3) |

## Part three: getting her home

| # | Row | What it is |
| --- | --- | --- |
| SO14 | **Handed over at their town** | The boat lies at the seller's coast town, on the world map. Paid in full, she is kept there for as long as it takes, as an aircraft is [C] |
| SO15 | **Your crew, or theirs** [O, card `so-handover`; the 2,000 silver A] | **Collect her**: a caravan at the town presses **Take over the submarine**, chooses who goes aboard, and she sets out as a convoy; the rest go on as a caravan. **Or have her brought**, for 2,000 silver [A]: their crew sails her to a mooring of yours that takes her length, and goes home. With no such mooring it is greyed, and says so. [As built](#what-sub-so-s3-built-and-where-it-differs) |
| SO16 | **Her trials** [A; C] | Done by the yard. A boat your own dock did not build is in commission from the start [C, `HullYard.cs`], so she counts the day you take her |

## Part four: who notices

| # | Row | What it is |
| --- | --- | --- |
| SO17 | **The seller knows she exists** [C for the kit] | A fact told in the knowledge kit (WM1), with her eight tubes, and that she left with them empty. **So the seller fears her only once it learns that she is armed** (WM11) |
| SO18 | **She is no secret from her makers' friends** [A] | The seller's allies are told that she was sold, not where she is. [As built](#what-sub-so-s4-built-and-where-it-differs), as are SO19 to SO21 |
| SO19 | **The seller knows her sound** [O, card `so-maker-knows`; the 6 dB A; I for the parallel] | Its listeners and boats hear her as if she were **6 dB louder** [A] in the finding sums (SF8), **until her sound is changed**: by her long overhaul in a dock, or by the **Rafted machinery** upgrade. Her window says so. A boat you built yourself has no such weakness |
| SO20 | **The news** [A] | The radio log and your paper tell when a yard takes your order, and when she is handed over, if the town has a radio |
| SO21 | **A contract kept** [A] | Paid to the end, it counts in the trust ledger as a treaty kept: +10 with the seller (DS7) |
| SO22 | **A treaty that limits launchers** [C for the treaty] | Her eight tubes count from the moment she is yours. The window says before you sign how many over you would be, and offers to **have her tubes sealed** at the yard, free [A]. It never refuses: breaking a promise stays your choice |
| SO23 | **Their fleet is a boat short** [C for the days] | The boat they sold ends in their ledger as sold, and they build another in 120 days, the pace of a yard working for its own navy (SO7). Until then they have none to sell, and none for you to take |

## Part five: later, not planned yet

| # | Idea |
| --- | --- |
| SO24 | **Peace gives her back**: a boat they kept (SO12) may be asked for in peace terms |
| SO25 | **Taking her off the slip**: attack the yard's town while she is building, and her hull lies there as far as it has come |
| SO26 | **A client state's yard** builds her for less, and its loyalty pays for the haste |
| SO27 | **They keep yours in their own war**: a seller that loses its boat in a war asks to buy yours back off the slip, at more than you paid |
| SO28 | **Other hulls to order**, once the large workboat exists |
| SO29 | **The dark way** *(grim)*: a pirate yard sells to anybody and asks nothing, for more silver, a boat taken from somebody who will know her. Under the dealings rules the owner set for [the fine chemicals](../machines-and-chemistry/chemistry-fine-chemicals.md): the decent way stays open, the act has its own setting, and it is known only by who truly saw it |

## The order window, by the seven lines of a clear screen

| Line | How it is met |
| --- | --- |
| 1. Each part has a name | **Sellers**, **The boat**, **What it costs**, **What could go wrong** |
| 2. A key, and nothing by colour alone | Each seller says "ready to sell" or what it lacks, in words |
| 3. No figure cut; time and unit said | "105,000 silver", "ready in about 60 days, on 6 Decembary 5505" |
| 4. A step shows its answer; the last says it whole | Seller, then which boat, then how she comes home; last: "Hinistia builds you a strategic submarine for 105,000 silver, 31,500 of it now, ready in about 60 days, and you collect her at Fungoberium Stronghold" |
| 5. One name | "strategic submarine", or her class's name once your first boat gave it one |
| 6. Keys shown | The Framework's window keys, as the launch screens show them |
| 7. Empty says what next | "Nobody who keeps such a boat is close enough to sell you one. Esdio keeps one: 1 more goodwill" |

## Other factions, by the vehicle rule

| | In a raid on us | At a base we attack | Captured |
| --- | --- | --- | --- |
| A boat on order | Nothing: no raid brings her | She is not on the map before SO25 is built; the town's fall ends the work (SO13) | - |
| A boat we bought | As any boat of ours | - | Taken from us, she is theirs; the first seller still knows her sound |

**Factions do not order from each other** [A]: each builds its own, by the ledger.

## Settings and risk

| Behaviour | What can be lost, and whether it is seen coming | Grade [A] | Setting |
| --- | --- | --- | --- |
| **A yard keeps your boat if you fall out** (SO12) | Up to 105,000 silver, in parts as she is built. A war is warned of, and a year is given to mend it | Moderate | **A yard may keep a boat you ordered**, on. Off: she waits for peace however long that takes |
| The yard's town falls (SO13), a missed payment (SO10) | As above; the war is news, the payment has an alert | Low | None: the first is the world's, the second yours |

**No other setting.** Buying is the player's own act.

## Cost to run, and saves

- **Nothing with nothing on order** [A]. One order: a look every 250 ticks, as an aircraft's. Nothing here is measured.
- **The order is saved by the seller, the town's ID, the day, the parts paid and what was agreed.** A town or faction that is gone by the next
  load ends it by SO13. Its keys are never renamed.
- **"Sold" is added last** to the states of a faction's vessel [C, saved]. The state is saved by name [C, read 29 Dec 2026], so an older version of
  the mod reading a save that holds it writes one red error and takes that boat for one still at home: the seller has its boat back, and the
  bought one, with its silver, is gone. The changelog's save note says so.
- **Removing D'thorga Submarines** ends the order, and what was paid is gone. The mod's page says so.

## Where the code goes

- **D'thorga Submarines**, all of it: new code starts in the mod it is for. It may use what the Framework has today: `AircraftSaleRule`'s sums
  for parts paid, `IndustryHalls.Making` for a shipyard hall, `KnownArms` for what the seller knows [C].
- **The console's line is one patch, shared with the aircraft's** [A]: the two list themselves with it, rather than each patching the console.
- **What another game would need**: a list of who keeps a machine, a price, stages in days, and a place to hand it over. The payment sums name
  no game already.

## Checked against the other designs

| Design | How it meets this | What changes in it |
| --- | --- | --- |
| [Other factions' boats](strategic-submarine-other-boats.md) | The seller's boat is its ledger's. **OB10, boats at sea, is not designed yet**: once they sail, only one at her berth can be sold | A linked note, with this commit. OB8 gains "sold" when `sub-so-s1` is built |
| [Her yard](../archive/strategic-submarine-yard.md), YD25 | The card `yd-sections-source` let shipyard towns sell her sections. Its table said "nobody sells a strategic boat's hull"; this record ends that for a whole boat, **on the owner's answer** (`so-what-sold`, 29 Dec 2026: both) | A linked note |
| [World industry](../world/world-industry.md), card `wi3-push` | "A gift for one hall you choose" was offered on 18 Dec 2026 and not chosen. **So nothing here lets you order a shipyard hall**, and an order needs none | Nothing |
| [Keeping the F-35B](../aircraft/vehicle-f35b.md#keeping-the-f-35b-her-ground-her-upkeep-her-pilot-and-her-wreck-23-dec-2026), JK19, JK23 | The same friend, the same wait, the same silver kept by an enemy. Different: the price, four parts, a year's grace | A linked note |
| [What the world makes of her](../archive/strategic-submarine-world.md) | WM1, WM11, WM14 and WM15 to WM19 are used as they are built. SO19 adds a figure to the finding sums | A linked note |
| `sub-ls-s4`, raising a wreck; `sub-s11.3`, boats at sea | Neither waits for this, nor this for them | Nothing |
| The handoff `rw-s6`, on K: | Its landing script adds a card before the first one in `config/decisions.json`. These cards go in the middle of the list, so it still lands | Nothing |

## The slices

| Slice | What it builds | Rows | Waits for |
| --- | --- | --- | --- |
| `sub-so-s1` | **Buy the one they have**: who sells, the window, the price, collecting her, what the seller knows, treaties, their ledger | SO1 to SO5, SO14 to SO17, SO22, SO23 | **Built, 29 Dec 2026** (Submarines 0.42.0, Framework 0.983.0) |
| `sub-so-s2` | **Built to order**: stages, four payments, goods, and everything that can go wrong | SO6 to SO13 | **Built, 29 Dec 2026** (Submarines 0.43.0, Framework 0.984.0, Signals and Society 0.597.0) |
| `sub-so-s3` | **Their crew brings her** to your mooring | SO15 | **Built, 30 Dec 2026** (Submarines 0.45.0, Framework 0.996.0) |
| `sub-so-s4` | **Who notices**: her sound, friends told, the news, trust | SO18 to SO21 | **Built, 30 Dec 2026** (Submarines 0.46.0, Framework 0.997.0, Signals and Society 0.607.0) |
| `sub-so-s5` | A sketch: the later ideas | SO24 to SO29 | Firming |

**Every card is answered (29 Dec 2026), so each slice waits only for its go.** The first slice alone answers the owner's question: a boat, bought outright, the same day.

**No picture is needed**: she has hers, and the buttons take the game's and ours.

## What `sub-so-s1` built, and where it differs

Built on 29 Dec 2026 (D'thorga Submarines 0.42.0, D'thorga Framework 0.983.0); what the version delivered is in the mod's changelog. This keeps
only what differs from the rows above, or was left open by them. Each is the agent's [A] unless marked, for the owner to revise.

| Row | What is built | Why |
| --- | --- | --- |
| SO1 | The console's line shows as soon as any faction keeps a boat, before **Dry docks** is researched | So the window can say what is lacking, the research too, instead of there being nothing to find |
| SO1 | A seller whose boat lies at a town no boat could sail from (a lake's shore) is listed, greyed, and says so | Vehicle Framework's own answer decides, since the game counts a lake's shore as a coast [C] |
| SO2 | **No quarter of her fuel.** She comes as any boat the game makes: her plant's stores empty, her batteries as they are made | Her plant is fed from her fuel rooms, not one tank [C]; a quarter of each store would be a rule of its own. The window says nothing of fuel |
| SO14 | **A paid boat that waits**: enemies, and she is **held until there is peace**, however long; her town gone, and she is moved to her seller's largest other town on a sea, or **lost with the silver** where it has none; her seller destroyed, and she is lost | SO12 and SO13 are for a boat still building. A finished, paid one had no rule. The year after which a held boat is theirs, and its setting, come with `sub-so-s2`, which then applies them here too |
| SO14 | Several bought boats may wait at once | SO9's "one at a time" is for orders being built |
| SO15 | **Who goes aboard**: colonists who can walk. A prisoner, a guest, somebody downed, and **the driver of a vehicle** cannot be ticked; that vehicle goes on with the caravan. At least as many as it takes to sail her (1 [C]), at most her places (9 [C]), and somebody must stay in charge of anything left behind | A driver taken out would leave a truck nobody can move at another faction's town |
| SO15 | What each ticked person carries goes into her hold. The caravan's other goods stay with the caravan | The least surprising split; goods are moved between the two by the game's own means afterwards |
| SO15 | The button is on the caravan only once it has **stopped** at the town | A caravan passing through is not there to collect her |
| SO17 | Her seller learns of her by a way of its own, **built in its own yard**, when she is taken over, not when she is paid for | Until then she is no thing of the buyer's: nothing exists to know of |
| SO22 | **Her tubes count from the day she is taken over**, not the day she is paid for, and the window says so. Sealing at the yard is a switch chosen before paying | The treaty counts launchers held [C]; an order is no launcher. A boat left at her seller's town never breaks a treaty |
| SO23 | A faction's boat that already lies berthed on a town's map when it is sold **is handed over on that map at once** (0.44.0) | [O], card `so-sold-on-a-map`; until 0.44.0 it stayed on that map as the faction's. [How](#the-six-cards-from-the-builds) |
| Cost | One look **an hour** at each boat that waits, not every 250 ticks | Nothing about a waiting boat changes faster. Nothing is measured |
| Dev | Two dev actions: one lists sellers and waiting boats, one buys the first boat kept, unpaid | For trying the handover without the silver or the goodwill |

**How she becomes a convoy at a town with no map** [C, read 29 Dec 2026]: Vehicle Framework's `VehicleSpawner.GenerateVehicle` makes her for the
buyer off any map, `RoleHelper.Distribute` seats the chosen people, and `CaravanHelper.MakeVehicleCaravan` makes the convoy on the town's tile,
taking each pawn out of whatever held it. Nothing of ours patches any of the three.

## What `sub-so-s2` built, and where it differs

Built on 29 Dec 2026 (D'thorga Submarines 0.43.0, D'thorga Framework 0.984.0, D'thorga Signals and Society 0.597.0); what the versions delivered
is in the mods' changelogs. This keeps only what differs from rows SO6 to SO13, or was left open by them. Each is the agent's [A] unless marked,
for the owner to revise.

| Row | What is built | Why |
| --- | --- | --- |
| SO6 | **Each later part is taken by itself** from the trade beacons of a home of yours that reaches it, in the hour it falls due. **A button in the console's window pays the next one sooner** (0.44.0) | As an aircraft's balance is taken [C]; the button is the owner's, card `so-parts-taken` |
| SO6 | **Goods count at their market worth**, for no more than half her price in all and never more than is still owed. What is handed over beyond that is not taken | The trade window's own worth, with no haggling: the yard is not trading |
| SO6 | **A caravan hands goods over** by a button of its own at the yard's town, once it has stopped there. Her own parts are whatever carries the hull shop's trade tag | The tag is there already [C], so a new hull part counts with no change here |
| SO6 | **"Counts as trade with that town" goes through a new call in the Framework**, `ColonyDeliveries`: Submarines says what was brought, and Signals and Society counts it as goods the town has had | Signals and Society's book of trade stays its own; any mod that takes goods at a town can say so through the Framework, and two mods use the call today |
| SO7 | **Her days are agreed when you sign**, with the largest shipyard hall her seller has on that day. A hall built or lost afterwards changes nothing | A contract's date; the window says the days before you pay |
| SO7 | **Her yard is the town where her seller's own boat lies**, not the town with the hall. The seller keeps its own boat, and a new one is as quiet as theirs | The ledger says where a faction's yard is [C]; the hall is its supplier |
| SO8 | **Work is counted in hours worked**, not in days since signing. The window shows her stage and the days of work left, not the day of the year | So days lost to enemies or to a part not paid are added by themselves (SO10, SO12) |
| SO8 | Four letters report her first four stages; the fifth is the letter that she is ready, which comes only once the last part is paid | One letter for one piece of news |
| SO9 | One order **in work** at a time. Boats bought or finished may wait beside it | As `sub-so-s1` left it |
| SO10 | The alert counts **days of work** to the part, and is silent while she is held by an enemy. The yard's 15 days stop while she is held, and go on after | A held boat is not being worked on, and no part falls due |
| SO10, SO12 | **A boat the yard keeps is not added to its ledger**: the order ends, and the faction has the one boat it had | The ledger holds one boat a faction [C]. What a second would mean is `sub-s11.3`'s question |
| SO12 | **The year, and its setting, hold for a boat bought or finished and waiting too**, as `sub-so-s1`'s table promised. A boat already held when 0.43.0 first loads counts her year from that hour | One rule for a boat a seller holds |
| SO13 | **What comes back is the share of her price for the stages not yet begun, by their work, and never more than was paid.** It is silver, dropped at home where traders' goods are | Early on that is everything paid; in her trials, nothing. The sum is `VesselOrderRule.Refund` |
| SO13 | Begun again elsewhere, **she takes her full days from that day**, and what was paid stands: the next part falls due when the work reaches its stage again | "At its own cost" |
| SO13 | A boat **paid for and finished** whose town falls with no other town on a sea is still lost with the silver | As `sub-so-s1` built it, until a wreck can be raised (SO30) |
| Cost | One look an hour at each order, and the alert's look every 250 ticks while there is an order; nothing with none. Nothing is measured | As `sub-so-s1` |
| Kit | Two offers side by side were given the height of the taller one, so a long offer beside one with a refusal under its button lay over its own button. `KitOffers` now adds the tallest body to the tallest foot | Found drawing this window; a fix in the Framework, 0.984.0 |
| Dev | Three dev actions: order one with the first part unpaid, work the order to the end of its stage, let its wait run out | So 60 days can be tried in minutes |

**What another game would need** is unchanged: the sums in `VesselOrderRule` name no game.

### Why these come on set days

By the rule that when a thing of ours happens is the storyteller's unless a reason is written (`src/AGENTS.md`, 29 Dec 2026;
[the timers](../world/storyteller-timers.md)). Nothing in this part is a visit, an ask, a demand or a threat that another side chooses a time for:

| What comes | When | Why it is not an incident |
| --- | --- | --- |
| The letter that she is bought | At once | The answer to the player's own act |
| The letters that she is held, and released | Within an hour of the two becoming enemies, or making peace | A consequence that follows a fact the game already holds (hostility); a delay would have the button refuse before the letter says why |
| The letters that she was moved, or lost | Within an hour of her town or her seller being gone | The same: the town is already gone. Nothing of ours decides that it falls |
| A faction's next boat, 120 days after the sale (SO23) | A set day | A promise with a date, said in the window; it is the ledger's own figure, built before this [C] |

`sub-so-s2` added dated things of its own. Each is a contract's date, said in the window before the player signs:

| What comes | When | Why it is not an incident |
| --- | --- | --- |
| A stage's letter | When the hours worked reach the end of the stage | A report on work the player ordered, at the pace the window promised |
| A part of her price taken, or the letter that it was missed | In the hour the work reaches its stage | The contract's own date; an alert has counted down to it |
| The yard keeps her for a part not paid | 15 days after the miss | A term of the contract, said in the window, the letter and the alert |
| The yard keeps a held boat | A year after the two became enemies, with the setting on | The owner's answer (`so-war-keeps`), said in the window and in the letter on the first day |
| Begun again, or silver sent back | Within an hour of her yard's town being gone | A consequence of a fact the game already holds |

## What `sub-so-s3` built, and where it differs

Built on 30 Dec 2026 (D'thorga Submarines 0.45.0, D'thorga Framework 0.996.0). This keeps only what row SO15 left open. Each is the agent's [A]
unless marked, for the owner to revise.

| What | What is built | Why |
| --- | --- | --- |
| When it is asked for | **Once she lies ready at the town, never when you buy or order.** The button stands beneath her line in the console's window; the offers only say whether she could be brought today, for how much and in how many days | A mooring takes work to build, and a new boat is 60 days away. The silver is paid when it buys something |
| Which harbour | The colony whose console calls, if a mooring there takes her; else another of yours that has one | The least surprising |
| What takes her | **A free berth that holds her hull (45 by 9 cells), clear of other boats, with room to turn and a way to the edge of the map.** The reading is the one [the coasters that call](working-boats.md) use, now asked for by any mod: `SeaCallers.FreeBerth` | Two steel bollard posts in a row make one [C, read 30 Dec 2026] |
| How long | **The days she would take herself**, by Vehicle Framework's own way-finding for her class, as for a convoy of yours: about 17 tiles a day on open sea [I], without its nights while the setting for driving through the night is on | Neither a flat number of days nor a dice roll |
| On the way | **At sea she is still only a line in the sale**, not a boat on the world map. She sails dived, so no raid, storm or navy meets her | She has no crew of yours aboard to answer for her, and a boat on the world map would be one that can be fought over, which is `sub-s11.3`'s |
| Arrival | She is made at the map's edge, her seller's still, with four of its people aboard, and **sails in to the mooring**. Where no water at the edge takes a hull that long, or she finds no way round a bend that her beam would pass, she is at the mooring at once | The voyage is paid for, and the shape of a map's edge is no fault of the buyer's |
| Hand-over | When she has stopped, or after six hours, she is yours at the mooring. Only where it was taken meanwhile is she yours where she lies. **Her crew walks home**; whoever has no dry way off is fetched by launch | As an aircraft's crew does [C] |
| The mooring is gone, taken or under attack | **She lies off for 10 days**, with one letter that says why, and comes in within the hour once it is put right. Then they take her back, as many days as she came, and the 2,000 silver is spent. Where the seller has no town left, they wait for as long as it takes | A crew does not wait for ever, and does not sail into a fight |
| Enemies on the way | The crew turns back and holds her at the town (SO12); **the 2,000 silver counts toward another voyage**. Enemies while she is already on your map: they step off there and then, and she is yours | The voyage was not made. In your harbour she is out of their hands |
| The town falls, or the seller is destroyed, while she is at sea | Nothing: she comes all the same | She is not there |
| Sunk on the way in | **She is lost, and nothing comes back** | She is the buyer's from the day she was paid for (SO3) [O, card `so-bring-sunk`] |
| Dev | One dev action: the first boat that waits is brought to this colony, unpaid, within the hour | So days at sea can be tried in minutes |

### Why these come on set days too

| What comes | When | Why it is not an incident |
| --- | --- | --- |
| Her arrival | When the voyage is over | A promise with a date: the player sent for her, and the window said the days, which are her own speed over the way she sails |
| The letter that she lies off, or is taken back | In that hour, and 10 days later | It follows from whether the player's own mooring is free, and was said before paying |
| The letter that the crew has turned back | Within an hour of the two becoming enemies | A consequence of a fact the game already holds |

## What `sub-so-s4` built, and where it differs

Built on 30 Dec 2026 (D'thorga Submarines 0.46.0, D'thorga Framework 0.997.0, D'thorga Signals and Society 0.607.0). This keeps only what rows SO18 to
SO21 left open. Each is the agent's [A] unless marked, for the owner to revise.

| Row | What is built | Why |
| --- | --- | --- |
| SO19 | **Whoever built her knows her sound, while she sails for somebody else.** It is read from the yard's mark that every faction's boat has carried since D'thorga Framework 0.804.0, so it holds for a boat bought before this version, and for one taken by force | They built her and ran her trials all the same [O, card `so-taken-known`] |
| SO19 | Every listener of that faction's hears her so: the arrays of its boats, and [the watch its coast towns keep](../archive/strategic-submarine-world.md). Nobody else hears her any better, and she adds no more to the sea's noise | They know what to listen for; she makes no more noise |
| SO19 | **Her long overhaul changes her sound for good. Rafted machinery changes it for as long as it is fitted**: take it out and they know her again | The overhaul has every machine out of her and seats it anew; the rafts are what changes her sound |
| SO19 | Her window says it on her yard's line, with the 6 dB in the detailed display and in words in the plain one; so does her makers' line under "What we know they know". Once it is changed, her window says that too | A weakness the player cannot see would be a trap |
| SO18 | **Friends** are the seller's allies, and whoever fights on its side of a World War. They learn that she exists, how many tubes they would count and that those left empty, which is what her makers know; never where she is | The game keeps few factions as allies of one another, so most hand-overs tell nobody. The letter names them where there are any |
| SO18 | A friend that has a launcher limit treaty with you has counted her tubes from that moment | The treaty kit's own rule [C, `KnownArms.Learn`] |
| SO20 | Told **when a new one is ordered and when either is handed over**, never for the sale of the one they have, which is told when you take her over. A line in the radio's log, and a story in the colony's paper ranked by her price | One story for each thing that happens |
| SO20 | It is news and no more: nobody learns anything by it that they could act on | As with [a call at a port](../archive/strategic-submarine-world.md) |
| SO21 | **+10 once a boat built to order is finished and all of her price is paid**, with the letter that she is ready. Nothing for the one they have, paid in one go; nothing for an order called off, or forfeited | A contract kept is one that ran for a while |

**Nothing of this comes at a time of its own**: each is said in the hour of the player's own act (an order, a last payment, a hand-over), or read
when a listener listens. **Cost**: one look at each faction when she is handed over; one comparison for each listener near enough to hear her, once an hour.

### What 6 dB does

Worked out from the finding sums ([the finding record](../archive/submarine-finding-and-depth.md)) for her own way through the water, with 1 m waves and no
other ship near. Kilometres; one tile of the world map is 30 km, and two boats on one tile are taken to be 15 km apart, so **a figure under 15 means
that nobody hears her**.

| The sea's floor | Her speed | Another boat hears her within | Her makers' boat hears her within |
| --- | --- | --- | --- |
| 100 m, a shelf | Full | 32 | 126 |
| 100 m | Three quarters | 6 | 22 |
| 100 m | Half | 0.5 | 2 |
| 200 m | Full | 16 | 63 |
| 200 m | Three quarters | 3 | 11 |
| 1,000 m | Full | 3 | 13 |

**A coast's array** is a little deafer: at full speed over 100 m, 10 km for anybody's and 40 km for her makers'. So a maker's coast hears her at full
speed in its own water where others do not. The owner kept 6 dB [O, card `so-sound-figure`]: 3 dB
would be about 63 km in the first row, and 10 dB about 316.

## The cards

Asked on 29 Dec 2026 and **answered by the owner the same day** [O], on the Decisions page. Seven are the agent's lean; `so-how-long` is not.

Six more came from the builds; their answers are [below](#the-six-cards-from-the-builds).

| Card | The owner chose [O] | What was offered beside it |
| --- | --- | --- |
| `so-what-sold`: which boats may you buy? | **Both** [lean]: choose in the order window, at once and worn, or later and new. The first is built first, as the smaller piece of work | Only the one they have: pay, collect her, done. Only a new one: every bought boat a long contract with a friend, which a war can spoil |
| `so-who`: who will sell you one? | **Close friends who keep one** [lean]: an ally, or 75 goodwill or more, the line for aircraft. One not close enough is greyed, with what it lacks | Only allies. Anyone at peace with you, close friends at the plain price and everyone else half as much again. Only a faction with a shipyard hall, so nobody in the owner's world yet |
| `so-price`: what should she cost? | **105,000 silver** [lean]: half as much again as she is worth, a little more than her parts bought one by one | 70,000, what she is worth, cheaper than her parts. 140,000, twice her worth, as a shipyard asks for a part |
| `so-how-long`: how long should a new one take? | **60 days, one year**: "A yard that works for silver works faster than one that works for its own navy." **Against the lean** | 120 days, two years [lean], the same as for their own boat, a shipyard bringing it to 108, 96 or 84. 180 days, or 90 with a large shipyard, so that helping a friend's towns grow one hurries her |
| `so-pay-goods`: may you pay partly in goods? | **Up to half** [lean]: steel, plasteel, components and her own parts from your hull shop, at their worth, brought to the yard's town | Silver only, each part taken from your trade beacons on the day. All of it, if you like |
| `so-war-keeps`: what happens to her if you and the seller become enemies? | **Held for a year, then theirs** [lean]: work stops; peace within 60 days and it goes on; after that they keep her and what you paid. A setting, on at first, can make her wait as long as it takes | Theirs at once, as in 1914, with a setting to switch that off. Half your silver back, and they keep her |
| `so-handover`: how does she come home? | **Either way** [lean]: send a caravan and sail her home, or pay 2,000 silver more and their crew brings her to your mooring. Collecting is built first | You collect her, always. They bring her, so a home with no such mooring cannot buy one |
| `so-maker-knows`: should the yard that built her know her sound? | **Yes, until you change it** [lean]: her long overhaul in a dry dock, or the Rafted machinery upgrade, gives her a sound they don't know | Yes, for good. No: a bought boat as hidden as one of your own |

### What 60 days changed

The first design rested on 120 days. Worked out again on 29 Dec 2026, each figure the agent's [A] unless marked:

| What | At 120 days | At 60 days |
| --- | --- | --- |
| Her five stages (SO8) | About 7, 35, 28, 28 and 21 days | About 3, 18, 14, 14 and 11 days |
| The days the four parts are paid (SO6) | 0, 42, 70 and 120 | 0, 21, 35 and 60. The silver is the same: 31,500, 21,000, 21,000 and 31,500 |
| With a shipyard hall, by its size (SO7) | 108, 96 or 84 days | 54, 48 or 42 days: the same tenth, fifth and three tenths |
| The alert before a payment (SO10) | From a quadrum before | From seven days before |
| Goods toward a payment (SO6) | Brought for each part | Brought at any time, and counted toward the parts still to pay |
| How long the seller's wars are your business | Two years | One |

**Left as they were, and why:** the price and the four shares do not rest on the days. The yard's 15 days' wait for a missed payment is the aircraft seller's own [C]. The year she is
held if you fall out is the owner's answer (`so-war-keeps`), and is now as long as her whole build. A faction's own replacement stays at 120 days (SO23): that figure is built and
is theirs, and the card's own words say why the two differ. **When she is afloat was not said before**: the end of the third stage is the agent's choice [A], named so that the
third payment has a day.

### The six cards from the builds

The first three were asked on 29 Dec 2026 and answered by the owner that evening [O]; two of them are not the agent's lean. The last three were asked and
answered on 30 Dec 2026 [O], and each keeps what was built.

| Card | The owner chose [O] | What was offered beside it |
| --- | --- | --- |
| `so-parts-taken`: are the later parts taken by themselves, or paid by hand? | **Taken by themselves, and a button to pay early** | Taken by themselves, as built [lean]. You pay each part by hand: forgetting one costs days of work, and after 15 days the boat |
| `so-sold-on-a-map`: a boat bought while her town's map is open, and she lies berthed on it | **Handed over on that map at once**, with nobody aboard and no caravan needed | Leave it: too rare to build for. Refuse the sale while that map is open [lean] |
| `so-paid-boat-town-falls`: a paid boat whose town falls, with nowhere to move her | **She becomes a wreck at that place, yours to raise**: waits for raising a wreck, and until then she is lost as now | Lost, with the silver, as built [lean]. Lost, and half the silver comes back |
| `so-taken-known`: does a faction know the sound of a boat taken from it by force? | **Yes, as built** [lean] | No, only of one you bought: taking one would then be better than buying one in this respect |
| `so-sound-figure`: how much better should her makers hear her? | **6 dB, as built** [lean]: up to four times as far | 3 dB, seldom noticed. 10 dB, up to ten times as far, a real reason for the overhaul |
| `so-bring-sunk`: she is sunk in your harbour before her crew steps ashore; whose loss? | **Yours, as built** [lean] | Half the silver comes back. The seller builds another, paid already, ready in 60 days |

**What the first two built** (D'thorga Submarines 0.44.0), each the agent's [A] for the owner to revise:

| Row | What is built | Why |
| --- | --- | --- |
| SO6 | **Pay the next part** pays what is still lacking of the next part, whole, from the trade beacons of the console's map. Pressed again, it pays the one after. It is greyed while the seller is an enemy, or where that silver is not within reach | The same sum the yard would take on the day; paying a share of a part is what goods are for |
| SO6 | A part paid before its day lets work go past that stage without a halt, and its alert never shows | Nothing is lacking there |
| SO23 | She is found by her kind and her faction on the seller's own town map. Where no water on that map took her as it was made, she is not on it, and she waits for a caravan as usual | A faction keeps one of a kind (OB1) |
| SO23 | Her wear and her yard's grade are already on her: her berth gave her both as the map was made [C]. Her tubes are sealed there if you asked for it, and her makers know of her from that moment | As at a handover to a caravan |
| SO23 | **The sale looks after her until she leaves that map.** If the map closes with nobody aboard her, she waits at the town for a caravan again; goods put aboard her there are gone, and the letter says so | An empty boat does not hold a map open, and the game would have listed her as lost with it [C, read 29 Dec 2026] |

## Who chose what

- **The owner:** that this is written, with cards (29 Dec 2026). Earlier choices it keeps: sold to those who can keep one (`f35-get`), pirates keep
  one (`ob-pirates`), her figures by her maker (`sh-sister-differs`), missiles sold by nobody.
- **The owner, by card, 29 Dec 2026:** both ways of buying; close friends who keep one; 105,000 silver; **60 days for a new one**; up to half in goods; held for a year
  if you fall out, then theirs; home either way; her maker knows her sound until it is changed.
- **The owner, by card, that evening:** the go for `sub-so-s1` and `sub-so-s2`, as a new session, with `sub-so-s3` and `sub-so-s4` to follow as new
  sessions (beside it on the card: a go for `sub-so-s1` only, the agent's lean; a go for all four in order; not yet).
- **The owner, by card, later that evening:** a button to pay early; a boat handed over on an open town map; a paid boat whose town falls
  becomes a wreck to raise.
- **The agent's, for the owner to revise:** everything marked [A], and above all: no shipyard hall needed; one price for both ways; the four
  parts and the days they fall on; afloat at the end of the third stage; a shipyard's tenth, fifth and three tenths; goods brought early; the alert from seven days
  before; one order at a time; 15 days' wait; a quarter of her fuel; 2,000 silver to have her brought; 6 dB; +10 trust.
- **The agent's, in the builds:** every row of the two "what it built" tables, and above all: parts taken by themselves; work counted in
  hours worked; her days fixed at signing; her yard at the town of her seller's own boat; what comes back when her yard is lost; the year
  holding for a paid boat too.

## Limits and unknowns

- **How she becomes a convoy at a town that has no map** was read before `sub-so-s1` and is built
  ([above](#what-sub-so-s1-built-and-where-it-differs)). Only the owner's game shows whether Vehicle Framework's convoy of one boat sails from a town's
  tile as it should: test row 3467.
- **Nothing shows what a yard does with a boat it keeps** (SO10, SO12): the order ends and the faction's ledger is as it was.
- **Goods toward her price reach a town's prices only with the living economy on.** How much 50,000 silver of steel moves a town's price
  for it has not been looked at.
- **How she looks sailing in, and whether Vehicle Framework finds her a way round every harbour's bends**, only the owner's game shows: a hull
  45 cells long has been sailed by the player's own order, never by another side's crew. If she stops short, or after six hours, she is laid at the mooring and handed over there.
- **6 dB is authored.** What it does to the range at which she is heard [is worked out above](#what-6-db-does); whether it is ever felt in play, only play shows.
- **Her Def's value of 20,000 stays** [A]: it is what the colony's wealth counts for her, and so what raids are measured by. Raising it would
  make a colony that owns one a richer target. That is a question of its own.

## Sources

Wikipedia pages read on 29 Dec 2026; none is a primary source, and each figure above is as that page gives it.

- [HMS *Agincourt* (1913)](https://en.wikipedia.org/wiki/HMS_Agincourt_(1913)) and
  [*Reşadiye*-class battleship](https://en.wikipedia.org/wiki/Re%C5%9Fadiye-class_battleship). **They differ from other accounts**, which say that some
  payments were still to come. Neither page says whether compensation was offered.
- [Golf-class submarine](https://en.wikipedia.org/wiki/Golf-class_submarine).
- [HMAS *Oxley* (S 57)](https://en.wikipedia.org/wiki/HMAS_Oxley_(S_57)). The Royal Australian Navy's own page refused to be read.
- [Upholder/Victoria-class submarine](https://en.wikipedia.org/wiki/Upholder/Victoria-class_submarine). Dollars as the page gives them, Canadian [I].
- [Russian submarine *Nerpa* (K-152)](https://en.wikipedia.org/wiki/Russian_submarine_Nerpa_(K-152)).
- [Polaris Sales Agreement](https://en.wikipedia.org/wiki/Polaris_Sales_Agreement).
- [Attack-class submarine](https://en.wikipedia.org/wiki/Attack-class_submarine), and the settlement:
  [Prime Minister of Australia, 11 June 2022](https://www.pm.gov.au/media/naval-group-settlement).

**The sums.** Goods for one boat, from `python -m phobos_modkit bills tree --work PhobosSubmarines_HerFrame`: 10,280 steel, 940 plasteel, 315
components, 240 wood and 200 chemfuel, at the game's base values (1.9, 9, 32, 1.2 and 2.3) about 38,800 silver. Work: 293 person-days of 30,000
work each, at the game's 0.0036 silver for a unit of work, about 31,600. Her parts alone, at twice their worth: about 98,000.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (30 Dec 2026):** **All four slices that have their go are built**: `sub-so-s1`, buying the boat a faction has, `sub-so-s2`, a new one built to order, `sub-so-s3`, their crew brings her to a mooring of yours, and `sub-so-s4`, who notices (D'thorga Submarines 0.42.0 to 0.46.0, D'thorga Framework 0.983.0, 0.984.0, 0.996.0 and 0.997.0, D'thorga Signals and Society 0.597.0 and 0.607.0; [what the first built](#what-sub-so-s1-built-and-where-it-differs), [the second](#what-sub-so-s2-built-and-where-it-differs), [the third](#what-sub-so-s3-built-and-where-it-differs), [the fourth](#what-sub-so-s4-built-and-where-it-differs)). `sub-so-s5` is a sketch. No card waits. **The six cards from the builds are answered** ([the answers](#the-six-cards-from-the-builds)): five are built, and the sixth, a wreck to raise (SO30), waits for `sub-ls-s4`. Designed on the owner's word of 29 Dec 2026 ("yes, write up
the shipyard order design with question cards"). **The owner gave the go for its first four slices that evening** [O], by card: "Go for s1 to s2 but as a new session. Then s3 to s4
can continue as new sessions thusly from there." So `sub-so-s1` and `sub-so-s2` are for one new session, and `sub-so-s3` and `sub-so-s4` for new
sessions after it (that all four have their go is the agent's reading [A]). **The owner answered all eight cards the same day** ([the cards](#the-cards)): seven as the agent leaned, and **a new
boat in 60 days, not 120**, so the stage days, the days the payments fall on and a shipyard's saving were worked out again. It is Part M of
[the strategic submarine](strategic-submarine.md), rows SO1 to SO30; its slices are `sub-so-s1` to `sub-so-s5` in `config/designs/sub.json`.
