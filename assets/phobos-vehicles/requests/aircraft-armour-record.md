# The C-27J's armour pictures: two goods and five kit icons (29 Dec 2026)

**Status (29 Dec 2026):** the two goods are picked and ship with D'thorga Vehicles 0.192.5 (piece `gp-s1.3`); of the five icons, the crew armour, the heavy crew plates (Vehicles 0.198.1) and the hold matting (try 2921, Vehicles 0.199.1) were picked on 30 Dec 2026; the engine guards and the glazing wait for another night (piece `gp-s1.2`). Both are pieces of
[aircraft protection](../../../docs/development/aircraft/aircraft-protection.md) (GP6 to GP10, GP21).

The owner's go: card `gp-armour-pictures`, 29 Dec 2026, "Yes, all seven", up to US$1 in all; the paid run of the two goods at most US$0.35, given by starting its session the same day.

## The two goods, paid

[aircraft-armour-goods-paid.json](aircraft-armour-goods-paid.json): OpenAI gpt-image-2.6-sunburst at medium quality, 1024 by 1024, two tries each. **Spent: US$0.189 of the US$0.35 cap**, four pictures at US$0.047.

| Picture | Try 1 | Try 2 | The owner's pick |
| --- | --- | --- | --- |
| Ceramic armour tile | Clean. The straps show a lighter band where they bend over the edge | Clean. Warmer face, heavier buckles, tape that laps the border | **Try 2**, 29 Dec 2026, on the Picks page |
| Hold mat | Clean. Lighter green, so it stands out a little more on dark ground | **Held back: flagged by the near-copy check** (below). Darker, with bolder stitching. Its two eyelets came back white inside, which the background AI took for the mat, so the request names both as `holes` | **Try 1**, 29 Dec 2026, on the Picks page |

- **All four are straight overhead, whole and inside the canvas**, and read at actual size on soil and on stone. No loose specks.
- **The only reference uploaded** was our own geostationary satellite, for its outline and finish.
- **Near-copy check**: the run made none, as every reference was ours (mended later the same day: every run compares now). The agent ran it afterwards on all four, against the 312 game textures kept on this PC for reference. **It flagged the mat's try 2 against the
  game's large chemfuel tank**: hash distance 12, where 12 or less is flagged; structure 0.37, where 0.60 or more is. Side by side they are different things, a rolled green mat and a red tank with two grey pipes, so
  the agent reads it as a false alarm from the layout alone. The rule is kept all the same: the try is off the Picks page and stays on this PC, off the art branches, unless the owner says otherwise. The other three
  are clear (hash distance 22 or more).
- **The picked originals are on `art-masters`**, under `vehicles/c27j/`; the tile's try 1 is on `art-references`.

## The five icons, on this PC

[aircraft-armour-icons.json](aircraft-armour-icons.json): crew armour, heavy crew plates, hold matting, engine and gearbox guards, armoured glazing. They run in the queue of night 49 after the Spooky II's ten.

Two changes by the agent to the request as first written, for the owner to revise:

- **Four tries each**, not two, as the night's other icons have. They cost nothing but the time.
- **The flare pod is no longer a reference for four of them.** Its flares and its round lens are strong shapes that none of the four has, and a local picture copies those (the art rules). Plain armour icons of ours
  stand in its place. The engine keeps it, being a long pod too.
