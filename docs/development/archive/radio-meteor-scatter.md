# Meteor scatter: VHF off the trails of meteors, in D'thorga Radio Framework (13 Dec 2026)

**Status (13 Dec 2026):** MS1 to MS3 built in Radio Framework 0.455.0 ([as built](#ms1-to-ms3-as-built-radio-framework-04550)); MS4 and MS5 wait.

**Where it came from:** the owner's card of 13 Dec 2026, picking what to build next: "Meteor scatter radio", offered as "VHF signals bounce
off the ionised trails meteors leave, giving bursts of contact up to about 2,000 km for a second or two. Much busier during meteor showers,
at dawn. It gives colonies without HF a long-distance link that comes and goes." It follows the [orbit bounce](radio-eme-sstv-propaganda.md)
(EM1 to EM6), whose shape it shares: a game-free rule, who can, contacts, then requests and colony links.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]**
general knowledge of the physics or of amateur practice, unsourced; **[code]** read in our code.

## Read this first

- **A meteor burning up 80 to 120 km high leaves a trail of ionised air** that reflects VHF for a fraction of a second, sometimes for
  seconds. Two stations up to about 2,300 km apart both see the same trail, and a short burst gets through [C].
- **Amateurs work it on 2 metres with MSK144**, a WSJT-X mode made for it, which decodes a ping a few tens of milliseconds long [C].
  Our VHF band is 144 to 148 MHz [code], so it is already the right band.
- **More meteors at dawn**: the side of the planet turning into its path sweeps up more, so the rate peaks about 06:00 and is lowest
  about 18:00, about four times fewer [C].
- **Every world has its own meteor showers**, made from the world's seed, as its galaxy is for the hydrogen line ([radio-hydrogen-line.md](radio-hydrogen-line.md)).
  A shower's peak is several times the usual rate.
- **No dice.** A contact takes as long as the expected number of pings it needs at the rate of the hour, so the same station, hour and
  shower always give the same answer. Real pings come at random, but the rate is what a player can plan by.

## The sum (MS1)

Game-free, in `MeteorScatterRule`, with its tests.

- **Geometry** [C]: a trail at 100 km. Two ends a ground distance `d` apart meet at a trail over the midpoint: each slant range follows
  from the planet's radius and the trail's height. The farthest two ends can be is where the trail sits on both horizons, `2·√(2·R·H)`,
  about 2,240 km for our planet (6,371 km) [code: `orbitPlanetRadiusMetres`]. Closer than 400 km the trail is too high overhead for the
  forward scatter to work well [A, near amateur reports].
- **Distances are the HF scale**: world tiles at 30 km (`hfMetresPerWorldTile` [code]), the planet's own size, as every long path uses.
- **The loss** is the orbit bounce's bistatic sum (`EmeRule.LossDb`), with a trail of an equivalent radar size `σ` [A]: 10,000 m² at
  144 MHz, so that 100 W and a 13 dBi beam at each end work a good ping at 1,500 km against MSK144's threshold, as amateurs do [C]. An
  underdense trail echoes with the cube of the wavelength, one more power than the sum's square, so `σ` is scaled by 144 MHz over the
  frequency.
- **The rate**: usable pings an hour = the hour's reference rate × `10^(margin/20)`: the number of trails strong enough falls as the
  square root of the power needed [C: the usual meteor-burst result, approximate]. The reference is 10 an hour at 06:00 and 2.5 at 18:00,
  on a cosine between [A]; a shower multiplies it.
- **A contact needs 4 good pings** (calls, reports, and both confirmations, as an MSK144 exchange does) [A], so it takes `60 × 4 / rate`
  minutes. Over an hour, it is not open now.

## The world's showers (MS1)

Three a year [A], each peaking on a day drawn from the world's seed, ten times the rate at its peak, half that a day either side [A]. A
letter the day before a peak says one is coming, for stations that can work it (MS3).

## Who can (MS2)

A home station end whose bands include VHF and which can send weak-signal digital (`RadioDigital.Can` [code], the orbit bounce's test),
to a settlement of a faction that talks whose radio end has VHF, or another colony's such station, 400 to about 2,240 km away. Worked out
once a game hour for a home map, and kept for the hour.

## Contacts (MS3)

A colonist at such a station, right-click: **Work meteor scatter**: the best open path to a settlement, for as long as its pings take
(15 game minutes at the least, an hour at the most), then a QSL card worked "by meteor scatter" and a radio log line. The station's pane
lists the open paths with their minutes.

## Later (MS4, MS5)

- **MS4, requests**: where nothing else reaches a faction, an open meteor path does, by digital only, slowly (the orbit bounce's EM5).
- **MS5, colony links**: two colonies sharing an open path count as linked, intermittently (EM6).

## The four questions

- **Lets** a colony with only VHF reach towns 400 to 2,240 km away, at the right hour.
- **Stops** nothing.
- **Changes** when a radio colony works its long contacts: at dawn, and in a shower, and what a beam and an amplifier are worth on VHF.
- **Noticed by** far factions (cards, and later requests), the radio log, and a letter before a shower.

**Risk**: none: nothing is lost. No setting [A].

## Cost (the radio's performance rule, stated before building)

Once a game hour for a home map that has a capable station, worked out when first asked: one distance to each settlement (a few hundred,
a dot product each), and for those in range (a few dozen) one sum with each capable end. Nothing per tick or per frame; the hour's answer
is kept for the pane and the menu. The shower calendar is three numbers a world, made once.

## MS1 to MS3 as built (Radio Framework 0.455.0)

- **The rule**: `src/PhobosRadio/Physics/MeteorScatterRule.cs`, its figures as above; the slant range and elevation come from
  `SpaceSightRule`, as the satellites' do. Eight tests in `tests/PhobosRadio.Physics.Tests/MeteorScatterRuleTests.cs`: the farthest
  reach, the geometry, the trail's size by band, dawn against dusk, a shower's shape, the world's shower days, the rate against the
  margin, and the minutes for a contact.
- **Who can, and the hour's answer**: `src/PhobosRadio/Services/RadioMeteorScatter.cs`. The home map's capable ends (digital, a band
  between 30 and 500 MHz) against every talking settlement and other colony in range, each pair through the orbit bounce's
  `EvaluateBounce` with the trail's size for its band; kept per map for the game hour. The rate is the home tile's local hour and day.
- **The contact**: `src/PhobosRadio/Work/WorkMeteor.cs`, the job `PhobosRadio_WorkMeteor`, seated at the station. At its end the hour's
  answer is asked again: still open, a QSL card (`QslContact.MeteorScatter`), a radio log line, a message and a thought (+3 for two days,
  `PhobosRadio_WorkedMeteor`) [A]; gone, a message that no path stayed open.
- **The shower letter**: looked at once a game hour; at 18:00 on a home map whose next day is a peak.
- **Seen in play**: `radio.meteor-open` (variant shower or usual, with the best pings an hour and minutes), `radio.meteor-worked`, and
  `radio.meteor-shower-letter`, for test rows 2461 and 2462.
- **Cost as built**: as stated above. Nothing runs per tick; the hourly look does nothing unless a map's hour is 18:00.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X39: meteor scatter weighed as one of a device's ways home.
