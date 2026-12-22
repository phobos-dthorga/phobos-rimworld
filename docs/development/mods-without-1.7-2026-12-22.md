# Mods we tie into that do not declare RimWorld 1.7 (22 Dec 2026)

**Status (22 Dec 2026, evening):** the owner answered all three cards, and the IRBM fork is now checked ([below](#the-fork-checked)). No
code changed. One card waits: `mw-irbm-move`, stay on the fork or go back.

**The owner's answers (22 Dec 2026):**

- **IRBM**: "Check it, then decide", and they downloaded the fork for it.
- **Trains of the Rim's continuation**: do not follow it ("hard NO"). We tie into the original only.
- **Trains of the Rim and Spaceship Turret Hull count as abandoned**: yes, both. A fault met in either is ours to patch, and goes in
  the [temporary patches](temporary-patches.md) register. An update from either author reverses this.

Which of the mods ours work with still say only "1.6" or older, whether anybody still looks after them, and what of ours leans on
them. **Not declaring 1.7 does not mean broken or abandoned**: the owner plays all 14 on 1.7, and the game loads a mod's 1.6 files.

## Read this first

- **InterRim Ballistic Missile (IRBM) has a 1.7 successor.** An
  [unofficial fork](https://steamcommunity.com/sharedfiles/filedetails/?id=3854506822) by 49C-10 says it is "maintained by me with
  permission from the original author". It came out on 12 Dec 2026, was updated on 21 Dec, and its maintainer answers and fixes
  faults within a day or so. **Its code is now read**: our patches still fit, with one gap ([below](#the-fork-checked)).
- **Never subscribe to a fork and its original together, unless the fork has a package ID of its own.** Where two Workshop mods
  share one, the game logs an error and ignores one of them (`Verse.ModLister.TryAddMod`, read in the 1.7 code).
- **Do not unsubscribe from the original IRBM yet**: our mods are built against its folder.
- **None of the other 13 needs action from the owner today.** No missing-method or type-load error, and no Adaptive Storage colour
  error, is in the owner's last two logs (22 Dec 2026, game 1.7.5041).
- **Two look abandoned: Trains of the Rim and Spaceship Turret Hull.** The rest are active, or quiet with an author still about.
- **Combat Extended is close**: its development branch already declares 1.7. Expect a large update; recheck our tie-ins then.

## The 14, one by one

"Active" means the author updated or answered in about the last three months. "Quiet" means neither. "Looks abandoned" means over a
year with no update and no answer to players. These verdicts are the agent's, for the owner to overrule.

| Mod | Last Workshop update | Verdict | On 1.7, players and authors say | Successor |
| --- | --- | --- | --- | --- |
| InterRim Ballistic Missile | 30 Jun 2026 | **Quiet, handed on** | Nobody says it works or fails as a whole. One reports a watched map that will not close (20 Dec) | **Yes, with permission** (above) |
| Combat Extended | 15 Oct 2026 | **Active**: commits to 19 Dec | Two say the 1.6 build works; one says an unofficial update fixed a fault for them | Not needed. Unofficial ones are mentioned; not looked up |
| Adaptive Storage Framework | 14 Jun 2025 | **Active**: an author answered on 20 Dec | Mixed: "works fine", and errors that stop pawns being drawn | Unofficial, [3854181992](https://steamcommunity.com/sharedfiles/filedetails/?id=3854181992); see below |
| RimThunder - Roaring Tiger | 13 Jul 2025 | **Quiet**; its author is busy on other mods, and RimThunder - Core declares 1.7 | One report: the M113 cannot cross world tiles and the Abrams will not take steel ammunition (19 Nov). The M113 fault was reported in June too, so it is older than 1.7 | None seen |
| More Injuries (Continued) | 22 Aug 2025 | **Active, slowly**: on 30 Oct the author said a small 1.7 update is hoped for; new work was merged on GitHub in May 2026 | Three say it works; two say some pawns do not die when they should | None published that we saw |
| Trains of the Rim | 26 Aug 2025 | **Looks abandoned** | Nobody reports either way | Unofficial, [3858574362](https://steamcommunity.com/sharedfiles/filedetails/?id=3858574362); see below |
| Hemofungus Continued | 19 Jun 2025 | **Quiet**; no comment at all in 180 days | Nothing said. It has no code, only Defs and pictures, so little can break | None seen; it is itself a continuation |
| Spaceship Turret Hull | 27 Jul 2025 | **Looks abandoned**: released and last touched on one day | Nothing said | None seen |
| GTek's Vehicles - Oshkosh L-ATV | 28 Aug 2025 | **Active**: the author answered on 23 Sep 2026 | Nothing said; no code of its own | Not needed |
| VFE Factories: Buffs and tweaks | 3 Jun 2026 | **Active**: the author answered on 4 Dec | **Its author says it works on 1.7**; the tag waits on a rebuild | Not needed |
| Complementary Odyssey | 1 Aug 2026 | **Active**: the author is working through their mods for 1.7 | **Its author has met no problem on 1.7** (30 Nov) | Not needed |
| Simple Sidearms | 13 Aug 2025 | **Quiet** | **At least seven players say it works** | An unofficial one was announced on 8 Dec; its link was not in the comment we read |
| Ushanka's Biological Warfare | 30 Dec 2025 | **Quiet** | Players ask; nobody has answered | None seen |
| More Injuries: Organ Failure | 3 Oct 2026 | **Active**: waits for More Injuries' own 1.7 update | One player uses it without obvious problems | Not needed |

## What of ours leans on each

From the [tie-in register](tie-in-register.md), [temporary patches](temporary-patches.md) and each mod's `LoadFolders.xml`.

| Mod | What of ours uses it | If it broke or went away |
| --- | --- | --- |
| IRBM | **Patches**: temporary rows 7 (paced strike), 16 (guns see Combat Extended's shells) and 32 (power sum), our blast and radiation model. **Signals and Society**: radar, interceptors, relays seen by telescope | The most to lose: two assemblies of ours are built against its `IRBM.dll` |
| Combat Extended | Six of our mods; temporary rows 18 and 31, part of 13 and 16; the guns-and-sidearms rules | Large. Recheck every row when 1.7 arrives |
| Adaptive Storage Framework | No code. Factory Additions loads after it; the corpse-fridge hopper is a building made with it | Little of ours; much of the owner's storage |
| Roaring Tiger | Vehicles: loadouts, raid preset | Those stop loading, nothing else |
| More Injuries | Medical: fluids, decompression, gangrene, oxygen, triage, dosing, and the save bridge that guards its first load | Medical falls back to its own conditions. Its reported "pawns do not die" is worth remembering if the owner sees one |
| Trains of the Rim | Vehicles: locomotive boilers; steam engines never stalled by an EMP | Those stop loading |
| Hemofungus, Complementary Odyssey, Biological Warfare | Factory Additions: granulator and factory bills. Medical also reads Biological Warfare's antiserums as cures | The bills go |
| Spaceship Turret Hull | Patches: its Combat Extended support, which the mod itself lacks | The patch stops loading |
| L-ATV | Vehicles: loadouts, raid preset | Those stop loading |
| Simple Sidearms | Patches: the loop guard for weapons (**seen working in the owner's log on 22 Dec**) | The guard has nothing to do |
| VFE Factories: Buffs and tweaks | Load order only | Nothing |
| Organ Failure | Medical: recognised by name | Little |

## The three with a fork

### InterRim Ballistic Missile

- **What the fork's page says it changes**: strike effects and range rings that 1.7's renderer broke, sharper missile pictures,
  building under More Roofs' barrier roofs, guns that shoot at orbital debris, meteorites and drop pods, interceptors against
  satellites, and optional nuclear effects. The original's players still ask for 1.7, and its uploader is in none of the newest 50 comments.
- **Its maintainer says it can replace the original in a running save** (15 Dec), and expects the add-ons to work (12 Dec).
  "IRBM Vanilla Retexture", which the owner has on, was not checked against it.
- **Our risk is in the parts it changed.** Our patches hook its close-in guns (`Building_CIWS`) and its strike
  (`StrategicImpactCountdown`), and the fork worked on both. Interceptors against satellites may also touch our own satellites.
- **Until the owner moves, our patches stay as they are.** By AGENTS.md an abandoned project's faults are ours to patch. This one is
  handed on, not dropped: a fault that is in the fork too has a maintainer to report it to; one only in the original stays ours.

#### The fork, checked

Read on 22 Dec 2026 from the two installed copies: a comparison of the two `IRBM.dll` builds, the fork's own `Source` folder, and the
owner's log and patched Defs. "Companion questions handoff", another session, compared them first; this session checked its main points
again.

- **The owner is already playing the fork.** Both copies are subscribed and both are `kazepsi.irbm`. The start of 5:09 pm logged "Tried
  loading mod with the same packageId multiple times", and the patched Defs written at 5:11 pm hold six silo parts only the fork adds.
- **Nothing we patch has changed.** Of the original's 1,487 declarations, 1,486 are the same; the other is `Building_CIWS` itself, which
  now also counts as something others can target. No method is gone or has a new body, and the Defs folder is identical.
- **So rows 7, 16 and 32 are still needed on the fork**: the slow strike, the guns blind to Combat Extended's shells and the power sum
  are all as they were. Each now has a maintainer who could be told.
- **The fork's own work is a second file, `IRBM17.dll`**, which patches the first with Harmony, as ours do.
- **One real clash: enemy parachute loads.** Its `Interception.ValidateTarget` refuses every falling thing but drop pods, meteorites and
  debris, so that shuttles carrying prisoners are not shot. Our parachute loads (`PhobosParachuteFaller`) are refused with them, so
  **IRBM's guns no longer shoot at enemy parachute drops** while the fork is loaded. A small patch of ours would let them through again.
- **No clash found, by reading**: enemy aircraft and Combat Extended's shells pass through to the original code, and its satellite
  interceptors look only for IRBM's own satellites, not ours.
- **Perhaps one small one**: its option to dry up lakes after a nuclear strike (off by default) hooks the same moment as our blast model,
  and may do nothing with ours on. Not settled.
- **Our build finds only the original** (`Directory.Build.targets`, by Workshop number 3682304832), so **unsubscribing from it breaks
  our build** until that line knows the fork.
- **Going back** after saving on the fork loses its per-silo satellite settings, and may log an error or two on the first load
  (inferred, not seen).
- **Not checked**: "IRBM Vanilla Retexture" on the fork, and anything in play.

### Adaptive Storage Framework

- **The fault is real but narrow.** On 1.7 its stored-item colour code calls a list method whose form changed
  ([issue 39](https://github.com/bbradson/Adaptive-Storage-Framework/issues/39)), so some storage buildings, those of Adaptive
  Ideology Storage among them, throw errors and can stop pawns being drawn. The owner has that mod on; the error is not in their last two logs.
- **Agent's advice: stay on the original.** One of its authors, bradson, is answering, and says it builds for 1.7 with no
  other change. bradson criticised a fork for unrelated changes; the Workshop fork's author says that was a different one. The fork shares the original's package ID.
- **If the error appears** (`EnsureCapacity` in the log), that fork's page says it fixes exactly this.

### Trains of the Rim

- **The successor is far more than an update.** Three days old, marked work in progress and AI-assisted by its author's own notice, it
  adds high-speed rail, handcars, raids, station levels and more. We saw no word of the original author's permission in what we read of its page.
- Our boilers and EMP rule name the original's locomotives, so they would need checking against it.

## How this was checked

- **The list**: each About.xml of the mods in `config/source-repos.json`, read again on 22 Dec 2026. 14 of those installed lack 1.7,
  the same number as that morning. `python scripts/version-readiness.py --all` counts 75 of the owner's 405 active mods in all.
- **Players' and authors' words**: `python scripts/workshop-research.py report` and `comments`, the newest 50 for each. The tool
  marks only the uploader's own replies, so another team member's answer can be missed.
- **Repositories**: last commits, branches, forks and issues on GitHub for the nine that have one.
- **Not checked**: Discord, where several of these authors post, and Steam's Workshop search, which was failing that day. The forks above
  came from players' comments, so **"none seen" is not "there is none"**.

## Look again

When Combat Extended or More Injuries updates, or in about a month: `python scripts/update-check.py`, then the first bullet above.
