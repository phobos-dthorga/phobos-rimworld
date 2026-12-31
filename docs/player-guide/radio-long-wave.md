# Long wave: VLF and ELF

Radio that crosses the world without a sky to bounce off, and reaches a submarine under the water. It goes **one way only**. It comes
with **D'thorga Signals and Society**. [Back to radio](radio.md) · [Back to the guide](README.md).

## The five-minute version

1. **Research VLF radio** (after HF radio) and build a **VLF station** with its **towers** right behind it.
2. **Give whoever should hear you a VLF receiver**: a home, a caravan, a submarine.
3. Press **Send by VLF** and write a few lines to everybody in reach, or a letter to one home or caravan.
4. **For a submarine deep down**, research the **ELF line**: it rings short signals through the rock and the sea.

**What bites**: nobody can answer, and you never learn who heard.

## Read this first (gotchas)

- **A caravan hears only while it has stopped.** Each message goes out three times, eight hours apart, to give it a chance.
- **The towers need open sky and clear ground.** A roof over any of them, or no towers at all, keeps the station off the air.
- **A VLF receiver is not in every radio.** A station without the upgrade hears nothing of it, however strong the signal.
- **An ELF transmitter needs a power line out of this home**, two tiles of it at least: the line is its aerial.
- **Both draw a great deal of power.** Plan the supply first.

## Building a VLF station

<!-- generated: table long-wave-stations -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Cost column, the After column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Building | Size | Cost | After | Power |
| --- | --- | --- | --- | --- |
| **VLF station** | 2 by 2 | 250 steel, 12 components | VLF radio | 6,000 W |
| **VLF station towers** | 2 by 12, just north of it | 350 steel | VLF radio | None |
| **Great VLF station** | 6 by 8 | 1,000 steel, 40 components | Great VLF station | 30,000 W |
| **Great VLF station arrays** | 6 by 12, just north of it | 1,400 steel | Great VLF station | None |
| **ELF transmitter** | 2 by 2 | 400 steel, 10 components | ELF line | 20,000 W |
| **ELF transmitter, fuelled** | 2 by 2 | 480 steel, 12 components | ELF line | 60 chemfuel a day; its tank holds five days |
<!-- end generated -->

- **Placing the hall lays out its towers behind it**, where their ground is free. If it is not, clear it and place them from the
  Architect menu.
- **The small station** sends Morse and teleprinter. A free colonist goes to its key and sends the Morse by hand; with nobody
  free, a tape sends it.
- **The great station** sends faster, and is heard over most worlds.
- **In freezing rain and wet snow the great station's wires ice up.** It heats one array clear at a time, by itself: that draws more
  power, and it sends more weakly meanwhile.
- **In hot weather a station can overheat** and drop to a quarter of its power until it cools.
- **A solar flare does not stop it.** Shortwave goes quiet; the long wave carries on.

## Sending

1. Select the station and press **Send by VLF**.
2. Choose **everyone of ours in reach**, or one home or caravan. The window says whether it is heard there, and how long it takes.
3. Press **Put it on the timetable**. It goes out three times, eight hours apart.

People who hear a word from home are cheered by it for two days, and more by a letter meant for them.

**Send filler** decides what the station does between messages:

| Send filler | What it does |
| --- | --- |
| **On** | It sends all the time at full power, so nobody listening can count your messages. It gets hot sooner |
| **Off** | It stands by at a tenth of its power, and anybody listening hears when you have something to say |

## Hearing it

| Where | What it needs |
| --- | --- |
| **A home** | The **VLF receiver** upgrade in its base station, radio terminal or HF station |
| **A caravan** | A **VLF receiver** in its packs, made at a machining table or bought from a radio trader. It hears while the caravan is stopped |
| **A submarine** | A **VLF receiver** fitting, which hears near the surface; with the **trailed wire** it hears down to 60 m, while she goes no faster than a third of her speed |

On a night of storms somewhere in the world, a receiver may pick up **whistlers**: lightning drawn out into falling notes.

## The ELF line: a bell for a boat in the deep

1. Research **ELF line** (after the great VLF station).
2. Build an **ELF transmitter**, on power or on chemfuel.
3. **Lay its aerial**: a [power line](power-lines.md) of two tiles or more out from the same home, or the **ELF aerial wire**, planned with the
   same tools on the world map.
4. The transmitter's pane says how deep it is heard. **Hard old rock such as granite carries it deepest**, to about 300 m.

- **It rings a steady bell every hour**, so a boat in reach knows home is still there.
- **Ring a code group**: *come up and listen*, *come up now*, *stay deep* or *go home*. Each takes a quarter of an hour.
- **Send a slow letter**: 24 letters at most, about 12 an hour. Choose your words.

## Letters from home for those at sea

A colonist aboard a boat with a VLF receiver gets a letter from their own people each week. **Bad news is kept until they are home.**

- **Send the mail**: at the surface, or at periscope depth with a mast up, the crew can send word home.
- **After two weeks with no word**, the people who love them at home begin to worry.
- **Letters from home for those at sea**, in the mod's settings, turns it off. It is on to start.

See [the strategic submarine](strategic-submarine.md) for how a crew lives through a long patrol.

<!-- guide covers: PhobosRadio_VlfStation*, PhobosRadio_VlfGreatStation*, PhobosRadio_VlfRadio, PhobosRadio_VlfGreat at building-a-vlf-station -->
<!-- guide covers: PhobosRadio_VlfReceiverCase at hearing-it -->
<!-- guide covers: PhobosRadio_ElfTransmitter*, PhobosRadio_ElfLine at the-elf-line-a-bell-for-a-boat-in-the-deep -->
