# Orbit bounce, SSTV pictures, and propaganda stations (1 Dec 2026)

**Status (1 Dec 2026):** all three built: the orbit bounce (Radio Framework 0.132.0), SSTV pictures (0.133.0), and pirate and propaganda stations (0.134.0). None is tested in game.
**Found on 3 Dec 2026**, by sums outside the game: with an ordinary town a bounce does not open on 2 m with any gear we ship. The answer is built in Radio 0.155.0: towns turn their
beams up, and the tracking beam waits for its pictures ([talking to orbit](radio-orbit-gear.md), SG2, SG3 and SG5).

The owner, 1 Dec 2026, after the agent's list of next steps: **"Let's do the following: EME off orbital objects; SSTV picture swaps with
procedural generation where appropriate; Pirate and propaganda stations for those with Ideology"** [O]. Answered by card the same night
[O]: ../a bounce carries **contacts, requests and colony links**; SSTV pictures are **places, portraits and map shots**; a received picture goes
**to an album, and a favourite can be printed and framed**; propaganda makes **certainty drift, with its own setting, on**.

Every figure is the agent's, authored [A], unless marked [O] or sourced. The radio's rules apply (`src/PhobosRadio/AGENTS.md`): one link
budget decides every contact, decibels everywhere, every row states its cost before it is built.

## Read this first

- **A passive bounce is not a relay.** A relay between tiles receives and sends again at its own power; an object in orbit only reflects.
  A bounce's loss is the radar's two-way sum, both ranges and the object's radar size together, so it is worked out on its own
  (`EmeRule`), never as two hops of the relay chain.
- **Odyssey's objects in orbit stand still over the planet** [C]: the game keeps each on a fixed orbit tile. A bounce off one is steady
  while both ends see it. **Our satellites move** (Radio 0.101.0), so a bounce off one comes in short windows. Without Odyssey only our
  satellites are up there, and they are small.
- **A map shot cannot be made again from a seed** (unlike a procedural picture), so its pixels are saved, small, and the album keeps a
  capped number of them. A map shot can be taken only while that colony's map is on screen: the game draws only the map being looked at.
- **Propaganda needs Ideology**: without it, none of that part loads.

## 1. Orbit bounce (EME off orbital objects)

Earth-moon-earth (EME, "moonbounce") is real amateur practice: signals reflected off the moon, worked with large antennas, high power and
weak-signal digital modes such as JT65 and Q65 by Joe Taylor's WSJT-X team ([WSJT-X](https://wsjt.sourceforge.io/wsjtx.html), the authors'
site). Reflecting off low-orbit objects (amateurs speak of "ISS scatter") is the same physics, nearer [unverified: no primary source read].
The rim's planet has no moon in the game; its reflectors are what is in orbit.

**The sum** (the radar's bistatic equation, as the radar record's RD1 uses one-way terms twice):

`received = transmit + gain(tx) + gain(rx) + 20·log10(λ) + 10·log10(σ) − 30·log10(4π) − 20·log10(R1) − 20·log10(R2)`

with λ the wavelength, σ the object's radar size (m²), R1 and R2 the slant ranges from each end to the object (`OrbitRule.SlantMetres`).
Worked by hand [A]: 144 MHz, 1 kW, two 20 dBi antennas, σ = 2,000 m², R1 = R2 = 1,000 km: about **−134 dBm**, against a floor of about −156
dBm in a weak-signal bandwidth: about 20 dB to spare. Off a 1 m² satellite, 33 dB less: nothing.

| Row | What | Built as |
| --- | --- | --- |
| EM1 | **The rule** | Game-free `EmeRule`: the bistatic loss and the reflector's equivalent gain, tested against the hand sum |
| EM2 | **Reflectors** | Odyssey's objects on the orbit layer (radar size the rules' `orbitObjectSquareMetres`, 1,000 m² [A]); our satellites (a payload's `reflectorSquareMetres`, 2 m² [A] by default) |
| EM3 | **Who can bounce** | A station end whose bands include VHF or UHF and whose mode list allows weak-signal digital (the digital interface upgrade), and a far end: a settlement's kit or another colony's station. Both must see the object above the rules' least elevation (`OrbitRule.Reaches`) |
| EM4 | **Contacts** | A colonist at such a station, right-click: **Work a bounce**: the best open bounce to a settlement anywhere, a QSL card worked "by bounce", the award **Worked by bounce** |
| EM5 | **Requests** | Where no voice or direct digital reaches a faction, an open bounce does: trader, aid and check-in requests by weak-signal digital, never talk (the radio's rule for digital) |
| EM6 | **Colony links** | Two colonies of the player's that share an open bounce count as linked for what asks whether colonies reach each other (the radar data link and the station's Log) |

**Lets** the colony reach far beyond the horizon with the right kit; **stops** nothing; **changes** what a big Yagi, an amplifier and the
digital interface are worth, and what Odyssey's orbit holds for a radio colony. **Who notices**: far factions (cards, requests), the
colony's other homes. **Risk**: none. **Cost**: once a game hour a home map with a station able to bounce: the orbit layer's objects (a few
dozen) against both ends' horizons, one sum for each object and far end that both see it, kept the hour; nothing per tick.

## 2. SSTV picture swaps

Slow-scan television is real amateur practice: a still picture sent line by line in an audio-frequency mode (Martin, Scottie, Robot and
PD modes, each a fixed time per picture, about two minutes for Martin 1) [unverified: no primary source read]. A poor link shows as noise
streaks and slanted, smeared lines.

| Row | What | Built as |
| --- | --- | --- |
| SS1 | **Places** | A procedural scene of the sender's place, grown from the QSL card painter: its biome, hills, sky at the hour, sea, and the settlement on it, with the sender's callsign laid on as real SSTV senders do. Seeded, never saved |
| SS2 | **Portraits** | Sometimes the sender's own portrait: the game's portrait of a radio friend or of the colonist who sends |
| SS3 | **Map shots** | When we send and our map is on screen, a small picture of the colony from the map camera. Saved (small), capped |
| SS4 | **Noise** | Every received picture is spoiled by its link's margin: streaks, smears and lost lines, worked from the same margin as the link sheet's |
| SS5 | **The swap** | A colonist at a station with the digital interface, right-click: **Send an SSTV picture** to a radio friend or a settlement in reach: a few minutes at the desk; a picture comes back. Radio friends also send one now and then while someone listens |
| SS6 | **Album and print** | Pictures go to the station's album (beside QSL cards); a favourite can be printed: a job at a desk that makes a framed picture showing it, with beauty |

**Lets** the colony collect pictures of its world and people; **stops** nothing; **changes** what the digital interface and a radio friend
bring. **Who notices**: the radio friend or settlement (a swap is a contact, with goodwill a little up), colonists who see a framed print.
**Risk**: none. **Cost**: a picture is painted when it is first shown and kept for the session, a few at most; a map shot is one render of
the map camera when it is taken; nothing per tick.

## 3. Pirate and propaganda stations (Ideology)

| Row | What | Built as |
| --- | --- | --- |
| PP1 | **Who broadcasts** | A faction with radio whose ideoligion is not the colony's: hostile ones run **pirate stations**, others **propaganda**. One station a faction, on its settlement nearest the colony within the HF reach the rules give [A] |
| PP2 | **Who hears** | In the evening hours a station broadcasts, colonists in touch on a hand-held or at a desk, awake, of another ideoligion than the broadcaster's, hear it: **certainty falls a little**, more for those already unsure [A] |
| PP3 | **Jamming** | A jammer of ours running on the broadcast's band over the colony stops it reaching anyone (the electronic-warfare jamming already built) |
| PP4 | **Counter-broadcast** | A broadcast evening of our own (RN12) the same day lifts the certainty of those who listen to it, ours |
| PP5 | **Find and raid** | After the broadcast has been logged enough nights with a beam antenna (the Yagi), the colony fixes it: a site on the world map with the station, held by its faction; take it and the broadcasts stop |

**Lets** the colony defend its people's beliefs and hunt a transmitter; **stops** a faction's slow pull going unseen; **changes** what a
jammer, a broadcast evening and a Yagi are for. **Who notices**: the broadcaster's faction (its site raided), colonists' certainty and
moods, the Log. **Risk**: **moderate** (certainty slowly lost, seen in the Log and on each colonist): its own setting, **on** [O].
**Cost**: once a game hour, at the broadcast hours, a walk over each home map's colonists in touch; the site found once.

## As built

### Radio Framework 0.132.0: EM1 to EM6

- **EM1** (`Physics/EmeRule.cs`, five tests, one of which caught the equivalent gain's factor of two before it shipped): the bistatic sum
  is a case of the world link's path through space (`LinkBudgetService.EvaluateBounce`), so noise, jamming, mode and both directions are
  the same as every other link.
- **EM2** (`RadioEme.Reflectors`): our satellites at 2 m² [A] (`satelliteReflectorSquareMetres`); the orbit layer's objects at the rules'
  1,000 m², at the orbit's height; an object orbital surveillance hides is not used (nobody knows where to aim).
- **EM3**: our ends are a home map's station ends that can send weak-signal digital and have a band that reaches orbit; a far end is a
  settlement of a faction that talks (any kit with such a band hears it [A]) or another colony's ends of the same kind. The hour's
  answer is kept a map.
- **EM4** (`Work/WorkBounce.cs`): an hour's job at the desk; a settlement not yet worked by bounce first. **EM5**:
  `RadioDiplomacy.RequestReach` falls back to the bounce. **EM6**: the radar's data link (`MapComponent_PhobosRadar.Linked`). Test rows
  939 to 941.

### Radio Framework 0.133.0: SS1 to SS6

- **SS1** (`UI/SstvArt.cs`): a place is the QSL card painter's scene (its pixels, `QslCardArt.Pixels`, split out so they can be read), at the
  card's 256 by 176; the callsign is laid on where the picture is shown (the album), not into its pixels.
- **SS2**: the game's portrait cache (`PortraitsCache.Get`), read back once; a portrait of someone gone falls back to their place.
- **SS3** (`RadioSstv.TakeMapShot`): the middle quarter of the screen at the end of the frame the swap ends in, while that colony's map is
  on screen, scaled to 160 by 128 and saved as PNG. **A limit, labelled**: anything over the middle of the screen at that moment (an open
  window) is in the picture.
- **SS4**: the spoiling is seeded by the picture, so it looks the same each time; clean at 15 dB or more [A].
- **SS5, SS6** (`Work/Sstv.cs`, `UI/Dialog_SstvAlbum.cs`): a quarter hour to swap; printing is Radio watch work at a station with the digital
  interface; the print reuses the award certificate's frame picture with the SSTV picture drawn in it, so no new art was needed. Test
  rows 942 to 944.

### Radio Framework 0.134.0: PP1 to PP5

- **PP1** (`RadioPropaganda.StationsFor`): a faction counts when it keeps radio and its primary ideoligion is not the colony's; its station
  is its settlement nearest the map within 40 tiles [A], on the same layer. Hostile: a pirate station.
- **PP2**: a colonist hears it when awake, in touch by kit or at a desk, of another ideoligion than the station's; the loss an hour is the
  rules' 1% times (1.5 − certainty) [A], through the game's own `OffsetCertainty`.
- **PP3**: jamming at the colonist's own cell (the radio's built check for calls out, `JammedCalls.Jammed`).
- **PP4**: our broadcast evening that day (RN12) means nobody of ours loses certainty to it; a listener of our ideoligion who hears our
  broadcast on a day a foreign station is on the air gains 2% [A]. [A whole radio station](../radio/radio-broadcast-station.md) (design only) would answer it all evening.
- **PP5**: a pirate station logged on evenings with a Yagi among the colony's buildings counts a night; at three, the game's outpost site
  (held by the faction, labelled as its pirate station) is placed 2 to 6 tiles from its settlement. When the site is gone (taken or
  left), the faction is off the air for 60 days. Test rows 945 to 947.

## Who chose what

- **Owner [O]:** the three features; a bounce carries contacts, requests and colony links; pictures are places, portraits and map shots;
  an album with prints; certainty drifts, setting on.
- **Agent [A]:** every row's shape and figure; the bounce as its own sum, never a relay hop; saved map shots, capped.
