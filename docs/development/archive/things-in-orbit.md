# Things in orbit: one list for our radar and our missile (29 Dec 2026)

**Status (30 Dec 2026):** **built, all four pieces** (D'thorga Signals and Society 0.603.0 to 0.606.0, [as built](#piece-1-as-built)), on the
owner's go of 30 Dec 2026: "go through, `hb-s5`, towards, `hb-s6`, sequentially". Whether batteries fire at salvagers' dropships (TO14) waits for test
row 3525. It is slice `hb-s5` of `config/designs/hb.json`, in four pieces ([the slice](#the-slice-in-four-pieces)). **The owner answered its four cards on 29 Dec** ([the cards](#the-cards)): each as the agent
leaned, and with one more setting of their own asking (TO12, TO17).

**The owner's words:** "Both, through one seam" (card `hb-orbit-targets`, 29 Dec 2026). The card's option read: they read "things in
orbit" from whichever mod made them, and a friendly station is never struck without a warning first. The reading of Hard Burn behind
it is [the Hard Burn review](hard-burn-review-2026-12-29.md) (HB11); the two rows it changes are RD33 (built before) and RD34 (built here) of
[radar and air defence](../signals-and-defence/radar-and-air-defence.md).

**In short:**

- **One small list in D'thorga Signals and Society says what each thing in orbit is**, whoever made it: whose it is, how big, whether
  people are aboard, and what a missile would do to it. The radar and the missile both ask it, and never the other mod.
- **No new building, research or item.** The anti-satellite missile and its launcher already reach 1,000 km up. RD34 becomes more
  things on that launcher's menu.
- **Strikes on a place that is not your enemy ask you first and call the place on guard** an hour ahead, so its people can leave.
- **A fault to come, found while planning (TO6):** with our setting "Orbital objects are found only by radar" on, Hard Burn's
  lifeboats, **with your own colonists drifting in them**, and the sites of contracts you accepted would not show on the world map.
  The setting is off at first. Piece 1 mends it.
- **Shooting down salvagers' dropships probably needs no code at all** (TO14): a test decides.

## Read this first

- **Hard Burn's enemies never come over a ground colony** [C]. From the ground, only what lies on the orbit layer can be struck. Its
  fights stay its own.
- **A place in orbit stands over one tile** in both mods, and in Odyssey. A real thing 400 km up goes round in an hour and a half. This
  is the game's simplification, and ours follows it: nothing here waits for a pass, except our own satellites and watchers, as today.
- **Hard Burn ends and remakes its world objects.** A named ship's object goes when she leaves your ship's sight and is a new object
  when she returns. A find kept by the object's number would be lost each time, so finds are kept by a key of the thing itself (TO2).
- **A Hard Burn place it still hides has no world object at all.** Our radar cannot "see" it by walking the world map (TO5).
- **Its place object carries no faction.** A station's faction is held one step further in, and working it out for the first time
  writes to its save. So we read it only once it is set, and say "not known yet" until then (TO7).
- **Only what Hard Burn's modding guide promises may be leaned on.** The names this plan reads beyond that are listed under
  [what is read by name](#what-is-read-by-name), and each is checked after every update of that mod.
- **Nothing of Hard Burn is copied.** It names no licence, and nor does its guide.

## What is there today

| What | Where | As found |
| --- | --- | --- |
| **RD33: finding things in orbit** | `src/PhobosRadio/Space/OrbitWatch.cs` | Watches whatever stands on the orbit layer, whoever made it [code]. Two settings, both off at first [O]. A find is kept by the world object's number. Everything is one height (400 km) and one radar size (1,000 m²) |
| **The anti-satellite missile** (RS23) | `src/PhobosRadio/Space/SatelliteMissile.cs` | A launcher holding one missile, hot from a tube or cold from a silo; reach 1,000 km; a quarter of an hour's climb; no roll. It may be aimed only at a hostile faction's watching satellite the colony knows of [code] |
| **A strike on an open map** | `src/PhobosFramework.World/Launch/MissileStrikes.cs` | Our strike missile already bursts on an open map, tells by letter, and makes an enemy of a faction not at war with us as it lands. Whom to strike is the player's alone (the owner's card `tb-fire-at-whom`) |
| **A call on guard** (RD35) | `src/PhobosRadio/Services/GuardWatch.cs`, `Flight/EnemySkies.cs` | A missile site calls an aircraft on guard before it fires; a home keeps a watch on that frequency with an aviation transceiver |
| **Vanilla Gravship Expanded, chapter 2** | read 29 Dec 2026 [C] | A threat counts down first, with a letter and an alert giving the hours left. It then arrives as a map of its own, with a faction. It is beaten only by its own rule: its named buildings gone |
| **Hard Burn 1.0.2** | read 29 Dec 2026 [C] | Places of five kinds (derelict, outpost, trading post, station, starship); about 20 named ships that move each hour; lifeboats; contract sites; and, only during a fight, the enemy ship's map |

## The rows

Labels: [O] the owner's word, [A] an agent's choice for the owner to revise, [C] or [code] read in code, [S] a source, [I] inferred.

### Part A: the list

| ID | What | How | The four questions | Risk |
| --- | --- | --- | --- | --- |
| TO1 | **One list of things in orbit** [O: one seam] | `src/PhobosRadio/Space/OrbitThings.cs` (new). Each mod with things in orbit has one **source**, asked about a world object: is it yours; its key; found by your own rules; its stand towards the player and its faction; its radar size and height; people aboard; what a strike does, or why it cannot be struck. **A thing no source speaks for keeps today's figures and is never struck.** It lives in Signals and Society, whose radar and missile are its only users [the shared rule on libraries]; a second mod that reads it moves it to the Framework | **Lets** every later mod's ships cost one source, not a redesign. **Stops** nothing. **Changes** nothing by itself. **Noticed by** the radar, the missile, the world map | None |
| TO2 | **Finds kept by the thing's own key** [A] | The saved list holds words in place of numbers: "hb-place:12", "hb-ship:7", or "id:4031" for a thing no source speaks for. Finds in an old save are read as "id:" ones, so nothing is lost and no save is converted by hand. A key whose thing has ended is dropped at the next look; today the list only grows | **Lets** a ship once found stay found when she comes back. **Noticed by** the world map | None |
| TO3 | **What another mod has found counts as found** [O: they agree] | A source answers "found by its own rules". Hard Burn's places exist as world objects only once it has found them, so each is known to us at once. Its named ships are known while it shows them | **Lets** the two mods agree. **Stops** our setting hiding what the ship's own sensors just reported. **Noticed by** the world map | None |
| TO4 | **What your ship in orbit sees is covered** [A] | With "Orbital objects show only while a radar covers them" on, a place within Hard Burn's own sight of a ship of yours counts as covered, though no ground radar sees it | **Stops** the station you are docked beside vanishing from the map. **Noticed by** the world map | None |
| TO5 | **Our ground radar finds what Hard Burn hides** [O, card `to-radar-uncovers`: with the upgrade, with a row in the settings that starts on] | Its hidden places are kept on a public list with their tiles. Once an hour, a long-range radar with the space-surveillance upgrade that has one in reach shows it, by the same public, quiet call Hard Burn uses for a contract's place; one message names the radar | **Lets** the ground help the ship: the radar crew finds a wreck, the ship goes. **Changes** what the long-range radar is for. **Noticed by** Hard Burn's list of places, the message | Low: a gain, never a loss |
| TO6 | **Places you were told of are never hidden** [A: a fault to come] | Lifeboats with colonists of yours, the sites of contracts you hold, and the rock a captain tells you of count as told, as a quest's places do today. **Today, with "found only by radar" on, all three would be hidden** [I: read on both sides, not seen]. Lifeboats are never a target | **Stops** your own people drifting out of sight. **Noticed by** the player | None; it removes one |
| TO7 | **Whose it is, in a line** | The inspect pane of a thing in orbit gains one line from the list: hostile, at peace with you, nobody's, or not known yet; and why a missile cannot reach it. Outposts are pirates'. A station, a trading post and a starship are their faction's | **Lets** the player judge before choosing. **Noticed by** the inspect pane | None |
| TO8 | **Bigger things are seen further off** [A figures] | Each source gives a radar size, and the reach goes with its fourth root, by the rule RD33 has. The figures are [below](#how-far-the-radar-sees-by-size) | **Changes** where a radar must stand to watch a small ship. **Noticed by** the radar | None |

### Part B: the strike

| ID | What | How | The four questions | Risk |
| --- | --- | --- | --- | --- |
| TO9 | **The launcher's menu holds every known thing in orbit** [O: RD34] | The same launcher, missile and research. The menu lists our watchers as today, then places and threats, hostile first. **What cannot be struck stays, greyed, with its reason.** A target must be known, in reach (1,000 km), and held by a radar of ours as the missile leaves: honest guidance, and the reason a radar matters | **Lets** the colony answer a pirate outpost or a warship from the ground. **Stops** nothing of either mod's own rules. **Changes** what the missile is worth. **Noticed by** the target's faction, the letter | See TO11, TO12 |
| TO10 | **What a strike does** [A figures] | On an **open map** (a gravship threat, an enemy ship): one burst, at the middle of what is built there, worked out as it lands. On a **place with no map**: hits are counted, and it breaks up after as many as its size asks ([below](#what-one-missile-does)). No loot. No roll anywhere | **Lets** a big station outlive a first missile. **Noticed by** the place's own mod, the letter | See TO11, TO12 |
| TO11 | **A strike on an enemy** | A hostile outpost, threat or ship's map: aimed and fired like a missile at a watcher, with no second question. A broken outpost lowers the pirates' strength in Hard Burn's region, by the call its guide promises | **Lets** pirates be answered. **Changes** how safe the lanes are for a time. **Noticed by** Hard Burn's region, traders who fly it | Low: missiles spent |
| TO12 | **A strike on anyone else: asked, and called** [O: never without a warning; both, by card `to-warning`; who turns against you, card `to-after-strike`] | The player is told what it costs and asked again. Then the launcher waits an hour while the radio calls the place on guard. Its people leave; its faction hears. **Calling it off within the hour costs a little goodwill** (10 [A]), for the threat. As the missile lands the faction becomes an enemy, and trade in Hard Burn's region suffers, by the same promised call. **With the owner's own setting on (TO17), every faction at peace with you also thinks a little less of you** (5 goodwill each [A], told in one letter that names them). With no aviation transceiver working at home, the order is greyed: nobody can make the call. **Hard Burn's own rule then follows** [C]: a station whose faction is your enemy changes hands to one that is not, or shuts its docks to you | **Lets** the player do it, knowingly. **Stops** a wrong click starting a war. **Changes** a strike into a threat that can be used. **Noticed by** the faction, its friends, the region's trade, the radio's log | **Moderate** [A]: a war, chosen twice, with an hour to call it off |
| TO13 | **What is never struck, and says why** | Lifeboats; anything of yours; a place where a ship or a person of yours is; a place a contract or quest of yours names; Hard Burn's named ships, which it would put back within the hour; a thing no source speaks for. Each is greyed with its own sentence | **Stops** a missile falling on your own people. **Noticed by** the menu | None |

### Part C: gravship threats

| ID | What | How | The four questions | Risk |
| --- | --- | --- | --- | --- |
| TO14 | **Salvagers' dropships: a test first** [code] | A dropship is already a falling thing on the radar's picture, and its raiders sit in a holder the game's own search walks into. So the short-range battery should already find a hostile aboard and fire. If the test shows it does not, `AirDefence.RegisterFalling` is there for exactly this, and nothing has used it yet | **Lets** the third part of RD34 [O] stand with no new code. **Noticed by** the raid that comes | None |
| TO15 | **An order given in advance** [O, card `to-gravship-warning`] | Chapter 2 already tells the player, by letter and alert, that a threat is coming and when. A second letter would say it twice. What a radar adds: the launcher may be **ordered while the threat is still counting down**, and fires as it arrives in reach. The launcher's line says so | **Lets** the crew be ready, not surprised. **Changes** the hours before a siege into work. **Noticed by** the launcher's line | None |
| TO16 | **Its defeat stays its rule** [O, RD34] | The burst lands on the threat's own map and breaks what stands there. If its named buildings are gone, chapter 2 says it is beaten; if not, the siege goes on. We never declare it over | **Stops** one missile ending a boss fight. **Noticed by** chapter 2's own test | Low |

### Part D: around it

| ID | What | How | Risk |
| --- | --- | --- | --- |
| TO17 | **Settings** | **First,** "Missiles may strike places in orbit". On: the launcher may be aimed at ships and stations in orbit as well as satellites; one not at war with you is warned first. Off: satellites only, as now. **On at first**, since the risk is moderate and the player chooses it twice. In Signals and Society, page Radar, section "Orbital surveillance (needs Odyssey)", beside RD33's two. **Second,** "Radar on the ground finds hidden places in orbit" (TO5), on at first [O]. **Third,** "Everyone hears of a strike on a peaceful place in orbit", **off at first** [O, their words with the card `to-after-strike`: "Although have a setting, disabled by default, that enables, "Its faction, trade, and everyone who hears", for those who want the truest realism."]. On: after a strike on somebody at peace with you, every other faction at peace with you loses a little goodwill as well. Off: only the struck faction turns, and trade in orbit suffers. It is greyed while the first is off. The labels are the agent's [A]. The other rows need none | - |
| TO18 | **Its cost, and taking a mod out** | The sources are made only for mods that are active. Finding still runs only while a setting of RD33's (or TO5's) is on and a radar with the upgrade stands: one walk over the orbit layer's things each 250 ticks, as now. The menu asks the list only as it opens. An order waits by the launcher's own rare tick. **With Hard Burn taken out**, its keys are dropped at the next look, an order at one of its places is called off with the message that exists, and nothing else is held | - |

## How far the radar sees, by size

RD33's own sum, with the long-range radar's space-surveillance upgrade and a thing 400 km up. The ground radius is the angle at the
planet's centre. **Every size is authored** [A]: Hard Burn gives none for a place, and a hull's true radar size depends on its shape.

| Thing | Radar size [A] | Seen as far as | Ground radius |
| --- | --- | --- | --- |
| A named ship | 200 m² | 669 km | 4.7° |
| A derelict, an outpost | 500 m² | 841 km | 6.5° |
| A trading post, and anything no source speaks for (today's figure) | 1,000 m² | 1,000 km | 8.0° |
| A station, a gravship threat | 2,000 m² | 1,189 km | 9.8° |
| A starship | 5,000 m² | 1,495 km | 12.6° |

The horizon for 400 km up is 19.8°, so nothing here is hidden by the planet's curve first. The missile's reach is 1,000 km, so **a
missile can hit most of what the radar can see, and a small ship only from nearer**.

## What one missile does

- **The energy is real; the effect is simplified** [C, computed]. A thing in a true orbit 400 km up moves at 7.67 km/s. Each kilogram
  that meets it carries 29.4 MJ, about 7 kg of TNT. A 50 kg body would bring some 350 kg of TNT: near our strike missile's 500 kg
  warhead. So one hit is given that missile's burst on an open map.
- **On a place with no map, one hit for each 1,500 m² of radar size, or part of it** [A]: an outpost, a derelict and a trading post
  one, a station two, a starship four. Hits are remembered by the thing's key and are not mended [A].
- **A place that breaks up ends as Hard Burn ends one that has run its time.** There is no cargo to fetch: broken things in orbit are
  wreckage at 7 km/s.
- **Honest data, not dice:** nothing is rolled. A hit is certain once a radar holds the target and it is in reach, as RS23's is.
  What could make it miss (countermeasures, a ship that burns away) has no figure in either mod today; when one does, it is a figure
  the player can read.

## The warning, step by step

For a place not at war with the colony (TO12), as the owner chose (card `to-warning`):

1. The player picks it on the launcher's menu. The option says "not your enemy".
2. A window says whose it is, that they will become your enemy, how trade will suffer, and how many hits it needs. **Cancel is the
   first button.**
3. The launcher shows "Warning sent. Fires in 1 hour", with "Call it off". The station's radio log keeps the call.
4. If the place's faction becomes hostile meanwhile, the hour still runs: they were promised it [A].
5. The missile leaves, or the player called it off.

**The seven lines for screens** (shared rule): each part named; no meaning by colour alone (the menu writes "enemy" or "not your
enemy"); figures with their unit; the last step says the whole in one sentence; one name, "strike", in the menu, the window, the
launcher's line and the letter; the game's own window shows its keys; the menu with no targets says "Nothing in orbit is known. A
long-range radar with space surveillance finds things there."

## The cards

Asked on 29 Dec 2026 and **answered by the owner the same day** [O]. All four are the agent's lean; to the second the owner added words of their own.

| Card | The owner chose [O] | What was offered beside it |
| --- | --- | --- |
| `to-warning`: what is the warning before a strike on something not hostile? | **You are asked, and they are called**: a window says whose it is and what it costs; then the radio calls them on guard and the launcher waits an hour. Called off within the hour, a little goodwill is lost. With no aircraft-band radio working at home the order is greyed | Only you are asked, and the missile leaves at once. Only they are called, with no window |
| `to-after-strike`: who turns against you afterwards? | **Its faction, and trade in orbit suffers**. The owner's words with it: "Although have a setting, disabled by default, that enables, "Its faction, trade, and everyone who hears", for those who want the truest realism." | Its faction only. Its faction, trade, and everyone who hears: every faction at peace with you thinks a little less of you (now the setting, TO17) |
| `to-radar-uncovers`: should the ground radar find places Hard Burn keeps hidden? | **Yes, with the upgrade**: one message, and a row in the settings that starts on | Only with "Orbital objects are found only by radar" on. No, leave finding to the ship |
| `to-gravship-warning`: what should the radar add before a gravship threat arrives? | **You may aim before it arrives**: ordered while it is still counting down, fired as it comes into reach; no second letter | The warning comes only by radar, a harsh setting that starts off. Nothing: only the missile |

## The slice, in four pieces

`hb-s5` in `config/designs/hb.json`. Each piece is a version of its own, playable alone.

| Piece | What it builds | Rows | Waits for |
| --- | --- | --- | --- |
| `hb-s5.1` | **The list, and finds that agree**: finds kept by key, told places never hidden, sizes by kind, whose it is in a line; Odyssey's own things and Hard Burn's as the first two sources | TO1 to TO4, TO6 to TO8, TO18 | The owner's go |
| `hb-s5.2` | **The ground radar finds hidden places** | TO5 | `hb-s5.1` |
| `hb-s5.3` | **The strike**: the launcher's menu, what a hit does, the warning, the consequences, the setting | TO9 to TO13, TO17 | `hb-s5.1` |
| `hb-s5.4` | **Gravship threats as a source**: the strike on their map, the order in advance, the dropship test | TO14 to TO16 | `hb-s5.3` |

**Piece 1 is worth having alone**, and first: it is what keeps lifeboats in sight.

**Files a build touches:** `src/PhobosRadio/Space/` (`OrbitThings.cs` and its sources, `OrbitWatch.cs`, `SatelliteMissile.cs`,
`Watchers.cs`), `src/PhobosRadio/RadioMod.cs`, the mod's languages, `docs/player-guide/radar.md` and `radio-satellites.md`,
`config/test-evidence.json`. The Hard Burn source reads by name through one file, so no new assembly is needed [A]; the gate's
target check (`scripts/check-targets.py`) covers the names.

## What is read by name

Checked again by `python scripts/update-check.py` after each update of either mod. If a name is gone, its source goes quiet: things
fall back to today's figures and cannot be struck, and one line in the log says which name.

| Mod | Promised by its guide | Read by name, not promised |
| --- | --- | --- |
| Hard Burn | The region's push for pirates and trade, with a reason | Its place object and the place's number, kind, tile and station faction; its ship object's number and faction; its list of hidden places and the quiet call that shows one; its lifeboat and contract-site objects |
| Vanilla Gravship Expanded, chapter 2 | - | The threat's countdown and Def; its map's parent object |

## Piece 1 as built

D'thorga Signals and Society 0.603.0, 30 Dec 2026; test rows 3513 to 3515. TO1, TO3, TO4 and TO6 to TO8 as planned, in
`src/PhobosRadio/Space/OrbitThings.cs` (the list, and the game's own answers) and `HardBurnOrbit.cs` (every name read in Hard Burn). What differs:

- **Finds stay kept by the object's number** [A, changing TO2]. A key would only matter for a thing that ends and comes back, and both mods that do so
  find their things by their own rules (TO3), so no find of ours has to outlive its object. No save needs converting. Finds whose
  object is gone are dropped once an hour. The key itself comes with piece 3, where a strike's hits must be remembered.
- **The line of whose it is comes from a part added to Hard Burn's place Defs by XML** (`Mods/HardBurn/Patches/.../HardBurnPlaces.xml`), not from a
  Harmony patch: its places share one base Def. A named ship writes her own pane and gets no line; the game already names the faction of a thing that has one.
- **A trading post says "nobody has told you"**: Hard Burn picks its faction at random as a ship arrives, and keeps none before.
- **An asteroid keeps its 1,000 m²**, and a radio call bounced off a thing in orbit now uses the thing's own size too, so one figure decides both.
- **A docked station has no world object at all** [C]: Hard Burn takes it off the map as the ship arrives. So TO4 shows what is near the ship, not what she is tied to.
- **Cost as built:** what the sources say is kept from one look to the next (250 ticks), so the world map asks a table and not Hard Burn at each frame.

**Found while building, for piece 3:** Hard Burn puts its arriving **starship** back whenever it is missing [C], so a strike on her would do nothing. She joins the
named ships: never struck, with the reason shown. Her four hits in the plan are dropped; her size for the radar stays.

## Piece 2 as built

D'thorga Signals and Society 0.604.0, 30 Dec 2026; test row 3516. TO5 as planned: `OrbitSource.Hidden` gives each hidden place's tile, size and how to show
it, and `GameComponent_PhobosOrbitWatch.FindHidden` asks the radars once an hour. What the plan did not say:

- **It runs whether or not RD33's two settings are on**, since it is a gain of its own. It needs the radar and the upgrade, and that is all.
- **Hard Burn makes hidden places only once a ship of yours has been in space** [C], so on a colony that never flew there is nothing to find.
- **Named ships are not found this way.** Hard Burn shows one only near a ship of yours, and keeps no hidden list of them.
- **The setting is greyed where no mod that hides places is in the game**, with a line saying so.
- **Cost as built:** nothing without Hard Burn. With it, one angle and one fourth root for each hidden place (a handful) and each such radar, once an hour.

## Piece 3 as built

D'thorga Signals and Society 0.605.0, 30 Dec 2026; test rows 3517 to 3521. TO9 to TO13 and TO17 as planned: `src/PhobosRadio/Space/OrbitStrikes.cs` decides, the launcher
(`SatelliteMissile.cs`) holds the order, and `OrbitStrikeRule` has the sums. What differs, or was not said:

- **A wreck is nobody's, so it is struck at once**, with no question and nothing after it.
- **A place whose holder nobody has told you of is asked and warned like one at peace.** Its hour is given once: after a first hit no second warning. A faction at peace is warned **every time**, also
  where a struck station has changed hands to a new one.
- **The other ship of a Hard Burn fight may be struck too**, while she lies on the orbit layer: one burst at what stands nearest the middle of what is built, with the strike missile's radius and
  damage. Never once you have taken her, or while anyone of yours is aboard.
- **The arriving starship and the named ships are never struck** ([found while building](#piece-1-as-built)), and neither is a place a contract names, in Hard Burn's own list of those.
- **Checked again as the missile arrives.** If a ship of yours came there meanwhile it is steered clear, and a message says so. If the place is gone, a message says that too.
- **The region's figures** [A, on the scale of that mod's own, 0.02 to 0.15]: pirates −0.1 for a broken outpost; trade −0.04 for a hit on a station or trading post, −0.1 where it breaks up. Its page gives the
  strike as the reason.
- **A struck faction also remembers it as a wrong** in the ledger that plans of attack read (`NoteColonyWrong`, as for a strike on a town). It never adds a raid.
- **Hits are kept by the place's own key** until it breaks up, since its object goes while a ship lies there. That is a few words in the save.
- **The missile climbs for the same quarter of an hour** wherever the place lies within reach [simplification]. The call is heard: 10 W at 121.5 MHz over 1,000 km loses about 134 dB, so some −94 dBm arrive.
- **Which Hard Burn deals may stand open at a place** beyond its own list was not looked for [I].
- **Cost as built:** nothing unless a launcher is selected, waits with such an order (a look each 250 ticks), or a missile lands.

## Piece 4 as built

D'thorga Signals and Society 0.606.0, 30 Dec 2026; test rows 3522 to 3525. TO15 and TO16 as planned, in `src/PhobosRadio/Space/GravshipThreatOrbit.cs`: the second source. TO14 needed no code.

- **An order in advance is offered for what is sure to come** [A]: a warplatform, an enemy gravjumper or gravship, an orbital cluster. **Not for the salvagers' station**: its countdown ends in a demand, and it
  comes only if that is not paid [C]. Once it is there it is on the menu like the others.
- **The order stands while the threat is on its way**, also when it is put off (a jammer, a cluster passed on). When the player's ship gets away first, the launcher says that it is not coming, and the missile stays
  loaded. If it has come and the missile cannot leave, one message says why.
- **A threat is always an enemy here**, whatever its faction thinks of the colony elsewhere: it is firing on the player's ship. So nothing is asked, and nobody is warned.
- **A beaten one is never struck**: it falls apart by itself, and that mod lets the player fetch what is left. A missile already on its way is steered clear.
- **One burst on its map**, as for the other ship of a Hard Burn fight, at what stands nearest the middle of what is built. The letter says that what drives the attack may still stand.
- **"Radar on the ground finds hidden places in orbit" stays greyed with this mod alone**: it hides nothing.
- **The dropships, read in the code** [C]: the dropship comes down as a falling thing of the game's own kind, with its raiders in the shuttle inside it, where our battery's search looks. So a battery should fire at one as at a
  pod, and by the same rule of friend or foe: once the raid was seen coming and held, or with "Air defence fires at unidentified contacts" on. Those that chapter 2 sends itself, a day or so after an escape,
  are not held by our early warning [C], so for them it takes that setting. Row 3525 decides.
- **Cost as built:** nothing without that mod, or without an order. With one, a look each 250 ticks at one flag of its, and one walk over the world's objects as the threat comes.

## Checked against the other designs

Read on 29 Dec 2026: every list in `config/designs/` (`design-progress plan`), the handoffs saved on K:, the queue (empty), and
[outstanding work](../outstanding-work.md). "Edit" is what the build changes there, unless it says it was made with this record.

| Design | How it meets this one | The edit |
| --- | --- | --- |
| [Radar and air defence](../signals-and-defence/radar-and-air-defence.md), RD33, RD34 | RD33 reads the list; RD34 is planned here whole | **Made with this record**: its "read before building" paragraph and RD34's row point here. The build marks RD34 and rewords RD33's "one size" line |
| [Reconnaissance satellites](../space/recon-satellites.md), RS23 | The same launcher and shot, widened. `target` and the shot are saved as references to a world object, so the wider type loads old saves | RS23's row gains "since `hb-s5.3`, places in orbit too". Its rule "no goodwill is lost" holds for watchers only |
| [Faction attacks](../world/faction-attacks.md), FA72 | Gravships as senders, generation 5. It will ask this list who is up there | **Made with this record**: a pointer in FA72's row |
| [Launch control](../space/launch-control.md), LC84 and card `lc-strike-missions` | A mission kind supplies its own answers; the anti-satellite launcher is named there as one | None now. A mission at a place in orbit needs TO12's hour inside its checks: the build adds that line to LC84 |
| [Radio from a home in orbit](radio-from-orbit.md), OH6 to OH8 | `hb-s1` already keeps a home still beside Hard Burn. OH7's satellites are ours, never a target | None |
| Hard Burn's other slices (`hb-s2` to `hb-s4`, `hb-s6`) | `hb-s2` is ship systems by XML; `hb-s6` is [secured aboard](../space/secured-aboard.md). A struck station takes its trader with it, which `hb-s4`'s goods notice: honest | None. `hb-s5.1` uses the same mod folder and register row as `hb-s2` only if it needs XML; it does not today |
| Stack beacons (`sv-s6` of list `sv`) | A left-behind stack becomes a place on the world, some in orbit | It adds a source of its own: told, never struck. Whoever is second reads the other. The line goes in [Altered Carbon 2: the plans](../other-mods/altered-carbon-plans.md) when either is built |
| Sketches `si-s13` (listening from high orbit), `sv-s13` and `sv-s15` (a mind aboard, a stowaway by signal), `lc-s8` | Nothing planned in them reads orbit's things yet | None; each asks the list when it is planned |
| [Signals intelligence](../signals-and-defence/signals-intelligence.md), its ledger | What the player knows of a place could become a ledger entry | None now. The list answers "known to the player" in one call, so the ledger can ask it |
| [Places that sleep](../world/places-that-sleep.md), PS4 | A strike at a map at rest must wake it first | One word added to PS4's list of what wakes a place, when either is built |
| [Electronic warfare](../signals-and-defence/electronic-warfare.md), jamming a radar | A jammed radar holds no target, so the missile cannot leave (TO9) | None: it asks the radar, which already knows |
| `rw-s6`, parked on K: | Its script puts its card before the first card in `config/decisions.json`, whichever it is | None |
| [Outstanding work](../outstanding-work.md), TI3 (AD6: another mod's anti-satellite missile) | That mod's missile keeps its own targets | None |

## Test rows a build will need

Numbers are taken from the claims board when a piece is built.

1. With "found only by radar" on: colonists in a Hard Burn lifeboat show on the world map; so does a contract's site.
2. A named ship found, gone and back again is still known.
3. A place within the ship's own sight stays on the map with "show only while covered" on.
4. The radar finds a hidden derelict, says so once, and Hard Burn's own list shows it.
5. A pirate outpost struck once breaks up; the letter says so; the region's page gives the reason.
6. A station not at war: the question, the hour, the call in the radio's log, called off, and the goodwill.
7. The same carried through: two hits, the war, trade down. Once more with "Everyone hears" on: a letter names who thinks less of you.
8. A gravship threat ordered in advance: the launcher fires as it arrives; its building breaks; its own rule decides the end.
9. A salvager's dropship over a home with a short-range battery: fired at or not (TO14).
10. A save with old finds loads with them; a save made with an order waiting loads with it.

## Thought through ahead

- **A third mod with ships in orbit** costs one source: a file, and a row in this record.
- **A second mod of ours that wants the list** (an orbital chapter for launch control, FA72's senders) moves it to the Framework in
  the change that adds that second user, and not before.
- **Many places at once.** A hundred things on the orbit layer cost a hundred fourth roots each 250 ticks for each radar with the
  upgrade, only while a setting asks. That is far under what one drawn frame costs; no recording is needed first [I].
- **Hard Burn fixes its own ships in place, or gives them orbits.** Heights come from the source, so a moving thing is a source that
  answers with a track, as our watchers do now. The launcher already knows how to wait for a pass.
- **Enemies that strike back at a place of ours in orbit** are FA72's. They read the same list the other way round: our satellites
  and homes are its last source, and the rule for a warning is theirs to break.
- **Wreckage as a danger** to our satellites at the same height: real, and left out. No satellite kit figure says how full an orbit
  is. If one ever does, a strike is what fills it.

## What a next game would need

The list's shape (who is up there, how big, whose, what a strike does) is free of RimWorld but for the world object it is asked
about. `SpaceSightRule`, which says how far a radar sees it, is game-free already. A next game with orbits writes its own sources.

## Who chose what

- **The owner:** both rows through one seam, and no strike on a friendly station without a warning (card `hb-orbit-targets`,
  29 Dec 2026); RD33's two settings, off; RD34's three parts; whom to strike is the player's alone (card `tb-fire-at-whom`); the four cards above, and the
  setting in their words that starts off.
- **The agent, for the owner to revise:** the list's home and shape; every size, hit count and the hour; that a target must be held by
  a radar; that named ships and lifeboats are never struck; the first setting, its grade and its default; the 5 goodwill of the third and every label; the
  four pieces and their order.

## Sources

- Hard Burn 1.0.2 by ctdj, and Vanilla Gravship Expanded chapter 2 by the Vanilla Expanded team, read by decompiling the shipped
  assemblies, 29 Dec 2026 [C]; summarised in our own words. Hard Burn's modding guide:
  [cjessop/hardburn-modding](https://github.com/cjessop/hardburn-modding) [S].
- The missile's real scale: the SC-19 test at about 865 km,
  [Secure World Foundation](https://swfound.org/media/208001/fs24-09_chinese-direct-ascent-anti-satellite-testing.pdf) [S], as RD34 has it.
- Orbital speed and energy: worked out here from the planet's radius the rules use (6,371 km) and Earth's gravity [C, computed].
- Ours: `OrbitWatch.cs`, `SatelliteMissile.cs`, `Watchers.cs`, `MissileStrikes.cs`, `GuardWatch.cs`, `AirDefence.cs`.
