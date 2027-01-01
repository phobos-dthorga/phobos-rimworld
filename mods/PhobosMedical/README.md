# D'thorga Medical

![A doctor checking a patient on a field bed inside a lit tent at night](About/Preview.png)

Burns and smoke that matter, doctors who dose and operate on their own, hospital and field equipment to treat it all, and a safe
way to add More Injuries to a colony you are already playing. Built to sit beside **More Injuries** and **Combat Extended**;
neither is required.

One of House D'thorga's mods (also spelt dthorga). **How to play it is in the player guide's [medical
chapter](../../docs/player-guide/medical.md)**; this README holds the gotchas, the settings and the links.

Version 0.66.0, built 1 January 2027 for House D'thorga.

## Read this first (gotchas)

- **Seen working in game**: on the five mods it replaced, burns, dosing, the oxygen concentrator, the burn unit bed and the save
  bridge; on D'thorga Medical itself, radiation control, doctors' work with many wounded, field care giving way to the carry,
  and, with Rimatomics, radiation sickness running its real course and converting once. The list, with dates and what passed
  only in part, is on the guide's [Tested in game](../../docs/player-guide/tested-in-game.md#medical) page.
- **Needs Harmony, D'thorga Framework 0.442.0 or later and Vanilla Expanded Framework, loaded before it.** Its About file asks for
  that order, so RimSort and the game's sorter get it right.
- **RimWorld 1.7 only.**
- **Vanilla Gravship Expanded is strongly recommended** (it needs the Odyssey expansion). The bedside oxygen stand, the oxygen
  trolley, the field oxygen kit, the hyperbaric chamber, the electrolyser and the liquid oxygen store use its oxygen canisters and
  pipes, and exist only with it. Without it a letter says so once, and the settings window says which pieces are off.
- **Optional, used when present:** More Injuries, Combat Extended, Search and Rescue, VFE Medical, Dubs Bad Hygiene, Rimatomics,
  Useful Marks, Hospitality and Altered Carbon 2. None is needed.
- **It replaces five older mods** (D'thorga Burns and Smoke, Emergency Dosing, Triage, Medical Equipment and Medical Save Bridge).
  **Switch all five off and this one on, in the same change**, then load your colony and accept the game's warning that the mod
  list changed. Your colony and your settings carry over; RimSort warns if one is left on.

### Settings to decide before a colony

- **People in pain fetch their own painkillers** (on), by their drug policies. **Check your drug policies first**: addiction and
  overdose are real.
- **Tox gas is slow-acting** (the default): the harm comes from about 4 hours later, over two or three days. A setting makes it
  act at once.
- **How far the doctors may operate without orders**: to save life, by default, for colonists, slaves and prisoners; never for
  guests. Each person also has a button.
- **Fitting parts from stock is off for everyone** until you choose a step by group (Triage settings) or with each person's
  own button: where one is gone, where one is gone or failing, or also better ones for healthy parts.
- **With Altered Carbon 2, fitting empty neural stacks is off for everyone** until you tick a group, or set one person with their
  button.
- **How much to show** is Plain: no percentages or hours. Operator or Engineer show the figures.

### Adding it to a colony

- **Safe to add to a running colony.**
- **Adding More Injuries (or another mod that adds body parts) to a running colony asks first**: **Convert now**, **Not now** or
  **Never for this save**. **Back up the save first**, and **if you choose Not now, don't save that colony**: whatever went wrong
  on that load (wounds on the wrong parts, lost limbs back, the dead standing up) is kept when you save.
- **With Rimatomics, our radiation model takes Rimatomics' radiation for people and converts anyone's existing radiation once.**
  Switching the model off, or removing this mod, does not bring Rimatomics' conditions back. The late effects that use the game's
  own carcinoma, cataract and sterilized stay when the mod is removed.

### What bites in play

- **Carbon monoxide ignores gas masks**, and a patient on oxygen still breathes the room's air: move patients out of a burning
  room.
- **Fires in the open are hot**: heatstroke and burns beside a blaze. With Atmosphere Overhaul or Celsius this stands down by
  itself.
- **Oxygen canisters, and kits made from them, explode when they burn**, and a badly damaged liquid oxygen store bursts into a
  fireball.
- **No surgery in the hyperbaric chamber.**
- **With Search and Rescue, give your medics kits to carry**: its restocking never fetches ours, and its responders need Doctor
  work on to use them.

### Taking it out of a colony

1. Press **Remove every condition this mod adds, from every pawn** in its settings.
2. Deconstruct its machines and burn unit beds.
3. Sell, destroy or use up its items.
4. Save, then switch the mod off.

The next load prints a harmless line for each missing component and research project. Taking Vanilla Gravship Expanded out later
removes the six oxygen pieces the same way. Every mod's steps are in [Removing a
mod](../../docs/player-guide/getting-started.md#removing-a-mod).

## What it adds

Each part has a page in the settings window and a section in the [player guide](../../docs/player-guide/medical.md).

- **Burns and smoke**: burns add up to a burned body fraction, with burn shock past about a sixth of the body, airway burns, limbs
  that tighten under deep burns, smoke-scarred lungs, carbon monoxide in closed rooms, and fire heat in the open and in large
  rooms.
- **Tox gas and acid**: tox gas injures eyes, throat, lungs and skin; acid keeps burning until a safety shower washes it off.
- **Emergency dosing**: doctors give painkillers, sedatives, disease-fighting drugs and cures on their own, chosen by what each
  item does. People in pain fetch their own by drug policy, the unprotected take a preventive when a disease strikes, people
  taking in toxins take AntiTox, and someone caught in vacuum takes a vacsop they carry.
- **Long-term care, each off until you turn it on**: steadying someone close to a major break, easing an addiction being quit,
  healing old wounds, regrowing a missing part and refilling an artificial part's reservoir.
- **Protective-gear lines**: a toxic controlled area, and with Rimatomics a radiation one (**radiation control**), where
  colonists take a preventive (potassium iodide for radiation) and put on gear at the edge.
- **Triage**: a tag on every patient, the operation a killing condition needs queued by itself, the worst case first, and the
  nearest helper sent. Once you switch it on, parts from stock replace a missing part, cure a failing one, or better a healthy one.
  With Altered Carbon 2 the doctors can also fit empty neural stacks in the groups you choose. **The Healthcare page** sets all of it in one
  place, with groups of your own, and says who waits and what you are short of.
- **Equipment**: oxygen at the bedside, in the field and in a pressure chamber; ventilator, nebuliser, anaesthesia machine,
  steriliser, burn unit bed, safety shower, gas alarm, field kits; making and keeping oxygen.
- **Radiation**: radiation sickness in its real course, where care decides who lives; a doctor's estimate of a dose, or the exact
  dose after Rimatomics' detectors; late effects, each a setting; fallout dust; three medicines doctors give by themselves.
- **The save bridge**: converts a colony's wounds, lost limbs and bionics when More Injuries is added, so nothing lands on the
  wrong part.

## Settings

One entry, **D'thorga Medical**, in **Options > Mod settings**, with a page per part down the left. **Type in the search box to
find a setting on any page**, tick **Changed only** to see just what you have changed, and use **Reset this page to defaults** at
the bottom of a page.

| Setting, as the window shows it | What it does | Default |
| --- | --- | --- |
| ***General*** | | |
| **How much to show** (Plain, Operator, Engineer) | How many figures this mod's text shows: Plain, no percentages and no hours | Plain |
| *Medical equipment* | No settings: a line says whether Vanilla Gravship Expanded is active and which pieces are off without it | |
| *Sunlight* | | |
| Vitamin D without sun | Weeks without an hour of daylight under open sky run people low: rest falls faster, then they move a little slower; never deadly. Sun brings it back, a vitamin D tablet a day holds it, a lamp or daylight panel does nothing | Off |
| ***Burns and smoke*** | | |
| Burned body fraction | Adds every burn on the skin into one condition | On |
| Burn shock | Large burns can kill within days unless treated | On |
| Airway burns | Burns about the head and neck swell over hours | On |
| Deeply burned limbs tighten | A deeply burned arm or leg grows a crust that cuts off its blood until an escharotomy | On |
| Acid keeps burning until it is washed off | Acid on the skin deepens the burns until rinsed at a safety shower | On |
| Smoke inhalation | Breathing smoke damages the lungs for days | On |
| Carbon monoxide | Fires in closed rooms make carbon monoxide | On |
| Animals and insects suffer too | Animals take smoke, carbon monoxide, burn shock, burned throats and tightening limbs as people do; insects choke on thick smoke and used-up air | On |
| Also apply this mod's smoke inhalation with Combat Extended | Shown only with Combat Extended. Off: Combat Extended's own condition is the one that applies | Off |
| Coughing | People with smoke, burned or stung airways cough now and then. Quiet while another mod gives coughs | On |
| Fires heat the air around them in the open | Each fire in the open heats the cells around it | On |
| Fires heat the air around them in large rooms | The same in a room larger than 30 cells | On |
| People and animals move away from heat that would burn them | Anyone not drafted sprints to cooler air; firefighters stay | On |
| ***Caustic gas*** | | |
| Tox gas does lasting harm | Tox gas is caustic; the settings below appear while it is on | On |
| Tox gas acts fast | On: the harm comes at once. Off: it comes hours later | Off |
| Tox gas: injures the eyes / can swell the throat / injures the lungs / burns the skin | Each kind of harm on its own | On |
| Tox gas: a heavy dose weakens immunity | Only when tox gas is slow-acting | On |
| Tox gas: badly injured lungs can stay irritable | Irritable airways after severe lung injury | On |
| Tox gas: a badly burned eye scars | A scarred cornea that dims the eye for good | On |
| Tox gas: plants wilt | Plants and crops in dense gas die if it lingers | On |
| Tox gas: strip and rinse | Gassed clothes keep burning until stripped at a shower | Off |
| ***Emergency dosing*** | | |
| Doctors give medication on their own | Painkillers, sedatives in extreme pain, and the other medicines below | On |
| Dose patients whose medical care is at least | Patients set below this care level are not dosed; no medicine is never dosed | Herbal medicine or worse |
| Use recreational drugs for pain | As a last resort, when nothing medical can be given | Off |
| Give medical drugs to patients who refuse drugs | Teetotalers and believers get medical drugs anyway | Off |
| Doctors give drugs that help fight disease | Only to a patient losing the race against a deadly disease | On |
| Patients in extreme pain are harder to tend | Tends come out up to a quarter worse | On |
| Doctors care for bonded animals | Bonded animals and those with a master get cures, disease drugs, toxin protection and relief from extreme pain; never anything addictive | On |
| Who gives something that keeps toxins out, while toxins are building up | Nobody, doctors, or doctors and people taking their own: AntiTox while in polluted ground, tox gas or fallout | Doctors, and people take their own |
| Someone caught in vacuum takes a vacuum medicine they carry | With Odyssey: a vacsop they carry, taken at once in a hull breach | On |
| Who gives something that steadies someone close to a major break | Long-term care: clozapine when mood falls below the major break threshold | Nobody |
| Who gives something that eases an addiction being quit | Long-term care: for an addiction the drug policy no longer feeds; never luciferium | Nobody |
| Who gives something that heals old wounds | Long-term care: Hydra for a scar or chronic condition that hurts or weakens | Nobody |
| Who gives something that regrows a missing part | Long-term care: a regeneration serum for a missing natural part | Nobody |
| Who refills the reservoir an artificial part draws on | Long-term care: Neuroglue for The Dead Man's Switch's biogel | Nobody |
| Who gives a stimulant to someone who can barely breathe | Nobody, or doctors: breathing at 30% or less, as a bridge to oxygen or an operation | Doctors only |
| Who gives a cure that is in stock | Nobody, or doctors: a patient in bed with a condition something removes outright is given it | Doctors only |
| Who gives a preventive when a disease strikes | Nobody, doctors, or doctors and people taking their own | Doctors, and people take their own |
| Who gives a vaccine | Nobody, doctors, or doctors and people taking their own: anyone without its protection, when it is in stock, about once a year | Doctors, and people take their own |
| Preventives always kept in stock | Prevention never takes one below this many of a kind: 0, 5, 10 or 20 | 5 |
| Alert when nothing in stock answers a need | Names anyone who needs something your colony can make and has none of | On |
| A medicine is rare, and kept for saving a life, from | A slider, 0 to 2,000 silver; at zero no medicine is kept back | 300 silver |
| People in pain fetch their own painkillers | By their drug policy | On |
| Slaves may take medicine from your stock | Painkillers, preventives, vaccines and protection from toxins, by their own drug policy; never while rebelling or escaping | Off |
| Guests may take medicine from your stock | The same, but medical painkillers only | Off |
| ***Triage*** | | |
| Show the Healthcare button on the bottom bar | It opens [the Healthcare page](../../docs/player-guide/care-sheet.md): what the doctors do without orders, for everybody, on one page. A key and the health tab open it too | On |
| Doctors queue operations on their own | Off: only the tags and the order of work remain | On |
| How much may doctors decide without your orders? | Four presets over the settings below: only on my orders, to save a life, keep people whole, take care of everything. The setup wizard asks it too | To save a life |
| How far the doctors may go without orders, by default: Your colonists / Your slaves / Your prisoners | For anyone not set with the button on them | To save life |
| ... Guests | The same, for people of other factions staying with you | Never without orders |
| Highest chance of death on the table the doctors may accept alone | Riskier operations wait for your order | 5% |
| Lowest chance of success for operations nobody needs | Cures and upgrades with a new part, and neural stacks: ordered only with a doctor at least this sure to succeed, and asking for a doctor of that Medicine level. 85% is about Medicine 9; at 0% any doctor with the skill it asks for may do it | 85% |
| May use rare tools | Operations that use a costly instrument | On |
| May give a healer serum to the dying | A healer mech serum from stock for someone dying whom no operation here can save, only if it would mend that very condition; a letter says when | Off |
| May operate where it would wrong another faction | Off: such operations wait for your order | Off |
| Doctors take the worst case first | Off: the nearest patient, the game's order | On |
| The nearest helper goes | Someone far from a patient leaves them to a person clearly nearer who does the same work; before long, anyone may go | On |
| Far means more than this many cells away | A slider, 20 to 200; anyone nearer than this may always go | 50 |
| In an emergency, the nearest drops ordinary work | For someone down outside a bed or bleeding badly; never a meal, sleep, another patient or your own order | On |
| Tell me when an operation is queued, or when no one can do one | Messages, naming what is missing | On |
| Replacement parts: Your colonists / Your slaves / Your prisoners / Guests | How far the doctors go with parts from stock: never, where one is gone, where one is gone or failing (a cataract, an old scar), also better ones for healthy parts; each person has a button too | Never |
| The grade of part each group is given: Your colonists / Your slaves / Your prisoners / Guests | Anything that fills the gap, prosthetic, bionic or archotech. A missing part gets that grade, or a better one when you have none; a cure or an upgrade never goes above it. Colonists are served first | Prosthetic |
| People waiting for a cure or an upgrade at once | A slider, 1 to 20, on one map; missing parts and life-saving operations are never held back | 2 |
| Respect beliefs against artificial parts | Someone whose beliefs object (a body purist) gets only natural parts, and no neural stack | On |
| Neural stacks for the living: Your colonists / Your slaves / Your prisoners / Guests | Shown only with Altered Carbon 2. The doctors fit an empty stack from stock in everybody of the group who has none; each person without one has a button too. Someone staying for a while counts as a guest | Off |
| People waiting for a neural stack at once | Shown only with Altered Carbon 2. A slider, 1 to 20, on one map, counted apart from cures and upgrades | 2 |
| ***Radiation*** | | |
| Radiation sickness runs its real course | Off: Dubs Rimatomics' own radiation sickness | On |
| How harsh radiation is | Gentle, Moderate, Realistic, Harsh: the dose that kills half without care, and how far care moves it | Moderate |
| A doctor estimates a dose until it can be measured | Off: every dose shows exactly | On |
| What is worn shields a little | Heavy clothing and armour cut radiation from outside by their weight: plate armour about a sixth | On |
| Fallout dust on skin and clothes | Dust from fallout keeps dosing until washed off; breathed unmasked, a dose from inside and iodine to the thyroid | On |
| Dusty colonists strip and wash | A dusty colonist leaves dusty clothes at a safety shower and washes | Off |
| Cancer | Each gray taken over a life adds a chance of leukaemia (from about a month) or a carcinoma (from about two and a half game years) | On |
| Cataracts | From half a gray, a chance of cataracts in both eyes later, certain at 5 Gy | On |
| Sterility | A man sterile for a while from 0.15 Gy; for good from 3.5 to 6 Gy (a woman 2.5 to 6) | On |
| Loss of a pregnancy | Needs Biotech: a dose early in a pregnancy, or a large one later, may end it | On |
| Harm to a child before birth | Needs Biotech: weaker movement, or slower learning and thinking, by when in the pregnancy | On |
| A child's own cancer risk | Needs Biotech: a child is born carrying the dose it took before birth | On |
| ***Colonies saved before More Injuries*** | Counts the saves you chose never to convert; **Ask about them again** forgets that choice | |
| ***Taking this mod out of a colony*** | **Remove every condition this mod adds, from every pawn**: a button, for use before removing the mod | |

The sounds follow D'thorga Framework's **D'thorga sounds volume** setting.

## More

- [The player guide's Medical chapter](../../docs/player-guide/medical.md): what to build, what each condition needs, and what is
  tested in game.
- [The changelog](CHANGELOG.md): what changed in each version, with the five former mods' histories.
- [For modders](../../docs/modding/medical.md): each part's Def extensions, rules Defs and figures, and the checks done.

Community-created content. Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of
Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.
