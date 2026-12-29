# A nuclear burst's pulse and sky, against radios, towns, mail and data (7 Dec 2026)

**Status (30 Dec 2026):** mostly built. **Built:** the pulse on radios and towns, the dark sky after a burst, mail and data held
up, and the world map's part (PU1 to PU3, PU5, PU7 to PU9, PU12, PU13, PU15 to PU18, PU20). **Not built:** hardened equipment
(PU4), PU6, and bursts high above the ground (PU10, PU11, PU14, PU19). **Waits on:** pictures for PU4; the owner's word for the
rest.

The owner, 7 Dec 2026 [O]: **"One thing I'd like to implement with regard to the nuclear, radio, and possibly radiation code is EMP
and interference realism."** Then: **"I'm more interested in outcomes that disable things temporarily, not destroy what the player
has earned over time, irrecoverably."** And: **"things should bounce off our living world simulation too, plus our mail and data as
well!"**

Markers: [O] the owner's words or choice; [A] the agent's default, for the owner to revise; [P] a primary source; [S] a secondary
source; [I] our inference; [code] read in code or Defs, never run; [not read] said plainly; [authored] a gameplay figure of ours.

## Read this first

- **Nothing a pulse or a blackout does is permanent** [O]. Every row below knocks something off the air for minutes, hours or days,
  and every one comes back by itself or with a short job. No row destroys a building, a part, a satellite or a town's radio for good.
- **A ground burst's radio effects are small and short; the big ones come from big yields and high bursts** [P]. The "every
  electronic thing for hundreds of kilometres dies" picture is a high-altitude burst's, and even there what most kit suffers is upset,
  not ruin [I]. RimWorld's nukes go off at or near the ground. So the honest outcome scales hard with yield and height: a Mini-Nuke
  barely touches the sky; Dubs Rimatomics' high yield and IRBM's strategic warheads do.
- **Coupling decides who gets hit** [P]: the pulse gets in through long conductors (antennas, feed lines, power lines). A big
  antenna on a long coax run is the most exposed thing in a colony; a hand-held in a pocket, or a spare in a metal box, the least.
- **IRBM already deals the game's EMP with three of its tactical warheads** [code]: the Tactical Molecular Fission Warhead (EMP 180
  over 35.9 cells), the Tactical Suppression Warhead (240 over 20.9) and the Tactical Mini-Nuke Warhead (120 over 31.9), as a second
  explosion (`WorldObjectCompProperties_TacticalPayload`, `MissileWarhead.xml`). Its **Strategic Solar Flare Warhead** is a
  high-altitude pulse in all but name: EMP 1,200, twenty times over 5 world tiles, plus the game's solar flare for a day, which the
  radio's own flare already turns into an HF blackout on the sunlit side (`RadioFlare`). **Dubs Rimatomics' strike deals no EMP**
  [code]. A row must never stack a second trip on top of the game's EMP from the same burst (PU7).
- **Performance first** (the radio's rule): every row below runs once per burst, or adds a cheap test where a test already runs while
  a blackout lasts. Nothing runs every tick for a whole map. Each row states its cost.

## What the sources say

### The pulse

- **A ground burst's strong field is local**: within "a radius around ground zero of about 2 to 5 miles, depending on the explosion
  yield" (Glasstone and Dolan 1977, §11.12) [P]. A RimWorld map is far smaller than 3 to 8 km, so a burst on the map puts the whole
  map inside it; but most of that field falls where the blast already wrecks things [I].
- **A high-altitude burst's field covers a continent** and is the one standards are written for: IEC 61000-2-9 gives its fast part
  (E1) a peak of about 50 kV/m and a 2.5 ns rise (as summarised in the standard's preview and in patents citing it) [S]. MIL-STD-464 is
  identical to it on this point (University of New Mexico note SSN 573) [S].
- **Upset and damage start low on cables**: about 1 to 2 kV on a conductor (Radasky, summarising the EMP Commission's work, IEEE
  presentation, 2011) [S]. The figure is volts on a cable, not a field strength.
- **Vehicles switched off shrug it off; running ones may stall, and most restart** (the EMP Commission, 2008, already in
  [nuclear-strike-effects.md](nuclear-strike-effects.md#the-pulse)) [P].
- **Upset outnumbers damage** [I, unverified]: the EMP Commission's test section (DTIC ADA484672, from p. 37) holds the computer and
  network figures; this record has [not read] them. **Re-read before quoting any threshold.**

### The sky (Glasstone and Dolan 1977, chapter 10 [P]; read from a web copy, §10.01 to §10.108 verbatim, the rest [not read])

- **Near-surface bursts**: "the ionization is both localized and short-lived" (§10.24). The fireball is "opaque to radio and radar
  signals for many seconds" (§10.23) and stays dense "for times up to 3 and 4 minutes" (§10.34); the region round it absorbs
  "appreciably for tens of seconds", "negligible for most radiofrequency systems" (§10.36).
- **Large yields whose debris rises above 15 miles** cause "significant attenuation of HF signals ... within several hundred miles of
  the burst point" (§10.104); otherwise effects "will generally be small, except for propagation paths close to the burst point".
- **High bursts**: HF blackout "lasting from a few seconds to several hours" (§10.102); a megaton at 200 miles by day "would be expected
  to disrupt HF systems out to a distance of about 1,500 miles", recovering in "a few hundred to a few thousand seconds" (§10.103);
  large weapons can black out "for many hours over regions thousands of miles in diameter" (§10.104). Near the burst, or its magnetic
  conjugate, MF sky wave "may be blacked out for hours" (§10.99).
- **Lower frequencies suffer longer**: absorption "is related inversely to the square of the wave frequency" (§10.78), and "the period
  during which the system is degraded is greater for lower than for higher frequencies" (§10.102). So 80 m comes back long after 20 m.
- **The other hemisphere too**: beta particles from high debris "spiral along the earth's magnetic field line[s]. Upon reaching the
  conjugate region, the beta particles will cause ionization similar to that produced near the burst point" (§10.27, §10.47).
- **VHF, UHF and satellite links** "can also be affected, but usually only over localized regions and for periods of seconds to
  minutes"; ground-to-ground line of sight "will not, in general, experience signal degradation" (§10.75).
- **How much varies**: absorption and blackout length differ by about a factor of two with natural conditions (NBS, Jordano, 1979) [S].

### Satellites

- **Starfish Prime (1962, 400 km up) pumped a radiation belt that killed seven satellites within months**, mostly through their solar
  cells, with doses about 100 times what Telstar was designed for (NASA NTRS 20150018896) [P]. Among them Ariel 1, TRAAC, Transit 4B,
  Injun I and Telstar 1 (Wikipedia's list of artificial radiation belts) [S]. The belt lasted years. **This record does not take that
  loss**: the owner wants nothing permanent (PU14).

## What we already have [code]

| Piece | Where | What a pulse row would use |
| --- | --- | --- |
| Every nuclear burst on a map goes through one call | `RadiationBursts.Burst` (Framework); IRBM, Rimatomics, Legion and the rest | The hook for PU1, PU8 and PU12, with the burst's yield and place |
| The vehicle pulse (NK4) | `VehicleEmp`, `LargeBlasts` | Vehicles already stall by their hardening; PU5 adds their radios |
| The radio's own flare | `RadioFlare.BlackedOut(midpoint)`, read by `HfService` (line 171), `HfBoard`, `HfForecast`, `OverHorizon` | PU8: a second, local blackout beside the flare's sunlit side |
| Coax as cells | `Building_PhobosCoax`, `CompFeedlinePort` | PU1's coupling: the length of a station's feed line is known |
| Towns' radios that go silent until mended | `TownDown` (part, from, until, known), `TownHappenings` (a gift, talking them through, own hands; "nothing is lost for good", LR5) | PU12: a pulse is one more way a town's radio goes down |
| Mail that notes where it went | `MailRoutes` postmarks; satellite mail "lost and sent again" | PU15: held mail notes why it waited |
| HF mail and data by the hour | `HfMail`'s `HfHour` (speed each way, SNR, band) | PU16: absorption lowers the speed before it shuts |
| Satellites that fall silent | `WorldObject_PhobosSatellite.Silent`, `SpaceLife` (the satellite kit's since Radio 0.390.0) | PU14: a safe mode for days |
| Relays on the world map | `DataRelays`, relay masts and posts | PU17 |

**A gap worth knowing**: `HfService` ignores the flare when it looks ahead (`aheadTicks == 0 &&`), because a flare cannot be foretold.
A burst's blackout fades on a known curve, so PU18 can let forecasts and mail plans see it ahead.

## The rows

Each row: what it reads and changes; the four questions (lets, stops, changes, who notices); kind and cost; risk and the agent's lean.

### On the map

| # | Row | Reads → changes | Lets · Stops · Changes · Who notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| PU1 | **Knocked off the air** | A burst on the map → each radio, repeater, radar, jammer and data modem is tripped off the air for a while, by distance, coupling (antenna height, feed-line cells, a power-line connection) and hardening [authored odds and hours] | **Lets** a strike be felt by the station. **Stops** calls, data and mail from that kit until it is back. **Changes** where and how a colony mounts its antennas. **Noticed by** whoever was on the air | C#, Radio. Once per burst: one pass over the map's radio comps (tens of things) | Small. Never a breakdown. **Take**; how it comes back is card 1 |
| PU2 | **Back on the air** | A tripped station → back by itself after some hours, or at once when a colonist does a short "reset the set" job [authored] | **Lets** a player recover fast by acting. **Stops** nothing earned being lost. **Changes** priorities after a strike | C#, a job and a timer per tripped thing | Card 1: the lean is both (a job, or by itself after a day) |
| PU3 | **Pull the plug** | A "disconnect the antenna" switch on every station, and one for the whole colony → a disconnected station is off the air but cannot be tripped | **Lets** a warned colony protect itself (PU19). **Stops** nothing. **Changes** a strike from luck into a drill. **Noticed by** nobody | C#, a gizmo; no tick | Small. **Take**: the real-world answer, and free |
| PU4 | **Hardened kit** | Upgrades, never consumables: a surge arrester on the feed line, a shielded cabinet for spare hand-helds, military and valve sets rated hard → lower odds in PU1 | **Lets** research and money buy resilience. **Stops** the pulse ruling a colony that planned. **Changes** what an upgrade tree offers | XML and C#, a rating read in PU1 | Art for an arrester and a cabinet. **Take**, after PU1. An arrester is honest for the slower E2 and E3 and only partly for E1's 2.5 ns rise [I] |
| PU5 | **A running vehicle's radio** | NK4 already stalls running vehicles; their radios trip too, by the same rule as PU1; parked, they are spared | **Lets** the real test result (engines off, nothing happens) carry to radios. **Changes** nothing else | C#, one line in the vehicle pulse | Tiny. **Take** |
| PU6 | **The fireball's shadow** | VHF and UHF links whose line passes over ground zero are cut for a minute or two (§10.23, §10.34) | **Lets** the minute after a flash be eerily quiet. **Changes** little | C#, one segment-against-point test per link worked out during those minutes | Honest but small. **Lean: skip**, unless nearly free when PU8 is built |
| PU7 | **One knock per burst** | The game's EMP damage on a radio thing (IRBM's Fission, Suppression and Mini-Nuke) → counts as PU1's trip, never a second one | **Stops** a double hit. **Changes** nothing for players but fairness | C#, a postfix where a radio thing takes EMP damage | Must come with PU1. **Take** |

### The sky

| # | Row | Reads → changes | Lets · Stops · Changes · Who notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| PU8 | **The burst's own blackout** | A burst large enough (yield above a threshold, or high) → a disc on the world where HF sky paths take added loss, falling with frequency squared (§10.78) and fading over hours; radius from a few tiles for Rimatomics' high yield to tens of tiles for a strategic one [authored, after §10.103 and §10.104] | **Lets** the world's radio go quiet after a big strike, lower bands longest. **Stops** HF calls, mail and data across it for a while. **Changes** which band to try first after a strike. **Noticed by** every station whose path crosses it | C#, Radio. One distance test per sky path weighed, only while a blackout lasts, beside the flare's; kept per tick as the flare is | Small. **Take**; card 2 says whether it is a loss in dB or a plain yes/no |
| PU9 | **Fallout's long tail** | A weaker loss over the burst's fallout plume for a day or two, from beta ionisation (§10.46 to §10.58) | **Changes** little beyond PU8 | Folded into PU8's fading [A] | **Lean: fold into PU8**; not its own row in code |
| PU10 | **The other side of the world** | A high burst also blacks out the magnetic conjugate point, at the mirrored latitude (§10.27, §10.47) [I: RimWorld has no magnetic field; mirroring the latitude is our simplification] | **Lets** a strategic strike be felt by a station on the far side of the planet, as Teak and Orange were. **Changes** HF for someone who never saw the flash | C#, a second disc in PU8 | Small. **Take with PU11**: a lovely touch for high bursts only |
| PU11 | **IRBM's Solar Flare warhead, made honest** | Its own EMP 1,200 over 5 tiles plus a day of the game's flare → treated as the high burst it describes: PU1 at every home within its tiles, PU8 with PU10, PU12 for towns, PU14 for satellites; its stations kept working through the flare, as the radio's flare already does | **Lets** the warhead be a true high-altitude pulse. **Changes** a day of global flare into a regional event with real edges | C#, Radio.Irbm tie-in, once per strike | Needs a hook on IRBM's strategic payload [not read]. **Take** after PU8 |

### The living world

| # | Row | Reads → changes | Lets · Stops · Changes · Who notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| PU12 | **Towns go quiet** | A burst on or near a town's tile (a map strike, or a strike landing on the world) → parts of its radio go down as `TownDown`, for days by distance [authored]; mended by time, a gift, talking them through, or your own hands, as now (LR3, LR4) | **Lets** the region feel the strike: towns near it fall silent, then come back one by one. **Stops** calls and mail to them for a while. **Changes** who you can reach. **Noticed by** you, and their neighbours | C#, Radio. Once per burst, one pass over towns within a few tiles | Card 4: how LR5's "spared" towns are treated. **Take** |
| PU13 | **Towns tell of it** | Towns in reach that heard or saw it → a line in their past ("the night the sky lit up to the north"), news letters, and, for friends, a request for help mending their radios | **Lets** the strike become part of the region's story. **Changes** the mail you get after it | XML for the words (writers', held for the owner), C# for the hook into `TownPast` and news | Small. **Take** with PU12. In-world words only |
| PU14 | **Satellites in safe mode** | A high burst (PU11) → satellites passing within its reach go silent for some days [authored], then come back by themselves; nothing lost | **Lets** orbit radio feel a high strike. **Stops** satellite calls and mail through them for a while. **Changes** nothing for good | C#, a timer on each satellite; no tick | Card 5: the lean is safe mode only, no radiation-belt deaths (the owner's word above) |

### Mail and data

| # | Row | Reads → changes | Lets · Stops · Changes · Who notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| PU15 | **Mail waits, never lost** | Mail or data whose next leg crosses a blackout (PU8) or a tripped relay (PU1, PU17) → held at the last place it reached, and sent on when the way clears; its postmark says why ("held at (place): the sky was out") | **Lets** players see why a letter was late. **Stops** nothing being lost. **Changes** delivery times after a strike | C#, Radio. A test when a leg is about to start, which already happens | Small. **Take**, in the first slice |
| PU16 | **Data slows before it stops** | With PU8 as added loss, an HF data link's speed falls as absorption grows (`HfHour`'s SNR), and only shuts at the bottom | **Lets** a link limp through the edge of a blackout. **Changes** a yes/no into a slope, as real absorption is | Falls out of PU8 if card 2 picks the loss in dB | Free with PU8. **Take** |
| PU17 | **Relays on the map are knocked out** | Relay masts, relay posts and data relays within a burst's reach → tripped for hours to days; back by themselves, or at once when a caravan on their tile resets them | **Lets** a strike cut a relay chain for a while. **Stops** nothing for good (`RelayMastLosses` stays separate). **Changes** routes after a strike | C#, once per burst over relays within a few tiles | Small. **Take** with PU12 |
| PU18 | **The board and forecast see it** | The HF board names the blackout and when each band should be back; forecasts and mail plans see its fading ahead, unlike a flare's | **Lets** a player plan. **Changes** what the HF board shows | C#, reads PU8 | Small. **Take** with PU8 |

### Warning and play

| # | Row | Reads → changes | Lets · Stops · Changes · Who notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| PU19 | **Inbound: pull the plugs** | Our radars already see IRBM missiles (Radio.Irbm) → the alert offers "Disconnect every antenna" (PU3) and, after the strike, "Reconnect" | **Lets** a radar earn its keep. **Changes** a missile alert into a drill | C#, a button on an alert we already send | Tiny. **Take** after PU3 |
| PU20 | **What players read** | A letter after a strike that tripped kit: what is off the air, why (in plain, in-world words), and how it comes back | **Lets** players understand without the guide | XML words, C# list | **Take** with PU1 |

**A proposed row, not yet numbered or chosen** (added 27 Dec 2026 from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md), SV35) [A]:
**implants and stored minds.** The rows above cover radios, towns, relays and vehicles; none covers electronics worn in the body or a
machine that stores people. Proposal: they **trip as a radio does and are never destroyed** (the owner's rule above). A person with such an
implant is stunned, as the game's own EMP already stuns them; a machine that stores minds trips off until reset, and what it holds is
kept. A shielded room (PU4, not built) does not trip. It would be a tie-in through `IRadioPulseTaker`, built only with that record's go.

## Questions for the owner (on the Decisions page)

1. **How tripped kit comes back** (`pulse-recovery`): a colonist's short reset job, or by itself after a day (the lean); by itself only;
   or a repair job that uses no parts.
2. **The blackout as loss or as a switch** (`pulse-blackout-form`): added loss in dB, falling with frequency squared, so data slows
   before it stops (the lean); or shut or open, as the flare is.
3. **How strong a tactical burst is** (`pulse-tactical-strength`): honest, so a Mini-Nuke trips kit on its map but barely touches the
   sky (the lean); or stronger than real, so every nuke is felt on HF.
4. **Towns LR5 spares** (`pulse-spared-towns`): a pulse silences them too, but for days at most (the lean); or LR5 spares them from
   this as from everything.
5. **Satellites** (`pulse-satellites`): safe mode for days only (the lean); or safe mode, with a harsh setting (off by default) where a
   high burst can kill one, as Starfish Prime did.
6. **The first slice** (`pulse-first-slice`): the sky first, PU8, PU15, PU16 and PU18 (the lean: cheapest, most honest, and it reaches
   mail and data at once); or the map first, PU1 to PU3, PU5, PU7 and PU20; or the world first, PU12, PU13 and PU17.

## The owner's answers (7 Dec 2026)

Each card as put, the chosen option first and marked [O]. No notes were added.

| # | Card | Chosen [O] | Not chosen |
| --- | --- | --- | --- |
| 1 | How tripped kit comes back | **A reset job, or by itself after a day** (the agent's lean) | By itself only. A repair job with no parts |
| 2 | The blackout's form | **A loss that grows and fades**: added loss in dB, worst on low bands, so data slows before it stops (the agent's lean) | On or off, like the flare |
| 3 | A small tactical burst | **Honest**: it trips kit on its own map but barely touches the sky (the agent's lean) | Stronger than real |
| 4 | Towns LR5 spares | **Silenced too, for a few days at most** (the agent's lean) | Spared, as from everything |
| 5 | Satellites | **Safe mode, with a harsh setting** (off by default) where a high burst can kill a satellite, as Starfish Prime did | Safe mode for days only (the agent's lean) |
| 6 | The first slice | **The sky first**: PU8, PU15, PU16, PU18 (the agent's lean) | The map first. The world first |

What follows from them [A]: PU14 gains one setting, off by default, for a satellite's death; it is the only setting this record adds.
Every other row stays temporary, as the owner first asked.

## Slice 1 as built (7 Dec 2026)

What differs from the rows above, and what was chosen in building:

- **Where a burst is told**: D'thorga Framework's `PhobosSkyBlackout` (a `DefModExtension` on the weapon's Def: `radiusKm`,
  `peakDbAt10MHz`, `fadeHours`, `referenceYield`) and its event `SkyBlackouts.Happened`. Two places tell it: Dubs Rimatomics' strike
  (scaled by its yield) and IRBM's strategic white screen (`WhiteScreenPatch`, before the blast settings, at the missile's destination
  tile, with a map there or not). The radio listens; Framework keeps nothing.
- **Which weapons darken the sky** [authored, after §10.24 and §10.104; the owner's card 3, honest]:

  | Weapon | Over the burst, at 10 MHz | Reach | Fades by an e-fold every | 20 m back after | 80 m back after |
  | --- | --- | --- | --- | --- | --- |
  | IRBM's extinction-class warhead | 30 dB | 800 km | 3 hours | about 5 hours | about 13 hours |
  | Dubs Rimatomics, high yield (250) | 12 dB | 400 km | 2 hours | about an hour and a half | about 7 hours |
  | Dubs Rimatomics, low yield (55) | under 1 dB, so nothing | | | | |
  | Every other nuclear weapon | none | | | | |

  "Back" is under 3 dB of added loss (`NuclearSky.DarkDb`, about half an S-unit [authored]) straight over the burst; further out it is
  sooner. A yield scales the loss by its ratio squared and the reach by its cube root [authored].
- **The model** (`SkyAbsorptionRule`, game-free, with tests): peak × (10/f)² × (1 − (d/R)²) × e^(−t/τ). Several blackouts add.
- **PU8 and PU16**: every HF sky path takes the loss in `HfService.OpenLossDb`, so the link budget decides as it always does: a call,
  mail and data weaken (data slows) before they fail. Looked at ahead too, unlike a flare, as the fading is known.
- **PU15, in a smaller form**: mail plans already look ahead through the same loss, so mail waits at the last place that holds it and
  goes on as the sky clears. **Its line in the mail window says why** ("the sky toward X is still dark after a nuclear blast"), in place
  of a postmark: the postmark keeps places only, and this needed nothing saved.
- **PU18**: the HF bands tab gains a note with when this station's lowest and highest bands come back; the rose on the world map
  takes the loss too.
- **A letter** when one begins, while the colony has an HF station, naming the place and the reach.
- **Since Radio 0.300.0** the over-the-horizon radar's own sky look takes the loss too, twice (out and back), as its sky loss is
  counted. PU9's fallout tail is
  folded into the fade, as planned.
- **Saved**: each darkened sky, in the radio's `GameComponent_PhobosNuclearSky`; dropped once even 1.8 MHz is under 0.5 dB. Safe to add
  mid-game; removing the Radio Framework leaves an unused entry the game drops.
- **Cost as built**: with no blackout, one count read per sky path weighed; with one, a spherical distance per path per blackout, and
  once a game hour a pass over the list. **Owed**: a `perf.py` recording around a strike on the owner's colony (ask first).
- **For testing**: the dev menu's "Nuclear sky blackout over this home" (Phobos Radio) tells the same event with the extinction-class
  figures, striking nothing.

## The map and the world as built (7 Dec 2026)

The owner, 7 Dec 2026: **"Okay, let's implement Slices #1 and #2"**, meaning the first two rows of the agent's table of remaining slices
(the world, then the map), built together as one change. What differs from the rows above, and what was chosen in building:

- **Where a burst is told**: every nuclear burst on a map already passes through Framework's `RadiationBursts.Burst`, which now tells
  `NuclearBursts.Happened` first, **whatever the radiation setting**. Antimatter bursts tell nothing. The sky event of slice 1
  (`SkyBlackouts`) carries the region: towns and relays. The radio keeps everything (`RadioPulse`); Framework keeps nothing.
- **PU1, who is hit** [authored]: each of the colony's radio buildings (radio, amplifier, radar, jammer), its colonists' hand-helds and
  its running vehicles with a radio, once per burst, by odds that fall from the burst to the map's far side:

  | Exposure | Odds at the burst | At the map's far side | Off the air for, with nobody to reset it |
  | --- | --- | --- | --- |
  | A station, amplifier, radar or jammer (long antenna, feed line, mains) | 95% | 50% | a day |
  | A running vehicle's radio (PU5) | 57% | 30% | a day |
  | A hand-held, worn or carried (short whip, battery) | 14% | 8% | an hour: its carrier switches it on again |

  The whole map counts: a burst's pulse reaches far beyond a map's few hundred metres [P, §§ on the pulse above]. The odds are
  authored, after the coupling the sources describe; antenna height and feed length are not weighed yet [A: simpler].
- **Off the air** is one test, at the top of `RadioFlare.PowerOf` (every radio, station and amplifier asks it), and in the radar's,
  the jammer's, the hand-helds' and a vehicle's own checks; the network then works without it. Nothing is broken and no part loses
  health.
- **PU2**: "Reset sets the pulse tripped", radio watch work, first in its list: a quarter of an hour at the set; or by itself after a
  day (the owner's card 1). **One pair of hands** (one front panel; `docs/development/archive/many-hands.md`).
- **PU3**: every station has **Unplug antennas** (a toggle) and **Unplug every antenna** / **Plug every antenna back in** (every
  station on the map). An unplugged station is off the air and cannot be tripped; the letter counts it as spared. The buttons borrow
  our coax pictures until their own are drawn in a local night run (`assets/phobos-radio/requests/pulse-buttons-icons.json`).
- **PU5**: running is judged as the vehicle's own pulse judges it (NK4). A tripped vehicle's local radio and HF set are off.
- **PU7**: the game's EMP on the colony's radio building, vehicle or colonist (IRBM's tactical warheads, an EMP grenade) trips it the
  same way, once, through a postfix on the game's stun damage worker. **This reaches every EMP, not only a nuclear one** [A]: an EMP
  grenade at a station now takes it off the air too.
- **PU12** [authored]: towns within a quarter of a large burst's darkened sky (100 km for Rimatomics' high yield, 200 km for the
  extinction-class warhead) lose every radio they send on for one to four days by distance; a town struck on its own map, four.
  A town LR5 spares (research or mail under way) is silenced too, **three days at most** (the owner's card 4); one the colony works
  with, a week at most, as before. Mended as any other silence: time, a gift, talking them through, own hands.
  `TownHappenings.Pulse`, remembered as "silenced by a nuclear flash".
- **PU13**: towns further off but within the darkened sky remember seeing the flash (once a year each); towns that have the colony's
  mail write of either. No new request for help: the existing ways to mend a town already answer it.
- **PU17**: the colony's relay masts and relay posts within the same quarter are knocked out for a day; a caravan there has **Reset
  the relay**. A relay out passes nothing on (`RelayNodes.CanRelay`). Satellites wait for the high bursts' slice (PU14).
- **PU20**: one letter per burst on a home map, listing the sets off the air, why, and how they come back.
- **Aircraft in flight** (Radio 0.366.0, 10 Dec 2026; [autonomous aircraft](../aircraft/autonomous-aircraft.md), UA33): the colony's aircraft over a
  struck map's tile, or within the quarter of a large burst's darkened sky where towns and relays are knocked out, are tripped as a
  running vehicle (PU5's odds, falling from the burst to the edge of that reach) [A]. A tripped vehicle's voice radios, radar picture and
  direction finding are off wherever it is, not only on a map. Nobody can reset a set aloft: back by itself within a day, or within the
  hour when someone aboard can work a radio [A]. One message names the aircraft hit. A dual-band-only vehicle now counts as carrying a
  radio for PU5 and PU7.
- **Not chosen**: a second trip from a later burst while one is out (one knock until it is back); enemies' radios (only the colony's
  are weighed, so a strike never decides a raid's odds through our code).
- **For testing**: the dev menu's **Nuclear pulse here (radios only)** tells the map's event at the clicked cell, striking nothing and
  dosing nobody. **Nuclear sky blackout over this home** now also knocks out towns and relays within 200 km.
- **Saved**: tripped things and relays with when each is back, and unplugged stations, in the radio's
  `GameComponent_PhobosRadioPulse`; towns in their own `TownDown`. Safe to add mid-game.
- **Cost as built**: per burst, one pass over the colony's buildings and colonists on that map, and over the world's towns and relays.
  While anything is out, a dictionary look per power question about a radio, and four times an hour a pass over what is out; with
  nothing out, a count read. **Owed**: a `perf.py` recording around a strike on the owner's colony (ask first).

## An order of slices [A]

1. **The sky**: PU8 (with PU9 folded in), PU15, PU16, PU18.
2. **The map**: PU1, PU2, PU3, PU5, PU7, PU20; then PU4 with its art.
3. **The world**: PU12, PU13, PU17.
4. **High bursts**: PU11, PU10, PU14; then PU19.
5. PU6 only if it proves nearly free.

## Settings

- **One new setting, off by default** (card 5, the owner's choice): a high burst may kill a satellite (PU14). Everything else sits under
  Framework's existing "Radiation from nuclear blasts" for the map, and the radio's own rules Def for its figures.

## Cost

- **Per burst**: one pass over the map's radio things (PU1), the towns and relays within a few tiles (PU12, PU17), and the satellites
  (PU14). Bursts are rare; none of this repeats.
- **While a blackout lasts**: one distance test per HF sky path weighed (PU8), cached per tick as the flare is. Nothing when none is on.
- **Mail**: one test when a leg starts (PU15).
- **Owed before building**: a `python scripts/perf.py` recording around a strike on the owner's colony (ask first).

## Sources

- **Samuel Glasstone and Philip J. Dolan (eds.), *The Effects of Nuclear Weapons*, 3rd ed., US DoD and ERDA, 1977**, chapters 10 and
  11 [P]: [the DTRA's copy](https://www.dtra.mil/Portals/125/Documents/NTPR/newDocs/NTREReport/Glasstone%201977%20-%20The%20Effects%20of%20Nuclear%20Weapons.pdf);
  chapter 10 read from [a web transcription](https://bkardell.com/effects-of-nuclear-math/html/chapter10.html) (hosting only),
  §10.01 to §10.108. Check §10.109 onward against the DTRA copy before quoting it.
- **Defense Nuclear Agency, *Capabilities of Nuclear Weapons*, DNA-EM-1, radio frequency degradation chapter, revised 1978** [P], for
  D-region absorption and its spread: [archive.org](https://archive.org/download/DnaEm1CapabilitiesOfNuclearWeapons/ADA955401%20Capabilities%20of%20nuclear%20weapons%20DNA-EM-1%20revised%201978%20Radio%20Frequency%20Degradation%20Relevant%20to%20Radio%20and%20Radar.pdf).
- **The EMP Commission, *Critical National Infrastructures*, 2008** [P]: [DTIC ADA484672](https://apps.dtic.mil/sti/pdfs/ADA484672.pdf).
  Its vehicle figures are quoted in [nuclear-strike-effects.md](nuclear-strike-effects.md#the-pulse); its computer figures [not read].
- **William Radasky, IEEE Santa Clara Valley EMC Society presentation, 2011** [S]:
  [r6.ieee.org](https://r6.ieee.org/scv-emcs/wp-content/uploads/sites/111/012011WilliamRadasky.pdf).
- **IEC 61000-2-9 (HEMP environment) and IEC 61000-4-24 (HEMP protective devices)** [S, previews only]:
  [VDE's preview](https://www.vde-verlag.de/iec-normen/preview-pdf/info_iec61000-2-9{ed2.0}en.pdf); University of New Mexico,
  [SSN 573](https://summa.unm.edu/notes/SSN/SSN573.pdf). Whether a gas discharge tube is too slow for E1 is our inference [I], not read.
- **NASA, on Starfish Prime's toll on spacecraft** [P]: [NTRS 20150018896](https://ntrs.nasa.gov/api/citations/20150018896/downloads/20150018896.pdf);
  the satellites named from [Wikipedia's list of artificial radiation belts](https://en.wikipedia.org/wiki/List_of_artificial_radiation_belts) [S].
- **IRBM's warheads** [code]: its `1.6/Defs/MissileDefs/MissileWarhead.xml`, read 7 Dec 2026 from the owner's install.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X13: after a pulse the paper chart at the bed is the copy that survives; the file is the copy that travels.

**Linked from [the F-35B's stores](../aircraft/vehicle-f35b-stores.md)** (23 Dec 2026, design only): JW18 and JW23 to JW28: a nuclear bomb is designed for her (the owner's answer of 23 Dec 2026, "Yes, design it"), making the same strike and pulse as our missile's warhead, never a second model.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (7 Dec 2026):** **the sky, the map and the world are built**: slice 1 (PU8, PU15, PU16, PU18; test row 2051;
[as built](#slice-1-as-built-7-dec-2026)), and the map and world slices together (PU1, PU2, PU3, PU5, PU7, PU12, PU13, PU17, PU20;
Radio Framework 0.300.0, D'thorga Framework 0.526.0, test rows 2081 to 2084; [as built](#the-map-and-the-world-as-built-7-dec-2026)).
Not built: PU4 (hardened kit, waits on its art), PU6, and the high bursts' slice (PU10, PU11, PU14, PU19), each on the owner's word;
the owner's six answers are [below](#the-owners-answers-7-dec-2026).
