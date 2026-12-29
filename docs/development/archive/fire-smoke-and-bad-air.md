# Fire, smoke and bad air: people, animals, insects and vehicles take notice (2 Dec 2026)

**Status (3 Dec 2026):** built in D'thorga Framework 0.403.0 and D'thorga Medical 0.43.0, with airway burns and eschar for animals in
Medical 0.44.0 and [the flare-up](#the-flare-up-framework) in Framework 0.405.0, 1020 and 1023). Not built: the ideas under [Where it could go next](#where-it-could-go-next).

## Where it came from

The owner, 2 Dec 2026, four things in one message:

1. Someone going to beat out a fire "will come careening towards it with a vehicle (that they are authorized to drive without my direct
   supervision) and park RIGHT IN THE FIRE, SUICIDALLY."
2. "Insects and perhaps other animals are not affected by the smoke and other secondary (plus tertiary, etc.) effects of fire."
3. "My colonists will often go DIRECTLY into smoke-filled rooms, suicidally, just to get to valuable items like insect jelly. I'm not sure
   if that last one can be designed around with performance in mind."
4. "Should fire starve itself when there's too much smoke?"

**Why each happened** (the game's and the mods' code, read 2 Dec 2026):

| What | Why |
| --- | --- |
| Vehicles parked in fires | Vehicles at Work picks every stopping place through one test (`WOR.Lots:Clear`), which looks at other vehicles and never at fire |
| Insects and animals unharmed | Our burns and smoke stopped at people. Combat Extended's smoke inhalation reaches animals but leaves insects out: they only wander confused |
| People walking into smoke | The game asks how dangerous a region is for a pawn before most work, and counts heat, cold and vacuum only. Hauling, mining, building and repairs do not even ask that |
| Fires never starving | The game starves fires in vacuum and nowhere else |

## The answer to the fourth question

**Yes, with one correction: smoke does not put a fire out, a lack of air does.** In a closed room the two come together, because the fire
that fills the room with smoke is using up its air. So the fire starves by the air it has used. The smoke and the carbon monoxide stay
behind after it is out, which is the dangerous part.

**Why the room's gas and not the smoke itself.** The owner had thought of starving fires by their smoke, for performance, and on hearing how it
was built: "we'll see how this bad air works out instead" (2 Dec 2026). The room's carbon monoxide is one number per room that the Framework
already works out, and each fire looks it up when the game updates it, every 150 ticks. Smoke is kept cell by cell, and Combat Extended's is a
thing on each smoky cell, so judging a room by it means adding them up. Smoke is the fallback where our carbon monoxide is switched off.

## The four questions

- **What it lets the player do:** smother a fire by shutting the doors on it; smoke out an insect hive; send someone in a sealed helmet
  for the jelly.
- **What it stops them doing:** nothing they order. Left to themselves, people no longer go into bad air for ordinary work.
- **How it changes the way they play:** opening a door to a burning room feeds the fire and airs the room; shutting it starves the fire
  and traps the gas. A barn fire is now a danger to the animals in it, not only to the barn.
- **What outside notices:** colonists and animals (they keep out and get out), insects (they choke), Vehicles at Work's drivers (they park
  clear), the smoke alarm (it now senses Combat Extended's smoke), and an alert that shows the places with bad air.

## As built

### People keep out of bad air (Framework)

- **`MapComponent_PhobosBadAir`** looks every 120 ticks, only at rooms that hold carbon monoxide and at the smoke clouds there are, and
  lists the regions at or over a limit: **smoke 0.2** of a full cell, averaged over the region, or **carbon monoxide 0.25** of a full
  room (authored, `PhobosGasRulesDef`). Smoke is Combat Extended's where that runs, otherwise the game's, and the game's counts only in
  rooms a fire has put carbon monoxide into, so a smoke grenade stays cover.
- **It counts only what harms someone**: carbon monoxide and the game's smoke while D'thorga Medical's settings for them are on, and
  Combat Extended's smoke while its smoke effects are on. With neither, nobody avoids anything.
- **`Region.DangerFor`** (a postfix) answers "deadly" for such a region, for a pawn that breathes and whose mask does not stop it. The
  game's own rules do the rest: hauling, work, meals, beds and recreation there are passed over, and an order still goes.
- **Ordinary work that asks no danger question** (`WorkGiver_Scanner.MaxPathDanger` answering "deadly": hauling, mining, building,
  repairs, plant cutting and others) answers "some" while there is bad air on the map. Firefighting, doctoring, wardening, childcare and
  anything marked an emergency are left as they were.
- **Getting out**: anyone caught where the air is a quarter past a limit leaves at a sprint for the nearest good region, by a job giver in
  the game's constant think trees for people and animals. It leaves out anyone on an order, beating a fire, helping or carrying someone,
  already on their way out, or with a raid or a visit to follow. Someone with no way out is looked at again after 250 ticks.

**The cost, since the owner asked:** with no bad air on any map the whole thing is one comparison where the game asks. With bad air it is
one dictionary lookup, and what each pawn's mask stops is kept for 250 ticks. Nothing is worked out per cell or per item. The game's
reachability memory is cleared when the list of regions changes, as the game does when a door is built. Not yet measured in play.

### Fires run out of air (Framework)

- A postfix on **`FireUtility.GetEffectiveVacuumForFire`**, the game's own answer for vacuum: the larger of the two counts.
- **There is still no oxygen model** (the owner's rule for gases, 4 Nov 2026: additive only). The room's carbon monoxide stands for the air
  its fires have used: no effect up to 0.6 of a full room, none left at 1 (authored). By the game's own growth and loss, a fire of a fully
  flammable thing stops growing at about 0.72 and shrinks past it.
- A fire in a wall or a doorway draws on the best air beside it, so one facing outdoors never starves.
- Where our carbon monoxide is switched off, the smoke at the cell and how enclosed it is stand in.

Real flaming combustion stops at around 15% oxygen in the air (general fire science; no single source checked for this record). The figures
above are authored for play and are not derived from it.

### The flare-up (Framework)

Framework 0.405.0, 3 Dec 2026. **The owner's answer on D'thorga Companion's Decisions page**, to "Should opening the door on a starved, hot
room make it flare up (a backdraught)?":

| Option offered | What it was | |
| --- | --- | --- |
| No flare-up | Opening the door only airs the room and feeds the fire (as it was) | |
| **A flare-up, with a warning first** | Smoke puffs round the door of such a room and its inspect text says so; opening it then can burst. Its own setting | **Chosen** |
| The same, off by default | A harsher option for those who want it (the agent's lean, as it can kill someone who opens a door by themself) | |

- **When a room is ready**: its carbon monoxide is 0.65 of a full room or more, and it is at 80 degrees or hotter. The fire need not still be
  burning. By the game's own figures (`Fire.DoComplexCalcs`) and ours, a fire adds about 160 degrees for each full room of this gas, before what the walls
  and roof lose, so a starved room is hot enough while it burns, and cools below 80 within hours (worked out from the code, not seen in play).
- **The far side must have air**: less than 0.4 of its own used up, and not space. A door between two starved rooms does nothing.
- **The warning**: every 120 ticks such doors are listed while shut. Smoke puffs round them, their inspect text says why, and the alert
  **Starved fire behind a door** names them [A: the alert is beyond what the option said, as a puff is easily missed]. A door bursts only once it has
  warned for 600 ticks, about 14 game minutes [A].
- **The burst**: on opening, a chance of 0.4 at 0.65 of the air used, rising to 0.9 with none left. A flame explosion at the door, reaching 1.9 cells
  to 4.9 (a room of 120 cells or more), 12 damage to 24, stopped by walls. It lights what will burn, on both sides. Seven tenths of the
  room's carbon monoxide burns with it, so it cannot happen again at once, and what fires are left have air again. A message says what happened.
- **If it does not burst**, the door has been opened, the room airs, and the warning starts over once it is shut.
- **Whoever opens it sets it off**: a colonist, an animal, a visitor, a raider who can. Nobody is blamed for it.

**What a real one is**: in experiments for NIST by Fleischmann, Pagni and Williamson (University of California, Berkeley), a closed
compartment was left full of hot unburned gas, then opened; air flowed in under it, the mixture lit, and a fireball came out. They report that unburned fuel past
about 15% of the gas by mass was needed ([Quantitative Backdraft Experiments, final report, NIST GCR 94-646](https://www.nist.gov/node/605871);
their 1994 conference paper says 10%. Read as abstracts through a search, not in full). **Simplified**: ours bursts at once, where a real one waits for the air to reach
something that lights it; carbon monoxide stands for the unburned gas. No figure of ours is taken from theirs.

**The four questions.** *Lets* the player turn a shut burning room into a trap, or wait one out; *stops* nothing; *changes* how a shut-in
fire is ended: wait, air it through the roof, or send one person in clothing that resists fire; *noticed by* whoever stands there, the things in reach, and
D'thorga Medical, whose burns, throats and burn shock follow from it.

**Risk: high** [A]: it can badly burn or kill a colonist who opens a door by themself, a firefighter above all. The rule would start it off; **the
owner chose it on**. Its setting: **Opening the door on a starved fire can make it flare up**, General, Gases, and it needs fires to run out of air.

**Cost**: with no room gas on a map, one count every 120 ticks. With some, a look at the doors of rooms past 0.65 only, and a puff of smoke
at each such door every 40 ticks. A door being opened costs one count. Not measured.

**Limits**: breaking down a wall or a door, or a door that burns through, does not set it off. With our carbon monoxide switched off (Where gases
come from: never the framework's own) there are none. Nothing is saved, so after a load the warning runs again first. A door mod whose door
writes its inspect text without the game's shows no line there, but still puffs and is in the alert.

### Animals and insects (Medical)

- **Animals** take lung injury, carbon monoxide poisoning, burn load and burn shock as people do, and our acute smoke condition when Combat
  Extended's is not running. **Small ones first**: uptake follows body size to the power of minus a quarter, between half and twice a
  person's. That is our use of Kleiber's quarter-power scaling, the reason miners carried canaries (general knowledge; no source checked for
  this record). For burn shock their age counts as the same share of an 80-year life.
- **Insects** take the acute smoke condition alone, at 0.4 of a person's rate, from smoke past 0.1 or used-up air past 0.3, whichever is
  worse (authored). Insects carry no oxygen in their blood, so carbon monoxide itself hardly touches them; it stands here for used-up air.
  It applies beside Combat Extended too, since its own condition leaves them out. They hold their hive and do not flee.
- **Burned throats and tightening limbs** (Medical 0.44.0; the owner's answer of 3 Dec 2026, "Yes, with the operations for animals too",
  over the agent's lean of leaving them to people). The same rules as for people, on every animal with lungs, wild ones too. **Both
  operations are ordered by the player**: the doctors queue them by themselves only for people. So a message names one of the player's own
  animals when it gets either, as nothing else would: the game's alert for a life in danger watches people. A breathing tube stays
  people's. **Risk: moderate** [A]: hours of warning for the throat, and about half a day for the limb. The animals' setting covers it.
- **Switching the animals' setting off** takes burn load, burn shock and eschar off them at the next look; lungs, throats and blood heal
  as usual.
- **The void's creatures and mechanoids** are left out: nothing says they breathe.
- An animal's toxic environment resistance is its body's, not a filter's, so it stops none of this.

### Vehicles at Work (Framework, tie-in VW9)

- **No stopping place within 10 cells of a fire** (a postfix on its one test; `FireGround`, marked at most once a second and only when
  asked). With nowhere clear, its own rule has the colonist walk.
- **A place that catches fire on the way** is changed for another (a postfix on its 30-tick look at each trip). A commute with no other
  place stops where it is, if that is clear; a haul with none keeps its place.
- A depot bay near a fire is not "home" until the fire is out. Our own gathering and supply runs use the same test.

## The risk, graded

- **Keeping out of bad air: low.** Work in a smoky room waits, and an alert says where. On by default, with its setting.
- **Fires running out of air: low.** It only weakens fires. On by default, with its setting.
- **The flare-up: high.** It can kill whoever opens the door. On by default by the owner's choice, with its setting and its warning.
- **Animals and insects: moderate.** The player can lose several animals in a barn fire over an hour or so in game, with smoke in view and
  the animals running for the door. On by default, with its setting.

The grades are the agent's, for the owner to confirm. The vehicle change puts nothing at risk and has no setting.

**Agent choices, for the owner to revise:** the limits, the 10 cells, the insects' rate, keeping people inside their allowed area when
they get out, and leaving fleeing to people and animals.

## Known limits

- **A vehicle's way may still cross flames.** Vehicle Framework's pathfinder knows nothing of fires. A vehicle already parked is not moved
  when a fire comes to it.
- **Sleepers do not wake** to leave. Carbon monoxide gives no warning; the smoke and carbon monoxide alarm does that job.
- **Someone whose allowed area is all bad air stays**, as with the game's heat and vacuum.
- **While there is bad air on a map**, the ordinary work named above also keeps out of deadly heat and vacuum there.
- **Work another mod adds** with its own "any danger" answer may still send someone in; they then turn round and leave.
- **Engine exhaust in a closed room** counts as used-up air too, since it is the same gas.
- **Other factions' people** keep out by the game's same question, except while a raid or a visit leads them.

## Where it could go next

**Ideas only, nothing built or decided** (2 Dec 2026). The owner: "Maybe we can even expand from it in other ways, actually", and yes to
writing these down. All five are the agent's proposals. **Agent lean: wait until the owner has seen a few fires with this version**, since its
limits are authored and may move, then tox gas first. Each needs its four questions and its risk graded before it is built.

| # | Idea | What it would reuse | What it still needs |
| --- | --- | --- | --- |
| BA1 | **Tox gas as bad air**: people keep out of it and get out of it | The region list, the danger answer, the way out and the alert | A third reading and limit, through the filter mask rule; a look at what the game and other mods already do about it. It is often outdoors, where the list has hardly been needed, so its cost must be looked at |
| BA2 | **Workshop fumes and hydrogen**: a badly aired workshop is a place people will not work in, and the alert says why | The same, once those gases exist | The gases and the vents of [ventilation and hydrogen](../machines-and-chemistry/ventilation-and-hydrogen.md), which the owner deferred on 7 Nov 2026. Without vents the only answer is an open door |
| BA3 | **Smothering a fire on purpose**: a system floods a sealed room with carbon dioxide or another inert gas | `FireAirRule` and the room gases; the way out for whoever is inside | A room gas of its own that starves fire and suffocates people, a building with a refill, an alarm before it goes off. **High risk: it can kill everyone in the room**, so by the owner's rule its automatic release starts off |
| BA4 | **Smoking out raiders**: enemies holed up in a closed room break for the door | The way out, which today leaves out anyone with a raid to follow | When a raider gives up the raid's orders for air, and what they do once out. It touches combat, so it needs its own setting |
| BA5 | **Stale air in old, sealed places**: ancient vaults and deep caves are foul until opened up | The room gases, the alert, sealed helmets | What fills such a room when the map is made, and a sign of it before anyone walks in. It must not break the owner's rule of no oxygen model: the foul air is a gas that is there, never oxygen that is missing |

## What a next game would need

The rules are game-free (`BadAirRule`, `FireAirRule`, `FlareUpRule`, `CreatureExposureRule`). Another game needs a reading of its smoke, and its own
question of the kind "is this place too dangerous for this person".

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X8: a real exposure written into the patient's chart, tied to the incident that caused it.
