# What the world makes of her: Part I of the strategic submarine (18 Dec 2026)

**Status (29 Dec 2026):** **what each faction knows of her is built, and her window lists what the colony can tell of it** (WM1 to WM7: D'thorga
Framework 0.970.0, Signals and Society 0.581.0, Submarines 0.37.0; [as built](#as-built-what-each-faction-knows-wm1-to-wm7-29-dec-2026)), **and at sea, unfound, she holds
others back from wars of ours** (WM8 to WM14: Signals and Society 0.584.0, Submarines 0.38.0; [as built](#as-built-deterrence-wm8-to-wm14-29-dec-2026)), **and a strike is laid
to her by those who can tell** (WM32 to WM38: Framework 0.973.0, Signals and Society 0.587.0, Submarines 0.39.0; [as built](#as-built-after-a-strike-wm32-to-wm38-29-dec-2026)), **and dived in
another's water she is challenged, and may be held** (WM21 to WM25: Framework 0.974.0, Signals and Society 0.589.0, Submarines 0.40.0; [as built](#as-built-their-water-wm21-to-wm25-29-dec-2026)), and **she calls at others' ports, and some refuse her** (WM26 to WM31: Framework 0.980.0,
Signals and Society 0.592.0; [as built](#as-built-port-calls-wm26-to-wm31-29-dec-2026)), and **a treaty may limit launchers, checked
by what the partner sees** (WM15 to WM20: Framework 0.981.0, Signals and Society 0.593.0, Submarines 0.41.0; [as built](#as-built-treaties-that-count-tubes-wm15-to-wm20-29-dec-2026)).
**Every slice of this part is built.** It is Part I (SB52 to SB57) of [the strategic
submarine](../boats-and-submarines/strategic-submarine.md#part-i-what-the-world-makes-of-her-sb52-to-sb57), which the owner opened for building toward
feature-complete on 16 Dec 2026 ("I really wish to get my Typhoon-like submarine mod as feature-complete as soon as possible"). Rows
WM1 to WM38. **The owner answered its eight cards on 18 Dec 2026** ([the cards](#the-cards)): six as the agent leaned, and two not: **deterrence
is shown live**, so the window tells the player when she has been found (WM12), and **a passage treaty lets her pass dived** (WM21).
**The owner answered the three later cards the same day**, all as the agent leaned (`wm-held`, `wm-refuse-why`, `wm-treaty-gives`), so
no card of this record waits.

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code today (our
own `src/`, or the game's 1.7 build with `scripts/query-code.py`), **[S]** a source says so ([sources](#sources)), **[I]** the agent's
inference. Every figure marked [A] is a ballpark to tune in play.

## Read this first

- **Most of this part already has a home.** What a faction knows is [the knowledge kit](../world/faction-attacks.md#part-l-the-knowledge-kit-fa96-to-fa104)
  (built, Framework 0.700.0), and FA103 already says "SB52 is this store". Deterrence is a line in [war tension and
  hope](../world/client-states-wars-diplomacy.md#slice-6s-rows) (built). A treaty that counts tubes is one more kind on [the Diplomacy
  page](../world/client-states-wars-diplomacy.md#step-1-the-rows) (built). Someone's water is [territories' coastal
  water](territories.md#the-rows) (built, TE2), and passage through it is [PA1 to PA12](territories.md#passage-16-dec-2026) (built). A
  strike is [her tubes' record](strategic-submarine-tubes.md) (built). **Part I adds rules on top of these, and no new store of its own.**
- **The storyteller's choices are never overridden** (`src/AGENTS.md`). Deterrence makes **wars of ours** less likely to begin; it
  never cancels, delays or shrinks a raid, which stays the storyteller's. Being caught in a faction's water, a refused port and a strike
  give the world reasons and memories; none of them adds a raid. Real history says the same thing: the stand-off between the great
  powers held while lesser fighting went on beneath it (the "stability-instability paradox", WM13; our reading [I], its source not opened).
- **Until 29 Dec 2026 every strike was laid to the colony** [C: `MissileStrikes.StartWar` turned the struck faction hostile through the game's
  `AttackedSettlement` event, whoever saw the launch]. The owner chose that a strike may go at anyone, as an act of war (card
  `tb-fire-at-whom`, 17 Dec 2026). SB57's "who it was laid to" changes who learns it was the colony: **the owner chose "by what
  was seen, with suspicion, else nobody"** (card `wm-laid-to`, 18 Dec 2026), so building WM34 changed that built behaviour.
- **The crew's rule holds for the colony too** (the vehicle rule of 10 Nov 2026: never show the player what their own crew could not
  know). The colony learns what other factions know of her only by ways it could (FA26): a ping, a challenge, a prisoner, a treaty's data,
  the news. **A window that showed deterrence vanish the moment a hunter held her would tell the player she had been found**, which a
  silent listener never tells her crew (SF14). **The owner chose that live line** (card `wm-deter-shown`, 18 Dec 2026: "A live line"):
it is an exception to that rule for deterrence alone, so the tension window says when deterrence is lost, and so that she has been
found. Everywhere else the rule stands.
- **One boat cannot deter all year** [S]: Britain needs four to keep one at sea. Her refits, stores and crews (the yard record's part
  three) make her gaps real, and Part I does not hide them.
- **No dice anywhere** (`external/phobos-modkit/rules/designs.md`). Who knows, who is deterred, who refuses a port and whom a strike is
  laid to all come from facts the game holds: pictures taken, sounds heard, radars in reach, towns struck, faiths held.
- **Performance first** (`src/PhobosRadio/AGENTS.md`). Nothing here runs per tick or per map. Deterrence is read where tension and hope
  are already read, once a quadrum; a coastal watch is asked only for a vessel inside someone's water, once a game hour, as finding by
  sums already is.

## The four questions, for the whole

| | |
| --- | --- |
| **What it lets the player do** | Build her for peace and have it count; keep her secret, or show her on purpose in a friendly port; sign away tubes for trust; spy on a coast at a known price; and, at the last, strike, knowing who will know it was them |
| **What it stops them doing** | Deterring anyone from her berth, or with a boat nobody knows of; cheating a treaty for free; treating others' water as empty; calling at a port that will not have her; striking without the world remembering |
| **How it changes the way they play** | Her patrols become the point of her: the time she is out, quiet and unfound is what she is for. A port call becomes a choice between friendship and secrecy. A strike is weighed by who will see it |
| **Who else notices** | Every faction that learns of her, through the knowledge kit; their war tension and hope; the trust ledger and its treaties; coastal towns and their watches; ports, through goodwill and their memory; radars that see a launch; the gazette and the radio news; the living economy, through a struck region's harvests |

## Real practice, briefly

The parallels the hub named, opened in sources this session ([sources](#sources) says which were opened and which only seen in search
results). **What we take from each is our reading, and every figure of ours is authored.**

| Parallel [S] | What happened | What we take from it [I] |
| --- | --- | --- |
| **Being found** (SB52) | The US seabed arrays (SOSUS) began with a test array in 1951 and had their first operational shore station in 1957. USS *Batfish* trailed a Soviet Yankee-class missile boat for **44 days** without a break from 17 March 1978. The hub's "47 days" (USS *Lapon*, 1969) is a Wikipedia sentence with no citation, so this record uses the cited 44. In 1987 five Soviet attack boats went round Greenland to slip past the arrays (Operation Atrina): Western accounts say most were tracked, and Soviet accounts say one was not | A boat is known to exist long before anyone knows where she is, and a trail can last a whole patrol. Whether a hunter really holds her is often disputed even afterwards (WM1, WM4, WM12) |
| **Only at sea, and the gap** (SB53) | Britain has kept at least one boat on patrol since April 1969 (Operation Relentless). Parliament was told in 1989, and again in 2021, that it takes **four boats** to be sure of one at sea. American missile boats have two crews, and average 77 days at sea to 35 in port, about **70% at sea** (the Navy's own figure). New START counted a missile in a tube as deployed whether the boat was in port or at sea | A boat in port can be struck first; only one at sea and unlocated is sure to answer. So deterrence is "at sea and unfound" (the owner's card), and one boat leaves gaps (WM8, WM14) |
| **Bastions** (SB53) | Western analysts read the Soviet Northern Fleet as keeping its missile boats in defended home seas: the Barents, and later the Sea of Okhotsk. Long-range missiles (the Delta class's SS-N-8) let them reach America from there. The US Maritime Strategy of 1986 planned to hunt them inside. Soviet writings rarely used the word, and the reading is debated | A boat need not sail far to deter if her missiles reach, so her reach is counted from any sea she can dive in (WM10). A defended home sea is the player's own to build; nothing models it here |
| **Counting launchers** (SB54) | SALT I (1972) limited launchers on missile boats: 710 on 44 boats for the US, 950 on 62 for the USSR, with new launchers only in place of old ones dismantled. Each side checked by its own "national technical means", with **no interference** with them and **no deliberate concealment** that impeded checking (Article V). SALT II (1979) counted every launcher of a type tested for several warheads as such, "regardless" of what it held. START I and New START added data exchanges and inspections. Under New START the US **converted four tubes on each of 14 Ohio boats** so they no longer counted, and Russia disputed that the conversions were real. Russia suspended New START in 2023, and it **expired on 5 February 2026** | Count what a satellite can see (launchers); count a whole class by its most capable form; treat blinding or hiding from the other side's means as a breach. A converted tube is room for dispute (WM16 to WM19) |
| **Caught in someone's water** (SB55) | The Soviet Whiskey-class boat S-363 (called U 137) ran aground near Karlskrona on the night of 27 to 28 October 1981. On 5 November Sweden's Prime Minister said she probably carried nuclear weapons, from radiation measured outside her hull. She left on 6 November, after about **ten days**. That her captain was questioned is widely told, but no opened source confirmed it. The law of the sea requires a submarine in another state's territorial sea (up to 12 nautical miles) to **navigate on the surface and show her flag** (UNCLOS Article 20). In 1992 two boats collided near Kildin Island; whether that was inside Russian water depended on whose baselines were used | An incident has stages and ends with the boat handed back. Those who hold her learn what she carries. Being dived in their water is the breach, and passing on the surface is not (WM21 to WM23) |
| **Ports that refuse** (SB56) | New Zealand refused USS *Buchanan* on 4 February 1985, because the US would **neither confirm nor deny** whether she carried nuclear arms. In 1986 the US ended its security guarantee to New Zealand while the ANZUS treaty stood, and New Zealand's Nuclear Free Zone Act followed in 1987. On 14 April 1988 Denmark's parliament voted that visiting warships be told of its no-nuclear policy. The US warned that this would undercut NATO's deterrence, and after an election on 10 May ships visited without declaring. Japan's three non-nuclear principles (1967) stood beside a secret 1960 understanding, confirmed in 2010, that let nuclear-armed US ships call. The 1991 Presidential Nuclear Initiatives took tactical nuclear arms off surface ships, but never off missile boats. No missile boat has ever visited an Australian port (the Royal Australian Navy's own history, 2023) | A refusal comes from a country's own politics and memory, and declining to say is itself a reason to refuse. How the visitor answers is its own choice: history shows both cooling and compromise (WM29 to WM31) |
| **Seeing a launch, and false alarms** (SB57) | PAVE PAWS radars were built to detect and characterise a launch from a submarine near the coast. On 26 September 1983 a Soviet warning satellite reported American launches that were sunlight on clouds, and Stanislav Petrov judged it false. On 25 January 1995 a Norwegian research rocket was taken for a possible submarine launch, and Yeltsin's nuclear briefcase was opened, the only time known. No source was found on how a launch is laid to a particular boat or country | Radars see that a launch happened and roughly where, not whose boat fired; laying it to someone is a judgement from what each side knows (WM33, WM34) |
| **The last resort, and the gate** | Britain's letters of last resort are handwritten, one for each boat, with the reported choices: retaliate, do not, put the boat under an ally, or the captain's judgement (built, TB17). A peace camp has stood outside Faslane, the British missile-boat base, since 12 June 1982 | The camp is kept for a later record, from honest data and never as a threat (the hub's note) |

## The rows

### What each faction knows (SB52)

| # | Row | What it is | Lets · Stops · Changes · Who notices |
| --- | --- | --- | --- |
| WM1 | **Two kinds of knowing** [A; C for the kit] | A faction may know **that she exists**, and separately **where she is**. Both are facts in the knowledge kit. *That she exists* is a fact whose subject is her (a `Thing`, or her world object at sea) and whose detail says what they know of her: her class (a missile boat), her tube count if seen or told, her loads if told (WM29) or learned by holding her (WM23). It lasts until she is gone [A]: a navy does not forget an enemy's missile boat. *Where she is* is a fact by its way of learning, with that way's own shelf life (WM3) | **Lets** a secret be kept for years and lost in a day. **Stops** one fact standing in for both: knowing she exists without knowing where is the whole of deterrence (WM8) |
| WM2 | **How a faction learns she exists** [A, except as marked] | Each is a way of learning, a Def (FA98). **Built already** [C]: heard at sea and fixed at sea (`PhobosFramework_WayHeardAtSea`, `WayFixedAtSea`), and a raid's survivors carrying home what they saw on her map (`WayCarriedHome`). **New**: **pictured at her berth or in her dock** by a recon satellite under open sky (RS20's camera, taught to picture a hull of hers as it pictures generators; a roof hides her, as [the yard's YD4](strategic-submarine-yard.md#part-one-the-dry-dock-and-a-build-in-stages-sb66-yd1-to-yd10) designs); **seen in port** (WM27); **a launch seen** (WM33); **told by treaty** (WM17); **learned by holding her** (WM23). How the world learns she is being built is [the yard's part five](strategic-submarine-yard.md#part-five-what-building-her-does-to-a-region-sb70-yd27-to-yd29) (steel bought), and it writes to the same kit | **Lets** each way be closed: roof the berth, keep radio silence, keep out of ports, stay deep. **Noticed by** each learner |
| WM3 | **Where she is, and for how long it is known** [A; C for the built ways] | A position fact's shelf life is its way's: heard at sea 6 hours, a fix by bearings for as long as its bearings last [C, both built]; pictured at her berth 5 days [C, the picture's `freshDays`]; seen in port until a day after she sails [A]; a launch seen, a day at her launch tile [A]. A newer fact of one way replaces the older (the kit's `Replace`) | **Lets** a boat that slips away be lost to them. **Stops** an old picture holding her for ever |
| WM4 | **Found, and unfound** [O for the rule, by card: "Only at sea and unfound"; the reading A] | A faction **has found her** while it holds a live position fact on her, of any way. She is **unfound** by it otherwise. **At her berth, or in a dock, she is found by every faction that knows she exists** [A]: a berth does not move, and the hub's row says "at her berth she is a target". Knowledge travelling between friends (FA27) is generation 2; until then each faction counts only its own facts | **Lets** "unfound" be a fact the game can read. **Changes** a trail by a hunter (FA62) into the loss of her purpose for as long as it lasts (FA64) |
| WM5 | **What the colony sees of their knowledge** [A; the rule FA26] | Her window gains a short list, **"What we know they know"**, built only from what the colony could know: a faction that pinged her (SF14), challenged or held her in its water (WM23), signed a treaty that exchanged her data (WM17), refused her a port or received her (WM26 to WM31), or reported her in the news. Each line says how the colony knows. **No line ever says a silent listener heard her** | **Lets** the player judge who is likely watching. **Stops** a list of everything they know appearing from nowhere |
| WM6 | **Cost** [A] | Written on events: a picture, a hearing, a port call, a launch. Read once a quadrum by deterrence (WM8) and when her window is open. The kit's cap per knower stands | Nothing per tick |
| WM7 | **The same for their boats** [A, the rule of 10 Nov 2026] | The colony is a knower like any other (FA99): another faction's missile boat (SB58) is known to the colony by the same ways, and deters the colony's own wars of ours by the same rule, the day such boats exist | **Stops** a rule that only works one way |

### Deterrence (SB53)

| # | Row | What it is | Lets · Stops · Changes · Who notices |
| --- | --- | --- | --- |
| WM8 | **Only at sea and unfound** [O, by card, 15 Dec 2026] | She deters a faction only while she is **at sea** (a caravan on a sea tile, or a hull on an encounter map at sea; never at her berth, in a dock or calling at a port) **and unfound by it** (WM4) **and known to it** (WM1). Each is read from the store; nothing is assumed | **Lets** a peaceful colony build her for peace. **Stops** her deterring from the harbour. **Changes** what her patrols are for |
| WM9 | **Where it bites** [O, card `wm-deter-where`: "On hope: they need twice your strength"; the 2.0 A] | **On hope, not on tension.** A war of ours begins only when the side that would start it has hope (WA3: its strength along the front at least a quarter more than the other's, `hopeMargin` 1.25 [C]). A faction she deters needs **twice the colony's side's strength** (`deterredHopeMargin` 2.0 [A]) to declare on the colony or its client (WA7, DS4). Its tension is untouched: they still have their grievances; they no longer dare. The hub's row drafted it as a part of tension instead; the owner chose hope | **Lets** a colony with old grudges against it stay at peace. **Stops** a deterrent making enemies friendly. **Noticed by** every war that did not begin, and the tension window (WM12) |
| WM10 | **Who can be deterred** [A] | A faction that **is not the colony's ally**, **can treat** (`Treaties.MayTreatWith`: permanent enemies never begin wars of ours, so there is nothing to deter, and their raids are the storyteller's), and **has a town within reach** of her: within her longest-reaching strike load's range (TB5's 3,000 km, about 100 tiles [C]) of any sea tile her ladder can dive in. On the owner's world that is nearly every faction [I]; the test is kept so a short-range load and a landlocked faction mean what they should. What reach they believe in is WM11's card | **Stops** a boat deterring a nation beyond her missiles. **Noticed by** hope |
| WM11 | **An empty boat** [O, card `wm-empty-boat`: "By what they know: assumed armed"] | Whether she deters with no strike load aboard. **By what they know.** A faction that knows she exists assumes she is armed unless it has learned otherwise (her loads declared in port, WM29, or learned by holding her, WM23, or told by treaty, WM17). So a bluff works until it is found out | **Lets** a bluff be played, and lost. **Changes** what declaring her loads in port costs |
| WM12 | **Shown where hope is shown, live** [O, card `wm-deter-shown`: "A live line", against the lean; the words A] | The tension window's pair, colony and faction, gains one line under hope while she is at sea and the colony knows (WM5) that they know of her: **"Deterred: they cannot find her, and need twice your strength"** while she is unfound by them, and **"Not deterred: they have found her"** while they hold her. The line follows the true state, so **it tells the player she has been found**, which a silent listener otherwise never tells her crew (SF14): the owner's exception, for this line alone. The lean had been a steady line that never changed | **Lets** the player see what she is for, and when a patrol has been spoiled. **Changes** a trail from a guess into something the player can answer: slow, go deep, slip away |
| WM13 | **She worries those who are not friends** [O, card `wm-arms-tension`: "Yes, a small part named arms, up to 0.1"; I for the paradox, its source not opened] | A faction that learns she exists, and is neither ally nor client, gains a tension part with the colony, **arms**, worth up to 0.1 (`armsWeight` [A]), beside border, hunger, losses, faith, goodwill and pact [C: `WarTensionRule`]. Real neighbours called a rival's first such boat "a matter of concern" (the hub's parallel). With WM9, this is the stability-instability paradox in miniature [I]: more grievance, less war | **Changes** who is uneasy with the colony once she is known. **Noticed by** the tension window; goodwill, which falls a little each quadrum past half (WA1) |
| WM14 | **The gap** [S for the four boats; A] | Nothing smooths her absences. When she comes in for stores or a refit (the yard record's part three), deterrence ends that hour, and comes back when she sails. Two boats, or three, are how the player closes the gap, as Britain does with four | **Lets** a second boat be worth building. **Changes** when a refit is safe: when nobody is near war with the colony |

### Treaties that count tubes (SB54)

| # | Row | What it is | Lets · Stops · Changes · Who notices |
| --- | --- | --- | --- |
| WM15 | **A treaty kind: a limit on launchers** [A; C for the seam] | One more kind on the Diplomacy page, a `PhobosTreatyKindDef` with one new bind, **launchers** (DS8: every reader asks `Treaties.Binds(faction, bind)`). The player proposes a number: how many launchers the colony may hold while it runs. Signed by DS10's rule, no dice, at goodwill 0 and trust 20 [A] (between non-aggression's 0 and passage's 20), for 1, 2 or 5 years. It binds the colony; once another faction holds launchers of its own (SB58, SB61), the same bind holds them | **Lets** an arms race be ended on paper. **Noticed by** the partner, its satellites, the radio news |
| WM16 | **What counts** [O, card `wm-what-counts`: "Every bay that can take a strike load, loaded or not"; S for the rule] | **Every launch bay that can take a strike load, loaded or not**: her tubes and every strike silo (TB1: a tube and a silo are the same bay [C]). The real treaties counted launchers, not missiles, because a launcher can be seen from orbit and a missile in a store cannot [S]. A boat counts all her tubes, as a whole class of missile counted as its most capable form [S]. An interceptor bay (TB20) never counts: missile defences were limited by a treaty of their own, the ABM Treaty of 1972 [unverified: not opened] | **Stops** a quiet build of silos under a treaty. **Changes** what a strike silo costs: trust as well as steel |
| WM17 | **The data exchange** [A; S] | Signing tells the partner what the colony counts, truthfully, from the game: each counted bay's kind and place. In the kit, the partner learns she exists, her tube count, and every silo's place, as a fact of a new way, **told by treaty**, lasting while the treaty runs. **That is the price of signing**: they know where every silo is, and where her berth is | **Lets** a treaty be honest from the first day. **Changes** secrecy into something traded for trust |
| WM18 | **Checked by their own means** [A; S for the rule against interference and concealment] | The partner checks by what its recon satellites picture (RS20), what its radars see (WM33) and what it hears. **A counted bay beyond the limit that it learns of is a breach by the colony** (DS7's broken treaty, -30 their trust, others hear a fifth). **Dazzling the partner's satellite while the treaty runs is a breach** (the rule against interfering with the other side's means of checking [S]); a dazzler aimed at another faction's satellite is not. **A roof built over a counted bay after signing is concealment, and a breach**; roofs that stood before the treaty stand [O, card `wm-roofs`: "A roof built after signing is"], as SALT I left existing construction alone [S] | **Stops** quiet cheating being free. **Noticed by** the trust ledger, the partner's satellites |
| WM19 | **Taking a bay out of count** [A; S for converted tubes] | A bay may be **sealed**: an order on the silo, or on one of her tubes from her window, that takes work and steel [A] and leaves it unable to take a load. A sealed bay does not count. Opening one again while the treaty runs is a breach, unless the partner has been told and the limit allows it. Real boats had tubes made unable to launch so they no longer counted [S] | **Lets** a colony keep a boat and meet a lower limit. **Noticed by** the partner, at its next picture |
| WM20 | **What the colony gains** [O, card `wm-treaty-gives`: "The arms part lifted, and trust when kept"] | **The partner's arms part of tension (WM13) is lifted while the treaty runs**, and the treaty kept to its end books trust as any treaty does (DS7, +10) | **Lets** a feared colony become a trusted one. **Changes** a deterrent into something to bargain with |

### Caught in someone's water (SB55)

| # | Row | What it is | Lets · Stops · Changes · Who notices |
| --- | --- | --- | --- |
| WM21 | **Their water, and passing through it** [O for coastal water, card T6; A; S for the rule] | A faction's water is its coastal water (TE2: the sea within 2 tiles of its coastal land [C]); open sea is nobody's. **Surfaced, she passes as any ship may**, paying the slower going without a passage treaty that is already built (PA2 [C]); no incident. **Dived in their water is a breach, unless a passage treaty with them is in force** [O, card `wm-dived-water`: "Yes, unless a passage treaty", against the lean of "unless allied"]. An alliance binds passage too (PA5 [C]), so allies' water is open to her dived as well. The law of the sea lets a submarine pass through another's territorial sea only on the surface with her flag shown [S]; our passage treaty goes further, by the owner's choice. A boat forced up there in distress (her reserve flat, flooding, a fire: facts her plant holds) is no breach, as a ship in distress may stop [unverified: UNCLOS Article 18, not opened] | **Lets** spying on a coast be a risk with a price. **Stops** treating others' water as empty |
| WM22 | **How she is caught** [A; C for the sums] | Each coastal town of a faction of industrial level or higher **keeps a watch on its own water**: a listener of the finding sums (SF8) for its 2 tiles only, with an authored shore array [A: `arrayGainDb` 10, `thresholdDb` 14, the same family as the built figures], and eyes on the surface by `SeaFinding.Sees` [C]. **Asked only while a vessel is inside some faction's water**, once a game hour with the rest of the sums [C: `GameComponent_PhobosSeaFinding`]. A hunter of theirs at sea (FA59) counts too. A catch is a fact (WM1, WM3), and begins WM23 | **Lets** a quiet boat slip past a watch, and a noisy one be caught. **Noticed by** the town, its faction |
| WM23 | **The stages** [A; S for the parallel] | **Challenged**: they call her by radio if her mast is up, or ping her if not (a ping is a loud moment, and her crew knows of it, SF14). **Seen out**: she leaves their water within 12 hours [A]: their trust in the colony -3 [A]. **Held**: only if she cannot leave (surfaced and unable to dive or move: reserve flat, damage, ice), or the player chooses to comply at the challenge. Held, she waits at their nearest port as a world object, her people held aboard [A]; **questioned**: they learn her loads and her tube count (WM1). **Returned** after 10 days at goodwill 0, 2 fewer for each 20 goodwill above it, 2 more for each 20 below [A; S for the ten days], with -10 their trust [A]. A hostile faction does not hold her: its hunters see her out or hunt her (FA65), and boarding is SB59's, behind its own setting (High, off). Held, she waits at their port and is returned [O, card `wm-held`: "She waits at their port and is returned"; the figures A] | **Lets** a mistake at sea cost days and trust, not the boat. **Noticed by** that faction, the trust ledger (others hear a fifth, DS7), the gazette and the radio news ("A missile boat of the colony held off Crockett") |
| WM24 | **What the player can do** [A] | At the challenge: leave, comply, or answer by radio (a desk word or her mast, as `ColonyWars`' words travel [C]) with **an apology**, which halves the trust lost (FA19's "a payment or apology by radio"), or **distress**, which is accepted only if her plant's facts show it (WM21). While held: pay to have her back sooner (2 days less per 500 silver [A]), or wait | **Lets** words matter at sea. **Stops** a lie about distress: the facts decide |
| WM25 | **A wrong remembered** [C for the ledger] | Being caught dived in their water is a wrong of the colony's in that faction's own ledger (FA12, "a ledger of their own"), with a year's shelf life [A], so an attack plan of theirs may name it as its cause. It never adds a raid | **Lets** a spying habit come back as a reason. **Noticed by** their plans, the raid's letter ("for the boat off Crockett") |

### Port calls, and ports that refuse (SB56)

| # | Row | What it is | Lets · Stops · Changes · Who notices |
| --- | --- | --- | --- |
| WM26 | **A port call** [A; C for the visit] | She calls at a town when her caravan arrives at a coastal town of a faction not hostile to the colony, as any boat of ours already arrives and trades at a coastal town [C: [working boats](../boats-and-submarines/working-boats.md)]. Calling is surfaced passage in their water (WM21) | **Lets** her be shown on purpose. **Noticed by** the town |
| WM27 | **She is seen** [A] | The town's faction learns she exists and where she is, seen in port, until a day after she sails (WM3). Other factions learn of the call through the radio news and the gazette, when the town has a radio [C: town radios and their news]; that is told knowledge (FA27), and waits for generation 2 [A] | **Changes** a call from free into a choice: friendship for secrecy |
| WM28 | **She warms the town** [A] | A call shows trust in the host: +5 goodwill with its faction [A], once per town a year [A], and the town remembers the visit in its past (`TownHappenings` [C]). A client's town counts too, towards loyalty as a visit does [A] | **Lets** a port call be diplomacy. **Noticed by** goodwill, the town's past |
| WM29 | **What she carries** [A; S for the policy] | At a call the host may ask. The player answers **declare** (her loads, told truthfully from the game: the faction learns them, WM1) or **neither confirm nor deny**, as navies have answered [S]. A host that does not mind does not ask | **Lets** secrecy be kept at a price. **Changes** what an empty boat (WM11) gives away |
| WM30 | **Ports that refuse** [O, card `wm-refuse-why`: "Struck, under fallout, or a faith of nature primacy"; S for the parallel] | A town may hold that ships with nuclear arms are not welcome, **from facts the game holds**. Its faction has been struck by a nuclear warhead (anyone's, `TownHappenings` [C]), or one of its towns lay under a plume's fallout [C: [fallout with a plume](../world/nuclear-strike-effects.md#fallout-in-the-ground-29-nov-2026)], or its faith holds nature primacy [A: the game's meme closest to a movement against such arms; to be read with `query-defs.py`]. Such a town refuses a boat whose declared loads hold a nuclear warhead, **and one that will neither confirm nor deny**, as a navy that would not say was refused [S] | **Lets** the world turn against such arms because of what was done in it. **Changes** which friends she may visit |
| WM31 | **Refused** [A] | The town's visit is refused before she arrives, greyed with its reason ("Harrow holds that nuclear-armed ships are not welcome, since the strike on Kessel"), by the rule that what is possible stays in view (designs.md). **Nothing else follows by itself**: real alliances cooled over it [S], and here how the colony answers is the player's choice. The radio news and gazette tell the refusal | **Lets** the player decide what a refusal means. **Stops** an automatic grudge on the colony's side |

### After a strike (SB57)

| # | Row | What it is | Lets · Stops · Changes · Who notices |
| --- | --- | --- | --- |
| WM32 | **What is already ours** [C] | The blast, the dose and the fire on an open map ([nuclear strike effects](../world/nuclear-strike-effects.md)); fallout with a plume ([ground fallout](../world/nuclear-strike-effects.md#fallout-in-the-ground-29-nov-2026)); the pulse and the quiet towns ([nuclear pulse and radio](../world/nuclear-pulse-and-radio.md)); a town with no map settled by sums on its record, or destroyed, or left a ruin, by the player's setting (`NuclearTownEnd` [C]); the game's goodwill to every faction hostile to a destroyed town's owners [C: `NuclearTowns`]; and the struck faction turned hostile (`StartWar` [C]) | — |
| WM33 | **Who saw the launch** [A; C for the parts] | A launch is known, as a fact of the way **a launch seen** (a day, at her launch tile), to: every faction with a radar site whose reach covers her launch tile or the missile's track (the sky sites, `WorldComponent_PhobosSkies` [C]); every listener in reach of the launch's loud moment (SF16, 180 dB [C]); and the colony's own radars, as now (TB12 [C]). **The struck faction always learns it was struck**; whether it learns **by whom** is WM34. A land silo's launch is seen from the colony's own map, so it is known to whoever's radar covers that home | **Lets** "she must be gone from where she fired" carry weight. **Noticed by** every radar in reach |
| WM34 | **Whom it is laid to** [O, card `wm-laid-to`: "By what was seen, with suspicion, else nobody"; the rest A] | **By what was seen.** A faction that saw the launch (WM33) lays it to the colony. One that did not, but knows the colony holds such missiles (her, or a silo, WM1 and WM17), lays it to the colony **by suspicion**, said so in its letter. One that knows of nobody's missiles lays it to **nobody**: it is struck, it grieves, and it does not turn hostile to the colony. **That changes built behaviour**: `StartWar` turns every struck faction hostile today [C], and will ask who saw the launch once this is built. Nothing is ever laid to a third faction that did not fire [A]: honest data never frames the innocent | **Lets** an unseen strike be truly unseen. **Stops** a strike from nowhere being laid to the colony by magic. **Noticed by** the struck faction, and by everyone it tells |
| WM35 | **What every other faction thinks** [A; I for the taboo, its source not opened] | A strike laid to the colony books in the trust ledger: the struck faction's trust -15 for a plain warhead, -40 for a nuclear one [A]; every other faction that has met the colony hears a fifth of it (DS7's rule [C]). **The first nuclear strike of a game** costs a further -20 with every faction that hears of it [A], once: the long refusal to use such arms is a real restraint between states [I] | **Stops** the last resort being used lightly, by its price and never by a rule. **Noticed by** every faction, through trust |
| WM36 | **The struck faction's answer** [C for the parts; A] | The strike is a wrong in its ledger (FA12), with a shelf life of five years for a nuclear strike and one for a plain one [A], so its attack plans name it as their cause ("for Kessel"), and its war tension with the colony gains through the losses part (WA2's old losses, when a town is destroyed). It may declare war of ours on the colony (WA7, behind its setting). **It never adds a raid**: the storyteller sends threats; this gives them a cause | **Lets** a strike be answered for years. **Noticed by** its plans, its letters, the war list |
| WM37 | **A region's lost harvests** [A; C for the economy] | A town of the living economy under a plume's fallout loses its farm output for as long as the ground stays hot by fallout's own figures [A: fallout's slice 3, food and water, is not built], so its prices rise, its neighbours sell to it, and the hardship verdict (`LivingEconomy.Hardship` [C]) may follow. All from where the plume fell | **Lets** a strike reach beyond its town honestly. **Noticed by** prices, the Ledger, every caravan that trades there |
| WM38 | **She has shown herself** [A; C for the loud moment] | Firing is a position fact for everyone who saw the launch (WM33), so **she is found by them for a day**, and deters them not at all (WM8) until she has slipped away. Her emptied tubes are known only to those who learn it | **Changes** the hour after a launch into an escape, as the hub's SB49 says |

### Other factions' boats, by the vehicle rule

| Mechanic | Their boat at sea, against us | One at a town we attack | One we capture |
| --- | --- | --- | --- |
| What a faction knows (WM1 to WM7) | The colony knows of it by the same ways (WM7) | Seen at its berth by our recon satellite | We know all of it, and its owners know we have it |
| Deterrence (WM8 to WM14) | It deters the colony's own declarations, by the same rule, once such boats exist (SB58) | At its berth it deters nothing | Ours, and it deters as ours |
| Tube treaties (WM15 to WM20) | The same bind holds its faction | — | A captured boat's tubes count for the colony at once |
| Their water (WM21 to WM25) | Our coastal homes keep the same watch on our water (WM22), and challenge it | — | — |
| Port calls (WM26 to WM31) | Not modelled: another faction's boat calling at its friends' towns is world news only [A] | — | — |
| After a strike (WM32 to WM38) | Laid by what our radars saw; SB61 (whether others ever fire on the player) stays open on the owner's word | — | — |

## As built: what each faction knows (WM1 to WM7, 29 Dec 2026)

D'thorga Framework 0.970.0, Signals and Society 0.581.0 and Submarines 0.37.0 (slice sub-wm-s1). **Every figure is authored [A].**

- **It counts anything with a bay that can take a strike load**, by asking its launch points: her tubes and a strike silo alike, loaded or not. WM16, WM17 and
  WM34 need silos known as well, so the kit half (`KnownArms`, in the Framework's world part) names no submarine. Her window's list is this mod's.
- **WM1: that she exists** is a fact of a way of its own, `PhobosFramework_WayArmsKnown`, that never ends and is forgotten only when she is destroyed. It holds how many
  launchers they know of, what they know is in them, and **apart from that, the part of it the colony can tell they know**. What a silent satellite counted never shows in the
  list, even after a ping gives that faction away. What was learned while she was built (a visitor's word, a picture) counts too. A guess from the steel she bought does not.
- **WM2: the ways built** are heard at sea (over the world map, and by a listening array on a map), found by a ping, seen at sea by their people, her radar heard, her picture
  taken at home, and word carried home by raiders who got away, from her home or from wherever they met her. **Seen in port, a launch seen, told by treaty and learned by
  holding her come with the slices that make them happen.**
- **WM3: where she is** ends by itself: six hours for a hearing, a fix, a sighting, a ping or her radar; five days for a picture (the satellites' own `freshDays`).
  **A later picture with no boat in it takes the older one back** [A]: her berth is empty, or a roof is over it.
- **WM4: found** is one question, `KnownArms.Found`: a fact of where she is, or knowing of her while she lies at home. Each faction counts only its own facts.
- **WM5: the list** says each faction once, by the newest way that showed itself, with how long ago. It is empty for a boat nobody has shown they know of, and says that others may know.
- **WM6: cost.** Nothing between events. A hearing repeated by the hour writes nothing new. The window asks for its list twice a second while it is open.
- **WM7: their boats** go through the same calls: the colony learns of another faction's boat at sea as they learn of hers. No such boat sails yet (sub-s11.3), so that half has
  only its rule tests.

**Added since:** a visitor who passes her once she is finished tells their people too (the owner's card `wm-visitor-berth`, 29 Dec 2026, "Yes, as while she is built"; Framework 0.981.0).
**A strike silo is seen by visitors the same way** [A], since it is learned of in all the same ways.

**In play:** test rows 3345 to 3347. In the debug menu, **Missile boats: what each side knows of the selected** writes the truth to the log, silent listeners included.

## As built: deterrence (WM8 to WM14, 29 Dec 2026)

Signals and Society 0.584.0 and Submarines 0.38.0 (slice sub-wm-s2). **Every figure is authored [A].**

- **Where each half lives.** Signals and Society's war tension asks `Deterrents`, which any mod may add to with `Deterrents.Add`; the boat's half, `HerDeterrence`, is this mod's.
  The rule itself (`DeterrenceRule`) is game-free, with tests. Neither half names the other's things: a next mod's bomber force would add itself the same way.
- **WM8, asked now and never kept.** Whether a side is held back is worked out when it is asked: at the quadrum's turn, and twice a second while the tensions window is open. So a
  boat found, or home, holds nobody from that moment (WM14), and a second boat closes the gap by being asked too.
- **WM9: hope.** `deterredHopeMargin` 2.0 beside `hopeMargin` 1.25, for whoever would begin a war on the colony **or on a client state of the colony's** (DS4). Only the side that
  would have begun it is asked.
- **WM10: who.** Not an ally, and one the colony could treat with. Its reach test reads the longest strike missile her tubes take, her first depth's floor, and the sea tiles deep
  enough for it, sampled evenly to about 6,000 on any world, so its error is about ten tiles on the largest. It is kept until the side's number of towns changes.
- **WM12: the live line** stands under the pair's row in **Tensions between neighbours**, only for a side the colony can tell knows of her. It has a third wording, for a side that
  has learned her tubes are empty. **Where she holds back a side that has shown nothing, the row's standing does not say so**: its words now read that the stronger may have a
  reason of its own to hold back.
- **WM13: arms** is a seventh part with a column of its own; Pact, which had no column, has one now. A boat known to be empty worries them half as much [A], since tubes can be
  filled. **The rule that goodwill falls each quadrum past half does not touch the colony's own pairs** [C: `WarTensions`], so the row's words on goodwill come to nothing here.
- **A side that had warned the colony of war**, and is held back when the quadrum turns, says so by a notice and in the radio log. It warns again if she is found and nothing else has
  changed.

**Added since:** a strike silo a side knows of, within reach of a town of theirs from where it stands, gives the same arms part, never twice (the owner's card `wm-silo-arms`, 29 Dec 2026, "Yes, the
same part"; Signals and Society 0.593.0). It still deters nobody: WM8 asks for something at sea.

**What it does not do yet:** no other faction's boats
sail, so they deter nobody (sub-s11.3); the rule takes any power's.

**In play:** test rows 3350 to 3352.

## As built: after a strike (WM32 to WM38, 29 Dec 2026)

Framework 0.973.0, Signals and Society 0.587.0 and Submarines 0.39.0 (slice sub-wm-s3). **Every figure is authored [A]** unless a line says otherwise.

- **Where each part lives.** The Framework's world part says who saw a launch (`LaunchWitnesses`), whom a strike is laid to (`StrikeBlame`) and where fallout lies over the
  world (`WorldFallout`), for a silo's missile and a boat's alike. Signals and Society books the trust and spoils the harvests. The three rules (`LaunchSightRule`,
  `WorldFalloutRule`, the economy's cause) are game-free, with tests.
- **WM33: who sees it.** Any side's missile is asked the same.
  - **Radars**: a town's own (3, 5 or 9 tiles) and the radar stations' (10), by the radar's own sums. The whole missile is 3 m² while its motor burns, two minutes, and its warhead
    0.1 m² after. A radar that sees any part of a ballistic flight can work back to where it began, as early warning radars do, so **a radar at the target counts**. A cruise
    missile turns and flies low: it gives its launch away only within 2 tiles of it.
  - **Listeners**: whoever hears the launch itself (180 dB) by the finding sums. One listener's bearing alone would not place her; that it does here is a simplification.
  - **Town radars count whether or not enemy skies are switched on**, since the towns have them either way; the stations stand only where that setting has placed them.
  - A witness learns at the launch, minutes before its radar would have seen a warhead come down.
- **WM34: whom it is laid to**, by what the struck side knows as it lands. By suspicion where it knows of **any** silo or boat of the colony's. Laid to nobody, no war begins and no
  goodwill or trust is lost with them. A decoy follows the same rule.
- **WM35: trust.** Missiles on one faction within a day are one strike, however many. **Where the struck side names nobody, the others who saw it leave still think less of the colony**,
  each by its own fifth. A high burst counts as nuclear: its load is a small fission device. The first nuclear strike is counted when somebody first hears of one.
- **WM36: the ledger** keeps the place's name, since the place may be gone. Two reasons for an attack read it: 3 for 60 days, 5 for 300 days, against 2 for a robbery. A town destroyed
  goes on the wars' ledger of losses too, where war tension reads it.
- **WM37: fallout over the world.** The struck tile has the open map's own rate (1.5 Gy an hour in its first hour), the tiles beside it three tenths, and a plume runs downwind 6 tiles,
  falling to a third each 1.5 tiles; the wind is the prevailing one for the latitude, or the open map's own. **A farm loses everything at 10 mGy an hour, nothing at 10 µGy, and
  by tenths between**: the struck town's fields are lost whole for about three days, two thirds for a season's worth, and are clean after fourteen years; three tiles downwind they are clean after
  about a hundred days. It needs D'thorga Medical's radiation, as fallout on a map does.
- **InterRim Ballistic Missile's and Rimatomics' bursts lay it too**, through the sky blackout their tie-ins already tell of. Who fired those is not known to us, so they are laid to nobody by us.
- **WM38** is the fact of WM33: found for a day, she holds nobody back.

**Limits:** an open map made later beside a strike does not have the world's fallout on it, and the colony's crop insurance does not pay for it; an ally's town that
[reports flights](../radio/radio-framework-design.md) does not count as a witness; a town struck on an open map and lost by battle is not noted as destroyed by the strike.

**In play:** test rows 3354 to 3357.

## As built: their water (WM21 to WM25, 29 Dec 2026)

Framework 0.974.0, Signals and Society 0.589.0 and Submarines 0.40.0 (slice sub-wm-s4). **Every figure is authored [A]** unless a line says otherwise.

- **Where each part lives.** The rule (`ForeignWaterRule`), whose water a tile is (`ForeignWaters`) and the coast's ears (`ShoreWatch`) are the Framework's world part's, for any side's boat.
  What becomes of a boat that is caught (`WaterCases`) is the vehicle part's, which knows how she is. Trust, the radio log and the paper are Signals and Society's.
- **WM21: any boat that dives**, not only the missile boat. A passage treaty, an alliance or being a client state's overlord opens the water to her.
- **WM22: the watch.** The town whose water it is must stand on the coast itself; a town inland that only holds the shore keeps none. Its array lies half a tile nearer than the town. **A fault was
  found on the way**: a vessel's own noise was counted into the noise that hides her, so with a gain below the threshold (10 against 14 here) nobody could ever be heard; it no longer is, for
  any listener. By the sums, every hull of ours is 130 dB at her best speed, so a town hears a fast boat in a fairly calm sea and never a slow one.
  - A boat on the surface near a town is seen from the shore, and those who see her learn of her in silence.
  - Any listener of theirs counts, a boat of theirs too. Coasters are heard as before and never challenged.
- **WM23: the stages**, by the hour, a little after the finding sums. One case for each convoy and side.
  - **Seen out** as soon as she has left, or when the 12 hours are up and she lies on the surface able to go. **Still under** when they are up: the same trust, and a new challenge when they hear
    her again.
  - **Held** only when she lies on the surface, can neither sail nor dive, and nobody claimed distress; or when the player chose to wait for them. She is moved to the nearest coastal
    town of theirs at once: the days she is held stand for the tow.
  - **She stays the convoy she is** [A], on the town's tile, so her people, cargo and the save need nothing new. No order moves her, her buttons are greyed with the reason, and the storyteller
    does not pick her. The hosts keep her people fed.
  - **They learn** her tubes and the loads in them and in her hold. That grows old once she has been home, where her loads may be changed; that they know of her does not.
  - The town falls or changes hands: she is free. **War breaks out: her people slip her out by night** [A; O: "She slips out", card `wm-held-war`, 29 Dec 2026].
    The card also offered that they keep her until peace, or send her out with a day's safe conduct; the owner kept it as built.
- **WM24: distress** is believed by what her plant shows: a reserve too low to dive on, water or holes, fire, or no way to move. She must be on the surface. It costs nothing at all.
- **WM25: the wrong** is kept a year with the town's name; a plan of attack or a raid's letter may name it.
- **An enemy** challenges nobody: it lets her know that she was heard, and does no more until boats of theirs sail.

**Limits:** only the colony's boats are challenged, since no other side's dives in anyone's water yet; the news is the colony's own log and paper, not the other factions' (generation 2).

**In play:** test rows 3358 to 3362.

## As built: port calls (WM26 to WM31, 29 Dec 2026)

Framework 0.980.0 and Signals and Society 0.592.0 (slice sub-wm-s5). **Every figure is authored [A]** unless a line says otherwise.

- **Where each part lives.** The rule (`PortCallRule`), the calls (`PortCalls`) and the orders on a town (`PortCallOrders`) are the Framework's world part's; her own mod needed nothing. The news and
  the town's memory are Signals and Society's (`PortNews`). A boat counts by what her tubes can take, whoever built her.
- **WM26: a call** is the game's own visit, by whatever menu or button. She must lie on the surface at the quay. A boat held at a port (WM23) makes no call, nor when
  she is given back there, until she has sailed and come again.
- **WM27: seen**, as she comes in and every hour she lies there: that she exists, her tubes, and where she is for 24 hours after the last. One that is turned away and lies at the quay all the
  same is seen too. Other factions learn nothing by it yet (generation 2).
- **WM28: 5 goodwill once in 60 days for each town.** A client's loyalty reads its goodwill, so a call counts there; there is no separate count of visits to add to. The town keeps the day in its past.
- **WM29: the question is asked before she arrives** [A], from the town's menu or at its quay, and the answer goes to the whole faction. It holds until she has been home. To have said nothing may be
  put right later by declaring.
- **WM30: a faction minds, not a single town** [A], since each of the three reasons is the faction's: a place of theirs struck by anyone's nuclear warhead; a town they hold now under the
  plume of a burst elsewhere; a primary ideoligion with the meme `NaturePrimacy` [C: read with `query-defs.py`]. **The first two last while the fallout still spoils a harvest there** (the
  owner's card `wm-port-memory`, 29 Dec 2026, "While the fallout lasts"; Framework 0.981.1, for good before it): about 857 days where it burst, weeks at the plume's far end. So a burst that
  laid no fallout, a high one or any with fallout or radiation off for strikes, closes no port [A: the agent's reading of that answer]. What they know of her loads by other ways counts as if declared.
- **WM31: refused** by one check behind every kind of visit, so no order of ours or of another mod's gets round it. Nothing else follows. The news tells a refusal when the answer is given.

**Limits:** another faction's boats call nowhere, since none sail; bursts from before Framework 0.973.0 are not remembered.

**In play:** test rows 3363 to 3366, and 3457.

## As built: treaties that count tubes (WM15 to WM20, 29 Dec 2026)

Framework 0.981.0, Signals and Society 0.593.0 and Submarines 0.41.0 (slice sub-wm-s6). **Every figure is authored [A]** unless a line says otherwise.

- **Where each part lives.** The rule (`LauncherLimitRule`), the count and the judging (`LauncherLimits`) and the sealing (`BaySealWork`) are the Framework's world part's, for a silo's bay and a
  boat's tube alike. What a breach costs, the number proposed and the alert are Signals and Society's (`LauncherTreaties`). The list of her tubes is her own mod's (`TubeList`).
- **WM15: the number** is picked before the term: from none to 8 more than are held, in steps where many are. **Each one of room asks 2 more trust** [O, card `wm-limit-number`: "Yes, up to 8 more"]. A number below what is
  held gives **15 days to come down**; then the partner is told the count again and judges it. The same count binds whichever side a treaty names, so another faction's treaty would hold them alike.
- **WM16: what counts** is a bay that is open or not yet sealed. A captured boat's tubes count at once.
- **WM17: told by treaty** gives each thing's number of launchers and nothing of the loads. **Its place needs no fact of its own**: a berth and a silo don't move, and whoever knows of one knows where it
  is (WM4). Where she is at sea is never told.
- **WM18: the partner judges when it learns something**, through the one door every way of learning has (`KnownArms.Learn`), so a picture, a launch seen, a visit in port and a boat held all count.
  - **A miscount is no breach** [A]. Where the partner adds up more than the number from sightings of different days, and the true count is within it, it is shown the truth and is satisfied, as SALT's
    Standing Consultative Commission settled such questions [unverified: from memory].
  - **Roofs**: those standing at the signing are kept, a bit a cell. A new built roof is concealment only where it is what hides a counted launcher from the partner's own picture. Rock overhead, smoke, the
    dark and deep water are not.
  - **Blinding** the partner's satellite is a breach at the pass it blinds. **The dazzler spares treaty partners until it is told otherwise** [O, card `wm-blind-partner`: "Leave it alone until told"], so no machine breaks the
    colony's word by itself.
  - A breach ends the treaty as a break of the colony's, at DS7's own cost.
  - **A tube opened in silence** is found by the first look that counts her hatches, even where another was sealed for it, since welded ones show. Telling the partner of one opening tells them the
    whole count, so it owns up to any before it [A].
- **WM19: sealing** takes 50 steel and 8,000 work at Construction 6, by the jobs that fit an upgrade; opening takes the work alone. A tube is worked from beside her, so on a map and not under water. Opening
  with a treaty in force asks: tell them, which needs a desk that reaches them and room under the number, or say nothing, which is a breach once they see it.
- **WM20: the arms part** is nothing from the hour of the signing, the days to come down included.
- **Deterrence is otherwise unchanged**: she still holds back whoever can't find her, a treaty partner too. A boat known to have no open tube counts as unarmed (WM11).

**Limits:** no other faction proposes such a treaty or signs one with a third, since none has launchers of its own yet (SB58, SB61); a home map the colony settles after the signing has no roofs noted, so none
there is ever a breach; the seal and open buttons show the game's own forbid marks until ours are drawn.

- **Visitors and silos** came with this slice, on two cards the owner answered the same day: see the lines "Added since" under who knows of her, and under deterrence.

**In play:** test rows 3367 to 3372, 3392 and 3393.

## Settings with their risk

Grades are the agent's proposals until the owner confirms them (the shared rule: a behaviour that puts the player's things or people
at risk has its own setting, on unless the risk is high).

| Behaviour | What can be lost, and how it is seen coming | Grade [A] | Setting |
| --- | --- | --- | --- |
| Deterrence (WM8 to WM14) | Nothing: it only makes wars on the colony less likely | None | None |
| Arms worry (WM13) | A little more war tension with factions that are not friends; any war on the colony stays behind the built setting **Factions may declare war on the colony** | Low | None of its own; that setting covers it |
| Held in another's water (WM23) | Her and her crew for days, and some trust; warned by the challenge, avoided by leaving | Moderate | **Boats can be held in others' water**, on (the hub's row) |
| A tube treaty's breach (WM18) | Trust, and only by the player's own act after signing | Low | None: the treaty is the player's choice |
| Ports that refuse (WM30) | A visit; nothing taken | None | None |
| Whom a strike is laid to (WM34) | Nothing of the player's beyond what striking already costs | None | None |

**One new setting** (Framework 0.974.0; the owner kept holding, card `wm-held`): **Boats can be held in others' water** (Moderate, on), in D'thorga Framework's settings
under Territory, beside **Crossing others' land is slower**. The owner is told of it in the reply that delivers it.

## Cost to run

Stated before anything is built [A]; nothing is measured. Each row is to be recorded with `perf.py` on the owner's colony, after asking
them, once built.

| Work | How often |
| --- | --- |
| Knowledge of her (WM1 to WM3) | Written on events: a picture, a hearing, a call, a launch, a treaty signed |
| Found or unfound (WM4) | One look over a faction's facts on her, when deterrence is read |
| Deterrence (WM8 to WM12) | Once a quadrum, where tension and hope are already worked out: for each faction, one ask of the kit and one reach test cached for the session |
| Arms worry (WM13) | A seventh part in the same quadrum's tension pass |
| Tube treaty checks (WM18) | At each picture by the partner's satellite, which already runs; at each dazzle, which already runs |
| Coastal watch (WM22) | Once a game hour with the finding sums: one array read per vessel at sea for the tile's holder; only a vessel inside someone's water asks that town's listener |
| Port calls (WM26 to WM31) | On arrival, and when the visit's button is drawn |
| After a strike (WM33 to WM37) | Once, at launch and at arrival |
| No boat of hers exists | **Nothing** |

## Saves and removal

- **Safe to add**: nothing happens until she exists, or a silo does.
- **Saved**: nothing new beyond the kit's facts (already saved as plain numbers [C]), the treaty in the war store (as DS14 [C]), the
  ledger entries (as DS6 [C]) and a held boat's days left, on her world object [A].
- **Removal**: the kit keeps a fact whose way is gone as a word, untouched [C: the kit's `way` is a defName kept as a string]; a treaty
  whose kind is gone is dropped at load with a line in the log [A]; a held boat with the mod gone is the hub's rule for her ledger
  (her people set ashore).

## What a next game would need

The rules are game-free: found or unfound over a knowledge store, the deterred hope margin, a count of launchers against a limit, the
stages of an incident at sea, a refusal from a town's facts, and attribution by who saw. A next game supplies its own knowers and
ways of learning, its own idea of a faction's water, its own launchers and its own strike. Only the hooks (a satellite's picture, a
caravan's visit, the game's goodwill) are RimWorld's.

## The order of slices [A]

1. **What each faction knows** (WM1 to WM7): the new ways of learning and her window's list. Nothing else works without it.
2. **Deterrence** (WM8 to WM14), as the owner answered `wm-deter-where`, `wm-empty-boat`, `wm-deter-shown` and `wm-arms-tension`.
3. **After a strike** (WM32 to WM38), as the owner answered `wm-laid-to`: it changes built behaviour, so it goes before the treaties
   that read it.
4. **Their water** (WM21 to WM25), as the owner answered `wm-dived-water` and `wm-held`, with the one setting.
5. **Port calls** (WM26 to WM31), as the owner answered `wm-refuse-why`.
6. **Tube treaties** (WM15 to WM20), as the owner answered `wm-what-counts`, `wm-roofs` and `wm-treaty-gives`.

## The cards

**The owner answered the first eight on 18 Dec 2026**, in D'thorga Companion; every option offered is kept here. Six went as the agent
leaned; on how deterrence is shown, and on dived passage, the owner chose otherwise. Three more were put the same day, for questions
the record had named without a card; they wait in `config/decisions.json`.

| Card | The question | Options | Lean [A] | The owner chose [O] |
| --- | --- | --- | --- | --- |
| `wm-deter-where` | Where does deterrence bite? | On hope: a deterred faction needs twice the colony's strength to declare; a part of war tension lowering it; both | On hope | **"On hope: they need twice your strength"** |
| `wm-empty-boat` | Does a boat with no strike load deter? | By what they know: assumed armed until they learn otherwise; only while a strike load is really aboard | By what they know | **"By what they know: assumed armed"** |
| `wm-deter-shown` | How is deterrence shown? | A line that does not change when a hunter holds her; a live line that does; not shown | Does not change | **"A live line"**: against the lean (WM12) |
| `wm-arms-tension` | Does knowing of her raise tension with those who are not friends? | Yes, a small part, arms, up to 0.1; no | Yes | **"Yes, a small part named arms, up to 0.1"** |
| `wm-what-counts` | What does a tube treaty count? | Every bay that can take a strike load, loaded or not; only loaded bays; only her tubes | Every bay | **"Every bay that can take a strike load, loaded or not"** |
| `wm-roofs` | Is a roof over a counted bay concealment? | A roof built after signing is; any roof is; roofs never are, only dazzling | After signing | **"A roof built after signing is"** |
| `wm-dived-water` | Is being dived in another's water a breach? | Yes, unless allied; yes, unless a passage treaty; always | Unless allied | **"Yes, unless a passage treaty"**: against the lean (WM21) |
| `wm-laid-to` | Whom is a strike laid to? | By what was seen, with suspicion, else nobody; always the colony, as built | By what was seen | **"By what was seen, with suspicion, else nobody"** |

**Put later the same day**, for questions the record had named without a card, **and answered by the owner on 18 Dec 2026**:

| Card | The question | Options | Lean [A] | The owner chose [O] |
| --- | --- | --- | --- | --- |
| `wm-held` | What is it for her to be held in another's water? | She waits at their nearest port, her people aboard, and is returned in days at a cost in trust; taken as a prize unless goodwill is high; never held, only seen out | Waits at their port, returned | **"She waits at their port and is returned"** |
| `wm-refuse-why` | What makes a town refuse nuclear-armed ships? | Its faction struck by a nuclear warhead, a plume's fallout on its towns, or a faith of nature primacy; its faith only; only a faction the colony itself struck | Struck, fallout or faith | **"Struck, under fallout, or a faith of nature primacy"** |
| `wm-treaty-gives` | What does the colony gain from a tube treaty? | The arms part of tension lifted with the partner, and trust when kept; trust only; also goodwill each year it runs | Arms part lifted, and trust | **"The arms part lifted, and trust when kept"** |

**Asked on 29 Dec 2026, of things already built, and answered by the owner the same day:**

| Card | The question | Options | Lean [A] | The owner chose [O] |
| --- | --- | --- | --- | --- |
| `wm-held-war` | If war breaks out with a faction while it holds a boat of yours at its port, what becomes of her? | She slips out, as built; they keep her until peace; they send her out with a day's safe conduct | She slips out | **"She slips out"**: as built in `sub-wm-s4`, so nothing changes |
| `wm-visitor-berth` | Should a visitor who walks past her at her berth, once she is finished, tell their people of her? | Yes, as while she is built; no, only while she is built | Yes | **"Yes, as while she is built"**: built with slice `sub-wm-s6` (Framework 0.981.0) |
| `wm-silo-arms` | Should a strike silo that neighbours know of make them uneasy too, as a missile boat does? | Yes, the same part, never twice; no, only her | Yes | **"Yes, the same part"**: built with slice `sub-wm-s6` (Signals and Society 0.593.0) |
| `wm-port-memory` | How long does a faction that was struck by a nuclear warhead keep its ports closed to ships with nuclear arms? | For good; for ten years; while the fallout lasts | For good | **"While the fallout lasts"**: against the lean (WM30; Framework 0.981.1) |
| `wm-limit-number` | In a launcher limit treaty, may the number be higher than what you hold now? | Yes, up to 8 more, each launcher of room asking 2 more of their trust; no, what I hold or fewer, so the treaty is always a real limit; any number, a slider with no top | Yes, up to 8 more | **"Yes, up to 8 more"**: as built in `sub-wm-s6`, so nothing changes (WM15) |
| `wm-blind-partner` | What should your satellite dazzler do with the satellite of a faction that checks your launchers under a treaty? | Leave it alone until told, by its button Blind treaty partners; blind it if they are hostile, so a hostile partner's first pass breaks the treaty; never blind it, with no button | Leave it alone until told | **"Leave it alone until told"**: as built in `sub-wm-s6`, so nothing changes (WM18) |

The rest of the rows' open figures (the trust weights of WM23 and WM35, the ten days, the goodwill of a call) are starting values to be
tried in play, as slice 6's were, and are not cards.

## Who chose what

- **The owner:** the boat herself and every choice in [the hub](../boats-and-submarines/strategic-submarine.md#who-chose-what); **deterrence only at sea and
  unfound** (by card, 15 Dec 2026); coastal water 2 tiles (card T6, 15 Dec 2026); passage with no toll (`passage-toll`, 17 Dec 2026);
  a strike at anyone, as an act of war (`tb-fire-at-whom`, 17 Dec 2026); honest data, not dice (9 Dec 2026); parallels from real
  history (15 Dec 2026); the storyteller never overridden (6 Dec 2026); every submarine mechanic designed for enemy boats (10 Nov 2026).
- **The owner, by card, 18 Dec 2026:** deterrence on hope; an empty boat deters by what they know; deterrence shown as a live line;
  the arms part of tension; every bay that can take a strike load counts; a roof built after signing is concealment; dived in
  another's water a breach unless a passage treaty; a strike laid by what was seen, with suspicion, else nobody; held in another's
  water, she waits at their port and is returned; a port refuses when struck, under fallout, or of a faith of nature primacy; a tube
  treaty lifts the arms part of tension and books trust when kept.
- **The owner, by card, 29 Dec 2026:** a treaty's number may be up to 8 more than is held, each one of room asking 2 more trust
  (`wm-limit-number`); the dazzler leaves a treaty partner's satellite alone until told (`wm-blind-partner`). Both as built.
- **The agent, for the owner to revise:** everything marked [A]: the two kinds of knowing, the new ways and their shelf lives, found at
  her berth, the colony's list; the deterred hope margin of 2.0, who can be deterred, the arms part of 0.1; the launcher limit, its lines,
  the count, the data exchange, sealing; the coastal watch's figures, the stages, the 12 hours, the trust weights, the ten days and their
  goodwill steps, the apology and the payment; the port call's goodwill, the question at a call, the reasons a port refuses; who saw a
  launch, attribution and its suspicion, the strike's trust weights and the first-use cost, the shelf lives of a strike's wrong; the
  setting and every risk grade.

## Limits and unknowns

- **Nothing here is measured in the running game.**
- **The recon camera pictures her as it pictures a great work being built** (more than a quarter of her under no roof, no thick smoke over her middle, and not under water): built with WM2.
- **A town's radio news reaching other factions** is generation 2 (FA27), so port calls and incidents are known only to the faction
  involved until then.
- **The parallels are our reading**; the sources below say which pages were opened and which were only seen in search results.

## Sources

Read on 18 Dec 2026 by a research agent of this session. Several primary sites refused automated fetches: state.gov's treaty pages,
legislation.govt.nz, nzlii, nzhistory and Te Ara. Where that happened, a mirror or a secondary source was used and is named.
**Secondary** marks Wikipedia and similar pages, used as pointers only. **Unverified** marks what no opened page confirmed. Nothing here
implies that any of these authors or bodies endorses our design.

- **SALT I** (1972): the US State Department's Office of the Historian, [FRUS 1969–76 vol. XXXII, doc. 318](https://history.state.gov/historicaldocuments/frus1969-76v32/d318)
  and [doc. 336](https://history.state.gov/historicaldocuments/frus1969-76v32/d336); the treaty text in the
  [UN Treaty Series, vol. 944](https://treaties.un.org/doc/Publication/UNTS/Volume%20944/volume-944-I-13445-English.pdf), mirrored by the
  [Federation of American Scientists](https://nuke.fas.org/control/salt1/text/salt1.htm) and the [Nuclear Threat Initiative](https://www.nti.org/media/documents/salt_1.pdf).
  Article V's wording was seen in the texts, and SALT II's Article XV repeats it.
- **SALT II** (1979, never ratified): the text at the [Federation of American Scientists](https://nuke.fas.org/control/salt2/text/salt2-2.htm)
  and the [Nuclear Threat Initiative](https://media.nti.org/documents/salt_2.pdf): Article II's agreed statements (the counting rule),
  Article VI (when a launcher counts), Article XV (verification). Its "functionally related observable differences" were for aircraft,
  not submarines.
- **START I and New START**: the Arms Control Association, [START I at a glance](https://www.armscontrol.org/factsheets/start-i-glance),
  [New START at a glance](https://www.armscontrol.org/factsheets/new-start-glance),
  ["Pentagon sets numbers for New START"](https://www.armscontrol.org/act/2014-05/pentagon-sets-numbers-new-start) (the Ohio tubes),
  ["New START expires"](https://www.armscontrol.org/act/2026-03/news/new-start-expires-us-urges-modernized-treaty); the US Department of
  Defense, [New START unilateral statements](https://www.acq.osd.mil/asda/ssipm/sdc/tc/nst/NSTUnilateralStatements.html); Pavel Podvig,
  [Russian Forces](https://russianforces.org/blog/2018/04/new_start_controversies.shtml) (Russia's dispute of the conversions; secondary);
  [Al Jazeera, 11 Feb 2026](https://www.aljazeera.com/news/2026/2/11/russia-says-it-will-stick-to-limits-of-expired-nuclear-treaty-if-us).
- **Bastions and the Maritime Strategy**: Marine Corps University Press, [*Journal of Advanced Military Studies*, "The Russian Northern Fleet
  bastion revisited"](https://www.usmcu.edu/Outreach/Marine-Corps-University-Press/MCU-Journal/JAMS-Special-Issue-2025/Russian-Northern-Fleet-Bastion-Revisited/);
  [NATO Review, 24 Mar 2017](https://www.nato.int/docu/review/articles/2017/03/24/50-years-ago-the-origins-of-nato-concerns-about-the-threat-of-russian-strategic-nuclear-submarines/index.html);
  US Naval Institute *Proceedings*, ["No bastions for the bear"](https://www.usni.org/magazines/proceedings/1984-04/no-bastions-bear-prize-essay-1984)
  (1984) and [round 2](https://www.usni.org/magazines/proceedings/1985/april/no-bastions-bear-round-2) (1985); CNA,
  [the Maritime Strategy's history](https://www.cna.org/reports/2011/D0026419.A1.pdf); the Naval History and Heritage Command,
  [US Navy capstone strategies 1981–1990](https://www.history.navy.mil/research/library/online-reading-room/title-list-alphabetically/u/us-navy-capstone-strategies-concepts-1981-1990.html);
  [Wikipedia, Bastion (naval)](https://en.wikipedia.org/wiki/Bastion_(naval)) (secondary).
- **Continuous at-sea deterrence**: the House of Commons Library, [CDP 2019-0083](https://commonslibrary.parliament.uk/research-briefings/cdp-2019-0083/);
  [Hansard, written answers, 27 Nov 1989](https://api.parliament.uk/historic-hansard/written-answers/1989/nov/27/trident) (four boats);
  the UK Government, [Integrated Review 2021: the nuclear deterrent](https://www.gov.uk/guidance/integrated-review-of-security-defence-development-and-foreign-policy-2021-nuclear-deterrent);
  the US Navy, [fleet ballistic missile submarines fact file](https://www.navy.mil/Resources/Fact-Files/Display-FactFiles/Article/2169580/fleet-ballistic-missile-submarines-ssbn/)
  (77 days at sea, 35 in port; the 70% is our arithmetic, and a [US Air Force article](https://www.af.mil/News/Features/Display/Article/143205/trident-submariners-conduct-strategic-deterrence-missions/)
  gives the same); the Federation of American Scientists on [loaded tubes under New START](https://fas.org/?p=8127). The Soviet share
  at sea, often given as low, is **unverified**.
- **Port calls**: [New Zealand History, "USS Buchanan refused entry"](https://nzhistory.govt.nz/page/uss-buchanan-refused-entry-new-zealand)
  (search result only: the page refused the fetch); [*Christian Science Monitor*, 6 Feb 1985](https://csmonitor.com/1985/0206/ozus1.html);
  the CIA's [reading room file on ANZUS](https://www.cia.gov/readingroom/node/1869291); [New Zealand Nuclear Free Zone, Disarmament, and
  Arms Control Act 1987](https://legislation.govt.nz/act/public/1987/86/en/latest/) (its sections 9 and 11 **unverified**: the page
  refused the fetch); the Arms Control Association, [the Presidential Nuclear Initiatives](https://www.armscontrol.org/factsheets/pniglance),
  and the [Nuclear Threat Initiative](https://www.nti.org/analysis/articles/presidential-nuclear-initiatives/); Japan's Ministry of Foreign
  Affairs, [the three non-nuclear principles](https://www.mofa.go.jp/policy/un/disarmament/nnp/) and [its 2010 statement](https://www.mofa.go.jp/announce/fm_press/2010/7/0702_01.html);
  the [National Security Archive](https://nsarchive.gwu.edu/node/2258) and [*Japan Times*, 13 Mar 2010](https://info.japantimes.co.jp/weekly/news/nn2010/nn20100313a1.htm)
  (the secret understanding); Hans Kristensen, [the Danish port visit election](https://nukestrat.com/dk/electionprint.htm);
  [*Deseret News*, 8 Jun 1988](https://www.deseret.com/1988/6/8/18768038/denmark-says-nato-ships-with-n-weapons-can-dock);
  [Hansard, 20 Jun 1988](https://api.parliament.uk/historic-hansard/written-answers/1988/jun/20/denmark-nuclear-capable-ships); the Royal
  Australian Navy's Sea Power Centre, [port visits by nuclear-powered vessels](https://seapower.navy.gov.au/sites/default/files/documents/Port%20Visits%20to%20Australia%20by%20Nuclear-Powered%20Vessels%20-%20A%20Historical%20Context.pdf) (2023).
- **Caught in another's water**: [Visit Karlskrona, "U137: Whiskey on the rocks"](https://www.visitkarlskrona.se/en/U137_Whiskey_on_the_rocks);
  [Wikipedia, Swedish submarine incidents](https://en.wikipedia.org/wiki/Swedish_submarine_incidents) (secondary); the Riksdag's
  [1983 Submarine Defence Commission](https://data.riksdagen.se/dokument/GPB385d2) (Hårsfjärden, still contested); [Wikipedia, the
  incident off Kildin Island](https://en.wikipedia.org/wiki/Submarine_incident_off_Kildin_Island) (secondary); the
  [UN Convention on the Law of the Sea](https://www.un.org/depts/los/convention_agreements/texts/unclos/unclos_e.pdf), Articles 3 and 20
  (Article 20 quoted through [unclosdebate.org](https://www.unclosdebate.org/keywords/article-20)). **Unverified**: U 137's captain being
  questioned, and Article 18's leave to stop in distress (from memory, not opened).
- **Finding and trailing**: the US Navy's Commander, Undersea Surveillance, [origins of SOSUS](https://www.csp.navy.mil/cus/About-IUSS/Origins-of-SOSUS/);
  [DOSITS, the Cold War history of SOSUS](https://dosits.org/people-and-sound/history-of-underwater-acoustics/the-cold-war-history-of-the-sound-surveillance-system-sosus);
  the Submarine Force Museum on [Operation Evening Star](https://ussnautilus.org/?p=486), and [Wikipedia, USS Batfish](https://en.wikipedia.org/wiki/USS_Batfish_(SSN-681)) (secondary), which cites Polmar and Moore, *Mid Watch* (2005), as the page gives it, for the 44 days (the book not opened); the CIA's
  [reading room on Holystone](https://www.cia.gov/readingroom/node/1877518); [Wikipedia, Operation Atrina](https://en.wikipedia.org/wiki/Operation_Atrina)
  (secondary; disputed). The hub's "47 days" is on [Wikipedia, USS Lapon](https://en.wikipedia.org/wiki/USS_Lapon_(SSN-661)) with no citation on the sentence, so it is **unverified**.
- **Warning and false alarms**: the Federation of American Scientists on [PAVE PAWS](https://spp.fas.org/military/program/track/pavepaws.htm);
  the Nuclear Threat Initiative, ["When Yeltsin reached for the nuclear briefcase"](https://www.nti.org/analysis/articles/when-yeltsin-reached-for-the-nuclear-briefcase/);
  PBS *Frontline*, [close call](https://www.pbs.org/wgbh/pages/frontline/shows/russia/closecall); [Wikipedia, the 1983 false alarm](https://en.wikipedia.org/wiki/1983_Soviet_nuclear_false_alarm_incident)
  (secondary). How a launch is laid to a nation: **no source found**.
- **The last resort and the camp**: [Wikipedia, Letters of last resort](https://en.wikipedia.org/wiki/Letters_of_last_resort) (secondary)
  and [RUSI](https://www.rusi.org/news-and-comment/in-the-news/letters-last-resort); Historic Environment Scotland's
  [Canmore record of Faslane Peace Camp](https://canmore.org.uk/site/339950/faslane-peace-camp).
- **Named but not opened**, so **unverified** here: Glenn Snyder's "stability-instability paradox" (1965), and Nina Tannenwald's
  "nuclear taboo" (1999, 2007). Both are well known, but neither was read for this record, so WM13 and WM35 rest on our inference.

**Our own records and code**: [the hub](../boats-and-submarines/strategic-submarine.md); [her tubes](strategic-submarine-tubes.md) (`MissileStrikes`,
`NuclearTowns`); [depth, being found and being hit](submarine-finding-and-depth.md) (`SeaFinding`, `FindingRule`); [factions that plan
their attacks](../world/faction-attacks.md) (the knowledge kit, `KnowledgeRule`, `GameComponent_PhobosKnowledge`); [client states, wars and
diplomacy](../world/client-states-wars-diplomacy.md) (`WarTensionRule`, `TreatyRule`); [territories](territories.md) (TE2, PA1 to PA12);
[recon satellites](../space/recon-satellites.md) (RS20, RS22); [her yard](strategic-submarine-yard.md) (YD4, part five); the air defence sites
(`WorldComponent_PhobosSkies`).

**Linked from [signals intelligence](../signals-and-defence/signals-intelligence.md)** (29 Dec 2026, design only): her mast off another coast is a hidden ear (SI15, slice `si-s13`), and being held in others' water, built here, is its price. An intercept laid before a faction is evidence for the launcher treaties (SI38, slice `si-s10`). Slice `si-s5` waited for this record's `sub-wm-s6`, since both change the ways of learning; that is built (Framework 0.981.0).

**Linked from [buying her whole](../boats-and-submarines/strategic-submarine-order.md)** (29 Dec 2026, design only): the seller knows her and her tubes from the start (SO17), her tubes count under a launcher limit treaty from the handover (SO22), and her maker may hear her from farther off (SO19).
