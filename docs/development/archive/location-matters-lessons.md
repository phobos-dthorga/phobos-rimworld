# Location Matters: what we learn from it (6 Dec 2026)

**Status (6 Dec 2026):** **LM1, LM2 and LM11 are built** (D'thorga Framework 0.476.0, Radio Framework 0.232.0; test rows 1943 to 1945),
**LM3 with fewer defenders** (Framework 0.477.0, Radio Framework 0.233.0; rows 1948 to 1950), and **LM4 and LM5** (Framework 0.498.0,
Radio Framework 0.253.0; rows 1989 to 1991), and **LM6 and LM7** (Framework 0.499.0; rows 1995 to 1998), each on the owner's "Go with your
leans". LM8 to LM10 are set aside. The owner's answers
are in [The owner's answers](#the-owners-answers).

**Read this first:**

- **The owner will not run the mod** (6 Dec 2026: "more interested in using this mod for inspiration"). It is subscribed and switched
  off, for study. So nothing here depends on it, and no row ties into it.
- **Our town sizes already exist.** Its biggest feature, towns of levels 1 to 5, is mostly what [A living region](../world/living-region.md)
  built as LR28 (Framework 0.446.0: every town has a kind and a number of people, read from Custom Base Framework where it is there).
  The new ideas here are **where a raid comes from**, and **what a raid costs the town that sent it**.
- **The agent's main lean [A]: add origins and consequences, never take over the storyteller.** The storyteller still decides when a
  raid comes, who sends it and how big it is. We decide which town it came from, and what follows from that. The mod does the
  opposite, and that is where its faults with other mods come from ([Lessons](#lessons-what-not-to-copy)).
- **Radio work, so performance first** ([the radio's rules](../../../src/PhobosRadio/AGENTS.md)): every row states its cost
  ([Its cost](#its-cost)).

How to read it:

- **The mod**: [Location Matters](https://steamcommunity.com/sharedfiles/filedetails/?id=3840582600) by Black Phoenix
  (`BlackPhoenix.locationmatters`), RimWorld 1.7, last updated 28 Nov 2026, 11,582 subscribers when read. Authorship is theirs; Steam
  only hosts it.
- **[code]** was read on 6 Dec 2026 from the C# source the mod ships in its own Workshop folder (`Source/`, 3,309 lines), with
  `scripts/query-patches.py` for what else in the owner's list patches the same methods. Its licence allows anything ("Copy them
  uncredited, reupload them [...] update, patch and fork anything"). We still copy no code: every row is our own design, and the mod
  is named here as the source of the idea.
- **[page]** is its Workshop description and the 50 newest of its 80 comments, read with `scripts/workshop-research.py` on 6 Dec 2026.
  The author had replied to none of those 50.
- **[A]** is the agent's choice or figure, for the owner to revise; **[I]** is our inference; **[O]** is the owner's.

## What the mod does

| Its feature | How [code, page] |
| --- | --- |
| **Land quality** for every world tile, about 0 to 100 | Biome, terrain, growing season, temperature, rain, rivers, coast, caves, landmarks, pollution |
| **Town levels 1 to 5** (×0.1 to ×10) | Good land grows big towns. Trade stock, defenders and loot scale with the level |
| **Raids come from towns in reach** (66 tiles, a transport pod's range) | Each town in reach adds to its faction's raid strength, by size and closeness. Raid points are held between a minimum and that strength |
| **Raids use up the sender** | A raid's points come off the towns that sent it, and grow back over 40 days. Attacking them soon after meets fewer defenders |
| **It chooses who sends each threat** | Hostile factions, manhunters and insects, weighted by local strength. One strong enemy means half as many threats, four equal ones double |
| A ring and a land-quality card on the world map | Select a tile to see its reach and its threats |

## What we already have

| Its idea | Ours, built |
| --- | --- |
| Town levels | **Town kinds and people** (LR28, `WorldMap/TownKinds.cs`): from Custom Base Framework's plans ("metropolis", "vicus") where present, else drawn by the faction's level |
| Big towns have more | A town's radio kit follows its size (LR1, LR28); towns save towards their next radio (LR29) |
| Raids come from somewhere | **Only as an approximation**: the radar's bearing is the raiding faction's nearest town (RD7, marked [A] in [Radar and air defence](../signals-and-defence/radar-and-air-defence.md)) |
| Trade stock by town | Radio trade already reads the town's own stock list (`RadioTradeNet.cs`), so any mod that scales stock shows through |
| Factions fighting each other | Crossfire between enemy factions (living region, slice 4) |

## The rows

Each row says what it **lets** the player do, what it **stops** and how it **changes** play (the shared design rule), and who else
notices ([The four questions](#the-four-questions)). Kinds: **C#** or **XML**.

```mermaid
flowchart LR
    LM1["LM1 A raid's home town"] --> LM2["LM2 Radar bearing from it"]
    LM1 --> LM3["LM3 A beaten raid weakens it"]
    LM1 --> LM5["LM5 Heard on the radio"]
    LM3 --> LM4["LM4 Shot-down raiders count"]
    LM3 --> LM5
    LM1 --> LM6["LM6 Who can reach you"]
    LM7["LM7 Land quality"] -.-> LM1
    LM11["LM11 A raid we don't hold leaves as it came"]
```

| Row | What | Lets / stops / changes | Kind |
| --- | --- | --- | --- |
| **LM1** | **A raid's home town.** When a storyteller raid by a faction with towns reaches a colony, one of that faction's towns becomes its home, weighted by the town's people (LR28) and how close it is [A: weight = people ÷ distance in tiles]. Kept with the raid while it lives, and in a held raid's saved record (`RaidHolds`). **As built:** LM3 keeps the list of each raid's people against its home town for five days after it comes (`TownLosses`) [A]; the raid letter names the town ("They came from Red Cut, about 240 km to the north-east.") A faction with no town (pirates at sea, mechanoids) has no home town, as now | **Lets** the player know where a raid came from. **Stops** nothing. **Changes** where a counter-attack goes | C# |
| **LM2** | **The radar's bearing comes from the home town** instead of the nearest town, and over-the-horizon radar sees it on that line. Replaces RD7's approximation | **Lets** the bearing be true. **Stops** nothing. **Changes** which sites see a raid first, so where a far radar is worth building | C# |
| **LM3** | **A beaten raid weakens its home town** for a while [A: back to full over 30 days]: its losses (killed, captured, fled) are noted against it. **First form [A]: what you learn and what the town can afford.** Its card says "lost 12 fighters lately", and its radio savings (LR29) take a share. **A second form is a choice for the owner**: fewer defenders when you attack it (see the decision card). **As built (both forms, Framework 0.477.0):** a loss is what the game itself counts as lost violently, downed, killed or taken prisoner; a raider who flees got home and is no loss [A, changed from the row]. The losses fade evenly to none 30 days after the last, and show on the town's pane on the world map, not its radio tab, so a player without the Radio Framework sees them. A town has 30% of its people as fighters (10 at least), and its defenders shrink by its losses against them, to half at most. Each loss takes 15 silver from its radio savings [A]. See [Before LM3](#before-lm3-where-a-towns-defenders-come-from) | **Lets** the player strike while a town is weak. **Stops** nothing. **Changes** timing: a counter-attack has a window | C# |
| **LM4** | **Raiders shot down on the way in count as losses** for the home town (air defence, RD10). Today they cost their faction nothing. **As built (Radio Framework 0.253.0):** each hit on a held raid on its way in counts the raiders
it takes out as losses for the raid's home town (`TownLosses.ShotDown`), so they also take from its radio savings (LM3); a raid that turns
back names that town in its letter, once identified. Raiders downed or killed over the map were already counted by LM3, since the game
itself counts them as lost | **Lets** air defence hurt the sender, not only the raid. **Stops** nothing. **Changes** what a missile battery is worth | C# |
| **LM5** | **Heard on the radio.** A town's own radio (LR1) and overheard raider traffic (RN30) can carry it: "the Red Cut camp sent thirty; few came back". A town with no radio says nothing, and what you hear can be late or vague, as other news is. **As built (Radio Framework 0.253.0):** the
town's own radio only [A, changed from the row]: a raid's own field sets go home with whoever is left, and the town is where the talk is.
From 6 hours after its last loss, for 2 days [A], a colony hears it when one of its stations reaches the town's radio through the one link
budget (directly, as overheard raiders are; relays do not carry it yet) and somebody listens: on a workable line about how many were lost,
blurred as a radar count is; on a marginal one only that fighters did not come back. A message and a log line, once for each loss; news
nobody heard in time is never told. Mail news from a town names its nearest weakened neighbour within 45 tiles, and how long it will take
to recover. The "people on watch" are the radio watch's listeners; news between towns is the mail line | **Lets** a watch at the radio find the window. **Stops** nothing. **Changes** listening from nice-to-have into a reason to keep someone at the set | C#, XML |
| **LM6** | **Who can reach you.** Select one of your colonies on the world map: our world-map tab lists hostile towns near enough to raid it, with their size and any recent losses, nearest first. A ring is drawn only while the colony is selected [A: reach = the same figure LM1 uses]. **As built (Framework 0.499.0):** a "Who may raid" tab on each of the player's colonies, not
the world-map bottom tab. LM1 has no reach limit, so there is no ring [A, changed from the row]: the list ranks every hostile town by LM1's
own weight (people over distance), most likely first, up to 12, and gives each its share of its own faction's raids on this colony, its
kind and people, distance and direction, and losses still felt (LM3). While the tab is open a line in the faction's colour runs to each,
fainter for a smaller share; a click on a town moves the view to it | **Lets** the player see the neighbourhood at a glance. **Stops** nothing. **Changes** settling and moving decisions, gravship landings included | C# |
| **LM7** | **Land quality for every tile**, a Framework service built from what we already read (`BiomeGround`, `WorldSeasons`, rivers, coast, caves, pollution). It feeds **drawn** town sizes (good land, bigger towns) where no mod gives the town a plan. **Sizes in a running world would change**, so this is a choice for the owner (see the decision card). **As built (Framework 0.499.0):** `LandQualityRule` scores a tile 0 to 100 [A, all figures]: growing season 35
points, rain 20, warmth 10, the biome's plants 10, a river 10, a coast 5, a road 5, low hills 3, caves 2, less up to 30 for pollution. It
does not read `BiomeGround` or `WorldSeasons` after all: the tile's own figures say more. On the best land the biggest kind of town is
three times as likely, and the smallest a third as likely; the worst land the reverse; people up to a fifth more or fewer. A town's kind
named by another mod's plan keeps its size. Orbit and space have no land, and their towns are drawn as before (lesson 4). The owner's
answer as two settings: "Land shapes town sizes" (on) for worlds started with it, saved with the world; "Also in worlds already under
way" (off), whose description says plainly that towns may grow or shrink. A town's pane says its land in five words, poor to rich | **Lets** the world map look like it makes sense. **Stops** nothing. **Changes** which towns are worth trading with or fearing | C#, XML |
| **LM8** | **Raid size held to the home town's strength.** The mod's core idea. **Set aside [A]**: it overrides the storyteller's points, which Combat Extended, Fortified and RimPacts also change in the owner's list, and it makes the first raids next to a big town large. Revived only if the owner wants it; then off by default (risk high) | Would **let** remote colonies be quiet, and **stop** big raids from small towns | C# |
| **LM9** | **Threats more or less often, by how many enemies are near.** **Set aside [A]**: it replaces the storyteller's own choices, and the shared rule is never to design for one storyteller. The mod's version is also what clashes with our raid warnings | — | — |
| **LM10** | **More to trade at big towns.** **Set aside [A]**: RimPacts already tops up and specialises town stock in the owner's game (two postfixes on the same method), and radio trade sees whatever it does | — | — |
| **LM11** | **A raid we don't hold leaves as it came.** A fix to our own code, found by this read: the raid warnings set the raid's faction, plan and way in to decide whether to hold it ([RadarWarning.cs:176](../../../src/PhobosRadio/Services/RadarWarning.cs#L176)), and leave them set when they don't hold it. Any mod that reads "faction already chosen" as "a scripted raid" then treats every raid on a colony with a radar as scripted. Put back what we set when we decline | **Lets** other mods' raid rules work beside our radar. **Stops** nothing. **Changes** nothing the player sees with our mods alone | C# |

## The four questions

Who or what outside the thing notices (the shared rule's fourth question):

| Row | Who notices |
| --- | --- |
| LM1 | The raid letter ("They came from Red Cut"), the radar (LM2), every later row |
| LM2 | The radar scope, the warning letter, the over-the-horizon picture |
| LM3 | The town's card, its radio savings (LR29), so its radio kit grows more slowly |
| LM4 | The same as LM3, and the air-defence letter ("12 shot down; Red Cut will feel it") |
| LM5 | The radio log, the people on watch, news between towns |
| LM6 | Nobody else: a view for the player, by choice |
| LM7 | Town kinds (LR28), and through them every town's radio kit and trade |
| LM11 | Other authors' raid rules |

## Risks, and their settings

The shared rule: a behaviour that puts the player's things or people at risk has its own setting, on by default unless its risk is
high. Grades are the agent's proposals [A].

| Row | Risk to the player | Grade | Setting |
| --- | --- | --- | --- |
| LM1, LM2, LM5, LM6, LM11 | None: they inform | None | None needed |
| LM3, LM4 (first form) | None to the player; towns' radios grow more slowly | None | One setting for both, "Beaten raids weaken their town", **on** |
| LM3 (second form: fewer defenders) | None to the player: it makes attacks easier | Low | The same setting |
| LM7 | Town sizes change in a running world: a trade partner may shrink | Low | "Land shapes town sizes": on for new worlds; **a running world only if the player turns it on**, with a plain caution [O] |
| LM8 (set aside) | Big early raids near big towns | High | Would start **off** |

## Its cost

The radio's rule: what it touches, how often, and what makes it run again.

| Row | Cost [A, to be measured with `scripts/perf.py` once built] |
| --- | --- |
| LM1 | **Once per raid**: a pass over one faction's towns (a few dozen at most). Nothing per tick |
| LM2 | Nothing new: the bearing is worked out once when the raid is held, as now |
| LM3, LM4 | One small record per town that lost fighters, read when its card opens; recovery worked out from the time, never ticked |
| LM5 | As built: once a game hour, from the town radios' own hour, one pass over the towns still weakened (most often none); for one not yet told and inside its two days, one link budget for each of the colony's stations against its radio, until heard. The mail line: one pass over that short list when an answer comes |
| LM6 | As built: nothing unless the tab is open; then one pass over the world's settlements for that colony, kept for the game hour or until the number of settlements changes, and a dozen lines while it shows. Before building: **only while a colony is selected**, and kept until the towns change. The mod draws its level numbers on every frame, and one comment reports stutter; ours draws nothing when nothing is selected |
| LM7 | Once per tile when first asked, cached like town kinds; nothing saved but one flag for the world. As built: a town's kind is worked out again only when the setting's answer changes |
| LM11 | Three fields saved and put back, on raids already being looked at |

## Lessons: what not to copy

What the mod's code and its comments show, for every design of ours that touches raids or the world map:

1. **Don't read "faction already chosen" as "scripted"** [code]. Its raid hook steps aside whenever a raid's faction is set, so any mod
   that looks ahead (our radar, among others) switches part of it off without anyone knowing. Mark our own raids explicitly instead.
2. **Don't clamp other mods' changes back** [code]. Its minimum raid size, applied when the raid lands, lifts a raid our air defence
   thinned on the way in. A rule applied late should know what earlier rules meant.
3. **Scale stacks, not items** [page]. Multiplying loot made 40 T-shirts in one storeroom. Anything we multiply that does not stack must
   be counted in whole things, or not multiplied.
4. **Space needs its own rule** [page]. Orbital towns scored as wasteland, so the Traders Guild's bases came out tiny, and its numbers
   were drawn over the map in orbit. Our world rows must say what they do on each planet layer.
5. **Nothing drawn every frame for the whole world** [page, code]. Its labels are drawn on every frame of the world map; our radio rule
   already forbids that.
6. **Ask before replacing another mod's map generation** [page]. Players report its small-town map replacing Insectors' and insect
   hives' own base generation.

## The owner's answers

The four cards, answered on 6 Dec 2026 and taken out of `config/decisions.json`:

| Card | The owner's answer |
| --- | --- |
| `lm-first-slice` | **LM1, LM2 and LM11**, built in Framework 0.476.0 and Radio Framework 0.232.0 |
| `lm-weakened-defenders` | **"Absolutely", but probably not yet.** The owner points out we already patch in these areas, which may make the second form easier than this record says: look at our own patches on pawn generation and settlement defence before LM3 is built. **Looked into** below ("Before LM3"); asked again as `lm-weakened-with-lm3`, and the owner answered **"Go with your leans; build LM3 with fewer defenders"**: built in Framework 0.477.0 |
| `lm-rimpacts-weakened` | **Size it to what stands** (the same "Go with your leans"): nothing of ours touches RimPacts for it |
| `lm-land-quality` | **New worlds only, unless the player chooses otherwise in a setting**, with a plain caution of what may happen (a town may shrink or grow), "not blaringly strong", so it is not unexpected |
| `lm-storyteller-reach` | **Not at all, without a strong reason.** It is now a rule for all our RimWorld code (`src/AGENTS.md`: never override the storyteller's choices) |

The cards as they were asked, with the agent's lean:

| Card | Question | Lean [A] |
| --- | --- | --- |
| `lm-first-slice` | Which rows first? | **LM1, LM2 and LM11**: the home town, the true bearing and our fix, one slice |
| `lm-weakened-defenders` | Does a beaten raid also mean fewer defenders when you attack its town? | **Not yet**: what you learn and the radio savings first. Fewer defenders means patching the same pawn generation that Custom Base Framework and RimPacts patch |
| `lm-land-quality` | Should land quality shape drawn town sizes? | **New worlds only**, so no town changes size under the player |
| `lm-storyteller-reach` | How far may we go into the storyteller's choices (LM8, LM9)? | **Not at all**: origins and consequences only |

## Before LM3: where a town's defenders come from

Looked into on 6 Dec 2026, at the owner's word ("look into those patches for LM3"), and **built as described here** in Framework
0.477.0 (`TownLosses`, `TownLossPatches`). What it showed: **the
second form (fewer defenders) is much smaller than the card said**. It needs one narrow prefix, which works with Custom Base Framework's
patches and RimPacts' rather than against them.

### What makes a town's defenders

| Who builds the town | Where its defenders' size comes from | Read in |
| --- | --- | --- |
| The game | `GenStep_Settlement.ScatterAt` leaves `settlementPawnGroupPoints` empty, so `SymbolResolver_Settlement` takes 1150 to 1600 points | Assembly-CSharp 1.7, `RimWorld.BaseGen/SymbolResolver_Settlement.cs:10,58` |
| Vanilla Expanded Framework's custom towns | VEF's transpiler on `ScatterAt` only swaps in the faction's own layout; `KCSG.SymbolResolver_Settlement` reads the same points | VEF source, `KCSG/SymbolResolvers/SymbolResolver_Settlement.cs:84` |
| Custom Base Framework | Its own budget (each plan's `defenderPoints`), handed to `PawnGroupMakerUtility.GeneratePawns` with the town's tile and `inhabitants` set. **It also places a fixed garrison from its plans**, which no change to points touches | Its decompile, `Defenders.cs:211,1818-1825` (older than the installed build, whose metadata adds a prefix on `GeneratePawns`) |

The defenders are made **once, when the town's map is made**, that is, when the player arrives to attack or visit.

### The one place that reaches all three [A]

Every one of those builders ends in **`PawnGroupMakerUtility.GeneratePawns`** with the town's faction, its tile and `inhabitants`
set. A prefix there can lower `parms.points` by the town's recent losses. It would act **only while `MapGenerator.mapBeingGenerated`
belongs to that same town**, and never skip the method. It changes points, not pawns removed afterwards, so each builder still picks its
own kinds and weapons. RimPacts' four postfixes and Custom Base Framework's prefix on the same method then run as before (read with
`query-patches.py who`, 6 Dec 2026). Its cost is one static check per call outside map generation. Built so.

### What our own patches give it

| Our patch | What it teaches LM3 |
| --- | --- |
| `AmbushFactionPatch` (Framework.Vehicles, `Service/RoadDangers.cs:387`) | The shape: a prefix on the game's group-making code that answers with our value **only during our own moment**, and does nothing the rest of the time |
| `MapComponent_PhobosBaseDefenders` (`Visits/BaseDefenders.cs`) | Needs no change. It seats whoever the generation made, so fewer defenders simply means fewer in the trucks |
| `StrikeMemory` and `AssaultSizeRule` (Patches.Irbm) | The nearest precedent for LM3's record: a note per town in Framework's part store, kept by world object ID so removing the mod leaves no error, read within a window (15 days for a strike), with the sum in a game-free rule. LM3's record takes the same shape, in Framework. **A missile strike is a loss for a town too**: once LM3's record exists, IRBM's patches can write to it as an optional tie-in, as LM4's shot-down raiders will |

### One clash settled: RimPacts' ally assaults

RimPacts sizes an ally's assault to the defenders it counts standing. After a strike the owner chose the garrison from before
("the nuked town should face the squad it normally would", 7 Nov 2026), which is why `RimPactsAssaultSize` raises the count. A town
weakened by beaten raids would have fewer defenders, so an ally would send a smaller squad against it. **The agent's lean:** let
RimPacts see what stands. A smaller garrison facing a smaller squad gives the same odds, and the player's own attack still gets the
window. This is unlike a strike, where the town's people were cut down after RimPacts had counted them. **The owner chose it** (6 Dec
2026, "Go with your leans"), so nothing of ours touches RimPacts for it: it counts the thinner garrison as it finds it.

## Sources

- [Location Matters](https://steamcommunity.com/sharedfiles/filedetails/?id=3840582600), Black Phoenix, Steam Workshop; description and
  comments read 6 Dec 2026. Its shipped source, read the same day; nothing copied.
- Our own records: [A living region](../world/living-region.md) (LR1, LR28, LR29, slice 4), [Radar and air defence](../signals-and-defence/radar-and-air-defence.md)
  (RD7, RD10), [The over-the-horizon radar](radio-over-the-horizon.md).
