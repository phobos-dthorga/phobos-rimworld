# Sharing a relay mast: more radios, and what a full mast costs (6 Dec 2026)

**Status (6 Dec 2026):** the second relay radio, its combiner, the dearer service and a modem for each radio are built (Radio
0.250.0). Not built: Strengthen the mast (waits for its picture), fitting time, a UHF second radio. The
owner chose **Sharing parts when needed** and **Build it now** on the Decisions page, 6 Dec 2026.

Labels: **[O]** the owner's idea or choice, **[A]** the agent's proposal or default, for the owner to revise.

## Read this first

- **What a mast can hold today stays as it is.** One mast already takes a data relay, a mailbox, a ground station and up to four
  microwave dishes, all at once. They never competed for a band; the caravan button that vanished once a part was fitted made it
  look as if they did (fixed in Radio 0.248.1; [hidden buttons sweep](archive/hidden-buttons-sweep-2026-12-06.md)).
- **What is new here**: a **second relay radio** on one mast, for more channels; and **whether a busier mast should cost more** to fit
  out and to keep, because sharing one site really is harder than fitting one radio.
- **The agent's lean, in one line**: each fitting keeps its own price, and the **parts that sharing needs** (a combiner, a stronger
  mast) are added **only when a mast's set-up needs them**, named and priced before the caravan pays. No hidden multiplier.
- **Performance**: nothing here ticks. Every figure is read when a mast changes or a call asks for a route, as relays are now.

## The idea [O]

The owner, 6 Dec 2026, on the four caravan fittings at a mast: **"In real life, you would be able to fit multiple of these, right?
Because they're on totally separate bands to each other? Or is it because the idea behind these that the bands used to communicate
back home are being consumed?"** Then: **"whether there should be increased building costs or not depending on the given
configuration at any one time [...] because of certain complexities."**

## What a mast holds today

| Fitting | What it is | Band | Its price now | Where it is set |
| --- | --- | --- | --- | --- |
| The mast | A 10 m mast with a VHF relay radio, 2 channels | VHF | 60 steel, 4 components | `ConvoyReachSource.MastSteel`, `MastComponents`; `repeaterChannels` |
| Data relay | **The same radio with a data modem**: the speech radio is swapped for it | VHF, the same channels | 15 steel, 2 components (a station's data modem) | `PhobosRadio_UpgradeDataModem` |
| Mailbox | Storage that holds mail and sends it on later | None of its own | 25 steel, 3 components | `mailboxCosts` |
| Ground station | A sky antenna, packed and brought, and a satellite radio | A satellite band | 20 steel, 3 components, 1 advanced component (the wide data modem), and the antenna | `GroundStations.Kit` |
| Microwave dishes | Point-to-point links | GHz | Each dish brought packed | `backboneDishesPerMast` = 4 |

So **the answer to the owner's question is the first one**: these are on separate bands, or on none, and real sites carry them
together. The only two that share a band are the speech relay and the data relay, and they are one radio, not two.

## What real shared sites do (sources)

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

## A second relay radio [A]

| | A second radio, same band | A second radio, another band (UHF) |
| --- | --- | --- |
| What it gives | **2 more channels** at the mast (the ledger's `Channels` on its node) | UHF users reached through the mast; VHF users not helped |
| What it costs in signal | **3 dB off both radios' transmit** through a combiner [A, from the 3 to 3.5 dB above] | Nothing: its own antenna |
| What it costs in kit | A relay radio, and a **combiner** (below) | A relay radio and a UHF antenna |
| Real-life twin | Two repeaters on one hill | A cross-band repeater site |

- **The game already has the parts**: a relay is a `RelayNode` with a `Channels` count, and every call books channels through the
  ledger (the relays' rule 5, [Relays](radio-advice-and-relays.md#the-rules)). A second radio raises the mast's count; the combiner's loss
  is one figure in the link budget for that mast's hops.
- **When it earns its place [A]**: once convoys are refused at a mast because its channels are full. Before that, it is detail nobody
  feels. The agent's lean is to **record it and build it when play shows a full mast** (decision `relay-second-radio`).

## Should a busier mast cost more?

**Yes, but for named reasons the player can see, never as a hidden markup.** Three ways to do it:

| | A. Flat (as now) | B. Sharing parts when needed **[A, the lean]** | C. Each fitting dearer than the last |
| --- | --- | --- | --- |
| How | Each fitting its own price, whatever else is there | Each fitting its own price, **plus** the part the set-up needs: a combiner for a second transmitter on one band, a stronger mast past its load, more parts at each service | +25% (say) for every fitting already on the mast |
| Honest to physics | Partly: sharing is free | **Yes**: the price follows the real reason | No: a mailbox does not make a dish harder to fit |
| What the player learns | Nothing about sites | **Why a full mast is dear**, from the button's own words | Only that it gets dearer |
| Work to build | None | Small: two parts, one load count, one service figure | Smallest |

### What B would add [A, all figures authored]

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

## The four questions

| Question | Answer |
| --- | --- |
| What it lets | More callers through one mast at once; a mast that serves VHF and UHF users; a full, busy site as a goal |
| What it stops | Piling everything onto one mast for nothing: a second radio costs signal, and a crowded mast costs steel |
| What it changes | A mast's price follows what is on it; the four-dish limit becomes a load you can raise |
| What outside notices | Convoys find channels free where they were refused; mail and pictures through the mast go when they waited; a strengthened mast looks it |

## Cost to the game

- **Touches**: one mast's fittings, its node's channel count and one loss figure in that mast's hops.
- **How often**: when a caravan fits or removes something, and when a route is worked out (already cached until something changes).
- **What makes it run again**: a fitting added or removed, as now. **No tick, no per-frame work.**

## The owner's answers (6 Dec 2026)

- **`relay-mast-costs`: Sharing parts when needed** (B) [O].
- **`relay-second-radio`: Build it now** [O], against the agent's lean to wait for a full mast in play.

## How it was built (Radio 0.250.0)

- **A second relay radio, same band only** [A]: Fit a second relay radio at a mast, priced as the radio (10 steel, 3 components) plus
  the combiner (10 steel, 2 components) plus a data modem where the mast sends data on, all named on the button. The mast's node
  books twice the rules' `repeaterChannels`, and its transmit power is cut by `combinerLossDb` (3 dB); what it hears is unchanged.
- **Service**: one component more for every `serviceFittingsPerComponent` (2) fittings, where masts wear. Radar sites keep their own.
- **A data relay on a two-radio mast** takes a modem for each radio, fitted before or after the second radio.
- **Not built**: Strengthen the mast and the load rule (the mast's world icon is one picture; a visible upgrade waits for its picture,
  the shared rule); fitting time (optional, not chosen); a UHF second radio. The button reuses the relay mast's own icon [A].

**Linked from [mail and data from anywhere](remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X36: phone base stations share a mast through the combiner.
