# The F-35B's weapons and stores (23 Dec 2026)

**Status (30 Dec 2026):** the kit is built for any aircraft; her own weapons are not. **Built:** stations, arming by many hands,
the load screen, gun pods, dropping stores, and drawing what hangs outside. **Not built:** her first weapons (`f35-s3.4`), written
and waiting, and the nuclear bomb (`f35-s14`). **Waits on:** seven paid pictures (`f35-s10.2`), and the owner's go for the bomb.

Marks as in the hub: **[O]** owner, **[A]** agent's proposal, **[P]** maker's or government's page, **[S]** named source, **[C]** general
knowledge, **[code]** read in code. **Unverified** means not read on its own page.

## Read this first

- **We have no stores today** [code]. No station, pylon or hardpoint exists in our code or Defs beyond a body-part role; no aircraft of ours
  carries a bomb, a rocket or a missile; our only rearm job tops up flare cartridges. All of this part is new, and is built once, for every
  aircraft.
- **A store is a thing a person carries to the jet**, never a magazine filled from nowhere. What is on her is what was loaded.
- **What she carries decides four things at once**: her weight, how she takes off and lands, how far she reaches, and how she is seen.
- **How each weapon is flown is not in this record.** Guns, rockets, plain bombs, incendiaries, cluster bombs and guided weapons each have
  their own kind of run, in [attack runs](../archive/aircraft-attack-runs.md), after potemkinvillager's example (the owner, 23 Dec 2026).
- **Combat Extended first**: with it, each store is a real round with its own damage, fragments and penetration. Without it, the game's own
  explosions and bullets, at figures that say so.

## The real jet's stations

Through web search summaries, 23 Dec 2026; check each page before it is shown to players.

| Figure | Value | Source |
| --- | --- | --- |
| Stations | Four inside (two in each bay: one on the door for an air-to-air missile, one in the roof for a heavier store), six under the wings, and the centreline for the gun pod | [Army Recognition](https://www.armyrecognition.com/military-products/air/fighter/f-35b-stovl-lightning-ii) [S]; the count of eleven is ours [I] |
| The B's bay | Shorter than the A's and C's: the largest bomb inside is the 1,000 lb class (GBU-32) | the same [S] |
| The gun | None inside. A GAU-22/A, 25 mm, four barrels, in a pod on the centreline with about 220 rounds | [Military.com](https://www.military.com/defensetech/2012/06/22/pic-of-the-day-f-35b-shows-off-its-gun-pod) [S] |
| Weight inside | about 2,590 kg (5,700 lb) as the all-inside load in one account | [19FortyFive](https://www.19fortyfive.com/2021/11/the-f-35-can-go-into-beast-mode-carrying-22000-pounds-of-bombs/), **unverified**, and likely the A's |
| Weight in all | 6,800 kg (15,000 lb) for the B | Lockheed Martin's [product card](https://www.f35.com/content/dam/lockheed-martin/aero/f35/documents/F-35B%20Product%20Card.pdf) [P] |
| Loaded outside | Plain to radar, and with less reach | [Military.com](https://military.com/dodbuzz/2019/02/12/f-35bs-conduct-strikes-beast-mode-first-time-pacific-region.html) [S] |
| Wing stations' limits | Inner about 2,270 kg, middle about 1,130 kg, outer about 135 kg (a short-range missile's rail) | **unverified**; authored until read [A] |

## The four questions

| Question | Answer |
| --- | --- |
| **What does it let the player do?** | Choose a flight's weapons one by one, and see before leaving what each choice costs in weight, reach and being seen |
| **What does it stop?** | Unlimited weapons; arming in a moment; landing vertically with everything still aboard |
| **What does it change?** | A strike starts at the bench and the stand, hours before the take-off. Stores become goods to make, buy, haul and guard |
| **Who outside notices?** | Haulers and benches; traders; radars (outside stores); the town struck; a raider who reaches the bomb store |

## Stations and stores

- **JW1. Stations are data** [A]. A loadout lists its stations: a key, where it is (inside a named bay, under a wing, centreline), the most
  it holds in kilograms, which classes of store fit, and where its picture sits. In Defs, on `PhobosVehicleLoadoutDef`, for any aircraft.
- **JW2. A store is an item with a store extension** [A]: its kilograms, its class (gun pod, bomb, guided bomb, incendiary, cluster bomb,
  rocket pod, air-to-air missile, anti-radiation missile, pod), which kind of run flies it, its round under Combat Extended and its fallback
  without, how much radar cross-section it adds when carried outside, and its picture on a station.
- **JW3. Pylons are stores too** [A]. A wing station is bare until a pylon is fitted, and a pylon adds weight and radar cross-section even when empty,
  as the real ones do [C]. So "clean" is something a crew makes with their hands, and a jet left with its pylons on is not stealthy.
- **JW4. The bays** [A]. Each bay has a door. A store inside adds nothing to how she is seen while the door is shut. To release it the door
  opens for a few seconds, and for those seconds she is plain ([signature and sensors](vehicle-f35b-signature-sensors.md), JS3). Doors are
  parts: a jammed door is a store she cannot use, or a door that will not shut.
- **JW5. Weight is honest** [A]. Each store's kilograms count in her weight the moment it is on, through the loadout's held-mass list
  [code: `HeldMass`], and stop counting the moment it leaves (hub row JT8).
- **JW6. One name each** [A]: real names, as the aircraft's (the owner's rule of 18 Nov 2026), with a plain second line saying what it is:
  "GBU-32: 450 kg bomb, satellite-guided".

## Loading

- **JW7. The load plan** [A]. On the load screen the player says what each station should hold. That is a plan, not a spawn: the stores must
  exist in a stockpile.
- **JW8. Many hands** [A]. Arming is a work task several people share, on the top-up kit's pattern, which already counts what each hauler
  carries against the rest and reserves only its own stack [code: `TopUps`]. Each station is its own place to stand, so two people can arm two
  stations at once; one heavy bomb wants two carriers or a trolley (JW9). Under the "Rearm and refuel" work type.
- **JW9. A weapons trolley** [A; **not built**: the owner chose one person, slower, 28 Dec 2026, card `f35-heavy-store-hands`]: a small hand cart fitting from the stores, so one person can bring a heavy store. Without it, a store over
  one person's carrying weight needs two people (the game's hauling limit, not a new rule).
- **JW10. Unloading** is the same task backwards: a store taken off goes to a stockpile, unharmed.
- **JW11. Saved loads** [A]: a load can be named and chosen again ("two bombs inside, clean"), as outfits are. The names are the player's.
- **JW12. She says what she waits for** [A]: her inspect line names the one thing missing ("waits for 1 GBU-32, none in stock").

## In the air

- **JW13. Releasing** [A]: by the run that flies the store ([attack runs](../archive/aircraft-attack-runs.md)). A store released is gone from its
  station, its picture and her weight in the same tick.
- **JW14. Dropping stores** [A]: an order to shed outside stores (and pylons, by choice) to get light or small in a hurry. Dropped stores are
  lost; a dropped bomb falls unarmed and does a falling thing's harm, no more. Shown greyed with its reason when there is nothing to drop.
- **JW15. Come home dry** reads stations as it reads turrets (aircraft orders, AO3), by a mark on the store Def that says whether it counts
  as a weapon.
- **JW16. Hits on a store** [A]: a store is part of the aircraft for damage: a hit on a loaded wing station may set off what hangs there,
  through the existing cook-off service where Combat Extended's ammunition system is on [code: `CookOff`], behind its existing setting.

## The first weapons

Proposals [A], real names, real weights where read. Guidance needs are in [signature and sensors](vehicle-f35b-signature-sensors.md), JS13.

| Store | Class | Real weight | Where | Batch |
| --- | --- | --- | --- | --- |
| GAU-22/A gun pod, 25 mm, 220 rounds | Gun pod | about 330 kg loaded, **unverified** | Centreline | First |
| GBU-12 Paveway II | Guided bomb, laser | about 230 kg [C] | Inside or wing | First |
| GBU-32 JDAM | Guided bomb, satellite | about 460 kg [C] | Inside or wing | First |
| Mk 82 | Bomb, unguided | about 230 kg [C] | Wing | First |
| GBU-31 JDAM | Guided bomb, satellite, 2,000 lb class | about 925 kg [C], **unverified** | Inner and middle wing stations; too big for her bays | First [O, card `f35-heavy-bomb`, 23 Dec 2026, as the agent leaned] |
| Mk 77 | Incendiary | about 230 kg [C] | Not on her | The kit's kind only, until another aircraft carries it |
| CBU-87 | Cluster bomb | about 430 kg [C] | Not on her: the real F-35 is not known to carry it, **unverified** | The same |
| LAU-131 rocket pod, 70 mm | Rocket pod | about 280 kg loaded [C] | Not on her: not a real F-35B load, **unverified** | The same |
| AIM-120 AMRAAM | Air-to-air missile, radar | about 160 kg [C] | Inside or wing | With air to air |
| AIM-9X Sidewinder | Air-to-air missile, heat | about 85 kg [C] | Outer wing rail | With air to air |
| AGM-88G | Anti-radiation missile | about 470 kg [C] | Wing on the B | Later, with RD18 of [radar and air defence](../signals-and-defence/radar-and-air-defence.md) |
| B61-12 | Nuclear bomb | about 375 kg [C], **unverified** | Under a wing only [O] (JW24) | Its own slice, `f35-s14` (JW23) |
| GBU-53/B StormBreaker | Small guided bomb | about 93 kg [C] | Inside, four to a station | Later |

**The AC-130U's own two** are planned in [her record](vehicle-ac130u.md#growing-the-ghostriders-fits-slice-gs-s6) (30 Dec 2026, GS24, GS25 and GS37 to GS40): the GBU-39 small bomb and the Griffin missile, let go from her circle or
on a run, and a station that somebody aboard reloads in flight. They use this kit and none of the weapons above.

- **JW17. Real loads on her; every kind in the kit** [O, card `f35-first-stores`, 23 Dec 2026]. She carries only what the real F-35B does, by class:
  the gun pod, laser and satellite bombs, plain bombs, and later her missiles. Her stations do not list the classes for rockets, incendiaries
  or cluster bombs, so the load screen never offers them for her. The kit has all of them, and another aircraft carries what she does not
  ([attack runs](../archive/aircraft-attack-runs.md), AR46): the Osprey rockets, the C-27J incendiaries and cluster bombs [O, card `ar-other-carriers`].
- **JW18. A nuclear bomb** is designed [O, card `f35-nuclear`, 23 Dec 2026: "Yes, design it", "With launch control's permissions"; the agent had
  leaned no]: [below](#a-nuclear-bomb).
- **JW19. Against ships and boats**: later [O, card `f35-antiship`, 23 Dec 2026: "Later, with other factions' boats"]. Their boats lie moored in
  their towns' water already, but none sails yet: the weapon and its run are designed once piece `sub-s11.3`, their boats at sea, is built
  ([other factions' boats](../boats-and-submarines/strategic-submarine-other-boats.md)), with [finding and depth](../archive/submarine-finding-and-depth.md). It is held in sketch
  `f35-s12`.

## A nuclear bomb

The owner's answer of 23 Dec 2026. **Not true of the real B** [C, **unverified**]: some F-35As are cleared for the B61-12, the B is not. The guide's
page says so. Every row is the agent's proposal for the owner to revise. Our nuclear missile and its strike are built already
[code: `PhobosRadio_NuclearMissile`, `PhobosNuclearBlast`], and this adds a second way to deliver the same thing, never a second model of it.

| Question | Answer |
| --- | --- |
| **What does it let the player do?** | Carry one warhead to a place by hand, change their mind on the way, and bring it home: a missile cannot be called back |
| **What does it stop?** | A nuclear strike without a crew at risk: she must fly there, be over the place, and get clear |
| **What does it change?** | Losing her with it aboard is a different loss. The burst sets the run: how high, how fast, which way out |
| **Who outside notices?** | The faction struck and its allies (war, as any strike of ours); radios and radars under the pulse; those downwind; the gazette |

- **JW23. The thing** [A]: the B61-12, a store of its own class, one to a flight. Made at the fabrication bench after the nuclear warhead's
  research [code: `PhobosRadio_NuclearWarhead`] and hers, from the missile's warhead share of materials (uranium, spacer components). Its trade row
  says nobody sells it. That research is D'thorga Signals and Society's, so without that mod she has no nuclear bomb.
- **JW24. Under a wing only** [O, card `f35-nuclear-place`, 23 Dec 2026, as the agent leaned]. The B's bays are shorter than the A's, and the real
  bomb is about 3.6 m long [C, **unverified**]. She is plain to every radar all the way there, and the load screen says so with its distance.
- **JW25. Permission** [O: launch control's; how, A]. It is loaded by the player's order and cannot be released without two keys, turned as a strike
  silo's are: two people awake, calm and willing to do violence. They are turned at home or by radio, as the player chooses (JW29). **The question whether
  this strike starts a war is asked before she leaves**, by the check a missile's order already makes [code: `MissileOrders.WouldStartWar`]. No
  timer releases it: a pilot over the target does, on the player's run.
- **JW29. At home, or by radio** [O, card `f35-nuclear-keys`, 23 Dec 2026: "We could do either at home or by radio, with inherent risks for each that
  we could later design with more in-depth systems ^ ^ Maybe something to do with mental breaks even, I'm not sure."; the agent had leaned to at
  home only]. The player chooses for each flight, at the load screen, with both risks written beside the choice. The table is the agent's [A]:

  | | At home, before she leaves | By radio, over the target |
  | --- | --- | --- |
  | **Who turns them** | Two people at her stand | Two people at a radio at home, when she calls |
  | **What it frees her from** | Needs nobody and no radio once she is away | The bomb stays locked until the last moment, so changing our minds needs only silence |
  | **The risk** | One person then holds it alone. What they do rests on the pilot | No contact, or no two fit people at home when she calls, and there is no release: she circles on her fuel, or brings it home |
  | **Calling it off** | An order by radio, if she can be reached; the pilot obeys it while in no mental break | Nothing to call off until both keys are turned |
  | **Who may learn of it** | Nobody | Both ends transmit: anyone in reach on that band may hear that they did, and from where |

  Radio contact is our radio model's own answer for her set and the home station, never a chance rolled. A choice made at home cannot be changed to
  radio in the air [A]. "Two keys to launch a strike" switched off still asks for one key, as a planned strike does [code: `TwoKeys.NeededPlanned`].
- **JW30. The people behind the keys** [O: the idea, in the same answer, "I'm not sure"; the rest A], later, in sketch `f35-s16`. What the first build
  leaves simple: a pilot who may refuse, or break with a live bomb aboard; a key turner whose state fails between the two keys; an order that is
  heard, jammed or doubted. **Read from the person's real mood, traits and break risk, and shown before the keys are turned, never rolled in
  secret.** A pilot releasing it where nobody ordered would be graded high, with a setting of its own. Nothing here is decided: it gets
  its own plan and cards when opened, with silos and the submarine in it, since their keys are turned by people too.
- **JW26. The run** [A] (since 29 Dec 2026 the heavy bomb run of [bombs from the ramp](ramp-bombs.md), slice `rb-s2`, which this waits for): a kind of its own on the plain bomb's run, higher, with a fall slowed by its parachute so she is well away. The preview draws
  the fireball, the blast and the heat's reach as three named rings, the side the fallout will drift to, and **where she will be when it
  bursts**. If she would be inside the heat's reach, the label says so in words and with the distance. Friends inside are counted and warned of,
  as for any run (AR7). A place whose map is not open is asked about first (AR28); there is no strike by sums from an aircraft (AR34).
- **JW27. What it does** [A]: the strike our missile's warhead makes, by the same code and figures: fireball, blast, fires, dose, fallout, pulse
  ([nuclear pulse](../world/nuclear-pulse-and-radio.md)). Vehicles take it by their weight, as they do today, and so does she if she is too close.
- **JW28. If she is lost with it** [A]: it never goes off in a crash, a fire or a drop unarmed (JW14), and JW16's cook-off leaves it out. It lies in her wreck as a thing
  to recover. A faction that holds the wreck (JK17) holds the bomb too, on its own record; **no faction uses one in this design**, and none of
  their jets carries one.

**Risk** [A]: **high**: a pilot and jet in their own burst, or our own ground, though never unseen: the preview shows it. Setting: **"The F-35B may
carry a nuclear bomb"**, **on** [O, card `f35-nuclear-default`, 23 Dec 2026, against the high-risk rule's "off"]. Off, the store is shown greyed on the bench and the load screen,
with its reason.

**Its cost** [A]: nothing until the burst, which is spread over frames as the missile's is [code: `StrikePaceRule`].

## Making, buying and keeping them

- **JW20. Made at benches from parts by role** [A], as our vehicle parts are: a bomb case, an explosive fill, a seeker head, a rocket motor.
  The Mk 82 case and a missile seeker head already exist as shared parts for other authors' aircraft
  ([aircraft munitions](../archive/aircraft-munitions.md)); ours reuse them. Fills come from D'thorga Chemistry where it is installed, and
  from the game's chemfuel and components where it is not, as an optional tie-in.
- **JW21. Every store has its trade row when it is made** (the shared trade rule): who sells it, or why nobody does. **Munitions
  get a trade tag of their own** [O, card `f35-munitions-tag`, 23 Dec 2026: "Yes, their own tag"], the ninth beside the eight:
  `DThorga_Munitions` [A: the name]. It is sold by arms dealers and by industrial towns that hold an arsenal, and by no bulk or exotic trader.
  Which of the game's trader kinds count as arms dealers is settled in `f35-s3`, in [trade stock](../world/trade-stock.md)'s table. Each store writes its
  `techLevel`.
- **JW22. A bomb store burns and bursts** [A]: stored munitions are explosive things, as the game's shells are. No setting: this is the game's
  own danger, as stored chemfuel is.

## What the kit became

**Built: Framework 0.929.0, piece `f35-s3.2`** (28 Dec 2026), the agent's choices [A] where a row left one open:

| Row | As built |
| --- | --- |
| JW1 | Stations sit in the vehicle's own Def, on `CompProperties_PhobosStores`, not on its loadout: they are its body, and a loadout may be shared [code: `StoreDefs.cs`]. The F-35B's eleven are in her waiting Def, as they name her pylons (`f35-s3.4`) |
| JW2, JW3 | `PhobosCarriedStoreExtension` on an item; a pylon or a rail has `PhobosStoreCarrierExtension`. What a run does with a store is the attack runs' `PhobosStoreExtension`, beside it. Under Combat Extended a bomb is the same burst with that mod's own penetration, and only a gun pod has rounds of that mod's (below) |
| JW4, JW13 | Stations in the open are emptied first, furthest out first and in pairs, so she is clean sooner; the bays last. The doors take 1.5 seconds to open and stay open as long after [A]. A bay whose part is under 30 % of its health is jammed |
| JW7 | The order stands after a flight, so she is armed again with the same. A pylon nobody ordered comes off; one with a store ordered goes on first |
| JW8, JW9 | On the topping-up kit, under Hauling and "Rearm and refuel". 250 ticks and 1.5 a kilogram each [A]: 12 minutes for a missile, 39 for a GBU-31. **The game has no limit on what one person lifts**, against what JW9 took for granted. **One person brings it, and a heavy one takes them longer** [O, card `f35-heavy-store-hands`, 28 Dec 2026] |
| JW14 | Between places what is dropped is only lost; over a map each thing falls from its station with the way she carries on. Its harm is 10 and twice the square root of its kilograms [A]. It is also a fourth answer to coming home too heavy (JT13) |
| JW16 | A thing's own hit points take half of what its part loses [A]; never a roll. In a wreck each thing loses half its hit points and lies beside it |

**Gun pods: Framework 0.930.0, piece `f35-s3.3`** (28 Dec 2026), the agent's choices [A]:

- **The gun in a pod is a turret's Def that no vehicle lists**, so its bullet, rate of fire, magazine and ammunition are written as every other gun's are, and the
  gun line fires it as it fires a gun in a turret. Each pod that hangs is a weapon of its own.
- **Its rounds stay with the pod**, on the aircraft, in store or on a trader's table. It is made full, and a pod with rounds missing is refilled on the ground by
  the same hands that hang stores: one steel a round for her 25 mm without Combat Extended, that mod's own cartridges with it. A gun already part full takes only more of
  the same.
- **An empty pod is no weapon** to "Come home dry". It cannot burst, and dropping what hangs outside drops it too.
- **Simplified** [A]: its weight stays what it was full; 220 rounds of 25 mm are about 110 kg [C].

**What hangs outside is drawn: Framework 0.1003.0, piece `f35-s3.5`** (30 Dec 2026). Nothing drew it before, against JW1 and JW13; found when her pictures were made. The agent's choices [A]:

- **Each pylon and store has one picture, nose up, laid beneath the body** at its station, a store beneath its pylon. The wing hides most of it from above, as on the real one.
- **It is laid when the load changes**, never each frame. A bomb leaves the picture as it leaves the wing.
- **One picture serves lying, hanging and falling.** On the ground it is drawn smaller, to fit its cell better.
- **What is in a bay is never drawn**: it is under her. The open doors, where they stick out past the body, will be her own pictures, shown by the state `PhobosBaysOpen`.
- **Her stations were measured on her pictures**: they sit 0.3 to 0.5 cells further back than first written, since the wings sweep.

**The Mk 82, its 230 kg case and the bases every munition builds on are in the game** (D'thorga Vehicles 0.204.0, piece `rb-s4.2`), for [the C-27J's rows](ramp-bombs.md): mortars alone to make it, and drawn by script. Hers is the same item.

**Her other first weapons are written and wait for their pictures** (`f35-s3.4`), in [`mods-in-progress`](../../../mods-in-progress/README.md): the gun pod, GBU-12, GBU-32
and GBU-31, her pylon and rail, and four parts: two bomb cases and two guidance kits. Costs follow [the Mk. 82's rule](../archive/aircraft-munitions.md): the case at its real
empty weight in steel, 3.5 chemfuel a kilogram of real explosive, with 0.23 FSX beside it under Combat Extended. The parts are our own Defs, not D'thorga Patches' [A],
as those exist only beside another author's aircraft. Their pictures are used again. The 450 kg case is authored at 245 kg, from about 202 kg of
explosive in the real Mk 83 [C, **unverified**]. **Arms dealers** (JW21) are the game's two combat suppliers, on the road and in orbit; an industrial outlander town has some one
visit in two [A].

**Cards of this piece** (every option offered):

| Card | The question | The options | Answer [O] |
| --- | --- | --- | --- |
| `f35-heavy-store-hands` | How is a heavy bomb brought to her? | One person, slower (lean, built) · a weapons trolley above about 100 kg · two people above about 100 kg | One person, slower: as built (28 Dec 2026) |

## The load screen

**Built: Framework 0.929.0** [code: `Window_PhobosStores` knows no vehicle (in the vehicle part since Framework 0.955.0, `fh-s2.3`; in the core before); `StoresDesk` answers it for an aircraft; `StoresFlightRule` is the sum]. It meets the seven lines below as written, but for
three: her radar distance joins the closing sentence with `f35-s4`, which works it out; the sentence comes before the saved loads, so nothing moves under the pointer; and the page's 15 °C day is the air
over her home at that moment, named on both landing figures. Pictures of it: `python -m phobos_modkit screen-preview draw`, scenes `stores-inside`, `stores-full`, `stores-far` and `stores-none`.

**Made first as a private page that runs the real sums** [O, card `f35-mockup`, 23 Dec 2026]: the hub's row JT31, slice `f35-s13`. It is made: [what it showed](#what-the-page-showed) changes
several lines of the table below, marked there.

One window, opened from her bar on the ground. Held to the seven lines every screen meets (the shared rule of 23 Dec 2026):

| Line | How it is met |
| --- | --- |
| Each part has a name | Four named parts: **Stations** (her plan view with each station), **Stores in stock**, **This flight** (the answers), **Saved loads** |
| Colour never alone | Each class of store has a letter and a shape as well as a colour (as launch control's kinds, `lc-s11`); an overweight station shows a word, not only red |
| Figures whole, with unit and time | Weights in kg, reach in km, tiles and hours each way (not days: a jet's are always under one), radar distances in km; nothing cut |
| A step shows its answer; the last says the whole | Filling a station, the distance or the fuel changes **This flight** at once. Its last line is one sentence (this example is from before the page; its figures are not the sums'): "Leaves by a 14-cell roll, reaches 610 km and back, lands vertically with 300 kg to spare, seen by a search radar at 38 km" |
| One name for one thing | A store's name here is its name on the bench, the trader's list and the run's button, in each display mode |
| Keys shown | 1 to 9, 0 and - pick one of the eleven stations, up and down a store, Enter fits, Delete clears, B does both sides; shown beside the stations |
| An empty screen says what to do | "No stores in stock. Make them at the munitions bench, or buy them" |

It opens the guide's page for her (the in-game guide's rule that a window names its page).

### What the page showed

**The page: [F-35B load screen](https://claude.ai/artifact/VWSVYCQXh7xuvAqrzU9LCy)** (private to the owner; to change it, read it back with the artifacts tool's `read_artifact`, slug
`e6dc296d-df91-4c1a-b226-fc7ee3947c32`). Made 23 Dec 2026 for slice `f35-s13`, whose start by the owner was its go. One file; its sums sit in one block
between `RULES-BEGIN` and `RULES-END`, with nothing of the page in them, ready to be carried into C#. It offers the first weapons and her
later real loads, and no rockets, incendiaries, cluster bombs or nuclear bomb (that one waits on its three cards).

**Changed the same day on the owner's two answers** [O, cards `f35-outside-sizes`: "Smaller figures, so each store counts", and `f35-heavy-bomb`:
"Yes, in the first batch"]: the page now has the smaller outside sizes and the GBU-31. The findings below say what was found first and what the
change did; the figures and cases are the new ones.

**How it was checked, outside the browser**, and again after that change: 527 weights through the take-off sum and 36 radar distances were run through the shipped `RollRule`
and `RadarRule` compiled as they stand, and all 563 answers were the same. The parts with no rule yet were worked out a second time by a
separate script that burns the fuel step by step, for the nine cases below; landing weights agreed to well under a gram. In a browser: the
keys, a phone's width (390) and a pane's (760), the empty stock and all three display modes.

**Wrong in the records** (the first two corrected in place):

1. **Four loaded pylons do not leave her at three quarters of a transport's distance.** It is nine tenths or more, and a full load outside shows
   further than the transport. Radar distance goes with the fourth root, so **the first thing hung outside costs nearly everything and
   the rest almost nothing**: one GBU-32 under a wing takes a town's radar station from 53 km to 177; everything outside, to 267. The choice
   "how much outside?" collapsed to "anything outside, or nothing". **With the smaller sizes it is a choice again**: the same station sees her at 53 km
   clean, 119 with one GBU-32 outside, 141 with two, 177 with four GBU-31, and 189 with everything.
2. **Her speed between places** stood on an old scale and would have been about 2,500 km/h. Hub, "The aircraft in game".
3. **"Weight on return" has no answer without a distance and a fuel load.** The design had neither on the screen. The page has both, and the game's
   screen needs both. **With full tanks and a near target she always comes back too heavy to land straight down**: at 90 km, with two bombs
   and two missiles inside and the bombs dropped, by 2,360 kg. So a button gives the least fuel for the distance (625 kg there).
4. **"Reach in days of flying" says nothing for a jet**: 833 km is 0.9 hours. The page gives kilometres, tiles and hours each way.
5. **Nothing in our code makes a load cost reach** [code: a jet's cruise burns one fixed share, whatever she weighs]. The page uses Breguet's range sum [C],
   its one constant (6,078 km) set so that two GBU-32 and two AIM-120 inside fly the product card's 833 km out and back with everything
   brought home and the fleet's 15 % in hand [code: `BingoRule.Return`]. `f35-s3` needs this as a rule of its own, and the flight must burn by it, or
   the screen would promise what the flight does not do. **Built (Framework 0.928.0)** for any aircraft whose Def gives the constant [code: `WorldRangeRule`, `WorldRange`]:
   the flight burns by it moment by moment, and the picker, the range line and every order's fuel check read the same sum. All nine cases below are its
   tests. **Her reach would then be her real one, about 28 tiles out and back, while the rest of our fleet still flies on Vehicle Framework's own figures** (the
   Osprey some 790 tiles on a tank, about 13 times its real range). **The owner chose the fleet's stretch** [O, card `f35-reach-scale`, 28 Dec 2026]: about 370 tiles
   out and back. Her waiting Def's constant is 81,000 km, the real 6,078 stretched 13.3 times, so what she carries costs her the same *share* of her reach as before.
   The nine cases stay the real aircraft's, as tests of the sum. On her load screen the kilometres are then the game map's, never the real jet's.
6. **The hover limit is written twice and differs**: 18,300 kg in the hub, 18,349 kg from 180 kN. `f35-s1` keeps the thrust and works out the
   weight (Framework 0.918.0). The engine model also takes 0.7 % off for each degree over 15 °C [code: `TurbineModel.Derate`]: at 40 °C she can hold about 15,100 kg, hardly
   more than herself and her pilot. **The game's screen must use the heat where she will land, and say so**; the page is a 15 °C day.
7. **Eleven stations, nine number keys**: the page adds 0 and - for the last two.

**Dull, or missing**:

8. **Nothing was ever near too heavy to leave.** The heaviest load the first stores allowed was 25,165 kg with full tanks, against 27,200. No store comes near the inner
   station's limit, so neither refusal could happen in play. **The GBU-31 brings her to 26,985 kg and a full 24-cell roll**, her reach down to 491 km:
   she still always gets off the ground, but a full load now costs what it should. The "too heavy to leave" answer stays for a heavier store later.
9. **The best plain load is always the same**: two GBU-32 and two AIM-120 inside cost only 57 km of reach against flying empty, and no stealth. What makes
   the choice live is a target that needs more than two bombs, so runs must ask for that.
10. **Fitting a pylon by hand first was a chore**: the page fits it with the store, and Delete leaves it hanging, as JW3 wants (a second Delete takes it
    off). A key for **both sides at once** (B) halves the work; it starts on.
11. **Taking off straight up is a real choice**: two bombs and two missiles inside, 2,210 kg of fuel, 337 km out and back.
12. **The radar that matters is the town's, not ours.** The sentence names a town's radar station; ours are listed below it. The fire-control
    radars' own sums are not on the page: they hold no frequency in their Defs. The missile batteries stand in for them.
13. **An open bay door is now plainer than four bombs outside** (found by the session that wrote up the answers): the door adds 1.0 m², two GBU-32 and
    two GBU-12 under the wings 0.88. It lasts seconds, but over a defended town those are the seconds that count. `f35-s4` should look at the
    door's figure again beside the smaller ones. **Done, 28 Dec 2026**: left at 1.0, and the owner chose the same (card `f35-open-doors`) ([as built](vehicle-f35b-signature-sensors.md#how-she-is-seen-as-built)).

**Figures the records lack, authored for the page** [A], each for `f35-s1`, `f35-s3` or `f35-s4` to keep or change:

| Figure | On the page |
| --- | --- |
| Shortest and full roll | 6 and 24 cells |
| Pylon; outer rail | 120 kg; 45 kg. Each 0.10 m² |
| Most a station holds | Bay roof 500 kg, bay door 170, centreline 450 (the wings' are in the table above) |
| Radar cross-section outside, each | GBU-31: 0.20 m². GBU-32, AGM-88G, four GBU-53/B: 0.14. GBU-12, Mk 82: 0.10. AIM-120: 0.08. AIM-9X, gun pod: 0.06 |
| Reach lost outside | Pylon, bomb or AGM-88G 3 %, GBU-31 or gun pod 4 %, AIM-120 1.5 %, rail or AIM-9X 1 %, added up |
| Cruise height | 9,000 m |
| Pilot and kit | 150 kg together |
| Landing roll | None: the page says only "needs a strip" |

### Cases for the rules' tests

For `StoresRule` and `SignatureRule`, from the page's block, skin at nothing. Bays: "2+2" is a GBU-32 on each roof and an AIM-120 on each door.
Weights in kg, distances in km. "Lands" is the weight at home with the bombs released, then with them brought home; **S** straight down,
**D** after dumping fuel, **R** rolling. "Seen" is by a town's radar station, then an air-search radar.

| Load | Fuel | Distance | Leaves at | Take-off | Reach | Lands | Least fuel | m², doors shut, open | Seen |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Nothing | 6,125 | 600 | 20,975 | 13 cells | 890 | 17,217 S; the same | 3,875 | 0.01, 1.01 | 53.3, 10.5 |
| 2+2 | 6,125 | 600 | 22,215 | 16 cells | 833 | 17,401 S; 18,235 S | 4,250 | 0.01, 1.01 | 53.3, 10.5 |
| 2+2 | 6,125 | 90 | 22,215 | 16 cells | 833 | 20,660 D; 21,567 D | 625 | 0.01, 1.01 | 53.3, 10.5 |
| 2+2 | 2,210 | 300 | 18,300 | Straight up | 337 | 15,704 S; 16,580 S | 2,000 | 0.01, 1.01 | 53.3, 10.5 |
| One GBU-32, inner left wing | 6,125 | 600 | 21,555 | 14 cells | 814 | 17,121 S; 17,485 S | 4,375 | 0.25, 1.25 | 119.3, 23.6 |
| Four empty pylons | 6,125 | 600 | 21,455 | 14 cells | 774 | 17,199 S; the same | 4,625 | 0.41, 1.41 | 135.0, 26.7 |
| GBU-32 inner, GBU-12 middle, both wings | 6,125 | 600 | 22,835 | 17 cells | 651 | 16,854 S; 17,876 S | 5,625 | 0.89, 1.89 | 163.9, 32.4 |
| The same, 2+2, AIM-9X on both rails, gun pod | 6,125 | 450 | 24,665 | 20 cells | 560 | 18,362 D; 20,286 R | 4,875 | 1.27, 2.27 | 179.1, 35.4 |
| The same with a GBU-31 on all four pylons | 6,125 | 450 | 26,985 | 24 cells | 491 | 18,099 S; 22,063 R | 5,625 | 1.59, 2.59 | 189.4, 37.4 |

A gun pod and air-to-air missiles are counted as brought home; bombs and an AGM-88G as released. "Least fuel" goes in steps of 125 kg. A bay
door only opens where a bay holds something; the open figure is the sum's, for the test.

## Other factions

Their aircraft carry stores by the same Defs. A raid's aircraft arrives with a load drawn from what its town could really have made or bought
(the motor pool's kept facts, FA37); a parked one shows what is on it; a captured one keeps it. Cost with several on a map: nothing until a
release.

## Its cost

Stations are read when a load changes, a store is released, or the screen is open: never each tick. Weight and radar cross-section are worked out again
only on those events.

## Who chose what

**The owner**: runs after potemkinvillager's example; Combat Extended first; real names; and by card on 23 Dec 2026, real loads on her with every kind in
the kit, a munitions tag, a nuclear bomb, a weapon against ships later, and the load screen as a page first. **Agent proposals**: every row [A], the first
weapons and their batches, the screen. **The owner, 28 Dec 2026**: a reach stretched like the fleet's, and one person to hang a heavy store. **30 Dec 2026**: up to US$2.50 for her weapons' seven pictures. No card is open.

### Open questions, as cards

Every option offered is listed; the agent's lean is in bold.

| Card | Options | Answer [O] |
| --- | --- | --- |
| `f35-weapon-pictures` (30 Dec 2026) | **Up to US$2.50 for the seven** · Try them free on this PC first · The Mk 82 bomb alone now, up to US$0.30 · Not yet | Up to US$2.50 for the seven (30 Dec 2026) |
| `f35-reach-scale` | **Her real reach: about 28 tiles out and back** · Stretched like the rest of our aircraft: about 370 tiles · Real for her, and our other aircraft brought down to theirs too | Stretched like the rest of our aircraft (28 Dec 2026) |

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (28 Dec 2026):** designed 23 Dec 2026, rows JW1 to JW30. Built so far, for any aircraft: a reach that follows what it weighs (Framework 0.928.0, piece `f35-s3.1`), the arming kit with its load screen (0.929.0, `f35-s3.2`), pods with a gun that shoots (0.930.0, `f35-s3.3`), and what hangs outside is drawn (0.1003.0, `f35-s3.5`). None uses them until she ships; her weapons' Defs wait for pictures (`f35-s3.4`), which the owner has said may cost up to US$2.50 (card `f35-weapon-pictures`, 30 Dec 2026). The load screen exists as [a private page](https://claude.ai/artifact/VWSVYCQXh7xuvAqrzU9LCy). A part of [the F-35B's record](vehicle-f35b.md); its slices are `f35-s3`,
`f35-s13` (the load screen as a page first) and `f35-s14` (a nuclear bomb) in `config/designs/f35.json`. The stores themselves are a shared kit in D'thorga Framework, for any aircraft.
