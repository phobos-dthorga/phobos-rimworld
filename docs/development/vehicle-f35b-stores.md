# The F-35B's weapons and stores (23 Dec 2026)

**Status (23 Dec 2026):** designed, rows JW1 to JW28; nothing is built. A part of [the F-35B's record](vehicle-f35b.md); its slices are `f35-s3`,
`f35-s13` (the load screen as a page first) and `f35-s14` (a nuclear bomb) in `config/designs/f35.json`. The stores themselves are a shared kit in D'thorga Framework, for any aircraft.

Marks as in the hub: **[O]** owner, **[A]** agent's proposal, **[P]** maker's or government's page, **[S]** named source, **[C]** general
knowledge, **[code]** read in code. **Unverified** means not read on its own page.

## Read this first

- **We have no stores today** [code]. No station, pylon or hardpoint exists in our code or Defs beyond a body-part role; no aircraft of ours
  carries a bomb, a rocket or a missile; our only rearm job tops up flare cartridges. All of this part is new, and is built once, for every
  aircraft.
- **A store is a thing a person carries to the jet**, never a magazine filled from nowhere. What is on her is what was loaded.
- **What she carries decides four things at once**: her weight, how she takes off and lands, how far she reaches, and how she is seen.
- **How each weapon is flown is not in this record.** Guns, rockets, plain bombs, incendiaries, cluster bombs and guided weapons each have
  their own kind of run, in [attack runs](aircraft-attack-runs.md), after potemkinvillager's example (the owner, 23 Dec 2026).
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
- **JW9. A weapons trolley** [A]: a small hand cart fitting from the stores, so one person can bring a heavy store. Without it, a store over
  one person's carrying weight needs two people (the game's hauling limit, not a new rule).
- **JW10. Unloading** is the same task backwards: a store taken off goes to a stockpile, unharmed.
- **JW11. Saved loads** [A]: a load can be named and chosen again ("two bombs inside, clean"), as outfits are. The names are the player's.
- **JW12. She says what she waits for** [A]: her inspect line names the one thing missing ("waits for 1 GBU-32, none in stock").

## In the air

- **JW13. Releasing** [A]: by the run that flies the store ([attack runs](aircraft-attack-runs.md)). A store released is gone from its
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
| Mk 77 | Incendiary | about 230 kg [C] | Not on her | The kit's kind only, until another aircraft carries it |
| CBU-87 | Cluster bomb | about 430 kg [C] | Not on her: the real F-35 is not known to carry it, **unverified** | The same |
| LAU-131 rocket pod, 70 mm | Rocket pod | about 280 kg loaded [C] | Not on her: not a real F-35B load, **unverified** | The same |
| AIM-120 AMRAAM | Air-to-air missile, radar | about 160 kg [C] | Inside or wing | With air to air |
| AIM-9X Sidewinder | Air-to-air missile, heat | about 85 kg [C] | Outer wing rail | With air to air |
| AGM-88G | Anti-radiation missile | about 470 kg [C] | Wing on the B | Later, with RD18 of [radar and air defence](radar-and-air-defence.md) |
| B61-12 | Nuclear bomb | about 375 kg [C], **unverified** | Card `f35-nuclear-place` | Its own slice, `f35-s14` (JW23) |
| GBU-53/B StormBreaker | Small guided bomb | about 93 kg [C] | Inside, four to a station | Later |

- **JW17. Real loads on her; every kind in the kit** [O, card `f35-first-stores`, 23 Dec 2026]. She carries only what the real F-35B does, by class:
  the gun pod, laser and satellite bombs, plain bombs, and later her missiles. Her stations do not list the classes for rockets, incendiaries
  or cluster bombs, so the load screen never offers them for her. The kit has all of them, and another aircraft carries what she does not
  ([attack runs](aircraft-attack-runs.md), AR46, card `ar-other-carriers`).
- **JW18. A nuclear bomb** is designed [O, card `f35-nuclear`, 23 Dec 2026: "Yes, design it", "With launch control's permissions"; the agent had
  leaned no]: [below](#a-nuclear-bomb).
- **JW19. Against ships and boats**: later [O, card `f35-antiship`, 23 Dec 2026: "Later, with other factions' boats"]. Their boats lie moored in
  their towns' water already, but none sails yet: the weapon and its run are designed once piece `sub-s11.3`, their boats at sea, is built
  ([other factions' boats](strategic-submarine-other-boats.md)), with [finding and depth](submarine-finding-and-depth.md). It is held in sketch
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
- **JW24. Where she carries it** is card `f35-nuclear-place`. The B's bays are shorter than the A's, and the real bomb is about 3.6 m long [C,
  **unverified**], so the agent leans to a wing station: she is then plain to radar all the way there.
- **JW25. Permission** [O: launch control's; how, A]. It is loaded by the player's order and cannot be released without two keys, turned as a strike
  silo's are: two people awake, calm and willing to do violence. When they are turned is card `f35-nuclear-keys`. **The question whether
  this strike starts a war is asked before she leaves**, by the check a missile's order already makes [code: `MissileOrders.WouldStartWar`]. No
  timer releases it: a pilot over the target does, on the player's run.
- **JW26. The run** [A]: a kind of its own on the plain bomb's run, higher, with a fall slowed by its parachute so she is well away. The preview draws
  the fireball, the blast and the heat's reach as three named rings, the side the fallout will drift to, and **where she will be when it
  bursts**. If she would be inside the heat's reach, the label says so in words and with the distance. Friends inside are counted and warned of,
  as for any run (AR7). A place whose map is not open is asked about first (AR28); there is no strike by sums from an aircraft (AR34).
- **JW27. What it does** [A]: the strike our missile's warhead makes, by the same code and figures: fireball, blast, fires, dose, fallout, pulse
  ([nuclear pulse](nuclear-pulse-and-radio.md)). Vehicles take it by their weight, as they do today, and so does she if she is too close.
- **JW28. If she is lost with it** [A]: it never goes off in a crash, a fire or a drop unarmed (JW14), and JW16's cook-off leaves it out. It lies in her wreck as a thing
  to recover. A faction that holds the wreck (JK17) holds the bomb too, on its own record; **no faction uses one in this design**, and none of
  their jets carries one.

**Risk** [A]: **high**: a pilot and jet in their own burst, or our own ground, though never unseen: the preview shows it. Setting: **"The F-35B may
carry a nuclear bomb"**; whether it starts on is card `f35-nuclear-default`. Off, the store is shown greyed on the bench and the load screen,
with its reason.

**Its cost** [A]: nothing until the burst, which is spread over frames as the missile's is [code: `StrikePaceRule`].

## Making, buying and keeping them

- **JW20. Made at benches from parts by role** [A], as our vehicle parts are: a bomb case, an explosive fill, a seeker head, a rocket motor.
  The Mk 82 case and a missile seeker head already exist as shared parts for other authors' aircraft
  ([aircraft munitions](archive/aircraft-munitions.md)); ours reuse them. Fills come from D'thorga Chemistry where it is installed, and
  from the game's chemfuel and components where it is not, as an optional tie-in.
- **JW21. Every store has its trade row when it is made** (the shared trade rule): who sells it, or why nobody does. **Munitions
  get a trade tag of their own** [O, card `f35-munitions-tag`, 23 Dec 2026: "Yes, their own tag"], the ninth beside the eight:
  `DThorga_Munitions` [A: the name]. It is sold by arms dealers and by industrial towns that hold an arsenal, and by no bulk or exotic trader.
  Which of the game's trader kinds count as arms dealers is settled in `f35-s3`, in [trade stock](trade-stock.md)'s table. Each store writes its
  `techLevel`.
- **JW22. A bomb store burns and bursts** [A]: stored munitions are explosive things, as the game's shells are. No setting: this is the game's
  own danger, as stored chemfuel is.

## The load screen

**Made first as a private page that runs the real sums** [O, card `f35-mockup`, 23 Dec 2026]: the hub's row JT31, slice `f35-s13`.

One window, opened from her bar on the ground. Held to the seven lines every screen meets (the shared rule of 23 Dec 2026):

| Line | How it is met |
| --- | --- |
| Each part has a name | Four named parts: **Stations** (her plan view with each station), **Stores in stock**, **This flight** (the answers), **Saved loads** |
| Colour never alone | Each class of store has a letter and a shape as well as a colour (as launch control's kinds, `lc-s11`); an overweight station shows a word, not only red |
| Figures whole, with unit and time | Weights in kg, reach in km and in days of flying, radar distances in km; nothing cut |
| A step shows its answer; the last says the whole | Filling a station changes **This flight** at once. Its last line is one sentence: "Leaves by a 14-cell roll, reaches 610 km and back, lands vertically with 300 kg to spare, seen by a search radar at 38 km" |
| One name for one thing | A store's name here is its name on the bench, the trader's list and the run's button, in each display mode |
| Keys shown | Number keys pick a station, arrows a store, Enter fits, Delete clears; shown at the foot |
| An empty screen says what to do | "No stores in stock. Make them at the munitions bench, or buy them" |

It opens the guide's page for her (the in-game guide's rule that a window names its page).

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
weapons and their batches, the trolley, the screen. Still open: cards `f35-nuclear-place`, `f35-nuclear-keys`,
`f35-nuclear-default`.
