# Radiation

**A radiation dose the body repairs over weeks, sickness in three stages, late effects years on, and the medicines and controlled areas
that keep people alive.** Part of D'thorga Medical; on by default (**Radiation sickness runs its real course**, Radiation page).
[Back to Medical](medical.md).

![A worker in a yellow suit walking away from a fenced, ruined building, a washing shower behind](banners/medical-radiation.png)

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#medical), for Medical.
- **Getting people out quickly matters more than anything**: a dose spread over days does far less than the same dose at once.
- **The well spell is the time to get them into a hospital bed.** Care raises the dose someone survives only while they are ill.
- **Suits and masks do not stop radiation.** Walls, a roof, earth and distance do: stay indoors in fallout. A suit and mask keep fallout
  dust off and out.
- **Give marrow stimulant within a day of the sickness beginning.** Later, it is too late.
- **Take potassium iodide before fallout**, not after.

Doses come from Dubs Rimatomics, InterRim Ballistic Missile's strikes and other nuclear and antimatter weapons
([which ones](patches-nuclear.md#radiation-from-other-nuclear-and-antimatter-weapons)).

## The dose and the sickness

- **Each person keeps their dose.** Most of it heals over weeks; a tenth never does.
- **A large dose brings radiation sickness in three stages**: nausea and vomiting, sooner the larger the dose; a spell when they seem
  well, from about three weeks down to none at the largest doses; then the illness itself.
- **Above about 4 to 6 Gy most die without care.** Tending, bed rest in a clean hospital room, fluids and medicine that speeds immunity
  raise the dose someone survives, while they are ill.
- **How much did they take?** Until Rimatomics' portable radiation detectors are researched, the condition shows a **doctor's
  estimate**: someone who vomited within an hour took a lot; someone who never vomited took under about 2 Gy. Two days in a hospital bed
  narrows it. After the research it shows the dose exactly.
- **Heavy armour helps a little**, by its weight: plate armour cuts about a sixth (a setting, on).
- **How harsh** is a setting: Gentle, **Moderate** (the default), Realistic or Harsh.

## Late effects

**Every gray someone takes over their life adds a chance**, each with its own switch on the Radiation page:

| Effect | When |
| --- | --- |
| **Leukaemia** | From about a month; a doctor's tending slows it |
| **Carcinoma** | From about two and a half game years; it can be cut out |
| **Cataracts** in both eyes | From half a gray, some time later |
| **Sterility** | A man from 0.15 Gy for a while; either sex for good after a few grays |
| **A pregnancy** (Biotech) | From 0.1 Gy in its first two weeks, or half a gray later, it may be lost; a child dosed while it forms may have weaker movement or learn more slowly, and carries the cancer risk |

Moderate gives these half their real chance; Gentle none.

## Medicines

Made at the drug lab, and given by doctors by themselves, by hand or by drug policy.

<!-- generated: table radiation-medicines -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Research column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Medicine | Research | What it does |
| --- | --- | --- |
| **Anti-sickness tablets** | Radiation medicine | No vomiting, and eating again, for about half a day of the early sickness |
| **Prussian blue capsules** | Radiation medicine | Clears radioactive dust from inside the body about three times as fast |
| **Marrow stimulant** | Marrow stimulants; after radiation medicine and the vitals monitor | Raises the dose a person survives, **given within a day of the sickness beginning**. Doctors give it at 2 Gy or more, known or estimated |
| **Potassium iodide** | | Fills the thyroid so fallout's iodine cannot lodge there. Nothing against the dose itself |
<!-- end generated -->

## Fallout dust

**Outdoors in fallout, dust settles on clothes and skin** and keeps giving a small dose until washed off. **Breathed without a mask**, it
doses from inside over weeks, and its iodine goes to the thyroid (a thyroid cancer years later, most of all in children) unless iodide was
taken first.

- **A suit keeps dust off the skin and a mask keeps it out of the lungs**; neither stops radiation from the ground.
- **Dusty clothes say "(fallout dust)". Any wash clears the skin**; a washing machine cleans clothes.
- **Dusty colonists strip and wash** (off): a dusty colonist goes to a safety shower, leaves the clothes there, forbidden, and washes.
- **With Rimatomics**, our model takes its radiation for people (robots keep its own), and its fallout fades as real fallout does, to a
  tenth after a week.

## Radiation control (with Rimatomics)

![The radiation control point and the tools to paint and clear a controlled area](images/radiation-control.png)

**Suits on inside, off at the door, as a real plant runs it.** Only with Rimatomics active.

1. Place a **radiation control point** (D'thorga tab, Medical, 10 steel) facing into a room or doorway, or paint a **radiation controlled
   area** (zone tab).
2. **Keep suits, masks and potassium iodide just outside the line**, not forbidden. Gear inside is never fetched.
3. A colonist going in takes an iodide tablet first (not below the preventives' reserve), and one without **75% toxic environment
   resistance** puts on the fewest, nearest items that get them there. Rimatomics' suit and mask give 40% each, so it takes both. They
   come off on the way out.

Drafted colonists, prisoners, guests and animals cross as they are. With no gear in reach, a colonist keeps clear for an hour. **For
fallout where your people live and work, schedule iodide in a drug policy instead.**

<!-- guide covers: PhobosRadiation_Antiemetic, PhobosRadiation_PrussianBlue, PhobosRadiation_MarrowStimulant, PhobosResearch_RadiationMedicine, PhobosResearch_MarrowStimulants at medicines -->
<!-- guide covers: PhobosMedical_RadiationControlPoint at radiation-control-with-rimatomics -->
