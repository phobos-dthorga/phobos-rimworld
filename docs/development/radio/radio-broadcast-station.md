# A radio station for music and talk (4 Dec 2026)

**Status (30 Dec 2026):** Designed; the station itself is not built. **Built:** recording and posting tapes, which came with care
by mail. **Not built:** hosts, shows, listeners, crews, rival stations and towns' answers. **Waits on:** the owner's go for the
first slice, On the air. The town work it was to follow is built.

**Where it came from:** the owner, 4 Dec 2026: "something I just thought of for Rimworld, is a radio station of the musical and talk-show varieties to provide entertainment! In its most basic form, it'd require a host or hosts at the console(s) in order to
be active but later upgrades, perhaps with something like a persona core, it could man and automate itself ^,==,^ It would provide increased recreational and mood boosts to anyone listening over what may exist in vanilla already, and for military vehicles and
aircraft that do not support entertainment options, they now garner the ability to provide entertainment ^ ^ For factions and their colonies that can listen in, they too get benefits." [O] They asked for research and a record only.

**Its sister record:** [a living region](../world/living-region.md): towns with radios of their own mix, air traffic, and crossfire between enemies. That one decides **who can hear this station and who can ring in**.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in the game's code, our code or the Defs; **[sum]** worked out by hand from our own rules; **[S1] to [S12]** a [source](#sources);
**[unverified]** a real-world claim with no source read in full.

## Read this first

- **A small version exists already**: broadcast evenings ([RN12](../archive/radio-life-on-the-air.md#rn12-broadcast-evenings-0800)). One colonist, two hours, once a day. It is the first rung of this ladder, and stays.
- **The show goes out one way.** A listener needs only a receiver, sends nothing and takes no channel. Our rule says a link is two-way; **this is a deliberate exception**, for the show alone. **A caller's call is an ordinary two-way link**, by the rules we have.
- **No new distances** [O]: VHF and UHF, and so FM, at **1 km a tile**; HF, and so shortwave, at **30 km a tile**.
- **The station needs a kind of recreation of its own.** Counted as "music", a station on all day would make the colony's pianos and harps boring.
- **The number of fans is the heart of it** [O]: the owner's words were "OMG I never thought of fans!".
- **It looks after itself unless you want to look after it** [O]: playlists fill themselves.
- **One thing starts switched off** [A]: enemies learning from your news. Its risk is high.

## What exists today

| What | Where it stands | What it means here |
| --- | --- | --- |
| One colonist with Artistic or Social 6 goes on the air from a radio desk, 17:00 to 22:00, two hours, once a day a map [C] | `RadioEvenings.cs`, `RadioBroadcast` | The first rung. Only people at home with a hand-held in touch may listen; caravans in reach get +3 mood when it ends |
| Other ideoligions' stations, pirate stations, jamming, and our evening as the answer [C] | `RadioPropaganda.cs` | A real station answers them better, and is answered back |
| Passive radar uses towns' transmitters, and our own programme while it is live [C] | `PassiveRadar.cs` | A station on all day makes it work all day. It measures in the radar's 30 km a tile, as built |
| A subpersona keeps the radio watch [C] | `RadioWatch.cs` (RU22) | The second of the owner's three ways to run the station |
| Letters by radio, with postmarks and waiting [C] | [Radio mail](../archive/radio-mail.md) | Fan mail needs no new post |
| Cab stereos give recreation in civil vehicles; **armed vehicles have no slot for one**, by the owner's own card [C] | `LifeAboard.cs`, `notOnMilitary` | This is the gap the owner saw. Their ordinary radio brings the station in, and nothing is bolted on |
| Vanilla Furniture Expanded's radios play music to those near them [C] | `Radio_Industrial`, `Radio_Spacer` | Receivers, where that mod is installed ([RT17](radio-ties-with-other-mods.md#the-rows)) |
| A rec-room receiver and the radio for company were written down and never built [C] | [RE2 and RE6](../archive/radio-everyday-and-radar.md#ideas-recreation-recorded-only) | They are part of this now |

**No mod with a station run by colonists was found** [S12]. Those I could check are receivers or voice packs. I could not read every Workshop page, so this proves little.

### What the game's recreation rules ask of us [C]

- **Only free adult colonists have the need.** Prisoners, slaves, children and other factions' people have none, so a station reaches them by mood, goodwill and events.
- **It falls by about 2.5% an hour.** An hour of an ordinary pastime gives about 36%. Mood suffers below 30% and gains above 70%; between the two it does nothing.
- **Each kind dulls with use**: what is gained is cut by how much of that kind was had lately, until the person is bored of it.
- **A moving caravan gains no recreation** from the game, and a halted one very little. A station is worth most to those who have nothing else.
- **A kind of recreation counts as "available" through a building that carries it**, so the station's kind needs a receiver to build.

## The owner's cards (4 Dec 2026)

Every option as it was offered. **Bold** is the choice.

| Card | Offered | Chosen, in the owner's words |
| --- | --- | --- |
| Where the station lives | A studio and a transmitter (the agent's pick) · Grow it from the radio desk · **Both, as a ladder** | "Both, as a ladder, and when it comes to Ideology at least, we can use its Speakers and the like to enhance things further ^ ^ Like the multi-analyser when it comes to research benches." |
| How people listen | **While working, and sitting down** (the agent's pick) · Background only · Sitting down only | As offered |
| What other factions get | **Goodwill and fans** (the agent's pick) · **Trade through the air** · **Towns that fare better** · **Enemies listen too, with its own setting** | All four, and: "OMG I never thought of fans! Maybe we could have a numerical number somewhere that the player can monitor as it grows or decreases overtime and as we add more features, further things can come from that too." |
| How it runs itself | **Tapes, then a subpersona, then a persona** (the agent's pick) · Straight to a persona core · A persona with a will of its own | "Tapes, subpersona, and persona, all as you mentioned. But when it comes to tapes, we need someway of recording them in an originally designed manner that's fun for the player, as well as archiving, sorting, and maybe even creating a playlist... hmm, what are your thoughts? We can perhaps have the option too of auto-creating playlists for the players who don't want to go through the extra hassle." |

Two directions came afterwards:

- **Distances**: "We should use the same arbitrary distance values we did previously for VHF/UHF and I think, even HF."
- **Callers**: "Regarding the broadcast is one-way, we could still have listeners call-in on any other radios and their frequencies we have setup and are thusly available locally."

## How far it reaches

**[sum]**: FM at 98 MHz over flat ground, with no machine noise, by our plane-earth and horizon rules at 1 km a tile. The field a receiver needs is from ITU-R BS.412-9 [S1]: 48 dBµV/m for mono in the country (here a pocket set), and 34 where there is no interference (here a town with a
good antenna). Figures are rounded and **approximate**; the game would work each link out.

| Transmitter | Pocket set, tiles | A town, tiles | Who it is for |
| --- | --- | --- | --- |
| 10 W on a 10 m mast | 6.5 | 13.5 | The colony and its neighbours |
| 50 W on 20 m | 13 | 28.5 | A district |
| 100 W on 30 m | 19 | 36 | The region |
| 1 kW on 30 m | 28 | 36: the horizon stops it | **Power alone stops paying. Height does not** |
| 1 kW on 100 m | 46.5 | 54.5 | A famous station |
| Shortwave | By the HF tables we ship, at 30 km a tile | The same | The planet, when the band is open |

- **Where you live matters.** The 100 W station on small hills reaches a town at about 45 tiles; from a mountain, about 88. A range in between still blocks it, and [relays](radio-advice-and-relays.md#relays) carry the programme past.
- **An aircraft hears by its height**, as our flight radios already do [C].
- **Medium wave is set aside** [A]. At 1 km a tile it would reach less far by day than FM (ITU-R P.368-10 [S2] gives 300 mV/m at 1 km for 1 kW over a short mast, and it falls from there), for a huge mast and a new set of tables. Its one charm is the long reach at night. Written down
  in case the owner wants it for that.
- **The station has bands of its own** [A]: an FM broadcast band and shortwave broadcast bands. Amateurs may not broadcast or send music in the real world (47 CFR 97.113 [S3]), and it would fill the channels our calls need.

## The rows

### A. The station

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| BR1 | **A broadcast upgrade for the radio desk** [O, the ladder's second rung]. RN12's evening at any hour, for as long as the host likes, and heard by everyone with a receiver. 10 W [A] | **Lets** a young colony have a station. **Stops** the desk being used for calls while it is on the air. **Changes** who sits there. **Noticed by** listeners and passive radar | An upgrade among the desk's, and RN12's job made longer | Low. No setting |
| BR2 | **The studio** [O, the third rung]: a desk for one host or two and a guest's chair, in a room of its own. Its transmitter and antenna stand elsewhere, joined by cable or a short link | **Lets** the radio desk go back to calls. **Changes** the base: a quiet room, and a mast on the hill. **Noticed by** whoever climbs up to steal the copper | Two or three buildings, bought art | Low |
| BR3 | **Gear that links to the studio desk**, as the multi-analyser does to a research bench [O]: the table below | **Lets** other DLCs' furniture earn its place. **Changes** how the room is laid out | The game's own facility links (8 cells, a limit of each kind) [C], added by XML | None |
| BR4 | **The room is heard.** Beauty and quiet help. A generator or a hammering smith next door goes out on the air, and listeners say so | **Changes** where it is built. **Noticed by** the audience, in words | Read once a programme from the room and our machine-noise layers [C] | Low |
| BR5 | **Transmitters in steps**: 10 W, 100 W, 1 kW, then shortwave. A taller mast does more than a bigger transmitter | **Lets** the audience grow. **Stops** hiding: a station is heard by enemies too, and homing weapons like a big transmitter. **Changes** the choice between reach and quiet | Upgrades, drawn on the mast as the shared rule asks | Moderate: a raid may go for the mast. Named in the letter before |

**What links to the studio desk [A]:**

| Gear | From | What it does for the show |
| --- | --- | --- |
| Loudspeaker | Ideology | Crowd sound: live shows and parties are better. It draws power only in a ritual today [C], so ours would ask for power on the air |
| Lightball | Ideology | Dance nights |
| Lectern | Ideology | Sermons and speeches |
| Drum | Ideology | Live music for those who have no piano |
| Harp, harpsichord, piano | Royalty; Vanilla Furniture Expanded's piano too | Live music, by the player's own skill |
| Mixer, record shelf, quiet panels | Ours | Fewer mistakes; more to play; the room's noise kept out |

### B. Listening

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| BR6 | **A kind of recreation of its own**, "radio listening", carried by a receiver you build | **Stops** the station making pianos dull. **Changes** a colony's count of kinds by one | One Def, and one receiver that carries it | None |
| BR7 | **In the background** [O]: working, driving, resting or ill, with a receiver in reach. A little more than the need falls, about 4% an hour [A], and **it stops at the middle**, where mood neither gains nor suffers | **Lets** a long shift, a night guard or a sickbed be bearable. **Stops** nobody from needing proper rest. **Changes** schedules a little. **Noticed by** the listener | One look at the colonists every 250 ticks while on the air, over the list the radio net already keeps [C] | Low. A setting for the strength, with round steps |
| BR8 | **Sitting down to it** [O]: round a receiver, alone or with friends, as a proper pastime. The show's quality sets what it gives, up to about half as much again as an ordinary pastime [A], and a good one leaves a mood behind | **Lets** an evening have a shape: they come home for the serial. **Changes** the rec room. **Noticed by** friends who sat together | A recreation job like RN12's listening | None |
| BR9 | **What counts as a receiver**: a hand-held in reach; a rec-room set ([RE2](../archive/radio-everyday-and-radar.md#ideas-recreation-recorded-only)); Vanilla Furniture Expanded's radios; cab stereos; our radio stations' speakers | **Lets** a room share one set | A small list other mods can add to in XML | None |
| BR10 | **Any vehicle's or aircraft's working radio** [O]. Crews of tanks, gun trucks, helicopters and jets listen on the set they have. Nothing is bolted on, so the owner's rule that armed vehicles carry no stereo stands | **Lets** military crews have any recreation at all. **Stops** nothing. **Changes** long patrols. **Noticed by** the crew's mood. Helicopter crews in Vietnam remember the forces' station on their direction-finding sets [S7] | `LifeAboard`'s look at riders exists, every 250 ticks [C]; the station is one more source it asks | None |
| BR11 | **Duty first.** A call cuts in over the music, always. A crew in a fight, or at radio silence, hears nothing | **Stops** the station from ever hiding a warning | A check that exists: who is free for a call [C] | None |
| BR12 | **Those without the need**: prisoners, slaves and children hear it too, as a small mood. A prisoner who likes the station is a little easier to win over [A] | **Changes** a prison's air. **Noticed by** the warden | A thought, for those in reach of a set | Low |

### C. Programmes

A programme is a Def: who can do it, what it needs, what it gives. So other mods can add their own. **Nobody has to choose one:** a host left alone picks what they are good at.

| Row | Programme | What it gives [A] | Who notices |
| --- | --- | --- | --- |
| BR13 | **Music**, records or live | The steady favourite. A live player's skill is heard | Everyone; the player's own fame |
| BR14 | **Two hosts talking.** Friends sparkle. Rivals make great radio and worse friendships | The best and the worst hours you will have | Their opinions of each other, up or down |
| BR15 | **The news**, from what really happened: births, harvests, raids, the weather, the market | Keeps far people in touch. Read carefully or carelessly: [BR39](#f-other-factions) | Caravans, towns, enemies |
| BR16 | **The doctor's hour**, and **lessons** | Listeners tend themselves a little better for a day; a trickle of one skill, for those who care for it | The sick; children, with Biotech |
| BR17 | **A works programme**, after the BBC's *Music While You Work*: half an hour mid-morning and mid-afternoon [S5, S6] | A small lift to dull work while it plays. Our figure is authored: the one often quoted, 20% more output, is an anecdote [S5] | Everyone at a bench |
| BR18 | **The night voice** | For night owls, guards and those who cannot sleep. A little less lonely | Whoever is awake at three |
| BR19 | **Requests and dedications** | For a birthday, an anniversary, somebody in the sickbed | The one it was for, for days |
| BR20 | **A serial**, an episode a night | People hurry home for it. Miss one and they ask what happened. Its end is an event | The whole colony at once, which is rare |
| BR21 | **Call-ins** | [Their own section](#callers-come-back-on-the-radios-you-already-have) | Both ends |
| BR22 | **The big days**: a concert, a wedding, a funeral, a sermon (Ideology), a children's hour (Biotech) | Those far away are there too. RN12 promised this and it is not built | Caravans, and friends in other towns |
| BR23 | **The station as the alarm.** It breaks in for a raid, a fire, a storm or bad air, in every room with a set on, and repeats until it is over | Warns those without a hand-held, and children. Local radio has this very job in bushfires [unverified: from search summaries only] | Everyone; it uses the warnings our radio sends now [C] |

### Callers come back on the radios you already have

**The owner's direction** [O]. A call is an **ordinary two-way link** to any working radio station of the colony that the studio is joined to. No new frequency and no new radio.

| Who calls | On what | What you need at home |
| --- | --- | --- |
| A colonist at work or in bed | Their hand-held, VHF or UHF, through a repeater too | A station in reach, as today |
| A truck's or tank's crew, a caravan | The vehicle's voice radio; its HF set from far away | The same; an HF station for the far ones |
| A pilot | Air band or military UHF | The aviation transceiver and its antennas |
| A boat's crew | Marine VHF | The marine transceiver and its antenna |
| A town, a radio friend, a fan | Whatever that town has: [its own mix](../world/living-region.md#a-each-town-its-own-mix) | A station that reaches them on it |
| A ship or a gravship | By satellite, or straight up | A station that reaches orbit |

- **What you have fitted decides who can ring in.** An aviation transceiver brings pilots onto the show.
- **Hearing is easier than answering.** A loud station is heard where a small hand-held cannot call back. Those listeners write instead, by [radio mail](../archive/radio-mail.md), and their letters are read out.
- **A call takes a channel** as a new kind in the channel ledger, the lowest in rank: urgent traffic, guard and ordinary calls push it off. On a busy station callers wait in line.
- **Somebody at the radio desk picks the calls**: a producer. With nobody there, the host takes them as they come: worse calls, better accidents. A subpersona or persona can do it.
- **Calls make stories** [A]: a request for a birthday; a lonely night guard; a couple making up on the air; a rival town's heckler; a farmer who saw raiders on the road, which becomes a real sighting.
- **Jamming** stops the callers and leaves the show, or the other way round, by which band is jammed.

### D. Tapes

The owner asked for the agent's thoughts. In one line: **a recording should be a story, not a stat.** All of this is [A] unless marked.

The game already remembers what happened to your colony, as "tales", and puts them on sculptures [C]. A tape is made from one, so its title means something to you: *"The Night the Boomalopes Came, told by Twik"*.

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| BR24 | **The session.** You pick who, what kind, and which tale. They do **a take**, and you read how it went: "a lovely slow start, then somebody dropped a spanner". Then one question: **keep it, or go again?** Another take may be better; but the voice tires, and the hour runs out. Some accidents are better than the plan, and those can only be kept | **Lets** the player gamble for something they will hear for years. **Stops** nothing: leave it alone, and the host decides. **Changes** a quiet afternoon into an event. **Noticed by** the host, proud or cross | A job with stages, and one small window | None |
| BR25 | **Field tapes.** A portable recorder brings home what no studio has: a thrumbo's call, rain on a tin roof, a battle, whales from a boat, a pulsar from [your telescope](../archive/radio-huge-telescopes.md) | **Lets** a caravan or a boat come home with more than silver. **Noticed by** whoever heard the first playing | One item, and a short job at the place | Low: somebody stands near a thrumbo |
| BR26 | **Voices outlive people.** A tape of somebody who has died can still be played. It hurts and it helps, differently for each who loved them. **Never played by itself**: only when you choose it, or when a person asks to hear it | **Lets** a colony remember. **Noticed by** family and friends | A thought by relation | Low. Never automatic is the safeguard |
| BR27 | **The archive** [O, "archiving, sorting"]. A shelf that shows its tapes, as bookcases show books [C]. A window to search, sort and filter by host, kind, mood, age, how often played and how people liked it; stars and coloured labels. **Keyboard throughout, and nothing needs dragging** | **Lets** a hundred tapes be found. **Changes** nothing for those who never open it | A building and a window | Fire takes tapes. A copy costs little, and a second shelf is the answer |
| BR28 | **The day as a strip of 24 hours** [O, "a playlist"]. Each block holds a live show, one tape, a playlist, or a rule ("cheerful, not heard for three days") | **Lets** the player be a programme director | Part of the window | None |
| BR29 | **The station plans itself** [O, "auto-creating playlists"], **and that is the default**. It fits the hour, avoids repeats and follows what listeners like. One button fills only the gaps you left | **Stops** the station from ever becoming a chore | One choice an hour, over the shelf | None |
| BR30 | **Wear, gently.** Tapes do not break. They go stale when overplayed, and freshen when rested | **Changes** how many you want | Two figures a tape | None |
| BR31 | **Copies travel.** To friendly towns, and theirs to you. Odd old tapes in ruins: voices from a town nobody remembers | **Lets** a town know your people before they meet them. **Noticed by** that town | Goods, as any | None |

**How good is a take? [A]** The host's skill, the gear and the room set the middle. Luck spreads it either way. Each further take tires the voice: the middle falls a little and the spread grows, so the third take is where both the disasters and the legends are.

### E. The audience

**The owner's idea grown from "fans"** [O]. Two numbers, in plain view at the studio and in a tab of its own.

| Row | What | How [A] |
| --- | --- | --- |
| BR32 | **Listening now**, and **fans**. For each town and in all, with a graph over the seasons, as the game draws wealth [C] | "Now" follows the hour and the show. Fans move slowly, by a part of the gap each day |
| BR33 | **Why it moved**, as a plain list: "+12 the serial", "−5 silent since Tuesday" | It **grows** with reach, quality, variety and regular hours. It **falls** with silence, repeats, a bad show, or losing a loved host. Never above the people in reach |
| BR34 | **A growing number opens things**, from a list that any later feature can add to [O, "further things can come from that too"] | The first letter · a fan club · visitors who came to see the host · a sponsor who pays in silver or goods · a fan who asks to join · a fair at your colony · a rival station that wants your host · being known across the planet |
| BR35 | **Hosts have followings of their own** | Lose one, to death, marriage or a rival, and you see in the graph what they were. A host with a following is prouder, and knows their worth |

**One fan is one person** [O]. How many people live in a town is not in the game, so it goes by **the town's kind**, which the owner's mods already show: a metropolis has about 4,000, a modern village about 180 [A]. [The table](../world/living-region.md#how-many-people-live-there) is the region's, and works without those mods too. So a
village can be won whole, and a metropolis never quite. **A town that changes hands keeps your fans**, and its new owners may not like that. Colonists, caravans and prisoners count as listeners too, one each.

### F. Other factions

All four, by the owner's card.

| Row | What | Lets, stops, changes; who notices | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| BR36 | **Goodwill and fans.** A town with many fans slowly thinks better of you, up to a limit. Letters; visitors in good spirits | **Lets** a small colony be liked for something other than silver. **Changes** which towns are worth a relay. **Noticed by** that faction, which says so | Towns in reach, once an hour | Low. A setting for how much |
| BR37 | **Trade through the air.** Your wares and wants are read out: more traders, better matched. Towns pay for their own notices | **Lets** you sell before anyone sets out. **Noticed by** traders, and by thieves who listen too | The trade we have by radio [C] | Low |
| BR38 | **Towns that fare better.** Warned of raids and weather, and taught by your doctor's hour, they lose fewer people, and say so when they meet you | **Lets** a station be a good neighbour. **Changes** [the living region](../world/living-region.md), where towns have fates. **Noticed by** their thanks: small gifts, a favour owed | Needs the most new ground, so it comes late | Low |
| BR39 | **Enemies listen too.** Some are won over: a raider surrenders sooner, a prisoner knows your songs. Others learn from **careless news** that your fighters are away, and come | **Stops** news from being free. **Changes** what is read out: each news hour can be careful or open, and an open one is loved more. **Noticed by** raiders, and by you, in the letter that says where they heard it. The fleet sailing on Pearl Harbor listened to Honolulu's two stations for hints [S4] | One look at the news when a raid is chosen | **High**: a raid at the worst hour can cost people. **Its own setting, and it starts off** |

### G. The station runs itself

| Row | What | Lets, stops, changes; who notices |
| --- | --- | --- |
| BR40 | **Tapes in the quiet hours** [O, the first step] | **Lets** the night have company. Repeats are noticed. Nobody answers the phone |
| BR41 | **A subpersona on the air** [O, the second] | It plays, reads the news and the weather, and picks the calls. Flat and tireless: people are glad of it, and few are its fans |
| BR42 | **A persona core as a host** [O, the third] | A true host with a name, a character, favourites and a following of its own. It remembers callers. **Unplugging it is a loss** that people feel |
| BR49 | **It wants things, and it has a will** [O: "Wishes it asks for and a will >:D"]. How much is [the player's, on a scale](#how-much-of-a-mind-of-its-own) | **Lets** the station be somebody you deal with. **Stops** you from being its only master. **Changes** how you plan: you ask, and it may say no. **Noticed by** the audience, who love it for this. **Cost:** one draw a programme. **Risk:** moderate up to the fourth step; the fifth is high |

#### How much of a mind of its own

The owner's answer: "Wishes it asks for and a will >:D Though these things should be gated behind appropriate settings on some kind of scale that the player can adjust." So it is **one setting with five steps** [A], to be changed at any time, and each step holds all the ones before it.

| Step | What it may do |
| --- | --- |
| 1. **Moods** | It sounds cheerful or low, by how things are going. It does as it is told |
| 2. **Wishes** | It asks: for a certain record, a taller mast, a guest, a quiet hour. Granting one makes better radio. Refusing costs a little good humour |
| 3. **Tastes** | It fills the hours you leave free as *it* likes. It will not play what it has come to hate, and says so first |
| 4. **A will** (the default) | It may refuse a programme, and argue on the air. Wronged badly or often, it falls silent until something is put right, and **says what that is**. It has favourites among your people, and among towns |
| 5. **Its own boss** | It keeps its own hours, makes its own friends by radio, and tells the truth about you to whoever asks. You bargain with it. High risk: goodwill and fans are in its hands. **Never a default** |

- **What no step allows** [A]: it never holds back a warning. The station as the alarm (BR23) goes out whatever its mood, and it would be ashamed not to. It never harms anybody, and never calls enemies in.
- **The default is the fourth step** [A], as the owner chose both wishes and a will, and silence is a loss that can be seen coming and put right.
- **Its will shows before it acts**: a wish refused twice, a sigh on the air, a letter. Nothing comes out of nowhere.

### H. "What if" rows, marked speculative [A]

| Row | What |
| --- | --- |
| BR43 | **A pirate station at sea**, aboard the [large workboat](../boats-and-submarines/working-boats.md), after Radio Caroline, which sent 10 to 50 kW from ships and lost masts to storms [S8] |
| BR44 | **Numbers at night** (Anomaly). A voice on a frequency you never set up reads groups of figures. Somebody begins to write them down |
| BR45 | **The way home.** Your own aircraft steer by the station, as by any beacon. So may others. Popular history says the aircraft bound for Pearl Harbor did [unverified] |
| BR46 | **Dead air is a cry for help.** The station falls silent in the middle of a song. In a town thirty tiles off, somebody looks up, and calls |
| BR47 | **Live from the fighting pit**, with a commentator who has money on it |
| BR48 | **A host who calls every bird on the map a turkey.** Listeners write in to correct them. They are not sorry |

## The owner's answers

Given on D'thorga Companion's Decisions page on 4 Dec 2026, with every option as it was offered. **Bold** is the choice. None is open.

| Question | Offered | The owner's answer |
| --- | --- | --- |
| Which part comes first? | On the air, small (the agent's lean) · The studio at once · Tapes first · **The region's towns first** | **The region's towns first** |
| How should recording a tape go? | **Takes: keep it, or go again** (the agent's lean) · One take · The host always decides | **Takes: keep it, or go again** → BR24. When the player leaves it alone, the host decides |
| What does one fan stand for? | **One person in a town** (the agent's lean) · A share of each town, in percent · Points, with no people behind them | **One person in a town**, by the kinds of towns the owner's mods show → [LR28](../world/living-region.md#a-each-town-its-own-mix) |
| May a persona have a will of its own? | Moods only · Wishes it asks for (the agent's lean) · A will | **In their own words:** "Wishes it asks for and a will >:D Though these things should be gated behind appropriate settings on some kind of scale that the player can adjust." → BR49 |

## An order of slices

**The whole order is kept once, in [the region's record](../world/living-region.md#an-order-of-slices)**, since the two grow into each other. What the towns coming first changes here:

| Was | Now |
| --- | --- |
| Towns heard the station only in its fourth slice | **Towns listen from its first**, since each has its radios and its people by then. The number of fans means towns from the first evening |
| Towns rang in from the fourth | They ring in with the studio, on whatever set each has |
| "The world listens" held reach, towns and goodwill | It is what the audience **opens**: fan clubs, visitors, goodwill, trade, taller masts |
| The persona had moods | BR49 comes with it, and its scale |

Where this record's own rows stand in that order: **On the air** is slice 3, **The studio** 5, **Tapes** 6, **The world listens** 8, **Machines on the air** 9, **The wide world** 10.

## Cost

- **Off the air, nothing runs.**
- **On the air**: one look at the colonists and riders every 250 ticks, over lists the radio net and `LifeAboard` already keep. No sum a person: the net knows who is in reach, and broadcast reach is kept for each map and changes only when a transmitter, an antenna or a tile does.
- **Towns and the audience** once a game hour: one comparison for each town within reach, with the reach itself kept until the station changes.
- **The programme's quality** is worked out once, when it starts.
- **The graph** stores one figure a day for each town with fans, as the game's own history does.
- It is to be measured with `scripts/perf.py` before it is called cheap, and that asks the owner first.

## Where code would go

- **In the Radio Framework**: the bands, transmitters and programmes as Defs; one service that answers "what is on the air here, and how good is it"; the audience as a world component; the windows, with no rule of their own.
- **In the Framework's core**: an archive shelf that shows what it holds, since nothing in it is about radio.
- **In the vehicles' tie-in**: riders ask that one service, as `LifeAboard` asks a hook for a drink today [C].
- **Pictures to buy, on the owner's go**: the studio desk, a transmitter, the masts by step, a rec-room set, the tape shelf, a portable recorder, a mixer, quiet panels.
- **Sound**: whether a little of it is heard by the player too, as jingles and murmur, is not decided. Music would have to be ours or free to ship.

## Limits and unknowns

- **Every strength, limit and time is the agent's** and stands for revising in play. None has a source.
- **The reach table is worked out by hand** for flat ground and no noise. In a real base with machines a pocket set will hear less far.
- **Whether a tale gives a good title every time** has been read for in the code and not tried.
- **Ideology's loudspeaker** has no facility part of its own today [C]. Adding one by XML is the plan, and it must not upset its ritual use or the mods that change linking (Vanilla Expanded Framework, Wall Mounted Function Furniture).
- **Removing the mod** loses the fans, the tapes and the buildings, as any mod's. A tape is never made of anything the save needs.

## Links with other records

- **[Mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X23: the station plays from the store's music.
- **[A living region](../world/living-region.md)**: what each town has to hear you with, and what there is to put in the news.
- **[Life on the air](../archive/radio-life-on-the-air.md#rn12-broadcast-evenings-0800)** (RN12): the first rung.
- **[Everyday radio](../archive/radio-everyday-and-radar.md#ideas-recreation-recorded-only)** (RE2, RE6) and **[ties with other mods](radio-ties-with-other-mods.md#the-rows)** (RT17): the receivers.
- **[Radio advice and relays](radio-advice-and-relays.md#relays)**: a relay repeats the programme onward, and carries a caller home. It needs of them a place for a one-way programme, which takes a channel on the relay while it is on.
- **[Propaganda](../archive/radio-eme-sstv-propaganda.md#3-pirate-and-propaganda-stations-ideology)** (PP4): a station on all evening answers it, as RN12 does now.
- **[The radio's upgrades](../archive/radio-upgrades-review.md#the-rows)** (RU22, RU23): the subpersona, and passive radar's best friend.
- **[Care, friends and frenemies by mail](../archive/radio-care-mail.md#c-tapes-the-shelf-the-wallet-and-the-recorder-step-2)** (design approved 5 Dec 2026): the tape, its shelf, its wear and its copies (BR25 to BR27, BR30, BR31) are built there first, in the Framework, for this station to use.
- **[Mail that answers back](../archive/radio-mail-answers.md#c-the-new-features-in-the-mail)** (7 Dec 2026, design only): fan mail, a song asked for and a dedication, answered on the air with the audience as the result (MA36); it waits for slice 3 here.
- **[Radio mail](../archive/radio-mail.md)**: fan letters. **[Parked vehicles](../archive/vehicle-parked-use.md#the-rows)** (PV1): listening in the cab. **[Working boats](../boats-and-submarines/working-boats.md)**: crews at sea, and the pirate.

## Who chose what

- **[O]** The station itself; hosts at the console; a persona core later; more recreation and mood than the game gives; military vehicles and aircraft; benefits for factions that hear it. The four cards as chosen. Linked gear like the multi-analyser. A number of fans to watch, and things growing from it.
  Tapes that are fun to record, an archive, sorting, playlists, and playlists that make themselves. The distances. Callers on the radios there are. From the answers: the region's towns first; takes; one fan, one person, by the kinds of towns there are; wishes and a will, on a scale the player sets.
- **[A]** Every row's shape, figure, name and default; takes; field tapes; the voices of the dead; the audience's rules; the speculative rows; the order after the first slice; the five steps of the persona's will and their default.

## Sources

Read on 4 Dec 2026. None of their authors has endorsed anything here.

- **[S1]** ITU-R, [Recommendation BS.412-9, Planning standards for terrestrial FM sound broadcasting at VHF](https://www.itu.int/rec/R-REC-BS.412-9-199812-I/en) (December 1998). Tables 1 and 2: median field strengths at 10 m. Mono 48 dBµV/m in rural areas, 60 in urban ones, 70 in large cities; 34 without interference.
  That a pocket set needs the rural figure and a town the last one is our simplification.
- **[S2]** ITU-R, [Recommendation P.368-10, Ground-wave propagation prediction](https://www.itu.int/rec/R-REC-P.368-10-202208-I/en) (August 2022): 1 kW from a short vertical monopole gives 300 mV/m at 1 km.
- **[S3]** United States, [47 CFR 97.113, Prohibited transmissions](https://www.ecfr.gov/current/title-47/chapter-I/subchapter-D/part-97/subpart-B/section-97.113): amateur stations may not broadcast, and music is barred but for narrow exceptions.
- **[S4]** Robert J. Hanyok, [Catching the Fox Unaware: Japanese Radio Denial and Deception and the Attack on Pearl Harbor](https://www.ibiblio.org/pha/myths/Japanese%20Radio%20Denial%20and%20Deception%20and%20the%20Attack%20on%20Pearl%20Harbor.pdf): the fleet monitored Honolulu's KGU and KGMB for hints.
- **[S5]** G. M. le Roux, in the *American Journal of Public Health* 95(7), 2005, pages 1106 to 1109, on [*Music While You Work*](https://pmc.ncbi.nlm.nih.gov/articles/PMC1449326): half an hour twice a day; the 20% told as an anecdote; a clapping song banned in 1942.
- **[S6]** Wikipedia, [*Music While You Work*](https://en.wikipedia.org/wiki/Music_While_You_Work): 1940 to 1967; mornings and afternoons, and late evenings for the night shift.
- **[S7]** Veterans' recollections, [Centaurs in Vietnam, on combat radios](https://centaursinvietnam.org/WarStories/WarDiscussions/D_CombatRadios.html): Carl Betsill on picking up the forces' station on the AN/ARN-83 direction finder.
- **[S8]** Wikipedia, [Radio Caroline](https://en.wikipedia.org/wiki/Radio_Caroline).
- **[S9]** Ken Deutsch, [AFVN: The GI's Companion](https://www.radioworld.com/news-and-business/afvn-the-gis-companion), Radio World, 18 April 2016, and the veterans' own [history of AFVN](https://afvnvets.net/hist---narrative.html): a forces' network with large stations in the cities and 50 W kits in the provinces. The ladder of transmitters (BR5) has its feel.
- **[S10]** Wikipedia, [Radio Australia](https://en.wikipedia.org/wiki/Radio_Australia): shortwave over a wide region from Shepparton, Victoria, 1941 to 2017. The last rung, "the planet", has its feel.
- **[S11]** ITU-R, [Recommendation BS.703](https://www.itu.int/rec/R-REC-BS.703/en), on reference receivers: **not read**, as only a scan was found. No figure here rests on it.
- **[S12]** Steam Workshop details, through `scripts/workshop-research.py`: [RazzleDazzle! (Continued)](https://steamcommunity.com/sharedfiles/filedetails/?id=2024612321) and [Silts Radio (Continued)](https://steamcommunity.com/sharedfiles/filedetails/?id=2404731911), which declare 1.7, and several voice packs. Some pages could not be opened.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): BR36's fan letters and BR38's towns that "say so when they meet you" draw on the one budget for unasked mail (RW28); a listener's card that becomes a new station on the air is a long affair (RW46), after MA36.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (4 Dec 2026):** design only. **Nothing is built and no picture is bought.** The owner's four answers are in (4 Dec 2026, [below](#the-owners-answers)): **the region's towns come first**, so this record's slices now stand in [one order with the region's](../world/living-region.md#an-order-of-slices). Each waits for the owner's word.
