# What D'thorga Framework costs a player who hardly uses it

**Status (30 Dec 2026):** measured; one of four slices built. **Built:** the quiet extras, off or hidden until used (fwc-s1).
**Not built:** the wizard asking once how much of D'thorga's world to have (fwc-s2), vehicle systems off until chosen (fwc-s3),
three measured starts (fwc-s4). All seven cards are answered. **Waits on:** sessions to build them; fwc-s4 needs the night queue.

The owner's question: does the Framework's scale put off a player who wants one small mod, say D'thorga Chemistry? They still load
all of it.

## The answer

**The scale costs such a player little in time and almost nothing in the save. What it costs is surprise**: with one small mod
installed, the Framework changes about a dozen things in their game by itself, and adds buttons and tabs for features they may never use.

| Question | Answer | How sure |
| --- | --- | --- |
| Start-up | About **3.7 s of a 176 s start**, 2%, sixth costliest of 415 mods | Measured, 10 starts; a few shared stages cannot be split by mod |
| Each tick | At most **0.22 to 0.53 ms** in a colony that uses nearly everything; a small part of that with nothing of ours built | Sampled estimate; the unused case is read from code, not measured |
| Save | Roughly **30 KB** when unused, most of it one line per town | Worked out from the owner's save |
| Seen unasked | **Much**: see [below](#4-what-a-player-sees-unasked) | Read from code and Defs |

**Read these limits first:**

- **No game with the Framework alone has been measured.** Every figure comes from the owner's 415-mod game, on a high-end PC, with
  Vehicle Framework and nearly all our mods. Treat times as a best case for other PCs. Proposal 7 would close this gap.
- **With Vehicle Framework installed, the Framework is a much larger thing**: its vehicle part then loads too. Figures below say
  which part they cover.
- Memory by mod was not measured: no heap snapshot is kept, and taking one needs the owner's yes.

## 1. Start-up

From `python scripts/startup-impact.py` and the ten session files behind it (22 to 24 Dec 2026; start to menu 126 to 319 s, median 176 s).

| Part of the Framework's start | Median |
| --- | --- |
| Textures (core and vehicle part together) | 1.30 s |
| Its start-up classes | 0.91 s |
| Its mod class, which puts in the Harmony patches | 0.88 s |
| Sorting every tradeable good into families | 0.35 s |
| Everything else | about 0.2 s |
| **Whole Framework**, median of the ten totals (range 2.3 to 4.3 s) | **3.7 s** |

- **The parts are medians of their own**, so they do not add up exactly to the whole.
- **Textures vary with the launch**: 1.3 to 1.6 s in seven starts, under 0.1 s in three. The cause is not established.
- **A player without Vehicle Framework loads far less**: the core has 137 pictures (4.0 MB) and 0.70 MB of XML; the vehicle part
  adds 386 pictures (6.6 MB), 1.87 MB of XML and a second 3.6 MB code file. So their share should be well under 3.7 s, but it is not measured.
- **The goods sorting has no use for a small mod.** Only the living economy, D'thorga Industry and the Framework's road travellers
  read it. Its time grows with the number of goods, so it is shorter with fewer mods.
- **Not counted**: stages the game runs for all mods at once, such as resolving references (11.7 s for all 415).

**Seen beside this, and far larger:** D'thorga **Vehicles** took a median 30.9 s, nearly all of it textures: 30 to 38 s in six
starts and 0.05 s in the other four. That is a separate mod, so it is a follow-up, not part of this finding.

## 2. Each tick, when none of ours is in use

### Measured, in the owner's colony

From the last six kept recordings (`scripts/perf.py`), counting time whose outermost D'thorga code is the core Framework. The
colony is heavily used (two maps, about 400 people and animals), so these are **upper limits** for someone who uses little.

| Recording | Framework | Core, a tick | Whole tick |
| --- | --- | --- | --- |
| 20 Dec | 0.804.1 | 0.22 ms | 23 to 45 ms across the six |
| 22 Dec, morning | 0.845.0 | 0.26 ms | |
| 22 Dec, three later | up to 0.848.3 | 0.36 to 0.47 ms | |
| 23 Dec | 0.870.0 | 0.53 ms | |

At normal speed a tick has 16.7 ms to spend, so even the highest is about 3% of it. The vehicle part added 0.16 to 0.24 ms.

**The measuring's own cost, kept apart**: the meter runs only while a tool listens, so a player never pays it. It cost 2.1 to 2.2 ms
a tick before 0.848.1, about 0.1 ms after, and **1.03 ms again on 23 Dec**. That return is unexplained.

### What runs anyway

The core has about 34 game components, 10 world components and 24 map components (22 to 25 by how they are counted). **Nearly all
return at once** on an empty list or a clock check; idle ones came out at 0 to 2 µs a tick, near the limit of what sampling can see.
These do real work with nothing of ours built:

| What | When | Cost seen in the owner's colony |
| --- | --- | --- |
| The faster lookup lock, on vanilla's own code | Whenever parts are looked up | 51 to 107 µs a tick, **in place of the game's own slower lock**: a saving, so leave it |
| Standby power: looks for people and idle powered buildings | Once a second | 34 to 81 µs a tick |
| Growth of plants, steadied | As plants tick | 25 to 38 µs a tick |
| Avoiding smoke and carbon monoxide | Only with bad air about | 0 to 75 µs a tick |
| The weather's wind and the ground's wetness | At their intervals | Too small to see. Wetness is stepped even with **Rain soaks fields** off |
| Territory: spreads each faction's land over the world | Baked once at load, then a look each game hour | Too small to see; heavy work is on another thread. Holds about 20 MB for the owner's 590,000 tiles (worked out, not measured) |
| Attack plans, frost calendar, places, town losses | Daily, hourly or at a raid | Too small to see |

**Harmony patches** (`python scripts/query-patches.py mod "D'thorga Framework"`): 301, of which **209 load only with Vehicle Framework
and 92 always**. Most of the 92 are on rare events. Those on busy methods (choosing work and rest, learning a skill, a region's danger) start with a
cheap test. The Framework already has a way to put a patch in only while it is needed (`SwitchedPatch`), used so far by a handful of features.

The kit's per-machine timing had nothing to read: the log holds no timing report, which needs the owner's debug-menu click.

## 3. Saves

From `python scripts/query-save.py components` on the owner's newest save, 433 MB.

- **The owner, who uses it all**: 1.73 MB in 93 components, 0.4% of the save. Mail alone is 1.26 MB.
- **A player who uses none of it**: an empty component is 60 to 300 bytes, so all of them come to about 5 to 8 KB a save. The town
  shops add a line for every settlement, about 20 KB in the owner's world of 468. **About 30 KB** (worked out).
- **Some fill by themselves in ordinary play**: wars, town losses, raid accounts, attack plans, known ground (2 bytes a world tile in memory).
- **One file is written beside every save, by default**: the colony mood file, 190 KB for the owner. It is for our own mood report,
  so a player has no use for it. The time it adds to a save is not measured.
- **Taking the Framework out later** gives errors once as the save loads, and loses what it kept.

## 4. What a player sees unasked

**With the Framework and one small mod, no Vehicle Framework.**

| Kind | What appears |
| --- | --- |
| Windows and letters | The setup wizard once, news after an update, a page among a new colony's setup steps, a first-steps letter (only if a mod gives steps), a letter introducing our merchants |
| Always on screen | **D'thorga Guide** on the bottom bar, the territory button and shading on the world map, a **Watch** hour in the schedule |
| Tabs | **Identity** on every person, a raid reach tab on your own place |
| Build and research | A D'thorga Architect tab with earthworks, generator halls and power lines; three things under Security; a D'thorga research tab with two projects |
| Settings | About 80 for the core. With Vehicle Framework, 209 in all |
| Alerts | Only when they have something to say |

**What changes in play by default:**

| Area | What changes |
| --- | --- |
| Buildings | Idle machines drop to 10% power and lights go dark in empty rooms |
| Fire and air | People avoid smoke, fires in closed rooms run out of air, and opening the door can cause a flare-up |
| Travel | Caravans slow in the dark off roads and on others' land, with a wait at the border |
| Factions | They hold land and plan raids; a beaten raid weakens its town; good land makes bigger towns in new worlds |
| Trade | New merchants, and our goods with traders |
| Other | Radiation from nuclear and antimatter blasts; duplicates have moods about who they are; quiet places rest |

- **With Vehicle Framework too, every vehicle from any mod gets real systems** (batteries, oil, wear), unless **Which vehicles** is
  changed before the colony loads. In the owner's game that is 102 of 114 vehicle designs. For a Chemistry player this is the
  largest surprise of all.
- **Our own page says otherwise.** The mod's About text opens: "On its own it changes almost nothing". That was true once and is not
  now. The [mod consolidation](../archive/mod-consolidation.md) record of 7 Nov 2026 also says the Framework "must stay free of content".
- **D'thorga Chemistry has no code of its own**, and uses only the Framework's plants, reactions, pipes, machines, upgrades and setup pages. None of
  the changes above are needed by it.

## 5. What could sleep, ranked by gain

All seven were **agent proposals**, and the owner has [answered each](#6-the-owners-answers-24-dec-2026). Gain means what a player of one small mod would notice, since the time to be won is small.

| Rank | Proposal | Gain | Cost and risk | Card |
| --- | --- | --- | --- | --- |
| 1 | **The world part sleeps until a mod asks for it**: territory, crossing, way-finding, attack plans, town losses, land-shaped towns, merchants | A small-mod player's world stays the game's own. Also saves the territory memory and world lookups | Each of our mods that uses them says so in a Def. **A running game keeps what it has**, and a setting the player chose always wins | `fwc-world-sleeps` |
| 2 | **Vehicle systems ask first** where D'thorga Vehicles is absent | No other author's vehicle changes by surprise | Differs from today's "every vehicle". Existing choices stay | `fwc-vehicles-ask` |
| 3 | **Buttons and tabs appear with their first use**: Watch hour, Identity tab, power and generator-hall building and research | A cleaner screen | Building things must be findable: a player who wants a generator hall has to learn it exists | `fwc-buttons` |
| 4 | **Standby power asked in the wizard** with only small mods | One less silent change, and 34 to 81 µs a tick in a big colony | It is liked, and harmless | `fwc-standby` |
| 5 | **The mood file off by default** | No 190 KB file at each save | The owner's own game must keep it on, or the mood report goes blank | `fwc-mood-file` |
| 6 | **Goods sorted on first ask; ground wetness stepped only when used** | Up to 0.35 s of start | The first ask then pauses the game unless it is done at load for the mods that use it | `fwc-first-ask` |
| 7 | **Measure it properly**: three starts on a test copy (no D'thorga mod, Framework, Framework and Chemistry) | Turns this record's estimates into figures | It starts RimWorld, so it needs the owner's go or the night queue | `fwc-measure` |

**Owner choices these touch.** Several of today's defaults are the owner's own, on cards: standby power (22 Nov 2026), flare-ups (3 Dec),
beaten raids weakening towns (6 Dec), territory shading (card T4), way-finding (card wf-go) and merchants' letters (16 Dec). The proposals keep every one of them for
players of the mods they were made for. They ask only what someone with none of those mods should get.

**Needs no card:** the About text and README opening should say what is true. It is worth doing whichever way the cards go, in the wording that fits
the answers.

**Weighed and not proposed: splitting the Framework into several mods.** It would win little time, since most of the start-up is textures and
patches that already load only with Vehicle Framework. It would cost players another download to
manage, and a saved game names these classes by where they live, so running games could lose data.
**Looked at again on 28 Dec 2026** ([a home for every piece of the Framework's code](framework-homes.md)): a save names a
class's namespace, never its code file, and a part of the Framework that loads only with the mods that use it is no extra download.

**Not proposed: sleeping map and world components.** Idle ones cost too little to see. The work would add risk to saves for no gain
a player could notice.

## 6. The owner's answers (24 Dec 2026)

| Card | The owner's answer | Slice |
| --- | --- | --- |
| `fwc-world-sleeps` | **The setup wizard asks once** (the agent leaned to letting it sleep with no question) | `fwc-s2` |
| `fwc-vehicles-ask` | **Off until chosen in the setup wizard** | `fwc-s3` |
| `fwc-buttons` | **Hide the unused, keep the buildings** | `fwc-s1` |
| `fwc-standby` | **Yes, leave it on**; the About text lists it plainly | `fwc-s1`, words only |
| `fwc-mood-file` | **Off by default, kept on for the owner** | `fwc-s1` |
| `fwc-first-ask` | **Yes, both wait** | `fwc-s1` |
| `fwc-measure` | **Yes, in the night queue** | `fwc-s4` |

What each answer promised, from its card, and how the agent reads it **[A]**, for the owner to revise:

- **`fwc-s1`, the quiet extras** (built, Framework 0.889.0).
  - The mood file is off for new players. Settings from before keep it on, so **the owner has nothing to switch** [A]: a number saved
    with the settings says which defaults they were made under, and a file without it is an older one.
  - Goods are sorted at start-up only with D'thorga Signals and Society, which D'thorga Industry needs too; otherwise on the first ask.
  - Ground wetness is worked out only while **Rain soaks fields** is on, or something that reads it is installed: Vehicle Framework (grip and
    landing) or D'thorga Signals and Society (launches).
  - The Watch hour shows once a mod has a post to stand. The Identity tab shows once another mod adds a card, or this game already holds
    something of it, such as kept effects or a duplicate.
  - The generator halls, the power lines and their research stay where they are.
  - The About text and README opening say what the Framework does by itself.
- **`fwc-s2`, the world question.** One question on the Framework's page: **just the small mod, or the whole D'thorga world**. **Skipping it
  gives the quiet choice.** It covers territory, crossing, way-finding, attack plans, beaten raids, land-shaped towns and the merchants. A
  running game keeps what it has, and a setting the player chose always wins (both from the card's first option, kept by the agent). It is asked only where no
  mod of ours needs the world part [A], as the card is about "only a small mod": with Signals and Society the world stays on.
- **`fwc-s3`, the vehicle question.** A question on the Framework's page offers vehicle systems. Games and settings that already have them
  keep them, and with D'thorga Vehicles they stay on by themselves. D'thorga Farming's and Submarines' vehicles need them too, so
  the same holds there [A].
- **`fwc-s4`, the measure.** Three starts on a test copy, in the night queue, never while the owner plays: no D'thorga mod, then the
  Framework, then the Framework with D'thorga Chemistry. It gives the base the others are compared with, so **it measures the version before
  `fwc-s2` as well** if that is built first.

## How to repeat this

1. `python scripts/startup-impact.py` for the start.
2. `python scripts/perf.py trend` and `savings` over the kept recordings; ask before taking a new one.
3. `python scripts/query-save.py components` on a save.
4. `python scripts/query-patches.py mod "D'thorga Framework"` for the patches.

The per-tick table was made by scratch scripts over the same recordings, taking each sample's outermost D'thorga frame; they are not kept.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (24 Dec 2026):** a finding, measured on the owner's own game and read from the code. **The owner answered all seven cards on
24 Dec 2026** ([the answers](#6-the-owners-answers-24-dec-2026)); they are four slices, `fwc-s1` to `fwc-s4`, in `config/designs/fwc.json`. **`fwc-s1` is built** (Framework 0.889.0); `fwc-s2` to `fwc-s4` are
not. The figures and lists below describe 0.885.0, before it.
