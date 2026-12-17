# Her tubes, our missile, and a missile defence of ours (17 Dec 2026)

**Status (17 Dec 2026):** the land half is built in Framework 0.747.0 and Signals and Society 0.505.0 (our missile in a strike silo, an
interceptor silo, the flight on the world map), and her tubes on the measuring hull in Submarines 0.4.0; [as built](#as-built) says where it
differs from the rows. Two keys, the standing order, the other loads (TB16 to TB19) and the IRBM tie-in's interception (TB25) are not built yet. Part H of
[the strategic submarine](strategic-submarine.md#part-h-her-tubes-sb47-to-sb51) (SB47 to SB51) and its SB62, taken up as one record because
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
  strike lives in D'thorga Patches' InterRim Ballistic Missile tie-in today** [C: `src/PhobosPatches.Irbm/Strike/`], so a nuclear warhead of
  our own needs that strike moved into the Framework's core first (TB9, card `tb-warhead-next`).
- **It strikes only a faction already hostile to the colony** [A, card `tb-fire-at-whom`], as the anti-satellite missile does: no goodwill
  is lost, because the war is already on. Firing as an act that starts a war waits for the diplomacy record's treaties.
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
| **What it stops them doing** | Striking a town of a faction they are not at war with; striking at all without a loaded, powered silo and research; keeping a missile and an interceptor in the same silo at once |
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
| TB9 | **Other warheads** [A, card `tb-warhead-next`] | Our own nuclear warhead (once the strike moves to the core), a penetrator for mountain bases, a high burst for the pulse (PU10), submunitions. InterRim Ballistic Missile's and The Dead Man's Switch's warheads as optional loads, never needed [O, SB48] | Per warhead | Per warhead |

### Launch from the world (SB49)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| TB10 | **Straight up, handed to the world by us** [O for the rule, cross-map rule 1] | The bay's launch plays on the map (the launch kit), and at the same moment a world object of ours (`WorldObject_PhobosMissile`, Framework core) leaves from the bay's tile. It is never a projectile landing at the border, so no roof at the edge can eat it [C: the DMS Expedition fault] | **Stops** a shot lost without a word. **Noticed by** the launch's watchers on the map | None |
| TB11 | **A flight by honest sums** [A; S for the round figures] | Time over a minimum-energy path: 7 minutes plus 2.3 minutes for each 1,000 km [authored, fitted to the round figures often given: about 30 minutes for 10,000 km, under 15 for 3,000; unverified], in game minutes (a game hour is 2,500 ticks [C]). Its height climbs to a top of a quarter of its ground distance and falls back, as a parabola [authored, near a minimum-energy path's apogee]. It is drawn on the world map along the great circle | **Changes** a strike into minutes of waiting, with the warning following from the distance. **Noticed by** every radar | — |
| TB12 | **Every launch is seen** [C: the radar's sources] | The missile is a radar target of kind Missile while it flies: on the colony's scope it is its own; flying at the colony, it is inbound, and the first radar to see it sends the warning letter, as for IRBM's [C: `IrbmRadar`] | **Noticed by** every radar, the watch, the defence | — |
| TB13 | **From her tubes, on her measuring hull** [A, card `tb-hull-tubes`] | Eight bays on the boat (SB47's eight [A]), loaded from her hold by a button. She launches on the surface or at a depth her ladder marks for launching (the patrol ladder's launch depth, 50 m [C: `DepthLadders.xml`]), holding steady, on a map or from the world map | **Lets** the boat be armed now. **Stops** a launch from deep, or while changing depth | As TB3 |
| TB14 | **Exposure** (SB40) [C: the finding sums' loud moment] | Every launch from her tubes is a loud moment of the finding sums (SF16's launch), so whoever listens may learn where she was | **Noticed by** her hunters | — |
| TB15 | **Under ice, and without a fix** [A] | No launch under thick ice; no launch without a fix worth having (SB46). Both wait for their rows; until then she always has a fix and never sits under ice | — | — |

### Two keys, and a letter (SB50)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| TB16 | **Two at the panel** [A; S: real crews need two to agree; card `tb-two-keys`] | A strike launch needs two colonists at the panel, each able and willing: neither in a mental break, neither of a trait that refuses violence. Both are called there, by the same rule our radio desks call the best colonist [C: `RadioDeskCall`]. A defence launch needs nobody: real batteries fire by themselves once released [S] | **Stops** one person, or one break, firing. **Noticed by** the two, who remember it | None |
| TB17 | **The standing order for a silent home** [A; S: the four choices of the real letters of last resort] | Written before she sails: retaliate, hold fire, the captain's judgement, or put herself under an ally. Read only if home is silent: no word from home by radio for 3 days, which is what her crew could know [A, card `tb-silent-home`] | **Lets** a deterrent work when the colony is gone. **Noticed by** her crew, the ally | None: it only does what the player wrote |
| TB18 | **Afterwards** [A] | Each of the two has a memory of the launch; a kind one a worse one. Ours, by the game's thoughts | **Noticed by** the two, for days | — |

### Other loads (SB51)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| TB19 | **A cruise missile; a chamber for a landing party; a small satellite; a decoy** [A; S: rebuilt American boats carry 154 cruise missiles] | Each a load kind. The satellite reuses the satellite kit's launch [C: `SpaceLaunch`]; the chamber is the one exception to "nobody lands while under". A decoy soaks up interceptors (TB24 counts it as a warhead) | **Lets** a boat with no war earn her keep. **Noticed by** the coast, orbit, a defence | Per load |

### A missile defence of ours (SB62)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| TB20 | **An interceptor is a load** [A] | A silo loaded with an interceptor stands ready, by itself, with power. Made at a machining table; research after our missile and the long-range SAM [A] | **Lets** the player fight back with our mods alone. **Noticed by** every missile at the colony | None |
| TB21 | **It fires only at what the radar holds** [C: the radar picture] | The battery reads its map's radar picture: a hostile missile it holds, flying at this home, is a target. Without a radar it never fires, and its inspect line says so | **Changes** the order a colony builds in: radar first. **Noticed by** the radar watch | — |
| TB22 | **The warning is the sums'** [S: a boat close to a coast gives little] | How long is left when the radar first holds it follows from where it was launched, how high it flies and the radar's reach, all already summed. Nothing is set | **Changes** the value of a far-seeing radar | — |
| TB23 | **Reach and fly-out** [authored] | The interceptor meets a warhead coming down within 200 km of the battery [authored, a terminal-defence class], flying 2 game minutes (83 ticks) to it [authored]; a warhead first held with less than that left arrives | **Stops** a warning too late being enough | — |
| TB24 | **Two at a warhead, no dice** [A, card `tb-interception`] | Each warhead that one interceptor would meet is stopped by it, and a battery with two ready sends two, as real batteries fire a pair [S] where the real outcome is uncertain. A decoy is a warhead to it. More warheads than interceptors: the rest come through, first come first served | **Lets** a colony see why one got through. **Noticed by** the letter, which says what was stopped and what was not | — |
| TB25 | **Against IRBM's missiles** [C: its missiles are world objects; our radar sees them] | The same battery stops InterRim Ballistic Missile's warheads flying at the colony, through the Radio Framework's tie-in for it; that mod's own interceptors keep working beside ours | **Noticed by** that mod's letters (it never sends one for a missile that did not arrive) | — |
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
| Nobody has a missile | **Nothing** |

## Settings with their risk

| Behaviour | What can be lost | Grade [A] | Setting |
| --- | --- | --- | --- |
| Our strike on a hostile town | Nothing of the player's | None | None |
| The defence firing | An interceptor, only at a hostile missile | None | None |
| A launch's backblast (TB3) | As the kit's | Low | The kit's **Launch backblasts hurt people** |
| Another faction firing on the player | SB61, open on the owner's word | — | — |

**No new setting**: the owner is told so in the reply that delivers it.

## Saves and removal

- **Safe to add**: nothing exists until a silo is built.
- **A missile in flight is saved** with its two tiles, its times, its load and its faction; a save made in flight lands on time.
- **Removal**: a silo and its loads go with the mod, as any building does; a missile in flight is lost with its world object. The
  README says so.

## The cards

In `config/decisions.json`, each with every option and the agent's lean: `tb-fire-at-whom` (whom our missile may strike), `tb-interception`
(how a battery decides), `tb-warhead-next` (which warhead after the plain one), `tb-two-keys` (two keys on a land silo too, or only the boat),
`tb-silent-home` (what a silent home is), `tb-hull-tubes` (the measuring hull's tubes now, or after the depth ladder), and `tb-bay-home`
(which mod the land silo lives in).

## What a next game would need

The flight's sums (`BallisticRule`) and the defence's (`MissileDefenceRule`) are game-free, in the Framework's `Rules/` with tests. Another
game gives its own distance between places, its own clock, and what its radar holds.

## As built

What each version delivered is in the mods' changelogs. Where the build differs from the rows above:

- **Two silos, not one bay with a choice of load** [A]. A silo holds its missile as fuel (the game's refuelling, as the satellite
  missile's launcher does), and fuel keeps no item identity, so a silo that held either load could not say which it holds. The
  **strike silo** holds our medium-range missile; the **interceptor silo** holds interceptors. TB1's "a bay whose loads are Defs" holds
  for both: each load is a Def with its figures in a `Phobos.Framework.Launch.PhobosLaunchLoadExtension`, and a bay takes the first
  load its fuel allows.
- **The satellite missile's launcher is not folded in** (TB4): it keeps its own code until its card is answered.
- **Her tubes are strike-only** [A]: each tube holds one load by its Def name, loaded from her hold, so a tube could hold an
  interceptor later, but no tube fires one yet.
- **TB25 is not built**: the defence stops missiles of ours (any faction's launch of our missile), through one source of incoming
  missiles that another mod's tie-in can add to (`IIncomingMissileSource`); the IRBM tie-in's source waits.
- **Radar holds a missile through Signals and Society** (TB21): without it, a silo says it waits for a radar and never fires.
- **A strike settles by sums on a town with no map open** (TB7): the town loses people as a beaten raid's losses do, in the same
  `TownLosses` lists, and remembers being struck in its past by the living sky's own "struck from the air" (LR11), which knocks out
  one of its radios.
- A development action, **Missiles: a hostile missile at this colony**, sends one from the nearest hostile town, so the defence can be
  seen without waiting for a war.

## Sources

- **Minimum-energy flight times**: the round figures (about 30 minutes for 10,000 km) are widely given in public explainers of ballistic
  missiles; no one source is named here, and the fit is ours, **unverified**.
- **Two interceptors at one warhead**: public accounts of United States missile defence describe firing more than one interceptor at each
  warhead because a single shot's chance is uncertain; **unverified** here.
- **The 1972 treaty** limiting anti-ballistic missile sites (the ABM Treaty between the United States and the Soviet Union): to the agent's
  knowledge, **unverified** here.
- **The letters of last resort and two keys**: as given in the hub record's [sources](strategic-submarine.md#sources).
- **The game's rules**: RimWorld 1.7 by Ludeon Studios, read from our decompile (`Verse.Projectile`, `GenExplosion`).
