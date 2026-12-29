# Loss, escape and raising her: Part K of the strategic submarine (18 Dec 2026)

**Status (30 Dec 2026):** partly built. **Built:** how she is lost, the forced close, her wreck and the muster (LS1 to LS9). **Not
built:** air, cold and escape (LS10 to LS16), rescue (LS17 to LS21), raising her (LS22 to LS29, with SO30), and rivals and other
factions' boats (LS30 to LS34). **Waits on:** pictures for the rescue chambers and the suit; each later slice follows the one
before it.

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in our own `src/`
today or in a built record, **[S]** a source says so ([sources](#sources)), **[I]** the agent's inference, or a fact widely told that no
source opened here confirms. Arithmetic from labelled figures is called arithmetic.

## Read this first

- **The owner's word stands over all of it** [O, 10 Nov 2026]: extreme decisions have their full price. She can be lost, with her crew.
  The only softening here is what real boats had: chambers, suits, rescuers, and the hours a dry compartment buys.
- **No dice anywhere.** Who lives is who was in a dry compartment, by her ledger and her watch bill; how long they live is the air and
  the absorbent they have, by count; whether a lift holds is the strength of the hull parts it hangs from (the shared rule,
  `external/phobos-modkit/rules/designs.md`).
- **The game's sea is never deeper than 500 m** [C: Part F, `SeaFloor.AtTile`]; her test depth is 400 m [S, the Typhoon's; SF2], and
  on about a tenth of the owner's sea the floor lies deeper than that [C: SF22, 10.4% of sea tiles between 420 and 500 m]. **So most
  losses end on the bottom, whole or broken, and a wreck is almost always within reach of somebody**: the game's sea has no abyss like
  the one Thresher, Scorpion and K-129 went into (2,560 m, 4,900 m [S]). That makes Part K mostly about escape and salvage, not about
  vanishing.
- **A boat that goes past her collapse depth has no survivors** [S: Thresher and Scorpion imploded; nobody lived]. A boat that settles
  on a floor above it may: on Kursk, men lived on for hours in the dry ninth compartment, though nobody reached them in time [S].
- **Her ledger already says what was aboard and where** [C: rooms that close, its ledger service]. Losing her does not invent
  a wreck's contents: **the ledger becomes the wreck's ledger**, compartment by compartment, wet or dry.
- **Removing a pocket map reports the player's people on it as lost** [C: rooms that close, "Read this first"]. A loss while her rooms
  are open must close them first, with a close that cannot refuse (LS6), or her crew vanish as a bug instead of dying as a story.
- **A sinking of our own is not built yet** [C: working boats, Part four, waits for slice 2b], but the living sea's coasters already
  founder, call a Mayday and are fetched or lost with all hands [C: `SeaDistress`, `GameComponent_PhobosSeaRescues`]. Her surface
  losses join that chain; her losses below need a chain of their own (this record).
- **The Seabed Crawler stays out of view** [O, 20 Nov 2026]. The hub named it as a rescuer; this record does not lean on it (card
  `ls-rescuer`).

## The four questions

| | |
| --- | --- |
| **What it lets the player do** | Lose her for real; save part of her crew by chambers, suits or a rescue; find her wreck, make it safe and lift her in stages to the dry dock; lift another faction's wreck for what it held |
| **What it stops them doing** | Treating her as unsinkable; sailing her over deep water with a damaged hull and expecting to be found alive; closing her rooms to dodge a loss; raising her whole from anything but a calm sea and a good hull |
| **How it changes the way they play** | What goes into her lockers before a patrol (suits, candles, canisters); where she patrols (shallow enough to be reached, deep enough to hide); who sits in which compartment; a rescue ship and crane kept ready at home; a lost boat as next year's great work |
| **Who else notices** | The colony, for good (graves, a memorial, the crew's families by the mail of Part E); every listener at sea, by the noise of her breaking (a loud moment, SF16); other factions who heard her go, who may want what she carried; the dry dock; the living sea's coasters, who answer a Mayday; the Diplomacy page, when another faction's survivors are fetched |

## Real cases, briefly

| Case | What happened [S unless marked] | What it teaches us |
| --- | --- | --- |
| **USS Thresher**, 10 Apr 1963 | Lost on deep trials off New England with all 129 aboard. The inquiry's probable cause: flooding from a failed seawater pipe joint; she went below her collapse depth and imploded. Her wreck lies at about 8,400 ft (2,560 m [arithmetic]) | A small leak at depth becomes a loss when she cannot blow up in time; past collapse depth, nobody lives (LS2, LS3) |
| **USS Scorpion**, 22 May 1968 | Lost with all 99 in the Atlantic. The Court of Inquiry could not name the cause; it estimated her hull collapsed at about 1,530 ft (470 m) as she sank. Found in 1968 as a field of wreckage | Sometimes nobody knows why. The record keeps a cause for every loss, from what the game held (LS4) |
| **K-129**, 1968, and **Project Azorian**, 1974 | A Soviet missile boat lost in the Pacific. The CIA's Glomar Explorer lifted part of her from about 4,900 m on 8 Aug 1974 with a capture vehicle; the hull broke during the lift and most of the section fell back. Accounts differ on how much came up (the forward 38 ft, by one account; most of her, by a minority view) | Raising a wreck can fail in part, and what breaks away is what was weakest (LS25); a rival may lift a wreck in secret (LS30) |
| **K-278 Komsomolets**, 7 Apr 1989 | A fire in her after compartments; she surfaced and stayed afloat about five hours, then sank in about 1,700 m. 42 died, most in the cold water after she went; five reached the surface in her escape capsule, and one of them lived, the capsule sinking again in a rough sea | The hours afloat after a casualty are where the player's choices live (LS5); an escape chamber that surfaces into a gale is not a rescue (LS14) |
| **Kursk**, 12 Aug 2000 | Sank after explosions in her bow in the Barents Sea, in about 108 m (354 ft), with all 118 aboard. Survivors gathered in the ninth compartment, at the escape trunk [S; I for how long they lived: hours, by the widely reported note]. Russian rescue submersibles could not mate with the hatch; the British LR5 was flown in, and on 21 Aug Norwegian and British divers opened the outer hatch: the trunk and compartment were flooded and nobody was alive | Rescue is a race against the air and the cold, and nine days is too long (LS18); a hatch that a rescuer cannot seal on is no way out (LS19) |
| **The Kursk salvage**, 2001 | Mammoet and Smit cut her damaged bow off on the bottom with a wire saw, without divers, as the torpedoes there might go off; 26 strand jacks of 900 t each on the barge Giant 4, with heave compensation, lifted her on 8 Oct 2001; she was carried under the barge to a dry dock at Murmansk, and the bodies and missiles came out there | Raising her is stages: survey, make safe, cut away, attach, lift in calm weather, dock (LS22 to LS28) |
| **Escape and rescue gear** | The Typhoon carried two rescue chambers between her hulls, beside the sail, meant to take her whole crew up. The Mk 10 escape suit (SEIE) is rated for escape from 600 ft (183 m), eight or more people an hour through a trunk. The US rescue submersible Mystic (DSRV-1) worked to about 5,000 ft (1,524 m) and brought people up in groups of 24 | Three ways up, each with its depth and its pace (LS12 to LS20) |

## The rows

### How she is lost (SB63)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| LS1 | **Five ways, each from data** [A] | She is lost by one of: **flooding past her trim** (SF19: water's weight beyond what she can blow); **below her damaged limit** (SF3: deeper than test depth times her pressure hull's health); **fire** that the crew cannot put out (SB29's candle meeting oil, a hit); **her air run out**, kept down by the stay-down order [O, 10 Nov 2026] or trapped under ice [C: SF15, built: "lost with all hands if its crew is"]; **foundering on the surface** after a hit (her surface loss, LS5). Each has a cause the game holds and the letter names it | **Lets** every loss be traced. **Stops** a loss from nowhere. **Noticed by** the letter, the wreck's record | High, by LS9's switch |
| LS2 | **Collapse depth** [A; I for the factor] | Each hull has a **collapse depth**: test depth times a **collapse factor** [A: 1.5, card `ls-collapse`; I: about one and a half times is commonly said of naval practice, no source opened] times her pressure hull's health. Healthy, hers is 600 m [arithmetic], deeper than any sea in the game, so **a healthy hull settles on the bottom; only a damaged one breaks up on her way down** | **Lets** her pressure hull's health be the difference between a wreck with survivors and a field of wreckage. **Changes** what a hit at depth means. **Noticed by** her window's limit line (SF3) | Part of LS9 |
| LS3 | **Sinking: where she ends** [A] | Once lost below, she goes down to the floor of her tile (`SeaFloor.AtTile`). If the floor is shallower than her collapse depth, **she lies whole**: dry compartments stay dry. If deeper, **she breaks up as she passes it**: every compartment floods, all aboard die, and the wreck is in pieces (LS21). No roll: the floor and her health decide | **Lets** "patrol over shallower water when damaged" be a real choice from the Terrain tab. **Noticed by** every listener: breaking up is a loud moment (SF16) [A: 190 dB, the loudest] | Part of LS9 |
| LS4 | **The cause is kept** [A] | The wreck keeps what lost her (the hit, by whom; the fire; the order to stay down; the ice) and her last known rung, tile and hour | **Lets** a later survey tell the story (LS22), and the Diplomacy page blame the right faction. **Noticed by** the wreck's inspect line, the gazette | None |
| LS5 | **Lost on the surface** [A; S: Komsomolets] | A loss that begins on the surface, or a boat that can still blow up to it, **stays afloat for hours** by her reserve of buoyancy against the water coming in, as [a sinking of our own](working-boats.md#part-four-a-sinking-of-our-own-wb40-to-wb44) (WB40) does for workboats: a bar of water against pumps, a Mayday by [the living sea's chain](working-boats.md) [C: `SeaDistress`], abandoning her into the water clock (WB42). Hours afloat [A: 5, Komsomolets's figure as the default, moved by her hull health and how many compartments are open to the sea] | **Lets** most of a crew be saved by an early order. **Stops** the sudden end where real boats had hours. **Noticed by** everyone in radio reach; the coasters, who answer | Part of LS9 |
| LS6 | **Her rooms close, and cannot refuse** [A; C for the need] | A loss with her rooms open closes them at once with a **forced close**: everything lifted into the ledger as a normal close does, but the close never refuses, and anything the check cannot place is listed in the letter as **lost with her**, never silently gone [C: a normal close refuses and sets things down again, rooms that close] | **Lets** a loss with the crew at their posts keep every person in the story. **Stops** the game's pocket-map removal reporting them lost with no wreck (a bug, not a death). **Noticed by** the letter | Part of LS9 |
| LS7 | **Who is where** [A] | The ledger places every person in a compartment (her plan's compartments, SH9). Closed, that is where they were held; open, where they stood when the forced close took them. A compartment open to the sea at the moment of loss is **flooded**; its people drown [A: they die; no clock]. The rest are **dry, for now** | **Lets** the watch bill decide who lives: those on watch aft, those asleep forward. **Changes** which compartment the player shuts in a fight (SF20). **Noticed by** her muster (LS8) | Part of LS9 |
| LS8 | **The muster** [A] | After a loss below, the wreck's window shows, per dry compartment, **who is there, their air in hours and the cold** (LS10, LS11), and what they have to get out (LS12 to LS16). Only what her people could know: a compartment cut off by flooding knows only itself, and **the colony knows nothing until someone says so** (LS17) | **Lets** the player see the choice in front of each group. **Noticed by** the player only | None |
| LS9 | **The setting** [O and A] | **"Hulls can flood and be lost below their depth"** (SF21, on by the owner's answer to `sf-flood-risk`, and asked in the setup wizard) covers every loss here [A: one switch, card `ls-switch`]. Off, a hull that would be lost is left on the bottom, disabled, with her crew safe and able to blow up once mended or towed [A]; under ice it stays the ice setting's | **Lets** a player who wants none of it keep her. **Stops** two switches for one fear | **High** |

### Air and cold on the bottom (SB29, SB64)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| LS10 | **The air clock** [A; S: SB29's candles and canisters] | Each dry compartment has an air clock in hours, from **its own air** (its cells' volume, an authored litres a cell [A]), **the chlorate candles and lithium hydroxide canisters in it** (counted in the ledger, as items), and **the people in it**, by an authored oxygen use and carbon dioxide output a person an hour [A; I: the usual textbook figures, no source opened]. Carbon dioxide runs out first in a closed space without absorbent [I]. A person who moves from compartment to compartment takes nothing with them but what they carry | **Lets** the lockers decide how long they wait. **Changes** what is packed before a patrol, and where it is stowed (in each compartment, not one store). **Noticed by** the muster, the rescuers' clock | Part of LS9 |
| LS11 | **The cold** [A; I] | A dry compartment cools toward the sea's temperature on that tile (the game holds it) with no power: the game's own hypothermia then works on them, as it would anywhere [I: the game's temperature needs read them once the room is a pocket map again (LS16)] | **Lets** the Barents be worse than the tropics. **Noticed by** the muster, the doctor | Part of LS9 |
| LS12 | **A candle that meets oil or water** [A; S: SB29] | A candle lit in a compartment with oil on the floor or flooded below it is a fire, as SB29 says: from what the ledger holds there, never by chance [A; I: a fire of this kind is suggested in accounts of Kursk's ninth compartment, not confirmed by a source opened here] | **Lets** a tidy, dry compartment matter. **Noticed by** the muster | Part of LS9 |

### Escape (SB64)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| LS13 | **Two rescue chambers beside the sail** [A; S: the Typhoon's] | Two fixed pieces of her plan (a new SH row, beside the sail, reached from the control room and the compartments beside it). Each seats **half her berths** [A: card `ls-chambers`], is **rated to her collapse depth** [A; S: the Typhoon's were said to work below her design depth], and comes up in minutes. Only people who can reach a chamber through dry compartments may board it [A] | **Lets** a lost boat on the bottom not be a lost crew. **Stops** a flooded middle reaching them. **Noticed by** her plan (where they sit), the muster | None: it gives back |
| LS14 | **Coming up into the sea** [A; S: Komsomolets] | A chamber reaches the surface as a raft that people sit in, and **the sea's height on that tile decides whether it stays up**: above an authored wave height [A: 4 m] it is swamped within an hour [A] and those in it go into the water clock (WB42). A chamber can wait on the bottom for calmer weather, if its air allows [A] | **Lets** the weather be the enemy it was for Komsomolets. **Changes** when to go: now, or wait for the sea to fall. **Noticed by** the muster's weather line | Part of LS9 |
| LS15 | **Escape suits through a trunk** [A; S: Mk 10] | An escape trunk in each end compartment (her hatches, SH18). A person in an **escape suit** (an item, carried in the lockers) leaves through it, a few at a time: **eight an hour** [S], **from no deeper than the suit's rating** [S: 183 m], so on about half the owner's sea [C: SF22's rows, arithmetic: floors under 220 m are 46.9% of sea tiles]. Each comes up into the water clock with the suit as a raft and warm clothes (WB42: "six times as long in a warm suit") | **Lets** a crew get out without help on a shallow floor. **Stops** suits being any use on a deep one. **Changes** how many suits are carried, and whether to patrol over shallow water. **Noticed by** the coasters and searchers, who must find them at sea | Part of LS9 |
| LS16 | **The lockout chamber, too** [C: TB19, built in Submarines 0.5.0; A for this use] | A lockout chamber loaded in a dry tube compartment may be used to leave **at 40 m or shallower**, as it lands a party today, and **half an hour to drain** between goes, as built. On the bottom it takes people up, not ashore [A] | **Lets** a load chosen for raids save a few. **Noticed by** the muster | None |

### Rescue (SB64)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| LS17 | **Being found** [A; I for the buoy] | Nobody knows where she lies unless something tells them. **Three things tell, honestly** [A]: her **emergency buoy** (a fitting of ours that floats up and calls on the distress frequencies, by the one distress beacon of [SV110](../other-mods/altered-carbon-plans.md#the-stack-beacon-sv-s6); card `ls-who-knows`) [I: real boats carry one, no source opened here]; **her breaking or her blowing** heard by the finding sums as a loud moment (SF16), which gives a bearing, not a place [C: SF13]; and her **last report**, her last periscope-depth signal (Part G), which gives where she was. Without any, the colony knows only that she is overdue | **Lets** the buoy be worth its cost. **Stops** the colony knowing what it could not. **Noticed by** whoever hears the buoy: other factions too | None |
| LS18 | **The rescue clock** [A; S: Kursk] | The rescue is a race: the muster's shortest air clock against the time a rescuer needs to come. That time is honest: the rescuer's distance in tiles, its speed on the world map, and the sea's height for working [C: `TileSea`]. Both clocks are shown side by side, once the colony knows | **Lets** a rescue ship kept at home be what saves them. **Changes** where she patrols: in reach of home. **Noticed by** the colony, the letter | None |
| LS19 | **A rescue bell from the large workboat** [A; I: the McCann chamber of 1939, which brought up 33 from USS Squalus, no source opened] | A bell lowered on the workboat's crane to a trunk, sealing on it, taking a few at a time [A: 6] and an hour for each trip [A], to **a depth the bell is rated for** [A: 200 m]. The hatch must be whole: a trunk in a compartment with a broken hull part beside it cannot be sealed on [A; S: Kursk's hatch, where the rescue submersibles could not mate] | **Lets** a colony with a harbour rescue a crew. **Stops** a broken hatch being a way out. **Noticed by** the workboat, the crane, the rescuers' clock | None |
| LS20 | **A rescue submersible of our own, later** [A; S: Mystic] | A small deep boat that mates with a trunk at any of the game's depths, in groups [A: 12, half Mystic's 24 for a smaller boat], carried on the workboat. Its own design and its own picture; card `ls-rescuer` asks whether it comes, or the Crawler | **Lets** a deep floor still be reached. **Noticed by** her muster | None |
| LS21 | **Another faction's rescue** [A] | A faction that hears the buoy and is not hostile may come, by its own vessels if it has any (Part J), and asks for goodwill or silver after. A hostile one may come for the wreck instead (LS30) | **Lets** the world answer a Mayday, as the coasters do. **Noticed by** the Diplomacy page | None |

### The wreck, and raising her (SB65)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| LS22 | **The wreck is a place** [A] | A world object on her tile: her name, the floor's depth, the cause (LS4), the hour, and **her ledger by compartment, each marked dry or flooded**, with the hull parts outside each and their health. Whole, or **in pieces** after collapse (each piece a set of compartments [A]). It costs nothing until someone works on it: it does not tick | **Lets** a loss become later play. **Noticed by** the world map (once found), the gazette | None |
| LS23 | **Time on the bottom** [A] | When the wreck is opened (raised, or reached), each compartment is settled up as a closed room is, by the hours since the loss, and more: **flooded goods are spoiled by water by kind** (food, medicine, cloth lost; metal and weapons kept [A, a table by thing category]); **dry** goods spoil as a closed room's do [C: step 4, built]. The dead are corpses that have lain that long | **Lets** a quick salvage bring back more. **Noticed by** whoever opens her | None |
| LS24 | **Survey** [A; S: the Kursk salvage] | First work at the wreck: a survey from the workboat (a diver to 50 m [A], the bell or a submersible deeper) that **reads her ledger**: what is there, what is flooded, which parts are weak, whether weapons are aboard. Until surveyed, the window shows only what the colony knew when she sailed | **Lets** knowledge come in stages. **Noticed by** the plot, rivals who watch | None |
| LS25 | **Make her safe** [A; S: Kursk's bow] | Weapons in a flooded or broken compartment must be **made safe or cut away** before a lift. Cutting away a compartment loses it and what is in it, to the floor [A]. Fuel in her tanks leaks as the wreck lies (the repository's rule: leaking is a given in the game) | **Lets** the Kursk choice: lose the bow to raise the rest. **Noticed by** the tile, a slick on the sea [A] | None |
| LS26 | **The lift, and what it can hold** [A; S: Azorian, Kursk] | A lift from a **heavy lift barge** (a new vessel or a fitting of the large workboat; card `ls-lift`) with jacks, each a rated load [A: authored tonnes]. Every compartment hangs from the hull parts around it. **A compartment whose parts are below an authored health falls back as she is lifted** [A: 30%], with everything in it, and stays as a smaller wreck [S: K-129's hull broke under the lift]. The player sees the line before lifting: which compartments will come and which will not. No roll | **Lets** a weak wreck come up in part, as Azorian's did, honestly. **Stops** a lift from being a lottery. **Changes** what is cut away first. **Noticed by** the window's lift plan | None: it gives back |
| LS27 | **Calm weather only** [A; S: the Kursk lift waited for it] | A lift starts only below an authored wave height [A: 2 m] on the tile [C: `TileSea`], and stops if the sea rises past another [A: 3 m], holding what it has (heave compensation [S]) | **Lets** the season decide when. **Noticed by** the harbour board's gale warning | None |
| LS28 | **To the dry dock** [A; C: the dry dock, Vehicles 0.164.0] | What is lifted is carried slung under the barge to a dry dock of ours, as Kursk went to Murmansk [S]. There **the yard takes her as a build at the stage her health allows** [A; the yard record's stages], or she is broken up for her parts. Her rooms open there, and her dead come home for burial (LS29) | **Lets** her be rebuilt as the colony's great work again. **Noticed by** the yard, every visitor | None |
| LS29 | **Her dead come home** [A] | Bodies recovered are carried as corpses to the colony and can be buried; her crew's families, by Part E's mail, hear of the loss at once and of the recovery when it comes, with a mood of their own [A: a lighter one for a body brought home]. A memorial is ours to make, a building that names her and her crew [A] | **Lets** the loss be grieved. **Noticed by** the colony, for good (SB63's "noticed by") | None |
| LS30 | **Rivals want her** [A; S: Azorian] | Every faction that heard her go (LS17) knows roughly where she lies. One with salvage means and a reason (her missiles, her plans) may lift her in secret, as the CIA did K-129. Until Part J gives factions boats, this is a line on the wreck only: "the X know she lies near here" [A; card `ls-rivals`] | **Lets** a wreck be contested. **Noticed by** the Diplomacy page, the gazette | Moderate: what she carried, slowly, seen coming |

**For whoever builds the wreck (slice `sub-ls-s4`): two notes that change nothing it builds** (added 27 Dec 2026 from
[Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md), SV46) [A]:

- **LS23: what water spoils is decided by kind, and a kept mind is a kind.** In the owner's game a person may carry their mind in a neck
  implant (Altered Carbon 2's stack), which the other mod drops as a thing when its holder dies. Keep LS23's table as data, so a kind
  can be added without touching the rule. **Water does not spoil it** (the owner's
  card `sv-stack-under-water`, 27 Dec 2026: "It keeps"; a stack is sealed).
- **LS29: what a recovered body carries comes home with it.** Carry a body with all it holds, never a bare corpse made afresh, so her
  dead may come home as people where the game allows it.
- **Set her dead down before their bodies are aged** (SV38, read from both mods' code on 27 Dec 2026). A stack stays in the body, and the body in
  the ledger. But when a body has dried out completely that mod drops the stack at the body's place on a map; in a closed ledger there is
  none, and the person is lost with no message. An opening room does it in the safe order, and so
  does `RoomLedgers.SetAshore` since D'thorga Framework 0.914.1 (`SettleUp.SpoilGoods`, then `SpoilBodies`).

**A second kind of wreck will come to that slice** (29 Dec 2026, the owner's card `so-paid-boat-town-falls` [O]): a boat bought whole and paid for,
whose seller's town falls before she is collected, becomes a wreck at that place, the player's to raise
([SO30](strategic-submarine-order.md#part-two-built-to-order)). She never sailed for the player, so her ledger is written from her Def.

### Another faction's boat, by the vehicle rule

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| LS31 | **Hunted and sunk by us** [A] | Another faction's boat (a ledger on the world map, SB58) lost by our hand takes LS1 to LS4 and leaves a wreck with its ledger (authored from her kind until Part J gives her a real one [A]). Her survivors come up by her chambers or suits into the water clock | **Lets** the hunter be the rescuer: fetch them as guests or prisoners. **Noticed by** her faction (goodwill for a rescue, card `ls-their-survivors`) | None |
| LS32 | **Raising theirs** [A; S: Azorian] | Their wreck can be surveyed and lifted as ours (LS24 to LS28), for what she carried. Lifting a faction's wreck they know of is a hostile act to them [A] | **Lets** our own Azorian. **Noticed by** her faction | None |
| LS33 | **Cost with several** [A] | A wreck is one world object with no tick; a group alive on the bottom adds one check an hour for its air clock until it is fetched or dead | **Stops** wrecks costing the game anything | None |
| LS34 | **Never shown what the crew could not know** [A; the vehicle rule] | Another faction's wreck shows nothing until it is found and surveyed: its contents are the survey's | **Stops** a wreck becoming a free scout | None |

## The chain

```mermaid
flowchart TD
    Hit[Hit, flooding, fire, air out] --> Where{Can she get up?}
    Where -->|yes| Surface[Afloat for hours: pumps, Mayday, abandon: WB40 to WB43]
    Where -->|no| Down{Floor shallower than her collapse depth?}
    Down -->|no| Breakup[Breaks up: all lost; a wreck in pieces]
    Down -->|yes| Bottom[Lies whole; dry compartments mustered]
    Bottom --> Chamber[Rescue chambers: to the surface, by the sea's height]
    Bottom --> Suits[Suits through a trunk: 183 m or shallower]
    Bottom --> Wait[Wait for a rescuer: air clock against the rescue clock]
    Wait -->|bell or submersible in time| Saved[Brought up]
    Wait -->|too late| Lost[Dead on the bottom]
    Chamber & Suits --> Water[The water clock: fetched, or lost]
    Breakup & Lost & Saved --> Wreck[The wreck: survey, make safe, lift in calm, dry dock]
```

## As built: sub-ls-s1 (23 Dec 2026)

Framework 0.880.0 and Submarines 0.26.0. Everything here is the agent's choice [A], for the owner to revise, unless it says otherwise. Test rows 3070 to 3073.

| Part | What it does | Where |
| --- | --- | --- |
| The rule | Collapse depth, whether she lies whole, what is flooded, how long she floats. Game-free, with tests | `HullLossRule` |
| Her figures | Collapse at 1.5 times her limit; blown tanks bring up twice her lift; 5 hours afloat; 1 hour going down | `BeingHit.xml`, `loss` |
| Under water | More than twice her lift overweight, she **goes down in an hour**, in which doors can be shut and pumps can still save her. Below her collapse depth she is lost at once. Under a stay-down order with nobody left alive, she is lost | `HullLoss.Look` |
| On the surface | Destroyed, or with water of a tenth of her lift aboard and no lift to spare, she **founders**: 5 hours, times 0.4 to 1 by her hull's health, times the share of compartments not flooded, never under half an hour. Each hit only shortens it. Mending her to a tenth of her health, pumping or shallow water saves her | `HullLoss.Stricken` |
| **Abandon ship** | Everyone aboard, closed rooms too, is put on the nearest dry ground of the map | `HullLoss.Abandon` |
| The forced close (LS6) | An open room closes whatever stands in the way; what the ledger could not hold is named in the letter | `RoomLedgers.ForceClose` |
| The wreck (LS3, LS4) | A world object holding the boat herself, the cause, who hit her last, her rung, the depth and each compartment, dry or flooded. Nothing in it ticks | `PhobosHullWreck` |
| Who lives (LS7, LS8) | Those in flooded compartments drown and are mourned; the **Muster** window lists the rest by compartment | `Window_PhobosMuster` |

**What differs from the rows above:**

- **No Mayday and no water clock (LS5)**: WB40 to WB43 are not built, so nobody answers a foundering boat and nobody is left swimming. Abandoning her is at once, and only
  over a map.
- **Survivors wait in the wreck until sub-ls-s2.** They have no air clock yet, so they do not die, and no way out, so they cannot be reached. They count as alive, so a colony
  whose last people are down there is not over.
- **The muster shows who is where, not their air or the cold**: those are LS10 and LS11. The colony is told at once rather than waiting for word (LS17).
- **Fire (LS1) is a cause, not a clock**: a boat destroyed while burning is lost to fire.
- **Off (LS9)**, a boat of the player's that would be destroyed at sea stays where she is, disabled, with her crew safe. Another faction's takes Vehicle Framework's own end.
- **Other factions' boats** are lost the same way on a map; their crews abandon by themselves. In a caravan only the player's are looked at. Their wreck shows no muster.
- **The gazette says nothing of a loss yet.**
- **A changed figure of sub-s13's**: while she changes depth, water comes in by her climb's own clock (60 ticks a second), and by the depth between the two rungs.
  Before, a minute's climb let in most of an hour's water. A holed boat now floods in a caravan too.
- **The code is in the Framework's vehicles part** (`Hulls/`) and its rooms, not in Submarines: nothing in it names her, so any submersible with rooms can be lost.

## Settings with their risk

Grades are the agent's proposals until the owner confirms them (the shared rule on riskier behaviours). **No setting is added**: Part K
works under one that exists (SF21, built with being hit), by the owner's answer to `ls-switch`; its description says so since Framework 0.880.0.

| Setting (as the settings window would say) | What can be lost, and how it is seen coming | Grade [A] | Starts |
| --- | --- | --- | --- |
| "Hulls can flood and be lost below their depth" (SF21) | The boat and those aboard, at once; warned by her hull's health, her limit line and the trim figure | High | **On** [O, `sf-flood-risk`] |
| Escape, rescue and raising | Nothing: each gives back | None | No switch |
| Rivals lifting a wreck (LS30, when Part J builds it) | What she carried, over days, seen on the wreck's line | Moderate | On |

## Cost to run

| Thing | Cost [A] |
| --- | --- |
| A wreck | One world object, nothing a tick; its ledger is saved data |
| People alive on the bottom | One check an hour per group, for the air clock and the cold, until fetched or dead |
| A rescue or a lift under way | One step a game hour, as the living sea's rescues already run [C: `GameComponent_PhobosSeaRescues`] |
| The forced close | Once, at the loss, as a normal close |

## Saves and removal

- **Safe to add**: nothing exists until a boat is lost.
- **A wreck's ledger has a version number**, as a room's does.
- **Removing D'thorga Framework loses every wreck** and anyone alive on the bottom with it, as a closed room's people are lost today
  [C: rooms that close, "Saves and removal"]. The README will say so when built.
- **Removing D'thorga Submarines** keeps the wreck as a place whose hull Def is gone: its goods can still be lifted, and the hull comes
  back as steel [A].

## What a next game would need

The game-free parts go in phobos-modkit or the Framework's core rules: the air clock (volume, stores, people), the collapse sum, the
lift line (which parts hold), and the rescue clock. A next game supplies its own sea depth, a way to hold people off the map, and its
own vehicles for rescuers. Ostranauts would need the same air clock for a holed ship; it is written to take any gas store.

## The order of slices

1. **After being hit (SF18 to SF20) is built**, and needs it: LS1 to LS9, the loss, the forced close and the muster.
2. **Air, cold and escape**: LS10 to LS16, with the chambers drawn as fixed pieces of her plan and the suit as an item (a picture
   request each).
3. **Rescue**: LS17 to LS21, with the buoy, the bell on the workboat, and the rescue clock.
4. **The wreck and raising her**: LS22 to LS29, with the heavy lift and the dry dock.
5. **Rivals and other factions' boats**: LS30 to LS34, with Part J.

## The cards

Nine questions, asked 18 Dec 2026 and **answered by the owner the same day, each as the agent leaned**; acted on here and removed
from `config/decisions.json`.

| Card | Question | The owner's answer [O] |
| --- | --- | --- |
| `ls-switch` | One setting for every loss, or a second for losses below? | One: SF21's |
| `ls-collapse` | Her collapse depth: 1.5 times test depth, or test depth itself? | 1.5 times |
| `ls-chambers` | How many each rescue chamber seats | Half her berths each, so either one alone saves half |
| `ls-rescuer` | Who rescues from the bottom: a bell from the workboat, a rescue submersible of ours, or the Crawler brought back into view? | The bell first, a submersible of ours later |
| `ls-who-knows` | How the colony learns where she lies | Her buoy, her loud moments and her last report, each honestly |
| `ls-lift` | What lifts her: a new heavy lift barge, or a fitting on the large workboat? | A new barge, towed by the workboat |
| `ls-flooded-goods` | Flooded goods: spoiled by kind, or all lost? | By kind |
| `ls-rivals` | Rivals lifting her: build the line now, or wait for Part J? | A line now, the act with Part J |
| `ls-their-survivors` | Another faction's survivors we fetch: guests sent home for goodwill, or prisoners? | The player chooses, with goodwill for sending them home |

## Who chose what

| Choice | By |
| --- | --- |
| She can be lost, at full price | The owner, 10 Nov 2026 |
| Flooding and loss starts on | The owner, `sf-flood-risk`, 16 Dec 2026 |
| No dice | The owner, 9 Dec 2026, a shared rule |
| One setting (SF21's); collapse at 1.5 times test depth; half her berths in each chamber; the bell first, a rescue submersible later, the Crawler left out of view; the buoy, loud moments and last report; a new heavy lift barge; flooded goods spoiled by kind; rivals as a line now; the player chooses for other factions' survivors | The owner, by card, 18 Dec 2026 (the nine `ls-` cards, each as the agent leaned) |
| Everything else in this record | The agent, for the owner to revise |

## Limits and unknowns

- **People stay in their rooms' ledgers past the loss**, and are given back when a wreck is opened; the opening itself is the salvage slices' work.
- **The air figures are authored**: litres a cell, oxygen and carbon dioxide a person an hour; no physiology source was opened.
- **The collapse factor is inference**, and her test depth is the Typhoon's as commonly given.
- **Kursk's survivors' hours** come from the widely reported note, not a source opened here.
- **The rescue bell's 1939 precedent** is widely told and not opened here.
- **The emergency buoy** is said of real boats generally; no source was opened for it.

## Sources

- Kursk: Wikipedia, "Kursk submarine disaster" (depth, crew, the ninth compartment, the divers):
  https://en.wikipedia.org/wiki/Kursk_submarine_disaster ; NPR, 20 Aug 2000, "Submarine recovery" (354 ft):
  https://www.npr.org/2000/08/20/1080928/submarine-recovery ; the James Martin Center (CNS), "The Kursk Accident":
  https://nonproliferation.org/the-kursk-accident/ . Read through search summaries, not in full.
- The Kursk salvage: Mammoet's case page, https://www.mammoet.com/cases/kursk/ ; Smit's project pages, https://smit.com/projects/kursk ;
  The Motorship, "Dutch expertise raises Kursk", https://www.motorship.com/?p=128928 ; Bellona, "Only the weather can hamper the Kursk
  lifting" (Sep 2001); US Naval Institute Proceedings, Dec 2001, "Kursk bodies and missiles emerge".
- Project Azorian: CIA, "Project Azorian" (museum exhibit), https://cia.gov/legacy/museum/exhibit/project-azorian ; Wikipedia, "Project
  Azorian" and "Soviet submarine K-129 (1960)"; the National Security Archive's briefing book 305,
  https://nsarchive2.gwu.edu/nukevault/ebb305/index.htm .
- K-278 Komsomolets: CIA, "The Komsomolets disaster", https://www.cia.gov/resources/csi/static/the-komsomolets-disaster.pdf ;
  Wikipedia, "Soviet submarine K-278 Komsomolets".
- Thresher: NAVSEA, "USS Thresher: a loss, a legacy", https://www.navsea.navy.mil/Media/News/Article/3354927/ ; US Naval Institute
  Proceedings, Aug 2021, "What did the Thresher disaster court of inquiry find?".
- Scorpion: Wikipedia, "USS Scorpion (SSN-589)" (the Court of Inquiry's 1,530 ft estimate).
- Escape and rescue: Wikipedia, "Submarine Escape Immersion Equipment" (600 ft, eight an hour); GlobalSecurity, "Mk 10 SEIE" (185 m)
  and "Deep Submergence Rescue Vehicle" (5,000 ft, 24 a trip); the Royal Australian Navy's Sea Power Centre, Semaphore, "Submarine
  Escape and Rescue: A Brief History"; Naval Submarine League archive and Wikipedia, "Typhoon-class submarine" (two rescue chambers for
  the whole crew).
- Our own: [depth and being found](../archive/submarine-finding-and-depth.md), [rooms that close](../archive/rooms-that-close.md),
  [her hull](../archive/strategic-submarine-hull.md), [her tubes, TB19](../archive/strategic-submarine-tubes.md), [working boats](working-boats.md),
  [the yard](../archive/strategic-submarine-yard.md).

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (23 Dec 2026):** the first slice, sub-ls-s1, is built (LS1 to LS9; Framework 0.880.0, Submarines 0.26.0): how she is lost, the forced
close, her wreck and the muster ([as built](#as-built-sub-ls-s1-23-dec-2026)). Air and cold, escape, rescue and raising her (LS10 to LS30) are not built.
It is Part K (SB63 to SB65) of [the strategic submarine](strategic-submarine.md#part-k-loss-escape-and-salvage-sb63-to-sb65), which the owner opened for
building toward feature-complete on 16 Dec 2026 ("I really wish to get my Typhoon-like submarine mod as feature-complete as soon as possible"). Rows LS1 to
LS34. **The owner answered all nine `ls-` cards on 18 Dec 2026, each as the agent leaned** ([the cards](#the-cards)).
