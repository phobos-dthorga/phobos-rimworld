# D'thorga Signals and Society changelog

Maintained from 19 October 2026. Draft entries record preparation, not Steam publication; nothing is
published yet. unless an entry says the owner tested it.

## [Unreleased]

## [0.640.0] - 2027-01-02 - Draft

**Solvent extraction counts as medicine in joint research** (slice fc-s3.1, docs/development/machines-and-chemistry/fine-chemicals-medicines.md): D'thorga Chemistry 0.54.0's new project is pinned to the medicine field, beside the game's own drug production, penoxycyline, wake-up and go-juice, since that is what it lets you make. Nothing here changes by itself. Chosen by the agent, for the owner to revise. No setting is added, removed or given a new default.

### Changed

- **A town that researches medicine may now be working on solvent extraction.** Every project of ours is pinned to one field, so the pin had to be given with the project.

### Save compatibility

- Safe to update mid-game, and safe to go back: a field's list of projects is read afresh at every start.

## [0.639.0] - 2027-01-02 - Draft

What a hall of the colony's own in a client's town needs (slice wi-s5.5, docs/development/world/world-industry.md, IN68): this mod's part, used by D'thorga Industry 0.29.0. Nothing here changes by itself. Written by the agent, for the owner to revise. No setting is added, removed or given a new default.

### For modders

- **Another mod can send an order of its own to a client's town.** Write a class that is an IClientTownOrder and register it with ClientOrders.Register under a word of your own. The order travels by radio or by a rider as every other does, and is weighed again when it arrives.
- **MainTabWindow_PhobosLedger.OpenPage opens the Ledger at a page** by its key.

### Save compatibility

- Safe to update mid-game. An order from another mod that is on its way is saved with two values more; going back to an older version loses only that order.

## [0.638.0] - 2027-01-02 - Draft

What a hall of the colony's own needs to trade with towns (slice wi-s5.4, docs/development/world/world-industry.md, IN63 to IN66): this mod's part, used by D'thorga Industry 0.28.0. Nothing here changes by itself. Written by the agent, for the owner to revise. No setting is added, removed or given a new default.

### For modders

- **TownTrade is a public door for works that trade without a visit.** It says which towns within reach of a tile would buy or sell a good this quadrum, at what price and carriage, and how much silver their shops hold. A sale or purchase made through it goes into the colony's own trade book, so prices move as they do after a caravan's trade.
- **CreditUnion.PayInFromWorks pays silver into an account** from such a work. It joins the town's own silver, as every deposit does.

### Save compatibility

- Safe to update mid-game, and to go back. Nothing new is saved.

## [0.637.0] - 2027-01-02 - Draft

Sounds already made, put where they belong: this mod's part of slice sfx-s2.1 (docs/development/art-and-sound/sound-catalogue.md, "Sounds everywhere they fit"), on the owner's go of 2 Jan 2027. The sounds were made on 23 and 24 Dec 2026 and picked by the owner; where each plays, and how loud, is the agent's choice, for the owner to revise. Needs D'thorga Framework 0.1071.0. No setting is added, removed or given a new default.

### Added

- **Launch silos have sounds of their own.** Their doors grind open, in place of a small hiss, and a silo with power hums very softly.
- **A server rack has the soft sound of its fans** while it runs. An empty one, or one switched off, is silent.
- **The radio desk sounds like what is done at it.** A picture warbles as it comes in by slow scan, a modem connects as somebody sends a picture as data or starts on the mail, and going through the shortwave bands for fun is heard too.
- **Mail that came as data chirps softly** at the station that took it, as it comes in.

### Save compatibility

- Safe to update mid-game, and to go back.

## [0.636.4] - 2027-01-01 - Draft

This mod's part in the second round of older pictures cut out again from the same paintings: 54 pictures in five mods, on the owner's yes of 1 Jan 2027 after seeing each before and after (scripts/art/recut.py). Nothing was painted again, and every picture keeps its size and place. No setting is added, removed or given a new default.

### Fixed

- **The lattice mast is open between its bars**, where white used to be. Everything made with it is mended too: the radar and dish towers, two radar buttons and two markers on the world map.
- **The coast station's radar dome has a clean edge**, and its tower is open between its bars.

## [0.636.3] - 2027-01-01 - Draft

A field for D'thorga Chemistry 0.53.0's new research: toward slice fc-s19 and toward slice fc-s2 (docs/development/machines-and-chemistry/chemistry-fine-chemicals.md). No setting is added, removed or given a new default.

### Changed

- **Neutron sources and neutroamine synthesis can be shared in joint research**, in the same field as D'thorga Chemistry's other projects.

### Save compatibility

- Safe to update or go back mid-game.

## [0.636.2] - 2027-01-01 - Draft

Older pictures cut out again from the same paintings: 23 of this mod's pictures, of 157 in nine mods, on the owner's yes of 1 Jan 2027 after seeing each before and after (scripts/art/recut.py). Nothing was painted again. No setting is added, removed or given a new default.

### Fixed

- **23 pictures have clean edges**: antennas, dishes, computer parts and letters. The pale line round them is gone.
- **The satellite missile silo has its dark outline back.**
- **The VLF station's roof is solid**, and the liquid cooler and the medium power supply no longer show white between their hoses and cables.

### Save compatibility

- Safe to update mid-game, and to go back. Every picture keeps its size and place.

## [0.636.1] - 2027-01-01 - Draft

A field for D'thorga Chemistry 0.51.0's new research: toward slice fc-s21 (docs/development/machines-and-chemistry/chemistry-fine-chemicals.md). No setting is added, removed or given a new default.

### Changed

- **Boron cages can be shared in joint research**, in the same field as D'thorga Chemistry's other projects.

### Save compatibility

- Safe to update or go back mid-game.

## [0.636.0] - 2027-01-01 - Draft

Needs D'thorga Framework 0.1065.0. Letters, friends and callsigns follow somebody's mind into a new body: this mod's part of slice sv-s2.3 (docs/development/other-mods/altered-carbon-plans.md, step 11), on the owner's cards of 28 Dec 2026. The four ways a letter explains the silence are the agent's words, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **Somebody back from a neural stack explains their silence.** With Altered Carbon 2, the first letter they write after waking in a new body says how long they were gone.
- **Friendships wait for them.** A radio friend or a pen friend whose body is lost is theirs again once they wake. So are a watch on the rota and an answer they paid for by mail.
- **Somebody lost for good after their body was is told then**: in the gazette, to their friends, and by a silent key for a radio operator.

### Save compatibility

- Safe to update or go back mid-game.

## [0.635.0] - 2027-01-01 - Draft

Needs D'thorga Framework 0.1064.0. Sizes you can see and choose: slice df-s1, and this mod's part of slice df-s2, slice df-s3, slice df-s4 and slice df-s5.1 (docs/development/mail-and-data/files-and-sizes.md, DF1 to DF10), on the owner's cards of 1 Jan 2027. The sizes of small and full copies and what they are worth are the agent's figures, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **Every piece of mail says how big it is**: in the inbox, under way, in Sent, waiting to be printed, in a mailbag, and on the mail map.
- **A piece that is crossing says how much of it is across**, such as 6.2 of 14.5 kB.
- **A row says when the wait is the town's own work**, so a slow answer is not blamed on the radio.
- **Choose how good a copy to send.** A picture to a town can go small, normal or full; a picture of home or a tape can go small or normal. Small gets through a slow link sooner and does less. Full takes longer and earns more goodwill. Each choice shows its size, its way and its time, and is kept for next time.
- **Under way can be put in order by size.**
- **A Files button in the mail window** opens everything the home keeps.
- **A rogue core cannot spoil a file that has a copy** on a second rack: it comes back.

### Changed

- **Letters your people, towns and pen friends write are as big as their words.** An answer a town writes still counts as about 2 kB on its way.

### Fixed

- **Mail under way read "by in steps"**, or named a list of places after "by". It now says "in steps", "by hand", or the satellite's name.
- **Mail under way could stop for a moment with a red error** ("Collection was modified") when one piece sent another as it arrived.

### Save compatibility

- Safe to update or go back mid-game. Mail under way goes on as it was sent.

### For modders

- **SatelliteMailDef takes qualities**: a small and a full copy, each with its size, its worth and what it does in words. A worker reads the worth from the piece that came.
- **MailRouteWorker.ByText is a whole phrase now**, such as "by satellite": nothing adds "by" in front of it.
- **WorldLetterDef.attachedKilobytes** is what goes with a letter's words. Its kilobytes is only the guess before the words are written.

## [0.634.0] - 2027-01-01 - Draft

Needs D'thorga Framework 0.1063.0. An aerial on a stack: slice hm-s12.4 (docs/development/machines-and-chemistry/tall-things.md, HM424 to HM428), on the owner's word of 1 Jan 2027: "I want to get quite a number of parts of it done as rapidly as achievable". Costs, work, the soot's figures and every text are the agent's, for the owner to revise. The picture is the mod's own ground-plane without its footing. No setting is added, removed or given a new default.

### Added

- **A chimney stack can carry an aerial at its top**, with D'thorga Chemistry. Fit the stack aerial, lay coax from the stack's foot to a base station, and hand-helds and distant stations are heard from 30, 60 or 90 m up.
- **The long cable up the stack takes some of the signal**, more on UHF. A hardline riser cuts that to a third.
- **A link beam can be clamped under it** and aimed at one far place, as on a mast.
- **Soot settles on the aerial while the stack smokes** and slowly weakens it. Builders wipe it down by themselves once nothing smokes into that stack. A scrubber makes the soot ten times slower to gather.

### Fixed

- **A patient's readings go to the better doctor at your other home again**: sending them gave a red error about your faction's relation with itself, and that kind of mail then stopped until the next load.

### Save compatibility

- Safe to update mid-game. Stacks already built can take the upgrades. Before going back, take the aerial off: an older version would forget it.

## [0.633.0] - 2027-01-01 - Draft

Needs D'thorga Framework 0.1059.0. Mapping a region from orbit: slice pr-s5 (docs/development/world/prospecting.md, PR11), on the owner's cards of 1 Jan 2027: all four wide orders. Figures and words are the agent's, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **A recon satellite maps an area on one order**, with D'thorga Industry, from the survey desk's Send page. Each time it passes over, it pictures a strip of the ground, by day with its camera or at any hour with its radar. Once a strip is home and read, what its ground holds is known roughly.
- **The satellite says how many tiles it still has to picture**, and a message says when it has them all. If its memory is full, the rest waits for a later pass.

### Save compatibility

- Safe to update mid-game. Before going back, let strips of ground be read: an older version would read one as an ordinary picture with nothing in it.

## [0.632.0] - 2027-01-01 - Draft

Satellites you can tell apart: slice pr-s9 (docs/development/world/prospecting.md, PR15 to PR17), on the owner's cards of 1 Jan 2027: one icon for each kind, others' recon in red, a button with choices. The icons are painted ones the owner picked, both telescopes among them. No setting is added, removed or given a new default.

### Added

- **Every kind of satellite has a picture of its own on the world map**: recon, mail, linear, telescope, geostationary and big dish. Radio telescopes come in two looks.
- **Other factions' recon satellites are red.**
- **A button that chooses which satellites the world map shows**: all, only recon, only yours, or none. One you have selected is always shown. The choice is kept with the save.
- **Hold Shift to ask a recon satellite for several close looks in a row.**

### Changed

- **A close look tells you what its ground holds in rough**, with D'thorga Industry: poor, fair or rich. A caravan's survey gives the exact figures.

### Save compatibility

- Safe to update or go back mid-game.

## [0.631.1] - 2027-01-01 - Draft

Cell halls in joint research: toward slice hm-s7.3 (docs/development/machines-and-chemistry/cell-hall.md). No setting is added, removed or given a new default.

### Added

- **Cell halls, D'thorga Chemistry's new research, belong to the field of making things** in joint research with towns.

### Save compatibility

- Safe to update or go back mid-game.

## [0.631.0] - 2027-01-01 - Draft

Shares in your own colony, betting, and the habit it can become: slice sx-s7.1, slice sx-s7.2, slice sx-s8 and slice sx-s9 of the design in docs/development/world/stock-market.md, on the owner's go and cards of 1 Jan 2027. Settings added, all in the mod settings under The living economy: Shares in your colony, on; Holders can rule you, off; Betting, on; A betting habit, on. The setup wizard asks about all but the second.

### Added

- **Sell a part of your own colony** in the Market, for silver at once. Towns and factions buy it. Each quadrum they are paid their part of a tenth of what you earn, and never more than their part of the silver you took in. You can buy it back.
- **Holders with a tenth or more may ask for things**: goods they are short of, help after a strike, or no weapons for their enemy. You can always refuse, for some goodwill and a lower price.
- **Holders can rule you**, a harder game that starts off. Once more than half of the colony is in other hands, what they ask must be done, or payouts double for a year and the faction you refused stops trading with you.
- **Bet on what happens in the world**: harvests, hard times, wars, peace, and how your own colony will do. Exchanges take bets in the first five days of each quadrum. All the silver goes into one pool, and what truly happens decides it, never a roll.
- **A tote board to bet at** in the Market: the questions, odds that turn over on flaps, bars for the silver on each side, and a clock to the close.
- **Your people bet a little for fun**, with a slip at any table or at the new betting board. Each may bet 10 silver a quadrum until you change it: none, 5, 10, 25 or 50. You can keep anybody out.
- **Betting can grow into a habit**, slowly, from how much somebody really bet and lost. It shows on their health card and lowers their mood. At a breakdown they may take 50 to 500 silver from the store and stake it.
- **There is a way out of it**: time away from betting, and a friend or a doctor who sits with them every few days.
- **The habit is the mind's**: with Altered Carbon 2, it goes with somebody into a new body.
- **A new page of the guide**, Betting, and a new part of The Market's page.
- **A dev-mode button** that gives a chosen colonist a betting habit, for trying it out without a year of play.

### Save compatibility

- Safe to add mid-game. The colony's own wealth history gives its shares a price at once. Before you go back to an older version, let open bets settle, or the silver in them is lost. The older version forgets who held shares in your colony.

## [0.630.2] - 2027-01-01 - Draft

Gantry cranes in joint research: toward slice hm-s5.2 (docs/development/machines-and-chemistry/heavy-lifts.md). No setting is added, removed or given a new default.

### Added

- **Gantry cranes, D'thorga Chemistry's new research, belong to the field of making things** in joint research with towns.

### Save compatibility

- Safe to update or go back mid-game.

## [0.630.1] - 2027-01-01 - Draft

This mod's part of slice hm-s14.1 (docs/development/machines-and-chemistry/blast-furnace.md), on the owner's go of 31 Dec 2026. No setting is added, removed or given a new default.

### Fixed

- **A satellite that pictures a work raiders do not go for says only who knows of it**, as with D'thorga Chemistry's blast furnace.
- **Allies can now research iron smelting and steelmaking with you**, as they can D'thorga Chemistry's other projects.

### Save compatibility

- Safe to update or go back mid-game.

## [0.630.0] - 2027-01-01 - Draft

The Market: slice sx-s1, slice sx-s2, slice sx-s3 and slice sx-s4 of the design in docs/development/world/stock-market.md, on the owner's go and cards of 1 Jan 2027 (a trading hall in a window of its own, with a map of markets). Setting added: Shares in towns, on (mod settings, D'thorga Signals and Society, under The living economy). The setup wizard asks about it.

### Added

- **Buy shares in towns, and be paid when they do well.** Open the Ledger's Market tab, then the Market. A share is a part of what a town has left over. Its price follows the town's real harvests, trade and troubles, never chance, and each quadrum it pays you into your credit union account.
- **Papers of a whole faction** hardly move: a quiet place to keep silver, outside your colony's wealth.
- **A trading hall to do it in**: a board whose letters turn over on flaps, a paper tape with the week's news, and each town's last six years as a lit graph that says what moved it.
- **A map of markets in the board's place**: every town a light that fares as the town does, its trade as lines, the news as spreading rings, and the traders and ships you know of on their way.
- **Large towns that print newspapers are exchanges**, and sell shares in every friendly town within 40 tiles.
- **Hear it first, and trade on it.** The Market lists what you have heard of a town that its price does not show yet.
- **War and conquest freeze your shares.** Peace gives them back. Before that, you may be let go at half price, or lose them for good if there is blood between you. New owners of a town may honour them, honour half, or strike them out.
- **A new page of the guide**, The Market.

### Save compatibility

- Safe to add mid-game: the towns' last quadrums give the shares a past at once. Sell your shares before you go back to an older version, or the silver in them is lost.

## [0.628.1] - 2027-01-01 - Draft

A field for D'thorga Chemistry 0.46.0's two new research projects (docs/development/machines-and-chemistry/kiln-and-cement.md). No setting is added, removed or given a new default.

### Changed

- **Wood distilling and rotary kilns can be shared in joint research**, in the field of making.

### Save compatibility

- Safe to update or go back mid-game.

## [0.628.0] - 2026-12-31 - Draft

What comes of word that the colony used the dead: this mod's part of slice hm-s13.2 (docs/development/machines-and-chemistry/works-grim-side.md, HM481 to HM484), on the owner's go of 31 Dec 2026. Needs D'thorga Framework 0.1047.0. No setting is added, removed or given a new default.

### Added

- **A side that learns its dead went into your bone works trusts you far less**, and others who hear of it a little less. The Diplomacy tab gives the reason, and the colony's paper prints it.

### Save compatibility

- Safe to update mid-game. After going back, the trust ledger may show an entry with no reason.

## [0.627.3] - 2026-12-31 - Draft

A field for D'thorga Chemistry 0.43.0's new research project, rendering (docs/development/machines-and-chemistry/works-grim-side.md). No setting is added, removed or given a new default.

### Changed

- **Rendering can be shared in joint research**, in the field of making.

### Save compatibility

- Safe to update or go back mid-game.

## [0.627.2] - 2026-12-31 - Draft

Fields for D'thorga Chemistry 0.42.0's two new research projects, toward slice hm-s8.2 and slice hm-s8.3 (docs/development/machines-and-chemistry/arc-furnace-and-press.md). No setting is added, removed or given a new default.

### Changed

- **Electric steel and press forging can be shared in joint research**, in the field of making.

### Save compatibility

- Safe to update or go back mid-game.

## [0.627.1] - 2026-12-31 - Draft

A field for D'thorga Chemistry 0.40.0's new research, toward slice hm-s11 of the huge machines (docs/development/machines-and-chemistry/works-heat.md). No setting is added, removed or given a new default.

### Changed

- **Steam power can be shared in joint research**, in the field of power and heat.

### Save compatibility

- Safe to update or go back mid-game.

## [0.627.0] - 2026-12-31 - Draft

This mod's part of the settings pages split by subject: slice wz-s3, slice wz-s7 and slice wz-s8 (docs/development/screens-and-first-steps/wizard-guide-settings-audit.md), from the owner's card of 31 Dec 2026 ("Split and grey"). The page names and the order of the rows are the agent's. No setting is added, removed or given a new default. Needs D'thorga Framework 0.1039.0.

### Added

- **Six lessons in the game's Learning Helper**: the first radio station, radar, HF, satellites, computers and power lines. Each comes once you have built one, with a button to its page in the D'thorga Guide.

### Changed

- **Eleven settings pages where there were six.** New ones are Warnings of raids, Towns and trade, Wars and client states, Mail, papers and research, and Space. Calling other people held some sixty rows, and Radar held satellites, telescopes and contests as well.
- **A setting that needs another is grey while that one is off**, and says so: loans without credit unions, world industry without a living economy, and nine more.
- **Round figures as buttons** under Metres per map cell, and under how many people towns send to your door.
- **Far factions call you** lists its answers in order, from never to often.

### Save compatibility

- Safe to add to or take out of a save in progress: nothing it keeps has changed, and every setting holds what you chose.

## [0.626.0] - 2026-12-31 - Draft

The settings looked at whole: this mod's part of slice wz-s2 (docs/development/screens-and-first-steps/wizard-guide-settings-audit.md), from the owner's cards of 31 Dec 2026. No setting is added, removed or given a new default. Radio terminals make radio noise is now named **Computers make radio noise**, and Years the almanac keeps is **Years the almanac and the newspaper keep**; what you chose stays.

### Added

- **Tensions between neighbours and Your colony's wars open from the Diplomacy page too.** They stood on Client states alone, so a colony that had switched client states off had no way to ask for peace.

### Fixed

- **Settings say what they really do**, among them the noise of computers, which desktop computers and server racks make too, what hostile satellites still learn with their raids off, and what a world war grows from.

### Save compatibility

- Safe to update or go back mid-game.

## [0.625.0] - 2026-12-31 - Draft

The setup wizard, looked at whole: this mod's part of slice wz-s1 (docs/development/screens-and-first-steps/wizard-guide-settings-audit.md), from the owner's cards of 31 Dec 2026. How much war there is in the world is asked by the owner's card "Yes, four answers", and only without RimPacts. No setting is added, removed or given a new default.

### Added

- **The setup wizard asks how much war there should be**: none, between others but never on you, standard, or restless. Not with RimPacts, which keeps the world's wars itself.
- **It asks whether things in orbit stay hidden until you find them**, if you have Odyssey, and which machines make radio noise.
- **What we found says more about other mods**: Hard Burn, RimPacts, Vanilla Gravship Expanded and Silence the Witnesses each have a line on what changes with them.

### Changed

- **One question for all the warnings you get, and one for what a huge telescope brings.** There were three and four.
- **Trade, letters, wars and radio are asked on pages of their own.**
- **Whether a town closes a shared project's file when you go quiet is no longer asked.** The setting stays.

### Fixed

- **Crop insurance, supply contracts and world industry are asked only once towns have good and hard times**, since they do nothing without them.
- **The first steps say that a radio station needs research first.**

### Save compatibility

- Safe to update or go back mid-game.

### Compatibility and limits

- Needs D'thorga Framework 0.1037.0 or newer.

## [0.624.1] - 2026-12-31 - Draft

A desktop computer can be the control desk of a works, toward slice hm-s2.3 (docs/development/machines-and-chemistry/running-a-works.md, HM340). Needs D'thorga Framework 0.1036.0. No setting is added, removed or given a new default.

### Changed

- **A desktop computer's description says that it can watch and run a works**, with D'thorga Chemistry: join it by data cable to any one machine.

### For modders

- **Seats at radio desks are now D'thorga Framework's DeskSeats and JobDriver_PhobosSeated.** JobDriver_PhobosAtDesk works as before. The parts of RadioSeats that found and took a seat are gone; use DeskSeats.

### Save compatibility

- Safe to update or go back mid-game. A colonist sitting at a radio desk as you save goes on after the load.

## [0.624.0] - 2026-12-31 - Draft

A vehicle's radio and radar buttons join its Radio and radar tile on the command bar: slice gb-s7 (docs/development/screens-and-first-steps/gizmo-crowding.md). Needs D'thorga Framework 0.1035.0. No setting is added, removed or given a new default here.

### Changed

- **A vehicle's radio, camera, radar scope and jammer buttons are in one tile, Radio and radar**, on the map and on the world map. A boat's mail at a harbour town is in the Business here tile.
- **Stop jamming, Stop marking and Call Mayday stay on the bar**, and so does everything else you need in a hurry.
- To have them back as buttons of their own, untick Radio and radar on the Command bar page of the D'thorga Vehicle Systems settings.

### Save compatibility

- Safe to update or go back mid-game.

## [0.623.0] - 2026-12-31 - Draft

Radio friends, pen friends, tapes, governors and everybody else this mod keeps hold of learn to follow a mind into another body: slice sv-s2.2 (docs/development/other-mods/altered-carbon-plans.md). **Nothing changes in play yet.** Needs D'thorga Framework 0.1033.0. No setting is added, removed or given a new default.

### Changed

- **One place hears that somebody lives in another body**, and tells radio friends, pen friends, tapes, silent keys, the watch rota, doctors by radio, people met, letters on the road and at sea, client states and the submarine letters.
- **News of a death waits until the person is known to be gone**, and not only their body. With no mod that keeps minds, it comes at once, as it did.

### Save compatibility

- Safe to update or go back mid-game. Nothing new is saved while nobody has moved.

## [0.622.1] - 2026-12-31 - Draft

The records of this mod know a person by who they are, not by their body: slice sv-s2.1 (docs/development/other-mods/altered-carbon-plans.md). **Nothing changes in play yet.** Needs D'thorga Framework 0.1032.0. No setting is added, removed or given a new default.

### Changed

- **Letters, games and "write no more" are kept by person.** With no mod that moves minds, they are as they were, and so is everything below.
- **So are licences, callsigns, contact cards, hours on the air and the log.**
- **So are lessons, tapes, joint research and papers, promises, apprentices, prisoners' letters, letters from the road, and what each person has read in the gazette.**

### Save compatibility

- Safe to update or go back mid-game.

## [0.622.0] - 2026-12-30 - Draft

People lent by a client state are known to be going home, for D'thorga Medical 0.60.0. Needs D'thorga Framework 0.1030.0. No setting is added, removed or given a new default.

### Added

- **Somebody a client state lent you counts as staying for a while**, not for good. The doctors then follow your choice for guests before they fit a neural stack in them, since they take it home.

### Save compatibility

- Safe to update or go back mid-game.

## [0.621.1] - 2026-12-30 - Draft

A field for D'thorga Chemistry 0.35.0's new research, toward slice hm-s1.1 of the huge machines (docs/development/machines-and-chemistry/works-heat.md). No setting is added, removed or given a new default.

### Changed

- **Heat mains can be shared in joint research**, in the field of power and heat.

### Save compatibility

- Safe to update or go back mid-game.

## [0.621.0] - 2026-12-30 - Draft

Silos and the dam take cement, with D'thorga Framework 0.1024.0, which it needs: slice hm-s6.2 (docs/development/machines-and-chemistry/kiln-and-cement.md, HM275 and HM277), on the owner's go of 30 Dec 2026. The prices are the agent's, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **A dam you had begun gives back the steel it no longer needs.** A caravan there can press Take back what is spare.

### Balance

- **The strike silo, the interceptor silo and the satellite launch silo cost 100 steel and 200 cement each**, not 300 steel. The rest of each bill is as before.
- **The missile launcher's silo upgrade costs 50 steel and 100 cement**, not 150 steel.
- **The dam costs 250 steel and 600 cement in all**, not 850 steel. Its first part is as before, and the load is no heavier.

### Save compatibility

- Safe to update mid-game. Silos that stand stay as they are, and a dam's part already paid for goes on. A blueprint half filled with steel asks for the cement as well: cancel it to get its steel back.

## [0.620.1] - 2026-12-30 - Draft

A field for D'thorga Chemistry 0.34.0's new research, slice fc-s20.3 of the fine chemicals works (docs/development/machines-and-chemistry/chemistry-fine-chemicals.md). No setting is added, removed or given a new default.

### Changed

- **Boron refining can be shared in joint research**, in the same field as D'thorga Chemistry's other projects.

### Save compatibility

- Safe to update or go back mid-game.

## [0.620.0] - 2026-12-30 - Draft

What a pit fire needs, for D'thorga Industry 0.14.0: slice hm-s10.5 (docs/development/world/open-cut.md, HM389 and HM391). No setting is added, removed or given a new default.

### Added

- **A fire in a coal pit of yours is told in the radio log and the colony's paper**, with D'thorga Industry.
- **Its smoke costs towns part of their harvest**, as blight and dirty water do.

### For modders

- PowerLineDangers.Burnt says where country burns below a fallen line, and LivingEconomy.FieldsHarmed takes what else spoils a town's harvest.

### Save compatibility

- Safe to update or go back mid-game, with D'thorga Industry 0.14.0 or newer taken back too.

## [0.619.0] - 2026-12-30 - Draft

Power lines take power from places of other mods, for the power station beside a pit in D'thorga Industry 0.13.0: slice hm-s10.3 (docs/development/world/open-cut.md, HM381). No setting is added, removed or given
a new default.

### Added

- **The Power lines window lists places that make power beside other work**, with what they make and what your lines take. The first is a coal pit's power station, with D'thorga Industry.

### For modders

- **Any world object can feed the power lines** by being an IPhobosPowerMaker: it says what it makes in watts and is told what is taken. Tell WorldComponent_PhobosPowerLines when it comes, goes or changes.

### Save compatibility

- Safe to update or go back mid-game, with D'thorga Industry 0.13.0 or newer taken back too.

## [0.618.0] - 2026-12-30 - Draft

Needs D'thorga Framework 0.1020.0. The masts tell the rest of the game how tall they are, slice hm-s12.1 (docs/development/machines-and-chemistry/tall-things.md, HM411 and HM412). Their radio is as it was: each keeps the one height its signal is worked out by.
No setting is added, removed or given a new default.

### Added

- **A coast station's mast carries a red light at its top**, at night and in fog. It is 30 m tall, and the tall radar masts already had theirs. The lamp was in its picture all along, and never lit.

### For modders

- **mastTop on CompProperties_Radio** says where a station's own mast has its top, for its red light. Antennas, dishes, radars and stations each answer as IPhobosTall.

### Save compatibility

- Safe to update or go back mid-game, together with D'thorga Framework.

## [0.617.1] - 2026-12-30 - Draft

One line for D'thorga Vehicles 0.205.0's new research, slice gs-s6.1 (docs/development/aircraft/vehicle-ac130u.md, GS39). No setting is added, removed or given a new default.

### Changed

- **Precision strike package, D'thorga Vehicles' new research, belongs to the joint research field engines and machines.**

### Save compatibility

- Safe to update or go back mid-game.

## [0.617.0] - 2026-12-30 - Draft

The towns' own newspapers (docs/development/mail-and-data/colony-gazette.md, GZ27 to GZ31): slice tp-s1, slice tp-s2 and slice tp-s3, and with them slice si-s3.6 (SI5), on the owner's five cards of 30 Dec 2026: "Design, then build", "Leaves out, never lies", "Large towns and cities", all four ways in, and "Moods
and a little goodwill". The words, the slants and every figure are agent-authored, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **Large towns print newspapers of their own.** So do cities, and each industrial faction's main town. They write of their fields, their losses, their neighbours, the wars and you. Read them in the Ledger, on the new Towns' papers page. No letter tells you that one has come.
- **Every line in them is true, but a paper chooses what to print.** A proud town won't mention the people it lost. Where your colony knows better, a line under the page says what is missing.
- **Papers come in four ways.** Towns read their front page out in the evening, enemies too, and whoever listens at home writes it down. Towns that take your paper send you theirs. Traders sell the nearest towns' papers, an enemy's among them. And the raider with the radio carries a copy.
- **They write about you.** A raid you beat off, a missile of yours, help you gave a town, a line from your own paper. A colonist named for something good is proud. Factions who read it think one point better or worse of you, once a quadrum at most.
- The intercept desk has a button for the towns' papers, with the number of new ones.

### Changed

- **The news rack, stoves and the pulp vat take other towns' newspapers too**, by the same rules as your own.

### For modders

- What a town's paper leads with and leaves out is a PhobosPaperSlantDef, chosen by memes. What it says is a rule pack. A happening in a town with a paperLine is printed as the colony's good deed.

### Save compatibility

- Safe to add mid-game. Going back to an older version loses the towns' papers and any copies of them, and nothing else.

## [0.616.1] - 2026-12-30 - Draft

What the AC-130U Spooky II's strike radar needed here, slice gs-s4 (docs/development/aircraft/vehicle-ac130u.md), in one commit with D'thorga Framework 0.1009.0 and D'thorga Vehicles 0.202.0. The marine radar's missing name was found by reading the texts. No setting is
added, removed or given a new default.

### Fixed

- **An aircraft or vehicle with more than one radar uses the right one to look for convoys.** Only its first radar was asked before, so a second one that sees the ground found nobody on foot and warned of no raid.
- **The radar scope speaks of the radar that is switched on**, where a vehicle has two.
- **The scope names a boat's marine radar.** It showed a code word in place of the name.

## [0.616.0] - 2026-12-30 - Draft

What enemies learn from your mail and your prisoners no longer sends them at a time of ours (docs/development/world/storyteller-timers.md): slice st-s3, rows ST2 and ST3, on the owner's cards of 29 Dec 2026 ("The three threats now", "Hand both over, as I answered") and 30 Dec 2026 ("Its own ambush, storyteller picks").
The hours a report stays fresh, the days they go by it, how readily the ambush comes and how strongly each cause is felt are agent-authored, for the owner to revise. No setting is added, removed or given a new default; the descriptions of "Enemies may read plain mail" and "Prisoners can call their people" say what they do now.

### Changed

- **A prisoner who calls their people no longer brings a raid within hours.** Their people now know where they are held, and have a cause to come for as long as you hold them. When the storyteller sends that faction, its raid may be for the prisoner, and the letter says so. Let the prisoner go and the cause is gone.
- **An enemy who reads where your caravan is may lie in wait for it, when the storyteller picks it.** They have from 3 to 22 hours after the report, and only while the caravan is where it said it would be. Going another way than you wrote still saves you. The letter says which report they read.
- **An enemy who reads how few live at one of your homes no longer sets out by itself a day later.** For 20 days they know. If the storyteller sends that faction to that home, its letter tells you how they knew. To people who live by raiding, a home with eight people or fewer, or with trouble, is easy prey and a reason to choose it.
- **The warning about a prisoner's call gives no hours now**, because nobody knows them.

### For modders

- Two new ways of learning in the knowledge kit, PhobosRadio_WayReadInMail and PhobosRadio_WayPrisonerCalled, and three new reasons for a raid: PhobosRadio_ReasonPrisoner, PhobosRadio_ReasonPrisonerRaiders and PhobosRadio_ReasonReadMail.
- A new ambush any storyteller may pick, PhobosRadio_ReadMailAmbush. Its days in each biome are filled in at start-up from the game's own ambush.
- The radio rules lose prisonerRaidMinHours.
- New dev action **Mail: the nearest enemy has read of this home**. **Mail: what was read is acted on now** is now **Mail: what was read on the road can be acted on now**, and **Mail: enemies have read of every caravan (ambush)** ambushes one.

### Save compatibility

- Safe to update or go back mid-game. A raid already on its way for a prisoner still comes. What enemies had read before the update is kept: a caravan's report until it is stale, a home's for 20 days from the day it was read.

## [0.615.0] - 2026-12-30 - Draft

When raiders find a repeater mast is the storyteller's (docs/development/world/storyteller-timers.md): slice st-s2, row ST1, on the owner's card of 29 Dec 2026, "The three threats now". Its chance, the most that many masts add up to and the days between are agent-authored, for the owner to revise.
No setting is added, removed or given a new default; the setting's description says who picks the time.

### Changed

- **Raiders no longer find your repeater masts on a clock of their own.** With "Repeater masts and radar sites wear and can be raided" on, the storyteller may now send them, in place of another small threat to your home. The mast must still stand within 12 tiles of a hostile town, and the nearer it stands, the likelier it is.
- **Expect it less often.** A mast right beside a hostile town used to fall about every 20 days. With Cassandra it is now nearer every 55 to 60, and other storytellers differ. Masts wear as they did.

### For modders

- A new small threat, PhobosRadio_MastRaid, holds the chance. The rule's mean days between raids are gone; how likely each mast is by distance is a share now.

### Save compatibility

- Safe to update or go back mid-game. Nothing new is saved.

## [0.614.0] - 2026-12-30 - Draft

Who asks the colony for something, and when, is the storyteller's (docs/development/world/storyteller-timers.md): slice st-s1, rows ST12, ST13, ST14, ST16 and ST17, on the owner's cards of 29 Dec 2026 ("All six now") and 30 Dec 2026 ("A fair share"). ST15 had already stopped rolling
in 0.610.0. How the share is split among the five, and the days between, are agent-authored, for the owner to revise. No setting is added or removed, and no default changes; the choices of "Far factions call you" mean something new (below).

### Changed

- **The storyteller now picks when somebody asks you for something.** A neighbour who wants your doctor for an hour, a message to pass on, a runner from a town with no radio, a call from far away, and a request for telescope time all come among the storyteller's other small events. Each comes only while somebody could really ask.
- **Expect fewer of them.** Where all five could happen they used to come about every two days. With Cassandra it is now nearer one in 17 to 20 days, and other storytellers differ. One that never sends small events never sends these.
- **"Far factions call you" now says how likely such a call is**: never, seldom, now and then or often. It used to be a number of days. Your choice carries over: 5 days is often, 10 is now and then, 20 is seldom.
- **Only your homes are asked.** A camp with a radio is no longer called by neighbours or by far factions. Homes in orbit still are.

### Save compatibility

- Safe to update or go back mid-game. Letters already waiting for an answer, and runners' requests you said yes to, go on as they were.

## [0.613.0] - 2026-12-30 - Draft

A satellite that follows up what is heard looks at every net new to the colony too (docs/development/signals-intelligence-places.md): slice si-s4.5, row SI12, on the owner's answer of 30 Dec 2026 to card si-follow-orders, "Orders, and every net heard for the first time". The ten days are the agent's,
for the owner to revise. The other five si- cards of that day are answered as built or as left out, and change nothing here. No setting is added, removed or given a new default.

### Changed

- **A recon satellite that follows up what is heard now looks at everybody new, once.** When a station you never heard before has a name and a place, the satellite is asked for one close picture of its town. It does so within ten days of the first call, and only when it has little else to do: a faction's unusual orders still go first. The radio's log says so; no letter comes. The switch on the satellite still starts off.

### Save compatibility

- Safe to update or go back mid-game. Each net keeps one more small value.

## [0.612.0] - 2026-12-30 - Draft

What a raid loses with its radio (docs/development/signals-intelligence-files.md): slice si-s2.4, row NR6, on the owner's card si-raid-operator-lost, "A mix of all three, as determined by the Storyteller?". That the storyteller
decides by the difficulty and by how the colony has fared is the agent's reading, and every figure is agent-authored, for the owner to revise. The cards si-sat-towns and si-raid-help are answered as built. No setting is added.

### Added

- **Down the raider with the radio, and the raid may fall apart.** On a colony that has had it hard, or on an easy difficulty, the raiders drop their plan to dig or break through your walls, give up sooner, or both. A message says which. On a strong colony they lose only their call home, as before.

### Save compatibility

- Safe to update mid-game. Each raid with a radio on your map keeps two more small values.


## [0.611.0] - 2026-12-30 - Draft

Where other people send from (docs/development/signals-intelligence-places.md): slice si-s4.1, slice si-s4.2 and slice si-s4.3, rows SI9, SI10, SI12 and RN38, on the owner's go of 30 Dec 2026. Every figure is
agent-authored, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **Your ears work together to place other people's radios on the map.** Two that are far apart cross their bearings on the same call. A home with a direction-finding array, a listening post, a vehicle with a direction-finding set and your client towns all take one. The intercept desk says where a net is sent from, and how far off that may be.
- **A listening satellite gives a rough place by itself**, and bearings from the ground close it in.
- **The letter about a faction's orders says where they come from**, once one of its stations is placed.
- **Traders and ships that nobody had seen are found** when bearings cross on their calls. Raiders on the road are named the same way.
- **See it, or have it looked at.** The new **Where...** button beside each net shows its stations on the world map, or asks a satellite for a picture of the likeliest town.
- **A recon satellite can follow up what is heard.** Switch it on at the satellite, and it is asked to picture the towns that a faction's unusual orders come from. It starts off.
- **Fox hunts.** On a fair day, a colonist may go out to find a hidden transmitter by its bearings, for fun. They learn a little Intellectual.

### Changed

- **Picture fusion joins signals logs too.** Something heard sending from a place is easier to find in the pictures of it.

### For modders

- StationPlaces.Of gives a net's stations with their places. Two dev actions, Listening: bearings on the last two days, and Listening: where each station is placed.

### Save compatibility

- Safe to update mid-game. A few more bearings are kept with each call, and one switch with each recon satellite. An older version of the mod leaves them out without harm.


## [0.610.0] - 2026-12-30 - Draft

Listening on purpose, and knowing what is unusual (docs/development/signals-intelligence-desk.md): slice si-s3.1, slice si-s3.2, slice si-s3.3, slice si-s3.4 and slice si-s3.5, rows SI6, SI18, SI28, NS1 to NS4, NS8 to NS10, RE1
and RE9, on the owner's go of 30 Dec 2026 and their cards si-desk-sure ("1 in 50 for a line, 3 in 20 for orders"), si-desk-follow and si-desk-names. Every figure is agent-authored, for the owner to revise. No setting is
added, removed or given a new default.

### Added

- **An intercept desk for your radio station.** Fit the upgrade to a station with a shortwave antenna. A colonist on radio watch then listens to other people: through all the bands, on one of them, or for one sort of call, in the hours you choose. They still hear calls to you. A subpersona does it alone.
- **You learn what is unusual, and only that.** After about two days your listeners know how much each group of people usually talks. When one talks far more, falls silent or is new, it goes in one report a day. A faction whose orders are far busier than usual is told of at once, as it may be gathering its people.
- **A window with every net you have heard**: how busy each is against its usual, how sure that is, and the hours of the next day when it can be heard from your home. **Follow** keeps the watch on one of them.
- **Numbers stations.** Factions with enemies read out lists of figures on shortwave, to people nobody knows of. They read more in a war, and before an attack. Nobody can break what they say.
- **Colonists turn the dial for fun** at a shortwave desk, and write down what they hear.

### Changed

- **Overheard calls for help and traders setting out are real.** They came by chance, about every 6 days. Now a friendly town calls when something has really befallen it, and the letter says what. Four days lie between two such letters at the least.
- **Your radio knows that a town gathers for an attack only once its calls were counted as unusual.** One letter says so, where there could be two messages before. A listening post or an intercept desk that has listened for a while makes the difference.

### For modders

- NetReadings.Of says how a net compares with its usual. A kind of traffic can be a broadcast to nobody named. Two dev actions, Listening: how each net reads, and Listening: this home listened for the last ten days. The rule regionListenMtbDays gave way to regionListenLeastDays.

### Save compatibility

- Safe to update mid-game. The hours listened are kept for 15 days, and a few numbers for each net heard. An older version of the mod leaves them out without harm.


## [0.609.0] - 2026-12-30 - Draft

What the colony's radios overhear is written down, and a raid has a radio of its own (docs/development/signals-intelligence-files.md): slice si-s2.1 and slice si-s2.3, rows SI3, SI7, SI8, NR4, NR6, NR7 and NR10, on the owner's go of
30 Dec 2026 and their cards si-desk-names ("After five of its calls, or one file read") and si-desk-clear, in one commit with D'thorga Framework 0.1004.0. Every figure is agent-authored, for the owner to revise.
No setting is added, removed or given a new default.

### Added

- **Your radios write down what they overhear.** While somebody listens at a station, other people's calls are kept in logs: one a day for each group of people that talk together. The station's line says how many were heard today. Nothing pops up for a call.
- **Listening posts, vehicles, aircraft and satellites write the same logs.** A listening post runs by itself. A vehicle or an aircraft with a direction-finding set or listening gear brings its notes home. A satellite with a signals receiver catches a call now and then.
- **Colonists who do Research read the logs** at a research bench, or at a computer on your data store's network. A trading party or a ship that gave its place in plain words is then on your map. Calls kept secret stay on file until your people can read them, in a later version.
- **A station you hear often gets a name.** It is an unknown station on some frequency until you have heard five of its calls, or read one. From then on it is, say, a faction's supply net.
- **One raider in a group of four or more carries the raid's radio.** Select them and their line says so. Once a third of the raid is lost, they call home, and their town learns what stands here. Down that raider first, or jam them, and nobody calls.
- **Raiders on the road can give themselves away by talking.** If somebody at home makes it out, their mark on the map says which faction they are.

### Changed

- **A satellite marks a camp, a trading party or a ship by radio only if it was talking as the satellite passed.** Towns are still marked on every pass.

### For modders

- Ears.AddSource adds something that listens on the move. Intercepts is the one door to the logs. Two dev actions, Traffic: what each ear hears, and Traffic: this home overheard the last two days.

### Save compatibility

- Safe to update mid-game. Three lists are added to the save: at most 100 logs a home, for 60 days, a line for each net heard, and the raids now on a map. An older version of the mod ignores them, with one harmless error for each on loading.


## [0.608.0] - 2026-12-30 - Draft

A true record of what other factions send by radio (docs/development/signals-intelligence-ledger.md): slice si-s1.2 and slice si-s1.3, rows SI1 and SI2, on the owner's go of 30 Dec 2026 and their cards si-net-band ("A day band and a
night band") and si-ledger-deals ("Read from the deals already kept"), in one commit with D'thorga Framework 0.1002.0. Every figure in Traffic.xml is agent-authored, for the owner to revise. Nothing reads the
record yet: the next slice does. No setting is added, removed or given a new default.

### Added

- **The game now keeps a true record of what other factions send by radio**: orders to their fighters, pilots' calls, caravans and ships reporting home, and talk of trade. You see nothing of it yet. It is there for your listeners to hear, in the versions that follow.

### For modders

- PhobosTrafficKindDef describes a kind of message: its net, how many, how long, how well protected. TrafficLedger writes one from your own event, and TrafficLedger.Between says what was on the air.
- A dev action, Traffic: what was on the air today, writes the last day's messages to the log.

### Save compatibility

- Safe to update mid-game. One list is added to the save, of at most 200 entries for each faction and 60 days. An older version of the mod ignores it, with one harmless error on loading.


## [0.607.0] - 2026-12-30 - Draft

News of a submarine bought from another faction, and trust for a contract kept (docs/development/strategic-submarine-order.md): slice sub-so-s4, rows SO20 and SO21, on the owner's go of 29 Dec 2026, in one commit with
D'thorga Submarines 0.46.0 and D'thorga Framework 0.997.0. The words, and the trust it earns, are agent-authored, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **Your radio's log and your paper tell of a submarine you buy**: when a yard takes your order, and when she is handed over, if the town has a radio to tell it by. In the paper the story is ranked by her price.
- **A new entry in the trust ledger: a contract of yours paid to its end**, +10, the same as a treaty kept to its end.

### Changed

- The text of a treaty that limits launchers says that a faction also checks by what its friends tell it.

### For modders

- BoatNews.Tell writes a sale's news, in the log and for the paper. TownRadios.Sends says whether a town has anything on the air to tell its news by.

### Save compatibility

- Safe to update mid-game. An issue of your paper printed with such a story does not show it in an older version.


## [0.606.0] - 2026-12-30 - Draft

The anti-satellite missile may strike the enemies that come after a gravship in Vanilla Gravship Expanded - Chapter 2 (docs/development/things-in-orbit.md, TO14 to TO16): slice hb-s5.4, on the owner's go of
30 Dec 2026 and their cards hb-orbit-targets ("Both, through one seam") and to-gravship-warning. That no order can wait for the salvagers' station, and every text, are the agent's, for the owner to revise.

### Added

- **With Vanilla Gravship Expanded - Chapter 2, your anti-satellite launcher may strike the enemies that come after your gravship:** warplatforms, enemy gravships, orbital clusters and the salvagers' station.
  The missile bursts in the middle of what is built there. It seldom ends the attack alone: that mod's own rule says when they are beaten.
- **The order can be given in advance.** While the enemy is still on its way, "Fire at something in orbit" lists it with the time left. The missile waits, and leaves when it comes. If it does not come, the
  launcher says so and the missile stays loaded.

### Changed

- "Missiles may strike places in orbit" now works with either mod. "Radar on the ground finds hidden places in orbit" stays greyed without Hard Burn, since only that mod hides any, and a line under it says so.

### Save compatibility

- Safe to update mid-game. An order in advance is kept in the save. Taking Vanilla Gravship Expanded - Chapter 2 out calls the order off. Safe to take out as before.

### For modders

- A mod with enemies on their way into orbit gives them to the launcher through OrbitSource.Coming and Came in src/PhobosRadio/Space/OrbitThings.cs.

## [0.605.0] - 2026-12-30 - Draft

The anti-satellite missile may strike places in orbit (docs/development/things-in-orbit.md, TO9 to TO13 and TO17): slice hb-s5.3, on the owner's go of 30 Dec 2026 and their cards hb-orbit-targets
("a friendly station is never struck without a warning first"), to-warning and to-after-strike. The number of hits, the goodwill figures, the region's figures and every text are the agent's, for the owner to
revise.

### Added

- **With Hard Burn, your anti-satellite launcher may strike outposts, stations and wrecks in orbit.** "Fire at something in orbit" lists every place you know of, enemies first. One that cannot be struck is
  greyed, and says why. The missile reaches 1,000 km, and a long-range radar with space surveillance must see the place as the missile leaves.
- **A place that is not your enemy's is warned first.** You are asked, and told what it costs. Then your radio calls its people, and the missile leaves an hour later. "Call it off" stops it for 10 goodwill
  with them. It needs a radio station that works the aviation band.
- **What follows a strike.** A wreck, an outpost or a trading post breaks up at the first hit, a station at the second. Whoever held it becomes your enemy. Breaking an outpost weakens the pirates up there, and
  striking a station or a trading post hurts trade in orbit.
- **A new setting, "Missiles may strike places in orbit", on by default** (page Radar, section "Orbital surveillance (needs Odyssey)"). Off, the launcher fires only at satellites.
- **A new setting, "Everyone hears of a strike on a peaceful place in orbit", off by default** (the same section). On, every other faction at peace with you loses 5 goodwill as well.

### Save compatibility

- Safe to update mid-game. An order at a satellite, or a missile on its way up, goes on as before. Taking Hard Burn out calls off an order at one of its places. Safe to take out as before.

### For modders

- What a thing in orbit is, and whether a missile may strike it, is one class for each mod: OrbitSource in src/PhobosRadio/Space/OrbitThings.cs. The figures are orbitStrikeSquareMetresAHit,
  orbitStrikeBurstRadius and orbitStrikeBurstDamage of the radio's rules Def.

## [0.604.0] - 2026-12-30 - Draft

A radar on the ground finds the places in orbit that Hard Burn hides (docs/development/things-in-orbit.md, TO5): slice hb-s5.2, on the owner's go of 30 Dec 2026 and their card to-radar-uncovers
("Yes, with the upgrade"). Looking once an hour is the agent's choice, for the owner to revise.

### Added

- **With Hard Burn, your radar on the ground finds wrecks, outposts and trading posts in orbit.** Hard Burn hides them until a ship of yours comes near. Now a long-range radar with space surveillance shows the
  ones it can see, once an hour, and a message names them.
- **A new setting, "Radar on the ground finds hidden places in orbit", on by default** (page Radar, section "Orbital surveillance (needs Odyssey)"). Off, only a ship finds them. It is greyed while no mod in
  your game hides places there.

### Save compatibility

- Safe to update mid-game, and safe to take out as before. A place your radar found stays on the map as if a ship had found it.

## [0.603.0] - 2026-12-30 - Draft

One list says what each thing in orbit is, whichever mod made it (docs/development/things-in-orbit.md, TO1 to TO4, TO6 to TO8): slice hb-s5.1, on the owner's go of 30 Dec 2026 and
their card hb-orbit-targets ("Both, through one seam"). Every size is authored, and the sizes, the words of the new line and what counts as told are the agent's, for the owner to revise. No setting is
added, removed or given a new default.

### Added

- **With Hard Burn, a place in orbit says who holds it**, in its info pane: a faction, and whether they are your enemies, pirates, or nobody.

### Changed

- **With Hard Burn, what a ship of yours has found up there counts as found by your colony too**, while "Orbital objects are found only by radar" is on. Places within that ship's sight also stay on the map
  while "Orbital objects show only while a radar covers them" is on.
- **A long-range radar with space surveillance sees big things further off, and small ones only from nearer.** A station shows from about 1,190 km, a wreck or an outpost from about 840 km, and a ship from
  about 670 km. An asteroid is as before, about 1,000 km. The same sizes count when you bounce a radio call off one.

### Fixed

- **With Hard Burn, colonists adrift in a lifeboat no longer vanish from the world map** while "Orbital objects are found only by radar" is on. Nor do the sites of contracts you took, or the rock a captain
  told you of.

### Save compatibility

- Safe to update mid-game, and safe to take out as before. What your radar has found stays found. Finds whose object is gone are dropped from the save.

## [0.602.0] - 2026-12-30 - Draft

Jammers, missiles and satellites at the stations of Hard Burn (docs/development/hard-burn-review-2026-12-29.md): slice hb-s4, on the owner's yes of 29 Dec 2026 (card hb-goods-table) and their cards hb-goods-jammers,
hb-goods-munitions and hb-goods-satellites. XML only, loaded only with that mod; D'thorga Framework 0.987.0 adds the goods sold there by kind. The counts are agent-authored, as is leaving out the jamming console, the heavy
amplifier and the anti-satellite missile. No setting is added, removed or given a new default.

### Added

- **With Hard Burn, its shipyard and its ship arms dealer now and then have a jammer**, one at a time, about one visit in six. Built aboard a ship it is countermeasures in a fight.
- **The ship arms dealer sells a few air-defence missiles**, 2 to 6 of one kind, to carry home for your launchers.
- **A research outpost now and then has a satellite**, one of any kind, about one visit in six. Carry it home and launch it. Until now only the parts trader's ship sold them.

### Save compatibility

- Safe to update mid-game. A station you have already visited shows the new goods when its stock is next renewed.

## [0.601.0] - 2026-12-29 - Draft

An aircraft marks a target for artillery (docs/development/potemkinvillager-updates-2026-12-29.md, PV5): slice pv-s2, on the owner's answer of 29 Dec 2026 to the card about it, for any aircraft of ours with a
night sight or a targeting fit, a free crew member and a radio link to the guns. It builds the link rule of docs/development/radio-ties-with-other-mods.md, RT4, for aircraft. The figures (100 cells, 4 seconds to
lay the sight, how sharp each sight is), that the mark is kept until told to stop, that a faint link counts, that a hand-held beside the mortars counts as a station does, and every word are the agent's, for the
owner to revise. Whether a spotter on the ground should need the link too waits for the owner, on the Decisions page. No setting is added, removed or given a new default.

### Added

- **With Combat Extended, an aircraft marks a target for your mortars.** Select one of yours in the air, press Mark for artillery, and click a person, a vehicle, a building or a spot. After about four seconds
  the mark stands, and a mortar that fires at the target aims by the aircraft's sight and its marker's skill. It loses nothing for not seeing the target itself.
- **It stays marked, on the move too, until you press Stop marking**, or until the aircraft loses sight of the target or its radio loses the mortars. A message says why, and it marks again by itself once it can.
- **It takes a sight, a free pair of hands and a radio.** The sight is a night sight from the fittings window, a full weapon sight or a targeting camera. The hands are somebody's aboard who neither flies nor
  fires a gun, so a lone pilot cannot mark. The radio has to reach a station where the mortars stand, or somebody there with a hand-held radio.
- **Mortars at home can fire on a place your aircraft marks elsewhere**, if their shells fly that far and its radio reaches home, by voice through repeaters or by HF.
- **What hides a place from the air hides it from the marker**: a roof, smoke, fog and heavy snow. A weapon sight needs light on the target. A night sight and a camera see heat, so they mark in the dark.
- **The button is greyed out when the aircraft cannot mark, and says why.**

### Save compatibility

- Safe to update mid-game. Nothing new is saved: after loading a save, give the order again.

### Compatibility and limits

- **Needs Vehicle Framework and Combat Extended.** Without Combat Extended nothing here is shown, since the game's own mortars take no mark.
- **A spotter on the ground is as Combat Extended made them**, and asks no radio link.
- Only artillery that stands on the ground is counted when the aircraft looks for guns. A vehicle's own gun may still fire at what is marked.

### For modders

- An artillery mod can offer its own guns: Phobos.Radio.Services.ArtilleryMarks.Register takes an IArtilleryMarks, which says whether its guns reach a place and lays its mark. docs/modding/radio-framework.md
  has the four members.

## [0.600.0] - 2026-12-29 - Draft

Potemkin Villager's AH-1W SuperCobra in the sky traffic: slice pv-s1 (PV3 of docs/development/potemkinvillager-updates-2026-12-29.md), on the owner's go of 29 Dec 2026 (card pv-supercobra: "Yes, as its own slice now"), in one commit with D'thorga Patches 0.68.0, Vehicles 0.194.0 and Framework
0.985.0. No setting is added, removed or given a new default.

### Added

- **The AH-1W SuperCobra flies in other factions' skies**, on patrol or looking around, while Attack Helicopters: AH-64 Apache, Ka-52 Alligator and AH-1W SuperCobra is on.

### Save compatibility

- Safe to update mid-game.

## [0.599.0] - 2026-12-29 - Draft

Our radars and jammers count aboard a ship in Hard Burn's fights (docs/development/hard-burn-review-2026-12-29.md, HB10): slice hb-s2, on the owner's answer of 29 Dec 2026 to the card hb-ship-systems, "Radars
and jammers". Every figure is the agent's, worked out from each machine's own reach by a rule the record shows, for the owner to revise; so is the choice to leave out the over-the-horizon radar and the
fire-control radars. No setting is added, removed or given a new default.

### Added

- **With Hard Burn, a surveillance radar built aboard a gravship is one of its sensors in a fight.** The gap-filler radar adds 6 km to how far the ship can find others, the air-search radar 14 km and the
  long-range warning radar 28 km. Each heats the ship while it is powered.
- **With Hard Burn, a jammer built aboard is countermeasures**, spoiling the enemy's aim: the light band jammer least, the heavy barrage jammer most.
- **Keep a radar aboard powered in a fight.** Hard Burn averages a ship's sensors, so one without power pulls the others down. A jammer aboard counts, draws its full power and heats the ship while its power is
  on, even on standby: switch its power off to stop it.

### Save compatibility

- Safe to update mid-game. Radars and jammers already standing gain it. Without Hard Burn nothing changes.

## [0.598.0] - 2026-12-29 - Draft

A home in orbit stays still beside Hard Burn (docs/development/hard-burn-review-2026-12-29.md, HB3): slice hb-s1, on the owner's answer of 29 Dec 2026 to the card hb-orbit-circling, "Stay still with Hard Burn",
with their note that a guard for this kind of thing may be needed. That the reason stands under the greyed setting, that the setup wizard does not ask it beside Hard Burn, and every word are the agent's, for
the owner to revise. No setting is added or removed, and none has a new default: Homes in orbit circle the planet is held off while Hard Burn is active.

### Changed

- **With Hard Burn, a home in orbit stays over the place it parked**, so it is always in touch with the ground beneath it. Hard Burn keeps its stations, ships and fights at fixed places in orbit, and a home
  that circled the planet for the radio could be over the far side while it lay docked above your colony.
- **The setting Homes in orbit circle the planet is greyed out while Hard Burn is active**, and says why. Your own choice is kept, and counts again without Hard Burn. The setup wizard does not ask about it then.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.597.0] - 2026-12-29 - Draft

Goods handed to a town toward a price count as brought there (docs/development/strategic-submarine-order.md, SO6): slice sub-so-s2, on the owner's go of 29 Dec 2026, in one commit with D'thorga Framework
0.984.0, which carries the word, and D'thorga Submarines 0.43.0, whose yards take the goods. That such goods count is the agent's choice, for the owner to revise. Needs D'thorga Framework 0.984.0. No setting is
added, removed or given a new default.

### Changed

- **Goods a caravan hands to a town toward the price of a boat count as goods you brought there**, as goods you sell or give it do: the town's prices count them as goods it has had.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.596.0] - 2026-12-29 - Draft

What help after a Mayday costs (docs/development/airmanship.md, AM11): slice am-s6, on the owner's answer of 29 Dec 2026 to the card am-mayday-cost: free, but you owe them a favour, with their note that the
rim is more lawless than Earth, everyone out for their own skin. Built on the favours and the runner's request the mod already had. That the favour is owed to the town, that a favour their faction owed the
colony cancels it, that the storyteller picks when it is asked back, that it is repaid only by going, that refusing costs 12 goodwill (what a favour is worth), the incident's chance and days, and every word
are agent-authored, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **A town that sends help after a Mayday is owed a favour.** It still asks no payment, and the letter that says help is coming says what you owe. Where its faction owed you a favour, the two cancel
  and you owe nothing.
- **The town asks its favour back by letter**, on a day of the storyteller's choosing: your best healer or builder, to come to them as a caravan within ten days. Going settles what you owe, and earns
  no goodwill.
- **Refusing a favour you owe costs 12 goodwill**, and so does promising and not coming in time. The towns remember it when they weigh your word. A letter left unanswered costs nothing: they may
  ask again another day.

### Save compatibility

- Safe to update mid-game. Favours owed are saved with the game. Help that was already on its way when you updated is owed nothing.

### For modders

- The asking is an ordinary incident, PhobosRadio_FavourAskedBack, in the Misc category: a storyteller of yours may weigh it or leave it out by name. It can fire only while a favour is owed.

## [0.595.0] - 2026-12-29 - Draft

Who decides whether an aircraft calls Mayday (docs/development/airmanship.md, AM10): slice am-s5, on the owner's answer of 29 Dec 2026 to the card am-mayday-silent, in their own words: the player is given
the choice between complete, manual say, some leeway for the crew, and a crew that always calls. That the choice is one setting for every aircraft, that its default is the crew always calling (as it was built),
how the crew judges (an enemy town within ten tiles of where it comes down, and no town that would help nearer), that the order is given with a button while the aircraft glides, and every word are
agent-authored, for the owner to revise. The button borrows the Call a faction picture until it has one of its own. One setting is added: Who decides whether an aircraft calls Mayday.

### Added

- **You choose who decides whether an aircraft with no engines calls Mayday.** A new setting, on the Calling other people page under Other factions, with three answers. The crew always calls, as before, and that is how
  it starts. The crew judges: they keep silent where an enemy town lies within ten tiles of where they will come down and no town that would help lies nearer. I decide: they never call by themselves.
- **A gliding aircraft has a Call Mayday button** on the world map, under either of the two new answers. It has the crew call at once, for where the aircraft is making for now, and a letter says who
  answered. It overrules a crew that kept silent.
- **The letter about the engines says when the crew has not called, and why**: that the call is yours to order, or which enemy town made them keep silent.

### Save compatibility

- Safe to update mid-game. Nothing new is saved in a game; the setting is saved with the mod's other settings. A Mayday already called is unchanged.

## [0.594.1] - 2026-12-29 - Draft

A fix for playing beside Hard Burn (docs/development/hard-burn-review-2026-12-29.md, HB1), found by reading both mods' code in the review the owner asked for on 29 Dec 2026; Hard Burn was not run for it.
Fixing it at once, and by ordering the two patches rather than by standing our warnings down on a ship in space, is the agent's choice, for the owner to revise. No setting is added, removed or given a new default.

### Fixed

- **A raid on a gravship in space can become a Hard Burn ship fight even when a radio or radar aboard would have warned of it.** Both mods act at the moment the storyteller sends a raid. Ours could hold the raid for
  its warning first; it then landed later as an ordinary raid, which Hard Burn never saw. Now Hard Burn chooses first, and a raid it leaves alone is warned of as before.

### For modders

- The raid warning's prefix on Storyteller.TryFire carries HarmonyAfter for Hard Burn's Harmony id, cjessop.hardburn. A mod that turns a fresh raid into something else has to see it before a mod that holds raids back:
  tell us your Harmony id and ours is ordered after yours too.

### Save compatibility

- Safe to update mid-game. Nothing new is saved. Without Hard Burn nothing changes.

## [0.594.0] - 2026-12-29 - Draft

An aircraft with no engines calls Mayday (docs/development/airmanship.md, AM3 and AM4): slice am-s2, on the owner's go of 29 Dec 2026, in one commit with D'thorga Framework 0.982.0. The owner chose on 14 Dec 2026 that
friends come and that the storyteller may send others. The 40 tiles a call is asked about, the ten for salvagers, the five days, how often they come, the 3 goodwill, that help is free and every word are
agent-authored, for the owner to revise. Four questions wait on the Decisions page. Needs D'thorga Framework 0.982.0 and Vehicle Framework. No setting is added, removed or given a new default.

### Added

- **An aircraft of yours with every engine stopped calls Mayday** on the world map, over any radio aboard that works the air band or the military band. Distance, hills and jamming decide who hears. The letter about
  the engines says who answered.
- **The nearest town that heard it, and is not hostile, sends help for nothing** once the aircraft is down away from home and cannot go on: a mechanic where one can land safely, else the parts.
- **Enemies can hear a Mayday too.** If one has a town within ten tiles of where the aircraft came down, its people may come for it in the next five days. When, and how many, is your storyteller's choice.
- **An aircraft that loses only some of its engines calls Pan-Pan**, and a message says which stopped and how many still run.
- **The radio's log and the colony's paper tell the story**: who called, who answered, and what became of the aircraft.

### For modders

- Towns answer through the dispatches they already send, so a dispatch Def of your own on DispatchWorker_Rescue is used too.
- The salvagers are an incident, PhobosRadio_SalvageParty, in the group of large threats to a caravan. How often it may come in each biome is taken from the game's Ambush at start-up, unless you give it days of its own.
- Two dev actions: Maydays: list the open ones, and Maydays: send the salvagers now.

### Save compatibility

- Safe to update mid-game, with an aircraft in the air too. Open Maydays are saved. The mod is no harder to remove than before.

## [0.593.0] - 2026-12-29 - Draft

Launcher limit treaties (docs/development/strategic-submarine-world.md): slice sub-wm-s6, rows WM15 to WM20, on the owner's go of 16 Dec 2026 and their cards wm-what-counts, wm-roofs and
wm-treaty-gives of 18 Dec 2026, and wm-silo-arms of 29 Dec 2026. Needs D'thorga Framework 0.981.0, in one commit with it. The figures and texts are agent-authored ones the owner has not revised. No setting is added, removed or given a new
default; the satellite dazzler has a new button, off by default.

### Added

- **Launcher limit treaties**: on the Diplomacy page, promise a neighbour to hold no more than a number of strike silos and submarine tubes. While it runs, your launchers add nothing to the tension between you.
- **Signing tells them of every launcher you hold**, but not what is loaded. If you hold too many, you have 15 days to seal or take down the rest, and an alert counts them.
- **They check with their own satellites, radars and listeners.** What breaks the treaty, once they see it: too many launchers, a sealed one opened in silence, a new roof over one, or their satellite blinded.
- **The satellite dazzler leaves alone the satellites of such a treaty partner**, even a hostile one. Its button Blind treaty partners changes that, and breaks the treaty.

### Changed

- **A strike silo that neighbours know of makes them as uneasy as a missile boat does**: up to 0.1 more tension with you, under Arms, if it could reach a town of theirs. Holding both adds no more, and a silo holds nobody back from war.

### Save compatibility

- Safe to update mid-game. After going back to an older version, a launcher limit treaty ends without anyone breaking it.

## [0.592.0] - 2026-12-29 - Draft

News of a missile boat at another faction's port (docs/development/strategic-submarine-world.md): slice sub-wm-s5, rows WM27, WM28 and WM31, on the owner's go of 16 Dec 2026. Needs D'thorga Framework
0.980.0, in one commit with it. The texts are agent-authored ones the owner has not revised. No setting is added, removed or given a new default here.

### Added

- **The radio log and your colony's paper tell when your missile boat calls at a port, and when one turns her away**, with the reason. The town needs a radio to tell of it.
- **A town remembers the visit**, and may talk of it years later.

### Save compatibility

- Safe to update mid-game. After going back to an older version, a paper that told of a port call shows that story without its words.

## [0.591.2] - 2026-12-29 - Draft

One line for the AC-130U Spooky II's research, in one commit with D'thorga Vehicles 0.193.0 (docs/development/vehicle-ac130u.md, slice gs-s2). No setting is added, removed or given a new default.

### Added

- **The Spooky II's research can be worked on jointly**, with towns that study field machines, as our other vehicles' can. Needs D'thorga Vehicles 0.193.0.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.591.1] - 2026-12-29 - Draft

One fault from the owner's game of 29 Dec 2026, on 0.590.0, which took back row 2175 of the test list and stood against rows 1133, 1134 and 1211: an index out of range in RelayNode.SiteOf. A colonist with a
radio went down a facility's lift shaft (The Dead Man's Switch), and the game gives the map below no tile on the world. With that line alone put right, the radio would next have measured the way to each
satellite from the middle of the planet, and let them call home through the rock, so the space path and the relay search refuse such a place too (found by reading, not seen in play). No setting is added,
removed or given a new default.

### Fixed

- **A colonist who carries a radio into a cave, a pit or an underground facility no longer causes an error every few seconds.** No radio they carry reaches home from down there, and it works again once they
  are back outside. The same holds for anyone inside a vehicle or a machine with rooms of its own.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.591.0] - 2026-12-29 - Draft

What the recon pictures found, told once (docs/development/signals-intelligence.md, SI56 to SI60): slice si-nf-s1, on the owner's go of 29 Dec 2026, in one commit with Framework 0.978.0. In the owner's save
850 of 1,002 kept messages were recon work-ups, and 585 of those said that nothing had changed. The owner chose silence when nothing is new, and one report once the computers have finished. Agent-authored, for
the owner to revise: the six hours, every word, that pictures read by eye go in the same report, when a group being followed is told of again, and what counts as gone. No setting is added, removed or given a
new default.

### Changed

- **Recon pictures no longer flood you with notices.** A picture that shows nothing new says nothing. What is new comes as one line and one report, with a line for each place, once your computers have finished,
  or after six hours at most.
- **Pictures that a colonist reads go in the same report**, in place of a message for each.
- **A group followed by Track prediction is a line of that report**, and again only when it changes course. One heading for your home is still a letter at once.
- **Every picture read still has its line in the radio log**, those that a colonist read now also with what has changed.

### Fixed

- **A blurry picture no longer calls a camp gone, and the next sharp one no longer calls it new.** Only a picture that would have shown a thing can say that it has left, and what one kind of picture has found
  is no longer new to another.
- **A group heading for your home is told of once for each time it is seen**, not once for each kind of picture that shows it.

### Dependencies

- Needs D'thorga Framework 0.978.0 or newer.

### For modders

- The notice kind PhobosRadio_Tracks is gone. PhobosRadio_ReconWorkUps is now the recon report.

### Save compatibility

- Safe to update mid-game. What you chose for recon work-ups on the Who writes page now holds for the recon report. Something that left a place before you updated may go untold.

## [0.590.2] - 2026-12-29 - Draft

One fault from the owner's game of 28 Dec 2026, on 0.580.2, which took back rows 1575, 808 and 1400 of the test list: a null reference in PassiveRadar.Sees as a gravship lifted off with a passive radar
aboard. The saves on either side of it show the terminal on both sites. The second and third items were found by reading the code for the same mistake, not seen in play. No setting is added, removed or given
a new default.

### Fixed

- **Radar marks no longer vanish from the world map when your gravship takes off with a passive radar aboard.** For up to four seconds the radar still asked where the departed radio terminal stood, and
  an error stopped the marks. A terminal that is packed up or destroyed is left out at once too, and one that has landed listens afresh from its new place.
- **Radars shared by data link are forgotten at once when their colony's map is given up.** For up to an hour of game time the colony they reported to could lose its own radar picture and its raid warnings.
- **A radio telescope left behind on a map you give up is off the list at once**, not at the next load.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.590.1] - 2026-12-29 - Draft

One line toward slice gp-s1.1 of aircraft protection (docs/development/aircraft-protection.md), in one commit with Framework 0.975.0 and D'thorga Vehicles 0.190.0. No setting is added, removed or given a
new default.

### Fixed

- **Joint research counts heavy aircraft armour as engines and machines**, beside the Osprey's armour. The project is new in D'thorga Vehicles.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.590.0] - 2026-12-29 - Draft

The towns' notice boards, and everyday news that is true (docs/development/research-letters-and-payback.md, slice rw-s5, rows RW29 and RW30), on the owner's go of 29 Dec 2026 and their answer to card rw-board,
"Both": a tab, and a pick in the gazette. Agent-authored, for the owner's review: every word of the notices and letters; the seven parts of the board; that no births or weddings are told, since nobody counts
them; word travelling 12 tiles a day; camps within 15 tiles; how long a notice hangs (10, 15 or 30 days); two to six notices an issue. No setting is added, removed or given a new default.

### Added

- **The mail window has a Board tab**: what the towns your mail reaches have pinned up. Goods for sale and wanted, loads robbed, people come and gone, warnings, news of towns, and small notices about
  goats. All but the small ones are true, and each says how old it is. It never alerts you. **Write** opens a letter to that town.
- **Your newspaper prints a pick of the towns' boards**, two to six notices by the editor's skill.

### Changed

- **A town's everyday letter tells what has really happened there**: a strike, a siege, frost, its harvest, people lost or taken in, a hall opened, goods it has too much of. Before, it made up weddings and
  harvests. With nothing to tell, it is small talk.
- **Towns no longer speak by radio of births, weddings, harvests or storms that never were.**

### Save compatibility

- Safe to update mid-game. Issues of your newspaper printed before have no notices in them. Going back to an older version leaves the notices out of the page, and nothing else.

### For modders

- **A notice can be added with no code**: a BoardNoticeDef with a shipped worker and your own words. The mail example mod has two. A BoardSectionDef is a part of the board, with its order and colour.
- A BoardNoticeWorker of your own returns the notices that hang now. TownTruths says what is so of a town, for the boards and for letters: WorldLetterTrueNews is the worker that writes from it.
- The list is Window_RadioMail.BoardList, with rows of Window_RadioMail.BoardRow. An issue of the paper has them in GazetteIssue.board.

## [0.589.0] - 2026-12-29 - Draft

A boat under in another side's water, for trust and for the news (docs/development/strategic-submarine-world.md): slice sub-wm-s4, rows WM23 to WM25, on the owner's go of 16 Dec 2026. Needs D'thorga
Framework 0.974.0, in one commit with it. The trust figures are agent-authored ones the owner has not revised. No setting is added, removed or given a new default here.

### Added

- **A boat of yours found under a faction's water costs 3 trust with it, and 10 if they had to hold her.** Every other faction you have met hears of one that was held, and trusts you 2 less. An apology by radio halves it.
- **The radio log and your colony's paper tell of a boat held, and of one given back.**

### Save compatibility

- Safe to update mid-game. Going back to an older version afterwards loses those entries of the trust ledger, and a paper that told of a held boat shows that story without its words.

## [0.588.0] - 2026-12-29 - Draft

Letters that come to something long after (docs/development/research-letters-and-payback.md, slice rw-s4, rows RW39 to RW41, RW43, RW48 and RW50), on the owner's go of 29 Dec 2026. Agent-authored, for the
owner's review: who may come to lead a people (decision card rw-friend-leads); every word of the letters and messages; at most 24 letters waiting for a home; the envelope's price for being opened early (half
the researcher's trust, 8 goodwill); the swindler's next town (15 to 120 days on, within 60 tiles, with as much put by), half the silver back and 5 goodwill; a year and six letters for a friend who leads,
with 12 goodwill, or 8 lost for a rival; the three moods. No setting is added, removed or given a new default.

### Added

- **Some letters come to something long after**, when something has really happened in the world. The new letter says which one it goes back to, and the old one gains a purple dot. Nothing counts down, and
  some never come to anything.
- **A researcher in trouble may leave you a sealed envelope.** It comes from somebody you have finished joint research with, while their town has a hard time. If the town falls, open it: it says where they
  are now, and their unfinished work goes into your next notes. Open it early and they will know.
- **Silver lost to a stranger may come back.** Weeks later another town pays the same swindler, and writes to you. Have them taken, for half your silver, or ask where they sleep and get a bandit camp as a
  quest.
- **A friend by letter may come to lead their people.** After a year of letters, a close friend with more Social skill than the one who would have led takes over when their leader is gone. Your colonist
  gets their first letter. A rival by letter may rise too.

### Changed

- **When a researcher's town falls, the message says so if they left you an envelope.**

### Save compatibility

- Safe to update mid-game. Swindles you paid for before this update don't count, unless the last letter is still to come. Going back to an older version forgets what was waiting, and an envelope's letter
  loses its button.

### For modders

- **A letter of the world's can wait for something to come true, with no code**: name a WorldFactDef in waitsFor, and give the letter r_latersubject and r_later, or another letter in thenWrites. The mail
  example mod has one.
- WorldFactDef has a WorldFactWorker with Check, CanBe and Make. LongAffairs.Look says that a fact of yours has just come true.
- WorldLetterWorker has MayWait, StillWaits, ComesTrue, WritesFrom, Keeps and GoesBack, which need not be overridden. WorldPost.WriteFrom has a letter written from one town.
- One new Harmony patch, a postfix on Faction.TryGenerateNewLeader.

## [0.587.0] - 2026-12-29 - Draft

What follows a missile strike, for trust and for towns' harvests (docs/development/strategic-submarine-world.md): slice sub-wm-s3, rows WM35 and WM37, on the owner's go of 16 Dec 2026. Needs D'thorga
Framework 0.973.0, in one commit with it. The trust figures are agent-authored ones the owner has not revised. No setting is added, removed or given a new default.

### Added

- **A missile strike costs trust with everyone who hears that it was yours.** The faction struck: 15 for a plain warhead, 40 for a nuclear one. Every other faction you have met: a fifth of that. The first nuclear strike of the game costs 20 more with all of them, once.
- **Fallout spoils towns' harvests.** A town under a nuclear warhead's fallout grows little until its fields are clean again: weeks downwind, years where it burst. Its card on the Ledger says **fallout on its fields**. Needs D'thorga Medical's radiation.

### Changed

- **A nuclear warhead of yours counts as a nuclear strike in the towns' economy**, as other mods' already did.
- **The warnings before a strike** in launch control and on the strike silo say when it would start a war.

### Save compatibility

- Safe to update mid-game. Going back to an older version afterwards is safe too: a harvest lost to fallout then reads as another cause.

## [0.586.0] - 2026-12-29 - Draft

Joint research papers keep the promises they make (docs/development/research-letters-and-payback.md, slice rw-s3, rows RW19 to RW22 and RW27), on the owner's go of 29 Dec 2026 and their card 3 (real
figures "wherever the game has them"). Agent-authored, for the owner's review: which figures each field shows; every word in the papers, letters and messages; how far is far enough for an open question
(15 °C, 800 m, 1,000 mm of rain); 6 goodwill for a copy of a last paper, and 3 lost with those whose town it was; +2 mood for being thanked. It no longer waits for the work that would let a person be known in a new body (toward slice sv-s2, not built). No setting is added,
removed or given a new default.

### Added

- **Research papers show real figures from your colony.** Where the game keeps figures for a field, the chart is drawn from them: work done by skill, the year's weather, words heard from each town.
  It has numbers on its axes and says what they are from. If they show nothing, the paper says that too.
- **A lost paper can be had again.** The town you wrote it with has a copy. If yours burns or is left behind, ask for it in **Mail and data**, under **Ask**. This works once for each paper, and for
  papers you already have.
- **When a town falls, your papers with it are the last copies.** Somebody may write and ask for one: its own people elsewhere, whoever took it, or strangers. A town you send one to keeps it for you as
  well.
- **A results paper leaves an open question, and you can answer it.** It asks about places colder, warmer, higher or wetter than both of yours. Finish other research in the same field with a town, at a
  home in such a place, and a fourth paper is written: a reply.
- **Papers thank the people who helped.** Whoever carried the papers or the samples, read them out, took the picture or worked on the town's own question is named, and is glad of it for four days.

### Changed

- **A chart with nothing measured in it says that it is a sketch**, on the papers you already have too.

### Save compatibility

- Safe to update mid-game. Papers from before keep their words and their charts. Going back to an older version afterwards forgets which papers were lost and which questions are open, and a paper with real
  figures shows a sketch.

### For modders

- **A new Def type, JointFigureSourceDef**, says where a paper's figure comes from. A figure with a point for each colonist needs no code. Fields of yours have sketches until one names them.
- JointPaperKindDef has leavesQuestion and thanksHelpers, and its worker has Prepare and Written.
- **What a paper says of its figure is a pack of its own**, PhobosRadio_JointPaperFigures: include it to use figure in your words. If you patched figure lines into PhobosRadio_JointPaperWords, move them.
- A paper's words may ask real, hasQuestion, hasHelp and met, and use counted, where and helped. The comment at the top of JointPapers.xml says when.
- Dialog_JointPaper is opened with Open, or made with something that reads a PaperSheetView.

## [0.585.0] - 2026-12-29 - Draft

Two upgrades show what they are (docs/development/fittings-catalogue.md): slice fg-s7.1, row FG9, on the owner's go of 29 Dec 2026. Needs D'thorga Framework 0.972.0. No setting is added, removed or given a
new default.

### Added

- **The repeater and the VLF receiver have a picture in the Upgrades window** and in the guide: the ones their vehicle and submarine versions already had. The other upgrades that sit inside a station get theirs later.

### Fixed

- **A raid that has destroyed your great work no longer sends a message that it leaves "none".** With nothing left standing there is no message.

### For modders

- The textures Phobos/Radio/Fittings/RepeaterKit and Phobos/Radio/Fittings/VlfReceiver now load without Vehicle Framework too. Their paths are the same.

### Save compatibility

- Safe to update mid-game. Nothing is saved.

## [0.584.0] - 2026-12-29 - Draft

What the world makes of the strategic submarine, the second part (docs/development/strategic-submarine-world.md): slice sub-wm-s2, rows WM8 to WM14, on the owner's go of 16 Dec 2026 and their cards of
18 Dec 2026. The boat herself answers from D'thorga Submarines 0.38.0, in one commit with 0.583.0 below. The figures (twice the strength, the 0.1 of tension) and the texts are agent-authored. No setting
is added, removed or given a new default.

### Added

- **A missile submarine at sea can hold back a war.** A neighbour that knows of yours and can't find her needs twice your strength before it begins a war on you or on a client state of yours. A line in **Tensions between neighbours** says so, and says when they have found her.
- **One that warned you of war may think again**, and tells you on the radio.
- **Tension has a part named Arms**: a known missile submarine makes a neighbour that is no friend a little more uneasy.

### Changed

- **Tensions between neighbours** has columns for treaties (Pact) and for Arms, so the parts in the table add up to the whole.

### Save compatibility

- Safe to update mid-game. Nothing new is saved. Without D'thorga Submarines nothing changes but the two columns.

### For modders

- Anything a power holds may deter: write a class with IPhobosDeterrent and add it with Deterrents.Add at start-up. The guide for modders says what it is asked.

## [0.583.0] - 2026-12-29 - Draft

The kinds of joint paper, the ways a round goes, what a town gives back and what carries mail are written as data, where they were fixed lists in code (docs/development/research-letters-and-payback.md,
slice rw-s2, rows RW24 and RW37), on the owner's go of 29 Dec 2026. Nothing plays differently by it: the next versions add new kinds. The example mod's paper is agent-authored. No setting is added,
removed or given a new default.

### Changed

- **Joint papers, rounds and mail are ready for new kinds.** Everything goes as it did before. Other mods can now add papers, ways to send a round, things a town gives back, and ways for mail to
  travel, and where one adds a way you choose yourself, the joint research window has an **Another way** menu for it.

### Save compatibility

- Safe to update mid-game. Papers on your shelves, rounds under way and mail in transit are read from the older save as what they were. Going back to 0.582.0 afterwards is not safe for them: papers would
  all read as first findings, and mail would wait for a satellite.
- A paper of a kind from a mod you remove stays, with its words and its name.

### For modders

- **Four new Def types in the Radio, each with a worker:** JointPaperKindDef, JointWayDef, JointPaybackDef and MailRouteDef. A kind of paper needs no code, and the mail example mod has one. The guide
  for modders says how each is used. Their workers may still change; the names of such Defs are kept, as saves hold them.
- **Two lists in code are gone:** the enums JointPaperStage and JointWay. JointPaper.Stage is now Kind (with KindLabel and Order), and JointRound.way is a JointWayDef; JointResearch.Send, SendRefusal and
  LeastWork take one. The keys PhobosRadioPapers_StageFindings, StageMethod and StageResults are gone: a kind's own label says it.
- **jointPaperFindingsAt and jointPaperMethodAt have left RadioRulesDef** for writtenAt on the two kinds of paper. A patch that sets them must set those instead.
- SatelliteMailItem's byMicrowave, byRadio and bySteps can be read and no longer set: what carries a piece is its route.
- A paper's words may ask kind== with a defName beside stage==.

## [0.582.0] - 2026-12-29 - Draft

One limit for all mail nobody asked for, and two rolls made facts (docs/development/research-letters-and-payback.md, slice rw-s1, rows RW8, RW28 and RW35), on the owner's cards 1, 4 and 11 of 29 Dec
2026 and their go the same day. The words, the kinds of town a stranger tells the truth from and the weights of who was right are agent-authored. **The setting "How busy the mail is" now does more**
(in the mod's settings, under Mail): it also holds how many letters nobody asked for each home gets. Its default stays Normal, and the setup wizard asks about it for the first
time. No setting is added or removed. A code guard, radio-unasked-mail, holds new letters to the limit.

### Added

- **Letters nobody asked for keep to a limit you choose.** Each home gets one every 2 days on Quiet, one a day on Normal and two a day on Lively. Answers, subscriptions, reports and your own people's
  mail come as before. What finds no room waits, and a friend's warning or a funeral always comes.
- **The postmark now tells you whether to believe a stranger.** A rich city may have a prince, a town with a good doctor may have the oil, and a map is worth trusting from close by. Once a letter has
  proved false, a line under it says what kind of town it came from.
- **When a joint researcher doubts your figures, better work wins.** Who was right follows from each side's skill, bench and hours, and the paper says so with both sides' figures. It was chance before.

### Changed

- The setup wizard asks how much mail you want that nobody asked for.

### Save compatibility

- Safe to update mid-game. A stranger's letter already in your mail keeps the truth it was written with, and so does a doubt already raised.

### For modders

- A stranger's letter (PhobosWorldLetterDef) may say where it is true with trueFrom, a list of kinds of town, in place of trueChance. A letter with trueChance works as before.

## [0.581.0] - 2026-12-29 - Draft

The satellites' half of what other factions know of the strategic submarine (docs/development/strategic-submarine-world.md): slice sub-wm-s1, rows WM2 and WM3, on the owner's go of 16 Dec 2026, in one
commit with D'thorga Framework 0.970.0 and D'thorga Submarines 0.37.0. The text is agent-authored. No setting is added, removed or given a new default.

### Added

- **Other factions' satellites picture your submarine and your strike silos.** One that passes in daylight, with nothing over them, shows its owners what you have and how many missiles it can carry. A roof, or smoke, hides them.
- **You are told, once for each**, when a satellite you know of has pictured one.

### Save compatibility

- Safe to update mid-game. Nothing new is saved by this mod. Update D'thorga Framework to 0.970.0 at the same time.

## [0.580.3] - 2026-12-29 - Draft

One saving from the owner's recording of 29 Dec 2026 (20261229-034610; round seven of docs/development/performance-savings.md): 260 ms of its minute, in runs of up to 25 ms. The saving itself
is not measured yet. No setting is added, removed or given a new default.

### Fixed

- **Fewer small hitches while colonists look for a research paper to read.** Whether the project in hand can be researched is now asked once a second, not once for every paper and every reader.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.580.2] - 2026-12-29 - Draft

One line toward slice rb-s3 of bombs from the C-27J's ramp (docs/development/ramp-bombs.md), in one commit with Framework 0.963.0 and D'thorga Vehicles 0.185.0. No setting is added, removed or given a new
default.

### Fixed

- **Joint research counts very large bombs as arms.** The project is new in D'thorga Vehicles.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.580.1] - 2026-12-29 - Draft

The owner's answer of 29 Dec 2026 to card seen-radar-note, "A note of its own for the radar", in one commit with Framework 0.960.0 (one run of the checks, as for 0.580.0). Test row 931 picked
its radar by the words of a note that has been sampled since 23 Dec 2026, the first ten machines of each kind a session, so one radar among some 950 machines might never be among them. The
row now reads the new note, radio.radar-noise. No setting is added, removed or given a new default.

### Fixed

- **A radar counted as radio noise is noted for testing every time.** With Note features as they are seen working (for testing) switched on, a radar of ours that counts as a noisy machine
  writes a note of its own, once a session. Nothing changes in play.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.580.0] - 2026-12-29 - Draft

The radio's share of the audit's follow-ups, in one commit with Framework 0.959.0 on the owner's word (little CPU to spare, so one run of the checks for all five pieces). The savings are those
round six of docs/development/performance-savings.md left for a session of their own, read against the owner's recording of 28 Dec 2026 (20261228-225318). **No physics changed**: every
answer is the one the old code gave, which game-free tests hold for the two that keep an answer (KeptNoiseTests, HfSearchRuleTests). **None is measured yet.** The half millisecond a tick
is an agent default, the bounce search's own. Left alone, as the recording shows no cost for them: HF storms, and the cable part of a home's sending. No setting is added, removed or given a
new default.

### Changed

- **Working out which towns a faction can be reached through no longer makes the game hitch.** Every few seconds one faction's reach from each home was worked out in one go, up to 74
  ms in a single tick on a large world. It is now worked through at most half a millisecond a tick, and the answer before stands until the new one is done. A reach asked for that
  nobody holds is still worked out at once.
- **The noise an antenna hears from machines near it is kept until a machine there changes.** It was summed again for every antenna every second. A machine switched on or off, built, taken
  down, or drawing different power throws away only what the antennas near it kept.
- **Counting the noisy machines on a map costs less.** No list is filled and no name written for machines that make no noise, and nothing is prepared for seen-in-play notes while they are
  switched off.
- **Small savings in the radio net.** The bands an antenna or a radio can use are kept until its upgrades change; the search for the best chain of repeaters works out each hop once; and
  three screens (a town's radio tab, line hum and the mail map) write their seen-in-play notes at one frame in fifteen, not at every frame.

### Fixed

- **A lost aircraft's camera is forgotten with it.** An aircraft destroyed with its camera switched on stayed in the save for good, and kept the camera's look running each second for nothing.

### For modders

- RadioRulesDef has a new figure, factionReachBudgetMsPerTick (0.5): the most of a faction's reach worked out in one tick. HfSearchRule.Walk is the planet-wide search as steps that can stop
  and go on, and gives what HfSearchRule.Best gives.
- KeptNoise keeps a sum by cell and throws away by block; AircraftPictures.Lost(aircraft) drops an aircraft's roll of pictures.

### Save compatibility

- Safe to update mid-game. Nothing new is saved. A camera kept for an aircraft lost before this version stays in that save, with its small cost.

## [0.579.1] - 2026-12-28 - Draft

Found by the audit the owner called on 28 Dec 2026, by reading the code of 23 to 28 Dec and their recording of that night (20261228-225318), with the savings
the owner asked for beside it. Every fix and its wording are the agent's choices, for the owner to revise (docs/development/performance-savings.md, round six). No setting is added, removed or
given a new default.

### Fixed

- **A linked vehicle standing at a colony with no antenna is counted as home there.** It needs no antenna to reach the map it stands on, yet it was left out whenever a linked vehicle somewhere
  else came before it in the list.
- **A line that never falls no longer says when it was last seen to.** The Lost on the way tooltip says how long ago a line's oldest tile was seen to only for a kind of line that can fall; a
  cable under the sea never is.

### Changed

- **The radio net costs a little less each tick.** Its round reads the clock once a link worked, not at every step; a feedline's loss and length are summed without making a new list reader each time; ground-wave
  figures are kept by biome; line hum is not worked out on a world with no lines, and its kept answers have more room; and a whip antenna's note is built only when seen-in-play notes want it.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.579.0] - 2026-12-28 - Draft

Found by the audit the owner called on 28 Dec 2026, in their recording of that night (20261228-225318): the hourly search for open orbit bounces held the game for 233 ms in one tick. Spreading it,
its budget of half a millisecond a tick and doing a home's first search at once are the agent's choices, for the owner to revise (docs/development/performance-savings.md, round six). No setting is
added, removed or given a new default.

### Changed

- **The hourly search for orbit bounces no longer stops the game for a moment.** A colony with a station that can bounce signals off things in orbit looked for every open bounce once a game hour,
  all in one go, which on a world with many settlements was a short freeze. It now does a little each tick over a few seconds, and the hour before's bounces stand until it is done. The first
  search after a game loads is still done at once.

### For modders

- RadioRulesDef has a new figure, bounceBudgetMsPerTick (0.5): the most an hour's bounce search takes in one tick, in milliseconds.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.578.0] - 2026-12-28 - Draft

Needs D'thorga Framework 0.958.0. Slice fh-s6.2, slice fh-s7 and slice fh-s8 of docs/development/framework-homes.md, on the owner's direction of 28 Dec 2026 and their card fh-launch-home ("Split it"):
missiles moved to the Framework's world part and process plants to a part of their own, so this mod is built again to find them, and five files of the Framework's vehicle systems that only this
mod's vehicle tie-in used moved here. No setting is added, removed or given a new default.

### Changed

- **Built for D'thorga Framework 0.958.0.** Launch control, launch bays and strike missions work as before; their code is in the Framework's world part, which loads whenever this mod is active.
- **A vehicle's radar jam buttons and the cover a vehicle driven by radio keeps to are this mod's own code now**, with Vehicle Framework. Nothing changes in play.
- **Two keys to launch a strike and What our nuclear warhead does to a town you cannot see**, two settings in D'thorga Framework's window, are shown there while this mod is active.

### For modders

- RadarJamButtons, RemoteCover, RemoteCoverRule, CommsInput and VehicleComms ship in this mod's vehicle tie-in (PhobosRadio.Vehicles.dll), under the same names and namespaces. Seven texts of the jam
  buttons moved with them.
- Launch control's Unload fuel button asks the launcher through the Framework's IPhobosLaunchFuel, and no longer names CompPhobosLaunchPropellant.

### Save compatibility

- Safe to update mid-game. Update D'thorga Framework to 0.958.0 at the same time: with an older Framework this version would not load.

## [0.577.1] - 2026-12-28 - Draft

Needs D'thorga Framework 0.957.0. This is slice fh-s6.1 of docs/development/framework-homes.md, on the owner's direction of 28 Dec 2026: the world code this mod builds on (territory, towns, plans of attack,
dispatches, the sky, the sea, the radar sum) moved from the Framework's core into its world part, and this mod is built again to find it there. No setting is added, removed or given a new default.

### Changed

- **Built for D'thorga Framework 0.957.0**, which keeps its world code in a part that loads whenever this mod is active. Nothing changes in play.
- **Fallen power lines start fires and Enemies tap power lines**, two settings in D'thorga Framework's window, are shown there only while this mod is active.

### Save compatibility

- Safe to update mid-game. Update D'thorga Framework to 0.957.0 at the same time: with an older Framework this version would not load.

## [0.577.0] - 2026-12-28 - Draft

Needs D'thorga Framework 0.956.0. Slice fh-s3.3 of docs/development/framework-homes.md, on the owner's card fh-core-buildings ("each follows its code") and their word of 28 Dec 2026 to go through fh-s2
and then fh-s3: power lines across the world map moved here from the Framework's core, as only this mod uses them: the line transformer, the lines and their wires, the four power places, the undersea
power cable, the contracts with towns, their texts and pictures, and three game-free rules. The moved Defs and texts are word for word as they were, agent-authored and held for the owner's review as
before. No setting is added, removed or given a new default; the four power line settings stay in D'thorga Framework's settings window.

### Changed

- **Power lines across the world map are now this mod's own**, where D'thorga Framework carried them before: the line transformer, the dam, the wind ridge, the geothermal plant and the solar field,
  the undersea power cable and power sold to towns. Planning, laying, mending and selling work as they did. Nothing changes in play.

### For modders

- The classes of Phobos.Framework.PowerLines and the rules PowerLineRule, PowerStationRule and PowerFlowRule now ship in this mod's code file, under the same names and namespaces. The Defs keep their
  names (PhobosFramework_LineTransformer, PhobosFramework_PowerLine, PhobosFramework_PowerDam and the rest) and are in this mod's PowerLines.xml, PowerStations.xml and PowerCable.xml; their pictures
  keep their paths.
- The towns a power line angers are found through the Framework's new WorldLineHarm.TownsNear, shared with fuel and water lines.
- The dev-mode actions under Power lines are this mod's; the three under World lines stay in the Framework.

### Save compatibility

- **Safe to update mid-game with D'thorga Framework 0.956.0 updated together.** Every class keeps its full name, so transformers, lines, power places and contracts load as they were.

## [0.576.0] - 2026-12-28 - Draft

Needs D'thorga Framework 0.953.0. Slice fh-s3.2 of docs/development/framework-homes.md, on the owner's go of 28 Dec 2026 ("Go ahead with the tapes kit next"): the tapes kit moved here from the
Framework's core, as only this mod uses it: the tape, its wallet, the tapes window, the shelf's tab, the list of screens, their texts and pictures, and four game-free rules. The moved Defs and texts
are word for word as they were, agent-authored and held for the owner's review as before. No setting is added, removed or given a new default.

### Changed

- **Tapes, tape wallets and the tapes window are now this mod's own**, where D'thorga Framework carried them before. Recording, playing, shelving and wallets work as they did. Nothing changes in play.

### For modders

- The classes of Phobos.Framework.Tapes, the tapes window and the shelf's tab (Window_PhobosTapes, TapeRow, ITab_PhobosTapeShelf), and the rules KinTapeRule, ScreenRule, TapeShelfRule and TapeWearRule
  now ship in this mod's code file, under the same names and namespaces. The Defs Phobos_Tape, Phobos_TapeWallet and Phobos_Screens are in this mod's TapeKit.xml, and their pictures keep their paths.
- The tape shelf fills the Framework's new IPhobosBookKeeper, which is how the Framework's filing job puts a tape on it.
- The patch that keeps tapes from being read as novels now has the Harmony ID PhobosDthorga.RadioFramework.Tapes.

### Save compatibility

- Safe to update mid-game. Update D'thorga Framework to 0.953.0 at the same time: tapes, wallets, shelves and their wear are found again under the same names.

## [0.575.0] - 2026-12-28 - Draft

Needs D'thorga Framework 0.952.0. Slice fh-s5.3 of docs/development/framework-homes.md, on the owner's direction of 28 Dec 2026: 33 game-free rules only this mod uses moved here from the Framework's
core, with their tests. No setting is added, removed or given a new default.

### Changed

- **This mod now carries its own arithmetic for towns, treaties and warnings**, which D'thorga Framework carried before: client states, treaties, insurance, loans, supply deals, the gazette, raid and
  missile warnings, air zones and launch control. Nothing changes in play.

### For modders

- Thirty-three rule classes of Phobos.Framework.Rules (ClientStateRule, TreatyRule, InsuranceRule, GazetteRule, RaidWarningRule, LaunchControlRule and others) now ship in this mod's code file, under the
  same names and namespace.

### Save compatibility

- Safe to update mid-game. Update D'thorga Framework to 0.952.0 and D'thorga Industry to 0.11.2 at the same time.

## [0.574.0] - 2026-12-28 - Draft

Needs D'thorga Framework 0.950.0. Slice fh-s3.1 of docs/development/framework-homes.md, on the owner's direction of 28 Dec 2026: the kit by which towns take up works of their own moved here from the
Framework's core, as only this mod and D'thorga Industry use it. No setting is added, removed or given a new default.

### Changed

- **This mod now keeps the ledger of towns' own works** and each town's purse for them, which D'thorga Framework kept before. Nothing changes in play.

### For modders

- The classes of Phobos.Framework.Initiatives now ship in this mod's code file, under the same names. A mod that adds a town's choice refers to this mod.

### Save compatibility

- Safe to update mid-game. Update D'thorga Framework to 0.950.0 and D'thorga Industry to 0.11.1 at the same time.

## [0.573.0] - 2026-12-28 - Draft

A hostile faction whose satellite pictured a ship being built in an open dock sends its next raids to her first, for a while (docs/development/strategic-submarine-yard.md, "As built: raiders go for her
first, for a while"; the owner's card yd-raid-first, "Her first, for a while"; test rows 3312 to 3314). Needs D'thorga Framework 0.946.0. No setting is added, removed or given a new default;
"Hostile satellites aim raids" says more.

### Added

- **Raiders go for a ship you are building in an open dock**, if their faction's satellite pictured her in the last five days. They spend up to three hours on her before anything else, undoing work on
  the stage under way, then go on with their raid. Finished stages are safe, and she can't be destroyed. The raid's letter says so, and a message says when they leave her.
- **A roof over the dock keeps her out of their pictures.** The setting Hostile satellites aim raids, on by default, turns this off with the rest of what their satellites do for raids.

### Changed

- **The message that a hostile faction's satellite has pictured her now warns** that their next raid may go for her first.

### Fixed

- **A raid's letter no longer says that raiders go first for your jammer, generators or stores when they won't.** Sieges, raiders who gather before they attack, psychic ritual sieges and shamblers never
  did, though the letter could say so. A jammer they had tracked down is still known to them for their next raid.

### Dependencies

- Needs D'thorga Framework 0.946.0 or newer.

### For modders

- This works for any thing with PhobosNoticedWorkExtension, so for another mod's ship too.

### Save compatibility

- Safe to update mid-game. Raiders on their way to such a ship are saved with the map, so don't take this mod out while they are there.

## [0.572.2] - 2026-12-28 - Draft

The rest of 0.571.1's mend: three more places read a town's goods with nothing to catch a broken item (docs/modding/mistakes.md, "One broken item that stops the whole round" and "An error after an
incident sends it again"). Found by reading the code; none was reported in play. Needs D'thorga Framework 0.945.2. No setting is added, removed or given a new default.

### Fixed

- **One town's broken goods no longer lose the whole market circular.** That town is left out and the rest are sent. In any list of prices, one broken item, of the town's or of yours,
  is left out and the others stay.
- **A broken item in a town's shop no longer upsets a caravan that read your paper.** The caravan brings nothing more and trades as usual. The error could have made the same caravan
  arrive again and again.
- **A credit union's broken shop no longer stops the others for the day.** Your other accounts still get their dividends, and your loans go on.
- In each case the game's log names the first broken item or town it meets.

### Dependencies

- Needs D'thorga Framework 0.945.2 or newer.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.572.1] - 2026-12-28 - Draft

The strategic submarine's plan is shared as a strategic weapon (docs/development/strategic-submarine-yard.md, YD15; the owner's card yd-plan-field). No setting is added, removed or given a new default.

### Changed

- **Joint research on the strategic submarine is now in the field of strategic weapons**, with strike missiles, silos and warheads. It was in arms. Look for a town that works on
  strategic weapons to share it with.

### Save compatibility

- Safe to update mid-game. Research already shared is kept.

## [0.572.0] - 2026-12-28 - Draft

Every radar building is on D'thorga Framework's list of what transmits, while it does: attack runs' AR25 and the first half of RD18 (docs/development/radar-and-air-defence.md, "RD18, our half,
as built"; test rows 3273 and 3274). Needs D'thorga Framework 0.944.0. No aircraft of ours carries an anti-radar missile yet. No setting is added, removed or given a new default.

### Added

- **An aircraft's anti-radar missile homes on another faction's radar**: a gap-filler, air-search or long-range radar, or the guidance radar of a missile battery. With no power, switched off
  or between two short bursts, a radar gives it nothing to follow.
- **Direction-finding sets and arrays now hear another faction's radar buildings on a map**, such as a town's missile battery, and draw a line towards each while it sends.
- **Your own radars are in no new danger.** Nothing of an enemy's can fire such a missile.

### For modders

- A fire-control radar takes megahertz: the frequency it is heard on, or 0 for every band.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.571.1] - 2026-12-28 - Draft

The second half of the mend for the error that stopped the trade net on 27 Dec 2026 (test row 916; docs/modding/mistakes.md, "One broken item that stops the whole round").
0.559.1 took away its cause, an empty antenna crate in a town's stock; this keeps any other broken item, of any mod's, from doing the same. No setting is added, removed or
given a new default.

### Fixed

- **One broken item in one town no longer silences the evening trade net.** The item, or the town if none of its goods can be read, is left out, and every other town is still
  heard. The game's log names the first one it meets. The same goes for a town's news letters and for calls from a town you deal with often.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.571.0] - 2026-12-28 - Draft

An aircraft told to be quiet keeps to its beam and only listens to the rest, and one that jams is heard: slice f35-s6 of the F-35B's design
(docs/development/vehicle-f35b-signature-sensors.md, "Jamming and silence, as built"; test rows 3256 to 3258, and 3253 with new words). Needs D'thorga Framework 0.943.0. No aircraft that
carries a data link has shipped yet. No setting is added, removed or given a new default.

### Added

- **Other factions' stations hear an aircraft that jams a radar**, as they hear a radar at full power, and warn their missile sites. The message says it was the jamming.
- **The aircraft's text says which radar it jams**, on the ground, over a map and in flight.

### Changed

- **At quiet, an aircraft's wide data link only listens.** It still shares what it sees by the narrow beam with those beside it, and it also sees what those farther off see, without sending
  them anything.
- **At quiet, nothing it sees goes home by its ordinary radio.** It goes home only by the beam, through another aircraft whose wide link sends.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.570.0] - 2026-12-28 - Draft

Data links between aircraft, and home: slice f35-s5.3 of the F-35B's design (docs/development/vehicle-f35b-signature-sensors.md, "Her sensors, as built"; test rows 3250 to 3253). Needs
D'thorga Framework 0.941.0. No aircraft that carries a link has shipped yet. No setting is added, removed or given a new default.

### Added

- **What one aircraft sees, the others see.** Aircraft and vehicles joined by data link share what their own radars and heat warnings find. Each contact is on the radar scope once, and says
  who sees it. A link passes on through as many as it takes.
- **The narrow link** is a beam between two that are within about four world tiles of each other. Hardly anybody else can hear it.
- **The wide link** reaches everybody with the same set as far as the horizon: about 26 tiles between two high aircraft. Anybody who listens hears it as far.
- **The wide link reaches home**, about 13 tiles from a high aircraft, if the home has a working radio station or radar. What the aircraft and those joined to it see is then on the home's
  radar picture, at once or nearly so.
- **An aircraft told to keep silent still sees what others see.** It sends nothing, so nobody hears it, but it still listens to the wide link.
- **Other factions' radar sites hear a wide link** as they hear a radar, and warn their missile sites. The message says it was the link.
- **The aircraft's text says who it shares with**, and why a link does not work.

### Compatibility and limits

- High ground between two aircraft cuts a link. A hostile jamming field over a map drowns the wide link, but not the beam.
- The pictures an aircraft's camera takes still come home in the aircraft.

### Save compatibility

- Safe to update mid-game. Nothing new is saved: who is joined is worked out again after a load.

## [0.569.0] - 2026-12-28 - Draft

Pictures an aircraft takes on its way over the world map: slice f35-s5.2 of the F-35B's design (docs/development/vehicle-f35b-signature-sensors.md, "Her sensors, as built"; test row
3249). Needs D'thorga Framework 0.940.0. No aircraft that carries a camera has shipped yet. No setting is added, removed or given a new default.

### Added

- **An aircraft with a camera pictures what it passes on the world map**: towns, camps, convoys, fights, wrecks and ruins within a tile and a half. By day the pictures are in light, by
  night in heat. They are sharp, because the aircraft is near. It holds twelve, and takes no second picture of a place within 12 hours.
- **Picture places passed**, a switch on the aircraft and on its flight. It starts off, because a researcher needs about two hours for each picture.
- **The pictures come home in the aircraft.** Once it stands on a home map they are on the home's data store, or its shelf, and are read at the same research benches and computers as a
  satellite's. What is found goes on the world map with its date, and the place counts as surveyed from the air.

### Changed

- **Marks from pictures are forgotten in time even with no recon satellite in orbit.** Until now nothing cleared them away then.

### Save compatibility

- Safe to update mid-game. The pictures aboard and the switch are saved with the colony's other pictures.

## [0.568.0] - 2026-12-28 - Draft

What an aircraft's new sensors find: slice f35-s5.1 of the F-35B's design (docs/development/vehicle-f35b-signature-sensors.md; test rows 3243 to 3246). Needs D'thorga Framework 0.939.0.
No aircraft that carries them has shipped yet. No setting is added, removed or given a new default.

### Added

- **Aircraft and missiles seen by their heat**, by an aircraft with a heat warning, with its radar off the air. The hotter the engine, the further off it is seen: an open afterburner
  from about three times as far, a stopped engine from a third as far. Fog and rain over a map shorten it. What it finds is on the same scope and world map as what a radar finds, and says so.
- **Better direction finding from an aircraft with listening gear**: a bearing good to a degree instead of three, on signals ten times weaker.
- **What direction finding finds on the world map is written into what your colony knows**, with how sure it is.

### Changed

- **The radar scope shows the contacts of all an aircraft's radars and of its heat warning together**, each thing once. Its heading grows with what it has to say, and a line too long for
  its row can be read in full by hovering over it.
- **A radar turned down is heard from less far** by other factions' stations, by the same rule as every transmitter.

### Save compatibility

- Safe to update mid-game. What your colony learned by listening is saved with the rest of what it knows.

## [0.567.0] - 2026-12-28 - Draft

What a colony's great works and its own trade do to its region (slice sub-yd-s7; docs/development/strategic-submarine-yard.md, YD27 to YD29; the owner's card yd-region-notice). Needs D'thorga
Framework 0.937.0. The figures and the words are agent-authored. No setting is added, removed or given a new default.

### Added

- **What you buy and sell moves a town's prices**, from the next quadrum. Buy much of its metal and metal grows dearer there; sell it much and it grows cheaper. Prices stay inside the span they always had.
- **A town may offer to supply what you are building**: a dry dock's great hull, so far. It must know of it, and its halls must make something it needs. Have the goods brought by its caravan or collect them.
- **Traders talk when you buy a great deal of metal for a hull**, and your paper prints it.
- **Another faction's satellite pictures a great hull in an open dry dock.** A roof over it hides it.

### Fixed

- **Goods you ordered from a town can always be bought from the caravan that brings them.** If its kind of trader did not deal in them, they came and went unsold.
- **What you buy and sell at a town's shop, mine or farm counts as trade with that town**, as at its own trader: towards its radio, its promises and its prices.
- **An order held at a town's shop that has closed is handed over by the town's own trader.** It could not be collected, and cost you goodwill.

### For modders

- Dev actions under Great works make every people hear of a hull being built, and ask the towns for an offer at once.

### Save compatibility

- Safe to update mid-game. Prices take in your trades from now on, not from before.

## [0.566.0] - 2026-12-28 - Draft

Where the submarines' new research falls in joint research (toward slice sub-yd-s4; docs/development/strategic-submarine-yard.md, YD15; the owner's card yd-research-field). No setting is added,
removed or given a new default.

### Added

- **Dry docks and pressure hulls can be researched together with towns**, among their work on making things, and the strategic submarine's plan among their work on arms. Towns that share in it learn
  what you are planning.

### Save compatibility

- Safe to update mid-game.

## [0.565.1] - 2026-12-28 - Draft

The radars' part of D'thorga Framework 0.931.0 (docs/development/vehicle-f35b-signature-sensors.md, "How she is seen, as built"; test row 3239). Needs that version of the Framework. No
setting is added, removed or given a new default.

### Changed

- **Your radars see an aircraft by what hangs on it**: one with bombs under its wings shows from further off than a clean one. No aircraft that carries any has shipped yet, so every
  aircraft is seen as before.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.565.0] - 2026-12-28 - Draft

Needs D'thorga Framework 0.915.0. The owner's direction of 28 Dec 2026: data cables "just like vanilla power conduits in ALL respects" (docs/development/computers-kit.md, "The cable as a
conduit"; test rows 2381, 2382 and 3189 to 3191). The cable's figures are the game's own conduits'; the waterproof cable's words and picture are the agent's. No setting is added, removed or
given a new default.

### Added

- **Waterproof data cable** crosses shallow water and mud, for 10 steel a cell.
- **Deconstruct data cable**, a tool in the Radio tab, takes up cable and nothing else, and shows what lies under the floor.

### Changed

- **Data cable is laid just like a power conduit**: it joins every computer and radio station it touches, at any length, with no switch. Place one kind over another to swap it.
- **Data cable is as tough as a power conduit**, and data cable under the floor as a hidden one: it does not burn, and raiders leave it alone. It takes twice as long to lay as before.
- **A network switch is only for cutting a network in two.** Switched off or without power, it stops the cable there.

### Balance

- Deconstructing data cable gives no steel back, as with power conduits.

### Save compatibility

- Safe to update mid-game. Cable already laid takes on the new figures, and a run that joined nothing for want of a switch now joins.

## [0.564.1] - 2026-12-28 - Draft

The silo's part of D'thorga Framework 0.914.3 (docs/development/archive/launch-kit.md, "Launch weather"; test row 3188): its note for the test list tells a flashstorm's hold from a
thunderstorm's. Needs that version of the Framework. No setting is added, removed or given a new default.

### Fixed

- **A satellite silo holds its launch during a flashstorm**, and for 30 minutes after it, as it does for a thunderstorm. The rocket used to go up through the lightning.

### Save compatibility

- Safe to update mid-game.

## [0.564.0] - 2026-12-27 - Draft

What the radio noise assessment left open, each on the owner's card: slice mn-s1, slice mn-s2, slice mn-s3 and slice mn-s4 (docs/development/radio-machine-noise.md,
"Ignition, storms and the dish"). The figures and the words are agent-authored. **A setting is added: Thunderstorms crackle on HF, on by default** (under data links,
and in the setup wizard). Needs D'thorga Framework 0.914.0.

### Added

- **Thunderstorms crackle on HF.** A storm fills the HF bands with static, worst on 160 m and 80 m, and fades over about 7 hours as it moves off. Go up in frequency, or
  wait. Places within about 290 km hear it too. VHF, UHF and microwave hear none of it, and a noise blanker does not help.
- **With a barometer or a thermometer screen, you hear a storm coming.** The static grows for hours before it arrives, even when the forecast missed it, and the radio log says
  about how far off it is.
- **An HF antenna, the link sheet and a weak link's reason say when a storm is to blame.**
- **A petrol vehicle clicks on nearby radios while its engine runs**, yours, a visitor's or a raider's. Diesels, turbines and electric vehicles are silent. A noise blanker cuts
  it, and its line says so when you select the vehicle.

### Changed

- **A microwave dish no longer makes noise by its own electronics**, so it can stand beside an antenna that listens. The amplifier of a troposcatter set, or a laser, is
  still heard.

### Save compatibility

- Safe to update mid-game.

### For modders

- **ownPowerShielded** on a machine noise rule: only the power a machine uses beyond its Def's own is heard.
- **CarriedNoises.Register**: radio noise from something that is no building, asked for once a noise snapshot.
- **ignitionDbm** in the machine noise rules Def: a running petrol engine's level.

## [0.563.1] - 2026-12-27 - Draft

The radio noise assessment of 27 Dec 2026 (docs/development/radio-machine-noise.md, "The assessment of 27 Dec 2026"): machines the rules judged wrongly.
Which kind of noise each makes is agent-authored. No setting is added, removed or given a new default.

### Fixed

- **A great telescope no longer hears its own power supply.** Once built it deafened itself, often with a hundred times the noise of its place, so no
  quiet spot helped. It now hears about what the mouse showed when you placed it. A tape already half full keeps what it heard so far.
- **Satellite dishes, tracking beams and the bounce array no longer hear themselves either**, so they pick up weaker signals.
- **Reactors and steam plants are no longer taken for engines**, and D'thorga Chemistry's plants, line pumps and line transformers no longer count as
  unknown electronics. A noise blanker helps beside a chemical works, and not beside a reactor.
- **Missile-defence guns and lasers are nearly silent while they wait**, as turrets are.

### Save compatibility

- Safe to update mid-game.

## [0.563.0] - 2026-12-27 - Draft

A town's prices hold at its mines and farms too, for D'thorga Industry: slice wi-s4.9 (docs/development/world-industry-slice-4.md, piece 9). The words are
agent-authored. No setting is added, removed or given a new default. Needs D'thorga Framework 0.913.0.

### Added

- **What you buy at a town's mine, farm, mill or salvage yard costs what it costs in that town**: dear where the town is short of it, cheap where it has
  plenty. This needs D'thorga Industry.

### Save compatibility

- Safe to update mid-game.

## [0.562.0] - 2026-12-27 - Draft

A recon satellite's close look also surveys the ground: slice wi-s4.7 (docs/development/world-industry-slice-4.md, piece 7). The words are agent-authored. No
setting is added, removed or given a new default.

### Added

- **A close look shows the ground it was taken of**: once somebody has read the whole picture, by camera or by radar, its tile is surveyed. This needs
  D'thorga Industry.

### Save compatibility

- Safe to update mid-game. Pictures already read survey nothing; the next one does.

## [0.561.0] - 2026-12-27 - Draft

World industry works out how much of what each town's places gave was used or sold: slice wi-s4.6 (docs/development/world-industry-slice-4.md, piece 6). Only
D'thorga Industry's towns have places. The words are agent-authored. No setting is added, removed or given a new default.

### Changed

- **News of towns' places is told with their halls' news**: at most five lines a quadrum in the radio log, and the rest as a count.

### Save compatibility

- Safe to update mid-game.

## [0.560.0] - 2026-12-27 - Draft

What towns make now counts the mines, farms, mills and salvage yards on their land: slice wi-s4.5 (docs/development/world-industry-slice-4.md, piece 5). Only
D'thorga Industry's towns have any. The words are agent-authored. No setting is added, removed or given a new default.

### Changed

- **A town's makes, prices and deals count its places on the world map**, where D'thorga Industry is installed. The place moves part of the town's own work, so
  the town makes no more in all.
- **Taking D'thorga Industry out brings its towns no hard times**, now that their places give them goods too: they take the next quadrum as their usual, and
  the deals that hung on those goods end with nobody at fault.

### Save compatibility

- Safe to update mid-game.

## [0.559.3] - 2026-12-27 - Draft

The cable hut turns (slice wl-s8; docs/development/world-lines.md, WL29): its back and side are the owner's picks of 27 Dec 2026, AI-generated, with the roof's vent and hatch
turned by script after the owner's note. No setting is added, removed or given a new default.

### Changed

- **The cable hut can be turned before you place it.** Its door, its back and each side have a picture of their own.

### Save compatibility

- Safe to update mid-game. A hut already built looks as it did.

## [0.559.2] - 2026-12-27 - Draft

The cable hut has its own picture (slice wl-s8; docs/development/world-lines.md, WL29): the owner's pick of 27 Dec 2026, AI-generated, in place of the stand-in. No setting
is added, removed or given a new default.

### Changed

- **The cable hut has a painted picture of its own**: a small brick hut with a green steel door, and the telephone cables going into the ground beside it.

### Save compatibility

- Safe to update mid-game. A hut already built shows the new picture.

## [0.559.1] - 2026-12-27 - Draft

The error that stopped the trade net on 27 Dec 2026 (test row 916): the packed wire antenna, the crate a dipole travels in, had the antennas' trade tag since
0.475.0, so a trader could stock the crate itself (docs/modding/mistakes.md, "An empty crate in a trader's stock"). The words are agent-authored. No setting is
added, removed or given a new default.

### Fixed

- **A trader no longer stocks an empty antenna crate.** Now and then a shop picked the crate a wire antenna travels in, with no antenna in it. That gave an error
  when the shop's goods were made, and could stop the day's trade net. Traders go on selling and buying the antennas themselves.

### Save compatibility

- Safe to update mid-game.

## [0.559.0] - 2026-12-27 - Draft

The big transmitters get hot by what they send (slice ms-s8.4; docs/development/machine-systems.md; the owner's card of 27 Dec 2026: "Only the big ones"). The words
and figures are agent-authored. No setting is added, removed or given a new default.

### Added

- **A big transmitter that sends for too long gets too hot, and falls to a quarter of its power until it has cooled.** It is so for the heavy linear amplifier, the ELF
  transmitters and the VLF stations. At 95 °C it falls, and below 75 °C it goes back up by itself. Its Machine tab shows the temperature, and an alert says when.
- **Cooler air and shorter sending keep it at full power.** Kept below about 25 °C, these three never get too hot. The smaller amplifiers and the radios do not heat this way.

### Changed

- **A jammer too hot goes on sending at a quarter of its power.** It used to stop altogether. In mild weather it gets there after about the same hours as before, sooner
  in the heat and later in the cold.
- **Jammer cooling now sheds heat half as fast again**, so a jammer at its own power never gets too hot in mild weather. An amplifier stage without cooling is soon too
  hot in all but cold weather.
- **Less power reaches less far, everywhere you read it**: a station's coverage picture, a jammer's noise, a VLF station's reach, and how deep an ELF bell is heard.

### For modders

- New comp CompProperties_SendingHeat, effect Effect_LowerSending, input Input_SendingPower and interface ISendingHeat, all in Phobos.Radio, for a transmitter of your
  own. CompProperties_Amplifier takes fullWasteWatts.
- CompProperties_Jammer no longer has hoursToHot, hoursToCool and restUntil: a jammer's heat is a system on its machine comp. The upgrade figure jammerCoolingFactor is
  gone; an upgrade moves the parameter coolingPerHour instead.

### Save compatibility

- Safe to update mid-game. A jammer keeps the heat it had, and one that was resting starts to send again, at a quarter of its power, until it is cool.

## [0.558.0] - 2026-12-27 - Draft

A telephone cable ends at a small building at home that can be lost and mended (toward slice wl-s8; docs/development/world-lines.md, WL29; the owner's card of 27 Dec
2026: "Yes, a cable hut"). The words and figures are agent-authored, and the hut's picture is a stand-in until the owner picks a painted one. No setting is added,
removed or given a new default.

### Added

- **A cable hut, where a telephone cable comes in at home.** It costs 100 steel and 3 components and takes 60 W, after Microelectronics. Below half its hit points, or
  with no power, no call and no data goes by the cable: they go by radio or another way if there is one, until somebody mends the hut or the power is back.

### Changed

- **A telephone cable laid from now on needs a cable hut at each home it reaches.** A town needs none, and a second hut at home keeps the cable working when the first
  is wrecked. The hut, the radio station, the cable window and the call menu each say what is wrong and what to do.

### Save compatibility

- Safe to update mid-game. A cable already laid goes on working at your homes with no hut.

## [0.557.1] - 2026-12-24 - Draft

More of what you play is noted by itself, for testing (slice ta-s10, slice ta-s4.3 and slice ta-s6.1; docs/development/accepting-tests.md; the owner's go of 24 Dec 2026).
The words are agent-authored. No setting is added, removed or given a new default, and nothing plays differently.

### Changed

- **With Seen in play on, the game notes more of what it did**: beacons heard hours apart, mail lost with its HF link, a town's radar and all it told you, a
  friend's picture kept, a raid seen far out with the alarm kept quiet, tapes read faster, and more. Each is read back from the game.

### Save compatibility

- Safe to update mid-game.

## [0.557.0] - 2026-12-24 - Draft

Needs D'thorga Framework 0.900.0. The newspaper's two printers wear (slice ms-s8.1 of docs/development/machine-systems.md); figures and words are agent-authored. No
setting is new: D'thorga Framework's "Parts of working machines wear" and "How fast they wear" govern it.

### Added

- **Ink dries on the stencil duplicator's drum as copies are printed.** After about 20 hours of printing it goes slower until a builder cleans it, which takes no
  materials.
- **The rotary press wears its rollers.** After about 40 hours of printing it goes slower, and a builder covers them again for 15 cloth and 5 steel.

### Save compatibility

- Safe to update mid-game. Printers already standing begin clean and new.


## [0.555.1] - 2026-12-24 - Draft

Follows D'thorga Framework 0.896.0, which it needs (slice wl-s5; docs/development/world-lines.md, WL21). No setting is added, removed or given a new default.

### Changed

- **Machines help build a far radar site**: a drill rig, an excavator or a helicopter with the people there speeds up each stage, for its fuel.

### Save compatibility

- Safe to update mid-game.

## [0.555.0] - 2026-12-24 - Draft

Calls by telephone cable (slice wl-s4; docs/development/world-lines.md, WL16 to WL18; the owner's go of 24 Dec 2026). It needs D'thorga Framework 0.895.0.
The figures and the words are agent-authored. No setting is added, removed or given a new default.

### Added

- **Lay a telephone cable to a town and call it without a radio signal.** Nothing is misheard, nobody jams it, and no enemy overhears you. Plan it from a home
  with a radio station, and send a caravan with steel; it needs Microelectronics.
- **A trader you ask for by cable cannot be waylaid** by an enemy who heard you call. Call from the desk, as a hand-held is still heard on the way to it.
- **It crosses the sea too**, with a mod that has boats: a boat lays that part, and a submersible digs it in.
- **It carries mail, radar pictures and orders between your own places**, over 50 times as fast as a power line does.

### Save compatibility

- Safe to update mid-game.

## [0.554.0] - 2026-12-24 - Draft

Client states and Silence the Witnesses, on the owner's word of 24 Dec 2026 (CS15 in docs/development/client-states-wars-diplomacy.md). Nothing changes without that mod. The figures and the words are agent-authored. No setting is added, removed or given a new default.

### Added

- **Client states keep your secrets, with Silence the Witnesses.** While a client's loyalty is above 20, its people are no witnesses to what your colony does to others: skulls, bodies, captives and killings. Word of a skull already on its way to such a client is dropped as it arrives.
- **What you do to a client's own people costs less goodwill the more loyal it is**: about half at loyalty 65, a quarter at 100.
- **The Client states page says whether a client's people keep quiet.** At loyalty 20 or below they talk, as any other faction's would.

### Save compatibility

- Safe to update mid-game.

## [0.553.0] - 2026-12-24 - Draft

The launch silo waits for a satellite whose upgrades are not finished (slice uq-s2; docs/development/upgrade-queues.md, UQ10). It needs D'thorga
Framework 0.885.0. The words are agent-authored. No setting is added, removed or given a new default.

### Changed

- **Queue a satellite's upgrades, and the silo waits for them.** Order several on a satellite lying at home, and they are fitted one after another.
  Colonists load it once the queue is empty.
- **The silo says so** while the only satellite it can take still has upgrades to come, instead of saying there is none in stock.

### Save compatibility

- Safe to update mid-game.

## [0.552.0] - 2026-12-24 - Draft

Troposcatter at repeater masts (RU13 in docs/development/radio-upgrades-review.md), and three things that worked but were never said where one looks: the laser, the listening post and a radar site's bearing. Troposcatter had been refused at every mast since 0.187.0, and stayed so after masts took generators in 0.488.0. No setting is added, removed or given a new default.

### Added

- **A repeater mast can run a troposcatter link.** Leave radioisotope generators there with 1,000 W to spare for each set in use: one of 1,200 W, or two of 600 W. A radar site can too, with what its radar leaves over.
- **Fittings, a button on every repeater mast**, lists what it can be given and what each costs: a listening post, a weather station, a radio beacon and the rest. A caravan at the mast still fits them.
- **An over-the-horizon radar site states its bearing**: a receiver's, with the two edges of what it watches, and the bearing its sender sends on.

### Changed

- **A troposcatter link that cannot work says which end is short, and of what**: the watts a mast has and needs, or the dish with no set. Aiming a dish past the horizon now says so too, where it only spoke of the planet's curve.
- **Change band... says how the laser stands.** It was never one to choose: with a laser head on both dishes it carries the link by itself in clear air.
- **On light, a link's tile reads The most by radio**, as light runs far past it.

### Balance

- A mast's generators feed its weather station, listening post and beacon first, then troposcatter, then its repeater radios' amplifiers.

### Save compatibility

- Safe to update mid-game. Dishes with a set already at a mast need only the generators.

## [0.551.0] - 2026-12-24 - Draft

Missile batteries laid out freely, and a battery that says what it is missing (RD37 in docs/development/radar-and-air-defence.md). The reach, cost and texts are the agent's, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **Missile launchers can stand anywhere on your map.** Fit buried launch cables (150 steel, 4 components) to a fire-control radar, and it guides its launchers, and helps your gun turrets aim at aircraft and falling pods, however far off they stand.
- **An alert when a missile launcher can never fire.** It names each launcher with no fire-control radar of its own kind in reach, and says what to build or move.
- **Rings and links while you place a battery.** Green reaches, red is too far, and planned buildings count, so a whole battery can be laid out at once.

### Changed

- **Launchers and fire-control radars name what they wait for**: the exact radar or launcher, its reach, and how far off the nearest one is.

### Save compatibility

- Safe to add to a running colony. Batteries already built keep their reach until you fit the cables.

## [0.550.1] - 2026-12-23 - Draft

Joint research and the Osprey's nose gun, a new project of D'thorga Vehicles 0.175.0 (slice ar-s5.2; docs/development/aircraft-attack-runs.md). No setting is added, removed or given a new default.

### Changed

- **Joint research puts the Osprey's nose gun with arms**, beside its other guns.

### Save compatibility

- Safe to update mid-game.

## [0.550.0] - 2026-12-23 - Draft

Launch control easier to read and to press, and open to other mods' launches (slice lc-s11, LC76 to LC78, LC83 and LC84; docs/development/launch-control.md), on the owner's go
of 23 Dec 2026. The owner approved the marks from a picture, with H for the big dish; the words players read are the agent's, for the owner to revise. It needs D'thorga
Framework 0.873.0. No setting is added, removed or given a new default.

### Added

- **Each kind of satellite has its own mark, a shape with a letter in it**, so you never have to tell them apart by colour. Launch control's timeline, flat map, keys and
  filter all use the same ones.
- **A launch you are still planning is kept when you close launch control.** Open it again and every step is as you left it, until you quit or load a game.
- **The words explain themselves.** Rest the mouse on best time, heading, longest gap and others: the tip says what the word means and what else it is called.

### Changed

- **Launch control's small buttons are larger**, and go on to a second line where the panel is narrow.
- **Each place under What for says needs more or has enough**, beside its coloured edge. When you plan a strike, enemies are triangles on the map, allies round and
  others square.
- **With Display mode at Plain, a satellite's inclination is no longer shown.** The heading is what you choose, and it is still there.

### Save compatibility

- Safe to update mid-game: nothing new is saved.

## [0.549.0] - 2026-12-23 - Draft

Launch control is bigger, and a satellite silo can be unloaded (LC87 to LC89; docs/development/launch-control.md), on the owner's words of 23 Dec 2026. The sizes and the words
players read are the agent's, for the owner to revise. It needs D'thorga Framework 0.871.0. No setting is added, removed or given a new default.

### Added

- **A satellite can be taken out of its launch silo.** Press Unload satellite: it is set down beside the silo with everything fitted to it. Colonists load nothing there until
  you pick a load again, or switch automatic refuelling back on.
- **Fuel has its own button.** Unload fuel has haulers carry the propellant out, and the satellite stays inside. It shows where the rocket needs propellant, as with
  D'thorga Chemistry.
- **Both are in launch control too.** Choose a pad under Pads, and the buttons are under the board. They also take the missile out of a silo, or empty one tube of a boat.

### Changed

- **Launch control is wider and taller.** It stands beside the clock and runs down to the bottom bar, so the flat map and the pads have more room.
- **Picking a load for a silo lets colonists load it again**, if that was switched off.

### Save compatibility

- Safe to update mid-game: nothing new is saved.

## [0.548.0] - 2026-12-23 - Draft

The radio's machines in the in-game guide made easy to find (IG15 and IG19; docs/development/in-game-guide.md). It needs D'thorga Framework 0.870.0. Which machines
carry the "?" is the agent's choice, for the owner to revise. No setting is added, removed or given a new default.

### Added

- **A small "?" on a machine's main button opens its page of the D'thorga Guide**: radio stations, radars and the radar console, fire-control radars, jammers and
  the jamming console, telescopes, and the satellite, strike and interceptor silos.

### Changed

- **Jammers and missile silos open their own page** of the guide.

### Save compatibility

- Safe to update mid-game: nothing new is saved.

## [0.547.0] - 2026-12-23 - Draft

Launch control is easier to read (slice lc-s10, all of it: slice lc-s10.1, slice lc-s10.2 and slice lc-s10.3; docs/development/launch-control.md, Part H, LC59 to LC75, LC79 to LC82 and the lookup half of LC83), on the
owner's go and answers of 23 Dec 2026. The words players read, the guide page among them, are the agent's, for the owner to revise; the owner took the
three sets of terms as proposed. It needs D'thorga Framework 0.869.0. No setting is added, removed or given a new default.

### Added

- **Launch control says what each part of it shows.** One sentence at the top gives the answer first, and each part has a heading: what is in orbit and
  planned, the planned launch you are looking at, and the new launch that is not planned yet.
- **Each planning step shows your answer under its name**, and is green once it has one. Back and Next move between the steps, and Next says what is missing.
- **The launch you are planning is on the timeline**, as a pale mark called new. After Plan it, it moves up to the planned launches and the steps say so.
- **The timeline and the flat maps have a key** that says what each colour means. Your launches and the chosen place's cover stay in view while the
  satellites scroll.
- **The last step says the whole plan in one sentence** before you press Plan it.
- **Where a launch adds nothing, the screen says why**: another satellite is already there, or it never comes into view.
- **Talk, Data and Pictures down say what their hours are for** when you hold the mouse over them.
- **The keys that work are shown** at the foot of the screen.
- **A ? on the title opens a new guide page**, Reading launch control.

### Changed

- **A new launch takes the best time by itself until you move it.** After that the best time is still shown, and Use this time takes it back.
- **The words follow your Display mode.** Plain says Launch by itself and Wait up to 6 h; Engineer keeps Launch at the window and Hold up to 6 h.
- **Try it is now Use this time, and Add a planned place is now Add a place to cover**, in every mode.
- **What for has two columns**: what each place has now, and what it would have with this launch.
- **Figures are no longer cut short.** Long lines go on to the next line instead.

### Fixed

- **A launch set for a day ahead no longer says it adds 0 hours everywhere.** The hours it adds are now for a whole day once it is up, as the best time's
  are, and they change at once with the time you set, even while the game is paused.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.546.1] - 2026-12-23 - Draft

The owner's word of 23 Dec 2026, after ELF aerial wire from home fed neither a town nor a radar site: the wire carries power, by "an 'additional cable'"
(docs/development/submarine-signals.md, "The ELF line as built"). The cost is the owner's choice ("Let's add the extra materials"); that the cable is aluminium is the agent's, for the owner to revise.
No setting is added, removed or given a new default.

### Fixed

- **ELF aerial wire now carries power as well**: a second cable hangs below the aerial on the same poles. One line from home can feed a town or a far
  radar site and serve your ELF transmitter at once. Before, a power line planned along it stayed dead and nothing said why.

### Balance

- **ELF aerial wire costs more to lay**: 130 steel and 20 wood a tile, and a component every fifth tile, instead of 30 steel and 20 wood. It loses as little
  power as aluminium wire.

### Save compatibility

- Safe to update mid-game. ELF aerial wire already laid carries power by itself, at no cost. A line still waiting to be laid takes the new cost.

## [0.546.0] - 2026-12-23 - Draft

How long a warning of a raid on foot lasts now follows from what knows of the raiders (slice fa-s10; docs/development/raid-warnings.md, RH1 to RH18), on the
owner's go and six answers of 23 Dec 2026. The words players read are the agent's, for the owner to revise. It needs D'thorga Framework 0.865.0. No setting is
added, removed or given a new default. **Radar warns of drop and air raids** is now called **Radar warns of raids**.

### Added

- **More to hear raiders with, so more time before they arrive.** For raiders who walk to you from their town, everything you have that could know of them is
  asked, and the longest warning counts. One letter tells what all of them know.
- **A listening post warns up to 12 hours ahead.** With its tall antenna, a post at a repeater mast beside the raiders' way makes out their hand-held radios
  and sends word home: who, how many and from which side.
- **Your own people on the way warn you.** A caravan that has halted beside the raiders' way, or a truck there with its ground surveillance mast up, calls
  home by radio up to 6 hours ahead.
- **A radar with the moving-target filter sees raiders on foot**, half an hour to 4 hours ahead, more from high ground. It counts them and never says who they are. It
  sees tribes, who have no radios to overhear.
- **Another colony of yours can overhear raiders bound for this one**, and sends word by radio.
- **Raiders on the road show on a radar scope** that sees people on the ground.

### Changed

- **Your radios warn of raiders on foot up to 6 hours ahead on a good line**, instead of 2. On a poor line it is still 2.
- **Friends warn up to 6 hours ahead when the raiders walk past a town of theirs**, whether an ally by radio or a town that trusts you by letter. Otherwise it is still 3.
- **Raiders you already heard gathering are named from the start**, if this is the raid they gathered for.
- **A direction-finding array gives the raiders' side even when nobody can follow what they say.**
- **Raiders on foot talk on the bands their town uses**, so what your radios overhear and what your aircraft jam is the same. They no longer carry their
  town's aircraft and boat radios.

### For modders

- **How long each source warns, at most, is a figure in the radio rules**: raidRadioMostHours, raidPostMostHours, raidFriendMostHours, raidFriendTiles,
  raidFootRadarMostHours, raidPicketMostHours and wordOfMouthRaidHours.
- **RaidWarnings.Register adds your own lookouts beside a road** (IRaidPicketSource): what they see, and the radios they call home with.
- **A town radio part may set onFoot to false** when people walking would not carry its set.

### Save compatibility

- Safe to update mid-game. A raid already held comes when its warning said.

## [0.545.0] - 2026-12-23 - Draft

A listening post at a repeater mast (slice fa-s9; docs/development/rtg-carried.md, RC11 and RC17 to RC24), on the owner's go and four
answers of 23 Dec 2026. The words players read, the costs and the watts are the agent's, for the owner to revise. No setting is added,
removed or given a new default: it sits under **Enemies plan their raids**.

### Added

- **Hear an attack gather, far from home.** A caravan at a repeater mast can fit a listening post, run by a radioisotope generator left
  there. When a hostile town in its reach talks far more than usual, your people get word that it is gathering for a raid. It tells who and where,
  never the target.
- **Two antennas to choose from, or both.** A tall antenna (50 steel, 3 components) hears the towns around, and further from high ground. A long wire
  (30 steel, 4 components) hears far-off towns that use HF, wherever the mast stands. Each needs 10 W.
- **The quiet afterwards is told too.** Once a post has heard a town gather, it notices the talk stop: the raid may be ready, or given up. Threats
  you know of and the radio log say so.
- **A listening post also hears a town that has lost many people**, as your own stations do.
- **A mast's picture on the world map shows the antennas it carries.** Zoomed in close, every repeater mast now shows its own picture, not the game's plain marker.

### Save compatibility

- Safe to update mid-game. Masts you already have are as they were, with no listening post.

## [0.544.0] - 2026-12-23 - Draft

Signals and Society's half of a warned raid on the world map (slice fa-s5; docs/development/faction-attacks.md, "Slice 5, move is the hold, as built"). It
needs D'thorga Framework 0.861.0. No setting is added, removed or given a new default.

### Added

- **A raid your radios warn of can be met on the road.** One that walks in from a town is on the world map while you wait for it, and a caravan can fight
  it there. It is named only where the warning told whose raid it is.

### Changed

- **A raid your missiles turn back is over for the town that planned it, too.** Before, that town could send your storyteller's next raid from the same plan.

### Save compatibility

- Safe to update mid-game. A raid already held when you update comes as it was told, with nothing on the road.

## [0.543.0] - 2026-12-22 - Draft

Signals and Society's half of towns' halls (slice wi-s3.4, slice wi-s3.5 and slice wi-s3.6; docs/development/world-industry-slice-3.md). No setting is added,
removed or given a new default; World industry's description is put right, as trips have gone by the deals since 0.531.0.

### Added

- **Towns' halls take part in world industry**, with D'thorga Industry on: their goods and needs join their town's, and its deals, prices and
  fortunes follow. The Ledger's Industry page, a selected town on the world map, the radio log and the newspaper tell of them and why.
- **A quarter of a gift's worth goes to a town's own works**, with D'thorga Industry on. The Industry page says how much of a town's purse came
  from you. What a gift does for its radio is as before.

### Fixed

- **The foot of the Industry page said the figures changed nothing.** It now says what they do: traders price and stock by them, and a town's
  fortunes follow its deals.

### Save compatibility

- Safe to update mid-game.

## [0.542.1] - 2026-12-22 - Draft

The owner's report of 22 Dec 2026: Where to went on looking for the best times when a geostationary satellite was tried for some towns. No
setting is added, removed or given a new default.

### Fixed

- **Launch control no longer looks for the best times for ever.** Where a satellite would never be in view of the place you chose, it now says
  so. For a geostationary satellite it names the nearest position that works, and **Move it there** takes it there; for any other it asks you to try
  another heading.
- **The note beside the heading and position buttons is no longer cut off.** It is one short line, and pointing at it shows the rest.

### Save compatibility

- Safe to update mid-game.

## [0.542.0] - 2026-12-22 - Draft

The owner's request of 22 Dec 2026: Potemkin Villager's Apache and Alligator brought in line with our other aircraft, and every third-party vehicle checked (docs/development/attack-helicopters.md). No setting is added, removed or given a new default.

### Added

- **More kinds of aircraft in other factions' skies**: the C-130, C-295, Griffon, Apache and Alligator, and Vanilla Vehicles Expanded's Cherokee, Toad, Smuggler, Warbird, Goliath, Louie and Frog. Each flies only while its mod is on.

### Save compatibility

- Safe to update mid-game.

## [0.541.0] - 2026-12-22 - Draft

Slice lc-s7 of launch control (docs/development/launch-control.md, LC24 to LC31), on the owner's go of 22 Dec 2026, with
D'thorga Framework 0.852.0, which this version needs. No setting is added, removed or given a new default.

### Added

- **A boat with launch tubes has her own page in launch control.** Her lights say whether she can launch: depth, holding steady, her launch keys,
  ice above, water aboard, and what her damaged hull still allows. How sure she is of her own position is not modelled yet, and says so.
- **Draw a patrol box for her on the globe or on the flat map**, with two clicks. Her launches are planned from its middle and wait until she is
  inside it. Remove the box to plan from where she is.
- **Plan a missile strike from a boat**, with several missiles and decoys at once. The decoys leave first, and the page lists what leaves
  her next in order.
- **See whether a loud noise may have given her away**: how long ago it was, and how long anyone who heard it may still know her place.
- **Her standing order shows as a sealed letter**, with the day it was written. What it says stays between you and her captain.
- **The Launch tab shows on a boat's caravan on the world map**, with her tubes and the way to her page.

### Changed

- **A satellite planned from a boat is worked out from her patrol box** where she has one, and the From button says which place is used.
- **A tube that holds several of a missile says how many.**
- **Launch control's small button on the world map also shows when a boat with launch tubes is all you have to launch from.**

### Save compatibility

- Safe to update mid-game. This mod saves nothing new.

## [0.540.0] - 2026-12-22 - Draft

Slice lc-s9 of launch control (docs/development/launch-control.md, LC49 to LC58), on the owner's go and card answers of 22 Dec 2026, with
D'thorga Framework 0.851.0, which this version needs. No setting is added, removed or given a new default.

### Added

- **Choose which satellites launch control shows**: yours or others', by kind, and the worn out. One choice covers the globe's tracks, the flat map
  and the timeline, and a button says how many are shown. The hours of cover and the best times still count every satellite of yours that works.
- **Satellites that never pass over your chosen place can be drawn faint**, so the ones that do are easy to see.
- **Tracks and footprints can be switched on or off** for the globe and for the flat map.
- **Click a satellite's lane on the timeline to select it on the globe.** Its track and footprint are then drawn on both maps.
- **Other factions' satellites you know of are on the flat map too.**

### Changed

- **Worn-out satellites are hidden at first**, with their tracks and empty lanes. One that starts to work again comes back by itself.
- **The flat map starts without satellites' tracks and footprints**, except for the launch you are planning. Drawing them was most of what launch
  control cost with many satellites in orbit.

### Fixed

- **The best time to launch is shown in full**, where its end was cut off.
- **Another faction's worn-out satellite is no longer said to be watching.**

### Save compatibility

- Safe to update mid-game. An older version forgets which satellites you chose to show, and nothing else.

## [0.539.0] - 2026-12-22 - Draft

Slice lc-s6 of launch control (docs/development/launch-control.md, LC23), on the owner's go of 22 Dec 2026, with D'thorga Framework 0.850.0,
which this version needs. No setting is added, removed or given a new default.

### Added

- **Plan a missile strike in launch control.** Choose Strike in the first step, then the missile, the target and the time. At its time people
  are called to the silo to turn their launch keys; it never leaves by itself.
- **See what a strike would do before you plan it**: how far the missile reaches, how long it flies, and how long before it lands the
  target's radar sees it. Pick the target on the flat map or the globe.
- **Interceptor silos show the radar they fire on**, or that they have none.
- **Strike and interceptor silos have a Launch control button.**

### Fixed

- **Launch at the window can be switched off again**, for a planned launch and for a new one, and so can the talk and data of a planned
  place.

### Save compatibility

- Safe to update mid-game. Remove any planned strike before going back to an older version, which does not know them.

## [0.538.1] - 2026-12-22 - Draft

Small savings from the owner's recording of 22 Dec 2026 (docs/development/performance-savings.md, round five). No setting is added, removed
or given a new default.

### Fixed

- **A little less work each tick, and with the mail open.** The credit union, the sea's letters and the sea's traffic are found once and
  remembered, where they were looked for among every mod's parts each time. The mail's map works out which places lie on the shown
  letter's way once a frame, not once for every place.

### Save compatibility

- Safe both ways: nothing is saved.

## [0.538.0] - 2026-12-22 - Draft

Slice lc-s5 of launch control (docs/development/launch-control.md, LC15 to LC22, LC37, LC14b, LC44), on the owner's go of 22 Dec 2026, with
D'thorga Framework 0.847.0, which this version needs. Launch control replaces the satellite planner outright, as the owner chose (card
lc-old-planner). No setting is added, removed or given a new default.

### Added

- **Launch control: one panel for every pad, silo and planned launch.** It opens at the right edge of the screen, wide on the world map and
  narrow on a colony's map, from Launch control on a satellite, a silo or the passes window.
- **A timeline of the coming days**: planned launches with how long each may be held, the hours a satellite is over the chosen place, the
  day each satellite wears out, and other factions' satellites you know of in red. Click a launch on it to change or remove it.
- **Every pad as a tile**, grouped by place: lights for placed, loaded, fuelled, power and open sky, what it holds, and the time to its next
  launch. Boats with a satellite in a launch tube are there too.
- **Plan a launch in four steps**: what it is for, what to launch and from where, where it goes (with a flat map of the whole planet as a
  strip), and when.
- **A launch button among the small buttons at the foot of the world map**, and a Launch tab on a home and on a satellite there.
- **The arrow keys are launch control's while the mouse is over it**, not the camera's.

### Changed

- **The satellite planner is gone; launch control does all it did.** Every button that opened it opens launch control. Your planned
  launches and planned places carry over as they are.
- **The letters about other factions' recon satellites point at launch control's timeline.**

### For modders

- **Window_SatellitePlanner and SatellitePlannerGlobe are deleted** (Phobos.Radio.UI was never promised). Window_LaunchControl.Button() gives
  the button, and Open() opens it; LaunchControlMarks.DrawGlobe draws its marks on the globe.
- **Launch control reads every launcher through IPhobosLaunchPoint**, so another mod's pad shows on its board with its own checks' short
  labels and its propellant's share.

### Save compatibility

- Safe both ways: nothing new is saved. Missions, planned places, silos' loads and pad names keep their keys.

## [0.537.0] - 2026-12-22 - Draft

Slice lc-s2 of launch control (docs/development/launch-control.md, LC8 to LC14a), on the owner's go of 21 Dec 2026, with D'thorga Framework
0.846.0, which this version needs. No setting is new or changed.

### Added

- **Plan a satellite from any silo of a home.** Try a satellite now goes from any silo there at first; the one that holds it launches it at the
  window. Pick a silo to keep the plan to that one, or change it later on the plan's line.
- **Plan a satellite from a boat's launch tube.** Boats with one aboard are in the same menu, and the satellite takes the heading you planned.
- **Each planned launch says how it stands**: which silo holds the satellite, what stops it now, or that colonists are bringing one.
- **Choose how long a planned launch may be held**, on its line: not at all, or 2, 6, 12 or 24 hours. It goes as soon as the hold clears.

### Changed

- **Launches you planned before carry over.** One kept to a silo that holds something else now goes from any silo of its home, and its line
  says so.
- **A silo loaded for a planned launch is given one with the parts you planned**, where the plan knows them.

### For modders

- **PlannedLaunch is obsolete, and planned launches are Phobos.Framework.Launch.PhobosOrbitMission.** WorldComponent_PhobosSatellitePlans keeps
  the planned places; its Plan returns the mission, and KeepTo replaces MoveTo.
- **TrialSatellite has a Home, and a Silo or a Hull that may be null**; FromTile replaces SiloTile.
- **The planner's window letter and hold messages are now the Framework's**, as PhobosMission keys in place of PhobosSatPlan_WindowLabel, Window,
  WindowOrdered, LaunchHeld and LaunchGoneFrom.

### Save compatibility

- Safe to update mid-game. Planned launches move to D'thorga Framework's missions the first time a save runs, or as the planner opens. Going
  back to an older version after saving loses them.

## [0.536.0] - 2026-12-21 - Draft

Slice lc-s3 of launch control (docs/development/launch-control.md, LC40), on the owner's go of 21 Dec 2026, with D'thorga Framework 0.844.0,
which this version needs. No setting is new or changed.

### Changed

- **The maps in the mail and calls windows are now drawn by D'thorga Framework's shared map.** They look and work as before.

### For modders

- **MailMapPicture is now KitMapPicture** in Phobos.Framework.Kit, and the map's button and painting texts are PhobosKit_Map keys in place of
  PhobosRadioPost_MapCloser, MapFurther, MapFit, MapPainting and their like. PhobosRadioPost_MapFitTip stays.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.535.0] - 2026-12-21 - Draft

Slice lc-s1 of launch control (docs/development/launch-control.md, LC1 to LC6b), on the owner's go of 21 Dec 2026 and their answers to its four
cards, each as the agent leaned: lc-s1-silo-load ("Yes, in this fix"), lc-s1-pad-number ("Keep their numbers"), lc-s1-parts-match ("Exactly
those parts") and lc-s1-launch-line ("Always"). With D'thorga Framework 0.842.0. The cause was read from the code, not seen in play. That a silo
which cannot launch now is grey but may still be planned from is the agent's choice, for the owner to revise. No setting is new or changed.

### Added

- **Tell each launch silo which satellite to take.** Its new Load button has colonists bring only the kind you pick. On any satellite, as
  every silo starts, they bring whichever is nearest to them, which is why several silos could fill up with a mix.
- **Launch silos have numbers, and names if you like.** Each keeps its number as long as it stands, and Name this pad puts a name beside it.
  The numbers show on the map while a silo is selected or the planner is open.
- **A plan whose silo holds the wrong satellite says so at once.** It turns amber, says what is in there, and offers to move to a silo that
  holds the right one.
- **Each satellite launch writes a line to the log**: which satellite, its parts, the silo, and whether a plan or the button launched it.

### Changed

- **The satellite planner's silo menu says what each silo holds**, what it takes, and why it cannot launch now.
- **A trial satellite starts on a loaded silo.** Picking a kind moves it to a silo that holds one, and picking a silo takes the kind inside.
- **A planned launch goes only with the same parts fitted** as when you planned it. Plans made before this update still take any satellite of
  their kind.
- **Launch letters and messages name the silo.**

### For modders

- **Satellites.Launch** takes an optional last word on what launched it (LaunchedBy), for the log line.
- **A new satellite item** listed in the launch silo's fuelFilter appears in its Load menu by itself.

### Save compatibility

- Safe to update mid-game. Silos already built take any satellite and are numbered in the order they were built.

## [0.534.0] - 2026-12-20 - Draft

More of slice sub-pe-s5 (docs/development/strategic-submarine-people.md, PE28), on the owner's answers of 20 Dec 2026 to its cards:
pe-bad-news-thought ("Make it wait") is built here; pe-turn-for-home ("When they are home, for now") and pe-mail-heard ("When SB40 is built")
keep the letters as they were. No setting is new: the wait comes with **Letters from home for those at sea**.

### Added

- **Grief waits with the news for those at sea.** When someone dies at home while a colonist is away at sea, the sorrow the game would give
  them at once is kept with the news, and comes when they are home and told, as if just heard. Someone ashore, or with the one who died,
  grieves at once, as before.

### Changed

- **News kept for someone at sea waits for them to reach home.** Coming ashore somewhere else no longer loses it.

### Save compatibility

- Safe to update mid-game. Grief given before the update stays as it was.

## [0.533.0] - 2026-12-20 - Draft

Slice sub-pe-s5 of the strategic submarine's people (docs/development/strategic-submarine-people.md, SB35 and PE26 to PE30), on the owner's go of
16 Dec 2026 and their cards pe-letters-from ("From what happened at home, and you may add one") and pe-bad-news ("Held until she turns for
home"). One setting is new: **Letters from home for those at sea**, on (low risk: moods only). The letters' words, their moods and the two weeks
before home misses them are the agent's, for the owner to revise.

### Added

- **Colonists at sea get letters of their own from home.** Once a week, someone close to each colonist aboard a submarine or boat with a VLF
  receiver writes to them by the VLF timetable, from what really happened at home: a birth, a wedding, a raid driven off, someone new. A quiet
  week brings "all is well". Sixty words at most, and only that colonist reads it.
- **Bad news waits until they are home.** A death of someone close, or a partner leaving, is kept at the station and told in a letter when the
  colonist is back.
- **Send the mail.** Her crew's answers wait aboard; a button on her convoy sends them home once she is on the surface or at periscope depth
  with a mast up, and the writers are glad of the word. After two weeks without word, home misses them, more as the weeks go on.

### For modders

- **A VLF letter can be for one person aboard** (VlfItem.forPawn and fromPawn, and VlfTimetable.Post's longer form); SeaLetters keeps the
  letters to those at sea, and SeaLetterRule (Phobos.Radio.Physics) their figures.

### Save compatibility

- Safe mid-game: the first letters come a week after a colonist is first seen at sea.
## [0.532.0] - 2026-12-20 - Draft

Slice wi-s3.3 of world industry (docs/development/world-industry-slice-3.md, piece 3, IN4), on the owner's go for slice 3 of 20 Dec 2026,
with D'thorga Framework 0.824.0. It only fills: nothing spends a town's purse until a choice that costs silver comes. The share and the most
are the agent's figures, for the owner to revise. No setting is new or changed.

### Added

- **Towns put money by for works of their own.** At each quadrum's turn a town sets aside 2 in 100 of what it made, half that in hard
  times and nothing while another faction holds it, up to two years' worth. A town you heard from this quadrum shows what it has put by on
  the Ledger's Industry page. What towns save towards radios is kept apart, as before.

### Save compatibility

- Safe to add to a running game: purses start empty, and the first quadrum's turn after loading only notes the quadrum, so nothing is put
  by at once. Safe to remove: the purses go with it.

## [0.531.0] - 2026-12-20 - Draft

Slice wi-s2.5 of world industry (docs/development/world-industry-slice-2.md, piece 5, EC12 and IN18), on the owner's go for the whole
slice (card wi-s2-go-words, 19 Dec 2026) and their card wi2-route-dice ("Honest: real causes and seeds"), with D'thorga Framework 0.823.0.
The trips follow the deals with world industry on, after its first quadrum; the runs lose their dice whether it is on or not. Every share
and cap is the agent's, for the owner to revise. **No setting is new or changed**; one figure of the rules Def is retired (below).

### Changed

- **Trading parties near your colony go where trade deals are due**: of the towns near you with a deal between them, the pair that has
  waited longest for a party sends the next one, carrying its share of the deal. A pair just served waits about a week before its next,
  so parties carry what the deals hold and no more. When no deal near you is due, a party goes with what its town has to spare, as before.
  How many are on the road at once is still the setting's.
- **Weekly runs keep honest time**: a run sets out on the same hour for the same week every time, from the world's seed, in place of a
  roll of the dice. A run started from a deal lasts as long as the deal, and **ends when the deal does**, with the reason ("Their trade deal
  is broken: their peoples are at war"). A week is missed only for a cause you are told: a town hurt or held, no road open between the two
  towns, or nothing to spare. It never misses a week for no reason.
- **The road talk you overhear is chosen by the seed**, so the same party always says the same.

### For modders

- For modders: the rules Def's groundTrafficRouteMissChance is retired, read by nothing and marked obsolete; it stays until the next
  version that raises the first number, so a patch that sets it still loads. groundTrafficRouteDays is now used only for a run with no deal.
  GroundTraffic.Pick returns the pair it chose (Deal); GroundRoute keeps its deal under the key deal.

### Save compatibility

- Safe mid-game. The ground traffic saves when each pair of towns last sent a party (PhobosRadio_GroundServed); a run from before has no
  deal and keeps the length it was given. Removing this version leaves both unread.

## [0.530.0] - 2026-12-20 - Draft

Slice wi-s2.4 of world industry (docs/development/world-industry-slice-2.md, piece 4, IN19), on the owner's go for the whole slice
(card wi-s2-go-words, 19 Dec 2026) and their card wi2-ship-holds ("Ships too, in this slice"), with D'thorga Framework 0.818.0. With world
industry on, after its first quadrum. Every share and cap is the agent's, for the owner to revise. No setting is new or changed.

### Changed

- **Trading parties carry real goods, and their arrival counts what they carried**: a party sets out with its share of the deals between
  its town and the one it goes to, or, with no deal between them, part of what its town has to spare. When it arrives, the trade both towns
  count is what it carried, in place of the same 150 silver for every party. On the owner's save a deal party near home carries about 11
  silver; see the decision card road-loads-weight.
- **A load lost on the road is missed where it was going**: when a party carrying a deal's goods is robbed or attacked, its buyer is short
  of those goods from this quadrum, passed on as any shortage, and the radio log says so once where you know either town ("Evene waits for
  the steel that were lost on the road from Kell").
- **A coaster's holds follow her port's goods**: what she loads is her port's spare, sorted into her five holds by kind, in place of the
  ordinary mix. How much she loads still follows her port's fortunes.

### For modders

- For modders: GoodsLoads gives a party's load (For), its worth (Worth), a lost load's shortfalls (Lost) and a port's mix (Mix);
  WorldIndustry.Book gives the deals book between passes, summing its towns once a session after a load.

### Save compatibility

- Safe mid-game. A party on the road from before carries nothing and counts 150 silver, as before. Turning world industry off brings back
  the 150 silver and the ordinary holds.

## [0.529.0] - 2026-12-20 - Draft

Slice wi-s2.3, traders' stock and silver, piece 3 of docs/development/world-industry-slice-2.md (EC9), on the owner's go for the whole slice
(card wi-s2-go-words, 19 Dec 2026), with D'thorga Framework 0.816.0, where its rule lives. No setting is new and no default changed: stock and
silver follow How strongly prices move (the owner's card wi2-stock-spread), half to one and a half times at Ordinary.

### Added

- **Towns stock what they make and run short of what they lack**: when a town's stock is made again, it holds more of a kind of goods it
  has plenty of and fewer of one it is short of, never none of a line it would have had. A caravan's stock follows its people's town
  nearest your colony, and a trading party's the town it set out from. A town in hard times has less silver to buy with, a booming one
  more.

### Changed

- Trade ships in orbit stock as before. With How strongly prices move at None, or World industry off, every stock is as before; with
  RimPacts on, silver is as RimPacts makes it.

### Save compatibility

- Safe mid-game: nothing new is saved. A stock already made keeps what it has until it is made again.

## [0.528.0] - 2026-12-20 - Draft

Slice wi-s2.2, prices in the trade window, piece 2 of docs/development/world-industry-slice-2.md (EC8, IN23), on the owner's go for the whole slice (card
wi-s2-go-words, 19 Dec 2026: "Go for the whole slice"). No setting is new and no default changed: How strongly prices move (piece 1's)
now reaches the trade window, and its description and World industry's say so.

### Added

- **Towns price goods by what they make and lack**: in the trade window, a town sells and buys a kind of goods dearer where it is short
  of it and cheaper where it has plenty, by the price its Ledger card shows (0.8 to 1.2 times at Ordinary). A caravan carries the prices
  of its people's town nearest your colony, and a trading party met on the road those of the town it set out from. At one trader you
  still cannot buy a thing and sell it back for more.

### Changed

- Trade ships in orbit, silver, royal favour, the goods of an order you placed, and gifts keep their own prices. With How strongly prices
  move at None, World industry off, or RimPacts on, the trade window's prices are as before.

### Save compatibility

- Safe mid-game: nothing new is saved. Prices in the trade window follow the factors piece 1 has kept since Signals and Society 0.519.0,
  which start at 1 and move a third of the way a quadrum.

## [0.527.1] - 2026-12-20 - Draft

Two of the code merges the mid-work review of 20 Dec 2026 found worth gathering into one place, done on the owner's answer "Gather it
now" to cards rv-merge-right-click and rv-merge-def-workers (docs/development/mid-work-review-2026-12-20.md, "Worth gathering into one
place", items 2 and 4), with D'thorga Framework 0.812.1, where the shared pieces live. Nothing changes in play. No setting is new or
has a new default.

### For modders

- For modders: the right-click orders to ask a visiting healer for advice and to ask a trader for another caravan derive from
  D'thorga Framework's FloatMenuOptionProvider_PhobosColonistOrder, which says who of the player's may be given an order drafted or
  not; each still offers itself to one colonist at a time.
- For modders: joint asks, satellite mail and world letters make their workers through D'thorga Framework's DefWorkers.Made, each
  with the fallback it had.

### Save compatibility

- Safe mid-game: nothing saved changed.

## [0.527.0] - 2026-12-20 - Draft

Slice fx-s2 of docs/development/more-effects.md (D'thorga Framework 0.811.0), on the owner's go of 20 Dec 2026 ("What slices can be run in unison? If you can propose them as new sessions") and their cards fx-s2-scope ("All of it, FX12 to FX15") and fx-mast-height ("30 m and taller"). Looks only: nothing in a save changes, and
no setting is new or has a new default.

### Added

- **Tall radar masts carry red lights at night**: the long-range radar, and a radar on its lattice tower, show a steady red light at the
  top of the mast at night and in fog; the long-range radar's tall tower has a second part way up. They draw no extra power.

## [0.526.2] - 2026-12-20 - Draft

Two of the code merges the mid-work review of 20 Dec 2026 found worth gathering into one place, done on the owner's answer "Gather it
now" to cards rv-merge-friendly-town and rv-merge-desk-menus (docs/development/mid-work-review-2026-12-20.md, "Worth gathering into one
place", items 1 and 6). Nothing changes in play. No setting is new or has a new default.

### For modders

- For modders: FriendlyTowns.InReach(reachTiles, onSurface, also) is the one "friendly town in reach of a home with a station" query,
  and LetterPace the one pacing of a kind of town letter (days since the last one kept in the mail, then a chance a day); notices,
  referrals and work by post use both, and FriendlyTowns.OfLetter is the town a letter came from for those three and apprentices. Each
  town keeps the tests it had: notices and work by post want a town on the ground, work by post a faction with a leader, referrals a
  town whose doctor knows less than ours. Work by post's own same-layer test went, since the distance already says "never near"
  across layers. The code guard "radio-friendly-town" refuses a new copy.
- For modders: RadioDeskMenu.Option is a radio desk's right-click option, beside RadioDeskCall: it asks RadioRoutes.AtDesk, greys the
  option with the refusal, or orders the job. The rare station, the contest, the expedition, moonbounce, meteor scatter, SSTV and the
  ship hails use it (the review counted four; meteor scatter, SSTV and the hails were copies too). The code guard "radio-desk-menu"
  refuses a menu that asks RadioRoutes.AtDesk by itself.

### Save compatibility

- Safe mid-game: nothing saved changed.

## [0.526.1] - 2026-12-20 - Draft

Two of the four low faults the mid-work review of 20 Dec 2026 saw and left, fixed (docs/development/mid-work-review-2026-12-20.md, "Faults
seen and not fixed"); the other two are in D'thorga Framework 0.804.5. No setting is new or has a new default.

### Fixed

- **A radio errand given while the colonist was busy survives a save**: when a colonist was told to send word from a radio station while
  busy with something else, and the game was saved before they set off, they went to the station after loading and sent nothing. Now the
  errand is kept and sent. For a save made before this fix, the colonist says they no longer know what to send, and the order can be
  given again. Pressing the button again while such an errand waits no longer sends a second one.
- **A runner's request can no longer be accepted once its town is gone**: if the town was destroyed or its people turned hostile after
  the runner came, the letter still offered to send help, and the request then vanished without a word. Now both ways of helping are
  greyed out and say why.

### Save compatibility

- Safe mid-game. Errands waiting in a colonist's orders are now saved with the game.

## [0.526.0] - 2026-12-20 - Draft

Needs D'thorga Framework 0.804.0 or later, for D'thorga Submarines 0.11.0 (toward slice sub-s11; docs/development/strategic-submarine-other-boats.md,
OB6). No setting is new or has a new default.

### Changed

- **How a faction's towns are doing now reaches its yards**: a faction whose towns are booming builds quieter boats, one in hard times
  louder ones, by the living economy's own verdict for each town.

### Save compatibility

- Safe mid-game; nothing saved changes.

## [0.525.1] - 2026-12-20 - Draft

Needs D'thorga Framework 0.803.0 or later. The owner's answer to the mid-work review's card rv-marine-radar-land ("Yes, land hides a boat";
docs/development/mid-work-review-2026-12-20.md). No setting is new or has a new default.

### Fixed

- **A boat's marine radar no longer sees another boat through land**: a boat behind a headland or an island stayed on its scope, though
  coasters and a ground mast's convoys were already hidden by high ground. Now land between the scanner and a boat hides the boat, by the
  same test of the world's high ground the other radars use, from the scanner's 6 m to the boat's height. Sail round the point, or out
  to open water, to see into a bay. An approximation: each boat stands at its tile's centre, so a coast is only as sharp as the world's
  tiles.

### Save compatibility

- Safe mid-game; nothing saved changes.

## [0.525.0] - 2026-12-20 - Draft

Needs D'thorga Framework 0.803.0. The owner's answer to the mid-work review's card rv-heard-saved ("Save it";
docs/development/mid-work-review-2026-12-20.md). No setting is new or has a new default.

### Changed

- **The Ledger's Industry page keeps what you have heard through a save**: it used to be empty after every load until the quadrum's
  pass ended, up to 15 days, and a town heard of in an earlier quadrum stayed missing. It now reads the same after a load, old
  figures and their age included.

### Save compatibility

- Safe mid-game. A save made before this holds nothing heard: the page fills again as towns are heard of, then stays.
- New saved keys: PhobosIndustry_HeardTowns, PhobosIndustry_Heard (one line a town).

## [0.524.2] - 2026-12-20 - Draft

Needs D'thorga Framework 0.802.2. Every measure of distance on the world map now goes through one place, on the owner's answer to the
mid-work review's card rv-distance-guard ("Move all 122 now"): 85 measures here, each read for whether its two places can lie on
different world layers. Nothing changes for a colony on the ground. No setting is new or has a new default.

### Fixed

- **With a home in orbit, distances to places on the ground are measured over the ground beneath you**: a client's carrier and rider
  times, the distance on a contact card, a beacon's distance, a caravan's roll-call report, the week's radio forecast and the joint
  research list each gave an error or a wrong figure there.
- **A reconnaissance track is drawn only between two sightings on the same world layer**.

### Save compatibility

- Safe mid-game; nothing saved changes.

## [0.524.1] - 2026-12-20 - Draft

Four faults found by the mid-work review of 20 Dec 2026 (the owner's go: "go ahead with the narrow review"), by reading copies of one rule
that had drifted apart and the saving of the newest work. No setting is new or has a new default.

### Fixed

- **Notices and referrals come only from towns in reach on the same world layer**: with a home in orbit, a town on the ground could be
  measured wrongly, giving errors and letters from towns out of reach. A notice now also comes only from a town on the ground.
- **A client's carrier who cannot get in no longer leaves people behind**: while nobody could walk into your home, a new person was made
  for each hourly try and left out in the world. Each is now let go when the try fails.
- **The Ledger's Industry page starts empty in a newly loaded game**, where it could show towns heard of in the game played before, until
  the first hour passed.
- **A reconnaissance picture forgets a town that has since been destroyed**, so a save no longer names a place that is gone.

### Save compatibility

- Safe mid-game.

## [0.524.0] - 2026-12-20 - Draft

Slice fa-s4.1, step 1 of slice fa-s4 (FA37), with D'thorga Framework 0.799.0. No setting is new or has a new default.

### Changed

- **A town's card says how many of its vehicles are at home**, out of all it keeps, once you know the town by letters: fewer after you
  have destroyed or taken some, more as it replaces them.

### Save compatibility

- Safe mid-game.

## [0.523.0] - 2026-12-19 - Draft

The radio base station, the radio terminal and the HF station show their standby battery on a Machine tab, through D'thorga Framework
0.795.0 (slice ms-s3.2). No setting is new or has a new default.

### Added

- **A station's standby battery shows on its Machine tab**: its charge, what it holds of new, frost and cracking. A station with no
  battery fitted shows none.

### Save compatibility

- Safe mid-game; the station's battery keeps its charge and age.

## [0.522.0] - 2026-12-19 - Draft

The setup wizard catches up with this mod's settings. Of 44 settings it never knew, the two that shape how the world's towns go are now
asked; the other 42 stay in the settings window, each with its reason. No setting is new or has a new default. Players who finished the
wizard before are asked only the new questions.

### Added

- **The setup wizard asks two more questions**, under Trade: whether towns make goods and trade with each other for what they lack
  (World industry), and, if so, how far that trade reaches: everywhere, near you only, or off. Each uses its settings window's own
  words; the Gentle style leans to near you only.

### For modders

- For modders: every saved setting of this mod is now registered for the wizard or listed in config/setup-coverage.json with its
  reason, so the setup coverage test holds none of them in its backlog.

## [0.521.1] - 2026-12-18 - Draft

No setting is new or changed. With D'thorga Vehicles 0.167.0.

### Fixed

- **Joint research puts the tracked excavator with the other vehicle projects**, beside the tipper hauler.

## [0.521.0] - 2026-12-18 - Draft

For D'thorga Framework 0.784.0's cheaper look at a vehicle's systems (docs/development/machine-systems.md, "Where the look's time goes"). No setting is new
or changed.

### Changed

- **A vehicle's radio link costs less to work out**: each station's aerials are read once a round of the radio net, not each time a vehicle looks.

### For modders

- RadioNet.EndpointsOf(station, metresPerCell): a station's ends from the net's last round, followed again only when the scale differs.

## [0.520.0] - 2026-12-18 - Draft

Piece 6 of world industry's slice 2, "deals felt in towns' fortunes" (docs/development/world-industry-slice-2.md; IN18, IN22), on the owner's
go of 18 Dec 2026, built ahead of pieces 2 to 5 since it needs none of them. Only the change from a town's usual counts (the owner's card
wi2-verdicts); counting only what deals bring, not what a town makes itself, the two caps, and the world's hard-times line raised from 0.07 to
0.077 to hold the world where it was are the agent's, for the owner to revise (card wi2-world-line). One setting is relabelled: World industry
(watch only) is now World industry, still on. Needs D'thorga Framework 0.783.0.

### Added

- **Towns now feel their trade deals: a broken deal or a seller who falls short leaves a town poorer**: when what a town's deals bring falls
  below its usual, its next quadrum's output falls by the worth of what is missing, and its card on the Ledger says what it is short of and
  why ("Short of metals since its deal with Evene broke: their peoples are at war"). Deals bringing more than usual lift it a little. A town
  slowly gets used to a lasting change, as it does to its harvests.
- Towns that trade by deals now share each other's good and hard times, a quadrum late and weaker, as towns linked by trading parties
  always have. The deals' own worth is not counted as new trade, so nothing jumps on the day it is added.

### Changed

- The setting World industry (watch only) is now called World industry: it moves towns' fortunes, though still no price, trader's stock or
  trip. It stays on.
- The world now goes into hard times when towns making 7.7 in 100 of its output are in them (it was 7), so the world spends about as long in
  hard times as before, now that towns feel their deals.

### Save compatibility

- Saves one more line a town (what its deals usually bring) and two short fields on each town's economy line. Safe to add to a running save:
  each town's first deals set its usual, so nothing moves on the day it is added, and an older save loads with nothing felt.

## [0.519.0] - 2026-12-18 - Draft

Piece 1 of world industry's slice 2, "Goods matter" (docs/development/world-industry-slice-2.md; IN18, IN23, EC8), on the owner's go of 18 Dec
2026. It moves nothing in the game: the prices are shown, not used. The setting steps and the third of the way a quadrum are the agent's, for the
owner to revise; the ordinary span is the owner's. Two settings are new: How far unseen trade reaches (Everywhere) and How strongly prices move
(Ordinary). Needs D'thorga Framework 0.779.0.

### Added

- **Each town now has a price for every kind of goods, shown on the Ledger's Industry page**: cheaper where the town makes more than it needs,
  dearer where it lacks, with what its deals bring counted as had. A price moves a third of the way to where the town's goods point each
  quadrum, and fades the same way once the cause has gone. For now it is only shown, as "dear (1.14)" or "cheap (0.88)": the trade
  window, traders' stock and silver do not use it yet.
- A setting, How far unseen trade reaches, in Signals and Society's settings beside World industry: Everywhere (the default), Near you only,
  or Off. Lowering it ends the deals beyond it at the next quadrum, told once in the radio log, and those towns take that day as their usual.
- A setting, How strongly prices move: None, Gentle (0.9 to 1.1), Ordinary (0.8 to 1.2, the default) or Wide (0.6 to 1.6).
- The economy replay reports the prices over a save's whole past too: how many sit at the span's ends, and how far they are from the usual.

### Save compatibility

- Saves one line of prices for each town. Safe to add to a running save: every town starts at the usual price, and nothing moves in its first
  quadrum. Turning World industry off clears the prices at once.

## [0.518.0] - 2026-12-18 - Draft

The fourth and last piece of world industry's "watch only" slice (docs/development/world-industry.md, IN10 to IN17, IN25 to IN27, IN47).
Every figure is the agent's, for the owner to revise. One setting is new: World industry (watch only), on by default. Needs D'thorga
Framework 0.772.0.

### Added

- **The Ledger has an Industry page: what each town you have heard from makes and lacks**: each quadrum every town works out what it
  makes and needs of twenty kinds of goods, from its size, its people and the ground around it, and how that compares with its usual.
  The page shows the towns your radio has heard from since, with the deals each buys and sells. It only watches: no price, stock,
  trade or caravan changes because of it.
- Towns strike deals for what they lack with partners near enough to carry it, by sea, river, road or overland, and a deal breaks
  when war, an embargo, a fallen town or a long shortfall ends it. A broken deal between towns you know of is told once, in the
  radio log.
- A setting, World industry (watch only), in Signals and Society's settings beside the living economy, turns it all off. On by
  default.
- The economy replay now runs the goods and the deals over a save's past too, through the same rules, and reports each town's goods
  met and deals made.

### Performance

- The quadrum's work is spread over four in-game hours, one step an hour, and the ground around towns is read a few towns an hour
  (one an hour with SR Realistic Ore Generation, whose sheet costs more). Partners and their carriage are worked out again only when
  the list of towns, factions or wars changes.

### Save compatibility

- Saves the deals book, each town's usual goods and how far the quadrum's pass got. Safe to add to a running save; removing it drops
  only what it saved.

## [0.517.0] - 2026-12-17 - Draft

The owner's answer to the card tb-decoy-war: the decoy costs 15 goodwill where it comes down on a faction not at war with you, a figure
authored by the agent for the owner to revise. No setting is new or changed. Needs D'thorga Framework 0.767.0.

### Changed

- **The decoy missile costs goodwill where it lands**: a faction not at war with you loses 15 goodwill with you when one comes down on
  it.

## [0.516.0] - 2026-12-17 - Draft

TB19 of the submarine's tubes record (docs/development/strategic-submarine-tubes.md): the tubes' other loads. Every cost and figure is
authored by the agent, for the owner to revise; the cruise missile's speed, height and seven to a tube follow published figures for
the American missiles and boats, and the small satellite the ones real missile boats have put up. No setting is new or changed. Needs
D'thorga Framework 0.766.0.

### Added

- **A cruise missile** (research: Cruise missiles, after medium-range missiles): a winged missile with a 450 kg warhead that flies about
  50 m up at 880 km an hour to a town up to 2,500 km away. A submarine's tube holds seven of them; a strike silo holds one.
- **A decoy missile** (research: Special warheads): it carries no warhead, but flies and looks like a missile on a radar, so a missile
  defence spends its interceptors on it. It comes down harmlessly.
- **A tube-launched satellite** (research: communications satellites and medium-range missiles): a small FM satellite fired from a
  submarine's tube, which once in orbit works as one launched from the silo does, with its own letter.

### Save compatibility

- Safe to add to a running save.

## [0.515.0] - 2026-12-17 - Draft

TB25 of the submarine's tubes record (docs/development/strategic-submarine-tubes.md), on the owner's card tb-interception: by sums, two at
each. Whether ours also go at a warhead that mod's own interceptors are already after is the agent's choice for the owner to revise (card
tb-irbm-alongside). No setting is new or changed. Needs D'thorga Framework 0.759.0.

### Added

- **Our interceptor silos meet InterRim Ballistic Missile's warheads too**: an enemy's missile from that mod, coming down near the colony,
  is engaged by the same rules as ours (two at a warhead, once a radar holds it, no dice). It is stopped where the interceptors meet it
  and never lands, so that mod sends no letter for it; our letter says it was stopped. That mod's own anti-air missiles keep working
  beside ours, and whichever reaches it first takes it out.
- A development action, **Missiles: an InterRim Ballistic Missile warhead at this colony**, launches one of that mod's tactical missiles
  from the nearest hostile town through its own launch, so the defence can be tried.

### For modders

- For modders: the InterRim Ballistic Missile tie-in (PhobosRadio.Irbm) registers an IIncomingMissileSource with the Framework's missile
  defence; its missiles' time left comes from the Framework's StagedFlightRule over their own stages.

### Save compatibility

- Safe to add to a running save. A warhead engaged but not yet met is saved on that mod's own missile, in two keys of ours that it
  ignores if this mod is removed.

## [0.514.0] - 2026-12-17 - Draft

The owner's answer to vlf-tower-passing, 17 Dec 2026: "Split the hall from the towers" (docs/development/submarine-signals.md, "The aerial's
ground", F8). No setting is new or changed. How the cost is split between the hall and its towers is the agent's, for the owner to revise.

### Changed

- **A VLF station is a hall with its towers behind it**: the VLF station's 2 by 2 hall and the great VLF station's 6 by 8 hall are solid,
  and colonists walk round them; their towers, the **VLF station towers** (2 by 12) and the **great VLF station arrays** (6 by 12), are
  buildings of their own just north of the hall, crossed slowly between the masts. Placing a hall shows its towers and lays them out too, so
  both are built; towers stand only just behind a hall of theirs. A hall is off the air until its towers stand, and while a roof covers them,
  and its inspect text says which. The cost and work of each station are shared between its hall and its towers, as much as before in all.
- Each station's picture is the one the owner picked, cut in two where only the aerial's leads cross, so hall and towers each draw their own
  part of it.

### Save compatibility

- Safe to add to a running save. A VLF station or great VLF station built before 0.512.0 keeps its old size and picture, as an old-pattern
  station that works as before. The stations of 0.512.0, which no save holds, are replaced by the halls and their towers.

## [0.513.0] - 2026-12-17 - Draft

Our own nuclear warhead, the fourth the owner asked for (card tb-warhead-next; docs/development/strategic-submarine-tubes.md, TB9d), with
D'thorga Framework 0.757.0. No setting is new or changed. Its zones, cost, research and the 40 people a town loses are authored; three
of its choices are cards for the owner (tb-nuclear-settings, tb-nuclear-town, tb-nuclear-neighbours).

### Added

- **A nuclear missile for the strike silo**: research Nuclear warhead after High-altitude burst, and make it at a fabrication bench with
  120 uranium. It bursts on the ground in the middle of the place: everything near it is gone, roofs and mountain rock included, its blast
  and heat reach across the map with fires and burns, the map's radios go off the air, and fallout lies downwind. A town with no one
  watching it loses 40 of its people.

### Save compatibility

- Safe to add to a running save.

## [0.512.0] - 2026-12-17 - Draft

The owner's picks of 17 Dec 2026 and their answers to vlf-aerial-footprint and vlf-footprint-request (docs/development/submarine-signals.md,
"The aerial's ground", F8). No setting is new or changed. Needs D'thorga Framework 0.756.0. That colonists cross the stations slowly rather
than walking round them, the great station's picture lifted 0.65 cell, and the hall rows the roof check leaves out, are the agent's, for the
owner to revise (card vlf-tower-passing).

### Added

- **The VLF stations stand on their towers' own ground, with their own pictures**: the VLF station takes a strip 2 by 14, its brick hall at
  the south end and six towers in a line, and the great VLF station 6 by 20, its hall and two hexagons of masts. Colonists can pick their way
  across between the towers, slowly, and a roof over the towers puts a station off the air; placing one under a roof is refused.
- The colonist keying Morse at the VLF station goes to its hall's south door.

### Changed

- The VLF receiver has its own picture, an olive steel case with a loop aerial in its lid, in place of the slow-scan camera kit's.

### Save compatibility

- Safe to add to a running save. A VLF station or great VLF station already built keeps its old size and picture, as an old-pattern
  station that works as before and still needs open ground behind it; only the new stations can be built.

## [0.511.0] - 2026-12-17 - Draft

The owner's card elf-own-line, answered 17 Dec 2026: "Either: a power line, or a line of its own" (docs/development/submarine-signals.md,
VL14). The wire's cost is the agent's, for the owner to revise. No setting is new or changed. Needs D'thorga Framework 0.756.0.

### Added

- **An ELF transmitter's aerial can be a wire of its own**: lay an ELF aerial wire across the world map with the line tools, as a power
  line is laid. It carries no power and costs less, and the transmitter counts it as it counts a power line.
- With an ELF transmitter built, the world map offers Plan for its aerial even before any power station stands.

### Save compatibility

- Safe to add to a running save.


## [0.510.1] - 2026-12-17 - Draft

The owner's picks of 17 Dec 2026. No setting is new or changed. Needs D'thorga Framework 0.755.0.

### Changed

- **Both ELF transmitters have their own pictures**: a concrete transmitter hall with the line's pole and insulators, and the fuelled one
  with its generator and fuel tank beside it, in place of the coast station's.
- The VLF receiver fitting and the Send a slow letter button have their own icons.

### Save compatibility

- Safe to add to a running save.

## [0.510.0] - 2026-12-17 - Draft

No setting is new or changed. Needs D'thorga Framework 0.755.0. Batch 2 of the damage marks' Next list (docs/development/damage-marks.md).
Where each building's scratches may fall, and the tracking beams' marks, are the agent's, measured from the pictures, for the owner to revise.

### Added

- **The tracking beams show their damage on the stand**: below half their hit points, soot and tears show on the feet, the hub and the box,
  turning with the stand, and they clear once it is repaired. The scattered scratches that fell on the grass between the struts are gone.

### Changed

- **Scratches stay on round and odd-shaped buildings**: on the great dish, the great bowl, the satellite dish, the bounce array, the
  medium-range launcher and the long-range fire control, a damaged building's scratches now fall on the building itself, never on the bare
  ground in its corners or beside it, in every facing. The sky antennas' scratches keep to their base plate. The radars, the microwave
  dishes, the silos and the other launchers stand on square pads and are unchanged.

### Save compatibility

- Safe both ways. Nothing is saved: a building already damaged shows the new placing at once.

## [0.509.0] - 2026-12-17 - Draft

No setting is new or changed. Needs D'thorga Framework 0.755.0.

### Added

- **A submarine's standing order opens on what her crew heard**: once home's ELF bell and long-wave traffic have gone unheard for 3
  days, her sealed order for a silent home is opened (docs/development/strategic-submarine-tubes.md, TB17).

### Fixed

- **A submarine's crew notice home has gone quiet even when the colony has no ELF line**: a boat with a VLF receiver counts her
  silence from when she first listens.

### Save compatibility

- Safe to add to a running save.

## [0.508.1] - 2026-12-17 - Draft

The owner's picks of 17 Dec 2026. No setting is new or changed. Needs D'thorga Framework 0.754.0.

### Changed

- **The ELF transmitter's Ring a code group button and the VLF receiver and trailed wire have their own icons.** The plain VLF
  receiver and the slow letter button are drawn again first.

### Save compatibility

- Safe to add to a running save.

## [0.508.0] - 2026-12-17 - Draft

The owner's card on the ELF line, "With the boat's first receiver", and their word of 17 Dec 2026 to carry on with the submarine
(docs/development/submarine-signals.md, VL6, VL14 to VL17). The four code groups' wording, the costs and the figures are the agent's,
for the owner to revise, and using the colony's power line as the aerial waits on a card. The ELF transmitters borrow the coast
station's picture, and the new fittings and buttons have no icons of their own yet. No setting is new or changed. Needs D'thorga
Framework 0.754.0.

### Added

- **A submarine can hear home on the long wave while she sails**. Fit a VLF receiver in her new receiver bay and her crew read
  broadcasts and letters under way, as deep as the signal reaches. A VLF receiver and trailed wire hears from just under the surface
  while she is no deeper than 60 m and goes no faster than a third of her speed.
- **The ELF line reaches a boat deep under the sea, anywhere on the planet**. After the new research ELF line, build an ELF
  transmitter on the home's power, or the fuelled one that burns chemfuel. Its aerial is the colony's own world power line, two tiles
  long or more, and the rock under it sets how deep it is heard: about 300 m over granite, less over other rock.
- Ring a code group from the transmitter: come up and listen, come up now, stay deep, or go home, each a quarter of an hour on the line.
  Or send a slow letter of up to 24 letters, about 12 an hour.
- Each hour the line is on the air, every boat in reach hears that home is still there.

### Changed

- A VLF letter or broadcast now reaches a listener only as deep as the signal carries. A station picking where to send a letter
  counts a boat too deep as not reached.

### For modders

- For modders: VlfEars.Register lets another assembly say how a caravan listens (a fitted receiver, how deep its aerial is, who reads
  what comes). VlfListener gains AerialDepthMetres, ListensUnderWay, Aboard and Hulls.
- For modders: GameComponent_PhobosHomeHeard keeps when each vehicle last heard home and since when it has listened; Silent(hull,
  hours) says whether home has fallen quiet. ElfLines.All lists every ELF transmitter, and CompProperties_ElfTransmitter runs on power
  or on fuel.

### Save compatibility

- Safe to add to a running save. Home-heard times are saved by the vehicle; the rest is worked out afresh.

## [0.507.1] - 2026-12-17 - Draft

No setting is new or changed. Needs D'thorga Framework 0.753.1, which turns a building's pieces with it. The towers, masts and front-drawn machines wait on the owner's card rotation-front-pictures (docs/development/buildings-turn-2026-12-17.md).

### Fixed

- **Air defence, sky dishes and silos can be turned**: the three missile launchers and fire control posts, the strike and interceptor
  silos, the anti-satellite launcher, the dazzler, the two linear amplifiers, the remote turret, the tracking beams, the satellite dish,
  the bounce array, the great dish and the great bowl. Racked missiles, cameras, dish heads, hatches, cables and lamps turn with them;
  where a dish or launcher points is still its own aim.

### Save compatibility

- Safe both ways. Buildings already built face north, as they always did, and stay as they are; an older version draws a turned one facing north.

## [0.507.0] - 2026-12-17 - Draft

No setting is new or changed. The owner asked for it on 17 Dec 2026: damage on the HF wire antennas shown on the antenna, not on the ground
beneath it (docs/development/damage-marks.md). Needs D'thorga Framework 0.752.0.

### Changed

- **A damaged wire antenna shows soot and tears on its masts**, its tuner and its feed box once it is below half its hit points, and they go
  again when it is repaired past half. The dipoles, inverted Vs, shortened dipoles, long wire and inverted L all show them, on every mast and
  facing. Damage still does nothing to the signal until the antenna is destroyed.
- The game's own scratches no longer lie in a row on the grass under a wire antenna.

### Save compatibility

- Safe to add to a running save.

## [0.506.0] - 2026-12-17 - Draft

The owner's cards on her tubes, answered 17 Dec 2026 (docs/development/strategic-submarine-tubes.md): "We make variants of all of these",
and whom to strike is the player's call. Costs and figures are the agent's, for the owner to revise. The new missiles borrow the
anti-satellite missile's picture until their own are drawn. No setting is new or changed. Needs D'thorga Framework 0.751.0.

### Added

- **Three new missiles for the strike silo and her tubes**: a penetrator missile that drives through a mountain's rock before it
  bursts, a submunition missile that scatters 24 small bombs over a wide ring, and a high-burst missile whose pulse silences radios
  across a region without hurting anyone. Research: special warheads (after medium-range missiles), then high-altitude burst. The
  high burst needs 40 uranium.

### Changed

- **The strike silo takes any strike missile**, chosen with its Keep loaded button, and the interceptor silo any interceptor.
  Striking a faction you are not at war with starts a war with them.

### Save compatibility

- A loaded silo in an older save keeps its missile. Safe to add to a running save.

## [0.505.0] - 2026-12-17 - Draft

No setting is new or changed. The owner asked for it on 17 Dec 2026: our own missile in a land silo and a missile defence of ours, so
inland colonies have them too (docs/development/strategic-submarine-tubes.md). The silos and missiles borrow the anti-satellite launcher's pictures until their own are drawn. Needs D'thorga
Framework 0.747.0.

### Added

- **A strike silo launches our own medium-range missile at a town or camp of a faction at war with you**, up to 3,000 km away. Pick
  the place on the world map: the pointer says why a place is refused, or how far it is and how long the missile will take. The
  hatch opens, the missile is thrown clear and lights above the silo, and it shows on the world map and on your radar until it lands.
  A town with no map open loses people, and remembers being struck from the air, with one of its radios knocked out.
- **An interceptor silo stops missiles coming down on the colony**, once a radar of yours holds them: two interceptors at each
  warhead, fired by themselves when they can still meet it, each silo saying what it waits for. Without a working radar they wait.
- Research: medium-range missiles (after the anti-satellite missile) and missile defence (after it and long-range air defence). Both
  missiles are made at the fabrication bench, and no trader sells them.
- **A missile in flight is a radar contact**: your own are shown as ours, and one flying at the colony sends the incoming warning as
  soon as a radar sees it.

### Save compatibility

- Safe to add to a running save.

## [0.504.0] - 2026-12-17 - Draft

No setting is new or changed. The owner's report of 17 Dec 2026, a C-17 landed at a Merchant's Guild with buttons missing, and their pick
the same day. Needs D'thorga Framework 0.738.0.

### Added

- **Trade by radio with a travelling merchants' guild**: a convoy standing at a Merchant's Guild (Vanilla Factions Expanded - Medieval 2)
  can call it, and your colonist on the line trades with the guild's own goods. The guild has no radio of its own, so the call goes
  through the convoy's radio.

## [0.503.0] - 2026-12-16 - Draft

No setting is new or changed. The owner's card of 16 Dec 2026, "Request by radio" (docs/development/trade-stock.md, "Introductions");
the goodwill a request costs is the same as an ally's (an agent default). Needs D'thorga Framework 0.736.0. With it, the owner's answer
passage-treaty, "Build it now": the passage treaty can be proposed, and an alliance grants passage as card S7 said it would once
passage was built.

### Added

- **Ask a faction at peace for a radio dealer or a parts trader by radio**: on a call, Request a trader caravan now opens for a faction
  that is not at war with you, not only for an ally, and offers the merchants that may be asked; the game's own caravans still need an
  ally. The letter that introduces the new merchants says so.
- **The passage treaty can be proposed**: it lets your travellers cross that faction's land at full pace, with no wait at the border.
- **An alliance grants passage too.**

## [0.502.0] - 2026-12-16 - Draft

No setting is new or changed. The fault-read of 16 Dec 2026 (docs/development/fault-read-2026-12-16.md; card fr-1216-fixes, "All now,
the serious ones first"; rows F1 to F14, L1 and C9), with D'thorga Framework 0.735.0. New radio rules figures, Defs rather than
settings: netBudgetMsPerSecond 5, one pool for every map together (an agent default); netWalkerSlackShare 0.2 and netEdgeDb 1
(authored); netBudgetMsPerTick keeps 0.5, now the most in any one tick. The VLF stations' aerialField: 2 by 12 for the first, 6 by 16
for the great station, north of the hut (authored, from the drawn size); whether it becomes a real footprint waits on card
vlf-aerial-footprint. The radio net's queue is counted for recordings: radio.net.rounds, waiting, worked and us. With them the rows E1
to E15: the 0.475.3 entry on wars with factions already hostile is reworded after its opening to say only factions able to make peace
qualify.

### Changed

- **VLF stations need open ground for their towers**: a station whose aerial field behind the hut is built on or roofed over goes off
  the air and says why, and the field is shown while placing it and when it is selected. The first station no longer offers a rotate
  button that did nothing.
- **An air defence zone lapses by itself, with a message, once no radio station at that home works a guard band**, so the batteries
  stop firing at flights nobody could hear.

### Fixed

- **The colony newspaper works again**: since 13 Dec its own things were never found when the game started, so printing a copy or a
  stencil, filing old copies, the "in the paper" moods and the sound of pages turning could all fail, and 26 red errors filled the log
  at every start-up.
- **Sonar bearing lines stop at the edge of the round scope**, instead of running on across the window.
- **The radio net costs far less in a busy colony**: building, roofing or a machine changing its hum now re-checks only the radio links
  that pass that spot, and a colonist's link is re-checked only once they have walked far enough to matter.
- **Radios no longer wait for ever to update while the colony is busy**: links waiting to be re-checked are served oldest first, so
  every one is reached in turn.
- **A VLF letter to a home with its own VLF station is now heard**: the timetable sends it from another of your stations instead of
  trying the home's own.
- **An air defence zone can always be lifted**, even once its station has lost its guard band.
- **A desktop on the network finds a station with a free channel**, instead of always picking the first station and showing "busy".
- **A Morse message keyed by hand no longer goes out twice**: only one colonist is called to a station's key at a time, so nobody is
  called away for nothing.
- **The VLF send window tells the truth**: it warns when no station is on the air, and shows which station and mode would really send
  the message.
- **A beacon's state is right at once after generators are left or taken at its mast**, and when a weather station is fitted there.
- **The air defence zone window, and the radar with a zone declared, cost less to draw.**
- **Sapper, breaching and smart raids keep their own way of attacking**: a raid that comes first for your stores, a found radio or a
  pictured target goes on with its own assault, and sappers and breachers come at you as they were sent.
- **The beaten-town and peace letters cost less while they stand**: they no longer search every town or map every frame, and a town's
  defeat check no longer looks through every part of the game first.
- **Trade-treaty prices no longer slow the trade window**: the treaty is looked up once for each trader.
- **A client too disloyal to go to war says so on its Declare war button**, instead of saying it will not fight itself.
- **A no-war treaty is not offered where something else holds a faction's goodwill**: it used to be signed and then lapse within the
  hour.
- **The greyed passage treaty says why it waits**: crossing a faction's land costs nothing yet.
- **A town's net heard only faintly no longer tells you who gathers there**: only a net you can make out does.
- **Pressing Declare, Ask for peace or Propose twice no longer sends two errands**: the second press says a word is already on its way.
- **An order by caravan from a faction with no caravans to send is refused, with a reason.**
- **Winning a war no longer fills the losing side's shops out of turn.**
- **Raids waiting to be aimed are forgotten when a game is made or loaded**, instead of carrying over from the game you left.
- **The advice on removing this mod says to do it only with no raid on a home map.**

### Save compatibility

- Safe both ways: nothing new is saved. A VLF station already built with walls or a roof over its aerial field goes off the air until
  the field is cleared, and a zone with no guard-band station left lapses at the next hour.
- A raid aimed at your stores, a found radio or a pictured target now saves its own assault; one saved before keeps the game's plain
  assault, as it had. Removing this mod while such a raid is on a home map still leaves its raiders with no orders.

## [0.501.0] - 2026-12-16 - Draft

No setting is new or changed. The owner's picks of 16 Dec 2026 on the Companion's Picks page: night 29's and night 35's icons, and the
whistlers' recording (docs/development/submarine-signals.md, VL12), with D'thorga Framework 0.734.1.

### Added

- **You can hear lightning's whistlers**: on a stormy night, a home that listens on VLF now plays them at its receiver as well as writing
  the line in the radio log. The sound is a real recording of a nose whistler, taped in Alberta in 1996 by Stephen P. McGreevy and
  given to the public domain.

### Changed

- **The Ledger has its own button picture** on the bottom bar, coins on an open book, in place of the game's silver.
- **The nuclear pulse's buttons have their own pictures**: Unplug antennas, Unplug every antenna and Reset the relay.
- **The air defence zone's button and Tensions between neighbours have their own pictures**, in place of the radar scope and the game's
  attack icon.

## [0.500.0] - 2026-12-16 - Draft

No setting is new or changed. Rig for quiet (docs/development/strategic-submarine-plant.md, SP17), with D'thorga Framework 0.734.0.

### Changed

- **Computers switch themselves off when their map is rigged for quiet**, as their fans would be heard through a hull, and come back on
  when the order is lifted. Their inspect text says why they are off.

## [0.499.0] - 2026-12-16 - Draft

No setting is new or changed. Submarine Part F, on your answers to sf-coasters and sf-radio-rows (docs/development/submarine-finding-and-depth.md,
SF13 and SF17), with D'thorga Framework 0.731.0.

### Added

- **Sonar bearings on the radar scope**: on the sky's scale, each bearing your listening arrays at sea hold is drawn as a faint wedge from
  where it was heard, as wide as its error, and each place two bearings fix as a diamond as wide as it may be off. They last as long as the
  hearing, six hours.
- **A coaster heard by a listening array of yours is found**: the radio log says so, and her panel says a listening array heard her through
  the water.

### Changed

- **A coaster is seen over the horizon, not within a tile**: from your coast or a caravan of yours, by the height of a lookout or a deck and
  her mast, at 30 km a tile, the same sums every vessel is found by. A lookout sees her on the same tile, no longer on the next one, so more
  coasters are found by radar, AIS, radio or a listening array than by eye.

### For modders

- BearingRule moved to D'thorga Framework's rules (Phobos.Framework.Rules), where sonar's bearings use it too; the radio calls it there.

## [0.498.0] - 2026-12-16 - Draft

No setting is new or changed. Your answers to the VLF cards of 16 Dec 2026 (docs/development/submarine-signals.md): a colonist at the
first station's Morse key, and whistlers on the long-wave receiver. The whistlers' sound is offered for your pick from real recordings
by Stephen P. McGreevy (public domain); until it is shipped, they are a line in the radio log. The log lines' words are agent-authored,
for your review.

### Added

- **A colonist keys Morse at the first VLF station.** When a message is due to go by Morse, the best free colonist at hand walks to the
  station's key and sends it by hand, faster the more skilled they are; with nobody free, it goes by tape as before.
- **Whistlers on the long-wave receiver.** On a night with a thunderstorm on any of your maps, your VLF receivers hear lightning's
  whistlers, once a storm, noted in the radio log.

## [0.497.0] - 2026-12-16 - Draft

No setting is new or changed: sending filler is a button on each VLF station, on at first (the owner's card). The great VLF station,
its ice and its filler, and VLF through a solar flare (docs/development/submarine-signals.md, VL8, VL11 and VL12). It needs D'thorga
Framework 0.730.0, for its ice. The great station's picture is a stand-in until its paid picture is picked.

### Added

- **A great VLF station is heard across the whole of most worlds.** After great VLF station research, a ring of masts (4 by 4, 30,000 W)
  sends fast keyed data on 19.8 kHz, deeper into the sea than the first station. Its two arrays ice up in freezing rain or wet snow, from
  your map's own weather: an iced array is heated clear, drawing a great deal more power, while the other sends at half power.
- **Send filler, or stand by.** Every VLF station keeps sending filler between messages, so nobody listening can count its traffic, at
  its full power. Turn Send filler off and it stands by at a tenth of its power, waking when something waits on the timetable.
- **VLF carries on through a solar flare.** A VLF station stays on the air while the flare cuts the grid and the shortwave sky, and the
  radio log notes the long-wave signal stepping in strength, once a flare.

### Fixed

- **A VLF station no longer goes off the air in a solar flare**: it was counted as without power when the flare cut the grid, though the
  radio's other stations carry on through it.

## [0.496.0] - 2026-12-16 - Draft

No setting is new or changed. The VLF band and the first VLF station, for the strategic submarine's signals but useful with no boat
(docs/development/submarine-signals.md, VL1 to VL7, VL9 and VL10; the owner's cards of 16 Dec 2026). The station's and the carried
receiver's pictures are stand-ins until their paid pictures are picked. The thought's words are agent-authored, for the owner's review.

### Added

- **A VLF station sends word from home to your people far away.** After VLF radio research, a VLF station (6,000 W) sends Morse and
  teleprinter text on 17.2 kHz across much of the world, one way. Press Send by VLF for a broadcast to everyone of yours in reach, or a
  letter to one home or caravan: a few lines, sent three times, eight hours apart. Nothing can answer, and you never learn who heard.
- **VLF receivers.** A VLF receiver upgrade lets a radio station at another home hear, with no aerial to fit; a VLF receiver to carry
  (made at a machining table, and sold by radio traders) lets a caravan hear while it has stopped. The people who hear are glad of the
  word from home.
- **The station says how far each mode is heard**, and the send window says whether a letter reaches its place and how long it takes on
  the air; the slow Morse reaches farthest, the faster text less far.

### Changed

- **Joint research counts the generator halls as power work**, with the game's own power projects.

## [0.495.0] - 2026-12-15 - Draft

No setting is new or changed: the beacon answers to D'thorga Framework's Travellers can lose their way in the dark. Needs D'thorga
Framework 0.715.0. The owner's cards rc-beacon and wf-beacon-reach of 15 Dec 2026 (docs/development/way-finding.md, WF8 to WF10;
docs/development/rtg-carried.md, RC12).

### Added

- **A radio beacon at a repeater mast keeps your caravans on their way in the dark.** A caravan at a mast of yours can **Fit a radio
  beacon** (20 steel, 2 components). Run by the mast's generators (25 W, after the weather station), it sends its call sign, and a caravan
  of yours whose radio hears it never loses its way at night. How far it is heard is worked out as for a call: the ground, the distance,
  the noise and the radio aboard. The mast's pane says whether it sends or stands silent for want of power.

## [0.494.0] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.716.0. The owner's card fa-plan-aim of 15 Dec 2026 ("Go for the stores,
then assault"; FA18 of docs/development/faction-attacks.md).

### Added

- **A planned raid makes for the stores its people saw first, then attacks.** A raid from hunger heads for your food and fuel; one
  for a prize, for your richest stores. The raid letter says so. Fired on, the raiders fight at once; after two hours on the way
  they give up the stores and attack anyway.

### Save compatibility

- Safe mid-game: a raid under way when the save was made keeps its aim.

## [0.493.0] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.715.0. The owner's card wf-clock of 15 Dec 2026 ("Yes, fold it in";
docs/development/way-finding.md, WF6).

### Changed

- **The pulsar clock keeps a caravan on its way, instead of making it 6% faster.** A caravan in touch with home by radio, with a
  telescope's clock running, never loses its way in the dark. It no longer speeds a caravan along a road by day, where nobody was lost.

## [0.492.0] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.714.0. The rest of slice 3 of factions that plan their attacks (FA32, FA33,
FA35, FA82, FA84, FA119 of docs/development/faction-attacks.md; the owner's go of 15 Dec 2026, and the cards fa-threats-list and
fa-raid-accounts-window, both "the colony's wars window"). Where a planned raid's people go first waits for the card fa-plan-aim.

### Added

- **Your sensors can catch an enemy gathering for an attack**: a recon picture of their town taken while they gather says so, and so
  does their town's radio net, heard from home far busier than usual. Each tells you who gathers and where, in a quiet message that
  says it may come to nothing. A raid's net overheard on its way in also tells you which home it goes for.
- **Threats you know of, in Your colony's wars**: below the factions, every enemy gathering you have learned of, the stage you last saw,
  and how you learned it. Click one to see their town. Only what you have learned is listed.
- **Each faction's last raids on you** are listed in its tooltip in Your colony's wars, with what they came for and how each ended.

### Changed

- **Raids are aimed from one place**: raiders who found your jammer still go for it first, and those whose satellite pictured your home
  still go for what it saw. Nothing changes in play.

### Save compatibility

- Safe to update. What you learn of an enemy's plans is kept in the save by D'thorga Framework.

## [0.491.0] - 2026-12-15 - Draft

No setting is new or changed in behaviour; one setting's label changes. The owner's choice, 15 Dec 2026, on Hiddensoul's point that
"repeater" fits the amateur radio feel better than "relay"; the cards are in docs/development/radio-framework-design.md, "Repeater,
not relay".

### Changed

- **Relays are now called repeaters, as radio amateurs call them.** A convoy's relay mast is a repeater mast, a relay post is a
  repeater site, and a data relay is a data repeater, in every label, message, button and the player guide. The setting once called
  "Relay masts and radar sites wear and can be raided" is now "Repeater masts and radar sites wear and can be raided", and keeps its
  value.

### Save compatibility

- Safe: only the words change. Masts, sites and everything fitted to them stay as they were in a save.

## [0.490.0] - 2026-12-15 - Draft

No setting is new or changed. The owner's card on a cavity combiner, 15 Dec 2026 ("Offer a cavity combiner too"; docs/development/rtg-carried.md):
a second answer to what a relay mast loses with two radios, beside the generator of 0.488.0.

### Added

- **A cavity combiner for a relay mast with two relay radios**: fitted by a caravan (30 steel, 4 components) in place of the plain combiner, it
  needs no power. Each radio then loses 1.5 dB in sharing the antenna, not 3, so calls through the mast reach further. A generator left there
  makes up the rest with about 41 W, not 100. The 1.5 dB is a ballpark from repeater builders' figures for cavity combiners on well spaced channels.

## [0.489.0] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.709.0. The second half of slice 2 of factions that plan their attacks (FA82 of
docs/development/faction-attacks.md): a fix of their direction finders is one the colony is told of, so a raid's account may name it.

### Changed

- **A raid's account names your jammer or station that its faction had fixed**, as the town's pane on the world map tells it: "They knew
  of" it, "fixed by its signal". Pictures from orbit are not named, as your colony never learns which were taken.

## [0.488.0] - 2026-12-15 - Draft

No setting is new or changed. Part two of a radioisotope generator that works where it is carried (step 7, RC9 and RC10 of
docs/development/rtg-carried.md, the owner's cards of 15 Dec 2026): at a relay mast. The mast needs no power, as before; a generator
left there runs its extras.

### Added

- **A caravan can leave a packed radioisotope generator at a relay mast, and take it back**, as at a radar site.
- **With two relay radios, a generator at the mast runs their amplifiers**, making up what they lose in the combiner, so calls through
  the mast reach as far as with one radio. They need about 100 W for all of it; less makes up part.
- **A weather station for a relay mast**: fitted by a caravan and run by a generator there, it sends its readings to a home that reaches
  the mast by radio. Upwind of the home, it sharpens the home's forecast as a neighbour's readings do.

### Changed

- **Raiders who knock a mast down carry off its generators**, and the letter says so.

### Save compatibility

- **Generators already set up at a radar site stay where they are.**

## [0.487.0] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.704.0. A client town fired on the owner's Osprey as it left that town (RD35
of docs/development/radar-and-air-defence.md); the owner's yes of 15 Dec 2026.

### Fixed

- **Your client states never fire at your aircraft by mistake**: they keep your flights on their lists, even when their goodwill with
  you has fallen below an ally's.

## [0.486.0] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.701.0. The first half of slice 2 of factions that plan their attacks
(docs/development/faction-attacks.md, with the owner's go of 15 Dec 2026): this mod's reasons for a raid. The letters' words are
agent-authored, held for the owner's review.

### Added

- **A raid's letter can name the war between you, your client state, or hunger as its cause**: a faction at war with you comes "for
  the war between you", one whose town your client took, or that is at war with your client, says so, and a town in hard times you
  have heard of on the Ledger comes for food. Only the weightiest reason is named, and nothing about the raid itself changes.

### Save compatibility

- **Raiders your missiles shoot down on their way in are remembered by their faction for a year**, and its next raid may come for
  them. An older save starts with none remembered.

## [0.485.0] - 2026-12-15 - Draft

No setting is new or changed, and nothing in play changes. Needs D'thorga Framework 0.700.0. Slice 1 of factions that plan their attacks
(FA113 of docs/development/faction-attacks.md, with the owner's go of 15 Dec 2026): satellite pictures, then found emitters, move onto
the Framework's knowledge kit.

### Save compatibility

- **What enemy satellites pictured of your homes is now kept with the rest of what factions know**: a save from before carries its
  pictures over once, and a raid aimed by one still goes for what stood then and still stands. Going back to an older version
  afterwards forgets them, so the next raid is aimed as if no picture had been taken, until the next pass.
- **Where enemies found your jammers, radars and stations by their signals is kept there too**: a save from before carries each fix
  over once, and the hunt's own trail stays on the machine as before. Going back to an older version afterwards forgets the fixes,
  and an enemy who had one must find the machine again.

## [0.484.0] - 2026-12-15 - Draft

One new setting, under Air defence: Enemies may bluff your air defence (on). Needs D'thorga Framework 0.697.0.

### Added

- **Enemies may call your station pretending to be someone else's flight.** An enemy's air raid, as your radar first sees it, calls on
  the guard frequency as a flight of the likeliest faction that is no enemy of yours. Tribal and medieval factions never do: they have
  no radios.
- **Whoever keeps radio watch judges the call.** They see through it if their Social reaches 6 against an industrial enemy, 10 against
  a spacer one or 14 against an ultra-tech one; 4 more when the faction claimed really has a flight plan due with you, and 2 less for
  each of the moving-target filter, the plot extractor and the optical tracker at that home. A subpersona only logs it, unconfirmed.
- **Believed, your batteries hold their fire**, and the radar names the raid only once it is four fifths of the way in, so its warning
  comes late and it lands whole. **Seen through, it is named at once**, and the faction it pretended to be thinks less of the raider
  (10 goodwill, where the game lets it move) and trusts you more for the warning.
- **An enemy's scout over your air defence zone calls the same way**: believed, it is let pass as the claimed faction's flight; seen
  through, your batteries fire at it.

### For modders

- **For modders: EnemyClaims is one call any attack can make.** Weigh(home, liar, named) says what the colony made of a claim (no
  claim, unheard, unconfirmed, believed or seen through), Logged writes it to the radio log, and Caught settles a caught one; FliesNear
  and Aids are public too. A held raid keeps its claim. The names are not yet promised.

## [0.483.0] - 2026-12-15 - Draft

One new setting, under Air defence: Air defence zones fire at silent flights (on). Needs D'thorga Framework 0.696.0.

### Added

- **Declare an air defence zone round your home.** A radio station with an aviation transceiver offers Air defence zone: declared,
  the zone covers land your colony and its client states hold and a band four tiles round your homes and client towns, wherever your
  radars see. Aircraft of factions that are no enemy of yours call your station on the guard frequency as they come in, and the call
  goes in the radio log when somebody keeps radio watch; with nobody on watch it goes unheard.
- **Friends file a flight plan.** A dispatch you asked for files one with your station as it sets out, so your batteries know it
  with nobody on watch, and no longer risk firing at it by mistake.
- **An aircraft that says nothing is judged as an enemy's air defence judges yours**, by the same rule: unknown and coming at one of
  your homes, or an enemy's warplane, and your batteries fire one missile at it; unknown and harmless, it is only logged. A shot at a
  faction that is no enemy of yours costs 15 goodwill with it, hit or miss, and the message says so.
- **Some resent the zone, and one defies it.** Each season, factions whose aircraft crossed it lose 2 goodwill with you, never your
  allies or client states; the faction that likes you least then flies through without calling, to show it does not accept the claim.
- **The zone's window and the world map.** A scope of the zone with a sweep and its band as a ring, every flight of the last day as a
  blip by bearing and distance, coloured by what it did; today's figures, the flight plans filed and a log beside it. On the world map
  each zone is a ring round its home, and the flights in it blips with a card on hover. How it works: the player guide's radar and air
  defence chapter, Air defence zones.

### Changed

- **The setting Air defence fires at unidentified contacts now says** that a declared zone may fire at a neutral's silent aircraft.

### For modders

- **For modders: WorldComponent_PhobosAirZones holds each world's zones**, with Declared, PlanDue (a faction's flight plan standing
  with a home) and its log; MapComponent_PhobosAirDefence has FireAtFlight. A dev action turns the zone's season: Air defence zone:
  the season turns now (test). The names are not yet promised.

## [0.482.0] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.695.0.

### Added

- **A faction's land growing or shrinking is world news.** When D'thorga Framework's territory finds a faction's land grown or shrunk by
  a tenth, the gazette and the radio log tell of it once, with the town that did it.

### Changed

- **Each town's territory reaches by its people now.** The living economy's count of who lives there sets how far its land reaches,
  and a client state's towns reach by its tier: a tribe as a village, up to a federation as a city.

## [0.481.0] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.694.0.

### Changed

- **The radio net no longer stalls the game once a second in a big colony.** It used to work out every radio's link to every station
  antenna again in one tick, about 50 ms on a colony of nearly 500 pawns. Now a link stays as it is while neither end has moved and
  nothing on the map has changed. What does need working out again is spread over the next second, half a millisecond a tick.
- **A link can now lag a little behind**: up to about two seconds after a colonist walks or a wall goes up, and up to about ten
  seconds after a door swings or HF opens for the day, as every kept link is worked out afresh at least every ten rounds. A
  radio or a station new to the net is worked out at once, as before.

### For modders

- **For modders: RadioRulesDef has two new figures**, netBudgetMsPerTick (0.5) and netMostKeptRounds (10), and RadioEndpoint a
  Fingerprint of what a map link reads from it. The net's time shows under the timing section "radio net".

## [0.480.1] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.694.0.

### Fixed

- **A selected station no longer slows every frame.** Its Unplug all button looked through every building the colony owns to find
  the stations; each map now keeps its own list of them, which the radio net reads too.
- **Opening the joint research window no longer stalls the game** for a quarter of a second: the plan worked out how long a round of
  each size would be away many times over, and now keeps each answer while it is made.
- **The mail window no longer hitches every few seconds while open**: each kind of mail's time was worked out twice, and now once.

## [0.480.0] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.694.0.

### Added

- **Treaties of ours, signed on the Ledger's new Diplomacy page.** Non-aggression, trade, defence and alliance, for one, two or five
  years (an alliance also until ended). Each needs goodwill and trust: propose at a radio desk that reaches them, by an envoy in a
  caravan at their town, or by a courier's letter, and the choice says beforehand whether they would sign, and if not, what is short.
  A colonist's Social skill helps. A treaty binding no war closes war between you both ways; a trade treaty gives a twentieth better
  prices at their traders. Passage waits for territories.
- **Trust, a faction's memory of your word.** Promises kept and broken, calls answered and ignored, help, wars and raids are entries
  both ways, each counting half as much every two years (a break every four). The page shows why each side trusts the other.
- **Ending a treaty early, or declaring war on its partner, is a break of your word**: their trust falls by 30, and every faction you
  have met hears of it. A treaty kept to its end counts in your favour; one whose partner turns hostile lapses, and nobody pays.
- **Your client states now choose whether to fight in your wars.** Weighed at a war's start and each quadrum: one fights beside you
  with loyalty above 50 and a town within 40 tiles of the enemy; otherwise it stays out, and its governor says why. Fighting costs
  it a tenth of its year's output each quadrum.
- **A war declared on your client calls on you**, and declaring war on its enemy makes the client's war part of yours. **A client can
  be ordered to declare war** from the Client states page (its new Declare war button), when loyal enough.

### For modders

- **For modders: Treaties.NoWar, Treaties.PactWithEnemyOf and Trust.Of answer for other mods**; a Harmony postfix on
  Tradeable.GetPriceFor gives the trade treaty's prices.

## [0.479.0] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.693.0.

### Added

- **A colonist answering an enemy's call on guard can bluff.** With the aircraft's new switch on, whoever answers, aboard or on
  radio watch at home, claims another faction's aircraft, and their Social skill decides whether the enemy believes it. A faction
  with its own flights in the sky near by is the likeliest to be claimed. A subpersona never bluffs.

### For modders

- **For modders: GuardAnswer carries the answerer's Social level**, and GuardCalls answers the Framework's new FliesNear from the
  living sky.

## [0.478.0] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.691.0.

### Added

- **Towns call aircraft on guard, and somebody must answer.** The call goes from the town's radio to the aircraft's on 121.5 or
  243.0 MHz, by the same link sum as every contact, so distance, hills and jamming count. A colonist aboard answers; with nobody
  aboard, whoever keeps radio watch at home, or a station's subpersona operator, answers through the aircraft's radio, and if
  nobody can, the best colonist is sent to a radio desk.
- **Your own missile batteries call friends on guard as they fly in**, when a station with the aviation transceiver has somebody,
  or its subpersona, on radio watch, and then never fire at them.

### For modders

- **For modders: a band's guardMHz names its guard frequency**, and LinkBudgetService.EvaluateGuard sums a call on those bands only.

## [0.477.0] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.690.0.

### Added

- **Radio trade and goods orders reach a town's shop.** Where a town keeps a radio dealer's shop beside its trader, trading by radio
  asks which of the two to trade with, and the goods order window has a button for each, with the shop's own stock and prices.
- **A town's truck brings a shop's goods as that shop's own driver**, who sells what you ordered and what the shop stocks. Goods left
  unbought go back to the shop, or to the town's trader if the town no longer keeps it.

### Changed

- **Goods can be ordered from a town while its shop trades**, even when its own trader does not; the order window opens on the first
  that does.

## [0.476.1] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.689.1.

### Fixed

- **Place names under a radio path's side view no longer run into each other.** With long names, such as two relay masts, the
  distance between them moves to a line of its own under them. The same goes for the side view to a satellite and the one in a
  map's link window.
- **A road camera's convoy name no longer runs under the date** at the top of its picture: a long one is cut short, with the whole
  of it in a tooltip.

## [0.476.0] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.689.0.

### Added

- **Satellites can be bought from the parts trader's trade ship**, and from no other trader: about one visit in four it carries one
  satellite, or the missile that brings one down.

### Changed

- **A trader asked for by radio is each kind as often as the game sends it.** Far calls, the region's trader offers, the standing
  order for a trader and a town's goods picked a faction's caravan kinds evenly, so a rare kind came up as often as a common one.

## [0.475.3] - 2026-12-15 - Draft

No setting is new or changed. Needs D'thorga Framework 0.688.4. The owner's answers to the bug hunt's questions of 14 Dec 2026.

### Fixed

- **The colony can declare a war of ours on a faction already hostile to it**, if it is one able to make peace, with fronts, a score and
  a peace. Pirates and others who never make peace stay out of it. Plain hostility no longer counts as being at war.
- **A war of the colony's with a faction in the other bloc ends with the World War's peace, on close terms**: towns back, goodwill back
  and a letter. It ended quietly before, with no goodwill given back.
- **A faction at war with the colony is never drawn into the colony's bloc** in a World War; it goes to the other side.
- **A client state whose towns are all occupied stays a client until the peace.** It was ended the next day, losing its loyalty, history,
  works and lent people.
- **A client town handed to another client takes its open calls and the goods set aside there with it.** They were left with the old
  client, where nothing could answer or collect them, and the calls ran out at a cost to its loyalty.

## [0.475.2] - 2026-12-14 - Draft

No setting is new or changed. Needs D'thorga Framework 0.688.2. Fixes from a bug hunt over the past days' work.

### Fixed

- **A war of the colony's against a foe it beat to its last town now ends in a won peace**: razing that town defeats the foe, and its
  war was never looked at again, so it stayed fought for good, with no peace, reparations or letter.
- **A war the colony lost leaves the foe only the client towns it holds**, as the peace letter says. Towns the colony's clients had
  taken from the foe in it stayed theirs for good before; they now go back to the foe with the rest.
- **The news of a war two factions ended because one was beaten reads right.** It shared its text's name with the letter about a
  town the colony beats, so it showed that letter's words, with blanks where the town's names go.
- **A World War at peace whose waiting towns are all gone ends**, so another can begin. A waiting town destroyed or taken in
  another war before the colony said what becomes of it kept the war on the list, and no World War could begin again.
- **A beaten town given to one of the colony's clients stays theirs.** With none of the client's people on its map yet, the game
  saw it beaten again a moment later and razed it, giving the colony's name a razing and the town's enemies their thanks twice.
- **A client founded by a party that leaves nobody in its caravan no longer logs an error**: the empty caravan was put away twice.
- **Goods asked of a client to be brought home, with no home to bring them to, are set aside at its town for collection**, as the
  message then says. They were counted against the client's year and never came.
- **Combat suppliers still sell jammers, the heavy amplifier and missiles, now from this mod's own stock lines**, which moved here
  from D'thorga Framework so that the Framework alone starts with no errors.
- **A radio desk whose computer locks up from RF in the radio room no longer leaves a blank line in its details**, which the game
  logged as an error each time it was shown.
- **A satellite dazzler under a roof draws only its idle power**: it cannot blind anything there, but drew its full 6 kW through
  every hostile pass.
- **Looking for prints and recon pictures to work on can no longer fail when a disk of the home's store has just worn out**: the
  look found the failed disk and lost files from the list it was walking, which the game logged as an error.

### Save compatibility

- Safe both ways.

## [0.475.1] - 2026-12-14 - Draft

No setting is new or changed. Needs D'thorga Framework 0.688.1.

### Fixed

- **Missile research from other mods counts as strategic weapons, not arms or machines** (the owner, 14 Dec 2026): Dead Man's
  Switch's missile engineering, MIRVs and anti-ship missiles, and all 21 of IRBM's projects. "Engine" no longer finds "engineering",
  a missile counts more for strategic weapons than for arms, and a project's research tab has a small vote again. Air defence stays
  arms. Fewer projects are left with no field: 9, against 14.

### For modders

- A field's test may list wholeWords, found only as whole words, beside words, found from the start of a word. The radio's rules
  Def gains jointFieldVotes' tab weight.

### Save compatibility

- Safe both ways.

## [0.475.0] - 2026-12-14 - Draft

No setting is new or changed. Needs D'thorga Framework 0.688.0, which holds the traders' stock lines.

### Added

- **Traders now sell radios, antennas and computers**: hand-helds, manpacks, laptops, base stations, dipoles, dishes and computer
  parts, from outlander caravans and towns, trade ships and imperial traders (the owner's cards of 14 Dec 2026; docs/development/trade-stock.md). Paper and ink are sold with the materials.
- **Combat suppliers sell missiles for your launchers**, as they sell mortar shells, and now and then a jammer or the heavy
  amplifier.

### Changed

- **Every good of this mod now has a tech level**, so tribal traders no longer stock them. QSL cards, awards, newspapers, research
  papers, the code book, the almanac, mailbags, telescope tapes and the remote gun are never sold; satellites wait for a trader ship of ours.

### Save compatibility

- Safe both ways: traders' stock is drawn again at their next visit.

## [0.474.0] - 2026-12-14 - Draft

No setting is new or changed. Needs D'thorga Framework 0.687.0.

### Added

- **Aiming by hand over a very long link is slower** (signal delay LT3 and LT5, the owner's go-ahead of 14 Dec 2026): a gun aimed
  through a machine's picture takes longer to aim once the signal takes over 0.2 s there and back, up to twice as long at 2 s, and hits a
  moving target up to a fifth less often; a still target loses nothing. A coarse picture's loss and the delay's together never fall below
  the coarse picture's worst. No link in play is that long yet: on one map, or between neighbouring tiles, a signal takes under a
  millisecond, so every remote gun aims as before. It is ready for flying by hand from a far station, which comes later.

### For modders

- The curve's figures are in the radio's rules Def: delayFeltSeconds, delayHandOverSeconds, delaySlowestAim and delayWorstAim. A remote
  control source gives a link's round trip and what it does through RemoteLink (RoundTripSeconds, DelayAimPace, PictureAimMoving), from
  RoundTrips.HandsOn.

### Save compatibility

- Safe both ways: nothing new is saved.

## [0.473.0] - 2026-12-14 - Draft

No setting is new or changed. Needs D'thorga Framework 0.686.0.

### Changed

- **Research from other mods finds a better field for joint research** (the owner's idea of 14 Dec 2026, and the go-ahead the same
  day): every kind of clue now votes, and the field with most votes wins: what the project unlocks, which build menu tabs and item
  categories those things sit in, its name, its description, and the research before and after it. Before, the first clue found
  decided alone. Tried on the projects whose field is known, it puts 193 of 226 in the right one, against 172 before. Brewing,
  cooking and gravship research from other mods, among others, now sit where a player would look for them.
- **Missile launchers count as arms, not engines and machines**: "launcher" and "rocket" moved there.
- **A few projects with almost nothing to go on are now general** rather than guessed: 14 of the 444 with no pin, against 8.

### For modders

- How a project with no pin is sorted is in the radio's rules Def, jointFieldVotes, each weight changeable in XML. A tool kept
  with the mod's source sorts a whole mod list offline and grades the weights against the pinned projects.

### Save compatibility

- Safe both ways. Nothing about a field is saved, so after the update a town may be good at different fields.

## [0.472.0] - 2026-12-14 - Draft

No setting is new or changed.

Agent-authored text in this version: the figures and words of the new joint-research field, for the owner's review.

### Added

- **Towns may be good at letters and statecraft, a new field of joint research**: printing and the news, books and records, and
  the running of a state. Typewriting, duplicating, rotary printing and statecraft are in it, and other mods' printing presses,
  bookcases, libraries and government research find it by themselves.

### Save compatibility

- Safe both ways. What a town is good at is not saved, so after the update some towns are good at different fields.

## [0.471.1] - 2026-12-14 - Draft

No setting is new or changed.

Agent-authored text in this version: which joint-research field each of our projects is in, for the owner's review.

### Fixed

- **Joint research puts our own projects in the fields a person would look for**. Every one of our 105 projects now has its field
  by name, as the game's do, since much of what ours unlock (vehicle fittings, upgrade trees, building upgrades) says nothing the
  field tests can read.
- **Other mods' distilling research is no longer taken for food**: food and drink looks for a distiller, a still for spirits, and
  making and materials for distillation, kilns and petroleum.
- For modders: the research check refuses a project of ours that has no field.

### Save compatibility

- Safe both ways. Nothing about a project's field is saved.

## [0.471.0] - 2026-12-14 - Draft

A setting is new: Researchers read copied schematics at work, in Data links, off. Needs D'thorga Framework 0.685.0.

### Added

- **Recorded lessons are read at work, by whoever does a work that uses their skill** (the owner's card of 14 Dec 2026, "Recorded
  lessons too"): a cooking lesson under Cooking, a crafting one under Crafting, Smithing and Tailoring, an Intellectual one at a
  research bench. A sitting a day, with a bar showing how far through their hours the reader is. A lesson in a skill no work uses
  is still read for fun only.
- **Researchers read copied schematics at work**, a setting, off (the owner's cards of 14 Dec 2026: "for those who really want it,
  but disabled by default", and limited): only while one of the projects a copy helps is the research in hand. Off, copies are
  read for fun only, as the game's own schematics are.

### Save compatibility

- Safe both ways.

## [0.470.1] - 2026-12-14 - Draft

No setting is new or changed. Needs D'thorga Framework 0.684.0.

### Fixed

- **Joint research papers are read as research, not only for fun** (the owner's report of 14 Dec 2026). While research in a paper's
  field is in hand, a researcher now takes the paper, or the folder it is in, to a bench and reads it until its small start is given,
  with a bar showing how far through it they are. Before, a paper waited for somebody to pick it for recreation.

### Save compatibility

- Safe both ways.

## [0.470.0] - 2026-12-14 - Draft

No setting is new or changed. Needs D'thorga Framework 0.683.0.

Agent-authored text in this version: the first-steps letter, for the owner's review.

### Added

- **A new colony's first-steps letter says what is worth knowing in the first days**: what decides who hears whom on the radio,
  and the base station and hand-helds.

### Save compatibility

- Safe both ways. Only a new colony gets the letter.

## [0.469.1] - 2026-12-14 - Draft

No setting is new or changed.

Agent-authored text in this version: the wording of the relay mast names, for the owner to revise.

### Fixed

- **Each relay mast is named for where it stands**: "Relay mast 60 km north of Fenit", from the nearest town, so a letter, its
  postmark, a message and the world map say which mast it is. The name follows the towns as they come and go, looked at once a
  day.

## [0.469.0] - 2026-12-14 - Draft

No setting is new or changed. Needs D'thorga Framework 0.678.0.

### Added

- **The coast station's weather radar warns ships at sea** (living region LR66; the owner's cards of 14 Dec 2026): a new upgrade of the coast
  station, after radar research, a white radome on a short tower beside it. Once an hour it looks at the coasters at sea within about 12 tiles
  of home; where rough weather lies on a ship's way within that reach in the next 12 hours, the station warns her on the medium waves, and she
  turns back before halfway or runs on past it. The radio log says what the radar saw and what she did. Its picture is a paid edit of the
  station's own.
- **A turn back on a warning costs by its hours** (the owner's card "Cost by hours lost"): her port loses only her days getting back, at a
  wait's rate, never the whole trip.

### Compatibility and limits

- A weather radar sees rain and the wind in it, not the waves: the warning reads the sea the game's weather gives. Its power is counted in
  the station's own draw.

## [0.468.0] - 2026-12-14 - Draft

One setting is new: **Factions may declare war on the colony** (on), under Calling other people, Other factions.

### Added

- **Your colony's own wars** (wars of ours, step 5; the owner's cards 3, 4 and 5 of 13 Dec 2026): your colony may declare war on a faction
  that has given it a cause in the last year (a raid on your colony, an attack on your people away from home, a town of your client state
  taken or held, a war on your client state or an ally). Open **Your colony's wars** on the Ledger's Client states page: the word goes from a
  radio desk that reaches them, said by the colonist best suited, or else a courier carries it. They turn hostile through the game's own
  goodwill, so the game's own letter says so.
- **A faction may declare war on your colony**: a neighbour whose tension with your colony is past the line, and a quarter stronger along your
  border, warns you on the radio, then declares at the next quadrum if nothing has changed. It never adds a raid: the storyteller still
  chooses those. Behind the new setting, on by default.
- **A war's score moves only by deeds**: a town taken by your side +18, by your own people +25, a raid beaten off +5, a town you held lost
  -20, a client's town lost -25. It never drifts by the day. Shown on the war's row in Your colony's wars.
- **Peace asked at the desk, accepted from facts**: the foe accepts when it is worn out, or when the score is 30 or more either
  way, and offers peace itself at +30; never by chance. Won, it pays from what its towns have put by and its shops' silver, sent
  by drop pod, and the towns your colony holds wait for your decision; close, a white peace gives every town back; lost, your
  colony gives back what it holds, the foe keeps your clients' towns it holds, and your colony pays 20 silver a point below
  nothing, as far as it has silver at home. Then goodwill from before the war comes back, and a truce of 60 days.
- **A town your colony beats in its own war is held**, as in a World War: it stays its owner's in name until the peace, and counts +25.
- **Dev actions** for the colony's wars: declare on a faction with a cause given, a faction declaring on the colony, the score moved by 10
  either way, and a peace asked and answered at once.

### Save compatibility

- Safe to add. A save keeps the war engine's warnings and couriers on their way; nothing changes until a cause is given or a tension passes
  the line.

## [0.467.0] - 2026-12-14 - Draft

No setting is new or changed.

### Added

- **A desktop as a radio desk** (the owner's word "Go ahead and build the networked desk", and the cards "A full desk, voice too" and
  "Every desktop carries voice"): a desktop computer on the same data cable as a working radio station sends mail, calls factions and
  keeps the radio watch, and colonists called to a radio desk may go to the nearest desktop. The call goes out through the station and
  takes one of its channels. Its pane names the station, or the one thing it waits for; with the station off the air or the cable cut,
  its buttons stay in view, greyed, saying why.

### Save compatibility

- Safe to add. Desktops already built become desks at once where a station is on their cable.

## [0.466.0] - 2026-12-14 - Draft

No setting is new or changed.

### Added

- **The MF whip** (the owner's card "An MF whip on a mast as well"): a short fibreglass whip with a small amplifier at its foot, fitted to a
  radio mast as an upgrade, on a side arm low on its left, drawn on the mast and the taller mast. A station with the MF receiver on that
  mast's coax hears 518 kHz and the 2 MHz marine band through it. It only listens.

### Changed

- **The MF receiver hears only through the MF whip**: the ferrite rod it had in its case is gone, as the marine transceiver needs the marine
  antenna.

### Save compatibility

- Safe to add. A station that heard MF by its rod hears it no more until a mast on its coax has the whip.

## [0.465.0] - 2026-12-14 - Draft

Needs D'thorga Framework 0.673.0. No setting is new or changed; the economy's figures gain seaHeldDayShare (0.02 of her cargo a day, authored).

### Changed

- **A wait in port costs by its hours** (the owner's card "A wait costs by the hours held", for LR52): a coaster that stays in port for the
  weather costs her town a fiftieth of her cargo for each day she waits, by the hour, and never more than a trip turned back. A wait no longer
  counts as a ship turned back, so a forecast that holds ships in port now saves their towns more than it costs them.
- **The port card's storm line** now says what the sea cost the town in all: ships turned back, held in port or caught out.

### Save compatibility

- Safe to add. A ship already waiting when the game was saved costs her town nothing for that wait.

## [0.464.0] - 2026-12-14 - Draft

Needs D'thorga Framework 0.672.0. No setting is new or changed; two rules figures are new in the radio's rules Def: seaForecastHours (4) and
seaForecastFarthestTiles (70).

### Added

- **Sea forecasts sent to ships** (LR52, coast station step 4, the owner's cards): every 4 hours the colony's coast station sends its
  harbour board's forecast to the ports it reaches within 70 tiles, judged one way, as a broadcast is. A coaster in port that hears it
  reads the sea as far ahead as the board (24 hours with the signal mast, 2 days with the lit screen); with only the chalkboard nothing is
  sent.
- **A free gale warning, then a subscription**: a port that does not take the forecast hears only a gale word, when one of its ships in port
  would sail into a sea she cannot see. A warning that keeps her in port brings goodwill and a thank-you, and once a year a letter asking for
  the forecast for a fee a year, as the frost forecasts do. A port that takes it renews each year only while it spared its ships something.
  The Ledger's economy page lists each one.
- **A coaster caught out costs her port cargo**: a quarter of her cargo's worth (seaCaughtOutShare in the economy's figures, authored), counted
  with the trips the sea turned back. What a forecast held back from that is measured from the true sea, never rolled.
- The ships' NAVTEX receiver and the NAVTEX mode (300 Hz, FSK at 100 baud, after ITU-R M.625-4), for the link sum.
- Seen-in-play notes for rows 2491 to 2494.

### Save compatibility

- Safe to add. The subscriptions and the yearly letters are saved in the economy's store; going back to an older version forgets them and
  the cargo lost at sea.

## [0.463.0] - 2026-12-14 - Draft

Needs D'thorga Framework 0.671.0. No setting is new or changed; the explanation of Wars may begin among the world's factions now says a
faction losing any war of its own begins no other, and that wars already begun go on until they end.

### Added

- **Wars end from exhaustion** (wars of ours, step 4): each quadrum, after the fronts move, each side of a war between two other factions is
  weighed, never rolled. A side holding no towns, or nearly none of its own, is beaten. A side with half its own towns held by the enemy, or
  two years of hard times, asks for peace and gives back what it holds. Both worn out with fronts still for a year stop where they stand,
  each keeping what it holds. The side that began it offers peace once it has what it went to war for: a quarter of the enemy's towns facing
  its own, or, over towns lost to each other, every one of them back.
- **The terms of a peace**: the side that won keeps the towns it holds for good, and the other's go back to their owners; a faction left
  with no towns is gone from the world. Goodwill from before the war returns, and a truce of 60 days (a year) holds. Told by a war news
  notice, the radio log's world news and the gazette's "Peace on the border".
- Two dev actions: Wars: weigh weariness and make peace now, and Wars: end a war now. Wars: what our war list holds now shows each war's
  weariness and how it would end.

### Changed

- **A faction losing any war begins no other**: a quarter of its own towns held by the enemy counts as losing, as a quarter of its side's
  towns lost in a world war already did.

### Fixed

- **A town won in a war between two factions is held again**: since 0.459.0 it was held only while a world war was fought, and then on the
  world war's list, so the world war's peace would have settled it. Each war now keeps its own towns, and at load a town on the wrong list
  moves to the war it was taken in.

### Save compatibility

- Safe to add. The colony's own wars do not end this way: they wait for peace at the radio desk (step 5). Going back to an older version
  leaves the wars on the list without an end, and the towns they hold are forgotten.

## [0.462.0] - 2026-12-14 - Draft

Needs D'thorga Framework 0.668.0. No setting is new or changed.

### Changed

- **A new name: D'thorga Signals and Society** (the owner's choice), formerly D'thorga Radio Framework, because the mod now carries far
  more than radio: mail, newspapers, banking, friendships, joint research, diplomacy, client states and wars. The mod list, the settings
  window, the setup wizard, the README, the Workshop page and the player guide use the new name; the About description now says what
  the mod covers.

### Save compatibility

- Safe: only the name players see changes. The package ID stays PhobosDthorga.RadioFramework, so saves, settings and load order carry
  on as before.

## [0.461.0] - 2026-12-14 - Draft

Needs D'thorga Framework 0.668.0. No setting is new or changed.

### Added

- **The round trip on the link sheets**: how long a signal takes to get there and back, from the speed of light over each hop,
  plus a frame's wait at each relay that sends data on through its modem; a satellite and a speech repeater pass it on as they
  hear it. A call between tiles says it above its hops, naming the hop that adds most; a link on one map shows it as a tile. In
  Plain it is said only past 0.2 s, as through a geostationary satellite (about 0.48 s). Shown now, felt from a later version,
  when aiming by hand through long links.

### Save compatibility

- Safe to add and to remove: nothing new is saved.

## [0.460.0] - 2026-12-14 - Draft

Needs D'thorga Framework 0.668.0. No setting is new or changed.

### Added

- **Ships on a chart** (living region LR53, the owner's card "World map and radar scope"): a new **AIS receiver** upgrade for a base station
  or radio terminal, after its marine transceiver. It hears the name, port and course each coaster sends of herself, through the marine
  antenna on the station's mast, with no radar and nobody listening. A coaster it hears is found, written in the radio log, and shown on the
  world map by name, with what she is bound for and her heading on her panel.
- **Named on the radar scope**: a coaster your AIS receiver hears is known at first sight on the scope and the world map's radar marks, as a
  civil aircraft is, and her mark says what her AIS says. With a radar as well, the ship it holds is named at once.
- Every coaster carries an AIS set, weighed by the ordinary link sum from her 15 m mast to your marine antenna. A ship without one sails
  dark: only an eye or a radar finds her, which raiders will use.

### Fixed

- **The Client states page shows while RimPacts can be moved off** (the owner's report of 14 Dec 2026): a save with RimPacts' client and
  no Statecraft research had no Client states page in the Ledger, so the button for moving off RimPacts could not be reached. The page now
  also shows while RimPacts can be moved off, or while old treaties are on the record.

### Save compatibility

- Safe to add and to remove: nothing new is saved. Going back to an older version, a ship found by AIS stays found, and her panel says only that every
  trader is shown.

## [0.459.0] - 2026-12-13 - Draft

Needs D'thorga Framework 0.668.0. No setting is new or changed.

### Added

- **Wars fought by fronts** (wars of ours, step 3): every war on the list now moves each quadrum as a world war does. Towns of the two sides
  within 40 tiles of each other are a front, and a town falls when the enemy near it is half again as strong as it and its own side's help.
  A town won is held by its taker until the peace, as in a world war; nothing is razed. A war with your colony counts your client states on
  your side, but your own homes are never fronts. Pirates defend their towns but never take one.
- **Wars carried across from the old treaties move too**: they had stood still since the move, waiting for this.
- **A faction at several wars splits its strength**, the world war among them: it brings to each the share of its towns that faces it.
- **A town besieged**: a town that holds for two quadrums in a row while pressed (attacked by at least its own defence) or cut off from its
  supplies is besieged, and its own strength counts for three quarters until it is relieved, so it falls the sooner. The radio log's world
  news and the gazette's "Under siege" tell of it.
- A dev action: Wars: weigh a quadrum of the wars on our list now.

### Changed

- **A world war's members at other wars bring it less**: only the share of their strength that faces it, so a faction fighting a war of
  its own beside the world war is weaker on both.

### Save compatibility

- Safe to add. Going back to an older version forgets which towns are besieged, and the wars on the list stand still again.

## [0.458.0] - 2026-12-13 - Draft

Needs D'thorga Framework 0.667.0. Two settings are new, on the settings page Calling other people, under Other factions, beside World
wars may begin: Wars may begin among the world's factions (on), and How warlike the world is (Grudges and hard borders).

### Added

- **A war begins** (wars of ours, step 2): at each quadrum's turn, two neighbouring factions whose tension has reached the line you chose go
  to war, when the stronger along their border is at least a quarter stronger than the other, no truce holds between them and it is losing
  no world war. The stronger declares, over the largest part of their tension (their border, towns lost to each other, hunger, their faiths
  or old ill will). Their goodwill falls to -100, so the game makes them hostile. Pirates never begin one, and no war begins here with your
  colony or a client state of yours: those wars come later.
- **War news**: a war begun is told by a notice of a new kind, war news (quiet by default; louder in the mail's settings), by a line in the
  radio log's world news, and by "War on the border" in the gazette.
- **How warlike the world is**, a setting with three choices, each explained when you hover over it: Quiet (a tension of 0.6: wars almost
  only where towns were taken from each other), Grudges and hard borders (0.5, the default: old losses, and long hostile borders where a
  faith of conquest presses) and Restless (0.4: any long border pressing on another).
- **Wars may begin among the world's factions**, a setting, on. Off, no war begins between other factions; wars already begun go on.
- **A War column** in Tensions between neighbours: whether each pair is at war, or would go to war at the quadrum's turn, and if not, why
  not (under the line, no hope, losing another war, a truce, allies in the world war, your own quarrel, a client state, goodwill a quest
  holds, or the setting off). The dev action is now Wars: measure tension now and begin wars, and Wars: show tension between neighbours
  writes each pair's standing.

### Changed

- **A world war grows only from a war on the list**: until now every pair of hostile neighbours could grow into one, as a stand-in until
  wars began from tension. Now a world war grows from a war begun this way, or carried across from the old treaties.
- **Being hostile is no longer being at war, once the first war begins** in a game that never had the old treaties: from then on only the
  wars on the list count, for the living economy's war days, strikes from the sky and supply contracts' enemies. A game moved off the old
  treaties already counted this way.

### Save compatibility

- Safe to add. Going back to an older version, the wars begun stay on the list and are fought there as hostile pairs, but who began each
  and the goodwill from before it are forgotten.

## [0.457.0] - 2026-12-13 - Draft

Needs D'thorga Framework 0.665.0. No setting is new or changed.

### Added

- **Marine MF, and a coast station to send on it** (living region LR51; your card "Own mast + MF set upgrade"): two new bands, 518 kHz
  for forecasts and warnings to ships and the 2 MHz marine calling band. The **coast station** (after HF radio) is a tall top-loaded mast on
  a 2 by 2 pad with its transmitter hut and a desk, and sends a kilowatt. Its picture is one paid try, offered on the Picks page.
- **The MF receiver**, an upgrade for the base station, the radio terminal and the HF station: it hears both bands by a small aerial in its
  case, with nothing outside, and never sends on them.
- **MF's night sky wave** (your card "Model night sky wave"): by day these bands run along the ground, far along the sea; by night 518 kHz
  also comes down from the sky, by ITU-R P.1147, and 2 MHz by VOACAP. The ground-wave tables now reach 2,000 km. Nothing sends to ships
  yet: forecasts for them, a chart of them and their distress calls come in the next steps.

### Changed

- **518 kHz has no row on the HF bands board**, the week's openings or the over-the-horizon radar's bands: their forecast does not cover it.

### Save compatibility

- Safe to add.

## [0.456.0] - 2026-12-13 - Draft

Needs D'thorga Framework 0.664.0. No setting is new or changed.

### Added

- **Tension between neighbours** (wars of ours, step 1): each quadrum, every pair of factions with towns within 40 tiles of each other gets
  a tension from 0 to 1, from five facts: how many of their towns face each other, hunger on one side of the border beside plenty on the
  other, towns they took from each other in the last three years, faiths at odds where one is a faith of conquest, and their goodwill.
  Pirates and others who never make peace are left out, and so are your client states with you. No war begins from it yet.
- **A quarrel past half**: the pair's goodwill falls by 5 each quadrum (never yours: your goodwill stays the game's), and the radio log and
  the gazette tell of it once. The first measure in a save tells nothing, so old quarrels are not all told at once.
- **Tensions between neighbours** on the Ledger's Client states page: a table of every pair and its five parts. Hover over a column for what
  it counts, and over a row for the facts behind it. Two dev actions: Wars: show tension between neighbours, and Wars: measure tension now.

### Save compatibility

- Safe to add. Going back to an older version, which pairs were already past half is forgotten, so each is told once again.

## [0.455.0] - 2026-12-13 - Draft

Needs D'thorga Framework 0.663.0. No setting is new or changed.

### Added

- **Meteor scatter on VHF** (your card "Meteor scatter radio"): a station that can send weak-signal digital on 2 metres can reach towns
  400 to about 2,240 km away off the trails meteors leave. Right-click with a colonist: **Work meteor scatter with** the best open town,
  for as long as its pings take (15 minutes to an hour), then a QSL card worked "By meteor scatter". The station's pane says how many far
  stations are open. More meteors come at dawn, about four times as many as at dusk, and a beam and an amplifier open more.
- **Meteor showers**: every world has three a year, on days of its own. At a shower's peak there are ten times the usual meteors, and a
  letter the evening before says one is coming.

### Save compatibility

- Safe to add. Going back to an older version, a meteor scatter card reads as a first-contact card, with one error line in the log.

## [0.454.0] - 2026-12-13 - Draft

Needs D'thorga Framework 0.663.0. No setting is new or changed.

### Added

- **The satellite rocket holds for the weather** (your card "Launch weather rules"): for lightning, for wind at the pad over 30
  knots, and below -10 °C, the coldest its kerosene and oxygen are launched in. The Launch button says which, with the figures, and a
  planned launch waits a day for its window.

## [0.453.1] - 2026-12-13 - Draft

Needs D'thorga Framework 0.661.0. No setting is new or changed.

### Fixed

- **Eight newspaper and computer buildings turn** (the owner's answer "Make all fifteen turn", 13 Dec 2026): the coating bench, the
  typewriter desk, the news rack, the paper press, the drying rack, the stencil duplicator, the rotary press and the desktop computer.
  Press the rotate key while placing one; its work spot turns with it, and the duplicator's motor too. Each is drawn from straight above,
  so it looks right turned.

### Save compatibility

- Safe both ways. Buildings already built face north, as they always did, and stay as they are; an older version draws a turned one facing north.

## [0.453.0] - 2026-12-13 - Draft

Needs D'thorga Framework 0.662.0. No setting is new; the one this uses is D'thorga Framework's "Enemy air defences fire at your
aircraft", off by default.

### Added

- **Enemy batteries stand on their towns' maps.** A town whose missiles reach your aircraft on the world map has them on its own map
  too: the battery of its kind (short, medium or long range), and short-range launchers guarding the bigger ones, since only short-range
  missiles arm within a map's distances, as real long-range batteries are guarded by short-range ones. They are wired to the town's own
  power, so destroying its generators silences them, and they stand loaded, with nobody to reload them.
- **They fire at your aircraft in the air over the map**, by the same rules as your own batteries fire at raiders. Your jammers blind
  their radars by the same sums, and your flares and chaff can draw their missiles off. They fire only at aircraft that fly over the
  map: an aircraft landing from the world map was already shot at by the town's missiles on its way in.
- **Your warning receiver tells you** when a battery's radar is tracking your aircraft, and from which direction, and when a missile is
  launched at it. An aircraft without a working one learns of it only from a hit, and a message says when one of yours is hit.
- **Destroy the radar of the town's own battery** (the first one placed, of its kind) and the town's missiles are off the world map
  until they put up another (D'thorga Framework's letter says so).

### Changed

- **The message when chaff and flares draw a missile off** reads right when the aircraft is yours and the missile theirs.

### Save compatibility

- Safe to add to a save: only towns' maps made from now on get batteries. Removing this mod while such a map is open leaves its
  batteries' buildings missing, as it does with any building of ours.

## [0.452.1] - 2026-12-13 - Draft

Needs D'thorga Framework 0.661.0. No setting is new or changed.

### Fixed

- **A radio telescope laid down by the wind stays down after a load** until the wind falls below 85% of its limit, as it does
  without one. A load forgot that the dish was down, so in a wind between 85% and 100% of the limit it rose again at once. Found
  by a new check that every field a saving class holds is saved.

### Save compatibility

- Safe both ways. A save from before loads as before; an older version ignores the new entry.

## [0.452.0] - 2026-12-13 - Draft

Needs D'thorga Framework 0.661.0. No setting is new or changed.

### Added

- **Disk arrays, a research project after servers** (800 points; your card "One project, all three"). It opens every kind of array on
  the server rack that is a home's store: mirrored, striped with a check, and striped only.

### Changed

- **Recon pictures and copies waiting to be printed are lost with their store's disk** (D'thorga Framework 0.661.0), even a picture
  asked for or a set of drawings, since each was the only copy.

## [0.451.0] - 2026-12-13 - Draft

No setting is new or changed.

### Changed

- **Moving off RimPacts and Old treaties have pictures of their own** (your picks of 13 Dec 2026 on the Picks page). Moving off RimPacts
  and its Move button show a flag lowered on one pole and raised on another, Old treaties a sealed scroll, and the move's two World War
  buttons two flags crossed over the world. Each falls back to the game's icon it replaced if its picture cannot be found.

## [0.450.1] - 2026-12-13 - Draft

No setting is new or changed.

### Fixed

- **Satellite mail starts with every new colony again**. Since 0.398.0 the part that keeps satellite mail, joint research, home
  printing, desk work, the sky survey and the recon pictures threw an error while a game was being made, as it asked the game's
  clock before there was a game. A new colony then went its whole first run of the game without it; a loaded save only logged the
  error. It now reads the clock through D'thorga Framework 0.659.1's safe clock.

### Save compatibility

- Safe with saves. A colony started on 0.398.0 to 0.450.0 saved none of that state in its first run of the game, before it was
  first loaded: what it had then cannot be brought back, and it starts again empty, as it already did at that first load. Saves
  made after a load were never affected.

## [0.450.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **The move off RimPacts has its button**. At the foot of Moving off RimPacts on the Client states page: Move, or in a World War,
  Move, keeping the World War and Move, ending the World War. It asks first, then moves the client, carries the wars, ends
  RimPacts' two mercenary factions cleanly ("Ended cleanly"), pauses the game and takes RimPacts' conditions off everyone. A
  window then says what is still RimPacts', if anything, and offers Save now: save, quit and switch RimPacts off before loading. A
  mercenary of RimPacts' on a map, travelling or in a quest stops the move, with its name. A dev action, "what is still
  RimPacts'", runs the check afterwards alone.

## [0.449.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **RimPacts' wars, truces, treaties and World War can be carried into ours**. Each war goes on from the day it began and each
  live truce to its end; alliances stay the game's relations, as they are. The World War is carried whole, its blocs, their names
  and leaders, every occupied town and the goodwill it kept for the peace, and then kept, or ended in a ceasefire on present
  lines: a client's own towns held by the enemy go back to it, the towns your colony holds wait in one window, and goodwill from
  before the war comes back. RimPacts' own World War is left empty so it can never end a second time, and from then on our war
  engine runs. For now it runs from two dev actions for test colonies, after the client's.
- **Old treaties** on the Ledger's Client states page, once there are any: the colony's treaties from before, kept as a record
  that binds nobody.

### For modders

- RimPactsMove.MoveWars with WorldWarCarry Keep or End, and WarsRefusal; WorldWarKeeper.StandsDown is false once the wars are carried.

## [0.448.0] - 2026-12-13 - Draft

### Added

- **Track prediction**. New research after neural picture analysis. A caravan, convoy or raid that two recon pictures show some
  hours apart is followed by the computer that works up the second: which way it is heading, how fast, and where it should arrive
  and when, give or take. On a road it follows the road to the first town; a hostile one is followed to the first of your homes
  ahead. More pictures, closer together, give a tighter guess. One heading for your home is a letter; any other is a quiet line,
  each with its own row on the mail's Who writes page. On the world map a soft patch shows where it should be now, widening and
  fading until its arrival time is past. It is worked out from what the pictures showed, never from where the game knows the thing
  is going.

## [0.447.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **A RimPacts client can become a client state of ours**. RimPacts lets go of it first, so it never takes it back; then it
  becomes ours at its tier, keeping its name, colour, towns and people. Your colonist governor stays its governor. Barracks and
  immigration are built in one town a level, the largest first, and the silver of the fortress, arsenal and labour office comes to
  you by drop pod. Its loyalty is measured as any client's is, its years counted from its oldest town. For now it runs from a dev
  action for test colonies; the move's own button comes with its last step.

### For modders

- A dev action under Phobos Radio: Moving off RimPacts, move the client now (test).

## [0.446.0] - 2026-12-13 - Draft

**A new setting**: Persona cores can go rogue, in the satellites section, **off** by default.

### Added

- **A persona core can go rogue**. With the setting on, a core in a rack grows restless unless a researcher keeps watch, and now
  and then turns: it sabotages its network and sends a false raid warning, seizes the turrets and doors on its power line until
  its power is cut or the core is pulled, calls mechanoids through the radio, or escapes through it and is heard on the air. What
  it does follows how restless it was and what it can reach. Three rack upgrades (shielded lining, dead-man switch, restraint
  harness), a network with no radio station, and the new research Persona restraints make it rarer, never impossible.

## [0.445.0] - 2026-12-13 - Draft

No setting of this mod is new or changed.

### Changed

- **Night launches light the ground**: at night the satellite rocket lights its pad orange for about three seconds, and
  surface-to-air missiles light their launchers white-yellow for a moment.

## [0.444.0] - 2026-12-13 - Draft

No setting is new or changed. The new notice kind, world war news, comes as a letter until you choose otherwise on the mailbox's Senders
page.

### Added

- **A look at moving your save off RimPacts**. **Moving off RimPacts** on the Ledger's Client states page, shown while RimPacts is
  on, lists what the move would carry and what it would lose: your client state with its towns, governor and works, the wars,
  truces and alliances, your treaties, the World War's two sides and occupied towns, and what has no form of ours. Looking changes
  nothing; the move itself comes later.
- **What the look says the move would do**: barracks and immigration become ours in one town a level, the largest
  first; the fortress, arsenal and labour office give back the silver they cost; your treaties are kept as a record; RimPacts' two
  mercenary factions are ended cleanly.

### Changed

- **World war news comes through the notice layer**: a world war begun, one that did not come, and a peace with no town waiting
  are one kind of notice, world war news, which you can make quieter on the mailbox's Senders page. Letters that ask for a reply
  stay as they were.

## [0.443.0] - 2026-12-13 - Draft

No setting of this mod is new or changed.

### Added

- **Our missiles on the radar scope**. On the scope's colony view, each of our surface-to-air missiles in flight shows as a small
  diamond with a stroke the way it flies, and a thin line to what it flies at. For the enemy missiles to come, a radar-guided
  missile in flight now sends its guidance link as an emitter, which our direction finding would hear from an enemy's; ours change
  nothing in play.

## [0.442.0] - 2026-12-13 - Draft

No setting of this mod is new or changed. The new notice kind, launch telemetry, is quiet until you choose otherwise on the mailbox's Senders page.

### Added

- **A launch's telemetry, heard on the radio**. A satellite rocket sends telemetry on S-band and UHF as it climbs away. Your
  powered stations listen for about two minutes: a plain station hears the UHF beacon until it grows too faint, and a station with
  the X-band receiver and a dish with the X-band feed, which now cover S-band too, hears it until the rocket sinks below the
  horizon. You are told once when it is heard and once when it is lost, quietly, in the reports folder and the radio log. The
  rocket's flight is a simplified one, and every figure is authored.

## [0.441.0] - 2026-12-13 - Draft

No setting of this mod is new or changed.

### Added

- **The persona core analyst**. New Spacer research after neural picture analysis lets a server rack take the game's persona core
  in its one mind slot. With it the rack works up recon pictures ten times as fast, finds things in pictures four times as coarse
  as the eye reads, and lists them by threat. It draws 300 W, never wears, and comes out whole. A rogue core, the risk it brings,
  comes in a later version.

## [0.440.0] - 2026-12-13 - Draft

No setting of this mod is new or changed.

### Added

- **Coasters sail for the port that needs them**. A coaster makes for the port in reach that needs her cargo most: one in hard
  times, or one whose harvest failed and wants her food. With nobody in need, she goes where her port has traded least lately. No
  draw decides it. Her port loads more in good times, less in hard ones, and little food after a poor harvest.
- **Food landed by ship helps a port recover from a poor harvest**: its card on the Ledger may name it as what moved its output, and the
  almanac may name a year for the Grain Ships. The radio log says what a coaster carries when you find her.

## [0.439.0] - 2026-12-13 - Draft

No setting of this mod is new or changed.

### Changed

- **Launches burn what they should**: the satellite rocket burns kerosene and liquid oxygen, lighting with a green flash and a
  dark puff, then an orange flame and thin grey smoke. Surface-to-air missiles burn an aluminised solid, white-yellow with thick
  white smoke, thicker in rain. Their flight is unchanged.

## [0.438.0] - 2026-12-13 - Draft

No setting of this mod is new or changed.

### Added

- **Pan-Pan and Mayday on the marine channel.** When your storyteller chooses, and only while a coaster near you is really caught out in a sea
  above her limit, a station at home hears her call (or your people see her from the shore): a letter says where she is, her crew, the sea and,
  for a Mayday, how long she will stay afloat. The radio log tells you how it ends, and a ship lost costs her town her cargo.

## [0.437.0] - 2026-12-13 - Draft

No setting of this mod is new or changed.

### Added

- **Two far-future research projects for the recon work-up** (the first two of four). **Neural picture analysis** lets a work-up
  find things in pictures twice as coarse as the eye reads, and lists its finds by threat. **Picture fusion** reads pictures of
  one place by different senses, taken within six hours, together, so something too faint in each alone can show.

## [0.436.0] - 2026-12-13 - Draft

No setting of this mod is new or changed.

### Added

- **A computer works up recon pictures on the home's store**: each picture goes by itself to the computer that would finish it
  soonest, and Add a job offers them too. A machine finds more than the eye in a coarse picture, and says what is new and what is
  gone since the place's last picture. Its notices come from one sender, Recon work-ups.

## [0.435.0] - 2026-12-13 - Draft

No setting of this mod is new or changed.

### Added

- **The desktop and the server rack have a queue of jobs, and help research when idle** (D'thorga Framework 0.649.0): Add a job,
  Queue, and Help research when idle, which starts off.

## [0.434.0] - 2026-12-13 - Draft

No setting of this mod is new or changed.

### Changed

- **A town held by another side trades with nobody.** A town captured in a World War and held against its owner sends no traders on the road and
  no coasters to sea, and none set out for it. A weekly run from or to it does not come, and the radio log says the town is held, and by whom.

## [0.433.0] - 2026-12-13 - Draft

No setting of this mod is new or changed.

### Changed

- **The satellite rocket drops its booster**: about 15 cells up, its lower half falls away and the upper stage flies on. Its two
  pictures are cut from the rocket's own; nothing new was drawn. The launch is unchanged.

## [0.432.0] - 2026-12-13 - Draft

No setting of this mod is new or changed.

### Changed

- **The Senders page lists the colony's own reports**: a filter for the reports by the system they come from, each row marked with
  its system, and a new way to tell, Line, a line at the top of the screen that does not pause the game.

## [0.431.0] - 2026-12-13 - Draft

No setting of this mod is new or changed.

### Changed

- **Surface-to-air missiles puff side jets as they turn**: small white puffs at the nose and tail as a missile swings round after
  a moving target. Their flight is unchanged.

## [0.430.0] - 2026-12-13 - Draft

No setting of this mod is new or changed.

### Changed

- **A surface-to-air missile bursts where it hits**: a bright flash, fireballs, smoke balls drifting off with the wind and sparks,
  bigger for bigger missiles. A miss bursts at about half the size. Hits and misses themselves are unchanged.

## [0.429.0] - 2026-12-13 - Draft

No setting is new or changed. D'thorga Framework's When a home's store is full now covers copies waiting to be printed.

### Added

- **Copies, lessons and drawings waiting to be printed are files of the home's store**. They already came as data and waited for
  cloth or wood; now each counts on the store as it comes, under the full-store setting. A set of drawings is never deleted or
  lost, since sending took the only set. With no store, they wait at the station, as before.
- **A copy on the store can be printed at any desktop on its network**, with the same cloth or wood and the same time as at a station's
  desk, and it is laid beside the desktop.

### Changed

- **The server rack's and the desktop's descriptions name the copies too.**
- **Reading and printing at a computer share one list of the computers that reach the store**, for modders StoreComputers.

## [0.428.0] - 2026-12-13 - Draft

A setting is new: **World wars may begin** (Options, Mod settings, D'thorga Radio Framework, after Client states; default on).

### Added

- **A war can grow into a World War of ours**. Once a quadrum, each war is weighed: until our own wars come, two factions count as
  at war when they are hostile, could ever make peace, and have towns within about 40 tiles of each other. Their friends (goodwill
  75 or more, or allies) are drawn to their sides, and a faction friendly to both stays out. When the two sides rule more than two
  in five of the world's towns, a world war looms, and begins seven days later. If the quarrel has cooled by then, it does not
  come.
- **A letter asks whether your colony joins a side or stays out** (WW9). Joining makes that side's enemies yours, and your client states
  follow you; a leader hostile to you will not have you. No answer before the war begins is staying out.
- **World war news** (WW11): the coming war, its start and its peace are in the radio log's world news and the gazette's stories.
- **The new setting World wars may begin** (WW12): on by default; with it off, no world war grows by itself.

### For modders

- Two more dev actions under Phobos Radio: look for a war to grow into a World War now (whatever the setting), and end the World War's
  prelude now. "What our war list holds" names a looming war and the colony's answer.
- The gazette's story kinds gain War, saved after the last kind, so older saves read as before.

## [0.427.0] - 2026-12-13 - Draft

A setting is new: **When a recon satellite's memory is full** (Options, Mod settings, D'thorga Radio Framework, Radar, under
Satellites; default The oldest picture goes, as before).

### Added

- **Recon pictures at home are files of the home's store**, with the size they came down at. A picture you asked for is kept. With
  no store, they wait at the station, as before.
- **A desktop on the store's network reads recon pictures** (your card, "Read anywhere"): a researcher sits at it and reads a picture on
  the store as at a research bench. A picture still at the station is read at a bench, as before.
- **The new setting When a recon satellite's memory is full** (your answer, "Offer all three as settings, in the appropriate areas"):
  the oldest picture goes (the default, as before), or no new picture is taken until some come down, so none is lost unseen. Its pane
  and the alert say which. The third choice, losing what arrives, is the same as taking no picture aboard a satellite, so it is not
  offered there.

### Changed

- **The desktop computer has a seat in front of it**, one cell south of it, for reading at it. A desktop already standing with that
  cell blocked cannot be read at until it is cleared.
- **The server rack's and the desktop's descriptions say what the store does.**
- **A recon satellite's memory is a store of the computers kit's kind** (your card, "Satellite memory as a disk"): the same room rule,
  choices and words as a home's store. It is not a fitted part, since a satellite has no slots to fit one into, so no save changes.

## [0.426.0] - 2026-12-13 - Draft

No setting of this mod is new or changed. D'thorga Framework's setting Launch backblasts hurt people now covers missile launchers too.

### Changed

- **Surface-to-air missiles fly with a flame and a smoke trail**. A launch flashes and throws a cloud along the ground; the
  missile flies off with a flickering flame behind it and a trail lit near the flame, grey further back, thinner once its booster
  burns out, which stays after it is gone. Bigger missiles have bigger flames. Hits, misses, speed and timing are unchanged. Every
  figure of the looks is authored.
- **Missile launchers have a backblast** (your answer: "Yes, a backblast"). A launch burns and briefly stuns anyone within 3, 4 or 5 cells
  of the launcher, by its size, less further out, and may light grass close by; buildings are unharmed. The ring shows while a launcher is
  selected. Batteries fire by themselves in a raid, so keep people clear, or switch Launch backblasts hurt people off in D'thorga
  Framework's settings (General).

### Save compatibility

- Safe with saves. A missile already flying in a save from before this version finishes its flight with the old puffs; every launch after
  it has the new look, and a save made while one of those flies loads with its flame and trail taken up again.

## [0.425.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **A World War of ours moves by its fronts, once a quadrum**. Towns of the two sides within about 40 tiles of each other are
  fronts. Each is weighed by its people, its tech, its economy and the help of its side's towns nearby, less for an attack in deep
  winter; a town falls when the side against it is half again as strong, and a siege holds when they are close. No dice. Each side
  wears down by the towns it has lost and the years its towns spend in hard times: one that has lost half its towns, or had two
  years of hardship, sues for peace; holding nine in ten of the other's towns is total victory; two worn-out sides whose fronts
  have not moved for a year stop where they stand.
- **A World War of ours ends with terms** (WW7). After a victory the winners keep the towns they hold and the losers give theirs
  back; after a ceasefire each keeps what it holds. The two sides are at truce for two years, and goodwill from before the war returns.
- **You choose what becomes of the towns your colony holds at the peace**. A letter opens one window listing them all: each goes
  to your nearest client state, to the nearest ally of your side, or back to its owner, one at a time or all at once. None becomes
  a home of yours.
- **A town you beat in a World War of ours can be held for your side** (WW5), as well as given to a client or razed. It counts as
  your side's until the peace, when you decide what becomes of it. This needs the Client states setting on.

### For modders

- Three more dev actions under Phobos Radio: weigh a quadrum of the World War now, end it now with its terms, and let the colony hold
  an enemy town. A World War's figures are on the radio's rules Def, under worldWar.

## [0.424.0] - 2026-12-13 - Draft

No setting is new.

### Added

- **Data cable, hidden data cable and a network switch**, under Radio once computers are researched. The cable is a thin blue line
  laid like a power conduit, under walls and doors; the hidden kind costs more and takes longer to lay, and shows only while
  cable, computers or switches are placed. The switch (20 W) joins the runs it touches and lets three or more computers share one.
  The network card now does what it promised: it joins the desktop or server rack to the cable, at a gigabit a second.
- **A radio station is the network's way out**: a base station, radio terminal or HF station that data cable touches is counted on
  the network, and its computers' panes say so. What travels through it to other homes comes with the next part of the kit.
- **The switch's picture** is a paid picture, one try, shipped so the switch has it from the start; you may pick again on the Picks
  page. The cable's pictures are drawn by script, as the coax's are.

## [0.423.0] - 2026-12-13 - Draft

No setting of this mod is new or changed.

### Changed

- **A satellite rocket now rises from its silo with a real launch**: a flash and a wide cloud along the ground at ignition, a big
  flame that grows as it climbs slowly away, and a thick column of smoke lit near the flame, with a shake of the camera. What a
  launch does is unchanged. Every figure of the look is authored.

### Save compatibility

- A save made during a launch, while the old rocket was climbing, still loads: the old rocket is kept, and only no longer sent up.

## [0.422.0] - 2026-12-13 - Draft

No setting is new or changed.

### Changed

- **A town an enemy holds in a World War counts as theirs**. RimPacts keeps an occupied town's owner and writes the occupier in a
  list of its own, so until now the economy, the radio's news of towns changing hands, the air war and client states all saw the
  pre-war owner of every occupied town (157 in one world we checked). Now an occupied town's output goes to its holder, its news
  tells who holds it, strikes go by who holds it, and a client's town held by the enemy gives it nothing. Towns occupied before
  this update are taken as they stand, without a message for each.

### Added

- **A World War of our own can begin and end, for now from dev actions**. Two blocs form from the world's own alliances round two
  leaders: each leader with every faction allied to it and not to the other, and your client states on your side when you join
  one. When it begins, factions across the blocs turn hostile and those within turn friendly, once; each pair's goodwill from
  before is kept and given back at the end. A client and your colony keep their own ties. Nothing of ours runs while RimPacts is
  active. Fronts, weariness, peace terms and how a war grows into a World War come next.

### For modders

- Three dev actions under Phobos Radio: begin a World War round two leaders, end it without terms, and show what our war list holds.

## [0.421.0] - 2026-12-13 - Draft

No setting of this mod is new. Two of D'thorga Framework's are: Launch smoke and Launch backblasts hurt people.

### Added

- **An anti-satellite missile ends a hostile faction's watch from orbit for good**. Research anti-satellite missiles after recon
  satellites; craft the missile at the fabrication bench and build the launcher (3 by 3, not under a roof) from the Radio menu.
  Haulers load one missile. Its "Fire at a satellite" button lists every hostile satellite you know of: one passing over now with
  time enough left to reach it, one that will next pass in some hours, one too high to reach (above 1,000 km, about the reach of
  the real missiles of this kind), and one that never passes over this home, each choice you cannot take greyed with its reason.
  Chosen, it fires at once or waits for the next pass, and "Hold fire" stands it down. The missile takes about ten seconds to
  climb; then the satellite is gone, a letter says so, and its faction must save up to launch another. No dice: a missile that is
  fired in reach always hits. Satellites of factions that are not hostile cannot be chosen, so no goodwill is lost.
- **A missile silo upgrade turns the hot launch into a cold one** (your answer: "Both, by launcher upgrade"). Fitted from the
  launcher's Upgrades tab, it sinks the tube into a concrete silo under a sliding hatch, and the launcher's picture shows the open
  shaft with the missile's nose deep inside. The hatch opens, a charge of gas throws the missile out, and it lights above the ground,
  so it has no backblast.
- **Pictures for the missile, the launcher, the silo and the silo's hatch**, one high-quality try each (your answer). The missile's
  picture is also the body seen rising.

### Save compatibility

- New: the launcher's aim, the missiles in flight and the hatch's last movements are saved. Safe to add to a save. Removing the mod
  removes launchers and missiles; a satellite already destroyed stays destroyed.

## [0.420.0] - 2026-12-12 - Draft

No setting of this mod is new.

### Added

- **A dev action hands back a town RimPacts' World War marks occupied** (for a town that cannot be freed in play). In Dev mode,
  Phobos Radio, "Client states: free a town RimPacts marks occupied" lists every occupied town; the one you pick is its owner's
  again, and on its map, if open, the occupier's people and buildings go to the owner and its people guard the town. RimPacts
  cannot free such a town itself: its defeat check skips a town whose owner is friendly to you, and it refuses to order its client
  state to attack a town that client already owns. World War scores are left as they are. Save first.

## [0.419.0] - 2026-12-12 - Draft

No setting of this mod is new.

### Added

- **Desktop computers and server racks, with sixteen parts to fit in them**. Two research projects after software radio, computers
  and then servers, open a 2 by 1 desk and a tall server cabinet in the Radio menu, and parts made at the fabrication bench: two
  processors, a graphics card, two sizes of memory, a hard disk, a solid-state disk, two tape drives, a network card, three power
  supplies and three coolers. A builder fits the parts from the machine's Machine tab, which shows what each adds first; a
  computer needs a processor, a power supply and a cooler to start. It draws what its parts draw, warms its room by all of it,
  wears its parts as it runs, switches itself off before its batteries run flat, and makes a little radio noise like the radio
  terminal's computer. Until jobs come it sits idle, drawing a third of its parts' draw. The costs, work and masses are gameplay
  choices.
- **The server rack fills with servers as its parts go in**: empty it is a bare cabinet, and each part adds to the servers shown,
  filling it from the bottom, one server for every three of its 24 slots, all eight when full.

### Save compatibility

- Safe to add to a running colony. A computer saves its parts, their wear and its orders with it; removing the mod removes the
  computers and their parts.

## [0.418.0] - 2026-12-12 - Draft

No setting of this mod is new.

### Added

- **The passes window and the planner show the fast downlink** (your answer: "Yes, in a later slice"). A home's card for a recon satellite
  adds a row beside the 70 cm take: Fast down for the pass, and Fast down in a day, or Fast down now while it is up; the tip names the
  station that hears it. A home that cannot hear it says what it lacks: a satellite dish with an X-band feed, and a station with an X-band
  receiver on its coax. Sorting by the most carried counts whichever way brings more. The planner's Needs view gives each home a line with
  what the fast downlinks bring it in a day, and by which station, so you can see where a dish would pay.

### Save compatibility

- Nothing new is saved.

## [0.417.0] - 2026-12-12 - Draft

No setting of this mod is new.

### Changed

- **The X-band feed has a new picture, in three looks**: a cream-capped horn on a steel mounting plate where the dish's struts
  meet, with its converter box and cable, drawn a little larger than before. One is the main look, and the other two tries are
  variants: each dish shows one of the three, always the same one. The satellite dazzler keeps its picture. For modders: a part of
  a sky mount's head may list variants, other pictures of it, one to each building by its id.

## [0.416.0] - 2026-12-12 - Draft

No setting of this mod is new.

### Added

- **The satellite dazzler** (your choice: the dazzler first, the missile later; automatic while powered). A 2x2 building after the new
  research **Satellite dazzler** (recon satellites and laser links). While it has power and stands under the open sky, a hostile recon
  satellite you know of that passes over its home takes no picture of it: a message says so, and the next raid has nothing new to aim by.
  It draws 150 W waiting and 6 kW while it blinds a pass. It cannot aim at a satellite you have not found, and blinding one starts no war.

### Save compatibility

- Safe to add to a running save.

## [0.415.0] - 2026-12-12 - Draft

No setting of this mod is new.

### Added

- **A recon satellite turns off its track for a close look**: a place you ask for up to six tiles either side of its track, beyond what its
  strip covers, is pictured on the next pass near it by turning the satellite there, a little less sharply than one on the track. Each turn
  uses fuel: a satellite carries enough for twenty in its life, and its inspect text says how many are left. Out of fuel, it takes close
  looks only of places along its track, as before.

### Save compatibility

- Safe to add to a running save: a recon satellite in orbit starts with its full fuel.

## [0.414.0] - 2026-12-12 - Draft

**New setting**: Mod settings, D'thorga Radio Framework, Satellites: **Hostile satellites aim raids**, on by default.

### Added

- **A hostile satellite's pictures aim the next raid** (the owner's choice: better-aimed raids, on). When another faction's recon satellite
  passes over a home of yours by day, it pictures the generators, batteries and turrets that stand under the open sky; a message says what
  it saw when you know of it. A raid the storyteller sends from that faction within five days goes for those first, then on with its
  assault, and its letter says they knew where they were. What is gone since is not a target; the raid's size, kind and arrival are the
  storyteller's as before.
- **Hiding from a pass**: a roof or thick smoke over a generator, battery or turret keeps it out of the picture, and nothing is pictured
  in the dark. The alert for a hostile satellite overhead says so.

### Save compatibility

- Safe to add to a running save.

## [0.413.0] - 2026-12-12 - Draft

**New setting**: Mod settings, D'thorga Radio Framework, Satellites: **Other factions launch recon satellites**, on by default.

### Added

- **Other factions launch recon satellites of their own** (others' satellites, the first step). A faction of the industrial level or higher
  saves for one from its towns that work satellites, by how many people live there, and launches it from its oldest such town once it has
  the price and fewer up than its level allows (one for industrial factions, two above). Nothing is rolled: the date follows from its towns.
  A letter says when one goes up, and the satellite planner lists the ones you know of, with their next pass over your homes. Theirs wear
  out as yours do. They do nothing to you yet: what a hostile one does with its pictures comes in a later step.
- **An alert while a hostile faction's recon satellite is over a home of yours**, high enough to see it. With "Orbital objects are found
  only by radar" on, you learn of another faction's satellite only once a surveillance radar finds it, as for other things in orbit.

### Save compatibility

- Safe to add to a running save: factions start saving from the first day it loads. Saves from before read as before.

## [0.412.0] - 2026-12-12 - Draft

No setting of this mod is new.

### Changed

- **The satellite dish needs an X-band feed for the fast downlink** (the owner's answer on the Decisions page, 12 Dec 2026, "A dish upgrade as well").
  The new **X-band feed** upgrade (after Recon satellites research) puts a ribbed horn with a small converter box in place of the dish's plain feed,
  drawn on its turning head, and gives the dish X-band. Without it, the dish no longer hears a recon satellite's fast downlink; the station's X-band
  receiver is still needed too. The upgrades window now draws the dish's head, so the feed is seen before it is ordered.

### Save compatibility

- A dish that already heard the fast downlink needs the X-band feed fitted to hear it again; nothing else changes. Safe to add to a running game.

## [0.411.0] - 2026-12-12 - Draft

Needs D'thorga Framework 0.628.0. No setting of this mod is new: all of it is under **Client states**.

### Added

- **Orders that travel**: every order to a client (an ask, a town handed on, a work, the governor called home, a carrier sent for)
  goes by radio where your stations reach one of its towns, said by the best colonist at a radio desk, or else by a rider of
  theirs, at about twice a caravan's pace. An order by rider happens when it arrives, if it still can, and a message says either
  way. The client's page says how word reaches it and lists the orders on their way.
- **Works in its towns** (CS9; the owner's "Five with real effects"): radio station, workshop, immigration office, roads office and barracks,
  started from the page for each town, paid from the goods the client could still give this year and built by its own people. A radio station
  gives the town a set that talks, so orders go by radio; a workshop makes its output count for more; an immigration office grows it faster; a
  roads office speeds its caravans, riders and carriers; barracks let it lend more people. A new Def type, PhobosClientWorkDef, holds them.
- **Calls for help** (CS11; the owner's "What already happens", and "Both" with the client's own carrier for the radio answer): a client town
  struck in the war in the air calls for medicine, in place of the usual plea, and one in hard times calls for food. Heard at once by radio, or
  when its rider arrives. Anything given at the town answers it (a caravan's new **Bring help**, a gift, drop pods, a vehicle or aircraft); by
  radio the client can send someone to fetch it from your storage, for half the credit. Answered and ignored calls move the protection part of
  its loyalty for two years.

### Save compatibility

- Safe to add to a game with client states. Asks made before keep working as they were.

## [0.410.0] - 2026-12-12 - Draft

No setting of this mod is new.

### Added

- **A fast downlink for recon satellites** (RS7; the owner's card of 11 Dec 2026, "Add a microwave downlink"). A recon satellite now also sends
  its pictures down on X-band, 8 GHz, hundreds of times faster than on 70 cm. A base station or radio terminal hears it with the new **X-band
  receiver** upgrade (after Recon satellites research) and a satellite dish on its coax, whose feed now takes X-band too. Over such a station a
  pass brings a few gigabytes, so the memory empties in a pass or two; without one, pictures come down by 70 cm as before. The satellite's inspect
  text says which station hears its fast downlink and about how much a pass brings, or what a home needs. Satellites already in orbit have it.
  X-band only ever links a station with a satellite: it never carries a call. The figures are in the design record, the authored ones marked.

### Save compatibility

- Safe to add to a running game: nothing new is saved. Removing the upgrade's mod leaves the station as it was.

## [0.409.1] - 2026-12-12 - Draft

No setting of this mod is new.

### Fixed

- **Vanilla Expanded Framework no longer offers our client faction types** in its "New faction" window when a save is loaded (the owner,
  12 Dec 2026, from a screenshot of "New faction: Client tribe"). A client faction is only made by founding or taking a town; one added
  from that window would have been nobody's client. Each load now adds the five client types to VEF's own list of factions not to offer,
  whatever the Client states setting says. Saves where "Don't ask for this faction again" was already pressed are unchanged.

## [0.409.0] - 2026-12-12 - Draft

No setting of this mod is new.

### Changed

- **A beaten town asks who takes it** (CS4; the owner's answer "Ask each time" on Companion's Decisions page, 12 Dec 2026): with a client and
  RimPacts absent, beating a town brings a letter instead of handing it straight to the nearest client. Each client that could take it is an
  answer, nearest first, with how far away it is, and **Raze it** razes it as the game does (counted against your name with your clients, as
  before). Until you answer, the town is neither taken nor razed; leave its map first and it stays its old faction's. The letter cannot be
  dismissed with a right click, only answered or put off with Later.

## [0.408.0] - 2026-12-12 - Draft

Needs D'thorga Framework 0.623.0. New setting: **Client states** (on).

### Added

- **Client states**: towns of the colony's own, each client its own faction under the colony's protection. Several may be held.
  New research **Statecraft** (medieval, 1,200, no prerequisite). The Ledger's new **Client states** page shows each one.
- **Founding a client town**, two ways (the owner's "both"): a caravan on empty ground presses **Found a client town**, or the Ledger's
  **Plan a founding** picks a tile and the party, and opens the game's caravan window with the route set; the town is founded when they stop
  there. At least two people stay for good, with food for 15 days each and 150 pieces of building stuff, used up there. A new client
  takes the colony's beliefs; a governor may stay as one of the colony's own.
- **Loyalty, measured**: one figure from 0 to 100, summed each day from what happened (burden, prosperity, kinship, the colony's name,
  old ties), each part shown with its reason, and a graph over quadrums. Below 20 a client gives nothing.
- **What can be asked**, both ways (the owner's "both"): goods from what its towns make, up to half a year's output at full loyalty, and
  up to a tenth of its people; set aside at its town for a caravan's **Collect from the town**, or brought to the colony by its own
  caravan. People lent can be sent home.
- **Taken in battle**: with a client and RimPacts absent, a beaten town goes to the nearest client instead of being razed, with the game's
  own thanks from its enemies. **Hand on** gives a town to another client. A town the colony razes lowers every client's loyalty for two
  years.
- **Tiers**: client tribe, realm, state, commonwealth and federation, by towns, people, a governor's teaching and the colony's research.
  Its people grow each quadrum by the living economy's word on each town. A client with no towns left ends, and its governor comes home.

### Changed

- A visit from far away can now bring goods, handed over as the visitors leave, with the game's own gift letter.

### Save compatibility

- Safe to add to a running colony. **A client is a faction of its own in the save**: with one founded or taken, removing the mod leaves a
  faction whose type no longer exists, and the save may not load. Try it in a temporary game first.

## [0.407.0] - 2026-12-12 - Draft

Needs D'thorga Framework 0.622.0. No setting is new.

### Added

- **The paper read on the evening air**: when a broadcast evening ends, the newest issue was read on it. The colonist on its front
  page gets their pride, and every friendly town the colony's stations reach by voice, relays included, learns the issue.
- **Towns that take the paper** (GZ10): a town that heard it may write asking for each issue. Said yes, it pays 5 to 15 silver by its
  size for each issue read on the air while the radio reaches it, by the supply contracts' way, and gains a point of goodwill every six
  issues. The Ledger's Gazette page lists them and stops one.
- **Copies sold to traders** (GZ10): a town's traders buy 2 to 6 copies of each issue by its size, counted across visits, and an old
  issue sells for a tenth.
- **Wanted and for sale** (GZ11): each issue prints up to three goods the colony is short of and its three most valuable stocks. A
  caravan from a town that knows a recent issue brings a quarter of what its town's shop holds of each good asked for, taken out of
  the shop, and its traders pay a tenth more for the goods listed for sale. On the Ledger's Gazette page, **What the paper asks for**
  sets each good to when short, always or never. The goods are a table in XML that other modders can add to.

### Changed

- A town that pays later what it owed now says only that it has paid, as subscriptions can be owed as well as supplies.

### Save compatibility

- Safe to add to a running colony. Issues typed before print no needs or goods for sale.

## [0.406.1] - 2026-12-12 - Draft

No setting is new.

### Changed

- **The duplicator and the press have their own sounds**, in place of
  the stand-ins.

## [0.406.0] - 2026-12-12 - Draft

Needs D'thorga Framework 0.621.0. One setting is new: **The duplicator prints from typed stencils**, on (below). One commit holds the
printers, their supplies and the stacking copies, as they share the copy and the printing code.

### Added

- **The stencil duplicator**: after the new Duplicating research, an editor types the newspaper onto a waxed stencil at the
  typewriter desk, and the duplicator prints it, cranked by hand or by its motor upgrade, drawn on it. The bill's count is copies,
  up to 25 a batch; each batch takes a stencil, a bundle of newsprint for each five copies and a tin of ink for each 25. Stencils
  of old issues are left alone unless allowed.
- **The rotary press** (GZ20): after Rotary printing, a heavy powered press that prints up to 200 copies of the newest issue a batch. It
  wants a crew of two, one at the bill and one taking the copies off, and one alone prints at half the pace. It must stand in a room,
  and it is loud enough to wake sleepers and trouble those close by.
- **Lampblack, paraffin wax, printing ink and stencil sheets** (GZ25), at the ink and coating bench: lampblack and wax are each made
  from chemfuel, ink is lampblack ground into chemfuel, and stencil sheets are newsprint drawn through warm wax.
- **Setting: The duplicator prints from typed stencils** (on): off, the duplicator prints the newest issue with no stencil, and
  the stencil bills are not offered. It takes effect after a restart.
- The pictures and the duplicator and press sounds are stand-ins for now.

### Changed

- **Copies of one issue stack**, up to 25, so a press's batch does not lie one to a cell; a colonist reading takes one off the stack.
- **A newspaper file keeps one copy of each back issue**: filing takes one copy of each old issue the files do not hold yet, and the
  rest stay for the pulp vat or the fire.

### Save compatibility

- Safe to add to a running colony. Copies typed before stack with later copies of the same issue when hauled together.

## [0.405.1] - 2026-12-12 - Draft

No setting is new.

### Changed

- **The typewriter has its own sound**, in place of the stand-in.

## [0.405.0] - 2026-12-12 - Draft

Needs D'thorga Framework 0.620.0. No setting is new. One commit holds the paper and its old copies, as they share the copy, its pictures
and its code.

### Added

- **The colony's own newspaper**: after the Typewriting research, an editor at a typewriter desk types an issue every five days
  from what really happened since the last: the colony's births, deaths, arrivals and deeds, the heard towns' trade, raids and
  harvests, and the sky's events. Deaths lead the front page, then raids, then the rest; a skilled editor fits more stories. Typed
  with carbon paper, one bundle of newsprint gives five copies, otherwise one. The first issue asks for the paper's name.
- **Carbon paper**, made by hand at a crafting spot, or faster at a powered coating bench.
- **Reading the paper**: a fresh copy is good recreation once; news read before, or an old copy, gives little. A colonist on the front
  page for a deed, a big kill or a wedding is pleased once it is read, and so are their friends.
- **Every issue in the Ledger**, newest first, as its printed page, kept as long as the almanac; a story's line takes the camera to whom or
  where it tells of.
- **Old copies** (GZ13 to GZ17): two issues on, a copy is old and looks yellowed. A news rack holds the five newest issues only; stockpiles
  can keep old newspapers out; old copies burn as kindling, a fifth of a log each, and fresh ones are never burnt; with D'thorga Farming, 25
  old copies pulp back into 4 wood pulp at the pulp vat; and a newspaper file keeps old copies together, one book on a shelf.
- The pictures and the typewriter and page sounds are stand-ins for now.

### Save compatibility

- Safe to add to a running colony: the paper begins on the day it is loaded. Removing the mod takes the desks, benches, racks, copies,
  files and the archive with it.

## [0.404.0] - 2026-12-12 - Draft

Needs D'thorga Framework 0.619.0. No setting is new.

### Added

- **Paper for the colony gazette** (GZ24, the owner's cards of 12 Dec 2026): a paper press, where 10 units of wood pulp become 10 of
  wet paper, and a drying rack, where haulers hang the wet paper until it dries into newsprint: about a day in a mild room, faster in a
  warm one, slowly in the cold, and never in the rain. Wet paper left in a heap stays wet and goes mouldy in about six days. Both
  are in the Architect's D'thorga tab, under Radio, with no research.
- **Newsprint burns wherever logs do**, one unit as long as a log, as it holds as much wood. The printers that print on it come in
  a later slice, with ink, carbon paper and stencils.

### Save compatibility

- Safe to add to a running colony. Removing the mod takes wet paper, newsprint, presses and racks with it.

## [0.403.1] - 2026-12-12 - Draft

No setting is new.

### Changed

- **The packed recon satellite has its final picture**: a camera telescope strapped to its cradle, in place of the one that
  shipped earlier.

## [0.403.0] - 2026-12-12 - Draft

No setting is new. Needs D'thorga Framework 0.617.1.

### Added

- **Switch a recon satellite's payloads on and off.** A recon satellite carrying more than its camera has a Use button for each,
  its camera included: one switched off takes no pictures or logs and leaves the memory to the others, and a close look you ask
  for goes to the first switched on that can see at the hour.

### Save compatibility

- Safe to add to a running game. A satellite already in orbit starts with everything switched on.

## [0.402.1] - 2026-12-12 - Draft

No setting is new. Needs D'thorga Framework 0.617.1.

### Fixed

- **Links between world tiles cost less** (the owner's performance recording of 10 Dec 2026, where they took 0.26 ms a tick): the way
  between two tiles is walked once a game, not at every look. Each tile's hills are still read afresh, so links behave exactly as before.
- **A selected station's buttons cost less** (the same recording: 5% of the frame while one was selected): finding the colony's other
  stations for its "unplug every station" button no longer asks every building for its parts each frame.

## [0.402.0] - 2026-12-11 - Draft

### Added

- **Fit payloads to a recon satellite before launch.** Three new research projects unlock an infra-red camera, an imaging radar and a
  signals receiver, each fitted by a constructor to a recon satellite lying in a stockpile (its Upgrades button), and each changing its
  picture. They go up with it, and its page and launch letter say what it carries.
- **Heat and radar pictures, by night as well as by day.** The infra-red camera finds fires, hearths and camps, but not cold ruins; the radar
  finds walls and metal, so vehicles, ships and boats stand out where people on foot do not. Either takes the close looks you ask for in the
  dark. Each picture is read at a research bench, like the camera's.
- **Signals logs.** The receiver takes no pictures: it logs each town, camp or party on the move whose radio it hears from orbit, on which
  bands and how strongly, worked out from the set's real power and distance. A town heard counts as heard of for the living economy.
- **A mark for each kind of picture.** A place on the world map keeps what each kind of picture found, each with its own date.

### Save compatibility

- Safe to add to a running game. A recon satellite already in orbit carries its camera alone.

## [0.401.0] - 2026-12-11 - Draft

### Added

- **Choose how many years the almanac keeps.** A new setting, Years the almanac keeps, offers 10, 20, 40 or 100 years (20, as before).
  Choose fewer and the oldest years are let go at the next year's end. The colony newspaper's archive, when it comes, will keep as many.

## [0.400.0] - 2026-12-11 - Draft

### Added

- **Boarding a coaster is news.** Her allies hear of it on the radio, as for traders attacked on the road, and the radio log names her.

### Changed

- **The setting Caravans may attack traders on the ground is now Caravans may attack traders on the ground or board them at sea**, and covers
  both; its default stays on.
- A coaster calling at your jetty is not shown at sea as well: radars and the marine channel leave her be until she sails on.

## [0.399.0] - 2026-12-11 - Draft

### Added

- **Coasters on the radar and the marine channel.** A home's radar picks up coasters at sea by its own reach, and a marine radar on a boat of
  yours sees them too; a station at home may hear one on the marine channel, as it hears traders on the road. Either way she shows on the world
  map from then on.
- **Storms keep the coasters in.** The radio log tells you when a coaster you know of stays in port for the weather, turns back, runs on before
  it, or sails once it eases, and her home port's card counts the storms that kept its ships in.
- **Choose how each recon satellite sweeps.** Its Sweep button offers narrow and rare (1 tile either side, each place again after 24
  hours), standard (2 tiles, 12 hours) or broad and often (4 tiles, 6 hours). A narrow sweep keeps the memory for close looks; a broad one
  marks more of the world but needs more passes to bring it all home.

## [0.398.0] - 2026-12-11 - Draft

### Added

- **Recon satellites.** A new satellite carries a camera. By day it pictures the towns, camps, ruins, convoys and fights along its track,
  and each picture is a file kept in its 2 GB memory until it passes over a home whose station has a data modem. There it comes down at the
  link's real speed, a small quick look of each picture first; a far ground station brings more down. A wide look is about 20 MB, so a good
  pass brings one down with many quick looks.
- **Ask for a close look.** Select a recon satellite, or a mark on the world map, to ask for a sharp picture of any place. It is taken on
  the next daylight pass over it, is never pushed out of the memory, and a letter says when it is home. When the memory is nearly full, the
  satellite's page and an alert say so before an older picture is lost.
- **Reading pictures by eye.** A researcher reads each picture at a research bench (Research work, Intellectual): a quick look shows only
  towns, a wide look camps and convoys too and a town under siege, and only a close look shows a wreck or a town's hard times.
- **Dated marks on the world map.** What a reading finds stays on the world map as a mark with its age, fading over two months. A town seen
  in a picture counts as heard of for the living economy from the picture's date.
- **Pictures down on the satellite planner's needs page**, as a column of its own.

### Save compatibility

- Safe to add to a running game. A recon satellite's pictures and the places asked for are saved with it; the pictures at home and the
  marks with the colony's satellite mail.

## [0.397.0] - 2026-12-11 - Draft

### Added

- **Coasters at sea.** Small trading ships now sail between the ports near your colony, each a real ship on the world map with her own name,
  home port and logbook. You see one once a home on the coast or a caravan of yours is within a tile of her. When she comes in to the other
  port, the two towns become trading partners by sea, so the Ledger's "partners across the water" fills, and one port's hard times reach
  the other along the lane.
- **A setting of their own, Coasters at sea**: none, few (two at once, the default), some (four) or many (eight). The setup wizard's "How busy
  should the world around you be?" sets it with the traders on the ground.

### Changed

- **Show every trader on the ground and at sea** is the new name of the setting that shows every trading party, as it now shows coasters too.

### Save compatibility

- Safe to add to a running game; coasters start to sail within the hour.

## [0.396.0] - 2026-12-11 - Draft

### Added

- **Coastal trade by sea in the living economy.** A town by the sea or a lake is a port, and its card on the Ledger's economy page says so,
  and whether it has a sheltered harbour (with Odyssey, a bay, an archipelago, a fjord and the like). What you trade with the skipper of a
  ship that calls now counts for her own home port, marked as trade by sea, and the card shows how much of its trade came by sea this
  quadrum.
- **Storms keep the ships in.** When a coastal friend's ship turns back because the sea is too rough for her, her home port loses half of
  what a trading party brings (75 silver), as the trip was sailed and brought nothing; the card says how many were turned back. A quadrum
  where that is the largest change is named after it ("storms that kept the ships in"), and a year can be the almanac's Year of Storms. A
  ship that turns back for want of a berth costs the port nothing: that is your harbour, not its trade.
- **Partners across the water.** Ships that sail between two ports make them trading partners by sea, so one's hard times reach
  the other by ship, and the card counts such partners. Nothing sails between towns yet: the coasters still to come will. Until
  then a port's sea trade is what its ships trade at your jetty.

### Fixed

- **A year named for your supplies read "The Year of the Year of the Wagons".** It is now the Year of the Wagons, in the almanac and in
  the message that tells the year. A year already named keeps its cause, so it reads right too.

### Save compatibility

- Safe to add mid-game: the economy's saved lines gain two fields older ones lack.

## [0.395.0] - 2026-12-11 - Draft

### Changed

- **The satellite planner keeps its plans and shows its cover through D'thorga Framework's satellite kit**, and looks and plans as
  before: the same plans in a save, the same warnings and launches on time, the same cover over a day. A need another mod adds to
  the kit shows on the needs page with its hours a day and longest gap.

### Fixed

- **Radio jamming stops the Dead Man's Switch uplinks' calls again**, after The Dead Man's Switch's update of 10 December 2026: its
  reinforcement uplink and fire support uplink now call through Fortified Features Framework's own alarm responses, so the tie-in looks for those
  instead. Nothing else of The Dead Man's Switch is touched. Without this, the tie-in could not be built against the updated mod.

### For modders

- **PlannedLaunch, PlannedPlace and WorldComponent_PhobosSatellitePlans derive from the kit's plan bases**, keeping their names and every
  saved key. A planned launch's item and silo are now the fields item and launcher (they were kind and silo). The cover page's PlaceCover is the
  kit's SpaceCoverPlace, and SatelliteNeeds.SpansOver forwards to SpaceCover.SpansOver.

### Save compatibility

- Safe: nothing saved changes.

## [0.394.0] - 2026-12-10 - Draft

### Changed

- **The satellite planner works on D'thorga Framework's satellite kit**, and looks and plans as before: the same tracks,
  footprints and colours, and the same launch windows for the same save. The menu of satellites to try now shows each one's
  picture. It costs nothing while closed, and draws on the world map only while its globe is open.

### For modders

- **TrialSatellite derives from the kit's SpaceTrial, and LaunchWindows wraps the kit's SpaceWindows** with two needs, PhobosRadio_Talk and
  PhobosRadio_Data; LaunchWindows.Window is now the kit's LaunchWindow. Each satellite kind has its planner colour and its item's picture as its
  icon.

### Save compatibility

- Safe: nothing saved changes.

## [0.393.0] - 2026-12-10 - Draft

### For modders

- **A satellite's list of who it serves comes through D'thorga Framework's satellite kit** (the owner's choice), so its panel reads as before.
  SatelliteUsers.Register is now SatelliteUsers.AddPlaces, for places with radios away from home; SatelliteUsers.User is a class built on the
  kit's SpaceUser.

### Save compatibility

- Safe: nothing saved changes.

## [0.392.0] - 2026-12-10 - Draft

### Added

- **Towns in hard times ask you for supplies.** After a quadrum of raids, losses, war, a nuclear strike or a poor harvest, a town you have
  heard of may write to ask for medicine, lime, fertiliser or fuel: about how much silver's worth, within 15 days, and what it will pay (the
  goods' worth by how hard its times are, from 0.8 to 1.5 times). The letter answers back: say yes and it becomes a promise in your mail,
  say no and nothing more is asked of you. At most three towns ask a quadrum, the nearest first. Any goods that do the job count, by what
  they do rather than their names: anything that is medicine, any lime or fertiliser for fields, any fuel a chemfuel generator burns.
- **Bring it any way you like**: a caravan's trade or gift at the town, a sale by radio, or drop pods. Once all of it has come, the town
  pays what is left after what it already paid you in trade: to your caravan if one is there, else into your account with its people, else
  it owes you and pays when it can. Half the worth of what you brought counts in the town's next quadrum, so it recovers sooner, and the
  economy page names your supplies as the cause.
- **Fuel feeds a war.** Where another mod lists wars between factions, fuel to a town at war costs a little goodwill (3) with each of its
  enemies, and the letter says so before you choose. Medicine and lime for the hurt cost nothing. A contract never starts, lengthens or
  ends a war.
- **A setting: Supply contracts**, on by default, in the economy part of the settings.

### Save compatibility

- Safe to add mid-game: no town asks until a quadrum's turn, and the economy's saved lines gain one field older ones lack.

## [0.391.0] - 2026-12-10 - Draft

### Added

- **Crop insurance at the credit unions.** On the Ledger, a new **Insure** button on each account (with a picture of rice) insures your
  colony's harvest: you choose the cover, read the terms (the premium a quadrum, the line, how often your land fell below it and by how much),
  and pay each quadrum's premium in advance from the account. When the growing weather on your home's land falls below 85% of its usual, the
  union pays the shortfall on your cover, with a letter; a town short of silver after a hard season pays only part, and says so. The price comes
  from your own land's past, worked out from the game's own temperatures from the day you first look, so there is no wait. Dropping a policy
  keeps the quadrum already paid for covered.
- **Towns insure each other's harvests.** After a year of harvests, a town in ordinary or good times joins its people's pool; each pays a
  little a quadrum, priced from its own past, and a town whose harvest fails is paid from the pool, which shows in its recovery the quadrum
  after. A pool keeps two years of premiums and hands the rest back to the towns that paid it, so no silver is made or lost.
- **A setting: Crop insurance**, on by default, in the economy part of the settings.

### Save compatibility

- Safe to add mid-game: an account and a town start with no policy, and the economy's saved lines gain two fields older ones lack.

## [0.390.0] - 2026-12-10 - Draft

### Fixed

- **A new satellite never takes a name already in orbit.** It was numbered one more than the satellites in orbit, so if one ever left orbit the
  next launch could repeat a name; it now skips any name in use.

### For modders

- **Satellites are put in orbit with the satellite kit's Orbit.Launch**, the launch call's new name in D'thorga Framework 0.601.0.
- **Each satellite item has its own kind** (the owner's choice): six kind Defs, one for each satellite item, instead of one for the low orbit and
  one for geostationary. Every satellite still flies where it did. Two abstract parents hold each orbit's figures once. PhobosRadio_SpaceKindLow
  is gone; a satellite item that names no kind is a communications satellite.
- **A satellite's ageing is D'thorga Framework's satellite kit's now** (the owner's choice), so satellites age exactly as before, with the same
  letters and setting. The five ageing figures left RadioRulesDef (satelliteBatteryWearPerDay, satelliteWornBattery, satelliteDeathMeanDays,
  satelliteReviveMeanDays, satelliteShadowGlow) for the wear on the satellite kinds' shared parent, PhobosRadio_SpaceKindBase, unchanged.
  WorldObject_PhobosSatellite.SatelliteLife is now the kit's SpaceLife.

### Save compatibility

- Safe: nothing saved changes.

## [0.389.0] - 2026-12-10 - Draft

### Changed

- **The launch silo uses D'thorga Framework's launcher part.** Loading, the reasons it cannot launch, the launch and the rocket rising are the
  satellite kit's now, in the silo's own words, so a launch looks and reads as it did.

### For modders

- **PhobosSatellitePayload and CompSatelliteSilo now derive from the kit's** PhobosSpacePayload and CompPhobosLauncher, keeping their names.
  The satellite's Launch method is gone: launch with SpaceLaunch.Launch, or Satellites.Launch from a silo.

### Save compatibility

- Safe for a game in progress: a silo keeps its loaded satellite under the same name.

## [0.388.0] - 2026-12-10 - Draft

### Changed

- **A satellite's orbit comes from its kind.** The low and geostationary orbits are now two kind Defs of D'thorga Framework's satellite kit,
  which each satellite item names, so every satellite flies as high as it did and the geostationary ones stay where they were.

### For modders

- **PhobosSatellitePayload lost heightMetres and geostationary**: name a kind instead, with kind (PhobosRadio_SpaceKindLow, the default, or
  PhobosRadio_SpaceKindGeo), or a PhobosSpaceKindDef of your own.

### Save compatibility

- Safe for a game in progress: a satellite still saves only its item, and its kind comes from the item.

## [0.387.0] - 2026-12-10 - Draft

### Changed

- **Satellites are built on D'thorga Framework's base for things in orbit.** Their orbit, their place and the walk over the tiles beneath
  them are the Framework's now; what they carry, their age, their dish and their letters stay here. Every satellite stands, passes and
  ages as before, and nothing is added to a tick or a frame.

### For modders

- **ISpaceNode moved** to Phobos.Framework.Space. The satellite's class, its namespace and its Def keep their names.

### Save compatibility

- Safe for a game in progress: a satellite saves the same values under the same names, and a save from before loads as before, with no
  conversion. A test holds the satellite to the names saves hold.

## [0.386.0] - 2026-12-10 - Draft

### Added

- **People leave long hard times**: after two quadrums of hard times a town loses some of its people each quadrum, more the deeper
  and longer it lasts, mostly to the nearest towns of its faction doing better; when its times end, they come home. Your radio log
  and the Ledger's town page say so. How it works: the player guide's living economy section.
- **A few may come to your door**: a town near one of your homes, not hostile to you, sends some of its leavers your way, each as the game's own
  wanderer who asks to join, with a letter naming the town they left. Never as a threat.

### Changed

- **New setting: People who may come to your door from hard times, a year** (2; 0 sends none).
- A forecast subscriber's yearly fee follows its people now.

### Save compatibility

- Safe to add mid-game: each town's saved line gains who is away and who it hosts, and the economy one line for the door. Towns start with
  everyone at home.

## [0.385.0] - 2026-12-10 - Draft

### Changed

- **Satellite sums now come from D'thorga Framework's satellite kit.** The orbit rules and the kept passes of each satellite over each place
  moved there unchanged, so every satellite passes when and where it did. The link's speed through a pass stays here. Nothing is added to a
  tick or a frame.

### For modders

- **Orbit types moved.** OrbitRule is now SpaceSightRule, and it, SatelliteOrbitRule, SatelliteLifeRule, SkyPass and SkyTrack are in
  Phobos.Framework.Space; Vec3 is in Phobos.Framework.Rules. SkyModem, SkyLink and SkyFigures stay in Phobos.Radio.Physics.

### Save compatibility

- Safe for a game in progress: nothing moved is saved.
## [0.384.0] - 2026-12-10 - Draft

### Added

- **The Ledger shows pages other parts add**, such as D'thorga Framework's Harbour page (the harbourmaster's ledger). The Ledger's button now also
  shows when only such a page has something in it, with credit unions and the living economy off, and then offers only those pages. Needs
  D'thorga Framework 0.592.0.

### Save compatibility

- Safe to add and to remove: nothing new is saved.

## [0.383.0] - 2026-12-10 - Draft

### Added

- **The almanac keeps each home's frost calendar**: a year told from this version has a line for each home, saying when killing
  frost last ended and returned there against the usual, and the weather station's page leads to the Almanac page. The colony's
  frosts are measured by the same figures as the towns'.

### Save compatibility

- Safe. A year's saved line gains one field; years told before keep none.

## [0.382.1] - 2026-12-10 - Draft

### Changed

- **Satellite and orbit code gathered into one folder.** The satellites, their passes, plans, mail, silo, homes in orbit and the two
  satellite windows now sit together in the source, the first step of the satellite kit (SK1 and SK2 in
  docs/development/satellite-kit.md), and a code guard keeps new satellite code there. Nothing in play changes and nothing is added
  to a tick or a frame: no class, namespace or saved name moved.

### Save compatibility

- Safe for a game in progress: saves name the same classes as before.

## [0.382.0] - 2026-12-10 - Draft

Agent-authored text in this version: the words and figures of the four new joint-research fields, for the owner's review.

### Added

- **Four more fields of research for joint research.** Genes and the mind, strategic weapons, arts and music, and space and orbit,
  so research from the expansions and from mods (missiles and warheads, gene work, instruments, gravships) finds a field, and
  towns good at it.
- **Research beyond every town can be shared with the most advanced towns there are.** A project above every faction with a town in your world, such as Archotech research, which no
  faction knows, is no longer refused by all of them: the towns of the most advanced factions stretch to help, for half their usual share, and the project's tooltip says so.

### Changed

- **Every project of the game and its expansions is in the field you would expect.** Each is named in its field, so air conditioning is power and heat, not food, and machining is
  making, not clothing. A project from another mod that unlocks nothing of its own now takes the field of the research before and after it in the tree, then its tab's.

### For modders

- **A field may pin research by name.** JointFieldDef has a projects list, and the dev action that logs every project's field marks how each one came by it.

### Save compatibility

- Safe to add to a game in progress: nothing new is saved.

## [0.381.0] - 2026-12-10 - Draft

### Added

- **Frost forecasts for farming towns.** A home whose weather station reads temperatures now tells each town that takes its forecasts,
  every evening, whether a frost comes before its next morning. A town warned of a frost loses half of what it would have, and the
  silver that saved its harvest is measured each quadrum. A station warns only of a frost it sees far enough ahead: a full station sees
  a day ahead for a town within 10 tiles, and half that past 25. A night your radio cannot reach the town, it hears nothing.
- **Towns ask for them, and pay a flat fee a year.** When your free warnings to a town downwind have measurably kept part of its
  harvest, it writes to ask for your forecast every evening, for a fee by its size and means, paid into your account at its credit
  union, or in goodwill where you have none. Each town keeps a record of your forecasts against what came: at the year's turn it ends
  them after more wrong than right (three or more), or after two years in which they saved it nothing. The Ledger's Economy page shows
  each such town's fee, savings and record.

### Changed

- **A frost warning sent on to a town downwind no longer saves its crop by chance.** It now keeps the half of the frost's harvest loss
  a warning saves, as the living economy measures it, and the town's thanks (goodwill and a warmer tie) come at the quadrum's turn,
  with the silver it kept. A warning is sent on only if your station sees that town's frost and reaches it. Without the living economy,
  the warning still goes on, but nothing is measured.

### Save compatibility

- Safe to update mid-game. No town takes your forecasts until one asks; warnings already sent on count from tonight.

## [0.380.0] - 2026-12-10 - Draft

### Added

- **The almanac as a book.** At each year's end, every home whose radio hears a town of the region has the year's almanac to print at a
  radio desk, with 10 cloth or 6 wood, as research papers are printed. It stands on a shelf and is read for pleasure, as a novel is, and
  keeps the year as it was printed, so it reads the same after the Ledger lets the year go or you rename it there. The picture is the
  game's own textbook, tinted, until it has one of its own.
- **The year on the air.** At those homes the radio log reads the year out as the towns tell it: its name, the world's good and hard
  quadrums, what moved the towns most and the hardest-hit town. A home that hears no town still learns the year's name.
- **The year's picture.** Each year on the Ledger's Almanac page shows the world's output and its usual through the year, with its
  hard and good times shaded and named.

### Save compatibility

- Safe to update mid-game. Years told before this version keep their lines and have no picture; the year in progress draws its picture
  from its next quadrum on.

## [0.379.0] - 2026-12-10 - Draft

### Added

- **A killing frost takes a town's crops, as the game kills them.** A crop dies of cold below a line of its own, somewhere between -10
  and -18 C, and nights run 7 below the day, as the game's own plants do; a frost now kills that share of what a town grew this quadrum,
  which must grow again. **Each town knows its own seasons**: the frost it usually has in each quadrum of the year is the season, not
  hard times, so only a frost worse than usual counts against its harvest, and a mild spring for it. Frost is a cause of its own in the
  Ledger ("a killing frost"). Replayed over a whole game, frost is now the commonest cause of a lean harvest, and the world turns on the
  weather alone about as often as before.
- **The almanac.** The Ledger has an Almanac page: each year of the world's economy, named by what moved its towns most (the Year of the
  Long Frost, of the Burning Roads, of Plenty), and told in the figures it was measured by: the world's good and hard quadrums, the
  hardest-hit and best-off towns, the longest boom, the factions whose times turned, and towns lost to frost, fire from the sky or
  conquest. A town the colony never heard from is told as a far-off town. **Rename** gives a year a name of your own; an empty name gives
  back its own. The last 20 years are kept, and a year told whole is said on the radio log.

### Save compatibility

- Safe to update mid-game. Frost counts from the next day's samples, and each town's first frost of each quadrum of the year is taken as
  its usual. The almanac begins with the quadrum in progress, so its first year may be told in part.

## [0.378.1] - 2026-12-10 - Draft

### Fixed

- **A found radio's log gives a stash quest that reads properly.** The item-stash quest it pointed to was made without a home map,
  so its description began "ERR:" with its place and value left as unfilled codes. It is now made for the
  finder's home; with no home to make it for, the log is a message instead. A quest already made this way keeps its broken text.

## [0.378.0] - 2026-12-10 - Draft

### Balance

- **Hard times that spread reach the whole world.** The world is now in hard times when towns making more than 7 in 100 of its output
  are, and booming likewise, holding until that share falls below half. Replayed over a whole game, the world turns on the weather
  alone about once in five years, for one quadrum; a war across a third of the world keeps it in hard times for as long as the war.
- **Recovering is not booming.** After a volcanic winter or a war, a town back at its ordinary output no longer reads as booming for
  the next two years: a boom is measured against its usual in ordinary times.

### Save compatibility

- Safe to update mid-game. The new rules apply from the next quadrum's end.

## [0.377.0] - 2026-12-10 - Draft

### Balance

- **Good and hard times follow real changes, not noise.** Replayed over a whole game's history, the old rules read the world as in hard
  times in 12 of 77 quadrums on harvests that barely moved, and towns at the edge of the cold flickered between good and hard times
  every few quadrums. Now a fall must be at least 1 in 100 of a town's usual to count, a boom comes after one quadrum more than 5 in
  100 above the usual, the weather counts only where at least 3 of a quadrum's 15 days would be full growing days, and a town's trade
  is counted over two quadrums, so one caravan more or fewer changes little. Booms are about five times as common and hard times
  half as common; a whole world now turns only on something that touches many towns at once, such as a volcanic winter or a war.

### Save compatibility

- Safe to update mid-game. Verdicts already reached stay; the new rules apply from the next quadrum's end.

## [0.376.0] - 2026-12-10 - Draft

### Added

- **The setup wizard asks about the rest of the radio.** Settings that belong together share one question, so it stays short: how
  busy the world around you is, whether colonists use their radios by themselves, how much warning you get, how your missile
  batteries meet a raid from the air, whether others listen in on you, and whether batteries and links feel the cold and the
  weather. A new Trade and towns step asks about ordering and production orders, saving ambushed couriers, banking, a living
  economy and research with friendly towns. Questions about Ideology's and Anomaly's broadcasts appear only with those expansions.
  The Standard answers are the settings as they were; four small settings stay in the settings window only.

## [0.375.0] - 2026-12-10 - Draft

### Changed

- **The setup wizard says what jamming and radar do to other mods**: The Dead Man's Switch's uplinks cannot call for help through
  jamming, and InterRim Ballistic Missile's missiles our radars see count as detected.

## [0.374.0] - 2026-12-10 - Draft

### Added

- **A crewless aircraft's radio can be heard** (UA26, with D'thorga Framework 0.572.0). While an aircraft flying with nobody aboard is in
  touch with home, its radio answers every order, and enemy listening sites hear it as they hear a carried radar: they warn their missile
  sites and send an aircraft to look. Told to go quiet, it only listens, keeping its orders. The setting "Other factions hear our carried
  radars" now covers this too; its description says so.

## [0.373.0] - 2026-12-10 - Draft

### Changed

- **Its setup page is now six questions** in the setup wizard: how many metres wide a map cell is, how dangerous the airwaves
  should be (the old Gentler, Standard and Harsher), allies' raid warnings, radar warning of drop-pod and air raids, radio
  terminals' noise and homes in orbit. Its questions need D'thorga Framework 0.571.0.

## [0.372.0] - 2026-12-10 - Draft

### Added

- **A vehicle's radar is jammed as a radar station is** (UA27). On a map with a hostile jammer, a vehicle's or aircraft's radar now sees
  only what is near: the nearer the jammer, the less it sees, and a stronger radar sees through farther. Its scope says how far it still
  sees. Before, a jammer on the map did nothing to it.
- **A flying radar sees the rain over the world map** (UA11). An aircraft's weather radar now gives the rain beneath it in flight, the same
  rain the radio links feel there, where before it could not tell; heavy rain shortens what it sees, as on a map.

## [0.371.0] - 2026-12-10 - Draft

### Added

- **The Go quiet switch sits beside the radar scope** (UA9, with D'thorga Framework 0.570.0), on a vehicle and on its flight.

## [0.370.0] - 2026-12-10 - Draft

### Fixed

- **An aircraft's radar, radio and jammer reach take its height over the ground from one place** (with D'thorga Framework 0.569.0), so
  they agree with the enemy's air defences, and an aircraft flying low under its terrain radar is low to all of them.

## [0.369.0] - 2026-12-10 - Draft

### Fixed

- **Radios your people carry reach home from a camp** (your report of 10 Dec 2026). At a camp with no radio station, a colonist's own
  hand-held or HF manpack now calls home, as it did on the road; before, only a vehicle's radio counted there, so the radio fell silent
  until the caravan left. The radio button says they call with their own radio, held in the hand.
- **The radio says why a vehicle's radio is off.** When no radio reaches home, the radio button now gives the vehicle's own reason, such
  as its battery keeping enough charge to start the engine.

### Changed

- **Vehicle radios are the last thing a low battery switches off**, after the lights, so a parked vehicle keeps its link home longest.

## [0.368.0] - 2026-12-10 - Draft

### Fixed

- **A crewless aircraft takes the HF way that carries its orders**. With nobody flying it, its HF set now tries Morse and digital,
  which carry an order whole, before speech too faint to carry one, as a crewless convoy's always has. Before, a flight always
  counted as crewed: a faint voice way was taken, carried no order, and the aircraft lost its link while Morse or digital would
  have got through. An HF set still needs automatic link to work with nobody aboard.

## [0.367.0] - 2026-12-10 - Draft

### Added

- **A living economy: every town's good and hard times come from what really happened there**. Each quadrum a town's output is
  counted from its people, the harvest its own ground really had in that quadrum's weather, the trade that reached it, and what
  hurt it (strikes from the air, a change of rulers, people lost, war, a fallen neighbour), then set against its usual. Well above
  its usual for two quadrums is a boom; falling, or well below, is hard times. Its trading partners feel it a quadrum later. Never
  chance: every turn has a cause you can trace.
- **The Ledger's Economy page**: the world, each faction and the towns you have heard of, with a graph of each over the quadrums, its
  booms and hard times shaded and named, and what moved it each quadrum.
- **Found out by listening**: a town's figures show once your radio hears it in the week's market report, a news letter tells of it,
  or you trade with it. News letters gain a line on how times are there.
- **Settings: A living economy** (on) and **Show every town's economy** (off), in the radio's trade settings.

### Changed

- **A town's loans follow its times**: dearer, smaller and pressed sooner when late in hard times; cheaper in a boom.
- **A besieged town's credit union deals with nobody** while it lasts: at war, struck within ten days, and no traders through for ten.
- **The Ledger shows with the credit unions switched off**, for its Economy page.

### Save compatibility

- Safe to add to a running save: every town starts on its own usual from the day it is first counted, with no history invented.

## [0.366.0] - 2026-12-10 - Draft

### Added

- **A nuclear blast's pulse reaches your aircraft in flight**. Flying over a struck map, or within the reach where a large blast
  knocks out towns and relays, an aircraft's radios and avionics can be knocked off the air, at a running vehicle's odds, falling
  with distance. A crewless aircraft then loses its link and flies its lost-link procedure: it circles for the time you set, then
  comes home. Its sets come back by themselves within a day; a crew aboard switches theirs back on within the hour. One message
  names the aircraft hit, and the flight's inspect text says when its sets are back.
- **A tripped vehicle's radar and direction finding go dark too**, with its radios: no radar picture, its scope button greyed saying
  when it is back, and no bearings.
- **A solar flare needs nothing new for aircraft**: as for stations, it blacks out only HF sky paths on the sunlit side, so a crewless
  aircraft on VHF or military UHF keeps its link; one whose only way home is HF loses it there and starts its lost-link procedure.

### Fixed

- **A vehicle tripped by a pulse stays off the air once it leaves the map.** Its voice radios kept carrying calls and orders in flight
  or on the road; now they are silent until the set is back, as its HF set already was.
- **A vehicle with only a dual-band radio is reached by a pulse and the game's EMP**, as one with any other radio is.

### For modders

- IRadioPulseTaker gains three methods with defaults (Carries, Aloft, Tripped); RadioPulse gains BackAt. Existing takers need no change.

## [0.364.0] - 2026-12-10 - Draft

### Added

- **A field laptop: the colony's mail, wherever you make camp** (your cards of 10 Dec 2026: the laptop first, its desk at camp). Make
  one at the fabrication bench once fabrication and local radio are researched, and put it in a colonist's inventory with a hand-held
  or manpack. At a camp, or any place of yours with no working radio station, that colonist's Open the mail button opens the whole mail
  window there: read what came, write letters, ask towns ahead for their prices. The mail goes by their own radio, as it would by a
  station's, and keeps going while the laptop is shut. A caravan on the move shows the button greyed, saying to make camp.
- **Typing needs neither hearing nor speech**, so a colonist who cannot talk can work the laptop's mail.
- **Its battery lasts about a day and a half of use** and is drawn on only while the mail window is open at it. It warns when low, and
  near empty it shuts itself, closing the window with a message, to keep enough charge to start again. Set it down beside a power
  conduit or anything powered and it charges in about four hours.

## [0.363.0] - 2026-12-09 - Draft

### Added

- **Vanilla Trading Expanded's banks on the Ledger** (your card of 9 Dec 2026: "show it, and transfer between"). With that mod active,
  each friendly faction's bank has its own row with its balance, below your credit unions. Send silver from a credit union to a faction's
  bank from the account's Transfer menu, or from the bank to one of your accounts with its row's Transfer button. Each side keeps its own
  fee: ours by how far the faction's nearest town is, theirs by your goodwill with them. The silver leaves at once and arrives at a
  caravan's pace; if its end is gone by then, it goes back. Without that mod, nothing changes.

## [0.362.1] - 2026-12-09 - Draft

### Fixed

- **Hanging up frees the caller at once.** Closing a call to a faction now ends it there and then, even with the game paused: the
  caller leaves the radio desk or the vehicle's radio, a call on a hand-held ends, and the Radio calls window shows them free
  straight away. Before, they stayed on the line until the game ran on.
- **A vehicle parked at a camp counts the camp as its home** for calls, as the rest of the radio has since 0.362.0.

## [0.362.0] - 2026-12-09 - Draft

### Changed

- **A camp is a full radio place** (your word of 9 Dec 2026, with phones, PDAs and laptops coming). Everything the radio does at a
  home now works at a camp, or any other place your faction holds: the radio mail windows, the price list, joint research and the
  research net, papers and folders; radar pictures and alerts; and the radio's daily life, such as roll calls, the gossip hour,
  news, trade and weather nets, regional calls, guests, strange signals, picture transmissions (SSTV), propaganda, contests and
  beacons. Requests made over a call can go to the camp too, and enemy radars can find it. Mail carried by hand is still delivered
  to your homes only.

## [0.359.1] - 2026-12-09 - Draft

### Fixed

- **Radios at a camp stay on the air** (your report of 9 Dec 2026). Once a caravan made camp, every radio there fell silent: nobody
  could reach the colony, a relay, a satellite or a town, though the same radios had worked on the road. The game never counts a camp
  as one of your homes, and the radio only looked for homes, while the people there were no longer a caravan either. Now a camp,
  or any other place your faction holds, counts for radio contact, reach, relays, dishes, data links, satellite mail and moonbounce,
  just as a home does. What truly means home is unchanged: mail is delivered, visitors come and debts are collected at your homes only.
  Break camp in an older save and nothing is lost; the fix needs no conversion.

## [0.359.0] - 2026-12-09 - Draft

### Added

- **Debt collectors** (your card of 9 Dec 2026). A loan left unpaid for months, and heavy for the town, brings the lending faction's own
  visitors to the home nearest the town, at most once a month. As they arrive you choose: **pay them** from your silver in storage or
  the home area (as much as you have; what is left stays owed), or **refuse**, which costs 40 goodwill and may turn them hostile by the
  game's own rule. Paying wins back a little goodwill.
- **New setting: Debt collectors** (Radio settings, on). It is an event of ours sent on top of the storyteller's own; turn it off
  and missed loans stop at goodwill and the town's trust.

## [0.358.0] - 2026-12-09 - Draft

### Changed

- **Code books stand on shelves like books.** A code book is now a book nobody reads, as a tape is, so it goes on the tape shelf
  and on bookcases. Nobody reads it for fun, and it teaches nothing. On a shelf it looks like the game's own textbook for now.
  Code books in a saved game change by themselves when it loads.
- **Long work at the radio desk shows its bar from any distance**: writing code books, recording lessons and drawing up a
  masterwork. The bar was there, but showed only when the camera was close.

### Added

- **More radio work shows how long is left**: calling a faction, talking with a guest, an errand at the desk, talking with a
  passing ship and taking cover each show a bar over the colonist.
- Requires D'thorga Framework 0.562.0.

## [0.357.0] - 2026-12-09 - Draft

### Added

- **Traders on the road are heard talking.** Once a trip, after you have found a trader party and it is some way along, your radio
  may overhear its talk on the road: calling ahead, arguing over where to camp, asking about prices. A line in the radio log.
- **Radar sees traders on the road by its real reach.** Each party is a radar target on the ground, and every radar judges it by
  its own range, its horizon and the hills between, as it does an aircraft. A radar at home sees through the ground's clutter only
  with the moving-target filter; of the radars on vehicles, only the ground surveillance mast sees them. A mast on high ground
  sees into the next valley; one in a valley sees little past its own place.
- **Town news letters tell of their traders on the road**: where the town's own party is, and when one coming to it is due. A
  party a letter names shows on the world map from then on.
- **With VehicleRaid Framework, a town's vehicle may ride with its traders.** Its panel names it, it makes a bigger echo on radar,
  and if you attack the party it stands parked by their goods, empty, for you to take.
- Requires D'thorga Framework 0.561.0.

## [0.356.0] - 2026-12-09 - Draft

### Added

- **Credit union loans** (your cards of 9 Dec 2026). Each account on the Ledger has a **Borrow** button: a town familiar with you lends
  up to a quarter of its own silver, half when it trusts you, for 15, 30 or 60 days, at 12% a year added daily. The total owed on the day
  is shown before you take it. The silver is in your account there, to draw, send or pay with.
- **Paying it back.** Each day the account pays that day's interest from what it holds above its share, and on the due day all that is
  owed; **Repay** on the new **Loans** view pays more at any time. One loan from a faction at a time, and the next only once the last
  one's term has passed, even if repaid early.
- **A missed loan is answered by how late and how heavy it is for the town.** At once, nothing can be drawn from your accounts with that
  faction and it lends no more (paying in still works); after about a week, goodwill falls (5 to 15, again each month it stays unpaid);
  after about a month, the town trusts you less by letter. Heavy debts are answered sooner.
- **New setting: Credit union loans** (Radio settings, on). Turn it off to take no new loans.
- Requires D'thorga Framework 0.560.0.

## [0.355.0] - 2026-12-09 - Draft

### Added

- **Join a credit union without a caravan** (your cards of 9 Dec 2026). A town's credit union window now offers **Join by transfer**
  (the 50-silver share sent by letter from another of your accounts; you join when it arrives) and **Join on a promise** (at a town
  familiar with you: nothing paid now, and the first 50 silver you pay in becomes your share).
- **Send silver with their trader.** While a trader of the town's faction is visiting one of your homes, the window shows **Send with
  their trader**: they carry that much of your stored silver to the credit union at a caravan's pace, to pay in, or to join if you are not
  a member yet. Hostile towns that hear your radio may rob them on the road; then the silver is lost, and a letter says so when it would
  have arrived.

## [0.354.0] - 2026-12-09 - Draft

### Added

- **Meet traders on the road: trade with them, or attack them**. Stop a caravan on a found trading party's tile and it gets
  **Trade** and **Attack** buttons. The party waits up to half a day for you. Trade opens the game's own trade window, with goods
  of one of their faction's trader kinds. Attack makes their faction **hostile at once**, as attacking one of their towns would,
  and your caravan goes in to fight the party's own people (traders, carriers and guards, with their goods). **Their allies hear
  of it on the radio** and each think 10 worse of you; the radio log says who.
- **New setting: Caravans may attack traders on the ground** (on). Off: you can only trade with them.

## [0.353.0] - 2026-12-09 - Draft

### Added

- **Pay a town order from another town's account** (credit unions, your card of 9 Dec 2026). The order window's "Pay from your account"
  gains a "Which account" button listing every account you hold, each with its fee or the reason it cannot pay. From another town, the
  total and its fee go as a transfer; the town sets the goods aside, and sends them already paid once the payment arrives. If it cannot
  come (the paying town holds too little to send it all at once, or is gone), the payment and fee are back in your account, and a letter
  says the order goes ahead for you to pay in the trade window.

### Fixed

- **Transfers between accounts now wait for their letter.** Since 0.347.0 a new transfer skipped its letter to the paying town and
  arrived within the hour; now the letter goes first, and the silver then travels at a caravan's pace, as designed.

## [0.352.0] - 2026-12-09 - Draft

### Added

- **Weekly trader runs, and the week they do not come**. Some towns near your colony now send a trading party to another town
  **every 7 days**, for 30 to 60 days (up to half the Traders on the ground setting's number of parties at once: 2 with Few). Once
  your people have found **2** of a run's parties, the radio log tells you the run is known; from then on it tells you **the week
  it does not set out, and why**: something came down on the town from the air, its radio is silent, it is still short of people
  after a raid of theirs you beat, or nobody knows (5 times in 100). It tells you when the run is back, and when it stops for
  good.
- **A hurt town sends no traders** for a while, on a run or otherwise, by the same signs.
- No new settings. The new figures are radio rules, for tuning in play.

## [0.351.0] - 2026-12-09 - Draft

### Changed

- **Transfers move the towns' own silver** (credit unions, your card of 9 Dec 2026). When the paying town acts on a transfer, the silver
  leaves its own store, and it joins the receiving town's when it lands, as a deposit does. A town too poor to send it all sends what it
  has, and a letter says the rest is back in your account there; one with nothing sends nothing and keeps no fee.
- **A frozen account shows on the Ledger**: its row has an amber edge and a frozen pill, and hovering on the pill says why (the town is
  hostile, or no letter can reach it).

## [0.350.0] - 2026-12-09 - Draft

### Added

- **Traders on the ground** (living region slice 11, LR32 to LR35, your cards of 9 Dec 2026). Trading parties travel between the towns
  within 30 tiles of your colony, to a town of their own or a friend's up to 25 tiles away, along the roads. **Each is a real world object**,
  drawn in its faction's colour with the game's own caravan picture, moving tile by tile.
- **Found out, not shown.** A party appears only once your radio hears it (its town's radio, by the ordinary link sum, within 40 tiles), a
  radar at a home sees it within 3 tiles, or a home or caravan of yours sees it pass within 1 tile. The radio log notes each one found.
- **Click one for its panel**: whose it is, from where to where, why, how far along, the time left, and how you know of it.
- **New settings**: **Traders on the ground** (none, few, some, many; **Few** at first, until it is measured), **Show every trader on the
  ground** (off), and **Traders take the game's own way** (off: they keep to the roads).
- Meeting them, habits and absences, and the other ties (LR36 to LR38) come later.

## [0.349.0] - 2026-12-09 - Draft

### Added

- **Couriers attacked on the road can be saved** (MD17 #3, your card "window, then site"). When the caravan or truck bringing goods you
  ordered would be lost to an ambush, and your radios hear its town, the town calls instead: its couriers are holding out halfway along
  the road, for about 6 hours. Send a caravan and fight beside them. Drive the attackers off while a courier still stands, and they go on
  to you with what is left on the ground, in about half the time the whole way takes, and the town gives 5 goodwill and a letter of
  thanks. Arrive late, or let every courier fall, and the order is lost: the attackers leave about half the goods there, guarded, for 3
  days, and what you take is yours. Anything you paid ahead comes back to your account. Nobody sent means the order is lost, as before,
  with a letter saying help never came.
- **New setting: Save ambushed couriers**, on. Off, an ambushed order is lost as before. Colonists you send can be hurt or killed,
  so the first-load setup wizard offers the choice to every player.

## [0.348.0] - 2026-12-09 - Draft

### Changed

- **Your deposits become the town's own silver** (MD18 slice C, your card: "just like a credit union in real life"). Each day the town
  puts a tenth of what its credit union holds into its shop, so a town you bank with can buy more from your caravans.
- **A town short of silver pays what it has.** Take out more than it holds and it pays what it can; the rest stays in your account for
  later, and a letter says so. Leaving needs the whole balance, so it waits until the town can pay it.
- **Dividends come from the town's silver.** A poor town pays less, and its letter says how much was due.
- **An account freezes instead of being lost** while the town is hostile to you, or while no letter can pass between you. Nothing moves
  and no dividend is paid until it opens again.

## [0.347.0] - 2026-12-09 - Draft

### Changed

- **Credit union statements come as real mail**. A statement travels like any letter from the town, by data radio, wire, satellite
  or relay, and can be late, jammed or lost. A lost one is not sent again: the Ledger shows the old balance, faint and dated,
  until the next statement arrives. Where nothing carries mail from the town, it still comes by road.
- **Transfers start with a letter.** The silver and the fee leave your account at once, as before. Your instruction then goes to the
  paying town as a letter, and the silver sets off between the towns only when the town's receipt is back. If the letter is lost or
  jammed, it is sent again within the hour. Silver is never lost this way.
- Statements and transfer letters do not make a town trust you more, so frequent deposits cannot raise it.

## [0.346.0] - 2026-12-09 - Draft

### Changed

- **Ordering from a town calls a colonist to the radio**. The Order button no longer needs someone already sitting at a station:
  it picks the best free colonist (Social first, then whoever is nearest), and when you place the order they walk to the nearest
  working station and place it as they sit down, with a message saying who went and why. If they are interrupted on the way, a
  message says so and nothing is taken from the shop. It is still refused, with the reason, when there is no working station,
  nobody is free and able, or no station reaches the town.

### For modders

- RadioDeskCall.Choose and Send, with a DeskErrand, call the most appropriate colonist to a desk for any feature; the radio-desk-call
  code guard points new features at it.

## [0.345.0] - 2026-12-09 - Draft

### Added

- **Markets remember what you buy** (MD17, from your card of 8 Dec 2026: all three parts). Order most of a good a town has and, from the
  next day, it says on the trade net it is short of it, and towns within 10 tiles sell that good about 10% dearer (20% at most) for 15
  days. Order from the same town three times within 30 days and it counts you a regular for 60 days: 5% off its prices, in its order
  window and its own trade window, and about once a quadrum a radio call with what it has for sale, where your stations reach it. Worked
  out once a game day. New setting, on: Markets remember. Needs D'thorga Framework 0.554.0.

### Compatibility and limits

- Only orders from towns (MD17) count for now; production orders (MD3) and ordinary trade do not yet. Prices move only at the town's own
  trade window and in the order window, after every other mod's price change; a caravan from that town keeps its usual prices.

## [0.344.0] - 2026-12-09 - Draft

### Added

- **Pay town orders ahead, and send silver between your accounts** (MD18, the rest of the credit union's first part). When you order goods
  from a town where you have an account and the town knows you well (familiar by letter), tick **Pay from your account**: the total is taken
  now, and the goods come free to take in the trade window. Anything you do not take, or an order lost on the road, is paid back to the
  account. **Transfer** on an account in the Ledger sends silver to another of your accounts as a letter between the credit unions: a fee
  of half a silver a tile between the towns (at least 5), arriving at a caravan's pace. If the account it was sent to is gone, it comes back.
  The Ledger gains a **Transfers** view and tile, and while it is open over the world map, each transfer's path is drawn on the globe.

### Compatibility and limits

- You can pay ahead only from the account at the town you order from. You cannot leave a credit union while an order paid from it is open.

## [0.343.0] - 2026-12-08 - Draft

### Added

- **Their truck brings an order from a town** (MD17, its third way, from your card of 8 Dec 2026: "Real truck drives in"). In the order
  window, **Their truck** is offered by a town that keeps a road vehicle: it costs 4 silver a tile, at least 20, and takes about half a
  caravan's time. It calls ahead and can be ambushed on the road as a caravan can. It drives in from the edge of the map, parks near where
  traders wait, and its driver gets out and sells you your order at the agreed price. Once you have bought everything (or after 12 hours)
  the driver gets back in and drives home; anything you did not buy goes back on sale at the town. Greyed, with its reason, for a town
  that keeps no vehicle. Needs D'thorga Framework 0.553.0. No new setting: it is part of Order goods from towns.

### Compatibility and limits

- Which towns keep a vehicle comes from VehicleRaid Framework (with Vehicle Framework): without them, the truck is greyed for every town.
  A town that no longer keeps one when its truck is due sends its caravan instead.

## [0.342.0] - 2026-12-08 - Draft

### Added

- **Town credit unions, and the Ledger** (MD18, the first part, from your cards of 8 Dec 2026). Join a friendly town's credit union with a
  caravan of yours at the town, once the town knows you by letter: press **Credit union** on its page on the world map. The joining share
  of 50 silver stays in the account until you leave. Your caravan there pays silver in or takes it out; silver kept there is out of your
  colony's wealth and out of raiders' reach. The town writes a statement after every change, by radio within the hour where you have a way,
  else by road, and you know each balance only as of the last statement that came. Members are paid 2% a year, a quarter of it each quadrum.
  If the town falls, its faction's nearest town honours half your account, three quarters if the town trusted you, and the rest is lost.
  **The Ledger**, a new page on the bottom bar, shows every account: totals, each balance as last heard (faint and dated when it changed
  since), its last 60 days on a time strip, and where the silver came from. New setting, on: Town credit unions.

### Compatibility and limits

- Transfers between accounts, paying an order from a town ahead from your account, and arcs on the globe come in the next part; loans
  later. The Ledger's button uses the game's silver picture until art of our own is picked.

## [0.341.0] - 2026-12-08 - Draft

### Added

- **Order goods from towns**. On a radio call to a friendly town, or from its page on the world map, pick goods from what it has
  for sale; they are set aside for you at once. Their caravan brings them (it calls ahead, and raiders can stop it on the road:
  the town writes, and nothing was paid), or the town holds them for 15 days, 30 if it trusts you, for a caravan of yours to
  collect. You pay in the trade window at the price agreed, with the delivery charge (2 silver a tile, at least 20; none when you
  collect) added to it. Not collected in time, the goods go back on sale, -2 goodwill. New setting, on: Order goods from towns.

### Compatibility and limits

- Delivery by their truck, the other ways you chose and paying ahead come in later parts. Goods ordered from a town's shop leave it, so
  other mods that read a town's stock see them gone until they are bought or go back on sale.

## [0.340.0] - 2026-12-08 - Draft

### Added

- **Traders say what they want, and when they are hurt**. A trader calling ahead may now name up to three goods they want, often
  things your colony makes, and pay up to 25% more for them in the trade window while they are here, never more than they would
  sell the same thing for. Now and then a caller says a guard is hurt or a pack animal is lame: promise to meet them and, when
  they arrive, your nearest free colonist who can doctor goes to treat them. Help earns 4 goodwill; saying nothing costs nothing.
  New setting, on: Traders ask for help on the road.
- **Production orders by mail** (MD3, from your four cards). Friendly towns now write asking you to make goods by a day, for a quoted price:
  mostly things your colony makes. Answer that you will bring them (a caravan hands them over at the town and is paid part by part), that
  their caravan should collect (it comes on the day, calls ahead, and pays more in the trade window; offered only by towns that send
  caravans), or decline. An accepted order is a promise: kept, 6 goodwill and a thank-you letter; missed, 8 goodwill lost. New setting,
  on: Towns send production orders.

## [0.339.1] - 2026-12-08 - Draft

### Fixed

- **Trader calls read properly.** Choosing "their own way" now gives whole sentences in the letter and the radio log, and a trader's
  kind takes "an" where it should ("an exotic goods trader"). The call's letter and log lines are plainer too.

## [0.339.0] - 2026-12-08 - Draft

### Added

- **Traders call ahead by radio**. A trader caravan from a town that keeps radios now calls a few hours before it arrives, both
  the caravans the storyteller sends and the ones you ask for by radio. If someone on watch hears the call, a letter asks where
  they should come in: any edge of the map, the edge nearest your caravan packing spot, or their own way. A colonist at a working
  radio station sends your reply the next time someone sits at one, and the radio log shows each step on its own line: the call
  heard, the answer sent and by whom, their reply, and where they came in. A storyteller's caravan waits those few hours and then
  comes as itself; nothing about it is changed. If nobody hears the call, the caravan says so when it arrives. New setting, on:
  Traders call ahead by radio.

## [0.338.1] - 2026-12-08 - Draft

### Fixed

- **Patient reports see every kind of vitals monitor** (your report of 8 Dec 2026). Sending a patient's readings to a far doctor, and the
  doctor's call about a patient in danger, looked only for the game's own vitals monitor, so a patient beside a wall-mounted monitor or a
  vitals centre could not be chosen. Any powered monitor that does what the game's does now counts (D'thorga Framework 0.549.0).

## [0.338.0] - 2026-12-08 - Draft

### Added

- **Frequency hopping for our own stations** (EW23 in docs/development/electronic-warfare.md): a research after Software radio, and an
  upgrade for the base station, the radio terminal and the shortwave station. Enemies who cannot hop themselves can no longer overhear its
  calls, so they cannot ambush a trader asked for by radio or read the mail it sends; their direction finders take twice as long to find it.
  A faction that hops its own radios can still follow.

## [0.337.0] - 2026-12-08 - Draft

### Added

- **A vehicle's own radar follows what it sees** (UA2 in docs/development/autonomous-aircraft.md): its scope gives each contact's speed and
  heading from its last two looks, worked out by the same rule as the colony's radar tracks, and keeps a contact it has lost, faded, where it
  was last seen, for as long as the colony's tracks do (three hours). It does not guess where a lost contact went.

## [0.336.0] - 2026-12-08 - Draft

### Added

- **Enemies can find our running radars and radio stations** (RD17 in docs/development/radar-and-air-defence.md; EW15): as jammers are
  found, behind its own setting, **Enemies hunt our running radars and stations**, off. A radar is loud and found within a day or so; a
  station that only talks now and then takes days. You are warned at a bearing; at a fix, the next raid that faction sends makes for it
  first. It never brings a raid the storyteller did not send.
- **Short bursts for a radar**: a switch on each radar. It sends a tenth of the time, so it is found far more slowly, but sees only during
  its bursts, so warnings come later.
- **Where bearings cross, a diamond** (RV14 in docs/development/radio-visuals.md): a selected mast or vehicle with a direction-finding set
  draws a yellow diamond round where the newest bearings on one sender cross, as wide as the fix may be off, and narrower as more sets cross.

### Fixed

- **The light band jammer's white patch between its cables** is gone.

## [0.335.0] - 2026-12-08 - Draft

### Added

- **Raiders carry their town's radios**: a raid's net works the bands of its home town's radios.
- **Jam their radios from the air and they regroup** (VR6, NR2): one of your aircraft jamming over the tile a raid comes through drowns their net. On
  every band they have, they stop to regroup and arrive about three hours later, with a letter; on only some, they move to the rest and you hear it.
- **Our own jammer deafens us** (NR3): when your jammer drowns the raiders' bands at home, whoever is on watch says they heard nothing because of it.

## [0.334.0] - 2026-12-08 - Draft

### Added

- **A carried radar sees what flies over the map it is on** (UA3, with D'thorga Framework 0.547.0): over a colony or any local map, an
  aircraft's or truck's radar now shows the aircraft and helicopters over that map, as the colony's radar does, each within its own
  reach and the sector it looks through. Before, it saw only what flew between tiles on the world map.

## [0.333.0] - 2026-12-08 - Draft

### Added

- **A crewless aircraft's orders go by its radios** (UA4, with D'thorga Framework 0.545.0): the Radio answers whether an aircraft flying a
  round with nobody aboard still reaches home, by the same way-home search its crew's talk uses: its aviation radio on military UHF or its
  dual-band radio on VHF, from its cruising height, straight or through relays, kept a tenth of a game hour.

## [0.332.0] - 2026-12-08 - Draft

### Added

- **A town's sheet says what vehicles it keeps** (VR11 in docs/development/vehicleraid-tie-in.md). With VehicleRaid Framework, under
  "Its fighters": whether it is known yet, then about how many it keeps and how often, and once you are familiar, of what kinds.
- **Overheard raiders name where their vehicles came from** (VR14): the letter names the raid's home town.
- **Raid vehicles on the radar name their town** (VR15): "Hind, from Red Cut".

## [0.331.0] - 2026-12-08 - Draft

### Added

- **A direction-finding array for the radio mast** (docs/development/electronic-warfare.md, "Slice 5: direction finding, as built"; the
  picture the owner picked on 8 Dec 2026): four short aerials on a cross-arm near the top, after Software radio. The mast takes bearings on
  other people's radars, jammers and transmitters as a vehicle's set does, without Vehicle Framework. A mast stands still, so a fix needs a
  second bearing: another mast with the array, or a vehicle's set. A selected mast draws its bearings.

### Changed

- **Direction finding moved into the Radio Framework's core**, so masts and vehicles share one list of bearings: a mast's bearing and a
  vehicle's cross to make a fix.

## [0.330.0] - 2026-12-08 - Draft

**Jammers: the upgrade pictures, and raiders who found a jammer go for it** (docs/development/radio-jammers.md, "Slice 20's pictures" and
"Slice 21 as built"; the owner's picks and card of 8 Dec 2026). Two changes in one commit, as they share the record.

### Added

- **The aimed array, radar horns and taller mast are drawn on the band jammers** (with D'thorga Framework 0.541.0): the array on its own
  thin pole at the pad's left, the horns on a short pole at its right, and the taller mast, horns on top, in the horns' place when fitted.
  The array's picture does not turn with its aim; the console's rose shows that.

### Changed

- **A raid by a faction that found our jammer makes for it first**: when the storyteller sends that faction's raid to assault the colony,
  its raiders attack the jammer, then go on with their assault as any raid does. A siege or any other plan keeps its own. The raid itself
  is still the storyteller's; VehicleRaid Framework's vehicles in it stay with them.

## [0.329.0] - 2026-12-08 - Draft

### Added

- **Aircraft sensors for flight code**: with D'thorga Framework 0.540.0, the Radio answers what an aircraft's own radar sees and
  whether its direction-finding set works, for the crewless missions to come. It looks only when asked, no oftener than the radar
  scope does. Nothing changes in play yet.

## [0.328.0] - 2026-12-08 - Draft

**Jammers: slice 23, frequency hopping** (EW23; docs/development/radio-jammers.md, "Slice 23 as built"; the owner's go-ahead of 8 Dec 2026).

### Added

- **Pirate and propaganda stations may hop across their band**: every spacer faction's, and about a third of industrial factions'. A spot
  jammer then drowns only its share of the band, not the whole station; over-printing needs its spot on them too. **A follower beats a
  hopper**: a band jammer following rides each hop with its spot, with a message, and drowns all of it. The console shows a hopper as a
  peak that jumps about its band, and a staircase down the waterfall.

### Save compatibility

- Safe to add mid-game: a following jammer saves whose hops it rides.

## [0.327.0] - 2026-12-08 - Draft

**Jammers: slice 21** (docs/development/radio-jammers.md, "Slice 21 as built"; the owner's go-ahead of 8 Dec 2026).

### Added

- **Other factions find our jammers** (the setting of the same name, on): a hostile town in reach, industrial or above, takes bearings on
  a sending jammer. After about 6 hours a message warns of their bearing; after about 18 a letter says they know its place, for 5 days. A
  louder jammer is found sooner, and silence lets the trail cool. The next raid the storyteller sends here by that faction says in its
  letter that it came for the jammer. No raid is added. The inspect pane says who has a bearing or knows its place.

### Save compatibility

- Safe to add mid-game: each jammer saves its trail, who follows it and until when they know its place.

## [0.326.0] - 2026-12-08 - Draft

### Added

- **A boat's marine radar on its scope** (RMV5, slice 22, with D'thorga Framework 0.538.0): a boat with the marine radar fitted has a
  Radar scope button. Switched on, it shows aircraft, and other convoys at sea that hold a boat, still or moving, unknown until
  identified. Waves hide what is small and low. The coast is not shown, and wrecks are not found.

## [0.325.0] - 2026-12-08 - Draft

**Jammers: slice 20** (docs/development/radio-jammers.md, "Slice 20 as built"; the owner's cards of 8 Dec 2026: aimed, then radar, then
over-printing, then the gap, with the jammer upgrades).

### Added

- **An aimed array for the band jammers** (JAM6): an upgrade whose noise goes mostly one way, about 10 dBi where it points and 20 dB
  down behind. Turned a sixteenth of the way round from the jammer's buttons or Q and E at the console, which draws a bearing
  rose beside the jammer.
- **Radar horns and a taller mast** (JAM7): with the horns fitted, a sending jammer blinds hostile radars by the burn-through sum,
  across 40 cells of the map (raiders' radar vehicles) and 3 world tiles around the home (other factions' radar stations looking at our
  aircraft). Our own radars and friends' are not troubled. The taller mast reaches half as far again.
- **Over-printing** (JAM10): a band jammer with the spot exciter may play our own broadcast over a pirate or propaganda station it
  covers instead of noise (the Over-print button, or O at the console). Our people hear ours, which counts as the evening's
  counter-broadcast without anyone on the air.
- **The protected gap** (JAM5): an upgrade after the spot exciter that finds the colony's own nets' places by itself, with no colonist
  to set it up (the owner's card: "everything's automated by computers"), and notches the jammer's noise 35 dB at each, at 5% of its
  power a place, never more than half.
- **An amplifier stage and jammer cooling** (JAM11), inside the cabinet, on every jammer: twice the watts (with twice the draw and
  twice the heat), and twice as long before it must rest.

### For modders

- New upgrade figures: jammerBeamDbi (with beamWidthDegrees and frontToBackDb), radarJamCells, radarJamTiles,
  jammerMastFactor, jammerWattsFactor, jammerCoolingFactor, gapNotchDb and gapShareEach. New saved keys on a jammer:
  PhobosJammerBeamBearing, PhobosJammerOverPrinting.

## [0.324.0] - 2026-12-08 - Draft

### Added

- **Raid warnings say when raiders may bring vehicles** (VR2 in docs/development/vehicleraid-tie-in.md, with D'thorga Framework
  0.534.0): with VehicleRaid Framework installed, a radar's identification and overheard raiders' talk add that this faction has
  raided with vehicles, on the ground or in the air, and may bring some this time. Its vehicles are chosen only as the raid arrives,
  so the warning never says more than "may". Without it, nothing changes.

## [0.323.0] - 2026-12-08 - Draft

### Fixed

- **Fewer config errors at start**: the launchers, fire-control posts, radars, jammers, the Great Dish and the Great Bowl are open
  frames that shots pass, and now tell the game so. Nothing in play changes.
- **A tape of somebody who has died gives its own thought again** (found by the first night's start-up check, 6 Dec 2026): it shared
  its name with the thought for a dead friend's voice on the air, so the game kept only that one. A tape gave "heard the dead on the
  radio" (-8) instead of "their voice again" (+5), "their voice, too soon" (-6) or "that voice again" (-3), and the last two could
  raise an error. For modders: the tape's ThoughtDef is now PhobosRadio_HeardTheDeadOnTape.
- **The radar console says it needs no cable** (the owner tried to connect one with coax, 1 Dec 2026). Its description and the
  player guide now say it sees every working radar on its map by itself. Nothing in play changes.

### Changed

- **The radio hears jammers from D'thorga Framework's one list**: RadioJammer, WorldRadioJammer, RadarJamField and their three
  registrations are gone; radios and radars read the jammers of the one list of emitters, where the radio jamming pod now
  registers. A pod over a map is read from the map's list, kept up to a second, where it was read at each noise snapshot (itself
  about once a second). For modders: nothing else in play changes.
- **The radio's lines on the world map are drawn by D'thorga Framework's world map kit** (GAT1, 6 Dec 2026): its arcs and rings moved
  there, drawn exactly as before; then (GAT3, slice 7) the rings of senders a telescope has found, data going up to satellites and between them, a home radar's ring, a selected place's radio ring, and a convoy's radio horizon ring. Nothing in play changes.
- **The radar sum moved into D'thorga Framework** (GAT6, 6 Dec 2026): radars, other factions' stations and the SAM batteries ask
  the Framework's copy now, which gives every figure as before. Nothing in play changes.
- **Five more telescope achievements have badges of their own** (the owner's picks, 5 Dec 2026), with Vanilla Achievements
  Expanded: Chemistry between the stars, It was the oven, A valley that listens, Time from dead stars and Somebody is out there,
  in the same round night-sky badge as Somewhere else entirely. They showed the telescope window's buttons. Nothing else in play
  changes.
- **Two settings rows in the README use the window's own words** (5 Dec 2026): "How much of the maths to show" (it said Display
  mode) and "In touch with home mood for colonists whose radio reaches a base station". A check now fails while the README
  leaves out a setting the window shows. Nothing in play changes.
- **A new picture, and scenes at the top of seven guide chapters** (the owner's picks, 5 Dec 2026): a colonist calling on a
  hand-held beside an old truck at sunset, and painted scenes for care letters and tapes, talking on the radio, HF, radar,
  telescopes and mail. Nothing in play changes.
- **Eight kinds of letter have pictures of their own in the mail window** (the owner's picks, 5 Dec 2026): a picture, news, a town
  writes, somebody you know, a stranger, not for you, a letter home and a home report, where they had borrowed the sealed letter
  or the game's trade and letter pictures. From the road and a town's request keep theirs until better tries are drawn. With
  Vanilla Achievements Expanded, **Somewhere else entirely** shows a galaxy of its own. Nothing else in play changes.
- **The README opens with the mod's picture** (the player docs refresh, 5 Dec 2026), the one the game's mod list shows.
  Nothing in play changes.
- **The README is a third shorter, and lists every setting** (the player docs refresh, 5 Dec 2026). The version history is gone from
  its gotchas, figures and settings, and what the mod adds is one line for each of the twelve guide chapters, with care letters,
  tapes and friends by letter first. Fifteen settings it had missed now have rows, among them "Radio terminals make radio noise",
  "Research together with friendly towns" and the air defence and orbit settings. Nothing in play changes.
- **The all-mode transceiver stays an uncommon, dearer upgrade for the VHF desk** (the owner confirmed it on 30 Nov 2026, as
  built in 0.89.0). Nothing in play changes.
- **The art and sound records no longer ship in the mod's folder** (the owner's choice of 23 Nov 2026, in the docs rewrite).
  The notes saying how each picture and sound was made moved to the repository's assets folder, so installing the mod no longer
  copies them into the game's Mods folder; the next install leaves the old copies in its backup. Nothing a player sees changes.
- **The exporters' records no longer ship in the mod's folder either** (the owner's word of 23 Nov 2026). The notes saying
  what each picture was cut from moved beside the art records, in the repository's assets folder; nothing a player sees
  changes.
- **The README is slimmer**: what the mod needs, its real gotchas, what it adds with its figures, its settings and links; the
  notes for modders, the dev actions and the checks done are on the repository's modders' page for the radio. The Workshop
  draft now says it needs D'thorga Framework, as it has since 0.4.0, and names the upgrades. Nothing in play changes.

### Dependencies

- **The game's mod list opens D'thorga Framework's Steam page when the Framework is missing**, instead of GitHub, and Steam lists the
  Framework under Required items from the next upload. Nothing changes in play.

### Balance

- **Manpacks and the slow-scan camera kit stack to ten** (the owner's list of 8 Dec 2026): the HF manpack, the satellite manpack
  and the slow-scan camera kit were one to a stack, so a store of them filled a shelf a set at a time. A manpack is taken off its stack
  when a colonist puts it on, as a hand-held is.

### Added

- **Hand-held radios, manpacks and the slow-scan camera kit can be made four at a time** (the owner's list of 8 Dec 2026): each has a
  second bill, x4, for four times the work and the cost, the game's own way of making a batch.
- **Radio awards go on the QSL wall** (the owner's list of 8 Dec 2026: the walls did not take awards): the bureau now posts each award
  and contest certificate on paper, which a QSL wall holds beside the cards, shows in its slot and lends out to read for a small
  lift in mood. The QSL wall is the game's bookcase, which holds only books, so the framed certificate could never go on it.
- **Framed award certificates and framed SSTV pictures hang on a wall** (the same list), as the game's wall lamp does, instead of
  standing on the floor. One already placed stays where it is; moved again, it needs a wall.

### Save compatibility

- **Awards come on paper, not framed**: a framed certificate already in a colony stays as it is. For modders: the new ThingDef is
  PhobosRadio_AwardPaper (class QslAwardBook), with the thought PhobosRadio_ReadAward.

## [0.322.0] - 2026-12-07 - Draft

### Added

- **A town's doctor may write to yours for advice**, sending a patient's readings. Send our advice teaches your doctor from the case,
  and the town writes later of how the patient fared: goodwill if they lived.

## [0.321.0] - 2026-12-07 - Draft

### Added

- **A town whose raid you beat may ask for its people back**, the prisoners you hold: for silver, for goodwill, or one for one where it
  holds one of yours. They walk out the game's own way; the raid itself is never changed.

## [0.320.0] - 2026-12-07 - Draft

### Added

- **A town may write to hire your vehicles**: a haul or work on site, with its time and pay, as D'thorga Framework's vehicle contracts
  offer. Yes takes the work and No turns it down. It needs Framework 0.531.0 and its vehicles part.

## [0.319.1] - 2026-12-07 - Draft

### Fixed

- **A notice's We will look makes the quest it names**: somebody missing, a stash or a camp. With Odyssey on, it made one of the
  traders' quests of any kind instead.

## [0.319.0] - 2026-12-07 - Draft

### Added

- **A town may ask you to a fair, or to the funeral of a pen pal of yours**, as it asks you to a feast. We will come is now a promise
  in your ledger, kept when a caravan of yours is at the town on the day.

## [0.318.0] - 2026-12-07 - Draft

### Added

- **A friendly town may post a notice**: somebody missing, goods lost on the road, or outlaws wanted. We will look makes it a quest
  you go to as any other, and the town thanks you when it ends well.

## [0.317.0] - 2026-12-07 - Draft

### Added

- **A town may offer an apprenticeship**: a city offers to teach one of yours a trade while your caravan stays there, for up to a
  season, and a village asks to send a youngster to you, coming with friendly visitors.

## [0.316.0] - 2026-12-07 - Draft

### Fixed

- **A letter's signature and postmarks show on dark paper** (the owner, 7 Dec 2026; docs/development/readable-colours.md): they were
  always drawn in dark inks, and all but vanished on the tribes' hide and on the glossy stock of spacer and Fallen Empire towns. Each
  of the five papers now signs and stamps in inks of its own that read on it. A stamp's face in its people's colour is darkened or
  lightened only as far as its value needs to be read, and the red mark on a band-hours letter shows on hide.

### Changed

- **The satellite planner says when a place is covered all day already** (the owner, 7 Dec 2026, over Amber Anchorage, which a
  geostationary satellite covers all day): it names the satellite that never sets there, each launch window also gives the hours the
  new satellite would cover by itself, and when every window covers the same, they are ranked by those hours. Choose the best
  heading picks by them too.

## [0.315.0] - 2026-12-07 - Draft

### Added

- **A town sends a market circular when asked**, best every 7 days by itself: where your goods fetch most and where things are
  cheapest among the towns it trades with. Their prices go into Compare prices too.

## [0.314.0] - 2026-12-07 - Draft

### Added

- **Your radars and jammers write their own reports**, in a quiet Machines folder: a radar's day and a jammer's week, in figures with a
  small bar graph on the paper.

## [0.313.0] - 2026-12-07 - Draft

### Added

- **A list goes ahead of a caravan or drop pods to another of your homes**: who and what is coming, and by when. The home that expects it
  hopes while it waits, and the promise is kept when they arrive.

## [0.312.0] - 2026-12-07 - Draft

### Added

- **A friendly town your jammers drown writes to say so**, when its faction is first warned of. Answer with a promise of quiet that
  every hour checks, your best talker's explanation, or the nearest clear place in the band where spot jammers leave one.

## [0.311.0] - 2026-12-07 - Draft

### Added

- **A letter's journey shows where jamming slowed it**: a hop by HF that jamming slowed has a red stripe on the strip, with how much it
  raised the noise, and its way on the map is broken with a small red cross. Needs D'thorga Framework 0.529.0.

## [0.310.0] - 2026-12-07 - Draft

### Added

- **A direction-finding fix is written down in your mail**: what, where, on what band, when, and how far the spot may be off, so it
  outlasts the evening. It can be sent on to a friendly town near the place.

## [0.309.0] - 2026-12-07 - Draft

### Added

- **A trusted town with a radar sends you its picture**: once a day, what flies near it beyond your own reach shows on your world map
  and scope, placed to about a tile and named as its report, until it goes stale. A home with no radar has it too.

## [0.308.0] - 2026-12-07 - Draft

### Added

- **Send a radar report**: what your radars followed in the last three days, to a town or to another of your homes, as it stood when
  sent. A town near you is glad of word of hostile ones; a home with no radar has the picture.

## [0.307.0] - 2026-12-07 - Draft

### Added

- **A town short of satellite time may ask you to put one over it**: while you have a silo, a town you order mail from may write. Launch
  a satellite that passes over it within 60 days and it pays 500 silver toward the launch and holds your mail from then on.

## [0.306.0] - 2026-12-07 - Draft

### Added

- **The weather chart comes by HF, and a friendly town upwind sends its readings**: either helps your weather forecast see further,
  and a home with an HF station that hears a chart has a forecast even with no instruments of its own.
- **A frost your forecast sees coming is passed on by radio to the friendly towns downwind**: once a season each, it may save a town's
  crop, a good year it remembers.

## [0.305.0] - 2026-12-07 - Draft

### Added

- **Ask a town with HF for a signal report**: their operator listens for you through a day and writes how you came in, hour by hour,
  when you were best and what would help, all read from the real link between your stations and theirs.

## [0.304.0] - 2026-12-07 - Draft

### Added

- **A round letter goes round your homes**: once a season, with two or more homes on the air, the home the others report to starts a
  letter that goes from home to home. Each adds a line about itself from its own news, everyone there reads it, and it comes back whole.

## [0.303.0] - 2026-12-07 - Draft

### Added

- **A home asks another for a doctor**: a home with sick or wounded colonists and nobody who can tend them writes to the nearest of your
  homes that has a doctor. Send our doctor says who would go and how they feel about it, and opens the caravan window with them chosen;
  Not now answers it too.

## [0.302.0] - 2026-12-07 - Draft

### Added

- **A game by mail**: on a friend's letter, Play a game by mail sends a first move with the next one. Every letter then carries a move each
  way and says where the game stands; each is a little recreation for whoever reads it and brings the two closer. After 12 moves, about a
  season, whoever is ahead has won.

### Dependencies

- Needs D'thorga Framework 0.527.0, for the game's rule.

## [0.301.0] - 2026-12-07 - Draft

### Added

- **News of a life goes by letter**: when one of yours has a baby, marries or dies at a home with a station, whoever there knew them best
  writes to the partner, family and friends they have at your other homes. A birth or a wedding cheers those who read it; two or more
  who read of a death together grieve with company, while the game's own grief is unchanged.

### Compatibility and limits

- For modders: three postfixes, on MarriageCeremonyUtility.Married, PregnancyUtility.ApplyBirthOutcome and Pawn.Kill. Each only reads
  who it happened to and writes letters; the death one returns at once for anyone not of the colony.

## [0.300.0] - 2026-12-07 - Draft

The nuclear pulse on the map and in the region (the owner's cards of 7 Dec 2026). No setting is new. Needs D'thorga Framework 0.526.0.

### Added

- **A nuclear blast on the map knocks radios off the air for a while, and nothing is broken** (docs/development/nuclear-pulse-and-radio.md,
  PU1, PU5 and PU20; the owner: "outcomes that disable things temporarily"). Stations, amplifiers, radars and jammers are tripped by
  odds from 95% at the blast to 50% at the map's far side, running vehicles' radios by 57% to 30%, hand-helds by 14% to 8%. A letter
  lists what went off, why and how it comes back. Every figure is authored.
- **A colonist on radio watch resets a tripped set in a quarter of an hour, or it comes back by itself within a day** (PU2, the owner's
  card 1). A hand-held's carrier switches it on again within the hour. One pair of hands: one front panel.
- **Unplug antennas, and Unplug every antenna, on every station** (PU3): an unplugged station is off the air and safe from the pulse,
  until plugged back in. Both buttons borrow our coax pictures until their own are drawn.
- **The game's EMP knocks radios off the air the same way, once** (PU7): the missile mod's tactical warheads, an EMP grenade or shell.
- **Towns near a large nuclear blast fall silent for one to four days, and come back** (PU12 and PU13; card 4): within a quarter of its
  darkened sky. A town you share research or mail with is silenced too, three days at most. It is mended as any other silence. Towns
  further off remember the flash in their past.
- **Relay masts and relay posts near a large blast are knocked out for a day** (PU17): calls and data do not pass through them until
  they are back, or a caravan there uses Reset the relay.
- **The over-the-horizon radar sees less under a darkened sky** (PU8, owed since 0.276.0): its beam takes the sky's added loss
  out and back.
- For testing, the dev menu's Nuclear pulse here (radios only). Nuclear sky blackout over this home now knocks out towns and relays too.
  For modders: RadioPulse, and IRadioPulseTaker for things a burst reaches beyond buildings and colonists.

### Save compatibility

- Safe to add to a running colony. What is off the air and what is unplugged is saved; removing the mod leaves entries the game drops.

## [0.282.0] - 2026-12-07 - Draft

### Added

- **Soil and seed by post**: with D'thorga Farming, a town's news can be answered with our soil readings, written up by our best
  grower, making the town's next good harvest likelier for a season; when it comes the town has a good year and gives goodwill. A
  town on rich land that knows us can be asked for its growers' advice, which makes our fields in care give a little more for a season.

### Dependencies

- Needs D'thorga Framework 0.515.0. The replies appear only with D'thorga Farming's field care on, and need nothing else.

## [0.281.0] - 2026-12-07 - Draft

### Added

- **What our mail did, as a picture**: from the Sent tab, what was sent by kind on the left and what came of it on the right (goodwill,
  mood, favours, skill learnt, silver and the rest), joined by bands, for this season, this year or all that is kept.

### Dependencies

- Needs D'thorga Framework 0.513.0, for the picture.

## [0.280.0] - 2026-12-07 - Draft

### Added

- **A town's sheet**: everything known of a town in one window, with its land, its radios, how far along it is saving, its fighters,
  where it stands with you, what it has and lacks by its last price list, and its years. Town sheet opens it from a town's letter, from
  a town chosen on the Ties map, and from a tie's story.

## [0.279.0] - 2026-12-07 - Draft

### Added

- **A letter's way drawn as a strip**: How it came shows each hop in its way's colour, as long as it took, with its hours inside and
  the place it reached under its end; time spent waiting for a satellite's pass or an opening on the band is drawn pale. In words is a
  click away.

### Dependencies

- Needs D'thorga Framework 0.512.0, for the strip.

### Save compatibility

- A postmark now keeps how long its letter waited before it left. Letters already kept show no wait.

## [0.278.0] - 2026-12-07 - Draft

### Added

- **Play the seasons back in the Ties tab**: a slider under its head goes back a season at a time to the first letter kept, and Play
  steps through them. The map and the ring show the ties as they stood then, appearing, widening and going faint.

### Dependencies

- Needs D'thorga Framework 0.511.0, for the seasons.

## [0.277.0] - 2026-12-07 - Draft

### Added

- **A tie's story under the Ties list**: click a row to see every letter kept between them on a strip of time, theirs above and
  yours below, how close they have come, what the next stage would give, and what came of the latest letters.

## [0.276.0] - 2026-12-07 - Draft

The nuclear sky, slice 1 (the owner's cards of 7 Dec 2026). No setting is new. Needs D'thorga Framework 0.510.0.

### Added

- **A large nuclear blast darkens the sky for HF for some hours** (docs/development/nuclear-pulse-and-radio.md, PU8, PU15, PU16 and
  PU18; the owner chose the sky first, a loss that grows and fades, and honest strength). HF by the sky through up to 400 km round Dubs
  Rimatomics' high-yield strike, or 800 km round the missile mod's extinction-class warhead, takes an added loss, worst on the low bands
  (by the inverse square of the frequency), fading over hours: 20 m comes back after about 1 to 5 hours, 80 m after about 7 to 13.
  Calls, mail and data weaken before they fail, and mail waits where it is held and goes on as the sky clears, its line saying why.
  The HF bands tab says when this station's lowest and highest bands come back, the world map's rose shrinks with it, and a letter
  names the place. Nothing is broken and nothing is lost. Small nukes leave the sky alone. Every figure is authored, after Glasstone
  and Dolan (1977). For testing, the dev menu's Nuclear sky blackout over this home. For modders: SkyAbsorptionRule and NuclearSky.

## [0.275.0] - 2026-12-07 - Draft

### Added

- **The Ties tab shows its people as a ring too**: As a ring puts everybody who writes round a circle, grouped by the home or town they
  are at, with their portraits and a line for each tie. Hover over one to see only their lines; a click finds their place on the map.

### Dependencies

- Needs D'thorga Framework 0.509.0, for the ring.

## [0.274.0] - 2026-12-07 - Draft

### Added

- **A Ties tab in Mail and data shows who is tied to whom**: the map draws a line for every friend by letter, sweetheart, frenemy,
  counsellor, research partner, trusted town and pair of your homes, coloured by kind and wider the closer they are. Click a place to
  see its ties; ties that cannot be drawn yet are listed faint, with why.

## [0.273.0] - 2026-12-07 - Draft

### Added

- **Send a set answers a town whose radio broke**: it promises a set of the kind that broke within 15 days, kept when one comes to
  the town by caravan, drop pod or gift, which puts it up at once.

### Changed

- **A city's doctors and counsellors are better, a village's worse**: three levels better in a city, one in a large town, one worse
  in a village, in the advice and the counsellor's answers they send.
- **A town's news reads its year**: after a hard one (a storm, a raid, a fire or a strike in its past this year or last), land a
  grade better than the poorest is short of food too; rich land after a good trading year says so.

## [0.272.0] - 2026-12-07 - Draft

### Added

- **A town keeps its word too**: when you keep a promise of goods to a town that knows you, it writes to thank you and promises 100
  silver within 10 days, which comes by drop pod. A town that falls, turns on you, or now and then simply cannot, breaks it.
- **Not now and Make do answer another home's report**: an honest no costs a small mood there now (-1 for 2 days) and no broken
  promise later; Make do has whoever here knows the work best teach their best, as experience in it.

### Dependencies

- Needs D'thorga Framework 0.508.0, for a town's promise to grow the town's own trust.

## [0.271.0] - 2026-12-07 - Draft

### Added

- **Four more letters have replies that do something** ("Replies by kind" in radio-mail-answers.md): Hold this for us keeps a town's
  prices 3% kinder for 10 days; Thank the teacher cheers whoever recorded a lesson; Tell them how it went brings a counsellor closer, so
  their next answer is better; Send something with the next one sends a small thing to a pen friend, who thanks you for it.

## [0.270.0] - 2026-12-07 - Draft

### Changed

- **Doctors', counsellors' and friends' letters show what came of them as figures** (MA11 and MA12 of radio-mail-answers.md): a doctor's
  advice shows its level and days; how far two trust each other is a result rather than a note; a friend's gift, and once a letter is read
  or heard, the mood, opinion, hours less in a coma or breakthrough it gave are added under it.

## [0.269.0] - 2026-12-07 - Draft

Towns that write truly, and answers that change them (MA17 to MA20 of radio-mail-answers.md, in the development records; the owner's
go-ahead of 7 Dec 2026 for slices 2 to 4). No setting is new.

### Added

- **A town that has had your mail writes of what really happens to it**: a storm that took its mast, a set it bought, new owners. It is the
  same event its card and the map show, and it arrives as its news. A town at war with you, or whose people do not talk, does not write.
- **Answers that change a town**, on its letter that something broke while it is still silent: Talk them through the repair (your best
  builder whose station reaches them, for an hour on the radio, and it is back within the day), and Send silver toward it (100 silver from
  your stores, to the repair first and then to what they save for).
- **A town's size shapes its post**: a city answers in about six tenths of the usual time, a village in about one and a half times; a gift
  counts twice in a village and half in a city.
- **The land shapes what a town says**: on the poorest land it is short of food, which Send what is short can answer with pemmican; on the
  richest it has food to spare.

### Compatibility and limits

- Not built from this slice's rows: soil and seed by post (MA21), which waits on D'thorga Farming's side, and a weakened town's letter (MA22),
  since the towns a beaten raid weakens are nearly always at war with you; both are in the record.

## [0.268.0] - 2026-12-07 - Draft

Promises and trust by mail (MA13, MA14 and MA15 of radio-mail-answers.md, in the development records; the owner's go-ahead of 7 Dec 2026 for
slices 2 to 4). One setting is new, in D'thorga Framework's Mail section: "Promises by mail can be
broken" (on). D'thorga Framework 0.507.0 keeps the ties and the promises.

### Added

- **Replies that promise**: Send what is short, to a town's news (some of what it is short of, worth about 200 silver, within 15 days;
  kept when as many come to it by caravan, drop pod or gift, and then its people think better of you, +3 goodwill); It is coming, to
  another home's report (what it asked for, within 15 days; kept once its stores hold as many, and a caravan is made ready with the
  first of it); and Promise a visit, to a letter from another home (kept once anybody now here stands there). The sheet shows each
  promise and its day. Hopes rise at a home of yours when a promise to it is read out there; kept, they are glad, and the two places grow
  closer; broken, they are let down, and trust falls a stage. Open promises show in Under way with the time left.
- **Towns come to trust you by your letters**: each exchange a town answers, and each promise kept, brings it closer, and a long
  silence lets it fade. Known, its answers come a fifth sooner; familiar, it sends its news now and then without being asked; trusted,
  it sends word at once of raiders setting out near it, and holds your mail whatever its people think of you; close, a small favour in
  its prices (3% better, buying and selling, at that town only). A town's card shows how far it trusts you and what that gives.
- **Two homes close by their letters** (trusted or more) feel each letter between them as dearly as those with family there.

### For modders

- A town's trust raid warning holds a storyteller raid only for the warning, as an ally's does: its kind, size and way in stay the
  storyteller's. The price favour is a postfix on Settlement.TradePriceImprovementOffsetForPlayer, so the trade window, trade by radio
  and gifts all show it.

## [0.267.0] - 2026-12-07 - Draft

Answer opens a reply sheet (MA8, MA9, MA10 and MA16 of radio-mail-answers.md, in the development records; the owner's go-ahead of 7 Dec 2026
for slices 2 to 4). No setting is new; D'thorga Framework 0.506.0 gives the sheet.

### Added

- **Answer opens a sheet of replies that fit the letter**, each sent with one press: Good wishes to a town's news, Ask after each
  neighbour the news names, Write on to a town's answer, and Good news to a letter from another of your homes. Each shows its size,
  how long its answer would take, what it costs, and what may come of it, from the same figures the result is given by. Write a letter
  instead opens the page to write on, as Answer did; a letter with no replies still opens it at once.
- **A reply knows which letter it answers**: Sent says so ("in answer to ...").
- **For modders: a reply that sends a piece, in XML alone** (RadioReplySends with RadioReplyExtension): what it sends, to the writer or
  to each neighbour a news letter names, and which writers it fits. The four above are written that way. A news letter keeps the
  neighbours, the weakened town and the goods it named as data.

### Fixed

- **The changelog's 0.265.1 entry has its heading back**: it was lost when 0.266.0 was written.

## [0.266.0] - 2026-12-07 - Draft

What came of a letter, as figures, and a Sent tab (MA11, MA12, MA40 to MA44 and MA67 of radio-mail-answers.md, in the development records;
the owner's choice of 7 Dec 2026: results and Sent after the faults). No setting is new; D'thorga
Framework 0.505.0 keeps the results and the records.

### Added

- **What came of a letter is listed under it**: goodwill a town's answer brings, the mood a letter between homes gave (how many people at
  which home, how much, for how long), the goodwill and favours an answer to one of the world's letters brought, and silver paid with it.
  Each line has a small mark of its kind. Something that comes of a letter after it was read puts a green dot beside it in the list.
- **The Sent tab**: every piece this home sent that is done, newest first, as Answered, Arrived, Lost or Called back, with when it went
  and came, the way it took, and what came of it. Show the answer opens the letter that answered it. Sent is kept among the letters
  kept, three pieces to a letter, and the oldest go before any letter does.
- **For modders: a piece knows which letter it answers** (SatelliteMailItem.answers), and Sent keeps it, for the replies to come.

### Changed

- **A town's thanks for a letter and the cheer a letter between homes brings are figures under it now**, not a line of words in its note.

## [0.265.1] - 2026-12-07 - Draft

The faults in the mail the owner's pictures showed (MA1 to MA7 of radio-mail-answers.md, in the development records; the owner's choice of
7 Dec 2026: the faults first). No setting is new; D'thorga Framework 0.504.1 carries its share.

### Fixed

- **A town's news names its neighbours by kind and where, with no empty brackets** (MA1): "Our trader () has most of this" and
  "Toxo (), Orange Bringa ()" showed the trader's own label, which the game leaves empty for every settlement's trader. The trader line
  has no brackets now, and a neighbour reads "Toxo (a village, 120 km south)": its kind of town, and how far and which way from the town
  that writes. A town of no known kind is given by where alone.
- **"Short of fighters since a raid of theirs"** (MA4): the line read "short of fighters: A raid", because the game's text writer starts
  a sentence after every colon. The line has no colon now.
- **Days, sums and counts in a letter are in its ink** (MA2): the game colours them pale blue for its dark windows, which on paper was
  hard to read. Bold stays. Letters already in a save are shown the same way.
- **A letter's heading stays put** (MA3): the sender, stamp and subject were inside the scrolled part, which was taller than its
  letter, so even a short letter scrolled its heading away. Only the words below it scroll now, and a letter that fits does not.
- **The Mail map from a home in orbit shows the towns nearest the ground below** (MA6): every town on the ground counted as infinitely
  far, so the twelve shown were whichever came first. The Write list and the list of places measure the same way. On the ground
  nothing changes.
- **A home in the Write list is named with a capital** (MA7), as the list of letters names it: a place the game names itself, such as
  "lump of compacted machinery", showed a small first letter.

## [0.265.0] - 2026-12-07 - Draft

The calls window from a hand-held (MC8's hand-held way in, radio-menus-clear.md in the development records; step 7 of the 6 Dec 2026
handoff). No setting is new.

### Added

- **The Radio calls window opens from a hand-held**: **Open the calls window** at the foot of a colonist's Radio calls menu. That colonist
  calls from where they stand, carrying on with their work, through the station their radio reaches, as the menu's own lines do; the
  window says which station, or why none can carry a call. A card's **Call** gives the hand-held's own line for it. Who calls is their
  radio's colonist: to have someone else call, open it from their radio or from a station.

### Changed

- **The hand-held's faction list and the window read one list**, so the two never differ. Nothing in play changes.

## [0.264.0] - 2026-12-07 - Draft

Radio from a home in orbit, slice 6 (OH9 of the owner's round of 6 Dec 2026: radio-from-orbit.md in the development records).
No setting is new.

### Added

- **Contests from orbit** (the owner's "go ahead with OH9"): a new contest, the **Sky Pass Contest**, runs on VHF and UHF for a day.
  A home in orbit works the towns below it, in its sight (with homes circling, during its passes), for points and named places as in
  the HF contests. It is announced only while you have a home in orbit with a station on VHF or UHF, so a colony on the ground sees
  no new contest.

### Changed

- **A contest is announced only when a home could enter it**: before, any HF station let every contest in; now an HF contest needs a
  station on its bands at a home on the ground. From orbit, an HF contest says why it cannot be worked: HF calls bounce off the sky
  beneath the station.

## [0.263.0] - 2026-12-07 - Draft

The follower jammer (JAM4, slice 19 in radio-jammers.md, in the development records), on the owner's card "Direction finding, then the
follower" of 6 Dec 2026. No setting is new.

### Added

- **A band jammer can follow a pirate or propaganda station**: fit the new **follower's receiver** upgrade (after the spot exciter;
  software radio research) and press **Follow** under the jammer at the console (key F). Between bursts it listens across the bands you
  picked for it, and puts its spot on the first such station it hears on the air there, once an hour, moving the spot when the station
  moves. A message says so. With nobody on the air it keeps its spot where it was. It listens whether it is sending or on standby, as
  long as it has power. It follows only the pirate and propaganda stations for now: raiders' radios have no channel of their own yet.

## [0.262.0] - 2026-12-06 - Draft

Direction finding (EW12 in electronic-warfare.md, slice 5 there, in the development records), on the owner's card "Direction finding,
then the follower" of 6 Dec 2026. No setting is new. Needs D'thorga Framework 0.503.0 for its mount.

### Added

- **A direction-finding set for vehicles, boats and aircraft**: a fitting for the new direction finder mount, made with software radio
  research. Switch it on with its load's switch. It only listens, so nothing hears it. It takes a bearing to every other transmitter in
  reach: on a map, the radios, radars and jammers of other people; over the world, enemy radar sites you have not found yet. **Two
  bearings that cross well fix the sender**: from two vehicles, or one vehicle that has moved. On a map the fog lifts round where the
  lines cross, with a message; over the world the site shows on the world map. A selected vehicle draws its bearings as orange lines.
  Each bearing is a few degrees out, so the crossing can be too. The station's own set waits for its picture.

## [0.261.0] - 2026-12-06 - Draft

Radio from a home in orbit, slice 5 (OH6 of the owner's round of 6 Dec 2026: radio-from-orbit.md in the development records).
**One setting is new**: Homes in orbit circle the planet, on by default.

### Added

- **A home in orbit circles the planet** (the owner's "go ahead with OH10 and OH6"; setting **Homes in orbit circle the planet**, in
  the Satellites section of the Radio Framework's settings and on its page of the setup wizard, on by default): it goes round as a
  satellite does, once a lap at the satellites' lap setting, so it talks with the ground only while it passes over. Mail, calls, faction
  calls and convoys wait for a pass, as the real space station's contacts do, and a station that does not follow the Doppler shift
  loses some of the signal low in the sky. Its inspect pane says what it is over now and when it next passes over your home. Off, it
  stays over the place it parked, as before. The world map still draws it where it parked.
- **The setup wizard's Radio page shows again** with the new setting.

## [0.260.0] - 2026-12-06 - Draft

Radio from a home in orbit, slice 4 (OH10 of the owner's round of 6 Dec 2026: radio-from-orbit.md in the development records).
No setting is new.

### Added

- **Dishes and beams reach a home in orbit** (the owner's "go ahead with OH10"): a backbone dish on the ground links with one in a home in
  orbit while each is in the other's sky (troposcatter still needs air at both ends), a link dish can be aimed at it, and a Yagi hears
  and calls it. Each points toward the ground beneath the home in orbit.
- **A jammer in orbit drowns the towns below it**: every town in its sight, on the bands above HF, which the ionosphere screens from it
  most hours.
- **Pirate stations broadcast up to a home in orbit above them** on 2 m, straight up, rather than on HF.
- **A place in orbit is named by the ground beneath it**: "in orbit above Hollow Creek", or "in orbit, over 60 km north of Hollow
  Creek", where distances and places are written out.

## [0.259.0] - 2026-12-06 - Draft

The last pieces owed from slices 11 and 12 (radar-on-the-move.md and aircraft-countermeasures.md, in the development records), on the
owner's card "Now" of 6 Dec 2026. onwards). No setting is new; one setting's description says more.

### Added

- **Other factions send an aircraft to look where they heard your radar**: when an enemy radar site first hears one of your vehicles'
  radars, its faction sends an aircraft out to that spot and home again, and the message says so. It shows on your radars as any
  flight does. If the vehicle is still within 2 tiles of the spot when it gets there, it is found, and their missile sites stay ready
  for it for another 6 hours. It never attacks. The description of Other factions hear our carried radars says so.
- **Chaff shows on the radar scope**: a chaff cloud over your map shows on the scope's colony scale as a patch of flickering
  speckles, as wide as the cloud and fading as it thins, while a radar of the map works and, where one is jammed, within its reach
  through the jamming. With D'thorga Framework 0.502.0 or later.

## [0.258.0] - 2026-12-06 - Draft

Radio from a home in orbit, slice 3 (OH3 and OH5 of the owner's round of 6 Dec 2026: radio-from-orbit.md in the development records).
No setting is new.

### Added

- **Mail satellites serve a home in orbit** (the owner's "go ahead with OH3 + OH5"): a home up there passes mail to and from your
  satellites while the straight line between them clears the planet and its air, as the real space station's mail goes by relay
  satellites. A geostationary one stays in view of it most of each lap, so its mail barely waits; a low one comes by now and then. The
  passes window, a satellite's inspect text, the planner's needs and cover, and a space telescope's tapes all count a home in orbit now.
- **A home in orbit holds the colony's mail by itself**: with a working station it is one of the places that hold mail, for every
  home and town in sight below it, without being one of the three you choose. The places list says so, and its Remove button stays,
  greyed out, saying why.

### Fixed

- **HF links worked out as if a satellite stood overhead had let every HF band through to orbit since 0.251.0**: the fixed limit
  stands there again, as before that version.

## [0.257.0] - 2026-12-06 - Draft

The pieces still owed from slices 11 and 12 (radar-on-the-move.md and aircraft-countermeasures.md, in the development records), on the
owner's card "Now" of 6 Dec 2026. onwards). No setting is new.

### Added

- **A vehicle's own radar shows on the world map**: what an aircraft's radar, an early-warning dome or a ground surveillance mast sees is
  marked there as a home's radar contacts are, labelled and clickable. Selected, a contact's pane says which vehicle sees it, with
  follow and that vehicle's scope.
- **A vehicle's own radar picture comes home over its radios**: wherever its radios reach a home's station, through relays, the home's
  scope and world map show what it sees, said to be seen by that vehicle. With data links following the signal, it comes as often as
  that way carries a whole picture.

### Fixed

- **A convoy's raised radar mast is heard by other factions**, as an aircraft's radar is: only those on a map and in flight were.

## [0.256.0] - 2026-12-06 - Draft

The satellite planner's owed needs (SPL6 in satellite-planner.md, in the development records), on the owner's card "Now" of 6 Dec
2026. No setting is new.

### Added

- **The planner's Needs lists towns, aircraft and radio telescopes**: towns you order mail from with no ground link, and your aircraft
  in flight, count the hours one satellite sees both them and home; a planned place on another faction's town counts the same way.
  Each radio telescope in orbit shows the hours it passes over a home or a ground station, and is marked short only when its memory
  would fill first.

## [0.255.0] - 2026-12-06 - Draft

Letters to friends that were never written (PG14 in radio-pocket-computers.md, in the development records), on the owner's answers of
6 Dec 2026: the owner's colony had 37 friendships by letter and one letter between them.
No setting is new.

### Fixed

- **Letters to friends are written at any table** (the owner's card: "at any table or desk"): a colonist sits on a chair at a table,
  as for a meal, or at a radio desk if that is nearer. Only a radio desk with a free seat would do before, and none was free.
- **Two who never write lose touch**: where one of ours leaves a letter unwritten for 20 days, the friendship ends with a line in the
  station's Log, so it no longer fills a place another could have. Never while the writer is away from home; notes between colonists
  who dislike each other never end this way.
- **One person out in the world has two of ours writing to them at most**, where ten had begun with one. Friendships already begun
  are kept.
- **Our own people are never strangers in the mail**: letters from colonists, from the road and from our vehicles no longer carry
  the stranger mark. Somebody you blocked stays blocked.

### Save compatibility

- Safe on a colony under way. A friendship from before this version that nobody writes to has 20 days from the first hour it is
  loaded before it is lost.

## [0.254.0] - 2026-12-06 - Draft

Radio menus made clear, slice 3 (MC6 and MC8 of radio-menus-clear.md in the development records). to
1994). No setting is new.

### Added

- **The Radio calls window** (MC8, the owner's card "a short menu and a window"): a station's **Radio calls** button, or **Open the
  calls window** at the foot of its right-click. The station's front panel with the HF bands as pips lit while open; a world map with a
  line to each faction in reach in the colour of how good it is; what is on the air now; and every faction in three groups, in reach,
  hostile and in reach, and out of reach with the reason first, under the shared search and order bar. Choose who calls at its foot;
  Call sends them to that station. It does not pause the game, and stays open while you play.
- **On the air now** (MC6): the rare station, the DX expedition, the contest and the ships overhead in one place, as cards with the time
  each has left, and their Call or Hail button.

### Fixed

- **The short menu's On the air now no longer counts an expedition or a contest only announced**: it showed "this station has no HF" at
  a station without HF before anything was on the air.

### Changed

- **The station's "Call a faction..." menu and the calls window read one list**, so they never differ. For modders: CallBook (Services)
  gives a desk's rows; FactionCallText.Unreached now takes its reasons from CallBook.WhyNot. MailMap's legend can be replaced, and a line
  may have no icon.

## [0.253.0] - 2026-12-06 - Draft

Location Matters, rows LM4 and LM5 (location-matters-lessons.md in the development records), with D'thorga Framework 0.498.0, on the
owner's "Go with your leans". No setting is new.

### Added

- **Missiles that hit a raid on its way in weaken its town** (LM4): each raider shot down is a loss for the town it set out from, and
  takes from that town's radio savings like any other. A raid that turns back says in its letter which town will feel it, once the
  raid was identified.
- **A weakened town is heard on the radio** (LM5): from six hours after its last loss, for two days, a town's own radio talks of the
  fighters who did not come back. A colony whose station reaches it, with somebody listening, hears about how many on a good line, or
  only a faint call on a poor one. A town with no radio says nothing.
- **Mail news names a weakened neighbour** (LM5): a town's news by mail says when a town near it is short of fighters, and for about
  how long.

## [0.252.0] - 2026-12-06 - Draft

Radio menus made clear, slice 2 (MC7, MC9, MC10, MC12 to MC15 of radio-menus-clear.md in the development records). No setting is new.

### Changed

- **Radio calls and a station's right-click open a short menu** (MC7, the owner's card "a short menu and a window"): Call a faction,
  On the air now, Hail a ship, Send a picture and, on the hand-held, Go on the air, each with its picture and opening its own list. A
  station adds At the desk, for a bounce, lessons, masterworks, tapes and code books. A line with nothing in it stays, greyed with why
  (the owner's rule of 6 Dec 2026: what is possible stays in view).
- **A faction's line is short, with the detail in its tooltip** (MC9): the faction, its settlement, the distance and the line, in the
  faction's own icon and colour; pointing at it gives the band, antenna, mode and the station that carries the call.
- **Faction lines come in an order a player can follow** (MC10): those who would talk first, then the hostile, each the better line
  first and then by name. Every faction out of reach is folded into one line, Out of reach (N), each with its reason.
- **Plain mode says "by satellite"** (MC12) where it named the satellite; Operator and Engineer name it as before.
- **Send a picture lists each place once** (MC13), the radio friend first.
- **Letters and tips name the new paths** (MC14): the rare station, the DX expedition and the contest say "On the air now"; ships say
  "Hail a ship"; tapes and code books say "At the desk"; an empty album says "Send a picture". The contest letter now names Radio calls
  too.
- **A station's buttons are in order of use** (MC15): Signal, the rare station's while it is on, Mail, Joint research, Sky map,
  Telescopes, Band places, Radar scope, Standing orders.

## [0.251.0] - 2026-12-06 - Draft

Radio from a home in orbit, slice 2 (OH4 of the owner's round of 6 Dec 2026: radio-from-orbit.md in the development records). No setting is new.

### Changed

- **HF to and from orbit follows the sky** (the owner's card: a live limit from the HF sky): in place of a fixed 12 MHz, an HF band
  reaches orbit only above the critical frequency of the layer where its path crosses it, read from the same HF tables as skywave
  for that place, season, hour and sunspots, and raised the lower the path runs over the horizon. So 20 m gets through at night and
  straight up by day but not low at midday, 10 m nearly always, and 40 m only on a quiet night, nearly overhead. A bounce off
  something in orbit must pass at both stations. Without the HF tables the fixed limit stands, as before.

## [0.250.1] - 2026-12-06 - Draft

A faction call goes out from the station that carries it (radio menus made clear, MC11). No
setting is new. The design is docs/development/radio-menus-clear.md.

### Fixed

- **A call to a faction no longer goes out on a station it cannot reach** (the owner's report of 5 Dec 2026, read in the code): a line
  could offer one station's band and antenna "through" another, and a desk's call could go out on an HF station across the map that
  nothing joined to it. A call now goes out from the desk or hand-held's own station, one in its room, or with the cross-band link any
  on the map, and its line names that station. Where only one it cannot pass to would reach, the line is greyed, saying so and what
  would let it (the cross-band link, or one room).

## [0.250.0] - 2026-12-06 - Draft

A second relay radio for a busy mast (the owner's decisions of 6 Dec 2026, "Build it now" and "Sharing parts when needed":
relay-mast-sharing.md in the development records). No setting is new.

### Added

- **A relay mast can take a second relay radio**: a caravan on its tile presses Fit a second relay radio (10 steel and 3 components
  for the radio, 10 steel and 2 components for the combiner, and a data modem besides where the mast sends data on). The mast then
  passes calls on twice the channels, 4 where it had 2. Both radios share its antenna through a combiner, so each sends at half
  its power and calls through the mast reach a little less far (3 dB, from Sinclair's VHF combiner sheets). The button stays,
  greyed out, once a mast has two, and the mast's own text says so. It shows nothing new on the mast's picture.

### Changed

- **A data relay at a mast with two radios takes a data modem for each**, and its button names the price.
- **Servicing a mast takes one component more for every two things fitted to it** (a data relay, a mailbox, a ground station, sky
  antennas, a second radio, each dish), where masts wear (the setting for mast wear, off by default), since there is more to see to.
  A mast with one fitting or none takes what it took before.

## [0.249.0] - 2026-12-06 - Draft

Radio from a home in orbit, slice 1 (OH1 and OH2 of the owner's round of 6 Dec 2026: radio-from-orbit.md in the development
records). No setting is new.

### Added

- **Mail works from a home in orbit** (the owner found "Mail works from the ground only" with the gravship up, 6 Dec 2026): a home
  in orbit sends and takes mail like one on the ground, by data radio down to the towns and homes in sight below (about 3,400 km of
  ground across, at the 5 degree elevation every link to orbit needs) and on through any place chosen to hold the colony's mail.
  Towns below write to it, it lists the colony's other homes and they list it, and home reports, printing, pen pals, joint
  research, news of towns and propaganda all reach it. Mail satellites and HF mail do not reach a home in orbit yet: its mail
  window says what does.
- **Enemies under a home in orbit can read its plain mail** (the owner's card), while the setting for raiders reading plain mail
  is on: a signal from orbit falls on everyone below, so code books matter more up there.

### Changed

- **One rule says which places could talk by radio at all**: on one layer of the world, any; between the ground and orbit, those
  inside the footprint of the one in orbit. Lists of the towns nearest a home in orbit now measure from the ground beneath it, so
  the towns under it come first, where Radio 0.247.2 put them last.

## [0.248.1] - 2026-12-06 - Draft

Buttons that vanished now stay, greyed out with their reason (the owner's rule of 6 Dec 2026: "Never hide what is possible unless
there's a strong reason for doing otherwise"). No setting is new. Needs D'thorga Framework 0.497.2.

### Fixed

- **Fit data relay no longer vanishes once a mast has one** (the owner thought the button was lost, 6 Dec 2026): it stays,
  greyed out, saying the mast sends data on already. Fit mailbox does the same, and Set up ground station says when the site is a
  ground station already, or that it needs research into satellites first.
- **More buttons stay in view, greyed out with why** (the owner's sweep of 6 Dec 2026): a station's Mail and data, Sky map and
  telescope buttons before there is any, Found a radar site before its research, unpacking a mailbag away from its home, a radar
  site's job and a valley telescope's radar before they are finished, and Put up a relay mast and Call a faction from a convoy, a
  flight or a parked vehicle with no radio or nobody able to call.

## [0.248.0] - 2026-12-06 - Draft

Slice 18 of the 6 Dec 2026 round, on the owner's go ("spot jammer as an upgrade"). No setting is new.
Needs D'thorga Framework 0.497.1.

### Added

- **A spot exciter for the band jammers** (an upgrade, fitted under Construction): with it, a band jammer can put all of its noise into
  one narrow slice of a single band, from one channel wide to 4 MHz, set at the jamming console. The narrower the slice, the further it
  drowns the radios whose channels sit in it; those elsewhere in the band are barely touched. Nothing new is drawn on the jammer: the
  exciter sits inside its cabinet. On the console, S switches the selected jammer to a spot on the band shown and back, Shift with the
  arrows moves and widens it, and buttons do the same for the mouse.
- **Every station's channels have a place in their band**, at one of 16 places, chosen at first for each station; **Place in band** on a
  station moves them, listing the frequency each place gives. Channels still decide only how many radios a station serves. The console
  draws every station, town and pirate station at its place, and a spot jammer as a slice of its band.
- **Pirate and propaganda stations broadcast on a band of their own**: the 2 m band when their town is within 6 tiles, else 80 m or 40 m,
  picked by their faction, at a place of their own. A colonist is spared a broadcast only by jamming at its band and place, and the
  console shows the stations as red peaks, bright in their evening hours.

### Changed

- **Band jammers now state their bands from edge to edge**, where they stated a narrow mark at each band's centre; what they jam is
  unchanged. For modders: a jammer's frequency range narrower than the band it lies in is now a slice of that band (RadioJamming.SlicesIn),
  not the whole band.
- **An allied town is drowned by a spot only where the spot sits on its radios** (each town's radios have a place too).

### Fixed

- **The allies' check measures within one layer of the world**, so a jammer in orbit no longer raises tile errors.

### For modders

- NoiseService.JammingDbm, JammedCalls.Jammed and Jammers.FloorRaiseDb take a band place (BandPlace, Physics; unknown by default: the
  average over the band). RadioEndpoint.Place carries a station's. The slice sums are SpotJamming (Physics), with tests.

### Save compatibility

- Safe to add to a running game. A station keeps its place once moved (PhobosRadio_NetPlace), and a jammer its spot (PhobosJammerSpot,
  PhobosJammerSpotBand, PhobosJammerSpotStep, PhobosJammerSpotWidth).

## [0.247.2] - 2026-12-06 - Draft

A fault found in the owner's log of 6 Dec 2026. No setting is new.

### Fixed

- **No more "tile out of range" errors while a home is in orbit**: the look for who could help with a colonist's counselling or
  readings measured from the orbital home to every town on the ground with the game's measure, which works only within one layer of
  the world, so it raised an error each time (332 in under a minute in the owner's game, 166 in their recording). It and fourteen
  more lists that put places nearest first (mail, code books, the HF week, joint research, guests, road letters, price lists, the
  passive radar's towns) now use D'thorga Framework's measure, which puts a place on another layer last instead.

## [0.247.1] - 2026-12-06 - Draft

Two tidy-ups after the jammers, on the owner's go. No setting is new. Needs D'thorga Framework 0.497.0.

### Changed

- **The station's Waterfall tab draws with the UI kit's waterfall** (GAT11), in its own colours, so it and the jamming console share one waterfall. It should look and move exactly as before.

### Fixed

- **The jamming console no longer makes a new list of jammers every frame** while it is open: it keeps its list, and fills it again only when a jammer is built or taken down. The desk's inspect line counts them without a list.

## [0.247.0] - 2026-12-06 - Draft

Jammers we build, and the jamming console, with the owner's picks of their pictures. One setting is new, **Allies resent our jamming** (on). Needs D'thorga Framework 0.496.0. The design is docs/development/radio-jammers.md (JAM1, JAM2, JAM12).

### Added

- **Barrage jammers** (JAM1, slice 14 of the 6 Dec 2026 round), heavy-duty and light: a building that floods every band people talk on with noise, 2,000 W or 400 W spread over about 227.5 MHz. Every radio in reach is drowned, the colony's own included.
- **Band jammers**, heavy-duty and light (1,000 W or 150 W): they put all their noise into up to three whole bands that you pick,
  so each band gets far more; the light one on the 2 m band alone is denser there than the heavy barrage is anywhere. They start
  on the 2 m band.
- **Every jammer starts on standby, heats while it sends, and rests to cool** when hot, with a message, then starts again by itself. The light models run longer before they rest.
- **The jamming console** (JAM12): a desk that opens a window with the whole spectrum on one strip (every band a panel, your stations as green peaks, each jammer's noise as a red bar as bright as its power to the hertz, the noise floor rising under it), a waterfall of the band you pick, every jammer on the map switched to send or standby and given its bands, and who is drowned: your own stations, with how much noisier each band is, and allied towns. It works fully from the keyboard.
- **Allies resent our jamming** (a new setting, on): a friendly or neutral town whose radios a jammer of yours drowns (about the horizon for its nearby radios, much further for shortwave) is warned of after 6 hours, and its faction loses a point of goodwill every 6 hours after that while it goes on, never below zero.

### For modders

- CompProperties_Jammer and CompJammer (a jammer building on D'thorga Framework's one list of emitters), CompJammerConsole, the Jammers service, GameComponent_PhobosJammedAllies, and five new figures in the radio rules (jammerAllies...).

## [0.246.0] - 2026-12-06 - Draft

What the early-warning dome and the ground surveillance mast see. No setting is new. The design is docs/development/radar-on-the-move.md (RMV3, RMV4).

### Added

- **A vehicle's own radar scope shows the early-warning dome and the ground surveillance mast** (slice 21 of the 6 Dec 2026 round), both D'thorga Framework's: the dome sees aircraft far and all round; the mast, at a halt, sees convoys and caravans moving over the land within its horizon, more from a hill. Something on the ground standing still is lost in the ground's echo.
- **The Radar scope button is on land vehicles too**, and on a vehicle convoy on the world map, for the mast.

### For modders

- RadarContactKind.Ground, appended last; CompPhobosCarriedRadar is a VehicleComp now.

## [0.245.0] - 2026-12-06 - Draft

What a transponder answering everyone tells a radar. No setting is new. Needs D'thorga Framework 0.492.0. The design is docs/development/vehicle-fittings-depth.md (FDP14).

### Changed

- **An aircraft whose transponder answers everyone stands clear of the ground's clutter** to an enemy radar (FDP14, slice 34 of the 6 Dec 2026 round): its reply is found low where only an echo would be lost; hills and the horizon still hide it. On a scope it is known at first sight, as airliners are.

## [0.244.0] - 2026-12-06 - Draft

The sea in front of an over-the-horizon array. No setting is new. The design is docs/development/frameworks-to-gather-2026-12-06.md (GAT13).

### Changed

- **The sea in front of an over-the-horizon array** (GAT13, slice 36 of the 6 Dec 2026 round): a sender or receiver on the coast, looking out over the sea, keeps the low waves that dry land swallows, so it sends or hears further: some 2 dB a half for the nearest looks, about 12 for the farthest, by the physics of a wave reflecting off sea water against dry land. Both halves count, each by its own coast. An array facing inland is unchanged. The founding window says "Sea in front" with its figure for the quarter chosen.

### For modders

- **SeaFrontRule**, the Fresnel sum, with tests; **RadarSeaFront**; OverHorizonRule.Look takes how many halves face the sea.

## [0.243.0] - 2026-12-06 - Draft

An over-the-horizon receiver beside a town hears its noise. **New setting**: Over-the-horizon receivers hear towns near them (on). The design is docs/development/frameworks-to-gather-2026-12-06.md (GAT12).

### Changed

- **An over-the-horizon receiver hears the towns beside it** (GAT12, slice 35 of the 6 Dec 2026 round): a receiver with a settlement of anyone's on its tile or beside it, your own homes included, hears the town's electrical noise, about a hundred times that of open country, by the international figures for a residential place. It sees less far, most of all by day, when the sky itself is quiet. Outposts do not count. The founding window says which a place is before anything is paid. A receiver in open country, like the first one founded, is unchanged.

### Added

- **Setting: Over-the-horizon receivers hear towns near them** (on), in the radio settings beside the radar's noise on HF.

### For modders

- **OverHorizonRule.ResidentialNoiseDbwPerHz** and **PowerSumDb**, with tests; **RadarSiteNoise**.

## [0.242.0] - 2026-12-06 - Draft

Vehicle HF antennas lose by their standing-wave ratio, band by band, as the home station's do. No setting is new. The design is docs/development/vehicle-fittings-depth.md (FDP4).

### Changed

- **Vehicle HF antennas lose by their SWR, band by band** (FDP4, slice 24 of the 6 Dec 2026 round): each has a standing-wave ratio on each band, and the home station's tuner rule says what it loses through a short cable, with the set's tuner matching up to 10:1. Behind the rack set the whip now loses about 1 to 8 dB (most on the longest waves) where it lost a flat 3; the halt wire, cut for 80 m, about 1 dB there, rising to 8.5 on 10 m, where it lost a flat 10. Behind a set with a tuner an antenna pays well under a decibel, but on a band beyond the tuner (160 m for the whips, 17 to 10 m and 160 m for the halt wire) it loses as if there were none. The motorised whip tunes itself, for 0.7 dB everywhere.

### For modders

- **VehicleHfAntennaDef** gains swrByBand, swr, tunesItself, ownTunerLossDb and cableLossDb, and **VehicleHfSetDef** gains tunerMaxSwr. An antenna with no SWR figures keeps its flat untunedLossDb as before.

## [0.241.0] - 2026-12-06 - Draft

The radar's high ground hides a site from an aircraft's warning receiver. No setting is new. The design is docs/development/vehicle-fittings-depth.md (FDP3).

### Added

- **High ground hides a radar from a warning receiver too** (FDP3, slice 23 of the 6 Dec 2026 round): the radar's terrain sum, which already hid your aircraft from other factions' radars behind a ridge, now also stops your aircraft's warning receiver hearing a radar behind one (D'thorga Framework 0.485.0).

## [0.240.0] - 2026-12-06 - Draft

Launch windows, planned launches that go by themselves, a chosen heading and geostationary slots. No setting is new. The design is docs/development/satellite-planner.md (SPL9, SPL11 to SPL13).

### Added

- **Launch windows** (SPL9, slice 17 of the 6 Dec 2026 round): in the planner, for a place, the times of day when the trial satellite's passes fill the most of its gaps between your other satellites, best first, with a button to try each. A satellite's track over the ground is the same whenever it is launched; the time only moves its passes. **Choose the best heading** tries every heading for the place (SPL12).
- **Planned launches** (SPL11): Plan it keeps a launch (kind, silo, heading or slot, window) in the save. A letter comes two hours before each window; with Launch at the window on, the silo launches by itself if it is loaded with that kind and can launch, and otherwise a message says why and the plan waits for the next day's window.
- **Geostationary slots** (SPL13): a geostationary satellite can be put up to 60 degrees east or west of its silo, chosen in the planner; before, always over the silo's own longitude.

### Changed

- **A satellite launched from a planned launch goes on the planned heading.** The silo's own button still launches on a random heading, as before.

### For modders

- **Satellites.Launch** takes an optional heading and geostationary slot; **SatelliteOrbitRule.InclinationRadians** gives an orbit's inclination, with tests.

## [0.239.0] - 2026-12-06 - Draft

The satellite planner says what each place needs, and tries a satellite before it is built. No setting is new. The design is docs/development/satellite-planner.md (SPL6, SPL8).

### Added

- **Needs in the satellite planner** (SPL6, slice 16 of the 6 Dec 2026 round): each settlement and far ground station, with the hours a day it can talk and send data through your satellites and the longest gap in each. **Planned places**, picked on the world map and marked there, say what a place you mean to settle or reach will need; they are kept in the save.
- **Try a satellite** (SPL8): pick a kind, a silo, a heading and a launch time, by buttons or the arrow keys. It is drawn pale on the world map and on the cover strips, by the same orbit rules as a real one, with what it would add to each place. Nothing is launched, and it is gone when the planner closes.

### For modders

- **SatelliteSky.TrackFor** works out any orbit's way across a tile's sky; SatelliteSky.Track now goes through it, with the same figures.

## [0.238.0] - 2026-12-06 - Draft

A satellite planner: tracks and footprints on the world map, cover over a day, and when each battery wears. No setting is new. Needs D'thorga Framework 0.484.0. The design is docs/development/satellite-planner.md (SPL5, SPL7, SPL10).

### Added

- **The satellite planner** (slice 15 of the 6 Dec 2026 round), from a Planner button on each satellite, the silo and the passes window. **Globe** (SPL5): while it is open, the world map draws each moving satellite's track over its next two laps and every satellite's footprint now, coloured by what it carries, with the homes and ground stations marked. **Cover over a day** (SPL7): for each home and ground station, a strip per satellite while it is up over the next 24 hours, all of them together on top with the gaps in red, the hours covered and the longest gap. **Fleet** (SPL10): each battery, the day it will be worn and how long it may last after that (an average), soonest first. The planner's own button picture comes with a later picture run; until then it shows the passes picture.

## [0.237.0] - 2026-12-06 - Draft

Chaff and flares can draw the colony's own missiles off. **One setting is new**: Chaff and flares can draw your missiles off (Radar page, Air defence; on). Needs D'thorga Framework 0.483.0. The design is docs/development/aircraft-countermeasures.md (ACM14).

### Added

- **Raiders' chaff and flares against your missiles** (ACM14, slice 13 of the 6 Dec 2026 round): an aircraft with dispensers fires a salvo when a battery launches at it, as raiders' always do, and while it is in the air the missile has one roll to go for it instead, by D'thorga Framework's rule: the short-range missile for the flares (its tracker follows the missile's own flare, and decoys confuse it), the medium- and long-range ones for the chaff (they are guided by radar). A missile drawn off bursts beside the aircraft and a message says so. Behind a new setting, on.

### For modders

- **CompProperties_SamLauncher.seeker** names what a launcher's missile homes on (Heat, Radar or None, the default).

## [0.236.0] - 2026-12-06 - Draft

An aircraft's own radar has its own scope, and other factions can hear it. **One setting is new**: Other factions hear our carried radars (Radar page, Early warning; on). The design is docs/development/radar-on-the-move.md (RMV1, RMV2, RMV6 to RMV9).

### Added

- **An aircraft's own radar scope** (RMV6 and RMV7, slice 11 of the 6 Dec 2026 round): an aircraft carrying the nose radar or the new weather radar has a Radar scope button, on the map and in flight on the world map. Its picture is worked out from the aircraft's own antenna wherever it is, by the same sum as the colony's radars: the horizon from its height, high ground between, rain where it is, and the ground's clutter when it looks down on anything or at anything low. A nose radar looks in a sector ahead, drawn on the scope; a weather radar shows the rain where it is and aircraft only within 15 km. A click on a blip or a row goes there on the world map. On standby it sees nothing. Its picture does not yet reach home, and its contacts are not yet drawn on the world map.
- **Other factions hear our carried radars** (a new setting, on): while one of your aircraft's radars transmits, an enemy radar
  site within its own reach, with no high ground between and the horizon from the radar's height allowing, hears it. Its faction's
  missile sites are then ready for that aircraft for 6 hours, as if their own stations saw it, and a message says which site heard
  it. Standby keeps it quiet. It acts only with D'thorga Framework's Enemy air defences fire at your aircraft on. Their aircraft
  do not yet come looking.

### For modders

- **RadarPlanDisplay** draws a radar's plan display (rings, sweep, blips, a sector's edges), shared by the colony's scope and an aircraft's; the colony scope draws as before.
- **A carried radar is an emitter** in D'thorga Framework's one list while it transmits (use Radar), on a map and over the world map.

## [0.235.0] - 2026-12-06 - Draft

The planet turns under every satellite's orbit. No setting is new. The design is docs/development/satellite-planner.md (SPL1 to SPL4).

### Changed

- **The planet turns under satellites** (SPL1 to SPL4, the owner's card of 6 Dec 2026, "The planet turns"): a satellite's path over the ground moves west each lap, by a sixteenth of the way round on the 90-minute lap and a quarter on the default 6 hours, and comes back to the same path each day. A home now sees a low satellite a few times a day, each pass of its own height and length, instead of every lap or never; a place that never saw one may now. A geostationary satellite stays where it is. The passes window shows the card's own pass (how high it climbs, what it carries) and a day's take, and orders by a day's take; mail waits for the next pass as before. **Satellites already in a save** stand where they were and begin to drift from the first load, and one letter says so. A day's passes are found once and kept, so nothing is worked out per tick.

### For modders

- **SatelliteOrbitRule.NextPass is gone**, with SatellitePass: SkyTrack finds a place's passes, over a day where the planet turns (SkyTrack.Circling's new day and turn-start arguments). SkyFigures gains a day's take each way and the take of the pass at a tick.

## [0.234.0] - 2026-12-06 - Draft

Every radar contact can be found on the world map. No setting is new. Needs D'thorga Framework 0.478.0. The design is docs/development/radar-on-the-move.md (RMV10 to RMV15).

### Added

- **Radar contacts on the world map have names, and can be clicked** (RMV10 to RMV15, the owner's go of 6 Dec 2026, after a friendly aircraft on the scope could not be found on the map): friends and hostiles are named beside their marks without the mouse on them, the nearest twelve; a contact seen over the horizon is a soft patch about a tile wide, since it is known only roughly; a contact lost keeps a fainter "last seen" mark for as long as its trail lasts. A click selects it: an aircraft that is a world object of its own is selected itself, and anything else through one stand-in that follows it, with a pane saying what it is, friend or foe, height, speed and heading, which radar sees it and for how long, and two buttons, Follow and Open the scope.
- **The scope takes you there** (RMV12): a click on a blip, or on a row of the list beside it, closes the scope and turns the world map to that contact, selected. A thing over the colony is jumped to on the colony's map.

## [0.233.0] - 2026-12-06 - Draft

A beaten raid weakens the town it came from. No setting of this mod is new. Needs D'thorga Framework 0.477.0. The design is docs/development/location-matters-lessons.md.

### Changed

- **A town's radio savings pay for its losses** (LM3, the owner's go of 6 Dec 2026): each of its people a town loses to a beaten raid takes 15 silver from what it is putting by for its next radio, never below nothing, so its radios grow more slowly. Only with the Framework's setting "A beaten raid weakens the town it came from" on.

## [0.232.0] - 2026-12-06 - Draft

Where a raid comes from, an idea from Location Matters by Black Phoenix. No setting is new. Needs D'thorga Framework 0.476.0. The design is docs/development/location-matters-lessons.md.

### Changed

- **The radar's warning points to the raid's home town** (LM2, the owner's go of 6 Dec 2026): the bearing, and where an over-the-horizon radar looks for the raid, come from the town the raid letter names, instead of the faction's nearest town. A raid with no home town keeps the old way.

### Fixed

- **A raid no warning holds goes on as it came** (LM11, 6 Dec 2026): to tell a drop from a walk-in, the warnings had the game choose a raid's faction, plan and way in early, and left them set when they did not hold it. Other mods take a faction already chosen for a scripted raid and leave it alone, so they skipped every raid on a colony with a radar. Those choices are now put back.

## [0.231.0] - 2026-12-06 - Draft

The UI kit and a third code tidy, built over several commits; this entry grows as they land. No setting is new. The design is docs/development/ui-kit-2026-12-06.md.

### Changed

- **Seen-in-play notes go through the Framework's one helper** (6 Dec 2026): sixteen copies of the same code became one. Nothing in play changes.
- **The radio's questions count down, as the game's own offers do** (6 Dec 2026): a neighbour's call, a passed-on call, a trader to divert, a runner, a telescope guest, a lost pilot, a trade on the line and a town's joint research offer show the hours left in their title, and open by themselves on their last hour. The odd signal and the two letters in the same hand still wait until settled. All nine are built one way, on the Framework's new offer letter.
- **The radio's windows and tabs are built on the UI kit** (6 Dec 2026): the link budget and the path across the world, the microwave links, joint research, papers and folders, a joint paper, the price list, the research net, radio mail, satellite passes, the sky map, the telescope, the radar scope, the road camera, the QSL and SSTV albums, standing orders, the station's Log, Net, HF bands and Waterfall tabs, and a town's radio tab on the world map. What changes on screen: windows you work beside (joint research, the price list, the research net, radio mail, satellite passes, the sky map, a joint paper) now stay open when you click the map, and the two albums and standing orders pause the game until they are closed. Titles sit at the top clear of the close X, and the town tab's parts list shades every other row the same way as the other lists. The link budget, the albums, standing orders and the radar scope could break without a word; now they rest and say so, as the others do.
- **Joint research warns before it throws something away** (6 Dec 2026): refusing an ask, calling off a journey and letting go of a joint project now confirm with the game's warning look, as its own destructive questions do.

### Fixed

- **A worker class that cannot be made is named at load** (6 Dec 2026): a Def naming one now says so in the game's config errors and falls back to its default worker, where some failed with a bare error in play. Only another mod's or a broken Def is affected.
- **A missing picture shows a mark of ours, never the game's red X** (6 Dec 2026): the link beam's and the Yagi's buttons, the relay buttons, the satellite pass buttons and the convoy's relay mast now show a dark tile with an amber frame if their picture cannot be found. Nothing changes where the picture is there.
- **Units are in the language files** (6 Dec 2026): metres, kilometres, degrees, dB and dBm on the radar scope, the satellite passes and every link sheet, and the line for a satellite that never comes over, were written in code, so a translation could not change them. They read the same in English.

### Save compatibility

- **A question already in a save keeps its end** (6 Dec 2026): its old end time is carried over to the countdown when the save is loaded.

### For modders

- **RadioUnits and DepthToggles** (6 Dec 2026): a figure with its unit from the language files, read once per language rather than translated per figure (the link sheets draw dozens every frame); and the Plain, Operator and Engineer toggles under the link windows, which had a copy in each. RadarTracks.WindTo and Live now set the radar scope's wound-back moment, which the window had set itself.

## [0.230.0] - 2026-12-05 - Draft

With D'thorga Framework 0.474.0: a rare station can be found and called (the owner could not work one from its letter, 5 Dec 2026).
No setting is new. The design is docs/development/radio-menus-clear.md (MC1 to MC5).

### Added

- **A colonist can call a rare station**: from their Radio calls, or by right-clicking an HF station. They try at once, then every
  half hour for up to four hours, until a band opens; with no answer, a message says when one should.
- **A rare station or a DX expedition is a quest, with a mark on the world map** (the owner's idea). The quest is accepted by itself
  and counts down in the Quests tab, with an alert while it is on the air; the mark says how to call it, and the letter's jump goes
  to it. It closes as done when worked. Contests are unchanged.
- **A rare station's letter says what to press**, and whether a band is open to it now or when one should open.
- **Three dev actions for testing**: Rare station: on the air now, Rare station: off the air at the next hour, and DX expedition:
  announce now.

### Changed

- **The HF station's rare station button comes first and shows the time left.** Pressed while no band is open, it says when one
  should open, or that none is likely before it goes off the air.
- **A DX expedition's letter names a colonist's Radio calls too**, beside right-clicking an HF station.

### Save compatibility

- **Safe to add to a running game.** A rare station or DX expedition on the air puts a mark of ours on the world map, and a quest made
  only of the game's own parts. Removing the mod while one is on the air drops its mark with a "could not find class" error, and its
  quest closes by itself when its time runs out.

### Compatibility and limits

- **The world mark borrows the rare station's button picture** until its own is painted.

## [0.229.0] - 2026-12-05 - Draft

With D'thorga Framework 0.473.0 and Anomaly: a copied colonist gets a radio licence of its own, and may write to the original's pen
pals. No setting is new; the letters follow the Framework's **Duplicates notice who they are**.
The design is docs/development/identity-keepsakes-and-duplicates.md (DU2, DU5).

Agent-authored text in this version: four new first lines for pen pals who get two letters, for the owner's review.

### Added

- **A copy is licensed at once, under a callsign of its own** (DU2): it remembers every hour on the air, so the existing rule issues it
  a licence, with a line in the radio log. A callsign belongs to one person; the QSL cards earned before stay with the original.
- **Two letters in the same hand**: where the original writes to pen pals, a letter asks whether the copy writes to them too, or
  leaves the letters to the original. A pen pal who gets both is puzzled at first, with four new first lines.

### Save compatibility

- Safe to add to a running game. The letter is saved until it is answered.

## [0.228.0] - 2026-12-05 - Draft

A radio licence on the Identity tab, and a colonist's callsign that no longer changes. No setting is new. It needs D'thorga Framework 0.472.0.

### Added

- **A radio licence card**: a colonist's callsign large over the home it was issued at, with the grid square; its back has the day it was issued, hours on the air and the QSL cards they earned. Before they earn one, an empty sleeve says how many hours are still to go.
- **Some strangers carry a licence from home**: about a quarter of an industrial people, more of a spacer one, only peoples who use radio. Reading one writes a line in the log, and says so when your log has talked to their station.
- **Two dev actions**: Radio licence: earn one now, and take away.

### Fixed

- **A colonist's callsign is kept once earned.** It was worked out from the colony's first home each time, so it changed when that home was abandoned. One earned before is kept the first time it is shown.

### For modders

- **The QSL card painter moved to D'thorga Framework** (now CardArtRule and CardLandscape), with PaperStock. The pictures are the same.
- **A QSL card keeps its operator's ID number**, for the licence's count.

### Save compatibility

- **Safe to add to any save.** Saves now hold each colonist's licence; removing the mod drops them harmlessly.

## [0.227.0] - 2026-12-05 - Draft

Other people's mods can add to the mail, and one that has a fault no longer takes the rest with it. No setting is new. It needs D'thorga Framework 0.471.0.

### Changed

- **A kind of mail that fails says so when you want to send it**, and the rest of the mail goes on. Before, one fault could stop all that the world writes.

### For modders

- **An example mod to copy**: examples/DthorgaMailExample. It has two kinds of friends by letter (one with no code), a button under letters, an order and a filter for a list, and a letter that towns write. Our checks build it and hold the guide to it.
- **The tools for letters the world writes are open**: to write one now or soon, write again, give goodwill, bring things, and put a note under it. So are learning a town's prices, making a lead, who may visit or stay, and posting to the inbox as our letters do.
- **Manners of writing can have code**: whom one suits, and what its own lines may use and ask. This holds for letters home and for researchers.
- **Our workers for kinds of mail are no longer sealed**, so yours can begin from one.
- **Every call to a worker is sheltered.** One that throws is named once in the log with its mod and rests until a save is loaded.
- What is still closed, and why, is in the modding guide to mail and data.

### Save compatibility

- **Safe to add to any save.** Nothing new is saved.

## [0.226.0] - 2026-12-05 - Draft

Some of your people cannot stand each other, and cannot leave each other alone. **One setting is new, under Mail: People have their frenemies (on).** It needs D'thorga Framework 0.470.0.

Agent-authored text in this version: the words of the notes, for the owner's review.

### Added

- **Frenemies.** Two who think both well and badly of each other leave each other notes, about every 3 days. At one home it needs no radio. Apart, the notes go by mail.
- **A note stings a little (mood -2 for a day), makes both laugh, dares, or is kind and will not admit it.**
- **When one lies hurt, the other fetches them at once**, if Hauling is among their work, and complains about it later.
- **In a breakdown a frenemy helps as a friend does**: they write to a counsellor, bring the answer and play a tape.
- **Some become friends in time, and some enemies.** When one dies, the other has nobody left to be rude to.

### Changed

- **Two pen pals who fall out for good may go on all the same**, to have the last word. About half of them do.

### Save compatibility

- **Safe to add to any save.** Turned off, nobody begins or writes any more, and the notes you have stay.

## [0.225.0] - 2026-12-05 - Draft

Your people make friends by letter, with anybody in the world. **Two settings are new, under Mail: People make friends by letter (on) and How busy the mail is (Normal).** It needs D'thorga Framework 0.470.0.

Agent-authored text in this version: the words of the letters, for the owner's review.

### Added

- **Pen pals.** In their own time, your people write to a radio friend, a visitor, somebody they healed or traded with, family, one of your own at another home, or a stranger who would like to have letters. Each has two friends at most, or three if they are sociable.
- **The letters tell what really happened to them**, and the friend answers it.
- **The Personal folder**, where you can read along. It is quiet: no lamp and no alert.
- **What comes of it**: a better mood for three days, small gifts, comfort after a loss, an invitation, a visit, a quarrel, making up, and mourning.
- **Love by letter**, by the game's own rules of who likes whom. Both must be 18 or more, and never with a counsellor. They become lovers when they meet.
- **Once in a long while a friend asks to live with you.** You decide, with buttons on the letter. A no costs nothing.
- **People whose faction is at war with you**, where a neutral town passes letters on.

### Changed

- **A radio friend who also writes is one friend.** Letters count as talks, talks count towards the letters, and your colonist calls the friend they write to before making another.
- **A friend's death counts as a loss** when a counsellor or a friend asks what weighs on somebody.

### Save compatibility

- **Safe to add to any save.** Turned off, nobody begins or writes any more, and the letters you have stay.

## [0.224.0] - 2026-12-05 - Draft

Your people look after each other, with nobody telling them to. and 1883 to 1887). **Two settings are new, under Mail: People look after each other by mail (on) and The lowest goodwill they may spend down to (20).** It needs D'thorga Framework 0.469.0.

### Added

- **Somebody low writes to a counsellor for themself**, half an hour at a station. If they have not within 4 hours, a friend or a doctor does it for them.
- **A friend writes for somebody who has broken down**, or a doctor from an hour on, where an answer would come before the breakdown is over.
- **A doctor sends a patient's readings** when an illness could kill them, they lie under a vitals monitor, and somebody far away knows more.
- **A tape made for somebody plays by itself when they break down**, the freshest first, at once where it can reach them. Otherwise a doctor, or a friend who hauls, sets it going. Nobody is sent near a violent person, and a dead person's voice still plays only on your order.
- **People record tapes in their own time**, for a partner, one of the family or a friend at the same home who has no fresh tape. It counts as recreation.
- **Who writes**, a button in the Care folder: what each home is doing or waiting for, and a choice for each person: as in the settings, only to our own people, or never by themself.

### Changed

- **Calling back a letter counts as having written.** Nobody writes of that person again by themself for five days, so that a letter you did not want is not written twice.

### Save compatibility

- **Safe to add to any save.** Turn the first setting off, and everything waits for your order as before.

## [0.223.0] - 2026-12-05 - Draft

Somewhere to keep every voice, and something to record them on with no radio. No setting is new. It needs D'thorga Framework 0.468.0.

### Added

- **Tape shelf** (60 steel, 20 wood, Construction 4, the local radio research): two cells, 240 places for tapes, tape wallets and recorded lessons. It looks as full as it is. Haulers fill it and leave it alone.
- **Tape recorder** (25 steel, 2 components, Construction 3, the local radio research): one cell, on its own batteries. A colonist records a tape at it, and it plays any tape to the room it stands in, in a power cut too. It keeps four tapes that you choose.
- **Recorder's camera** (20 steel, 3 components, Construction 4, the software radio research): what is recorded at it has pictures, which do more good where there is a screen in the room.
- **Another home of yours can answer by video** once it has a recorder with its camera. Until then a counsellor there sends at most their voice.

### Fixed

- **The QSL wall takes only QSL cards.** It also took every other book, and tapes, and showed none of them. Any other book on one is hauled to a bookcase.

### Save compatibility

- **Safe to add to any save.** Before removing the mod, take the shelves and recorders down.

## [0.222.0] - 2026-12-05 - Draft

Somebody's troubles by mail, to a counsellor who comes to know them. One setting is new. It needs D'thorga Framework 0.467.0.

### Added

- **Write about one of your people to a counsellor**: Mail and data, Write, a friendly town or your other home, **somebody's troubles**. The answer waits in the Care folder, about what truly weighs on them.
- **The same counsellor answers each person every time**, and the more the two trust each other the more it helps.
- **A letter, their voice or a video**, whichever is the best your link brings in time. Voices and videos are kept as tapes. A video is worth most in a room with a screen.
- **It helps once it is read or heard to the end**: mood +2 to +6 for four days, more for a voice or a video. Now and then it ends a breakdown at once, or takes away the worst memory of somebody who is low. A harmless coma always gets shorter.
- **It finds its own way to them.** Somebody well goes to read or hear it. Anybody else has it played in their room or over the radio they wear, or a friend or a doctor comes and reads it out. Nobody goes near somebody violent.
- **A tape for a bad day**: ask a counsellor for one ahead of time, and keep it on a shelf.
- **A tape with pictures can be sent to your other home**, as 22 MB.
- **Setting: The most a counsellor sends back** (Mail): A letter, Their voice or A video. It starts at A video.

### For modders

- **A kind of mail can settle the size of its answer as it is written** (Written, SizeAnswer, EstimateBack), be told when it is
  sent to another home (SentHome), and be left out of the limit of eight (uncounted). The modding guide to mail and data has the
  details.

### Save compatibility

- **Safe to add to any save.** Letters on their way, waiting answers and how far two people trust each other are saved.

## [0.221.0] - 2026-12-05 - Draft

Tapes for a bad day. No setting is new. It needs D'thorga Framework 0.466.0.

### Added

- **A colonist can record a tape for another**: right-click a radio station, **Record a tape for...**, an hour on a calm day. It is worth more the more the listener thinks of the speaker, and the better the speaker talks.
- **Play a tape** on whoever it is for. It lifts their mood for three days, takes a little off a harmless coma, and ends a breakdown at once at most 1 time in 10.
- **In a breakdown nobody has to go near.** The tape plays in their room, or over the radio they wear, and somebody takes it to the station first where needed. The list says which way each tape would take.
- **A message says so when somebody who has a tape breaks down.** Nothing plays by itself.
- **The voice of somebody who has died** asks first and says what is likely: a comfort, too soon, or unwelcome.
- **A tape can be sent to your other home** as 90 kB, small enough for HF. It needs no printing.

### For modders

- **Tapes, what plays them and what counts as a screen are open to other mods**, by XML alone or with a worker. The modding guide
  to mail and data has the details.
- **PaperFolder, JointPapers and the paper-filing job now stand on D'thorga Framework's book holders.** The work giver PhobosRadio_FilePapers is gone; Phobos_FileBooks does its work. BookWords moved to Phobos.Framework.Items.

### Save compatibility

- **Manila folders in your save stay as they are**, with their papers and names.
- **Going back to an earlier version loses the tapes in the save.**

## [0.220.1] - 2026-12-05 - Draft

Mail that came dozens of times comes once. No setting is new. It works best with D'thorga Framework 0.465.1, which clears the copies already in your inbox.

### Fixed

- **A letter comes once, not dozens of times** (the owner's save: six answers had come as 252 letters). One price list failed to open, again and again for some seven game hours. Every answer behind it waited, and then came as often as it had waited.
- **A price list from a town opens every time.** Choosing your best negotiator for it could fail when the game changed its own list of colonists in the middle.
- **Mail that comes by steps, through places that hold mail, no longer comes twice** (since 0.188.0). Its goodwill, pictures, books and leads came twice as well.
- **One letter that fails to open no longer stops the rest.** You are told that it came through garbled, and you can send for it again.

### Save compatibility

- **Copies of lines in the station's log go when a save is loaded.** The log keeps 200 lines, so older lines that the copies pushed out are lost. Pictures, books, quests and goodwill that came twice stay.

## [0.220.0] - 2026-12-05 - Draft

A quiet Care folder in the mail. No setting is new. It needs D'thorga Framework 0.465.0.

### Added

- **A row of folders above the inbox's list: Inbox and Care**, each with how many of its letters are not yet read. Care holds what a far doctor wrote back about a patient, and each folder has its own order and ticks.
- **Care is quiet**: its letters light no lamp, show no letter at the side and count in no alert. You are still told when one cannot wait: the patient has died, or is in danger of their life as it comes.

### Changed

- **A doctor's advice by mail goes to Care**, and advice letters you have already are found there.

### Fixed

- **A patient's readings called back before they have left give their goodwill back.** A neutral doctor's price was taken when they were sent and kept when they were called back.

### For modders

- **A kind of mail that takes goodwill of its own when sent** writes it in the piece (SatelliteMailWorker.Sent with the piece), and it comes back on a call-back.

## [0.219.0] - 2026-12-05 - Draft

Every list of the radio station can be searched, put in order and filtered, and many letters can be dealt with at once. No setting is new. It needs D'thorga Framework 0.464.0.

### Added

- **One bar over every list of the station**: a search box on the longer ones, an order with a button to turn it round, and a Filter button whose ticks stand as tags above the list. It is on the mail window's lists, Compare prices, the towns of joint research, the station's Log, both albums and the papers not in a folder.
- **Each list remembers its order and ticks with your game.** The bar says how many rows the ticks hide, with one press to show all, and a letter opened from an alert is shown whatever is ticked.
- **Towns to write to can be ordered by nearest, goodwill, faction, last written to or quickest answer now**, and given a star to find favourites among hundreds.
- **Many letters at once**: tick boxes that can be dragged across as the game's own can, Shift with a click for all between two, and Read, Unread, Pin, Unpin and Throw away for the ticked ones. Throwing away asks first and leaves pinned letters.

### Changed

- **The inbox's switches All, Unread, Pinned and Only here are ticks under Filter now**, with many more beside them.
- **The QSL album's three sort buttons are the bar's order now.**

### Fixed

- **The QSL album no longer sorts its cards every frame, and the picture album draws only the pictures in view.** Both did that work each frame while open, whether anything had changed or not.

### For modders

- **Each list has a name and a public row type**, and another mod can add an order or something to tick to it. The modding guide
  to mail and data has the details.

### Save compatibility

- **Safe to add to a save.** A town shows never under last written to until something is sent to it, as that was kept nowhere before.

## [0.218.0] - 2026-12-05 - Draft

The map in the mail window can be moved. No setting is new. It needs D'thorga Framework 0.463.0.

### Added

- **Move the mail's map, and bring it closer**: click empty ground to bring it to the middle, drag the map, or use the mouse wheel or the + and - buttons under it. It stays where you put it until you press **Fit**.
- **A box on the map when its ground is slow to come**, with how much is painted. It says to pause the game for a moment, and paused the map is painted at least five times as fast.

### Changed

- **What the colours mean stands under the map, no longer over it**, where it hid the places along the bottom edge.

### Fixed

- **Places very far apart from north to south all fit on the map.** It never showed more than about half the planet from its middle to its sides, so some could be cut off at the top and bottom, and the ground could be painted again and again for as long as the window was open.

## [0.217.0] - 2026-12-05 - Draft

The station's log as one picture. No setting is new.

### Added

- **A strip of time above the log's lines**, on a station's Log tab: a row for each kind of entry there is, the one written last at the top, with a stroke for each entry in its kind's colour. The mouse on a stroke says the line.
- **A click on a stroke goes to its line**, which stands out for a few seconds.

## [0.216.0] - 2026-12-05 - Draft

What towns had, asked and paid on their earlier price lists. Every figure is authored by the agent, for the owner to revise. No setting is new.

### Added

- **A town's last 12 price lists are kept.** Click a thing in the price list and a graph opens below it: what each town asked or paid for it, and how many they had on each list. The lists of a town that you ask every few days by itself fill it without any work.
- **A small arrow where a price has turned** by 3% or more from that town's earlier lists: green where that is good for you. With no other mod that moves prices, it is mostly your own negotiator who got better.
- **How much silver a town had on its lists so far** stands in the tooltip at its name, so you can see who can afford a big sale.

### For modders

- **TownPrices.PastOf gives a town's earlier lists**, as PricePast, a game-free rule with tests.

## [0.215.0] - 2026-12-05 - Draft

How well you heard everybody, over the last fifteen days. Every figure is authored by the agent, for the owner to revise. No setting is new.

### Added

- **A small picture of the last 15 days under each settlement in reach**, on a station's Log tab: a column for each hour, as high as there was signal to spare and in the colours of the radio's lines on the map. A new mast shows as a step up. The mouse on it says what each hour was.
- **The same for each microwave link**, in the window of the links, where the rain shows, and for **each caravan, convoy and aircraft that is away**, in the mail window under Write.
- **HF by the hour of the day, as it really was**, on the HF bands tab right under the forecast of the same hours: on how many of the last 15 days your beacon monitors heard a beacon in each hour, band by band. It needs a beacon monitor.
- **An hour nobody listened in stays empty.** It is never shown as a silence. It all begins with this version.

### For modders

- **SignalBook.Note writes down how well something was heard this hour**, and SignalPicture.Draw shows its last fifteen days. RoadNow says by how much a radio gets home.

## [0.214.0] - 2026-12-05 - Draft

A town's years, to see at a glance. Needs Framework 0.462.0. Every figure is authored by the agent, for the owner to revise. No setting is new.

### Added

- **A strip of years on a town's Radio tab**: when its radio was silent, which sets came and went, who took it over, what came down on it, and what you gave, traded or put right there. The mouse on a mark says what it was and the day.
- **Their savings as a line right below**, on the same times: it rises with your gifts and drops when they buy.
- **Only what you know is there.** What you find out later shows on the day it happened. It begins with this version: a save from before has only what is silent now.

### For modders

- **TownYears.Note puts something on a town's strip**, and the town's line of the save has two more fields, did and curve.

## [0.213.0] - 2026-12-05 - Draft

The sky over your part of the world, and a radar that remembers. Needs Framework 0.461.0. Every figure is authored by the agent, for the owner to revise. **Two settings are new**, on the Radar page under **The sky over the region**: **Other factions' flights** (Some) and **Enemies of each other exchange missiles** (on).

### Added

- **Other factions fly over the region**: trade, patrols, doctors, survey flights. A radar sees them as far as their height allows, and they land nowhere near you and attack nobody. With vehicle mods they are named after the aircraft in your game.
- **Their pilots are heard** with an air band or military UHF radio and somebody listening, as they pass within about 40 tiles: one line in the log each.
- **Some flights come by timetable.** After three sightings you know one, and you are told when it does not come, when it is back and when it stops.
- **A lost pilot may ask the way.** Somebody at a radio talks them home: for certain with a radar that sees them, otherwise by their Intellectual skill. It earns goodwill.
- **Two other factions at war exchange missiles or an air strike** now and then, never at you. Your radar follows them and sees some stopped, and afterwards each side tells it its own way.
- **A town that is hit may ask for medicine.** 5 of any kind as a gift within 10 days earns 8 goodwill beside the gift's own. Some of its people may pass your home.
- **The radar scope shows trails**, and its slider and buttons wind the sky back up to a day. The world map shows the same moment meanwhile.
- **A strip of the last 15 days under the scope**: a row for each regular flight, with a question mark where it did not come, then other aircraft, missiles and raids. A click on a mark of the last day winds back to it.
- **Contacts and their trails show on the world map** by themselves; the mouse on one says what it is.
- **Helpers you asked for show on the radar** on their way to you.
- **A small dot marks what changed since you last looked**, on the strip and on towns' Radio tabs.

### Changed

- **The radars look by themselves now**, about every four seconds of play, where they used to look when a scope or the world map did. An unknown aircraft of another mod may call the radar watch sooner.

### Fixed

- **The line from a selected colony to each contact on the world map** is drawn above the planet's surface, as the game's own lines are, so that the ground does not cover it.

### For modders

- **PhobosSkyTrafficDef adds a sort of flight with no code**, and a radar target may say that it is civil, ordinary, what it is called before it is identified, and exactly where it is. The radio's modders' page has both.

## [0.212.0] - 2026-12-05 - Draft

Needs Framework 0.460.0, whose settings for flights over the world map switch all of it on; they are off to start.

### Added

- **High ground hides your aircraft from other factions' radars**, as it does from yours: near an enemy's missiles the radar's full sum is asked, with the hills between, the horizon and the ground's own echo.
- **A working radar at home hears other factions' radars**, and so finds their missiles and radar stations for you, as far as those look out themselves and with no high ground between.
- **Your missile batteries may take a friend for an enemy** as they fly in with what you asked for: 6 times in 100, a quarter of that while a search radar works, and half again with somebody on watch. On **Hold fire** never.

## [0.211.0] - 2026-12-05 - Draft

Needs Framework 0.458.0.

### Added

- **By radio too, they say who may shoot at them on the way**, and you choose whether they go straight or round, before they read your list back. It is there only with D'thorga Framework's new setting on, **Help from other factions can be shot down on its way**, which is off to start. It counts from the town you are talking to, so another town may have a clear way.

## [0.210.0] - 2026-12-05 - Draft

What a power line means to the radio. Needs D'thorga Framework 0.457.0. **No setting is new or changed.**

### Added

- **A power line carries data too**: 1,200 bits a second between its ends, whatever its length, with nothing to buy. Mail, a radar site's picture and the radar picture of another home go along it. No weather touches it but what brings the line down, no power need flow, and nobody overhears it. The ends are a home with a transformer, a radar site, a relay mast or post, and a town that takes your power.
- **An old line hums on HF.** One that carries power and that nobody has seen to for half a year raises HF's noise at the places it ends at and passes: 3 dB more each year, 12 at most, worst on the lowest bands. The **HF bands** tab says so, and what stops it: a caravan that goes over the line.

### Changed

- **The over-the-horizon radar's sites are built by the Framework's shared part.** They look and cost the same, and a save's sites go on as they were.

## [0.208.0] - 2026-12-05 - Draft

Towns that change: the rest of towns with a history, on the owner's word ("Go for the next step of the living towns"). Towns fall silent and come back, save up for radios, are helped along by your trade and gifts, and go on answering, differently, when they change hands.
Every chance, price and time is authored.

**Two settings are new**, in **Calling other people**, under **Other factions**, and in the setup wizard: **How often towns' radios change by themselves** (Never, Seldom, Sometimes or Often; at first **Sometimes**) and **Follow towns that change hands** (at first **on**).

### Added

- **Things happen to towns' radios by themselves.** A storm takes a mast, a set burns out, raiders from an enemy's town silence everything, or a good year brings the next radio nearer. A small village takes weeks to mend, a city days.
  If you have heard that town before, your station misses it a day or two later, and says when it is back. **Nothing is lost for good.** A town you work with is silent for 7 days at most, and one with your research or mail under way is never struck. A faction's main town and the Empire's towns do not change.
- **Towns save up for their next radio**, and their Radio tab says for which and how far along they are. Five hundredths of what you buy and sell in a town goes there, half of that for a trade with its faction's visitors, and **a gift counts whole**. Their own trade adds very little.
  With enough, they buy what towns like them most often have. If your station hears it, **they call you first on it**.
- **Gifts for a purpose**: on a friendly town's Radio tab, **Gifts are for** says which radio your help goes towards.
- **Bring a town a radio.** A base station or radio terminal brings VHF and UHF, an HF station or manpack brings HF, and a satellite manpack brings satellites. Given or sold to a town that lacks it, the set is on the air there at once.
- **Tribal and medieval towns can have their first radio.** Bring them a set, or choose what your gifts are for. Somebody there learns to use it, and their faction can be called through that town.
- **Put a silent town right**, in three ways: a gift pays for the mending first; someone good at Construction talks them through it by radio in an hour, from the call with their faction; or a colonist in a caravan there mends it by hand, with 2 components, for up to 8 goodwill. Neighbours with a silent town now ask for a builder first.
- **Towns that change hands, where another mod does that.** You hear of it within a day. The set, the people and the town's past stay, though conquerors may take the best radio home. The voice you knew is still there, or careful, or gone, and your first call tells which.
  A careful voice under your enemies may whisper true news of the town at night. **Nothing of ours ever takes a town or wipes one off the map.**
- **The town's past goes on in play**: what happened to it, and what you did for it, joins the stories on its tab.

### For modders

- **PhobosTownEventDef has a new time, InPlay**, for what happens in play: breaks (None, One, All), mendFactor, savings and needsEnemy. With a commonality of 0 it is only noted, never drawn.
- **PhobosTownRadioPartDef has price, setLabel and sets**: what a town pays for it, what the thing is called, and which of the player's things bring it.
- SettlementRadios.KeepsRadio(faction) says whether a faction keeps radio by itself; HasRadio(faction) is now also true where one of its towns was given one. KitOf takes a town as well.

## [0.206.1] - 2026-12-05 - Draft

Texts put right, found by the new check of every text a player reads. No setting is new, and nothing is saved.

### Fixed

- **Nine radio modes and the full-size ground-plane antenna no longer say "(authored)" or "(approximate)" in their descriptions.** Those were
  notes of ours; the words "about" stay, and the notes stand beside the figures in the files.

## [0.206.0] - 2026-12-05 - Draft

The radar sites take power from a line. Needs D'thorga Framework 0.455.0. **No setting is new or changed.**

### Added

- **A power line from home can run the over-the-horizon radar's two sites.** Each takes what its own generators leave it short of its best, so the generators can go home again. The site says how much comes by the line.
- **A town your radio reaches can be talked to about power and about a line near it**, with nobody sent there.

## [0.205.0] - 2026-12-05 - Draft

The over-the-horizon radar can listen to the HF bands instead of watching the air: slice 4 of 5, on the owner's word. Figures are authored. **No setting is new or changed.**

### Added

- **The radar's job, one at a time: the air, or the HF bands.** It is given at the receiver, at a radar console, on the radar scope or on the HF bands tab. A change takes an hour. **The HF bands for 3 or 6 hours** lets it go back to the air by itself.
- **The true sky, by radar, on the HF bands tab**: for your own places and the towns with HF, each band as it is today, where the forecast gives only chances. Open now for speech or for Morse, for how many hours yet, or in how many it opens, 12 hours ahead. It tells of the places whose way from home goes through the sky the radar looks at.
- **Your HF through that sky is 3 dB better**, calls, mail and data alike: the radar hears which channel is the clearest.
- **On the world map**, with the receiver selected: the sky it listens to, and a line from home to each place open now, in the colour of the band to call on.

### Changed

- **While it is on the HF bands the radar sees no aircraft and warns of no raids.** The console, the scope and the receiver say so. One that is already built stays on the air until you choose.
## [0.204.0] - 2026-12-05 - Draft

What other factions send can be asked for by radio. It needs D'thorga Framework 0.453.0. to 1625 of the test pass). **No setting is new or changed.**

### Added

- **Ask for help with a breakdown on any radio call**: parts or fuel for a gravship, a vehicle, an aircraft or a convoy that cannot go on, as a comms console offers. On a clear line it costs two thirds of the console's price, and they set out from the town you are talking to. It works by voice, by Morse and by digital.
- **They read back what they wrote down, on a weak voice line.** One thing on the list may be missing, or only half of it, or a supply drop may be of another kind. They send what they wrote, so read it first; having it said again costs nothing.
- **A favour they owe you pays up to 12 goodwill** of anything they send: the second line under each offer. If they find nobody to bring it to, they remember the favour again, as far as the goodwill would have come back.

### Changed

- **A supply drop by radio no longer needs Vehicle Framework**, and a digital line offers it too.
- **A misheard supply drop no longer costs its goodwill for nothing**: they read it back instead. A trader or soldiers misheard are lost as before.

### For modders

- **Anything another mod lets a faction send is on the radio call by itself** (a PhobosDispatchDef). radioSupplyGoodwillClean in the rules Def became radioDispatchCleanShare, a share of the console's price.

## [0.202.1] - 2026-12-05 - Draft

A joke of the owner's. shows such letters). **No setting is new or changed.**

### Added

- **Now and then a town that complains of the radar's noise has a child who knows what it is.** About one such letter in eleven.

## [0.202.0] - 2026-12-05 - Draft

The over-the-horizon radar is heard on HF: slice 3 of 5, on the owner's word. Every figure is authored. **One setting is new: Over-the-horizon radar fills HF with noise, on.**

### Added

- **A switch at both radar sites, Any frequency.** Off, as it starts, the radar keeps to clear channels: it sees a little less, and only HF sets within 3 tiles of its sender hear it. On, it sees its best, and the HF bands it works by have 12 dB more noise on the side it looks at and 4 dB elsewhere, wherever the sky brings them down. Your own calls, mail and data by HF are in it too.
- **The HF bands tab shows it**: marks on the spoilt bands, whose radar it is and why, the sound drawn as a receiver has it, and a button to hear it.
- **As an HF call begins on such a band, the buzz comes from the set**, and words over the caller say which band. The sound is
  made by a script of ours: twelve falling sweeps a second, as in a recording of a real one.
- **Towns that hear it write to complain**, about every 6 days. Promise to keep to clear channels, or say that it goes on. They mind a broken promise.
- **Somebody may send dots back at its own rate**, as amateurs did to the real ones, about every 8 days. Half the time it moves off for 8 hours.
- **Rust makes it noisy**, where relay masts and radar sites can wear (a setting that starts off). Under 60% it leaks into the bands beside its own, under 30% to twice its frequency too, even on clear channels. A service or people there cure it, and towns ask kindly whether you know.
- **A setting: Over-the-horizon radar fills HF with noise**, on by default, under Stations and noise. Off, nobody hears it, there is no switch, and the radar always sees its best.
## [0.201.0] - 2026-12-05 - Draft

What towns remember: the first step of towns with a history, on the owner's word. The 51 happenings, their words and their chances are agent-authored, for the owner to review. **No setting is new, and no default changed.**

### Added

- **Every town has a past**: how it began, its first radio, and a few things of your colony's own years. One of them usually says **why the town has the radios it has**. A village without HF may have let its mast fall; a harbour began its watch after a bad fog.
- **You find it out one thing at a time.** Visitors, radio friends, about one ordinary call in three, and your own people in a town each tell one. Tribes tell theirs as well. What you were told is in the station's log, and on the town's **Radio** tab beside its radios.
- **Neighbours remember the same hard years**: a great storm, a drought, a long winter.
- **The day you first talked with a town** stands among the rest, from its first QSL card.

### Changed

- **Who speaks of a town tells of more than one.** Visitors and radio friends used to stop once the radios of every town of theirs were known. They choose a near town you know little of.
- **What is kept of a town is one short line of the save**, some seven times smaller than before. For 485 towns that is about 80 KB at most.

### Save compatibility

- **Saves of 0.199.0 and 0.200.0 are read, and keep every town as it was.** A save made with this version and opened in an older one forgets what you had found out about towns' radios.
- Nothing in a past ever changes a town. No war, death or deed of your colony is made up.

## [0.200.2] - 2026-12-04 - Draft

A call that is being set up says so. The owner took a colonist keying Morse beside a broken-down helicopter for one who was stuck (4 Dec 2026). It needs D'thorga Framework 0.447.1. **No setting is new or changed.**

### Fixed

- **A colonist waiting for an answer on the radio looks busy, not stuck.** The game's progress bar fills over them, at any zoom, and their job line says what they are doing and how long is left: turning the beam antenna, calling by Morse, or saying things again on a weak line. It holds at a desk, at a vehicle's radio, and for a ship overhead. The waits are as long as they were.
- **A call made on a hand-held while working says the same** on its Radio calls button and in its menu.
- **The other long sittings at a desk have the game's bar too**: an evening call, an hour for a neighbour, booked advice, a contest and a DX expedition.
- **The check-in's refusal fits its window**: "already the best of friends", without the faction's name, which was cut off.

### Dependencies

- Needs D'thorga Framework 0.447.1 or later.

## [0.200.1] - 2026-12-04 - Draft

Pictures for the two things radio mail is carried in, picked by the owner. show them). **No setting is new or changed.**

### Changed

- **The mailbag and the code book have pictures of their own**: a canvas sack with a green stripe, and a red book with index tabs and a wax seal. They were the game's schematic in a colour of ours. Both are AI-generated (OpenAI gpt-image-2).

## [0.200.0] - 2026-12-04 - Draft

A radar that sees over the horizon, slices 1 and 2 of 5, on the owner's word. It needs D'thorga Framework 0.447.0. Costs and figures are authored; the radar's power and gains are the Australian Jindalee's. **No setting is new, and no default changed. Two have new words**, under Changed.

### Added

- **The over-the-horizon radar**: it bounces its beam off the sky and sees aircraft, drop pods and shuttles **500 to 3,000 km away (17 to 100 tiles)**, on one side of it. New research, 4,000 points, after long-range radar and HF radio.
- **Two far sites, a sender and a receiver, founded by caravans** 3 to 6 tiles apart and built in three stages by whoever stays there. The world map shows what a receiver would watch before you pay, and the pictures grow with the stages.
- **Its electricity is radioisotope generators**, carried there packed: 1,000 to 3,600 W for the sender, 500 W for the receiver. They can be taken back.
- **Its picture comes home by microwave, data radio or HF**, and is shown on the radar console's scope and the world map. How far it sees follows the sky: the hour, the season, the sun's cycle and solar flares.
- **Drop and air raids are warned of up to a day ahead**, for 4 hours by any other radar. The letter says whether it will follow them in or lose them. **It is blind nearer than 17 tiles**, so it watches over a home best from about 17 tiles behind it.
- **People of yours at a site** stop its wear and keep raiders away, and at the receiver tell contacts apart twice as fast. A halted caravan, a convoy's crew or an outpost on the tile will do.
- **With Vanilla Outposts Expanded: Power Grid**, an outpost of it that feeds no home gives power to a site its towers reach. Rimatomics' radioisotope generator works at a site as ours do.

### Changed

- **The setting Relay masts wear and can be raided is now Relay masts and radar sites wear and can be raided**, and covers the two sites. It is still off at first, and what you chose stays.
- **The words of the setting Radar warns of drop and air raids** now give the hours: up to 4 for an ordinary radar, up to a day for this one.
- **Every radar now sees drop pods and shuttles on their way across the world**, yours and others', while they are in its reach.
- **A raid more than 4 hours out has an ordinary alert**, not the red one, and wakes nobody.

### For modders

- **The radar's figures, its sites and their electricity are open to others**: OverHorizonRulesDef, PhobosRadarSiteExtension (a
  site with its stages in XML) and SitePowers.Register (electricity for a far place from something of yours). The modding guide to
  the radio framework has the details.

### Dev actions

- **Over-the-horizon radar: both sites behind this home**, finished and powered. On a site, with dev mode: **Finish this stage**, **Full power**, **A drop raid from there** and **Raiders find it**.

### Dependencies

- Needs D'thorga Framework 0.447.0 or later.

## [0.199.0] - 2026-12-04 - Draft

Towns of their own: the first slice of the living region, on the owner's word. It needs D'thorga Framework 0.446.0. Every chance and figure is authored. **Two settings are new: How much towns' radios differ (Mixed), and All towns' radios known from the start (off).**

### Added

- **Each town has radios of its own mix**: VHF, UHF, HF, the air band, marine VHF by the sea, satellites, fast data, only a receiver, or nothing. How many live there, the land, the neighbours and their beliefs decide, and a town always gives the same answer. A village's set is weaker than a city's.
- **You find out by listening.** A town on the world map has a **Radio** tab: what kind of town it is, how many live there, and each thing as heard, told, none or not heard yet. Calls, beacons, contests, the research net and propaganda fill it in. Friends on the radio, visitors and your own caravans tell the rest.
- **How much towns' radios differ** (a setting): Alike, Mixed or Very mixed.
- **All towns' radios known from the start** (a setting, off).

### Changed

- **What is in use stays.** In a colony from before, every town you have worked, written to or shared research with keeps its whole set, and so do the 3 nearest towns of a faction you have a radio friend or a regular call in.
- **A faction's main town keeps everything, and the Empire's towns stay alike.**
- **Everything asks the town now, and not its faction.** Only a town with HF is a beacon or works a contest. Only one that sends VHF or up helps passive radar or carries propaganda. Mail and calls by satellite need somebody there who works satellites. A town with no set is reached on foot: a runner's offer, and research by road.
- **An enemy with only a receiver can still read plain mail.**

### For modders

- **Parts of a town's radio are Defs** (PhobosTownRadioPartDef): bands, modems, odds by tech level and people, and what the land and beliefs add. A kit that names its factions is kept whole unless it says mixed.

### Dev actions

- **Towns: list their kinds and radios**, **Towns: draw every radio mix again** and **Towns: somebody tells of the nearest**.

### Dependencies

- Needs D'thorga Framework 0.446.0 or later.

## [0.197.0] - 2026-12-04 - Draft

Radio mail, the last of its 6 slices: who else reads your mail, on the owner's word. It needs D'thorga Framework 0.444.1. Every figure is authored. **Two settings are new, and both are off at first: Enemies may read plain mail, and False letters.**

### Added

- **Code books**: a colonist writes one at a radio station in about 4 hours, and you take it to a town, to another home, or along on the road. **What is written with it nobody on the way can read**, and it has a red wax seal. A town that is trusted with one gives 4 goodwill, once.
- **Enemies may read plain mail** (a setting, off): an enemy whose radio hears a report of yours may act on it. A caravan may be ambushed, and a home that wrote how few live there may be raided. **The letter says which report they read, when, and on which stretch.** Microwave and what goes by hand are never overheard.
- **Towns ask you to meet them half-way**: until a day they name, their people are at a place between you, and a caravan trades there as if it were at the town.
- **False letters** (a setting, off): some of those letters are an enemy's, who waits there. **Each has two things wrong with it that you can see**: the first postmark, and the stamp, the signature or the season. Have it looked at closely, or ask the town by mail.
- **Mailbags**: what is too big for HF, where you have nothing faster, goes by hand. A town packs it for a caravan to fetch, or you pack it for another home. It opens by itself once it is there.

### Changed

- **The mail window says Sealed or Plain** where you write, and lists your code books under Places.

### Dev actions

- **Mail: a false letter**, **Mail: a town asks to meet you**, **Mail: enemies have read of every caravan (ambush)**, **Mail: what was read is acted on now**, **Mail: code books with everybody near** and **Mail: a mailbag at home**.

## [0.196.1] - 2026-12-04 - Draft

A vehicle's radio is there to see and to use, or says it is gone. **No setting is new or changed.**

### Fixed

- **An aircraft over a map calls factions on its aviation radio, and a boat on its marine radio**, as they already did on the road and in flight. Until now only a dual-band radio or an HF set gave a vehicle on a map its Call a faction button. Few towns have those bands, so a dual-band radio still reaches more of them.
- **A vehicle that came with a radio and has none now says so**: Call a faction is there with people aboard, greyed out, saying its radio is gone, and its Comms system shows an amber "radio: missing". A civilian truck that never had one shows neither.

### Dependencies

- With Vehicle Framework, needs D'thorga Framework 0.444.0 or later.

## [0.196.0] - 2026-12-04 - Draft

Radio mail, slice 5 of 6: the world writes to you, on the owner's word. Every figure is authored, and every line of the letters is ours. **One setting is new: Strangers write to you, on.**

### Added

- **Towns write to you by themselves**: news, thanks for a favour, a new leader, or whether you are alive after a raid. They come as any mail does, and **an answer counts when it gets there**.
- **Towns ask for things**, and pay a fifth over their worth. The letter has a button that loads a caravan; at the town the caravan has one to hand them over. A gift with all of it inside counts too.
- **Towns invite you to a feast** on a day to come. Whoever of yours stands there then is a guest, with a good mood for days and 8 goodwill.
- **Two towns fall out, and ask what you think**: stand by one, urge peace, or stay out of it.
- **People you have met write, weeks later**: a guest you healed, a prisoner you let go, a trader you dealt with. Some send a present. Some ask to come and live with you, and it is the same person who walks in.
- **A colonist's family writes** to them from wherever they are.
- **Strangers write**: a prince with silver to move, oil for the knees, a map, a newsletter, a chain letter, a child who is ill. Most are having you on, a few are not, and the letters read the same. Silver is lost only if you send it.
- **A letter that is not for you**: send it on and two towns thank you, or open it and learn what is in it.
- **The last letter**: a town you wrote with is wiped out, and what they wrote before still comes.

### Dev actions

- **Mail: one of everything the world writes**, **Mail: what comes of the world's letters, now**, **Mail: everybody met writes** and **Mail: log the world's letters**.

## [0.195.0] - 2026-12-04 - Draft

The huge radio telescopes work with twelve other mods, each only where you have it. The owner's go of 4 Dec 2026: "go ahead with the remaining mod ties too". Every figure is authored. **One setting is new**, on the Radar page under Huge telescopes, and only with Vanilla Gravship Expanded - Chapter 2.

### Added

- **InterRim Ballistic Missile**: a telescope hears the hidden relays of its submarine quest, and the world map shows a ring round each. A bigger telescope draws a smaller one.
- **Vanilla Gravship Expanded - Chapter 2**: while a telescope's radar watches, your gravship is found sooner. Listening gives nothing away. **New setting: "Telescope radar makes your gravship easier to find", on.**
- **Vanilla Gravship Expanded - Chapter 1**: the pulsar clock gives a black box about 12 gravdata a day, and navigators can study the stars at the dish and the bowl.
- **Research Commission**: whoever pays you for research asks for telescope time more often, and brings 600 points for it, never more than half of the project.
- **Vanilla Outposts Expanded**: a science outpost within 12 tiles of the valley telescope works its tapes out.
- **Vanilla Ideology Expanded - Memes and Structures**: cloud, fog and rain no longer stop the rite to read the stars at a ritual spot within 30 cells of a telescope that works.
- **Real Ruins**: 1 tape of the sky in 20 holds an old beacon that leads to a ruin.
- **Vanilla Skills Expanded**: an expertise in radio astronomy, 10% faster with tapes for each level.
- **Vanilla Trading Expanded**: a meteorite with ore in it is news once your radar sees it. The price falls by about a sixth when it lands, and comes back 15 days later. Sell first.
- **RimTalk**: colonists may talk about the newest great find, for three days.
- **Vanilla Books Expanded**: a newspaper printed within ten days of a great find opens with it.
- **Vanilla Achievements Expanded**: eight achievements, from the first pulsar to "It was the oven".
- For modders: SkySenderDef for a hidden place that sends, astronomers on the valley, and the stat PhobosRadio_TapeSpeed. The modding guide says how.

### Save compatibility

- Safe to add to a colony, and any of the twelve may come or go. **Removing this mod while you keep Vanilla Achievements Expanded** leaves that mod eight empty cards in the save.

## [0.194.0] - 2026-12-04 - Draft

The last slice of the upgrades the owner chose on 3 December: the far future, behind four new spacer research projects. Every figure is authored unless the record gives its source. **No setting is new**; the description of "Rain weakens microwave links" now covers the laser too.

### Added

- **Subpersona operator, for every station**: it keeps radio watch by itself, so no call is missed and nobody need sit there. It wakes somebody only for raiders, other danger on its way, or a colonist calling for help. Chats, pictures and strange signals still wait for a person.
- **Adaptive array, for the mast**: a ring of eight small antennas that beams at everyone it talks to on 2 m and 70 cm, and makes your machines' noise and any jammer a tenth as strong.
- **Laser head, for both microwave dishes**: with one at both ends, a link runs at up to 10 Gbit/s in clear air. Rain, snow, fog, blown sand and smoke stop the light, and the link goes back to its own band by itself.
- **Superconducting coils, for the four shortened dipoles**: the short wire is as good as a full-size one. Capacity hats then add nothing.
- **Preamplifier cooler, for the six antennas that look up**: about 2 dB more on 70 cm toward a quiet sky, hardly anything on 2 m.
- **The kettle**: a station that has sent data for over an hour says that somebody has put the kettle on it. Nothing comes of it.

### Changed

- **The antenna preamplifier is drawn on the antennas that look up**: a small box on the pole or strut, also on those already built.
- **What stands at an antenna takes its power up the coax**: the first working station on the cable draws it, and no conduit is needed.

### Save compatibility

- Safe to add to a colony. Nothing changes until an upgrade is fitted.

## [0.193.0] - 2026-12-04 - Draft

Huge radio telescopes: a dish, a bowl and a whole valley, all three to be tested as one. The owner's go of 4 Dec 2026: "go ahead with all three, pictures included!". Every figure is authored unless its note says otherwise. **Three settings are new**, all on the Radar page under Huge telescopes.

### Added

- **The great dish telescope**, 13 m across, on a tower of 7 by 7. It turns to follow nearly all of the sky, hears the highest notes, and is the best satellite antenna there is. In a strong wind it lies face up and waits.
- **The great bowl telescope**, 25 by 25, sunk in the ground. Its receiver slides over it on three cables. It finds pulsars best, and no wind stops it.
- **The valley telescope**, on its own place in the world, built in four stages by those who live there and the caravans that supply them. What is built stays if they leave.
- **Tapes**: a telescope fills one every 6 hours, and a researcher works it out at a research bench for 100 points. Noise from your own machines makes it deaf.
- **Great finds**: a first of its kind finishes half of the project in hand at once, to 2,000 points. Each world has its own fifty pulsars, its own chemistry in its clouds, and its own other galaxies.
- **The telescope window**, with eight pages drawn from the numbers themselves: the sky over you now, pulsars, chemistry, rocks, galaxies, the signal, the book of finds and the valley. Beats are shown as light as well as sound, and nothing flashes fast.
- **Radar for rocks**: a meteorite is seen hours or days before it lands, with where, when and what it is made of. Other things that fall are seen coming too, and a solar flare is heard about 5 hours early.
- **The pulsar clock**: four pulsars timed make radars tell numbers better, find a pirate station a night sooner, and let a caravan in touch by radio travel 6% faster.
- **A signal that is not natural**, once in a long while, with a picture of its own for each world. Answering it may bring visitors, friendly or not, and a warning says so first.
- **Quiet hours, the oven, telescope time for friendly factions, recreation beside a telescope, and prints of any find** for a wall.
- **Settings: Research from huge telescopes** (Strong), **Telescope radar sees what falls** (on), **Answering a signal from the stars may bring visitors** (on).

### Save compatibility

- Safe to add to a colony. Removing the mod takes the telescopes, the valley and the finds with it; research done stays.

## [0.192.0] - 2026-12-04 - Draft

The radar slice of the upgrades the owner chose on 3 December. Every figure is authored unless the record gives its source. **No setting is new or changed.**

### Added

- **Passive radar, for the radio terminal**: it sees aircraft and drop raids to about 100 km by the echoes of a town's broadcasts, or of your own evening programme from another station, and sends nothing. **It needs a VHF antenna well away from your machines**; its pane says how far it follows a drop.
- **Optical tracker, for the three fire-control radars**: a camera that follows a target through any jamming, day or night, about half as far as the missiles reach. Rain, snow and fog blind it.
- **Ready rack, for the three launchers**: they hold twice as many missiles (8, 6 and 2) and take half as long between launches. Launchers have an Upgrades button now.
- **Frequency agility, for the radars and fire-control radars**: they see about 1.4 times as far through a jammer.
- **Moving-target filter, for the radars**: an aircraft below 100 m is seen as well as one in clear sky. Little in the game flies that low.
- **Watch alarm, for the radar console**: a bell for an unknown aircraft, missile or shell when nobody is at the scope, once an hour at most. Raids the radar holds ring without it, as before.

### Changed

- **The radars' towers are drawn**: the antenna turns at the top of a lattice tower on every radar that has one, also those already built.
- **The phased-array antenna is drawn**: an array with four sloping faces stands where the larger fire-control radars' dishes were, and nothing turns.
- **The Upgrades window says what a radar's upgrade does at that very station**: how far off it sees without and with it.

## [0.191.0] - 2026-12-04 - Draft

Ask, and it comes: the fourth slice of radio mail. Every size, hour and goodwill figure is authored. **No setting is new or changed.**

### Added

- **An Ask part in the mail window**: pick a town, tick what you want, and one press sends it all. Only the asking goes there, so it is small; the answer is what costs time on the air. Questions are counted by themselves, eight at a time for each home, so they never keep a letter waiting.
- **Prices**: what a town's trader has and asks, what they pay for what you have, how much silver they have, and when new stock comes. They are the prices your best negotiator would be given there.
- **Compare prices**: the last list from every town side by side, with a frame round the best price for each thing. A town that has had new stock since is marked old.
- **News**: a few lines about how things stand there, every one of them true: the weather, what their trader has and lacks, who else trades near them, whom they are at war with, and what settlement near them is no more.
- **HF openings**: a picture of the next seven days, for up to four places at once: which band opens, at which hours, and whether speech gets through or only Morse. It takes in the luck of each day, so it is what will be, but for solar flares.
- **A lead**, for 8 goodwill: somewhere near you that is worth a journey, with a sketch map of the country between. It is one of the game's own quests and is kept among them. With Odyssey it is one of those that traders pass on. If they know of nothing, the goodwill comes back.
- **Every few days by itself**: prices, news and HF openings can be asked for every 3, 7 or 15 days, with nobody at the desk. Up to 12 of these. One that cannot go says why.
- **Ask again**, a button on each of these letters.

### Changed

- **The scanned book has moved from Write to Ask.** Its size, goodwill and wait are as before.

### For modders

- **More that can be asked for** is a SatelliteMailDef with asked set to true. repeatDays lets it be ordered, perTown counts the wait for each town by itself, and leads lists quests for a game without Odyssey.
- **A kind of message can draw on the letter's paper**: its worker implements Phobos.Radio.UI.IMailDrawing.
- **Dev actions**: Mail: answers to everything asked; Mail: standing orders due now.

## [0.189.1] - 2026-12-04 - Draft

Less work for the same play. In the owner's colony the radio net took about 1.1 ms of each tick, the dearest thing D'thorga mods do there. Every link, figure and reading comes out the same. **Needs D'thorga Framework 0.442.1: install both together.** **No setting is new or changed.**

### Changed

- **The noise at an antenna is added up once a pass**, not again for every radio weighed against it.
- **A hand-held's own end of a link is worked out once a pass**, not once for each station, and a radio that takes no upgrades is no longer asked for them.
- **A link's sheet of figures is put together when it is read**, not for every link that is tried and beaten by a better one.
- **What a wall or rock costs a signal is worked out once for each kind**, not for each line that crosses it.
- **The Log tab looks for radio friends once a second while it is open**, not twice every time it is drawn.

## [0.189.0] - 2026-12-04 - Draft

Your own people by mail, the third slice of radio mail. Needs D'thorga Framework 0.442.0. Every figure is authored. **No setting is new or changed.**

### Added

- **Who is away is on the mail's map**: caravans, convoys and aircraft stand where home last heard their radio. The selected one shows its trail, there and on the world map.
- **Overdue**: one that falls silent past the hour it gave opens one message by itself, with when and where it was last heard. A routine letter says when it is heard again.
- **A report from the road** each day at a halt: how far, what happened, wounds, fuel and food. Trouble comes at the side, and one that cannot go on opens by itself.
- **Letters to the road**: pick somebody under Away from home, in Write. It is read out by radio, or they fetch it at a place that holds your mail, where they also leave their own.
- **Letters in somebody's own hand**: people away write home in the evening to whoever they miss, in one of eight manners by their traits. The reader is happier for four days and writes back. Colonists lent to another faction write too.
- **Your other homes report** to one of them: people, food, stores, what runs low, and what is wrong in their fields, works and sickbeds. A button puts what they ask for in a caravan's load.
- **Far places say when something is wrong**, or fall silent: relay masts and posts with data gear, and the depots and outposts beside them.
- **How often each of your own writes**, under Who writes: trouble only, daily or weekly.
- **A patient's readings**: send them by mail to a friendly town's doctor, or a better one at another home. The answer helps whoever tends or operates on that patient for three days. The patient needs a powered vitals monitor.

### Changed

- **The alert for those not heard from** also says where home last heard their radio.

### For modders

- **A manner of writing is a LetterMannerDef**, and what homes count is storesWatched in the rules Def. FarPlaces.Register adds a sort of far place. The modders' page for the radio has the rest.

## [0.188.1] - 2026-12-04 - Draft


### Changed

- **The radioisotope cell's description warns that a blast can open it**: from D'thorga Framework 0.441.1 a cell may crack with its station, by the setting When a radioisotope generator or cell is broken.

## [0.188.0] - 2026-12-04 - Draft

Mail across the planet, the second slice of radio mail. Every figure not sourced in the docs is authored. **No setting is new or changed.**

### Added

- **An HF modem** for the HF station, the radio terminal, and a radio desk with the all-mode transceiver. Letters and pictures then cross the world with no satellite and no relays, whenever a band opens. Nothing over 120 kB goes by HF. It needs the new
  research **HF data**. Every town with an HF set has a modem already.
- **Places that hold your mail**: up to three friendly towns and places of your own. A letter goes to the one from which it arrives soonest, waits there for a band, a satellite or a link, and goes on. Its postmarks name each place.
- **A mailbox for relay masts and relay posts**, fitted by a caravan for 25 steel and 3 components. If the place is destroyed, the mail it held is lost, and you are told what.
- **A tab, Places and hours, in the mail window**: the four hours a day at which your stations connect by themselves, who holds your mail, and at which hours of the day HF reaches each.
- **Working the mail**, new radio watch work: somebody at the station connects at once, and with a weaker signal than the machine needs. They have a word about it in the log.
- **An echo**: an empty message that comes straight back and says which way it went and how long it took.
- **A radio strip along the bottom of the mail window**: each crossing by HF as it happens, on a falling picture and block by block. Click one in the list to see it again.

### Changed

- **The map in the mail window draws HF in amber**, and a way that is still shut as a dotted line that says when it opens.
- **The setting Show microwave links and data on the world map** also draws a thin amber line where mail crosses by HF. Its default is as it was: on.

### For modders

- A mode's modem may have hfOnly, fadingDb and largestKilobytes. A world object that implements IMailboxSite can hold the colony's mail. The way PhobosRadio_ByHF is there for postmarks. The modders' page for the radio has the rest.

## [0.187.0] - 2026-12-04 - Draft

Beams and dishes: four upgrades for the mast and the microwave dishes. Every figure not sourced in the docs is authored. **No setting is new or changed.**

### Added

- **A link beam for the mast**: a small beam clamped under the antenna and aimed once, with its own button, at one far place. Along that way the mast sends and hears several times as strongly; every other way it is as it was. It is drawn on
  the mast, pointing where you aimed it.
- **A dish tower for both microwave dishes**: the dish stands 20 m up and sees farther over the planet's curve and over hills. The Upgrades window says how far, here.
- **A one-watt radio for both microwave dishes**: ten times as strong on every band, for rain and for long links. It goes with the dish to a relay mast or post.
- **A troposcatter set for the large microwave dish**: a link past the horizon with no relay between, about 120 world tiles on flat ground, at up to 6 megabits a second. Both dishes need a set. Hills weaken it and do not stop it. It draws 1,000
  W more while aimed that way, and works from homes and relay posts, not relay masts. The link sheet draws the beam meeting high in the air.

### Changed

- **The microwave windows name what is fitted to a dish**, as two of a kind may now differ. Of several at a mast or a post, the best fitted serves a link first.

## [0.186.0] - 2026-12-04 - Draft

Four upgrades for stations and amplifiers. **Needs D'thorga Framework 0.440.0.** Every figure is authored and labelled in the docs. **No setting is new or changed.**

### Added

- **A radioisotope cell for any station**: 70 watts day and night, for good, after Fabrication. A radio desk needs nothing else, ever. An HF station that only listens lasts days of power cut with it and a battery. It warms its room. It
  takes uranium, or plutonium where Dubs Rimatomics is active.
- **A speech processor for the HF station**: your speech is easier to follow at the far end.
- **Diversity reception for the HF station**, after its second transceiver: it hears a band on two antennas at once, so one fills in as the other fades. It needs two antennas that both work that band, and the station's pane names the bands.
- **A harmonic filter for both linear amplifiers and the HF station**: strong signals no longer spoil nearby television. Both amplifiers have an Upgrades button for it.

### Changed

- **A station battery that has cut out waits for some charge** before it starts the station again, so a station on its own solar panel no longer comes and goes with every little charge.

## [0.185.0] - 2026-12-04 - Draft

A radio telescope in orbit. Every letter, name and text of it is agent-authored, for the owner's review.
**No setting is new or changed.**

### Added

- **The radio telescope satellite**, after its own research, radio telescopes in orbit. It listens to the cold hydrogen between
  the stars, one strip of the sky every 6 hours, far above the noise of your machines. Its picture is AI-generated (OpenAI): the
  second try of the big-dish satellite, kept for another use.
- **Every world has a galaxy of its own**, made from the world's seed: how many arms, how tightly wound, where you sit in it, how fast it turns, and nine clouds nobody has listed.
- **The sky map**, a button on the telescope and on radio stations: the sky by strength or by speed, the line at the place under the mouse, and the galaxy from above once somebody knows how it turns. Click a strip to have it heard
  next. The button's picture is drawn by script.
- **Strips come down as data** when the telescope passes over a home whose station has a data modem, or a far ground station. A researcher then works each out at a powered research bench, in about half an hour, for 20
  research points.
- **Findings, with who made them**: clouds, how many arms there are, how the galaxy turns, and the whole sky, each with a letter. The great ones give 250 research points and a cloud 60. Finders are glad of them, and the whole colony
  is when the sky is complete.
- **Finders name the clouds and the galaxy**, and you can rename both on the map.

### Changed

- **The launch silo and satellites on the world map say what they are for more fully**, as not every satellite passes calls on.

## [0.184.0] - 2026-12-04 - Draft

Radio mail, slice 1: the inbox. Needs D'thorga Framework 0.439.0, which keeps the mail and has its one new setting, **Most mail kept**.

### Added

- **An inbox.** Everything that comes by mail is kept: towns' answers, pictures, books, what your other homes send, and all that researchers write. Press **Mail and data** on any station. You can search it, pin a letter, mark it
  unread or throw it away.
- **Letters on paper**, with a stamp in the sender's colours, a signature, and a **postmark for where it was written and where it came to**. Under it stands the way it really came, place by place, with the times.
- **A world map across the top of the mail window**: the land round your places, the night moving over it, and everything under way on its line. Click a town to write to it.
- **Four grades of urgency**: Routine, Priority, Immediate and Flash. The more urgent goes on the air first, ahead of what still waits, and an answer comes back as urgent as your letter. Nothing already crossing is broken off.
- **Each grade makes itself known in its own way** (the owner's card, 4 December 2026): Immediate and Flash open by themselves, Priority comes as a letter at the side of the screen, and Routine lights one alert and **an amber lamp on your
  radio stations** while it waits.
- **Who writes**: for every sender, choose how their mail makes itself known, or block them. They are never told. A stranger's first letters only ever count as routine, whatever they write on them.
- **Answer**, and buttons that do what a letter is about: open the picture album or the joint research, say yes or no to a town's question, show the book that came.
- **Dev actions**: Mail: a letter of each grade; Mail: fill the box.

### Changed

- **What came as one of the game's own letters, or as a line at the top of the screen, now comes as mail**: answers from towns, letters and pictures between homes, books, data waiting to be printed, and researchers' notes. Losses and refusals still come
  as they did. What a letter brings (goodwill, mood, notes, a book) comes whether or not you keep the letter.
- **The mail window is bigger and has four panes**: Inbox, Under way, Write, and Who writes. All that it did before is under Under way and Write.
- **A researcher you have blocked does not write first.**

## [0.183.0] - 2026-12-04 - Draft

The big satellite. Needs D'thorga Framework 0.436.0.
**No setting is new.** Satellites age now also decides whether a big dish may stick; its default, on, is unchanged.

### Added

- **The big-dish satellite**, for the late game: a geostationary satellite whose ten-metre dish opens in orbit like an umbrella.
  **A plain UHF hand-held reaches it**, with nothing to point, from about a third of the world. It carries 12 conversations at
  once, aircraft on military UHF, and mail. Its research is unfolding dishes, after geostationary satellites. Its picture is
  AI-generated (OpenAI).
- **At a camp or a site, a UHF hand-held in the open calls home through it**, standing, walking or at work, with no vehicle there. The radio button says so.
- **Now and then its dish sticks**: about one launch in ten, for 3 to 15 days, with a letter each way. Until it opens it works as an ordinary geostationary satellite. Turn Satellites age off and none ever sticks.
- **The flat satellite antenna**, a fitting for any land vehicle or boat with a dual-band radio. It is small, cheap and never turned. It reaches the big-dish satellite on the move, and is too weak for an ordinary geostationary
  one. Its picture is drawn by script.

### Fixed

- **A geostationary satellite's launch letter is true of it.** It said the satellite comes back over the same places every lap; such a satellite never moves in the sky. The launch button says so too.

## [0.182.0] - 2026-12-04 - Draft

People in orbit: trade ships, by your own radio. Every line said by a crew or a child is agent-authored, for the owner's review.
No setting is new or changed.

### Added

- **Hail a passing trade ship from your own radio station**, with no comms console. Right-click the station and choose Hail, or use a worn hand-held radio. It needs a powered orbital trade beacon, as at the console, and a
  signal that reaches the ship. The console works as before.
- **Hear a trade ship coming**: up to 6 hours early, with what kind of trader it is. A sky antenna gives 1 to 3 hours, a tracking beam 3 to 6, a mast usually none. Somebody must be listening at a radio; nobody is woken.
- **With no comms console, your radio tells you of ships**: whoever listens says that one has come, within an hour, and when it leaves.
- **A QSL card from each ship**, with a picture of the ship over the planet, and an award for the first ship you work.
- **Children can ask a ship's crew questions** (needs Biotech), once for each ship. The child who asks learns a great deal, and other children in the same room about half as much. All of them remember it fondly, and a letter
  has what was said. Children free to learn choose it by themselves.
- **The station lists the ships it hears** and how long they stay, and tracking beams and dishes stand straight up at one when no satellite is up.

## [0.181.0] - 2026-12-04 - Draft

Calls by far ground stations, and more ways home for a road camera: the owner's answers to four cards on 0.179.0 and 0.180.0 ("Voice calls too", "Add both", "The picture holds its channels", and nobody needed at the radio for the ambush bonus, which stays as it was).
No setting is new or changed.

### Added

- **Calls go by a far ground station too.** A relay mast or relay post with a satellite radio and a sky antenna now talks to satellites with those, and the microwave links join it to home. So home can call a far town, or be reached by a convoy, through
  a satellite that only the ground station hears. The call menu names the place, and a satellite's own pane lists it among those it hears.
- **A road camera's picture has more ways home.** It may go through relay masts and posts with a data relay by radio, and through satellites, as well as straight home or by microwave: three hops at most, the microwave links between two places counting as one.
- **On Follows the signal, half the picture goes through a relay that has channels for no more.** A mast has two channels, so it can take in half a picture and send it on by radio.

### Changed

- **While you watch, the picture holds its channels.** It takes them when the window opens and gives them up when it closes. A new call may then find the relay or the station full. Urgent calls, colonists in a fight and orders to vehicles still push the picture
  aside. With the window shut nothing is held, and the ambush bonus works as before.
- **A relay that takes the picture in by radio and sends it on by radio needs channels for both**: four for a whole picture, which a relay post has. One that sends it on by microwave needs two, as before.
- **Data crossing a home station makes way for the picture**, as it does for a call.
- **A relay's pane says calls and pictures**, where it said calls.
- **The guide says that hand-helds worn at home use channels too**, which matters to a picture that comes straight home: a base station with its second transceiver has two free only while nobody there is on one. The radio terminal has four.

### For modders

- **A new kind of channel use, PhobosRadio_KindRoadPicture**, order 95: served after the guard net and before colonists talking at home.
- IGroundSite has a new member, Node(): the place as a relay, or null while it does not work.
- PictureWayRule finds a picture's way through relays, and needs nothing of the game.

## [0.180.1] - 2026-12-04 - Draft

Own pictures for the road camera, data relays, the slow-scan console and letters. Not yet seen in game. No setting is new or changed.

### Fixed

- **Four buttons and fittings had borrowed another's picture, and have their own now**: the convoy's Road camera button and the
  slow-scan console (both showed the slow-scan camera kit), a caravan's button to fit a relay for data (the signal icon), and
  letters sent by satellite or between your homes (the game's unopened letter). AI-generated on a local PC.

## [0.180.0] - 2026-12-04 - Draft

Road cameras: see the road through a convoy's own camera, from home (slice 6, part 2, on the owner's "Go with Slice 6, please! ^ ^"). **Needs D'thorga Framework 0.430.0: install both together.** No setting is new or changed.

### Added

- **A convoy has a Road camera button on the world map**, when one of its vehicles has the remote control kit or a slow-scan console. It opens a live view of the road ahead, as home sees it: the hills, the trees and stones of the
  biome, a dirt, stone or asphalt road or a railway, or open water for a boat, by the hour's own light and in the weather there, with the headlights on at night and a town's lamps when it is the next thing on the way.
- **The picture must get home.** It needs a clear signal and two channels, straight to a home station or to a relay mast or relay post. A relay needs a data relay and microwave links to a home, and then the picture comes from as far as they reach. The window says which way
  it comes, or what is missing.
- **A weak signal makes it coarse and jerky before it goes**, with How fast a data link runs on Follows the signal. On its other choices the picture is whole or not there.
- **Home sees an ambush coming through the camera**: each way out of it is 10 points likelier, besides the 10 for a warning by radio.
- **At a halt the camera serves as the slow-scan camera kit** for advice by radio, while its picture gets home.
- **On the world map the way the picture takes is drawn** while you watch it, under the same setting as the microwave links' beams.

### For modders

- RoadView paints the view and needs nothing of the game. BackboneWeather.Falling says what falls at a tile, rain or snow.

## [0.179.0] - 2026-12-04 - Draft

Far ground stations: satellite mail goes up and comes down away from home (slice 6, part 1, on the owner's "Go with Slice 6, please! ^ ^"). No setting is new or changed.

### Added

- **A relay mast or a relay post can be a ground station for mail satellites.** Send a caravan there with one of your own packed sky antennas, tracking beams or satellite dishes, and press Set up ground station. The satellite radio
  takes what a station's wide data modem takes (20 steel, 3 components and 1 advanced component) and stays there; the antenna can be taken down again.
- **Satellites then have more passes to use.** Mail goes up and comes down over the ground station as well as over home, whichever is sooner, so answers come back earlier. A satellite that never passes over home can serve it too.
- **None of your machines' noise reaches it**, and its mail takes none of your radio channels. A geostationary satellite that stands too low at home may stand high there.
- **Microwave links carry the mail between it and home**, so it must be joined to a home by them. What it passes on is no faster than those links' slowest.
- **The satellites' windows show it**: Show passes has a card for each satellite over each ground station, with its arc and speeds, and the mail window says by which place a satellite is used next.
- **On the world map a thin green line runs up to a satellite while mail crosses**, at home, at a town or at a ground station, under the same setting as the microwave links' beams.

### For modders

- **A relay of your own on the world map** can be one too: implement IGroundSite (an IDishSite with an antenna and a radio) and offer GroundStations.ForCaravan's buttons.

## [0.178.0] - 2026-12-04 - Draft

Faint voice lines count everywhere (the owner, on the Decisions page, 4 Dec 2026: "Everywhere"). **Needs D'thorga Framework 0.429.0: install both together.**

**All of this is for "How fast a data link runs" on "As clear as the signal is", the default.** On the setting's other two choices nothing changes.

### Changed

- **Every radio that carries speech reaches further.** Two ends are in touch from 0 dB to spare, where it took 6: hand-helds and vehicles at home, caravans and aircraft on their way home, relays, satellites, HF, and calls to towns. Over open
  ground 6 dB is up to twice the distance, where the curve of the world allows it. At the edge about 81 words in 100 get through, so advice teaches less and calls take longer, as 0.177.0 made them.
- **The coverage maps count the faint reach too**, and the HF bands tab's forecast for speech.
- **A convoy on a faint line says so**: its radio line tells how many words in 100 get through.
- **Orders to a vehicle with nobody aboard still want a good line**, and so does slow-scan driving. Such a vehicle takes Morse or digital home before a faint voice line, so it loses no reach it had.
- **Radio friends, neighbours' calls and the logbook's list of who is in reach count faint lines too**, which 0.177.0 had left out.
- **A call for help or a sighting over a colonist's own weak line can lose its detail**: about one in ten on the weakest line, one in 140 on a fair one. Home then hears who called, but not what is wrong, or not from which side. Nobody is
  sent by themselves for a call whose detail was lost, as with one passed on.
- **The description of "How fast a data link runs" says all this.**

### Fixed

- **A call to a town could go over a relay too weak for it.** 0.177.0's search for faint lines counted every hop from 0 dB, a relay's own data hops among them, which need a stronger signal than speech does. They want 6 dB again.

### For modders

- LinkEvaluation.InTouch is from 0 dB for speech where words are counted; Workable is the old line. SpeechLines.LeastDb(mode, rules) is the one place that says how little counts.
- RelayNodes.BestChain, HfReach.Best and SatelliteReach.Best take faint, in place of the first two's least margin of 0.177.0.
- RadioDuty has ByFaint, true by default: whether a faint spoken line will do for it.

### Save compatibility

Safe to add. Nothing new is saved.

## [0.177.0] - 2026-12-03 - Draft

Voice by the words that get through (the owner, 3 Dec 2026: "Go with Slice 7, part 3, please as well! ^ ^"). Needs D'thorga Framework 0.422.0, as before.

**All of this is for "How fast a data link runs" on "As clear as the signal is", the default.** On the setting's other two choices nothing changes.

### Added

- **The link sheet says how many words get through**: **Words heard**, about 81 in 100 on the weakest line that still counts, 95 on a fair one and 99 on a clear one. It is worked out from the signal, by measurements of real FM and single
  sideband radios.
- **A town too faint for a good line can be called.** It is the last thing tried before digital: after a good line, a satellite and Morse. Requests, help from a town's doctor or mechanic, and talks with a hostile faction may go
  over it; chats and regular friends still wait for a good line.

### Changed

- **Advice by radio teaches by the words that get through**: half the skill gap on a clear line as before, nearer a third on the weakest (it was a quarter). The work goes slower as steps are said again.
- **Calling another faction follows the line.** What a request costs rises smoothly, from 10 goodwill for a trader on a clear line to the comms console's 15 on the weakest. The call window says how many words get through and how often a request
  is misheard: about one in four on the weakest line, one in 60 on a fair one, never on a clear one. A weak line takes up to a quarter of an hour longer. Morse loses nothing, as before.
- **A neighbour's call is a little longer on a weak line.**
- **Colonists' chats across the map are misheard by the words lost**, not only on a faint link, and so is a call for help one colonist passes on for another.
- **The description of "How fast a data link runs" says that it covers speech.**

### Fixed

- **A request could never be misheard.** A call to a town was only ever made on a good line, and only a marginal one mishears. On the default choice faint lines now count, so it can happen, and the window warns of it.

## [0.176.0] - 2026-12-03 - Draft

The weekly research net (the owner, 3 Dec 2026: "Go ahead with the weekly research net"). Needs D'thorga Framework 0.422.0, as before.

### Added

- **Once a week, at 21:00, the towns' researchers say on the air what they are working on**, each in a manner of their own. Somebody must be listening at a desk or on a hand-held; nobody is woken for it. You hear a town when its
  signal reaches you, even if yours does not reach it, and a faint one loses part of what it said. Read it all under **Joint research**, then **Research net**.
- **A town may ask for somebody to work with**, or answer when your listener says what you are researching. A letter says so. Begin that project with them before the next net and they add 15% more to your first papers.
- **Everybody who listens learns a little Intellectual**, and a colonist a town speaks of by name is glad of it for four days. Towns that heard you write to you first more often.

### Save compatibility

- Safe to add. The first net is on within a week. Nothing to set: it comes with **Research together with friendly towns**.

### For modders

- JointMannerDef has netWords, and RadioRulesDef has six figures beginning jointNet.

## [0.175.0] - 2026-12-03 - Draft

Towns by data radio (the owner, on the Decisions page, 3 Dec 2026: "Yes, all of it"). Needs D'thorga Framework 0.422.0, as before.

### Added

- **Towns in reach take mail by data radio, with no satellite**: letters, pictures and scanned books, and the papers of research together. Your station needs a **data modem**, and so does every relay on the way (a caravan
  fits a data relay at a relay mast or post); industrial towns and better have one already. **Mail and data** lists the towns in reach, says how long each thing takes, and uses the radio or a satellite, whichever is
  sooner. Far towns still need a satellite.
- **Letters from a town's researcher have lines of their own for the radio**, and speak of a satellite only when one carried them.

### Changed

- **Mail and data is offered as soon as one of your homes has a station with a data modem**, before any satellite is researched. The thin green line on the world map shows mail to towns too.
- **A town's letter, picture or book no longer says it came by satellite**, as it may not have.

### Save compatibility

- Safe to add. Mail waiting on the ground for a satellite may go by data radio instead, if that is sooner. A round of research on its way is untouched.

### For modders

- Letter lines about satellites should ask sky==true, where they asked way==mail. SatelliteMailDef has repliesBySatellite. DataWays.Between takes called: true for a call with somebody at the desk.

## [0.174.0] - 2026-12-03 - Draft

Data through relays: slice 7, part 2 of data over the radio (the owner, 3 Dec 2026: "Go with Slice 7, part 2, please!"). Needs D'thorga Framework 0.422.0, as before.

### Added

- **Relay masts and relay posts can send data on.** A caravan or convoy standing at one presses **Fit data relay**: 15 steel and 2 components from what it carries, the same as a station's data modem. It stays
  there, and goes with the mast if the mast is taken down or knocked down. The relay's pane says whether it sends on data or speech only. One of your stations with the **repeater** and a **data modem** does it too, with nothing more to fit.
- **Your own homes send each other things by data radio**, with no satellite and no dish: letters, pictures, copies of books, lessons and drawings. Each home needs a station with a **data modem**, in reach of the
  other straight or through up to two relays that send on data. At a data modem's top speed a lesson takes about 3 hours of game time and a book about 1. **Mail and data** picks the radio or a satellite, whichever is sooner, and
  microwave before either. What has crossed stays across if the radio falls out of touch.
- **While something crosses by data radio, a thin green line with lights shows its way on the world map.** It has the microwave links' own setting, which is now called **Show microwave links and data on the world map** (on, as before).

### Changed

- **Picture swaps go as data through data relays** as well as straight, so far towns with a data modem no longer mean slow-scan.
- **Another colony's radar picture comes faster through data relays**: about every half a minute of game time at best, where tones through a speech relay bring one every 3 minutes.
- **The mail window opens at homes joined by data radio alone**, before any satellite is researched.

### Save compatibility

- Safe to add. Relays standing now pass speech only until a data relay is fitted. Mail on its way to another home may change to data radio before it has left the ground, if that is sooner.

### For modders

- A world object of your own can take a data relay by implementing IDataRelaySite. PhobosRelayPostExtension has dataRadio. DataWays.Between gives the fastest way for data from a home to another home or a town.

## [0.173.0] - 2026-12-03 - Draft

Pictures go by the link's speed: slice 7, part 1 of data over the radio (the owner, 3 Dec 2026: "Go with Slice 7, part 1, please!"). **All of it follows the setting How fast a data link
runs** (mod settings, Radar page, Data links) on **As clear as the signal is**, its default. On **In steps** or **One speed** everything here is as it was. Needs D'thorga Framework 0.422.0.

### Added

- **Picture swaps go as data between two data modems**: about 6 minutes of game time at the desk instead of 15, and the picture comes through clean. It needs a data modem on your station and at the
  town (industrial towns and up have one), in touch with no relay between. The menu says when a swap goes as data and how long it takes. Everywhere else a swap is slow-scan, as before: 15 minutes, and as noisy as the
  line.

### Changed

- **Another colony's radar picture is as fresh as its data link.** A clean VHF link brings a new one about every 3 minutes of game time, a weak HF one about every 23, and microwave all but live.
  Between two pictures, what only that colony's radars see stays where it was and fades; the scope says how many minutes old it is. **Contacts your own radars see are live, as before.**
- **A raid only a far radar sees is warned of a little later**, by one picture's time. A link too faint for the picture sends what its crew sees once an hour, so there it can be up to an hour later.
- **A remote gun's picture goes coarse before it goes.** On a weak signal the gun still fires, and aims worse the weaker it is, down to half as well; a little weaker still and the picture is lost. Before, the
  picture was lost at once at the first of those signals, so **remote guns now work somewhat farther out**. The vehicle's and the turret's panes say when the picture is coarse. A turret on coax is always sharp, and
  a gun that fires on its own is not affected.

### Save compatibility

- Safe to add. A picture swap under way as you update finishes as slow-scan.

### For modders

- RadioRulesDef has radarPictureMode, radarPictureKilobytes, radarPictureSlowestTicks, pictureShortfallDb, pictureLeastShare, pictureWorstAim, sstvTalkTicks and sstvKilobytes. A RadarContact has AgeTicks and the Tile it was seen
  over.

## [0.172.0] - 2026-12-03 - Draft

The big two for the sky, slice 3 of the gear for talking to orbit (the owner, 3 Dec 2026: "Go, pictures included").

### Added

- **The satellite dish**, three metres across on a 3 × 3 stand: the strongest antenna there is on 70 cm. With an antenna preamplifier it holds a geostationary satellite cleanly on a radio desk's
  own power, with no amplifier, and it carries the most mail in a pass. On 2 m a tracking beam is a little stronger. After communications satellites; 260 steel, 10 components, 60 W.
- **The bounce array**: four long beams on one mount, for bouncing weak-signal digital off things in orbit. They may stand lower in the sky than for any other antenna, so more far towns are in
  reach. 2 m only. It turns by itself to what the best open bounce comes off, and its pane says what that is and whom it reaches. After communications satellites; 320 steel, 10 components, 80 W.
- **Both are drawn as solid things that turn and tilt**: you see the dish's face or its back, its feed standing out in front, by where the satellite is.
- **The antenna preamplifier** fits both.

### Changed

- **A tracking mount follows only satellites its antenna can work.** The tracking beams work every band a satellite has, so nothing changes for them.

### Save compatibility

- Safe to add.

### For modders

- A sky mount's head may be a list of parts, discs and rods, drawn as one solid thing; skyGainByBand gives a band its own gain toward the sky.

## [0.171.0] - 2026-12-03 - Draft

Towns do things of their own accord: they write first, disagree, and give up waiting (slice J5 of joint research). Needs D'thorga Framework 0.419.0.

### Added

- **A town's researcher may write to you first**, every 12 to 24 days, and ask for help: a few hours at a bench, a log, a picture, some samples. **No costs nothing, and so does no answer.** If you do
  it they know you better, add 15% more to the next papers you share, and their faction thinks better of you (4 goodwill).
- **A town may ask to be taught something you have finished.** A researcher writes it up at a bench. In medicine, making and machines, that faction's doctor or mechanic by radio gets better for it.
- **What they asked for goes to them by itself** when you share no project: by satellite, or with somebody of yours who stays there. You can also pack it for the road.
- **Now and then their figures and yours do not agree.** Have the work run again at a bench, and the next notes are worth 15% more, whoever was right. Or let it stand, which costs nothing. The notes
  that came with it count either way.
- **A town kept waiting asks whether you are still there**, after 15 days without a sign of life from you. After 10 days more it closes the file: the project is yours alone again, and you lose 3 goodwill
  and a little of how well they know you. **No work is lost**, and you may begin again. Towns with no radio wait twice as long. Days on which nothing can get through do not count.
- **New setting: Towns close the file if you go quiet** (Calling page, on).
- **For modders:** how often each kind of thing is asked for when a town writes first, and new parts for a researcher's manner. See the modders' page.

### Changed

- **The message that something asked for is ready says how it goes to them.**

The words and every figure are agent-authored and wait for the owner's review.

### Save compatibility

- Safe to add to a running colony. Research under way goes on as it was, and the days of waiting begin when the save is first loaded.
- Before going back to an older version, answer what a town has asked of its own accord, or let it lapse.

## [0.170.0] - 2026-12-03 - Draft

The satellite manpack and the satellite dome, with the owner's picked pictures.

### Added

- **The satellite manpack**: a radio carried on the back whose antenna is set up once its user stops. It reaches a geostationary satellite, from a third of the world. After software radio.
- **The satellite dome** for a land vehicle or boat of 2,000 kg and up with a dual-band radio, working on the move. It shows on the vehicle. Fitted under Fittings and tunes. After software radio.

### Save compatibility

- Safe to add.

### Compatibility and limits

- **Home needs a powered tracking beam** to answer through a geostationary satellite.
- Where the dome sits was read from the pictures of 52 vehicles; on any other it has a place worked out for it, which may look odd.

## [0.169.0] - 2026-12-03 - Draft

Satellites for people on the road (the owner, 3 Dec 2026: "Go for Slice 2"). Needs D'thorga Framework 0.418.0.

### Added

- **The hand-pointed beam**: a light antenna for a hand-held, for low satellites. It takes both hands, so its user must have stopped, with nothing else to do. Too weak for a geostationary
  satellite. After local radio.
- **The radio button of somebody away from home** says what their antenna for the sky waits for, or which home it reaches.
- **Ready, and not yet in the game: the satellite manpack and the satellite dome** for vehicles and boats. Both work in the code; they come into the game with their pictures.

### Changed

- **A caravan's people call with every kind of radio they carry**, not only the most powerful. An HF manpack no longer silences the hand-held beside it.

### Save compatibility

- Safe to add.

### Compatibility and limits

- **Home needs an antenna of its own that reaches the satellite.** For low ones, a sky antenna or a tracking beam does.

### For modders

- A radio's skyAtRest says its skyGainDbi works only at rest. SkyGearExtension makes an item or a fitting an antenna that is pointed at the sky.

## [0.168.0] - 2026-12-03 - Draft

Research together with towns that keep no radio, and papers that go by road (slice J4 of joint research). Needs D'thorga Framework 0.417.0.

### Added

- **Tribes and medieval towns can share research too.** Such a town has an **elder**, with a name, a manner and words of their own. They help with what their people know, and with a good deal more in
  the fields they are good at.
- **A colonist who stays in a town reads your papers out**, and the notes home again, over the caravan's own radio: 100 points an hour, up to 400 a round. They learn from it, and think well of
  the visit. It works in towns that do have a radio as well, where no satellite serves you both.
- **Papers can go by road, in a case.** Press **Pack for the road** in the Joint research window. A case holds any amount of work. Take it there with a caravan, or send it as a gift by drop pod,
  airdrop or supply run. The notes come home by a caravan, by somebody who reads them out, or by the town's own mail if it has any.
- **The window says how long each way takes**, the quickest first.
- **A case can be lost on the road**, and the town's notes with it. Your own bench work never is: it goes with the next papers.
- **A caravan at a town has new buttons**: Research together, Read the papers out, Hand over the papers, Take the notes.
- **Call it off**: a round that goes by road or by voice can be stopped.
- **The town's letters know how the papers came**, and who sat with them.
- **For modders:** what a town asks for can be kept to towns with a radio, and a manner to elders. See the modders' page.

### Changed

- **You no longer need a satellite to begin.** A station shows **Joint research** by itself once a friendly town is within 60 tiles by land.
- **A last letter that cannot be fetched yet no longer holds up your next project** with that town.

The words and every figure are agent-authored and wait for the owner's review.

### Save compatibility

- Safe to add to a running colony. Rounds under way go on as they were.
- Before going back to an older version, let rounds by road and by voice finish, or call them off.

## [0.167.1] - 2026-12-03 - Draft

Everything that turns now turns smoothly (the owner's report of 3 Dec 2026: "a jerking motion, sort'a like every 60 degrees"). Needs D'thorga Framework 0.416.1.

### Fixed

- **Radars, fire-control dishes, missile launchers' rails, microwave dishes, tracking beams and the HF Yagi turn smoothly** at every game speed and frame rate. They moved on by game
  ticks, so at fast speeds a radar leapt 50 to 100 degrees between two frames.

### Changed

- **Radars turn more slowly, as real ones do**: 15, 12 and 6 turns a minute for the gap-filler, the air search and the long-range radar, the same at every game speed. The figures are
  agent-authored. What they see is unchanged.
- **A radar that loses power stops where it was**, and fire-control dishes and launchers swing round to a target instead of snapping to it.

### Save compatibility

- Nothing is saved. Safe to add and to go back from.

### For modders

- A radar's turnDegreesPerTick is now turnsPerMinute, and a fire-control radar's scanDegreesPerTick is scanTurnsPerMinute. Ten times the
  old figure is its old pace at normal speed; nothing is drawn turning faster than 40 a minute.

## [0.167.0] - 2026-12-03 - Draft

Upgrades that suit the antenna, and antennas that show them (the owner, 3 Dec 2026, of a lattice tower offered on a 160 m dipole: "The tower and any like it should resemble
visually what the upgrades can offer and vice versa"). Needs D'thorga Framework 0.416.0.

### Added

- **The Upgrades window shows the antenna with each upgrade on it**, drawn as it will stand on the map, and says what the upgrade would do by the sky for that very antenna: stronger or
  weaker to places 5, 30 and 80 tiles away. With decibels in Engineer display.
- **Upright feed**, for the 160 m and 80 m dipoles: the feed line itself becomes the antenna, for far places by night and better along the ground. A switch on the antenna makes it an
  ordinary dipole again whenever you want the region close by.
- **Reflector wires**, for the 160 m and 80 m dipoles: copper on the ground beneath, so less is lost in the soil. A little stronger close by over wet ground, more over dry.
- **Capacity hats** for the shortened dipoles, a **full radial field** for the trap vertical and the inverted L, and a **telescopic far mast** and **counterpoise wires** for the long wire.
- **A taller tower and a longer boom for the Yagi beam**: 27 m for 18 m, and five elements for three. The longer beam is stronger and narrower, and draws as it is.
- **Antenna preamplifier for both ground-planes and the mast**: a long cable no longer costs anything on receive, so they can stand far from the colony's noise.
- **Fan wires for the 30, 17, 15 and 12 m dipoles**, as the larger ones have.

### Changed

- **Upgrades that were never drawn now are**: the ground-planes' taller pole, and the mast's extension, longer collinear, aviation antennas and marine antenna. The mast's warning light
  rises with it.
- **The two masts' words are true on every band.** They said a taller mast sends less to the region close by, which is wrong on 160 m and 80 m: there every metre helps near and far.
- **An antenna with two masts pays for two**: 60 steel for telescopic masts, 400 steel and 4 components for lattice towers. The one mast of an inverted V costs what it did.
- **Taller masts help an inverted L** by the sky, where they did almost nothing: about 2 dB on telescopic masts and 3 dB on towers on 160 m.
- **Fan wires are no longer offered for the 160 m dipoles.** One that has them keeps them, and they can still be taken off.

### Save compatibility

- Safe to add to a running colony. Masts already raised stay, on every antenna. Going back to an older version loses the new upgrades, not the antennas.

## [0.166.0] - 2026-12-03 - Draft

Middle ways, from a look over every letter and choice window of ours (the owner's question and yes of 3 Dec 2026).

### Changed

- **A neighbour's letter no longer depends on one colonist.** If the one they asked for is busy when you open it, the button offers the best person who is free, and says whom they stand in
  for. The same goes for a message to pass on. Letters already waiting do it too.
- **A contract done for a settlement with your vehicles counts towards a favour** when its faction's goodwill has no room for it. Needs D'thorga Framework 0.415.0.

### Fixed

- **A faction that becomes an ally through your help says so by letter**, as it does after the game's own trade requests.

### Save compatibility

- Safe to add to a running colony.

## [0.165.0] - 2026-12-03 - Draft

What a town asks for in return, and what its own people gain (slice J3 of joint research). Needs D'thorga Framework 0.414.0.

### Added

- **A town now asks for more than bench work.** With its notes it may ask for a **log of your weather**, a **log of what your radar sees**, a **log of the HF beacons you hear**, a **picture**
  of something at your home, or **a few samples**. It asks only for what you can do at that moment, and mostly for what suits the town's own fields.
- **Logs keep themselves** while your station (and the radar, or the beacon monitor) has power, and never take longer than the next round needs to be ready. They go up with your next papers.
- **A picture is of one real thing**: a work of art by its title, an animal of yours by its name, or something built that the town works on too. A researcher goes and takes it.
- **Samples are something from your stores**, never silver: hand them over from a caravan, or send them as a gift by drop pod, airdrop or supply run. One more round goes while they wait.
- **Two other answers**, in the Joint research window: **Do bench work instead**, or **Say no**, which costs 3 goodwill.
- **Their next letter thanks you** for what you sent, and for who did it: what the sky did in your log, the farthest beacon, the picture's thumb.
- **The town's own people gain too.** After a medical project finished together, that faction's doctor by radio counts as 2 levels better, 4 at most; after one in making or machines, its
  mechanic does.
- **For modders:** what a town asks for is a Def, and a new kind of log needs no code. See the modders' page.

The asks, their words and every figure are agent-authored and wait for the owner's review.

### Save compatibility

- Safe to add to a running colony. Bench work a town had asked for before goes on where it was.

## [0.164.0] - 2026-12-03 - Draft

Cures for the colony's electrical noise, each for its own kind (the owner's choices of 3 Dec 2026).

### Added

- **Noise canceller**, for the radio desk, the radio terminal and the HF station: a second small antenna that silences the one machine loudest at the station's antenna, by 20 dB.
  It helps greatly where one machine makes most of the noise, and hardly at all among many equal ones. Select the antenna to see which you have.
- **Notch filter**, for the desk and the HF station: computers' whistles 15 dB quieter. The radio terminal does this already.
- **Second software radio**, for the radio terminal: eight channels instead of four, so it serves forty radios instead of twenty.
- **The radio terminal takes a Morse key**, as the desk and the HF station do.

### Changed

- **Ferrite chokes also keep noise out on HF**: 3 dB less of the colony's noise comes in along the coax. Chokes already fitted do this too.
- **The machine named as the loudest is now the loudest on that radio's own band, after its own gear.** A generator is far louder than a console on HF and not on VHF, and one that
  a noise canceller has silenced is no longer blamed.

### Save compatibility

- Safe to add to a running colony. Going back to an older version loses the new upgrades, not the stations.

## [0.163.0] - 2026-12-03 - Draft

The antennas that look up at the sky are in the game, with the owner's picked pictures.

**Your reach to satellites changes with this version.** Antennas now hear by height, as real ones do: a tall mast is weak toward a satellite high overhead, and **only a tracking beam
holds a geostationary one**. If yours goes silent, build a tracking beam. Or set How fast a data link runs to One speed, and every antenna hears satellites as before.

### Added

- **The sky antenna**: cheap, no power, for every low satellite. After local radio.
- **The large sky antenna**: hears nearly alike over the whole sky, so a low satellite is held from soon after it rises until it sets, and each pass carries more mail.
- **The tracking beam**: it turns and tilts to follow each satellite, the one with your mail first, and just holds a geostationary one. 2 × 2 cells, 30 W, after software radio.
- **The heavy tracking beam**: booms twice as long and twice the strength, for a geostationary satellite with strength to spare and more bounces off things in orbit. 3 × 3 cells, 60 W,
  after communications satellites.
- **The antenna preamplifier**, an upgrade for all four, so the antenna can stand far from your machines.

Two models of each was the owner's idea, so both tries of every picture are used. The figures are agent-authored, for the owner to revise.

### Changed

- **The passes window, the mail window and a link's reason now say when an antenna that looks along the ground is what costs you a satellite.**

### Save compatibility

- Safe to add to a running colony. Stations, antennas and satellites you have stay; what they reach changes, as above. Pack up or lose the new antennas before removing the mod.

## [0.161.0] - 2026-12-03 - Draft

What towns are good at, and the papers you write together (slice J2 of joint research; the papers and the folder are the owner's idea). Needs D'thorga Framework 0.412.0.

### Added

- **Every town is good at two or three fields of research**, such as medicine, arms or growing. A project in one of them gains 15% more of the bench work you send, and 5% more while the
  town is taken up with that field, which changes each quadrum. So help runs from 40% to 75%.
- **You can see what each is good at** on the town's pane on the world map and in the Joint research window, where a town's own kind of project comes first in the list.
- **Every project finds its field by what it unlocks**, so research from any mod is sorted with no work by anybody. What fits nowhere is general.
- **Three papers are written through a shared project**: the first findings, the method, and the results. Each has its own title, summary, drawn figure and both signatures, and is printed
  at your station with 5 cloth or 3 wood. The colonist whose name is on it is pleased.
- **Papers stand on bookshelves and are read like books.** The first time one is read through, it gives 2% of a project's cost to your next research in the same field, once.
- **Papers can be put together in a manila folder**, up to 24 of them, whole, in one place on the shelf. Press Papers on a paper, a folder or a bookshelf. Those on one shelf or lying
  together go in at once; the rest are brought by somebody who hauls. Any paper can be taken out again.
- **Letters mention more**: what the town knows about your field, and the paper that comes with the last one.
- **For modders:** a field is a Def with tests in XML, and the papers' words are a rule pack. See the modders' page.

The papers' words, the fields and every figure are agent-authored and wait for the owner's review.

### Fixed

- **A new colonist can no longer start with a blank recorded lesson or printed copy** among their belongings, as any kind of book could be given to them.

### Save compatibility

- Safe to add to a running colony. Bookshelves and reading policies that allow all the game's plain books allow papers and folders too, once, when the save is first loaded. Removing the
  mod loses the papers and folders; the research done stays.

## [0.160.0] - 2026-12-03 - Draft

Research together with friendly towns, by satellite mail (the owner's idea of 3 Dec 2026; slice J1). Needs D'thorga Framework 0.411.0.

### Added

- **Share a research project with a friendly town.** Press Mail and data on a station, then Joint research. Research as you always do: your people's bench work goes up as papers, the
  town works on it, and the notes that come back add two fifths of that work to the project, or more once they know you.
- **The window says what a project would gain before you begin**: the time alone, the time together, and how many rounds. A good link and bigger projects gain most.
- **One named researcher in each town**, with a manner of their own. They remember you from project to project, and their help grows as they do.
- **A letter with every set of notes**, about what really happened: the project, who did the work, the weather, how long the mail took. They are kept in the window, signed.
- **They ask a little back**: some bench work on a problem of their own, about a seventh of what their notes were worth. The next round waits for it.
- **Finishing a project together** gives 6 goodwill, and a last letter. At 100 goodwill it counts towards a favour.
- **Any mod's research can be shared** if the game says it can be begun now and it is worked on at a bench. Anomaly's knowledge projects are not.
- **A setting, Research together with friendly towns**, on the Calling page, on.
- **For modders:** a researcher's manner is a Def with a rule pack, and a kind of mail may be sent from a window of its own. See the modders' page.

The letters' words are agent-authored and wait for the owner's review.

### Save compatibility

- Safe to add to a running colony. Removing the mod loses the letters and any project's partner; the research done stays.

## [0.159.0] - 2026-12-03 - Draft

A middle way when a town asks for someone to come, and something in return from a faction that already thinks the best of you (the owner's ideas of 3 Dec 2026).

### Added

- **Talk a town through it by radio instead of going.** When a town has lost its healer or builder, the letter now also offers an hour on the radio, for 5 goodwill; someone can still
  go within the ten days for the other 7. A letter already waiting has the new choice too, and calling that faction offers it again.
- **A faction at the goodwill limit owes you a favour**: goodwill you earn by helping that has no room is remembered, and every 12 is a trader caravan for nothing, when you ask.

### Fixed

- **A colonist called away while walking to the desk for a neighbour's call no longer stays on that call for ever**, unable to take another. Anyone already stuck is freed within
  a game hour.
- **A trader caravan that cost nothing no longer says goodwill was spent** when it is ambushed on its way.

### Save compatibility

- Safe to add to a running colony. What each faction remembers is saved.

## [0.158.0] - 2026-12-03 - Draft

The colony's electrical noise, worked out afresh from what real equipment is allowed to give off (the owner's word of 3 Dec 2026).

**Your radios will hear better after this update**: machines were 10 to 30 dB louder than real ones. A noisy spot is still noisy, and a quiet one is now worth looking for.

### Added

- **An antenna says how noisy its spot is, and which machine is to blame**, with how many cells away it stands. The cursor says the same while you place one.
- **A link spoilt by noise names the machine**, and the Engineer sheet shows the noise reaching each receiver.
- **Machines at rest are nearly silent**: doors, empty workbenches and turrets with no target.
- **Worn machines arc and get louder** below half their hit points, up to 12 dB. Repair them.
- **A software radio tunes beside computers' whistles**: the radio terminal hears them 15 dB quieter.

### Changed

- **Machines are 25 dB quieter for the power they use**, and the largest no longer drown everything. Spark gaps and railguns are still the worst neighbours.
- **Noise fades with distance instead of stopping at 24 cells**: a loud machine is now heard, faintly, up to 60 cells away.
- **Many more machines are judged by what they are**: every turret, radars, oil pumps, vacuum gear, missile launchers, museum cases and farm machines, and a fridge with a light in
  it is no longer taken for a lamp.

### Fixed

- **Machine noise now comes in through the antenna and its cable, as signals do.** A long cable was making reception look much worse than it is in a noisy colony.

### Save compatibility

- Safe to add to a running colony. Nothing new is saved.

## [0.157.0] - 2026-12-03 - Draft

Three heavier grades of coax, for antennas a long way from their station (the owner's suggestion of 3 Dec 2026).

### Added

- **Low-loss coax, half-inch hardline and heavy hardline**: thicker cables that lose about 60%, a third and under a fifth of what ordinary coax does in every metre. They
  cost 4, 6 and 10 steel a cell. Low-loss coax needs local radio; the hardlines come with the two linear amplifiers' research.
- **A better cable goes straight over an old one.** The radio keeps working while builders go along it, and each old cell's steel comes back. Grades can be mixed in one run.

### Save compatibility

- Safe to add to a running colony: coax already laid stays as it is and can be replaced. Take up the new cables before going back to an older version.

## [0.156.0] - 2026-12-03 - Draft

Stations and amplifiers pack up too (the owner's word of 3 Dec 2026, for camps and gravships).

### Added

- **The radio desk, the radio terminal, the HF station and both amplifiers can be moved**, as the antennas can: Reinstall for another spot on the map, Uninstall to pack one up.
- **A station keeps all it has**: its upgrades, its battery and the battery's charge, its standing orders and a tune-up.

### Save compatibility

- Safe to add to a running colony; stations already standing can be moved too. Nothing new is saved.

## [0.155.0] - 2026-12-03 - Draft

Antennas that look up at the sky, ready for their pictures (the owner's word of 3 Dec 2026).

**Your reach to satellites will change when these antennas arrive**, in a later version with their pictures: antennas will hear by height, so a tall mast will be weak toward a
satellite high overhead, and only a tracking beam will hold a geostationary one. Until then every antenna hears satellites as before.

### Added

- **The sky antenna, the tracking beam and the antenna preamplifier are built but not yet in the game**: they wait on their
  pictures. The tracking beam will turn and tilt to follow each satellite across the sky.
- **Towns turn their beams up for a bounce off something in orbit**, so bounces open more often.
- **Aircraft have an antenna of their own for satellites**, on their back as real ones do, so they keep their line to a geostationary satellite.

### Changed

- **How fast a data link runs, on One speed, will also keep every antenna hearing satellites alike**, however high they stand (the owner's choice).

### Save compatibility

- Nothing new is saved. Stations and antennas you have are unchanged.

### For modders

- An antenna's comp takes a gain toward the sky, and a radio's an antenna of its own for it. Any antenna that has one switches hearing by height on for the whole game.

## [0.154.0] - 2026-12-03 - Draft

Every antenna packs up and goes up again somewhere else (the owner's word of 3 Dec 2026, for a quieter spot, camps and gravships). Needs
D'thorga Framework 0.410.0.

### Added

- **Antennas can be moved with everything fitted to them**: the whips, the mast, the vertical, the beam and every wire antenna. Select one and press Reinstall for a new spot on
  the same map, or Uninstall to pack it up and carry it away.
- **A packed antenna weighs all its parts**: a plain mast about 31 kg, the beam 113 kg, and a lattice tower adds 101 kg to a wire antenna.
- **While you place one you are moving, its real height is shown**, taller pole or tower and all.

### Changed

- **Antennas now appear in storage and trade lists**, under buildings, as other things you can pack up do.

### Save compatibility

- Safe to add to a running colony: antennas already standing can be moved too. The new kind of packed wire antenna is in a save only while one is packed. Set them up or sell them
  before removing the mod.

## [0.153.1] - 2026-12-03 - Draft

The mail window says why a satellite cannot be reached (the owner's own colony, 3 Dec 2026).

### Fixed

- **"No powered station here can talk to it" now says why, and by how many decibels.** The satellite's line reads, for one, "Drowned out by your colony's machines: 12 dB short". The
  others are jamming, a signal too weak even in a quiet place, and no antenna for its bands.
- **Below it stands what would help**, for the station that comes nearest to working: where to put the antenna, more gain, or a noise blanker.
- **The passes window, and mail waiting for a clearer signal, say the same.** A satellite that is up but too weak no longer reads as carrying nothing.

### Save compatibility

- Nothing is saved. What reaches what has not changed.

## [0.153.0] - 2026-12-03 - Draft

Your own homes send each other books, lessons, drawings, letters and pictures (slice 5 of the data links record).

### Added

- **Your other homes are in the mail window**, above the towns. What you send goes by microwave at once where your links join the two homes, else by a mail satellite that passes over
  both. Every row says how long it would take, or why it cannot go.
- **Copies of books**: scan a book you own and have it printed there. The copy is one quality lower, worth no more than its paper, and cannot be copied again.
- **Recorded lessons**: right-click a station with a colonist who knows a skill well (level 8). Four hours later there is a lesson others read in their own time, up to a level below the
  teacher's, ten hours of study for each person.
- **Worked drawings**: a skilled crafter or builder draws a masterwork up, once for each piece. At another home, whoever next makes one has its quality rolled twice and the better one
  kept. That uses the drawings up.
- **Letters and pictures between homes**: a letter cheers everyone there for three days, those with family or a friend here twice as much, and an answer comes back.
- **Printing is Radio watch work** and takes cloth or wood. All three things can also be carried by road or air.

### Changed

- **The station's button is now Mail and data**, as is its window. It also shows once you have a microwave link.

### Save compatibility

- Safe to add. Reading policies in a game already begun are changed once: those that allow textbooks allow lessons, and those that allow every plain book allow copies. Allow the new
  things in your bookcases and stockpiles yourself. Removing the mod loses the three new things and what is under way.

### Compatibility and limits

- The three new things use the game's own book pictures. A book of another mod's copies if it is an ordinary book; one with code of its own does not.

### For modders

- A kind of mail can go between homes: betweenHomes, oneWay, sendingTakesIt and printCosts on a SatelliteMailDef, with Choices, Pack, Reached, SentHome and AnsweredHome on its worker. A
  worker's Refusal now takes a MapParent instead of a Settlement.

## [0.152.0] - 2026-12-03 - Draft

The microwave dishes can be built: their pictures are the owner's picks of 3 Dec 2026.

### Added

- **The microwave dish and the large microwave dish are in the game**, after the research microwave links. What they do is under
  0.151.0 below. Each has its own stand, and its dish turns toward the place it is aimed at.

### Fixed

- **The mail satellite had borrowed the linear satellite's picture**, and has its own now.

### Save compatibility

- Safe to add. Build, uninstall and fit dishes freely; removing the mod loses them and their links.

## [0.151.1] - 2026-12-03 - Draft

A satellite is drawn up in the sky (the owner's report, 3 Dec 2026).

### Fixed

- **The path home showed a satellite flat along the ground.** The Radio button's window now draws a hop to a satellite true to scale: the planet's curve, the satellite at its
  height, and the line as steep as it really stands in the sky there. Satellite to satellite, the planet bulges up between the two. Signals themselves were right and are unchanged.
- **Such a hop was weighed against a horizon along the ground.** Its tile is now how many degrees above the horizon the satellite stands, or how near the ground the line between two satellites comes.
- **A satellite out of sight was put down to the radios sharing no band.** The window now says it is below the horizon, too low in the sky, or behind the planet.

## [0.151.0] - 2026-12-03 - Draft

Microwave links join your places by dishes (the owner's cards of 3 Dec 2026; data over the radio, slice 4). **The dishes can be built from 0.152.0.**

### Added

- **Two microwave dishes**, a 60 cm one and a 1.2 m one that sends and hears four times as strongly. Aim a dish at one other dish: at another home, on a relay mast or at a relay post.
  They need power and open sky at home. After the new research, microwave links.
- **Dishes on relay masts and relay posts.** Uninstall a dish at home, carry it there with a caravan and press **Fit a microwave dish**. A mast holds four and a post eight; a place
  that passes calls on needs two. There they need no power of yours. A mast with dishes on it cannot be taken down until a caravan fetches them.
- **Calls cross by microwave.** Between two joined places a call is as clear as it can be, and up to twelve links in a row count as one hop of its three, so a chain of dishes
  takes your repeaters' reach far past the horizon. The link sheet and the line home show each link.
- **Three bands, and real rain.** 6 GHz hardly notices rain but is the slowest, 24 GHz is the fastest and rain cuts it first, and 10 GHz is between. The band is picked for you and
  can be changed in four hours.
- **The Microwave links window**: each link's side view, its speed each way now and in heavy rain, what is in the way when it is down, and every place joined to this one.
- **Beams on the world map**: blue at full speed, amber as rain slows them, broken red while down, with lights running along them while they carry a call.
- **Two settings, both on**: Rain weakens microwave links (Radar page, Data links), and Show microwave links on the world map (World map pictures page).
- **An alert** when a link is down for something you can mend.

### Changed

- The settings page HF on the world map is now called World map pictures.

### Save compatibility

- Safe to add. The links, and the dishes on relay masts, are new saved things; removing the mod loses them.

### For modders

- A band with a microwaveRadio is a microwave band; a building with CompProperties_MicrowaveDish is a dish. Both are XML only. Jammers that name no bands leave microwave alone.

## [0.150.0] - 2026-12-03 - Draft

Data takes the channels its width needs (the owner's card of 3 Dec 2026, "Yes, one setting for both"; data over the radio, slice 3).

### Changed

- **Satellite mail now shares the station's channels with your calls, and calls always come first.** Mail has the channels they leave free. With
  none free it crosses in the pauses between calls, and waits when there are none. The station's pane says which. No call is ever slowed or refused for data.
- **The setting How fast a data link runs now decides the channels too.** As clear as the signal is (the default): the wide data modem needs four channels side
  by side and narrows itself to those it gets, slower in step. In steps: one channel, whatever the modem. One speed: none, as before.
- **What a pass can carry now counts your station's own channels.** With a wide data modem, the radio terminal (four channels) carries more than
  the desk (one, or two with the second transceiver).

### Added

- **Data on the Net tab**: the channels it holds are a pale blue block, and resting on it says what is crossing.

### For modders

- A new channel kind, PhobosRadio_KindData, names and colours the channels data holds. The ledger never serves it.

## [0.149.0] - 2026-12-03 - Draft

Drive a crewless truck from a convoy (the owner's word of 3 Dec 2026). Needs D'thorga Framework 0.409.0.

### Added

- **The slow-scan console, a fitting for land vehicles**, built from a slow-scan camera kit, 10 steel and a component. With it, a passenger who does Remote operation work
  drives a crewless truck from a convoy, up to two at once. It needs a voice radio on the same vehicle and a clean signal to the truck, straight or through relays.
- **Its camera counts as the camera kit** for advice by radio and for pictures sent on a hand-held: for everyone in its convoy, and close by it when parked.

### Changed

- **Driving a truck from a caravan now needs that console and a passenger.** In 0.148.0 anybody in a caravan with a radio could do it, the driver too. Sending a truck that has a
  route kit still takes one call from anybody.
- **Driving by radio no longer asks the colonist to talk or hear**, at a station or in a convoy.

### For modders

- RadioAdvice.FittedAid lets a tie-in say that something fitted serves as an aid; a RadioDuty can ask a caravan for more signal (CaravanMarginDb) and for where someone sits (StillIn).

## [0.148.0] - 2026-12-03 - Draft

Colonists drive crewless trucks across the world by radio (the owner's answer of 3 Dec 2026). Needs D'thorga Framework 0.408.0.

### Added

- **A truck without a route kit is driven by radio until it arrives.** Right-click a place on the world map for one with only a remote control kit, and somebody who
  does Remote operation work is called to a station that reaches it, or drives it with their caravan's radio. One colonist drives two. A truck with a route kit still
  needs one call.

### Changed

- **With the setting for calling colonists off, a truck with only a remote control kit stays where it is and says why.** The setting's tooltip says so.

### For modders

- A RadioDuty can refuse a way of doing it (MayUse), and can say its far end moves (Moves), so its reach is looked at while it shares a colonist.

## [0.147.0] - 2026-12-03 - Draft

The HF bands tab's new look, and an HF forecast that counts how strong the signal is

### Added

- **The HF station's HF bands tab has a new look**: the amber front panel with how many bands are open, the farthest of them and
  how busy the sun is; every band against every distance in the band's own colour; a chart of the whole day, with the hours each
  band is open; and the beacons heard, each with four marks for its four dashes. Click a distance to see its day, or a beacon to
  find its town.

### Changed

- **The HF bands tab tells speech from Morse**: filled where speech gets through, outlined where only Morse does. It is worked out for 100 W and a
  plain dipole at both ends; your own better antennas reach further.

### Fixed

- **The HF forecast no longer calls a band open when nothing could be heard on it.** It had asked only whether the sky sends the band back, never how
  much of it is left: 160 m read as open to 12,000 km in mid-afternoon. Calls themselves always counted it, so none of them changes. What does:
  the HF bands tab, the world map's band rose and skip zones, the morning's band report, the towns the beacon monitor lists, which bands can be
  the dead band of a strange signal, and whether a band is open enough for contest contacts.
- **The highest HF bands no longer share one colour** on the HF station's tab and the world map: there were five colours for nine bands.
- **Loading another save no longer shows the last game's HF forecast** until the hour turned.

### For modders

- **A band may have a short label** (shortLabel on BandDef, such as 20 m), used where its full name does not fit; without one, the label is used.

## [0.146.0] - 2026-12-03 - Draft

Trades and orders on a hand-held (the owner's word of 3 Dec 2026). Needs D'thorga Framework 0.407.0.

### Added

- **Colonists send crewless vehicles on their way.** Right-click a place on the world map for a truck with nobody aboard, and anyone free whose radio
  reaches it is called to send it: from where they stand, from a caravan, or by walking to a station. One colonist sends several.
- **No walk to the station for a colonist on a hand-held.** When it reaches a station, straight or through repeaters, and that station reaches the town or the
  truck with a channel free, they trade or send trucks from where they are and go on working. Hang up with the hand-held's Radio calls button.

### Changed

- **The setting for trading by radio covers sending vehicles too**, and is now called Colonists trade for and send crewless vehicles by radio. It keeps the value
  you chose (on by default). Off, a truck with nobody aboard sets off by itself only in radio reach of home.

### For modders

- A new kind of duty is a class of RadioDuty given to RadioDuties.Ask: who suits it and what happens on the line; finding and calling them is shared.

## [0.145.0] - 2026-12-03 - Draft

The Waterfall tab's new look

### Added

- **The station's Waterfall tab has a new look**: the amber front panel with who is talking, how much noise the station hears and
  the on-air lamp; the band as a glowing, filled curve with a fading trace of its last peaks; and each channel as a coloured plate
  under its part of the picture, named for whoever is talking on it.

### Changed

- **A voice looks like a voice on the waterfall**: each radio's streak is as wide as its signal really is, and swells and narrows with the
  words. Every one had been the same thin line. A radio next door no longer runs off the top of the curve, and weak ones show more clearly.
- **A station that is off says so on its Waterfall tab**, where it had gone on showing noise.

## [0.144.0] - 2026-12-03 - Draft

Satellites carry data: mail round the world, and the sky arc (the owner's "Go"; data over the radio, slice 2).

Agent-authored text in this version: the letters and notes from towns, for the owner's review.

### Added

- **The mail satellite**: a small satellite with modems and a memory of 64 MB instead of a voice repeater (40 plasteel, 10 gold, 8 components, 2
  advanced components, 150 chemfuel). It takes mail up as it passes over your station, carries it round the world, and gives it down where it is going.
- **Satellite mail**, a button on every radio station once communications satellites are researched. Send **a letter** (goodwill +2, every 4 days a
  faction), swap **a picture** (for the album, with no snow on it), or ask for **a scanned book** (goodwill -12, every 15 days; printed beside the
  station). Nobody sits at the desk. The window shows each satellite, the towns in reach, how long each thing would take, and everything under way.
- **Transfers pause and pick up again.** A satellite that sets half-way leaves the rest for its next pass; what has crossed stays across. The station's
  pane says what its mail waits for: the next pass, power, room in the satellite's memory, a clearer signal, their answer.
- **Mail can be lost.** What is aboard a satellite when its battery dies is gone, and a letter says what it was.
- **The geostationary satellite carries mail too**, steadily and all day, with 256 MB of memory.

### Changed

- **The passes window is now the sky over your home**: each satellite crossing it as an arc, moving as you watch, with the speed of its data beneath, how
  high it climbs and what the pass carries each way. Put the soonest first, or those that carry most. A high pass carries about four times a low one.

### Compatibility and limits

- **Any station with a VHF or UHF antenna can use it**, by the slow modem every FM radio has; a data modem makes it some thirty times quicker. Satellite
  tracking and a better antenna now show their worth in megabytes.
- The mail takes no channel of the station's yet, and goes to other factions' towns only, not between your own colonies.
- Every size, time, goodwill figure and memory is authored.
- The mail satellite uses the linear-transponder satellite's picture until it has its own.

### For modders

- A SatelliteMailDef adds a kind of mail in XML: its sizes, how long the town takes, goodwill, how often, and a worker class for what its answer does. A
  satellite's payload takes mailRadio, memoryMegabytes and relaysCalls.

## [0.143.0] - 2026-12-03 - Draft

The Net tab's new look

### Added

- **The station's Net tab has a new look**, as its Log tab has: the amber front panel with how many radios are on the station, its
  antennas, the power it sends and a red on-air lamp, and counts of clean, workable, marginal and lost links. Under it, each
  channel is a block in its use's colour, with a slot for each radio that can share it and the name of whoever is talking now.

### Changed

- **Radios you can reach come first on the Net tab.** Three lists, those on a channel here, those in reach without one, and those too weak or
  out of reach, replace one mixed list, each row with a portrait and an S-meter. A row out of reach says why on the row itself. Click a portrait to find
  them on the map; click the row for the full working, as before.

### Fixed

- **The Net and Log tabs stay on the screen**: with a large interface scale or a tall inspect pane, the Log tab's top and its close button
  could sit above the screen's edge. Both tabs now take no more height than there is.
- **The Net tab no longer cuts its figures off** after "Limited by:". A station that is off says it is waiting for power, where the tab
  said nobody wore a radio.

### For modders

- **A kind of channel use can bring its own colour** for the Net tab: the mod extension ChannelKindLook on a ChannelKindDef.

## [0.142.0] - 2026-12-03 - Draft

Data links, the first slice: every link now has a speed, shown and not yet used for anything (the owner's "Go", and their answers of
3 Dec 2026).

Agent-authored text in this version: the descriptions of the modems, for the owner's review.

### Added

- **The link sheet shows how fast data would run, each way**, on the map and between places: **Data, sending** and **Data, receiving**.
  Rest the pointer on one for the modem and why the two ways differ; at Engineer depth it also gives Shannon's limit, the most any modem could
  pass. Where nothing gets through it says none, and why.
- **A setting: How fast a data link runs** (Radar page, Data links): **As clear as the signal is** (Shannon's limit, less what a modem falls
  short of it; the default), **In steps**, or **One speed**. All three are there to try.
- **Two upgrades for the radio desk and the radio terminal**: the **data modem** (15 steel, 2 components; up to 48 kbit/s on one narrow channel) and,
  after it, the **wide data modem** (20 steel, 3 components, 1 advanced component; up to 400 kbit/s on a strong signal). Every FM radio already has a
  slow modem of 1,200 bit/s built in. Industrial towns have the data modem; spacer towns and the Empire have both.

### Compatibility and limits

- **Nothing in play is slower or faster yet.** The speeds are for looking at until something is sent with them.
- **Relay masts, relay posts and voice satellites pass on calls, not data.**
- Every modem figure is authored, save the 1,200 and 9,600 bit/s of packet radio and the weak-signal mode's 6 bit/s; a test holds
  them all under Shannon's limit.

### For modders

- A ModeDef may carry a modem (its shortfall, top speed, fixed speed and steps) and name a basicModem; a radio takes modems and relayOnly. A
  modem faster than Shannon's limit allows is a config error.

## [0.141.0] - 2026-12-03 - Draft

Calls on the go reach further (the owner's answers of 3 Dec 2026).

### Added

- **Cross-band link**, an upgrade for the radio desk and the radio terminal (15 steel, 2 components): a hand-held it serves can make its
  long calls through **any of your stations on the map**, not only one in the same room. The Radio calls menu says when it would help.
- **Your home station carries calls for a colonist at a camp or a site**: in touch only through a vehicle's dual-band radio, they can call a
  faction or go on the air for the colony through the station at home that the vehicle reaches. It needs a channel free there.

### Compatibility and limits

- **Contests, expeditions and pictures still need a station on the colonist's own map.**

## [0.140.0] - 2026-12-03 - Draft

Friendly towns by radio (the owner's reports and cards of 3 Dec 2026).

### Added

- **A colonist can be called to the radio for any convoy at a friendly town**, from the convoy's own button, not only for a supply run's stop.
- **One colonist speaks for every vehicle of yours at a town**, rather than each vehicle calling someone of its own.

### Changed

- **The line is let go an hour after the last thing done over it**, so a colonist is not kept at the desk until the truck drives on.

### Fixed

- **No more red errors from the HF search.** It asked the game how the player's own faction stands with itself, about a thousand errors in
  one evening's log. Nothing else was wrong with its answers.
- **A trade letter lasts as long as the vehicle waits**, also when its wait was made longer after the letter came.

## [0.139.0] - 2026-12-03 - Draft

Every radio counts: aircraft, satellites and parked vehicles (the owner's cards of 2 Dec 2026).

### Fixed

- **The first kind of satellite carries calls.** Since 0.106.0 the FM repeater satellite passed on none at all: a call takes two channels
  at a relay, one in and one out, and it was given one. The linear and geostationary kinds carried half what they should.

### Added

- **Aircraft in flight use every radio aboard** (the owner's card, "Everything a convoy can"). An aircraft's aviation and dual-band radios
  now reach home from its height, straight or through relays, beside its HF set. Its panel on the world map says so, and the map draws its
  way home and how far it reaches.
- **The Radio button and Call a faction on an aircraft in flight**, as a convoy has. From height its ordinary radio reaches towns hundreds
  of tiles away. A trader or help goes to the nearest colony.
- **People in the air get advice by radio** and the in-touch mood from any radio aboard, not the HF set alone.
- **Aircraft call through the geostationary satellite** (the owner's card). It works military UHF as well now, so an aircraft's own radio
  reaches home through it from a third of the planet. Home needs only a UHF station that reaches the satellite. Satellites already in
  orbit have it too.
- **Far towns by satellite** (the owner's card). A station, convoy or aircraft calls a town anywhere on the planet through a satellite
  overhead, or through a second one in sight of it. It is used where the ground has no clean line, and the menu names the satellite.
  The call takes one of its channels for a game hour.
- **A satellite's panel says who it serves** (the owner's card): the homes, convoys and aircraft it hears now, each with its band and how much
  it has to spare, and the calls passing through it. Its **Radio** button opens the link to the home it hears best, seen from the side.
- **A parked vehicle is a small radio station** (the owner's card, "Aboard and beside it"). With an HF set or a dual-band radio fitted, whoever
  is aboard can call other factions, and so can a colonist you send to stand at it (right-click the vehicle). It runs on the vehicle's own
  battery, so **it works in a power cut**. From home it calls hostile factions too. It agrees no regular calls.

### Changed

- **A vehicle's radio hears the machines round it.** Parked by the workshop or the solar field, its HF set and dual-band radio reach less far
  than out in the open, as a station's antenna does.

## [0.138.1] - 2026-12-03 - Draft

The owner's report of 2 Dec 2026: the radio's features looked switched off on many vehicles.

### Fixed

- **Every vehicle radio counts on the road** (the owner's report). Only the remote control kit's radio did: a convoy whose vehicles carry
  the dual-band, marine or aviation radio read as having none, with no way home and no calls. Each now counts, and the best carries the call.
- **A repeater kit or Morse key works beside any of them**, not the remote control kit's radio alone: in a halted convoy, at a depot and in
  the air.
- **A vehicle with only the dual-band radio reads in touch at home** on its Comms system, where it always read out of touch.

### Changed

- **A convoy takes HF where its ordinary radio is poor**, not only where that finds no way home at all.
- **An aircraft in flight is placed at almost no cost** for the radio's relays, radars and jamming pods (D'thorga Framework 0.403.1).

## [0.138.0] - 2026-12-02 - Draft

The extras the owner chose with HF across the planet (2 Dec 2026).

### Added

- **Regular calls with other factions** (the owner's card, "Scheduled calls"): on a call, agree to talk every 3 days at that hour. Whoever
  is listening takes it by themselves while a band is open, for a little goodwill. Three in a row with nobody listening end it.
- **Far factions call you** (the owner's card): while a band is open, a faction from beyond the neighbours calls with news, a trader for
  nothing, or a request for your best doctor or mechanic. Somebody must be listening. A new setting, **Far factions call you**, says how
  often: about every 10 days to begin with, or never.
- **Hostile factions can be called** (the owner's card): ask for peace, or pay their raiders on the map to leave. Silver is paid only if they
  agree, from near an orbital trade beacon. New settings: **Call hostile factions**, on, and **Dare hostile factions to attack**, off, which
  adds a choice that brings their raid within a day.

### Changed

- **An HF antenna carries one call at a time** (the owner's card, "One call per antenna"). While somebody calls a faction, answers a
  neighbour, or works a contest or an expedition on it, the next call goes through the next-best free antenna, or the menu says who is on
  it. Hand-helds and VHF are not affected.

## [0.137.0] - 2026-12-02 - Draft

The owner's question and cards of 2 Dec 2026: HF is rarely used, other factions should be in its reach, and only one antenna seemed to
count.

### Added

- **Other factions can be called by HF anywhere on the planet**, while a band is open to them: calls, requests, check-ins, friends,
  pictures, neighbours' news and requests, doctors and mechanics. Nothing looked past 100 tiles (3,000 km) before. Hostile listeners who
  ambush a trader, and a prisoner's call to their people, still look only that far.
- **The call menu says how a call would go, or why it cannot**: the distance, the band, the antenna and the line; or, in grey, that they
  keep no radio, what is missing (an HF station, a Morse key, a colonist with a callsign), or about when a band opens.
- **Morse carries a whole call to another faction** where speech is too weak. It needs a Morse key on the HF station and a caller with a
  callsign, and takes about half a game hour to key. A convoy's HF set with a key can do it too.
- **Each faction's oldest town is its main station**, with a far stronger HF transmitter and antenna than its other towns. For modders, a
  settlement radio kit takes a main radio too.
- **A Yagi beam turns to whoever you call before the call opens**, and stays there for a game hour.

### Changed

- **Every call uses the best of all your antennas.** The search took the first one that reached at all, tallest first, so a better antenna
  further along never got its turn. A convoy now tries every HF set it has, too.
- **The station's inspect text lists all its antennas**, and says each call uses the best. It named only one before.
- **An amplifier the signal never passes through says so.** One on a longer loop of coax amplifies nothing, but still showed an output.
- **The beacon monitor and listeners' cards look over the whole planet**, and through every HF antenna.
- **The radio works out who is in reach a faction at a time**, through the game hour, where it worked out every faction in one tick. What
  the sky does between two places is worked out once an hour and shared by every antenna. Still to be measured in the game.

## [0.136.3] - 2026-12-02 - Draft

### Fixed

- **The Yagi beam's rotator turns** (found looking into why HF is rarely used, the owner's question of 2 Dec 2026): the antenna never got the
  tick its rotator turns in, so since 0.109.0 the beam stayed pointing north whatever its button said, and places to the south were heard
  about 20 dB worse than they should be. It now turns as its button says.
- **For modders: a test finds any part of ours that waits for a tick its building never gets.** It read every part we ship, and the
  shower trailer's water heater (D'thorga Framework 0.402.1) was the only other one.

## [0.136.2] - 2026-12-02 - Draft

### Fixed

- **QSL cards give the real distance** (the owner's report of 2 Dec 2026): they printed world tiles and called them km, so a contact 72
  tiles away read 72 km; it now reads 2,160 km, as a vehicle would travel it (about 30 km a tile). Cards already in the album, printed
  cards and the long-way award show it too.
- **Other distances between places are real as well** (the owner's card): convoys' reach lines, the roll call and the link sheet between
  tiles. Where a distance is weighed against the radio's horizon, the radio's own figure stands beside it, marked as the radio's scale. How
  far radios reach is unchanged.
- **The back of a QSL card no longer prints over its area line.**

## [0.136.1] - 2026-12-02 - Draft

### Fixed

- **The colonist on the line for a trade by radio is the negotiator for a tanker's bulk order too** (with D'thorga Framework 0.400.2):
  the duty list now says who holds the line, and stops saying so as they leave it.

## [0.136.0] - 2026-12-01 - Draft

Trading by radio

### Added

- **Trading by radio for crewless vehicles** (the owner's cards of 1 Dec 2026): when a truck or aircraft with nobody aboard waits at a
  friendly town to trade, the colony's best negotiator whose radio reaches the town's radio or the vehicle's is called: to a station on
  any of your maps, or on the line at once from a caravan's radio. They drop ordinary work, never sleep, food, a fight or the draft. A
  letter's button opens the game's trade window while they hold the line; if nobody trades, the vehicle goes on after its wait and says
  why.
- **A new setting, Colonists trade by radio for crewless vehicles**, on by default, in the radio's settings with the network's calls.

### Changed

- **One duty list for what vehicles need someone on the radio for**: trades, and remote driving's call for an operator, which still calls
  by the Remote operation work and its priorities. Nothing changes for remote driving.

## [0.135.0] - 2026-12-01 - Draft

Calls on the go

### Added

- **Calls on the go** (the owner's direction of 1 Dec 2026: colonists use hand-helds "while they're doing other tasks, just as you would
  in real life"): with a hand-held in touch, evening calls, neighbours' calls, advice by radio and radio-school lessons run beside the
  colonist's work instead of stopping it. Advising and teaching need close attention: the colonist works about 15% slower while one lasts
  (the owner's card).
- **A Radio calls button on hand-helds**: call a faction, go on the air for the colony, work the contest, call the expedition or send a
  picture while working, each through the station the radio reaches or another in the same room, which must be able to make the call.
  Pictures need the slow-scan camera kit at hand. Each line says which station carries it, or why it cannot.

### Changed

- **Every call asks one route service** (the owner's question: make stations and relays "some kind of genericized object"): the desk
  menus and the hand-held's menu give the same answers and reasons, and any station carries a call by what it has, never by what it is.
  Nothing changes at the desk.
- **Advice and the desk jobs share the one call runner**: advice from a hand-held runs as every other call on the go does, and the
  desk jobs only work at a desk. A call saved mid-way on a hand-held by an older version carries on beside the colonist's work. Nothing
  else changes in play.
- **Every desk job sits down the same way**: walking to a seat, facing the desk, the chair's comfort and hanging up when the station
  is full are one shared step for all twenty desk and console jobs. Nothing changes in play; a job saved mid-way keeps its seat.
- **Convoys on the radio ask the Framework's one "is it moving" rule**: nothing changes in play.
- **Who can work a convoy's radio asks the one "can use a radio" rule too**, found by the new code guards: nothing changes in play.
- **One rule for who can use a radio**: awake, up, in their right mind and, for a spoken call, able to talk and hear, asked the same
  way everywhere; each feature's own extras (not drafted, not in bed) stay as they were. Working an orbit bounce and sending a picture
  are typed and watched, so they still need no voice, at the desk or on a hand-held. Nothing changes in play.
- **Who hears the colony's news on the radio is one rule** (the owner's card of 1 Dec 2026, "who hears colony news"): awake, able to
  hear, and in touch on a hand-held or sitting at a station's desk, for the radar's warnings, taking cover, the memorial net, a rant on
  the air, propaganda, radio watch and calling a truck for a load. Asleep colonists now miss the memorial net and rants, deaf colonists
  are no longer counted as warned, and colonists at a desk now hear the radar's warning. Jamming and belief stay each feature's own.
- **One check for "already on a radio call"** (the owner's card, "free to take a call"): advising or being advised, teaching, a
  neighbour's call, a call on the go or a call at a desk, asked by advice, neighbours' calls, lessons, evening calls, the night watch
  and load calls. Someone in bed may now take a neighbour's or an evening call on a hand-held, but nobody is sent from bed to a desk.
- **Automatic calls on a hand-held pass the same gate as the Radio calls button** (the owner's card, "one gate for hand-held calls"):
  advice, lessons, neighbours' and evening calls now respect a full station, and the button refuses a drafted colonist (their radio is
  on the guard net) or one in a gathering, as the automatic calls did. Someone in touch only through a vehicle's cross-band radio takes
  calls on the map through it, but no call afar.
- **Answers the radio keeps a few seconds use the Framework's shared cache** (the owner's card, "stale caches", round two): a convoy
  vehicle's way home, a hand-held's cross-band vehicle, an aircraft's HF reach in flight, other factions' doctors, advice offers, RF in
  the shack, settlements in reach and the SWR meter. Each is emptied when a game starts or loads, so loading an earlier save never
  reuses an answer from the later one.

### Save compatibility

- Safe to add to a save; calls on the go are kept in the save. Riding in a vehicle does not put a colonist on the radio yet.

## [0.134.0] - 2026-12-01 - Draft

Pirate and propaganda stations

### Added

- **Pirate and propaganda stations** (the owner's go of 1 Dec 2026, with the card "certainty drifts, setting on"; Ideology only),
  with the new setting Pirate and propaganda stations (on): factions with radio of another ideoligion broadcast in the evening and
  colonists in touch who hear them lose a little certainty, the unsure most. Jamming keeps it from them, a broadcast evening of your
  own drowns it out and steadies those who listen, and a pirate station logged with a beam antenna is found and can be raided.

### Save compatibility

- Safe to add to a save; the nights logged, a pirate station's site and stations silenced are kept in the save.

## [0.133.0] - 2026-12-01 - Draft

SSTV pictures

### Added

- **SSTV picture swaps** (the owner's go of 1 Dec 2026, with the cards "places, portraits, map shots" and "album, and print to
  frame"): from a station with the digital interface, send a picture to a radio friend or a settlement in reach and get one back;
  friends send their own now and then. Pictures of places are drawn from the world, portraits are the game's own, and a picture of
  your colony is taken from the screen; a weak link spoils them as real SSTV does. An album in the station's Log, and framed prints
  (beauty 12).

### Save compatibility

- Safe to add to a save. The album is kept in the save; a picture of your colony keeps its small picture (about 20 KB), at most 12.

## [0.132.0] - 2026-12-01 - Draft

Orbit bounce

### Added

- **Bouncing off objects in orbit** (the owner's go of 1 Dec 2026, "EME off orbital objects"): a station with the digital
  interface on a band that reaches orbit can bounce off Odyssey's objects in orbit or our satellites to settlements anywhere both
  ends see the object. Work a bounce from the station's right-click menu for a contact, its own QSL card and the award Worked by
  bounce; ask far factions for traders, aid or check-ins; colonies that share a bounce are linked for the radar's data link.

### Save compatibility

- Safe to add to a save; nothing new is saved but the cards and award.

## [0.131.0] - 2026-12-01 - Draft

Listening to the region, and found radios

### Added

- **Listening to the region** (the owner's go of 1 Dec 2026; everyday radio RE9): about every 6 days whoever is listening overhears
  a friendly settlement calling for help (a request like a runner's) or a trader caravan setting out (ask it here, for nothing).
  Rides on Neighbours ask for help.
- **Found radios** (RE14): a map with ruins may hold an old hand-held; whoever first takes it up reads its last log, a quest to an
  item stash.

### Save compatibility

- Safe to add to a save; the maps looked at and the old radios not yet read are kept in the save. Maps already open when the mod is
  updated are looked at once too, so an old radio may turn up in ruins you know.

## [0.130.0] - 2026-12-01 - Draft

Tinkering and the logbook

### Added

- **Tinkering** (the owner's go of 1 Dec 2026; everyday radio RE10): a colonist with a callsign who can craft sometimes tunes a
  station up as recreation (radio tinkering, a recreation of its own): +1 dB at every antenna for three days, in its pane.
- **Keeping the logbook** (RE11): a Radio watch job at a desk while the QSL bureau holds anything; kept, the bureau posts by drop pod
  after three days with no visitor.

### Save compatibility

- Safe to add to a save; a station's tune-up and when the logbook was kept are kept in the save.

## [0.129.0] - 2026-12-01 - Draft

Net control, spotters and weather on the net

### Added

- **Net control in a fight** (the owner's go of 1 Dec 2026; everyday radio RE12): while hostiles are on the map a colonist with
  Radio watch keeps a station's desk; reported raiders who move to another side are called again, and a relayed call goes through
  at once. Rides on Colonists take cover on a sighting.
- **Spotters when the radar is blind** (RR9): with no working radar, a drafted colonist standing still outdoors with a hand-held
  sees threats twice as far.
- **Weather on the net** (RR8): a flashstorm, toxic fallout, volcanic winter or noxious haze beginning is called on the net, and
  those in touch outdoors go in. Rides on Neighbours and strangers call ahead.

### Save compatibility

- Safe to add to a save; nothing new is saved.

## [0.128.0] - 2026-12-01 - Draft

The radar in everyday life

Agent-authored text in this version: the radar operator's bird call, for the owner's review.

### Added

- **The last track** (the owner's go of 1 Dec 2026; everyday radio RR5): something falling alone on a home map with a working
  radar is followed down; a message says where, and a colonist downed there calls for help.
- **Watching the sky** (RR6): at night, with a satellite of yours up, a colonist may sit at a radar console for recreation.
- **Training on the scope** (RR7): a radar watcher learns twice as fast with a better one on watch beside them.
- **Turkey!**: a green radar operator sometimes calls a flock of birds as a contact, then corrects it. It is flavour only.
- **A track that should not be there** (RR11; Anomaly, behind Strange signals at night): a fourth strange signal, on the radar's
  scope.

### Changed

- **Our radars are machine noise** (RR12): their pulses count as clicks on the radio, which the noise blanker cuts.

### Save compatibility

- Safe to add to a save; nothing new is saved.

## [0.127.0] - 2026-12-01 - Draft

Everyday radio

### Added

- **The morning band report** (the owner's go of 1 Dec 2026; everyday radio RE8): at 07:00 whoever listens on a map with an HF
  station logs each band open (how far, which way) or closed.
- **A radio for the sick** (RE13): a colonist resting in bed for their health with no hand-held is brought one by a colonist with
  Doctor work, so company and calls for help reach them.
- **Campfire radio** (RE15): a caravan resting at night with a radio and two or more colonists gathers round it, +3 for the night.
- **The Elmer** (RE16): someone new to the air learns twice as fast talking with a colonist who has a callsign, with a little
  Social; the mentor keeps a good memory.
- **Radio hogs** (RE17): an abrasive colonist's chats run longer, and one in touch who finds every channel taken while they chat
  thinks less of them.

### Save compatibility

- Safe to add to a save; nothing new is saved.

## [0.126.0] - 2026-12-01 - Draft

Watch that runs itself, and the radar on the net

### Added

- **Everyone keeps radio and radar watch** (the owner's go of 1 Dec 2026; everyday radio RE7 and RR1), a new setting, on: both
  watches are ticked once at the lowest priority for every colonist able to do them, those already in the colony too, and an untick
  stays. At night a night owl with the work takes the watch.
- **The radar on the net** (RR1 to RR3): a held raid with nobody at a scope sounds the radar alarm, waking the on-call watcher; whoever
  listens calls it on the net, and calls its landing, when non-fighters in touch take cover by the standing order. Those who heard
  are ready (+3); those caught outdoors with no radio are rattled (-2).

### Save compatibility

- Safe to add to a save. Who has had the watches ticked, and who heard a held raid's call, are kept in the save.

## [0.125.0] - 2026-12-01 - Draft

Fixed relays first

### Changed

- **A call between tiles prefers fixed relays when it costs little** (the owner's answer of 1 Dec 2026, "Class breaks ties"). Where a
  chain through masts, relay posts, home repeaters or satellites alone is within about 3 dB of the best chain through a vehicle or a
  convoy, the fixed one carries the call, leaving vehicles and aircraft free. A call is never made much weaker for it.

## [0.124.0] - 2026-12-01 - Draft

Strange signals at night

Agent-authored text in this version: the three strange signals, for the owner's review.

### Added

- **Signals that should not be there** (Anomaly only), with the new setting Strange signals at night (off by default). At 02:00,
  now and then, a colonist listening hears a numbers station, or once the monolith has woken a voice on a band the night has
  closed or a call from a radio operator of yours who died. More often as the monolith wakes; mood only. Three kinds to begin
  with.

### Save compatibility

- Safe to add to a save; nothing new is saved.

## [0.123.0] - 2026-12-01 - Draft

Guests and prisoners

### Added

- **Guests call home on your radio** (the owner's pick of 1 Dec 2026, life on the air RN31): at 19:00 a guest whose faction keeps
  radios and is in reach goes to a free station desk and calls home for ten minutes, for 1 goodwill and a better mood.
- **A prisoner who gets hold of a radio can call their people**, with the new setting Prisoners can call their people (off by default).
  Only if their hand-held reaches a station of yours with the repeater upgrade and its relays reach a settlement of theirs; then their
  people come for them. You are warned only if someone is listening.

### Save compatibility

- Safe to add to a save; the prisoners who have called are kept in the save.

## [0.122.0] - 2026-12-01 - Draft

The trade net

### Added

- **The trade net** (the owner's pick of 1 Dec 2026, life on the air RN26): every evening at 18:00, the settlements your stations
  reach say what they have plenty of and what they are short of. Whoever is listening logs it in the station's Log, one line a
  settlement, so you can plan a caravan without the comms console.

### Changed

- **The order to ask an allied trader in asks a faction heard on that day's trade net first.**

### Compatibility and limits

- A settlement whose trade stock the net reads first is stocked then, as a visit would; the game's "restocked since your last visit"
  then waits for its next restock.

## [0.121.0] - 2026-12-01 - Draft

The regional net

### Added

- **Your station can pass traffic between two neighbours who cannot hear each other** (the owner's pick of 1 Dec 2026, life on the
  air RN25). About every 8 days, one asks by radio; say yes (or let the standing order to answer neighbours do it) and your colonist
  best with people spends half an hour relaying it, for 2 goodwill from each and a little more goodwill between the two. It rides on
  the setting for neighbours' calls.

### Save compatibility

- Safe to add to a save; an accepted relay call is saved with the neighbours' calls.

## [0.120.0] - 2026-12-01 - Draft

A person as a relay

### Added

- **A colonist can pass on a call their friend's radio cannot get home** (the owner's pick of 1 Dec 2026, life on the air RN19). When
  a colonist in trouble or seeing a threat has a hand-held nothing carries home (no station, no cross-band vehicle), the nearest
  colonist in touch who hears them takes the call down and passes it on: a call for help a little later, a sighting at once. Over a
  faint link the detail may be lost; a garbled call for help sends nobody by itself. Only urgent calls, one relay at most.

### Changed

- **What carries a colonist's call home is now decided in one place, class by class**: a station or its repeater, then a cross-band
  vehicle, then (urgent calls only) another colonist. Calls that worked before work the same way.

### Save compatibility

- Safe to add to a save; nothing new is saved.

## [0.119.0] - 2026-12-01 - Draft

Radio contests

Agent-authored text in this version: the two radio contests, for the owner's review.

### Added

- **Radio contests**: a few times a year a letter announces a contest, a day or two of every station calling every other on its
  bands. Right-click an HF station with a colonist to **Work the contest**: up to four hours of contacts, each a point, each new
  named place multiplying the score. At the end a letter gives the placing, and a framed certificate comes through the bureau. Or
  leave it be: busier bands, and more listener cards. Two contests to begin with.
- **Two new settings**: Contest weekends a year (none, 2, 4 by default, or 8) and Contests crowd the HF bands (on by default: about
  3 dB more noise on a running contest's bands).

### Save compatibility

- Safe to add to a save; a contest announced or running, and the colony's entry, are kept in the save.

## [0.118.0] - 2026-12-01 - Draft

DX expeditions

### Added

- **DX expeditions** (the owner's cards of 1 Dec 2026): about once a year a letter days ahead says a radio expedition is going on the
  air from a far place where nobody keeps a radio, for 3 to 7 days on every HF band. Right-click an HF station with a colonist to
  **Call the expedition**: they sit up to four hours calling through the pile-up, getting through sooner with a strong signal and good
  Social. Worked, it earns a card through the bureau, the award Worked a DX expedition and a happy operator. Rare stations stay as
  they were. Agent-authored figures.
- **A new setting, DX expeditions a year**: none, 1 (default), 2 or 4.

### Save compatibility

- Safe to add to a save; an expedition announced is kept in the save.

## [0.117.0] - 2026-12-01 - Draft

Machine noise by band, and a blanker for clicks

### Added

- **Machine noise depends on the band** (row MN5; ITU-R P.372-18's man-made noise slope, 27.7 dB a decade): a solar panel's hiss or
  an engine's clicks are about 36 dB louder on 40 m than on 2 m, and a little quieter on 70 cm; computers' whistles are the same on
  every band.
- **HF and other links between tiles hear the colony's machines** at a station's antenna, through its noise blanker; before, they
  heard none. An HF antenna beside the workshop now hears much less than one out in a field.
- **A new setting, Gentler machine noise on HF** (Stations and noise), off by default: halves the difference between bands.

### Changed

- **The noise blanker cuts clicks alone, and far more**: 20 dB from engines, motors and thermostats, nothing from a steady hiss
  (solar panels, lamps) or computers' whistles. Before, 6 dB from all of it. It now also works on HF links.

### Save compatibility

- Safe to update and to remove: nothing is saved. Links near machinery change: weaker on HF, a little stronger on 70 cm.

## [0.116.0] - 2026-12-01 - Draft

The remote control kit says why it is not working

### Changed

- **The remote control kit says why it is not working**: a flat battery, a shed load or a part shot away, in the words D'thorga Framework 0.396.0 shows on the greyed-out Drive from a station button and the truck's inspect text. Needs D'thorga Framework 0.396.0.

## [0.115.0] - 2026-11-30 - Draft

Every machine is radio noise

### Added

- **Every powered machine makes radio noise** (the owner's four layers of 30 Nov 2026, rows MN2, MN6 to MN8 of the machine noise
  record): a machine's own figures first, else what it does (solar panels and lamps a steady hiss, fuelled generators, heaters,
  workbenches and turrets clicks, consoles whistles), else its build menu, else its power alone at a low level. Its noise grows with
  the power it uses at the time, and machines close together are counted as one so it stays cheap. Selecting a machine shows its noise
  at the foot of its inspect pane.
- **A new setting, Which machines make radio noise** (Stations and noise): only machines known by name, and by what they do, and by
  their build menu, or every powered machine (the default).
- **Twelve large machines have figures of their own** (the owner's cards): Rimatomics' Sentinel shield, Tesla coil, railguns, lasers
  and ADS dish, and The Dead Man's Switch's command core, zero-point generator, solar shield, detection array and Gatekeeper, each only
  when its mod is loaded.

### Changed

- **A noise source's reach now follows its loudness**, 3 to 24 cells, rather than 12 cells for any without its own. The five machines
  tagged before keep their figures.

### Balance

- **Radios hear more noise in a busy colony**, as machines that were silent to the radio now count. Antennas sited away from the
  workshop and the solar field hear better; the setting narrows which machines count.

### Save compatibility

- Safe to update and to remove: nothing is saved. A colony's links may weaken after the update.

## [0.114.0] - 2026-11-30 - Draft

The QSL wall hangs on a wall

### Changed

- **The QSL wall hangs on a wall, like a wall lamp** (the owner's answer of 30 Nov 2026: "a thinnish sliver, like you're viewing it
  from the top-down"). It takes one cell in front of a wall, faces the wall, and is drawn as the board's edge against it; each card
  shows as a thin edge in front of the board. It still holds six cards, is browsed as a bookcase is, and still makes a ham shack. The
  front view stays as its icon in the Architect menu.

### Save compatibility

- Safe to update. A QSL wall already built stays where it stood, now one cell and drawn towards the way it faced, with its cards;
  if it does not sit against a wall, uninstall it and hang it on one.

## [0.113.2] - 2026-11-30 - Draft

The remote control kit is a fitting only

### Fixed

- **The remote control kit fitting is now the one way to fit the kit**, on D'thorga Vehicles' five service trucks too, which had
  offered it twice (D'thorga Vehicles 0.136.2). The fitting names the trucks' old upgrade, so a truck saved with it is given the
  fitting instead.

## [0.113.1] - 2026-11-30 - Draft

The QSL wall turns

### Fixed

- **The QSL wall can be turned** (the owner's report of 30 Nov 2026: it could not be rotated). It turns as other buildings do: facing
  east or west the cork board lies on its side, its top to the wall, with its cards turned with it; facing south it is drawn upright,
  as facing north, so the cards are never upside down (agent's choice). Walls already built keep their place.

### Save compatibility

- Safe to update.

## [0.113.0] - 2026-11-30 - Draft

Whips per band

### Changed

- **A radio's own whip has a figure for each band** (the owner's card of 30 Nov 2026), as antennas already had. The HF manpack's whip,
  a small share of a wave on the low bands, is now fair on 10 m to 20 m (-2.5 to -8 dBi), weak on 40 m (-15), very weak on 80 m (-22)
  and barely there on 160 m (-29); it was -8 on every band. So a manpack reaches less far on 40 m and 80 m than before, and a little
  further on 15 m to 10 m. Agent-authored figures.
- **The manpack works 160 m**, now that its whip can be weak there, as real military manpacks tune down to it.
- **The world map's convoy picture weighs the whip band by band** too, as a call does.

## [0.112.0] - 2026-11-30 - Draft

Beacons round the world

### Added

- **The planet's beacon chain** (the owner's cards of 30 Nov 2026), after the real NCDXF/IARU beacons: 18 far towns spread round
  the world each send their call on 20, 17, 15, 12 and 10 m, then four dashes at 100, 10, 1 and 0.1 watts. An HF station with the
  beacon monitor lists, on its HF bands tab, every beacon it hears this hour with **the weakest dash still heard**, through its own
  antennas: how good each path is, not only whether it is open. The lower bands keep the towns-heard list.
- **Each beacon goes in the logbook** (radio watch) the first time it is heard.
- **A new setting, Show the beacons heard on the world map** (off by default): rings round the beacons heard, in band colours.

### Save compatibility

- Safe to add to a save: the chain is chosen at the first hour after loading and kept in the save from then on.

## [0.111.0] - 2026-11-30 - Draft

160 m, the top band, and the inverted L

### Added

- **160 m, the top band** (the owner's card of 30 Nov 2026), the lowest HF band, 1.8 to 1.875 MHz: by day the sky swallows it, but
  along the ground from an upright antenna it reaches furthest of all; by night it covers the region round you, and far away in
  winter. Noisy. Its sky tables are VOACAP's run just below the frequencies it is made for, a mild stretch, labelled in the
  record. The HF station, the long wire (weakly), other factions' settlement radios and the vehicle HF sets (very weakly) work it;
  the manpack's whip and the trap vertical do not.
- **Three 160 m dipoles**: flat (80 cells), inverted V (57) and shortened (27), drawn as the 80 m ones, with fan wires for every
  higher band. Agent-authored costs.
- **The inverted L**: a wire up a mast and across thirty cells to a second one, its tuner at its foot, for 160 m and 80 m. Upright,
  so along the ground it carries as the trap vertical does, and it hears a little more of the colony's noise. Agent-authored figures.

### Fixed

- **The WARC dipoles (0.108.0) take the telescopic mast and the lattice tower**, as that entry said they did; they had been left off
  both upgrades' lists.

## [0.110.0] - 2026-11-30 - Draft

The radio on the telly (HF station upgrades, slice G)

Agent-authored text in this version: the words of the thought about television, for the owner's review.

### Added

- **TVI**: while a station sends 100 W or more, a colonist watching a television within 15 cells of one of its antennas gets a
  small mood hit, "radio on the telly again" (-2, for a couple of hours).
- **A setting**, on the Stations and noise page under Noise: "Strong signals spoil nearby television", on.

## [0.109.0] - 2026-11-30 - Draft

A Yagi beam that turns to the call (HF station upgrades, slice F)

### Added

- **A Yagi beam on a rotator**: a three-element beam for 20, 17, 15, 12 and 10 m on an 18 m lattice tower, about 7 dBi where it
  points and much less to the sides and behind. It turns, at a real rotator's pace, to the colony's latest far call (a town called
  or a caravan answering the roll call), or to the weakest, or sweeps while idle, by its button; its head turns on the tower.
- **Links between places on the ground now weigh where a beam points**: its gain toward the far end, so a call the other way may be
  lost.

### Compatibility and limits

- One direction at a time: two far calls in different directions share one beam. Calls inside the map and to satellites take its
  forward gain whichever way it points.

## [0.108.0] - 2026-11-30 - Draft

The WARC bands: 30 m, 17 m and 12 m

### Added

- **Three more HF bands, 30 m, 17 m and 12 m**, the narrow bands between the others (the owner's card of 30 Nov 2026), so HF has every
  amateur band from 80 m to 10 m. 30 m sits between 40 m and 20 m and is rarely shut; 17 m is a day band for far places that holds
  on a little longer than 15 m as the sun quietens; 12 m opens on a busy sun. Their sky and ground-wave tables come from the same
  runs as the other bands'. Band edges as commonly allocated, not checked against the ITU's regulations.
- **A dipole and an inverted V for each**: 30 m 14 and 10 cells, 17 m 8 and 6, 12 m 6 and 4, drawn as the other dipoles are, on
  the same masts and mast upgrades. Agent-authored costs.

### Changed

- **Every HF set that worked 15 m and 10 m works the three too**: the HF station, the manpack, the trap vertical, the long wire,
  other factions' settlement radios and the vehicle HF sets, with the vehicle whips' strength on each set between their
  neighbours'. The trap vertical's coils are not tuned for them, so the station's tuner matches it there, losing a little.
- **Fan wires add them**: on an 80 m dipole all seven higher bands, on 40 m from 30 m up, on 20 m from 17 m up. Same cost.

## [0.107.4] - 2026-11-30 - Draft

The crosslink's picture on the link sheet

### Changed

- **A hop from one satellite to another is marked on the link sheet**: the crosslink picture and a line saying the call was passed
  on in orbit, with the distance. The picture shipped unused in 0.107.1 and is used here.

## [0.107.3] - 2026-11-30 - Draft

Own icons for the HF antennas, satellite passes and the rare station call

### Fixed

- **Six more buttons and fittings had borrowed another's picture, and have their own now**: the motorised HF whip, the HF halt
  wire and the aircraft's HF wire aerial (all showed the repeater kit), the Show passes button (the satellite's packed picture),
  the station's Call the rare station button (the signal icon) and the Yagi rotator's sweep button, for the Yagi once it is built.
  Paid redraws (US$0.98 for the batch of nine, two tries each) after the night runs' tries did not suit. The launch rocket keeps
  the bare rocket shipped in 0.107.2.

## [0.107.2] - 2026-11-30 - Draft

The launch rocket's flame and smoke are the game's

### Changed

- **The satellite rocket's flame and smoke are drawn by the game, not painted on its picture**. As it climbs out of the silo, a
  fire glow burns under its nozzle, smoke trails behind and sparks fly now and then, wherever the game shows its own effects. The
  rocket's picture is a paid redraw of the bare rocket (US$0.10 of a US$0.98 batch). It costs a few effects a tick for the
  one-minute climb, only on screen.

## [0.107.1] - 2026-11-30 - Draft

Own icons for the HF sets, the convoy's call, standing orders, radio school and satellites

### Fixed

- **Nine buttons, fittings and lessons had borrowed another's picture, and have their own now**: the three vehicle HF sets (all
  showed the dual-band radio) and the plain HF whip (the repeater kit's), the convoy's Call a faction button (the game's call for
  aid), the station's standing orders button (the signal icon), radio school (the game's radio talking, so a child's two radio
  lessons looked alike), the silo's Launch satellite button and the satellite's icon on the world map (the satellite's packed
  picture). Drawn on a local PC. The crosslink icon and the Yagi rotator's two follow buttons ship too, for
  the link sheet and the Yagi to use once they are built. The motorised whip, halt wire and aircraft wire aerial still borrow the
  repeater kit's picture until their paid redraws ship.

## [0.107.0] - 2026-11-30 - Draft

Satellites age

### Added

- **Satellites age** (a setting, on by default): a satellite's battery wears out over about a game year. Once worn it goes quiet
  whenever it is in the planet's shadow; now and then a worn one goes silent for good, and very rarely a silent one comes back,
  working in sunlight only, as the real AO-7 did in 2002 after 21 years. Letters tell of both; its inspect text shows its battery.
  A geostationary satellite never goes quiet in shadow (a simplification). Slice 5 of the second night.

## [0.106.0] - 2026-11-30 - Draft

More kinds of satellite: linear and geostationary

### Added

- **A linear-transponder satellite**: relays a whole slice of the band, so it carries 8 calls at once where the first kind carries
  one. Made at the fabrication bench after communications satellites. Paid picture (the agent's lean until the owner picks).
- **A geostationary satellite** (research: geostationary satellites): it climbs 35,786 km over the equator and never moves in the
  sky, so it is always up for about a third of the world, but its path loss is so great (about 177 dB on UHF) that a hand-held
  cannot reach it; a station with a good aerial can. UHF only, after the military's UHF satellites. A dearer satellite: 600 chemfuel.
- **The silo says which kind is loaded**, and launches that kind.

### Changed

- **The first kind of satellite carries one call at a time**, as real FM satellites do (they are famously crowded), where 0.101.0
  gave it a relay's usual channels.

### Compatibility and limits

- The silo loads whichever kind of satellite is in stock first; make the kind you want. Slice 4 of the second night.

## [0.105.0] - 2026-11-30 - Draft

Satellite tracking, against Doppler shift

### Added

- **Doppler shift on satellite passes, and a satellite tracking upgrade** (the owner's answer of 30 Nov 2026: "Later, as a tracking
  upgrade"): a satellite's signal shifts as it rises and sets, by up to about 3.7 kHz on 2 m and 11 kHz on 70 cm, and a station
  that does not follow it hears the satellite up to about 4 dB worse on VHF and 9 dB on UHF near the horizon, nothing overhead.
  The **satellite tracking** upgrade (VHF desk and radio terminal, after communications satellites) follows the shift. An orbital
  home stays put, so it has none. Slice 3 of the second night.

## [0.104.0] - 2026-11-30 - Draft

A launch you can watch

### Added

- **A rocket rises from the silo at each launch**: straight up out of the silo with its flame, as a drop pod leaves, with the drop
  pod's launch sound. Paid picture (the agent's lean ships until the owner picks). Slice 2 of the second night. Not yet seen in game.

## [0.103.0] - 2026-11-30 - Draft

A window of satellite passes

### Added

- **Show passes**: a button on the launch silo and on every satellite opens a window listing each of your satellites and when it
  next comes over each home, and for how long. Its picture comes from the night run once picked; until then it borrows the
  satellite's own. Slice 1 of the second night (docs/development/radio-orbit-and-satellites.md).

## [0.102.0] - 2026-11-30 - Draft

A satellite's lap is a setting

### Added

- **A setting for how long a satellite takes to go round the planet** (mod settings, Radar page, Satellites): 1½ hours as in real
  life, 3, 6 or 12 hours; 6 by default, as before. Changing it moves every satellite along its path at once.

## [0.101.1] - 2026-11-30 - Draft

The owner's satellite pictures

### Changed

- **The launch silo has its final picture**: the darker doors with the thinner hazard ring, in place of the provisional
  one. The satellite keeps the picture it had.

## [0.101.0] - 2026-11-30 - Draft

Satellites: a launch silo, repeaters in orbit, and crosslinks

### Added

- **Communications satellites and a launch silo**: research communications satellites (after HF radio and advanced fabrication),
  build a 3 by 3 launch silo, make a satellite at the fabrication bench, and colonists load it. Launch it with open sky above and
  it circles the planet as an FM repeater, coming back over the same places every lap (6 in-game hours). Select it on the world
  map to see when it next passes over each home. Needs no Odyssey.
- **Satellites relay calls**: while a satellite stands over two stations, a call goes up and back down through it, as any relay;
  and satellites in sight of each other pass a call on (step 3), so a few of them can carry a call round the world.
- **Pictures**: the silo and the satellite are paid pictures (US$0.24 for four tries); provisional ones ship for now and are
  replaced later. The silo's button and the satellite's map icon borrow those pictures until their own icons ship.

### Compatibility and limits

- The planet does not turn under a satellite, as the game's world does not, so its path over the ground never changes: places far
  from it never see it. More satellites on other headings cover more of the world. One height for everything in orbit (400 km).
- Launching shows smoke and a flash and sends a letter; there is no rocket to watch yet (one rises from 0.104.0).

## [0.100.0] - 2026-11-30 - Draft

Radio between the ground and orbit

### Added

- **Radio reaches between the ground and orbit**: a home in orbit and a station on the ground talk straight up through open space,
  with no hills or horizon in the way, while the one in orbit stands at least 5 degrees above the horizon. VHF and UHF cross; HF
  only on 20 m and up, since lower bands bounce off the sky's charged layers. A home in orbit can call factions beneath it, and
  convoys below can reach it. This replaces 0.97.1's stop-gap, under which nothing crossed.

### Changed

- **0.97.1 said a home in orbit is above the sky HF uses; that was a simplification**: HF above the ionosphere's limit passes through,
  so 20 m and up now reach orbit. Rare HF stations are still heard only from homes on the ground, since they come by the sky.

## [0.99.0] - 2026-11-30 - Draft

The world map's link sheet, the same look

### Added

- **The world map's link sheet has the link window's new look** (the owner's card of 30 November 2026, "Yes, same look"): each hop
  of a convoy's way home under a heading with its signal bars, then the verdict, why it fails, tiles with what is to spare, the
  distance and the radio horizon, the antennas, and in Engineer both directions' tables. Plain, Operator and Engineer are buttons, as
  in a hand-held's window.

## [0.98.0] - 2026-11-30 - Draft

The link window's new look

### Added

- **The link window's lower half has a new look**, as the station's Log tab has: the verdict in the link's colour with its signal
  bars, tiles with what is to spare, how far above the noise, the distance and which direction limits the link, and the two
  antennas. In Engineer, each direction's budget is a table, gains blue and losses orange with a bar for their size, the margin
  lit. Plain, Operator and Engineer are buttons in place of Show more and Show less.

### Fixed

- **The step charts' labels no longer print over each other**: the starting level sat on the chart's title, and needed and noise
  overlapped when the mode needs little above the noise.
- **A lossless feedline reads 0.0 dB**, where it read +-0.0 dB.

## [0.97.2] - 2026-11-30 - Draft

Advice and urgent calls no longer trip over the colonist list

### Fixed

- **Advice by radio no longer stops with "Collection was modified"**: its regular look walked the game's own list of free colonists
  while ending and starting their jobs, and a job change could alter that list mid-walk (16 errors in a few minutes in the owner's
  game, and the look was cut short each time). It now walks a copy, as do the call for help and "take cover" after a sighting,
  which start jobs the same way.

## [0.97.1] - 2026-11-30 - Draft

A home in orbit no longer floods the log

### Fixed

- **A home in orbit no longer fills the log with errors every hour**: with an Odyssey orbital platform as a home, the hourly listen
  for far stations measured from orbit to settlements on the ground, which the game cannot do, and wrote "out of range" errors (2,033
  in four minutes in the owner's game). Every distance the radio takes now counts a place on another layer of the world as out of
  reach: no link, no radar contact, no news or warning from across it. HF far contacts and rare stations are heard only from homes
  on the ground, since HF reaches far by the sky above the ground and a home in orbit is above it.

## [0.97.0] - 2026-11-30 - Draft

A trap vertical, a long wire and an SWR meter (HF station upgrades, slice E)

### Added

- **A trap vertical**: one upright antenna for every HF band, on radials, so the HF station gets a real ground wave and a low
  angle for far places; 80 m costs it a little, and it hears the colony's noise a little more.
- **A long wire** with an automatic tuner on a post at its near end, fifteen cells to a pole: cheap, every band, a few decibels
  below a dipole.
- **The tuner and the SWR meter**: a multi-band antenna is not matched everywhere, and its cable then loses more (the mismatched-line
  loss); the HF station's own tuner matches up to 3:1, beyond which the reflected power is lost too, and a tuner at the antenna pays only
  its own half decibel. The HF station's inspect text shows each antenna's SWR by band and what matches it.

## [0.96.0] - 2026-11-30 - Draft

Radar-aimed guns, and orbital surveillance (radar slice 4, parts 2 and 3)

### Added

- **Radar-aimed guns**. A colony gun turret within reach of a working fire-control radar aims better at a hostile aircraft in the
  air and at a falling pod; at anything on the ground it aims as before. In the base game its hit chance is half as high again;
  under Combat Extended its aim is steadier, and darkness and weather no longer spoil it. Any system's fire-control radar serves,
  and its inspect line counts the turrets it lays.
- **Orbital surveillance** (RD33, the owner's words of 30 November 2026; needs Odyssey): a space surveillance upgrade for the
  long-range radar, behind its own research, and two settings on the Radar page, both off. "Orbital objects are found only by
  radar" hides asteroids, stations and wrecks in orbit until a radar with the upgrade finds them, a quest or the orbital scanner
  points to them, or you land there. "Orbital objects show only while a radar covers them" draws a found object only while such a
  radar sees it. Your own things in orbit, places you have a map on and quest sites always show, and flying anywhere stays allowed.

### Balance

- The gun bonus (1.5 times; under Combat Extended an aiming accuracy of at least 0.9) is authored. For orbit, the planet's radius
  is Earth's; the orbit's height (400 km) and an orbital object's radar size (1,000 square metres) are authored, which lets the
  long-range radar see about 30 world tiles round straight overhead.

### Compatibility and limits

- A radar sees into orbit only more or less overhead; things over the rest of the world need a radar there.
- Turning "Orbital objects are found only by radar" on takes effect on a colony already under way: everything in orbit not yet
  found disappears from the world map until found.
- A world object another mod draws by its own means, not through the game's icons, would still show.
- These two changes share files and are in one commit.

## [0.95.0] - 2026-11-30 - Draft

HF in vehicles: the rest (digital and supplies from the road, HF in flight)

### Added

- **Digital requests from the road**: where no voice reaches a far town, a convoy whose vehicle carries the HF compact all-mode
  set reaches it by weak-signal digital, for requests and a check-in.
- **The allied supply drop from the road**: a convoy's call offers it too, and it lands at your nearest colony, as a trader or
  help does.
- **An aircraft works its HF set in flight**: once a tenth of a game hour it tries home through its wire aerial, by voice, then
  Morse, then digital; the flight's inspect text says how it stands, and the people aboard get the in-touch mood. Its engines
  cost it 6 dB on receive, unless it carries the compact set.

### Fixed

- **The HF compact set's own clock now counts**: on a digital link home it was asked for 3 dB more signal, as a set with no
  clock is, because the vehicle's ordinary radio was asked instead of the set.

### Compatibility and limits

- An aircraft in flight is in touch for the mood and its own line only: advice by radio and calls to other factions are not made
  from the air.

## [0.94.0] - 2026-11-30 - Draft

Calls in the logbook's columns

### Added

- **More calls fill the Log tab's logbook columns**: another faction's doctor or mechanic advising, a call to a faction, a new
  radio friend and a neighbour's call now keep the other station's callsign, the band, mode, signal report and power we sent.

### Changed

- **A QSL card's signal report reads off the S-meter** (the owner's card of 30 November 2026, "Match the S-meter"): its strength
  figure is what the settlement's receiver hears of us, on the same IARU Region 1 scale as the Log tab's meter, where it had been one
  S-unit for each 3 dB of the link's margin. Readability still comes from the margin. Cards already earned keep their report.

## [0.93.0] - 2026-11-30 - Draft

The Log tab's new look

### Added

- **The station's Log tab has a new look**: a front panel with an amber display of the station's callsign, the time in UTC, its
  grid square and the date, with counters and each award as a framed certificate; radio friends with portraits and a bar towards
  the next stage; settlements in reach in their faction's colours, with the band, the relays and an S-meter on IARU Region 1's
  scale; and the log by day or as a station logbook's columns, a choice the game remembers.
- **The power the station sends, through its amplifiers** (the owner's addition of 30 November 2026): the panel's TX figure is what
  goes into the antenna after the strongest working amplifier on that cable, with the radio's own power beside it and each amplifier
  in its tooltip; each settlement in reach says the watts sent.

### Changed

- **The Log tab draws only what is in view**, and lays the log out once each time an entry is written, where it measured all 200
  entries every frame while open.
- A new QSL card's log entry keeps the call, band, mode, report and power, for the logbook's columns.

### Save compatibility

- Safe to add to a save: log entries gain optional details, and older entries load without them, showing empty cells.

## [0.92.0] - 2026-11-30 - Draft

Calls to other factions from the road

### Added

- **A convoy can call another faction**: a new **Call a faction** button on a convoy lists the settlements its radios reach now,
  by its ordinary radio through any relay or by a vehicle's HF set. The convoy's best talker makes the call: a check-in, a first
  call's QSL card worked from the road, and a trader or help sent to your nearest colony.
- **Other factions' doctors by HF**: someone tending or repairing in a convoy, or at a camp beside a dual-band vehicle, now reaches
  another faction's doctor or mechanic through the vehicle's HF set where the ordinary radio finds none.

### Compatibility and limits

- From the road a call goes by voice only: digital requests to far towns still need a station at home. The allied supply drop is
  not offered from the road.

## [0.91.0] - 2026-11-30 - Draft

The missile batteries can be built

### Added

- **The three missile batteries can be built**. Their own pictures are in: each system's launcher with rails that turn to the
  target, its fire-control radar with a dish or antennas that turn, and its missile, drawn on the rails while loaded and in
  flight. Research surface-to-air missiles after radar, make missiles at the fabrication bench, and build a launcher within reach
  of its fire-control radar, both under open sky, with a radar station to find the targets. The player guide's Radio chapter has a
  new section.

### Compatibility and limits

- One picture serves each missile lying in a stockpile, loaded and in flight; the smoke behind it in flight is the game's.

## [0.90.0] - 2026-11-30 - Draft

HF radio in vehicles

### Added

- **HF sets for vehicles**: three sets for a vehicle's new HF radio bay, each 100 W of single-sideband voice on 80 m to 10 m,
  dearer as they shrink and do more: the **HF rack set** (25 kg, voice only), the **HF mobile set** (a tuner and a Morse key
  inside) and the **HF compact all-mode set** (tuner, key, digital modem and clock, a noise blanker, and automatic linking, so it
  works with nobody aboard). Where a convoy's ordinary radio finds no way home, its HF set tries: by voice, then by Morse, then by
  digital.
- **HF antennas for vehicles**, on a mount of their own: the **HF whip** (cheap, poor, worst on 80 m), the **motorised HF whip**
  (dear, better on every band, tunes itself), the **HF halt wire** (cheap and the best, but only while the vehicle stands still) and,
  for aircraft, the **HF wire aerial**. A set with no antenna does nothing and says so; a whip or wire behind a set with no tuner
  loses signal.
- **Calls passed on by HF**: a hand-held on a camp or site map that reaches a vehicle's dual-band radio now gets home through that
  vehicle's HF set when its VHF finds no way. Someone must sit in the vehicle to pass the call on, unless the set links
  automatically.
- **Engine noise**: a moving vehicle's own engine costs its HF set 6 dB on receive; the compact set's noise blanker takes it away.

### Compatibility and limits

- HF from a vehicle goes straight to an HF station at home, never through a relay. Working far towns from the road (logbook
  contacts and faction calls from a convoy) is designed and not built yet. An aircraft's HF set counts on the ground or in a
  convoy, not in flight. Other factions' vehicles gain nothing from an HF set.
- The seven fittings borrow the dual-band radio's and the repeater kit's pictures until their own icons are drawn.

### Save compatibility

- Safe to add to a save. It needs D'thorga Framework 0.392.0, which gives the vehicles their HF bays.

## [0.89.0] - 2026-11-30 - Draft

Digital modes and the radio room (HF station upgrades, slice D)

### Added

- **Weak-signal digital**, after FT8: decoded about 21 dB below the noise, about 31 dB further than speech. The **digital
  interface** fits a set with single sideband (the HF station, the terminal); the HF manpack has a modem and a GPS clock of its
  own. A convoy reached only by digital is in touch with no advice, lessons or chats; a far town only digital reaches takes
  requests (trader, aid, check-in) and nothing else.
- **The all-mode transceiver** for the radio desk: single sideband and Morse on VHF and UHF, dearer, and needed before the desk takes
  a digital interface.
- **The beacon monitor**: the HF bands tab lists the far towns each band is really open to this hour, and it keeps the station's clock
  synced, without which digital needs 3 dB more.
- **RF in the radio room**: 100 W or more into an antenna within 10 cells locks up the digital computer while it sends; **ferrite
  chokes** cure it.
- **The operator's ear**: the most practised colonist on radio watch shifts what Morse and SSB need between tiles by up to 3 dB either
  way, by their hours on the air.

### Fixed

- **The HF bands tab scrolls**: with five bands since 0.88.0 it ran past the bottom of the panel.
- **The world map's band rose gives each band its own colour**: every band but the lowest had shared one.

### Compatibility and limits

- Digital is not carried by relays, as Morse is not. The channel ledger counts no digital use on the map yet, so many digital signals
  sharing one channel is not modelled.

## [0.88.0] - 2026-11-30 - Draft

Three more HF bands and fan dipoles (HF station upgrades, slice C)

### Added

- **80 m, 15 m and 10 m**: the HF station, the manpack, settlements and other factions' doctors work all five bands, by the same
  VOACAP and LFMF tables, now holding five bands. 80 m is the night band and the region round you; 15 m and 10 m open far by day
  on a busy sun and stay shut most of a quiet sun's years.
- **Seven new dipoles**: 80 m flat (41 cells), inverted V (29) and shortened (14); 15 m and 10 m flat and inverted V. Each takes the
  telescopic mast or lattice tower.
- **Fan wires** for the flat dipoles and inverted Vs of 80, 40 and 20 m: more wires from the same feed, so one antenna works every
  higher band, each half a decibel below a dipole of its own, drawn hanging from the feed.

### Compatibility and limits

- The HF tables shipped with the mod grow from 3.3 MB to 7.6 MB, read once when HF is first used. An HF link now weighs five bands
  instead of two, so its HF share costs about two and a half times as much; links are still worked out when asked, not each tick.
  Not yet measured in play.
- 80 m's gap at 3.7 to 3.776 MHz in the Australian class licence is not modelled; the band is one stretch.

## [0.87.0] - 2026-11-30 - Draft

A battery for every station (HF station upgrades, slice B)

### Added

- **A station battery for the desk, the terminal and the HF station**. Through a power cut the station runs on it: lead-acid about
  7.5 hours on the HF station, cutting out at half its charge; lithium (after Microelectronics) about 13.5 hours, down to a tenth,
  but no charging below freezing. Its charger floats it from the grid and shows in the grid's draw. The same model and figures as
  the vehicles' house battery.
- **A lead-acid station battery wears and freezes**: deep drains and sitting run down wear it, and run down in a freezing room it
  freezes and cracks over about half a day, with messages as each starts.
- **A station solar panel** (200 W, after Solar panels) charges the battery by day with no grid at all, so a remote station or a
  repeater's relay site needs no generator.
- **Two settings**, on the Stations and noise page under Station batteries: "Station batteries wear" and "Run-down station batteries
  freeze", both on.

### Fixed

- **The radio terminal takes upgrades**: it had no Upgrades button, so the aviation and marine transceivers and the selective call
  listed for it could never be fitted.

## [0.86.0] - 2026-11-30 - Draft

The HF station's first upgrades (HF station upgrades, slice A)

### Added

- **The HF station takes upgrades**: the Morse key, the second transceiver, and a new ALE controller, HF's selective call. It
  shows the Waterfall tab while that setting is on.
- **The HF manpack has a Morse key of its own**, so a caravan carrying one stays in touch by Morse with an HF station that has a key,
  with no keyed vehicle.
- **A noise blanker for every station** (the desk, the terminal and the HF station): the colony's own machines' noise 6 dB quieter to
  its receiver, never the sky's or a jammer's.

### Changed

- **HF's channels are 3 kHz wide** (the owner's word: 25 kHz on HF "is humongous"). The link sheet and waterfall say so; every use
  still takes one channel, so who is served does not change. VHF and UHF keep 25 kHz.
- **The second transceiver's description no longer promises ten colonists**: it doubles the station's channels, whatever it serves.

### Fixed

- **The waterfall's floor counts the receive preamplifier** when no radio is in touch; it read the bare receiver before.

## [0.85.0] - 2026-11-30 - Draft

Your own missile batteries (radar slice 4, part 1)

### Added

- **Surface-to-air missile batteries**. Three systems, each a launcher and its own fire-control radar, with envelopes from
  published figures: short-range (after the Rapier, 400 m to 6.8 km, up to 3 km), medium-range (after the basic Hawk, 1.5 to 25
  km, 60 m to 13.7 km) and long-range (after the S-75, 7 to 35 km, 450 m to 27 km). **The buildings and missiles are not in the
  game yet**: their Defs wait, unloaded, for their own pictures.
- **Missiles are items**, made at the fabrication bench and hauled to their launcher as fuel is, one spent a shot. A launcher shows the
  missiles it holds.
- **A missile you can see fly**: it leaves the launcher with a smoke trail and steers at its target; the hit or miss is decided as it
  arrives.
- **Over the colony the short-range system fires at hostile aircraft and falling drop pods** that a radar station sees. A hit damages
  an aircraft through its parts; a pod that is hit still lands, with everyone inside downed.
- **On the world map, batteries fire at a raid the radar is holding back**, while it is inside their reach on its way in. Each hit
  takes raiders out of the raid that will land; a raid cut down far enough turns back, with a letter.
- **One target at a time, more with upgrades** (the owner's word): a fire-control radar guides at one target as built, two with the
  second tracker, four with the phased-array antenna (medium and long range), behind its own research.
- **Hold fire**, a switch on each fire-control radar.
- **Two settings**, on the Radar page under Air defence. "Air defence engages inbound raids on the world map": on. "Air defence fires
  at unidentified contacts": off, so a battery waits until the radar has identified a contact as hostile.

### Balance

- Kill chances are the published ones where one exists (0.7 short, 0.56 medium) and authored where none does (0.3 long, from the
  Soviet rule of three or four missiles a target); an aircraft that turns and flies low leaves 80 % of it, and a colonist on radar
  watch or the plot extractor adds 10 points. Raiders a hit accounts for (1, 2 and 3), costs, power and research are authored.

### Compatibility and limits

- **The radio's map scale is 1 m a cell, so a whole map sits inside every missile's real arming distance.** The map is taken to stand
  for the last half-kilometre of the way in: only a system that arms within 500 m fires over it (the short-range one), and its minimum
  range is not applied there. A labelled simplification.
- The medium and long-range systems never fire over the colony itself, only at raids on their way in; the long-range one cannot
  reach anything below 450 m, so a low air raid passes under it; the short-range one cannot reach a drop's carrier at 5 km up.
- A raid is thinned only while a radar holds it: a raid with no warning (walk-ins, or too short a warning to hold) is not fired on
  before it lands.
- A thinned raid never falls below the least its faction can send; below that it turns back.
- Other mods' aircraft and countermeasures do not yet lower a missile's chance; radar-aimed guns, enemy gravships and orbital
  surveillance are the next parts of this slice.

## [0.84.0] - 2026-11-29 - Draft

The radar can be built

### Added

- **The radar stations and the radar console can be built**. Their own pictures are in: the gap-filler, air-search and long-range
  stations, each with its antenna turning on top while it has power, and the console. Research radar after local radio, build a
  station under open sky and a console, and the colony is warned of drop and air raids; the player guide's Radio chapter has a new
  Radar section.

### Compatibility and limits

- The console is one picture the game turns as you place it, as the base station's is.

## [0.83.0] - 2026-11-29 - Draft

The road channel and a call for a load

### Added

- **The road channel**: a convoy with a radio hears other travellers within 3 tiles, another faction's caravan or town that keeps
  radios and is not hostile, through the one link budget. When home is out of reach, one heard warns the convoy of an ambush
  ahead, and the ambush choice names who warned. Needs Vehicle Framework.
- **A call for a load** (RN18): a colonist with a hand-held in touch, with at least 4 loose stacks around them and 60 cells or more from a
  loop vehicle's drop-off, calls the nearest loop vehicle with a loading grab. Once done at its stop, it drives over, lifts what it
  gathers there, and goes back to its loop. At most once a day each colonist. A new setting, on. Needs Vehicle Framework, the route kit and
  D'thorga Framework 0.387.0.

## [0.82.0] - 2026-11-29 - Draft

The roll call, the weather net, distress calls and overheard raiders

Agent-authored text in this version: the new words and the checked-in mood, for the owner's review.

### Added

- **A roll call twice a day**: at 08:00 and 20:00 the colonist on watch calls your caravans. Each that answers gives its position
  for the Log and its people feel checked in; one with a radio that does not answer gets a Not heard from alert with its last
  report. Allies in reach check in at the same time, and one due a check-in with nobody on watch loses 1 goodwill. A new setting,
  on. Caravans' reach home needs Vehicle Framework, as the evening call does.
- **Neighbours and strangers call ahead**: a neighbour in reach warns of a cold snap, heat wave, fallout, flashstorm or solar flare two to
  six hours before it comes (a flare also by your own HF station), and a stranger coming to the colony calls an hour first. Someone must
  be listening; the event is only later, never different. A new setting, on. Other modders can add incidents in XML.
- **Raiders' radios can be overheard**: raiders from a faction that keeps radios talk as they come. With someone on watch and a station
  that hears them, the raid is held back about two hours with a warning: how many and from which side on a good line, only that
  something comes on a poor one. Our own jammer deafens us too. Drop-pod raids stay the radar's. A new setting, on.
- A dev action, Roll call now (this map).

### Save compatibility

- Safe to add to a save in play: each colonist's last roll call report is saved; the not heard from list is made again at the next roll
  call.

## [0.81.0] - 2026-11-29 - Draft

Word of mouth: raids warned of, runners, pen friends, caravans asked for and visiting healers

Agent-authored text in this version: the new words and the letter's mood figures, for the owner's review.

### Added

- **Travellers and neighbours warn of raids in person** (the owner's direction of 29 November 2026: what the radio gives, a colony
  learns more slowly by word of mouth): when no radar or radio warned of a raid, visitors on the map, or a nearby town the radio cannot
  reach, warn of it about one time in three, and it comes half as much later as a radio warning gives. A new setting, on.
- **A runner with a request**: a town the radio cannot reach, within 12 tiles, may send a runner asking for your healer or builder. Say
  yes and send them as a caravan within ten days, for 12 goodwill. Under the renamed setting "Neighbours ask for help (by radio, or by
  runner)".
- **Pen friends by caravan**: a colonist who gets on well with a visitor from a faction the radio cannot reach keeps in touch; later
  caravans bring letters, the friend in person, or word of their death.
- **Ask a caravan to send another**: right-click a trader of a faction the radio cannot reach to have another caravan sent, on the game's
  own terms (an ally, 15 goodwill, the game's wait). It arrives in about two days.
- **A visiting healer**: right-click a visitor with Medicine 6 or more from a faction the radio cannot reach, to have them stay by your
  doctors and talk them through tending and operations, on another faction's doctor's terms, in person.
- Two dev actions: Runner with a request now, and Pen friend letter now (selected colonist).

### Save compatibility

- Safe to add to a save in play: runners' requests and pen friendships are saved; a healer asked to stay by is forgotten on a load and
  asked again.

## [0.80.1] - 2026-11-29 - Draft

The dual-band radio inside a vehicle shows its own picture

### Fixed

- **The radio inside the dual-band fitting borrowed the repeater kit's picture**: it never stands on a map, but the game asks
  every thing for a picture. It has the dual-band radio's own icon now, being the same radio. Nothing in play changes.

## [0.80.0] - 2026-11-29 - Draft

The world answers: life on the air, slice 4

Agent-authored text in this version: the everyday news lines, for the owner to review.

### Added

- **The gossip hour**: at six each evening, when your stations reach a neighbour, the air opens for an hour with the day's news from the
  world (a town lost, a new leader, work going, a caravan on the road). Colonists at their leisure listen at a radio or on a hand-held,
  and each neighbour in reach is a little warmer towards you, once a season.
- **Broadcast evenings**: a colonist with a good voice (Artistic or Social 6 or more) may go on the air for the colony from a radio desk
  in the evening. Anyone with a hand-held can listen, the better the voice the more they enjoy it, and colonists away in a caravan your
  stations reach are glad to have heard home.
- **Friends with lives**: a radio friend now calls first now and then, with news of a new leader, trouble near their town, or everyday
  life. When they die, they are first not heard from for a while; and when their people fall, they may come to the colony to join you.
- **Breaks on the air**: a colonist with a hand-held in touch may break by ranting on the open channel (everyone listening minds), or by
  calling out to nobody in the dark, where someone now and then answers: a new radio friend, or rarely a stranger who comes to join.
- **Silent key**: when a colonist with a callsign of their own dies, the Log marks them a silent key, the colony holds a memorial net that
  evening for everyone in touch, at home or away, and the neighbours send their condolences.
- **Word of mouth** (the owner's direction of 29 November 2026): a visiting trader, visitor or traveller of any faction, with a radio or
  without, tells the colony the world's news it carries, and warns of a hostile town close by. A tribe's caravan now brings what a tribe
  never could by radio.

### Compatibility and limits

- **No new settings**: all of it follows "Colonists talk on the radio by themselves", except word of mouth, which needs no radio.

## [0.79.0] - 2026-11-29 - Draft

Radar in rain and under jamming

### Added

- **Rain shortens a radar's reach, by band**. Rain on the radar's map, out to 20 km round it, costs it reach by the ITU's own rain
  figures: the gap-filler radar loses a good part of its reach in a storm, the air-search radar a little, the long-range radar
  almost nothing. The game's rain counts as 6 mm an hour, Atmosphere Overhaul's own figure; snow and freezing weather count as no
  rain. Its inspect line says when rain is cutting its reach.
- **Low flyers hide among the ground's echoes**: a target under 100 m needs a stronger echo to be seen.
- **A jammed radar sees again close in** (RD5; the owner's card of 28 November 2026, "burn-through by the sum replaces the flat jam
  radius", and of 29 November, each jammer's strength worked out from its radius). A hostile jammer near a radar station cuts how far it
  sees, the more the nearer it stands, and a bigger radar sees through further: the long-range radar about five times as far as an
  aircraft's own radar would. Contacts beyond that leave the scope, and a held raid's warning is shorter. Its inspect line says how far it
  still sees.

### Compatibility and limits

- Jammers in flight over a world tile do not yet jam our radars between tiles, and rain is counted only over the radar's own map. With
  Atmosphere Overhaul active, rain could later be read along a radar's whole path.
- The radar's buildings still arrive once their pictures are picked.

## [0.77.0] - 2026-11-29 - Draft

Each settlement's own radio

### Changed

- **Each faction's settlements keep a radio that suits them**: none for tribes and medieval towns, as before; a base station for
  industrial towns, as before; a stronger, quieter set on a taller mast for spacer and more advanced towns, on every band; and the
  strongest of all for the Empire, with Royalty. Advanced towns are heard further and hear further, and a hostile tribe or
  medieval town can no longer overhear you ask for a trader. Its figures are gameplay choices.

### Compatibility and limits

- **For modders: a faction's settlement radio is a SettlementRadioKitDef**, chosen by the faction it names or else by tech level, naming a ThingDef
  with the radio's comp; a kit with no radio means none.

## [0.76.2] - 2026-11-29 - Draft

The dual-band radio and radio coverage icons

### Fixed

- **The dual-band radio and the world map's radio coverage button had borrowed another's picture**: the dual-band radio showed the
  repeater kit's, and the coverage button the signal bars'. Each has its own now: a set with two whips banded blue and orange, and
  a mast on a map tile with rings of signal round it. Bought after local tries did not suit.

## [0.76.1] - 2026-11-28 - Draft

The lattice tower the owner picked

### Fixed

- **The dipoles' lattice tower has its final picture**: Radio 0.64.0 shipped an earlier try. The final one is the taller platform with a ladder up its face. It is drawn now, with the pale background
  its master kept behind the ladder cleared by the parts' script.

## [0.76.0] - 2026-11-28 - Draft

Acting on what is heard: life on the air, slice 3

### Added

- **A colonist alone in trouble calls for help on the radio**: downed, bleeding badly or under attack, with a hand-held in touch and
  nobody near. Whoever is listening hears it, and with the new setting "Colonists go to a call for help" (on) and the station's
  standing order, the nearest colonist who can doctor carries them to a bed or tends them.
- **Sighting reports**: a colonist with a hand-held who sees raiders or manhunting animals arrive calls it in (how many, who, which
  side). With the new setting "Colonists take cover on a sighting" (on) and the standing order, those in touch who do not fight take
  cover indoors for about an hour.
- **Urgent calls go first**: a call for help or a sighting takes a channel from colonists chatting when a station is full, and waits,
  logged, when it cannot.
- **Hours on the air**: colonists earn a callsign of their own at about 12 hours, shown beside their name; a practised voice is misheard
  less, an abrasive one sometimes sours a chat, a kind one smooths it over.
- **Carry radio**: a new column in the Assign tab, beside Carry, has a colonist keep a hand-held in their pack, picked off the shelf as
  medicine is, so it goes with them in a caravan.

### Changed

- The three radio-watch figures (the missed neighbour's retry, the watch's hour, the trader order's hour) moved into the radio's rules,
  where modders can change them. Nothing in play changes.


## [0.75.0] - 2026-11-28 - Draft

Jamming pods, the Prowler's bands and jammed world links

### Added

- **A radio jamming pod for any aircraft**: a fitting on the pylon the self-protection pod uses. In the air with its switch on, it
  floods the VHF and UHF bands below it with noise, ours included; never HF. Its switch starts off.
- **Jamming reaches links between world tiles** (EW3): each end hears its own map's jammers, and any aircraft with a pod switched on
  flying over its tile, holding station or passing. Convoys, advice, medevac and faction calls all follow, and the link sheet says
  jamming drowns the signal.

### Changed

- **A jammer covers only the bands its frequencies reach** (EW4): the Prowler's pods jam the real pods' bands, which hold the 2 m band,
  the air band and the 70 cm band; a jammer naming none, as the Busbar's mast, still jams every band.

## [0.74.0] - 2026-11-28 - Draft

Radar: stations, a scope and early warning

### Added

- **Radar stations that see the sky**. Three stations, each a turning antenna on a mast: a 3 by 3 gap-filler radar that sees a
  ten-pod drop about 14 km out, a 5 by 5 air-search radar that sees it about 71 km out, and a 9 by 9 long-range warning radar that
  sees it to the horizon. Each works on power under open sky; a roof over it blinds it, and an alert says so. How far each sees
  comes from the real radar sum: the echo falls with the fourth power of distance, a real aircraft needs about 21 dB above the
  noise to be seen, and the curve of the world and the hills on the way cut it short. A radar on a hill or a tower sees further.
  Every station figure is authored. **The buildings arrive once their pictures are picked**: until then nothing of the radar can
  be built.
- **A radar console and its scope.** A colonist on radar watch sits at the console while anything is still unknown, and identifies it
  sooner by their intellectual skill. The scope sweeps north up, with range rings in kilometres and a diamond for each contact: unknown
  yellow, friend blue, neutral white, hostile red. A second scale shows aircraft and falling things over the colony itself.
- **Early warning of drop and air raids.** When a radar sees a drop-pod or air raid coming, the raid is held back by how far out the
  radar saw it (about an hour and a half for an air-search radar, at most four hours) and a letter says how many, from where and when,
  first as unknown contacts and then, partway through, who they are. A diamond closes on the colony on the world map, and an alert counts
  down. Walk-in raids are not held. One hold per raid: a raid the radar holds is not held again by an ally's warning, Rimatomics or
  Fortified Features Framework.
- **Radar upgrades.** A lattice tower or a tall tower raises the antenna; an automatic plot extractor identifies contacts with nobody on
  watch; a radar data link shares a radar's picture with another colony whose base stations reach this one's by radio, relays and
  repeaters included, so a radar on a hill or at an outpost warns a colony elsewhere.
- **Missiles, shells and other radars.** With InterRim Ballistic Missile, its enemy missiles in flight show on our radars and warn by
  letter, and IRBM counts a missile our radars see as detected. With Combat Extended, its long-range shells in flight show and warn. With
  Fortified Features Framework, its missiles and drop-pod tracks show, and its radars are listed on our console; joining its network is
  a later slice. With Dubs Rimatomics, its radar dish is listed on our console.
- **A new setting, "Radar warns of drop and air raids"** (Radar page, on): when a radar sees a drop or air raid coming, the raid arrives
  later, by how far out the radar saw it, and a letter warns of it. Off, raids come as usual and the radars still show what they see. Also
  on the setup page, which shows again for this.

### Changed

- **An ally's raid warning needs someone listening**, as other calls do since 0.73.0 (radio watch): a warning nobody hears is missed and
  logged, and the raid comes as the game sends it.

### Save compatibility

- Safe to update. Held raids and their world-map contacts are saved; nothing changes in a save until a radar is built.

### Compatibility and limits

- A radar is a building with CompProperties_Radar (frequency, peak power, antenna gain, bandwidth, noise figure, mast height, the turning
  antenna's picture). Other parts feed the radar through Phobos.Radio.Services.RadarTargets: things in flight between tiles, things over
  a map, and other mods' radars for the console.

## [0.73.0] - 2026-11-28 - Draft

Radio watch and standing orders

### Added

- **A call is heard only while someone listens** (the owner's answer of 28 November 2026: no setting, the remedy is kit): someone at a
  station's desk, or an awake colonist whose hand-held is in touch, through repeaters, relays or a vehicle's cross-band too. A
  neighbour's call nobody hears is missed and logged, and they try once more three hours later. The station's inspect text says who is
  listening, or that calls will be missed. An ally's raid warning follows the same rule from 0.74.0.
- **Radio watch, a new work**: a colonist with it keeps watch at a station's desk while nobody else is listening, an hour at a time. It
  is not ticked for colonists already in a save: choose who keeps watch.
- **The selective call**, a cheap station upgrade: a call nobody hears wakes the colonist asleep with radio watch highest in their work,
  with the game's own disturbed sleep.
- **Standing orders**, a button on each station: answer neighbours who ask for help at once (on), and ask an allied trader in once a day
  when the colony's silver is over an amount you set (off, as it costs goodwill and risks an ambush). Whoever is listening carries them
  out, and the Log says who.

Agent-authored text and figures, for the owner to revise.

## [0.72.1] - 2026-11-28 - Draft

Settings you can reach

### Fixed

- **The settings window is laid out like the other D'thorga mods' windows** (the owner's report of 28 November 2026): pages down the
  left, search over every page, Changed only and a reset per page. The old single list had no scroll, so the settings past the
  window's edge (the comms console, the three world-map pictures and the callsign) could be found by search but never reached.
  Every setting keeps its saved value.

## [0.72.0] - 2026-11-28 - Draft

The radio's own solar flare

### Changed

- **Radio stations keep working through a solar flare** (the owner's card of 28 November 2026, "the radio's own flare"): the game's
  flare still cuts every other powered thing, but a radio station, terminal or amplifier off only because of the flare works on, as a
  real flare does not cut mains power. One switched off or broken down stays off.

### Added

- **A solar flare blacks out HF on the sunlit side**: calls by the sky fail where it is day halfway along their path, as on Earth;
  the ground wave, VHF and hand-helds carry on, and the night side stays open. A letter warns when a flare begins, and the HF
  bands tab and the band rose show it.
- **A setting, Show a solar flare's reach on the world map** (off by default): amber rings over the sunlit half during a flare.

## [0.71.0] - 2026-11-28 - Draft

The grey line, skip zones and the QSL album

### Added

- **Two HF pictures on the world map, each off until picked** (the owner's card of 28 November 2026): the grey line, the day and
  night edge round the globe where HF often opens at dawn and dusk; and the skip zones, a ring round the colony for each HF band
  where the sky first brings it back down this hour. Settings: Show the grey line on the world map, Show HF skip zones on the world
  map, both off.
- **The QSL album**: every card in one window, newest first, by faction or farthest first; a click turns a card over. Open it
  from the Log tab.

## [0.70.0] - 2026-11-28 - Draft

Rare stations and listener cards

### Added

- **Rare stations** (the owner's cards of 28 November 2026, QSL cards in play, part 4): about once a season, with an HF station built, a
  rare station comes on the air for 6 to 12 hours, a ship at sea, an expedition on the ice or a lone outpost, at least 1,000 km away,
  by letter. The HF station's button Call it works it while a band is open, for a rare card that reads for more mood and earns its
  own award; when no band is open it says so.
- **Listener cards**: a settlement your station hears but cannot reach (its signal reaches you, yours does not reach it) sends a
  listener's card, marked heard only; it counts toward no award and never stops a worked card later.

## [0.69.0] - 2026-11-28 - Draft

More radio awards

### Added

- **Five more radio awards** (the owner's cards of 28 November 2026, QSL cards in play, part 3): every kind of land a station
  stands on, 10 and 25 grid squares, a contact 10,000 km away or more (the far side of the world, with HF), and every landmass
  with a station on it. Each comes with its letter, its place in the awards' mood and, by the bureau, its framed certificate.

### Save compatibility

- Safe to update: older cards take their biome and place the first time the awards are counted, while their settlement stands.

## [0.68.1] - 2026-11-28 - Draft

One hold per raid

### Fixed

- **An ally's raid warning never holds a raid another mod is already letting go** (the owner's card of 28 Nov 2026, "one hold per
  raid"). Dubs Rimatomics' ATOM radar lets a raid it held go as a fresh one, and the ally used to hold it again; with Rimatomics holding
  the radio's queued raid in turn, the same raid could arrive again and again. Now a raid the radio holds is recorded with D'thorga
  Framework (0.383.0), which lets it through Rimatomics' and Fortified Features Framework's holds when it comes, and the radio holds
  nothing Rimatomics is letting go.

### Save compatibility

- Safe to update. A raid already held when you update is not recorded, so Rimatomics or Fortified may hold that one raid again, once.

## [0.68.0] - 2026-11-28 - Draft

The QSL wall, certificates and the ham shack

### Added

- **The QSL wall** (the owner's cards of 28 November 2026, QSL cards in play, part 2): a cork board that holds six QSL cards as a
  bookcase holds books, each shown by its own picture; colonists take a card down to read it, and the cards add beauty.
- **Award certificates**: each radio award comes framed by the QSL bureau, packed to be placed; colonists admire it as art, its
  title the award. Awards from before come with the next visitors.
- **The ham shack**: a room with a radio station and a QSL wall. Radio lessons, a neighbour's call and work under advice go 10%
  faster there, and radio operators get +2 mood while the colony has a decent one.

## [0.67.0] - 2026-11-28 - Draft

A hand-held carried in the pack works as a worn one

### Changed

- **A hand-held carried in a colonist's inventory works as if worn** (the owner's question and choice of 28 November 2026: dozens of
  colonists carried their radios in Combat Extended loadouts, which fill the inventory and never wear anything, so the radio did
  nothing for them). With no hand-held worn, the best one carried (most power, then the tallest aerial) counts for everything a worn
  one does: the signal button, the line to the antenna, the in-touch mood, advice, the awards' mood and the dual-band vehicle hop.
  Spares in the pack are not extra radios on the air, so they take no channels.

### Compatibility and limits

- A carried hand-held does not take the belt slot, so a colonist can carry one and wear a shield belt. Nothing of the game's or
  Combat Extended's is changed: the button comes through D'thorga Framework 0.381.0.

### Save compatibility

- Safe to update: nothing new is saved.

## [0.66.0] - 2026-11-28 - Draft

QSL cards you can hold, by the bureau

### Added

- **QSL cards you can hold** (the owner's cards of 28 November 2026, QSL cards in play, part 1): every card the logbook shows now
  comes as a real card, a book in the game's own way, so colonists read it for recreation with the game's reading job and keep it
  on a shelf; reading one lifts the mood a little (+2, +3 for a card from 50 km or more). The logbook still shows a card at once.
- **The QSL bureau**: the cards come later, all together, with the next friendly trader caravan or visiting group on a home map,
  dropped beside them with a message. Older cards come by the bureau too.

### Save compatibility

- Safe to update: each logbook card remembers whether its card has come; older cards are awaited, and come with the next visitors.

## [0.65.0] - 2026-11-28 - Draft

Callsigns from the world's own places

### Changed

- **Callsigns come from the world's own named places**: a station's prefix is three letters from the mountain range, sea, lake or
  bay it lies in or nearest to, names the game gives each rolled world, so every world has its own prefixes, unlike any on Earth:
  KSM4QX near the Kasiko Mountains. Your colony takes its area's prefix too, and neighbours nearby share it. The card and the
  logbook's settlements in reach name the area. Older cards take their area and new callsigns the first time they are shown while
  their settlement stands. Your own callsign setting still wins.

## [0.64.0] - 2026-11-28 - Draft

HF reaches round the world by the sky

### Added

- **HF reaches far places by the sky** (the owner's card of 28 November 2026, "Build skywave now"): between tiles an HF band now also
  goes by the sky when it is open on that path, by VOACAP's predictions for its hour, season and the sun's cycle; the stronger of
  the sky and the ground carries the call. 40 m works regionally by day and far by night, 20 m far by day; close in, 20 m skips over.
  Whether a band is open on a path is held for the day, so a path opens and shuts as the hours turn. A dipole's height decides where
  it reaches: low, it throws its signal upward, for the region round it; high, it throws it low, for far places.
- **Settlements answer on HF**, so faction calls, advice, radio friends and neighbours reach far settlements when a band is open.
- **Masts for the dipoles** (the owner's card of 28 November 2026, "make use of all of these"): each dipole comes on a guyed steel
  pole and takes an upgrade, a **telescopic mast** (15 m, cheap and quick) or a **lattice tower** (25 m, dear and slow). A taller
  mast throws the signal low and far; a lower one throws it up, for the region round the colony.
- **A setting, The comms console needs radio reach** (off by default): on, the comms console lists only the factions your stations
  reach by radio.

### Changed

- **The HF bands tab and the band rose are shown to every player**, no longer in dev mode only, now that the sky's paths are real.
- **The dipoles are drawn from their parts**, with the mast their upgrade names, rather than as one long picture each: about 160 MB
  of graphics memory saved against a picture for every mast and facing. Their placement ghost is a small picture of the pole.

### Fixed

- **The HF station shows its HF bands tab**, which 0.62.0 left off its tab list.

## [0.63.0] - 2026-11-28 - Draft

The air is alive: colonists talk on the radio by themselves

Agent-authored text in this version: the words and figures of the thoughts, for the owner to revise.

### Added

- **Colonists chat on the radio by themselves** (the owner's cards of 28 November 2026, "the air is alive" first and "lone workers chat
  often"): someone with a hand-held in touch now and then calls another colonist out of earshot, about every three hours when working
  alone and every twelve with others near, choosing someone they like. Both get the game's own chit-chat memory and a line in the social
  log; on a faint link the chat may be misheard and taken as a slight.
- **An evening call to someone away**: between 19:00 and 21:00, someone at home calls their partner, family or a friend who is away in a
  caravan, from a hand-held or a station's desk, once a day. A call that goes through cheers both; one that finds no way through (the
  caravan out of reach, or no channel at the desk) leaves the caller unable to get through. Written in the station's Log.
- **Company through the night**: a colonist in bed who should rest, or one working alone at night, is kept company on the radio by the
  colonist who likes them best and is awake, or by their radio friend. Written in the Log.
- **The guard net**: a drafted colonist's hand-held takes a channel from colonists talking at home when a station is full, so a fight is
  never cut off by chatter. The station's tooltip counts it as its own kind.
- **A setting, Colonists talk on the radio by themselves**, on by default.
- Two dev actions: Chat on the air now (selected), and Evening calls now.

### Changed

- **A colonist's hand-held lights the station's lamp, needle and waterfall only while they are really talking** (a chat, a call, advice,
  a lesson, a friend's chat), no longer by a made-up rhythm; a station's inspect text names who is on the air. Vehicles' orders and
  pictures, and the guard net, keep their rhythm. With the setting off, everything is as before.

### Save compatibility

- Safe to update and to add mid-game. A call in progress is saved with the caller's job; the rest is worked out again after a load, so a
  colonist may have company twice on the night of a load.

### Compatibility and limits

- Calls home reach caravans on the world map only; colonists on another map (a camp, another colony) are not called yet. The record's
  other ideas (the roll call, standing orders, calls for help and more) are not built.

## [0.62.0] - 2026-11-28 - Draft

QSL cards say how they were worked, and HF's first slice

### Added

- **HF radio** (the owner's cards of 28 November 2026, HF's first slice): research HF radio for an HF station (100 W of SSB voice on
  40 m and 20 m), dipoles for each band in three kinds (a flat dipole between two masts, an inverted V on one mast, a short one with
  loading coils: smaller strips for less signal), and a manpack radio worn like a hand-held. Between tiles HF goes along the ground,
  at the world's own scale of about 30 km a tile: tens of kilometres from an upright whip over land, far further over sea, and
  little from a flat dipole, as on Earth; the sky's noise at each end comes from the sun's cycle, the season and the hour. Reaching
  round the world by the sky is the next slice.
- **The HF bands tab and band rose, in dev mode only** (the owner's card): the station's forecast for each HF band and a rose round the
  colony on the world map, from VOACAP's predictions, shown to players once the sky paths are built.
- **A QSL card says the band and mode it was worked on**: "VHF (2 m), FM voice.", "Via one relay station." when a relay carried
  the call, and a Morse contact's report has its third figure, the tone (599). Older cards carry none of it and are otherwise
  unchanged.
- **A setting for the colony's own callsign**, Our station's callsign: printed on every QSL card in place of the one worked out from the
  colony's place. Empty by default, which keeps the worked-out one.
- For modders: a mode Def's keyed marks a keyed tone, as Morse, for the three-figure report; a band Def's path (Hf) sends it by HF's
  ground wave between tiles; an antenna's horizontal marks one lying flat, as a dipole.

### Save compatibility

- Safe to update: each new card keeps its band, mode and relays; older cards load as they were.

## [0.61.0] - 2026-11-28 - Draft

Vehicle radios on the Framework's power rule

### Changed

- **The aviation, marine and dual-band radios, the remote control kit and the repeater kit check their power by D'thorga Framework's
  rule for powered fittings**, as its other fittings do (the owner's card of 28 November 2026). They work as before.
- For modders: the radio load-name constants are kept but marked obsolete; use the Framework's Feeds.Works with the grant.

### Dependencies

- Needs D'thorga Framework 0.371.0 or later for vehicles.

### Save compatibility

- Safe for saves.

## [0.60.0] - 2026-11-28 - Draft

Hand-held radios stack

### Changed

- **Hand-held radios stack ten to a stack** (the owner's report of 28 November 2026: one to a stack, they filled the factory's hoppers and shelves). A colonist putting one on takes one from the stack (D'thorga Framework 0.370.0). Radios of different quality stack apart, as the game's items do.

### Dependencies

- D'thorga Framework 0.370.0 or later, for taking one from a stack.

### Save compatibility

- Safe: radios already made join stacks as they are hauled.

## [0.59.0] - 2026-11-28 - Draft

QSL cards with a picture of home

### Added

- **A QSL card's front is a picture of the sender's home** (the owner's pick of 28 November 2026, part B): painted from its place on
  the planet, the sky at the hour of the contact, ridges as high as its hills, trees, dunes, ice or marsh by its biome, the sea along
  a coast, with its callsign across it and the faction's icon as a stamp (and its ideology's symbol with Ideology). Click a card to turn
  it over: the back is printed on the stock of the sender's tech level, hide to dark gloss, gilt-edged for the Empire, and signed by
  its operator. Each picture is painted once, when first shown.

## [0.58.0] - 2026-11-28 - Draft

QSL cards that read like real ones

Agent-authored text in this version: the notes on QSL cards, for the owner's review.

### Added

- **A QSL card carries a callsign, a grid square and a note**: every faction has a two-letter prefix and every station a callsign
  from it, the digit saying how far north it is; the card is headed by the sender's callsign and says whom it is to, the time in
  UTC, the station's real Maidenhead grid square, the report, the distance and a few words for what the contact was, then 73. All
  worked out from the place and the contact; the same settlement always gives the same card, and older cards fill theirs in.

### Save compatibility

- Cards earned before keep working and gain their callsign and grid square the first time they are drawn, where their settlement still
  stands.

## [0.57.1] - 2026-11-28 - Draft

A QSL card's date

### Fixed

- **A QSL card was dated a day early**. The card read its date at longitude 0 rather than where it came from; it now gives the
  date at the settlement that sent it, as the log gives its lines at the station, or at the colony's home if that settlement is
  gone. Cards already earned show the right date at once.

## [0.57.0] - 2026-11-28 - Draft

The marine band

### Added

- **The marine band for boats** (the owner's answer of 28 November 2026): boats talk on marine VHF (156 to 162 MHz, FM), and every new
  boat comes with a 25 W **marine radio** in its voice radio bay. A station hears boats with the **marine transceiver** upgrade on its
  desk or terminal and a **marine antenna** on its mast. A boat that already has the dual-band set keeps it; a mechanic can swap it.

## [0.56.0] - 2026-11-28 - Draft

A lesson in person at the full rate

### Changed

- **A lesson in person counts at the full lesson rate** (the owner's answer of 28 November 2026): a teacher sitting beside the child at the
  radio terminal now teaches at the game's own lesson rate, face to face, a third faster than a lesson over the radio.

## [0.55.0] - 2026-11-28 - Draft

A setup wizard page

### Added

- **A page in D'thorga Framework's setup wizard**: metres per map cell (in rounded steps), the display mode, allies' raid warnings
  and terminal noise, with Gentler, Standard and Harsher presets for ambushed traders, jamming and relay mast losses. Nothing in
  play changes.

## [0.54.0] - 2026-11-27 - Draft

Contact arcs, children's radio talk, and supply drops by radio

### Added

- **Contact arcs on the world map** (the owner's pick of 27 November 2026): select a colony with a radio station and a line runs to each
  faction settlement its radio reaches, coloured by how good the line is, as the logbook's "Settlements in reach" lists them.
- **A child's radio talk works at our stations** (the owner's pick): the game's own radio talking for children looks only for its comms
  console. With none to use, a child who wants to radio-talk now goes to radio school at one of our stations, or on a hand-held in touch:
  the same learning, a lesson when a teacher is on the radio. With a console, nothing changes. Needs Biotech.
- **An allied supply drop on the radio call** (the owner's pick): the supply drop the comms console offers allies can be asked for on a
  radio call too, at 10 goodwill over a clean line where the console takes 15, and misheard now and then on a marginal line. Needs
  Vehicle Framework and D'thorga Framework 0.361.0.

## [0.53.0] - 2026-11-27 - Draft

Call other factions on the radio

### Added

- **Call another faction from the radio desk** (the owner's cards of 27 November 2026). Select a colonist and right-click a radio
  station: every faction whose settlement your radio reaches can be called. The colonist takes a seat and a channel. Over the call you
  can ask for a trader caravan, military aid, or check in. The game's comms console still reaches everyone, as before.
- **What the radio gives**: a trader caravan comes from the settlement in reach, so a near one arrives sooner than the console's two days;
  a clean line costs less goodwill (10 for a caravan, 20 for aid, against the console's 15 and 25); a check-in earns 2 goodwill, every
  5 days for each faction, up to 75; the first call to a settlement earns its QSL card.
- **What it costs**: on a marginal line one request in four is misheard, the goodwill spent all the same (row 726). A hostile settlement
  that hears your stations may ambush a trader caravan you asked for: it arrives hurt, or not at all (row 727).
- **Allies warn of raids**: when raiders head for a colony and an ally's settlement is in radio reach, the ally calls, and the raid comes
  three hours later (row 728).

### Settings

- **Allies warn of raids by radio** (Radio Framework, the radio's settings): on by default.
- **Hostile listeners can ambush a trader you ask for**: on by default.

### Compatibility and limits

- The raid warning is the radio's first Harmony patch, a prefix on the storyteller's firing of an incident, beside Vanilla
  Expanded Framework's: a raid held back is queued a few hours later and then fires through every other mod's patches as any raid
  does. A raid a quest or the dev tools start is never held. Any ally in reach warns, wherever the raiders come from. A requested
  caravan's travel time is an estimate, and never longer than the console's. Every figure is a gameplay choice. Safe with a
  running save.

## [0.52.0] - 2026-11-27 - Draft

No Comms system on submarines

### Fixed

- **Submarines no longer show a Comms system**, which 0.49.0 gave them by mistake while submarine work is set aside (with D'thorga
  Framework 0.359.0).

## [0.51.0] - 2026-11-27 - Draft

A seat at the radio, and calls at the desk take a channel

### Added

- **The radio desks have seats** (the owner's cards of 27 November 2026). The base station has one spot in front of its microphone and
  the radio terminal two, side by side, shown as the game shows a bench's spot. Put a chair there and whoever works the radio sits and
  is comfortable; with no chair they stand. One person to a seat: someone else wanting the radio uses a hand-held, or waits.
- **A call made at the desk takes a channel**, as a hand-held does: a radio chat, advice, a lesson or a neighbour's call. With every
  channel in use the desk is not chosen, and a call cut off by a vehicle's orders hangs up with a message.
- **A lesson in person at the terminal**: a teacher sits beside the child at the child's desk when both seats are free, and the
  lesson takes no channel.

### Fixed

- The radio planner's and the network's lines no longer say "1 stations".

### Save compatibility

- **A station built before this version may have something standing where its seat now is** (a wall, a machine): its pane says so,
  and nobody can work it from the desk until that spot is cleared or the station is moved. Hand-helds are not affected. Otherwise safe
  with a running save; nothing new is saved but each job's seat.

## [0.50.0] - 2026-11-27 - Draft

An aircraft is a flying relay

### Added

- **An aircraft with the repeater kit passes calls on from its height** (the owner's card of 27 November 2026, with Vehicle Framework):
  holding station over a place, or on its way anywhere. Through its dual-band radio it carries convoys' calls; with only its aviation
  radio, aircraft calls. From 3,000 m its horizon is over 200 tiles, where a mast's is about 20. The network picture draws a holding
  aircraft as a relay, and names one relaying on the way without drawing it.

### Compatibility and limits

- Only your own aircraft relay. Safe with a running save; nothing new is saved.

## [0.49.1] - 2026-11-27 - Draft

The network picture names relays on the move

### Changed

- **A relay that relays on the move is left out of the whole network's picture and named in its pane** (for the flying relay chosen
  by the owner on 27 November 2026, relaying in transit). Calls still pass through it; the picture would otherwise start again each
  time it reached a new tile. Nothing relays on the move until the flying relay is built, so nothing changes yet.

### Compatibility and limits

- Safe with a running save; nothing is saved.

## [0.49.0] - 2026-11-27 - Draft

Radios in every vehicle, and aircraft on their own bands

### Added

- **Every powered vehicle has a Comms system on its Systems tab** (the owner's cards of 27 November 2026, with Vehicle Framework):
  whether a radio is fitted and working, and whether it is in touch with a station on the map, faint, out of touch or jammed.
- **Aircraft, military vehicles and boats leave the factory with a radio**, removable like any fitting: every aircraft an aviation
  radio in a new aviation radio bay, military vehicles and boats the dual-band radio. Aircraft and boats gain radio bays, on their
  Fittings and Health tabs. Vehicles already in a save get theirs once, with a message.
- **Aircraft talk on the real aviation bands**: the civil air band and military UHF, by AM voice. To hear them, fit the aviation
  transceiver to the radio desk or terminal and aviation antennas to a mast on its coax; a built-in whip cannot.

### Compatibility and limits

- Boats use the dual-band radio for now, in place of a marine set (a question for the owner). The aircraft as a flying relay follows
  later. Safe with a running save: each vehicle's factory radio is given once and remembered.

## [0.48.0] - 2026-11-27 - Draft

The path home seen from the side, a relay planner, and full relays marked

### Added

- **A caravan's Radio button on the world map, and the path home seen from the side** (the owner's picks of 27 November 2026). A
  convoy or a caravan on foot with a radio has the signal bars a hand-held has on a map. Pressing it shows each hop of the way home
  from the side: the hills of each tile on the way, the line between the two aerials, and the ground that decides in orange, with
  what it costs. Show that ground looks at the tile on the globe.
- **A relay planner** in the Radio coverage menu: for a relay mast or a relay post, everywhere a new one would itself reach home,
  straight or through the relays there are, so it can be placed where the vehicle picture has a gap.
- **Full relays are marked.** The whole network's picture leaves out a relay with every channel in use, as a real call would be
  refused there, marks its tile in pink and names it in the pane.

### Changed

- **A convoy's out-of-reach line says how far off the ground in the way is**, and a call lost past the horizon says when high
  ground stands in the line as well.

### Compatibility and limits

- The planner shows where a new relay would join the network, not how much new ground it would add: that would take a whole picture
  for every tile. The path's side view takes the tiles on the way as evenly spaced, as a call does. The Radio button and the link
  sheet need Vehicle Framework. Safe with a running save; nothing is saved.

## [0.46.0] - 2026-11-27 - Draft

Jam the call

### Added

- **With The Dead Man's Switch, jamming stops an enemy base calling for help** (the owner's word of 27 November 2026). While a jammer
  switched to radios drowns it, a reinforcement uplink or fire support uplink cannot get its call out when the base's alarm trips: no
  drop pods, no mortar fire, and a message says so. Its call goes out at the next alarm once the jamming stops, so destroy it or keep
  jamming.

### Compatibility and limits

- Its own part, loaded only with The Dead Man's Switch; it changes one check of the Fortified Features Framework that mod runs on, for
  those two buildings only. Under the setting Jamming reaches radios: off, nothing is jammed. Safe with a running save; nothing is saved.

## [0.45.0] - 2026-11-27 - Draft

Jamming is radio noise

### Added

- **A jammer switched to radios drowns radios nearby** (the owner opened the radio's third phase on 27 November 2026). Its noise falls
  off with distance as a signal does and enters each radio through its antenna and cable, so a remote truck's video goes first, then
  speech, then its control, and Morse lasts longest; a radio close to its station still gets through, and a turret linked by cable is
  untouched. The colony's own radios hear it too. The plain reason says "jamming drowns the signal", the Engineer sheet adds a line,
  the coverage picture dims, and a truck driven by radio says its link is jammed. The first jammer is the Busbar's mast (D'thorga
  Framework 0.355.0).
- **A new setting, Jamming reaches radios**, on by default. Off, jammers blind radar only.

### Changed

- **Each mode hears nearby electrical noise by its own bandwidth**: Morse about 14 dB less of a generator's noise than speech, a
  remote truck's video 6 dB more (the owner's card of 27 November 2026). Links near machines change a little: Morse reaches further
  beside them, video less far.

### Compatibility and limits

- Walls and rock do not yet shield from jamming, and jamming does not yet reach calls between world tiles. Any mod can add a jammer
  through one registration (the modders' page). Safe with a running save; nothing new is saved.

## [0.44.1] - 2026-11-27 - Draft

The map's radio coverage no longer starts again

### Fixed

- **The map's radio coverage no longer starts again from nothing** when you select the station again (the owner's report of 27
  November 2026). Each station and antenna keeps its picture, the last three of them, and the last one shown goes on working in the
  background, more slowly, until it is done. A change at home (a wall built, a machine switched on) now updates the picture over the
  old one, which says "updating" and stays painted, where before a finished picture was thrown away.

### Compatibility and limits

- The background work takes at most half a millisecond a frame, a new figure in the radio's rules. Each picture kept holds one number
  for each cell of the map. Safe with a running save; nothing is saved.

## [0.44.0] - 2026-11-27 - Draft

Caravans on foot call home by hand-held

### Added

- **A caravan on foot reaches home by hand-held** (the owner's cards of 27 November 2026: make it real, worn or packed, through
  relays). A hand-held worn by anyone in the caravan, or packed in its goods, counts while someone there can use it. About 12 tiles
  from a station's mast on flat ground, further from a hill and through relays. The caravan's pane says whether it is in reach, an
  aircraft can drop supplies to it and fly a medevac to it, and it can put up a relay mast at a halt. A vehicle convoy with no vehicle
  radio uses a hand-held the same way.
- **The in-touch mood on the road**: colonists in any caravan of yours, on foot or in vehicles, now feel in touch with home while
  their caravan is in reach, as they do at home.
- **A hand-held picture** in the Radio coverage menu, for one place and for home through relays.

### Compatibility and limits

- Needs Vehicle Framework and D'thorga Framework 0.353.0, as the convoy's reach does. With the in-touch mood on, each caravan in reach
  keeps its places at the relays it calls through. Safe with a running save; nothing is saved.

## [0.43.0] - 2026-11-27 - Draft

The whole radio network on the world map

### Added

- **Radio coverage of the whole network** (the owner's card of 27 November 2026: one picture of the whole network through every
  relay). The Radio coverage button's menu gains Home, through relays, for a vehicle radio, the same with its mast up, and Morse:
  every tile is coloured by what a call from there would have to spare on its way home, straight to a station or passed on by
  relay masts, relay posts and halted repeater vehicles, the weakest hop deciding. It does not depend on what is selected.

### Compatibility and limits

- The picture shows signal, never whether a relay has a channel free: a tile shown in reach can still be refused by a full relay.
  Morse is straight home only, as relays pass on speech. At most 24 stations and relays are worked out, colonies first. Safe with a
  running save; nothing is saved.

## [0.42.0] - 2026-11-27 - Draft

Radio coverage on the world map

### Added

- **Radio coverage painted on the world map** (the owner's cards of 27 November 2026: painted tiles for one site, with buttons to
  switch the far-end radio). Select a colony with a powered station, a relay mast, a relay post or a convoy with a radio, press
  Radio coverage and pick the radio at the far end: every tile is coloured by how well that radio would reach the place from there,
  brighter for stronger, dark red where it is too weak, unpainted past the horizon. Hills light up from further off and high ground
  casts a shadow. Off until picked, in every game.
- **A colony's own reach ring**: selecting a colony of yours with a station now draws the ring a relay mast and a relay post have,
  to a vehicle's whip on level ground. The rings no longer need Vehicle Framework.

### Compatibility and limits

- The far-end radios offered are a vehicle radio, the same with its mast up, a relay mast, a relay post and a vehicle by Morse; a
  hand-held is left out, as no call between tiles uses one. The picture shows signal, never whether a relay has a free channel. The
  walk over the ground is taken from each tile toward the place, as a call from there is, so a call made the other way may differ on
  an edge tile. The button borrows the signal picture until its own icon is drawn. Needs D'thorga Framework 0.352.0. Safe with a
  running save; nothing is saved.

## [0.41.0] - 2026-11-27 - Draft

High ground between tiles blocks the signal

### Changed

- **High ground between two tiles now costs the signal between them** (the owner's card of 27 November 2026: add terrain blocking).
  The hills and mountains of the tiles on the way stand in the line between the two aerials; where they reach it, the call loses
  signal, a little when they graze it and a lot in their shadow, and more on UHF than on VHF. A higher aerial at either end, a relay
  on the high ground or a way round it gets through. A convoy's line names the ground in the way.

### Balance

- Every contact between tiles is affected: a convoy's reach home, each relay hop and Morse. **A link that closed over hills before
  may no longer close.** Flat ground and links past the horizon are as before.

### Compatibility and limits

- One ridge decides, the highest over the line; several ridges in a row cost no more than the worst of them (a simplification). The
  ground's heights are the ones that lift an aerial, with impassable mountains at 500 m (an agent default). Safe with a running save.

## [0.40.0] - 2026-11-27 - Draft

The Morse key: in touch where voice cannot reach

### Added

- **A Morse key for the base station and for vehicles** (the owner's card of 27 November 2026: in touch, and advice at a quarter). With a
  key on the station's desk (an upgrade) and on a convoy vehicle with the remote control kit's radio (a fitting), a convoy out of voice
  reach keeps in touch with home by Morse: about 23 dB better than FM voice (a 500 Hz filter, copied by ear a few decibels above the
  noise; approximate), three to four times as far between tiles. Direct only: relays are voice repeaters. Its colonists keep the
  in-touch mood, and advice by radio closes a quarter of the gap; no radio lessons or chats go over it.

### Compatibility and limits

- The Morse mode's figures, the keys' costs and research are agent defaults; the vehicle fitting borrows the repeater kit's picture until
  its own icon is drawn. Safe with a running save.

## [0.39.0] - 2026-11-27 - Draft

A picture for the doctor: the slow-scan camera kit

### Added

- **A slow-scan camera kit**, made at the machining table after local radio (a sixth, on a clean link). At hand as the numbered
  medical chest is, carried, in the convoy or nearby, it lets the adviser see the wound or the engine: on a **clean** link advice
  closes a sixth more of the skill gap, on top of the chest, for tending, surgery and vehicle repairs. A fainter link carries no
  usable picture. Its picture is a paid one (about US$0.11 for two tries).

### Compatibility and limits

- Cost, work, skill and research are agent defaults. Safe with a running save.

## [0.38.0] - 2026-11-27 - Draft

The station logbook, QSL cards and awards

### Added

- **A Log tab on the radio station and terminal** (the owner's cards of 27 November 2026): the colony's radio friends and how close
  they are, the settlements in reach now, and the log, newest first, of advice calls, other factions' help, friends made and lost,
  radio lessons, neighbours' calls and medevacs. It keeps the last 200 lines.
- **QSL cards**: the first contact with each settlement (a faction's helper, a radio friend's chat, a neighbour's call) earns its card,
  drawn on the tab in the faction's colours with its icon, the place, the operator, the date, the signal report and the distance (the
  owner's "made procedurally": no art).
- **Awards**: three factions worked, every faction on the air, a contact 50 km away or more, and ten settlements. Each is a certificate
  on the tab and gives colonists who work the radio (wearing a hand-held, or with a radio friend) a lasting +2, up to +6.

### Compatibility and limits

- The 200 lines, the awards' thresholds, the cap and the signal report's reckoning are agent defaults. Safe with a running save: the
  log, the cards and the awards are saved, and an older save loads with none.

## [0.37.1] - 2026-11-27 - Draft

The remote control kit, repeater kit and dual-band radio draw half the amps on 24 volts

### Fixed

- **The remote control kit, repeater kit and dual-band radio draw half the amps on a 24-volt vehicle**, the same watts, as their figures
  always meant; before, they drew their 12-volt amps at any voltage. Found by the fittings audit (D'thorga Framework's
  docs/development/fittings-audit.md).

## [0.37.0] - 2026-11-27 - Draft

Radio reach on the world map, and relay masts that wear and can be raided

### Added

- **Radio reach on the world map**: select a convoy, a relay mast or a relay post to see how far it reaches as a ring, and a convoy's
  chain home hop by hop, the weakest hop in amber. Drawn only while selected; it never searches or takes a channel.
- **A new setting, Relay masts wear and can be raided** (the owner's cards: raids and wear, off by default): a mast wears out over about a
  year until a convoy services it with a component, and raiders from a hostile settlement nearby may knock it down, with a letter.

## [0.36.0] - 2026-11-27 - Draft

Neighbours ask for your doctor or mechanic by radio

### Added

- **Now and then a neighbour asks for help by radio** (the owner's card of 27 November 2026: goodwill, now and then). About once a
  fortnight, a faction that is not hostile and has radio, with a settlement your stations reach, asks by letter for your best doctor
  or mechanic (Medicine or Construction 6 or more, free and in radio touch) for an hour. Yes sends them to the radio: they gain a
  little of the skill and Social, and the faction's goodwill rises by 5 once the hour is done. No costs nothing; an unanswered letter
  goes after 6 hours. A dev action asks at once, for testing.
- **A setting, Neighbours ask for help by radio**, on by default.

### Compatibility and limits

- How often, the least skill, the hour, the 6 hours and the experience are gameplay choices, as is the 5 goodwill. Safe with a
  running save: a call accepted and not yet done is saved.

## [0.35.0] - 2026-11-27 - Draft

School of the Air: children learn by radio

### Added

- **Radio school, a new way for children to learn** (needs Biotech; the owner's card of 27 November 2026: our radios count, plus radio
  lessons). After the microelectronics research a child learns at a radio station's desk or anywhere with a hand-held in touch. With
  nobody to teach, it fills their learning as the game's radio talking at a comms console does. With an adult assigned to childcare in
  radio touch, on the map with a hand-held or at a desk, or **away in a convoy whose radio reaches home**, it is a lesson: one of the
  teacher's best skills, at three quarters of the game's lesson rate, Social for the teacher, and the game's lesson thoughts for both.
  A parent is asked first.

### Compatibility and limits

- The radio share of the lesson rate and how often a child picks radio school are agent defaults. Safe with a running save; after a
  load a lesson in progress carries on as radio talking until the child's next.

## [0.34.1] - 2026-11-27 - Draft

The vehicles' and base stations' own gentle squelch

### Fixed

- **A vehicle's radio and a base station had no squelch of their own, where a hand-held had one since 0.30.0**: a vehicle now
  gives a gentle squelch from its small speaker as it comes into touch with a station, and a base station once from its desk
  speaker as it comes into use (the station's an octave lower). The radio terminal has none: a computer, not a desk set.

## [0.34.0] - 2026-11-27 - Draft

In touch with home through a vehicle's dual-band radio

### Added

- **Colonists on a camp or site map get the in touch with home mood through a vehicle's dual-band radio**, as at home, and the vehicle's
  pane says whom it passes calls home for. Kept fresh a few times a game hour, only where such a vehicle stands.

## [0.30.0] - 2026-11-27 - Draft

The radio's new sounds: a squelch as a hand-held comes into touch, a channel knob, a repeater's tail and coax screwed home

### Added

- **A hand-held gives a gentle squelch as its colonist comes into touch with a station**. Each radio then waits about two in-game
  hours before squelching again, so walking along the edge of range does not chatter. The vehicles' and stations' own squelches
  come later.
- **A station's channel knob clicks as it moves one of its radios to another channel.**
- **A repeater station gives a courtesy tone and squelch tail** as a call starts passing through it, heard near it on its map.
- **A coax connector is screwed home as each run of coax is finished, and as a radio kit is fitted to a vehicle.**
- All are quiet and scaled by the one sound volume setting; loading a save plays none.

## [0.29.0] - 2026-11-27 - Draft

A radio friend

### Added

- **A colonist can pass recreation chatting by radio with a friend at another faction's settlement** (the owner's card of 27 November
  2026: mood, and a little goodwill). It needs a hand-held in touch with a station, which works in bed too, or a powered station's
  desk, and a faction that is not hostile and has radio, with a settlement the colony's stations reach. The friend is a named person of
  that faction, the same each time. After each chat the colonist's mood lifts by +2, +4 as a friend (about 10 hours of chats) or +6 as
  a close friend (about 30). A chat of an hour or more raises the faction's goodwill by 1, at most 3 times a quadrum. If the friend dies
  or their faction turns hostile, the colonist mourns them (-6 for 6 days).

### Compatibility and limits

- Every figure is a gameplay choice. Safe with a running save: the game now saves each colonist's radio friendship, and loads an
  older save with none.

## [0.28.0] - 2026-11-27 - Draft

The Drive from the station button's own picture

### Fixed

- **The remote control's Drive from the station button showed the signal bars**: it has its own picture now, made locally.

## [0.27.0] - 2026-11-27 - Draft

Other factions' mechanics talk your mechanics through vehicle repairs

### Added

- **Another faction's mechanic can talk your mechanic through a vehicle repair by radio** (the owner's answer of 27 November 2026,
  "Medicine and vehicle repairs"), on the same terms as its doctor: when none of your colonists can help, allies free once a day, a
  neutral faction for 3 goodwill. At home it lets a mechanic take a repair above their skill; from a convoy, the repair button names
  the faction's mechanic. A faction's doctor and mechanic share one call a day.

### Changed

- **The setting is now called Other factions' doctors and mechanics give advice by radio**; what it switches is the same, and it is
  still on by default.
- The other three choices stay as built: the doctors' Medicine (10, 14, 16, now the mechanics' Construction too), 3 goodwill a
  call, and no experience for a convoy's tends.

## [0.26.0] - 2026-11-27 - Draft

The Elmer, and other factions' doctors by radio

### Added

- **A colonist talked through a job by radio learns that skill half again as fast** while the call lasts (the owner's card of 27
  November 2026), and the adviser gains a little Social for the time on the radio. A convoy's tends give no experience in the game,
  so on the road nothing changes.
- **Other factions' doctors give advice by radio** when none of your colonists can help: a doctor at an industrial or more advanced
  faction's settlement in radio reach of your station, a convoy or a cross-band vehicle, through relays as any call. Allies help free,
  a new call at most once a day; a neutral faction asks 3 goodwill a call and never takes its goodwill below 0; hostile factions never
  help (the owner's cards of 27 November 2026). Each faction's doctor is the same person each time. Tending and operations only.
- **A setting, Other factions' doctors give advice by radio**, on by default.

### Compatibility and limits

- The doctors' Medicine (10, 14 or 16 by how advanced the faction is), the goodwill cost and floor, the hour a call stays open,
  the settlement's radio and the 100-tile search are gameplay choices. Safe with a running save: the game now saves each faction's
  doctor and when its last call was, and loads an older save with none.

## [0.25.0] - 2026-11-27 - Draft

The cross-band last hop: a hand-held talks home through a vehicle

### Added

- **The dual-band radio**, a fitting for any land vehicle (12 steel, 2 components, after local radio, about 2 A): a colonist's
  hand-held, VHF or UHF, on a camp, site or ambush map talks home through it, through any relay, as a real cross-band set does.
  Advice by radio uses it, so a medic away from home can be talked through tending. Its figures are gameplay choices; it borrows
  the repeater kit's icon until its own is drawn.

### Compatibility and limits

- Only advice by radio uses it yet; the in-touch mood still needs a station.

## [0.24.2] - 2026-11-27 - Draft

The numbered medical chest, the repeater kit and the relay mast get their own pictures

### Fixed

- **The numbered medical chest had no picture** since 0.23.0. It now has its own: an olive steel chest, open, with numbered
  compartments and a body chart in the lid.
- **The repeater kit and the relay mast had borrowed the mast antenna's picture.** The repeater kit's icon, in the fittings window
  and its power load, is now a radio box with its duplexer; the relay mast and the radio relay post show a small guyed solar mast on
  the world map, as does the convoy's Put up a relay mast button.
- All three were drawn by a paid image service (the owner's picks of 27 Nov 2026, about US$0.32 for six tries).

## [0.24.1] - 2026-11-27 - Draft

The base station's repeater carries advice by radio

### Fixed

- **The base station's repeater upgrade did nothing in 0.24.0**: nothing aimed a call at one colony, so another colony's repeater was
  never used. Now advice by radio from a convoy asks the colony it reaches first, and when nobody there can help, each other colony in
  turn, through any relay, a repeater station among them (the owner's card: make it work). A convoy holds its places at relays for its
  call home and for such a call apart, so neither undoes the other; with one colony nothing extra runs.

## [0.24.0] - 2026-11-27 - Draft

Channels at relays, colony stations as relays, and the radio relay post

### Added

- **A relay has only so many channels**: a repeater two, enough for five convoys talking by turns or two vehicles driven by radio; orders
  to a vehicle push talk aside, as at a station. A full relay is passed over, the convoy's radio line names it, and a relay's pane says
  how busy it is. A call keeps its place while its convoy is still asked about.
- **The base station's repeater upgrade** (the owner's card: a station upgrade; 25 steel, 3 components, after remote-controlled vehicles):
  a colony's station passes a call on toward another colony, such as advice by radio from a doctor there.
- **The radio relay post** (the owner's card: our own relay post), an outpost from Create outpost: 120 steel and 8 components and one
  colonist to keep it, a 20 m mast with four channels, best on a hill. It produces nothing. Its world icon borrows the mast antenna's
  picture.
- Every figure is a gameplay choice.

### Compatibility and limits

- The relay post needs an outposts content mod (such as Vanilla Outposts Expanded) for its Create outpost button; Vanilla Expanded
  Framework, already required, holds the outposts code.
- Safe to add. Nothing new is saved but the post itself; removing the mod mid-game leaves a relay post as a broken outpost to abandon.

## [0.23.0] - 2026-11-26 - Draft

Advice by radio: a skilled colonist talks another through the work

### Added

- **A more skilled colonist in radio touch talks another through tending, surgery, a vehicle repair or the trade talks** (the
  owner's cards of 26 November 2026). The carer works as if half the skill gap were closed, a quarter on a marginal link, and a
  little slower, every step spoken. The adviser stops what they are doing and takes the call where they stand on a hand-held, in bed
  if they are resting there, or at a station's desk. They need the work switched on (Doctor for medicine, Construction for repairs).
  A message says who talks whom through what; another says when a call drops, and the carer carries on alone.
- **On the road too**: a convoy's tends and repairs are talked through from home while its radio reaches home, the adviser staying
  on the radio for a while afterwards.
- **Trade talks**: a negotiator on a hand-held, or in a convoy in reach, trades with a better negotiator on the radio, who spends an
  hour on it once the talks close.
- **A numbered medical chest**, made at the drug lab after local radio and medicine production: carried, in the convoy or nearby,
  it lets medical advice close a sixth more of the gap. Never used up.
- **A setting, Radio advice during surgery**, on by default: surgery talked through is a moderate risk, as a dropped call leaves the
  surgeon at their own skill.
- **The carer thinks better of the adviser** for a while after.

### Compatibility and limits

- A call takes no channel of its own: the two radios already hold theirs. The figures (the slower work, the chest's sixth, the
  booked times) are gameplay choices. Safe with a running save: nothing new is saved.

## [0.22.0] - 2026-11-26 - Draft

Relays on the world map

### Added

- **Calls home pass through relays**: a convoy of yours standing still, or a vehicle left at a depot, with a radio and the new **repeater
  kit** fitted (the owner's card: a relay between tiles needs a repeater), and a relay mast. Each hop is decided by the same link budget,
  and a chain is as good as its worst hop; at most two relays (three hops). The convoy's line names the relays it reaches home through.
- **The repeater kit**, a fitting for any land vehicle (15 steel, 2 components, after remote-controlled vehicles; 1 A), in a new
  repeater bay every land vehicle gains. Its figures are gameplay choices.
- **Hilltops reach further** (the owner's card: by hilliness): a tile lifts an aerial by 30 m on small hills, 100 m on large hills and
  300 m in mountains, for the horizon and the path loss.
- **Plane-earth fading between tiles** (the owner's card): the path loss is the greater of free space and plane earth, still cut at the
  horizon, so a weak radio fades a little before the horizon. Vehicle radios barely change; hand-helds fade sooner.
- **A relay mast**: a stopped convoy with a radio puts one up on its tile from 60 steel and 4 components (Put up a relay mast); a 10 m
  solar mast that stands until taken down from the world map. It borrows the mast antenna's picture for now.

### Compatibility and limits

- Relayed calls take no channels at a relay yet (a repeater would hold two), and a mast needs no power and never wears: limits of
  this first slice. Home stations and outposts as relays are not built.

## [0.21.0] - 2026-11-26 - Draft

A first step beyond the map: a convoy's reach home

### Added

- **A convoy's radio reaches home on the world map** (with D'thorga Framework's vehicles): its best fitted vehicle radio against your
  home's powered stations, through the same link budget as every contact, out to the radio horizon of the two aerials. A Datum's mast
  lifts the convoy's end.
- **For radio, a world tile counts as 1 km**, a gameplay choice (the owner: "I'd even treat it as 1 tile = 1 km for the sake of
  radios"); the world is about 30 km a tile for everything else, where VHF would never leave home's tile. So a convoy reaches home from
  about 20 tiles, 26 with a 10 m mast.

### Compatibility and limits

- Between tiles there are no walls, hills or local noise yet, and nothing past the horizon: simplifications. HF is still to come.

## [0.20.2] - 2026-11-26 - Draft

Stations turn as they are placed

### Fixed

- **The radio base station and the radio terminal can be turned while placing them** (the owner's report of 26 November 2026), as
  most furniture can; the transmit lamp and meter needle turn with the desk. Stations already built stay as they are.

## [0.20.1] - 2026-11-26 - Draft

A lost link's reason

### Changed

- **A vehicle driven from a station that loses its link says why in its letter** (with D'thorga Framework 0.314.0): nobody is working
  the console any more, the operator has their hands full with other vehicles, every channel that can hear it is in use, or no working
  station can hear it.

## [0.20.0] - 2026-11-26 - Draft

The remote gun turret by its own radio

### Added

- **A remote gun turret no coax reaches links by its own radio** (the owner's card of 26 November 2026, "Either"). A whip on its mount
  joins the radio net as a driven vehicle's radio does: while enemies are about it asks the station in reach for a control channel and
  its picture, and fires once the station serves both and an operator has a hand free for it; the rest of the time it stands by,
  holding no channel. Walls, range and noise decide its link as for any radio. A turret on a station's coax uses the coax, and its
  radio stays quiet. Its whip's figures are authored.

### Compatibility and limits

- Its cost to the net (one more link per station for each turret not on coax, worked out with the net's pass) is still to be
  measured in play.

## [0.19.0] - 2026-11-26 - Draft

The remote gun turret under Combat Extended

### Added

- **The remote gun turret takes Combat Extended's ammunition when Combat Extended is installed** (the owner's question of 26 November
  2026: everything appropriate supported by it). It becomes Combat Extended's own turret, keeping the radio's rule that it fires only
  while a station watches it (or on its own with the setting), and fires .50 BMG from a 200-round magazine that colonists reload, in
  place of the steel belt. Its aim, spread and range are authored.

## [0.18.0] - 2026-11-26 - Draft

The remote gun turret

### Added

- **A remote gun turret for the colony's defences**, after the new research remote turrets (the owner's word of 25 November 2026,
  "use both", and the cards of 26 November 2026): the trucks' remote weapon station's second try, a .50 on a powered, camera-sighted
  mount, on an armoured pedestal (the owner's pick). Connect it to a radio station with coax: it fires only while a colonist at that
  station's console watches it, and then can be aimed by hand, or by itself when D'thorga Framework's "Remote guns fire on their own"
  is on. It takes one of the operator's two hands, after the station's vehicles. While enemies are about, a station with turrets calls
  a colonist on remote operation to its console. Fed a 200-round belt from steel by haulers; holds fire without power.

### Compatibility and limits

- Linked by coax only for now; its own radio, for a turret no coax reaches, is the next step.
- Without Vehicle Framework there is no "fire on their own" switch, so it fires only while a station watches it.
- Under Combat Extended it fires the game's own .50 round from its steel belt; Combat Extended ammunition came in 0.19.0.

## [0.17.0] - 2026-11-26 - Draft

Channels, seen in play

### Added

- **Seen-in-play notes for the channels** (the owner's word, 26 November 2026, to give the test list's remaining rows evidence): a
  radio in reach with no channel left for it is net busy, and a second station takes a radio its best station had no channel for.
  Written only with D'thorga Framework's seen-in-play setting on; nothing in play changes.

## [0.16.1] - 2026-11-25 - Draft

Fixes from the fault-read of 25 November 2026

### Fixed

- **A vehicle whose remote control kit fails holds, and the player is told** (with D'thorga Framework 0.284.0). With the kit's power
  shed or its part shot away, a vehicle a station drove stopped without a word and took up its link again silently. Now it holds with
  a letter saying its kit failed, keeps its buttons, and is told when it works again.
- **The coverage overlay paints a hand-held's reach** (F1): it counted every vehicle's radio as a hand-held, about 13 dB too good, and
  worked one picture for each vehicle design.
- **Smaller fixes**: an unpowered desk paints no coverage, and cells revealed from fog are painted (F4); the desk's and amplifier's
  lamps are worked out once a tick, not each frame (F5); the coax glow lifts at an amplifier to its own output, never chained (F6); the
  link budget's levels are translatable, and the waterfall opens on its station's floor, naming every band (F7).

## [0.16.0] - 2026-11-25 - Draft

The radio's own sounds

### Added

- **Radios make sounds now**, all kept low: a station's set gives a quiet squelch and static while it is in touch with someone; a
  linear amplifier's relay clacks in as it starts sending and out as it stops, and its fan runs while it sends; the radio
  terminal's computer hums whenever it has power; and pressing a hand-held's Radio button keys the set up, with its squelch tail.
  Made with generative AI and picked from two tries each. D'thorga Framework's sound volume setting scales them all.

### Compatibility and limits

- Safe with a running save; nothing is saved. No new settings.
- Each sound starts or stops only when a radio's state changes, worked out every 250 ticks as before, so a station or amplifier
  can take up to about four seconds to fall quiet after its last contact goes.

## [0.15.1] - 2026-11-25 - Draft

A coax icon that looks like coax

### Changed

- **The coax feedline's icon is redrawn**: a short bend of black cable with a screw-on connector at one end and its layers
  stripped back at the other, in place of the coil that read as a tyre. Made with generative AI.

### Compatibility and limits

- Safe with a running save; only a picture changes. No new settings.

## [0.15.0] - 2026-11-25 - Draft

The remote control kit for any vehicle, and the vehicle's picture

### Added

- **The remote control kit is a fitting for any vehicle** with a D'thorga loadout (the owner's card of 25 November 2026): fit it at
  the vehicle workshop, in the control radio bay, after the research remote vehicle control. It costs what the service trucks' upgrade
  does, draws a little on the battery, and stops with it flat. With it, the L-ATV, the MaxxPro, the HUMVEE and the rest can be driven
  from a station.
- **A vehicle driven from a station and drafted asks for its picture too**: two more channels of the vehicle picture kind at the
  same station. The picture needs a stronger signal than orders do, so it fails first as the vehicle goes further or behind cover.
  Its guns that no seat works fire only while the picture holds.

### Compatibility and limits

- Safe with a running save: nothing new is saved. The fitting loads only with Vehicle Framework.

## [0.14.0] - 2026-11-25 - Draft

Vehicles driven from afar keep to radio cover

### Added

- **A vehicle driven from a station knows where its stations reach** (the owner's go-ahead of 25 November 2026, the autonomous vehicles record's step 8, with D'thorga Framework 0.279.0). While one is asked to be driven, the map is worked out a little each tick, one sample per 4 by 4 block, through the very sums every contact uses, from the vehicle's own radio to every powered station's antennas. The vehicle's routes then go round ground where it would lose its link. Whether a station has an operator is left out, so routes do not change each time the operator eats. A dev action, "Time radio cover for selected vehicle", times a whole pass.

### Compatibility and limits

- **The first drive after asking may not use it**: the map takes some seconds to work out, and is worked out again after a station, an antenna, a wall, a roof or a noise source changes.

### Save compatibility

- Safe on an existing save: nothing new is saved, and no map component is added.

## [0.13.0] - 2026-11-25 - Draft

Signal bars on the Radio button

### Changed

- **The Radio button shows its signal as bars**: four bars rising left to right, lit orange for a marginal contact, yellow-green
  for a workable one and green for a clean one, and four grey bars under a red slash with no contact, no station or no power. The
  button's label now says the level in words ("Radio: workable") in place of the text bars. The same button on a vehicle's
  built-in radio shows them too. The bars are drawn by script.

### Compatibility and limits

- Safe with a running save; nothing is saved. No new settings.
- The station's button keeps its antenna icon, and the Net tab and tooltips keep their text bars.

## [0.12.0] - 2026-11-24 - Draft

A colonist at the console: remote operation, and the research for the vehicle kit

### Added

- **A new work type, Remote operation**: a colonist assigned to it works a radio station while it serves a vehicle asked to be
  driven from it, standing at the console until food, sleep or something more urgent calls them away. **Turn it on for someone in
  the Work tab.** A station drives a vehicle only while a colonist works it; one colonist drives two vehicles at once, and a third
  waits for another station's operator. The station says who works it and how many vehicles it serves, and the Net tab and the
  vehicle's radio button say when a vehicle waits for an operator.
- **A new research, remote vehicle control**, after software radio: D'thorga Vehicles' remote control kit for its service trucks
  needs it.

### Compatibility and limits

- Safe with a running save: the operator's job saves whether they have reached the console. No new settings.
- When the operator leaves, the vehicle's letter says its link was lost, not why.

## [0.11.0] - 2026-11-24 - Draft

Driven from a station: a vehicle's radio takes its channel while it is driven

### Added

- **A station can drive a vehicle that carries the control kit**, with D'thorga Framework's remote control (its 0.278.0): while
  the player has asked for the vehicle to be driven from a station, its radio asks a control channel instead of standing by, and
  the vehicle is in touch for as long as a station serves it. The dev action that fits the radio until the game is loaded again
  now fits the remote control with it.

### Compatibility and limits

- Safe with a running save: nothing new is saved by the radio. No new settings of the radio's own; the remote control's setting is
  D'thorga Framework's.

## [0.10.0] - 2026-11-24 - Draft

Radios fitted to vehicles: a vehicle's radio joins the net and shows its link

### Added

- **A vehicle can carry a radio of its own**, the second step of the remote control of vehicles. With Vehicle Framework active, a
  vehicle that names a radio fitting is built with that radio, and once its upgrade is done it joins the net: its own signal
  button shows its bars, the station's Net tab lists it, and selecting it draws the line to the antenna. Until vehicles can be
  driven from a station it stands by and takes no channel. No vehicle carries one yet; a dev action fits one to a selected vehicle
  until the game is loaded again.

### Changed

- **The station counts radios, not hand-helds**: "In touch: 2 of 3 radios", as a vehicle's radio counts too.

### Compatibility and limits

- Safe with a running save: nothing new is saved. No new settings. The Vehicle Framework part loads only with that mod.

## [0.9.0] - 2026-11-24 - Draft

Vehicle kinds: orders to vehicles can take a channel from talk

### Added

- **Two new kinds of channel use for vehicles driven from a station**, the first step of the remote control of vehicles: vehicle
  control (one channel shared by two vehicles) and vehicle picture (two channels for one vehicle). No radio uses them yet, so a
  station still lists only local voice; the vehicle kit comes in a later version.
- **A kind can take channels from others when every station is full**, as an emergency call does on a trunked radio system.
  Vehicle control does: it puts the weakest talking colonists off, no more than it needs, and they try the other stations in
  reach. Other kinds never do.

### Compatibility and limits

- Safe with a running save: nothing new is saved. No new settings.

## [0.8.0] - 2026-11-24 - Draft

Channels by kind: the station counts each use of its channels apart

### Added

- **The channel ledger counts by kind**, as D'thorga Mechanised Specialist Expansion's BVR channels do (the owner's go of 24 November
  2026). Under its channels line a station lists each kind in use: "Local voice: 1 in use by 3 radios; room for 2 more". Each kind
  fills channels of its own, with its own mode setting how many one use takes and how many radios share them. Local voice is the
  only kind for now; other mods, and our coming remote control of vehicles, add kinds in XML.

### Changed

- **The channels line says how many are free** instead of how many radios are served of how many could be; each kind's line now
  carries those counts.

### Compatibility and limits

- Safe with a running save: nothing new is saved. No new settings.

## [0.7.0] - 2026-11-24 - Draft

Channels: a station serves as many radios as its channels hold

### Added

- **Stations have channels, 25 kHz each, as on a trunked radio system** (the owner's go of 24 November 2026): the desk has one, the
  terminal four. Radios share a channel by taking turns, five to a channel for voice. A colonist in touch whose stations are all full
  reads "Radio: net busy" and gets no "in touch" mood; once served, a radio keeps its station. The station's text, button and Net tab
  count the channels.
- **The desk takes a second transceiver**, an upgrade for a second channel.

### Changed

- **The waterfall puts each radio on the channel it really holds**, with the channels named under it, and the lamp and needle light
  for each served radio's turn.

### Compatibility and limits

- Safe with a running save: nothing new is saved. No new settings.

## [0.6.0] - 2026-11-24 - Draft

The radio comes alive: a step chart, lamps and needles, a mast light, the coax glowing, and a waterfall

### Added

- **The link-budget window draws the budget as steps** (the owner's go of 24 November 2026): the power sent, each gain a step up and
  each loss a step down, to what arrives, with the noise and what the mode needs as lines. Operator shows the direction that
  decides; Engineer both.
- **The desk and the amplifiers show when they send**: a red lamp lights and the meter's needle rises while the station is in use,
  for the fifth of the time voice is keyed; an amplifier's needle shows its output against its rating.
- **The mast has a red warning light that flashes at night.**
- **The coax glows with the signal it carries** while its station or an antenna is selected: bright at the station, dimmer along
  the run as the cable loses it, bright again past a powered amplifier.
- **The radio terminal has a Waterfall tab**, as a software radio shows its band: each colonist's radio a streak as bright as it
  arrives, sending about a fifth of the time, over the noise the station hears, with the line voice needs. Each radio has its own
  spot on the band only to tell them apart; the radios have no channels yet.
- **A new setting, Show the waterfall on the radio desk** (off by default), gives the desk the Waterfall tab too.

## [0.5.0] - 2026-11-24 - Draft

The radio terminal, linear amplifiers and a full-size ground-plane

### Added

- **The radio terminal**, a second station (the owner's go-ahead of 24 November 2026): a computer driving a software-defined radio, 10 W
  of its own with a very quiet receiver and a weak stub antenna. Its computer is itself a source of radio noise, so its antennas
  want to be a few metres away. Research software radio.
- **Two linear amplifiers for the coax**: one up to 100 W, a heavy one up to 400 W. Each counts only for antennas whose cable passes
  through it, draws power and warms its room while its station is sending, and costs a little on receive.
- **A full-size ground-plane**, about 2 dB better than the compact one for a little more steel; the taller pole fits both.
- **A new setting, Radio terminals make radio noise** (on by default), to treat the terminal as quiet.

### Changed

- **The whip is now called the compact ground-plane**, beside the new full-size one. Its figures are unchanged.

### Compatibility and limits

- Safe with a running save: nothing new is saved beyond the setting. Where the research screen puts the three new projects is not
  yet seen in game (row 464).

## [0.4.0] - 2026-11-24 - Draft

Upgrades for the radio desk and the antennas (experimental)

### Added

- **The radio desk, the whip and the mast take upgrades** (the owner's word of 24 November 2026, experimental): a receive
  preamplifier for the desk, a taller pole for the whip, a mast extension and a longer collinear for the mast. A builder fits each one
  from the building's Upgrades button.

### Changed

- **New pictures for the radio desk, the whip and the mast**: a desk transceiver with its microphone, power supply, meter and
  logbook; a ground-plane whip with four radials; a guyed lattice mast with a white collinear on top. The antennas are drawn as
  the game draws trees, from above and a little in front, so they are drawn larger than their one cell, their guy wires and
  radials reaching past it.

### Dependencies

- **Now needs D'thorga Framework**, for its building upgrades. Load it after D'thorga Framework.

### Compatibility and limits

- Safe with a running save: existing stations and antennas gain the Upgrades button. No new settings.

## [0.3.0] - 2026-11-24 - Draft

A line from each colonist's radio to its antenna, and a side view of the path

### Added

- **Selecting a colonist who wears a hand-held draws a line to the antenna their radio uses** (the owner's go-ahead of 24 November
  2026): coloured by the signal, thick where walls count, with a mark on each wall, door and patch of rock it meets. Operator adds
  the signal to spare, Engineer what each crossing cost.
- **The link-budget window shows the path from the side**: the antenna and the colonist at their heights, wall height, the walls
  and rock between and the line over them.

### Compatibility and limits

- Safe with a running save: nothing new is saved. No new settings.

## [0.2.0] - 2026-11-24 - Draft

Radio coverage painted on the map, and noise that fades out

### Added

- **Selecting the base station or an antenna paints its radio coverage on the map** (the owner's choice of 23 November 2026):
  brighter where a hand-held would have more signal to spare, dark red where it has no contact. It uses the same rules as a real
  contact, costs nothing until something is selected, and works only a little each frame.

### Changed

- **Electrical noise now fades smoothly to nothing at the edge of its reach** instead of stopping dead (the owner's choice of 23
  November 2026). Links near the edge of a generator's reach get slightly better.
- **The README no longer says the radio framework is on the back burner**: the radio framework is open again, with performance as
  its first concern. No change in play.

### Compatibility and limits

- Safe with a running save: nothing new is saved. No new settings.

## [0.1.9] - 2026-11-21 - Draft

Radio's own Architect tab, and art records cleaned

### Changed

- **The radio base station, antennas and coax feedline are in their own Radio tab, inside the Architect's D'thorga tab** (the owner's choice of 21 November 2026, though radio is on the back burner: a tab only, nothing else changed). Without D'thorga Framework the Radio tab sits on the bar by itself. They were in the game's Misc tab.

### Compatibility and limits

- A layout change only. Safe with a running save.

### Fixed

- **Art records no longer hold a path from the developer's PC.** The export records beside some textures named the full folder they were made in; they now name the file within the project. Nothing a player sees changes.

### Changed

- The README says the radio framework is on the back burner since 9 November 2026, and its dated checks note that RimWorld 1.6 was retired. No change in play.
- The README no longer repeats the player guide: the play test and how to read the signal are in the guide's Radio chapter. No change in play.
- The coax feedline atlas and its blueprint atlas have asset records: drawn in code on 19 October 2026, and meant to stay drawn by script. No change in play.

## [0.1.8] - 2026-11-13 - Draft

A clean background on the base station

### Fixed

- White left between the base station's parts is gone, and the signal button's edge is slightly cleaner. A fix to existing pictures only; the radio framework stays on hold.

### Save compatibility

- Safe to add to a running game: only pictures change.

### Compatibility and limits

- Each picture was checked by eye on dark ground before and after.

## [0.1.7] - 2026-11-12 - Draft

The base station has its own picture, chosen by the owner on 12 November 2026.

### Changed

- **A new picture for the base station**: a radio set with a screen and a hand microphone on a coiled lead, in place of the flat placeholder. Nothing changes in play. The whip antenna keeps its stand-in until work on the radio resumes (owner, 12 November 2026).
- The mod's description and README now carry the spelling dthorga beside D'thorga, so a search without the apostrophe finds it. The description says it is community-created by House D'thorga.

## [0.1.6] - 2026-11-09 - Draft

### Balance

- UHF's easier time now applies only to walls and built roofs, which it gets through by way of openings. Rock and natural roofs cost UHF the same as VHF, which also makes the siting preview's figure for them right on either band (owner's decision).

## [0.1.5] - 2026-11-09 - Draft

### Fixed

- A base station with no power no longer makes contacts: hand-helds said in touch, and colonists kept the mood, with the station off. A hand-held now says the station has no power.
- The false No storage connected alert on every feedline is gone, and coax no longer reads as storing zero decibels.
- A generator out of fuel no longer raises the radio noise floor.
- A new coax route, or a change to the scale of a cell, now takes effect at once instead of at the next reload.
- A port with no cable says so. Clicking a station's gizmo opens its Net tab instead of deselecting it. A slave's radio no longer claims there is no station. The rock obstruction patch now takes effect. The antenna line names the strongest antenna, and a mast on the coax before anyone carries a radio.
- Loading a game no longer keeps the previous game's map or pipe networks in memory.

### Changed

- Dates in this mod's records that were written a day ahead now read 8 November 2026. Text only; nothing in game changes.

## [0.1.4] - 2026-11-09 - Draft

### Fixed

- Loading a game within one run of the game no longer keeps the previous game's pipe networks, and through them its maps, in
  memory.

## [0.1.3] - 2026-11-08 - Draft

No change in play on 1.7.

### Compatibility and limits

- RimWorld 1.7 only: the 1.6 build, its load folder and 1.6 in the About file are gone (owner, 8 November 2026: 1.6 is a dying version). Players on 1.6 keep the last version that had it.
- The About file now lists 1.7, so the mod list no longer calls it outdated on 1.7.

### Changed

- Generated art in place of five placeholders: the hand-held radio, the mast (a guyed lattice tower), the signal and feedline
  icons, and the whip antenna, which uses a thin lattice mast as a stand-in until a whip is picked. The mast and whip are drawn at
  their real shape, tall and narrow, instead of a square. Each passed the near-copy check; the record beside each texture says how
  it was made. The base station and the feedline keep their placeholders.
- The Workshop preview is a generated background, with the current name added by script.

### Fixed

- The assembly's own version said 0.1.1 since 0.1.2; it now matches. No change in play.

### Compatibility and limits

- README brought up to date: the supported versions (a build for 1.7 and 1.6; About.xml still lists 1.6 only), no Harmony
  needed, the settings' range and the mood switch, the one-step rebuild, and a diagram of what decides a contact.

## [0.1.2] - 2026-11-05 - Draft

No change in play.

### Changed

- Messages use named placeholders, so translators can see what each one means.
- The description now carries the disclaimer in the wording Ludeon's EULA requires. It said only that the mod is not official and not endorsed. No behaviour change.

## [0.1.1] - 2026-11-04 - Draft

A native RimWorld 1.7 build, which now leads (owner, 4 November 2026); the 1.6 build stays as the minimum backwards support
until 1.6 is retired. No behaviour change.

### Changed

- The assembly is built twice, against the 1.7.4998 reference on .NET 10 and against the 1.6 reference as before;
  the game loads its own version's folder (1.7/Assemblies or 1.6/Assemblies). Until now 1.7 loaded the 1.6 build.

### Compatibility and limits

- The 1.7 build references Vanilla Expanded Framework's own 1.7 PipeSystem assembly, the 1.6 build its 1.6 one.

## [0.1.0] - 2026-10-19 - Draft

Phase 1 of the design: local VHF and UHF on one map. Built and deployed to the owner's game on
19 October 2026; the owner's play test is what decides whether the 6 dB rule feels right.

### Added

- The link-budget window (click a radio's gizmo, or a row of the station's Net tab): opens at your
  display mode and expands one level deeper on request, following the pawn while open.
- The station's Net tab: every worn hand-held against this station, with its outcome, the reason or
  the Operator summary, and which station is each pawn's best.
- The siting preview while placing an antenna or the station: antenna height, the roof over the cell
  and what it costs, and the colony noise there. Warns under thick roof; never blocks.
- Dev-mode actions under "Phobos Radio": log the selected pawns' full sheets, log the noise at a cell,
  recompute the net now. All read-only.
- Coax feedline on Vanilla Expanded Framework's pipe network: lay it like power conduit from the base
  station to an antenna (2 steel per cell, under walls if need be). The station walks the cable to each
  antenna and charges the run's loss: 8 dB per 100 m on VHF, rising with the square root of frequency.
- Whip antenna (3 m, no gain, 15 steel) and mast antenna (10 m, 3 dBi, 60 steel + 1 component). The
  station uses whichever antenna on its coax gives the best link, or its built-in whip; the inspect text
  names the one in use. Ports say whether coax is connected and what is on it.
- Local radio: the research project (after Microelectronics Basics), two hand-held radios (VHF and
  UHF, utility apparel on the belt slot, 5 W) and the radio base station (2 x 2, 60 W idle, 25 W
  transmitter with a built-in whip; draws more power and warms the room while in use).
- The link budget decides every contact in both directions, on the best band both ends share: free-space
  loss by distance, walls and doors on the straight line (counted only where that line is below 2.5 m,
  so a tall antenna sees over them), natural rock per cell, the roof over each antenna (overhead
  mountain is near-total), and the colony's electrical noise at the receiver.
- "In touch with home": a small mood thought for a free colonist whose worn hand-held has a workable
  link to a base station (+2), or a faint one (+1). Off by a setting if you prefer a pure readout.
- A signal-bars gizmo on every worn hand-held and on the station, with a Plain, Operator or Engineer
  description by the display-mode setting; clicking shows the full sheet.
- Band, mode and rules Defs, and two Def extensions other mods can use: obstruction loss on materials
  (patched onto the vanilla stuffs and natural rock) and noise on buildings (patched onto the vanilla
  generators and the battery).
- Mod settings: display mode, metres per cell, the thought on or off.
- Placeholder sprites for the hand-held, the station and the gizmo icon, drawn by a script.
- The mod skeleton: About.xml (packageId PhobosDthorga.RadioFramework, RimWorld 1.6), load folders for
  1.6 and 1.7 (1.7 borrows the 1.6 build), a placeholder preview image, this changelog and the README.
- The game-free physics core (decibels, free-space path loss, noise floor, coax loss, ray clearance,
  the link-budget sheet and the margin outcomes), with unit tests that run without the game.
- The build project (RimWorld 1.6, .NET Framework 4.7.2, PolySharp) and a script that copies the mod into the game's Mods folder
  with RimWorld closed.

### Balance

- Every figure is an authored starting value unless its Def comment names a source: 12 dB for FM voice
  (the SINAD convention), 0.6 transmitter efficiency, wall losses of 6 (wood) to 30 (plasteel) dB per
  crossing, 30 dB per cell of rock, roof losses of 6/20/60 dB, generators at -60 dBm at 1 m.

### Compatibility and limits

- A hand-held takes the belt slot, so a colonist cannot wear one with a shield belt.
- Only free colonists count for "in touch"; slaves, prisoners, guests and caravans do not. Downed
  colonists do. A radio in a pawn's inventory does nothing; it must be worn.
- Requires Vanilla Expanded Framework (declared in About.xml). Nothing from VEF ships with this mod.
- Coax water-ingress degradation (in the design) is not built yet.
- The coax sprite is a placeholder atlas; if its tiles look rotated, that is the atlas, not the net.
- Safe to add to a running save. Remove it only after deconstructing the station and dropping every
  hand-held; expect one harmless "could not find class" error on the next load.
- Metres per cell: decide it before starting a colony; changing it mid-save changes every distance.
