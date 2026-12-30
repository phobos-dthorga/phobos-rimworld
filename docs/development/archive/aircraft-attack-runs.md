# Attack runs and sorties, for any aircraft of ours (23 Dec 2026)

**Status (28 Dec 2026):** slice `ar-s1` is built (Framework 0.876.0, Vehicles 0.173.0): the run kit and the gun line, AR1 to AR19 ([what was built and what differs](#what-ar-s1-built-and-how-it-differs-from-the-design)). **`ar-s5` is built** (Framework 0.879.0 and 0.879.1, Vehicles 0.174.0 and 0.175.0, Patches 0.67.0): the Osprey's belly minigun flies the gun line, so does a fixed .50 nose gun as a new upgrade, guns are filled by many hands, and the drop pass is laid on the same placer ([what was built](#what-ar-s5-built-and-how-it-differs-from-the-design)). **`ar-s2` is built** (Framework 0.919.0): rockets, plain bombs, fire bombs, cluster bombs, guided bombs and missiles at a radar, AR20 to AR25, flown with test loads until an aircraft carries its own ([what was built](#what-ar-s2-built-and-how-it-differs-from-the-design)); its missile finds radars that are buildings since Framework 0.944.0 ([how](#radar-buildings-found-by-the-missile-framework-09440)). **`ar-s3` is built** (Framework 0.922.0): the sortie, with its reach drawn on the world map, the fuel for the time over the place chosen before she goes, and the point she circles picked where the place is open, AR28 to AR34 ([what was built](#what-ar-s3-built-and-how-it-differs-from-the-design)). **`ar-s4` is built** (Framework 0.923.0): an aircraft can be shot down over a map, and glides, is pointed at open ground and slides to a stop, AR35 to AR40 and AR45, behind its setting, which starts on ([what was built](#what-ar-s4-built-and-how-it-differs-from-the-design)). **`ar-s7` is built** (Framework 0.947.0): what a raiders' aircraft leaves when it comes down, and runs in the dark, [AR47 and AR48](#two-answers-of-28-december-2026-framework-09470). AR26, AR27, AR43 and AR46 are designed, not built. **The owner answered its six cards the same day** ([the answers](#open-questions-as-cards)). This is tracker row MV10 (attack runs, damage and fire on a
shoot-down, an emergency landing, wobble), designed as a shared kit in D'thorga Framework. Its slices are in `config/designs/ar.json`, and what is
still open is a card on the Decisions page (`ar-` ids). Its first user is [the F-35B](../aircraft/vehicle-f35b.md).

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[S]** another
named source; **[C]** general knowledge; **[code]** read in our code or another mod's, in our own words. **Not seen**: nothing here was watched
in the running game by the agent.

## Read this first

- **Each kind of weapon gets a run of its own** [O]. Cannon, rockets, plain bombs, incendiaries, cluster bombs and guided weapons are each
  aimed, released and previewed differently.
- **The preview and the burst use the same figures** [A, from the study]. What the placer draws is where the weapon will land: the strip of
  fire, the oval of bomblets, the line of shells. That honesty is the detail the owner admires in potemkinvillager's aircraft, and it is the
  first rule here.
- **Inspired by his aircraft, in our own code, pictures and words** [O]. No licence was found in his three mods, so we take ideas only: no
  code, no Def, no picture, no text. His names stay his; ours are our own.
- **Our flight has no attack run today** [code]. The nearest thing is the cargo drop pass, which is the pattern this is built on.
- **Nothing shoots one of our aircraft down over a map today** [code]: flight controls and the airframe are judged only between places. This
  record adds that, graded **high** risk, with a setting that **starts on** by the owner's word.
- **One order sends her away**: "Fly a mission" (aircraft orders, AO1). This record says what she does when she gets there. It adds no second
  order.
- **A fast jet does not fit on a home map.** A run may start and end beyond the map's edge, and the time spent out there is counted honestly.

## The owner's choices

By question card, 23 Dec 2026. Every option offered is listed.

| Question | Options | Answer [O] |
| --- | --- | --- |
| **Where attack runs are designed** | Their own shared record · Inside the jet's record | **Their own shared record** |
| **Ordering an attack run** | Pick the target, she plans it · Draw the line yourself · Both, by a toggle | Their own answer: "We should take inspiration from the author, `potemkinvillager`, when it comes to his mods and framework(s) but instead, use our own graphics and if possible, unique code. He does his attack runs in such a lovely manner" |
| **A strike where no map is open** | Settled by sums on the town's record · Open maps only · Open the map for the strike | Their own answer: "Adapt the Sortie feature from the previously mentioned author but in our own style and code" |

And by the Decisions page, the same day:

| Card | Answer [O] | Against the agent's lean? |
| --- | --- | --- |
| `ar-friends`: our own people in a run's footprint | **Warn only** | Yes: the lean was to ask once |
| `ar-duds`: bomblets that fail to go off | **Yes, behind a setting, off** | No |
| `ar-map-opens`: a place with no map yet | **Yes, asking each time** | No |
| `ar-speed-miss`: a fast aircraft without Combat Extended | **A share that follows her speed** | No |
| `ar-shot-down`: where the setting starts | **On** | Yes: the lean was off, by the high-risk rule |

And on 28 Dec 2026, about what `ar-s2` and `ar-s3` had built:

| Card | Answer [O] | Against the agent's lean? |
| --- | --- | --- |
| `ar-target-light`: may a person on the ground carry a light for guided bombs | **Aircraft only** | Yes: the lean was a light to carry |
| `ar-over-hours`: the times to choose from over a place | **1, 2, 4 or 8 hours**, as built | No |
| `ar-bomblet-picture`: an unexploded bomblet's picture | **A painted one**, with the next paid pictures | No |
| `ar-seeker-friends`: may an anti-radar missile whose target falls silent turn to a radar of somebody who is not your enemy | **Any side's but yours**, as built. Their own answer: "How do these work in real-life? Because my understanding is that anyone is fair game"; real ones agree ([how](#what-a-real-anti-radar-missile-does)) | No |

And three notes the same day, which shaped the kinds below: "Potemkinvillager does it differently whether you are using like cannons or say,
cluster bombs"; "It even differentiates differences between incindiary weapons and regular bombs"; "Oh yeah, rockets are again different! He
takes very close attention to detail."

Earlier choices this stands on: "we build on neither. We simply learn where we can from said, named, mods because I wish to go our own, more
improved, route" (18 Nov 2026); attack runs "planned by the owner all along" (19 Nov 2026); original wording "so it doesn't look like we are
doing a 1-on-1 copy" (9 Dec 2026).

## What was studied

potemkinvillager's Close Air Support (A-10 and Su-25), Harrier VTOL and EA-6B Prowler ship their source in the mod's own folder. An agent read
it on 23 Dec 2026 (builds dated 15 to 19 Dec 2026) with the players' Workshop comments, and summarised it in its own words. What it found, as
the player meets it [code, not seen]:

- **Every weapon has its own button**, which opens a placer. One press, with an optional drag to point the run; the rotate keys turn it.
- **The aircraft flies nearly the same path for every kind**: a join from its circle, a straight lead-in, the run, a straight run-out, then it
  circles again or repeats. **What differs is how the player aims, when the weapon leaves, the pattern on the ground, the preview's shape and
  what the burst does.**
- **The preview stays drawn until the last weapon is away**, and dims what has been fired.
- **Refused, with the reason at the mouse**: too close to the edge, under a mountain roof, no room to pull away. **Friendly people and
  buildings only warn**, in yellow, with a count.
- **A sortie** sends an aircraft to a place on the world map, where it arrives flying, circles a chosen point and takes every order it takes at
  home. It goes home on an order, when its main weapons are spent (a toggle, on by default) or at bingo fuel. It never lands away. Range rings
  on the world map show how far it can go and still fight.
- **What players said**: praise for the flight and the return-to-base mode; cannon runs are hard to line up on moving targets, and several
  aircraft at once need too much steering; aircraft were thought too easy to shoot down.

**Three of our records were behind his current builds**, and are corrected by this one: his cannons now use a gun line (the
[modern military vehicles](modern-military-vehicles.md) record says nothing uses his strafe run); his fuel rule asks for 3,600 ticks over the
target, which his text calls a minute (ours said "an hour"); and a sortie can now open a place that has no map yet. He has also put back his
own fuel check for 1.7, so our small patch `SortieFuel` may now repeat his: that is a look for its own session, not part of this design.

## The four questions

| Question | Answer |
| --- | --- |
| **What does it let the player do?** | Aim an aircraft's weapons at the ground along a line they choose, see beforehand exactly what will be hit, and strike a place far away without marching there |
| **What does it stop?** | Aircraft weapons used as hovering turrets; strikes with no cost in fuel, stores or risk; an aircraft that soaks every hit and flies on |
| **What does it change?** | Fights near home gain a direction: where the run comes from matters, for hitting and for being hit. Anti-aircraft guns matter, ours and theirs |
| **Who outside notices?** | Everyone under the run, friend or not; the faction struck, and its neighbours; whoever hears or sees her pass; the gazette; the colonists who must rearm her |

## Ordering a run

- **AR1. One button per weapon** [A]. Each gun and each kind of store aboard has its own button on her bar, named for the weapon (a gun's names
  its calibre, by the vehicles' rule). She must be flying; on the ground the button is shown greyed with its reason, never hidden. The same for
  no rounds, no pilot, or a weapon whose part is broken.
- **AR2. Placing** [A]. One press places the run where the mouse is, coming from the direction she can join soonest. Press and drag points it
  at any angle. For bombs, the drag's length also stretches the gap between releases. **By keys as well**: arrows move it a cell, the rotate
  keys turn it by 15 degrees, Enter orders it, Escape leaves. A weapon that needs a target (AR16, AR17) is placed on the target instead.
- **AR3. Hovering the button shows an example** ahead of her nose, before any press, so the player learns each kind's shape by looking.
- **AR4. The preview is the truth** [A]. It is drawn from the same figures the release and the burst use, by one function both call, and a
  test holds the two together. It shows:

  | Part | What is drawn |
  | --- | --- |
  | Where she comes from | The lead-in, with marks that move in her direction, and where she joins it |
  | Where the weapon leaves | A line across her path with the word for it: "guns open", "release" |
  | Where it lands | The kind's own shape (AR10 to AR17): a line of cells, an oval per pair, a disc per bomb, a strip of fire, an oval of bomblets, a ring on a target |
  | The order of firing | A light running through the aim points first to last; what has been fired dims |
  | Where she goes after | The run-out and her turn away |
  | Friends in it | Each of our people, guests, prisoners, animals and buildings in the shape is outlined, with a count beside the mouse |
  | Why not | The whole run in the refused look, with the reason in words |

  Colour is never the only sign: a refused run is hatched and says why; friends are outlined and counted.
- **AR5. The run stays drawn until it is over**, whether she is selected or not, and can be switched off in the map's view settings.
- **AR6. What refuses a run** [A], each with its reason in words: an aim point under a mountain roof; a run that cannot be joined or left
  inside the fuel she has; a weapon with nothing to fire. **The map's edge refuses nothing**: she flies in from beyond it (AR9). A thin roof
  does not refuse: the weapon meets the roof, as the game's falling shells do.
- **AR7. Friends in the shape: warned, never asked** [O, card `ar-friends`, 23 Dec 2026: "Warn only"]. Our people, guests, prisoners, animals and
  buildings in the shape are outlined and counted, and **the press gives the order**: no question follows. So the warning has to be seen
  before the press [A]: the count stands beside the mouse in words ("3 of ours inside"), not in colour alone. They are counted once more as she
  rolls out on the line, and a message says so if more are inside than when the run was ordered; **Break off** (AR12) is there for it. She
  never holds fire for them by herself.
- **AR8. Several aircraft, one run** [A]. With several aircraft selected, one placed run is flown by each in turn, spaced so no two are on the
  line together. This answers the complaint that several aircraft take too much steering.

## Flying the run

- **AR9. The join** [A]. From her circle she turns once, steadily, to roll out on the line with the lead-in ahead. If she is badly placed she
  flies out to one side and turns back. **If her circle does not fit between the target and the map's edge, she leaves the map, turns outside
  it and comes back in on the line.** Time outside is real time at her speed; she can be seen leaving and returning. This is how a jet whose
  tightest circle is 30 cells attacks something 10 cells from the edge.
- **AR10. On the line** [A] she flies straight at the run's own speed and height. A weapon fires or leaves only while she is within the
  kind's limits of the line (degrees off its heading, cells to its side). Outside them she holds fire, **and what she held stays aboard**.
- **AR11. Pulling out** [A]: straight on for the run-out, then back to her circle, or round again with **Fly it again** ticked. Repeating
  stops when the weapon is empty, the run is refused, an order arrives, or she reaches bingo fuel.
- **AR12. Breaking off** [A]: **Break off** on her bar, any move order, or bingo fuel ends a run at once; a weapon already falling still falls.
- **AR13. How it is built** [A, code]. A saved overlay on ordinary forward flight, as the cargo drop pass is, and never a new flight state:
  a new state would touch every list of states (engines, judging, fuel, saving), and the pass already has the approach, the lined-up check and
  the go-round. The run has its own fuel phase (JT7 of the jet's record: every flight activity names one, and a test refuses one that does
  not), so a run at high power costs its real fuel.
- **AR14. A moving target** [A]. A run laid on the ground stays where it was laid. A run laid on a target (AR16, AR17, and the gun line by
  choice) is fixed when she rolls out on the lead-in, and the preview shows the fixed place. Leading a moving target by guesswork is not
  designed: his author tried it and took it out, and the honest answer is a longer line.

## The kinds of run

**A kind is data** (AR18): a run kind Def holds the figures below, and a weapon names its kind. Figures are authored [A] and set when each is
built, at our map scale; his are named only to show that the kinds differ.

| Kind | How the player aims | When it leaves | What lands | What the preview shows |
| --- | --- | --- | --- | --- |
| **Gun line** (AR19) | Press where the line starts, drag to point it; its length follows the rounds a pass may use | When her aim point reaches the line's start; stops at its end | Shells walking down the line at her speed, one cell wide | The line cell by cell, "guns open", cells and rounds |
| **Rockets** (AR20) | A point and a direction | Far out, so they are seen flying in ahead of her | Pairs, each further down the run, each rocket down its own pod's lane | An oval per pair, in firing order; no centre line |
| **Plain bombs** (AR21) | A point and a direction; the drag's length sets the gap | Before the aim point, by her speed and the fall | A stick: one bomb or a pair per release, centred on the point | A disc per bomb at its real blast size; the release line |
| **Incendiaries** (AR22) | As bombs | As bombs, lower | A small burst, then a front of fire that runs forward along her path | **The strip the fire will cover**, not a disc |
| **Cluster bombs** (AR23) | As bombs | Earlier and higher | The case opens in the air and throws bomblets over an oval lying along her path | **The oval**, and how many bomblets |
| **Guided bombs** (AR24) | One target or point each, up to what she can guide | Anywhere inside the bomb's reach of the target; no line over it | One bomb on its target | A ring at each target, and the reach she must be inside |
| **Missiles at the ground** (AR25) | A target the seeker can find (a radar that is on, a vehicle) | A long way out | One missile; if the target dies first, the seeker looks nearby | A ring on the target showing where the seeker may look again |
| **Side guns in a circle** (AR26) | A point to circle | While circling, as each gun bears | Fire into the circle's middle from the side | The circle, and the arc where the guns bear |

- **AR19. The gun line** [A]. The guns point ahead of her at a fixed distance. They open as that point crosses the line's start and close at its
  end. Rounds are spread evenly along the line, so more rounds a pass means a longer or a denser line (a choice on the weapon's widget:
  **short and dense / long and thin**). Shells come from above at her dive angle: a wall on her side of the impact shades the cells behind it,
  worked out from the wall's height and the angle, not a chance.
- **AR20. Rockets** [A]. A salvo size is chosen on the widget (**pair / half / all**). Each rocket flies from its own pod; its smoke trail is
  drawn. Rockets are fast and flat, so they do not use the bomb's slow fall.
- **AR21. Plain bombs** [A]. A bomb falls forward from where it left: the throw is her speed times the fall time, and the fall time follows
  from the run's height. No drag is modelled (the vehicles' rule), and the record says so. Release modes: **one, pair, all**. The plan is made
  for the bombs really aboard, so an odd last bomb falls on the centre line. Bombs leave the picture as they leave the aircraft.
- **AR22. Incendiaries** [A]. Flown low and level. The fire front starts just short of the impact and runs forward along her path, narrowing at
  both ends; each cell it reaches is fuelled and lit through the game's own fire. **Rain, snow and wet ground shorten the strip, and the
  preview shows the shortened strip**, because the weather is known when the run is placed. Roofed cells are not lit from above.
- **AR23. Cluster bombs** [A]. The bomblets' places inside the oval are worked out when the run is ordered, evenly spread with a fixed pattern
  turned to her heading, so the preview can show every one. Only some play their full sound, so forty bangs do not become noise; each still has
  its flash. **Bomblets that fail to go off and lie waiting** are a real thing [C], and are modelled behind a
  setting that starts off [O, card `ar-duds`, 23 Dec 2026]. How [A]: the fixed pattern says which ones fail, a set share and never a roll; each
  lies as a hazard anyone may set off by walking on it, drawn and named where it lies; a careful person clears them as a job.
- **AR24. Guided bombs** [A]. Laser guidance needs something lighting the target (her own camera or another aircraft; **aircraft only** [O, card `ar-target-light`, 28 Dec 2026], so never a person with a designator)
  and a clear line to it until the bomb lands: smoke and heavy weather break it, and the preview says "no line to the target" before the order.
  Satellite guidance needs the navigation signal ([the jet's sensors](../aircraft/vehicle-f35b-signature-sensors.md), JS13); without it the bomb falls as a
  plain bomb aimed by her computer, and is drawn so.
- **AR25. Missiles at the ground** [A]: the anti-radiation missile is the first, tying into [radar and air defence](../signals-and-defence/radar-and-air-defence.md)
  (RD18) and [electronic warfare](../signals-and-defence/electronic-warfare.md) (EW13): it needs a radar that is transmitting, and a radar switched off in time is
  missed. Seekers follow the missile kit's existing seeker and lure rules [code].
- **AR26. Side guns in a circle** [A]. For an aircraft whose guns point sideways (the C-27J's later gunship fit; a door gun on the Osprey): she
  circles the point at the radius her guns need. Not the jet's. **As it stands, 29 Dec 2026**: the C-27J's gun kit does this already for one gun: she circles left and
  fires into the circle, aiming by herself and over walls (Framework 0.966.0). Several guns at several reaches in one circle, and two targets at once, are designed
  for [the AC-130U Spooky II](../aircraft/vehicle-ac130u.md) (GS12, GS13), in slice `gs-s3` of her list; this row left the sketch `ar-s6` for it. **Built, 30 Dec 2026** (Framework 0.1008.0): any aircraft's Defs can take it.
- **AR27. Diving and air-to-air passes**: a dive kind is left room for and not designed; passes at aircraft are in
  [the jet's air to air record](../aircraft/vehicle-f35b.md#the-f-35b-in-the-air-against-aircraft-23-dec-2026).
- **AR18. Kinds are Defs** [A]: placer (line, point with direction, target, circle), lead-in, run-out, height, speed share, limits for firing,
  release distance or its rule, spacing across and along, how many a pass, the footprint's shape, and the fuel phase. A weapon's Def names its
  kind. Another aircraft, or another author's, takes a kind up in XML.

## Away: the sortie

Built on "Fly a mission" ([aircraft orders](aircraft-orders.md), AO1), which already designs the order, the fuel check and the circling.

- **AR28. Where she may go** [A]:

  | Target | What happens |
  | --- | --- |
  | A place whose map is open | She arrives over it flying, at the edge nearest her way in, and circles the point the player picks |
  | A place with no map yet (a faction's town, a site) | **She asks each time** [O, card `ar-map-opens`, 23 Dec 2026]: a line says the place's map will be opened, which may take the game a while, with **Go** and **Cancel**. On Go it is opened as walking in would open it, and she arrives over it. On Cancel she stays, and nothing is spent |
  | Our own colony, or a place we hold | Allowed: a mission over home is a mission |
  | An empty tile | Refused with its reason, unless something of ours or something found is there |

- **AR29. Reach, shown before the order** [A]. On the world map three rings round her, each a different line style and labelled in words:
  **there, fight, and home**; **there and home**; **one way**. They are worked out from the fuel and the load she really has
  ([stores](../aircraft/vehicle-f35b-stores.md)). Hovering a place gives the sum: fuel out, fuel over the target for the minutes chosen, fuel home, what is
  left.
- **AR30. Time over the target is the player's choice** [A]: buttons for 5, 10, 20 or 40 minutes of the game's time, each showing whether the
  fuel allows it. The reserve is the fleet's bingo rule [code], not a second one.
- **AR31. Over the target** she takes every order she takes at home: a new point to circle, runs, break off, home. She never lands on a map
  that is not ours unless ordered to a strip or pad there.
- **AR32. Going home** [A]: on the order; when the weapons marked as her main ones are spent, if **Come home dry** is on (AO3); or at bingo
  fuel. A run in progress is finished first unless fuel forbids.
- **AR33. The map she leaves** closes by the game's own rule once nobody of ours is on or over it. What the strike did is kept on the place's
  own record, so the town struck is the town that remembers it (cross-map strikes, rule SB49).
- **AR34. A strike with no map opened at all** is not designed here. The owner chose the sortie (23 Dec 2026), and their earlier rule stands
  that a strike is settled only on a loaded map for things that are aimed by sight (18 Nov 2026). Missiles keep their own sums.

## Being shot at

- **AR35. Hits are the game's own, and speed counts** [O for the share, card `ar-speed-miss`, 23 Dec 2026: "A share that follows her speed"].
  Under Combat Extended speed adds nothing: a fast target is already hard to hit by its own sums. Since Framework 0.998.0 her **height** counts
  there instead: a weapon must reach the straight line up to her, and her guns the same line down (GP3 in
  [aircraft protection](../aircraft/aircraft-protection.md), the owner's card `gp-height-reach`). **Without it**, a shot at an aircraft of
  ours, or of anyone's, is less likely to hit by a share worked out from her speed **across the shooter's view** [A: the sum]: most when she
  passes side-on, little when she flies straight at the gun, and nothing when she hovers. No flat share is ever given. Flares and jamming
  stay things the crew does (the countermeasures already built).
- **AR36. Disable before destroy** (autonomous aircraft, UA40, built here) [A]. Over a map, damage counts as it does between places today:
  flight controls and airframe under their limits [code: `AirCombatRule.StaysUp`], engines out, fuel gone, pilot down. Each leads to the same
  thing: she is coming down, and how depends on what still works.
- **AR37. The emergency landing** (MV10; autonomous aircraft, UA32, built here; [airmanship](airmanship.md), AM1) [A]. With control left she
  glides along her heading at the glide her airmanship row gives, and the player may point her at open ground inside the reach shown. She
  touches down and slides; the slide's length follows her speed and the ground; every part takes harm by that speed; she stops early against
  a wall and is wrecked where she cannot stop. With no control left she falls where she is.
- **AR38. Fire** [A]. Fuel aboard at the landing leaks and may burn by the amount aboard; stores aboard may cook off through the existing
  service [code]. Leaks and fire need no setting in this game (the owner, 16 Dec 2026).
- **AR39. Wobble** [A]. Damaged flight controls and gusts push her off a line. The push is a sum of the controls' health and the map's wind,
  never a roll: with worn controls in a storm she cannot hold the firing limits, fires less, and the run's label says "holding fire: off the
  line". An engine out slows her and lengthens every turn.
- **AR40. Signs** [A]: smoke from a hurt engine, flame from a burning one, a letter and a word on her bar for each state (hurt, coming down,
  down). Every warning tone has a sign to see.

- **AR45. Because it starts on, players are told first** [A]. The change reaches aircraft players already own (the Osprey, the C-27J), so the
  update's in-game news and the setup card say it plainly, with where to switch it off. The first time in a game that a crewed aircraft of
  the player's is fired at over a map, a letter says what may now happen and that she can break off or go home.

### Risk and settings

| Behaviour | What can be lost | Grade [A] | Setting, default |
| --- | --- | --- | --- |
| Shot down over a map (AR36 to AR40) | An aircraft and its crew at once | High | **"Aircraft can be shot down over a map"**, **on** [O, card `ar-shot-down`, 23 Dec 2026, against the high-risk rule's "off", as the C-27J's LAPES was]. Off, a hurt aircraft over a map keeps today's behaviour |
| Bomblets that lie waiting (AR23) | A person maimed, days later, with little warning | High | **"Some cluster bomblets fail to go off"**, **off** [O, card `ar-duds`] |
| A run over our own people (AR7) | People, by the player's own order, seen and counted before it | Medium | None: the owner chose a warning alone |

## Rearming

- **AR41. Our own job, many hands** [A]. Guns are refilled and stores hung by the top-up kit's pattern [code], under the "Rearm and refuel"
  work type: each hauler reserves only their own stack, several work at once, and a round too heavy for one person is carried by two or on a
  trolley ([stores](../aircraft/vehicle-f35b-stores.md), JW8, JW9). Ammunition never has to pass through the aircraft's cargo.

## What our other aircraft gain

- **AR42. The Osprey and the C-27J** [A]: one of the Osprey's guns takes the gun line (**corrected 23 Dec 2026**: she has no nose gun, as this row first said; her tree holds two ramp guns and a belly minigun). **Both** [O, card `ar-osprey-gun`, 23 Dec 2026]: her belly minigun, pointed ahead for the run, comes first, and a fixed nose gun follows as a new upgrade with its own button; that both sit in slice `ar-s5`, belly gun first, is the agent's choice [A]; a side-firing fit takes AR26. Their
  cargo drop pass moves onto the same placer and preview, so one way of pointing a pass serves supplies, water and weapons.
- **AR43. Other authors' aircraft flown by our flight** (tracker row MV12) take a kind in XML, once the owner opens that row.
- **AR46. Who carries what the jet does not** [O for the split, card `f35-first-stores`, 23 Dec 2026: "Real loads on her; every kind built in the
  kit"]. Rockets, incendiaries and cluster bombs are built as kinds in `ar-s2`, with test loads in dev mode, but the F-35B never carries them.
  A kind becomes an item, with its bench and its trade row, when an aircraft carries it. **Two aircraft of ours carry them** [O, card `ar-other-carriers`, 23 Dec 2026: "Both the Osprey and C-27J as suggested
  each by you?"; the agent had leaned to the Osprey alone]:
  - **The Osprey: rockets**, in pods, as a node in her upgrade tree. The pods need pictures of their own. The real one is said to have fired
    rockets in trials [C, **unverified**: check before the guide says so].
  - **The C-27J: incendiaries and cluster bombs** (**designed since 29 Dec 2026 in [bombs from the ramp](../aircraft/ramp-bombs.md)**, slice `rb-s4`, with very large bombs beside them), rolled out of her open ramp, on the pass her cargo drop already flies [A: how]. She flies
    straight and level over the place to do it, so she is the easier of the two to shoot at, and the preview says so.
  - Which is built first is not chosen [A: rockets, since the run is most unlike a bomb's]. Cluster duds keep their setting, off.

## Other factions

| Where | What happens |
| --- | --- |
| **Their aircraft attacking us** | They fly the same kinds, from kept aircraft, only with faction attacks' "Enemy air strikes" on (FA49, off by default; slice `fa-s7`, which waits on this record's `ar-s2`). **The run is drawn for the player from the moment a lookout or a radar of ours sees her**, never before |
| **Parked where we attack** | Nothing runs. A run of ours may hit them (FA52's mirror) |
| **Captured** | Ours, with whatever is aboard |
| **Shot at by us** | AR36 to AR38 hold for theirs as for ours, under the same setting |
| **Cost with several over a map** | AR44 |

## Its cost

- **AR44.** A run costs nothing until placed. While placing, the preview is worked out when the mouse moves to a new cell, not each frame. In
  flight, a run adds one short check a tick for the aircraft flying it (is she inside the limits, is it time to release). Footprints are
  worked out once, at the order. Measured with the game's own dev-mode timing report, against the vehicles' budget, with one aircraft and
  with six.

## The placer, held to the seven lines

| Line | How it is met |
| --- | --- |
| Each part has a name | The label names the kind and its parts: lead-in, release, footprint, run-out |
| Colour never alone | Refused is hatched with words; friends outlined and counted; each kind's footprint has its own shape |
| Figures whole, with unit | Cells, rounds, bombs, seconds to release; nothing cut |
| A step shows its answer; the last says the whole | The label's last line: "12 bombs in 6 pairs over 40 cells; 2 of ours inside; she is back in her circle in 31 s" |
| One name for one thing | A kind's name is the same on the button, the label, the guide and the weapon's Def |
| Keys shown | Arrows, rotate keys, Enter, Escape, at the label's foot |
| An empty screen says what to do | A weapon with nothing aboard says what to load and where |

## Build slices

In `config/designs/ar.json`; each is its own session.

| Slice | What it builds | After |
| --- | --- | --- |
| `ar-s1` | **Built** (Framework 0.876.0). The run kit: placer, preview, join (from beyond the edge too), firing limits, pull-out, fuel phase, the gun line, kinds as Defs (AR1 to AR19) | - |
| `ar-s2` | **Built** (Framework 0.919.0). Things that are released: rockets, plain bombs, incendiaries, cluster bombs, guided bombs, missiles at the ground (AR20 to AR25), against a small store interface the jet's stores then fill | `ar-s1` |
| `ar-s3` | **Built** (Framework 0.922.0). The sortie: reach rings, time over the target, over the target, going home (AR28 to AR34) | `ar-s1`, `ao-s2` |
| `ar-s4` | **Built** (Framework 0.923.0). Being shot at over a map: disable before destroy, the emergency landing, fire, wobble, behind its setting, which starts on; players told first (AR35 to AR40, AR45) | `ar-s1` |
| `ar-s5` | **Built** (Framework 0.879.0 and 0.879.1). Rearming guns by many hands; the Osprey's belly gun on the gun line, then her fixed nose gun; the drop pass on the new placer (AR41, AR42) | `ar-s1` |
| `ar-s7` | **Built** (Framework 0.947.0). Two answers of 28 Dec 2026: what a raiders' aircraft leaves (AR47), and runs in the dark (AR48) | `ar-s4` |
| `ar-s6` | Sketch: the dive, other authors' aircraft, and rockets on the Osprey (AR27, AR43, AR46). The C-27J's fire and cluster bombs are [`rb-s4`](../aircraft/ramp-bombs.md); side guns in a circle (AR26) are [`gs-s3`](../aircraft/vehicle-ac130u.md) since 29 Dec 2026 | `ar-s2` |

## What ar-s1 built, and how it differs from the design

Slice `ar-s1` (Framework 0.876.0, Vehicles 0.173.0; the owner's go of 23 Dec 2026: "build slice ar-s1"). **Not seen**: none of it was
watched in the running game by the agent. Test rows 3034 to 3039.

**How it was first seen in play.** At that version no aircraft of ours had a gun that points ahead: the Osprey's guns are two ramp guns and a belly minigun,
the C-27J's a side gun, and the stock helicopters on our flight carry none. So the kit ships with a **practice gun**, fitted by a dev-mode
action (**Aircraft: fit a practice gun for attack runs**) to any aircraft on our flight: 1,200 rounds that cost nothing, counted by the
aircraft's flight. Everything in the slice runs with it. The path for a real gun, a Vehicle Framework turret whose Def names a run kind,
was built then and first runs in play with `ar-s5`, below.

| Row | What was built | What differs, or was simplified [A] |
| --- | --- | --- |
| AR1 | One **Run:** button per weapon, on the ground too, greyed with its reason; **Break off** while a run is ordered; **Runs:** for the line and the repeat | - |
| AR2 | Press, press and drag, the rotate keys (15 degrees), arrows, Enter, Escape; Shift and a press lays it on a target | **The arrow keys also move the view**, as they always do in the game: the line and the view move together. A gun line has no gap to stretch, so the drag's length does nothing here |
| AR3 | Resting on the button draws an example 30 cells ahead of her nose, on the ground too | - |
| AR4 | One layout (`RunLayout`) is drawn by the placer, judged by the order and drawn in flight; one function (`GunLineLanding.Where`) says where each round lands, for the drawing and for the shot | The test that holds the two together is on the game-free half (the plan's rounds and the wall's shade); the game half is one function, not two. **Refused is drawn as every cell crossed**, not hatched. Her turn away is an arrowhead at the run-out's end |
| AR5 | Runs under way are drawn whether she is selected or not; a switch in the map's view toggles hides them | The switch is **not saved**: it is on at each start, and shown only while an aircraft of ours is in the air |
| AR6 | Refused with the reason: a line that starts off the map, an aim point under a mountain roof, too little fuel, nothing to fire (and what to load) | Fuel is an **estimate**: the pass's cells at the run's speed, by the run phase's authored demand, plus 15 per cent, plus what she keeps back (60 seconds of forward flight) |
| AR7 | Our people, guests, prisoners, animals and buildings on the cells rounds land on are outlined and counted; the press orders; counted again as she rolls out, with a message if more | Counted on the cells the rounds land on, not beside them |
| AR8 | One run for all selected: the soonest onto the line first, each of the rest once the one ahead will be off the line and a gap gone | Looked at once a second |
| AR9 | The shortest turn, straight, turn onto the line (L. E. Dubins, 1957), inside the map unless that is a full circle longer; then over the edge | **Beyond the edge her body stands on the nearest cell of the map** while her picture and her place are outside; nobody targets her there (a patch); one that falls out there comes down at the edge. She does not make a run with a load on the hook |
| AR10 | Fires only within the kind's degrees and cells of the line; a round held stays aboard | - |
| AR11, AR12 | Run-out, then her circle (or she holds); round again while ticked; Break off, any order, a journey, bingo fuel or an empty gun end it | Bingo is what she keeps back: 60 seconds of forward flight |
| AR13 | A saved overlay (`AttackRun`) on forward flight; no new state. The run's fuel phase `AttackRun` is read where the flight profile lists it | A profile that does not list it flies the run as forward flight. Listed on the Osprey (0.85), the C-27J (0.85) and the stock rotorcraft profile (0.7) |
| AR14 | A run laid on a target moves with it | **Fixed as she starts her last turn**, not when she rolls out: a line moved after that could not be flown. Moved only if she can still roll out on it without a longer way round |
| AR18 | `PhobosAttackRunKindDef`; a weapon names its kind with `PhobosAttackRunExtension` on its turret Def | - |
| AR19 | Rounds evenly along the line; short and dense (6 a cell) or long and thin (2 a cell, 40 cells at most); a wall on her side shades the ground behind it by its height and her dive angle | See "How a shell is fired" below |

**The gun line's figures** [A], in `AttackRuns.xml`: lead-in 14 cells, run-out 12, height 15 m, speed 0.8 of her top speed, limits 4 degrees
and 1 cell, guns pointing 18 cells ahead (a dive of about 29 degrees), 120 rounds a pass, a 3 m wall (3.6 cells of shade), a 3 second gap.

**How a shell is fired** [A, code]. The game's own bullet, put into the world 4.4 cells up its slope, inside the distance at which the
game lets nothing stop a bullet in flight, so that only our wall and roof rule decides what it meets on the way.

- **Without Combat Extended** it is aimed at the wall it meets, or at the ground. The game then hits her enemies in the cell by its own
  chance, but spares everyone else from a shooter so close; so for our own and for neutrals the kit applies the game's same chance itself
  (half, by body size, times the difficulty's friendly fire figure). **Our own are not spared.**
- **With Combat Extended** the shell flies its real path from just above wall height, and meets what stands in it.
- **A roof takes the round**: over the aim point, or over where the shell comes down through roof height. A mountain roof refuses the run.
- Not modelled: gun heat, recoil, spent cases, the turret's own sway. One round in four plays the gun's sound and flash.

**Its cost (AR44)**: nothing until a run is placed; the placer works its layout out again when the cell, the heading or the choice changes
and once a second; in flight one steer and one firing check a tick for an aircraft on a run, and a look once a second. **Not measured**:
the dev-mode timing report is the owner's click.

**Other factions**: only the player orders a run in this slice. A raid's aircraft flies as before.

## What ar-s5 built, and how it differs from the design

Pieces `ar-s5.1`, `ar-s5.3` and `ar-s5.4` (Framework 0.879.0, Vehicles 0.174.0, Patches 0.67.0; the owner's go of 23 Dec 2026: "build slice
ar-s5"), then `ar-s5.2` the same evening (Framework 0.879.1, Vehicles 0.175.0). **Not seen**: none of it was watched in the running game by the
agent. Test rows 3060 to 3065.

### The belly minigun on the gun line (`ar-s5.1`)

- **From her last turn until the last round is due, the run holds the gun ahead** [A]. It swings at its own rate, slowed by a damaged mount or a
  drive without power as any swing is. Its button is greyed and says why; its target is dropped. After the last round, or when the run ends for any
  reason, it is the player's again, and its automatic aim goes on as it was set.
- **It fires only once it points within the kind's 4 degrees of ahead.** Rounds due before that are held and stay aboard, as AR10 has it.
- **Why the hold is ours** [code]: Vehicle Framework swings a turret only toward a target, and drops an angle asked for whenever the gun is read
  without one. So the run turns it itself. The lock uses Vehicle Framework's own turret restriction, so nothing is patched, and a restriction another
  author put on a gun is left alone.
- **It fires its own rounds**, at its low rate (30 a second), 120 a pass of the 1,500 aboard.
- **A gun that never turns** (a Static turret) needs no hold. `TurretRestrictions_PhobosRunsOnly` makes one that fires on runs and in no other way:
  built for the nose gun, open to other authors.

### Guns filled by many hands (`ar-s5.3`, AR41)

- **Colonists carry ammunition from storage straight into a parked aircraft's guns**, several at once, each reserving only their own stack. Nothing
  passes through her cargo. Vehicle Framework's own way (into the cargo, then the gun) works beside it.
- **On the Osprey and the C-27J** (a comp on the design: `CompProperties_PhobosGunLoading`). Under hauling, and under **Rearm and refuel** with D'thorga
  Patches, where the chaff and flare magazine joins it.
- **The first gun with room is filled first**, with what it holds or last held; one never loaded takes the first kind it fires that lies on the map.
  A walk is worth it once a tenth of a gun is missing [A]; an order by hand ignores that.
- **The setting that governs it is there already**: **Keep machines and mechanoids topped up**. None was added.
- **The top-up kit now lets one thing hold several stores** (an aircraft's guns beside its flares); before, only the first was ever filled.
- **Left for the stores slices**: a round too heavy for one person, carried by two or on a trolley (JW8, JW9). No gun of ours fires one.

### The drop pass on the placer (`ar-s5.4`, AR42)

- **Pressed and pointed as an attack run is**, by mouse or keys. Left unpointed, she takes the way she can join soonest. It opens on a drop zone marker
  where the map has one.
- **Drawn**: the way in, the bar where the ramp opens, the stretch the loads leave over, the wind's drift, where people, bundles and vehicles come
  down with a ring for how far they may stray, and the run-out. The same function lays it for the preview, the order and the drawing in flight.
- **Corrected on the way**: loads leave from the ramp, about half her length behind her middle. The old pass measured from her middle, so everything
  fell short by that much.
- **Fuel** is judged as a run's is, with 15 per cent over; too little refuses the pass.
- **Another order calls it off** and says so. What has gone has gone; the rest stays aboard.
- **Several aircraft selected**: the first flies it, and its name is in the label.
- **Not moved**: a pass flown straight in from another place, raiders' and allies' passes, the low extraction and the water drop pass keep their own
  pointing, and the first two still measure from her middle. The water pass can join as one more class (`PlacedPass`).

### The nose gun (`ar-s5.2`)

A fixed three-barrelled .50 beneath the Osprey's nose, as an upgrade of its own: **Run: Nose gun, .50**.

| Question | Answer |
| --- | --- |
| **What does it let the player do?** | Fly gun runs with a heavy round, for 150 kg less than the belly gun |
| **What does it stop?** | Nothing that was possible before. It never fires but on a run, so it is no help in a hover |
| **What does it change?** | The belly gun guards and strafes; the nose gun only strafes, and hits harder. Both may be fitted, each with its button |
| **Who outside notices?** | Everyone under the run, as for any run; the colonists who carry its rounds |

- **It shares the nose with the terrain-following radar** [O, 23 Dec 2026, by card: "Both can be fitted"; offered too: either one or the other, and
  both with the gun spoiling the radar]. The radar's picture covers the top panel; the gun is drawn under the body, so the two never meet.
- **What is seen from above is the barrels**, 0.8 cells ahead of the nose [A]. The picture is try 1 of two [O, by card, the same day]; 1.65 cells
  long for the real 1.4 m or so [A].
- **Figures** [A but where marked]: 210 kg as cargo (the gun 63 kg [S], 600 rounds and links about 78 kg, the mount and feed the rest); 1,800 rounds
  a minute, the whole tick nearest its high rate; 100 steel and 7 components; research "nose gun", 1,800, after the belly gun's multi-barrel
  weapons and at the foot of the Osprey's column, the only place left where no line crosses a box.
- **A pass uses about 71 rounds**, not 120: at her 16.8 cells a second the gun lays 1.8 to a cell, and the longest line is 40 cells. So a full load
  is about eight passes. A heavy load slows her and packs them closer. The belly gun, at the same rate, is alike.
- **It hangs under the cockpit** [A], and stops when that is wrecked. The real gun is driven by electricity; ours draws nothing, since it fires only
  in flight, with her generators turning.
- **Its flash is at its muzzle** (Framework 0.879.1). A fixed gun's flash was put at half the length of the cells she takes, and her picture is much
  longer than those.
- **Its button in the bar and on the upgrade has its own picture** (Vehicles 0.176.1), the owner's pick of 24 Dec 2026. The gun's own picture stood in
  until then [O, by card: "Ship now, swap later"]; the eight local tries of the night before were turned down.
- **Other factions**: a raid's Osprey comes with no upgrade, and only the player orders a run. One on another faction's aircraft would never fire.

What it stands on [S]: in 2000 General
Dynamics was chosen to develop a turreted 12.7 mm GAU-19/A under the V-22's nose, put off for its cost in favour of a ramp gun
([globalsecurity.org](https://www.globalsecurity.org/military/library/news/2000/09/mil-000912-general-dynamics01.htm),
[FlightGlobal](https://www.flightglobal.com/interim-solution-found-to-v-22-gun-turret-expense-concerns-/45711.article)). The gun has three barrels, fires
1,000 or 2,000 rounds a minute and weighs about 63 kg ([Wikipedia](https://en.wikipedia.org/wiki/GAU-19)). The mounting's weight and the rounds
carried were not found, so ours are authored. **Ours is fixed, not turreted** [O, card `ar-osprey-gun`: "a new fixed nose gun"].

**Its cost (AR44)**: one more look at the gun a tick for an aircraft on a run, and nothing for any other. **Not measured**.

## What ar-s2 built, and how it differs from the design

Slice `ar-s2` (Framework 0.919.0; the owner's go of 28 Dec 2026: "go through, `ar-s2`, towards, `ar-s4`, sequentially"). **Not seen**: none of it was
watched in the running game by the agent. Test rows 3200 to 3209.

**How it is first seen in play.** No aircraft of ours carries any of these yet: the F-35B's stores come with its own slices, and the Osprey's rockets
and the C-27J's fire and cluster bombs with `ar-s6`. So a dev action (**Aircraft: fit a test load...**) hangs seven test loads on any aircraft on our flight,
through the same interface a real store will use. They weigh and cost nothing, and are drawn with the game's own shell and rocket pictures.

| Row | What was built | What differs, or was simplified [A] |
| --- | --- | --- |
| AR20 | Rockets leave 45 cells out, a pair at a time, at 60 cells a second, each down its own pod's lane; pair, half or all | Each rocket's own burst is drawn, not an oval to a pair, so the drawing is what will be hit. Drawn in firing order |
| AR21 | Bombs from 30 m, a pair at a time, one, a pair or all; the drag, `[` and `]` stretch the gap from 3 cells to 14; an odd last one falls on the centre line | At the Osprey's run speed (about 17 cells a second) one falls 2.5 seconds and lands 41 cells on. A wall on her side shades the ground behind it by the slope it comes down at |
| AR22 | From 15 m: a small burst, then a front of fuel and fire at 18 cells a second over a strip 16 cells by 5, open at both ends less than in the middle. Wet ground, rain, snow falling and snow lying each shorten it, and the label says to what share | The weather is read **as the run is ordered**. Rain that starts afterwards puts the fires out by the game's own rule. The fuel is the game's own spilt chemfuel. **No fire on water or beneath a roof** |
| AR23 | From 60 m, or as high as she flies: 40 bomblets in a fixed pattern over an oval 18 cells by 10, one in five heard, drawn falling apart from where the case opens | **A roof stops a bomblet**: it is too light to break one |
| AR23, duds | Behind "Some cluster bomblets fail to go off", off: one in twenty by the pattern, crossed on the preview. It lies as a building that goes off under anyone of body size 0.25 or more, every time, and when shot or burnt. A builder of Construction 5 clears it, by themselves inside the home area, on the player's order elsewhere | Its own side knows where each lies and walks round it, by the game's own rule for traps. One that cannot lie where it falls (a wall, water) goes off. **Its picture is a stand-in** drawn by script |
| AR24 | One bomb to a target, four at most, from 45 cells out and 1.5 seconds apart. A laser one follows its target while something of ours lights it; a satellite one flies to the place it was given | **A light is new**: an aircraft, a weapon or clothing with `PhobosTargetLightExtension`. None ships yet, apart from the test load's. Smoke, a roof, fog and heavy rain or snow break its line. Lost guidance is never a roll: it lands long, 3 cells for each second it flew blind. With no navigation signal **one** falls as a plain bomb and the rest stay aboard |
| AR25 | A missile at a hostile radar or jammer that is transmitting, from 70 cells out; silent in flight, it turns to another within 12 cells, or flies on and lands long | **It finds what D'thorga's one list of emitters holds**: jammers, and radars carried by vehicles. **Radar buildings joined it in Framework 0.944.0** ([below](#radar-buildings-found-by-the-missile-framework-09440)) |
| All | What a shield that stops falling things covers is stopped there. A built roof falls in and the burst is beneath it; a mountain's roof refuses the run | The F-35B's rows ask a bay door to open first: `TicksToReady` and `MakeReady` are in the interface, and nothing uses them yet |

**What holds a store** is a comp that implements `IPhobosRunStores` (what hangs where, why it cannot leave, and taking one off). The run asks for nothing else, so the
jet's bays, the Osprey's pods and another author's aircraft plug in the same way. **Weight is the holder's**: it changes its own as one leaves.

**Falls have no drag** (the vehicles' rule), so a real bomb would land a little shorter than ours. Standard gravity, and the fall time from height alone,
are the only physics here; every other figure is authored, in `AttackRuns.xml` and `AttackRuns_Stores.xml`.

**The one set of functions** (`ReleaseLanding`) says where each thing comes down and what it reaches, for the preview and for the burst.

**Its cost (AR44)**: with nothing falling, one check a tick for a map; a falling store is one step a tick, and a guided one looks for its light or its
transmitter four times a second. The placer lays its picture again when the cell, the way or a choice changes, and once a second. **Not measured.**

**What it leaves**: pictures for the unexploded bomblet (a painted one, asked for with the F-35B's first paid pictures, piece `f35-s10.1`) and for each real store, with the aircraft that
first carries it. **A light a person carries is dropped** [O, card `ar-target-light`]: `PhobosTargetLightExtension` stays readable on clothing for other authors, and none of ours has one.

### Radar buildings, found by the missile (Framework 0.944.0)

On the owner's request of 28 Dec 2026, with Signals and Society 0.572.0. **Not seen** in the running game by the agent. Test rows 3273 and 3274.

**What the missile finds now**, while it sends: the three search radars, the three guidance radars of the missile batteries, and the radar of a hostile radar
station. Each counts for whoever owns it, so a town's battery is found on the town's map.

| The radar is | In the list? |
| --- | --- |
| Powered and switched on | Yes, tracking or not, told to hold fire or not |
| Switched off, without power, broken down or taken down | **No, at once**: the building says so as it happens |
| Beneath a roof | Yes: a roof blinds it and does not silence it (RD17's rule) |
| Sending in short bursts | Only during a burst. Its start and end are noticed within a second |
| Tripped by a pulse (a search radar) | No, within a second |

- **Nothing runs each tick.** A building joins the list as it is placed, leaves as it goes, and says when its power or switch changes (`SendingBuildings`). The
  list is then read afresh by whoever asks next. **Not measured.**
- **Your own radar is never a target**, and the refusal says it is ours, not that it is silent.
- **A missile in flight is no target either.** One is in the list by its guidance link, so ours would have turned from a silent radar to the missile it had fired.
- **An enemy's missile at our radars is not built**: nothing of theirs can fire one. It would come with `fa-s7` of [faction attacks](../world/faction-attacks.md). Ours are
  already marked as spared (`Emitter.spared`) while **Enemies hunt our running radars and stations** is off, and `GroundSeekers` passes over what is marked.
- **It may turn to any other side's radar within 12 cells**, an ally's too [O, card `ar-seeker-friends`, 28 Dec 2026: "my understanding is that anyone is fair
  game"]. That was so for jammers already. Nothing was changed for it.
- **The frequencies of the guidance radars are authored** [A]: 22.5 GHz (short range), 9.4 GHz (medium) and 3 GHz (long). A battery on the world map keeps the
  figure of its own kind there, which differs for the short and the long one (`radarMegahertz`, for jamming from an aircraft).
- **Who else reads the list**: a direction-finding set now hears these radars on a map, as its guide already said. Jamming, noise and the warning receiver do not
  read radars from it, so nothing changed for them.
- **Left out** [A]: other authors' radars, a telescope used as a radar, the coast station's weather radar and the sites that see over the horizon.

#### What a real anti-radar missile does

The owner asked, in answering card `ar-seeker-friends`. Read on 28 Dec 2026 from search summaries of the pages named under [Sources](#sources), not page by
page; said in our own words.

- **Its seeker follows a signal and cannot ask whose it is** [C]. Before launch the aircraft's receiver sorts signals by kind (frequency, pulse timing) against
  a list of threats; the missile carries nothing that tells a friend's radar from an enemy's of a like kind.
- **Friends have been hit, twice on record** [S]. In the Gulf War of 1991 a United States Air Force F-4G's AGM-88 HARM went for the tail gun radar of a B-52G, which
  landed with its tail torn open (The War Zone's account; accounts differ on the cause). On 24 March 2003 an F-16CJ fired a HARM at a United States Army
  Patriot battery whose radar had locked on to it, and destroyed the radar; nobody was hurt (the Associated Press, from Central Command).
- **The newest ones are told where not to go** [S]. The AGM-88E keeps flying to the place by GPS when the radar falls silent, looks for it with a radar of its
  own, and takes planned "Missile Impact Zones and Missile Avoidance Zones in an effort to reduce fratricide" (the Director, Operational Test and Evaluation's
  report for 2016; Northrop Grumman's datasheet says the same of impact zones). That is a line on a map drawn before the flight, still not a question asked
  of the radar.
- **So the owner's understanding holds**, and ours is the older kind: a silent target sends it to the nearest other signal. **A zone to keep out of is not
  proposed** [A]: a friend's radar within 12 cells of an enemy's, on one map, is seldom met, and a warning before firing is already the rule (card
  `ar-friends`, warn only).

## What ar-s3 built, and how it differs from the design

Slice `ar-s3` (Framework 0.922.0; the owner's go of 28 Dec 2026, the same words as `ar-s2`'s). **Not seen**: none of it was watched in the running game by
the agent; the order window was drawn by the preview tool and looked at. Test rows 3210 to 3214.

| Row | What was built | What differs, or was simplified [A] |
| --- | --- | --- |
| AR28 | A place whose map is open: the view goes there, the player picks the point she circles, and the view comes back; closing the picking sends nothing. A place with no map: one window says that arriving opens it, every time, with **Send the ...** and **Cancel**. The map she is over already is a mission here | **Over a place that opens she circles the middle**, since nobody can point at what is not there yet; a message on arrival says so, and how to choose another point |
| AR29 | Three lines round her while a place is picked: whole for "work there for so long, and home", dashed for "there and home", dotted for "one way". Pointing at a place gives the sum | **They are not circles where home is somewhere else**: every point of a line has the same way out and home together, so it is drawn out towards home. A place between the outer two is refused with its own words: she could get there and never come back |
| AR30 | The time over the place: 1, 2, 4 or 8 hours of the game, 2 at first, kept for each aircraft. The window shows the fuel there, over the place, home and left, and greys a time the fuel does not allow | **Hours, not 5 to 40 minutes**: an hour of the game is 42 seconds of flight, and 5 minutes would be 3 seconds, less than one run [O, card `ar-over-hours`, 28 Dec 2026]. The time is **what she keeps fuel for at least**, not when she leaves: with fuel to spare she stays (AR32 names three reasons to go home, and the clock is none of them) |
| AR31 | Nothing new was needed: over the place she takes every order she takes at home (AO1, AO6) | - |
| AR32 | At the fuel for the way home, a pass that has something left to fire is flown out if the rest of it takes no more than half of the minute of flight she keeps in hand; no other pass is begun | "Marked as her main weapons" waits for an aircraft with more than guns (the jet's stores): **Come home dry** still means every gun empty |
| AR33 | Nothing new was needed: the map closes by the game's rule, and a town's own people lost on its map are counted against that town by `TownLosses` (0.802.0), whoever killed them | What is destroyed there (guns, stores of food) goes with the map; a town keeps no list of its buildings |
| AR34 | Not built, as designed | - |

**One sum for the lines and the refusal** (`SortieRule`, game-free, with tests): a line is the farthest place whose sum still comes out, found by halving, so the
two cannot disagree. A result note checks that they agree at every place picked.

**The order window is the Framework's, for any order** (`Dialog_PhobosOrder`): a question with a few answers, what each comes to, and Go or Cancel.

**The screen's seven lines** (the shared rule, `designs.md`): its parts are named as they happen (there, over the place, home); no colour stands alone (each line has its own
pattern and words, and the last figure says "left over" or "short"); every figure has its unit; the last line of the sum says the whole; one name for each thing on the
map, the window and the guide; Enter sends her and Esc closes it, as in the game's own windows, and Cancel is a button; there is no empty state, since the window opens
only for a place that may be ordered.

**Its cost**: while a place is picked, the reach is worked out twice a second and 450 short lines are drawn a frame at most; nothing at any other time. **Not measured.**

**What it leaves**: marking which weapons bring her home when spent, with the jet's stores (`f35-s3`).

## What ar-s4 built, and how it differs from the design

Slice `ar-s4` (Framework 0.923.0; the owner's go of 28 Dec 2026, the same words as `ar-s2`'s). **Not seen**: none of it was watched in the running game by
the agent. Test rows 3300 to 3311. It builds UA32 and UA40 of [autonomous aircraft](../aircraft/autonomous-aircraft.md) and AM1 of [airmanship](airmanship.md) **over an
open map**; between places on the world map nothing changed.

| Row | What was built | What differs, or was simplified [A] |
| --- | --- | --- |
| AR35 | A shot's chance to hit is lessened by her speed across the shooter's view: a half at 8 cells a second, nothing for one that hovers or comes straight at the gun. It is in the game's own shot report and Vehicle Framework's, so the game's tip shows the figure. For anyone's aircraft on our flight. Speed adds nothing under Combat Extended; height counts there since Framework 0.998.0 (GP3 in [aircraft protection](../aircraft/aircraft-protection.md)) | - |
| AR36 | She comes down when her flight controls answer under 35%, her airframe is under its share, her engines cannot hold her, her fuel is gone or nobody aboard can fly her. The first two are new over a map. As badly hurt on the ground, she refuses to take off | The limits are the ones that held between places already |
| AR37 | With control left she glides, and her crew take the best ground in reach: open before walls, away from our people. The player may point her elsewhere, as often as they like, until she is nearly down. She touches down and slides; the slide follows her speed and the ground; what stands in her way breaks or stops her. With nobody to steer her, or no controls, she falls where she is | **Her glide is in metres and seconds, the map in cells**: her height and glide figure say how long she has, and her speed over the map how far that is. **A failed airframe still glides**, up to half as long. On wings she touches down at her lift-off speed, on rotors at two fifths of her circling speed |
| AR38 | The share of her fuel that her parts lost is spilt round her and may catch, likelier the more there is; already burning, it always does. From there the game's own fire and the mods' cook-off carry on | - |
| AR39 | Worn controls and gusts swing her to each side of her course; both together are worse than their sum. She is drawn there, her weapons' limits are held to it, and a run says "holding fire: off the line". An engine out slows her by the cube root of the share left, and her turn with it | The run's label gives the share of its shots she can expect to get off, before it is ordered |
| AR40 | A sign on her bar, a letter in a shape with a word: H hurt, C coming down, D down; what is wrong is in its tip. Over any aircraft coming down, the word and the seconds left. The smoke of a hurt or burning engine was there already (FX25) | No new warning tone: the letter is the game's own, and stops the game where the player has it so |
| AR45 | A page of the update's news, a question in the setup wizard, and once in a game a letter, when somebody first aims at a crewed aircraft of the player's | - |

**The hook the F-35B left is used** (`RunWantsAfterburner`): on the way out of a run, with something aiming at her, an aircraft with an afterburner opens it.

**The way she is told is the way she goes** (`SlideGround`, `DownLayout`): what is drawn and what happens read the same ground through the same sum, and a figure note keeps the
length drawn beside the length slid.

**Other choices of the agent's, for the owner to revise**: **Cut the engines** keeps its old fall, since it is the player's own order; **raiders' aircraft** glide and slide as ours do and
**always ended as a wreck** until Framework 0.947.0 ([AR47](#two-answers-of-28-december-2026-framework-09470)); a crewless one gives a message where a crewed one gives a letter; "hurt" is an engine out, controls under 85% or an airframe
under half; the swing is up to 2 cells for worn controls, 0.6 for gusts and 1.5 more for both, from 14 to 37 knots of wind, over 5 seconds; the glide is 14 at 62 m/s on wings and 4 at
30 m/s on rotors, **authored figures, not any aircraft's own**.

**The screen's seven lines** (the shared rule, `designs.md`): the parts of coming down are named as they happen (gliding, sliding, down); every colour has a word or a letter with it (the label at
the mouse says what green, orange and red mean at that spot); every time is in seconds and every share in percent; the letter's last line says what to do; one name for each thing
in the letter, the button and the guide; Escape leaves the pointing and she keeps the way she had; with nothing in reach she goes straight on, and says so by where the line ends.

**Its cost**: her fitness once a second, a look at who aims at her once a second, and the crew's search for ground once as she starts down (at most 133 ways laid out). The way down is drawn from
one layout, its people counted once a second. Nothing for an aircraft on the ground that is not selected. **Not measured.**

**What it leaves**: a deep-water ditching is a wreck (the raft is WB11's); a beacon (SV110), since she is in plain view; the pilot's ejection and the wreck to be salvaged, with the jet (`f35-s9`).

## Two answers of 28 December 2026 (Framework 0.947.0)

Slice `ar-s7`. Test rows 3307, 3316 and 3317. **Not seen** in the running game by the agent.

- **AR47. What a raiders' aircraft leaves follows from how it came down** [O, card `ar-raider-down`: "A mix of all three depending on circumstances? Chance only comes into it as a last
  choice."; the agent had leaned to nothing left, as before]. Chance is not needed: what happened to it says which. Asked in the order things happen [A: the order and the tests], in one rule,
  `RaiderDownRule`:

  | What happened | What is left |
  | --- | --- |
  | It hit something too hard, or stopped in deep water or among walls | **Nothing** |
  | It came to rest and its fuel caught | **A burnt-out hull**, with half the parts |
  | It came to rest with too little airframe or controls left to fly by | **A hull** |
  | It came to rest whole, and its owners are no enemies of ours | **A hull**: they gave it up, and it is not ours to take |
  | It came to rest whole, and one of its people aboard or within 12 cells (the distance that guards a vehicle from being claimed) is awake and can use their hands | **A hull**: they wrecked it themselves |
  | It came to rest whole, with nobody fit to wreck it | **It stands there**, badly hurt, its people laid beside it and its cargo aboard, for whoever claims it by the order that claims any vehicle |

  **So a prize is earned**: its crew have to be hurt before it comes down, or killed by the landing, and nobody of theirs may be near. A hull's parts are worth a quarter of the aircraft, which
  for an Osprey is much. The setting **Destroyed vehicles leave a hull** still decides whether hulls stay. With its crew lost on the ground its raiders still wreck it; that leaves a hull now too [A].
  **The other way round**: ours come down by the same landing, and an enemy claims nothing yet.
- **AR48. A run in the dark lands wider** [O, card `f35-night-runs`: "Yes, but they hit less well"]. In the dark that blunts an aircraft's aim in ordinary fire, with neither a night sight nor a
  pilot's display working aboard, each kind lands wider by its own figure (`darkWideCells`) [A]: guns 1 cell to each side of the line, rockets 2, bombs 3, fire bombs 2, cluster bombs 4. A guided bomb
  strays, by 3, only when it falls for want of a signal; a missile that homes never does. **No dice** [A, by the shared rule]: a gun's rounds follow a fixed pattern across the wider strip, and a
  bomb goes where the crew's slow weave has carried them at the moment it leaves, so the same run at another second lands elsewhere. **It is seen before the order**: the label says DARK and how far, each
  mark has its ring, and people of ours are counted out to the ring's edge. Under the setting **Sights and weather affect an aircraft's aim**, and for every faction's aircraft. The night sight is
  a fitting any aircraft of ours takes.

**Its cost**: one look at the aircraft's people and those within 12 cells, once as it stops; a sum for each round or bomb as it leaves. Nothing else runs.

## What a next game would need

The geometry (join, line, limits, release point, footprints) is game-free, in the Framework's `Rules/` with tests. A next game supplies its map
scale, its own flight and its own way of making a burst.

## Open questions, as cards

Every option offered is listed, the agent's lean in bold [A]; the last column is the owner's answer. None waits.

| Card | Question | Options | Answer [O], 23 Dec 2026 |
| --- | --- | --- | --- |
| `ar-friends` | When an attack run's footprint holds our own people or buildings, what should the order do? | **Warn, then ask once** · Warn only · Refuse | Warn only |
| `ar-duds` | Should some cluster bomblets fail to go off and lie waiting? | No duds · **Yes, behind a setting, off** · Yes, behind a setting, on | Yes, behind a setting, off |
| `ar-map-opens` | May a sortie open the map of a place that has no map yet? | Yes, as his does · **Yes, asking each time** · Open maps only | Yes, asking each time |
| `ar-speed-miss` | Without Combat Extended, should a fast aircraft be harder to hit? | **A share that follows her speed** · Nothing added · A flat share | A share that follows her speed |
| `ar-shot-down` | Should 'Aircraft can be shot down over a map' start on or off? | **Off, by the rule** · On | On |
| `ar-osprey-gun` | Which gun does the Osprey fly the gun line with? (asked 23 Dec 2026, by slice ar-s1) | **Her belly minigun, pointed ahead for the run** · A new fixed nose gun, as an upgrade · Both | Both (23 Dec 2026) |
| `ar-bomblet-picture` | Which picture should an unexploded bomblet have? (asked 28 Dec 2026) | Keep the drawn one · **A painted one** | A painted one (28 Dec 2026) |
| `ar-target-light` | May a person on the ground carry a light for guided bombs? (asked 28 Dec 2026) | **Yes, a light to carry** · Yes, and drones may carry one · Aircraft only | Aircraft only (28 Dec 2026) |
| `ar-over-hours` | Which times over a place may be chosen? (asked 28 Dec 2026) | **1, 2, 4 or 8 hours** · 2, 6, 12 or 24 hours · By attack runs instead | 1, 2, 4 or 8 hours (28 Dec 2026) |
| `ar-seeker-friends` | An anti-radar missile whose target falls silent looks for another radar within 12 cells. May it turn to one that belongs to somebody who is not your enemy? (asked 28 Dec 2026) | **Yes, any side's but yours** (as built) · Only an enemy's | Their own answer: "How do these work in real-life? Because my understanding is that anyone is fair game" (28 Dec 2026): any side's but yours, as built |
| `ar-raider-down` | What should become of a raiders' aircraft that comes to rest whole? (asked 28 Dec 2026) | **Lost, with nothing left of it** · A hull to take apart · Yours to capture and mend | Their own answer: "A mix of all three depending on circumstances? Chance only comes into it as a last choice" (28 Dec 2026): AR47 |
| `ar-other-carriers` | Which aircraft first carries the rockets, incendiaries and cluster bombs the jet does not? | **The Osprey, with rockets** · The C-27J · A later aircraft | Their own answer: "Both the Osprey and C-27J as suggested each by you?" |

## Who chose what

- **The owner**: attack runs for our own flight; the shared record; inspired by potemkinvillager, in our own code and pictures; a kind per
  weapon; the sortie adapted; the six answers of 23 Dec 2026 (rockets on the Osprey, incendiaries and cluster bombs on the C-27J; warn only; duds behind a setting, off; a map opened after asking; a share by speed;
  shot down, on).
- **Agent proposals**: every row marked [A], the kinds' details, the join from beyond the edge, the run as an overlay, the risk grade, the
  slices, telling players first (AR45). No card is open.

## Sources

potemkinvillager's Close Air Support, Harrier VTOL and EA-6B Prowler (Steam Workshop items 3842292130, 3826359341, 3835738691): the source
shipped in each mod's folder and its players' comments, read 23 Dec 2026 and summarised in our own words; no licence was found, so nothing of
theirs is used. Our earlier reads are in [close air support jets](close-air-support-jets.md) and
[flight over the map](vehicle-flight-over-the-map.md). No endorsement by its author is implied.

**For what a real anti-radar missile does** (search summaries, 28 Dec 2026; none read page by page, no endorsement implied): the Director, Operational Test and
Evaluation, [FY 2016 report on AARGM](https://www.dote.osd.mil/Portals/97/pub/reports/FY2016/navy/2016aargm.pdf); Northrop Grumman,
[AARGM datasheet](https://www.northropgrumman.com/wp-content/uploads/AARGM-Datasheet.pdf); Naval Air Systems Command, [AARGM](https://www.navair.navy.mil/product/AARGM);
The War Zone, [the F-4G's missile and the B-52's tail](https://www.twz.com/10314/the-time-a-f-4g-wild-weasels-anti-radiation-missile-blew-apart-a-b-52s-tail);
F-16.net's news of 25 March 2003, [the F-16 and the Patriot battery](https://www.f-16.net/news_article787.html); Wikipedia's editors,
[AGM-88 HARM](https://en.wikipedia.org/wiki/AGM-88_HARM).

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV39 and SV41: after a shoot-down (slice `ar-s4`) a kept mind survives the wreck and calls.
