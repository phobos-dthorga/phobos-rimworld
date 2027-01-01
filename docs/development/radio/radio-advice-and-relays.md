# Radio advice and relays (26 Nov 2026)

**Status (30 Dec 2026):** Built. Its Relays part is a register: every design that leans on a repeater adds itself there.
**Built:** advice by radio, the Elmer, other factions' doctors, repeaters between tiles, and two radios sharing a mast. **Not
built:** another faction's help in trade talks, our colony advising others, and calling an aircraft when advice is not enough.
**Waits on:** a picture, for the Strengthen the mast upgrade.

The owner, 26 Nov 2026: "An idea I just had is a doctor providing medical support/advice over the radio! We even have this in
Australia, right now. This could work with other skills just as well too. If we were to implement all this, how would it look, before
we were to go ahead with anything real?" Then, on seeing the sketch: "Build the mock-up page, and send the cards ^ ^ We could also tie
this into another thing I wish to implement, and that's relays through a base station or world outpost. There's another session doing
partial work on this already with the Datum, and this might be the time to formalize such a concept. Hiddensoul does it in the real
world when he's too sick to get out of bed and one of my radios, a Zastone, supports it too."

Both ideas were already in the owner's radio design of 18 Oct 2026 ([radio-framework-design.md](radio-framework-design.md)): "Flying
doctor: a remote doctor talks an unskilled pawn through treatment", "an Elmer who teaches skills from afar", "repeaters extend it",
"a vehicle can act as a mobile relay" and "Relay outpost: outpost on a hilltop tile". This record gives them their rules.

**Also in this file, each a record of its own until 30 Dec 2026:**

- [Sharing a relay mast: more radios, and what a full mast costs (6 Dec 2026)](#sharing-a-relay-mast-more-radios-and-what-a-full-mast-costs-6-dec-2026)

## Read this first

- **Only what the status line names is built.** Every figure marked **[A]** is the agent's proposal; **[O]** is the
  owner's choice, by card on 26 Nov 2026.
- **Radio advice was a Phase 4 item of the radio's roadmap**, brought forward on the owner's word (26 Nov 2026: "go ahead and build
  the radio advice").
- **Reach between world tiles (Radio 0.21.0) is itself not yet tested in game** (rows 600 and 601), and both ideas lean on it.
- **Not yet checked:** whether a mod on the owner's list already gives advice by radio; how the skill lift reaches the game's tending
  and surgery code; which skill our vehicle repairs read. Each is checked before any build.

## The mock-up page

- **Where:** <https://claude.ai/artifact/2C3uwuEwVrzgCLtTMLNF5Z>, a private page only the owner can open. Its source is not in this
  repository; this record holds everything it showed.
- **What it runs:** a port to JavaScript of the mod's link budget (`src/PhobosRadio/Physics`, `LinkBudgetService.EvaluateWorld`) with
  the Defs' own figures: the desk's 25 W, the hand-held's 5 W at 1.5 m, a vehicle radio's 25 W at 3 m, the Datum's 10 m mast, the whip,
  the mast and its 15 m extension, the 100 W amplifier, FM voice's 12 dB in 12.5 kHz, walls at 10 dB, rock at 30 dB a cell, a thick
  roof at 60 dB, and 1 km a tile. Tend quality and surgery chance by Medicine level are the game's own stat Defs
  (`python scripts/query-defs.py patched MedicalTendQuality --type StatDef`, and `MedicalSurgerySuccessChance`).
- **What it invents:** the map, the names, where things stand, 20 m of coax at home and at an outpost, and 40 m from a bed to the mast.
- **Checked outside the browser** (26 Nov 2026): the port gives a horizon of 20.2 km for 3 m against 10 m and 26.1 km for 10 m against
  10 m (the changelog's "about 20 tiles, 26 with a 10 m mast"), 6.02 dB for doubled distance, and −125.0 dBm for the noise floor.
- **Its controls:** drag the convoy and the relay or move them with the keyboard; preset buttons for every piece of kit and for every
  option the cards offered.

### What it found

| | Finding | What follows |
| --- | --- | --- |
| F1 | **Between tiles a link is clean right up to the horizon, then gone.** A 25 W radio has more than 50 dB to spare at 20 km in free space, so no Marginal or Workable link ever shows | The owner chose plane-earth fading ([card 8](#the-cards-as-put)) |
| F2 | **Plane earth changes vehicle radios little.** 25 W at 3 m to a 10 m mast is still Clean (about 16 dB) at 20 km. A hand-held to the same mast falls to Workable (about 10 dB) by 15 km | Advice's "less on a marginal link" will bite mostly on hand-helds and from walls and rock at either end |
| F3 | **The two-way rule shows.** With a 100 W amplifier at home, the far end's own power still decides | Worth a line in the player guide: an amplifier does not help you hear |
| F4 | **A hand-held under a mountain reaches the station's mast through one cell of rock, not two** (thick roof 60 dB, rock 30 dB a cell, 40 m, UHF: about +6 dB, then −24 dB) | The bed case works with the mod's present figures |
| F5 | **A relay on high ground changes everything.** 300 m up, an outpost's horizon to a truck is about 80 km against 20 | The owner chose site height by hilliness ([card 7](#the-cards-as-put)) |

## Radio advice

A skilled colonist talks a less skilled one through a job over the radio. The model is Australia's Royal Flying Doctor Service, which
gives medical advice by radio and telephone to people far from a doctor, who treat from a numbered medical chest.

### How one call plays [A]

1. **A job starts as normal.** A driver with Medicine 3 tends a wounded gunner, 15 tiles from home.
2. **The radio looks for a better head.** If a colonist with a higher skill is free and in radio touch, a call opens. It takes one
   voice channel at the station, as a new kind in the channel ledger ("advice call"), and may take a channel from local voice when the
   station is full, as the ledger already allows a kind to.
3. **The adviser gets a job**: "talking Mako through tending Ilse's patient". They stand at the desk, or stop and use their hand-held,
   until it is done. One call at a time for each adviser.
4. **The carer works above their own skill**: a share of the gap to the adviser's, by how good the link is.
5. **It is slower**: each step is spoken.
6. **If the link drops, the carer finishes alone**, at their own skill. A message says the call dropped. The result is never worse than
   having had no advice.

### The figures

| Thing | Value | Whose |
| --- | --- | --- |
| Share of the gap closed on a workable or clean link | Half | [O] |
| Share on a marginal link | A quarter | [O] |
| Both, while links run as clear as the signal is (the default; Radio 0.177.0) | Half on a clear line, falling with the words that get through to about a third on the weakest ([as built](../archive/radio-data-links.md#slice-7-part-3-as-built-radio-framework-01770-3-dec-2026)) | [A], on the owner's "Follows the link fully" |
| Where the adviser may be | Any radio in reach: the desk, or a hand-held that reaches a station, even from bed | [O] |
| Work speed while talked through | About 30% slower | [A] |
| What stays the carer's own | Manipulation and Sight: the game applies them after the skill | [A] |
| The lifted skill | Rounded down to a whole level, as the game's skills are | [A] |
| Calls for each adviser | One at a time | [A] |
| The carer learns faster while talked through | A bonus to the skill gained, size not set | [A] |
| The call's mode | FM voice, 12 dB in 12.5 kHz, the mod's own | The mod's |

Example, with the game's own stats: Medicine 3 gives a tend quality of 50% and a surgery chance of 40%. Talked through by Medicine 16 on
a workable link, the carer works as Medicine 9: 110% and 85%.

### What it covers first [O]

The owner chose all four offered.

| Job | Skill | Notes [A] |
| --- | --- | --- |
| Tending, people and animals | Medicine | The first to build; no risk beyond the adviser's time |
| Surgery | Medicine | Its own setting, see [risk](#risk-and-settings) |
| Field repairs of our vehicles | The skill our repair job reads (to check) | A mechanic at home talks a driver through a broken-down part |
| Trade talks | Social | A convoy's trader with home's best negotiator on the line; the lift goes through the game's own price stat and its cap. Needs care with balance: propose figures before building |

Each is a row in a table Def, so another job is data, not code. **Left out on purpose [A]:** Plants, Mining, Cooking and Art are hand
skills that talk does not carry. Teaching from afar (School of the Air, the Elmer) is a different feature on the same call and stays in
the radio design's Phase 4.

### Kit that would make it better [A]

- **A numbered medical chest.** The Flying Doctor's chests hold numbered items, and its doctors prescribe by item number. Ours would add
  a sixth of the gap for medicine, and sit on a truck or at an outpost. In the world, so its picture is made paid.
- **A body chart**, part of the chest: Sister Lucy Garlick, a flying nurse at Wyndham, devised the "Where Does It Hurt?" chart in 1951.
- **A picture**, later: the "vehicle picture" channel kind exists, so a camera link could let the doctor see the wound.

### The four questions

- **What it lets the player do:** treat well away from the doctor; keep the doctor safe at home; have one doctor serve several parties,
  one call at a time; get help from a doctor who is in bed themselves.
- **What it stops:** the adviser does no other work during the call; a channel is taken; a party past radio reach is on its own.
- **How it changes play:** a truck with a radio and a chest goes out instead of the doctor; antenna height, relays and a hand-held by the
  bed start to matter to medicine.
- **What outside notices:** the patient and the carer get a thought and a better opinion of the adviser; the station's Net tab and
  waterfall show the call; jamming can cut it (the Prowler's jam fields exist); with HF later, a neighbour could ask for the colony's
  doctor for goodwill, or the colony could ask theirs; and the adviser could call out an aircraft of ours, as the Flying Doctor flies
  when advice is not enough. The last two are ideas only.

### Risk and settings

- **Tending, repairs and trade: no risk [A].** Advice never makes a result worse than working alone; it costs the adviser's time.
  Who may be pulled to the radio is decided by the work's own work type in the Work tab (as built: see below).
- **Surgery: moderate [O]** (the owner's card of 26 Nov 2026, "Moderate, on by default"). The player may attempt an operation they would not have tried alone, and a call
  that drops part-way leaves the carer at their own skill. One person can be lost; the player chooses the bill and can see the link
  before starting. So it gets its own setting, on by default.

### Other factions [A]

Advice works between any two people of one faction who hold radios in touch, so a raid's medic could be talked through by a doctor at
its camp. Nothing gives other factions radios yet; the rule should not assume the player's faction.

### Cost

Nothing each tick. One look when a tending, surgery, repair or trade job starts: the map's cached contacts, or the convoy's reach, which
is already asked at most once a tenth of a game hour. The lift is read from a small table of calls in progress. A call ends with its job.
To be measured with `python scripts/perf.py` before and after, as every radio feature is.

### Where it would live [A]

- **The call, its channel kind, the adviser's job and the rule** (game-free, with tests): the Radio Framework.
- **The chest, and links to Triage and care needs:** D'thorga Medical, only when the radio is installed.
- **The mechanic's row:** D'thorga Vehicles' radio tie-in.
- **For another game:** the rule (a share of a skill gap by link quality) is game-free and could move to phobos-modkit's side with the
  link budget; the jobs and stats are RimWorld's.

### As built (Radio 0.23.0, 26 Nov 2026)

Built on the owner's word of 26 Nov 2026. Where it differs from the design above:

- **The lift is D'thorga Framework's, for any helper** (Framework 0.330.0, `Phobos.Framework.Skills`): a source registers, and a
  stat part added in code to each lifted stat raises the stat's factors for the skill to the lifted level (the game's own two kinds of
  factor are read) or slows a work speed while a call is live. The help shows as a line in the stat's explanation. A vehicle repair's
  minimum skill asks the same seam. A tend on the road, which has no job, is wrapped by a Harmony prefix on the game's tending (it never
  skips it), so help read for its quality is booked once the tend is done. Advice by radio is the first source; a later one (the Elmer,
  a manual) adds no code there.
- **Who may advise is the work's own work type, switched on** [A]: Doctor for medicine, Construction for repairs, and for trade anyone
  not incapable of social work. No new Work tab column.
- **A call takes no channel of its own** [A]: the two radios already hold theirs in the ledger. The "advice call" kind was dropped.
- **Where the adviser takes it** [A]: on a hand-held where they stand (a job that holds them there), in bed with no job if they are
  resting there awake, or at the nearest powered station's desk they can reach, if they carry no radio. In the trade talks the game
  stops, so only an adviser already on a hand-held can take the call.
- **Acts with no job** [A]: a convoy's tend, a convoy's repair and the trade talks are helped at once, and the adviser is then booked on
  the radio: 1250 ticks after a convoy's tend (the game's caravan tending interval), 2500 after a repair or trade. A message for the
  same carer and act on the road is said at most once a day.
- **A carer must have a radio**: a hand-held served by a station on their map, or a convoy whose radio reaches home. Between tiles the
  adviser must be on the home map the convoy reaches. A carer on another map with no station of its own gets no advice yet.
- **Chest** [A]: within 8 cells or in the carer's room, carried, or anywhere in the convoy's inventory.
- **Thought** [A]: the carer gains "talked me through it by radio", +6 opinion of the adviser for 10 days. The patient gets nothing.
- **Not built**: a downed adviser (a person must be able to take a job
  or lie awake in bed); advice in person without a radio. **Aiming at one colony through another's repeater** (Radio 0.24.1; the
  owner's card of 27 Nov 2026, "Make it work", after radio-autonomy set it aside for two reasons): a convoy's call goes first to the colony
  its reach home finds; only when nobody there can help does it ask each other colony in turn, aimed at that colony's stations alone, so
  another colony's station with the repeater upgrade carries it (`IRemoteReachSource.Homes`, a lazy list; `ConvoyReachSource.MarginTo`).
  Both reasons are answered: the aimed search books its relay places under the convoy and that colony together
  (`RelayNodes.BestChain`'s `leaseHolder`), never touching the convoy's own; and the extra searches run only when the first colony could
  not help, kept with the offer for 250 ticks, so with one colony they never run.
- **Cost, as built**: every 60 ticks, a set lookup on each colonist's job on maps with a station; a search of the home map's colonists
  only for one doing advisable work with no call, at most once every 250 ticks each; an offer for a person off the map kept 250 ticks.
  A read of a lifted stat costs two dictionary lookups when no call is live. **To measure with `scripts/perf.py`** before and after,
  on the owner's colony, when the owner says go.

## The Elmer and other factions' doctors

**Built in Radio Framework 0.26.0 with D'thorga Framework 0.336.0** (the owner's cards of 27 Nov 2026)
to 653. In ham radio an Elmer is the experienced operator who teaches a newcomer; the radio design's Phase 4 named one, "a radio mentor
who teaches skills from afar". The Royal Flying Doctor Service is the model for the second: its doctors advise remote stations and
communities by radio.

The owner's cards are 11 to 14 in [the cards as put](#the-cards-as-put).

### The Elmer, as built

- **The carer learns the skill half again as fast** [O] while a call is live: every gain of experience in that skill is multiplied by 1.5
  before the game's own learn rate, passions and daily saturation apply (D'thorga Framework's `SkillLifts.Teach`, a prefix on the game's
  learning that never skips it). It holds only while the carer's own skill is below the adviser's, since a call opens only then.
- **Where the game gives experience**: a tend's end, an operation's work, a repair's work, the trade talks. A convoy's tend gives no
  experience in the game, so on the road the Elmer adds none [O, kept as built on the Decisions page, 27 Nov 2026]: it multiplies what the game gives, and
  never invents it.
- **The adviser gains a little Social** [O]: 0.05 experience a tick on a live call, half what a crafter gains at a bench (0.1 a tick
  in the game) [A], and the same for the time booked after an act on the road or the trade talks. An hour on the radio is about 125.
- **The four questions.** It lets a skilled colonist bring on a beginner without standing beside them; it stops nothing new (the
  adviser's time was already spent); it changes play by making a radio by the doctor's bed a way to train the next doctor; what outside
  notices is the carer's skill rising and the adviser's Social, both on the colonists' cards. **Risk: none** [A]: it only adds experience.
  No setting of its own.

### Other factions' doctors, as built

- **When**: a colonist tends or operates, or repairs one of our vehicles, and no colonist of the player's can help (none more skilled,
  free and in touch). Medicine and vehicle repairs [O] (the owner's answer on the Decisions page, 27 Nov 2026, "Medicine and vehicle
  repairs", against the agent's lean of medicine only; Radio 0.27.0, row 656): a faction has a mechanic as well as a doctor, made and kept
  the same way, and the two share the faction's terms (one call a day from an ally, whoever answers) [A]. Trade talks stay the
  player's own.
- **Who**: one doctor for each faction that is not hostile, not hidden and at least industrial (a faction before industry has no
  radio) [A]. The doctor is a person of that faction, made once and kept in the world, so the same name answers each time. Their
  Medicine is authored by how advanced the faction is [O, kept as built on the Decisions page, 27 Nov 2026]: 10 for an industrial
  faction, 14 for a spacer one, 16 beyond; a mechanic's Construction the same [A].
- **Reach** [O, "By real radio reach"]: each settlement is heard as a 50 W base station on a 20 m mast with a 3 dBi collinear on both
  bands [A], on its tile, lifted by the tile's hills like any relay site. A colonist at home reaches it through the colony's powered
  stations; a convoy through its own radio. Both go through the relays, holding places at them under a call of their own, so a faction
  call never takes over the convoy's own call home. The worse of the carer's own link and the chain decides the share, as at home.
- **Terms** [O, "Allies free, others goodwill"]: an ally opens a new call at most once a day, free; a neutral faction opens one for 3
  goodwill [O, kept as built, 27 Nov 2026], and refuses when that would take its goodwill below 0 [A], so the help can never turn it hostile; a hostile faction
  never helps. A call stays open while it is used and for an hour after [A], so a convoy's tends an hour apart are one call.
- **What the player sees**: a message when a call opens (who, which faction, and its price); the usual message that the doctor is
  talking the colonist through; the lift in the stat's explanation, naming the doctor and their faction; the game's own goodwill
  message for a neutral faction; and the carer's better opinion of the doctor.
- **A setting**: "Other factions' doctors and mechanics give advice by radio" (renamed in Radio 0.27.0), **on by default**. **Risk: low** [A]: what the player can lose is a
  neutral faction's goodwill, 3 at a time, never below 0, each time told; nothing is lost at once.
- **The four questions.** It lets a colony with no doctor of its own get a doctor's help, by building toward a friendly settlement; it
  stops nothing, but a neutral faction's goodwill pays for it; it changes play by giving relays, hilltops and good relations a medical
  reason, and a small colony a reason to build a radio early; what outside notices is the other faction (its goodwill, its own doctor,
  who can turn up later like any of its people) and the carer, who thinks better of the doctor.
- **Cost, as built**: nothing each tick. A search runs only when a colonist found no colonist to help, at most once an hour for a map
  or a convoy (kept 2500 ticks), over the settlements within 100 tiles [A] of factions that would help now, allies first: one relay
  chain search a station end until one reaches (from Radio 0.137.0 one search from every antenna at once, and
  [HF over the whole planet](../archive/radio-hf-planet.md)). A doctor is made at the next look of the colony (60 ticks), never during a stat read.
  **To measure with `scripts/perf.py`** when the owner says go.
- **Not built**: another faction's help with the trade talks; the colony advising other factions in return; calling out an aircraft
  when advice is not enough.

## Relays

**Leaned on by an aerial on a stack** ([hm-s12.4](../machines-and-chemistry/tall-things.md#the-aerial-as-built-hm-s124-1-jan-2027), built in Radio 0.634.0): a station's repeater works
through it as through a mast, from 30 to 90 m up. It needs nothing new of them.

**Leaned on by the warnings of raids on foot** ([RH3, RH4 and RH13](../archive/raid-warnings.md#as-built), built in Radio 0.546.0): a listening post, another home, a halted
caravan and a radar truck each get their word home through the repeaters, by the one search the listening post had (`TownEars.CarriesHome`). It needs nothing new of them.

**Leaned on by the submarine's signals** ([VL18](../boats-and-submarines/submarine-signals.md#part-four-the-other-side-and-the-boat-sb44-to-sb46), design only,
15 Dec 2026): a repeater in the air re-sends a VLF station's broadcast from a circling aircraft with a trailed wire, built on the flying
repeater. It needs one new thing of them: a VLF fitting with its own mode.

**Leaned on by mail and data from anywhere** ([RMD16 and RMD20](../mail-and-data/remote-mail-and-data.md#relays), design only, 14 Dec 2026): a pocket device's
way home may be a relay chain, weighed by one way-finder beside its other ways; where a device has no way, its page names the relay that
would give it one. It needs nothing new of them. The patient's chart sent ahead of radio advice is that record's X2.

**Leaned on by signal delay** ([LT1](signal-delay.md#relays), built in Radio 0.461.0): each hop of a chain adds its light time, and a relay
that sends data on through its modem a frame's time; a satellite and a speech repeater add light time only. A longer chain is a slower one
for aiming by hand (from LT3). It needs nothing new of them.

**Leaned on by the colony's paper on the evening air** ([GZ9 and GZ10](../mail-and-data/colony-gazette.md#the-evening-air-selling-and-towns-learning-the-owners-answers-and-the-design-4b-12-dec-2026),
Radio 0.407.0): the towns that hear an issue read on a broadcast evening, and the subscribers it reaches, are those a call reaches
(`RadioDiplomacy.InReach`), relays included, so a relay reaches more readers. It needs nothing new of them.

**Leaned on by autonomous aircraft, step 4** ([UA16 and UA23](../aircraft/autonomous-aircraft.md), Framework 0.567.0 and Radio 0.368.0): an escort is a
flying relay (EW7) whose hold follows a convoy or another aircraft, so a crewless convoy keeps its orders through it; a crewless aircraft's
way home goes through these relays, at most three, as a convoy's does. It needs nothing new of them.

**Leaned on by ordering goods from towns** ([MD17 as built](../mail-and-data/mail-and-data-connections.md#first-slice-as-built-radio-03410-8-dec-2026), Radio
0.341.0): an order is placed on a call to the town, so the town must be in reach as any call is, relays included. It needs nothing new of them.

**NPC follow-up (8 Dec 2026, record only):** [NPC radio uses and evidence](../signals-and-defence/npc-radios.md#npc-radio-uses-and-visible-consequences) proposes equipped NPC relay operators and vehicle gateways using this relay registry, equipment gates, capacity and weakest-hop checks; it adds no forwarding capability by itself.

**Leaned on by mail that answers back** ([its Relays section](../archive/radio-mail-answers.md#relays), designed 7 Dec 2026; the signal report built in Radio 0.305.0): replies, radar
reports and overheard mail travel through the holders and relays as mail does now, and a signal report by mail names the colony's relay
that carried the link best, where one did ([MA34 as built](../archive/radio-mail-answers.md#step-3-as-built-radar-and-weather-by-mail)). It needs nothing new of them.

**Leaned on by a call on guard for a crewless aircraft** ([RD35](../signals-and-defence/radar-and-air-defence.md#rd35-a-call-on-guard-before-a-site-fires-15-dec-2026), built in Radio 0.478.0):
whoever answers at home does so through the aircraft's way home, relays and all, while that way carries orders. The call itself, between the town and the
aircraft, goes straight, as guard calls do. It needs nothing new of them.

**Not carried by relays yet: a weakened town heard on the radio** ([Location Matters, LM5](../archive/location-matters-lessons.md#the-rows), built in Radio
0.253.0): the colony hears the town's own radio only from its stations directly, as overheard raiders are. A relay that carried it is a later step.

**Leaned on by a shared mast** ([sharing a relay mast](#sharing-a-relay-mast-more-radios-and-what-a-full-mast-costs-6-dec-2026), built in Radio 0.250.0): a second relay radio doubles a mast's channels on its node, through a combiner that costs both radios 3 dB of transmit power.

**Leaned on by a generator at a mast** ([a generator where it is carried](../archive/rtg-carried.md#as-built-the-mast-step-7-rc9-rc10), built in Signals and Society 0.488.0): a radioisotope generator left at a mast drives its relay radios' amplifiers to make up the combiner's 3 dB, and runs a weather station whose readings reach home through the relays here (`RelayNodes.BestChain`). It changes only the combiner loss a mast's node carries.

**Leaned on by a listening post at a mast** ([as built](../archive/rtg-carried.md#as-built-the-listening-post-rc11-rc17-to-rc24), RC17 to RC24, built in Signals and Society 0.545.0): a receiver at a mast, with a tall antenna or a long HF wire of its own, hears a hostile town's
net grow busy, and its word reaches home through the relays here (`RelayNodes.BestChain`), as the weather station's readings do. It needs nothing new of them.

**Leaned on by radar on the move** ([RMV7](../archive/radar-on-the-move.md#how-it-works), designed 6 Dec 2026, not built): a vehicle's radar
picture reaches home only over a data link, through the relays here (`RelayNodes.BestChain`), as a colony's radar data link does; it needs
nothing new of them.

**Leaned on by radio from orbit** ([radio from a home in orbit](../archive/radio-from-orbit.md#relays), designed 6 Dec 2026, slices 1 and 2 built): an orbital
home is a relay over its region, and mail held at it goes on through the relays and holders on the ground; with its circling setting
on, a chain through it stands only during its passes. It needs nothing new of them. OH10 lets a backbone dish link reach it while
it is in view, so it can join the backbone as one more node.

**Leaned on by a pass over us** ([MA32 as built](../archive/radio-mail-answers.md#step-3-as-built-radar-and-weather-by-mail), Radio 0.307.0): a town short of
satellite time asks the colony to put one over it, and a satellite that passes over it is the answer; it needs nothing new of them.

**Leaned on by the satellite planner** ([satellite planner](../archive/satellite-planner.md), designed 6 Dec 2026, not built): satellites are relays,
and the planner shows each one's cover through the day once the planet turns under its orbit; it needs nothing new of them.

**Leaned on by the research net** ([DL77](../archive/radio-data-links.md#the-research-net-as-built-radio-framework-01760-3-dec-2026), built in 0.176.0): a town these relays or a satellite bring into reach by voice
may be among those heard; it needs nothing new of them, and takes none of their room.

**Leaned on by joint research** ([slice J4](../archive/radio-data-links.md#slice-j4-as-built-radio-framework-01680-3-dec-2026), built in 0.168.0):
a colonist who stays in a town reads papers home through any relays here, as every caravan's call goes; it needs nothing new of them, but **a voice on every hop**.

**Leaned on by help by radio** ([help by radio](../archive/radio-help-and-favours.md#help-by-radio)): a town that asked for someone to come can be talked through it
once any relays here bring its faction into reach by voice; it needs nothing new of them.

**Leaned on by the clearer call menus** ([radio menus made clear](../archive/radio-menus-clear.md#repeaters-and-relays), designed 5 Dec 2026,
not built): a place out of reach is listed with the kit that would bring it in, a repeater, relay or antenna first; it reads the reasons
the faction call search already gives, and needs nothing new of them.

**Leaned on by what other factions send** ([dispatches by radio](../archive/faction-dispatches.md#the-rescue-from-your-side), built in Radio 0.204.0): a town these relays bring into reach can be asked for
supplies or for help with a breakdown; it needs nothing new of them.

**Leaned on by care by mail** ([care, friends and frenemies by mail](../archive/radio-care-mail.md#how-it-plays), designed 5 Dec 2026, not built): whether a counsellor's reply comes as a letter,
a voice or a video depends on the link, so a relay that brings a fast link to a far home is what brings it video; it needs nothing new of them.

**Leaned on by trading by radio** ([autonomous vehicles, step 11](../archive/autonomous-vehicles.md#step-11-trading-by-radio-designed-1-dec-2026)):
a colonist's station or caravan radio reaches a town's radio, or a truck's at its gate, through any relays here; it needs nothing new of them.
**And by driving a truck from a convoy** ([step 13](../archive/autonomous-vehicles.md#step-13-driving-from-a-convoy-the-slow-scan-console-3-dec-2026)): one call's room at each relay, and a clean signal on every hop.
**And by sending crewless trucks by hand** ([step 12](../archive/autonomous-vehicles.md#step-12-sending-crewless-trucks-by-hand-3-dec-2026)): the same relays to the truck, and the map's
repeaters from a colonist's hand-held to the station, so nobody walks; it needs nothing new of them.
**Leaned on by the fleet's position beacons** ([the fleet on the air](../archive/radio-fleet-ideas.md#1-position-beacons-as-aprs-does-o-picked-the-agents-first-recommendation), built in Radio 0.189.0):
relays carry them home as APRS digipeaters do, by the way home each convoy already keeps. They book no channel.
**Leaned on by radio mail** ([its slice 2](../archive/radio-mail.md#slice-2-as-built), built in Radio 0.188.0): a relay mast, relay post or ground station takes
a mailbox in its cabinet, holds mail and sends it on by microwave, data radio or satellite; data relays and their channels are used as they are.
**And by its slice 3** ([your own people](../archive/radio-mail.md#slice-3-as-built), Radio 0.189.0): a mast or post with data gear tells home once a day how it is, and speaks for a depot or an outpost beside it. A far doctor's written advice on
one patient stands beside advice by call, by the same rule.
**And by its slice 4** ([ask, and it comes](../archive/radio-mail.md#slice-4-as-built), Radio 0.191.0): a question to a town and its answer go by the same relays and mailboxes as any letter; it needs nothing new of them.
**And by its slice 5** ([the world writes](../archive/radio-mail.md#slice-5-as-built), Radio 0.196.0): what towns, people you have met and strangers write comes by the same, and so do your answers.
**And by its slice 6** ([eyes on the mail](../archive/radio-mail.md#slice-6-as-built), Radio 0.197.0): a hop by VHF, UHF, HF or satellite may be overheard by enemies, with a setting that is off at first; a hop by microwave never is, which is one more reason to build a chain of relays.
**Leaned on by the over-the-horizon radar** ([its slices 1 and 2](../archive/radio-over-the-horizon.md#slices-1-and-2-as-built), Radio 0.200.0): its two sites are built on the relay mast's own class, so they take dishes, masts for data and mailboxes, wear and are raided by the same setting, and send their picture home through the same relays.
**Leaned on by the field laptop** ([slice 1 as built](../mail-and-data/remote-mail-and-data.md#slice-1-as-built-10-dec-2026), Radio 0.364.0): a camp's laptop
desk sends its mail by data radio through the relays that carry data, as a station does, from its carrier's hand-held or manpack. It needs
nothing new of them; a camp far from home will often need one.

**Would be leaned on by a pocket terminal and a mobile phone** ([design only](../mail-and-data/remote-mail-and-data.md#a-laptop-a-pocket-terminal-and-a-mobile-phone-4-dec-2026)): text to one person by the relays that carry data, and phone masts beside them.
**Would be leaned on by a radio station** ([design only](radio-broadcast-station.md#callers-come-back-on-the-radios-you-already-have)): a relay repeats the programme onward, for a channel while it is on, and carries a caller home.
**And by a living region** ([built in 0.199.0](../world/living-region.md#a-each-town-its-own-mix)): with each town on bands of its own, a relay that changes bands is worth more; it needs nothing new of them.
**Would be leaned on by rescue from a breakdown** ([dispatches](../archive/faction-dispatches.md), FD9, 4 Dec 2026): the call for help goes out as any call does, relays included; it needs nothing new of them.
**Leaned on by HF across the planet** ([how a call finds its way](../archive/radio-hf-planet.md#how-a-call-finds-its-way)): a call tries relays
near home first, now from every antenna at once, then HF straight; it needs nothing new of them.
**Leaned on by every radio counts** ([how a call finds its way](../archive/radio-everywhere.md#how-a-call-finds-its-way)): a vehicle's repeater kit passes
on calls through every voice radio it carries, and a call to a far town books a satellite's channel when it is made.
**Leaned on by data over the radio** ([microwave links, as built in Radio 0.151.0](../archive/radio-data-links.md#slice-4-as-built-radio-framework-01510-3-dec-2026);
satellite mail, built in Radio 0.144.0, uses no relay: a satellite's own memory carries it):
masts, posts and home stations are what microwave dishes join. Up to twelve links in a row count as one hop of a call's three, and the
chain runs at its slowest link. Voice repeaters still pass no data on the air: a dish carries its own modem. What the player's own homes send each other
([slice 5](../archive/radio-data-links.md#slice-5-as-built-radio-framework-01530-3-dec-2026)) crosses those links, or a mail satellite's memory, and no voice relay.
**Leaned on by the shared radar picture** ([slice 7, part 1](../archive/radio-data-links.md#slice-7-part-1-as-built-radio-framework-01730-3-dec-2026), Radio 0.173.0): the one kind of data that voice relays
pass, as tones in a voice channel. The chain's slowest hop says how often the picture comes; it needs nothing new of them.
**Faint lines count on these hops too** ([as built](../archive/radio-data-links.md#faint-lines-everywhere-as-built-radio-framework-01780-4-dec-2026), Radio 0.178.0), while links run as clear as the signal is: a call to a relay
from 0 dB to spare, and a relay's own data hop from 6 dB as before. So a relay is for a better line as well as a further one.
**Leaned on by data through relays** ([slice 7, part 2](../archive/radio-data-links.md#slice-7-part-2-as-built-radio-framework-01740-3-dec-2026), Radio 0.174.0): masts and posts
take a data relay from a caravan, and then send data on; a home station does with the repeater and a data modem. Data has a search of its own, over the same relays and the same three hops, for the fastest way rather than
the clearest. It books no channel at a relay and waits while calls fill it, so nothing here is changed for a call.
**Leaned on by road cameras** ([slice 6, part 2](../archive/radio-data-links.md#slice-6-part-2-as-built-radio-framework-01800-4-dec-2026), Radio 0.180.0): a relay mast or post with a data relay and a microwave way home hears a convoy's
moving picture and sends it on. It needs two of the relay's channels, whatever calls leave of them (the convoy's own call not counted). Since Radio 0.181.0 ([more ways home](../archive/radio-data-links.md#calls-by-ground-stations-and-more-ways-home-as-built-radio-framework-01810-4-dec-2026)) it also
goes from relay to relay by radio, which takes two channels in and two out, and by satellite; and while somebody watches it holds its channels in the relays' own ledger, which orders to a vehicle and urgent calls may take back.

**Leaned on by far ground stations** ([slice 6, part 1](../archive/radio-data-links.md#slice-6-part-1-as-built-radio-framework-01790-4-dec-2026), Radio 0.179.0): a relay mast or post may hold a sky antenna and a
satellite radio. It needs a microwave way to a home, and for mail nothing of the relay's own radio or channels. Since Radio 0.181.0 calls between such a relay and a satellite go by that antenna and radio, and take a place at the relay as any relayed call does.

**Leaned on by the link beam and troposcatter** ([as built](../archive/radio-upgrades-review.md#slice-4-as-built-radio-01870), Radio 0.187.0): a mast's beam at home may be aimed at a relay, which hears it better and needs nothing new; a relay
post may run a troposcatter dish, and since Radio 0.552.0 a relay mast may too, on the generators left at it.

**Since 0.208.0 towns change** ([a living region](../world/living-region.md#slice-2-as-built-radio-02080-5-dec-2026)): a town's new set, its silence or a whisper from it is noticed only where a home's station hears the town. It needs nothing new of relays.

**Since 0.213.0 others fly and fight** ([the sky](../world/living-region.md#slice-4-the-sky-as-built-radio-02130)): which side of an exchange is heard afterwards depends on what a home hears, so a relay brings the second side of the story. A pilot is heard straight from the air. It needs nothing new of relays.

**Since 0.175.0 towns' mail and joint research go the same way** ([as built](../archive/radio-data-links.md#towns-by-data-radio-as-built-radio-framework-01750-3-dec-2026)).

A relay passes a call on, so two radios that cannot reach each other can still talk. The owner's own examples: Hiddensoul works his
base radio from bed with a hand-held, and the owner's Zastone set does the same (cross-band repeat).

```mermaid
flowchart LR
    A["Adviser's hand-held<br/>5 W, in bed"] -- "UHF, on the map<br/>walls, rock, roof" --> S["Home station<br/>and its mast"]
    S -- "VHF, between tiles<br/>horizon 26 km" --> R["Relay<br/>parked vehicle, mast site,<br/>station or outpost"]
    R -- "VHF, between tiles<br/>horizon 20 km" --> C["Carer's truck radio"]
```

*A call from a bed to a convoy over three hops. The weakest hop decides how good the call is.*

**Other records that lean on repeaters and relays** (cross-linked both ways, the radio's rule of 28 Nov 2026):

- [Radio between the ground and orbit, and satellites](../archive/radio-orbit-and-satellites.md) (Radio 0.100.0, 0.101.0): a home in orbit is a
  node like any other, reached straight up through free space; satellites (step 2) are moving repeaters in the same relay search,
  and crosslinks (step 3) let one satellite hand a call to the next. Every hop is still the link budget's to decide.
- [Talking to orbit: gear](../archive/radio-orbit-gear.md) (slice 1, in the game since Radio 0.163.0): satellites are the relays it is for. Its rule that antennas hear by height
  (SG1) decides each hop between the ground and a satellite, so a satellite relays well only for an antenna that looks up.
  Since slice 2 (0.169.0) a person on a map no station serves can be a way home by themselves, as a dual-band vehicle is for others (`StandingSets`), and is advised through it.
- [Life on the air](../archive/radio-life-on-the-air.md#repeaters-and-relays-where-each-row-leans-on-them): nets that stay one net through a
  repeater, the roll call, the evening call home, a call for help, a person as a relay, the regional net, and the owner's answer that a
  call nobody hears is solved by repeaters and relays, not a setting (RN2 to RN33).
- [Radio on the go](../archive/radio-on-the-go.md#1-one-route-for-every-call-the-owners-question) (Radio 0.135.0): a call made while
  working rides on the hand-held being served by a station, and a long call is carried on by that station or another in its room, so a
  repeater or relay that keeps a colonist in touch is what lets them talk, advise or call a faction without leaving their work.
- [Radio on the go: one gate](../archive/radio-on-the-go.md#round-two-one-gate-and-who-hears-radio-framework-01350-1-dec-2026) (Radio 0.135.0, code tidy
  round two): every call on the go, automatic or the player's, passes one gate, and who hears the colony's news is one rule; both need a
  hand-held in touch, so a repeater or relay that keeps it in touch decides them.
- [Radio on the go: the link fitting and calls through home](../archive/radio-on-the-go.md#round-three-the-link-fitting-and-calls-through-home-radio-framework-01410-3-dec-2026)
  (Radio 0.141.0): through a vehicle's cross-band radio alone, calls on the map go through (the vehicle is the relay), and a faction call or a
  broadcast goes out from the station at home its chain reaches, so a repeater or relay between the two is what lets a camp make them.
- [Radio watch, as built](../archive/radio-life-on-the-air.md#as-built-radio-framework-0730-28-nov-2026-slice-2-the-operator-decides) (Radio
  0.73.0): a colonist whose hand-held is in touch, directly or through a vehicle's cross-band, counts as listening for calls, so a
  repeater or relay that keeps a hand-held in touch keeps the colony from missing them.
- [A call for help and sightings](../archive/radio-life-on-the-air.md#slice-3-acting-on-what-is-heard-radio-framework-0760-28-nov-2026) (Radio
  0.76.0, RN16 and RN17): a colonist alone calls for help, or reports a threat, only while their hand-held is in touch, directly or
  through the cross-band last hop, so a repeater that reaches the edge of the map is what lets a lone miner be saved. The urgent kind
  takes a channel from chatter at the station; calls between tiles are not part of it yet.
- [The world answers, as built](../archive/radio-life-on-the-air.md#as-built-radio-framework-0800-29-nov-2026) (Radio 0.80.0, RN11, RN14, RN24):
  the gossip hour, a radio friend's call and condolences reach only factions the colony's stations reach, relays and repeaters included, so
  a relay towards the neighbours brings them into the evening. Word of mouth from visiting groups (RN44) needs no reach at all.
- [Word of mouth, the rest of group G](../archive/radio-life-on-the-air.md#word-of-mouth-the-rest-of-group-g-radio-framework-0810-29-nov-2026) (Radio
  0.81.0, RN45 to RN49): raid warnings in person, runners, pen friends, a caravan asked for in person and a visiting healer stand in for
  the radio only with a faction it cannot reach, by the same search as faction calls, relays and repeaters included. So **a relay that
  brings a radio town into reach hands it back to the radio**, quicker and surer; word of mouth stays for towns no kit can reach.
- [The network, slice 5](../archive/radio-life-on-the-air.md#slice-5-the-network-radio-framework-0820-and-0830-dthorga-framework-03870-29-nov-2026)
  (Radio 0.82.0 and 0.83.0, RN3, RN27, RN28): a caravan answers the roll call only through its chain home, relays and repeaters included,
  so **a worn-out or raided relay mast is how a caravan becomes "not heard from"**; the weather net hears neighbours by the faction calls'
  own search; on the road channel other travellers are a second source beside the convoy's own chain home.

- [Radar and air defence, as built](../signals-and-defence/radar-and-air-defence.md#slices-1-and-2-as-built-28-nov-2026) (Radio 0.74.0): the radar data
  link shares a radar's picture with another colony whose base stations its own reach by radio, relays and repeaters included, so a radar
  on a hill or at an outpost warns a colony elsewhere; the link holds a place at each relay it passes, as a call does.
- [Electronic warfare, slice 4](../signals-and-defence/electronic-warfare.md#slice-4-pods-the-prowlers-bands-and-world-links-28-nov-2026) (Radio 0.75.0, EW3):
  jamming now reaches calls between tiles at each end, from a jammer on that end's map or an aircraft jamming over its tile, so **a relay
  outside the jammed ground is the way round**: each hop is weighed on its own, and only the hops whose ends are jammed suffer. A relay
  inside it is jammed like any other end.
- [HF station upgrades: off-grid solar](../archive/radio-hf-upgrades.md#off-grid-solar-o) (designed 30 Nov 2026, not built): a station battery and a
  solar panel let a repeater station keep passing calls on through a blackout, so **a relay site needs no generator**. Digital, like
  Morse, is not carried by relays: they are voice repeaters.

**HF in vehicles leans on the cross-band last hop** ([HF in vehicles](../archive/radio-vehicle-hf.md#calls-passed-on-o), Radio 0.90.0): a
hand-held's call a vehicle's dual-band radio takes goes home by the vehicle's HF set when its VHF chain finds none. It needs nothing
new from the relays: HF goes straight to a home HF station and is never passed on by a repeater, a mast or a post, which are VHF and
UHF.

**A person as a relay is the last class on a map** ([life on the air, RN19](../archive/radio-life-on-the-air.md#relays-a-class-at-a-time), Radio
0.120.0; the owner's thought of 1 Dec 2026 that relays be "first-class", then "second-class, third-class"). A colonist's call home is
tried class by class: a station or its repeater, then a cross-band vehicle, and only when neither carries an urgent call, another
colonist who hears it and reaches home by kit. It needs nothing new from the relays between tiles: the relaying colonist's own way home
is one of the first two classes. **Between tiles, class breaks ties** (the owner's answer of 1 Dec 2026; Radio 0.125.0): a chain
through fixed kit alone is used over one through a vehicle or convoy when it is within 3 dB [A] of the best
([the classes](../archive/radio-life-on-the-air.md#relays-a-class-at-a-time)).

### The rules

1. **A relay is a hop, never a second system.** Every hop goes through the one link budget: on a map with its walls, between tiles
   with its horizon.
2. **A chain is as good as its worst hop**: the lowest two-way margin. The sheet names the hop that decides.
3. **At most three hops, two relays [A]**, a figure in the rules Def (`maxRelayHops`).
4. **The fewest hops that give the best link [A]**: a direct link is used when it is as good as the relayed one.
5. **Channels are capacity.** A relayed call takes channels at each relay through the ledger; two at a relay between tiles, one in and
   one out [A]. The first build leaves capacity at relays out, and its changelog says so.
6. **Derived, never saved.** A chain is worked out when asked and kept until something changes.

### Two kinds, by physics [O]

| Kind | What it is | What it needs |
| --- | --- | --- |
| **Cross-band, the last hop** | A hand-held works through a dual-band station or vehicle radio near it: in on UHF, out on VHF at once | Nothing extra: any dual-band radio does it. The far end hears VHF |
| **A relay between tiles** | A true repeater: it hears and sends on the same band at once | A repeater kit (a duplexer), and two channels. As built in Radio 0.22.0 [A]: the repeater kit, a fitting for any land vehicle, 15 steel and 2 components, after remote-controlled vehicles; channels are not counted yet |

The vehicle control fitting is VHF only today, so a vehicle needs a dual-band voice radio before a hand-held can work through it [A].

### What can be a relay between tiles [O]

The owner chose all four offered.

| Site | State |
| --- | --- |
| A halted convoy, or a radio-fitted vehicle left at a depot, with the repeater kit | Built in Radio 0.22.0 |
| A relay mast a stopped convoy builds on a tile and leaves: 25 W on 10 m, 60 steel and 4 components [A] | Built in Radio 0.22.0 |
| A colony's own base station, between two convoys or to a second colony | Built in Radio 0.24.0, with the station's repeater upgrade |
| A world outpost with a relay mast, a tie-in with Vanilla Outposts Expanded | Built in Radio 0.24.0 as the radio relay post, an outpost of Vanilla Expanded Framework's |

### High ground [O]

A relay's tile adds a set height to its aerial by its hilliness, the owner's choice. The figures are the agent's, as the mock-up used
them [A]: flat 0 m, small hills 30 m, large hills 100 m, mountainous 300 m. Height over the land around is what matters, which is why
hilliness was offered rather than elevation above the sea. This answers outstanding row WE6 in part.

### Fading between tiles [O]

The owner chose plane-earth fading over the agent's lean of keeping the link in or out. Between tiles the path loss becomes the greater
of free space and plane earth:

- Free space: 20 log₁₀ d(km) + 20 log₁₀ f(MHz) + 32.45 dB.
- Plane earth: 40 log₁₀ d(m) − 20 log₁₀ (h₁ × h₂) dB, heights in metres, site height included.
- Still nothing past the horizon.
- Since Radio 0.41.0 high ground between the two tiles costs signal too ([radio cover on the world map](../archive/radio-world-coverage.md)):
  the option card 8 left for later.

Plane earth is the standard two-ray model of a direct ray and one ground reflection past its break point; it is a simplification, as
real ground, hills and trees add more. The figure needs a named source in [radio-reference-checks.md](radio-reference-checks.md) before
a Def or a description quotes it.

### The four questions

- **What it lets the player do:** reach a convoy two horizons away; reach home from bed; plant a mast on a hill and cover a region.
- **What it stops:** a relay between tiles needs its kit, its power and its channels; a chain is no better than its weakest hop; three
  hops at most.
- **How it changes play:** where a vehicle is parked, and which tile gets the mast, become decisions; a Datum halted on a hill is worth
  more than one in a valley.
- **What outside notices:** a relay site is a thing on the world map that can be raided or lost; with direction finding and intercepts
  later, a relay is also a signal others can find. The second is an idea only.

### Cost

Asked, never ticking: a chain is searched when a reach is asked (a convoy's line, an advice call, an airdrop's targets), over a handful
of nodes and at most three hops, each hop one link budget a band. The builder states and measures the figure in its changelog.

### What is built, and what is not

| Piece | State | Where |
| --- | --- | --- |
| The chain search (`RelayRule`, game-free, tested), the node registry (`RelayNodes`, `IRelaySource`), `maxRelayHops` = 3 | Built | Radio Framework 0.22.0 |
| The gate: a radio's `relays` field, off by default; a node relays when its source declares a repeater or its radio's field is on (`RelayNodes.CanRelay`) | Built | Radio Framework 0.22.0 |
| Vehicles and the mast site as relay nodes; the repeater kit (`PhobosFitting_RepeaterKit`) in a repeater bay on every land vehicle | Built | Radio 0.22.0, Framework 0.328.0 |
| Plane earth (`Propagation.PlaneEarthPathLossDb`) and site height by hilliness (`Propagation.SiteHeightMetres`), both in `EvaluateWorld` | Built | Radio Framework 0.22.0 |
| Home stations (the repeater upgrade), the radio relay post, channels at relays (`RelayLedger`, game-free, tested) | Built | Radio Framework 0.24.0 |
| Cross-band last hop: the dual-band radio fitting, a hand-held through it on a map no station serves (`CrossBand`) | Built | Radio Framework 0.25.0 |
| Radio advice: tending, surgery, vehicle repairs, trade talks, the numbered medical chest | Built | Radio Framework 0.23.0, Framework 0.330.0 |

Built by another session (road-work-three) to this record's shape; what the version delivered is in the Radio Framework's changelog.

### As built (Radio 0.24.0, 27 Nov 2026)

The owner, 27 Nov 2026: "1, 2, 3, and 4" (of road-work-four's suggestions: home stations and outposts as relays, channels at relays), and
by card: **a station becomes a relay through an upgrade** ("Station upgrade") and **an outpost through our own relay post** ("Our own
relay post"). Built by road-work-four. Every figure is the agent's.

| Option offered (27 Nov 2026) | Chosen |
| --- | --- |
| A station relays through: a repeater upgrade (the agent's lean); every powered station; a separate building | **The upgrade** |
| An outpost relays as: our own relay post (lean); any outpost given a repeater kit; none, as a mast can stand on an outpost's tile | **Our own relay post** |

- **Channels at relays** (rule 5): `RelayLedger` (game-free, 10 tests) counts a relay's channels by kind as a station's ledger does,
  one use taking twice its channels (one in, one out) and its radios taking turns. A repeater has the rules' `repeaterChannels` (2 [A]):
  five convoys talking (voice, keyed a fifth of the time) or two vehicles driven by radio (control, keyed half the time); a picture
  needs more than a repeater has. Vehicle control pre-empts talk, as at a station. **A call holds a lease** at each relay on its chain,
  renewed each time its convoy is asked about and lapsing after `relayLeaseTicks` (a game hour [A]) when it is not; nothing is saved.
  `RelayNodes.BestChain` leaves out a relay with no room for the caller and holds the places of the chain it finds; the convoy's line
  names a full relay that would have carried it. A call's kind is its radio's (`CompRadio.Kind`).
- **Home stations**: the base station's **repeater** upgrade (`PhobosRadio_UpgradeRepeater`, 25 steel and 3 components, Construction 5,
  after remote-controlled vehicles [A]) sets the figure `repeater` (`RadioUpgrades.Repeater`); each powered station with it on a home map
  is a relay (`HomeStationRelaySource`). It helps only a call aimed at one colony: a call that reaches any colony is home already, and a
  target is never passed through. Radio advice is such a call, aimed at one colony since Radio 0.24.1 (below, under radio advice's limits).
- **The radio relay post** (`PhobosRadio_RelayPost`, `Outpost_PhobosRelayPost`): an outpost of Vanilla Expanded Framework's own outposts
  code, which the Radio Framework depends on already, so its "create outpost" window offers it with no code of ours. 120 steel and 8
  components, one colonist to keep it [A]; it produces nothing; a 50 W VHF relay radio on a 20 m mast with four channels [A], made from
  its Def and never saved. Unmanned, it relays nothing. Its world icon borrows the mast antenna's picture.
- **Cost**: a search asks the ledger once a relay (a few short lists); the station source walks each home map's stations, as the
  convoy's home ends already do; the post source walks the world objects, as the mast source does. Nothing runs on its own. Not measured.

### As built (Radio 0.25.0, 27 Nov 2026): the cross-band last hop

The owner, 27 Nov 2026: "1, 2, and 4" of road-work-five's suggestions, the first being the cross-band hop, and by card **a new dual-band
radio fitting** (against making the control radio dual-band, or the repeater kit). Built by road-work-five.

| Option offered (27 Nov 2026) | Chosen |
| --- | --- |
| How a vehicle gets a radio a hand-held talks through: a new dual-band fitting (the agent's lean); the control radio made dual-band; part of the repeater kit | **A new dual-band fitting** |

- **The fitting** (`PhobosFitting_DualBandRadio`, `CrossBand.xml` in the Radio Framework's vehicle folder): a 25 W voice radio on VHF and
  UHF on a 3 m whip [A], 12 steel and 2 components, 2 A, after local radio [A], in a **voice radio bay** every land vehicle has
  (D'thorga Framework's `Loadouts_Default.xml`). Its radio is a stateless set (`PhobosRadio_DualBandUnit`) the link budget reads.
- **The hop** (`CrossBand.For`): a colonist with a worn hand-held, on a map where no station serves them, reaches a dual-band vehicle of
  the player's on that map by the map's own link budget (walls and all; a marginal link counts); the vehicle's end between tiles is a
  relay node on the map's tile, and its chain home is the convoy's (`ConvoyReachSource.ChainHome`). The link home is the worse of the
  two. Advice by radio uses it: a map with no station is looked at when such a vehicle is there (`IRemoteReachSource.Serves`), a carer no
  station serves is helped through it (`RemoteReach.Of`), and a live call holds while it lasts.
- **For radio-elmer's faction doctors**: `ConvoyRemoteReach.WorldEndOf(pawn)` gives a convoy's end or the gateway vehicle's.
- **Cost**: asked per pawn only by advice, each answer kept 250 ticks: one map link budget per dual-band vehicle on the map, and one
  world chain search per gateway vehicle, also kept 250 ticks. Not measured.
- **Limits**: only advice uses it yet (the in-touch mood thought and the map's own net still need a station); the gateway takes no
  channel of its own.

### As built (Radio 0.34.0, 27 Nov 2026): in touch through a vehicle

The owner, 27 Nov 2026: "1, 2, 3, and 4", the second being to make the dual-band radio matter beyond advice.

- **The "in touch with home" mood** for a colonist no station serves reads the cross-band answer the vehicle tie-in keeps
  (`AwayReach.KeptMarginDb`, a delegate the tie-in registers): the worse of the hand-held's hop to the vehicle and the vehicle's chain home,
  classed as any link is. **It never computes**, as the radio's rules ask: `MapComponent_PhobosCrossBand` keeps the answers fresh every 250
  ticks, only on a map of the player's that is not a home and has a dual-band vehicle on it.
- **The vehicle's pane** says whom its dual-band radio passes calls home for, from the same kept answers (`CompPhobosCrossBand`).
- **Cost**: on such a map, every 250 ticks, one map link budget per colonist with a hand-held for each dual-band vehicle, and each
  vehicle's world chain kept 250 ticks; nothing elsewhere. Not measured.

### As built (Radio 0.37.0, 27 Nov 2026): reach on the world map, and masts that are lost

The owner, 27 Nov 2026: "1, 2, 3, and 4, but have 3 gated behind a setting", and by card for the losses, **raids and wear** [O], the
setting **off by default** [O] (losing a whole mast at once is a high risk under the shared rules).

| Option offered (27 Nov 2026) | Chosen |
| --- | --- |
| What loses a relay mast: raids and wear (the agent's lean); raids only; wear only | **Raids and wear** |
| Its setting: starts off, as high risk (lean); starts on | **Starts off** |

- **Reach on the world map** (`ReachDrawing`, `WorldComponent_PhobosReachDrawing`, the vehicles tie-in): with a convoy of the player's, a relay
  mast or a relay post selected, a ring at the radio horizon between its aerial (its site's height added) and a home station's 10 m mast on
  level ground [A]; for a convoy, its chain home hop by hop, the weakest hop in amber. The chain is the one the convoy's reach check last
  found, with each hop's margin worked out there (three link budgets at most, once a tenth of an hour): **drawing never searches and never
  takes a channel**. Cost: only while the world map shows such a thing selected, a ring and up to three arcs a frame.
- **Masts that are lost** (`RelayMastRule`, game-free, tested; `WorldObject_PhobosRelayMast`), with **Relay masts and radar sites wear and can be raided**
  on (named for relay masts alone until 0.200.0): a mast wears over 60 days [A] and passes nothing on below a tenth [A]; a convoy on its tile services it with one component [A]. A
  hostile settlement within 12 tiles [A] may knock it down, with a letter; **when is the storyteller's since 0.615.0**, the nearer the likelier
  ([as built](../world/storyteller-timers.md#as-built-the-raid-on-a-mast-st-s2-radio-06150)). Relay posts are left to the outposts mod's own raids. Cost: a modulo a tick
  per mast; when a storyteller asks, a walk over the masts and the world's settlements.

## The cards as put

Each card as the owner saw it on 26 Nov 2026, the chosen option first and marked.

| # | Card | Chosen | Not chosen |
| --- | --- | --- | --- |
| 1 | Which jobs the first version covers (several may be chosen) | **All four: tending (the agent's lean), surgery, vehicle field repairs, trade talks** | None left out |
| 2 | How much of the skill gap advice closes | **Half, a quarter when marginal** (the agent's lean) | Two thirds, a third when marginal: nearly as good as sending the doctor. A third, a sixth when marginal: a help, never a substitute |
| 3 | Where the adviser must be | **Any radio in reach** (the agent's lean) | Desk only: simpler, but a doctor in bed cannot help. Either, with a hand-held closing one step less than the desk |
| 4 | What follows the design record | **Record, then wait** (the agent's lean) | Record, then build the first version. Record and park it at Phase 4 |
| 5 | What a radio needs before it can relay | **Two kinds, by physics** (the agent's lean) | Everything relays with no kit. A kit for both kinds, even a hand-held through its own station |
| 6 | Which things can relay between tiles (several may be chosen) | **All four: halted or parked vehicle, relay mast site, home station, world outpost** | None left out |
| 7 | Whether high ground lifts a relay's aerial | **By hilliness** (the agent's lean) | By the difference in elevation between the two tiles: a high plateau would count as a peak. Not yet: every site flat |
| 8 | Whether distance makes a link between tiles fade | **Plane-earth fading** | Keep as built, in or out (the agent's lean). Keep in or out now, and later let high ground between two tiles block the path |
| 9 | Buy the three pictures (chest, repeater kit icon, relay mast), two tries each | **Buy all three, cap US$0.90** (the agent's lean; spent about US$0.32) | The chest only, cap US$0.30. Not now |
| 10 | How risky surgery talked through is | **Moderate, on by default** (the agent's lean) | High, off by default. Low, no switch |
| 11 | How much faster a carer learns while talked through (27 Nov) | **Half again** (the agent's lean) | Double. A quarter more |
| 12 | What the adviser gains from teaching (27 Nov) | **A little Social** (the agent's lean) | Nothing. Their own skill too |
| 13 | How a colonist reaches another faction's doctor (27 Nov) | **By real radio reach** (the agent's lean) | Any settlement, via a comms console. Radio reach, or a console at home |
| 14 | What a call costs, and which factions help (27 Nov) | **Allies free, others goodwill** (the agent's lean) | Goodwill from everyone. Silver. Allies only, free |

## Sources

- Royal Flying Doctor Service: [Medical Chests](https://flyingdoctor.org.au/what-we-do/Medical-Chests) and its Queensland
  [Medical Chest Service](https://www.flyingdoctor.org.au/qld/what-we-do/medical-chest/) pages, for the chests and prescribing by item
  number. Read as search summaries on 26 Nov 2026, not the full pages.
- *Rural and Remote Health*, [Rural health history](https://mail.rrh.org.au/journal/article/937) (2008), for Sister Lucy Garlick's
  1951 chart at Wyndham. Read as a search summary; whether the first chart numbered the body's areas is **unverified**.
- The radio horizon and free-space loss are the radio design's own, checked in [radio-reference-checks.md](radio-reference-checks.md).
  The plane-earth formula is quoted here from general radio engineering and is **not yet checked against a named source**.
- The advice figures, the relay rules and the site heights are our own authored design, not the Flying Doctor's practice. No
  endorsement is implied.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (27 Nov 2026):** partly built. Relays between world tiles are built in Radio Framework 0.22.0 (halted convoys and depot
vehicles with the repeater kit, the relay mast, site height by hilliness, plane-earth fading).
Radio advice is built in Radio Framework 0.23.0 with D'thorga Framework 0.330.0 ([as built](#as-built-radio-0230-26-nov-2026)): rows 620 to 624. Home stations and outposts as relays, and channels at relays, are built in Radio Framework 0.24.0
([as built](#as-built-radio-0240-27-nov-2026)). The hand-held's cross-band hop through a vehicle
is built in Radio Framework 0.25.0 ([as built](#as-built-radio-0250-27-nov-2026-the-cross-band-last-hop)).
The Elmer and other factions' doctors are built in Radio Framework 0.26.0 with D'thorga Framework 0.336.0, their mechanics in 0.27.0
([as built](#the-elmer-and-other-factions-doctors)): rows 650 to 653 and 656.

## Sharing a relay mast: more radios, and what a full mast costs (6 Dec 2026)

**Status (6 Dec 2026):** the second relay radio, its combiner, the dearer service and a modem for each radio are built (Radio
0.250.0). Not built: Strengthen the mast (waits for its picture), fitting time, a UHF second radio. The
owner chose **Sharing parts when needed** and **Build it now** on the Decisions page, 6 Dec 2026.

Labels: **[O]** the owner's idea or choice, **[A]** the agent's proposal or default, for the owner to revise.

### Read this first

- **What a mast can hold today stays as it is.** One mast already takes a data relay, a mailbox, a ground station and up to four
  microwave dishes, all at once. They never competed for a band; the caravan button that vanished once a part was fitted made it
  look as if they did (fixed in Radio 0.248.1; [hidden buttons sweep](../archive/hidden-buttons-sweep-2026-12-06.md)).
- **What is new here**: a **second relay radio** on one mast, for more channels; and **whether a busier mast should cost more** to fit
  out and to keep, because sharing one site really is harder than fitting one radio.
- **The agent's lean, in one line**: each fitting keeps its own price, and the **parts that sharing needs** (a combiner, a stronger
  mast) are added **only when a mast's set-up needs them**, named and priced before the caravan pays. No hidden multiplier.
- **Performance**: nothing here ticks. Every figure is read when a mast changes or a call asks for a route, as relays are now.

### The idea [O]

The owner, 6 Dec 2026, on the four caravan fittings at a mast: **"In real life, you would be able to fit multiple of these, right?
Because they're on totally separate bands to each other? Or is it because the idea behind these that the bands used to communicate
back home are being consumed?"** Then: **"whether there should be increased building costs or not depending on the given
configuration at any one time [...] because of certain complexities."**

### What a mast holds today

| Fitting | What it is | Band | Its price now | Where it is set |
| --- | --- | --- | --- | --- |
| The mast | A 10 m mast with a VHF relay radio, 2 channels | VHF | 60 steel, 4 components | `ConvoyReachSource.MastSteel`, `MastComponents`; `repeaterChannels` |
| Data relay | **The same radio with a data modem**: the speech radio is swapped for it | VHF, the same channels | 15 steel, 2 components (a station's data modem) | `PhobosRadio_UpgradeDataModem` |
| Mailbox | Storage that holds mail and sends it on later | None of its own | 25 steel, 3 components | `mailboxCosts` |
| Ground station | A sky antenna, packed and brought, and a satellite radio | A satellite band | 20 steel, 3 components, 1 advanced component (the wide data modem), and the antenna | `GroundStations.Kit` |
| Microwave dishes | Point-to-point links | GHz | Each dish brought packed | `backboneDishesPerMast` = 4 |

So **the answer to the owner's question is the first one**: these are on separate bands, or on none, and real sites carry them
together. The only two that share a band are the speech relay and the data relay, and they are one radio, not two.

### What real shared sites do (sources)

A busy hilltop runs many radios, and the cost of sharing is real and well documented:

- **Two transmitters into one antenna need a combiner**, a set of tuned cavities. On VHF the channels must sit at least **150 to
  200 kHz** apart, and the combiner costs about **3 to 3.5 dB** between transmitter and antenna at most (Sinclair's
  [TJ2 combiner sheet](https://www.scribd.com/document/426159298/Tj2214-2-Dm-Vhf-Sinclair): 0.15 MHz least separation, 3.5 dB most
  loss; Sinclair's [TJA2 series](https://cdn.shopify.com/s/files/1/0531/8970/5898/files/TJA2-Series-DS.pdf): 2.9 to 3.5 dB typical by
  region; Bird's [cavity manual](https://manualmachine.com/birdtechnologies/4235a02280x/1377801-user-manual): about 0.9 dB a cavity,
  0.5 dB an isolator, 200 kHz least separation). Closer channels need sharper cavities, which lose more
  ([US patent 5,440,281](https://image-ppubs.uspto.gov/dirsearch-public/print/downloadPdf/5440281)).
- **A repeater's own transmitter deafens its receiver** without a duplexer (desense), and two transmitters mix into signals nobody
  chose (intermodulation). Repeater Builder's [introduction to duplexers](https://www.repeater-builder.com/antenna/intro-to-duplexers/intro-to-duplexers.html)
  and its [notes on combining](https://repeater-builder.com/antenna/ant-sys-comb.html) describe both, and that combined sites usually
  give the receivers an antenna of their own; [desensitization](https://en.wikipedia.org/wiki/Desensitization_(telecommunications))
  in general.
- **More antennas and dishes load the mast** in wind and ice; real towers are designed to a structural standard for the load they
  carry (in the United States, TIA-222). [Unverified here: no figure from it is used below.]

**Our inference, not the sources'**: a second relay radio on a mast is ordinary practice; it adds channels, not reach, and its price
is the combiner's loss on both radios, or a second antenna and the room for it.

### A second relay radio [A]

| | A second radio, same band | A second radio, another band (UHF) |
| --- | --- | --- |
| What it gives | **2 more channels** at the mast (the ledger's `Channels` on its node) | UHF users reached through the mast; VHF users not helped |
| What it costs in signal | **3 dB off both radios' transmit** through a combiner [A, from the 3 to 3.5 dB above] | Nothing: its own antenna |
| What it costs in kit | A relay radio, and a **combiner** (below) | A relay radio and a UHF antenna |
| Real-life twin | Two repeaters on one hill | A cross-band repeater site |

- **The game already has the parts**: a relay is a `RelayNode` with a `Channels` count, and every call books channels through the
  ledger (the relays' rule 5, [Relays](#the-rules)). A second radio raises the mast's count; the combiner's loss
  is one figure in the link budget for that mast's hops.
- **When it earns its place [A]**: once convoys are refused at a mast because its channels are full. Before that, it is detail nobody
  feels. The agent's lean is to **record it and build it when play shows a full mast** (decision `relay-second-radio`).

### Should a busier mast cost more?

**Yes, but for named reasons the player can see, never as a hidden markup.** Three ways to do it:

| | A. Flat (as now) | B. Sharing parts when needed **[A, the lean]** | C. Each fitting dearer than the last |
| --- | --- | --- | --- |
| How | Each fitting its own price, whatever else is there | Each fitting its own price, **plus** the part the set-up needs: a combiner for a second transmitter on one band, a stronger mast past its load, more parts at each service | +25% (say) for every fitting already on the mast |
| Honest to physics | Partly: sharing is free | **Yes**: the price follows the real reason | No: a mailbox does not make a dish harder to fit |
| What the player learns | Nothing about sites | **Why a full mast is dear**, from the button's own words | Only that it gets dearer |
| Work to build | None | Small: two parts, one load count, one service figure | Smallest |

#### What B would add [A, all figures authored]

1. **A combiner**, fitted once a mast carries a **second transmitter on a band it already uses**: about 10 steel, 2 components [A];
   **3 dB off transmit for every radio through it** (from the datasheets above, rounded). The button for the second radio says so
   before paying. A radio on a band of its own needs none.
2. **Mast load**: the mast as built carries **two antennas and four dishes** [A]; each sky antenna, extra radio antenna or dish counts.
   Past that, **"Strengthen the mast"**: about 40 steel [A], which raises it to four antennas and six dishes. Today's four-dish limit
   becomes this load rule, so no mast standing now changes.
3. **Service**: where relay masts wear (the setting for mast wear, off by default), a service takes **one component more for every
   two fittings** [A], since there is more to see to.
4. **Fitting time [A, optional]**: tuning a combiner's cavities takes hours with a skilled hand; the caravan halts for it, as power
   line work does. Only if the owner wants it (the rest stands without it).

- **Nothing standing changes**: masts already fitted keep what they have, and pay only for what is added after.
- **An upgrade and the picture agree** (the shared rule, `designs.md`): a combiner sits in the cabinet and needs no picture; a second
  antenna, a strengthened mast and each dish **show on the mast's world icon**, so that part waits for its pictures.

### The four questions

| Question | Answer |
| --- | --- |
| What it lets | More callers through one mast at once; a mast that serves VHF and UHF users; a full, busy site as a goal |
| What it stops | Piling everything onto one mast for nothing: a second radio costs signal, and a crowded mast costs steel |
| What it changes | A mast's price follows what is on it; the four-dish limit becomes a load you can raise |
| What outside notices | Convoys find channels free where they were refused; mail and pictures through the mast go when they waited; a strengthened mast looks it |

### Cost to the game

- **Touches**: one mast's fittings, its node's channel count and one loss figure in that mast's hops.
- **How often**: when a caravan fits or removes something, and when a route is worked out (already cached until something changes).
- **What makes it run again**: a fitting added or removed, as now. **No tick, no per-frame work.**

### The owner's answers (6 Dec 2026)

- **`relay-mast-costs`: Sharing parts when needed** (B) [O].
- **`relay-second-radio`: Build it now** [O], against the agent's lean to wait for a full mast in play.

### How it was built (Radio 0.250.0)

- **A second relay radio, same band only** [A]: Fit a second relay radio at a mast, priced as the radio (10 steel, 3 components) plus
  the combiner (10 steel, 2 components) plus a data modem where the mast sends data on, all named on the button. The mast's node
  books twice the rules' `repeaterChannels`, and its transmit power is cut by `combinerLossDb` (3 dB); what it hears is unchanged.
- **Service**: one component more for every `serviceFittingsPerComponent` (2) fittings, where masts wear. Radar sites keep their own.
- **A data relay on a two-radio mast** takes a modem for each radio, fitted before or after the second radio.
- **Not built**: Strengthen the mast and the load rule (the mast's world icon is one picture; a visible upgrade waits for its picture,
  the shared rule); fitting time (optional, not chosen); a UHF second radio. The button reuses the relay mast's own icon [A].

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X36: phone base stations share a mast through the combiner.
