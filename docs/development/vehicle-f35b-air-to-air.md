# The F-35B in the air against aircraft (23 Dec 2026)

**Status (29 Dec 2026):** designed, rows JA1 to JA15 (JA15 added on the owner's answer of 29 Dec 2026); nothing is built. A part of [the F-35B's record](vehicle-f35b.md); its slice is `f35-s7`
in `config/designs/f35.json`. **Nothing of ours fights in the air today**: this is new ground.

Marks as in the hub: **[O]** owner, **[A]** agent's proposal, **[C]** general knowledge, **[code]** read in code.

## Read this first

- **She fights only what really flies** [A]. No enemy aircraft is invented for her to shoot. Today that is: air assaults flown from a town's
  kept airfield (faction attacks, FA46, built), look-see flights by other factions' aircraft, raiders' aircraft over a map, and helicopters
  from a town's motor pool (FA37, built).
- **That is enough for a first slice and thin for a whole role.** A rival air force waits on faction attacks' slice `fa-s7`. **The owner
  chose the first part, then see** [O, card `f35-air-to-air-depth`, 23 Dec 2026]: JA1 to JA11 are built, and JA12 to JA14 are held.
- **Meeting a raid in the air is allowed by the storyteller's rule**: the player's own defences may thin a raid or turn it back on its way in.
  She never cancels a raid that was not flying.
- **Who sees whom first decides most fights**, and that is sums on what each side carries and emits. The missile's own hit is a weapon's shot,
  like any in the game.

## The four questions

| Question | Answer |
| --- | --- |
| **What does it let the player do?** | Meet an air assault before it lands; keep a watching aircraft away; guard a transport on its way; chase off an aircraft over the map |
| **What does it stop?** | Enemy aircraft arriving untouched unless a ground battery is in the right place |
| **What does it change?** | Warning matters: a radar that sees a raid forming buys the minutes a scramble needs. A jet kept armed and fuelled on its stand is a choice with a cost |
| **Who outside notices?** | The faction whose aircraft are lost (they are gone from its real pool); its allies; the people under the fight; the gazette |

## Jobs

- **JA1. Guard the home sky** [A] (autonomous aircraft, UA13, with a pilot): she circles a chosen point at height for as long as her fuel
  allows, and turns to meet any aircraft not answering as a friend that her sensors or home's radar report.
- **JA2. Stand ready** [A]: armed, fuelled and crewed on her stand, she leaves by herself when a raid by air is reported inside the reach her
  fuel allows. The stand shows "ready: leaves in 40 s". Keeping her so wears her pilot's day; it is an assignment, as a shift is.
- **JA3. Meet it** [A]: an order from the world map on any flight we can see. She flies to where it will be, not where it is.
- **JA4. Escort** [A] (UA16): she keeps station on one of our aircraft and meets what approaches it.
- **JA5. Over a map** [A]: an enemy aircraft in the air is a target for her gun pod and short-range missiles, by a pass at it (attack runs,
  AR27). Misses do not fall on the ground beneath as hits.
- **JA15. Air targets both ways with potemkinvillager's aircraft** [O, card `pv-air-targets`, 29 Dec 2026: "Both ways, when the F-35B's
  air to air is built"]. His helicopters' air-to-air missiles pick targets by his own aircraft classes, so they cannot see our aircraft
  in the air, and JA5 cannot see his. In this slice each side's aircraft in the air count as targets for the other's air weapons, only
  while his mods are active. Also offered: both ways now, as its own slice (for a while it would only make ours targets for his); keep
  them apart ([his updates of 29 Dec](potemkinvillager-updates-2026-12-29.md), PV6).

## How a meeting is settled

- **JA6. Between places, by steps** [A]. A meeting is worked out in short steps of game time between two flights on the world map:
  1. **Who sees whom**: each side's sensors against the other's radar cross-section and heat as they are at that moment
     ([signature and sensors](vehicle-f35b-signature-sensors.md)), with jamming and silence counted. Home's radar and the links may see for
     her.
  2. **Who may shoot**: a missile needs its target inside its reach, and its seeker needs what it homes on: a radar missile a track, a heat
     missile heat.
  3. **The shot**: one roll per missile, as every weapon's shot in the game is one roll, with its chance set by sums (distance against
     reach, the target's flares, jamming and turn, through the lure rule that exists [code: `LureRule`]). **This is the one place dice
     remain**, because the game holds no finer fact to decide it from.
  4. **The hit**: harm to real parts of a real aircraft, then the same rule that decides whether any aircraft stays up between places
     [code: `AirCombatRule.StaysUp`].
- **JA7. What the other side does** [A]: an aircraft that learns it is hunted may turn back (a transport), press on (an assault with a will
  to), or fight (one that is armed). Its choice comes from what it carries and its faction's temper, not from the player's convenience.
- **JA8. A raid thinned** [A]: each aircraft shot down or turned back is gone from the raid that arrives, with the people aboard it, and from
  its town's pool. Survivors of a downed transport may become a small group on the ground where it fell, if a map is opened there.
- **JA9. The report** [A]: a letter says what was seen, by which sensor, what was fired and what was seen to hit (honest fog, JS15).

## Her weapons against aircraft

- **JA10.** AIM-120 inside or outside, radar-guided, long reach; AIM-9X on the outer rails only (so carrying it costs stealth),
  heat-guided, short; the gun pod ([stores](vehicle-f35b-stores.md)). Reaches are authored at the game's scale [A].
- **JA11. Firing gives her away** [A]: a bay door opens (JS3), and a radar missile needs her radar on or another's track by link.

## Later, with a rival air force (held)

- **JA12. Factions that fly patrols and escorts of their own**, drawn from real pools (slice `fa-s7`).
- **JA13. Holding the sky over a region** as a standing thing others notice ([territories](territories.md); hub row JT28).
- **JA14. Ground batteries and aircraft working together**: our own batteries hold fire where she is fighting, by the air zones' rules.
- **potemkinvillager's air-to-air missiles** (added 29 Dec 2026) are not held with these: the owner's answer put them in the first
  part, as JA15.

## Risk and settings

| Behaviour | What can be lost | Grade | Setting |
| --- | --- | --- | --- |
| A fight between places can lose her and her pilot | Both, far from home | High | **"Aircraft may fight in the air"**, **on** [O, card `f35-air-fight-default`, 23 Dec 2026, against the high-risk rule's "off"]; off, her air to air orders are shown greyed with the reason |
| Standing ready launches her without an order | Fuel; and, as the first row starts on, the jet and her pilot with no order given that day | High | Her own switch, per aircraft, off until set: the player asks for it, jet by jet |

**Because fights start on** [A]: an order to meet a flight says first what is known of it (its kind, whether it is armed, how far from home the
meeting would be) and what may be lost. An aircraft of ours with no weapons against aircraft never turns towards a fight by itself: it goes
round or home.

## Other factions

The same rules both ways. A faction's armed aircraft may meet ours on the same sums, while the setting is on, as it is from the start. A faction never learns where
she is except by its own sensors and listeners.

## Its cost

A meeting is worked out only while two flights are within reach of each other, in steps of 250 ticks between places. Over a map, a pass at
an aircraft costs what a run costs. Nothing runs when nobody hostile is flying.

## Who chose what

**The owner**: all four roles designed, strike built first; and by card on 23 Dec 2026, the first part and then see, and fights in the air on from the
start. **Agent proposals**: every row, and the grades. Nothing here is still open.
