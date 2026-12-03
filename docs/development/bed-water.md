# Water in bed: drippers and feeding tubes (3 Dec 2026)

**Status (3 Dec 2026):** built in D'thorga Framework 0.420.0 and D'thorga Patches 0.56.0. Not yet tested in game: rows 1167 to 1169 of
[the test list](in-game-test-pass.md).

The owner, 3 December 2026: "Nutrient Paste Drippers and Feeding Tubes should be able to deliver water from Dub's Hygiene as a soft-dependency
as well", to "patients and just those who are plain lazy", so that it "will free up quite a bit of spare time for my pawns".

## What it does

- **Lets the player** keep anyone in a bed watered by laying a pipe to the device already feeding them.
- **Stops** nobody doing anything. A device with no plumbing works as before.
- **Changes** how a bedroom or a hospital is laid out: plumbing to each bed saves the walk to a basin in the morning, and a carer's trip with
  water for each patient.
- **What outside notices:** Dubs Bad Hygiene's water towers are drawn down, and bad water makes people ill here as it does anywhere. Carers
  stop being sent with water, since nobody there gets that thirsty. Nothing else: no letter and no alert, a choice (the agent's), as the
  device's own pane says whether water reaches it.
- **Risk: low**, so no setting. The player chooses it by laying the pipe. Contaminated water is held back from anyone not parched.

## What was read, and where

Vanilla Nutrient Paste Expanded (Oskar Potocki, Kikohi), its Reimagined Progression (MrHydralisk) and Dubs Bad Hygiene (Dubwise, on 1.7), read
decompiled on 3 December 2026 and summarised here in our own words.

- **Both devices look at the beds they are linked to** every 250 ticks and feed an occupant whose food is below a mark (26% unless the mod's
  setting says otherwise). **Whom each feeds differs:** the plain dripper feeds everyone in the bed; Reimagined Progression's drippers only
  whoever's head is on a cell beside them; a feeding tube only the person it stands over.
- **Neither passes its rare tick on to its comps unless it has power and paste.** A comp relying on that tick would stop giving water the
  moment the paste ran out, so ours has its own turn (`MapComponent_PhobosSteadyLooks`).
- **Reimagined Progression's devices do not inherit the plain dripper's comps** (`Inherit="False"`), so the patch names each family.
- **Dubs' thirst** runs from 1 to 0 and falls about 1.6 a day up to 25 °C, faster in heat. Someone gets up to drink at 0.3; a carer brings water
  to a patient at 0.2; at 0 they are parched and dehydration begins. Fixtures on contaminated plumbing are left alone except by the desperate.
- **Dubs' figures for a drink disagree** (0.5 L a bottle, about 6.7 L at a basin, each for a whole thirst).

## The choices

| Choice | Why | Whose |
| --- | --- | --- |
| Water comes from Dubs' plumbing under or against the device, with hidden plumbing laid beneath it | The owner's rule of 9 Nov 2026: what takes water has its own pipes beneath it | Owner's rule |
| Each device waters exactly whom it feeds | One device, one reach, no surprises | Agent |
| A drink back to full once thirst is below 75% | Well above the 30% at which people get up, so they sleep through and wake with at least 75%. One drink rather than a trickle, because each drink is one chance of illness where the water is untreated | Agent: `drinkBelow` in the XML |
| 1.5 L for a whole thirst | D'thorga's vehicles' own figure for a drink; at Dubs' rate about 2.4 L a day, near what a person drinks | Agent: `litresPerFullThirst` |
| It needs the device's power, and works with no paste | It is the same pump; water and paste are separate pipes | Agent |
| Contaminated water only for the parched | Dubs' own rule at its fixtures | Agent, following Dubs |
| In Dubs' lite mode the water is free | Lite mode has no plumbing, and its basins give water for nothing | Agent, following Dubs |
| In the Framework and not in Patches | Any bedside building can use it from XML; Patches holds only the patch to these two mods' devices | The repository's rule |

## For a next user of it

A bedside building of our own (an IV stand in D'thorga Medical, say) needs only the two comps in its Def, in a patch loaded with Dubs Bad
Hygiene: [how](../framework-modding.md#water-and-pipes-beneath-things-with-dubs-bad-hygiene).
