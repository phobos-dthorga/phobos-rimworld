# Player docs refresh, with new pictures (5 Dec 2026)

**Status (5 Dec 2026):** night 24's pictures are picked and in (three heroes, thirteen guide scenes); night 25's, made ahead of their features, are archived and wait for them. Writing: Radio is split into twelve pages (W1, and W2 and W3 for them), working vehicles into eight, vehicles on the road, patches and medical into four each, aircraft into two (W4 done); the READMEs of Radio and Framework (W5 done); every README opens with its picture (W7 done); W6 waits for release; getting started is done; W8 (figures and diagrams, page by page) is what remains.

The owner, 5 Dec 2026: queue hero pictures for **D'thorga Chemistry** and **D'thorga Weather**, then bring the player docs up to date:
"more concise, relevant, and in-line with where we stand today". **"Don't begin this until the GPU queue actually runs, because I'm
still actively implementing new features."** New pictures go in where they help the docs most, after a fresh review of the last one
([docs and pictures audit](docs-pictures-audit.md), 28 Nov 2026).

## The queue

**On the owner's go, with the game closed:**

```text
python scripts/art-run.py night .local/art/night-24.json --stop-at HH:MM
```

That plan holds four requests, in this order. Its dry run passed: **200 pictures and 6 sounds, about three and a half hours** by earlier
nights' times (7 s a schnell picture, 20 s a Z-Image one, 2.6 min an icon; agent's estimate). The scenes are done in the first half hour.

| Request | Tries | What for |
| --- | --- | --- |
| `assets/phobos-previews/requests/night-24-heroes.json` | 36 | Chemistry, Weather and Radio, two wordings each. Chemistry's and Weather's previews are drawn by script from the mod's own sprites; every other mod has a painted scene. **Radio** (the owner's yes, 5 Dec 2026) is the darkest of the set, and keeps its picture unless the owner picks a new one |
| `assets/phobos-previews/requests/night-24-docs.json` | 96 | Fourteen scenes for the guide, below, and the six heroes again by Z-Image (it painted a black bar over the lower third for the first wording, so the rest were reworded as on night 18) |
| `assets/phobos-sounds/requests/night-24-sounds.json` | 6 | The hydraulic pump (S110) and the turbocharger (S114), in new wordings: night 12's tries were turned down |
| `assets/phobos-radio/requests/night-24-icons.json` | 68 | Seventeen icons that borrow another picture today, four tries each: ten kinds of letter in the mail window, six telescope achievements, and the tanker's button that sells to a town |

**The sounds and icons are the agent's addition**, to use the rest of a night the owner said would not be filled (5 Dec 2026). Take either
step out of the plan to leave it. The power lines' buttons were looked at and left: they are drawn by script and read clearly.

**Agent's choices, for the owner to revise:** the recipe is night 18's (six tries a wording: Flux.1-schnell four, Z-Image two; 1280 x
720; words added later by script). Seeds 2 and 4 of schnell are left out, because they painted torn paper edges and false signatures
that night. Scenes are worded by plain shapes, not machine names (`assets/AGENTS.md`).

| Scene | For |
| --- | --- |
| `guide-power-lines` | Power lines: written since the last review, no picture |
| `guide-help-from-others` | Help from other factions: the same |
| `guide-radio-desk` | Radio: the desk, calls, evenings on the air |
| `guide-radio-hf` | Radio: HF |
| `guide-radar` | Radio: radar and missile batteries |
| `guide-telescopes` | Radio: telescopes |
| `guide-satellites` | Radio: to and from orbit |
| `guide-radio-mail` | Radio: the inbox, letters and mailbags |
| `guide-care-tape`, `guide-care-recording` | Radio: the Care folder and tapes, added just before the run. The owner: "I think, honestly, this is our biggest hero feature" |
| `guide-air-rescue`, `guide-fire-from-the-air` | Aircraft: the air ambulance, and fires |
| `guide-burns-and-smoke`, `guide-radiation` | Medical: those two parts |

**Just before the run, look again**: a feature built since may want a scene, or a scene here may no longer be true.

## Night 25: made ahead of their features

The owner, as night 24 began: "We have tapes, camcorders, and oh so much more. So you might want to look into the design notes for a few
slices ahead on everything", and "I'd rather waste electricity than time". `.local/art/night-25.json` starts when night 24 ends, and stops
at 20:00 or when the game opens.

| Request | Tries | What for |
| --- | --- | --- |
| `assets/phobos-previews/requests/night-25-scenes-ahead.json` | 144 | 24 scenes |
| `assets/phobos-sounds/requests/night-25-sounds-ahead.json` | 111 | 37 sounds, S210 to S246 ([the catalogue](../art-and-sound/sound-catalogue.md#made-ahead-of-their-features-night-25-5-dec-2026)). Six are for things built and silent today: the weather screen, the barometer, the line transformer, the great dish, its tapes and the tape wallet |
| `assets/phobos-radio/requests/night-25-icons-ahead.json` | 120 | 40 buttons and icons |

**The designs they are for:** [care by mail](radio-care-mail.md), [the radio station for music and talk](../radio/radio-broadcast-station.md),
[the living region](../world/living-region.md), [listening to the ground](../world/weather-station.md#listening-to-the-ground-seismographs-and-geophones-5-dec-2026), [laptop, pocket terminal and phone](../mail-and-data/remote-mail-and-data.md#a-laptop-a-pocket-terminal-and-a-mobile-phone-4-dec-2026),
[working boats](../boats-and-submarines/working-boats.md), [farm production](../farming/farming-production.md) and [the weather station](../world/weather-station.md).

- **They wait on the shelf.** Whoever builds one of these features looks here first, and offers its tries on the Picks page then. The owner
  is not asked to choose art for what is not built.
- **Nothing that stands in the game world is among them** (the recorder, the camera part, the tape shelf, a boat): those are bought, one
  card each, by `assets/AGENTS.md`.
- **Where each icon would ship is the agent's guess**, in its request's `art_plan`. The building session settles it.

## After the run

1. Contact sheets, then every scene offered on D'thorga Companion's Picks page, as night 18's were.
   The icons go through the background masks and `review_cards.py sprites`, and the sounds through `sound_review.py --offer`.
2. The picks are titled with `scripts/art/make_preview.py` and shipped with their records, as
   `assets/phobos-previews/ship_night18_scenes.py` did. The picked heroes replace `About/Preview.png` (a fix version of each mod), and the
   guide's alt texts and the records of the drawn previews change with them.
3. Every try goes to the art branches.
4. The house style model's pick rate is counted again (`python scripts/art/lora_experiment.py tally`).
5. **The writing begins.**

## What the writing should look at

A first look on 5 Dec 2026, to be done again when it begins. The guide is 21 pages and about 130,000 words.

| # | Found | Proposal (agent's) |
| --- | --- | --- |
| W1 | **Radio is a third of the guide**: one page of 2,426 lines, about 41,600 words | Split it, as the vehicles' page was: the desk and calls; towns and evenings; convoys and links; HF; radar and air defence; orbit, satellites and telescopes; mail. The six radio scenes above fit those pages, or their headings if it stays whole |
| W2 | **Version history in the text**: about 200 lines of Radio say "from 0.x", and a few in six other pages. The rule says the guide tells what is true today (`docs/AGENTS.md`) | Take them all out; changelogs hold them |
| W3 | Sections stand in the order they were built, so one subject is told in several places | Order each page by what a player does first, then by how often they need it |
| W4 | The next longest: working vehicles (756 lines), vehicles on the road (719), patches (581), aircraft (503), medical (439) | Shorten; move figures few players need to the mod's README |
| W5 | READMEs: Radio's is about 11,300 words and Framework's 8,600, beside 750 to 3,400 for the others | The README keeps requirements, settings and figures; what the guide tells is linked |
| W6 | The guide says that nothing is on the Steam Workshop yet, and that installing is from source | True until the items are public. Check it then, with getting started |
| W7 | No mod README opens with a picture, and working vehicles has no scene (D4 and D1 of the last audit, still open) | Each mod's `About/Preview.png` at the top of its README; the Vehicles one at the top of working vehicles |
| W8 | Chapters have few figures from the mods' own textures, and few diagrams of a chain of events (D2 and D3 of the last audit, still open) | Decide page by page while writing |

## Done so far

- **Radio split (W1)**, 5 Dec 2026: the one page of about 42,000 words is now twelve, about 25,000 words in all, each with its gotchas first and no
  version history: [the first station](../../player-guide/radio.md), [talking](../../player-guide/radio-people.md), [towns](../../player-guide/radio-towns.md),
  [on the road](../../player-guide/radio-convoys.md), [HF](../../player-guide/radio-hf.md), [radar](../../player-guide/radar.md),
  [satellites](../../player-guide/radio-satellites.md), [telescopes](../../player-guide/radio-telescopes.md), [mail](../../player-guide/radio-mail.md),
  [research together](../../player-guide/joint-research.md), [care letters and tapes](../../player-guide/care-and-tapes.md) and
  [the logbook](../../player-guide/radio-log.md). `radio.md` stays the front page, as the setup wizard's guide link names it. Every old
  `radio.md#...` link in the docs and the Radio README points at its new page. Figures that few players need (each antenna upgrade's weight,
  each step of a relay's channel sums) were cut short; the README keeps the full figures. The care-mail work going on beside this adds to
  `care-and-tapes.md` and `radio-mail.md` from now on.
- **Working vehicles split (W4, first part)**, 5 Dec 2026: about 13,200 words in one page are now about 9,750 in eight, each with its
  gotchas first and no version history: [the front page](../../player-guide/working-vehicles.md) (the fleet, shared buttons, upgrades,
  sounds), [ore trucks](../../player-guide/ore-trucks.md), [the bulk tanker](../../player-guide/bulk-tanker.md),
  [the generator set](../../player-guide/generator-set.md), [trailers](../../player-guide/trailers.md),
  [the field kitchen](../../player-guide/field-kitchen.md), [truck armour](../../player-guide/truck-armour.md) and
  [the Osprey and the Spartan](../../player-guide/osprey-and-spartan.md). The other mods' vehicles table, figures few players need, moved to
  [D'thorga Vehicles' README](../../../mods/PhobosVehicles/README.md#other-mods-vehicles). Long lists became tables; the kitchen's
  drinking and washing on the road now points to [camping](../../player-guide/camping.md#food-and-water-on-the-road), which already said
  it. Reading the Defs added what the page had left out: the truck fire suppression kits, and what the survey truck's arrays do.
- **Vehicles on the road split (W4)**, 5 Dec 2026: about 9,900 words became about 6,750 in four pages:
  [driving on a map](../../player-guide/vehicles-on-the-road.md) (grip, drivers, hills, fuel, thin air, towing, winching),
  [convoys and remote driving](../../player-guide/convoys-and-remote.md), [journeys](../../player-guide/journeys.md) on the world map, and
  [the fleet and the service yard](../../player-guide/fleet-and-yard.md). Every "from Framework 0.x" note is gone. The engine-load detail
  few players need (old diesels' alternators, idle speed under load) was cut; the engines and drivetrain reference keeps the sums.
- **Patches split (W4)**, 5 Dec 2026: about 8,900 words became about 5,500 in four pages: [the front page](../../player-guide/patches.md)
  (the mod-by-mod table and the small fixes), [jets, bombs and rockets](../../player-guide/patches-aircraft.md),
  [nuclear strikes and radiation](../../player-guide/patches-nuclear.md) and [colony work](../../player-guide/patches-colony.md). Version notes and
  "what it used to cost" columns are gone. The README's list showed two gaps: a Vehicle Framework fix for a vehicle saved mid-burst,
  now listed, and the retired Prison Labor guard, now a line saying to keep Prison Labor up to date.
- **Aircraft split (W4)**, 5 Dec 2026: about 6,600 words became about 4,000 in two pages: [aircraft and sling
  loads](../../player-guide/aircraft-and-sling-loads.md) (take-off, avionics, engines, fuel and height, the world map, the sling, air
  defence) and [drops and rescue from the air](../../player-guide/air-drops-and-rescue.md) (parachutes, allies' supply drops, water drops,
  the air ambulance).
- **Medical split (W4)**, 5 Dec 2026: about 6,550 words became about 5,400 in four pages: [the front page](../../player-guide/medical.md)
  (injury to recovery, triage, equipment, More Injuries in an old colony), [burns, smoke and gas](../../player-guide/medical-fire-and-gas.md),
  [doctors who dose](../../player-guide/medical-doses.md) and [radiation](../../player-guide/medical-radiation.md). Its old text said both that
  mechanoid doctors dose and that they give no drugs; the code (`DoseService`) shows they dose, so the guide says that. Two recent
  changes were added: another home's report says what its care lacks, and bedside machines leave a no-care patient alone.
- **W5, Radio's README** went from 12,138 words to about 8,300. Its gotchas lost their version history; what it adds is one line
  for each of the twelve guide chapters, with care letters, tapes and friends by letter first (session 5d asked for that, as the
  owner calls them the biggest hero feature); a few small things no chapter covers keep a line each. Its figures and settings stay,
  and a check of its settings table against the code found fifteen settings with no row, now added.
- **W5, Framework's README** was already mostly its settings (about 7,000 of its 8,600 words), with little history and a short
  list of what it adds linking the guide; it stays so. Its opening and first gotcha now point to Tested in game instead of listing
  what passed, and the same check against the code found three settings with no row, now added. A check that every setting has a
  README row would catch these in the gate: a tool to build, if the owner wants it.
- **W6, the Workshop**: every mod but Chemistry has a Workshop item now, but all ten are held, none public (`python scripts/workshop.py status`,
  5 Dec 2026). So "nothing is on the Steam Workshop yet" stays true for players; check it again when the owner releases.
- **W7, pictures**: every mod's README opens with its `About/Preview.png`, described as the guide describes it, and working
  vehicles opens with the Vehicles one.
- **Night 24's pictures are offered on the Companion's Picks page** (5 Dec 2026): 17 picks, three heroes of 16 tries and 14
  guide scenes of 6, each with the agent's lean in its note and the page it is meant for; the two sounds too.
- **Getting started** was already close to today: its settings introduction says the wizard and the search box once, "two
  settings" that listed three now says three, and the radioisotope generators lose their version tags. A sweep of the whole
  guide found six more "from 0.x" in factory, power lines, supply network and the vehicle workshop, now gone.
- **Night 24's picks are in** (5 Dec 2026): new heroes for Weather, Chemistry and Radio, and a scene at the top of eleven chapters
  (care letters and tapes, power lines, help from other factions, talking on the radio, HF, radar, telescopes, mail, drops and rescue,
  burns and smoke, radiation), with two more lower down (the counsellor, the water drop). The owner refused every try of the
  satellites' scene (the dish far too small, and the person seemed to eat out of it), so radio to orbit has no picture yet. It is redrawn
  in night 26 (the owner's card of 5 Dec 2026), with a big dish on the truck and the person apart from it, reading a screen, beside
  the two refused mail icons (from the road; a town's request).
