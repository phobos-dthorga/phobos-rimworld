# The F-35B's signature, sensors and jamming (23 Dec 2026)

**Status (30 Dec 2026):** built, but for two slices that have the owner's go. **Built:** how she is seen, her sensors, camera,
data links, helmet display, jamming and silence, and launch warners on older aircraft. **Not built:** the wide data link for other
vehicles and for a home (`f35-s17`), and the Prowler's jamming over the world map (`f35-s18`). **Owed:** a timing report with one
jet and with six.

Marks as in the hub: **[O]** owner, **[A]** agent's proposal, **[P]** maker's or government's page, **[S]** named source, **[C]** general
knowledge, **[code]** read in code. **Unverified** means not read on its own page.

## Read this first

- **How hard she is to see is a sum, not a switch** [O]. It is worked out from what she carries, whether a door is open and how worn her skin
  is, each time a radar asks.
- **No real figure for her radar cross-section is public.** Every number written about it is a claim in the press, **unverified**. Ours is authored,
  and says so wherever players read it.
- **Seeing costs being seen.** Her radar, her links and her jammer are transmitters on our radio model: each can be heard and located. A jet
  running silent sees only with her passive gear.
- **One aircraft may now carry several sensors.** Today the code allows one radar a vehicle [code: `CarriedRadars.Of`]; that limit is lifted
  in the shared code.
- **Stealth is against radar.** Eyes, heat seekers and listeners find her as they find anything, and afterburner makes her hot.

## The real machine

From general knowledge and web search summaries, 23 Dec 2026. **No maker's page was read for this table**: check each before it is shown to players.

| System | What it is | Source |
| --- | --- | --- |
| AN/APG-81 | Her radar: an electronically scanned array in the nose, in the X band [C]; also listens and jams | [C]; Northrop Grumman is its maker, whose page was not read |
| AN/AAQ-40 | A camera and laser under the nose, looking at the ground and the air by heat; lights targets for laser-guided bombs | [C]; Lockheed Martin is its maker, whose page was not read |
| AN/AAQ-37 | Six heat cameras round the airframe, seeing every direction at once; warns of missiles and shows the pilot the view through the airframe | [C]; Northrop Grumman is its maker, whose page was not read |
| AN/ASQ-239 | Listening and countermeasures: hears radars, finds where they are, throws flares and decoys | [C]; BAE Systems is its maker, whose page was not read |
| MADL | A narrow-beam link between F-35s, hard to overhear. **Its band is not confirmed here** | [C], unverified |
| Link 16 | The link everyone else uses, near 1 GHz, easy to hear | [C] |
| Reflectors | Bolt-on radar reflectors worn in peacetime so she shows on ordinary radar | [C] |
| Radar cross-section | "A golf ball" and similar, in the press | **unverified claims**; not used as a figure |

## The four questions

| Question | Answer |
| --- | --- |
| **What does it let the player do?** | Fly unseen where a transport would be shot at; see a town's aircraft, vehicles and radars from a distance; find a radar by its own beam; blind it for a strike |
| **What does it stop?** | Radar being a wall. It also stops stealth being free: clean means carrying little, and looking means being heard |
| **What does it change?** | A load is chosen against who is watching. A faction that listens knows she is about even when its radar shows nothing |
| **Who outside notices?** | Every radar, listener and direction finder in reach; our own batteries; the Dead Man's Switch defences where that mod is in |

## Signature

- **JS1. The sum** [A]. Her radar cross-section, in square metres, is: her clean figure, plus each store and pylon carried outside, plus an open-door
  figure while a bay door is open, plus a share for worn skin (JS5), plus her reflectors if fitted. A new game-free rule beside `RadarRule`,
  with tests.
- **JS2. Where it goes** [code]. `AirTrackSpec.radarSquareMetres` is one fixed figure on the loadout today. Its three readers (the sky's
  detection, the radar targets, the abstract flights) ask the rule instead; an aircraft with no stores kit answers its fixed figure, as now.
- **JS3. Doors** [A]. A bay door opens for a release for a few seconds, and for those seconds she is as plain as a store outside would make
  her. A door jammed open stays so. The preview of a run from the bays says "seen while releasing".
- **JS4. Figures, all authored** [A]: clean 0.01 m²; a pylon or outer rail 0.1; a store outside 0.06 to 0.2 by its Def; doors open 1.0; reflectors 5; skin
  fully worn up to 0.5. A transport's default is 5 m² by its size [code]. Radar reach goes with the fourth root of size [C], so clean she is
  seen at about a fifth of a transport's distance. **Corrected 23 Dec 2026** by [the load screen page](vehicle-f35b-stores.md#what-the-page-showed): with four pylons
  and stores she is seen at nine tenths of a transport's distance or more (this said three quarters), and one loaded pylon alone gives about
  seven tenths. That was with a pylon at 0.5 and stores at 0.3 to 1.0, which the owner had taken as proposed [O, card `f35-signature-figures`].
  **Asked again with the right distances, the owner chose the smaller ones above, "so each store counts"** [O, card `f35-outside-sizes`, 23 Dec
  2026]: a fifth of the old. By store [A]: AIM-9X and gun pod 0.06; AIM-120 0.08; GBU-12 and Mk 82 0.1; GBU-32 and AGM-88G 0.14; GBU-31 0.2.
  One GBU-32 on its pylon is then 0.25 m², seen at about half a transport's distance (a town's radar station: about 119 km, 53 clean); two
  GBU-32 and two GBU-12 on four pylons 0.89 m², about two thirds (164 km); four GBU-31 1.21 m², seven tenths (177 km). **An open bay door is
  still 1.0**, now plainer than four loaded pylons with GBU-32s and GBU-12s, but only for its few seconds. All are still authored, and the game says so.
- **JS5. Her skin** wears with flying hours and with every vertical landing's heat, and is mended on the ground with its own material
  ([keeping her](vehicle-f35b.md#keeping-the-f-35b-her-ground-her-upkeep-her-pilot-and-her-wreck-23-dec-2026), JK7). Its wear is shown as a share and as the kilometres it costs her.
  **It has a setting, on** [O, card `f35-skin`, 23 Dec 2026]; off, or until slice `f35-s8` builds the wear, its share in the sum is nothing.
- **JS6. Heat** [A]. A heat figure beside the radar one: low at cruise, higher at military power and in a hover, much higher in afterburner.
  Heat seekers and heat cameras read it (radar and air defence, RD12; avionics' hot-engine row AD5). So a clean jet in afterburner is unseen
  by radar and plain to a shoulder missile below.
- **Seen as a figure, with its reason**: it is called **"Radar cross-section"** everywhere and in every display mode, Plain too [O, card
  `f35-signature-words`, 23 Dec 2026; the agent had leaned to showing only distances in Plain]. Her inspect pane and the load screen say
  "Radar cross-section 1.01 m²: clean 0.01, doors open 1.0, skin 0.0". **The distance it means always stands beside it** [A], "a search radar
  sees her at ... km", so the term explains itself; its tip says in one sentence what it is.
- **The Dead Man's Switch tie-in tells the truth** [code]: it passes a size and a level of stealth worked out from the same sum, so that mod's
  defences are as blind to her as ours. Before 0.931.0 it reported every aircraft of ours as not stealthy.
- **Transponder** [code]: answering everyone, she is found however small she is, as built, and her line and the load screen say so. **Corrected 28 Dec
  2026**: this said that with it off our own batteries may treat her as unknown. They never do: a battery of ours fires only at an enemy of ours, and an
  [air zone](../signals-and-defence/air-zones-and-identification.md) judges other sides' flights only. So there is nothing for the load screen to warn of.

### How she is seen, as built

Built 28 Dec 2026 (Framework 0.931.0, Signals and Society 0.565.1), for every aircraft: one that has no stations and no figure of its own answers its loadout's size, as before.

| Row | As built |
| --- | --- |
| JS1 | `SignatureRule.Sum`, with every case of [the page's table](vehicle-f35b-stores.md#cases-for-the-rules-tests) as a test. Reflectors are read from a stat an upgrade raises, `Phobos_ReflectorSquareMetres`; no upgrade raises it yet |
| JS2 | `AircraftSignature` is the one place that is asked: by the sites an aircraft flies past, by our radars on the world map and over a map, and by the Dead Man's Switch tie-in. The living region's flights are only a name and two figures, so they keep their Def's |
| JS3 | A bay counts as open from the moment its doors start to move until they have shut. **A hit that jams a bay while it is open leaves it open** until that part is mended, with a message. Laying a run from a bay says how far off it is seen while releasing |
| JS4 | As written there. An open bay is 1.0 m² (`doorsSquareMetres`): looked at again, as asked, and left, since an open bay is a deep hole with hard edges and it lasts for seconds [O, card `f35-open-doors`, 28 Dec 2026] |
| JS5 | The sum takes a worn skin's share. Nothing gives it one before `f35-s8`, so there is no setting yet |
| JS6 | Heat is the fuel burnt against full power without the afterburner, times 3 for an open flame [A]: about 0.7 at cruise, 1 at full power and in a hover, 9 with the afterburner. **It is read by her own flares**: one flare outshines an engine twice as hot as at full power [A], and beyond that each is worth less, so a dash or an afterburner climb is a bad moment for a heat-seeking missile. What sees by heat asks `AircraftSignature.Heat` (JS10). **Since Framework 0.1000.0 shields over an exhaust hide a share of it** ([GP1](aircraft-protection.md#what-gp-s6-built)), and each flare is worth more by 1 ÷ (1 − share) |
| The figure | Her line says the whole and its parts, and under it how far off a town's radar station sees her at the height she flies or would cruise at: on a map, and in flight on the world map. Shown for an aircraft with stations or a figure of its own. The load screen has one tile, "1.11 m², seen 173 km", and its closing sentence ends with the distance |
| Dead Man's Switch | Its size is 1.5 for the ordinary 5 m² fighter and goes with the fourth root. Its levels of stealth are whole: 1 below 0.5 m², 2 below 0.05 [A]. A level shortens the distance there too, so her size is raised by as much as that mod's usual site takes off: against such a site she is seen exactly as far as our rule says, a weaker one sees her less and a better one more |

**Its cost, as built**: nothing ticks. What hangs outside is summed when it changes; the rest is four figures added when a radar or a screen asks.

## Sensors

- **JS7. A list of sensors** [A]. A loadout lists its sensors, each a row: what kind, which way it looks, what it finds, what it costs in
  electricity and what it emits. The one-radar limit goes.
- **JS8. Her radar** [A] on the carried-radar fields that exist [code]: X band, an authored peak power and gain well above the Osprey's
  weather radar, a 120-degree look ahead; sees aircraft, moving vehicles, vessels and rain. **Quiet mode**: a narrower, weaker look that reaches
  less far and is heard at a shorter distance; both distances are shown side by side.
- **JS9. Her camera** [A] (the heat camera of autonomous aircraft's UA8): looks at one place at a time. Over a map it reveals what is under
  it, lights a target for a laser bomb (attack runs, AR24), and counts what a strike left. On the world map a pass by a place takes a picture
  that goes through the recon satellites' picture chain [code: `ReconPicture`], read at the same desks, dated, and ageing as theirs do.
- **JS10. All-round heat warning** [A]: sees the flare of a missile launch and a hot aircraft, in every direction, without emitting. It joins
  the existing warning receiver, which hears only radars [code], so a heat-seeking missile is no longer a silent one to her.
- **JS11. Listening gear** [A]: hears radars and radios in its bands, gives a bearing at once and a place after a stretch of flying past
  (two bearings from two places, the direction finders' own sum). Each emitter found is told to the knowledge kit as something learned by
  listening, with how sure it is [code: `GameComponent_PhobosKnowledge`]. This is how she finds a battery before it finds her.
- **JS12. One picture of contacts** [A]. What her sensors find joins the shared contact picture that the submarine's slice `sub-s7` builds
  for vessels: one list, each contact with what found it, when, and how sure. Never a second picture. Whichever of `sub-s7` and `f35-s5` is
  built first builds it for both.
- **JS13. Guidance signals**. A satellite-guided bomb needs a navigation signal, and **a navigation constellation is to be designed for it** [O, card
  `f35-navigation`, 23 Dec 2026: "Design a navigation constellation"], in **a record of its own** on the satellite kit: satellites to launch, a
  signal that can be jammed and lost, and bombs that fall plain without it. No such satellite exists today [code]. **Until it is built the signal
  counts as there** [A], so nothing of hers waits on it. Bombs and the preview ask one question, "is there a signal here?", which answers yes until
  then and is the only thing that changes after (sketch `f35-s15`).
- **JS14. Shared tracks** [A]. Two links, each a new kind of radio channel on our model with a real band and power: a **narrow link** between
  jets, short-ranged and hard to hear, and the **wide link** to home, ships and other aircraft, heard by anyone listening. What one jet sees,
  another may shoot at; home's radar picture gains her contacts (the radar picture sent home, RMV7, built for the Osprey).
- **JS15. Honest fog** [A]. A strike's result is what was **seen**, not what happened: the report says "seen: two hits, one building burning"
  with the sensor that saw it, and a later picture may correct it. The place's own record holds the truth.
- **JS16. The pilot's view** [A]: shown to the pilot by the helmet display, a vehicle fitting ([keeping her](vehicle-f35b.md#keeping-the-f-35b-her-ground-her-upkeep-her-pilot-and-her-wreck-23-dec-2026), JK15) built in
  the same slice. With it, on a map her sensors reveal what a lookout at her height would see, through cloud and at night by heat. No
  new fog system: the game's own, fed by her.

### Her sensors, as built

Built 28 Dec 2026 (Framework 0.939.0, Signals and Society 0.568.0), for any aircraft whose Def lists them. None of ours does yet; the F-35B's draft does, and
a dev action gives any aircraft her set to try. Every figure is authored.

| Row | As built |
| --- | --- |
| JS7 | `AvionicsFit.sensors`, or `AircraftSensorExtension` on a fitting: the kind, the part it sits on, the load it runs from, how wide it looks and how far. `AircraftSensors` says which work. `CarriedRadars.All` gives every radar aboard; a fitted one still stands in for the built-in one |
| JS8 | Her radar sees a 5 m² fighter from about 67 km in 120 degrees and is heard from about 690. **Turned down** to 200 W it looks 60 degrees wide, sees 21 km and is heard from 69: a hundredth of the power sees a third as far and is heard a tenth as far, so quiet always loses less than it gains. It counts echoes in a band of 30 kHz, not a pulse's 1 MHz: at 1 MHz she saw 28 km, less than half of the fleet's early-warning radar (73 km, all round) |
| JS9 | **Over a map** (0.940.0): 120 cells from her, a picture 9 cells round, day and night. The player keeps it on a spot, a person or a vehicle and it follows; let go, it looks beneath her and turns to what a run is laid on. It lifts the game's fog from open ground, never under a roof. It lights a guided bomb's target, unless it is kept more than 3 cells from it. Smoke, fog and hard snow blind it. **Over the world map** (Signals and Society 0.569.0): switched on, it takes one close picture of each town, camp, convoy, fight, wreck and ruin within a tile and a half, in light by day and in heat by night, twelve at most, none of a place pictured in the last 12 hours. They are the home's once she stands on it, and are read, dated and forgotten as a satellite's are |
| JS10 | Aircraft by their engines, missiles by their motors, all round: 40 km for an engine at full power, by the square root of the heat (13 km stopped, 120 with the afterburner), cut by what fog and rain do to aim on a map, by the horizon and by high ground. **Any launch at her is known at once by its flare** |
| JS11 | The direction finders' own rule and look, with her gear's figures: a degree instead of three, −120 dBm instead of −110. A station it fixes on the world map goes to the knowledge kit, as sure as the sine of the angle the bearings crossed at, and the station's text says so. Bearings stay on the direction finders' own display |
| JS12 | One picture: her radars' and her heat warning's contacts in the picture the scope, the world map and home already read, each thing once, with what found it |
| JS13 | Built before this, by the attack runs' slice `ar-s2`: `NavigationSignal.On(map)` is the one question |
| JS14 | **The narrow link** (0.941.0, Signals and Society 0.570.0): 15 GHz, 2 W, a beam of 18 dBi, so about 126 km between two, and heard from only 2 km by a station of 10 dBi that reads −90 dBm. **The wide link**: 1,060 MHz, 200 W, 3 dBi every way, 100 kbit/s: as far as the horizon (780 km between two jets at 9,000 m, about 400 to a home's 15 m antenna) and heard as far. Two sets of one kind join when the sum closes both ways, the horizon allows and no high ground stands between. Whoever is joined, directly or through others, is **one net**: what one sees by its own sensors the others see too, each thing once, with who sees it. A net that reaches a home with a working radio station or radar puts it all on that home's radar picture, at the link's speed. **Silent, she sends nothing and is in no net, but still hears the wide link of a net in reach**, so she sees what the others see while nobody hears her. A jamming field over a map drowns the wide link and leaves the beam |
| JS15 | For **every aircraft of the player's that flies an attack run** (0.940.0), not hers alone. What stands where each bomb comes down is noted before it bursts; two and a half seconds after the last, the place is looked at and a message says who saw it, how many came down, and what was left: buildings destroyed or burning, vehicles stopped, people down. `StrikeSightRule`: her camera as far as it reaches; her crew to 80 cells by day, or at night with a night sight; our people to 40 cells with a clear view, by day; a fire lights its own surroundings. Smoke, thick weather, darkness and distance hide it, and then the message says that and no more. A gun's rounds are not counted one by one |
| JS16 | **All round** (0.942.0): with her helmet display (a fitting, JK15) and her heat warning working and someone awake aboard, hidden ground in the open within 45 cells of her is uncovered, by day, in the dark and under cloud. Fog and rain take from the 45 what they take from aim, to a quarter at worst; what lies under a roof or in smoke stays hidden. **Attack runs in the dark**: without a working display, or with neither heat warning nor camera to feed it, each run's button is greyed and says why; one on its way to its line when night falls, or when the display goes, ends with a message, and a pass that has begun is flown out. "Dark" is the glow that already blunts an aircraft's aim (A10). With it her crew also sees what a strike did at night (JS15). `PilotViewRule` decides, `PilotView` asks, `CompPhobosFlight.PilotView.cs` lifts the fog |
| JS18 | The three levels, Open, Quiet and Silent, for a radar that can be turned down. Links and transponder joined in `f35-s6`: [as built](#jamming-and-silence-as-built) |

**Corrected 28 Dec 2026**: JS10 said the warning receiver "hears only radars, so a heat-seeking missile is a silent one". In the code it warns of every launch,
whatever the missile homes on. So the heat warning helps while that receiver is jammed, shot out or absent, and by showing hot contacts.

**What JS14 leaves out** [A]: her camera's pictures still come home in her. At the wide link's 100 kbit/s one close picture of 200 MB would take four and a half
hours. Home's end of the wide link counts as a set like hers on the home's highest working antenna **until slice `f35-s17` makes it an upgrade** (JS21), and rain takes nothing from the beam.
The contact says who sees it, not by which sensor. Nothing yet shoots at a contact somebody else sees: her missiles do in `f35-s7` and later, and they ask
`AircraftSenses.Contacts`, which gives both.

**What JS15 leaves out** [A]: "a later picture may correct it". Over a map nothing keeps a strike for a later look to correct, and the player can look at the
map for themself; a place on the world map is corrected by any newer picture, as a satellite's mark is.

**What JS16 leaves out** [A]: **only an aircraft made to be flown by a display** (`AvionicsFit.needsPilotView`, hers alone) needs one for a run in the dark. Every
other aircraft of the player's still makes its runs by night, with a night sight or without; without one they land wider since Framework 0.947.0 ([attack runs](../archive/aircraft-attack-runs.md), AR48). No other aircraft of
ours is offered the display: it would need a heat warning to show.

**Its cost, as built**: no radar, heat or listening sensor ticks. A picture is worked out only when a scope, the world map or home asks, at most every 30 ticks.
The camera looks over some 250 cells every 30 ticks, only while she is in the air over a map. The pilot's view reads the fog of
some 6,000 cells twice a second while she moves over a map, and every four seconds while she hangs in one place. A strike's ground is walked once as each bomb comes down and once for
its report. **The links**: every 250 ticks at most, and only when a picture, home, the inspect pane or the hearing asks, one pass over the player's vehicles; then one
sum for each two that carry a link (15 for six jets), one for each jet and home, and the ground between only for those the sum and the horizon let through. A jet's picture
then takes in each other's of its net, each worked out once in 30 ticks however many ask. Pictures over the world map cost one walk of the world's objects every 60 ticks for each aircraft in flight that has them switched on. The timing
report with one jet and with six is still owed.

## Jamming and silence

- **JS17. Her radar as a jammer** [A], on the aircraft jamming that exists [code: `AircraftJamming`]: a narrow, strong jam at one radar at a
  time, in her radar's band only. While jamming she is not searching, and she is as loud as a transmitter gets.
- **JS18. Silence** [A] on the emission control that exists [code]: one switch, **Silent / Quiet / Open**, sets radar, links and
  transponder together, with what each costs in sight shown beside it. Silent, she still has her camera, heat warning and listening gear.
- **JS19. Every emitter declared** [A]: radar, both links, radios, jammer and transponder, each with band and watts, registered with the
  framework's emitter list [code], so every listener and direction finder of ours, and other factions' (electronic warfare, EW4), treats her
  as it treats any transmitter. Figures a ham would ask for are on her Engineer-mode pages.

### Jamming and silence, as built

Slice `f35-s6` (28 Dec 2026). Every figure is [A] unless marked. She has no body yet, so dev mode's test sensors give any aircraft a radar like hers to try.

| Row | As built |
| --- | --- |
| JS17 | `CarriedRadarExtension.jamWatts` (hers 4,000 W into her own 36 dBi beam) lets a radar be turned on **one** enemy radar: `RadarJamRule` decides, `AimedJamming` keeps it, `RadarJamButtons` asks. It must be told nothing about keeping quiet, work, be within 12% of the other's frequency (about 8,500 to 10,900 MHz for her), have it over the horizon (405 km from 9,000 m) with no high ground between, and look that way (120 degrees about where she flies; one that circles comes round to everything). The menu lists every enemy radar the player knows, says what jamming each would do, and greys the rest with the reason. **Over the world map** a missile site then sees shorter **whoever flies there**: a medium-range site that sees a transport from 150 km sees it from 14 with her 100 km away, and one in line with her from 2.5. **Over a map** a hostile vehicle's radar helps its aim only against what is within a few cells. Meanwhile her radar finds nothing, stations hear her as they hear a radar at full power, a call on guard counts her as jamming, and an anti-radiation missile can home on her. It ends by itself, with the reason in a message, when any of that stops being so |
| JS17, the bands | A site's Def says what its radar works on (`PhobosSkySiteDef.radarMegahertz`). Short- and medium-range missiles 9,400 MHz, so she can jam them. **Long-range ones 5,500 and radar stations 1,300, so she cannot**: the Patriot's radar works in the G and H bands (4 to 8 GHz), the S-300's in I and J [S: radartutorial.eu], and radars that watch far work lower still [C]. A station she cannot jam still warns its side's missiles, which then reach further [O, card `f35-jam-bands`, 28 Dec 2026: as built] |
| JS18 | One button, **Sending**, for any vehicle of the player's with a radar that can be turned down or a wide data link. **Open**: everything as its own switches say. **Quiet**: the radar turned down, the narrow link talks, the wide link only listens, the transponder answers friends only, and nothing goes home by radio. **Silent**: nothing sent at all; it still hears the wide link of others. Each choice says, for each thing carried, what it does then, how far it sees and from how far off it is heard. An aircraft with a plain radar keeps its on and off button, and **its transponder now stops answering everyone too**. The transponder's own switch keeps its place for when the aircraft is open again |
| JS19 | On the framework's emitter list, each with its band and watts: her radar (0.939.0), both links (0.941.0), and now the jammer (the other radar's frequency, 200 MHz wide) and a transponder that answers everyone (1,090 MHz, 250 W, only in the air) |

**The sum of it** (JS17): what leaves her (power and antenna) plus the site's antenna toward her (34 dBi, or 30 dB less from the side), less the free-space loss, spread over
the 200 MHz a radar hops about in, against the site's own noise. The echo falls with the fourth power of the distance, so each 40 dB of noise leaves a tenth of the
distance. At 100 km she stands 71 dB over it in line and 41 dB from the side.

**What JS17 leaves out** [A]: the crews of other factions do not jam; flights nobody watches (supply drops, helpers) are judged by the older, simpler chance and gain nothing;
a jammed site does nothing about it but be warned of her. **What JS18 leaves out** [A]: the player's own home still knows its silent aircraft at once, as it knows
where it sent it, so being silent never makes a stranger of it there; what a quiet aircraft hears on the wide link it does not pass on by the narrow one. **What JS19 leaves
out** [A]: voice radios and a crewless aircraft's control link are not on the list. To ask whether a radio reaches home asks the jammers, which ask the list, a circle that
closed the game once (8 Dec 2026); enemy stations hear the control link by a rule of their own.

**Its cost, as built**: nothing while nobody jams, but a look at an empty list. While somebody does, once every 60 ticks a few comparisons and one walk of the high ground
for each jammer, and one sum when a jammed site looks at an aircraft. The transponder adds one saved flag read for each vehicle when a map's emitter list is read again
(once a second at most).

## What the owner's answers added (28 Dec 2026)

Two slices of their own, neither built. The owner's choice is the go for each [A: read so, as each option said what would be built].

### The wide link for others, and what a home needs (`f35-s17`)

- **JS20. The wide link as a fitting** [O, card `f35-link-fitting`: "Aircraft, and vehicles with a radar on a mast"]. One fitting with her wide link's own figures, offered by what a
  vehicle **is**, never by a list of names: our own flight, or a radar on a mast (`CarriedRadarKind`), so another author's aircraft or radar truck takes it with no new row. Its antenna
  stands as high as the vehicle's own radio antenna, so a truck on the ground reaches its horizon and no farther, and the fitting's text says so. It draws power, is heard as far as it reaches,
  and obeys the one **Sending** switch (JS18). A row in `config/fitting-depth.json` and one in `config/trade-stock.json`; its picture is an icon drawn by our own script.
- **JS21. Home joins by an upgrade** [O, card `f35-link-home-end`: "An upgrade for one of its radio stations"; the agent had leaned to none]. A radio station's upgrade, "Air picture terminal" [A: the name], with
  its research and its price. A home is on the net only while a station with the upgrade works, by **that** station's antenna and no longer its highest one. **Without it nothing breaks**: her
  contacts wait for the older radar picture sent home (RMV7), and the scope says in one line what is missing and which station could take it. **No player loses anything**: no aircraft that ships
  carries the wide link yet. A small picture is owed, by script or paid with others.
- **Checked against** the radar picture sent home (RMV7, keeps its own road), one radio one voice (a data terminal is its own set and takes no voice from the station),
  the strategic submarine's contact picture (`sub-s7`, one picture still), and the call signs and code books (left out: the link is not enciphered yet, and an enemy hears that it is there, never what it says).

### The Prowler jams over the world map (`f35-s18`)

- **JS22. Every radar, several at once** [O, card `f35-prowler-jams`: "Yes, any radar and several at once"]. On hers (JS17) and its one rule, `RadarJamRule`: the Prowler's pods cover every enemy radar's
  frequency [C], so the 12% limit does not hold for them, and look all round. **How many at once is what its pods can power** [A]: one radar a pod, up to the pods it carries, each worked out by the same sum with that
  pod's own power and antenna. Long-range missiles and radar stations are then open to it, which the F-35B must still avoid.
- **JS23. Its price is being heard** [A]. Each pod that jams is an emitter with its own band and power, heard from very far off (JS19), a call on guard counts it as jamming, and an anti-radiation missile can home on
  it. Its fuel and power go as its own mod's jamming already costs. With D'thorga Signals and Society absent the button says what it needs.
- **How the screen reads**: the F-35B's menu of known radars, with a tick beside each one jammed and a last line that says the whole ("3 of 4 pods jamming; the way to Port Ash is open").
- **Checked against** the Prowler's own jamming field over a battle (stays, and shares the pods: a pod jams a field or a radar, never both), the share between radar and radios
  (`AircraftJamming`), electronic warfare's EW4 and EW10, and the attack plans' own look at jammers. Its owner is another author: the button is ours, added in D'thorga Vehicles' tie-in, and nothing of theirs is changed.

### What aircraft already here gained (`f35-s19`)

- **JS24. Launch warners, and the Prowler's ears** [O, card `f35-older-sensors`: "That, and a heat warning for the military transports", one that sees launches only; the agent had leaned to the Prowler alone].
  **Built** (Framework 0.947.0, Vehicles 0.184.0; test row 3318). A new kind of sensor, `LaunchWarning`, sees a missile leave the ground and nothing else: it shows no aircraft and draws no picture, so it is not
  the F-35B's heat warning. It is on the Osprey, the C-27J, the C-17, the C-130 Hercules and the UH-60 [A: which ones; the C-295 and the civil machines are left out], in the sensor station outside, apart from
  the radar warning receiver in the avionics bay. **What it adds**: with that receiver jammed or shot out, the crew still know, and chaff and flares still have their cue. The Prowler listens with the receivers in
  its fin, with no direction-finding set fitted: a bearing to 1 degree and signals down to -120 dBm, the F-35B's figures [A]. It runs from the mission avionics, and is hurt where they are.

## Risk and settings

| Behaviour | What can be lost | Grade | Setting |
| --- | --- | --- | --- |
| Skin wear raises her signature | Stealth, slowly, shown as a figure, mended on the ground | Low | "The F-35B's skin wears", **on** [O, card `f35-skin`] |
| Our own batteries fire on a silent jet | Nothing: they fire only at enemies of ours (corrected 28 Dec 2026) | None | None |
| A strike report may be wrong | A wasted second strike | Low | None |

## Other factions

Their jets use the same Defs: as hard for our radars as ours is for theirs, and as loud when they transmit. A faction's listening posts hear
her links and radar (electronic warfare, EW10). What a faction has learned of her is on the knowledge kit, per faction, never shared by magic.

## Its cost

Stated before anything is built, as the radio framework's rules ask.

- **Signature**: no tick of its own. The sum runs when a radar asks, and its parts change only on a load change, a door moving or a mend, so
  the answer is kept until one of those.
- **Sensors**: each aircraft looks once every 30 ticks, not each tick, and only at what is already listed as an aircraft, vehicle, vessel or
  emitter: never a sweep of a map's cells. The camera works only where it is pointed.
- **Links**: a track is sent when it changes or every 250 ticks, as the Osprey's radar picture is.
- **Listening**: reads the emitter list, which is already kept.
- **Measured** with the game's dev-mode timing report, with one jet and with six over a map, against the vehicles' budget. A slice that goes
  over says so and does less.

## Who chose what

**The owner**: stealth that changes with her load; all four roles designed; and by card on 23 Dec 2026, the figures as proposed, "Radar cross-section" as its
name, a navigation constellation, and her skin's wear behind a setting, on. **Agent proposals**: every row [A] and every figure. The outside sizes (JS4)
were asked again and are now smaller; the constellation's own questions belong to its record.

### Open questions, as cards

Every option offered is listed; the agent's lean is in bold.

| Card | Question | Options | State |
| --- | --- | --- | --- |
| `f35-jam-bands` | Which enemy radars can the F-35B's own radar jam? | **Those near its own frequency: short- and medium-range missiles** · Those and long-range missiles · Every one, radar stations too | Those near its own frequency: as built (28 Dec 2026) |
| `f35-prowler-jams` | Should the Prowler jam enemy radars over the world map too? | **Yes, any radar, several at once** · Yes, one at a time as the F-35B does · No, only over a map as now | Yes, any radar, several at once (28 Dec 2026): slice `f35-s18` |
| `f35-night-runs` | May the player's other aircraft make attack runs in the dark without a night sight? | Yes, as well as by day · **Yes, but they hit less well** · No, a night sight is needed | Yes, but they hit less well (28 Dec 2026): built, [attack runs](../archive/aircraft-attack-runs.md), AR48 |
| `f35-link-home-end` | What does a home need to be on the wide data link? | **Any working radio station or radar** · An upgrade for one of its radio stations · A terminal of its own to build | An upgrade for one of its radio stations (28 Dec 2026): slice `f35-s17` |
| `f35-link-fitting` | Which of the player's other vehicles may carry the wide data link, as a fitting? | **Aircraft, and vehicles with a radar on a mast** · Every vehicle with a radio · None: the F-35B alone | Aircraft, and vehicles with a radar on a mast (28 Dec 2026): slice `f35-s17` |
| `f35-camera-pictures` | Does an aircraft with a camera picture what it passes on the world map from the start? | **Only once the player switches it on** · From the start | Only once the player switches it on: as built (28 Dec 2026) |
| `f35-older-sensors` | Should aircraft the player already has get these sensors? | **The Prowler gets listening gear** · That, and a launch-only heat warning for the military transports · None: hers alone | That, and a launch-only heat warning for the military transports (28 Dec 2026): built, JS24 |
| `f35-open-doors` | How plain is she while a bay door is open? | **Plainer than anything she can hang: 1.0 m²** · As plain as one bomb on its pylon: 0.25 m² | Plainer than anything she can hang: as built (28 Dec 2026) |

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (28 Dec 2026):** designed, rows JS1 to JS19. **Slice `f35-s4` is built** (Framework 0.931.0: [how she is seen, as built](#how-she-is-seen-as-built)); her
skin's wear waits for `f35-s8`. **Slice `f35-s5` is built** (Framework 0.939.0 to 0.942.0, Signals and Society 0.568.0 to 0.570.0:
[her sensors, as built](#her-sensors-as-built)); its timing report is owed. **Slice `f35-s6` is built** (Framework 0.943.0, Signals and Society 0.571.0:
[jamming and silence, as built](#jamming-and-silence-as-built)). A part of [the F-35B's record](vehicle-f35b.md); its slices are
`f35-s4` (signature), `f35-s5` (sensors) and `f35-s6` (jamming) in `config/designs/f35.json`. The radio framework's rule holds here:
**performance first**, and [its cost](#its-cost) is stated below.
