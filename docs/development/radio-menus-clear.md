# Radio menus made clear (5 Dec 2026)

**Status (6 Dec 2026):** the first slice, the rare station (MC1 to MC5), is built in Radio Framework 0.230.0 and D'thorga Framework
0.474.0, not yet tested in game: rows 1933 to 1938 ([as built](#the-rare-station-as-built-radio-framework-02300-5-dec-2026)). MC11, the
call line's two stations, is fixed in Radio Framework 0.250.1, not yet tested in game: row 1985
([as built](#one-route-per-line-as-built-radio-framework-02501-6-dec-2026)). Slice 2, the short menus (MC7, MC9, MC10, MC12 to MC15,
and MC6's menu line), is built in Radio Framework 0.252.0, not yet tested in game: rows 1986 to 1988
([as built](#the-short-menus-as-built-radio-framework-02520-6-dec-2026)). Slice 3, the calls window and "On the air now" (MC6, MC8), is
built in Radio Framework 0.254.0, not yet tested in game: rows 1992 to 1994
([as built](#the-calls-window-as-built-radio-framework-02540-6-dec-2026)). Every slice's guide pages were updated with it (MC16); the window's hand-held way in is built in Radio Framework 0.265.0, not yet tested in game: row 2020
([as built](#the-hand-held-way-in-as-built-radio-framework-02650-7-dec-2026)); the window's own icons wait for the night run
([reassessed](#reassessed-6-dec-2026)). The owner first asked for a record ("strictly a research and record purview"); the owner's four cards
and two later questions are answered below, and the owner gave the word to build the first slice the same day.

Labels: **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in our code;
**[G]** read in the game's code (RimWorld 1.7, decompiled for research, in the ignored `.local/`); **[unverified]** not yet checked.

## Read this first (gotchas)

- **Today, a rare station is worked only from the HF station building itself** [C]. Select the **HF station** (not a colonist) and
  press its button **Call** followed by the station's callsign, while a band is open to it. It is on neither the colonist's
  **Radio calls** menu nor the station's right-click menu, and the letter does not name the button.
- **"Jump to location" on the rare station's letter shows an empty tile** [C]: the station is a callsign on a tile, with nothing on the
  world map to mark it.
- **The second column of greyed lines in the Radio calls menu is the game's own overflow, not a design** [G]: the game puts every greyed
  option last, and starts a new column when the menu reaches 90% of the screen's height.
- **"Cannot bring materials for HF station: No component to be had" is not ours** [C][G]: it is the game's own building order for the
  cell that was right-clicked, which sits among our lines.
- **The owner also runs Float Sub-Menus and Searchable Menus** (both by other authors): the second puts a search box in any menu of 15 or
  more lines. Nothing here may depend on either; Float Sub-Menus is an optional tie-in at most (MC7).

## The owner's report [O]

From the owner, 5 Dec 2026, with four screenshots: the letter "A rare station is on the air for a few hours: QFN5OU/P, a lone outpost, in
the Quafunberon Rainforest area. An HF station may call it while a band is open to it, for a rare QSL card."; the colonist's **Radio
calls** menu; the station's right-click menu; and the world map after **Jump to location**.

> "I'm told there's a rare station on the air for a few hours, right? Well, how in the hell do I make access with them? Every option
> that's available to me gives NO GUIDANCE whatsoever. Even when you go to, 'Jump To Location', it drops you somewhere on the world map
> that's in the middle of bloody nowhere XD I've been licensed with amateur radio for many years now, in the real world, and even I don't
> know what to do or where to go with the current system in Rimworld. Imagine someone who was completely brand new to this, they'd be even
> more confused ^ ^;; We really, really, need to make things more clear and easier to understand. Many of the menus are a complete mess
> right now. We've cleared up the Mail & Data section recently and that was extremely worthwhile ^,==,^"

And, during the same session: "And have the new menus/dialogs visually striking like the rest of our UIs in-game, please ^ ^".

## The rare station today, step by step [C]

1. **It comes on the air** (`RareStations.Start`, `src/PhobosRadio/Services/RareStations.cs:82-101`): about once a season, on a random
   surface tile at least 34 tiles away, for 6 to 12 hours. A ship at sea, an expedition on the ice, or otherwise a lone outpost.
2. **The letter** (`PhobosRadio_Logbook.xml:68-69`) gives the callsign, the kind and the area, and says "An HF station may call it while a
   band is open to it". Its look target is the bare tile. **No world object is made**, so the jump shows an empty tile (the owner's
   screenshot: a Scarlands mountain tile, 275 tiles away, "Features in this tile" empty). The design said it would be "shown on the world
   map" ([QSL cards in play, part 4](radio-qsl-in-play.md#4-rare-stations-and-listener-cards)); that part was never built.
3. **The only way to work it** is a button on a station with an HF band of its own (`CompRadio.cs:299-307`), which in practice means only
   the HF station. **Nothing points to that button**: not the letter, not the colonist's Radio calls menu (`UI/HandheldCalls.cs`), not
   the station's right-click menu (`CompRadio.cs:324-349`).
4. **The button is instant** (`RareStations.Work`, `:120-152`): no colonist goes to the desk. If no band is open it refuses with
   "{CALL} cannot be heard now: no band is open to it from here. Try another hour, or a higher antenna", **without saying which band, or
   when one opens**. A faction call already says "no band is open to them now; one should open in about {TIME}"
   (`FactionCallText.cs:57`, from `SkyOpeningRule`).
5. **Three ways for one kind of activity**: a rare station is a station button; a DX expedition and a contest are desk jobs on the
   right-click menu that keep trying every half hour, and are on the Radio calls menu too. The DX expedition's letter says "right-click an
   HF station with a colonist"; the rare station's says nothing of the kind.

So even a player who reads every word, as the owner did, has no path from the letter to the button.

## Every way into the radio today [C]

| Place | How a player reaches it | What it offers | What is wrong |
| --- | --- | --- | --- |
| **Radio calls** | A colonist with a hand-held: their button | Faction calls, ships, go on the air, contest, DX expedition, SSTV pictures; greyed lines for factions out of reach (`HandheldCalls.Options`) | 20 to 27 lines of 100+ characters, wrapped at the game's 300-unit width; no grouping; greyed lines spill into a second column; no rare station |
| **The station's right-click** | A colonist selected, right-click a station | The same calls as desk jobs, plus a bounce, a lesson, a masterwork, a tape and a code book | Different contents from Radio calls, with no "(through ...)"; mixed with the game's own lines for that cell |
| **The station's buttons** | Select a station | Net (opens the Net tab), Scope, Standing orders, Mail and data, Joint research, Sky map, Telescope, and **Call {CALL}** for a rare station | Up to nine buttons in a fixed order; the one that matters for a few hours sits last, with nothing saying it is there |
| **Radio: {outcome}** | A colonist with a hand-held | The link sheet | Fine as it is |
| **Radio log tab** | Select a station | The logbook, settlements in reach (a click moves the camera), the QSL album, pictures | Starts no call; lists places in reach but cannot call them |
| **HF bands tab** | Select an HF station | How far each band reaches, the day's openings, beacons | Answers "is a band open" but not "to the rare station" |
| **QSL album** | The Log tab's **Open the album** | Cards, with the shared search, order and filter bar | Fine as it is |
| **Letters** | The letter stack | Rare station, DX expedition, contest, ships | Only the DX letter names what to press |
| **Call a faction** (vehicles) | A vehicle with a radio | Faction calls from the vehicle | A third copy of the faction call list |
| **Call aid...** | A titled colonist | The game's Royalty permits | Not ours; sits among the radio buttons |

## What is wrong, in short [C]

1. **Found nowhere**: what is on the air for a few hours (rare station, DX expedition, contest, ships overhead) lives in four places,
   and the rare station in a place nothing names.
2. **Two menus with different contents**: the colonist's Radio calls and the station's right-click overlap but differ.
3. **Lines too long to read**: "Call Hinistia at Logistic-17, their main station, 5,345 km away, on HF (10 m) with the Yagi beam by
   Morse: A workable line". The game wraps each line at 300 units, so the menu runs off the screen.
4. **No order a player can follow**: friendly and hostile calls are mixed, "(hostile)" is the last word of a long line, and SSTV repeats
   places already listed as calls.
5. **A line can contradict itself**: "on HF (10 m) with the Yagi beam ... (through the radio terminal)". The route words come from the
   best link across the whole map (`FactionDoctors.CallEnds`), while "(through ...)" names the station that carries the call's channel
   (`RadioRoutes.Carriers`, `RadioRoutes.cs:157-174`). The terminal has no HF and no Yagi. **This is a fault, not only a wording**: the
   two halves of one line describe two different stations.
6. **Words for engineers in Plain mode**: a satellite's name ("DO-2") and "a marginal line" show at every display depth.
7. **Refusals that do not help**: "no band is open, try another hour" with no hour.

## Principles [A]

Carried over from the Mail and data clean-up ([its record](radio-mail.md#lists-that-can-be-searched-ordered-and-filtered)) and the Net
tab's new look ([its record](radio-visuals.md#the-net-tabs-new-look-3-dec-2026)):

- **One place per task**, and every letter says what to press and where.
- **The reason comes first** for anything out of reach, in Plain words at every depth; the kit that would help is named (a relay, an
  antenna, Morse), as the radio's rule says: kit before a setting.
- **Short lines, detail in the tooltip**: who, how far, how good. The route and the figures go in the tooltip and the window.
- **Text is never only in colour**: every grade has its word beside its colour.
- **Nothing hidden unnoticed**: a folded group says how many it holds.
- **One way for one kind of activity**: chasing a far station works the same for a rare station, a DX expedition and a contest.
- **The game's own patterns** (the C# rules): "..." opens a second menu, as the game's own menus do; windows use the game's widgets.

## The owner's cards (5 Dec 2026)

(R) marks the agent's pick.

| Question | The owner's answer | Other options offered |
| --- | --- | --- |
| How wide should the record go? | **Every radio menu** (R): the rare station first, then Radio calls, the station's right-click, the station's buttons and the radio letters, in one audit | Rare station and Radio calls only, the rest in a later record; the rare station only |
| What shape for the Radio calls menu? | **A short menu and a window** (R): the menu keeps a few short lines (Call a faction..., On the air now..., Send a picture..., Go on the air), each "..." opening a second short menu; a Radio calls window like Mail and data (map, list, the shared search, order and filter bar, reasons first) does the heavy work | A window only, with no menu; tidy the one menu only (short lines, route in a tooltip, friendly then hostile, out of reach folded into one line), no window |
| How should a colonist work a rare station? | **Both**: a desk job on both menus that keeps calling while it is on the air until a band opens, *and* the instant button kept for a quick try | Like a DX expedition only (R): one way for every far station; keep the button but say more (the letter names it, the refusal says which band opens next and when) |
| Should temporary stations get a world marker? | **A timed marker**, with the owner's addition: "maybe they could even work like a quest? If that's fitting/appropriate?" (looked into in MC5) | No marker, and a better letter instead (distance, bearing, what to press) |

Two later questions, answered by the owner on the Decisions page the same day ("Agreed ^ ^", "Agreed here too"):

| Question | The owner's answer | Other options offered |
| --- | --- | --- |
| Should a rare station (and a DX expedition) be an auto-accepted quest, or only a timed marker? | **A quest, with the marker as its target** (R): rare stations and DX expeditions in the Quests tab with a countdown and an alert while on the air; contests stay as they are | Only the timed marker, with its inspect text, a better letter and the On the air now list; a quest for contests too, with no place on the map |
| Which slice is built first, on the owner's word? | **The rare station first** (R): MC1 to MC5 | The short menus first; the calls window first |

## Proposals

Each row answers what it lets the player do, what it stops, how it changes play, what outside it notices, and its cost (the radio's
rule: performance first). All [A] unless marked.

### Group A: the rare station

**MC1. A rare station on both menus, worked like a DX expedition** (the owner's card: both ways).
- **The desk job**: "Call the rare station {CALL}" on the colonist's Radio calls and on the station's right-click, from an HF station.
  A colonist sits at the desk (or calls on the go, as for the expedition) and **keeps calling every half hour while it is on the air**,
  until a band opens and it answers, or it goes off the air. It reuses the expedition's pattern (`ExpeditionOnTheGo`,
  `RadioExpeditions.Try`).
- **The instant button stays**, renamed so it says what it is: "Try {CALL} now ({HOURS} h left)". It moves to the front of the
  station's buttons while the rare station is on the air.
- Lets the player: answer the letter without timing the bands by hand. Stops: nothing. Changes play: a colonist is tied to the desk
  while calling, as for an expedition; the card goes to the colonist who made the contact. Outside: no other mod reads it.
- Cost: one try every half hour while a colonist is calling, as the expedition already does.

**MC2. The letter says what to press.** For example: "QFN5OU/P, a lone outpost in the Quafunberon Rainforest area, 9,300 km away, is
on the air for about 8 hours. **To call it: a colonist's Radio calls, or right-click an HF station with a colonist.** 15 m is open to it
now." Or, when none is open: "No band is open to it now; 20 m should open in about 3 hours." It names the HF station if the colony has
none ("needs an HF station"). The same rule for every radio letter: DX expedition, contest, ships (MC14).
- Cost: one forecast look when the letter is sent (`SkyOpeningRule`, a table look-up a band).

**MC3. A refusal names the next opening**: "No band is open to QFN5OU/P now; 20 m should open in about 3 hours. It is on the air for 5
more hours." If none opens before it goes off the air, it says so: "No band opens to it before it goes off the air." Reuses
`SkyOpeningRule`, which already serves faction calls and the HF bands tab. Cost: on click only.

**MC4. A timed marker on the world map.** The rare station (and the DX expedition, which has the same fault:
`RadioExpeditions.cs:115-126` points at a bare tile) gets a marker at its tile, gone when it goes off the air. Its inspect text gives the
callsign, its kind, the hours left, the band open to it now, or when the next one opens. A click on it offers the same "Call" as the
menus. It can follow `WorldObject_PhobosMeeting` (`Services/WorldMeetings.cs:305-345`), a timed place marker we already have, and draw an
arc from home while the calls window is open (`WorldArcs`).
- Lets the player: "Jump to location" now lands on something that says what it is. Outside: a world object of ours is in the save while
  it is on the air. **Removing the mod while one is up is the same risk our meetings already carry**, and the README's removal note
  already covers world objects. To report honestly, not a reason to drop it.
- Cost: one world object per event, a few a year; its inspect text is built only while it is selected.
- Art: the marker's sprite appears in the game world, so it is **paid art, on the owner's go** (`assets/AGENTS.md`). A ship, an ice
  camp and an outpost, or one radio-mast marker with the kind as a small badge [A].

**MC5. As a quest?** (the owner's suggestion). Read in the game's code [G]:
- A quest can be made from code with only the game's own parts. `QuestScriptDef` has `autoAccept`, `expireDaysRange`,
  `sendAvailableLetter` and `defaultHidden` (`full:all.cs:356126-356160`). `Quest` has `initiallyAccepted`, `hiddenInUI` and
  `acceptanceExpireTick` (`:363143-363157`). `QuestUtility.GenerateQuestAndMakeAvailable` adds a generated quest (`:377798`).
- The game's delay part, `QuestPart_Delay` (`:364086-364273`), already has every piece this needs:
  - `expiryInfoPart`: the countdown in the Quests tab.
  - `alertLabel`, `alertExplanation` and `alertCulprits`: an alert in the right-hand column with the time left, which a click jumps to.
  - `ticksLeftAlertCritical`: the alert turns urgent near the end.
  - `inspectString` with `inspectStringTargets`: a line on a chosen thing's inspect pane, for example the HF station's own "QFN5OU/P is
    on the air for 5 more hours".

**Why it fits** [A]:
- It is the game's own system, which our rules prefer ("vanilla precedence").
- The Quests tab becomes a free "what is on the air now" list, with timers, jump-to and a reward line (the rare card).
- The alert is exactly the reminder the owner was missing.
- A quest's look target can be MC4's marker.

**What counts against it** [A]:
- A quest letter and accept or decline would be heavier than a radio sighting. Auto-accepted, it needs neither: the letter becomes the
  quest's own, and nothing has to be accepted.
- Many quests from many mods can crowd the tab. A rare station is a few a year and a DX expedition a few more, so this is small.
- What is saved: a quest made only of the game's own parts, ended by our service (success when worked, ended when it goes off the air),
  saves no class of ours. Its `QuestScriptDef` is ours. What the game does on load with a quest whose root Def is missing is
  **[unverified]**: to read in the game's code before building, and report in the README's removal note either way.
- Contests have no place on the map; they could still be a quest with no look target, or stay as they are.

**Chosen [O]: yes, for the rare station and the DX expedition** (the agent's lean, agreed 5 Dec 2026): an auto-accepted quest built from
the game's own parts, with MC4's marker as its target and the delay part's alert as its reminder. Contests stay as they are for now.
**Before building, read what the game does on load with a quest whose root Def is missing**, and say it in the README's removal note.

### Group B: one place for what is on the air

**MC6. "On the air now".** Everything that comes and goes (rare station, DX expedition, contest, ships overhead) in one list, with time
left and how the bands stand. It appears in three places that read the same service:
- A line on the short menu: "On the air now... (2)", greyed with "nothing on the air now" when empty.
- The top strip of the calls window (MC8).
- The Quests tab, if MC5 is chosen.

It needs no new state: each source already knows what is on the air (`RareStations.OnAir`, `RadioExpeditions`, `RadioContests`,
`OrbitShips`). Cost: read on click or while the window is open.

### Group C: the call menus (the owner's card: a short menu and a window)

**MC7. The short menu.** **Radio calls** opens a few lines, each with its own icon, each "..." opening a second short menu, as the
game's own menus do:

| Line | Opens |
| --- | --- |
| Call a faction... ({N} in reach) | The faction calls, grouped as MC10 |
| On the air now... ({N}) | MC6 |
| Hail a ship... ({N}) | Ships overhead (only while one is) |
| Send a picture... | SSTV, each place once |
| Go on the air for the colony | Starts it (one line, no second menu) |
| Open the calls window | MC8 |

- **The station's right-click** gets the same top lines, plus what only the desk can do under one more line, "At the desk..." (a
  bounce, a lesson, a masterwork, a tape, a code book). The two menus then differ only by that line and by "(through ...)". A vehicle's
  "Call a faction" uses the same second menu, so there is one list and not three.
- **With Float Sub-Menus active** (an optional tie-in, by name, never a dependency): the "..." lines may open as true side menus. Without
  it, a second menu opens in place. [unverified] whether its interface can be used without referencing its assembly; to check before
  building, and drop the tie-in if not.
- Stops: a menu that runs off the screen. Changes play: one more click to reach a faction call; the window is there for a long look.
- Cost: built on click, as today; the faction search runs only when "Call a faction..." is opened, not for the first menu (cheaper than
  today, which builds every line at once).

**MC8. The Radio calls window.** Like Mail and data: one window, with the world map, a list with the shared search, order and filter
bar, and reasons first. Its look is in [Look](#look) below. A row's actions are on the row: **Call**, **Picture**, **Hail**.
- Stops: nothing; the menus stay. Cost: nothing while shut; open, its rows are put together again after the net's own recompute (about
  once a second), as the Net tab's are (`NetRoster`), and only the rows in view are drawn.

**MC9. Short lines, detail in the tooltip.** A faction line reads "Hinistia, Logistic-17: 5,345 km, workable". Its tooltip holds the band,
the antenna, the mode, relays or satellites, the station carrying it, and at Operator and Engineer the figures. The colours stay, but the
word is always there.

**MC10. An order a player can follow.** Within "Call a faction...", three groups in a fixed order: **in reach**, then **hostile, in
reach** (the word "Hostile" first, in its colour), then one folded line **"Out of reach ({N})..."**, whose own menu lists each with
**its reason first** and the kit that would help. Within a group: the better line first, then the name; never the margin, as in the
Net tab, so rows do not change places under the pointer. This ends the greyed second column.

**MC11. One route per line** (a fault to fix, not a choice). The route words and "(through ...)" come from the same route: the one that
will carry the call. Where the best link is from another station than the one with a free channel, the line says the station that will
actually be used, and the tooltip names the better one with the reason it is not used ("the HF station is busy"). The fix belongs in
`FactionCallText` and `RadioRoutes`, read together.

**MC12. Plain words in Plain mode.** "by satellite" instead of a satellite's name; outcome words a newcomer reads at once [A]:
"clear", "good", "workable", "faint, may drop". The display modes already change only what the UI shows (the radio's rule), so Operator
and Engineer keep the names and figures. To be checked against the words checker's list before building (`external/phobos-modkit/rules/words.md`).

**MC13. SSTV once.** "Send a picture..." lists each place once (the radio friend first), saying "(as data, about 6 minutes)" only where
it goes as data. In the window it is the **Picture** action on a place's row, not a second list.

### Group D: letters, buttons and the guide

**MC14. Every radio letter says what to press and where.** Audit every radio letter (the rare station, DX expedition and contest
first) for the button, the menu line and the building it needs, in the same words the menu uses. A
check could hold this later (a letter key that names no button), but that is not proposed yet.

**MC15. The station's buttons in a fixed order of use**: what is on the air for a few hours first while it lasts (the rare station's
"Try {CALL} now"), then Mail and data, then the windows, then Standing orders. Nothing removed.

**MC16. The guide.** In the same change as each slice: `docs/player-guide/radio-log.md` ("Chasing far stations", whose table today says
the rare station is a **Call** button while the others are right-click) and `docs/player-guide/radio-hf.md` gain a short "How to work a
rare station" box: the letter, the menu line, the band, the marker. The player guide is the players' front door (the docs rules).

## Look

The owner: "have the new menus/dialogs visually striking like the rest of our UIs in-game" [O]. **The calls window belongs to the family
of the Net tab, the HF bands board, the Mail and data window and the QSL album, not to plain lists** [A]:

```mermaid
flowchart TB
    subgraph W["Radio calls (window)"]
        direction TB
        P["Front panel (StationPanel): callsign, on-air lamp, the hour,<br/>nine band pips in their HF colours, lit when open"]
        subgraph M["Middle"]
            direction LR
            MAP["World map: home, an arc to each place in reach,<br/>coloured and labelled by how good the line is (WorldArcs);<br/>the rare station's marker with its countdown"]
            AIR["On the air now: small QSL-card tiles<br/>callsign large, kind, time left as a bar,<br/>band pips, a Call button"]
        end
        BAR["The shared bar: search, order, Filter, tags"]
        LIST["Three lists, as in the Net tab:<br/>In reach / Hostile, in reach / Out of reach, the reason first"]
        FOOT["Who calls: the colonist's portrait; at the desk or on the go"]
    end
    P --> M --> BAR --> LIST --> FOOT
```

*The calls window, zones top to bottom (a sketch, not a mock-up).*

- **The front panel** is the shared one (`StationPanel`), as on the Log, Net, Waterfall and HF bands tabs: callsign, the on-air lamp,
  and the bands as nine pips in their own colours (`HfRose.ColorOf`), lit when open, outlined when only Morse gets through, dark when
  shut, with the word in the tooltip.
- **The map** is the Mail and data window's: home, and an arc to each place in reach coloured by outcome (`WorldArcs`). The rare station
  and the DX expedition show with their marker and a ring that shrinks as time runs out. Hovering a row lights its arc.
- **On the air now** is a row of tiles drawn as small QSL cards (`QslCardArt`'s look): the callsign large, its kind, the time left as a
  bar, the band pips, and a **Call** button. An empty row says "Nothing on the air now; the HF bands tab shows what is open".
- **A row**: the faction's own icon and colour, the place, the distance, the outcome as a pill (word and colour), small route icons
  (antenna, relay, satellite, microwave), and the actions on the right. Out of reach, **the reason comes first**, with the kit that
  would help.
- **The short menus** carry an icon on every line (the C# rules: every new button gets its own icon in the same change).
- **Art needed**, listed for the art queue:
  - Icons, made locally: Call a faction, On the air now, Hail a ship, Send a picture (the SSTV icon may serve: check `art-audit.py`),
    Out of reach, At the desk, the window's button, and the route icons.
  - The world marker (MC4), paid, on the owner's go.
- **Cost**: the window costs nothing while shut. Open, its page is put together again after the net's recompute, about once a second,
  as the Net tab's is; only rows in view are drawn; the map's arcs are the ones `WorldArcs` already draws.

## Repeaters and relays

The "Out of reach" group (MC10) names the kit that would bring a place into reach, **a repeater, relay or antenna first, before any
setting** (the radio's rule of 28 Nov 2026). It needs nothing new of the relays: it reads the reasons the faction call search already
gives (`FactionCallText.Unreached`), which already include relays and satellites. Cross-linked from
[radio advice and relays](radio-advice-and-relays.md#relays).

## Order of building

The order is the agent's [A]; **the rare station first is the owner's choice** [O] (5 Dec 2026). Each slice is built on the owner's word:
1. **The rare station** (MC1 to MC5), as a quest with its marker: the owner's own problem, and the smallest.
2. **The short menus** (MC7, MC9 to MC13), with MC11's fault fixed first.
3. **The window and On the air now** (MC6, MC8), with its icons.
4. **Letters, buttons** (MC14, MC15).

The guide (MC16) is updated with each slice.

## The rare station, as built (Radio Framework 0.230.0, 5 Dec 2026)

Built on the owner's word of 5 Dec 2026 ("Start now"), not yet tested in game: rows 1933 to 1938. Where it differs from MC1 to MC5:

- **The quest is built in D'thorga Framework** (`TimedQuests`, Framework 0.474.0), as any mod may want a quest that only keeps time. It is
  made only of the game's own parts: a delay per stage (the countdown, and the alert), then a quest end. A save holds no class of ours in
  it. **When the mod is removed while one is open, it still closes by itself**: its time runs out with an unknown outcome, which the game
  ends without reading the quest's Def [G] (the game reads the Def, unchecked, only when a quest ends in success or failure, and when a
  colony moves to the archonexus). Our service closes it as done when the station is worked, and quietly when it goes off the air.
- **Its quest Def has empty steps** [A]: the scenario editor lists every quest Def, so a scenario that names it makes an empty quest
  rather than an error.
- **The alert jumps to the world mark**, not to the HF station: its text says what to press, and the mark lives exactly as long as the
  station is on the air, which an HF station may not.
- **The DX expedition has the mark and the quest too**, in two stages (until it goes on the air, then until it goes off), and its letter
  now names Radio calls as well. Its mark says when it starts or ends, but not how the bands stand: it is on every band for days, and the
  HF bands tab already says that [A].
- **The outlook** (the band open now, or when one should open) is worked out for the rare station only, at most once a game hour, and only
  when a text asks for it (the letter, the mark, a refusal, a sitting with no answer): each HF station's links now, then each hour ahead
  until it goes off the air, through the same sums as faction calls (`HfService.Ahead`). Not measured in game yet.
- **The mark's picture is the rare station's button** until its own is painted (paid art, the owner's go: `assets/AGENTS.md`).
- **A colonist calling it** tries at once, then every half hour for up to four hours, or until it goes off the air; a sitting with no answer
  ends with a message saying when a band should open. On the go it is the same, through an HF station the hand-held reaches.
- **Three dev actions** for the test list: **Rare station: on the air now**, **Rare station: off the air at the next hour** and **DX
  expedition: announce now**.

## Reassessed (6 Dec 2026)

The owner asked for the slices left to be reassessed against the code and the other sessions before building on [O]. Read in our code
[C] on 6 Dec 2026, after 95 commits by other sessions:

- **Nothing of MC6 to MC16 had been built by anyone.** MC14 and MC15 were part done by the rare station's slice; since then a new
  **Band places** button (Radio 0.248.0) stands between the station's signal button and **Try {CALL}**, so row 1936's "its first
  button" no longer holds until slice 2 puts it back.
- **A new shared rule changes MC7** (the owner, 6 Dec 2026: "Never hide what is possible unless there's a strong reason"; phobos-modkit's
  `rules/designs.md`, "What is possible stays in view"). The hidden-buttons sweep did not sweep float menus. So the short menu's lines
  stay in view, greyed with their reason, rather than appearing only when they can be used: **Hail a ship...** with no ship overhead,
  **On the air now... (0)**.
- **The UI kit (D'thorga Framework 0.475.0, 6 Dec 2026) makes MC8 mostly assembly**: `KitPanel`, `KitRows` (one row look, pills, tags),
  `KitButtons.ActInRow` (a refusal beside its button), `KitViews` and `KitGlobe` (arcs, rings and marks on the world map). The Mail and
  data window already stands on it, so the calls window matches it and the Net tab without styling of its own.
- **The order the owner chose** [O]: MC11 first, then slice 2. The agent's lean, taken: slice 2 also carries the "On the air now..."
  menu line (MC6's cheap half), the contest letter (MC14) and the buttons' order (MC15), and drops the Float Sub-Menus tie-in [A].

## One route per line, as built (Radio Framework 0.250.1, 6 Dec 2026)

**The fault was in what a call did, not only in what its line said** [C]: a faction call took its line from the colony's best antenna
anywhere on the map (`RadioDiplomacy.RequestReach`), while the station carrying it was the first the caller's radio or desk could pass a
call into (`RadioRoutes.Carriers`). At a desk the line named no station at all, so a call from a VHF desk could go out on an HF
station's beam across the map, which nothing joined to it.

- **A faction call now goes out only through the stations it can pass into** (`RadioDiplomacy.RequestReachThrough`): at a desk, the
  desk and those it passes calls to; on the go, the stations able to carry it, and the one the line goes out from carries it
  (`RadioRoutes.OnTheGo` lets a call choose among them). A call under way keeps to its carrier.
- **Its line names that station**: on the go as before, "(through the {STATION})"; at a desk, where it is not the desk itself.
- **Where only a station the call cannot pass into reaches them, the line says so and what would let it** [A]: the cross-band link, or
  the two stations in one room; or, where the call could pass to it, what that station lacks now.
- **The tooltip naming a better station the call does not use** (MC11's last part) waits for MC9's tooltips in slice 2.

## The short menus, as built (Radio Framework 0.252.0, 6 Dec 2026)

What differs from MC7 to MC15 above:

- **Both menus are one set of lines** (`CallMenus`): Call a faction, On the air now, Hail a ship, Send a picture; the hand-held adds Go
  on the air, a station adds At the desk. A line with nothing in it is greyed with why, never hidden (the owner's rule of 6 Dec 2026).
- **"Call a faction..." builds its list only when chosen**, the costliest search; the count beside it reads the searches already
  kept. The other lines are built on the menu's opening, as before.
- **The route moved into the tooltip** (MC9): the "(through the {STATION})" MC11 put on the line is now the tooltip's last line. Other
  lines (on the air, pictures) keep it on the line.
- **The outcome words are unchanged** (MC12's second half) [A]: the station's tabs and the convoy share them; plain mode changes only
  the satellite's name.
- **Icons are borrowed stand-ins** [A], from our own pictures (the rare station's, the tracking beam, the SSTV kit, the tape recorder,
  the Signal button, the no-signal mark), until a short local run makes their own.
- **Not done** [A]: the Float Sub-Menus tie-in is dropped (our own second menus do the same); the vehicle convoy's calls still use
  the long lines ("one list, not three" waits for MC8); the tooltip naming a better station not used (MC11's last part) is not added.
- **Cost** [A]: menus built on a click only; nothing per tick or per frame. Not measured in game yet.
- **Cost** [A]: as before where the colony's best line starts at a station the call can use (the usual case, kept a while as before).
  Otherwise one more search over those stations' antennas, on a menu's opening or a call's look, kept as the search around a busy
  antenna is (`FactionDoctors.ReachAround`, now given the stations). Not measured in game yet.

## The calls window, as built (Radio Framework 0.254.0, 6 Dec 2026)

The owner's word: "Now start on MC8, the calls window, and MC6 as well if you can do that too, step-wise if necessary" [O]. Both came in
one step. What differs from MC6, MC8 and [Look](#look) above:

- **One list behind the menu and the window** [A]: `CallBook` reads, for a desk and a caller, every faction in reach (with the station
  that carries the call) and every one out of reach with its reason. The station's "Call a faction..." menu and the window both read it,
  so the two never differ; the hand-held's out-of-reach lines take their reasons from it too.
- **"On the air now" is `OnAirNow`** [A]: the rare station, the DX expedition, the contest and the ships overhead, read from where each
  already is; it keeps and saves nothing. **A fault found on the way**: the short menu counted an expedition or a contest as on the air
  while it was only announced; it now reads `OnAirNow`.
- **The window** (`Window_RadioCalls`, a kit panel: it does not pause and stays open while playing):
  - The front panel: the home's callsign, how many factions are in reach, how many things are on the air, the hour, the HF bands as pips
    in their own colours (filled while open, with how far in the tooltip), and an ON AIR lamp lit while anything is on.
  - The map is the mail window's picture (`MailMap`, which gained an optional legend and lines with nothing running along them): home, a
    line to each town in reach in the colour of how good it is (bowed high where a satellite carries it), the towns out of reach in grey,
    and the rare station and expedition at their places. Pointing at a row lights its line; clicking a town picks its row.
  - On the air now: small cards in QSL-card paper, the callsign large, what it is, time left as a bar, and **Call** (or **Hail** for a
    ship), which opens the same menu the station's right-click gives, with its own refusals.
  - The factions under the shared bar (search, and order by line, faction or distance) in three groups: in reach, hostile and in reach,
    and out of reach with the reason first. A row has the faction's icon and colour, the town, the distance, the line as a pill, the band
    and the station that carries it, and **Call**, greyed with why when the caller cannot call from this desk.
  - Who calls, at its foot: the best talker free on the map, or the colonist selected when it was opened; **Someone else calls...**
    chooses another. A call sends them to this station, the desk's own job.
- **Ways in** [A]: the station's **Radio calls** button (second, after Signal) and **Open the calls window** at the foot of the station's
  right-click. **Not from the hand-held yet**: a call from the window goes from the desk, and a hand-held's calls go from where the
  colonist stands, so the hand-held's way in waits for the window to call on the go.
- **Not done** [A]: the tooltip naming a better station not used (MC11's last part); the convoy's calls still use the long lines; the
  Quests tab as a third place for "On the air now" (MC5 made the rare station and expedition quests already, so they show there).
- **Icons** [A]: the button and the menu line borrow the faction call's icon until the night run's own (queued with the short menus'
  icons, request `night-28-call-menus.json`).
- **Cost** [A]: nothing while shut. Open, the rows and what is on the air are read once a second or when the net recomputes, through the
  searches the faction calls already keep; the HF pips from the HF bands board's page, kept for the hour; only rows in view are drawn; the
  map is drawn only while open. Not measured in game yet.

## The hand-held way in, as built (Radio Framework 0.265.0, 7 Dec 2026)

Step 7 of the 6 Dec 2026 handoff (no card: the owner's "Go ahead with steps 4 to 7"). Not yet tested in game: row 2020.

- **The window calls on the go** [A]: opened from the hand-held's Radio calls menu (**Open the calls window**, its last line, as at a station),
  it is the same window with its caller fixed to the radio's colonist. A row's Call orders the hand-held's own call (`FactionCallOnTheGo`), so
  the colonist carries on working; a card's Call opens the hand-held's own line for it.
- **One list behind the menu and the window, on the go too** [A]: `CallBook.OnTheGo` reads what the hand-held's faction menu read (the route
  of MC11, the station it passes into, why not), and the menu now reads it, so the two never differ. A faction reached but refused for this
  caller keeps its row in reach, its Call greyed with the route's reason (`CallRow.Refused`).
- **Where it calls from changes as they walk** [A]: once a second the window reads again the map they call from (their own, or the home a
  vehicle's radio reaches) and the station that carries the call; the front panel is that station's, with its HF pips, or none.
- **Who calls is not changed on the go**: the button stays in view, greyed with why (the shared rule that what is possible stays in view).
- **Cost** [A]: as the desk's window: nothing while shut; open, once a second the route search the hand-held's menu already runs on opening.
- **Not done**: the window's own icons (still the night run's, `night-28-call-menus.json`).

## Who chose what

- **[O]**: the record's scope (every radio menu); a short menu and a window; both ways of working a rare station; a timed marker, and
  the quest idea; that the new menus and windows look striking like the rest of our UIs; rare stations and DX expeditions as quests (the
  agent's lean, agreed); the rare station as the first slice (the agent's lean, agreed).
- **[A]**:
  - Every proposal's detail.
  - The outcome words (MC12).
  - The window's layout.
  - The order of building.
  - The Float Sub-Menus tie-in (MC7).

## Sources

- **The game's code** [G], RimWorld 1.7 by Ludeon Studios, decompiled for research (`.local/decompiled/full/all.cs`, never committed):
  - `Verse.FloatMenu` sorts by priority, with a greyed option lowest; columns start at 90% of the screen's height; lines are at most
    300 units wide.
  - `RimWorld.QuestPart_Delay`, `Quest`, `QuestScriptDef` and `QuestUtility`, as cited in MC5.
- **Float Sub-Menus** (kathanon) and **Searchable Menus**, other authors' mods in the owner's list (`docs/development/owner-mod-list.md`).
  Only that list was read for this record; nothing of theirs is used.
- **Our code** [C], as cited in each section.
