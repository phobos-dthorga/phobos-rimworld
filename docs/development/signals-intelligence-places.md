# Where they send from: slice `si-s4` (30 Dec 2026)

**Status (30 Dec 2026):** built, on the owner's go of 30 Dec 2026 for `si-s1` to `si-s4` (Signals and Society 0.611.0, and one look at every new net, `si-s4.5`, 0.613.0). Test rows 3659 to 3665 and 3771.
Tracking collars (`si-s4.4`) are left out, by the owner's answer. No card waits: [the cards](#the-cards).

This is the plan and the build of rows **SI9, SI10 and SI12** of [signals intelligence](signals-intelligence.md), and **RN38 and RN42** of [life on the air](radio-life-on-the-air.md). Its slice is `si-s4` in
`config/designs/si.json`. It reads the bearings that [intercept files](signals-intelligence-files.md) have kept since Signals and Society 0.609.0.

Labels: **[O]** the owner's words or choice · **[A]** the agent's choice or figure, for the owner to revise · **[C]** read in our code on 30 Dec 2026.

## Read this first

- **Two ears well apart say where a station is.** One ear gives a line on the map. Two lines cross.
- **It is never exact.** Every place comes with how far off it may be. More calls and more ears close it in.
- **No new notice.** The desk's window shows places. The letter about a side's orders, which came before, now says where they come from.
- **A satellite follows up only if you let it**, and it goes where the bearings point, which may be the wrong town.
- **No setting was added.** The satellite's switch is on the satellite, off as built.

## The four questions

| Question | Answer |
| --- | --- |
| What does it let the player do? | See which town of a side its orders come from, find traders and ships that stay out of sight, and send a satellite to look |
| What does it stop them doing? | Nothing |
| How does it change the way they do things? | Where ears stand now matters. Two close together are little better than one; a post, a client town or a vehicle far to the side is worth more |
| Can the player see it coming? | It is their own doing, and nobody else hears it |

**Risk: low** [A]. Listening adds, cancels and moves no threat.

## Places by ear (`si-s4.1`, SI9 and SI10)

### Who takes a bearing

| Ear | On | Off by up to | Since |
| --- | --- | --- | --- |
| A home's station, with a mast's direction-finding array | VHF, UHF and the like | 3 degrees | 0.609.0 |
| An intercept desk, with the same array at that home | Shortwave | 4 degrees [A] | New |
| A listening post | Whatever its aerials hear | 6 degrees [A] | New |
| A vehicle or an aircraft with a direction-finding set or listening gear | VHF, UHF and the like | its set's own | 0.609.0 |
| A client town, for a call your home heard itself | Shortwave | 5 degrees [A] | New; at most three towns a call [A], nearest your home first, with word of it home by radio |
| A satellite with a listening payload | As it passes | no bearing: a place within 2 tiles [A] | New |

Every bearing is written beside the call. Before, only one was kept.

### The sum

`PlacingRule`, game-free. Each bearing is a great circle over the planet, so it holds across the world. The place is where all of them fit best, each counted by how far out it may be at that range (weighted least
squares). A satellite's rough place joins the same sum, so **a pass gives a rough place and bearings close it in** [O, SI9].

- **How far off it may be** is that of the worst direction. Lines that cross at a shallow angle say little along their length, and the figure shows it. Under 20 degrees no place is given, as for a map's own fixes.
- **Listening longer helps**: many bearings from one ear narrow its error by the square root of their number, to a third at the most [A], since a set's own faults do not average out.
- **A town or a camp stays put**, so every bearing in its logs counts, for 60 days. **Whoever is on the move** is placed from the calls of one hour [A].
- **No place is given beyond 8 tiles**, about 240 km [A].

**Simplifications:** shortwave comes down off a sky that tilts with the hour, which bends real bearings; that is inside the figures. A satellite's log still marks the very tile on the world map, as it was built
(RS4), while the desk works with the rough place.

### What a place does

| Who | What happens |
| --- | --- |
| A town's net | The desk's window shows the place, and **Where...** lists every station of the net. The letter about their orders names the last one |
| A trading party or a ship nobody had found | Found, as if heard or seen, if it is placed within 4 tiles by calls no older than 6 hours [A]. A line in the radio's log |
| Raiders on the road | Whose they are, once that net has a name. Never when they come |
| A camp | Shown at the desk. It was on the map already |

**The likeliest town** is the nearest one of that side within twice what the place may be off. It may be the wrong one where two stand close together, and nothing says so but the figure.

Nothing is saved but the bearings: a place is worked out again from the logs.

## One sensor tells another (`si-s4.2`, SI12)

- **Where...** in the desk's window: show a station on the world map, or ask a satellite for a close picture of the likeliest town. Greyed with its reason without a satellite that takes pictures.
- **Follow up what is heard**, a switch on each recon satellite, **off as built** [A]. When a side's orders read as busier than usual or new, it is asked for a close look at the towns they come from:
  two at once [A], and none pictured in the last two days [A]. A town that gathers for an attack shows it in the picture, as it did before (FA32). It never reads the plan.
- **Every net new to the colony gets one look, once** (`si-s4.5`) [O, card `si-follow-orders`: "Orders, and every net heard for the first time"; Signals and Society 0.613.0]. With the same switch on, a net that has a name, and
  one town placed, within ten days of its first call [A] is pictured once. **Orders keep their place**: a new net takes only a satellite with fewer than two places to look at, where orders may use four [A]. If none is free, it is
  tried again a quarter of a day later. No letter: a line in the radio's log. The ten days keep an old save from having every net it ever heard looked at. A town of your own is never looked at so.
- **Picture fusion takes the signals log in** [O, SI12]. A thing heard sending at a place counts two fifths of what the eye needs [A] beside the pictures of that place taken within six hours. So a party the picture alone
  barely shows is found.

## The fox hunt (`si-s4.3`, RN38)

Recreation for a colonist who can hear, at a colony with a radio station, in weather fit to be out in. Somebody has hidden a small transmitter 25 to 60 cells off [A]. They walk to a few stops off the straight line,
turn their aerial about at each, and find it. Five bearings with no Intellectual, two from 18 [A]. It teaches Intellectual. It is a kind of recreation of its own [A]. What is hidden is no item, and nothing is left behind.

Real parallel: radio orienteering, with rules by the International Amateur Radio Union, noted in [life on the air](radio-life-on-the-air.md).

## Tracking collars (`si-s4.4`, RN42)

**Left out** [O, card `si-collars`: "Leave them out"]. A player can already see and select any animal on their map, so a collar would find what nobody lost. It would also need a paid picture for a new item.

## The screens

The desk's window gained a third line for a net, in the colour of a plan, and one button under **Follow**. Against the seven lines: the button is greyed with its reason until something is placed; the line says how far off it
may be; hovering lists every place; a net keeps its one name. Drawn as `intercept-desk` in `tools/Previews/ListeningScenes.cs`.

## What it costs

| Part | Cost |
| --- | --- |
| A bearing | A heading between two tiles for each ear that made the call out |
| A client town's | A link sum for a shortwave call your desk heard, a few a day, for each town until three have helped; the way home once an hour |
| Places | The logs walked once when the window or a letter asks and a call has come in since: 1,500 calls a home at the most |
| Somebody on the move | One walk of the logs for each of their calls that has a bearing |
| A new net's look | Four times a day, for each net younger than ten days that has had none: its age, then a walk of the few recon satellites, then its places |
| The save | About 100 bytes for each bearing beyond the first [A] |

No figure is measured in the owner's game. Two dev actions help: **Listening: bearings on the last two days** and **Listening: where each station is placed**, which also says how far off each truly is, and how long it took.

## Saved data and removal

New: more bearings and a rough place with a call, and one switch with each recon satellite. Safe to add mid-game; an older version leaves them out without harm.

## How it is proved

Unit tests of `PlacingRule` and `FoxHuntRule`, one of them with 500 seeded pairs of bearings, and of `NetReadingRule.StillNew`; rows 3659 to 3665 and 3771.

## The cards

All three were answered on 30 Dec 2026.

| Card | Question | Lean | Answer [O] |
| --- | --- | --- | --- |
| `si-follow-orders` | What may a satellite follow up by itself? | A side's orders only, as built | **"Orders, and every net heard for the first time"** (not the lean; built, `si-s4.5`) |
| `si-client-ears` | Do client towns take bearings for you for nothing? | Yes, as built | "Yes, for nothing": as built |
| `si-collars` | Tracking collars for animals: build them? | No | "Leave them out" |

## What a next game would need

`PlacingRule` is game-free: it needs directions from a planet's middle, bearings and their errors.

**For the stack beacon** (`sv-s6`, [Altered Carbon's plans](altered-carbon-plans.md)): the hearing it was to write for any transmitter is here. Its burst becomes a call in the traffic ledger; satellites, ears and bearings then
take it as they do any other.
