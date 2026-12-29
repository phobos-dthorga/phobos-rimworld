# potemkinvillager's updates of 22 to 29 Dec 2026: what changed for us

**Status (29 Dec 2026):** PV1 and PV2, two faults of ours that his updates brought out, are fixed (D'thorga Patches 0.67.3, Vehicles
0.193.2; test row 3458). **The owner answered all four cards the same day, each as the agent leaned** ([the cards,
answered](#the-cards-answered)), and each answer is the go for its slice: `pv-s1` (the SuperCobra) and `pv-s2` (marking for artillery
from the air) in `config/designs/pv.json`, `pf-s4` (the queue for a busy strip) in the aeroplane flight list, and a new row, JA15, in
the F-35B's air to air (`f35-s7`). None of the four is built yet.

The owner asked (29 Dec 2026): "see if anything of ours needs changing, or anything new of his needs adapting towards". The same
request asked about Hard Burn, which has [a record of its own](hard-burn-review-2026-12-29.md), written the same day.

## Read this first

- **Two things of ours were wrong in the owner's game, and both are fixed.** The A-10 and Su-25 dodged every shot twice (PV1). A damaged
  Harrier or Prowler no longer dodged less (PV2). Both came from his updates of 28 and 29 Dec, not from a change of ours.
- **Nothing of ours broke by name.** All 1,697 of our patch targets and by-name lookups still exist, and all 798 Def names in our XML
  patches ([tool] `update-check.py`, 29 Dec 2026). That says the names exist, never that the code behaves: PV1 and PV2 were found by
  reading what his new code does.
- **His framework no longer slows the start.** It cost 88 s a launch on 7 Dec and up to 195 s by 16 Dec; it now costs about 3.5 s
  ([tool] `startup-impact.py`, six launches of 29 Dec). The report we drafted for him is no longer needed (PV8).
- **His Attack Helicopters gained a third aircraft, the AH-1W SuperCobra**, which our parts and loadouts do not cover (PV3). The mod is
  switched off in the owner's list today.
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
| PV3 | **The AH-1W SuperCobra in the fold**, as the Apache and Alligator are: shell cost and parts bill, loadout, cruise figures, self-protection node, sky traffic, a raid preset. Her rockets and missiles checked against our fabricator bills in the same slice | Row MV13 of [outstanding work](outstanding-work.md); the same seven files as [attack helicopters](archive/attack-helicopters.md). Without it she sits below the vehicle standard when the mod is on | `pv-supercobra` |
| PV4 | **A queue for a busy strip.** Our aeroplanes go round when a strip is blocked, and three go-rounds end the landing (PF8). His now wait their turn, with low fuel first | A new row for [aeroplane flight](aeroplane-flight.md): an aircraft whose strip another is landing on circles without spending a go-round, and one calling Mayday or low on fuel goes first. Our own code | `pv-strip-queue` |
| PV5 | **An aircraft marks for artillery.** His helicopters' co-pilot places Combat Extended's artillery marker from the air | Ours: any aircraft with a night sight or targeting fit could do the same. It must follow RT4 of [radio ties](radio-ties-with-other-mods.md) (marking asks the radio link) and sits beside AD4 (a laser mark guides bombs) | `pv-air-spotter` |
| PV6 | **Air targets, both ways.** His helicopters' new air-to-air missiles pick targets by his own aircraft classes, so they cannot see our aircraft in the air, and JA5 (the F-35B's gun and missiles over a map) cannot yet see his | Belongs with [the F-35B's air to air](vehicle-f35b-air-to-air.md), which is held for a rival air force (`fa-s7`). A note is added there | `pv-air-targets` |
| PV7 | **Firing down from the air.** His framework lets an airborne aircraft's guns shoot over walls, with a cover chance of 0.25 [his figure], for his own aircraft | For the Spooky II's guns (`gs-s3`), which are ours, with our own code. Read his rule before building ours; a note is added to [her record](vehicle-ac130u.md). No card: nothing to choose yet | — |
| PV8 | **The report on his slow start is no longer needed.** He fixed it the way the draft proposed | Marked in the owner's tracker; [the review of 7 Dec](new-mods-review-2026-12-07.md) says so | — |

**His new settings, for the owner to know of** (his mod's settings, Supplemental Framework for VTOL Vehicle): **Stronger flares** (a
tick), and three sliders, **jet**, **transport** and **helicopter evasion**, each −40 to +40 points in steps of 5. Ours scales whatever
they leave.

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
| `pv-s1` | **The AH-1W SuperCobra in the fold**: shell cost and parts bill, loadout with her real engines, cruise figures, self-protection node, sky traffic, a raid preset, and her rockets and missiles checked against our fabricator bills | PV3 | Nothing: the answer is the go |
| `pf-s4` (list `pf`) | **A queue for a busy strip**: row PF13 of [aeroplane flight](aeroplane-flight.md#pf13-a-queue-for-a-busy-strip-added-29-dec-2026) | PV4, PF13 | Nothing: the answer is the go |
| `pv-s2` | **An aircraft marks for artillery**, below | PV5 | Nothing: the answer is the go |
| `f35-s7` (list `f35`) | Row JA15 of [the F-35B's air to air](vehicle-f35b-air-to-air.md): air targets both ways with his aircraft | PV6 | That slice's own go, not given |

### PV5 as a behaviour: marking for artillery from the air

| The question | The answer |
| --- | --- |
| **What it lets the player do** | Mark a target for Combat Extended's mortars and guns from an aircraft of ours that has a night sight or a targeting fit and a crew member free to work it |
| **What it stops them doing** | Marking from an aircraft with no sight, with every seat busy flying or shooting, or with no radio link to the guns |
| **How it changes the way they play** | An aircraft with a sight is worth holding over a fight for the guns' sake, and the radio link to it matters in that fight |
| **Who else notices** | The gun crews, whose aim improves; the enemy under the shells. Nothing else [A] |

- **Our own code** [O], in the Combat Extended tie-in, loaded only with it. Nothing of potemkinvillager's is copied or needed.
- **The link first.** RT4 of [radio ties](radio-ties-with-other-mods.md) (marking asks the radio link) is **designed, not built** [C: no
  code of ours names Combat Extended's marking today]. `pv-s2` builds RT4's rule for an aircraft that marks. Whether it also applies it to
  a spotter on the ground, as RT4 says, changes play for everyone with Combat Extended: the session asks by card before it does.
- **It sits beside AD4** ([air defence tie-ins](air-defence-tie-ins.md): a laser mark guides bombs), which reads another author's mark and
  is not changed.
- **Risk: none of its own** [A]: the aircraft is already over the fight. No setting.

## Checked against the other designs

- **For the answers (29 Dec 2026):** `pf-s4` is after `pf-s2` (built) and changes no built row; `gs-s3` (the Spooky II's guns) keeps
  PF5 and PF11, which it does not touch. It reads the Mayday of [airmanship](airmanship.md) (built) to know who goes first. `pv-s1`
  works in the folders the Apache and Alligator were given on 22 Dec 2026 ([attack helicopters](archive/attack-helicopters.md)), and
  `ar-s6`, a sketch, is still where she would take an attack-run kind. Row MV13 of [outstanding work](outstanding-work.md) names
  `pv-s1`. JA15 joins `f35-s7`, the first part of air to air, since JA5 (her weapons over a map) is in that part; it had been noted
  under the held part, which was wrong.
- **Aeroplane flight** (list `pf`, all built): PV4 would add a row and a slice to it. It changes no built row; PF8's three go-rounds stay
  for a strip blocked by something that is not landing.
- **The Spooky II** (list `gs`): `gs-s3` has no go. PV7 adds a line to her record's "Her guns" section, nothing to her list.
- **The F-35B** (list `f35`): `f35-s18` (the Prowler jams radars over the world) reads the Prowler's jamming members, which did not
  change. PV6 adds a line under "Later, with a rival air force".
- **Airmanship** (list `am`): his ejection seats are his aircraft's own. Ours is JK11 of [keeping her](vehicle-f35b-keeping.md), for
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
