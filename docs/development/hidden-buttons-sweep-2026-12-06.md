# Hidden buttons sweep (6 Dec 2026)

**Status (6 Dec 2026):** built (D'thorga Framework 0.497.2, Radio Framework 0.248.1; the second sweep in D'thorga Framework 0.499.1
and Farming 0.11.1). Not yet tested in game.

## Read this first

- **The rule** (owner, 6 Dec 2026, after the caravan's Fit data relay button vanished once its mast had one and read as a fault):
  **"Never hide what is possible unless there's a strong reason for doing otherwise."** A button the player could use stays in view,
  greyed out with its reason. The rule is shared by every game: phobos-modkit's `rules/designs.md`, "What is possible stays in
  view" (kit 1.200.0 and 1.201.0).
- **The owner then asked for every button to be swept and listed first** [O]. The owner's answers by card set what stays hidden:

| Kind of hidden button | The owner's answer |
| --- | --- |
| Research not done, goods not carried, a part already fitted, a place not finished | **Grey out with the reason, all of them now** |
| Gear the vehicle or building does not have (a jammer, a winch, smoke dischargers) | **Keep hidden**: every bar would fill with them |
| A state the thing is not in, where its partner shows (Stop only while running) | **Keep hidden** |
| A feature switched off in the settings | **Keep hidden**: text in play never names a setting |

## How the sweep was made

A script listed every condition that hides a button inside a method returning `IEnumerable<Gizmo>` in `src/`: 259 conditions in 113
files. Each was read and sorted by the table above, along with the helpers that return no button (`Gizmo?`). **Its limit**: a button
added another way (a Harmony postfix building its own list, a float menu option, a Def's own command) was not swept.

## Greyed out now

| Button | Was hidden when | Mod |
| --- | --- | --- |
| Fit data relay | the mast already had one | Radio |
| Fit mailbox | the mast already had one | Radio |
| Set up ground station | the site was fitted out, or satellites not researched | Radio |
| Mail and data (station) | no way to send mail yet | Radio |
| Sky map (station) | no radio telescope in orbit yet | Radio |
| Telescopes (station) | no huge telescope yet | Radio |
| Found a radar site | its research not done | Radio |
| Unpack (mailbag) | away from the home it is for | Radio |
| A radar site's job | the site not finished | Radio |
| Radar (valley telescope) | not finished | Radio |
| Put up a relay mast, Call a faction (convoy) | nobody carries a radio | Radio |
| Call a faction (flight) | no radio aboard | Radio |
| Call a faction (parked vehicle) | nobody aboard able to call | Radio |
| Found a power place | its research not done | Framework |
| Plan a line | no power place stands yet | Framework |
| Offer power (town) | the town buys none | Framework |
| Refuel from cargo (convoy, aircraft) | no fuel aboard | Framework |
| Run engines (convoy) | the convoy drives | Framework |
| A round's Fly and stops; a supply run's stops and Start | no stops planned | Framework |
| Hook up from a depot | the depot holds no trailers | Framework |
| Unload (litters) | nobody in them | Framework |
| Found a garage | one stands here already | Framework |
| Take out (garage) | nothing parked | Framework |
| Call a medevac (caravan on foot) | nobody carries a radio | Framework |

## Kept hidden, by reason

- **Not the player's, not on a map, dev-only**: about 85 conditions, among them every faction check.
- **Cannot exist in this game** (no Def or mod gives it): the microwave dish with no dishes defined, the ground station with no antenna
  that looks up, the tuning rig's Diagnose with no rig defined, the radio tie-in absent.
- **Gear the thing lacks** (the owner's answer): the generator set's jammer, battery drive and power lead; the survey truck's long range;
  the tipper's grab; the recovery winch; smoke dischargers; water treatment; the searchlight's aim; camp gear; gathering gear; the route
  and mech link kits; the field kitchen's meal halts; the road camera; the passive radar scope; submarine bottoming gear; the fire tank;
  sonar.
- **A state, its partner shown** (the owner's answer): Stop and Start of runs and rounds, Take down when something is up, Unhitch,
  Fight fire, Jump start, the rare station while on the air, flight-only buttons while landed.
- **Switched off in the settings** (the owner's answer): caravan cooking, people using parked vehicles, walk-in cabins, the trailer
  waste dump, radar noise, power line wear, route control, remote control, mech control, joint research.
- **Shown elsewhere already**: Fit at a rig shows on the command bar only near a rig; the Dashboard's button opens the same window
  everywhere.
- **Only where it belongs**: a town's, depot's or garage's buttons on other tiles; returning keepsakes at a town with none carried
  (it would show at every town visit).

## The second sweep: right-click menus and added buttons (6 Dec 2026)

The owner asked for the second sweep (6 Dec 2026, "Go ahead with the second sweep") to cover what the first could not: right-click
(float menu) options, buttons our Harmony postfixes add to other mods' lists, and a Def's own commands. A second script listed 102
conditions in 49 files; most are not about a button (job reservations, the "nothing here" line a menu shows when empty).

| Found | The owner's answer | Mod |
| --- | --- | --- |
| Carry into a vehicle's cabin, and out of one, vanished when the carrier had no way there | **Greyed out with "No path"**, as the litter's carry order was already | Framework 0.499.1 |
| The game's own Allow sowing vanished on a field machines alone work | **Greyed out, saying why** | Farming 0.11.1 |
| Look through their things (identity cards) is hidden on an enemy still on their feet | **Keep hidden**: a strong reason, as every right-click in a fight would carry the line, and the Identity tab says why | Framework |

- **The radio station's right-click** was already rebuilt to the rule by the radio menus work (Radio 0.252.0, "radio menus made
  clear"): an empty group stays, greyed with why. Its groups say "nothing" when the station has no power, where the station's power is
  the real reason; that was passed to that work rather than changed here.
- **Kept hidden, by the first sweep's answers**: options for a thing they cannot apply to (a litter capture for somebody who cannot
  be captured, fighting a fire with none burning, trade at a round's stop that is no town), gear not fitted (an extinguisher, a cargo
  hook, a litter kit), states with their partner shown (a round's sling orders on and off a map, removing a fitting not fitted), settings
  switched off (walk-in cabins, the fleet board's tab, soil care beyond paddocks) and what is not the player's.
- **Def commands**: no Def of ours hides a command; the only switched-off tab is the fleet board's, by its setting.
