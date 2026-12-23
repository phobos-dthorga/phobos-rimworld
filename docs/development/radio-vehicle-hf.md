# HF in vehicles: three sets, four antennas and their bays (30 Nov 2026)

**Status (30 Nov 2026):** slice 1 built in Radio Framework 0.90.0, D'thorga Framework 0.392.0 and D'thorga Vehicles 0.136.0: the
bays, the three sets, the four antennas, a convoy's way home by HF (voice, Morse, digital), calls passed on from the dual-band radio,
and engine noise (rows 867 to 871). **Slice 2 built in Radio Framework 0.92.0**: calls to other factions from a convoy, and other
factions' doctors by HF (rows 872 and 873). **The rest built in Radio Framework 0.95.0** (the owner, 30 Nov 2026: "Let's build all
the things you have stated that hasn't been done yet"): digital requests and the supply drop from the road, and an aircraft's HF in
flight (rows 878 and 879); eight icons are queued for a local run. **None of it is tested in game.**
The owner asked for it on 30 Nov 2026 ("Let's create some HF Transceiver upgrades for vehicles") and chose its shape by four cards.

## Read this first

- **A set alone does nothing: it needs an antenna.** The set goes in the vehicle's HF radio bay, the antenna on its HF antenna mount.
- **The antenna is the limit, as on a real mobile station.** Every set sends the same 100 W; the three antennas differ by up to
  13 dB on 80 m.
- **The convoy's ordinary radio is tried first.** HF is asked only when VHF, through any relay, finds no way home.
- **HF goes straight home, never through a relay**: the relays are VHF and UHF repeaters
  ([radio advice and relays](radio-advice-and-relays.md#relays)).
- **Everything builds on [HF, the radio's Phase 2](radio-hf.md)** and [the HF station's upgrades](archive/radio-hf-upgrades.md): the same
  bands, tables, ground wave, Morse and digital modes, and the one link budget.
- **Cost** (the owner, 30 Nov 2026): "they are expensive, especially the smaller and more featurefull that they get". The figures are
  the agent's, and **the owner kept them in raw materials** (the Decisions page, 30 Nov 2026; [below](#the-owners-decision-on-cost-30-nov-2026)).
- Marks: **[O]** the owner's, **[A]** the agent's, for the owner to revise. Every figure is **authored** unless its line names a source.

## The owner's cards (30 Nov 2026)

Each card as put; the chosen option first and marked.

| # | Card | Chosen | Not chosen |
| --- | --- | --- | --- |
| 1 | Which HF transceivers should vehicles be able to fit? All 80 m to 10 m, SSB voice, dearer as they get smaller and do more | **Three sets** (the agent's lean). Rack set: big and heavy (about 25 kg), 100 W, voice only, cheapest. Mobile set: dashboard size (about 5 kg), 100 W, built-in tuner and Morse key socket, dear. Compact all-mode set: tiny (about 2 kg), 100 W, tuner, Morse, selective call (ALE), noise blanker, and digital once the stations' digital slice is built; dearest, needs advanced components | **Four sets, with a low-power one**: the three, plus a 20 W set below the rack set (the manpack's insides bolted in): cheap, weak, sips the battery. **Two sets**: only the rack set and the compact all-mode set. **One set with add-on modules**: one 100 W set, and its features (tuner, key, ALE, blanker, digital) each a separate small fitting in bays of their own, as the Morse key is |
| 2 | Where does a vehicle's HF set go, and which vehicles take one? | **New HF bay, everything**: every land vehicle and boat gains an HF radio bay beside the voice radio bay, and aircraft and helicopters too, with the aircraft's aerial counted as a poor short wire | **New HF bay, land and boats** (the agent's lean): aircraft wait for a record of their own (real aircraft HF needs special antennas). **New HF bay, land only**: boats and aircraft keep what they have. **Share the voice radio bay**: no new bay; a vehicle carries either the dual-band radio or an HF set, never both |
| 3 | How should a vehicle's HF antenna work? | **Its own bay, three antennas** (the agent's lean): a plain whip (cheap, poor, worst on 80 m); a motorised tuned whip (dear, clearly better on every band); and a long wire on a pole that only works while the vehicle is parked or the convoy halted (cheap, the best of the three). An HF set with no antenna fitted does nothing, and its line says so | **Two antennas, no halt wire**: the whip and the motorised whip only; nothing changes between moving and halted. **The whip comes with the set**: no antenna bay; every set includes a whip with one authored figure, as the manpack |
| 4 | Should a vehicle's HF set also pass calls on from its dual-band radio? | **Yes, and to other factions**: a call from a hand-held goes home by HF when VHF cannot reach, the HF set is the convoy's own way home on the world map, and it also works far settlements from the road: logbook contacts and faction calls from a convoy, as the home HF station does | **Yes, hand-held to HF home** (the agent's lean): the first two, without the far settlements. **Convoy's own way home only**: hand-helds are passed on by VHF only, as today |

### The owner's decision on cost (30 Nov 2026)

Put on the Decisions page as `vehicle-hf-transceiver-part`: the three sets are priced in raw materials (about 370, 600 and 1,400
silver's worth); should they be built from a part of their own, made at a bench?

| Chosen | Not chosen |
| --- | --- |
| **Keep raw materials, as built** (the agent's lean): steel, plasteel, gold, components and (the compact set) advanced components; nothing new to make or draw | **A transceiver board part**: a new item made at a bench (one paid picture), one in the rack set, two in the mobile, three in the compact; a colony could make, stock and trade them, and the HF station and manpack could use it too. **Keep raw materials, but dearer**: the same recipes at about one and a half times the price |

## The pieces

### The bays [O]

- **An HF radio bay** (inside, the voice radio bay's health and hit weights) **and an HF antenna mount** (outside, the lamp bracket's)
  on every powered vehicle: the land bases, the electric loadout, boats, aircraft, the Busbar generator set and the Trains of the Rim
  locomotive. **On aircraft the mount is an HF aerial mount**, a role of its own, so a whip is never offered on an aircraft nor a
  wire aerial on a truck. Not on trailers (unpowered) or submarines (the owner's back burner).
- **Appended last**, after every other part, so a saved vehicle keeps its parts where they were.
- They are [the vehicle standard](vehicle-standard.md)'s line VS17.

### The three sets [O]

Every set: 100 W, single-sideband voice, 80 m to 10 m (the common rating of mobile HF sets, approximate).

| | HF rack set | HF mobile set | HF compact all-mode set |
| --- | --- | --- | --- |
| Weight (cargo room) | 25 kg | 5 kg | 2 kg |
| Tuner inside | No | Yes | Yes |
| Morse key | Only with the vehicle's Morse key fitting | Its own | Its own |
| Digital (modem and clock) | No | No | Yes |
| Noise blanker | No | No | Yes, the whole of the engine's 6 dB |
| Automatic linking (ALE) | No: someone must work it | No | Yes: it works with nobody aboard |
| Draw at 12 V | 4 A | 3 A | 2.5 A |
| Cost [A] | 60 steel, 8 components | 30 steel, 10 plasteel, 14 components | 20 plasteel, 8 gold, 10 components, 4 advanced components |
| About, in silver [A] | 370 | 600 | 1,400 |
| Work, Construction skill [A] | 3,000, skill 5 | 5,000, skill 7 | 8,000, skill 9 |
| Research [A] | HF radio | HF radio | Software radio |

- **What ALE is here** [A]: a link between tiles already picks the best band both ends share, which is what real ALE's band choice
  does ([the HF station's record](archive/radio-hf-upgrades.md#read-this-first) says the same). On a vehicle it is **the set answering by
  itself**: every other set needs a person of the colony aboard who can talk.
- **Digital** uses the mode and the home stations' rules of the HF station's slice D: a home station with the digital interface.

### The four antennas [O]

| | HF whip | Motorised HF whip | HF halt wire | HF wire aerial (aircraft) |
| --- | --- | --- | --- | --- |
| Gain on 80, 40, 20, 15, 10 m (dBi) | −18, −11, −6, −4, −2 | −12, −7, −3, −2, −1 | −5, −3, −3, −3, −3 | −16, −10, −6, −5, −4 |
| Up while moving | Yes | Yes | **No** | Yes |
| Lies | Upright: its ground wave carries | Upright | Flat: the sky carries it | Flat |
| Behind a set with no tuner | 3 dB worse | Nothing (it tunes itself) | 10 dB worse | 3 dB worse |
| Height | 3 m | 4 m | 6 m | 2 m |
| Weight | 3 kg | 8 kg | 6 kg | 3 kg |
| Cost [A] | 15 steel, 1 component | 25 steel, 5 plasteel, 6 components | 20 steel, 10 cloth, 1 component | 10 steel, 2 components |

- **The gains are authored and approximate.** A short whip is a few hundredths of a wavelength on 80 m, and mobile whips there are
  commonly put at a few per cent efficient (**unverified**: no source read). The manpack's whip stays at its flat −8 dBi.
- **The tuner's loss is a stand-in** [A] for the SWR sums the HF station's slice E designs; when that is built, a vehicle's antenna
  can take the same rule. **Done in slice 24 of the 6 Dec 2026 round** (FDP4, Radio Framework 0.242.0): each antenna has an SWR on each
  band [authored] and loses, band by band, what the home station's `TunerRule` says, through the set's tuner (10:1 [A]) where it has
  one. The table's "Behind a set with no tuner" row is now an average: see [FDP4 as built](vehicle-fittings-depth.md#fdp4-as-built-slice-24-6-dec-2026).

### The convoy's way home [O]

1. The convoy's VHF radio, through any relay, as before. Found: nothing here is asked.
2. **HF voice**, from the vehicle whose set and antenna send the most, straight to each home station's antennas.
3. **Morse on HF**, where the set is keyed and a home station has a key.
4. The convoy's VHF Morse and the manpack's digital, as before; and **digital on HF**, where the set has a modem and a home station
   can send digital.

A convoy with an HF set and no other radio now has its radio button, and its line says the one thing the set waits for: an antenna,
a halt (the wire), someone able to talk, or power.

### Calls passed on [O]

A hand-held on a camp, site or ambush map already talks to a vehicle's dual-band radio there
([the cross-band last hop](radio-advice-and-relays.md#as-built-radio-0250-27-nov-2026-the-cross-band-last-hop)). Where that radio's
VHF finds no way home, **the same vehicle's HF set passes the call on by voice**. With no automatic linking, **someone able to talk
must be in the vehicle** to pass it on by hand; the compact set does it alone.

### Engine noise [A]

A moving vehicle's engine and ignition cost its HF receiver **6 dB** (authored; real mobile HF stations fight ignition noise). The
compact set's noise blanker takes all of it away. It is what gives that blanker something to do: between tiles a link has no colony
noise for a blanker to cut. Written as 6 dB more signal needed at that end, where a real receiver would see a higher noise floor:
the margin is the same.

## The four questions

- **Lets:** a convoy, a camp or an aircraft on the ground stay in touch with home far beyond VHF and its relays; advice by radio and
  the in-touch mood reach that far.
- **Stops:** nothing that worked before. A halt wire stops working on the move; a set with nobody to work it is silent.
- **Changes:** the antenna is chosen for the trip (ground wave near home, the sky for far); halting becomes a radio decision; a
  colonist may be left in the truck to pass calls on; the home HF station and its bands matter to every expedition.
- **Outside notices:** the people in the convoy and at the camp (mood, advice), the home station's link sheet and the world map's
  line home. Other factions (slice 2): their settlements answer a convoy's call, their goodwill moves with a check-in, their
  traders and soldiers set out for the colony, and their doctors advise the convoy's carers.

**Risk: none.** Nothing of the player's is put at risk; no setting.

## Cost

- **Nothing runs on its own.** A convoy's HF is asked only where its reach home is (at most once a tenth of a game hour a convoy)
  and **only after VHF found no way**: a look over its vehicles' fittings, then one link budget for each home station's antenna,
  five HF bands each. A dual-band vehicle whose VHF finds no way asks the same once a tenth of a game hour.
- **Engine noise** is one registered function asked once an end each time a link between tiles is weighed; for an end that is not a
  vehicle's HF set it is two comparisons.
- **The inspect line** reads the fittings only while the vehicle is selected.
- **Measured, before:** the owner's recording of 30 Nov 2026, 00:37 (60 s, two maps, 387 mods, 35 ticks a second): the whole Radio
  Framework caused **813 ms of the main thread, 1.4%**, 368 ms of it while ticking; its largest parts were the net's recompute (359
  ms) and the coverage picture (223 ms). **It was taken before 0.90.0 was built, so none of this record's code is in it**: it is the
  figure to compare against. A second recording with a convoy carrying a set, out of VHF reach of home, is what measures HF in
  vehicles.

## Other factions' vehicles

- **In a raid on us, or parked at a base we attack:** an HF set does nothing for another faction: reach home is the player's only.
  None of the other factions' fit sets carries one.
- **Captured:** it keeps whatever is fitted, and the set works for us at once.
- Several on a map cost nothing: nothing ticks.

## Slice 2, as built: far towns from the road [O]

The owner's card 4 also chose **logbook contacts and faction calls from a convoy**; the owner asked for it next by card on 30 Nov
2026 ("Far towns from the road", against the seven icons first, both together, or a pause for a look in game).

- **The button:** a convoy with any radio that works has **Call a faction**. Pressed, it lists one settlement a faction that the
  convoy's ends reach by voice: its VHF radio through any relay, then its vehicles' HF set. **It works for a convoy with only a
  VHF radio too** [A]: the call is the radio's, not HF's.
- **Who calls** [A]: the person in the convoy, able to talk, with the highest Social skill. The button says why when nobody can.
- **What the call does:** the colony's own call dialog. A **check-in** is the convoy's; **a trader or help goes to the colony
  nearest the convoy** [A] (with no colony, neither is offered); the call goes in the logbook, and a first call earns its **QSL
  card, its distance and call sign taken from the convoy's tile**.
- **Other factions' doctors:** a carer in a convoy, or at a camp beside a dual-band vehicle, searches from every end they have: the
  VHF end first, then the HF set. A convoy with only an HF set now has an end to search from at all.
- **Four questions.** Lets: diplomacy, trade and help asked for from an expedition. Stops: nothing. Changes: an expedition need not
  come home, or carry a relay chain, to keep a far faction friendly or to send a trader home. Outside notices: the factions
  themselves (goodwill, caravans setting out), the logbook and the QSL album.
- **Risk: none** beyond the call's own (a misheard request on a marginal line, as from the desk). No setting.
- **Cost:** nothing runs on its own. The button costs a look over the convoy's people while it is selected. Pressing it runs one
  relay chain search a faction and an end, each answer kept for the rules' `factionReachKeepTicks` (2,500), as the doctors' is.
- **Digital from the road, as built (0.95.0):** the convoy's search asks for digital too, so a town no voice reaches is reached
  directly by weak-signal digital where a set in the convoy has a modem (the compact set); the call then offers requests and a
  check-in only, as from a station. Whether an end sends digital and keeps time is now asked of the end
  (`RadioDigital.RegisterEnds`), so the set answers for itself and the vehicle's VHF radio is never taken for a modem. **A fault this
  found:** the compact set's clock was not counted on its digital link home (3 dB lost); fixed.
- **The supply drop from the road, as built (0.95.0):** offered on a convoy's call, landing at the colony nearest the convoy, as a
  trader or help does.
- **Not built:** other factions' convoys carrying HF.

## In flight, as built (Radio 0.95.0) [O]

**Since Radio 0.139.0 the HF set is one of an aircraft's radios in flight**, with advice and calls to other factions from the air
([every radio counts](radio-everywhere.md#rv2-aircraft-in-flight)). This section stands as it was first built.

Card 2 chose HF bays on aircraft; the owner asked for the flight itself on 30 Nov 2026.

- **What happens:** a player's aircraft in flight that carries a set works it **once a tenth of a game hour**: from the tile under
  it, through its wire aerial, to each home station, by voice, then Morse, then digital, as a convoy does. A set that does not link by
  itself needs someone aboard able to talk.
- **What shows it:** the flight's inspect text on the world map (in touch and the band, or the one thing it waits for), and **the
  in-touch mood for everyone aboard**.
- **Height:** the aircraft's end is lifted to its cruising height, but HF's ground wave and sky wave here read the antenna's own
  height, so flying high gains little: honest for HF, and unlike the flying VHF relay
  ([radio advice and relays](radio-advice-and-relays.md#relays)), which HF never passes through.
- **Engine noise** applies in the air as on the road (6 dB, the compact set's blanker removes it).
- **Four questions.** Lets: an aircrew on a long leg stay in touch. Stops: nothing. Changes: a transport's HF fit is worth its
  weight on legs beyond VHF. Outside notices: the people aboard, by mood; nothing else (a choice: no advice or faction calls from
  the air).
- **Risk: none. Cost:** a modulo each tick for every flight; for an aircraft with a set, one link budget for each home station's
  antenna each tenth of a game hour. The mood reads the kept answer.
- **Not seen yet:** that the flight's inspect text shows the line (it rests on the game's own world objects listing their comps'
  lines).

## What a next game would need

Nothing here is game-free: it is RimWorld's vehicles and this radio's link budget.

## Agent defaults, for the owner to revise

- Every weight, draw, work, skill and research gate in the tables above. The sets' costs are the agent's figures, kept by the owner's decision.
- Every antenna gain, the tuner losses (3 and 10 dB) and the engine's 6 dB.
- VHF first, HF only when VHF finds none (cheapest, and it leaves every existing convoy as it was).
- ALE as "works with nobody aboard".
- Slice 2: the best talker calls; requests go to the nearest colony; the button on any convoy with a radio.
- The sets borrow the dual-band radio's icon and the antennas the repeater kit's until their icons are drawn: eight are queued for a
  local run (`assets/phobos-radio/requests/night-19-vehicle-hf-icons.json`), the eighth the convoy's call button.

## Sources

- [HF, the radio's Phase 2](radio-hf.md#sources) and [the HF station's upgrades](archive/radio-hf-upgrades.md#sources): VOACAP, LFMF, the
  FT8 paper, the band plan.
- Named, not read: MIL-STD-188-141 (ALE). No source was read for mobile whip efficiency; those figures are authored.

**Linked from [mail and data from anywhere](remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X31: a vehicle's HF set as a way home for its crew's devices.
