# Fire, smoke and bad air: people, animals, insects and vehicles take notice (2 Dec 2026)

**Status (2 Dec 2026):** built in D'thorga Framework 0.403.0 and D'thorga Medical 0.43.0, not yet tested in game (rows 981 to 985). Not
built: a flare-up when a starved room is opened, and airway burns and eschar for animals (both in `config/decisions.json`).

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

### Animals and insects (Medical)

- **Animals** take lung injury, carbon monoxide poisoning, burn load and burn shock as people do, and our acute smoke condition when Combat
  Extended's is not running. **Small ones first**: uptake follows body size to the power of minus a quarter, between half and twice a
  person's. That is our use of Kleiber's quarter-power scaling, the reason miners carried canaries (general knowledge; no source checked for
  this record). For burn shock their age counts as the same share of an 80-year life.
- **Insects** take the acute smoke condition alone, at 0.4 of a person's rate, from smoke past 0.1 or used-up air past 0.3, whichever is
  worse (authored). Insects carry no oxygen in their blood, so carbon monoxide itself hardly touches them; it stands here for used-up air.
  It applies beside Combat Extended too, since its own condition leaves them out. They hold their hive and do not flee.
- **Switching the animals' setting off** takes burn load and burn shock off them at the next look; lungs and blood heal as usual.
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

## What a next game would need

The rules are game-free (`BadAirRule`, `FireAirRule`, `CreatureExposureRule`). Another game needs a reading of its smoke, and its own
question of the kind "is this place too dangerous for this person".
