# Keeping the F-35B: her ground, her upkeep, her pilot and her wreck (23 Dec 2026)

**Status (23 Dec 2026):** designed, rows JK1 to JK20; nothing is built. A part of [the F-35B's record](vehicle-f35b.md); its slices are
`f35-s8` (JK1 to JK9), `f35-s9` (JK10 to JK17) and `f35-s11` (fuel in the air) in `config/designs/f35.json`.

Marks as in the hub: **[O]** owner, **[A]** agent's proposal, **[P]** maker's or government's page, **[S]** named source, **[C]** general
knowledge, **[code]** read in code. **Unverified** means not read on its own page.

## Read this first

- **She costs more hours on the ground than in the air.** The real B takes about seven and a half hours of work for each hour flown
  ([Defense Daily](https://www.defensedaily.com/u-s-f-35-maintenance-man-hours-per-flight-hour-rate-improves-since-2018-but-mission-capable-rates-lag/air-force/)
  [S]). Ours wears by use, never by dice, and says what each flight cost.
- **One seat: a lost jet can be a lost person.** Ejection, rescue and capture are designed, each graded, the two harshest **off** by default.
- **A lost stealth jet is a prize.** Whoever reaches her wreck first may learn from it. The UK raised one from 2,000 m of sea in three weeks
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
- **JK2. A strip** [A]: the take-off line and runway of [aircraft orders](aircraft-orders.md) (AO2). Her roll is short for an aeroplane and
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
  in, from its goods as a tie-in). Mending takes hours and wants a dry place. Whether the skin is modelled at all, or left as a fixed
  figure, is card `f35-skin`.
- **JK8. Ready or not** [A]: her bar shows one word, **ready**, **flyable with faults**, or **grounded**, and the reasons under it. The player
  may fly her with faults; the list says what each fault costs.
- **JK9. Noise** [A]: a take-off or vertical landing is loud for people and animals near (a short mood note for those trying to sleep;
  animals near the pad may bolt, as the game's loud events make them). A supersonic pass over a neighbour's town is something they notice.
  Each sound that matters has a sign to see. Graded **low**.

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
  rescue follow. Graded **high** (a person lost through no order of the player's): setting **"Downed pilots may be captured"**, **off** by
  default. Off, the site simply waits until its days run out, and then the pilot walks home hurt.
- **JK15. The helmet** [A]: worn apparel that shows her sensors' picture; without it she flies, and the all-round view and night runs are
  not available. A small, real detail; whether it is worth an item is card `f35-helmet`.

## Her wreck

- **JK16. A wreck is a place** [A]: where she fell, on land or in shallow water, a site holds what survived. Parts, stores and her skin may
  be recovered; the low loader may carry her home whole if enough is left ([the low loader](vehicle-low-loader.md)).
- **JK17. A prize** [A]: a faction that holds the wreck for some days learns from it, through the knowledge kit, by a new way of learning,
  "from a wreck". What it learns: her signature against **its** radars is lessened for good (they know what to look for), and it may in
  time build parts of its own. The player may deny it by recovering her, or by destroying the wreck (a strike on it counts). In deep water
  only a vessel that can reach the depth may recover her (the submarine's and working boats' records). Graded **high**: setting **"A lost
  jet's secrets can be learned"**, **off** by default. The same holds the other way: a wreck of theirs teaches us.

## Fuel in the air, and getting one

- **JK18. Tanker** [A] (hub row JT15): the Osprey's tanker kit passes fuel to her probe, between places or circling over home. The load screen
  counts a planned top-up in her reach only when a tanker is assigned to the flight.
- **JK19. How one is got** [A]: built at home from parts by role after her research, as our other aircraft are. Whether one may also be bought
  whole, from whom, and at what standing, is card `f35-get`. The history parallel: real F-35s are sold only to trusted allies, with the
  seller keeping hold of spares and software [C]; a seller who can ground a buyer's jet by withholding parts is a diplomacy lever
  ([client states, wars and diplomacy](client-states-wars-diplomacy.md)).
- **JK20. Her colours** [A]: her real greys as the default paint, and a House D'thorga scheme as a choice (card `f35-colours`). A bright
  scheme does nothing to radar; the skin under it is the same.

## Risk and settings

| Behaviour | What can be lost | Grade | Setting, default |
| --- | --- | --- | --- |
| Skin and parts wear by use | Readiness, seen coming, mended | Low | On with her |
| Noise | A little mood; a startled animal | Low | On with her |
| The pilot ejects and is hurt | Health, mended | Medium | On with "Aircraft can be shot down over a map" |
| Captured pilot | A person | High | "Downed pilots may be captured", off |
| A wreck teaches a faction | Stealth against that faction, for good | High | "A lost jet's secrets can be learned", off |

## Other factions

Their jets need the same ground and wear the same way, counted on the lite tier as figures on the town's record, not as running machines. A
town with no pad or strip keeps no jet. Their downed pilots are people we may rescue, capture or return, with the standing each choice earns.

## Its cost

Wear is counted when a flight ends, not each tick. A pilot's site and a wreck's site are world objects with a timer. Nothing here runs each
tick.

## Who chose what

**The owner**: the jet; leaks and fire need no setting. **Agent proposals**: every row, the grades and the defaults. Open choices are cards
`f35-skin`, `f35-helmet`, `f35-get`, `f35-colours`, `f35-pilot-loss`, `f35-wreck-prize`.
