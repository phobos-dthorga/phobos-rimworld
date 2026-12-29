# Keeping the F-35B: her ground, her upkeep, her pilot and her wreck (23 Dec 2026)

**Status (28 Dec 2026):** designed 23 Dec 2026, rows JK1 to JK23. Buying an aircraft whole (JK19, JK23) is built in D'thorga Framework 0.925.0 for any aircraft, and a research that goes faster with one to study (JK21) in 0.927.0 for any project; her helmet display (JK15) works since 0.942.0, and its fitting waits in her draft; the rest is not built. A part of [the F-35B's record](vehicle-f35b.md); its slices are
`f35-s2` (getting one: JK19, JK21, JK23), `f35-s5` (her helmet display: JK15), `f35-s8` (JK1 to JK9), `f35-s9` (JK10 to JK14, JK16, JK17), `f35-s10` (her
colours: JK20) and `f35-s11` (fuel in the air) in `config/designs/f35.json`.

Marks as in the hub: **[O]** owner, **[A]** agent's proposal, **[P]** maker's or government's page, **[S]** named source, **[C]** general
knowledge, **[code]** read in code. **Unverified** means not read on its own page.

## Read this first

- **She costs more hours on the ground than in the air.** The real B takes about seven and a half hours of work for each hour flown
  ([Defense Daily](https://www.defensedaily.com/u-s-f-35-maintenance-man-hours-per-flight-hour-rate-improves-since-2018-but-mission-capable-rates-lag/air-force/)
  [S]). Ours wears by use, never by dice, and says what each flight cost.
- **One seat: a lost jet can be a lost person.** Ejection, rescue and capture are designed and graded. **Capture
  starts on** [O], and each has its switch.
- **She is bought before she can be built** [O]: the first F-35B in a colony comes from somebody else (JK19).
- **A lost stealth jet is a prize.** Whoever reaches her wreck first may learn from it, from the start [O]. The UK raised one from 2,000 m of sea in three weeks
  for that reason ([The Aviationist](https://theaviationist.com/2021/12/09/f-35b-wreckage-recovered/) [S]).
- **She needs a place**: a pad that takes her heat, a strip to leave heavy from, and cover.

## The four questions

| Question | Answer |
| --- | --- |
| **What does it let the player do?** | Run a small air base: a pad, a strip, a shelter, a store of weapons, people who keep her flying; fetch a pilot back |
| **What does it stop?** | A jet as a thing built once and flown for ever at no cost |
| **What does it change?** | Flying hours become something to spend with thought. A pilot is a person to train, rest and bring home |
| **Who outside notices?** | Raiders, for whom a parked jet is the richest target on the map (faction attacks, FA52); neighbours under her noise; whoever finds her wreck |

## Her ground

- **JK1. A heat-proof pad** [A]: a floor that takes a vertical landing's exhaust without wear or fire, on the real decks' coating
  ([Breaking Defense](https://breakingdefense.com/2013/08/7646/) [S]). On other ground the hub's row JT14 holds. Sized for her footprint
  with room to walk round.
- **JK2. A strip** [A]: the take-off line and runway of [aircraft orders](archive/aircraft-orders.md) (AO2). Her roll is short for an aeroplane and
  grows with her load; the load screen gives it in cells.
- **JK3. A ramp** [A]: a ski-jump at a strip's end shortens the roll, or lets her leave heavier on the same roll, by the sum the real ones
  rest on [C]: she leaves the ramp climbing and has seconds more to reach flying speed. A building; a later ship's deck carries the same.
- **JK4. A shelter** [A]: a roofed bay she taxis into. Out of the weather her skin does not wear while parked; under a roof she is not seen
  from above by cameras or satellites; a hardened one takes a shell. She cannot take off from inside: she taxis out, by the fleet's taxi.
- **JK5. Her stand** is the fleet's (AO5).

## Her upkeep

- **JK6. Wear by flying hours** [A], on the machine model's slice `ms-s10` (breakdowns follow use): each part has a life in hours of its own
  kind of use. The lift fan and its clutch wear by vertical landings, the engine by hours and far more by minutes in afterburner, the gun by
  rounds. After a flight her log says what it cost. Work to put it right is an ordinary mend with parts, by people with the skill.
- **JK7. Her skin** [A] is a part with a share of wear. It wears by flying hours, by rain and sand while parked in the open, and by each
  vertical landing. It is mended with **absorber sheet**, a new item made at a bench (plasteel and chemfuel products; with D'thorga Chemistry
  in, from its goods as a tie-in). Mending takes hours and wants a dry place. **Setting: "The F-35B's skin
  wears"**, **on** [O, card `f35-skin`, 23 Dec 2026: "Yes, behind a setting, on"]. Off, the skin counts as sound whatever wear is saved, needs no
  mending, and the wear already there comes back if it is switched on again.
- **JK8. Ready or not** [A]: her bar shows one word, **ready**, **flyable with faults**, or **grounded**, and the reasons under it. The player
  may fly her with faults; the list says what each fault costs.
- **JK9. Noise** [A]: a take-off or vertical landing is loud for people and animals near (a short mood note for those trying to sleep;
  animals near the pad may bolt, as the game's loud events make them). A supersonic pass over a neighbour's town is something they notice.
  Each sound that matters has a sign to see. Graded **low**.
- **JK24. The Osprey's exhaust too, behind a setting** [O, card `f35-osprey-exhaust`, 28 Dec 2026: "Yes, once the heat-proof pad can be built", with "Gate this
  behind a setting."]. Built with the pad (JK1), never before it, since a floor that stands the heat is the answer to it. The Osprey's Def says where its
  nacelles' exhaust falls, and the hub's JT14 does the rest. **Setting** [A: its name and where it starts]: "Tiltrotor exhaust burns and wears floors", **on**, graded low:
  seen coming, said before the order, mended with materials. Off, an Osprey lands anywhere as it does today; a jet's own exhaust is not touched by it.

## Her pilot

- **JK10. Flying her is a skill** [A]: she needs a pilot by the fleet's rule. Long flights tire: rest falls faster in the seat, as it does
  for our other crews, and a tired pilot's runs hold the line less well (attack runs, AR39's sum gains a term).
- **JK11. Ejection** [A] (avionics, A17): when she is coming down and cannot be landed, the pilot leaves her, by their own choice at once or on
  the player's order. They land near where she was, usually hurt, sometimes badly (the harm follows height and speed).
- **JK12. On the ground afterwards** [A]: over a map, the pilot is a downed or walking colonist there. Between places, a small site appears
  where they came down, lasting some days, with the pilot waiting.
- **JK13. Fetching them** [A] (autonomous aircraft, UA14): any vehicle or caravan may go; the Osprey is the natural one. A survival radio
  in the seat pack gives the place while its battery lasts, on our radio model, to anyone listening on its band.
- **JK14. Captured** [A]: if a hostile faction's people reach the site first, the pilot is their prisoner, and the game's own ransom and
  rescue follow. Graded **high** (a person lost through no order of the player's): setting **"Downed pilots may be captured"**, **on** [O, card
  `f35-pilot-loss`, 23 Dec 2026, against the high-risk rule's "off"]. **So the race is always shown** [A]: the letter names whose land the pilot is
  on, how far the nearest hostile town is, and about how long its people need to get there, worked out from the distance and never rolled. Off,
  the site simply waits until its days run out, and then the pilot walks home hurt.
- **JK15. The helmet display is a vehicle fitting** [O, card `f35-helmet`, 23 Dec 2026, in their own words: "Make it part of the vehicle fittings though,
  because I feel being apparel instead is something too messy for the player to manage, even for myself who loves these kinds of systems."].
  It is fitted to her cockpit in the fittings window like any other, stays with the jet, and serves whoever flies her: nothing to make per
  pilot, wear, swap or fetch back. With it her sensors' picture is shown to the pilot (JS16): the all-round view, and runs by night. Without it
  she flies, and those two are greyed with the reason. [A]: one bought comes with it fitted; one built has it as her first fitting to add; it is
  lost or saved with the cockpit, never with the pilot. It is inside, so it needs no overlay. Built with the sensors it shows (`f35-s5`), so it
  never promises something nothing reads. **Built (Framework 0.942.0)**: `PhobosFitting_HelmetDisplay` in her draft, on the role `PilotDisplay`, which only she
  has, bound to her cockpit; 8 plasteel, 4 components, 3 advanced components, 5,000 work, construction 8, her first research, 5 A [A]. One sold has it by
  `PhobosAircraftSaleDef.fittings`. What it does is JS16. Its rows in `config/fitting-depth.json` and the guide are written when she ships.

## Her wreck

- **JK16. A wreck is a place** [A]: where she fell, on land or in shallow water, a site holds what survived. Parts, stores and her skin may
  be recovered; the low loader may carry her home whole if enough is left ([the low loader](vehicle-low-loader.md)).
- **JK17. A prize** [A]: a faction that holds the wreck for some days learns from it, through the knowledge kit, by a new way of learning,
  "from a wreck". What it learns: her signature against **its** radars is lessened for good (they know what to look for), and it may in
  time build parts of its own. The player may deny it by recovering her, or by destroying the wreck (a strike on it counts). In deep water
  only a vessel that can reach the depth may recover her (the submarine's and working boats' records). Graded **high**: setting **"A lost
  jet's secrets can be learned"**, **on** [O, card `f35-wreck-prize`, 23 Dec 2026, against the high-risk rule's "off"]. Because it starts on [A], the
  letter that tells of her loss says who is nearest the wreck and the day by which they will have learned from it, and what stops them. The same holds the other way: a wreck of theirs teaches us.

## Fuel in the air, and getting one

- **JK18. Tanker** [A] (hub row JT15): the Osprey's tanker kit passes fuel to her probe, between places or circling over home. The load screen
  counts a planned top-up in her reach only when a tanker is assigned to the flight.
- **JK19. Bought first, built later** [O, card `f35-get`, 23 Dec 2026: "Research lets you keep one; more research lets you build one"; the agent had
  leaned to either from the start]. The first one is bought whole. How [A]: the order is placed with the seller and paid for, half then and
  half on delivery; she is flown in by the seller's pilot, who lands her on our pad or strip and goes home; she comes in her greys, with her
  helmet display, no weapons, and the wear her hours say. **No pad or strip, no delivery**, and the order says so before it takes any silver. One
  captured (hub, other factions) is another way to have one, and needs the same first research to fly.
  **Built (Framework 0.925.0) for any aircraft whose Def puts it up for sale** (`PhobosAircraftSaleDef`); hers comes with her own Defs. [A] throughout:
  the comms console has a line of its own for it; the order needs a free aircraft stand or a clear strip, asked again when she is due; the seller
  waits 15 days for ground, peace and the rest of the silver, then keeps the deposit, as they do if they turn against us; paid in full, she is kept
  for as long as it takes; lost on the way, all the silver comes back. One of a kind is on order at a time. A home in orbit cannot take one.
- **JK23. Two sellers** [O, card `f35-seller`, 23 Dec 2026: "A close-ally for cheaper or an arms dealer for a premium"; the agent had leaned to a
  close ally only]. The rest is the agent's [A], and the order window shows both offers side by side where both are open:

  | | A close ally | An arms dealer |
  | --- | --- | --- |
  | **Who** | A spacer-level faction allied to us, or at goodwill 75 or more, the figure our wars and treaties already use | A trader who deals in arms (JW21's munitions tag), whoever our friends are |
  | **When** | Whenever that standing holds and we can talk to them | When one is trading with us; the offer leaves with them |
  | **Price** | Her full value | Half as much again |
  | **What else it costs** | The ally may hold back spares if we fall out (JK22) | Nothing after the sale: no hold on spares, but nobody to ask for them either |
  | **How she comes** | With few hours on her | With more hours on her, stated in the offer before any silver is paid |

  **Built (Framework 0.925.0)** [A: the figures]: an ally's has flown 5 to 40 hours, a dealer's 150 to 600. The hours follow from who sells it and the season,
  or from which trader it is, with no dice at the sale, and each named part is worn by hours over its life. A trader's ship with no people of its own
  hires a pilot from people at peace with us. **No trader deals in arms yet**: the tag comes with the munitions, in `f35-s3`. Until then only the
  ally's offer can open. **The V-22 Osprey and the C-27J have a sale each, open to everyone since Vehicles 0.184.0**, after the research that
  builds each [O, card `f35-osprey-for-sale`, 28 Dec 2026]: 18,000 and 15,000 silver from a close ally. The AC-130U Spooky II joined them in Vehicles 0.193.0, at 37,500 [O].

### How the order window reads

The window opened from the comms console, against the shared rule's seven lines:

| Line | How it is met |
| --- | --- |
| 1. Each part has a name | The two columns are headed A close ally and An arms dealer; every line has its label |
| 2. No meaning rests on colour alone | The landing's sentence has a lamp whose shape says it too, and a refusal is written out under its button |
| 3. A figure is never cut, and says its unit | Silver, hours and days are said as such; a figure too long for its line goes under it |
| 4. A step shows its answer | Does not apply: there are no steps. The button says what it takes now |
| 5. One name everywhere | The seller's name is the same in the window, the messages and the letters |
| 6. Keys that work are shown | Does not apply: no keys of its own |
| 7. An empty screen says the next thing to do | An offer not open says what opens it; with no aircraft to buy, the window says which research to finish |

- **JK21. Two researches** [O for the two; the rest A]. **The first, to keep one**: `PhobosResearch_F35B`, 5,000. It allows buying, flying, arming and mending
  her, and making her spares. **The second, to build one**: `PhobosResearch_F35BBuild`, 12,000, after the first. It allows her shell and parts at
  home, by role, as our other aircraft are built. **It can be done alone, and goes faster with one to study** [O, card `f35-build-unlock`,
  23 Dec 2026, as the agent leaned]: half as fast again while we own a jet or hold a wreck of one, ours or theirs, never more for
  having several [A: the figure]. The research's page says whether it is being helped, and by which. **Built (Framework 0.927.0) for any project**
  (`ResearchStudyExtension`); her two researches come with her own Defs. How, read in the code: all research at a bench goes through one method of the game
  (`ResearchManager.ResearchPerformed`), so what it is given is multiplied for that project alone. One of ours counts wherever it is, on a map, in a
  caravan, in tow or in flight; a wreck counts at a home of ours [A]. Looked up once an hour, and as the research window opens. What a computer adds
  is not changed [A].
- **JK22. A seller's hold** [A, later, in sketch `f35-s12`]: real F-35s are sold only to trusted allies, with the seller keeping hold of spares and software
  [C]. A seller who falls out with us may stop selling spares, a lever in diplomacy
  ([client states, wars and diplomacy](client-states-wars-diplomacy.md)); spares made at home, after the first research, are the way out of it.
- **JK20. Her colours** [O, card `f35-colours`, 23 Dec 2026: "Her greys, with paint masks for any colour", with "Still include House D'thorga as a
  template, if possible ^ ^"]. She comes in her real greys; her paint masks let the player give her any colours, as the fleet's repaint
  does. **House D'thorga is a ready-made choice of colours on those same masks** [A: how], offered by name where she is painted, so it costs no
  second set of pictures. **Not checked in code**: whether Vehicle Framework's paint window can offer a named set of colours by itself; if it cannot, one button
  of ours sets the three. **Its colours are the crest's** [O, card `f35-house-scheme`, 23 Dec 2026, as the agent leaned]: red, golden-orange and
  cream, on her dark trim; the exact shades are taken from the crest's own picture when it is made [A]. Paint does nothing to radar; the skin under it is the same.

## Risk and settings

| Behaviour | What can be lost | Grade | Setting, default |
| --- | --- | --- | --- |
| Parts wear by use | Readiness, seen coming, mended | Low | On with her |
| Her skin wears | Stealth, slowly, seen coming, mended | Low | "The F-35B's skin wears", **on** [O] |
| Noise | A little mood; a startled animal | Low | On with her |
| The pilot ejects and is hurt | Health, mended | Medium | With "Aircraft can be shot down over a map", which starts on [O] |
| Captured pilot | A person | High | "Downed pilots may be captured", **on** [O] |
| A wreck teaches a faction | Stealth against that faction, for good | High | "A lost jet's secrets can be learned", **on** [O] |

## Other factions

Their jets need the same ground and wear the same way, counted on the lite tier as figures on the town's record, not as running machines. A
town with no pad or strip keeps no jet. Their downed pilots are people we may rescue, capture or return, with the standing each choice earns.

## Its cost

Wear is counted when a flight ends, not each tick. A pilot's site and a wreck's site are world objects with a timer. Nothing here runs each
tick.

## Who chose what

**The owner**: the jet; leaks and fire need no setting; and by card on 23 Dec 2026, the skin's wear behind a setting, on; the helmet as a vehicle
fitting; bought first, built later; a close ally for less or an arms dealer for more; the second research faster with one to study; capture on; a
wreck's secrets on; her greys with paint masks and a House D'thorga template in the crest's colours. **Agent
proposals**: every row, the grades, and how each answer is met. No card of this part is open.

**Linked from [Altered Carbon tie-ins](altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV34 and SV41: a captured pilot's own knowledge where their mind is kept (slice `f35-s9`), and a body grown for high g.

**Linked from [research, letters and payback](research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): JK21's built rule, a research that goes faster with one to study, is what a specimen lent by a town would work through (RW6).

**Linked from [buying the strategic submarine whole](strategic-submarine-order.md)** (29 Dec 2026, design only): JK19's and JK23's terms, a close friend at 75 goodwill and 15 days' wait, taken over for a boat (SO1, SO10).
