# The fleet on the air: ideas after trading by radio (1 Dec 2026)

**Status (4 Dec 2026):** idea 1, position beacons, is built in Radio 0.189.0 ([as built](radio-mail.md#slice-3-as-built)). The rest are ideas only. The owner picked four to keep for design later ("Just document these for now but OMG DO
I LOVE THEM"); each is designed with question cards before anything is built, the radio's rules first (its cost stated, performance first).

Written after [trading by radio](autonomous-vehicles.md#step-11-trading-by-radio-designed-1-dec-2026) (Framework 0.400.0, Radio 0.136.0),
when the owner asked what could come next, "even if it's brand new territory". Every idea offered is kept below, the owner's four first.

## The owner's four (1 Dec 2026)

### 1. Position beacons, as APRS does [O: picked; the agent's first recommendation]

**The real thing**: amateur radio's Automatic Packet Reporting System (APRS), Bob Bruninga's (WB4APR) design: stations and vehicles send
short position packets on a shared VHF frequency, and digipeaters (relays) pass them on, so a vehicle is "last heard" on a map.

**The idea**: our trucks and aircraft with a radio send a beacon now and then; relays carry it home through the one link budget; the
world map shows each one's last-heard spot and how long ago ("last heard 3 h ago, 12 km north of Hollow Creek"). Out of reach is no
longer out of mind, and a lost vehicle leaves a trail to follow.

**Built on 4 Dec 2026** in Radio 0.189.0, as ML15 of [radio mail](radio-mail.md#slice-3-as-built), which adds the message an overdue vehicle's silence becomes.

**Leans on**: relays and repeaters ([radio advice and relays](../radio/radio-advice-and-relays.md#relays)); convoy reach home
(`ConvoyReachSource`); a new ledger kind for beacons (channels are capacity, never physics).

**Its cost, first thoughts**: one reach a vehicle per beacon interval, no more often than the convoy reach is kept now; a beacon is an
event, nothing ticks between. The trail drawn only for a selected vehicle.

### 2. Eavesdropping on trade calls [O: picked]

**The idea**: trade talk in plain voice can be overheard. Bandits who hear "truck leaving Hollow Creek with 2,000 silver" may wait on the
road home. Protection: an encryption or scrambler kit on stations and vehicles, plain-voice code words, or keeping quiet about money.

**Leans on**: Phase 3, open since 27 Nov 2026 (links, security, electronic warfare; [its record](../signals-and-defence/electronic-warfare.md)); the road
channel (RN27) as who might be listening; supply runs' road events.

**Risk**: a loaded truck can be lost on the road: moderate or higher, so **its own setting**, graded in its design (the shared rule).

### 3. Step 10: crewless convoys [O: picked]

Already designed with the owner's cards: [step 10](autonomous-vehicles.md#step-10-crewless-trucks-in-a-caravan-designed-1-dec-2026-not-built).
Up to four crewless trucks follow one crewed leader by radio. New since trading by radio: the leader's colonist can trade at a town in
person, so a convoy trades without the duty list.

### 4. Route advice from the trade net [O: picked]

**The idea**: the towns' daily trade net (RN26, `RadioTradeNet`: who has plenty of what, who is short) feeds the supply-run planner: "Hollow
Creek is short of steel; Ashford has plenty of herbal medicine." Trading by radio becomes an economy to plan around. A record of each town's
prices from trades made could join it.

**Leans on**: `RadioTradeNet` (heard once a day, nothing saved), the supply run's stops menu.

## Offered, not picked (kept for later)

5. **Standing trade orders**: a sell list and a buy list per town stop, traded on their own if the letter is not opened in time (an option
   on the 1 Dec card "How the trade happens", passed over then).
6. **A dispatcher's console**: one colonist runs the fleet from a desk, rerouting runs mid-road, sending the nearest truck to a stranded
   one, working a medevac; the duty list grown into a job.
7. **Other factions' radio trucks visiting**: a town's trade caravan arrives as crewless trucks, announced on the road channel ("three trucks
   inbound"); the vehicle rule on other factions' vehicles, turned round.
8. **Colonists riding in vehicles on the radio** (OG11, left from [calls on the go](radio-on-the-go.md)): drivers take calls, trade and chat
   on the move; needs a way to tell the radio who rides in each vehicle.
9. **A truck that calls a mayday while it is looted**: the robbery in the logbook, and a raid of revenge to plan; pairs with idea 2.

## Who chose what

- **[O]** the owner's picks of 1 Dec 2026: ideas 1 to 4, documented now, designed later.
- **[A]** the agent's: the ideas themselves, their order, and the first thoughts on cost; all for the owner to revise in each design.

**Linked from [signals intelligence](../signals-and-defence/signals-intelligence.md)** (29 Dec 2026, design only): idea 2 (eavesdropping on trade calls) is designed as SI47 and held by slice `si-s11`; idea 4 (route advice from the trade net) is part of the economic ear, SI40, in slice `si-s15`. Both stay the owner's picks of 1 Dec 2026, and nothing of either is built.
