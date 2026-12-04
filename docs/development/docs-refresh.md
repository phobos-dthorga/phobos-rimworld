# Player docs refresh, with new pictures (5 Dec 2026)

**Status (5 Dec 2026):** the pictures are queued and not made; the writing has not begun, and waits for the pictures' run (owner).

The owner, 5 Dec 2026: queue hero pictures for **D'thorga Chemistry** and **D'thorga Weather**, then bring the player docs up to date:
"more concise, relevant, and in-line with where we stand today". **"Don't begin this until the GPU queue actually runs, because I'm
still actively implementing new features."** New pictures go in where they help the docs most, after a fresh review of the last one
([docs and pictures audit](docs-pictures-audit.md), 28 Nov 2026).

## The queue

**On the owner's go, with the game closed:**

```text
python scripts/art-run.py night .local/art/night-24.json --stop-at HH:MM
```

That plan holds two requests, heroes first. Its dry run passed: **96 pictures, about 20 minutes** by night 18's times (7 s a schnell
picture, 20 s a Z-Image one; agent's estimate).

| Request (`assets/phobos-previews/requests/`) | Pictures | What for |
| --- | --- | --- |
| `night-24-heroes.json` | 24 | Chemistry and Weather, two wordings each. Both have a preview today, drawn by script from the mod's own sprites; every other mod has a painted scene |
| `night-24-docs.json` | 72 | Twelve scenes for the guide, below |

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
| `guide-air-rescue`, `guide-fire-from-the-air` | Aircraft: the air ambulance, and fires |
| `guide-burns-and-smoke`, `guide-radiation` | Medical: those two parts |

**Just before the run, look again**: a feature built since may want a scene, or a scene here may no longer be true.

## After the run

1. Contact sheets, then every scene offered on D'thorga Companion's Picks page, as night 18's were.
2. The picks are titled with `scripts/art/make_preview.py` and shipped with their records, as
   `assets/phobos-previews/ship_night18_scenes.py` did. The two heroes replace `About/Preview.png` (a fix version of each mod), and the
   guide's alt texts and the records of the drawn previews change with them.
3. Every try goes to the art branches.
4. **The writing begins.**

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
