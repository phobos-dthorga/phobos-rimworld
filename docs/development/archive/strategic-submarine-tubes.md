# Her tubes, our missile, and a missile defence of ours (17 Dec 2026)

**Status (17 Dec 2026):** the land half is built in Framework 0.747.0 and Signals and Society 0.505.0 (our missile in a strike silo, an
interceptor silo, the flight on the world map), and her tubes on the measuring hull in Submarines 0.4.0; [as built](#as-built) says where it
differs from the rows. **The owner answered the seven cards on 17 Dec 2026** ([the cards](#the-cards)); acting on them, Framework 0.751.0 and
Signals and Society 0.506.0 let a strike go at anyone, as an act of war, give the silo a real missile of the player's choice, and add three
warheads (penetrator, submunitions, high burst). Framework 0.753.0 builds two keys (TB16), behind its own setting, and Framework 0.755.0 with Signals and Society 0.509.0 the standing order
(TB17). Framework 0.757.0 with Signals and Society 0.513.0 and Patches 0.64.0 build our own nuclear warhead (TB9d), with D'thorga's strike
moved into the Framework's core, and Framework 0.759.0 with Signals and Society 0.515.0 build the IRBM tie-in's interception (TB25). **The
owner answered those four cards on 17 Dec 2026**, and Framework 0.765.0 acted on them ([the answers](#cards-answered-tb9d-and-tb25)).
**The other loads (TB19) are built** in Framework 0.766.0, Signals and Society 0.516.0 and Submarines 0.5.0: a cruise missile, a decoy, a
tube-launched satellite and a lockout chamber ([as built](#as-built)). **The owner answered their four cards on 17 Dec 2026**, and Framework
0.767.0 with Signals and Society 0.517.0 acted on them: a decoy costs some goodwill, and a party comes back aboard through the chamber
([TB19's cards](#tb19s-cards)). Part H of
[the strategic submarine](../boats-and-submarines/strategic-submarine.md#part-h-her-tubes-sb47-to-sb51) (SB47 to SB51) and its SB62, taken up as one record because
the boat's tubes and a land silo are the same thing at two sizes. Its cards are the `tb-` entries in `config/decisions.json`.

Labels, as in the hub: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code
today, **[S]** a source says so ([sources](#sources)), **[I]** the agent's inference, **[authored]** a gameplay figure of ours.

## Read this first

- **The owner, 16 Dec 2026** [O]: the strategic submarine is open for building toward feature-complete, each part's open questions as
  cards. **This session's brief** [O]: write Part H's record with a missile defence of ours, then build the land half first, "so inland
  players get it": our missile in a land silo, and the missile defence; then the tubes on her measuring hull until her art arrives.
- **A tube is a bay, and so is a silo** [A]. One launch bay in D'thorga Framework's core holds one load, and what a load is (a missile with
  its warhead, an interceptor, later a satellite, a decoy or a chamber) is a Def. The land silo is one bay; the boat has eight. The code is
  written once.
- **Our missile carries a plain warhead first** [O, SB48: "plain ones first"]: high explosive, ours, needing no other mod. **Our nuclear
  strike lived in D'thorga Patches' InterRim Ballistic Missile tie-in**; since Framework 0.757.0 it is in the Framework's core
  [C: `src/PhobosFramework/Strikes/`, its rules in `Rules/NuclearStrikeRule.cs`], the tie-in deriving from it, so our own nuclear warhead
  uses the same strike (TB9d, card `tb-warhead-next`).
- **Whom it strikes is the player's alone** [O, card `tb-fire-at-whom`, 17 Dec 2026: "Shouldn't this be under the manual control and
  operation of the player? If they wish to even attack an ally, that's on them XD I don't know their motives nor do I wish to try and
  predict them"]. A strike may go at any faction's town or camp, not only an enemy's. The targeter warns when a strike would start a war,
  and a faction not at war with the colony becomes hostile as the strike lands, by the game's own goodwill, as attacking its settlement
  would [A: the game's `AttackedSettlement` history event, so the game's own memory of it applies]. The owner also asked whether the record
  was about defending the colony: the strike is the player's own weapon, fired only on their order; the defence against missiles fired *at*
  the colony is the interceptor silo (TB20), which needs no order.
- **Nothing of ours shot down a ballistic or cruise missile before this record** [C: the SAMs fire at aircraft, pods and held air raids].
  The missile defence here is a bay loaded with an interceptor. **Today only InterRim Ballistic Missile's missiles, and a dev action's,
  fly at the colony**: no faction of ours fires on the player (SB61 stays open, the owner's word), so the defence is ready before the
  threat, which is what the hub asked of it (SB61's "what would settle it").
- **No dice** (the shared rule): whether a missile is stopped follows from what the radar saw and when, how far the interceptor must fly,
  and whether a bay is loaded. A real interceptor's chance of a kill is uncertain [S], so a battery fires two at one warhead where it
  has them (TB24), as real ones do, rather than rolling.
- **Performance first** (`src/PhobosRadio/AGENTS.md`): a missile in flight is one world object with one tick check; a battery looks every
  250 ticks only while a hostile missile is in the air. With nothing flying, nothing runs.

## The four questions, for the whole

| | |
| --- | --- |
| **What it lets the player do** | Build a silo and a missile of their own, inland or on the coast, and strike a hostile town anywhere in reach; stand interceptors in silos against missiles fired at the colony; later, arm the boat with the same loads |
| **What it stops them doing** | Striking at all without a loaded, powered silo and research; striking a place of their own; keeping a missile and an interceptor in the same silo at once |
| **How it changes the way they play** | A war can be carried to a town without a caravan; a colony under missile threat builds radar first, since the interceptor fires only at what the radar holds |
| **Who else notices** | The struck town and its faction (its people lost, its record), every radar that sees the launch (ours, and the town's memory), the colony's radar watch and its letter, the struck map's own people when it is open |

## The rows

### A launch bay (SB47)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| TB1 | **A bay holds one load** [A] | `CompPhobosLaunchBay` (Framework core): a building's or vehicle's place for one load, loaded by a colonist as the anti-satellite launcher is (the game's refuel job, so a hauler brings it); which loads fit is the bay's list of load kinds | **Lets** one silo be a strike silo one season and a defence silo the next. **Stops** two loads in one bay. **Noticed by** the bay's inspect line and its buttons | None |
| TB2 | **A load is a Def** [A] | `PhobosLaunchLoadExtension` on a load's item: its kind (strike, intercept; later satellite, decoy, landing party), its reach in km, its flight's figures, its look (the launch kit), its warhead | **Lets** another mod add a missile in XML. **Noticed by** whoever reads its description | None |
| TB3 | **Hot and cold, as the kit gives** [C: the launch kit] | A bay without a silo launches hot (backblast); with the launcher's silo upgrade, cold. The land silo is built as a silo, so it is cold from the start [A] | **Spares** the people nearby. **Noticed by** them | As the kit's backblast setting |
| TB4 | **The anti-satellite launcher becomes a bay when next touched** [A] | It already has the hatch, both looks and the silo upgrade [C]. Folding its comp into the bay changes a building saves hold, so it waits for its own change, with a save conversion | **Lets** one launcher fire both. **Noticed by** nobody until then | None |

### Our own missile (SB48)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| TB5 | **A medium-range missile of ours** [A] | A two-stage solid missile, made at a machining table from steel, plasteel and components, with research after the anti-satellite missile. Reach 3,000 km [authored, an intermediate-range missile's class], so about 100 world tiles at our 30 km a tile [C: `SeaFinding.MetresPerTile`] | **Lets** a player with only our mods strike far. **Stops** a strike beyond reach, refused with the distance | None to the player |
| TB6 | **A plain warhead** [O: plain first; figures authored] | 500 kg of high explosive: one blast of the game's bomb damage, 8 cells across from its middle [authored], with the game's own fire and its sound. Where the warhead comes down under thick rock roof it bursts on the mountain and nothing below is hurt, as a mortar's shell is stopped [C: the game's rule; the cross-map rules, 5] | **Lets** a strike that hurts without fallout. **Stops** a strike reaching a mountain base | As any explosion |
| TB7 | **Where it comes down** [A] | On an open map, at its middle, the place the strike's own ground zero is [C: the IRBM strike's]. Its error is not rolled: a later card may let the player pick the cell | **Noticed by** whoever is there | — |
| TB8 | **Settled by sums where no map is open** [O, by card, SB49] | For a town with no map: its people killed are a loss on its record (the Framework's town losses, which thin its defenders and fade [C: `TownLosses`]), and the town remembers being struck (Signals and Society's town past [C: `TownHappenings`], as a pulse is remembered). People lost: 4 for a plain warhead [authored]. A site or camp with no map cannot be struck: refused with why | **Lets** a strike count without loading a map. **Noticed by** the town's pane, its defenders when the colony next comes, its radio news | — |
| TB9 | **Other warheads** [O, card `tb-warhead-next`: "We make variants of all of these? ^ ^"] | All four, each its own missile for the same silo and tubes: **a penetrator** (TB9a) goes through thick rock roof and bursts below with a smaller blast (4.9 cells, 3 killed by sums, 2,500 km for its weight [authored]); **a high burst** (TB9b) hurts nobody, but its pulse knocks the map's radios off the air (the Framework's `NuclearBursts`) and the region's towns and relays, and darkens the sky (`SkyBlackouts`: 2,400 km, 40 dB at 10 MHz, an e-fold every 4 hours [authored]), costing 40 uranium for its fission device; **submunitions** (TB9c) fall as 24 small blasts over a ring 18 cells across by a fixed spiral (`WarheadRule`), each stopped by thick roof where it falls, 6 killed by sums [authored]; **our own nuclear warhead** (TB9d) bursts on the ground at the middle by D'thorga's strike, moved into the core: a fireball of 12 cells, a blast of 45 and a reach of 120 [authored], fires, burns, the dose and fallout downwind as the player chose, its pulse knocking the map's radios off the air, 40 killed by sums [authored], 120 uranium [authored]. InterRim Ballistic Missile's and The Dead Man's Switch's warheads as optional loads, never needed [O, SB48] | **Lets** a mountain base be struck, a region be silenced without a death, an open camp be swept. **Noticed by** whoever is there, every radio in the pulse's reach | Per warhead: as any explosion; the pulse puts nothing of the player's at risk beyond what the radio's pulse already does |

### Launch from the world (SB49)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| TB10 | **Straight up, handed to the world by us** [O for the rule, cross-map rule 1] | The bay's launch plays on the map (the launch kit), and at the same moment a world object of ours (`WorldObject_PhobosMissile`, Framework core) leaves from the bay's tile. It is never a projectile landing at the border, so no roof at the edge can eat it [C: the DMS Expedition fault] | **Stops** a shot lost without a word. **Noticed by** the launch's watchers on the map | None |
| TB11 | **A flight by honest sums** [A; S for the round figures] | Time over a minimum-energy path: 7 minutes plus 2.3 minutes for each 1,000 km [authored, fitted to the round figures often given: about 30 minutes for 10,000 km, under 15 for 3,000; unverified], in game minutes (a game hour is 2,500 ticks [C]). Its height climbs to a top of a quarter of its ground distance and falls back, as a parabola [authored, near a minimum-energy path's apogee]. It is drawn on the world map along the great circle | **Changes** a strike into minutes of waiting, with the warning following from the distance. **Noticed by** every radar | — |
| TB12 | **Every launch is seen** [C: the radar's sources] | The missile is a radar target of kind Missile while it flies: on the colony's scope it is its own; flying at the colony, it is inbound, and the first radar to see it sends the warning letter, as for IRBM's [C: `IrbmRadar`] | **Noticed by** every radar, the watch, the defence | — |
| TB13 | **From her tubes, on her measuring hull** [A, card `tb-hull-tubes`] | Eight bays on the boat (SB47's eight [A]), loaded from her hold by a button. She launches on the surface or at a depth her ladder marks for launching (the patrol ladder's launch depth, 50 m [C: `DepthLadders.xml`]), holding steady, on a map or from the world map | **Lets** the boat be armed now. **Stops** a launch from deep, or while changing depth | As TB3 |
| TB14 | **Exposure** (SB40) [C: the finding sums' loud moment] | Every launch from her tubes is a loud moment of the finding sums (SF16's launch), so whoever listens may learn where she was | **Noticed by** her hunters | — |
| TB15 | **Under ice, and without a fix** [A] | No launch under thick ice (**built** in Framework 0.852.0, with **Boats can be trapped under ice** on); no launch without a fix worth having (SB46), which waits for its row: until then she always has a fix | — | — |

### Two keys, and a letter (SB50)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| TB16 | **Two at the panel** [A; S: real crews need two to agree; O, card `tb-two-keys`: "A setting", for silo and boat alike] | A strike launch needs two colonists at the panel, each able and willing: neither in a mental break, neither of a trait that refuses violence. Both are called there, by the same rule our radio desks call the best colonist [C: `RadioDeskCall`]. A defence launch needs nobody: real batteries fire by themselves once released [S]. **Built, Framework 0.753.0**: the setting "Two keys to launch a strike", on by default [C]; at a silo the two nearest able colonists are called and Stand down calls it off; aboard, two able crew must be there, with no walk [C] | **Stops** one person, or one break, firing. **Noticed by** the two, who remember it | None |
| TB17 | **The standing order for a silent home** [A; S: the four choices of the real letters of last resort] | Written before she sails: retaliate, hold fire, the captain's judgement, or put herself under an ally. Read only if home is silent: no word from home by radio for 3 days, which is what her crew could know [O, card `tb-silent-home`: "No word by radio for 3 days"]. The VLF station it listens for is built (Signals and Society 0.496.0, [her signals](../boats-and-submarines/submarine-signals.md)); [O, cards of 17 Dec 2026: `tb-standing-retaliate` "A place named before she sails", `tb-standing-judgement` "By her captain's traits and mood", `tb-standing-ally` "She sails to an allied town and waits"]. **Built, Framework 0.755.0 and Signals and Society 0.509.0**: her Standing order button; the rule is `StandingOrderRule`, and silence comes from Signals and Society's record of what each hull heard (`GameComponent_PhobosHomeHeard`) through the Framework's `StandingOrders.HomeSilent`. Agent's choices for the owner to revise [C]: the captain is whoever has her helm; a kind captain holds fire even with bloodlust; a mood low enough for a minor break counts as gentle; a strike fires every tube it can at once, and keeps trying hourly; the ally is the nearest of the ten nearest allied towns with sea beside them; another faction's boat carries no order | **Lets** a deterrent work when the colony is gone. **Noticed by** her crew, the ally | None: it only does what the player wrote |
| TB18 | **Afterwards** [A] | Each of the two has a memory of the launch; a kind one a worse one. Ours, by the game's thoughts | **Noticed by** the two, for days | — |

### Other loads (SB51)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| TB19 | **A cruise missile; a chamber for a landing party; a small satellite; a decoy** [A; S: rebuilt American boats carry 154 cruise missiles] | Each a load kind. The satellite reuses the satellite kit's launch [C: `SpaceLaunch`]; the chamber is the one exception to "nobody lands while under". A decoy soaks up interceptors (TB24 counts it as a warhead). **Built, Framework 0.766.0, Signals and Society 0.516.0, Submarines 0.5.0** [C]: see [as built](#as-built) | **Lets** a boat with no war earn her keep. **Noticed by** the coast, orbit, a defence | Per load |

### A missile defence of ours (SB62)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| TB20 | **An interceptor is a load** [A] | A silo loaded with an interceptor stands ready, by itself, with power. Made at a machining table; research after our missile and the long-range SAM [A] | **Lets** the player fight back with our mods alone. **Noticed by** every missile at the colony | None |
| TB21 | **It fires only at what the radar holds** [C: the radar picture] | The battery reads its map's radar picture: a hostile missile it holds, flying at this home, is a target. Without a radar it never fires, and its inspect line says so | **Changes** the order a colony builds in: radar first. **Noticed by** the radar watch | — |
| TB22 | **The warning is the sums'** [S: a boat close to a coast gives little] | How long is left when the radar first holds it follows from where it was launched, how high it flies and the radar's reach, all already summed. Nothing is set | **Changes** the value of a far-seeing radar | — |
| TB23 | **Reach and fly-out** [authored] | The interceptor meets a warhead coming down within 200 km of the battery [authored, a terminal-defence class], flying 2 game minutes (83 ticks) to it [authored]; a warhead first held with less than that left arrives | **Stops** a warning too late being enough | — |
| TB24 | **Two at a warhead, no dice** [A, card `tb-interception`] | Each warhead that one interceptor would meet is stopped by it, and a battery with two ready sends two, as real batteries fire a pair [S] where the real outcome is uncertain. A decoy is a warhead to it. More warheads than interceptors: the rest come through, first come first served | **Lets** a colony see why one got through. **Noticed by** the letter, which says what was stopped and what was not | — |
| TB25 | **Against IRBM's missiles** [C: its missiles are world objects; our radar sees them] | The same battery stops InterRim Ballistic Missile's warheads flying at the colony, through the Radio Framework's tie-in for it; that mod's own interceptors keep working beside ours | **Noticed by** our letter saying it was stopped; that mod sends none, as it never sends one for a missile that did not arrive | — |
| TB26 | **A treaty that limits batteries** [S: the 1972 treaty limited each side to few sites] | A treaty kind for the Diplomacy page, when treaties are built | **Noticed by** the trust ledger | — |
| TB27 | **The colony's own missiles are never targets** [A] | It reads only missiles hostile to the player | — | — |

## Other factions' missiles, by the vehicle rule

| Mechanic | A missile fired at us | At a base we attack | Captured |
| --- | --- | --- | --- |
| The bay (TB1) | Another faction's bay is a ledger, not built yet (SB61 open) | A silo standing on a town's map is a building to wreck | A silo taken is ours to load |
| Our missile (TB10, TB11) | The same world object, its faction theirs, so the radar and defence treat it as any other | — | — |
| The defence (TB20) | Fires at it by the same sums | A town's own defence is not built: our missiles always reach | — |

## Cost to run

Stated before it was built [A]; nothing is measured.

| Work | How often |
| --- | --- |
| A missile in flight | One world object: one tick check against its arrival tick, and its place drawn on the world map while it is seen. A few at most |
| As a radar target | One entry in the radar's sources while it flies: the radar's own look, at its own interval |
| A battery | Every 250 ticks, only while a hostile missile is in the air: its map's contacts, a short list. Nothing otherwise |
| Settling a strike by sums | Once, at its arrival |
| A launch on the map | The launch kit's, as for the anti-satellite missile |
| A cruise missile in flight (TB19) | As any missile of ours: one world object, flying for hours rather than minutes, so it stays in the radar's sources longer |
| A lockout chamber (TB19) | Nothing between presses; one radial search for ground within its reach when the button is drawn or pressed |
| Nobody has a missile | **Nothing** |

## Settings with their risk

| Behaviour | What can be lost | Grade [A] | Setting |
| --- | --- | --- | --- |
| Our strike on a hostile town | Nothing of the player's | None | None |
| The defence firing | An interceptor, only at a hostile missile | None | None |
| A launch's backblast (TB3) | As the kit's | Low | The kit's **Launch backblasts hurt people** |
| A party out of the lockout chamber (TB19) | Nothing beyond what going ashore risks: they go only on the player's order, to ground within reach | None | None |
| Another faction firing on the player | SB61, open on the owner's word | — | — |

**No new setting**: the owner is told so in the reply that delivers it.

## Saves and removal

- **Safe to add**: nothing exists until a silo is built.
- **A missile in flight is saved** with its two tiles, its times, its load and its faction; a save made in flight lands on time.
- **Removal**: a silo and its loads go with the mod, as any building does; a missile in flight is lost with its world object. The
  README says so.

## The cards

Seven cards, asked and answered by the owner on 17 Dec 2026 [O]:

| Card | The question | The owner's answer | What was done |
| --- | --- | --- | --- |
| `tb-fire-at-whom` | Whom may our own missile strike? | "Shouldn't this be under the manual control and operation of the player? If they wish to even attack an ally, that's on them XD" | Anyone; a faction not at war becomes hostile as it lands (Framework 0.751.0) |
| `tb-interception` | How does a missile defence decide? | By sums, two at each | As built, no change |
| `tb-warhead-next` | Which warhead after the plain one? | "We make variants of all of these? ^ ^" | Penetrator, submunitions and high burst built (Framework 0.751.0, Signals and Society 0.506.0); nuclear built (Framework 0.757.0, Signals and Society 0.513.0) |
| `tb-two-keys` | Two keys on a land silo too, or only the boat? | A setting | Two keys for silo and boat, behind a setting (the next commit) |
| `tb-silent-home` | When is home silent? | No word by radio for 3 days | Recorded in TB17; the standing order's other questions are new cards |
| `tb-standing-retaliate` | What does "retaliate" strike? | A place named before she sails | Built in TB17 (Framework 0.755.0) |
| `tb-standing-judgement` | How does the captain's judgement decide? | By her captain's traits and mood | Built in TB17 |
| `tb-standing-ally` | What does "under an ally" mean? | She sails to an allied town and waits | Built in TB17 |
| `tb-hull-tubes` | May the measuring hull carry her tubes now? | Keep them on the measuring hull | As built, no change |
| `tb-bay-home` | Which mod holds the land silos? | D'thorga Signals and Society | As built, no change |

### Cards answered (TB9d and TB25)

Asked 17 Dec 2026 and answered by the owner the same day:

| Card | The question | The owner's answer | As built |
| --- | --- | --- | --- |
| `tb-nuclear-settings` | Which choices does our nuclear missile's strike follow? | "Keep it: the tie-in's settings when loaded, its defaults otherwise" | As built in Framework 0.757.0 |
| `tb-nuclear-town` | What does it do to a town with no map open? | "Keep it: heavy losses, the town stands: Provide each of the three as a setting for the player to customize, from the main menu and through our setup wizard" | Framework 0.765.0: the setting "What our nuclear warhead does to a town you cannot see" (Launches section and the setup questions), Heavy losses by default; Destroyed takes the town off the world map as the game's defeat of a town does (its faction defeated with its last town, the game's +20 goodwill with that faction's enemies when ours); A ruin leaves a world place with the game's ruins, slag, salvage [A] and the strike's fallout at its age (`NuclearTowns`) |
| `tb-nuclear-neighbours` | Does it reach neighbouring maps? | "Heat and drifting fallout on open neighbouring maps too" | Framework 0.765.0: every open map within the warhead's `neighbourTiles` (1 [A]) of the target, whether or not the target's map is open, takes the heat at the rules' neighbour distance and fallout drifting in at the neighbour share (`NuclearStrikes.StrikeNeighbours`) |
| `tb-irbm-alongside` | Do ours also go at a warhead InterRim Ballistic Missile's own interceptors are after? | "Ours go regardless" | As built in Signals and Society 0.515.0: whichever meets it first takes it out |

### TB19's cards

Four questions TB19 left open, each a card with the agent's lean. **The owner answered all four on 17 Dec 2026** [O], and Framework 0.767.0
with Signals and Society 0.517.0 acted on them:

| Card | The question | The owner's answer | What was done |
| --- | --- | --- | --- |
| `tb-decoy-war` | Does our decoy, coming down on a faction not at war with us, start a war? | It costs some goodwill (not the lean, "no") | The load's `goodwillLost`, 15 on the decoy [A], through the game's goodwill; enough can still turn them hostile |
| `tb-cruise-intercept` | May our interceptors meet a cruise missile, or only a ballistic warhead? | Yes, by the same sums (the lean) | Nothing: built so |
| `tb-chamber-return` | How does a landed party come back aboard while she is under? | Back through the chamber (the lean) | **Take a party aboard**: below |
| `tb-chamber-world` | May a party go out through the chamber from the world map, as a caravan of its own? | Later, as its own slice (the lean) | Nothing yet: a party goes out on a map only |

**Take a party aboard** (Framework 0.767.0) [C]: the chamber's second button. Her side's colonists on the map, not downed or in a mental
state, standing within the chamber's 50 cells of her, come aboard nearest first, as many as its cycle has room for, the same cycle going out
uses, at the same depth. Each goes in by Vehicle Framework's own way aboard (`TryAddPawn`), into the first seat it finds, as boarding on the
surface would; one with no seat stays ashore and the message says so. Its icon is the game's load-a-transport-pod icon until ours is drawn.

## What a next game would need

The flight's sums (`BallisticRule`) and the defence's (`MissileDefenceRule`) are game-free, in the Framework's `Rules/` with tests, and so
are the nuclear strike's zones, falloff, shelter and hit rules (`NuclearStrikeRule.cs`). The strike on a map (`NuclearStrikeWork`) is
RimWorld's: another game gives its own things, cells, roofs and damage. Another
game gives its own distance between places, its own clock, and what its radar holds.

## As built

What each version delivered is in the mods' changelogs. Where the build differs from the rows above:

- **Two silos, each holding any load of its kind** [A]. The **strike silo** takes any strike missile, the **interceptor silo** any
  interceptor; each load is a Def with its figures in a `Phobos.Framework.Launch.PhobosLaunchLoadExtension`. In 0.747.0 a silo held its
  missile as fuel, which keeps no item identity, so it could hold only one kind. **Since Framework 0.751.0 the bay holds the item itself**
  (TB1 as written): the player chooses which load to keep in it, and haulers bring it by the Framework's topping up
  (`PhobosTopUp_LaunchBay`), several at once for several silos. Topping up is behind the Framework's "top up machines" setting (on by
  default), so with it off silos are not loaded by themselves. A silo loaded as fuel in an older save is found holding its default
  missile on load (the old `fuel` key is read once).
- **The satellite missile's launcher is not folded in** (TB4): it keeps its own code until its card is answered.
- **Her tubes are strike-only** [A]: each tube holds one load by its Def name, loaded from her hold, so a tube could hold an
  interceptor later, but no tube fires one yet.
- **InterRim Ballistic Missile's warheads are a second source of incoming missiles** (TB25, Signals and Society 0.515.0) [C]: its
  tie-in (`PhobosRadio.Irbm`, `IrbmInterception`) gives the defence every warhead of a faction hostile to the colony that the mod itself
  counts as incoming, leaving out its anti-air missiles. Its missiles fly in stages of steady acceleration with no fixed arrival time,
  so the time left is worked out from where each is and how fast it goes, over its own stages (`StagedFlightRule`, game-free, in the
  Framework's `Rules/` with tests). An engaged warhead is taken out of the world when our interceptors meet it, or as it would arrive if
  the sums ran short, as that mod's own interceptors take one out, so its arrival letter never comes; ours (`MissileDefence.TellStopped`,
  shared with our own missiles) says so. The stop is saved on that mod's own missile, in two keys of ours. Our radar's hold on its
  missiles was already there (`IrbmRadar`, Radio 0.74.0). A development action, **Missiles: an InterRim Ballistic Missile warhead at
  this colony**, launches one through that mod's own launch.
- **Radar holds a missile through Signals and Society** (TB21): without it, a silo says it waits for a radar and never fires.
- **A strike settles by sums on a town with no map open** (TB7): the town loses people as a beaten raid's losses do, in the same
  `TownLosses` lists, and remembers being struck in its past by the living sky's own "struck from the air" (LR11), which knocks out
  one of its radios.
- **Our nuclear warhead is D'thorga's strike, moved into the core** (TB9d, Framework 0.757.0) [C]. `NuclearStrikeWork` is the strike on
  one map; D'thorga Patches' `StrikeWork` derives from it, adding InterRim Ballistic Missile's damage context and weapon, Dubs Rimatomics'
  dose and flash blindness, and RimPacts' memory of the garrison, and its Defs (`PhobosStrikeExtension`, `PhobosStrikeRulesDef`) derive from
  the Framework's (`PhobosNuclearBlast`, `PhobosNuclearStrikeRulesDef`), so their XML is unchanged. Our warhead's strike: the screen flashes
  white only for a player watching that map; it hits only the struck map; it tells its burst to `NuclearBursts`, so the map's radios go off
  the air as for any nuclear burst [A]; our fallout is laid where the dose is on (D'thorga Medical's radiation model). No game flash
  blindness exists, so ours blinds nobody without Dubs Rimatomics' through the tie-in [C]. Its choices follow D'thorga Patches' strike
  settings while that part is loaded, otherwise the same defaults (`NuclearStrikes.OptionsSource`; card `tb-nuclear-settings`).
- **The other loads (TB19), Framework 0.766.0, Signals and Society 0.516.0 and Submarines 0.5.0** [C]. Each is a load Def, as TB2 asks:
  - **A cruise missile** is a strike load that flies by `MissileCruiseRule` (game-free, in the Framework's `Rules/` with tests): 880 km an
    hour at 50 m, so 2,500 km takes about 2.8 game hours [S for the class, unverified here; figures authored]. Its height is what the radar
    reads, so it is held only once it clears that radar's horizon, by the radar's own sums: nothing about it is set. Drawn just above its
    ground track. **Seven to a tube** (the load's `perTube`, after the rebuilt Ohio boats' seven to a tube [S]); a land silo holds one.
  - **A decoy** is a strike load with the warhead `Decoy`. It flies, is seen and is engaged as any missile of ours (TB24 counts it as a
    warhead, with no code of its own). It comes down with nothing, kills nobody by sums and **starts no war**, but costs 15 goodwill [O, card `tb-decoy-war`; the figure A]. A
    strike silo takes it too. A standing order's salvo fires decoys first. **Today only our own defence meets missiles**: no town defends
    itself (the vehicle rule's table above), so the decoy matters against missiles fired at a colony, and is ready for when towns do.
  - **A tube-launched satellite** is a load of the kind `Orbit`, and the plain FM satellite once up: fired from a tube on the surface or at
    launch depth, it goes up over where she is through `OrbitLoads.PutUp`, which Signals and Society sets to `Satellites.LaunchFromTube` (the
    satellite kit's launch, with its own call sign and letter). It needs no keys. Its heading is random, as a silo's is when no plan chose one
    (the satellites' existing exception).
  - **A lockout chamber** (D'thorga Submarines, made at a machining table, no research [A]) is a load of the kind `Chamber`, never fired.
    With one in a tube she has **Land a party**: held steady at 40 m or shallower (periscope depth on the patrol ladder), up to 4 people a
    chamber each half-hour cycle go out, the helmsman staying, to the nearest ground within 50 cells [all authored]. Each leaves by Vehicle
    Framework's own way out, let past `SubmersibleNoLandingBelow` by `VehicleAccess.Lockout`, the one exception; Vehicle Framework sets
    someone beside the hull, so the chamber then puts them on the ground it found. Only on a map [A, card `tb-chamber-world`]; how they come
    back while she is under is **Take a party aboard** (card `tb-chamber-return`, below).
  - **Two kinds still not in a tube**: an interceptor (no tube fires one yet, as before) and a silo's satellite, which keeps its own launch
    silo. A development action, **Missiles: a hostile decoy and missile at this colony**, sends both together, the decoy first.
- A development action, **Missiles: a hostile missile at this colony**, sends one from the nearest hostile town, so the defence can be
  seen without waiting for a war.

## Her tubes on the launch screen

**[Launch control](../space/launch-control.md#lc-s7-as-built)** puts her tubes on one screen with the land silos (built 22 Dec 2026, Framework 0.852.0,
Signals and Society 0.541.0): each tube a pad, her depth, keys, ice and damage as lamps, her standing order as a sealed letter (TB17), a patrol
box, and strikes and salvos planned from her, decoys first (TB19). Her fix (TB15, SB46) shows as not modelled yet. A tube-launched satellite takes a
planned heading. **The planned heading is built** (Framework 0.846.0, Signals and Society 0.537.0; LC13, card
`lc-tube-heading`): a satellite planned from her goes the way planned; her own button still sends one a random way.

**Her page reads more plainly** (built 23 Dec 2026, Signals and Society 0.547.0; [launch control's Part H](../space/launch-control.md#part-h-reading-the-screen-lc-s10-lc-s11-lc-s12),
LC73): named parts of the screen, steps that show their answers, one name for one thing and no figure cut, for her strikes and salvos
as for the land silos. Her own window (SB8) is on the list for the later review of our screens (LC86).

## Sources

- **Minimum-energy flight times**: the round figures (about 30 minutes for 10,000 km) are widely given in public explainers of ballistic
  missiles; no one source is named here, and the fit is ours, **unverified**.
- **Two interceptors at one warhead**: public accounts of United States missile defence describe firing more than one interceptor at each
  warhead because a single shot's chance is uncertain; **unverified** here.
- **The 1972 treaty** limiting anti-ballistic missile sites (the ABM Treaty between the United States and the Soviet Union): to the agent's
  knowledge, **unverified** here.
- **The letters of last resort and two keys**: as given in the hub record's [sources](../boats-and-submarines/strategic-submarine.md#sources).
- **The game's rules**: RimWorld 1.7 by Ludeon Studios, read from our decompile (`Verse.Projectile`, `GenExplosion`).
- **Our nuclear warhead's figures** (TB9d) are all authored: at one metre a cell no real yield fits on a map, so none is claimed. That an
  intermediate-range missile of the Cold War carried a warhead of tens to hundreds of kilotons is the agent's knowledge, **unverified** here,
  and sets nothing. The fallout's 7:10 rule and its dose are those of D'thorga's strike, with their sources in its rules
  (`mods/PhobosFramework/Common/Defs/Phobos/Framework/NuclearStrike.xml`: Glasstone and Dolan, 9.16).
