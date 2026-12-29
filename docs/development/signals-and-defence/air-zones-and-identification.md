# Air defence zones, bluffs at your own batteries, and codebooks (15 Dec 2026)

**Status (30 Dec 2026):** zones and bluffs built, codebooks not. **Built:** air defence zones with calls, flight plans and firing
(AZ1 to AZ9), enemies' bluffs at your batteries (EB1 to EB8), and both buttons' own icons (IC1, IC2). **Not built:** codebooks
shared by treaty, captured and changed each quadrum (CB1 to CB8). **Waits on:** slice `si-s7`; whether drop raids may bluff too is
the owner's to say.

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code or a save.

**Also in this file, each a record of its own until 30 Dec 2026:**

- [Hand-off: after air defence zones and enemies' bluffs (15 Dec 2026)](#hand-off-after-air-defence-zones-and-enemies-bluffs-15-dec-2026)

## Where it came from

After the guard bluff (RD36, [radar and air defence](radar-and-air-defence.md#rd36-a-bluff-when-an-enemy-calls-on-guard-15-dec-2026)) the
agent suggested five next pieces: codebooks, air defence zones, enemies bluffing the player, the bluff's icon, and numbers stations. The
owner, 15 Dec 2026 [O]: "Write all of these down with the question cards, please, and we'll get started on #2 and #3", and of #3: "I'll get
another session working on further implementing NPC factions attacking the player and being more emergent about it." So enemies' bluffs
are built here as a **call any attacker can make** (EB8), and the attacks themselves are that session's.

## Gotchas first

- **Nothing here rolls dice for who calls, who is believed or who resents a zone** [A, the shared rule "honest data, not dice"]. Where a
  battery fires, its hit is rolled as every missile's already is.
- **A zone is declared, never there by itself** [A]: a colony declares one at a radio station that works a guard band (121.5 or 243.0
  MHz). Undeclared, nothing in this record happens.
- **Its firing has its own setting, on as it comes** [A, the shared rule for a riskier behaviour; risk graded moderate below]. So has a
  bluff at your batteries.
- **The storyteller's raids stay the storyteller's** [A, `src/AGENTS.md`]: a believed bluff only changes when your colony knows and
  whether your batteries fire, as the radar's warnings already do; it never adds, removes or resizes a raid.
- **A zone follows your territory** [C]: [territories of ours](../archive/territories.md) part (a) is built (Framework 0.695.0), and the land a tile
  belongs to is `Territory.HolderAt`. With the setting "Factions hold land" off, or while RimPacts keeps its own, the zone's ground is a
  band round your homes and client towns instead (AZ2).

## Real parallels

Each named source is the source's own finding; how we use it is ours.

- **Air defence identification zones.** North America's first were set up in 1950, when radio interrogation came first and interceptors
  flew to look at whatever stayed unidentified (Wikipedia, "Air Defense Identification Zone (North America)", secondary:
  <https://en.wikipedia.org/wiki/Air_Defense_Identification_Zone_(North_America)>). The US rule today: a filed flight plan and a working
  two-way radio to fly into one (US Code of Federal Regulations, 14 CFR 99.9 and 99.11, 2001 edition seen:
  <https://www.govinfo.gov/content/pkg/CFR-2001-title14-vol2/pdf/CFR-2001-title14-vol2-part99.pdf>; the FAA's Aeronautical Information
  Manual, chapter 5 section 6: <https://www.faa.gov/air_traffic/publications/atpubs/aim_html/chap5_section_6.html>).
- **A zone others resent.** China declared an East China Sea zone in November 2013, and United States B-52s flew through it unannounced
  days later (from memory; unverified).
- **An expected flight is cover.** At Pearl Harbor on 7 December 1941, the Opana radar's contact was taken in the information centre for
  the twelve B-17s expected from the mainland that morning (US National Park Service, "Opana Mobile Radar Site":
  <https://www.nps.gov/perl/learn/historyculture/opana-mobile-radar-site.htm>).
- **A false voice on the radio.** In Operation Corona, from 22 October 1943, German-speaking RAF operators cancelled and changed German
  night fighters' orders by radio, and the Luftwaffe answered with women controllers whose voices the pilots knew (Wikipedia, "Operation
  Corona", secondary: <https://en.wikipedia.org/wiki/Operation_Corona>).
- **Codes that change on a schedule.** Military identification friend or foe (Mode 4, and now Mode 5) answers a challenge with a reply
  made from a cryptographic key, as US patents describe (for one, 5,001,751, a Mode 4 reply decoder); another patent seen in the same
  search gives keys replaced every 30 minutes as an example (its number not noted; unverified). Real key schedules are not public, and our
  quadrum is a gameplay choice.

## Part 1: air defence zones (to build now)

| Row | What | Labels |
| --- | --- | --- |
| AZ1 | **Declaring a zone.** A radio station that works a guard band offers **Declare an air defence zone** (on and off, per colony). It is the colony's claim, and the station hears the calls; with nobody and no subpersona on radio watch, calls go unheard (AZ3). | [A] |
| AZ2 | **Its ground: territory plus a band, where radar sees.** A flight is in the zone over land your colony or a client state of yours holds (`Territory.HolderAt`), or within the band (4 tiles, authored) of one of your homes or client towns, and only where a radar of yours sees it at its height. The band is measured from the towns, not the territory's edge, as a cheap stand-in (agent's simplification: an edge distance for every tile would cost a search over the world). With territory off, the band alone. Radar sight further out is still watched, but nothing there must call. | [O] card Z1 and its follow-up; band [A] |
| AZ3 | **Calls on entry.** Each flight of the living sky that is no enemy of yours calls your station on guard as it enters: whose it is, what, where from and to. Heard (somebody or a subpersona on radio watch), it goes in the radio log and the zone's log, and your radar shows it named. Unheard, the zone's log says a call came with nobody to take it. | [O] card Z2 |
| AZ4 | **Flight plans.** A friend flying to you (a dispatch you asked for) files a flight plan with your station when it sets out, so your own batteries know it with nobody on watch: their mistake chance (FD22) no longer applies while a plan is filed. | [O] card Z2 |
| AZ5 | **Silent flights, by RD35's rule turned round.** A flight that crosses without calling is judged as an enemy's site judges yours (`IffRule`): named (a hostile flight your radar identified) or unknown; unknown and threatening (coming at one of your homes, or a warplane: patrol, strike, drone) and your batteries may fire; unknown and harmless, it is marked and logged. No dice. A neutral shot at costs goodwill, as a friend's flight shot by mistake does now. | [O] card Z3 |
| AZ6 | **Firing.** A battery of a home whose envelope the flight is inside fires one missile at it as it passes nearest; the hit is rolled on the battery's own figure, and a hit brings the flight down where it is (the living sky's own way of ending a flight). Behind the setting **Air defence zones fire at silent flights**, on as it comes. | [A] |
| AZ7 | **Some resent it.** At each quadrum's turn, a faction whose flights crossed your zone in that quadrum loses goodwill with you (2, authored), unless it is your ally or your client state. The neutral faction that likes you least flies through without calling that quadrum, to defy it, and AZ5 judges its flights like any other. | [O] card Z4; figure [A] |
| AZ8 | **The picture** (the owner: "a strikingly visual UI for the display of all this too ... Make use of the UI Kit wherever you can"). On the world map, each zone is drawn as a ring round its ground and every flight in it as a blip coloured by what it is (named, planned, unknown, hostile, shot at), with a hover card (`KitGlobe`). An **Air defence zone** window (a `KitPanel`) holds a scope of the zone, flights placed by bearing and distance from home, beside the zone's log (`KitRows`), today's figures (`KitTiles`: flights, calls, silent, shot at) and the flight plans filed. | [O] card Z2; layout [A] |
| AZ9 | **What outside notices** (the shared fourth question): the factions whose flights cross it (AZ7), the radio log, the radar's picture, the batteries, a defiant neutral. | [A] |

**What it lets the player do:** claim the sky round the colony, learn who flies there and where to, and shoot at what will not say. **What
it stops them doing:** nothing; a zone left undeclared costs nothing. **How it changes the way they play:** a radio watch matters more; a
neutral's goodwill becomes a price for a wider claim, and a defiant neutral's silent warplane is a choice to fire or let pass.

**Risk.** Graded **moderate** [A]: a missile at a neutral's flight can cost goodwill and, at worst, turn a faction hostile; the player sees
each shot in a message and declares the zone themselves. So the firing setting starts on.

**Cost (the radio's performance rule)** [A], as built: nothing with no zone declared. With one, a set lookup for each flight a home's
radar plots, and for its first plot inside the zone one judgement (a territory lookup, a distance to each home and client town, the guard
watch's kept look). Each hour, a pass over the dispatches on their way and a glance at the quadrum; at a quadrum's turn, one pass over the
factions. The globe's rings and blips, and the window's scope, only while shown. Not yet measured with a recording.

### As built: air defence zones

What differs from the rows above, each the agent's choice [A] for the owner to revise:

- **Flight plans are filed by the dispatches really on their way** (AZ4): each hour, a dispatch you asked for that flies to a home with a
  zone files a plan until an hour after it is due. The friendly-fire chance (FD22) is also weighed for flights that may never fly (an
  offer's odds, a living-sky flight being planned), so there the zone only says it takes plans, and the chance is left out.
- **The warplane rule is RD35's own** (AZ5): `AirZoneRule.Fires` hands the flight to `IffRule.Fires`, so an armed flight looks hostile only
  when it is an enemy's, and anything unknown coming at a home (its way within 2 tiles of one, authored) does. A neutral's silent patrol
  passing by is logged, not fired on. Called and heard is an answer on guard; called and unheard is no answer.
- **The check is made when a home's radar first plots a flight inside the zone** (`RadarTracks`' look), not summed when the flight sets out:
  one set lookup a plotted flight, and nothing for a home with no zone. A missile's hit ends the flight where it is, as the living sky's
  own way of bringing one down.
- **A dev action turns the season**: Air defence zone: the season turns now (test).
- **The window's button borrows the radar scope's drawn icon** (IC2 below).

## Part 2: enemies bluff your batteries (to build now)

| Row | What | Labels |
| --- | --- | --- |
| EB1 | **Who bluffs.** A raid flying in that your radar holds on its way, and a scout an enemy sends to look at you, may call your station claiming another faction's flight: the best plausible faction, picked as the guard bluff picks (RD36). Tribal and medieval factions never do: they have no radios. | [O] card E1 |
| EB2 | **Who judges.** Whoever is on radio watch. They see through it if their Social reaches a bar: 6 against an industrial enemy, 10 against a spacer one, 14 against an ultra-tech one (as RD36's bars), 4 more when the faction claimed really has a flight plan due with you (AZ4: an expected flight is easy cover, as at Pearl Harbor), and always once your radar has already named it hostile. | [O] card E2; figures [A] |
| EB3 | **Your radar's aids lower the bar** (the owner: "there are RADAR upgrades present currently that help with IFF discrimination like Moving-target filter or Automatic plot extractor and there's even the optical tracker on some. Maybe these could all have an effect themselves, additionally?"). Each of these at the home lowers it by 2: a radar with the moving-target filter, one with the automatic plot extractor, a battery with the optical tracker. | [O] card E2; figure [A] |
| EB4 | **A subpersona is never fooled, and never names a liar.** With only a subpersona on watch, the claim is logged as unconfirmed and the radar's own identification goes on as now. With nobody on watch, the call is unheard. | [A] |
| EB5 | **Believed: hold fire, warn late.** Your batteries hold fire, the raid shows as the claimed faction's flight, and your radar names it only once it is close (four fifths of the way in, authored), so the warning comes, later, and it lands unthinned. Behind the setting **Enemies may bluff your air defence**, on as it comes. | [O] card E3; figure [A] |
| EB6 | **Seen through: a warning and a grudge.** It is named at once, earlier than the radar alone would, and your batteries may fire. The faction it pretended to be hears of it: its goodwill with the raider falls (10, authored), which the wars' tension reads, and its trust in you rises (a Help deed in the trust ledger, for the warning). | [O] card E4; figure [A] |
| EB7 | **What outside notices:** the claimed faction (goodwill with the raider, trust in you), the radio log, the raid warning, the batteries. | [A] |
| EB8 | **A call any attacker can make.** One service, `EnemyClaims`, takes a hostile aircraft coming at a home and says what the colony made of its claim; the held raid and the scout use it, and the session making other factions' attacks more emergent can use it for whatever it adds. | [A], after the owner's note |

**What it lets the player do:** catch a raid early by having a sharp listener and good radar aids. **What it stops them doing:** relying on
an expected friend's arrival as proof. **How it changes the way they play:** Social and radar upgrades both matter for defence, and a
filed flight plan is also cover an enemy can use.

**Risk.** Graded **moderate** [A]: the player loses warning time and missiles not fired, never a pawn or a thing outright; the setting
starts on.

**Cost** [A]: one sum when a held raid or a scout first comes in sight; nothing kept beyond two flags on the raid.

### As built: enemies bluff your batteries

What differs from the rows above, each the agent's choice [A] for the owner to revise:

- **Air raids only, of the held raids** (EB1, the card's "Air raids and scouts"): a drop raid's carrier does not call. A scout calls only
  into a declared zone (an enemy's flight of the living sky with somewhere to look, `lookAt`), since nothing else asks it to.
- **The call needs a working station on a guard frequency at the home**, as the zone's calls do; without one, or with nobody and no
  subpersona on watch, it is unheard and the radar identifies the raid as before.
- **The pick moved to the Framework's core** (`BluffClaims`), so the vehicles' guard bluff (RD36) and an enemy's claim pick alike; the
  raider itself is never claimed. Who flies near is the radio's `EnemyClaims.FliesNear`, which the guard bluff's source now reads too.
- **The grudge moves goodwill between the claimed faction and the raider only where the game lets it** (`CanChangeGoodwillFor`), as the
  regional net's does; the trust deed is booked either way.
- **EB8's call targets a home map today**: `EnemyClaims.Weigh(home, liar, named)` takes the home the attack comes at. An attack on a
  caravan or an outpost with no map would need the same call with a tile and the nearest station in reach; that is the follow-up the
  emergent attacks session would take on.
- **Cost, as built**: one pick (a pass over the factions and the world's towns) and one look at the home's radars and fire-control radars,
  once a raid, as it first comes in sight; three saved fields on the raid. Not yet measured with a recording.

## Part 3: codebooks (designed only)

| Row | What | Labels |
| --- | --- | --- |
| CB1 | **Shared by treaty.** A new treaty term, share air codes: both sides' sites name each other's aircraft at once, with no radio watch and no Social. | [O] card C1 |
| CB2 | **Codes change every quadrum**, on a fixed schedule kept in the save. | [O] card C1 |
| CB3 | **Capture.** A downed aircraft's wreck, a raided town's radio room, or an interrogated pilot can give up a faction's current codebook (an item). Until its next change, a bluff using it always works, whatever the Social bar. | [O] card C2 |
| CB4 | **Noticed once used.** The first time a stolen code fools one of its sites, the faction learns within a day and changes codes early; after that a bluff with the old code always fails. | [O] card C3 |
| CB5 | **Yours captured: both.** When a codebook of yours is lost (a downed aircraft, a raided outpost), allies fall back to guard calls with you, and the enemy can pass your own batteries with it, until you issue new codes at a radio station (a colonist's work, no materials). | [O] card C4 |
| CB6 | **What outside notices:** allies (trust when codes are kept, and lost when yours leak), the faction robbed of its codes, raids that bluff with yours. | [A] |
| CB7 | **Risk:** moderate, as RD36 and EB5. | [A] |
| CB8 | **Built after** zones and enemies' bluffs, which it reads. | [A] |

## The bluff switch's own icon (designed only)

| Row | What | Labels |
| --- | --- | --- |
| IC1 | **Bluff when enemies call** borrows the systems switch's picture (RD36). Its own icon, a headset beside a mask, say, goes in the next art batch, picked by the owner as picture picks are, one card each. | [A] |

| IC2 | **Air defence zone** borrows the radar scope's drawn icon (Signals and Society 0.483.0). Its own, a ring round a home with a blip, goes in the same art batch. | [A] |

## The cards

Each card as put, the chosen option first; the owner's own words beside it where they added to it.

### Air defence zones

| # | Question | Chosen | The other options, as put |
| --- | --- | --- | --- |
| Z1 | Where should your colony's declared air defence zone reach? | **Other** [O]: "A mix of RADAR and territory reach? Because RADAR can easily outstrip territory." | Your radars' reach (recommended): wherever your radars see, growing with better radars and, once territories are built, covering your land · Fixed radius round homes · Territory only |
| Z1b | Checking that answer: which of these did you mean? | **Territory plus a band** (recommended): your territory plus a margin beyond its edge, and inside that only where your radars see; radar sight further out is watched, but nobody must call; until territories are built, the band runs round your homes and client towns | Whichever is larger: everything your radars see, plus all your territory · Only where both hold: only your territory, only where a radar sees it |
| Z2 | What must other factions' flights do inside your zone? | **Call in and file plans** (recommended) [O]: "We could perhaps make a strikingly visual UI for the display of all this too! That would be lovely ^,==,^ Make use of the UI Kit wherever you can, and where it would be appropriate." | Call in only · Flight plans only |
| Z3 | What happens to a flight that crosses your zone without calling in? | **Same rule as theirs** (recommended): RD35's rule turned round, unknown and threatening may be fired on, unknown and harmless is marked and logged, no dice | Mark and warn only: never fires at a non-hostile flight · Fire at every silent one: strict, high risk, off by default |
| Z4 | Do other factions notice your zone? | **Some resent it** (recommended): factions whose flights cross it lose a little goodwill each quadrum unless allied or your client; the neutral least fond of you may fly through without calling | Allies welcome it: allies who honour it earn trust · Nobody minds |

### Enemies bluffing you

| # | Question | Chosen | The other options, as put |
| --- | --- | --- | --- |
| E1 | Which enemy aircraft may call your station claiming to be someone else's flight? | **Air raids and scouts** (recommended); tribal and medieval factions never; the other session's attackers use the same call | Air raids only · Any hostile flight crossing your zone |
| E2 | What decides whether your colony believes the call? | **Your listener vs a bar** (recommended): Social against a bar, higher for a more advanced enemy and when the claimed faction has a plan due; always seen through once your radar named it; a subpersona never fooled but never names a liar [O]: the radar upgrades (moving-target filter, automatic plot extractor, optical tracker) "could all have an effect themselves, additionally" | Radar console decides: the console colonist's Intellectual sets how soon the picture shows it · Believed until in sight |
| E3 | What does a believed bluff do to your defences? | **Hold fire, warn late** (recommended): batteries hold, the raid is named only once close, so the warning comes later; moderate risk, its own setting on | Hold fire, warning stands · Full deception: a friend until it lands, high risk, setting off |
| E4 | What does seeing through the bluff give you? | **Warning and a grudge** (recommended): named at once, batteries may fire, the faction it pretended to be thinks less of the raider and trusts you a little more | Early warning only · You choose to tell: a letter asks whether to pass the word on |

### Codebooks

| # | Question | Chosen | The other options, as put |
| --- | --- | --- | --- |
| C1 | How should allies' identification codes work? | **Shared by treaty** (recommended): a treaty term; codes change every quadrum on a fixed schedule | Researched, given to every ally · Asked for by radio before each flight |
| C2 | Can a faction's codebook be captured? | **Wrecks, towns, prisoners** (recommended) | Prisoners only · No capture |
| C3 | When does a faction notice its codebook has been captured? | **Once it's used** (recommended): learns within a day and changes early | At the next scheduled change · When a flight using it is caught |
| C4 | What happens when an enemy captures one of yours? | **Both of these** (recommended): allies fall back to guard calls, and the enemy can pass your batteries, until you issue new codes | Allies stop trusting it only · The enemy can bluff with it only |

## Agent's defaults, for the owner to revise

The band (4 tiles); a zone declared at a guard-band station, per colony; the firing setting on; one missile per silent threatening flight
as it passes nearest; resentment of 2 goodwill a quadrum; the defiant neutral being the non-allied, non-hostile faction with the lowest
goodwill toward you; enemies' bars as RD36's, +4 for a flight plan due, -2 for each radar aid; "close" as four fifths of the way in; 10
goodwill between the claimed faction and the raider; the trust deed being Help.

**Linked from [the F-35B's signature and sensors](../aircraft/vehicle-f35b-signature-sensors.md)** (23 Dec 2026, design only): a jet returning silent, or damaged with no transponder, meets our own batteries under this record's existing settings; her load screen warns before the flight. No new setting.

**Linked from [signals intelligence](signals-intelligence.md)** (29 Dec 2026, design only): CB1 to CB8, the codebooks, are held by slice `si-s7` and keep their numbers and words here. CB4's "noticed once used" is made general there as spending a source (SI39): acting on what only one source could know can tell the other side they were heard.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (15 Dec 2026):** zones (AZ1 to AZ9) are built (Framework 0.696.0, Signals and Society 0.483.0; [as built](#as-built-air-defence-zones)),
and so are enemies' bluffs at your batteries (EB1 to EB8; Framework 0.697.0, Signals and Society 0.484.0; [as built](#as-built-enemies-bluff-your-batteries)).
Codebooks (CB1 to CB8) and the two borrowed icons (IC1, IC2) are designed only. The owner's sixteen answers by card are [below](#the-cards). Numbers stations have [a record of their own](signals-intelligence.md#numbers-stations-15-dec-2026).

## Hand-off: after air defence zones and enemies' bluffs (15 Dec 2026)

**The owner asked for this** (15 Dec 2026): "Create a handoff for another session to continue from here." The session "Friendly missile
attack on Osprey" (session name "air zones" on the claims board) did the following, all pushed to main:

- triaged the owner's friendly missile;
- built IFF guard calls (RD35) and the guard bluff (RD36);
- wrote the records for zones, enemies' bluffs and codebooks, and for numbers stations;
- built **air defence zones** (AZ1 to AZ9) and **enemies bluff your batteries** (EB1 to EB8).

**Status (15 Dec 2026):** these are built:

| Piece | Versions | Commit |
| --- | --- | --- |
| Air defence zones | Framework 0.696.0, Signals and Society 0.483.0 | `aeea7c6a4` |
| Enemies bluff your batteries | Framework 0.697.0, Signals and Society 0.484.0 | `b9f8933f7` |

**Nothing below has the owner's go yet.** Codebooks (CB1 to CB8), numbers stations (NS1 to NS10) and the two icons (IC1, IC2) are designed
only. **Ask the owner which to take next before building any of it.** Before you start, check that no other session is at it already:

- `python -m phobos_modkit claims list` (from `external/phobos-modkit/python`);
- `git log --oneline -20`;
- the records' status lines.

### Read first

1. **The record**, [air-zones-and-identification.md](air-zones-and-identification.md). Read its gotchas, the rows AZ, EB, CB and IC,
   **its two "As built" sections** (what the build changed from the design), and the owner's sixteen answers by card.
2. **The numbers stations record**, [numbers-stations.md](signals-intelligence.md#numbers-stations-15-dec-2026): NS1 to NS10, with the owner's answers N1 to N3.
3. **The radio's rules**, [`src/PhobosRadio/AGENTS.md`](../../../src/PhobosRadio/AGENTS.md). Performance comes first: every design states
   its cost before it is built.
4. **Guard calls and the bluff**, rows RD35 and RD36 in [radar-and-air-defence.md](radar-and-air-defence.md). Zones and enemies' bluffs
   turn RD35's rule round, and codebooks build on both.
5. **The changelog rule as it now stands** (kit 1.258, the shared `rules/changelogs.md`). Items are read in the in-game News, so no
   record codes, owner's cards or file paths go in an item; they belong only in a version's opening paragraph. Another session reworded
   the existing items on 15 Dec 2026, in `d86c2f60d`.

### What is built, and where

| What | Where |
| --- | --- |
| Zone rule (game-free): Inside, Entry, Judge, Fires (through `IffRule.Fires`), Resents, Defiant | `src/PhobosRadio/Rules/AirZoneRule.cs`, tests `tests/PhobosRadio.Physics.Tests/Rules/AirZoneRuleTests.cs` |
| Zone state, judgement, firing, the quadrum's turn, plans, the globe picture | `src/PhobosRadio/Services/AirZones.cs` (`WorldComponent_PhobosAirZones`, `AirZones`, `AirZonePicture`) |
| A flight plotted, judged by the zone | `RadarTracks.Look` calls `AirZones.Saw` (`Services/LivingSky/RadarTracks.cs`) |
| One missile at a flight | `MapComponent_PhobosAirDefence.FireAtFlight` (`Services/AirDefence.cs`) |
| Flight plans | `AirZones.TakesPlans` from `SkyDanger_OwnBatteries.Along` (`Services/EnemyRadars.cs`); plans filed hourly from the dispatches on their way (`AirZones.FilePlans`) |
| The window | `src/PhobosRadio/UI/Window_PhobosAirZone.cs`, opened by the station's button in `CompRadio.CompGetGizmosExtra` |
| The see-through bar | `IffRule.SeeThroughBar` and `IffRule.SeesThrough` (`src/PhobosFramework.World/Rules/IffRule.cs`), tests `EnemyClaimRuleTests.cs` |
| Whom a bluff claims (shared with RD36) | `src/PhobosFramework.World/WorldMap/BluffClaims.cs` |
| An enemy's claim: Weigh, Logged, Caught, FliesNear, Aids | `src/PhobosRadio/Services/EnemyClaims.cs` |
| The held raid's claim | `RadarWarning.Claimed`; three new saved fields on `PhobosInboundRaid` (`claim`, `claimWeighed`, `claimBelieved`, plus `claimed`) |
| A scout's claim into a zone | `AirZones.Saw`, for an enemy flight with `lookAt >= 0` |
| Texts | `mods/PhobosRadioFramework/Common/Languages/English/Keyed/PhobosRadio_AirZones.xml` |
| Dev action | **Air defence zone: the season turns now (test)** |
| Settings | **Air defence zones fire at silent flights** and **Enemies may bluff your air defence**, both on, both in `config/setup-coverage.json` with reasons |
| Test rows | 2544 to 2549 (zones), 2550 to 2554 (bluffs), with keys in `config/test-evidence.json`. They are waiting for the owner's verdicts |

### Loose ends you could offer the owner

- **A recording of the zones' cost** (the radio's rule: measured, never assumed). Ask the owner first, and ask them to save, with a zone
  declared and the living sky busy. The record says "not yet measured".
- **The window's own icon (IC2) and the bluff switch's own icon (IC1).** Both go in the next art batch, one picture-pick card each. Read
  `assets/AGENTS.md` first.
- **Drop raids do not bluff**, only air raids. That is the literal reading of card E1. Ask the owner whether drop carriers should call too.
- **Neutral warplanes follow RD35's rule strictly** (AZ5 as built): an armed flight looks hostile only when it is an enemy's. If the owner
  wants a neutral's silent patrol fired on, change it in `AirZoneRule`, not in `IffRule`.
- **EnemyClaims works only for home maps.** Its signature was sent to the session "NPC faction vehicle attack research", which designs
  `docs/development/world/faction-attacks.md`. An attack on a caravan or an outpost with no map would need an overload taking a tile and the
  nearest guard station in reach. That is theirs to add if their design wants it.

### If the owner says go

- **Codebooks (CB1 to CB8)** read both pieces built here.
  - Share air codes is a new treaty term (the diplomacy service, `src/PhobosRadio/Services/Diplomacy/`).
  - Codes change every quadrum on a saved schedule.
  - A captured codebook is an item: a bluff using it always works until the codes change. The owning faction notices within a day of
    its first use, and changes its codes early.
  - When one of yours is lost, allies fall back to guard calls, and the enemy can pass your batteries with it. That is
    `EnemyClaims.Weigh`'s first input to extend.
  - Moderate risk: give it a setting, on by default.
- **Numbers stations (NS1 to NS10)** are an HF feature. Read the radio's HF record first. They share capture with codebooks (NS10), so
  building codebooks first makes NS5 cheaper.

### Working notes from this session

- **The Bash hook refuses `python -`.** Write a scratch script to the scratchpad and run `python file.py </dev/null`.
- **A new world part is found through `KeptWorldPart<T>.Get`**, never `Find.World.GetComponent`: the code guard refuses the second.
- **A new setting needs four things in the same commit**, or the gate fails:
  - a line in `config/setup-coverage.json`, or a setup-wizard question;
  - a row in the mod README's settings table, worded as the window words it, with three columns;
  - `python scripts/doc-tables.py --write`;
  - `python scripts/mod-settings.py changes --since REV`, so you can tell the owner.
- **An index line has at most 160 characters.**
- **Versions use the catalogue's keys**: `PhobosFramework.version` and `PhobosRadioFramework.version`.
- **Other sessions work in this tree.** Commit explicit paths, leave their files out, and say so if the commit guard re-runs its checks on
  what is staged.

**Added 29 Dec 2026:** the codebooks (CB1 to CB8) and the numbers stations (NS1 to NS10) are on a design list now,
`config/designs/si.json` (slices `si-s3`, `si-s7`, `si-s11` and `si-s16`), from [signals intelligence](signals-intelligence.md). Plan them
from that list; the rows keep their numbers and words in their own records.
