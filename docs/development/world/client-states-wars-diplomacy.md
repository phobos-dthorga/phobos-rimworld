# Client states, wars and diplomacy (12 Dec 2026)

**Status (30 Dec 2026):** mostly built. **Built:** client states and their works, a World War, the move off RimPacts, and wars of
your own (slices 1 to 4, 6); slice 7's first step (treaties, trust, the Diplomacy page), with passage. **Not built:** towns asking
to join (CS3), towns breaking away (CS7), the trade treaty's stock and verdict, tribute and slice 7's later steps, and DY6.
**Waits on:** the owner's go.

**Out of date below** (found by reading, 30 Dec 2026; mend each when you next work here, then take its line out):

- "Keep RimPacts on" under "Read this first": the owner's save made the move on 15 Dec 2026, and RimPacts is off there.
- "Not built: passage" in the opening: it is built.

**Where it came from:** the owner, 12 Dec 2026, asking how to replace RimPacts, then naming what they would miss without it: **"I would
missing warring with other factions, diplomacy, and most importantly, having client states."** [O] Then: **"Yes, write the design record,
client states first."** [O] It carries on the owner's plan of 9 Dec 2026 to retire RimPacts "as soon as ours becomes greater than it",
with "a migration module of some sort too" ([living-economy.md](living-economy.md), EC18 and EC19).

**Works for every town, not only clients,** and your own halls in a client's town are designed in [world industry](world-industry.md)
(17 Dec 2026).

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]**
read in the game's code, our code, another mod's code or the owner's save. Every figure marked [A] is a ballpark to tune in play.

## Read this first

- **Keep RimPacts on until ours does all three** (client states, wars, diplomacy) [A]. It is healthy: updated 11 Dec 2026, its author
  answering comments on 12 Dec, 22,116 subscribers [C, `workshop-research.py report`, 12 Dec 2026]. Retiring it is the owner's choice for
  design reasons (its dice), not because it is abandoned.
- **Never switch RimPacts off on the owner's save before the migration has run** [C]. The owner's client state, the **Ryūmon
  Protectorate**, is a faction made from RimPacts' own faction type (`Rpt_Puppet_Industrial`, "client union"), with six towns: Barracuda's
  Stream, Bluffhurst, Crockett, Orange Bringa, Toxo and Youko (save PG20). `query-save.py mods` says RimPacts "adds 3 factions to this
  world: removing it can break the save" (the Protectorate and two mercenary factions). With the faction type gone, the game would most
  likely drop the faction and its towns; read in code, not seen.
- **The owner's world is in a RimPacts World War** (since tick 47,760,001; living-economy.md). During one, RimPacts books captured towns as
  occupied rather than handed over. **The move asks the player whether to keep the World War or end it** [O, card 6]; keeping it needs a World War of ours (WR8).
- **Never switch RimPacts off mid-war without the move either** [C, slice 3]: RimPacts pins goodwill at +100 inside each bloc and -100
  across, and only it puts the pre-war figures back; occupied towns also keep their pre-war owner, with the occupier written only in
  RimPacts' own list ([slice 3's gotchas](#gotchas-first)).
- **One system at a time** [A]. Ours never runs client states, wars or treaties while RimPacts runs its own: two systems quietly
  disagreeing is the fault the living economy was designed to avoid. While RimPacts is on, ours reads it (as `FactionWars` already does)
  and the migration hands over.
- **Honest data, never dice** [O, the shared rule `external/phobos-modkit/rules/designs.md`]. RimPacts' client states are mostly not dice
  (founding, tiers, buildings and orders are rules and silver), but its wars are: every offensive is a weighted pick of a target and a
  `Rand.Chance(win)`, peace is a roll each quarter, alliances form and break at 30 and 40 in 100. Ours settles each from measured facts
  ([where randomness stays](#where-randomness-stays)).
- **The storyteller rule holds** (`src/AGENTS.md`). Client states, wars and treaties never add, size, swap or bring forward a threat to the
  colony. A war between other factions, or at a client's town, is the world's, not a raid on the player; a raid on the colony stays the
  storyteller's choice, and ours may only give it an origin ("they come from the war in the south").

## What RimPacts does today [C]

**wowgag's [[WG] RimPacts - Diplomacy Overhaul](https://steamcommunity.com/sharedfiles/filedetails/?id=3762723122)** (Steam Workshop).
Read in its decompiled build of 10 Dec 2026 (`.local/decompiled/RimPacts-1.7-2026-12-10`, summarised here in our own words; no code
copied) and its installed Defs. Its figures are wowgag's authored balance, not ours. No public source exists for it.

### Its client states ("puppet" in its code)

| What | How it works | Where |
| --- | --- | --- |
| **One at a time** | A single slot. A second can be founded only once the first has lost its last town | `puppetFaction`, `CanCreatePuppet` |
| **Founding** | Needs the research "puppet statecraft" (3,000, industrial, after microelectronics), the "Faction dynamics" setting, a town of the player's, and 3,000 silver. The player picks an empty tile 5 to 20 tiles from one of their towns; a new faction is made from its tribal client type, with one town | `CreatePuppet`, `PuppetTileValid`, setting `puppetMaxTiles` 20 |
| **Other ways in** | Some race-scenario events make one from a captured town | `N6PuppetBypass` |
| **A new faction, held fast** | Every day its goodwill and trust are set back to 100, the player's ideology is put on it, and five treaties are signed with no end (non-aggression, defence, trade, passage, alliance). It cannot be dissolved, rebel, join a civil war, or be attacked by the player | `EnsurePuppetRelation`, `SignPuppetTreaties`, `Patch_PuppetUnattackable` |
| **The leader** | A generated stand-in, or one of the player's colonists sent as an envoy, who stays at least a quarter. **Without the colonist it is "headless"**: most orders are refused, every attack on it wins, and its quarterly events stop | `SendPuppetLeader`, `PuppetLeaderRequired`, `puppetHeadless` |
| **Tiers** | Tribal, medieval, industrial, spacer, ultra. To rise: pay to unlock the next step (1,000, 2,500, 5,000, 10,000 silver; 5 days; research for the top three) and hold enough towns (2, 3, 5, 8, or a share of the median faction's towns). **Rising swaps the faction's type** to the next client type, on the live faction | `PuppetNodeCost`, `PuppetTierNeed`, `ApplyPuppetTier` |
| **Growth** | Mostly from the player's conquests: **once a client exists, every NPC town the player's side beats is handed to it** instead of falling. It never settles on its own; the player trains settlers (1,000 silver, 15 days each, tier + 1 in its whole life) and places each town | `TryPuppetCapture`, `FoundPuppetSettlement` |
| **Works** | Seven abstract buildings, not on any map: labour office, barracks (more troops when it sends aid), fortress (stronger defence), immigration bureau, arsenal (better troops), general staff (better attacks), transport ministry (cheaper roads). Paid in silver, built in days; four slots | `RptPuppetBuildingDef`, `PuppetPowerSlotMax` |
| **Orders** | Declare war on a bordering faction; order an attack on a town; a stance (default, passive, expansionist); which factions it may attack; labour tribute (a worker for 5 days); up to three policies (conscription, arms aid, border watch, trade control, roads, and others) | `DeclarePuppetWar`, `OrderPuppetAttack`, `puppetStance`, `ImpvPuppetPolicyOn` |
| **Its events** | Eleven quarterly events (a governor's report, a festival, a border rival, a jealous ally), each a roll at 8 to 20 in 100 | `ImpvPuppetQuarter` |
| **In wars** | Joins every war the player declares; its own wars score deeds and end at ±100 or by a peace roll; it counts as a great power for World Wars at spacer tier | `JoinPuppetToPlayerWar`, `TryPuppetPeace` |
| **Its window** | A section on RimPacts' tab, and a manager window: Manage, Culture, Buildings, Policies, Targets | `Window_RptPuppet` |

### Its wars and diplomacy, in short

- **NPC wars** start each quarter by a weighted pick of attacker and target, up to a cap; each war gets a number of offensives drawn from a
  Poisson spread, each on a picked town, each won by `Rand.Chance` of a chance built from tech, power and support, then razed or captured
  by a second roll. Peace is a quarterly roll (20 in 100, more later). Absorption takes a beaten faction once it is down to a quarter of
  its towns.
- **The player's wars** need a cause (a refused ultimatum, a spy's find); a war score from real deeds (a town taken +18, a defence won +5)
  ends the war at ±100 and sets the terms. The score's drift uses no dice; the foe's acceptance of peace does.
- **World Wars** come when recessions have lasted, two great powers exist and ten years have passed, by a roll that grows each quarter;
  two blocs are formed by strength, with no dice; towns are occupied, a peace conference shares out the losers' towns.
- **Treaties** exist only between the player and a faction: non-aggression, trade, passage, defence, alliance, tribute (both ways), trade
  protection. **Signing uses no dice**: trust and goodwill thresholds. NPC offers, defence calls and revolts are rolls.
- **Embargoes** build an economic pressure from measured ties (routes, monopolies, treaties) and the target's tech, with no dice.
- **Also there:** courts with named members, hegemons and coalitions, notoriety, new factions and towns, secession, civil wars, spies.
  The owner named none of these; they are left for later ([DY6](#d-diplomacy-directions-dy1-to-dy6)).
- **Cost** [C]: one daily block (spread over frames with an 8 ms budget), one quarterly block of 18 steps, a 250-tick gate for pending
  conquests. The daily and quarterly scans over every town are its heavy part.

### Ours already [C]

| Piece | What it gives this design |
| --- | --- |
| `FactionWars` (Framework 0.461.0) | Who is at war with whom: RimPacts' list where it runs, the game's hostility otherwise. **The seam ours plugs into** |
| `TownOwners` (LR30) | Sees a town change hands, and what that does on the air |
| `TownKinds` (LR28) | A town's kind and size: how many people make, fight and buy |
| `TownSavings` (LR29), `MarketMemory` | A town's money and the colony's trade with it, measured |
| The living economy (EC1 to EC7, built) | Each town's output and its verdict (hard times, ordinary, boom), measured |
| Ground traffic (LR32 to LR38), traffic at sea (LR39 to LR45) | Caravans and ships really moving between towns, robbed or met |
| [Help at a friendly town](../archive/town-help-by-radio.md), [help by radio and favours](../archive/radio-help-and-favours.md) | Towns that call the colony, and favours owed both ways |
| The colony gazette, the Ledger's Almanac | Where the colony reads what happened |
| `StoryMercy` | The storyteller's own measure, for anything that must follow its pace |

## The rows

Each row answers the four questions of the shared design rules: what it **lets** the player do, what it **stops**, what it **changes**,
and what else **notices** it.

### A. Client states (CS1 to CS15)

| Row | What | The four questions | Cost |
| --- | --- | --- | --- |
| CS1 | **Several client states, not one** [O, card 1]. Each is its own faction, with its own towns, governor and loyalty. No fixed limit: what holds them back is honest, each needs a governor (CS4) and its loyalty is harder to keep the more the colony asks of all of them (CS5) | **Lets** a colony build a real sphere. **Stops** a single slot being the ceiling. **Changes** expansion from "found one" to "hold many". **Noticed by** other factions, wary of a colony with many clients (DY2) | Per client: one daily look (CS5) |
| CS2 | **Founded by the colony** [O, card 2]. A founding party goes out to an empty tile: real people (colonists who leave for good, or recruits, prisoners who agreed, refugees taken in) and real goods carried there (a founding kit of food, tools, building stuff, a radio set if it should talk to you). No silver price. The research gate stays (the ideas of running a state) | **Lets** a colony plant a town where it wants one. **Stops** a client appearing from a payment. **Changes** who is worth recruiting. **Noticed by** the colony (people gone), the new town on the map, the gazette | Once, at founding |
| CS3 | **A town that asks to join** [O, card 2]. A town whose measured ties to the colony are strong (trade by value, gifts, help sent when it called, a shared enemy) and whose own faction fails it (beaten in war, in hard times by the economy's verdict while the colony prospers, cut off by roads lost) may ask to become the colony's client. **It asks; the colony chooses.** Its old faction takes it as a loss (goodwill, possibly war) | **Lets** good neighbourliness grow into a sphere. **Stops** clients coming only from conquest. **Changes** what help and trade are worth. **Noticed by** its old faction, the radio (the request comes by radio where the town has a set), the gazette | One check per town with ties, weekly |
| CS4 | **Taken in war** [C, as RimPacts; O, card 2]. A town the colony's side beats can be handed to a client instead of falling, as RimPacts does today. With several clients, the nearest one takes it, or the player chooses | **Lets** conquest build the sphere. **Noticed by** the town's old faction, the region's wars | At the battle's end |
| CS5 | **A governor, a real person** [O, card 7]. Each client has a governor: one of the colony's people sent there, or a local leader. **Without a colonist it still works**, unlike RimPacts' "headless" client, but a local leader has their own mind (their traits and the town's mood set how far they follow the colony). A colonist governor's skills matter: Social for loyalty, Intellectual for growth (CS8), Construction for works (CS9), Shooting or Melee for its defence | **Lets** a colonist's career matter at the world's scale. **Stops** the client being a menu with no face. **Changes** who the colony can spare. **Noticed by** the colony (a person away for seasons), the client's towns, its radio voice (the governor is who answers) | Read when asked; no tick |
| CS6 | **Loyalty, measured, never pinned** [O, card 3]. One figure per client, from parts shown on its page: **protection** (calls for help answered or ignored, CS11), **burden** (what was asked, against what it makes, CS10), **prosperity** (the economy's verdict for its towns), **kinship** (shared ideology, the governor's Social), **the colony's name** (towns the colony razed, promises broken, DY2) and **time** (old ties hold better). Each part is a saved running figure, moved when its fact happens | **Lets** the player see why a client is restless and mend it. **Stops** loyalty being free. **Changes** how hard a colony can lean on its clients. **Noticed by** the client's governor and voice on the radio, the gazette ("unrest in Toxo"), its rivals | Each part moved by its event; one daily sum per client |
| CS7 | **Breaking away** [O, card 3]. Low loyalty first shows as warnings (the governor's reports), then smaller levies and slower works, then a demand for more say, then a break: the client becomes an independent faction, goodwill set by how it was treated. **Risk: moderate** [O, card 3]: the player can lose a whole client, but only after seasons of warnings they can read and answer. So its setting starts on ("Client states may break away"). Also a **grant of independence** by the player, which RimPacts lacks: the client goes free as a friend | **Lets** neglect have a cost and freedom be a gift. **Stops** a sphere held for nothing. **Changes** the late game: clients to keep, not collect. **Noticed by** the world (a new faction), the gazette, the radio | A step at most once a quadrum per client |
| CS8 | **Rising in tiers by what it has** [A]. Tribal to ultra as RimPacts, but by real measures: towns and people held (`TownKinds`), what it makes (the economy's output) and **what it has learned**: research the colony shares (by radio or by books and data carried there), parts and machines delivered. No unlock fee. Rising swaps its faction type, as RimPacts does on the live faction today [C], to a client type of ours for that tier, so its people and gear follow | **Lets** the colony lift a client up. **Stops** tiers bought with silver. **Changes** what shared research and trade goods are for. **Noticed by** the client's people (better gear, better sets), its enemies (it fights better), the radio (its towns' sets improve, LR3) | One daily check per client; the swap rare |
| CS9 | **Works in its towns** [A]. RimPacts' seven works in a form of ours: barracks, fortress, arsenal, roads office, immigration office, workshop, **and ours: a radio station, a landing field and a harbour**. Each is built by the client's own people from goods it has or the colony sends, takes days by its labour, and is shown on the town's card (and on the world map where its icon can show it, under the shared rule that a picture never shows what is not there). A landing field keeps fuel for the colony's aircraft, as RimPacts' shuttle stock does; a radio station gives the client a voice (LR1); roads speed ground traffic (LR32) | **Lets** the player build up the sphere's reach. **Stops** works from silver alone. **Changes** where the colony's aircraft and boats can go. **Noticed by** aircraft, boats, caravans and radios that use them | A work's days counted daily |
| CS10 | **What the colony can ask** [A]. Levies of fighters (real pawns, numbers from its people and barracks; those who die are gone from its towns and its loyalty); workers for a while; **goods from what it really makes**, never silver from nothing; an attack on a town; to hold back from a faction; to settle new ground; landing rights. Each ask moves the burden part of loyalty (CS6) | **Lets** the sphere help the colony. **Stops** free troops and free silver. **Changes** what a strong client is worth. **Noticed by** its towns (fewer people, fewer goods), loyalty, the gazette | When asked |
| CS11 | **What a client asks of the colony** [A]. When one of its towns is attacked in the region's wars, or in hard times, it calls: by radio where it has a set, by a rider or letter where it does not (slower). The colony may send people, vehicles, aircraft, goods. **Answering raises protection; ignoring lowers it.** The fight is at the client's town; going there is the player's choice, never a threat sent to the colony | **Lets** loyalty be earned. **Stops** a client being only a source. **Changes** why the colony keeps aircraft and radio watch. **Noticed by** the client, its attacker, the gazette, the radio log | When it happens |
| CS12 | **Orders travel** [O, card 4]. An order reaches a client by radio if it has a set the colony can reach (our radio links, LR1), or by courier or caravan otherwise (its real travel time). A client the colony cannot reach acts on its governor's judgement | **Lets** radio links matter at the world's scale. **Stops** instant command over a continent. **Changes** where the colony builds masts and relays. **Noticed by** the radio log, the governor | One link check per order |
| CS13 | **Its page** [A]. A window of ours (the UI kit): Overview (loyalty and its parts, with **graphs over time**, as the owner asked for the economy), Towns, Governor, Works, Asks (both ways), Wars. Every button stays in view, greyed with its reason, when it cannot be used now (the shared rule) | **Lets** the player read a client at a glance. **Noticed by** the player | Drawn only when open |
| CS14 | **Its end** [A]. A client ends when it has lost its last town, or breaks away (CS7), or is granted independence. Its people do not vanish: a beaten client's towns go to whoever took them, as `TownOwners` already follows | **Noticed by** the world, the gazette | Once |
| CS15 | **What its people see, they keep to themselves** [O, 24 Dec 2026; the figures A]. The owner, playing with Silence the Witnesses (Metinuas), lost 15 goodwill with the Protectorate when a visitor of its saw a skull: clients would be "much more willing to go along with your atrocities being under your thumb and rule". With that mod, a client above the loyalty at which it stops giving what is asked (20, CS10) is no witness to what the colony did to others, and forgives part of what was done to its own, up to three quarters at loyalty 100. At 20 or below it talks as anyone would. The line is the asks' own, not the half that war needs (WA11): the owner's Protectorate stood at 32 [C, PG9] | **Lets** a loyal sphere be a safe place to be seen. **Stops** a client telling on its protector. **Changes** what loyalty is worth. **Noticed by** its page, which says whether it keeps quiet; other factions' visitors are untouched. **Built, Signals and Society 0.554.0** (`ClientWitnesses`) | At a crime, and at that mod's own looks for evidence |

### B. Moving a save off RimPacts (MV1 to MV7)

The owner's "migration module", for players "who wish to migrate from RimPacts and to our own mod(s)" [O, 9 Dec 2026]. Run once per
save, **while RimPacts is still on**, then the player saves and switches RimPacts off.

| Row | What | The four questions | Cost |
| --- | --- | --- | --- |
| MV1 | **A look first** [A]. Before anything moves, a report of what would: each client, its towns, governor, tier, works; each war, truce and treaty; what is lost (below). The same report as a Companion page, from the save (dropped by the owner, 15 Dec 2026: their save had already moved) | **Lets** the player see the move before making it. **Stops** a surprise. **Noticed by** the player | Once |
| MV2 | **Client states change type** [A]. Each RimPacts client faction has its type changed in place to ours for its tier (as RimPacts itself swaps types on a live faction), so its towns, people and number stay. The Protectorate keeps its name, colour and six towns | **Stops** the faction and its towns vanishing when RimPacts goes. **Noticed by** the world map (same towns), `TownOwners` (no change of owner) | Once |
| MV3 | **What carries across** [A]. Tier, governor (the colonist sent, or the stand-in as a local leader), settlers waiting (as people ready to found, CS2), works mapped by kind (**the owner's cards of 13 Dec 2026**, [slice 4](#slice-4-the-owners-answers-13-dec-2026): barracks to barracks, immigration bureau to immigration office, transport ministry to roads office, one town a level, the largest first; the fortress, arsenal, labour office and general staff have no form of ours and their silver comes back to the colony), loyalty starting high, for a client RimPacts held at 100 | **Lets** the owner keep what they built. **Noticed by** the client's page | Once |
| MV4 | **Wars, truces, alliances and treaties** [A]: who is at war with whom, truces and their end, alliances, and the player's treaties with their expiry, read as plain facts and rebuilt in ours (EC19, widened). RimPacts' scores, plans and quarterly timers are not carried: ours measures afresh | **Stops** a migration making a world at war look peaceful (EC19). **Noticed by** `FactionWars`, the region's wars | Once |
| MV5 | **A World War: the player chooses** [O, card 6: "A choice is presented to the player as to whether preserve or end the world war in the merger"]. The look (MV1) asks. **Keep it**: its two blocs, their members, the player's side and every occupied town are carried into ours (WR8), and it goes on under our rules. **End it**: a ceasefire on present lines, each occupied town going to its occupier, the wars between the blocs ending in truces. Neither is chosen for the player. **Since slice 3's card 5** [O]: towns the player's own faction holds go through WW7's window (to a client, an ally, or back), never to the player's faction, and a client's own towns held by the enemy go back to it. **Either way the move reads RimPacts' occupation list (`wwOccupier`), not the towns' owners, and carries its kept pre-war goodwill** (113 pairs in PG21) | **Lets** a player keep the war their story is in, or close it. **Noticed by** every faction in the blocs, the gazette | Once |
| MV6 | **Its marks on people** [C, PG20]: RimPacts' health conditions on pawns (facility benefits 159, war footing 100, war staff 99, a rising nation's vigour 32, weather tolerance 21, war measures 9, company officer 5) are taken off cleanly, so the game does not drop them with errors. **Its two mercenary factions** (hired mercenaries, an industrial mercenary company) have no form of ours: the look (MV1) names them, and their people go home first | **Stops** a log storm after RimPacts goes. **Noticed by** the player (named in the look) | Once |
| MV7 | **A check afterwards** [A]: `query-save.py checks` gains a check that no faction's type is missing, and `query-save.py mods` should then say RimPacts adds no factions. **Risk of the whole move: high** [A]: a fault could lose a faction at once. So it is the player's choice, never automatic, with the look first and a save before | **Noticed by** the gate's save checks | Once |

### C. Wars (directions; WR1 to WR8)

To be designed in full after the client states. The shape [A]:

| Row | What |
| --- | --- |
| WR1 | **A war list of ours**: `FactionWars` gains our own list, used when RimPacts is absent; the game's hostility stays the fallback |
| WR2 | **Wars from causes**: a tension figure per pair of neighbouring factions, from facts: borders pressing (towns near each other), hunger beside plenty (the economy's verdicts), old losses (towns taken, by `TownOwners`), ideology at odds, raids on each other's caravans (LR37). War when tension passes a line and the side that would start it is strong enough to hope |
| WR3 | **Fought by strength, not a coin** [A]: an attack on a town is settled by measured strength (people by town size, tech, garrison and fortress, what its towns make to keep it going, the distance and roads between, the season and weather), and when the sides are close, **a siege that lasts** instead of a roll. A battle the player joins is played on the map, as now |
| WR4 | **Ending from exhaustion**: losses and hard times measured; peace when a side's cost passes what it could gain; a truce after |
| WR5 | **The player's wars**: a cause needed, as RimPacts; a war score from real deeds (RimPacts' already uses no dice, and its shape is kept); terms from the score |
| WR6 | **Felt on the radio**: the living region's beats ([LR17 to LR19](living-region.md#d-in-tune-with-the-storyteller)): tension, flights stopping, strikes, people on the road, truces |
| WR7 | **Clients in the wars**: they join the colony's wars where loyal and able (CS6), fight their own, and call for help (CS11) |
| WR8 | **Alliances of many** (World Wars in a form of ours): blocs from alliances that already exist, never formed by a roll. **Needed before the move off RimPacts** [O, card 6]: a kept World War (MV5) must carry on in ours, so at least its blocs, who controls each occupied town, and how a bloc's war ends (by exhaustion, WR4, rather than a share of towns alone). How a new World War begins in ours is designed with it |

### D. Diplomacy (directions; DY1 to DY6)

| Row | What |
| --- | --- |
| DY1 | **Treaties** of ours: non-aggression, trade, passage, defence, alliance. Signed by trust and goodwill thresholds, as RimPacts (which uses no dice there); **talks happen over the radio desk** where a link exists, or by an envoy, a real pawn, where it does not |
| DY2 | **Trust from kept promises**: a treaty kept adds; one broken takes, and others hear of it by radio and the gazette |
| DY3 | **Offers from need**: a faction offers trade when it is short of what the colony makes, defence when a neighbour presses it, never at random |
| DY4 | **Embargo**: RimPacts' pressure from measured ties is already honest; ours reads the economy's real trade with that faction |
| DY5 | **Corridors and truces through the colony** (LR26, LR27): one side asks to pass over; a truce is made at the colony's radio desk |
| DY1 to DY5 | **Reviewed by card, 14 Dec 2026**: [slice 7](#slice-7-diplomacy-a-design-review-14-dec-2026), rows DP1 to DP14 |
| DY6 | **Left for later**: courts, hegemons, coalitions, notoriety, spies, civil wars. The owner named none of them; each waits for their word. **Courts and civil wars are opened as sketches only** (the owner's answer to card `gn-courts`, 29 Dec 2026; [D'thorga Genomes](../medical/genomes.md), GN64 to GN75): nothing of them is planned or built without a later word |

## Where randomness stays

| What | Why it stays |
| --- | --- |
| A battle the player fights on a map | It is the game's own combat |
| Names of new towns, factions and people; a generated local leader | The game's generators; a name carries no consequence |
| Who a levy's fighters are (their kind is from the client's tier; the person is generated) | The game holds no person until one is made |

Nothing else here rolls. Where RimPacts rolls (offensives, peace, alliances, events, offers, revolts), ours has a measured cause above.

## Settings, with their risk

| Setting [A] | Risk and why | Default |
| --- | --- | --- |
| Client states may break away (CS7) | **Moderate**: a whole client can be lost, but only after seasons of readable warnings | On |
| Towns may ask to join (CS3) | **Low**: the colony chooses; the old faction's anger is told before the choice | On |
| How warlike the world is (WA13) [O] | **Moderate at Restless**: more wars, and more who may declare on the colony; each choice explained | Grudges and hard borders (0.5) |
| Wars may begin among the world's factions (WA13) | **Low**: changes the world around the colony, never its homes | On |
| Factions may declare war on the colony (WA13) [O, card 3] | **Moderate**: a wronged faction turns hostile with a cause; raids stay the storyteller's | On |
| Moving from RimPacts (MV) | **High**: a fault could lose a faction at once | Not a setting: a one-off choice, never automatic, with a look first |

## Cost [A]

The radio framework's first rule is performance; this design states its cost before it is built.

- **Per client, once a day**: one sum of its loyalty parts, one tier check, its works' days. A handful of clients: microseconds.
- **Loyalty parts**: moved by their event (a call answered, a levy taken, a verdict turned), never by a scan.
- **Towns asking to join (CS3)**: once a week, only towns with measured ties to the colony (a few dozen of about 480).
- **Wars (later)**: tension per pair of neighbouring factions once a quadrum; an attack settled once, by figures already kept (town
  size, output). Nothing per tick, nothing per frame.
- **Measured before and after with `perf.py`** on the owner's colony when built (ask first).

## The owner's answers (12 Dec 2026)

Asked on the Decisions page; answered in the session: "Otherwise, I agree with your leans ^ ^" [O].

| Card | Question | Answer |
| --- | --- | --- |
| 1, `cs-how-many` | One client state, or several? | **Several** (the lean): no fixed limit; governors and loyalty hold a sphere back (CS1) |
| 2, `cs-born` | How can one come to be? | **Founded, asking to join, or taken in war** (the lean; CS2 to CS4) |
| 3, `cs-loyalty` | How does loyalty work? | **Measured, and it can break away** (the lean): its own setting, on by default, risk moderate; independence can be granted (CS6, CS7) |
| 4, `cs-orders-travel` | Do orders travel? | **By radio or courier** (the lean; CS12) |
| 5, `cs-home` | Which mod holds it? | **The Radio Framework** (the lean), beside the living region and economy it reads |
| 6, `mv-world-war` | The move during a World War? | **"A choice is presented to the player as to whether preserve or end the world war in the merger"**, in the owner's own words, over both offered options (wait, or a ceasefire). So MV5 asks, and WR8 moves before the move (below) |
| 7, `cs-governor` | Must a governor be a colonist? | **No: a local leader works, a colonist is better** (the lean; CS5) |

## Slice 1: the owner's answers (12 Dec 2026)

Asked by card in the session, before slice 1 was built ("Go for slice 1, client states of our own" [O]).

| Question | Options offered | Answer |
| --- | --- | --- |
| A setting? | On by default; off by default; no setting | **"Create a setting for enabling/disabling client states, temporary if need be, and I'll load temporary games with this while we do tests."** [O] Built on, as **Client states** |
| How is a town founded? | A caravan's button on empty ground (as the game's own Settle); a window that picks the tile and party, who then travel there | **"Both methods suggested by you ^ ^"** [O] |
| How do asked goods and people come? | The colony's caravan collects them at the client town; the client's own caravan brings them | **"Both again ^ ^"** [O] |
| The research? | Medieval, 1,200, no prerequisite (the lean); industrial, after Electricity; none | **"Medieval, 1,200 (Recommended)"** [O]: **Statecraft** |

## Slice 1 as built (Radio Framework 0.408.0)

What differs from the rows above, or settles what they left open. Every figure is the agent's [A] ballpark in `ClientFigures` on the
radio's rules Def, for the owner to tune; the rules are `src/PhobosRadio/Rules/ClientStateRule.cs`, with 28 tests.

- **Founding (CS2).** At least 2 stay; food for 15 days each at the game's 1.6 nutrition a day; 150 pieces of anything the game builds a
  wall of. The kit is used up there, never turned into silver. Those who stay leave the colony for the client's faction; a governor stays
  as the colony's own, kept in the world while they govern. A new client is a faction made as the game makes one, of the lowest tier, with
  the colony's own primary ideology [A], goodwill raised to 100 with the colony, and the game's 0 with everyone else [A]. Recruits,
  prisoners who agreed and refugees (CS2's other founders) are not offered yet: colonists only (slaves included).
- **The Ledger's way** plans the founding (tile, party, governor, client, names), then opens the game's caravan window with its route set;
  a caravan of the colony's that holds the whole party and stands still on the tile founds it at the next hour, or is told once what is
  missing.
- **Loyalty (CS6)** is summed each day from what the game holds now, rather than as saved running parts: base 50; burden −40 for a whole
  year's output asked (to −80 at twice), each person lent counted as a year of the economy's output a person (40 silver); prosperity +8 and
  −12 a town by the economy's verdict, as a share; kinship +10 for the same ideology and +1 a governor's Social point; name 0.15 a goodwill
  point and −5 a town razed in two years (−20 at most); time +3 a year (+15 at most). Protection waits for CS11. **Breaking away (CS7) is
  not built**: a disloyal client only gives nothing.
- **Asks (CS10)**: goods (up to half a year's output at full loyalty, nothing at 20 or below) and people (up to a tenth), from the town
  nearest the colony. Goods are made at hand-over from a per-tier list, shared evenly by value (`ClientStateRule.Split`); people are made as
  the game makes the faction's members, lent ones joining the colony and counted out of their town. Brought: an hour a world tile, by
  straight distance [A, a simplification]; a visitor hands the goods over with the game's own gift. Levies of fighters, attacks, holding
  back and landing rights are not built.
- **Taken in battle (CS4)**: a prefix on the game's defeat check, which hands the town and its map's buildings to the nearest client and keeps
  the game's thanks from the town's enemies; it stands down with the setting off, RimPacts installed, or no client. Its people are the
  town's drawn people. **Hand on** gives it to another client afterwards. **Since Radio 0.409.0 a letter asks at the battle's end**, on the
  owner's answer "Ask each time": which client takes it, or raze it (below).
- **Tiers (CS8)**: five faction types of ours, `PhobosRadio_ClientTribe` to `PhobosRadio_ClientFederation`, swapped on the live faction. Needs
  [A]: ../realm 1 town, 30 people, 30 days taught, Smithing; state 2, 120, 90, Electricity; commonwealth 3, 400, 240, Fabrication; federation
  5, 1,000, 600, advanced fabrication. Teaching is a colonist governor's alone: one a day, plus a quarter per Intellectual point. Spacer and
  ultra clients still use the outlanders' kinds of people [A, a simplification]. People grow each quadrum, 2%, 1% or none by the
  economy's verdict for the town.
- **Its page (CS13)** is a Ledger page (D'thorga Framework's `LedgerPages`), not a window of its own: the list, loyalty by parts with a graph
  over quadrums, towns, governor, tier and its needs, asks and people lent. Works and wars wait for their slices.
- **Its end (CS14)**: a client with no towns is dropped from the list at the next day, its governor coming home (it waits while there is no
  way in). The faction stays in the world, as the game leaves a beaten faction.
- **Cost, measured by reading, not recorded yet**: nothing per tick; an hourly look at plans and deliveries; a daily pass per client over the
  world's towns (a few hundred) and its own; a quadrum pass for growth. The page reads the daily figures. A recording waits for the owner's
  temporary game.
- **For a next game** (the shared rule): the rules are game-free; what a next game needs is its own faction types, founding and capture hooks.

**CS4 asks since Radio Framework 0.409.0** (the owner's answer to the card *What happens to a beaten town*, 12 Dec 2026: "Ask each
time", the agent's lean). Beating a town with a client brings a letter: each client that could take it, nearest first, or **Raze it**,
which runs the game's own razing. The game's razing waits while the letter stands (the town's own tick keeps calling the defeat check, and the
prefix skips it while a letter for that town is in the stack). Agent's choices, for the owner to revise: the letter cannot be dismissed with a
right click, since a dismissed question would only be asked again at once; and a town whose map is left before the answer stays its old
faction's, as if not beaten, rather than being razed or taken unasked.

## Slice 2: the owner's answers (12 Dec 2026)

The owner gave the word for slice 2 ("go for Slice #2") and answered four cards in the session:

- **What a client town calls about (CS11)**: "What already happens" (the agent's lean): a strike in the region's air war and the economy's hard
  times. Ground attacks join with the wars slices.
- **How a call is answered**: "Both? But for by radio only, we could have a client town themselves send out a trader to do the pickup, based on
  systems we already have in-place or are currently planning." So: anything the colony brings there is the full answer, and by radio the client's
  own carrier fetches it. The carrier's half credit is the agent's default [A], for the owner to revise.
- **Which works (CS9)**: "Five with real effects" (the lean): radio station, workshop, immigration office, roads office, barracks. Fortress,
  arsenal, landing field and harbour wait for wars, aircraft and boats.
- **Which orders travel, and how (CS12)**: "All orders; a rider" (the lean).

## Slice 2 as built (Radio Framework 0.411.0)

Built on the owner's word of 12 Dec 2026, with D'thorga Framework 0.628.0 (the rules). Rows 2346 to 2351. Code: `src/PhobosRadio/Services/ClientStates/`
(`ClientOrders.cs`, `ClientWorks.cs`, `ClientCalls.cs`), rules in `src/PhobosRadio/Rules/ClientStateRule.cs` (seven new tests).

- **Orders (CS12)**: `ClientOrders.Send` gives an order by radio where `RadioDiplomacy.InReach` holds a town of the client's faction for one of
  the colony's homes (the region's own reach, kept about an hour), said by the best colonist at a desk (`RadioDeskCall`, the radio's rule);
  otherwise a rider takes it, 1,250 ticks a tile [A], about twice a caravan's pace, faster on a roads office. An order is weighed again when it
  arrives, and the colony is told if it no longer can be done. Orders by rider are saved; one by radio is the desk errand's until said.
- **Works (CS9)**: five `PhobosClientWorkDef`s, so a pack of Defs can add or tune them. Each is paid in silver from the goods the client could
  still give this year (counted apart from the burden, [A]: it is the client's own investment) and built by a tenth of the town's people [A],
  each giving a person-day a day. Works are kept by town in the store, so a town handed on keeps them. Effects, each read where its figure is
  worked out: the workshop multiplies the town's output (and so the goods that can be asked), the immigration office adds to its quadrum's
  growth, the roads office shortens its caravans', riders' and carriers' time, the barracks add to the people it lends, and the radio station
  puts up what the town lacks, up to a set that talks (`TownSavings.StationBuilt`), which is what lets orders go by radio. Figures in the
  Defs, all [A].
- **Calls (CS11)**: a strike on a client town in the region's air war (`SkyCrossfire`) makes the client's call for medicine instead of the
  plea any town makes, so one event gives one letter; a client town in hard times calls for 5 days' food, at most every 30 days [A]. Heard at
  once by radio, else when its rider arrives. 15 days to answer [A]. Anything given at the town counts, through the one place that sees things
  reach a town (`TownSavings.WithoutSets`: a caravan's gift, drop pods, a vehicle's or aircraft's gift), plus a caravan's **Bring help**; things
  sold do not [A]. The carrier answer is radio only, and refused when the carrier would arrive after the call's time: the carrier comes as a
  visitor, and the colony hands the goods over from storage into their packs. Each call answered (1, or 0.5 fetched) or ignored (-1) is kept for
  two years and summed into the protection part of loyalty.
- **What a next game would need**: the rules are game-free; the radio reach, the desk call and the town hooks are RimWorld's and this
  repository's.

## Slice 3: a World War of ours, designed (12 Dec 2026)

The owner's go: "Yes, go ahead with step 1" [O], to read RimPacts' World War and the owner's save, then write this design. Rows WW1 to
WW12 fill in [WR8](#c-wars-directions-wr1-to-wr8) and the part of [WR1](#c-wars-directions-wr1-to-wr8) it needs. **Nothing here is
built.** The owner's answers are [below](#slice-3-the-owners-answers-12-dec-2026).

### Gotchas first

- **In a RimPacts World War a captured town keeps its owner** [C]. The capture writes the town into RimPacts' own list of who
  occupies it (`wwOccupier`, town ID to faction) and rebuilds its map with the occupier in charge; the town's `Faction` never
  changes (`WorldWarNoteCapture`, `WorldComponent_RimPacts.cs:339320`; the Toxo session's finding, `Patch_RptHeldMapOwner`). **So
  every system of ours that asks a town's owner today sees the pre-war owner of 157 occupied towns** (the economy, `TownOwners`, the
  gazette, the radio). WW2 mends that while RimPacts still runs.
- **Switching RimPacts off mid-war would leave every bloc's goodwill pinned** [C]. When a World War begins, RimPacts sets goodwill to
  +100 inside each bloc and -100 across them, and keeps the pre-war figure of each pair it changed to put back at peace
  (`WorldWarApplyRelations`, line 345659; `WorldWarRestoreRelations`, line 345796). The owner's save holds 113 such pairs (58 were
  hostile before the war, 52 neutral, 3 allied). With RimPacts gone, nothing would ever put them back. So the move (MV4, MV5) must
  carry that list across, whether the war is kept or ended.
- **A RimPacts World War has one way to end**: a bloc holding 90% of the other bloc's towns from the outbreak
  (`WorldWarWinTarget`, line 337547), then a peace conference. No exhaustion, no time limit, no separate peace. The owner's war has run
  378 days (6.3 years) and is about halfway to that line for the owner's side (below).
- **Its battles are dice** [C]: each offensive is one `Rand.Chance(win)` built from about thirty parts: tech, power, offices,
  mercenaries, arms, policies (`ResolveOffensiveInner`, line 329161). In a World War a won town is always captured, never razed.
- **Read in RimPacts' build of 12 Dec 2026** (archive `62b4d65f`, decompiled to the kit's cache), summarised in our own words.
  `assembly-archive.py compare` against the 9 Dec build found the World War nearly unchanged: it now also clears tribute ties when a
  war ends (`WorldWarClearTributeTies`), and five methods gained a line.

### What RimPacts' World War does [C]

| Stage | How it works | Dice? | Where |
| --- | --- | --- | --- |
| **Begins** | A setting on; no aftermath of the last one; recessions lasting (`wwRecessionPeakQuarters` against a required count); the player's client at industrial or above; two great powers; enough years gone. Then a prelude of days with letters, then the war | The trigger waits on conditions; the prelude's kind is picked | `WorldWarCanTrigger` 343157, `WorldWarBeginPrelude` 343291 |
| **Blocs** | The two strongest factions by power (ultra tech first, else spacer, else any) become the cores. Every other faction is dealt, tech level by tech level, to whichever side keeps strength even (within 15 in 100, at most four moves). **Existing alliances are not the basis**; the player is asked which side to take | No dice, but not from ties either | `WorldWarFormBlocs` 337969 |
| **Relations** | +100 inside a bloc, -100 across, the old figures kept to restore | No | `WorldWarApplyRelations` 345659 |
| **Battles** | Four to five a day across the world, each an offensive on a picked town, settled by one roll | **Yes** | `ResolveOffensiveInner` 329161 |
| **A capture** | The town goes into `wwOccupier`; the attacker scores; taking back one's own side's town clears the mark | No | `WorldWarNoteCapture` 339320 |
| **Victory** | A bloc holding 90% of the other's starting towns (or none left to take) | No | `WorldWarSideProgress` 337562 |
| **Peace conference** | The winners take turns buying the losers' towns with points from the war; what is left is handed round free; a loser left with no towns is wiped out; then the blocs' treaties and ledgers are cleared and relations restored (allies on the winning side kept at 60 or more, others at 20 or more) | No | `WorldWarConferenceStep` 342531, `WorldWarCloseConference` 342958 |
| **Around it** | Offices with named holders, war decisions, doctrine actions, quests, a "war tree", neutrality, ceasefires. The owner named none of these | Some | about 200 methods |

### The owner's World War in PG21 [C]

Read from the save's index (`query-save.py`), tick 70,456,774.

| What | Figure |
| --- | --- |
| Began | Tick 47,760,001: **378 days ago (6.3 years)** |
| **The Rim Accord** (side 1, core Filth Toxers) | 8 factions: Filth Toxers, The Cannibal Lineup, Wushwyttkin, Esdio, Anlium, Haaran Empire, Western Republic, The Red Expanse Pact. 230 towns at the outbreak |
| **The Red Horizon Bloc** (side 2, core The Fallen Empire) | 9 factions: The Fallen Empire, 688th Logistic Division, Mil'Tannek Coalition, Moinmoil, Hinistia, Eastern Republic, Thobel Nation, **House D'thorga** and the **Ryūmon Protectorate**. 233 towns at the outbreak |
| Occupied towns | **157**: the Red Horizon Bloc holds 105 of the Accord's, the Accord holds 52 of the Bloc's |
| **Held by House D'thorga** | **42 towns** (12 Esdio, 11 Haaran Empire, 8 Anlium, 7 Cannibal Lineup, 4 Red Expanse Pact) |
| **Held by the Protectorate** | **49 towns** (18 Cannibal Lineup, 14 Western Republic, 11 Haaran Empire, 3 Anlium, 2 Esdio, 1 Red Expanse Pact) |
| **The Protectorate's own towns occupied** | **2**: Crockett (by Filth Toxers) and Toxo (by The Cannibal Lineup) |
| Towards RimPacts' victory line | The Bloc about 105 of 207 needed (about half); the Accord about 52 of 210 |
| Captures so far | Filth Toxers 291, House D'thorga 167, the Protectorate 147; no other faction above 43 |
| Pre-war goodwill kept for peace | 113 pairs |

**What this means for the move** [A]: "End it" as MV5 is written (each occupied town to its occupier) would hand **42 towns to the
player's own faction**. In RimWorld that would make them player settlements, each a home with its own map to keep: far from what a
player wants, and heavy. It would also take Crockett and Toxo from the Protectorate. So MV5's terms are put to the owner again
(card 5).

### Slice 3's rows

Each row answers the four questions: what it **lets** the player do, what it **stops**, what it **changes**, and what else
**notices** it.

| Row | What | The four questions | Cost |
| --- | --- | --- | --- |
| WW1 | **A war list of ours** (WR1's part) [A]. A saved list of wars: the two sides, when it began, its cause, a truce's end. `FactionWars` reads ours when RimPacts is absent, RimPacts' while it runs (one system at a time); the game's hostility stays the fallback for factions on neither list | **Lets** our systems know who is really at war without RimPacts. **Stops** hostility alone standing for a war. **Changes** nothing while RimPacts runs. **Noticed by** everything that reads `FactionWars` today: the economy's war verdict, supply contracts, the living sky's strikes | A list of a few dozen pairs; read, not scanned |
| WW2 | **Who holds a town, apart from who owns it** [A]. One place, `TownHolders.Of(town)`: the occupier where there is one, else the owner. While RimPacts runs it reads RimPacts' list through the Toxo session's `RimPactsOccupation` (Radio 0.420.0); afterwards, our own saved list. **Every system of ours that means "who has this town now" asks it** (the economy's output and verdicts, `TownOwners`' change of hands, the gazette, radio voices, client levies) | **Lets** our world agree with what the map shows today, before any move. **Stops** 157 towns reading as their pre-war owner's. **Changes** where an occupied town's output and voice go. **Noticed by** the economy, the gazette ("Toxo held by the Cannibal Lineup"), the radio | A dictionary lookup per question |
| WW3 | **Blocs of ours** [A]. A bloc is a named alliance of many: its members, its leader (the core), its name, and the towns each member had at the outbreak. **Kept from RimPacts as they are** (names, members, the player's side, starting towns). A new bloc forms from ties that already exist (WW4), never by a roll and never dealt for balance | **Lets** a kept war carry its two sides whole. **Stops** a faction landing on a side against its own allies. **Changes** a World War from a mod's draw into the world's own alliances. **Noticed by** relations (WW8), clients (WW10), the gazette | Two small lists |
| WW4 | **How a new World War begins** (card 4) [A]. Lean: **it grows out of a war that is already there**. A war between two factions draws in each side's allies (alliance or defence treaty, or goodwill of 75 or more [A]) and the clients of each; when the two sides so drawn together hold **more than 40% of the world's towns** [A], it becomes a World War, with a prelude of days told by radio and the gazette. Checked once a quadrum. The player is asked to join a side or stay out (WW9) | **Lets** a World War come from causes the player watched build. **Stops** a world war from nowhere. **Changes** what a distant war means. **Noticed by** the radio (the prelude), the gazette, every faction drawn in | Once a quadrum, over the war list |
| WW5 | **How towns change hands in a kept war** (card 1) [A]. Lean: **fronts, settled by measured strength**, a small first part of WR3. A front is a pair of opposing towns within reach of each other (8 tiles [A]). Once a quadrum each front is weighed: people by town kind and size (`TownKinds`), tech, what its region makes (the economy's output), distance from its own side's towns, the season. **When one side is much stronger** (half again [A]) the town falls to it; when they are close, nothing changes that quadrum (a siege that holds). No roll. Battles the player or a client fights on a map count at once | **Lets** a kept war move without the player, honestly. **Stops** a war frozen for ever, and a war of dice. **Changes** what helping a front (goods, levies, aircraft) is worth. **Noticed by** `TownHolders` (WW2), the gazette, the radio, the economy (a fallen town's output) | Fronts are few (towns near an enemy); once a quadrum |
| WW6 | **How it ends: exhaustion** (card 2) [A]. Each bloc's weariness is measured, never rolled: the share of its starting towns the enemy holds, the share of its towns in hard times by the economy's verdict, and how long the war has run. **A bloc past its line asks for peace** (lean: half its starting towns lost, or two years with most of its towns in hard times [A]); **total victory at 90%**, as RimPacts, stays. When both blocs pass a lower line with no front moving for a year, a **ceasefire on present lines** | **Lets** a World War end the way wars do. **Stops** a war that only conquest can end. **Changes** what a blockade or a ruined harvest does to an enemy. **Noticed by** the gazette, the radio, both blocs | Once a quadrum, two figures per bloc |
| WW7 | **Peace terms** (card 3) [A]. Lean: **the winners keep what they hold, the losers give back what they hold**. Occupied towns of the losing bloc go to their occupier for good (the owner changes; `TownOwners` sees it); towns the losers held go back to their owners. **A town the player's own faction holds is never made a player settlement**: the player chooses for each, in one window listing them all, to hand it to a client (as CS4), give it to an ally in the bloc, or give it back. Truces of two years [A] between the blocs' members; pre-war goodwill restored as RimPacts does (WW8). No lot-buying conference | **Lets** a peace leave the map changed, and the player decide what their own conquests become. **Stops** dozens of new player homes appearing at once. **Changes** what holding a town at the end is worth. **Noticed by** the world map, `TownOwners`, clients, the gazette | Once, at peace |
| WW8 | **Relations through the war** [A]. Hostile across the blocs and friendly within, set once when the war begins or is carried across; **the pre-war figure of each pair kept** (from RimPacts' 113 pairs, when kept) and restored at peace. Not pinned each day: what happens between allies during the war still moves goodwill | **Lets** peace undo the war's hatreds where they were the war's. **Stops** goodwill stuck at ±100 after RimPacts goes. **Noticed by** every faction's relations, trade, raids' origins | Once at each end |
| WW9 | **The player's part** [A]. Asked to join a side or stay out when one begins (WW4), as RimPacts asks; a kept war keeps the player's side. The player's and clients' captures count to fronts (WW5) and to the other bloc's weariness (WW6). A separate peace is WR5's, later | **Lets** the player choose a World War or stay clear. **Noticed by** both blocs | When asked |
| WW10 | **Clients in the war** (WR7's part) [A]. A client stands on its patron's side, as the Protectorate does now; its towns count as its bloc's; its levies (CS10) and its calls (CS11) work at the fronts. Breaking away in war is CS7's, later | **Lets** a client's towns be fronts and its people help hold them. **Noticed by** the client's loyalty (protection, burden) | No more than CS10 and CS11 |
| WW11 | **Who hears of it** [A]. The prelude, a fallen front town, a bloc asking for peace and the peace's terms come to the radio log and the gazette; a town's voice speaks for its holder (WW2). The living region's beats (WR6) are designed with slice 6 | **Noticed by** the player, on the air and in print | Per event |
| WW12 | **A setting, "World wars may begin"** (card 4) [A]. Risk **moderate**: a new one sets half the world hostile to the colony if it joins, with a prelude of days and the choice to stay out; so it starts on. A kept war needs no setting, as the move asks | **Lets** a player who wants no new world wars say so | None |

**What a next game would need** [A]: the blocs, fronts, weariness and terms are game-free rules (a front is two places within reach,
strength is figures each game supplies); the town lookups, map changes and relations are RimWorld's.

### Slice 3: the owner's answers (12 Dec 2026)

Asked by card in the session; all five as the agent leaned [O]. The options as put, the chosen one first:

| Card | Question | Chosen | Also offered |
| --- | --- | --- | --- |
| 1 (WW5) | How towns change hands once RimPacts' dice are gone | **Fronts, by strength**: once a quadrum, opposing towns within 8 tiles weighed by people, tech, output, distance and season; half again stronger takes the town, close sides hold; the player's and clients' battles count at once | **Only real battles**: towns move only when the player, a client or an existing world event takes them; the lines otherwise hold till peace. **Wait for full wars**: no battles in slice 3; WR3 designed in full (slice 6) before the move |
| 2 (WW6) | How a World War of ours ends | **Exhaustion and 90%**: weariness measured from towns lost, towns in hard times and time; past its line a bloc asks for peace; total victory at 90% stays; both weary with no front moving for a year, a ceasefire on present lines | **Exhaustion only**, no 90% line. **90% only, as RimPacts** |
| 3 (WW7) | What happens to occupied towns at peace | **The victor keeps; the player chooses theirs**: the winners' occupiers keep their towns, the losers give back theirs, and never a player settlement: one window lists the player's held towns, each to a client, an ally in the bloc, or given back | **Everyone keeps what they hold**, both sides, with the same window for the player's. **All towns go back** to their pre-war owners; the winners get truces and goodwill only |
| 4 (WW4, WW12) | Whether and how a new World War begins | **Grows from a war, setting on**: allies (treaties, goodwill 75 or more) and clients drawn in; past 40% of the world's towns it becomes a World War with a prelude; the player joins a side or stays out; setting **World wars may begin**, risk moderate, on | **Grows from a war, setting off** (the player opts in). **Only kept ones for now**: no new World Wars until slice 6 |
| 5 (MV5) | What "End it" does in the move, now that it would put 42 towns in the player's hands and take Crockett and Toxo from the Protectorate | **A ceasefire; the player chooses theirs**: present lines hold, other factions' occupied towns go to their occupiers, the player's 42 go through WW7's window, and Crockett and Toxo go back to the Protectorate, as a ceasefire its side asks for | **Peace by present score**: the side ahead now (the Red Horizon Bloc, 105 held to 52) counts as the winner under WW7, so the Accord gives back what it holds, Crockett and Toxo included. **Everything goes back** to its pre-war owner, with pre-war goodwill |

### Slice 3 as built

- **WW2, who holds a town** (Framework 0.635.0, Radio Framework 0.422.0; rows 2371, 2372). `TownHolders` in the Framework's `WorldMap/` is the one
  reader of RimPacts' `wwOccupier` (code guard `town-holder`; the Toxo session's `RimPactsOccupation` now reads through it). Asked by: the
  economy (a town's war days, its faction's sum, hardship and siege go by its holder; one the colony holds stays its owner's), `TownOwners`
  (change of hands is a change of holder; a save from before takes each holder quietly on its first day, saved as `PhobosTownsHoldersRead`),
  the air war (`SkyPlans.Side`: who strikes from and at a town, and who pleas and thanks; a town the colony holds is nobody's there),
  supply contracts' enemies, and a client's towns (one an enemy holds is left out). The replay tool groups towns by owner, as a save keeps
  no history of holders. **Not swept**: the many other places that ask a town's owner take the lookup when next touched. Two in the air
  war's target choice were missed at first and put right with WW1.
- **WW1, our war list** (Framework 0.635.0). `GameComponent_PhobosWars` in the Framework's `WorldMap/WorldWars.cs` saves wars between two
  factions (`PhobosWar`: sides, begun, cause, ended, truce end), and at most one World War (`PhobosWorldWar`). It decides nothing:
  Radio's `WorldWarKeeper` begins and ends wars, and stands down while RimPacts is active. **Agent choice** [A]: our list counts once a war
  of ours has begun or been carried across (`Keeping`, saved), and for good after, as RimPacts' list counts while it runs, even empty;
  until then hostility is war. `FactionWars` reads RimPacts' list first, then ours, then hostility; `TownHolders` asks our occupations
  only where RimPacts' list cannot be read. Ended wars are forgotten when their truce runs out.
- **WW3, blocs** (Framework 0.635.0, Radio Framework 0.422.0). `PhobosBloc`: a name, a leader, members, and the towns its members held at
  the outbreak (by `TownHolders`). Radio's `WorldWarKeeper.DrawBlocs` draws two round two leaders from the world's own ties [A]: each
  leader with every faction allied to it and not to the other (allied to both or neither, it stays out); the colony's client states
  join the colony's side when it is in one (WW10). For now only the dev action draws blocs; WW4 grows them from a war.
- **WW8, relations** (Framework 0.635.0; rows 2373, 2374). `WarRelations.Begin` sets every pair of the blocs' members once (-100 across,
  100 within, as RimPacts; `RadioRulesDef.worldWar`, [A]) and keeps each changed pair's goodwill and standing before;
  `Restore` gives them back. **Agent choices** [A]: a pair the game would not let change (`CanChangeGoodwillFor`: permanent enemies, no
  goodwill, a quest's lock, the colony attacking a town of theirs) is left as it is and nothing of it kept, where RimPacts overrides
  those; a client and the colony keep their own ties, as RimPacts leaves its puppets'. Each change goes through the game's own thresholds
  and notifications, with no letter; the game's cap on goodwill with the colony is worked out again after.
- **Dev actions** (Radio Framework 0.422.0): begin a World War round two leaders, end it without terms, and show what our list holds;
  each refuses while RimPacts is active. The peace with terms (WW7) replaces "without terms" in play.
- **The figures, tried on the owner's world** (13 Dec 2026, PG21, a scratch run of WW5's rule over the save's real towns, holders and
  tiles, with town sizes drawn by tech and commonality as `TownKinds` draws them, five draws). **8 tiles was far too short**: the median
  town lies 83 tiles from the nearest enemy town (a tenth within 25, a tenth beyond 194), and its own side's nearest is 13 away, so 8
  tiles made 2 fronts and 1 fall a quadrum. **Agent choice** [A]: **40 tiles**, about what a force marches in a quadrum's campaigning,
  which makes about 93 towns fronts and 10 to 13 falls a quadrum at half again; 25 tiles gave 45 fronts and 5 to 7 falls, 60 gave 175 and
  13 to 15. RimPacts' war there took about 25 towns a quadrum (158 in 378 days), so ours moves at about half its pace. Half again stayed
  (twice as strong cut the falls by a fifth to a third). Economy verdicts and winter were left out of the run.
- **WW5, fronts** (Framework 0.638.0, Radio Framework 0.425.0; row 2375). `WorldWarRule.Fronts` weighs every town a bloc's member holds
  once a quadrum (`GameComponent_PhobosWarEngine`, hourly check of the economy's quadrum), on the towns as they stood, so no fall leads to
  another the same quadrum: defence is the town's strength (people by `TownKinds`, a tech weight, the economy's verdict) plus its side's
  within reach, falling off with distance to none at 40 tiles; attack is the other side's within reach, less up to a quarter in deep
  winter (the game's winter figure). It falls to the holder that brought most; taken back by its owner's side it is its owner's again.
  **Agent choices** [A]: a town with its map open never falls that quadrum, though it helps; the colony's own homes are never fronts; tech
  weights 0.5 (neolithic) to 2.5 (archotech), a boom 1.15 and hard times 0.8. Telling of a fall is `TownOwners`' (WW2): a known town's
  change of holder comes as news. **A battle the colony wins** (row 2378): the beaten-town question (CS4) offers "Hold it for" the colony's
  bloc when the town's holder stands in the other, asked even with no client, and a held town is not razed. It needs the Client states
  setting on, as CS4 does.
- **WW6, weariness** (row 2375). Measured each quadrum after the fronts: the share of a bloc's starting towns the enemy holds (a starting
  town gone from the map counts lost [A]), the quadrums in a row with more than half its towns in hard times (`PhobosBloc.hardRun`, saved),
  and the share of the other's starting towns it holds. Total victory at 90%; a bloc past half lost or eight quadrums of hardship sues for
  peace, and where both would, the one that lost more gives in [A]; both past a quarter lost or four quadrums of hardship, with no town
  changing hands for four quadrums, a ceasefire. Every figure [A], on `RadioRulesDef.worldWar`.
- **WW7, peace** (rows 2376, 2377). Each occupation is settled by `WorldWarRule.KeptByOccupier`: a town kept goes to its occupier for good
  (`SetFaction`, the things on an open map with it, and an owner left without towns beaten, as the game's own razing does); one given back
  loses its occupier. Truces of 120 days (two years) between every pair across the blocs; goodwill restored (WW8). **A town the colony
  holds and would keep waits on its word**: the war is then at peace (`peaceMade`; no longer at war by our list) but stays on the list
  until each has an answer, and a letter (`ChoiceLetter_PhobosWarTowns`, not dismissed by a right click) opens `Dialog_PhobosWarTowns`:
  to the nearest client state, the nearest ally of the colony's bloc (never a client), or back, one at a time or all at once. A town with
  the colony's people on its map waits until they leave [A]. The colony's towns on the losing side go back like any loser's.
- **Step 4's card** (13 Dec 2026, asked in the session; as the agent leaned [O]): until the wars slice (WR1 to WR8) gives us wars of our
  own, where does the war WW4 grows from come from? Chosen: **Hostile neighbours**: two factions that are hostile, could ever make peace
  (no permanent enemies), and have towns within the 40-tile front reach count as a war, weighed once a quadrum. Also offered: **Wait for
  the wars slice** (no new World War until WR is built; only dev actions begin one), and **Any hostile pair** (pirates and other
  permanent enemies included, wherever their towns lie).
- **WW4, growth** (Framework 0.641.0, Radio Framework 0.428.0; row 2390). `GameComponent_PhobosWarEngine`'s quadrum turn, after the
  fronts, calls `WorldWarKeeper.Grow` (in `WorldWarKeeper.Growth.cs`) when no World War of ours is fought or waiting and none looms. Its
  wars are our list's fought wars plus the hostile neighbours above; the colony and its client states never lead one [A]. Each war's
  sides are drawn as `DrawBlocs` draws them (`WorldWarRule.DrawnTo`: goodwill 75 or more with a leader, or allied, draws a faction to it;
  drawn to both, it stays out), the colony left out; past `WorldWarRule.Grows`' two in five of the world's towns (the colony's own
  homes not counted) it may grow, and the one drawing the most does. Its prelude (`WarPrelude`, saved on the engine as
  `PhobosWarEngine_Prelude`) lasts seven days [A]. When it ends, a pair still hostile (or at war by our list) with both able to lead
  begins the World War, its blocs drawn again as the world stands then and named after their leaders ("Name's alliance" [A]); otherwise
  it has cooled and a letter says so. **Cost**: once a quadrum, every pair of factions with towns and their towns' distances, and the
  blocs drawn once per war found; nothing between quadrums.
- **WW9, the player's part** (rows 2391, 2392). The prelude's letter (`ChoiceLetter_PhobosWarPrelude`, open until the prelude ends)
  offers joining either side or staying out; joining a side whose leader is hostile to the colony is refused with its reason [A]. No
  answer is staying out [A]. A colony that joins is drawn into that bloc, its client states with it (WW10), and the war's relations set
  its ties as any member's (WW8).
- **WW11, the news** (row 2393). The prelude, the start, the peace or ceasefire, and a war that cooled each go to the radio log's world
  news and to the gazette, as a new story kind `War` (saved as the last kind, so older saves read as before). A fallen town is told as
  before, by `TownOwners`' change of holder; a bloc asking for peace is told by the peace's own letter.
- **WW12, the setting** (row 2394): **World wars may begin**, Radio Framework, after Client states, on by default. Off, the quadrum's
  look for a war does nothing; a World War already fought or looming goes on. The dev action looks whatever the setting.
- **Dev actions** (Radio Framework 0.428.0): look for a war to grow into a World War now, and end the prelude now; "what our war list
  holds" names a looming war and the colony's answer.

**Before building** [A]: figures marked [A] above (8 tiles, half again stronger, half the starting towns, two years, 40%, goodwill 75,
truces of two years) are ballparks to tune with `economy-replay.py`-style runs on the owner's save before they ship. The fronts' figures
were tried on 13 Dec 2026, and 8 tiles became 40 (as built, above); the rest wait for a run once wars of ours have run in play.

## Slice 4: the move off RimPacts (13 Dec 2026)

Built on the owner's word of 13 Dec 2026 ("You may go ahead with Slice #4"), a step at a time. **Risk of the whole move: high** (MV7): it
changes a live faction's type, so it is the player's choice, never automatic, with the look first and a save before.

### Gotchas first

- **RimPacts pins its client every day** [C]: while `puppetFaction` names it, its daily jobs put back goodwill and trust of 100, the
  colony's ideology, five treaties, a stand-in leader and its tier's type, and its goodwill patch refuses any change between the colony and
  the client. **So the move clears `puppetFaction` first**, before it changes anything else of the client's.
- **RimPacts puts its marks on people back by itself** [C] (its works, the World War's stage, office and decisions, a new nation's
  vigour): taking them off (MV6) is the move's last step, with the game paused, just before the player saves.
- **Its truces delete themselves as they are read** [C] (`TruceActive`), so the move reads the dictionary itself.
- **Our `FactionWars` missed RimPacts' World War** [C, fixed in Framework 0.654.0]: RimPacts keeps only a war between the two leaders on
  its list and every other member's side in `wwSideByFaction`, so two members across the blocs read as at peace. Now they are at war.
- **Once the wars are carried, ours is the one system even with RimPacts still loaded** [A, Framework 0.658.0]: RimPacts' World War is
  left empty and its wars between the blocs taken off its list, but RimPacts itself still runs until it is switched off, and could start a
  war or a World War of its own in that time. Ours no longer reads its lists, so the player saves and switches RimPacts off straight after
  the move; the move's button (step 4) says so.
- **Text elsewhere names RimPacts' faction type** [C]: our own mail and satellite mail stamp `Rpt_Puppet_Industrial` on 25 letters in
  PG21, and the Vanilla Expanded Framework lists RimPacts' faction types. Names only; nothing breaks when they no longer exist [I].

### What RimPacts keeps, read in its build of 13 Dec 2026 [C]

Everything is on one `RimPacts.WorldComponent_RimPacts` (its static `Instance`), read by name. Summarised in our own words from the
decompiled build (`.local/decompiled/RimPacts-1.7-2026-12-13`); no code copied.

| What | Where | PG21 (tick 70,626,345) |
| --- | --- | --- |
| The client (one only) | `puppetFaction`, `puppetTier`, `puppetLeaderPawn` (a colonist sent; away as an envoy, a world pawn of the colony's), `puppetLeaderStandin`, `puppetSettlers`; its works `ppBuilt` (one list for the client, each a kind and a level), works underway `ppWorks` | The Ryūmon Protectorate, `Rpt_Puppet_Industrial`, tier 2; six towns, Toxo and Crockett occupied by others; governor Damp Gutzez, away; labour office 1, barracks 2, fortress 2, immigration 2, arsenal 1 |
| A work's price | Each `RptPuppetBuildingDef` prices a level by its tier (`CostFor`) | The fortress, arsenal and labour office cost 4,800 silver in all |
| Wars and truces | `wars` (`WarPair`: sides, start), `truceUntil` (two load IDs to the tick it ends), NPC alliances `allyOf` | One war (the World War's leaders); 26 truces, all run out; two alliances |
| The colony's treaties | `treaties` (`ActiveTreaty`: kind as a Def, faction, start, end or never) | 28: tribute 3, non-aggression 5, defence 1, trade 7, passage 1, alliance 3, the World War's bloc 8 |
| The World War | `wwActive`, `wwBlocName1/2`, `wwCore1/2`, `wwSideByFaction`, `wwOccupier`, the goodwill before it in four lists `wwRelA/B/Prev/PrevKind` | The Rim Accord (8) against the Red Horizon Bloc (9, with the colony and its client); 158 towns occupied (the client holds 49, the colony 42); 113 pairs kept |
| Its marks on people | Seven health conditions, five saved under RimPacts' own classes | 431 on people, the facilities' 160 the most |
| Its other factions | The mercenary company (`mercCompanies`) and the hired mercenaries (`hmFaction`) | Ryūga and the Hired mercenaries, one person each |

### Slice 4: the owner's answers (13 Dec 2026)

Asked by card in the session [O]. The options as put, the chosen one first:

| Card | Chosen | Also offered |
| --- | --- | --- |
| RimPacts' works are the client's, with levels; ours are a town's, with none: how do the barracks and the immigration bureau carry across? | **Level = towns** (the agent's lean): each level becomes that work in one town, the largest first | **One town each**, in the largest town, whatever its level. **Every town**: each matched work in all six towns |
| The fortress, the arsenal and the labour office have no form of ours | **Silver back to you** (the agent's lean): what RimPacts charged for each level comes back to the colony, the look naming each and the sum first | **Silver to the client**, into its own towns' savings for works of ours. **Lost, named** in the look |
| The colony's 28 treaties have no form of ours until the diplomacy slice | **Kept as a record**: saved as plain facts with their end dates, shown on a page, with no effect until diplomacy gives them one | **Dropped, goodwill kept** (the agent's lean): the treaties end, named in the look first; goodwill and allies stay as the game holds them |
| RimPacts' two mercenary factions would break on load | **Ended cleanly** (the agent's lean): each marked beaten and its one person gone from the world before the save, both named in the look | **Become outlanders**, an ordinary faction type of the game's, keeping their names and people. **Left to the game**, which drops them on load with warnings |

### Its steps [A]

1. **The look** (MV1): built, below.
2. **The client changes type, and what carries** (MV2, MV3): RimPacts' hold on it cleared first, its type swapped to ours for its tier, a
   client state of ours made for it with its governor, settlers, works and loyalty, the refund paid.
3. **Wars, truces, the treaties' record and the World War** (MV4, MV5), the player choosing to keep the World War or end it.
4. **The mercenaries, the marks on people, the move's one button and the check afterwards** (MV6, MV7), with the save prompt; and the
   look as a Companion page from the save (dropped, below).

### Slice 4 as built

- **Step 1, the look** (Radio Framework 0.444.0; row 2429). `RimPactsMove.Look` in `Services/ClientStates/RimPactsMove.cs` reads RimPacts
  by name and changes nothing; every name it cannot find is listed in the look as a problem, and the move will refuse while there is one.
  `Dialog_PhobosRimPactsLook` shows it, from **Moving off RimPacts** on the Ledger's Client states page, shown only while RimPacts is on.
  **Cost**: once, when the window opens: RimPacts' lists, the world's towns and every person's health conditions; the window words its
  lines then, not each frame.
- **RimPacts' World War counts as war** (Framework 0.654.0; row 2430): `FactionWars.AtWar` also reads RimPacts' `wwActive` and
  `wwSideByFaction` (gotchas above). `FactionWars.RimPactsWorldWarSide` gives a faction's side.
- **Step 2, the client moves to ours** (Radio Framework 0.447.0; row 2439). `RimPactsMove.MoveClient` first clears RimPacts' hold
  (`puppetFaction`, its leader fields, and the envoy mission that keeps the governor away, so RimPacts never sends them home by pod), then
  `ClientStates.Adopt` makes the faction a client of ours: its type set to ours for its tier (0 to 4, as RimPacts' tiers), its towns
  recoloured and their people counted as `TownKinds` draws them, the colonist governor kept as ours, and a leader of its own made where the
  governor was its leader. **Agent choices** [A]: its age is its oldest town's, so time's part of loyalty is honest rather than a figure set
  high; settlers RimPacts trained and kept waiting join the people of its largest town; works underway are not carried (none in PG21).
  `ClientStates.AddFinishedWork` builds each matched work in one town a level, the largest first; the lost works' silver (RimPacts' own
  price, `CostFor`) comes by drop pod to the colony's home with the most colonists. **Its people's kinds are ordinary** [C, PG21]: RimPacts
  has no pawn kinds or things in the save, so the faction's people carry across as they are. Runs from a dev action for test colonies only;
  the move's one button comes with step 4.
- **Step 3, the wars carried** (Radio Framework 0.449.0, Framework 0.658.0; rows 2443 to 2446). `RimPactsMove.MoveWars` in
  `Services/ClientStates/RimPactsMove.Wars.cs`, refused until the client has moved (while RimPacts holds a client its daily jobs renew that
  faction's treaties and ties):
  - **Treaties** go on `GameComponent_PhobosWars`' record as plain facts (`PhobosTreatyRecord`: label, the Def's name only to tell two
    apart, faction and its name, began, ends, recorded), shown by **Old treaties** on the Client states page (`Dialog_PhobosTreatyRecord`,
    the game's unopened-letter icon until the night 30 picture is picked). They change nothing.
  - **The World War** is carried first (WR8): its blocs as RimPacts drew them, round its two core factions, with RimPacts' own count of the
    towns each began with (`wwTotalIds1/2`); every occupied town from its list through `RimPactsOccupation.All`; and its 113 kept pairs from
    the four `wwRel` lists, as our `PhobosGoodwillBefore`, RimPacts' standing numbers being the game's own (0 hostile, 1 neutral, 2 ally).
    Its relations are already set, so ours sets none; its fronts are measured from the move on, RimPacts' scores and timers not carried
    (MV4). **Agent choice** [A]: begun is RimPacts' start, so the war's age is honest.
  - **Wars** go on as wars of ours from the day they began, except those between the blocs, which are the World War itself (PG21's one war,
    between the two leaders). **Live truces** hold to their end. **Alliances** stay the game's relations, as they already are.
  - **RimPacts is set aside**: our store is marked carried, then RimPacts' World War is left empty (`wwActive` false, no sides, its
    occupation list cleared through `RimPactsOccupation.ClearAll`, which tells RimPacts as it tells itself, and the `wwRel` lists cleared,
    so its own end could never give goodwill back a second time), and the wars between the blocs leave its list.
  - **Keep or end** (MV5): kept, it goes on under our rules. Ended (`WorldWarKeeper.EndCarried`), a client state's own towns held by the
    enemy go back to it first (Crockett and Toxo in PG21), then the peace of any World War of ours as a ceasefire: other occupied towns go to
    their occupiers, the colony's wait on its word in WW7's window, truces between the blocs, goodwill from before given back.
  - **Ours counts from then on** (Framework 0.658.0): `GameComponent_PhobosWars.CarriedFromRimPacts`, saved, makes `FactionWars` and
    `TownHolders` read ours even while RimPacts is loaded (their signatures and meaning unchanged), and `WorldWarKeeper.StandsDown` false,
    so our war engine runs.
  - **Cost**: once, when asked: RimPacts' lists and every town once; afterwards one flag read per question.
- **Step 4, the move's one button** (Radio Framework 0.450.0; rows 2447 to 2449). `RimPactsMove.Move` in `RimPactsMove.End.cs` runs every
  step in order, after one refusal check that covers them all (`MoveRefusal`), so a refusal changes nothing:
  - **The client** (step 2), then **the wars** (step 3), the World War kept or ended by the button pressed.
  - **The mercenary factions end cleanly** (MV6, the owner's "Ended cleanly"). Refused while one has a living person on a map or
    travelling, a place in the world or a part in a quest: the game's own tests for a faction it may remove. RimPacts lets go of it first
    (`hmFaction`, `hmHired`, its `mercCompanies` entry); then it is marked beaten and passing (`temporary`), and the game's own
    `FactionManager.Remove` takes it, with its relations, letters, quests and tales. **Agent choice** [A]: its people, now of no faction,
    leave the world, unless someone is related to them, when they stay as anyone of no faction does.
  - **The game pauses, then RimPacts' marks come off** every person, alive or dead, on maps and in the world: last, as RimPacts puts them
    back while the game runs.
  - **The check afterwards** (MV7, `RimPactsMove.Check`, also a dev action): any faction of RimPacts' types, marks left, a client RimPacts
    still names, a World War it still counts as fought, a town it still marks occupied. The window that says the move is made lists them, and
    offers **Save now** (the game's own save window).
  - **A moved save loaded without RimPacts** notes itself (`radio.rimpacts-gone`, row 2449).
  - **Gotcha** [A]: RimPacts re-creates its hired mercenaries' faction when the player hires again; the move is meant to be followed at once by
    a save and RimPacts switched off, and the window says so.
  - **The check from the save** (phobos-modkit 1.237.0, the `factions` kind of its save checks; two rows of `config/checks.json`):
    `python scripts/query-save.py checks --check "faction-types*"`. `faction-types` finds a faction whose type no active mod defines;
    `faction-types-without-rimpacts` counts RimPacts as switched off, so it can be run **before** RimPacts is turned off. On PG22, before
    the move, the first finds all 42 factions' types and the second names the three RimPacts factions (the Ryūmon Protectorate, Ryūga
    and Hired mercenaries) [C]. After the move and a save, the second should find nothing.
  - **Dropped: the look as a Companion page from the save** [O, the owner's "Yes, please" of 15 Dec 2026 to the agent's lean]. Their own
    save had already moved, and players do not have Companion; the in-game look (step 1) does the same work for them.
- **On the owner's save** [C, read from PG1 of 15 Dec 2026, 20:22, with `query-save.py`; audited the same night]: RimPacts is off and
  nothing of its own is left in the save; `PhobosWars_CarriedFromRimPacts` is true; both `faction-types` checks find nothing; the treaty
  record holds the Protectorate's treaties (recorded at tick 71,036,480). The Ryūmon Protectorate is a client of ours (tier 2, its governor
  kept, loyalty 76.4) and still holds its towns, Toxo and Crockett among them, and its calls for help are being answered. The World War
  was kept and goes on as ours (the Rim Accord and the Red Horizon Bloc). No move code has changed since Radio Framework 0.451.0's icons.
- **The World War's own news moved to the notice layer** (Radio Framework 0.444.0; row 2431), as [the notice layer's](../screens-and-first-steps/notices.md) pace asks
  of a system being worked on: its start, a prelude that cooled, and a peace with no town waiting are one kind, **world war news**
  (Priority, so a letter until the player chooses otherwise on the Senders page). The prelude's and the towns' letters, which ask for an
  answer, stay the game's own; so do the replies to the player's clicks.

## Slice 6: wars of ours, designed (13 Dec 2026)

The owner's go: "Go ahead with the wars design while I test" [O], after slice 4's move was built. Rows WA1 to WA13 fill in
[WR2 to WR7](#c-wars-directions-wr1-to-wr8); WR1 and WR8 were built in slice 3. **WA1 to WA6 are built**, with two of WA13's
settings (Radio Framework 0.456.0 to 0.463.0, [as built](#slice-6-as-built)); the rest is not. The owner's answers are [below](#slice-6-the-owners-answers-13-dec-2026).

### Gotchas first

- **After the move off RimPacts, ordinary wars stand still until this slice is built** [C, our code]. The move carries RimPacts'
  wars between two factions onto our list (MV4), and from then on our list is the one that counts. But only the World War has fronts,
  weariness and a peace of ours: an ordinary war carried across has no fronts and no end, so it lasts until a dev action ends it. The
  owner's autosave of 13 Dec 2026 holds one such war on RimPacts' list, beside 26 truces. **Nothing breaks**; the world is quieter than
  under RimPacts until this slice runs.
- **Once wars of ours run, hostility alone stops meaning war** [C]. Since slice 3, `FactionWars` counts our list once it is kept;
  until then every hostile pair counts as at war. With wars of ours beginning and ending, the economy's war days, the living sky's
  strikes and supply contracts' enemies follow real wars only. Two hostile factions not at war do not fight: the game has no fight
  between two other factions outside a war.
- **The storyteller rule holds** (`src/AGENTS.md`). A war between other factions is the world's. A war of the colony's makes the foe
  hostile, which is what already lets the storyteller choose its raids; ours never adds, sizes or brings forward a raid, and the
  colony's own homes are never fronts (WW5).
- **One system at a time**: all of this stands down while RimPacts runs and the move has not carried its wars (`WorldWarKeeper.StandsDown`).

### What RimPacts' ordinary wars do [C]

Read in its build of 13 Dec 2026 (`.local/decompiled/RimPacts-1.7-2026-12-13`, one file of 621,346 lines), summarised in our own words.
A quarter is its setting of 15 days.

| Stage | How it works | Dice? |
| --- | --- | --- |
| **Begins** | Each quarter an expected number of new wars (half, times the number of factions over nine), up to a cap of about a fifth of the factions; the attacker drawn by weight (belligerent 1, others half, pirates a quarter), the target by weight (neighbours up to 13 times likelier, rivals 3 times). Hostility is not needed: a friendly pair is pushed down 200 goodwill (`TryStartOneWar`, `StartWar`) | **Yes**: how many, who, at whom |
| **Fought** | Each quarter each side draws a number of offensives from a Poisson spread around 4 (more for the stronger side), each at a town picked by distance, each won by one roll from 50 in 100 adjusted by tech, power, newness, a last stand and many offsets, held between 5 and 95 in 100 (`OffensiveWinParts`). A won town is razed by a second roll (pirates always; none in a World War) or captured, its owner changed at once | **Yes**: each offensive, each raze |
| **Ends** | A quarterly peace roll of 20 in 100, doubled after a year; a side with no towns loses; a faction beaten down to a quarter of its towns is absorbed. Then a truce of 15 days | **Yes**: peace |
| **The player's wars** | Need a cause: a refused ultimatum, a spy's fabrication, or a few scenario causes, lasting 7 days, and a shared border. A score from deeds: a town taken by the colony's side +18 (by the colony itself +25), a defence or a raid repelled +5, a colony town lost -20, a client town lost -25; it drifts daily with the balance of deeds. At 30 the foe offers peace; at 100 the colony wins with tribute (up to 3,000 silver); at -100 it must surrender; the foe's acceptance of the colony's offer is a roll growing with the days. Truce 7 days | Acceptance only |
| **Clients** | Join every war the player declares; can be ordered to declare war (needs a border) or attack a town (one day, a 5 in 100 raze) | No |
| **Tension** | None: no grievance, cause or weariness between two other factions, only a quarterly loss of power to both sides and rivals weighted three times | |
| **Cost** | A daily block in 8 ms slices, a quarterly block, offensives fired on a 250-tick gate | |

### Ours already, from slice 3 [C]

| Piece | What this slice takes from it |
| --- | --- |
| `GameComponent_PhobosWars` (WW1) | The war list: sides, begun, cause, ended, truce end. Carried wars are already on it |
| `TownHolders` (WW2) | Occupied towns, apart from their owners |
| `WorldWarRule.Fronts` (WW5) | Fronts weighed by strength once a quadrum: any two sides, so an ordinary war is weighed as its own pair |
| Weariness and peace (WW6, WW7) | `BlocWeariness`, `KeptByOccupier`, the window for the colony's held towns |
| Relations (WW8) | Goodwill set and restored through the game's thresholds |
| The war engine's quadrum turn | One place where all of this runs |
| The economy's siege (EC5) | A town besieged when supply stops arriving: a siege measured, not rolled |
| `TownOwners` (LR30) | A town changing hands, told as news |
| The notice layer's world war news, the gazette's `War` kind | Where wars are told |

### Slice 6's rows

Each row answers the four questions: what it **lets** the player do, what it **stops**, what it **changes**, and what else **notices** it.

| Row | What | The four questions | Cost |
| --- | --- | --- | --- |
| WA1 | **Tension between neighbours** (WR2) [A]. A figure from 0 to 1 for each pair of factions with towns within the front reach of each other (40 tiles, WW5), worked out once a quadrum from facts: **the border** (how many of their towns face each other, full at 12, 0.3), **hunger beside plenty** (one side's border towns in recession by the economy's verdict beside the other's not in recession, 0.2), **old losses** (towns each has taken from the other, full at 4, fading over three years, 0.3), **faiths at odds** (two different faiths, one of them a faith of conquest, Supremacist or Raider, 0.1) and **their goodwill** (hostile adds, allied takes away, 0.1). A client and its patron are never a pair. Each part shown where the pair is shown. The figures as tried on the owner's world [below](#tried-on-the-owners-world-13-dec-2026) | **Lets** a player see a war coming and why. **Stops** wars from nowhere. **Changes** what a border town, a ruined harvest or an old conquest means. **Noticed by** the radio and gazette (WA10), and by goodwill: past half, the pair's goodwill falls a little each quadrum [A], so trade and the game's own relations feel it first | Once a quadrum, the pairs WW4 already measures |
| WA2 | **Old losses, remembered** [A]. A small saved ledger per pair: each change of holder between them (`TownOwners`) adds a loss to the side that lost the town, fading over three years [A]. It also gives a war its cause when one begins over old losses | **Lets** a world carry its grudges. **Noticed by** WA1, the war's cause | One entry per pair with a loss |
| WA3 | **A war begins** (WR2) [A]. When a pair's tension passes **the line the player chose** (a setting, WA13: 0.5 by default [O]) and the side that would start it has **hope**: its strength along their shared front (WW5's sum) at least a quarter more than the other's, no truce between them, and no war of its own it is losing (weariness under a quarter). The stronger, more aggrieved side declares; the war's cause is the largest part of the tension ("over the border", "over old losses", "from hunger", "over faith"). No cap on wars at once: tension and hope cap them. **Permanent enemies** (pirates and the like, who can never make peace) **stay the game's hostility** [O, card 2]: they raid as the game has them do, but never start a war of ours or take towns | **Lets** wars start for reasons the player watched build. **Stops** a weighted draw of who attacks whom. **Changes** a hostile faction from a constant into a story. **Noticed by** the war list, relations (the pair turns hostile through the game's thresholds), the news | Once a quadrum, pairs past the line |
| WA4 | **Fought by fronts** (WR3) [A]. Each war's fronts are weighed once a quadrum by WW5's rule, the two sides being each faction with its client states. **A faction at several wars splits its strength between them**, by the towns each front faces [A]. A town attacked that holds for two quadrums in a row with its supply cut is **besieged** (EC5's measure): its output falls, and it falls the sooner. Battles the colony or a client fights on a map count at once, as in a World War | **Lets** ordinary wars move without dice. **Stops** a faction fighting two wars at full strength in both. **Changes** what helping a front (goods, levies, aircraft) is worth in any war. **Noticed by** `TownHolders`, the economy, the news | Fronts of the wars on the list, once a quadrum |
| WA5 | **What a won town becomes** [O, card 1]: **occupied until peace**, as in a World War: its holder changes, its owner does not, and the peace settles it (WA6). No razing in ordinary wars: a town falls to whoever brought most, and its people stay | **Lets** a war's gains be undone or kept at the table. **Stops** half the world razed by a second roll. **Changes** what a peace is worth. **Noticed by** `TownHolders`, the economy, the radio (a town's voice speaks for its holder) | None beyond WA4 |
| WA6 | **Ending from exhaustion** (WR4) [A]. Each side's weariness as WW6 measures a bloc's: its starting towns the enemy holds, quadrums with most of its towns in hard times, plus **its cause answered** for the side that began it (it holds the border towns it fought for, or what it lost is back). A side past its line asks for peace; a side whose cause is answered offers it. Terms by WW7's rule: the side that asked gives back what it holds, the other keeps its occupations for good. A faction left with no towns is beaten, as now. Then a truce of **60 days, one year** [O, card 6], for the colony's wars too | **Lets** wars end the way wars do. **Stops** a quarterly peace roll. **Changes** what a blockade or a ruined harvest does. **Noticed by** the news, relations restored through the game's thresholds | Two figures per side, once a quadrum |
| WA7 | **The colony's own wars: a cause** (WR5) [A]. The colony may declare war on a faction that has given it a cause within the last year: **raided one of its maps**, **took or holds a town of its client**, **attacked its caravan or its people at a town**, or **is at war with its client or its ally**. Declared at the radio desk to the faction's nearest town with a set (the message travels, CS12), or from the Ledger by courier. No silver price and no spy needed. **Other factions may declare war on the colony too** [O, card 3]: from their tension with it (WA1's parts with the colony as one side: towns it took from them, its attacks on their caravans and people, its border towns), told by radio before it comes, behind a setting (WA13) | **Lets** the player answer a wrong done to them. **Stops** war on anyone at any time, and war bought with a fabricated cause. **Changes** what a raid means: the raider's faction can be made to pay. **Noticed by** the faction (hostile through the game's thresholds), its friends, the gazette | When declared |
| WA8 | **The war score** (WR5) [A]. RimPacts' shape and its points kept as starting figures: a town taken by the colony's side +18 (by the colony's own people +25), a defence or a raid repelled +5, a town the colony held lost -20, a client's town lost -25. **No daily drift** [O, card 5]: the score moves only by deeds, and time is felt through the foe's weariness, so a quiet war still ends. Shown on the war's line in the Ledger | **Lets** the colony see where a war stands. **Stops** a war's end hidden in a timer. **Noticed by** the foe's willingness to talk (WA9) | Moved by each deed |
| WA9 | **Peace for the colony's wars** [O, card 4]: **asked at the radio desk, accepted from facts**: the foe accepts when its weariness (WA6) passes its line or the score is 30 or more, and offers peace itself at 30, as RimPacts; never a roll. Terms from the score: **won**, reparations from what the foe really has (its towns' savings, LR29, and goods), and the colony's held towns through WW7's window (to a client, an ally, or back); **close**, a white peace, occupations given back; **lost**, the colony pays from its own silver or gives back what it holds. Then a truce | **Lets** peace be made by talking, at the desk. **Stops** a peace refused by a die. **Changes** why the colony keeps a radio link to its enemies. **Noticed by** the foe's towns (poorer after reparations), relations, the gazette | When offered |
| WA10 | **Felt on the radio and in print** (WR6) [A]. A pair's tension past half, a war begun and its cause, a town besieged, a town fallen (already `TownOwners`' news), a peace and its terms, a truce's end: to the radio log's world news and the gazette's `War` kind, as slice 3's are. Flights stopping and strikes already follow `FactionWars` (the living sky). **The storyteller-picked beats** (LR17 to LR19: flights stop, then a strike, then people on the road) stay the living region's, to be built there, reading these wars | **Lets** a player follow a far war on the air. **Noticed by** the player | Per event |
| WA11 | **Client states in wars** (WR7) [A]. A client joins the colony's war when its loyalty is above half and it has a town within reach of the foe; otherwise it stays out and says why (its governor's report). Joining weighs on its burden (CS6), as a levy does. **A war against a client** comes from tension like any war; its call for help (CS11) reaches the colony, and the colony may join it as its own war (the cause of WA7). A client declares war only on the colony's order (an ask, CS10), never by itself | **Lets** a sphere fight together, or refuse to. **Stops** clients dragged into every war. **Changes** what a loyal client is worth. **Noticed by** the client's loyalty, the foe | When a war begins or is asked |
| WA12 | **Allies in ordinary wars** [O, card 7]: **only by treaty**, the defence treaties of the diplomacy slice (DY1); until then an ordinary war is two factions and their client states. A war that draws in many through goodwill is how a World War grows (WW4, built) | **Stops** every war growing into a tangle. **Noticed by** WW4 | None |
| WA13 | **Three settings** [A]. **"How warlike the world is"** [O, 13 Dec 2026: "This should most definitely be a setting with explanations given for each and 0.5 is the default"]: **Quiet** (0.6: wars almost only where towns were taken from each other), **Grudges and hard borders** (0.5, the default: old losses, and long hostile borders where a faith of conquest presses) and **Restless** (0.4: any pressing border, nearer RimPacts' pace), each choice explained in the settings window. **"Wars may begin among the world's factions"**, risk **low**: wars between other factions change the world around the colony, never its homes; on. Off, no war of ours begins between other factions; the colony's own wars, and wars already begun, go on. **"Factions may declare war on the colony"** [O, card 3: on], risk **moderate**: a wronged faction turns hostile with a war's cause, though it never adds raids, which stay the storyteller's; told by radio first. Off, only the colony declares | **Lets** a player who wants a quiet world, or no wars on them, say so | None |

**Retired by this slice** [A]: WW4's stand-in, "hostile neighbours" (step 4's card, "until the wars slice"). A World War then grows only from
wars on our list.

**What a next game would need** [A]: tension's parts, hope, fronts, weariness and the score are game-free rules over figures each game
supplies (towns, distance, output, beliefs); the town lookups, relations and the radio desk are RimWorld's.

### Cost [A]

- **Once a quadrum**: the pairs of factions with towns within reach (WW4 already measures them; about 40 factions, so under 800 pairs, most
  with no towns in reach), each tension a handful of sums; the fronts of the wars on the list (WW5's rule, already measured at about 93 fronts
  for the owner's World War). Nothing per tick, nothing per frame.
- **Moved by events**: old losses (a change of holder), the war score (a deed).
- **Measured before and after with `perf.py`** on the owner's colony when built (ask first).

### Tried on the owner's world (13 Dec 2026)

The owner's go: "Go ahead with the scratch run of the tension figures" [O]. A scratch run over PG22 (tick 70,931,405) read the save's index
(482 towns, 42 factions, 153 occupied towns, RimPacts' kept pre-war goodwill), the economy's verdicts, the faiths' memes from the save
itself, and the town kinds' sizes from the Defs (each tech level's average, weighted by commonality, rather than each town's own draw);
distances as the game reckons them, on the kit's planet shape [C]. Not built code: the figures below are for tuning.

- **Only 45 pairs of factions have towns within 40 tiles of each other** (26 between two other factions, 10 with the colony, 9 with a
  permanent enemy, left out by card 2) [C]. Most of the world never meets.
- **The first figures started no war at all**: the highest tension was 0.56 against a line of 0.6 [C]. Three parts were wrong, and were changed [A]:
  - **The border** was the share of all a pair's towns that face each other, so a large faction with a long border still scored low (at most
    0.09 of 0.3). Now facing towns count up to 12.
  - **Faith** scored the same for every pair: every faction has its own faith, and 78 in 100 pairs share no meme at all. Now it counts only a
    faith of conquest: 12 of 36 faiths hold Supremacist or Raider. **The colony's own faith is Supremacist** (with the Chthonian cult
    structure), so every pair with the colony scores it [C].
  - **Hunger** needed one side in recession facing the other booming, and only 25 towns were in recession and 17 booming (440 ordinary), so
    it almost never fired. Now it is recession beside a neighbour not in recession.
- **With those changes** (hope at a quarter stronger), the pairs ready for war now [C]:

| Line | Other factions: past the line, with hope | Of those with hope, World War enemies | The colony: with hope, stronger than it |
| --- | --- | --- | --- |
| 0.6, quiet | 2, 0 | 0 | 2 (Anlium 0.71, the Cannibal Lineup 0.67) |
| **0.5, the default** | 7, 4 | 3 | 4 (also Moinmoil 0.51, Hinistia 0.50) |
| 0.4, restless | 10, 5 | 3 | 5 |

- **What drives them** [C]: the World War's occupations (old losses) and long borders. The tensest pairs are Esdio and Moinmoil (0.80: 18
  towns facing, 11 lost between them) and the Cannibal Lineup and the Ryūmon Protectorate (0.75: 17 lost). Pairs outside both blocs reach
  only 0.38; pairs inside one bloc 0.53.
- **The colony's figures are high for now**: it holds 43 towns (42 occupied in the World War), which press on many borders and count as
  losses to their owners. At the peace they go to a client, an ally or back (WW7), and its borders shrink [A].
- **Not yet known**: how many wars a world keeps going over years. This was one moment, mid-World War; the World War's enemies get two-year
  truces at its peace. A run over time waits for wars of ours to run in play.

### Slice 6: the owner's answers (13 Dec 2026)

Asked by card in the session; all seven as the agent leaned [O], and an eighth after the run on the owner's world. The options as put, the chosen one first:

| Card | Question | Chosen | Also offered |
| --- | --- | --- | --- |
| 1 (WA5) | What a town won in an ordinary war becomes | **Occupied until peace**, as in a World War; no razing, its people stay | **Owner changes at once**, as RimPacts. **Small towns razed** when taken, the rest occupied |
| 2 (WA3) | Permanent enemies, such as pirates | **Stay the game's hostility**: they raid as the game has them do, never start a war of ours or take towns | **Wars of conquest**, ending only when one side has no towns near the other. **Pirates are targets only**: never start wars, but others may war on them |
| 3 (WA7, WA13) | May other factions declare war on the colony? | **Yes, with a setting, on**: from their tension with it, told by radio first, never adding raids | **Yes, setting off by default**. **Never**: only the colony declares |
| 4 (WA9) | How a foe agrees to peace | **From facts, at the desk**: weariness past its line or a score of 30 or more; the foe offers at 30; never a roll | **RimPacts' way, without the roll**: the score alone, a win at +100, surrender at -100. **Weariness only**: the score decides nothing |
| 5 (WA8) | Does the war score drift daily? | **Only by deeds**; time is felt through weariness | **Drift as RimPacts**, toward the side that has done more |
| 6 (WA6) | The truce after a war | **One year, 60 days**, for ordinary wars and the colony's | **As RimPacts**, 15 and 7 days. **Two years**, as the World War |
| 7 (WA12) | Do allies join ordinary wars? | **Only by treaty, later** (the diplomacy slice's defence treaties) | **Close allies join now**: allied or goodwill 75 or more, with towns in reach |
| 8 (WA3, WA13), after the run on PG22 | How warlike the world is: the tension line a war needs | **"This should most definitely be a setting with explanations given for each and 0.5 is the default"**, in the owner's own words | The three lines as offered: 0.5 grudges and hard borders, 0.6 grudges only, 0.4 a restless world |

### Slice 6 as built

Built from [the hand-off](../archive/wars-of-ours-handoff.md) a step at a time, each its own commit. The figures are `WarFigures` on the radio's rules
Def (`wars`), every one [A].

**Step 1: tension and old losses (WA1, WA2, WA10's first line; Radio Framework 0.456.0, Framework 0.664.0).**

- **The rule** is `WarTensionRule` in D'thorga Framework's `Rules/` (game-free, with `WarTensionRuleTests`); the measure is `WarTensions`
  in the war engine's folder, run once a quadrum by `GameComponent_PhobosWarEngine` after the World War's turn and before its growth.
- **Checked against the scratch run** [C]: the rule tests give six of its pairs their tension from the run's own facts, to within 0.001
  (Esdio and Moinmoil 0.80, the Cannibal Lineup and the Ryūmon Protectorate 0.749, Anlium and the colony 0.706, and three more). What the
  game side gathers can still differ from the script, for these reasons, each a simplification of the script's rather than a fault: hope's
  strength uses each town's own people (`TownKinds`), where the script used each tech level's average; **the colony's homes count their
  free colonists** [A], where the script gave them a town's average; and a town is facing below 40 tiles, where the script counted 40
  itself. Tension does not use strength, so these move hope only. The dev action **Wars: show tension between neighbours** writes every
  pair's parts to the log, for the owner's save to show the rest (test row 2463).
- **Where old losses are written differs from the hand-off** [A]: the hand-off said from `TownOwners`' changes of holder, but that looks
  only at the towns the radio already keeps (those with sets drawn), so it would miss most falls [C]. Losses are written instead where a war
  of ours changes a town's holder, `GameComponent_PhobosWars.Occupy` (fronts, the colony holding a town, the move's carry). A town given back
  by agreement (the move's ceasefire) is no loss, and neither is a peace's hand-over, which goes another way. **A change of hands by
  another mod is not counted** [A]: after the move off RimPacts, only ours hands towns over.
- **A save from before carries its grudges** [A]: once, at load, every town a World War of ours holds counts as a loss to its owner,
  dated that day, since the day each fell was never kept. This is what the scratch run counted. The losses fade evenly over three years.
- **The colony's goodwill never falls** from tension [A]: a pair past half with the colony is shown and told, but its goodwill stays the
  game's own, since turning a faction hostile to the colony is card 3's war on the colony, behind its setting (step 5). Goodwill also does
  not fall between two factions at war, or a pair whose goodwill a World War of ours set (its peace gives the old figure back).
- **Two clients of the colony are not a pair** [A], as a client and its patron are not: a client declares war only on the colony's order (WA11).
- **The cause on a tie** [A]: the border, then old losses, then hunger, faith and goodwill.
- **Told once** [A]: the pairs past half are kept on the war engine (saved), so a quarrel is told when it passes half, not every quadrum;
  the first measure in a save tells nothing, as the towns' holders were first read quietly (LR30).
- **Shown** in a window from the Ledger's Client states page, **Tensions between neighbours**, greyed with its reason while the old
  treaties still keep the world's wars. Its button borrows the game's icon for attacking a town [A] until one of ours is drawn and picked.
- **Cost, as built** [C, our code]: once a quadrum, and when the window opens in a quadrum not yet measured, one pass over every pair of
  the towns held by factions that may be a pair, with the game's quick distance; then a walk of the loss ledger for each pair found.
  Nothing per tick. Not yet measured with `perf.py`: the hand-off measures after steps 3 and 5.

**Step 2: a war begins (WA3, WA13's first two settings, WA10's next lines; Radio Framework 0.458.0, Framework 0.667.0).**

- **The rule** is in `WarTensionRule` (`Line`, `PastLine`, `Hope`, `Starter`, `Losing`), with tests; the beginning is `WarTensions.Begin`,
  at the end of the same quadrum's turn as the tension it reads, the tensest pairs first. The war goes on our list with the starter as its
  first side, its cause the largest part's word ("border", "losses", "hunger", "faith", "goodwill"; `CauseWord` and `CauseOf`).
- **Relations** [A]: the pair's goodwill is set to -100, as a World War sets it across its blocs (WW8), through `WarRelations.Declare`, and
  the goodwill and standing from before are kept on the war (`PhobosWar.before`) for its peace (step 4) to give back. A pair whose goodwill
  a quest holds is shown "held" and begins no war [A]: a war the game would not let turn them hostile would be a war nobody saw.
- **Who may begin one** [A]: two other factions only. A pair with the colony is shown as its own (step 5, behind the third setting), and a
  pair with a client of the colony as the client's (step 6: a client goes to war only on the colony's order). Allies on one side of a World
  War of ours begin none while it is fought [A]. **No cap on wars at once** (the design): one faction may begin several in one quadrum while
  step 3 has not yet split its strength between them.
- **Losing, for now** [A]: a faction is losing when its bloc of a World War of ours has lost a quarter of its starting towns
  (`WorldWarKeeper.LostShares`, which shares the count with the World War's weariness). An ordinary war's weariness comes with its ending
  (step 4) and counts then.
- **The third setting waits for step 5** [A]: "Factions may declare war on the colony" is added when it is read, so its explanation is
  true from the day it is shown. The hand-off had all three added now.
- **Told** [A] by a notice of its own kind, **war news** (`PhobosRadio_WarNews`, routine, so a quiet line unless the player chooses louder
  in the mail's settings), a line in the radio log's world news, and the gazette's "War on the border" (`WarStage.Declared`). A war begun
  in the first measure of a save is told too: unlike an old quarrel, it is new.
- **Shown**: the tensions window gains a War column, each pair's standing (`WarStanding`: at war, soon, no hope, losing, a truce, allied,
  yours, a client, held, off, or under the line) with why in its tooltip, worked out by `WarTensions.StandingOf` from the setting as it is
  now. The dev action is now **Wars: measure tension now and begin wars**, and **show tension** writes each pair's standing.
- **WW4's stand-in is retired**: `WorldWarKeeper.Wars` in `WorldWarKeeper.Growth.cs` reads only the wars on our list, fought between two
  factions that may lead a side. WA12's check (a World War still grows from listed wars through goodwill) is the same code with the list
  as its only source.
- **Once the first war begins, our list says who is at war** (`GameComponent_PhobosWars.Keeping`), in a game that never had RimPacts: from
  then on a hostile pair off the list is not at war for `FactionWars.AtWar`'s readers (the economy's war days, the living sky's strikes,
  supply contracts' enemies). This is the design's [C] gotcha, now in play; `FactionWars.AtWar` keeps its shape.
- **Cost, as built** [C, our code]: nothing new is measured. The beginning reads the pairs the quadrum's tension already measured, plus, per
  pair, a walk of the war list for a truce and, while a World War is fought, one pass over the world's towns for the blocs' losses.

**Step 3: fought by fronts (WA4, WA5; Radio Framework 0.459.0, Framework 0.668.0).**

- **The fronts** are `WarFronts.Turn` in the war engine's folder, run at each quadrum's turn after the World War's and before tension, so a
  town lost this quadrum counts in this quadrum's tension. Each war on the list is weighed by `WorldWarRule.Fronts` itself, its sides
  being each faction with, where it is the colony, its client states; a war whose sides have no towns is skipped. A fall goes through
  `GameComponent_PhobosWars.Occupy`, so it is on the old losses' ledger and is `TownHolders`' occupation until the peace (WA5, card 1).
- **Strength split between wars** (`WarShares`, `WarTensionRule.Share`) [A]: a faction's share for a war is the count of its towns facing
  that war's enemy, out of the count for all its wars, a town facing two wars counted in each. **The World War of ours is one of them**, so
  its fronts take the same share; a World War member at no other war keeps all of its strength there, as before. Tension's hope (step 2)
  still weighs each pair's whole strength along their border [A]: it is the expectation that starts a war, before the split is felt.
- **The siege** [A]: the design said "with its supply cut (EC5's measure)", but EC5 needs a town hit within 10 days, which a front never
  does, so it would almost never fire [C]. **A town is counted towards a siege when it held pressed** (`WarTensionRule.Pressed`: attacked by
  at least its own defence, short of the half again that takes it) **or when EC5 calls it besieged**. Two quadrums in a row
  (`siegeQuadrums`) make it besieged; its own strength then counts three quarters (`siegeStrength`) until it is relieved, so it falls the
  sooner. **Its output's fall is left to the living economy's war days** [A], which already count for a town whose faction is at war: no
  second penalty. The runs are saved on the war engine (`sieges`, by town ID); a town that falls or is relieved leaves it.
- **Pirates defend but never take** (card 2): a fall whose taker is a permanent enemy is not made. **The colony's homes are never fronts**
  (WW5); the towns the colony holds, and its clients', are.
- **Not yet**: a battle the colony or a client fights on a map counting at once in an ordinary war, as in a World War (WA4's last line):
  it waits for the colony's own wars (step 5), since only the colony fights on maps.
- **Told**: a town newly besieged in the radio log's world news and the gazette ("Under siege", `WarStage.Besieged`); a fall is
  `TownOwners`' news, as before.
- **Cost, as built** [C, our code]: once a quadrum, one pass over the world's towns, then for each war on the list a pass over the pairs of
  its two sides' towns, twice (once for the shares, once for its fronts), and once more for the World War's share. Nothing per tick.
  **To be measured with `perf.py`** on the owner's colony, after asking them (the hand-off's measure after step 3).

**Step 4: ending from exhaustion (WA6, WA10's peace lines; Radio Framework 0.463.0, Framework 0.671.0).**

- **The rule** is in `WarTensionRule` (`Ending`, `CauseAnswered`, `PeaceWord`, with `PeaceWay` and `WarSide`), with tests; the measure is
  `WarPeace` in the war engine's folder, run at each quadrum's turn after the fronts (a fall this quadrum counts) and before tension (a
  peace's truce is seen by this quadrum's beginnings), as the hand-off leaned.
- **A side's weariness is a World War bloc's, by its own lines** [A]: `WorldWarRule.End` with the World War's figures (half its towns lost or
  two years of hard times to ask; a quarter or a year to be weary; fronts still for a year for a ceasefire; nine in ten taken to win). **What a
  side began with** is the hand-off's lean, needing nothing new saved: its own towns (those it owns), and of those, the ones its foe holds
  now. A town of its own held by a third faction is not this war's loss.
- **The hard-times run is saved on the war** (`PhobosWar.hardRunA`, `hardRunB`) [A], rather than in a table on the war engine as the hand-off
  suggested, since it belongs to the war and goes with it; so is when its fronts last moved (`lastMoved`).
- **Cause answered** [O, the owner's card of 14 Dec 2026, "A quarter of the foe's facing towns", as the agent leaned; also offered: any one town, or half]: over the border, hunger, faith or ill will, the
  side that began it holds **a quarter of the foe's towns that face its own** (`causeShare`; a foe's town within a front's reach of one it
  holds). The hand-off leaned to any one town, but then a war would end at its first fall. Over old losses: it has back **every town it lost
  to the foe** that still stands, and the foe holds none of its towns; with none of them standing, as the other causes. A war carried across
  has no cause of ours to answer.
- **The order** [A]: a side holding no towns, or with nine in ten of its own held, is beaten; then a side past its line asks (the one that has
  lost more, when both would); then both weary with still fronts stop where they stand; then the side that began it, its cause answered,
  offers. **Asking comes before offering**: a worn-out starter gives back what it took, whatever it went to war for. **An offered peace is
  always taken** [A], since the other side only gives back what it holds.
- **Terms by WW7's rule**: the winner keeps what it holds for good (`WorldWarKeeper.Hand`, so a faction left with no towns is beaten and gone,
  as in a World War); the other's towns go back to their owners, as no loss; in a ceasefire each keeps what it holds. **Goodwill from before the
  war comes back** through `WarRelations.Restore`, by the game's own thresholds, never for the colony, never where the pair stands opposed in
  a World War of ours (whose peace gives theirs back), and not for a carried war, which kept none. Then a truce of **60 days** (`truceDays`,
  the owner's card 6), the figure the colony's wars will use too.
- **The colony's own wars are left to step 5** [A]: a war with the colony as a side never ends here; it waits for peace at the radio desk
  (WA9). This step keeps to wars between two other factions and the shared truce figure.
- **Step 3's fault, fixed here** [C, our code]: every occupation was kept on the World War (`PhobosWorldWar.occupiers`), so with no World War
  fought a town won in an ordinary war was never held, and with one fought (the owner's game) the World War's peace would have settled it.
  **Each war now keeps its own towns** (`PhobosWar.occupiers`, read by `TownHolders` through `GameComponent_PhobosWars.OccupierOf`), a town is
  held in one war at most, and `SortOccupations` moves a save's misfiled towns to the war they were taken in, once at each load. A war ended
  another way (a World War's peace makes a truce between its blocs, which ends their other wars) gives its towns back [A].
- **Step 2's "losing" now counts ordinary wars**: a faction with a quarter of its own towns held by a foe in any war on the list is losing it
  (`WarPeace.LostShares`), and begins no other.
- **Told**: a notice of the kind war news, saying who asked whom or who offered, the terms, the goodwill and the truce; a line in the radio
  log's world news; and the gazette's "Peace on the border" (`WarStage.Settled`), or for a ceasefire the World War's own line, which fits
  both. **Seen notes**: `radio.war-peace-made` (variant asked, offered, beaten or ceasefire; "by hand" from the dev action, so a row about wars
  ending by themselves is not lit by a button), `radio.war-terms` and `radio.war-occupations-sorted`; rows 2486 to 2490.
- **Dev actions**: **Wars: weigh weariness and make peace now** and **Wars: end a war now**; **Wars: what our war list holds** shows each war's
  weariness and how it would end.
- **Cost, as built** [C, our code]: once a quadrum, one pass over the world's towns, then for each war between two other factions a pass over
  the towns for each side, the foe's towns against those the side holds for facing, and a walk of the loss ledger; a peace makes the pass
  again for the wars after it. Tension's measure adds one pass over the towns for each war on the list. Nothing per tick. Not yet measured:
  the measure after step 3 waits for the owner's word.

**Step 5: the colony's own wars (WA7, WA8, WA9, WA13's third setting, WA4's last line; Radio Framework 0.468.0, Framework 0.676.0).**

- **The rules** are in `WarTensionRule` (`CauseHolds`, `Points`, `Terms`, `FoeOffers`, `FoeAccepts`, `Reparations`, `ColonyPays`, with
  `ColonyTerms` and `ScoreDeed`), with tests; the figures are `WarFigures`, every one [A] but the score's points, which are RimPacts' kept as
  the design says. The service is `ColonyWars` in the war engine's folder; the window is **Your colony's wars**, from the Ledger's Client
  states page.
- **The ledger of wrongs** [A] is on the war list (`GameComponent_PhobosWars.Wrongs`, saved as "PhobosWars_Wrongs"), kept a year
  (`causeDays`, 60): a group of another faction's people sent to attack (the game's `LordJob_AssaultColony`, `LordJob_StageThenAttack` or
  `LordJob_Siege`) made on a home is a **raid**, and on any other map of the colony's with its colonists on it (a caravan's camp, an
  ambush) an **attack on its people**. It is noticed where every group is made (`LordMaker.MakeNewLord`, a postfix that only reads;
  `ColonyHarms`), so raids by any storyteller, any mod's sieges and ambushes count alike. One a day per faction and kind is kept. **An attack on
  colonists visiting a town is not noticed apart** [A]: the game makes it the same way, so it counts as an attack on the colony's people.
  **The other causes are read from the world as it is**, never kept: a client's town the faction holds, or took within the year (the old
  losses' ledger, WA2); a war on our list between the faction and a client; a war between it and a faction allied to the colony.
- **Who may be a foe** [A]: a faction of people with goodwill that can make peace, never a permanent enemy (card 2: they stay the game's
  hostility) and never a client of the colony's.
- **A declaration** goes to the faction's town the colony's stations reach, through `RadioDeskCall.Choose` and `Send` (the best colonist called
  to the nearest desk), checked by the same reach a request uses (`RadioDiplomacy.RequestReach`), so a hostile faction that parleys can be
  reached too. With no desk reaching them, **a courier** carries it at a rider's pace (`ClientOrders.RiderTicks`) to their town nearest the
  colony; it is weighed again when it arrives. **Where the word is sent from**, with X20 in mind: it is whichever desk `RadioDeskCall.Choose`
  picks, so since Radio 0.467.0 a desktop on the data network is one of its choices; nothing here needs to change when a networked desk can
  reach further.
- **Goodwill** [A]: the foe's goodwill with the colony falls to a war's (-100) through the game's own `TryAffectGoodwillWith`, so its letters,
  quests and thresholds follow as for any other fall (vanilla precedence), and the figure from before is kept on the war (`PhobosWar.before`).
  At peace it goes back the same way to that figure, **even where that was already hostile** [O: the owner's card of 14 Dec 2026, "Back to its goodwill before the war"]. During a long war the
  game's own pull of goodwill towards its natural level still works on it [C]; a foe whose goodwill so climbs out of hostility is still at war
  by our list until the peace.
- **Another faction declares on the colony** (card 3) from WA1's tension with the colony: past the line the player chose, the other side the
  starter with hope (a quarter stronger along their border, no truce, losing no war), its goodwill free to move. **It warns first, by radio**,
  at one quadrum's turn (a war news notice and the radio log), and declares at the next if it still stands [A]: so the warning is about 15
  days, the time between two turns. The warnings are saved on the war engine ("PhobosWarEngine_Warned"). Behind **"Factions may declare war on
  the colony"** (on, risk moderate): off, no warning and no declaration, and warnings kept are let go. The tensions window shows such a pair as
  **warning**; another pair with the colony stays **yours**.
- **The score** (`PhobosWar.score`) moves only by deeds (card 5): a fall on the fronts in a war with the colony (`WarFronts`): taken by
  anyone of the colony's side +18, lost from a town the colony held -20, lost from a client's town -25; a town the colony's own people beat
  and hold +25; a raid of the foe's beaten off a home +5 (`ColonyHarms.Repelled`: a group sent to attack, ended on a home with none of its
  people left and some of them lost in the fighting, the game's own count) [A]. Shown on the war's row in Your colony's wars, with what a peace
  would bring now.
- **WA4's last line is built for the colony's own wars**: a town the colony beats on its map, in a war of its own with the town's holder, is held
  in that war (`WorldWarKeeper.MayHold` and `Hold`, through `ColonyWars.Hold`), as in a World War. **Not yet for a client**: a client fights no
  battle on a map. A battle the colony fights on its own homes is a raid beaten off, the score's +5.
- **Peace** (card 4): asked from the window, by the same desk or courier. **The foe accepts** when its weariness (WA6's, the World War's
  line to ask) is past its line, or the score is 30 or more **either way** [A]: at +30 it gives in, and at -30 it takes a peace on its own terms,
  the design's "offers peace" mirrored, so a losing colony is not held in a war it cannot end. Otherwise a notice says why they fight on. **The
  foe offers peace at +30**, told once at the quadrum's turn (and again only after the score falls back); the offer is taken by asking. A foe
  holding no town is beaten: the colony has won. The colony's wars still wear on by the quadrum (`WarPeace.Turn` counts their hard times),
  but only the desk ends them.
- **The terms** [A]: **won** at +30 or more: the foe pays **half of what it really has** (`reparationShare`): its towns' savings (LR29), and
  the silver in the shops of its three towns nearest the colony (`reparationTowns`), taken from them and sent to the colony's home by drop pod;
  the clients' towns it held go back; the towns the colony holds stay held on the ended war and **wait on the colony's word in WW7's window**
  (to a client, an ally or back; with no World War there is no ally, card 7). **Close**: a white peace, every town back. **Lost** at -30 or
  less: the towns the colony held go back, the foe keeps the clients' towns it holds for good (WW7's rule), and the colony pays **20 silver
  for each point below nothing** (`lostSilverPerPoint`) from the silver at its homes (not forbidden, in storage or the home area), as far as
  it has it. Then a truce of 60 days (`truceDays`).
- **Client states stay on the colony's side automatically** in its wars, as step 3 built it; joining by loyalty and reach is step 6 (WA11).
- **Told** (WA10): a declaration either way, a warning, an offer and a peace by notices of the kind war news, the radio log's world news and the
  gazette ("War on the border", "Peace on the border", or the ceasefire's line for a white peace); a refusal by a notice; a deed quietly, on the
  war's row. **Seen notes**: `framework.war-wrong-noted`, `framework.raid-repelled`, `radio.colony-war-declared` (colony, foe),
  `radio.colony-war-warned`, `radio.colony-war-word`, `radio.colony-war-score` (by deed), `radio.colony-war-town-held`,
  `radio.colony-war-offered`, `radio.colony-war-peace-refused`, `radio.colony-war-peace` (won, close, lost; "by hand" from the dev action),
  `radio.colony-war-window`; rows 2502 to 2507.
- **Dev actions**: **Wars: the colony declares war on a faction, with a cause given**, **Wars: a faction declares war on the colony now**,
  **Wars: move a colony war's score by 10** (and by -10), and **Wars: the colony asks a foe for peace now, answered at once**; **Wars: what our
  war list holds** shows each colony war's score.
- **Shown only with the Client states page** [A]: Your colony's wars sits on the Ledger's Client states page, which shows with statecraft
  researched, a client or a plan. A colony without them cannot declare war yet; a faction can still declare on it.
- **Cost, as built** [C, our code]: nothing per tick. One look at each group of people the game makes or ends on a map; once an hour, a look
  along the couriers on their way; once a quadrum, the colony's wars on the list (one pass over the towns each, for weariness) and the pairs with
  the colony that tension already measured; when the window opens, one pass over the factions with their causes. **To be measured with
  `perf.py`** on the owner's colony, after asking them (the hand-off's measure after step 5).

## Slice 7: diplomacy, a design review (14 Dec 2026)

**The owner asked for this** (14 Dec 2026): "Write the diplomacy design review as question cards", after the agent's suggestion that
diplomacy comes next: of what the owner said they would miss without RimPacts ("warring with other factions, diplomacy, and most
importantly, having client states"), diplomacy is the last not built, and slice 6 already waits on it (WA12: allies in ordinary wars
only by treaty). The rows below (DP1 to DP14) widen DY1 to DY5; **every one is [A] until the owner's cards answer it**, and each card is
written below as it was put, every option kept, the agent's lean first.

### Gotchas first

- **The game has no treaties.** It has goodwill (-100 to 100), its hostile and ally lines (-75 and 75 by default, the game's own
  `FactionRelationKind`), and a call for military aid that costs goodwill with an ally. Anything a treaty does is ours to keep and to
  show; a treaty the game cannot see must never break the game's own reading of who is hostile.
- **Goodwill stays the game's**: a treaty moves it only through `TryAffectGoodwillWith`, as step 5 does (vanilla precedence), so the
  game's letters, quests and thresholds follow.
- **Trust is new, and must be honest**: read from a ledger of what was really promised and done (as step 5's wrongs), never a figure
  that drifts by itself.
- **Two kinds of treaty are a war waiting**: defence and alliance pull the colony into others' wars (and others into its own), so they
  meet slice 6's fronts, its score and WA11's clients in one place. The colony's war list already has a foe and sides; a treaty adds
  who is bound to come.
- **The storyteller rule holds**: an ally's help is fighters on the map like the game's military aid, never a raid added or sized.
- **Performance first** (the radio's rules): nothing per tick; treaties are a short saved list, read when a quadrum turns, when a war
  begins or ends, when a raid begins, or when a window opens.

### Ours already [C]

| Piece | What it gives diplomacy |
| --- | --- |
| `RadioDiplomacy.RequestReach`, `RadioDeskCall` (with a networked desk, Radio 0.467.0) | Talks at the radio desk, hostile factions included (parley) |
| `ColonyWars` (step 5, Radio 0.468.0) | A desk word or a courier to a faction, weighed when it arrives; the colony's wars, their score and peace |
| `RadioParley` (Radio 0.138.0) | Asking a hostile faction for peace: the game's goodwill up to nought |
| `MailPromises`, `RadioPromises` (MA13), supply contracts (CC1 to CC5) | Promises by mail with a worker that says when one is kept: goods to a town, goods to a home, a visit |
| `RadioFavours` (Radio 0.159.0) | Favours a faction owes the colony past the goodwill limit, remembered |
| `MarketMemory`, the trade net (RN26), the living economy | What the colony really traded with whom; what each town is short of and has plenty of; each town's verdict |
| `WarTensions` (WA1) | A measured tension for every pair of neighbours, the colony's pairs included |
| `PhobosTreatyRecord` (MV4) | RimPacts' old treaties of the colony kept as a record, with a window (`Dialog_PhobosTreatyRecord`) |
| The radio log, the gazette, war news notices | Where a treaty signed, kept or broken is told |

### Draft rows [A]

| Row | What | Asked by card |
| --- | --- | --- |
| DP1 | **The kinds of treaty** | 1 |
| DP2 | **Treaties between other factions**. Should they ever come to hold client states, such a side runs a numbers station too ([NS1](../signals-and-defence/signals-intelligence.md#numbers-stations-15-dec-2026), the owner's card `si-numbers-who`) | 2 |
| DP3 | **What decides a yes**: goodwill and trust lines per kind (agent's figures, below) | 3 |
| DP4 | **Trust from a ledger of promises**: kept and broken, fading with the years | 4 |
| DP5 | **How long a treaty runs** | 5 |
| DP6 | **Talks where no radio reaches**: an envoy | 6 |
| DP7 | **A defence treaty when the colony is raided** | 7 |
| DP8 | **An ally's call the colony does not answer** | 8 |
| DP9 | **Others breaking a treaty with the colony**, and its setting | 9 |
| DP10 | **Offers from need** (DY3) | 10 |
| DP11 | **Embargo** (DY4) | 11 |
| DP12 | **Corridors and truces made at the colony's desk** (DY5, LR26, LR27) | 12 |
| DP13 | **Where treaties are shown, and what opens them** | 13 |
| DP14 | **The slices, and WA11** | 14 |

**The agent's starting lines** for DP3 [A], goodwill and trust (trust on a scale of -100 to 100, nought for a stranger): non-aggression
0 and 0; trade 15 and 10; passage 25 and 20; defence 50 and 40; alliance 75 (the game's ally line) and 60. A faction at war with the
colony signs only a peace (step 5). Every figure is a starting value, to be tried on the owner's world as slice 6's were.

**Who notices** (the rules' fourth question): the other side, through goodwill and trust; its enemies, whose tension with the colony
rises with a defence treaty or an alliance (WA1 gains a line for it); every faction that hears a broken treaty on the radio (DP4); the
gazette and the radio log; WA12's sides in an ordinary war.

### The cards, as put

Asked in the session on 14 Dec 2026, in four rounds. Each card's options are written as they were put, the agent's lean first; the
owner's answer follows in bold. **All fourteen are answered**: ten as the agent leaned, four with the owner's own words, which the rows
below follow.

1. **The kinds of treaty** (DP1). RimPacts has seven with the colony: non-aggression, trade, passage, defence, alliance, tribute (both
   ways) and trade protection.
   - *The five, then tribute* (the lean): non-aggression, trade, passage, defence and alliance first; tribute both ways later, once wars
     and client states show what a weaker neighbour owes; trade protection folds into passage.
   - *All seven, as RimPacts*: everything RimPacts offers, more to build and balance at once.
   - *Three to start*: non-aggression, trade and defence; passage and alliance later.
   - **The owner: "The five, then tribute"** [O].
2. **Other factions' treaties** (DP2). Without them, ordinary wars stay two factions and their clients (WA12).
   - *Defence pacts, a later slice* (the lean): two factions pressed by the same neighbour sign a defence pact, so ordinary wars gain
     honest allies, shown under Tensions between neighbours.
   - *Every kind, from the start*: factions trade, pass and ally with each other as the colony does.
   - *Colony only, ever*: ordinary wars stay two factions plus clients; World Wars keep their blocs.
   - **The owner: "Defence pacts, a later slice, and then over time, hopefully all of them?"** [O]: defence pacts first, the other kinds
     between factions after, each in its own later slice.
3. **What decides a yes** (DP3).
   - *Goodwill and trust lines* (the lean): with no dice, as RimPacts; past both lines for that kind they sign, and below, the answer
     says which line is short and by how much.
   - *Goodwill alone*: no new figure; a faction bought with gifts trusts as much as one helped for years.
   - *Lines plus a sweetener*: silver or goods at the table can make up a shortfall in trust.
   - **The owner: "Goodwill and trust lines"** [O]. The figures above stay the agent's [A].
4. **Trust** (DP4).
   - *A ledger of promises* (the lean): a saved list of what was kept and broken (treaties honoured or broken, mail promises and supply
     contracts kept or missed, calls for help answered, favours repaid), each entry fading over years; trust is read from it, and
     others hear of a break by radio and the gazette.
   - *Only treaties*: trust moves only by treaties kept and broken.
   - *Read afresh, nothing saved*: worked out each time from what the game keeps; breaks soon forgotten.
   - **The owner: "A ledger of promises"** [O].
5. **How long a treaty runs** (DP5).
   - *Chosen at signing* (the lean): buttons for 1, 2 or 5 years (an alliance also "until ended"); a longer term needs a little more
     trust; renewed by asking, with a notice a quadrum before it ends.
   - *Until ended, with notice*: open-ended; a quadrum's notice ends it with no break.
   - *A fixed year*: every treaty one year, renewed by asking.
   - **The owner: "Chosen at signing"** [O].
6. **Talks with no radio link** (DP6).
   - *A colonist as envoy* (the lean): a real colonist travels as a caravan to their nearest town and talks there; their Social skill
     shifts the trust needed a little, as a negotiator does at a comms console; away for the journey.
   - *A courier's letter*: as step 5's declarations, a rider carries the proposal and brings back the answer.
   - *Radio only*: no link, no treaty; treaties become a reason to grow the radio.
   - **The owner: "Either a colonist as envoy or a courier's letter, but the latter is less impactful"** [O]. So both: the envoy's
     Social skill counts, a letter's does not, and a letter needs a little more trust than talk does [A: 5 more, the agent's figure].
     The radio desk counts as talk, with its operator's Social skill.
7. **Defence when the colony is raided** (DP7). The game's own military aid needs an ally (goodwill 75), costs 25 goodwill and can be
   called once a day [C: `FactionDialogMaker.RequestMilitaryAidOption`].
   - *Call by radio, no goodwill cost* (the lean): fighters come as the game's military aid do, without the cost and below the ally line;
     still once a day. A raid stays the storyteller's; only the help is ours.
   - *They come on their own*: a partner whose stations hear the raid sends fighters unasked.
   - *Goods, not fighters*: silver, medicine or ammunition after a raid instead of people.
   - **The owner: "Call by radio, no goodwill cost, and perhaps it could be anyone of your colonists that automatically make that call
     (provided suitable equipment (and time) is available)"** [O]. So the call is a duty: when a raid begins, a colonist who is free,
     can reach a radio that reaches the partner (a desk, or a set they carry) and is not drafted, makes the call on their own; with no
     such colonist free, no call goes until one is. The player can still call by hand. Who is "free" follows the game's own work (the
     radio duty's rules) [A].
8. **An ally's call the colony does not answer** (DP8).
   - *Trust falls; twice breaks it* (the lean): declining, or not answering in time, costs trust, told with why; a second refusal in the
     treaty's term breaks it, which others hear; helping (fighters, a caravan of goods, joining the war) adds trust.
   - *Broken at once*: one unanswered call ends the treaty as a break.
   - *Only goodwill*: a refusal costs some goodwill; the treaty stands.
   - **The owner: "Trust falls; twice breaks it"** [O].
9. **Others breaking a treaty with the colony** (DP9).
   - *Yes, from a cause, with a setting* (the lean): only from measured facts (trust fallen low, a war the treaty would drag them into
     against a stronger foe, the colony's own break with their friend); told by radio first where a station hears; it costs them trust
     with everyone. **"Factions may break treaties with the colony"**, on, moderate risk (an ally that does not come).
   - *Never*: only the colony breaks treaties; a treaty is a guarantee.
   - *Yes, without a setting*: the same, always on.
   - **The owner: "Yes, from a cause, with a setting"** [O]. A faction's trust in the colony is the colony's ledger; the colony's trust
     in them is a second ledger the same way (their breaks, their help given), shown on the page [A].
10. **Offers from need** (DP10, DY3).
    - *At the quadrum, from need* (the lean): once a quadrum at most per faction, by radio where heard, else a letter: trade when its
      towns are short of what the colony really sells them (the trade net, the market's memory), defence when a neighbour presses it
      (tension), non-aggression after a peace; never at random.
    - *Only on the radio net*: no offers; the net and the news say who needs what, and the player proposes.
    - *Offers, and tribute asked*: as the first, and a much stronger neighbour may demand tribute once tribute is built.
    - **The owner: "At the quadrum, from need"** [O].
11. **Embargo** (DP11, DY4).
    - *Yes, felt by real trade* (the lean): the colony refuses the target's traders and asks its treaty partners and clients to join;
      the target's towns lose the share of their trade that really came from those who joined, read from the living economy, and its
      verdict worsens accordingly; it costs goodwill with the target.
    - *Only the colony's own trade*: an embargo is just the colony refusing to trade.
    - *Later*: after treaties are in play.
    - **The owner: "Yes, felt by real trade"** [O].
12. **Corridors and truces** (DP12, DY5, LR26, LR27).
    - *Both* (the lean): a corridor asked by one side of another faction's war (yes raises the asker's trust and the other side's tension
      with the colony, told to both; no the reverse); a truce brokered at the colony's desk when both sides are worn and both hear its
      station, raising trust with both.
    - *The truce only*: no corridors asked.
    - *Later*: both wait with the living region's speculative rows.
    - **The owner: "Both"** [O].
13. **Where treaties live, and what opens them** (DP13).
    - *A Diplomacy page, a radio desk opens it* (the lean): its own page on the Ledger beside Client states (treaties, trust, offers,
      embargoes, and RimPacts' old record); shown from the start; proposing needs a radio desk or an envoy, greyed with the reason
      otherwise; no research.
    - *On the Client states page*: beside Your colony's wars and Tensions, opened by statecraft research as now.
    - *Its own research*: a new "Diplomatic service" project.
    - **The owner: "A diplomacy page, a radio desk opens it, and I think the Statecraft research item was removed?"** [O]. **Statecraft is
      still in the game** [C, 14 Dec 2026]: `PhobosRadio_Statecraft` in Signals and Society's `Defs/ClientStates.xml` (1,200 points,
      medieval), kept by every mod on the owner's list (`query-defs.py who`), and since Radio 0.472.0 one of the projects of joint
      research's "letters and statecraft" field. The Diplomacy page does not need it; client states still do.
14. **The order of work** (DP14).
    - *WA11 with treaties first* (the lean): step 1, WA11, the trust ledger, the five treaties, signing, terms and the page; step 2,
      defence calls both ways (the automatic call), refusals and their breaks; step 3, offers and embargo; step 4, corridors and truces;
      step 5, defence pacts between other factions. Each step its own hand-off.
    - *WA11 alone first*: finish slice 6 with WA11, then diplomacy's steps.
    - *Treaties first, WA11 later*: WA11 waits for defence calls, since both are about who comes to a war.
    - **The owner: "WA11 with treaties first"** [O]. Then, from card 2: the other kinds of treaty between factions, over time, and
      tribute (card 1).

### Slice 7's settings, with their risk [A]

| Setting | Risk and why | Default |
| --- | --- | --- |
| Factions may break treaties with the colony (DP9) [O, card 9] | **Moderate**: an ally that does not come, a trade treaty lost; always from a cause, and told first where heard | On |
| Factions offer treaties (DP10) | **Low**: an offer is a letter the player may refuse | On |

Treaties themselves need no setting: none is signed without the player's yes.

### Slice 7: the next step

**Design first** of step 1, as slice 6's was: the trust ledger's entries and how fast they fade, each treaty's effects in full
(non-aggression closes the pair to WA1's wars both ways; trade and passage read by traders, caravans and the sea; defence and alliance as
cards 7 and 8), and the page. Each step waits for the owner's word. **Its hand-off** (15 Dec 2026): [diplomacy-handoff.md](../archive/diplomacy-handoff.md).
**Designed** (15 Dec 2026): [below](#slice-7-step-1-designed-15-dec-2026).

## Slice 7, step 1: designed (15 Dec 2026)

From [the hand-off](../archive/diplomacy-handoff.md), the owner's card 14 ("WA11 with treaties first"). Rows DS1 to DS14 fill in WA11 (slice 6's last
row) and DP1, DP3 to DP6 and DP13 for step 1. **The owner answered its ten cards on 15 Dec 2026** (S1 to S10, [below](#step-1-the-cards-as-put)):
nine as the agent leaned, and passage with the owner's own words, so **passage waits for territories of ours**, a slice of its own (S1, S5).
A row marked [O] follows the owner's card; its figures stay [A], to be tried on the owner's world once built. **Nothing here is built; building
waits for the owner's go.**

### Step 1: gotchas first

- **The game has no treaties, and in RimWorld a faction has no land** [C]. A treaty is ours to keep and show. It moves goodwill only through
  `TryAffectGoodwillWith` (vanilla precedence), and never changes the game's own reading of who is hostile (its lines at -75 and 75).
- **Passage waits for territory** [O, cards S1 and S5]. Without land, passage had little to bite on [C, our code]: the colony's caravans are
  harmed only by the storyteller's ambushes, by factions already hostile, and our road parties and coasters "threaten nobody" (LR16). The
  owner's answer: territories of ours, shaded on the world map and growing and shrinking as towns are taken and lost, as RimPacts drew them,
  in a slice of their own; passage is built on them. Step 1 builds the other four kinds; passage is shown on the page, greyed, until then.
  **Built since 16 Dec 2026** (the owner's card passage-treaty, "Build it now"): crossing another faction's land without it is slower and waits at
  the border, and the treaty and an alliance lift both ([territories, PA1 to PA12](../archive/territories.md#passage-16-dec-2026)).
- **Today every client state fights on the colony's side automatically** [C]: `WarFronts.OnSide` (`WarFronts.cs`, line 52) and
  `ColonyWars.Fell` count every client. WA11 changes that, so a client that does not join stops being a front of the colony's wars.
- **A new client starts at loyalty 50** [C, `ClientState.loyalty`], so "above half" means a brand-new client stays out of a war until its
  loyalty rises. This is the design as worded, kept on purpose.
- **A stranger starts at trust 0** (DS6), so even a trade treaty (trust 10) needs a few kept promises first; non-aggression needs none.
  Put to the owner on card S10, who kept it.
- **The storyteller rule holds**: a treaty never adds, sizes or prevents a raid. A faction that is not hostile does not raid in the game anyway.
- **Performance first**: nothing per tick. Treaties are a short saved list; trust is a sum over a few dozen entries per faction, worked out
  when a quadrum turns, a war begins or ends, a proposal is weighed or the page opens.

### Step 1: the rows

| Row | What | Lets / stops / changes | Noticed by | When |
| --- | --- | --- | --- | --- |
| DS1 | **WA11, who joins** [O, card S8]. A client joins a war of the colony's when its loyalty is above 50 **and** one of its towns is within a front's reach of a town the foe holds (`frontTiles`, 40, the same test as a front). Weighed when the war begins and again at each quadrum's turn; it may join later, and one that falls to 50 or below leaves, its towns the foe holds staying held until the peace. A client whose towns are all occupied (`bh-occupied-client`) stays on the colony's side, with no towns to fight from. Saved on the war: `PhobosWar.joined`, the clients fighting in it. `OnSide` and `Fell` read it in place of "any client". **World Wars keep WW10** [A]: in a World War of ours every client stands in the colony's bloc, as now | **Lets** a loyal neighbour fight beside the colony, and a far or unhappy one keep out. **Stops** clients far from the fighting being pulled into it. **Changes** what a loyal client near a foe is worth | The client (its burden, DS2), the foe (its fronts), the governor's report (DS3) | When the war begins; at each quadrum's turn |
| DS2 | **WA11, the cost of joining** [O, card S9]. Each quadrum a client fights, a tenth of its year's output (`OutputYear`) counts towards its burden as goods asked do, so loyalty's burden part falls through the rule already built (CS6): a year at war weighs like 40% of its output asked. Its towns lost to the foe are lost on top | **Changes** a long war into something a sphere feels | Its loyalty | At each quadrum's turn |
| DS3 | **WA11, the governor's report** [A]. A client that stays out, or leaves, says why in a notice of the kind war news: "loyalty 42, 9 short of 51", or "no town within 40 tiles of the foe's". A client that joins says so too | **Lets** the player see why, and what would change it | The player | When it is weighed and its answer changes |
| DS4 | **WA11, a war against a client** [A]. Tension's beginnings (`WarTensions.Begin`) may now begin a war between another faction and a client, as between any two factions (today such a pair is shown as "a client" and begins none). Its call for help (CS11) reaches the colony; the colony may join through WA7's cause "at war with its client". **Joining folds the client's war into the colony's**: one war on the list, the colony's, with the client in `joined` and the client's war's occupations moved into it | **Lets** a foe pick on the weakest member of the sphere. **Changes** what the colony must answer | The client, the colony (the call), the gazette | At a quadrum's turn |
| DS5 | **WA11, a client's war on the colony's order** [A]. A new order on the client's page (CS10's asks): **declare war on a faction**, refused at loyalty 50 or below with the shortfall said. The client then fights its own war, which the colony may join as in DS4 | **Lets** the colony fight through a client without being a side | The foe, the client | When ordered |
| DS6 | **The trust ledger** [O, slice 7's card 4; its fading O, card S4]. A saved list of what each side kept and broke, each entry with its faction, its side (their trust in the colony, or the colony's in them), its kind, its weight and its day. Trust is the sum of the entries, each faded by its age, held between -100 and 100; a faction with no entries is a stranger, at nought. **Each entry halves every two years; a broken treaty halves every four**, so betrayal is remembered longer. Shown both ways (slice 7's card 9 note). The weights are in DS7 | **Lets** a long record of keeping one's word count, and a broken one cost. **Stops** trust bought by gifts alone | Every faction, through its own entries; others hear of a break (DS7) | When an entry is booked |
| DS7 | **What is booked** [O, card S3; the weights A]. **Their trust in the colony:** a treaty kept to its end +10; broken by the colony (ended early, or a war declared on the partner) -30; a mail promise or supply contract made to them kept +3, broken -6 (`MailPromises.End`, a new Framework event there; the town that holds the promise says whose); a client's call answered +4, ignored -6, booked to the client that holds the town then (`bh-handon-calls`); help the colony gives them through `FactionThanks` (a contract met, a doctor sent, a distress call answered) +2, once a day at most; a war the colony declares on them -15. **The colony's trust in them:** each wrong in the war list's ledger of wrongs (a raid -10, an attack on its people -8), booked when the wrong is noted so it outlives the wrongs' one-year ledger; a war they declare on the colony -15; a mail promise their town made kept +3, broken -6. **Others hear** of a treaty the colony breaks: every other faction the colony has met books a fifth of the weight (-6) | As DS6 | As DS6 | As DS6 |
| DS8 | **The treaties, and the one seam** [A]. Each kind names what it binds, as data on a `TreatyFigures` Def beside `WarFigures`: **no war** (closes the pair to WA1's beginnings and WA7's declarations, both ways, for its term), **trade**, **passage**, **defence**, **alliance**. A kind is a list of binds: non-aggression {no war}; trade {trade}; passage {passage}; defence {no war, defence}; alliance {no war, trade, defence, alliance}, and passage once territory is built (card S7). **Every reader asks one question**, `Treaties.Binds(faction, bind)`, never the kind's name, so step 2's calls read `defence`, passage reads territory, tribute adds a bind of its own, and treaties between other factions (slice 7's card 2) use the same list with two factions in place of the colony | **Lets** each later step plug in by reading a bind | As each bind's row | When a reader asks |
| DS9 | **What each bind does in step 1**. **No war** [A]: as DS8. **Trade** [O, card S2; the 5% A]: their traders, at the colony's homes and in their towns, sell to the colony and buy from it at 5% better prices; their merchants of ours (trade stock slice 5) carry more of what the colony has really bought from them (`MarketMemory`); the trade net counts the treaty in each town's verdict of the colony. **Passage** [O, cards S1 and S5]: waits for territories of ours; shown greyed until then. **Defence and alliance** [O, card S7]: signed and shown now, both bind no war, an alliance also binds trade (and passage once built), and the partner's enemies notice (DS12); their calls for help, both ways, and WA12's allies come in step 2 | As each says | Traders, the economy, the trade net, enemies | As each says |
| DS10 | **Signing** [O, slice 7's cards 3 and 6; the figures O, card S10, as the agent's starting values]. A proposal is weighed with no dice: past a goodwill line and a trust line for its kind, they sign; below, the answer says which line is short and by how much. Lines (goodwill, then their trust in the colony): non-aggression none and 0; trade 15 and 10; passage 25 and 20 (kept for when it is built); defence 50 and 40; alliance 75 (the game's ally line) and 60. **Talk** at the radio desk (`RadioDeskCall`, a new `DeskErrand`) or by an envoy: the speaker's Social skill moves the trust needed by half a point a level from 10, so -5 at 20 and +5 at 0. **A courier's letter** (`ColonyWars`' courier) has no skill and needs 5 more. Never with a faction at war with the colony (that is a peace, step 5), one standing opposed to the colony in a World War of ours, a client of the colony's, or a permanent enemy | **Lets** a deal be planned towards: the answer says what to fix. **Stops** a treaty from nothing. **Changes** who goes to talk | The faction, the radio log | When the word arrives |
| DS11 | **Non-aggression with a hostile faction** [O, card S6]. Signed past their trust line (0), it brings their goodwill up to nought through the game's own way (`TryAffectGoodwillWith`, as a parley's peace does), ending the game's hostility, and binds no war for its term. Goodwill can fall again afterwards by the game's own rules; a fall back into hostility ends the treaty, as a break by the colony only where the colony declared war | **Lets** hostility end without a war (`bh-declare-hostile`). **Changes** a parley into a lasting peace | The faction, the game's own letters and quests | When signed |
| DS12 | **Terms and renewal** [O, slice 7's card 5; the figures O, card S10]. Buttons for 1, 2 or 5 years, and for an alliance "until ended". A longer term needs more trust: 2 years +5, 5 years +10, until ended +15. A notice a quadrum before a term ends; renewed by proposing again, weighed as a new one, with no gap if signed before the end. A treaty that runs its course is kept (DS7). **Ending one early is a break by the colony** (DS7), behind a confirming dialog that says the trust it costs | **Lets** a short trial before a long bond | The partner, others (a break) | Signing; the quadrum's turn |
| DS13 | **Who notices** [A]. A defence treaty or an alliance raises the colony's tension with the partner's enemies (factions at war with it, or with tension past half): a new part of `WarTensionRule`, **pact**, beside border, hunger, losses, faith and goodwill (the colony's pairs only; slice 6's card 3 already lets such a pair declare on the colony, behind its setting). A treaty signed, renewed, ended or broken is a line in the radio log's world news and the gazette ("Treaty signed", a new `WarStage`), and a notice of a new kind, **diplomacy** (routine). An alliance must never pull the colony's foe onto its side (`bh-foe-in-own-bloc`): a faction at war with the colony signs none | **Changes** who the colony's friends make its enemies | The partner's enemies, the gazette, the log | When signed or ended |
| DS14 | **The Diplomacy page, and where it lives** [O, slice 7's card 13; its look and the split A]. Its own page on the Ledger, beside Client states, shown from the start, no research. Left: every faction met, with goodwill, their trust in the colony, the colony's in them, and its treaties. Right, for the one chosen: its treaties and terms; the ledger entries that make each trust, newest first, each with its fading weight; and a **Propose** button for each kind with its term buttons. A greyed button says why (no desk reaching them and no envoy, a line short, at war, a client, passage not yet possible). Below: offers to come (none until step 3, and the section says so) and **RimPacts' old treaties** (`Dialog_PhobosTreatyRecord`, MV4) where there are any. Every button has an icon. A Propose button picks how: **radio desk** when a desk reaches them (`RadioDiplomacy.RequestReach`), **envoy** (a caravan arriving at their town gets "Talk treaties" from a caravan arrival action, as our relay posts do), or **courier**. **The saved facts** (treaties, the trust ledger) live in the Framework, on `GameComponent_PhobosWars` beside the wars and wrongs, so `AtWar`, `InTruce` and tension's beginnings read "no war" there; the rule is game-free, `TreatyRule` in the Framework's `Rules/`, with tests. Talks, the envoy, the page and the notices are in Signals and Society, beside `ColonyWars` | **Lets** the player see all of it in one place. **Stops** a second store of the same facts | The player | When opened |

### Step 1: cost [A]

Nothing per tick. At each quadrum's turn: one pass over the treaties (a few at most) for ends and notices, and WA11's weighing for each war
of the colony's (one pass over its clients' towns against the foe's, as a front's facing). Trust: a walk of one faction's ledger entries
(dozens at most, pruned once an entry's faded weight is below 0.5) when a proposal is weighed, a quadrum turns, or the page draws its list
(cached for the page's life). The ledger is booked from events already raised (a promise ended, a call answered, a wrong noted). **To be
measured with `perf.py`** on the owner's colony, after asking them, once built.

### Step 1: settings, with their risk [A]

None new in step 1. Treaties need the player's yes. WA11 changes how clients behave in a war, but puts nothing of the player's at more risk
than now (a client that stays out risks only itself). DP9's setting comes with others breaking treaties (step 4).

### Step 1: the cards, as put

Asked in the session on 15 Dec 2026, in three rounds. Each card's options are written as they were put, the agent's lean first; the owner's
answer follows in bold.

- **S1, the passage treaty** (DS9). RimWorld factions have no land, and only the storyteller's ambushes harm caravans, so passage cannot
  honestly mean "unharmed on their roads".
  - *Roads and ports open* (the lean): their road parties and coasters may run to the colony's client towns and coastal homes as real trade,
    and the colony's caravans at their towns hear by radio of hostile parties their stations heard on the roads.
  - *Fold into trade*: four treaties; the trade treaty takes the open roads and ports.
  - *War passage*: in a war, the colony's side's fronts may reach the foe through the partner's towns.
  - **The owner: "We really do need to introduce land/territory as a feature and it's something I was going to bring-up. Within RimPacts,
    you had the territory of each faction as a shaded, semi-transparent, area on the World Atlas you could visibly see and monitor, and I
    would like to introduce this to our own mod(s) too. Additionally, it would grow/contract as towns/colonies were captured/lost, as well."**
    [O]. So card S5 followed.
- **S2, the trade treaty** (DS9).
  - *Prices, stock, verdict* (the lean): 5% better prices both ways; their merchants carry more of what the colony has really bought from
    them; the trade net counts it in each town's verdict.
  - *Prices only*.
  - *Stock and visits*: no price change; more of what the colony buys, and their trader caravans chosen a little more often among the game's
    visits, none added.
  - **The owner: "Prices, stock, verdict"** [O].
- **S3, the ledger's weights** (DS7), as listed there.
  - *Those weights* (the lean).
  - *Heavier breaks*: a broken treaty -50, and others hear at a third.
  - *Treaties and promises only*: no entries from client calls, help or wrongs.
  - **The owner: "Those weights"** [O].
- **S4, how fast an entry fades** (DS6).
  - *Halve every two years, breaks every four* (the lean).
  - *Even over three years*, as old losses fade in tension.
  - *Halve each year*.
  - **The owner: "Halve 2 yrs, breaks 4"** [O].
- **S5, territory and step 1**. RimPacts spreads every town's claim outward over the world's tiles, cheapest ground first, filling gaps
  between neighbours, and draws the result as a shaded overlay [C, its `RptRegionBuild`, read in our words]; no other mod on the owner's
  list does it [C, `owner-mod-list.md`].
  - *Its own slice, passage waits* (the lean): territory gets its own design record; step 1 builds the other four treaties; passage is
    built on territory.
  - *Territory first*: designed and built before any of step 1.
  - *Inside step 1*: one much larger step.
  - **The owner: "Own slice, passage waits"** [O].
- **S6, non-aggression with a faction already hostile** (DS11).
  - *Signing lifts goodwill to nought* (the lean), as a parley does, and binds no war for its term.
  - *Not hostile only*: a hostile faction must be calmed by parley first.
  - *Binds, goodwill untouched*: closes wars of ours, leaves the game's hostility and its raids.
  - **The owner: "Signing lifts to nought"** [O].
- **S7, defence and alliance in step 1** (DS9).
  - *Sign now, bind no war* (the lean): an alliance also binds trade (and passage once built); enemies notice; calls come in step 2.
  - *Greyed until step 2*.
  - *Sign now, no binds yet*.
  - **The owner: "Sign now, bind no war"** [O].
- **S8, when a client joins the colony's war** (DS1).
  - *At the start and each quadrum* (the lean): may join later, or leave below loyalty 51.
  - *At the start only*: in stays in, out stays out.
  - *Any distance*: loyalty alone decides.
  - **The owner: "Start and each quadrum"** [O].
- **S9, what joining costs a client** (DS2).
  - *A tenth of its year's output a quadrum* (the lean).
  - *A twentieth a quadrum*.
  - *Only its losses*.
  - **The owner: "A tenth a quadrum"** [O].
- **S10, the signing figures** (DS10, DS12), the agent's starting values as listed there.
  - *Those figures* (the lean), to be tried on the owner's world once built.
  - *Strangers can trade*: trade's trust line 0.
  - *Stronger talk*: Social moves the trust needed a whole point a level (±10).
  - **The owner: "Those figures"** [O].

### Step 1: what comes next

**Built** (15 Dec 2026, on the owner's go, all four parts in one change): (1) WA11 (DS1 to DS5); (2) the trust ledger (DS6, DS7); (3) treaties,
signing, terms and their notices (DS8 to DS13); (4) the Diplomacy page (DS14). **Territories of ours** (S5) have their own design record, [territories.md](../archive/territories.md),
then passage is built on them.

### Step 1 as built (Signals and Society 0.480.0, Framework 0.694.0)

Built on the owner's "Go ahead and build step 1" (15 Dec 2026), all four parts in one change, since they share the war store. Only what
differs from the rows above is kept here; what the version delivered is in the two changelogs.

- **Where it lives [A].** The figures and their rules are game-free in the Framework (`TreatyRule`, `TreatyFigures`; WA11's in
  `WarTensionRule`), with tests. The saved ledger and treaties are in the Framework's war store (`PhobosTreaty`, `PhobosTrustEntry`,
  `PhobosTreatyKindDef`), so another mod can read what binds whom (`Binds`). The kinds are Defs (`Treaties.xml`); the signing, the ledger's
  bookings, WA11 and the page are Signals and Society's (`Services/Diplomacy`, `ClientWars`, `DiplomacyUI`).
- **DS7, the pact's tension [A], differs.** The row says a pact adds tension when the partner's tension with a third faction is past half. As
  built it counts **a faction at war with the colony's defence partner, or hostile to it** (`PactWithEnemyOf`): the war store answers that at
  once, where a partner's tension would need every pair measured first. The part is worth up to 0.15 (`pactWeight`) and is named "pact" in
  the window.
- **DS4 is applied in the tension window's standing [A].** "A client never begins a war by itself" is a standing of its own ("a client"),
  so a pair whose would-be starter is a client waits for the colony's order (DS5) instead of beginning.
- **Card S2's stock and verdict are not built.** Only the trade treaty's prices are: a twentieth better both ways at the partner's traders
  (a Harmony postfix on `Tradeable.GetPriceFor`, the colony's sale never above its buy). More stock of what the colony buys, and the trade
  net's verdict, have no clean place to hook: merchants are the Framework's trader kinds in XML. **The plan [A]**: a stock generator on
  our merchants that reads the market memory's counts for the partner, and the verdict read from the same counts; it comes with step 2.
- **The hour's look, not the quadrum's [A].** Treaty ends, notices and lapses are looked at once a game hour (a handful of treaties), so a
  notice lands on its day rather than at the next quadrum's turn; couriers arrive the same way. Faded trust is let go once a day.
- **The page's list is cached [A]**, made again when the ledger or the treaties in force change, a new game is loaded, or every four game
  hours (for goodwill and fading). The detail of the one faction picked is drawn live.
- **Settings:** none new, as the record said.
- **Measured:** not yet. Step 1's cost is to be recorded with `perf.py` on the owner's colony, after asking them.

## An order of slices [A]

1. **Client states of ours**, with RimPacts absent: CS1, CS2, CS4 to CS6, CS8, CS10, CS13, CS14 (a client, held and growing).
2. **The sphere's reach**: CS9, CS11, CS12 (works, calls for help, orders that travel). **Built, Radio Framework 0.411.0.**
3. **A World War of ours, enough to keep one** (WR8's blocs, occupied towns and ending, with WR1's war list): designed in full first,
   since a kept World War (MV5, card 6) must carry on in ours. **Designed 12 Dec 2026** (WW1 to WW12,
   [above](#slice-3-a-world-war-of-ours-designed-12-dec-2026)).
4. **The move from RimPacts**: MV1 to MV7, so the owner's save can carry the Protectorate, and its World War if kept, across.
5. **Restless and free**: CS3, CS7 (towns asking to join, breaking away, independence).
6. **Wars**: WR2 to WR7, designed in full first. **Designed 13 Dec 2026** (WA1 to WA13,
   [above](#slice-6-wars-of-ours-designed-13-dec-2026)).
7. **Diplomacy**: DY1 to DY5, designed in full first. **Reviewed by card 14 Dec 2026** (DP1 to DP14,
   [above](#slice-7-diplomacy-a-design-review-14-dec-2026)), in five steps, WA11 with the first.
8. **Then RimPacts can go**, on the owner's word.

Each slice waits for the owner's word.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X20: orders to client states from any desk on the data network; in a war, a cut cable or a taken desk matters.

**Linked from [keeping the F-35B](../aircraft/vehicle-f35b.md#keeping-the-f-35b-her-ground-her-upkeep-her-pilot-and-her-wreck-23-dec-2026)** (23 Dec 2026, design only): JK19, JK21 and JK22: a jet is bought before one can be built (the owner's answer of 23 Dec 2026), from a close ally for less or an arms dealer for more (JK23, card `f35-seller`, the same day), and a seller may later hold back spares; CS9's landing field is a forward base (JT26); overflight by a jet nobody can see is left to row JT28.

**Linked from [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md#what-each-other-record-gains)** (24 Dec 2026, design only): a dependency part beside loyalty, trust ledger entries, a sickness call, and stimulants for levies. That record's cards were answered on 24 Dec 2026; rows here change with the slice that builds them.

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV48, SV50 and SV67 to SV71: embassy sleeves and stacks as hostages; the spies and puppets among them are open **as sketches only** (the owner's card `sv-spies`, 27 Dec 2026). The rest of DY6 stays left for later.

**Linked from [D'thorga Genomes](../medical/genomes.md)** (29 Dec 2026, design only): proposed kinds of treaty beside DP1's: marriage (GN66) and "neither reads the other's people" (GN67); a reading found out as a proposed entry in the trust ledger (DS7); a governor of the House's blood or name as the start of a cadet house (CS5; GN71). Other houses' lines are slice `gn-s10`, a sketch.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): CS8 (a client rises by research the colony shares) is the road RW17 takes for a client state: research that reaches a town's harvest, its sickness and its strength in a war. For any other town it goes through the living economy.

**Linked from [signals intelligence](../signals-and-defence/signals-intelligence.md)** (29 Dec 2026, design only): a client town may host a listening station, and a treaty term may share what each side hears (SI19, slice `si-s13`); a drawing of who talks to whom can show two factions "at war" who talk every night (SI29). Listening to friends and clients without asking is on that record's grim side, with a setting of its own. No row here changes.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (27 Dec 2026):** **slices 1 to 4 and 6 are built, and slice 7's first step with passage**; towns asking to join or breaking away
(CS3, CS7) and the trade treaty's stock and verdict are not. In order: slice 1 is built (Radio Framework 0.408.0): client states of ours, CS1, CS2, CS4 to CS6, CS8, CS10, CS13 and
CS14, behind the owner's setting **Client states** (on), [as built](#slice-1-as-built-radio-framework-04080) below. **Slice 2, the sphere's
reach, is built** (Radio Framework 0.411.0 with Framework 0.628.0): works, calls for help and orders that travel (CS9, CS11, CS12),
[as built](#slice-2-as-built-radio-framework-04110) below. Wars (WR1 to WR8) and diplomacy (DY1 to DY6) followed as slices 3, 6 and 7. **The owner's seven answers are in** (12 Dec 2026, [below](#the-owners-answers-12-dec-2026)):
six as the agent leaned, and the move off RimPacts offers the player a choice to keep or end a World War, so ours needs a World War
of its own (WR8) before that move. **Slice 1's four answers are in too** ([below](#slice-1-the-owners-answers-12-dec-2026)).
**Slice 3, a World War of ours, is designed** (WW1 to WW12, with the owner's five answers of 12 Dec 2026;
[below](#slice-3-a-world-war-of-ours-designed-12-dec-2026)), **and being built on the owner's word of 13 Dec 2026**: WW2 (who holds a
town), WW1, WW3 and WW8 (our war list, blocs and relations; Radio Framework 0.422.0, Framework 0.635.0), and WW5 to WW7 (fronts,
weariness, peace terms and the player's towns; Radio Framework 0.425.0, Framework 0.638.0) and WW4, WW9, WW11 and WW12 (a war grows
into a World War, the player joins a side or stays out, the news, the setting; Radio Framework 0.428.0, Framework 0.641.0) are built,
so slice 3 is built whole. **Slice 4, the move off RimPacts, is built** (on the owner's word of 13 Dec 2026)
([below](#slice-4-the-move-off-rimpacts-13-dec-2026)): its look first (MV1; Radio Framework 0.444.0, Framework 0.654.0) and the client's move to ours
(MV2, MV3; Radio Framework 0.447.0, from a dev action) and the wars' carry (MV4, MV5; Radio Framework 0.449.0, Framework 0.658.0) are built, and so is
the move's one button with the mercenaries, the marks on people and the check afterwards (MV6, MV7; Radio Framework 0.450.0), with the check
also a save check (phobos-modkit 1.237.0). **The owner's save has made the move** [C, PG1 of 15 Dec 2026]: RimPacts is off, the
Ryūmon Protectorate is a client of ours with its towns, and the World War went on as ours ([as built](#slice-4-as-built)). So slice 4
is finished: the look as a Companion page from the save (part of MV1) was dropped by the owner on 15 Dec 2026 [O].
**Slice 6, wars of ours, is designed** (WA1 to WA13, 13 Dec 2026; [below](#slice-6-wars-of-ours-designed-13-dec-2026)) **and being built** from
[the hand-off](../archive/wars-of-ours-handoff.md): step 1, tension and old losses (WA1, WA2, WA10's first line), is built (Radio Framework 0.456.0,
Framework 0.664.0), step 2, a war begins (WA3, two of WA13's three settings, WA10's next lines; Radio Framework 0.458.0, Framework
0.667.0), step 3, fought by fronts (WA4, WA5; Radio Framework 0.459.0, Framework 0.668.0), and step 4, ending from exhaustion (WA6; Radio Framework
0.463.0, Framework 0.671.0), and step 5, the colony's own wars (WA7 to WA9, WA13's third setting, WA4's last line; Radio Framework 0.468.0,
Framework 0.676.0; [as built](#slice-6-as-built)). Clients in wars (WA11), step 6, went with diplomacy's first step.
**Slice 7, diplomacy, is reviewed by card** (DP1 to DP14, the owner's fourteen answers of 14 Dec 2026;
[below](#slice-7-diplomacy-a-design-review-14-dec-2026)): the five treaties, then tribute; trust from a ledger of promises; a Diplomacy page
a radio desk opens. **Its step 1 is designed** (DS1 to DS14, the owner's ten answers of 15 Dec 2026;
[below](#slice-7-step-1-designed-15-dec-2026)), and **built** (Signals and Society 0.480.0, Framework 0.694.0;
[as built](#step-1-as-built-signals-and-society-04800-framework-06940)): WA11, the trust ledger, four treaties with signing and terms, and the
Diplomacy page. Not built: passage (waiting for territories of ours, their own record), the trade treaty's stock and verdict (step 2).
