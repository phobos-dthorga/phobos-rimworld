# potemkinvillager's updates of 22 to 29 Dec 2026: what changed for us

**Status (30 Dec 2026):** partly built. **Built:** faults PV1, PV2 and PV9, the SuperCobra (pv-s1), aircraft marking targets for
artillery (pv-s2) and the queue for a busy strip (pf-s4). **Not built:** pv-s3, Combat Extended's radio pack as a real radio.
**Waits on:** the owner's go for it. JA15 waits in f35-s7.

The owner asked (29 Dec 2026): "see if anything of ours needs changing, or anything new of his needs adapting towards". The same
request asked about Hard Burn, which has [a record of its own](../archive/hard-burn-review-2026-12-29.md), written the same day.

## Read this first

- **Two things of ours were wrong in the owner's game, and both are fixed.** The A-10 and Su-25 dodged every shot twice (PV1). A damaged
  Harrier or Prowler no longer dodged less (PV2). Both came from his updates of 28 and 29 Dec, not from a change of ours.
- **Nothing of ours broke by name.** All 1,697 of our patch targets and by-name lookups still exist, and all 798 Def names in our XML
  patches ([tool] `update-check.py`, 29 Dec 2026). That says the names exist, never that the code behaves: PV1 and PV2 were found by
  reading what his new code does.
- **His framework no longer slows the start.** It cost 88 s a launch on 7 Dec and up to 195 s by 16 Dec; it now costs about 3.5 s
  ([tool] `startup-impact.py`, six launches of 29 Dec). The report we drafted for him is no longer needed (PV8).
- **His Attack Helicopters gained a third aircraft, the AH-1W SuperCobra**, now covered as her sisters are (PV3). The mod is switched off
  in the owner's list today.
- **His mods have no public code repository**, only documents. The code facts below come from decompiles of the builds on the owner's
  PC, kept outside the repository, and are told in our own words. Nothing of his is copied.

## How it was checked

| What | Tool | Result |
| --- | --- | --- |
| The owner's mod list | `refresh-mod-list.py` | 414 on, 38 off; ten mods of his subscribed, eight on (Attack Helicopters and VTOL Raids off) |
| Our targets after his updates | `update-check.py` | 1,697 of 1,697 found; no temporary patch of ours touched |
| What each build changed | `assembly-archive.py compare`, against the builds of 21 and 22 Dec | The table below |
| New and switched mods | `mod-review.py review --online --harmony --defs` | Attack Helicopters and Hard Burn among nine |
| Who patches what | `query-patches.py who` | His new patches on Vehicle Framework's upgrade tab and tree |
| Start-up cost | `startup-impact.py` | 3.4 to 3.5 s for his framework |
| His plans | His public list, [AIRCRAFT.md](https://github.com/potemkinvillager/SupplementalFrameworkVTOL/blob/main/AIRCRAFT.md) (potemkinvillager, 22 Dec 2026) | Below |

**Not checked:** his Workshop change notes (our tools read a page's comments, not its change notes, so "what changed" is from the code);
his XML, beyond the Defs our patches name; anything in play.

## What he changed

Builds compared: his framework from 22 Dec (labelled 05i) to 29 Dec (06l); the rest from 21 Dec to 28 or 29 Dec.

| Mod | What is new | What it means for us |
| --- | --- | --- |
| Supplemental Framework for VTOL Vehicle | **Evasion sliders** for jets, transports and helicopters (−40 to +40 points) and a **Stronger flares** tick; its takeover reads the patched methods once; bombs given a mass under Combat Extended (33 kg for a 500 lb bomb, 80 kg for the Harrier's Mk 84s: his gameplay figures); a queue for a busy runway; firing down from the air over walls; air-to-air missiles for helicopters; an artillery designator; pesticide that kills blight; wakes for float planes | PV1, PV2, PV8; ideas PV4 to PV7 |
| Close Air Support (A-10, Su-25) | **A dodge of their own**, 40 % in the air; ejection seats; the runway queue; Mk 84 bombs with fire, gas and chemical effects; ammunition kinds for the gun; upgrades that fit at once | PV1 |
| Harrier | Ejection seats; the runway queue; chlorine drums that burst when destroyed | PV2 |
| EA-6B Prowler | Ejection seats; the runway queue | PV2. Our jamming patches read the same members as before |
| Transport Helicopters | The artillery designator: the co-pilot marks a target for Combat Extended's artillery | PV5 |
| Hind | A mark on fitted upgrades in the upgrades tab | None: scoped to his trees |
| C-130 Hercules and C-295 | The sprayer's pesticide guards crops from blight | None |
| Mongoose | One method changed | None |
| Attack Helicopters (off in the owner's list) | **The AH-1W SuperCobra** | PV3 |

**What he plans** (his list of 22 Dec; "nothing here is a promise"): a Super Hornet and Growler pack is in progress. He is interested
in an **F-35B**, and has a **V-22 Osprey** on hold. Ours are our own aircraft with our own art, and the owner's earlier choice stands:
his stay as they are beside ours. He writes that he is not interested in fighters "until enemy aircraft raids are more developed".

## Faults of ours, fixed

### PV1. The A-10 and Su-25 dodged twice

- **What you saw:** about six shots in ten missed an A-10 or Su-25 in the air.
- **Why:** on 21 Nov 2026 their mod gave them no dodge, so the owner asked for one of ours ("build a dodge"): `mapEvasion`, 0.26 for
  the A-10 and 0.35 for the Su-25 (Framework 0.203.0). His build of 29 Dec gives both a dodge of their own, 0.4. Each rolled by itself:
  1 − 0.6 × 0.74 = 56 % for the A-10, 61 % for the Su-25.
- **The fix:** our rule was already "an aircraft whose own mod has a dodge carries none of ours". Vehicles 0.193.2 takes `mapEvasion`
  off both loadouts. Patches 0.67.3 scales his figure by flight controls and the warning receiver, and adds a salvo's bonus, as it does
  for the Harrier (`WarthogEvasionPatch`).
- **Balance, for the owner to revise:** a sound A-10 or Su-25 now dodges 40 % (his figure) where ours gave 26 % and 35 %. His sliders
  move it.

### PV2. A damaged Harrier or Prowler no longer dodged less

- **What you saw:** nothing obvious. Shot-up hydraulics or a dead warning receiver stopped costing these jets any dodge, and our chaff
  and flares salvo stopped adding to it.
- **Why:** his framework's new sliders postfix the Harrier's and Prowler's own dodge method and **put their own figure in place of
  whatever is there**. It patches at start-up, after our Mod constructors, so at the same priority his postfix ran after ours and threw
  our sums away. Our note for the test list was still written, so the list would have shown it working.
- **The fix:** our three dodge postfixes run last (`HarmonyPriority(Priority.Last)`), so ours scales the figure his sliders leave.
- **Unforeseen case, not a mistake of his:** a slider that sets a figure is a fair thing for his framework to do to his own jets.

### Checked and found fine

- **Flares.** His Stronger flares setting raises three figures on any comp whose properties class is *named*
  `CompProperties_FlareDispenser`. None of ours has that name. Our reading of his flare count (`AuthorFlares`) names the same members.
- **Ejection seats** fire only for the player's aircraft in the air on a map. Our world-map air combat is not touched.
- **The upgrades tab.** His either-or lines and fitted marks draw only on trees that carry his extension. Ours are left alone.
- **The blocked-cell guard** (his "no long jump" patches) acts only on his own aircraft class.

## What needs adapting, and ideas worth taking

PV3 to PV6 were each a question for the owner, and all four are answered: [the cards, answered](#the-cards-answered).

| # | What | How it relates to what we have | Card |
| --- | --- | --- | --- |
| PV3 | **The AH-1W SuperCobra in the fold**, as the Apache and Alligator are: shell cost and parts bill, loadout, cruise figures, self-protection node, sky traffic, a raid preset. Her rockets and missiles checked against our fabricator bills in the same slice | Row MV13 of [outstanding work](../outstanding-work.md); the same seven files as [attack helicopters](../archive/attack-helicopters.md). Without it she sits below the vehicle standard when the mod is on | `pv-supercobra` |
| PV4 | **A queue for a busy strip.** Our aeroplanes go round when a strip is blocked, and three go-rounds end the landing (PF8). His now wait their turn, with low fuel first | A new row for [aeroplane flight](../archive/aeroplane-flight.md): an aircraft whose strip another is landing on circles without spending a go-round, and one calling Mayday or low on fuel goes first. Our own code | `pv-strip-queue` |
| PV5 | **An aircraft marks for artillery.** His helicopters' co-pilot places Combat Extended's artillery marker from the air | Ours: any aircraft with a night sight or targeting fit could do the same. It must follow RT4 of [radio ties](../radio/radio-ties-with-other-mods.md) (marking asks the radio link) and sits beside AD4 (a laser mark guides bombs) | `pv-air-spotter` |
| PV6 | **Air targets, both ways.** His helicopters' new air-to-air missiles pick targets by his own aircraft classes, so they cannot see our aircraft in the air, and JA5 (the F-35B's gun and missiles over a map) cannot yet see his | Belongs with [the F-35B's air to air](../aircraft/vehicle-f35b.md#the-f-35b-in-the-air-against-aircraft-23-dec-2026), which is held for a rival air force (`fa-s7`). A note is added there | `pv-air-targets` |
| PV7 | **Firing down from the air.** His framework lets an airborne aircraft's guns shoot over walls, with a cover chance of 0.25 [his figure], for his own aircraft | For the Spooky II's guns (`gs-s3`), which are ours, with our own code. Read his rule before building ours; a note is added to [her record](../aircraft/vehicle-ac130u.md). No card: nothing to choose yet | — |
| PV8 | **The report on his slow start is no longer needed.** He fixed it the way the draft proposed | Marked in the owner's tracker; [the review of 7 Dec](../archive/new-mods-review-2026-12-07.md) says so | — |

**His new settings, for the owner to know of** (his mod's settings, Supplemental Framework for VTOL Vehicle): **Stronger flares** (a
tick), and three sliders, **jet**, **transport** and **helicopter evasion**, each −40 to +40 points in steps of 5. Ours scales whatever
they leave.

### PV3 as built: the SuperCobra

Built 29 Dec 2026 (slice `pv-s1`): D'thorga Patches 0.68.0 (build cost, rockets), Vehicles 0.194.0 (systems, raids), Framework 0.985.0
(cruise speed), Signals and Society 0.600.0 (sky traffic). Test rows 3495 to 3499. **All of it loads only while his mod is on.** His Defs
were read from the Workshop folder (his build 2026-12-29g); nothing of his was run.

Marks: [S] secondary source, [M] from memory and unverified, [A] authored by the agent, for the owner to revise.

| | AH-1W SuperCobra |
| --- | --- |
| Engines | Two T700-GE-401 of 1,690 shp [S: FAS, airforce-technology, AeroCorner; Flight International gives 1,625], taken as the thirty-minute rating over 1,437 shp maximum continuous [both M: no page read gives the ratings]; 1,280 kW, about 1,717 shp, on one engine [S: Flight International], for 2.5 minutes [A]. Temperature limits are the Apache's engine's [A] |
| Empty weight | 4,634 kg [S: FAS; AeroCorner 4,627; 4,820 as flown with the night sights, Flight International] |
| Full fuel | 946 kg [S: FAS; AeroCorner 900] |
| Gearbox limit | 1,520 kW [S: Flight International], so 0.71 of both engines' continuous power |
| Ceiling | 4,720 m [S: FAS, "more than", and 3,660 m on one engine]. AeroCorner and airforce-technology give 3,700 and 3,720 m, which looks like that second figure; AeroCorner adds that Jane's gives more than 4,572 m |
| Cruise | 274 km/h [S: airforce-technology; FAS and AeroCorner give 282] |
| Avionics | Full navigation, day and night sights, a warning receiver. **No radar**, as her author has it. No autopilot: she has a stability system only [M]; D'thorga Framework's autopilot kit gives her one |
| Shell | 500 steel, 60 plasteel, 14 components, 3 advanced [A]: his own step down from the Apache (675 of 835 steel, and so on), taken of our Apache's shell |
| Parts | As the Apache's, but skids counted as two gear parts, as the Griffon's are [A] |
| In raids | Heavy, from the largest [A]: her author prices her nearer the Hind than the Mongoose |

- **More engine than gearbox.** Her gearbox takes only 0.71 of what both engines give, and one engine alone gives 0.6: losing one costs her
  little. The Apache's gearbox takes 0.85 and one of its engines gives 0.58.
- **Her rockets against our fabricator bills** [read in his and Combat Extended's Defs]: she carries **no guided missile**, so our seeker
  head and Hellfire are not hers. Her heavy rockets are Combat Extended's 132 mm M13 and a white phosphorus one of his own: four rockets
  of 43 kg from 344 steel (172 kg) and their filling, so **both already cost what they weigh**, and no cost of ours is put on them.
- **The bench was the gap.** Our patch named the ammunition fabricator for three kinds of 57 mm rocket, and loaded only beside the
  Harrier. It now sits with the munitions several aircraft share, with the thermobaric rocket added, which her set has and the jet's has
  not; her two heavy rockets are named beside his mod.
- **Left to her author:** weapons, sights, flares, upgrade tree, sounds and pictures. His flares are the one stock, as on her sisters.
- **Risk: none of its own.** She follows the systems and settings every other helicopter has. No setting is added.

**Sources**, read 29 Dec 2026: [FAS, AH-1 Cobra](https://man.fas.org/dod-101/sys/ac/ah-1.htm);
[airforce-technology, AH-1W/AH-1Z](https://www.airforce-technology.com/projects/ah1w-supercobra/);
[AeroCorner, AH-1W](https://aerocorner.com/aircraft/bell-ah-1-supercobra/) and
[AH-1Z](https://aerocorner.com/aircraft/ah-1z-viper/); [Flight International, 4 January 1995, "Powering the
SuperCobra"](https://www.flightglobal.com/archive/1995/01/powering-the-supercobra/).

### PV9. An upgrade that adds speed adds too much (found 29 Dec 2026, fixed 30 Dec 2026)

- **What you would see:** his **Viper Upgrade** says "about 10% faster". With **Aircraft fly at real speeds between places** on (it is, to
  start with), she goes from 274 to about 349 km/h, 27 % faster. Transport Helicopters' Chinook has the same with **Block II**: about 23 %,
  where its author means 9 %.
- **Why:** each node adds a flat amount to his own flight speed of 10. Our real speeds put about 3.7 in place of that 10 and leave the
  nodes' amounts alone (`WorldSpeeds`) [code], so the same +1 counts for about three times as much. The range grows with it.
- **The fix:** scale what a node adds by the same factor as the speed itself. The Viper then cruises at 301 km/h; pages give the real AH-1Z
  257 to 296 [S: AeroCorner, Wikipedia]. These are the only two upgrade trees in the owner's Workshop folder that add flight speed.
- **Why it is not in this slice:** it is a fault of the Framework's speed table, not of the SuperCobra, and it changes the Chinook too. It
  is offered to the owner as work of its own.
- **Fixed in Framework 0.1007.4**, as planned. Vehicle Framework adds an upgrade's amount after everything else, so the correction comes after
  that (`AfterUpgradeOffsets`, `WorldSpeeds.WithUpgrades`); his Defs are left as he wrote them. The Upgrades tab says what is really added
  (`RealSpeedOnUpgradesTab`): about +0.4 t/s for the Viper. Test row 3774.

## The cards, answered

All four [O], 29 Dec 2026, on the Decisions page, each as the agent leaned. The owner's message of the same day, "do what you can to
process them here and handoff the rest to the appropriate sessions", sends each to a session of its own.

| Card | The owner's answer | What else was offered |
| --- | --- | --- |
| `pv-supercobra`: should the SuperCobra get our parts, costs and loadout? | **"Yes, as its own slice now"**: built as her two sisters were, her rockets and missiles checked against our fabricator bills; it loads only while his mod is on | Only when his mod is switched on again; leave her as he made her |
| `pv-strip-queue`: should our aeroplanes wait their turn for a busy strip? | **"Yes, a queue of our own"**: an aircraft whose strip another is landing on circles without spending a go-round; one that has called Mayday or is low on fuel goes first | Only stop counting it (no order of turns); leave it as it is |
| `pv-air-spotter`: should our aircraft mark a target for artillery from the air? | **"Yes, with a sight fitted"**: any aircraft of ours with a night sight or targeting fit, a free crew member and a radio link to the guns; needs Combat Extended | Any aircraft with a spare crew member (no fitting); no |
| `pv-air-targets`: should his air weapons see our aircraft, and ours his? | **"Both ways, when the F-35B's air to air is built"**: part of that slice | Both ways now, as its own slice; keep them apart |

## The slices

| Slice | What it builds | Rows | Waits for |
| --- | --- | --- | --- |
| `pv-s1` (**built**, 29 Dec 2026) | **The AH-1W SuperCobra in the fold**: shell cost and parts bill, loadout with her real engines, cruise figures, self-protection node, sky traffic, a raid preset, and her rockets and missiles checked against our fabricator bills | PV3 | Nothing: the answer is the go |
| `pf-s4` (list `pf`; **built**, 29 Dec 2026) | **A queue for a busy strip**: row PF13 of [aeroplane flight](../archive/aeroplane-flight.md#pf13-a-queue-for-a-busy-strip-added-29-dec-2026) | PV4, PF13 | Nothing: the answer is the go |
| `pv-s2` (**built**, 29 Dec 2026) | **An aircraft marks for artillery**, below | PV5 | Nothing: the answer is the go |
| `pv-s3` | **Ground spotters and the real radio pack**, together ([how](../radio/radio-ties-with-other-mods.md#ground-spotters-and-the-radio-pack-29-dec-2026)) | RT1, RT4 | The owner's go (card `rt-ground-spotters` is answered) |
| `f35-s7` (list `f35`) | Row JA15 of [the F-35B's air to air](../aircraft/vehicle-f35b.md#the-f-35b-in-the-air-against-aircraft-23-dec-2026): air targets both ways with his aircraft | PV6 | That slice's own go, not given |

### PV5 as a behaviour: marking for artillery from the air

| The question | The answer |
| --- | --- |
| **What it lets the player do** | Mark a target for Combat Extended's mortars and guns from an aircraft of ours that has a night sight or a targeting fit and a crew member free to work it |
| **What it stops them doing** | Marking from an aircraft with no sight, with every seat busy flying or shooting, or with no radio link to the guns |
| **How it changes the way they play** | An aircraft with a sight is worth holding over a fight for the guns' sake, and the radio link to it matters in that fight |
| **Who else notices** | The gun crews, whose aim improves; the enemy under the shells. Nothing else [A] |

- **Our own code** [O], in the Combat Extended tie-in, loaded only with it. Nothing of potemkinvillager's is copied or needed.
- **The link first.** RT4 of [radio ties](../radio/radio-ties-with-other-mods.md) (marking asks the radio link) was designed and not built.
  `pv-s2` builds its rule for an aircraft that marks. Whether a spotter on the ground is held to it too, as RT4 says, changes play for
  everyone with Combat Extended: the owner's answer (`rt-ground-spotters`, 29 Dec 2026) is yes, once the radio pack is a real radio ([RT4](../radio/radio-ties-with-other-mods.md#ground-spotters-and-the-radio-pack-29-dec-2026)). Until then nothing of theirs is changed.
- **It sits beside AD4** ([air defence tie-ins](../signals-and-defence/air-defence-tie-ins.md): a laser mark guides bombs), which reads another author's mark and
  is not changed.
- **Risk: none of its own** [A]: the aircraft is already over the fight. No setting.

**As built** (29 Dec 2026, Signals and Society 0.601.0). Every figure and choice here is [A], for the owner to revise.

| What | How it is |
| --- | --- |
| Who can | Any aircraft of the player's in the air with a night sight, a full weapon sight or a targeting camera, whichever mod it comes from |
| Who marks | The best shot aboard who neither flies nor has a gun on a target. A co-pilot counts as free; a lone pilot does not |
| How far, how long | 100 cells, a camera as far as it sees. Four seconds to lay the sight, and laid anew every 20 seconds: Combat Extended's mark lasts 30 |
| How sharp | A camera 2.5, a night sight or a weapon sight 2.0, against the binoculars' 1.6: mounted and steadied, not held in the hand |
| What hides the target | A roof, smoke, fog or heavy snow. The dark, from a weapon sight only |
| The link | A station on the guns' map, or somebody there with a hand-held; for guns on another map, the way between tiles by voice or HF. **A faint link counts**: a call is said again until it is heard |
| Until when | Until the player says stop. It is not saved, as where a camera is kept is not |

- **Two halves.** The Combat Extended half (its marker, its mortars) is in `src/PhobosRadio.CombatExtended`; the aircraft half is in
  `src/PhobosRadio.Vehicles/AirSpotting.cs`. The first loads without Vehicle Framework and the second without Combat Extended, so they meet
  in `ArtilleryMarks` (`src/PhobosRadio/Services`), which another artillery mod can register with too.
- **What it does not do:** count a vehicle's own artillery among the guns it looks for. Such a gun may still fire at the mark.
- **Read, not copied:** Combat Extended's marker and mortars, in its published source and its build.

## Checked against the other designs

- **For the answers (29 Dec 2026):** `pf-s4` is after `pf-s2` (built) and changes no built row; `gs-s3` (the Spooky II's guns) keeps
  PF5 and PF11, which it does not touch. It reads the Mayday of [airmanship](../archive/airmanship.md) (built) to know who goes first. `pv-s1`
  works in the folders the Apache and Alligator were given on 22 Dec 2026 ([attack helicopters](../archive/attack-helicopters.md)), and
  `ar-s6`, a sketch, is still where she would take an attack-run kind. Row MV13 of [outstanding work](../outstanding-work.md) names
  `pv-s1`. JA15 joins `f35-s7`, the first part of air to air, since JA5 (her weapons over a map) is in that part; it had been noted
  under the held part, which was wrong.
- **Aeroplane flight** (list `pf`, all built): PV4 would add a row and a slice to it. It changes no built row; PF8's three go-rounds stay
  for a strip blocked by something that is not landing.
- **The Spooky II** (list `gs`): `gs-s3` has no go. PV7 adds a line to her record's "Her guns" section, nothing to her list.
- **The F-35B** (list `f35`): `f35-s18` (the Prowler jams radars over the world) reads the Prowler's jamming members, which did not
  change. PV6 adds a line under "Later, with a rival air force".
- **Airmanship** (list `am`): his ejection seats are his aircraft's own. Ours is JK11 of [keeping her](../aircraft/vehicle-f35b.md#keeping-the-f-35b-her-ground-her-upkeep-her-pilot-and-her-wreck-23-dec-2026), for
  the F-35B alone; nothing changes.
- **Attack runs** (list `ar`): `ar-s6` (other authors' aircraft taking a kind in XML) is where the SuperCobra would take a kind, after PV3.
- **Temporary patches**: none touched. `RearmOneKind` stays for all five aircraft.
- **Test rows:** row 299's part "an A-10 or Su-25 dodges shots in the air" was evidenced by our own dodge's note, which these jets no
  longer write. Row 3458 takes its place for the dodge; row 299 keeps its other parts.

## Thought through ahead

- **He renames or reshapes the dodge again.** Each patch finds its method by full name and stands down without it; the load report says
  "their code has changed". The A-10 would then have his dodge unscaled, never two.
- **A player on an older Close Air Support build** has no dodge from the mod and, from Vehicles 0.193.2, none of ours. The Workshop
  updates everyone, so this is brief.
- **His sliders at an extreme.** At +40 a jet's dodge is capped at 0.6 by his rule, and ours adds to a sound jet's figure only while a salvo lasts.
- **Other games:** nothing here is generic. The lesson that is: a postfix that must see another mod's final figure says so with a
  priority, since mods patch at different moments of the start.

## Who chose what

- **Agent choices on building PV3 (29 Dec 2026), for the owner to revise:** her shell, her parts' counts, no autopilot, her raid tier and
  loadouts, taking FAS's ceiling over the lower one, and leaving PV9 out of her slice.
- **The owner:** the review itself; "build a dodge" for these jets (21 Nov 2026); his aircraft stay as they are beside ours; the four
  answers in [the cards, answered](#the-cards-answered).
- **Agent choices of 29 Dec 2026, on the answers:** reading each answer as its slice's go, since each card described the whole of what
  is built; PV5's four answers and its grade; putting JA15 in the first part of air to air.
- **Agent choices, for the owner to revise:** fixing PV1 and PV2 at once, as faults under a rule the owner already set; taking our own
  dodge off rather than switching his off; running our postfixes last; which ideas became cards, and each card's lean.

## Sources

- potemkinvillager, [Supplemental Framework for VTOL Vehicle](https://steamcommunity.com/sharedfiles/filedetails/?id=3850384375) and his
  aircraft mods on the Steam Workshop; the builds installed on the owner's PC on 29 Dec 2026, read as decompiles kept outside the repository.
- potemkinvillager, [SupplementalFrameworkVTOL](https://github.com/potemkinvillager/SupplementalFrameworkVTOL) on GitHub: `AIRCRAFT.md`
  and the features and hooks guide for build 05h (documents only; the guide is older than the build installed).

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (29 Dec 2026):** PV1 and PV2, two faults of ours that his updates brought out, are fixed (D'thorga Patches 0.67.3, Vehicles
0.193.2; test row 3458). **The owner answered all four cards the same day, each as the agent leaned** ([the cards,
answered](#the-cards-answered)), and each answer is the go for its slice: `pv-s1` (the SuperCobra) and `pv-s2` (marking for artillery
from the air) in `config/designs/pv.json`, `pf-s4` (the queue for a busy strip) in the aeroplane flight list, and a new row, JA15, in
the F-35B's air to air (`f35-s7`). **The SuperCobra is built** (D'thorga Patches 0.68.0, Vehicles 0.194.0; [what she was
given](#pv3-as-built-the-supercobra), test rows 3495 to 3499), and so is **the queue for a busy strip**
(D'thorga Framework 0.986.0, test rows 3487 to 3492) and **marking for artillery from the air** (D'thorga Signals and Society 0.601.0,
test rows 3493, 3494 and 3500 to 3502); JA15 is not yet. Building the SuperCobra brought out PV9, below, which is not fixed.
