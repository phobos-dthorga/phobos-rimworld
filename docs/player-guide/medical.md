# Medical

**D'thorga Medical** makes burns, smoke and gas matter, lets doctors dose and operate on their own, sorts patients by how
urgently they need help, and adds the hospital and field equipment to treat it all. It sits beside **More Injuries** and **Search
and Rescue**, which handle care where a colonist falls; it handles what happens in bed. [Back to the guide](README.md).

![A doctor checking a patient on a field bed inside a lit tent at night](../../mods/PhobosMedical/About/Preview.png)

## Read this first (gotchas)

- **Needs Harmony, D'thorga Framework and Vanilla Expanded Framework.** **Vanilla Gravship Expanded is strongly recommended**
  (it needs the Odyssey expansion): most of the oxygen kit uses its canisters and pipes, and a letter says once what is missing
  without it. More Injuries and Combat Extended are optional and used when present.
- **People in pain fetch their own painkillers by default. Check your drug policies first**: addiction and overdose are real.
- **Tox gas does lasting harm, and by default the harm comes about 4 hours later**, over two or three days. Keep gassed colonists
  in bed and watch them.
- **Carbon monoxide ignores gas masks** and has no smell. Only sealed headgear with its own air keeps it out. It lingers in a shut
  room for hours after a fire: **open a door or a vent**. Hang a smoke and carbon monoxide alarm in bedrooms and hospitals.
- **People keep out of bad air by themselves**, so work in a smoky room waits. The **Bad air** alert shows where. Open a door or a vent
  to clear it. Firefighters and rescuers still go in, and so does anyone you order, so check their mask first.
- **Fires in the open are hot**: standing beside a blaze can cause heatstroke and burns from the hot air. People not drafted move
  away from heat that would burn them; firefighters stay at the fire.
- **Doctors need Doctor work switched on**, and the skill each operation or kit asks for. When nobody can operate, a message names
  what is missing.
- **Switching from the five old mods** (Burns and Smoke, Emergency Dosing, Triage, Medical Equipment, Medical Save Bridge): all five
  off and this one on, in the same change. Your colony and settings carry over.
- **Taking it out**: press **Remove every condition this mod adds, from every pawn** in its settings, deconstruct its machines and
  burn unit beds, take its items out of the colony, save, then switch it off.

## From injury to recovery

```mermaid
flowchart TD
    Hurt["A colonist is hurt: wounds, burns, smoke, gas"] --> Field["Where they fell (More Injuries, Search and Rescue):<br/>bleeding stopped, CPR, airway, fluids, the carry to bed"]
    Field --> Bed["In a hospital bed"]
    Bed --> Dose["Doctors dose: painkiller from 40% pain,<br/>sedative at 80%, a disease-fighting drug when immunity is losing"]
    Bed --> Oxygen["Equipment: oxygen when breathing is under 80%,<br/>air-cell care on a burn unit bed, a ventilator through a tube"]
    Bed --> Triage["Triage: a tag on each patient; the operation<br/>a killing condition needs is queued; the worst case first"]
    Triage --> Surgery["A doctor operates"]
    Dose --> Recover["Rest, tending and time"]
    Oxygen --> Recover
    Surgery --> Recover
```

**A bed is where most of it happens.** Painkillers, oxygen, burn care and every operation need the patient down or in bed. **Stock
decides everything**: medicine, painkillers, oxygen and kits have to be made or bought, and a doctor carrying them is fastest.
**Field care and surgery are separate jobs**: Search and Rescue and More Injuries (other authors) treat the patient where they
fell and carry them to bed; D'thorga Medical takes over once they are there. **Our doctors never hold someone on the ground against
a carrier:** a painkiller, a hand pump or a kit given where they lie stops when someone comes to carry them, and goes on at the bed. A
dose against a disease waits for the bed.

## Burns and smoke

**What to do for a badly burned colonist:** tend the burns **and the burn shock** with the best medicine you have, keep them in bed,
and get them out of the smoke.

- **Burned body fraction**: every burn adds up. Past about a sixth of the body (15%) comes **burn shock**, which kills within days
  untreated. Older patients, and those with an airway burn or carbon monoxide, fare worse.
- **Tend the shock itself.** It is a tendable condition; tending stands in for giving fluids, and the medicine's quality sets how
  much it helps. Fluids wear off after 12 hours, so **keep tending**.

| Burns tended and in bed, the shock tended with | A bad case settles at | The worst cases settle at |
| --- | --- | --- |
| No medicine | Shock | Shock, close to severe |
| Herbal medicine | Shock | Shock |
| Industrial medicine | Compensated | Shock |
| Glitterworld medicine | Compensated | Compensated |

*For a doctor of average tend quality. A poorer doctor gets less from the same medicine.*

- **Airway burns swell shut over hours** (worst at 8 hours, gone by 48). A doctor with Medicine 4 places a breathing tube with an
  **intubation kit** by themselves, or you order a **tracheotomy** (with More Injuries it needs its Emergency Medicine research).
  Oxygen does not open a closed airway.
- **Deeply burned limbs tighten.** An arm or leg burned to 60% of its health grows a **constricting eschar** that cuts off its blood
  over about half a day. **An escharotomy** (Medicine 4, any medicine) cuts it open; with triage the doctors queue it themselves.
  **Left alone, the limb is lost**: with More Injuries it can turn gangrenous; without it, it takes damage until it is lost, in about
  three days for a leg.
- **A limb burned off counts as all of its skin burned** while the stump is fresh, so losing an arm and a leg to fire goes straight
  to burn shock. A fresh stump also bleeds until it is tended. Old burn scars never count.
- **Smoke scars the lungs**: tending, rest and oxygen help them heal. Severe damage can turn to pneumonia.
- **A fluids kit** (made at a drug lab) is hung by doctors themselves on a patient in burn shock. With More Injuries you can also
  order a **saline bag** as a bill, the very best care.
- **With VFE Medical**, a patient in burn shock in a hospital bed with an **intravenous drip stand** beside it is kept on fluids
  without a kit. A hung fluids kit is still better care.
- **With More Injuries**, its own **fire inhalation** setting decides whether fire burns the lungs directly; this mod never damages
  them twice. Carbon monoxide and a closing airway feed More Injuries' hypoxia and brain damage.
- **With Combat Extended's smoke running**, its smoke inhalation is the one you see; this mod adds the lasting lung damage and the
  carbon monoxide on top.
- **Animals suffer too**: smoke, carbon monoxide and burn shock, the smallest first. Give a barn a door they can use. Their
  throats can swell shut and their burned legs tighten as people's do: **a message tells you of your own animals, and you order the
  tracheotomy or escharotomy on their health tab** (the doctors queue those by themselves only for people). Tox gas harm stays people only.
- **Insects choke** on thick smoke and used-up air, so a fire in a closed cave can smoke out a hive. They do not run.

**Hold Alt over a cell** to see its temperature near a fire. A full-size fire in the open adds about 600 degrees at the flame, 150
one cell away and nothing past five. In a large room, a fire also heats the cells around it; a room of 30 cells or fewer is heated
through by the game as before. **With Atmosphere Overhaul or Celsius active, this fire heat switches itself off**: those mods model
the air cell by cell.

### Conditions and what treats them

| Condition | Comes from | Treated by |
| --- | --- | --- |
| Burns (burned body fraction) | Every burn on the skin, and every part burned off while fresh | Tending the burns and stumps |
| Burn shock | 15% or more of the body burned | Tending the burns, bed rest, tending the shock with good medicine, fluids |
| Airway burn | Burning, or burns to the head and neck | A breathing tube or a tracheotomy; or waiting, if it never closes |
| Constricting eschar | An arm or leg burned to 60% of its health | An escharotomy; or the burns on that limb healing |
| Smoke-damaged lungs | Breathing smoke | Tending, rest and supplied oxygen |
| Pneumonia | Severe lung damage | Tending and immunity, like a wound infection |
| Carbon monoxide poisoning | A fire in a closed room | Clean air; oxygen clears it about four times faster |
| Acute smoke inhalation | Breathing smoke, when Combat Extended's smoke is not running | Clean air; it clears in a day or so |
| Caustic gas dose | Standing in tox gas | Time; a wash at a safety shower clears the skin's share |
| Caustic eye injury | Tox gas in the eyes | Tending speeds healing |
| Scarred cornea | A badly burned eye, once it heals | A replacement eye or a healer mech serum |
| Weakened immunity | A heavy tox gas dose | Time: about two weeks |
| Irritable airways | Severe lung injury from gas | Time: about two months; after a critical injury it can stay |

### Carbon monoxide

Fires in closed rooms make carbon monoxide: headache, then dizziness, confusion, collapse and death. **Clean air** clears it: it
halves about every 5 hours indoors, 3 in the open, and **about every 75 minutes on oxygen**. **Move patients out of the burning
room**: a patient on oxygen still breathes the room's air.

**Shutting the doors on a fire starves it**: within about an hour the fires burn low and most go out. The room is still deadly then,
full of smoke and carbon monoxide. Opening a door airs the room and feeds any fire still burning.

**A starved, hot room can flare up when its door is opened**, and the flame can badly burn whoever is in the doorway. It warns you
first: **smoke puffs round the door**, its inspect text says so, and the alert **Starved fire behind a door** takes you to it.

- **Firefighters and rescuers may open it by themselves. Forbid the door** to stop them.
- **To make it safe**, leave it shut until the room cools, within hours, or take out a piece of its roof to air it.
- **If you must go in**, send one person in clothing that resists fire, and keep the others several cells back.
- To switch it off: D'thorga Framework's settings, General, **Opening the door on a starved fire can make it flare up**.

**Which smoke colonists breathe:** without Combat Extended, a burning room fills with the game's own smoke. With it, Combat
Extended's **smoke effects** setting decides: on, its smoke is what colonists breathe; off, the game's smoke takes over. Gas stays
where it is when a gravship takes off: it does not travel with the ship.

### Tox gas and acid

- **Tox gas (needs Biotech) is caustic.** Besides the game's own effects it can injure the eyes, swell the throat, injure the lungs,
  burn the skin, and after a heavy dose weaken immunity for about two weeks. **A gas mask protects the eyes and lungs, not the
  skin**; only a sealed suit protects everything. A badly burned eye can scar for good. Plants in dense gas wilt.
- **By default it is slow-acting**: it stings, seems to pass, and the harm comes on from about 4 hours later. A setting makes it
  act at once, closer to the game's own feel. Each kind of harm has its own setting.
- **Acid keeps burning until it is washed off.** Anyone who can walk runs to the nearest **safety shower** (within 60 cells) and
  rinses for a quarter of an hour; **doctors draw water and rinse patients who can't walk**. Washing also takes tox gas off the skin,
  and the cool water eases the pain for a few hours.
- **With Dubs Bad Hygiene, lay plumbing to the safety shower**: a rinse takes about 1,100 litres (23 for the eyes alone), and a dry
  shower says so. Its showers and baths work as safety showers too.
- **Strip and rinse** (a setting, off): gassed clothes keep burning until the colonist strips them at a shower. They are left
  forbidden and clear in about four days, or at once in a washing machine.

## Doctors who dose

Doctors give painkillers and sedatives on their own, from whatever mod made them. Each drug is judged by what it does, never by
its name.

| When | Given |
| --- | --- |
| Down or in bed, pain 40% or more | The mildest painkiller that brings the pain under 40%; the strongest only when nothing milder can |
| Pain 80% or more, and no painkiller can be given | A sedative |
| A disease that can kill, and immunity would come too late | A medical drug that speeds immunity and acts on that kind of disease: antibiotics for bacteria, never for flu. **A patient already winning gets none**, so stock lasts |
| On their feet in vacuum and being harmed (a hull breach) | A vacuum medicine they carry, such as vacsop, taken at once before going to find air. Nobody fetches one from the shelf |
| Down or in bed, breathing at 30% or less | Something that adds to breathing, such as smelling salts: time bought until oxygen or an operation. Looked for before anything else |
| Down or in bed, with a condition something in stock cures outright | The cure, the gentlest first |
| Toxins building up and still around them (polluted ground, tox gas, outdoors in toxic fallout) | Something that keeps toxins out, such as AntiTox, again as it wears off: a doctor gives it to those in bed, and people on their feet take their own |
| Someone in the colony has a disease that strikes groups, and this person is unprotected | A preventive from stock: a doctor gives it to those in bed, and people on their feet take their own |
| Without a vaccine's protection, with that vaccine in stock | The vaccine, about once a year: a doctor gives it to those in bed, and people on their feet take their own |
| **Long-term care, each off until you turn it on** (Settings, Emergency dosing) | |
| Mood below the point where a major break can happen | Something that steadies them, such as clozapine |
| Addicted to a drug their drug policy no longer feeds | Something that eases it, such as addictol, never of the same kind. Never luciferium |
| A scar or chronic condition that hurts or weakens | Something that heals old wounds, such as Hydra (a month; one healed every few weeks, at random) |
| A natural body part missing, with nothing artificial in its place | Something that regrows it, such as a combat regeneration serum |
| Bionics from The Dead Man's Switch with room in their biogel for a whole dose | Neuroglue, so the tank never runs low |

- **Bonded animals, and those with a master, are cared for too** ("Doctors care for bonded animals", on): cures, drugs against a
  disease that is winning, protection from toxins, and something for pain only when it is extreme. Never anything addictive, and
  nothing their kind cannot swallow. Other animals are left to you, as before.
- **Mechanoids with Doctor work do all of this**, as they do the game's own doctoring: doses, kits, rinsing, the pressure chamber and
  triage's operations. Where a kit asks for a Medicine level, a mechanoid counts its fixed skill (10 for most).
- **Never given**: a second painkiller while one still works, anything during an overdose, a dose that would leave consciousness or
  breathing under 15%, recreational drugs (unless the setting allows them, and then last), drugs to someone who refuses them on
  principle.
- **A drug counts as a painkiller only if it takes away 30% of the pain or more**, so epinephrine stays for cardiac arrest, and
  beer and tea stay out.
- **A patient bleeding hard (30% a day or more) waits for a painkiller** until the bleeding is tended.
- **A cure is anything that removes a condition outright**, such as a plague antiserum from a mod that has one. The game by itself
  has none.
- **Prevention uses what makes a person immune**: penoxycyline against malaria, sleeping sickness and plague, or a mod's vaccine.
  **It keeps a reserve**: never below 5 of a preventive in stock (0, 5, 10 or 20 in the settings). Treatment may use the last one.
- **Our vaccines** (research "vaccines", made at the drug lab) come in four kinds, one per kind of disease: bacterial (green cap),
  viral (blue), protozoan (amber) and worms (violet). A vaccine lasts a year and does not make anyone immune: when a disease of its kind
  takes hold, the body starts fighting it a third of the way there, so most people win. Nothing against mechanites: they are machines.
- **With Dubs Bad Hygiene, clean people catch worms less**: up to half the chance at full hygiene. Food poisoning comes from the cook's
  hygiene, as Dubs Bad Hygiene already has it.
- **Diseases do not pass from person to person in the game by itself.** A preventive taken when plague strikes protects against the
  next time it strikes, not this one.
- **A rare medicine is kept for saving a life**: one worth 300 silver or more, unless you move the mark in the settings (a slider;
  zero keeps nothing back). Nothing that begins a dependency that kills when it stops (luciferium) is ever given by rule.
  **Glittertech's addiction remover is worth about 534 silver**, so at the default mark it is never given for an addiction: move the
  mark above that if you want it used. Biological Warfare's antiserums (about 137) and vaccines (about 120) are under it.
- **Medicines from other mods count when they do the job**: Vanilla Races Expanded - Genie's antibiotics for a disease that is winning,
  and the draughts of Vanilla Factions Expanded - Medieval 2 (painkiller, immunization and antitox). A draught's toxic buildup counts
  against it: someone already badly poisoned is not given one.
- **A stimulant for breathing buys time, nothing more**: it is given again as it wears off, never where something blocks the
  airway or a machine breathes for the patient, and nobody is woken with it.
- **AntiTox lasts about 2½ hours**, so someone working all day in toxic fallout takes about six a day. **It keeps the preventives'
  reserve** (5 by default). For planned work in a toxic place, paint a **toxic controlled area** instead (below).
- **To have people carry vacsop**, set it to be taken to inventory in their drug policy: nobody fetches it once caught in vacuum.
- **To stop someone's habit, untick the drug "for addiction" in their drug policy**: that is how the addiction treatment knows you
  are making them quit. The addiction remover clears every addiction at once, wanted or not.
- **Clozapine can also be scheduled** in a drug policy, only when mood is low, as the game allows for any drug.
- **Blood loss is More Injuries' work**: its doctors give blood bags and hemogen packs on their own. Its epinephrine is left for
  cardiac arrest.
- **A "Medicine needed" alert** names anyone who needs something your colony knows how to make while none of it is in stock.
- **A patient in extreme pain flinches while being tended**, so the tend comes out up to a quarter worse. Pain relief prevents it.
- **Colonists up and about fetch their own painkiller** at 40% pain, by their drug policy. Teetotalers, children and masochists never
  do; anyone with chemical interest or fascination reaches for it sooner. Nobody takes a dose that would knock them out.
- **Guests have no drug policy.** With the guests setting on, they take medical painkillers from your stock, never recreational ones.
- **Mechanoid doctors give no drugs.** Search and Rescue's and More Injuries' doctors keep their own patients; dosing waits for a
  patient nobody has claimed.
- **With a doctor selected, right-click a patient** to see why no dose can be given.

## Triage

![Triage tags: red immediate, yellow urgent, green delayed, white minor, black expectant, and the button for how far doctors may go](images/triage-tags.png)

**Each patient's tag shows by their name on the map** (with Useful Marks, in its row of marks), coloured as in field triage, and
**a doctor goes to the worst case first**.

| Tag | Means |
| --- | --- |
| **Immediate** (red) | Dying within 6 hours, or a vital function at the floor |
| **Urgent** (yellow) | Dying, with more time |
| **Delayed** (green) | Crippled, not dying |
| **Minor** (white) | Nothing serious |
| **Expectant** (black) | Dying of something only an operation fixes, and nobody here can do it |

- **The nearest helper goes.** Someone more than 50 cells from a patient leaves the rescue or tending to a person clearly nearer who
  does the same work. If the patient is down outside a bed or bleeding badly, that person **drops ordinary work or recreation** and
  goes. If nobody nearer comes within half an hour in game, or sooner for someone bleeding to death, anyone may go. **Your own orders
  are never refused**, and with Search and Rescue its field responders follow the rule too. To change the distance or switch it
  off: Settings, Triage, Who goes to a patient. It goes by work settings, so **give someone at each end of a large base Doctor work**
  (and Field rescue, with Search and Rescue).
- **Doctors queue the operation a killing condition needs**, choosing the one most likely to succeed among those your colony can do
  now, with a death risk at the table no higher than the setting (5%). The bill goes to the top of the game's own operations list;
  **bills you added are never withdrawn**.
- **The button on each person**, and beside the medicine setting on the health tab, says **how far the doctors may go**: never
  without orders; to save life (the default for colonists, slaves and prisoners); to save life or a limb (fracture repairs come
  here); any repair. Guests start at never.
- **More Injuries' therapy for brain damage uses glitterworld medicine**, so someone set to any repair may have it queued. Set them
  lower if you would rather order it yourself.
- **When nobody can do an operation a patient needs, a message says what is missing**: skill, a tool, research or risk.
- **A healer mech serum for the dying**, if you switch it on (Settings, Triage; off by default): for an expectant patient, the doctors
  give one from stock, but only when the serum would mend the very condition killing them (it mends whatever the game judges worst).
  A letter tells you, so a 1,300-silver item is never spent without your knowing.
- **Replacement parts for missing body parts**, if you switch them on (Settings, Triage, Replacement parts; **off for everyone by
  default**): by group, and with a button on each person, whole or not. The doctors fit a part from stock where a leg, hand, eye or organ
  is gone, never cutting off a part someone still has. **You set the lowest grade they may fit** (anything that fills the gap,
  prosthetic, bionic or archotech; prosthetic by default). They fit the best you have **of that grade**, and use a better grade only
  when you have none of it. Set to bionic, with a bionic leg and an archotech leg in stock, they fit the bionic one. Natural organs in stock count too. **Someone whose beliefs object to artificial parts** (a body purist) gets only
  natural ones, unless you switch that off. The bill is withdrawn if the part grows back.
- **Oxygen, rest and time are not operations**: carbon monoxide or burn shock is tagged, but nothing is queued.
- **No surgery in a hyperbaric chamber**: move the patient to a hospital bed.
- Drug addictions are left alone: their treatment is the drug, your policy and time.

## Equipment

![Medical machines: oxygen concentrator, bedside oxygen stand, oxygen cylinder trolley, ventilator, nebuliser, anaesthesia machine, steriliser, safety shower, smoke and carbon monoxide alarm, burn unit bed, hyperbaric chamber, oxygen electrolyser and liquid oxygen store](images/medical-machines.png)

**Bedside machines go touching a hospital bed**, as a vitals monitor does; one can serve two beds it touches, and any bed that takes
a vitals monitor works. **Nobody has to be told**: a patient who needs oxygen gets it, and doctors use the kits as Doctor work.
Doctors carry a downed patient who needs oxygen to a free hyperbaric chamber first. **The research is on the D'thorga tab**; a
colony that had already done the research a project replaced was given that project free, once.

**What to build first:** an **oxygen concentrator** (only power) by your hospital beds, a **smoke and carbon monoxide alarm** in each
bedroom and hospital, a **burn unit bed** if fire is a threat, and a **safety shower** if you fight with acid or gas.

| Piece | Needs | Does | Research |
| --- | --- | --- | --- |
| Oxygen concentrator | 350 W | Oxygen for up to 2 patients in beds it touches | Respiratory care |
| Bedside oxygen stand | 1 oxygen canister per patient-hour, or an oxygen pipe | The same, without power | Piped oxygen |
| Oxygen cylinder trolley | Canisters (holds 40), or a pipe | **No bed needed**: oxygen for 1 patient lying beside it, even on the floor. Quick to move | Piped oxygen |
| Ventilator | 200 W | Breathes for a patient whose breathing failed, **through a breathing tube** only, up to a safe level, not normal. It can't help someone with no lungs left | Respiratory care |
| Nebuliser | 60 W, bronchodilator vials | Eases airways that tightened after smoke | Respiratory care |
| Anaesthesia machine | 150 W | **Operations in that bed 8% likelier to succeed** | Anaesthesia |
| Steriliser | Nothing | The room counts as cleaner: less infection, better surgery | Clinical equipment |
| Safety shower and eyewash | Water (plumbing with Dubs Bad Hygiene) | Washes off acid and gas; cool water eases burn pain | None |
| Smoke and carbon monoxide alarm | 5 W, hangs from the ceiling | **Warns you which room, and wakes anyone asleep there**. Switch it off to silence it | Electricity |
| Burn unit bed | 200 W | Better tending; **wounds heal 25% faster and pain falls 15%** for a burned patient. Takes every bedside facility a hospital bed takes, from any mod | Burn care |
| Hyperbaric chamber | 800 W and oxygen | Stronger oxygen for one patient; carbon monoxide clears in about 22 minutes. No surgery inside. Takes a hospital bed's facilities that better tending or immunity, from any mod; no comfort furniture | Hospital bed, Oxygen Network |
| Oxygen electrolyser | 3,000 W (and water with Dubs Bad Hygiene, only while it makes oxygen) | Makes 1 canister of oxygen an hour into an oxygen pipe. For vacuum and thin air, where Vanilla Gravship Expanded's harvester can't run | Oxygen Network |
| Liquid oxygen store | 300 W for its cooler | Holds 2,000 units; about 2% boils off a day without power. **A badly damaged store bursts into a fireball**. Frost gathers on it while it works | Oxygen Network |

**Oxygen**: a patient gets it when a lung or smoke condition needs it or their breathing is under 80%, the worst breathing first.
Breathing rises 20 points (30 in the chamber or with the hand pump), never above normal. With More Injuries, oxygen also helps
hypoxia heal, the chamber twice as fast again; damage that has turned permanent never heals.

![Medical kits: field oxygen kit, manual resuscitator, intubation kit, needle decompression kit, fluids kit, silver burn dressing and bronchodilator vial](images/medical-kits.png)

| Kit | Used by | For | Made at |
| --- | --- | --- | --- |
| Field oxygen kit | Doctors, by themselves | Oxygen for one patient lying down, for about an hour | Machining table, from an oxygen canister (piped oxygen) |
| Manual resuscitator | Doctors, by themselves | Pumps for breathing under 50%, as long as needed. Kept | Machining table (clinical equipment) |
| Intubation kit | A doctor with Medicine 4 | A breathing tube, for a swelling airway or a ventilator. Out after two days; the patient can't talk meanwhile | Machining table (clinical equipment) |
| Needle decompression kit | A doctor with Medicine 5 (More Injuries only) | Buys about a day for a collapsed lung. **The lung still needs its operation** | Machining table (More Injuries' emergency medicine) |
| Fluids kit | Doctors, by themselves | Burn shock | Drug lab (clinical equipment) |
| Silver burn dressing | Any tend | A medicine, used under normal medicine or better | Drug lab (clinical equipment) |
| Bronchodilator vial | The nebuliser | 4 from 1 neutroamine | Drug lab (bronchodilators) |

**Right-click a patient with a doctor selected** to give a device yourself, or to see why not: the airway is shut, nothing is in
reach, or they are already on oxygen. **Oxygen canisters, and kits made from them, explode when they burn** (Vanilla Gravship
Expanded's rule).

**Every machine and device has its own quiet sound**, such as the concentrator's hum and the alarm's soft tone. D'thorga Framework's
**D'thorga sounds volume** setting turns them down or off.

**With Search and Rescue, its field responders use these kits where a colonist fell**, as Field rescue work, if they also have
Doctor work switched on. The airway kits, the hand pump and the decompression kit come just before its own treatment; oxygen and
fluids after it. **Give your medics kits to carry:** Search and Rescue's restocking does not fetch them. To have casualties carried
to a parked helicopter instead of a far bed, switch on its **Take casualties aboard** (D'thorga Framework, in
[aircraft and sling loads](aircraft-and-sling-loads.md#an-air-ambulance)).

## Radiation

On by default (**Radiation sickness runs its real course**, on the **Radiation** settings page).

Doses come from Dubs Rimatomics, InterRim Ballistic Missile's strikes and other mods' nuclear and antimatter weapons ([which ones](patches.md#radiation-from-other-nuclear-and-antimatter-weapons)).

- **A dose is something the body repairs.** Each person keeps their radiation dose; most of it heals over weeks, a tenth never. A dose
  spread over days does far less than the same dose at once, so **getting people out quickly matters more than anything**.
- **A large dose brings radiation sickness in three stages:** nausea and vomiting, sooner the larger the dose; then a spell when they
  seem well, from about three weeks down to none at the very largest doses; then the illness itself, days or weeks after the dose.
- **Who lives depends on the dose and the care.** Above about 4 to 6 Gy most die without care. A doctor's tending, bed rest in a clean
  hospital room, fluids and medicine that speeds immunity all raise the dose someone can survive, **while they are ill**: the well
  spell is the time to get them into a hospital bed.
- **How much did they take?** Until Rimatomics' portable radiation detectors are researched, the radiation exposure condition shows a
  **doctor's estimate**: someone who vomited within an hour took a lot; someone who never vomited took under about 2 Gy. Two days in a
  hospital bed narrows it. After the research it shows the dose exactly.
- **Suits and masks do not stop radiation.** Walls, a roof, earth and distance do: stay indoors in fallout. **Heavy armour helps a
  little**, by its weight: plate armour cuts about a sixth, a parka almost nothing (a setting, on). Rimatomics' fallout now fades
  as real fallout does, to a tenth after a week.
- **How harsh it is** is a setting: Gentle, **Moderate** (the default), Realistic or Harsh.
- **Radiation can return long after.** Every gray someone takes over their life adds a chance of **leukaemia** (from about a month)
  or a **carcinoma** (from about two and a half game years); from half a gray, **cataracts** in both eyes some time later; and a man
  is **sterile for a while** from 0.15 Gy, longer the larger the dose, and either sex **for good** after a few grays. Moderate gives
  these half their real chance, Gentle none. A doctor's tending slows a leukaemia; a carcinoma can be cut out, as the game's own.
- **With Biotech, a dose in pregnancy reaches the child.** From 0.1 Gy in its first day (its first two weeks), or from half a gray
  later, a pregnancy may be lost. A child dosed while its body forms may be born with weaker movement and hands; dosed while its
  brain develops (most of all a third of the way through), it may learn more slowly. It carries its dose, and the cancer risk with it.
- **Each late effect has its own switch** on the Radiation settings page.
- **Radiation medicines**, made at the drug lab, given by doctors by themselves (or by hand, or by drug policy):
  - **Anti-sickness tablets** (research **radiation medicine**): no vomiting and eating again, for about half a day of the early sickness.
  - **Prussian blue capsules** (radiation medicine): clear radioactive dust from inside the body about three times as fast.
  - **Marrow stimulant** (research **marrow stimulants**, after radiation medicine and the vitals monitor): **give it within a day of the
    sickness beginning**; it raises the dose a person survives. Doctors give it once they know or estimate 2 Gy or more, from someone
    vomiting within about five hours. Later, it is too late.
- **Fallout dust.** Outdoors in fallout, dust settles on clothes and bare skin and keeps giving a small dose until washed off; breathed
  without a mask, it gives a dose from inside over weeks, and its iodine goes to the thyroid (a thyroid cancer years later, most of
  all in children) unless **potassium iodide** was taken first. **A suit keeps dust off the skin and a mask keeps it out of the lungs**;
  neither stops the radiation from the ground. Dusty clothes say "(fallout dust)". **Any wash clears the skin** (a safety shower, Dubs
  Bad Hygiene's shower or bath); a washing machine cleans clothes. With **Dusty colonists strip and wash** on (off by default), a dusty
  colonist goes to a safety shower, leaves dusty clothes there, forbidden, and washes.
- **With Rimatomics,** our model takes its radiation for people (robots keep Rimatomics' own), and anyone already carrying Rimatomics'
  radiation sickness has it converted once.

## Toxic control

Masks on, or AntiTox taken, before stepping onto polluted ground, a waste dump or a toxic vent's patch. **Always available.**

1. Paint a **toxic controlled area** from the zone tab over the ground, with the skull-and-crossbones tools.

   ![The tools to paint and clear a toxic controlled area](images/toxic-control.png)

2. **Keep AntiTox and masks just outside the line**, not forbidden. Anything inside the area is never fetched.
3. A colonist going in who is not on AntiTox takes one first, unless only the reserve is left. **60% toxic environment
   resistance** gets them across: AntiTox alone, or a gas mask; a face mask needs something more. Gear put on at the line comes off
   on the way out. With neither in reach, they turn back and leave the area alone for an hour.
4. **Drafted colonists cross as they are.** Once inside, anyone whose toxins build up takes another AntiTox as the last wears off.

## Radiation control (with Rimatomics)

![The radiation control point and the tools to paint and clear a controlled area](images/radiation-control.png)

Suits on inside, off at the door, as a real plant runs it. **Only with Rimatomics active.**

1. Place a **radiation control point** (D'thorga tab, Medical, 10 steel) facing into a room or its doorway, or paint a **radiation controlled
   area** (zone tab) over open ground or several rooms.
2. **Keep suits and masks just outside the line**, on a shelf, not forbidden. Gear inside the area is never fetched.
3. **Keep potassium iodide just outside too.** A colonist going in who is not on iodide takes a tablet first ("Taking potassium
   iodide first"). It is not taken below the preventives' reserve (5 by default). With the radiation model on, iodide fills the thyroid so fallout's radioactive iodine cannot lodge there; it does
   nothing against the dose itself (without the model, it takes Rimatomics' radiation sickness down). For fallout lying where your people
   live and work, schedule iodide in a drug policy instead.
4. A colonist without **75% toxic environment resistance** stops at the line, puts on the fewest, nearest items that get them there
   ("Suiting up"), and takes them off on the way out. Rimatomics' suit and mask give 40% each, so it takes both. Gear they were
   already wearing stays on.

Drafted colonists, prisoners, guests and animals cross as they are. With no gear in reach, a colonist won't go in: a message says
so once, and they keep clear of the area for an hour and take up other work.

## Adding More Injuries to an old colony

More Injuries adds body parts, which scrambles every old wound, lost limb and bionic in a save written without it. D'thorga Medical
puts them back on the right parts. It does the same for any other mod that adds body parts.

1. **Back up the save** and load the copy.
2. **Switch on More Injuries and D'thorga Medical in the same step.**
3. Load. A dialog asks: **Convert now** (do this), **Not now**, or **Never for this save**. **If you choose Not now, don't save that
   colony**: whatever went wrong on that load is kept. A save you marked never can be asked about again from the mod settings.
4. Check a colonist with a lost limb or a bionic, then **save**. From then on it does nothing.

The log's lines start with [D'thorga Medical: save bridge]; after the load, the line about hediffs sitting on parts newer than the
save ends "none." when all went well.

## Where to read more

The settings, and links for modders, are in [D'thorga Medical's README](../../mods/PhobosMedical/README.md); what changed in each
version is in its [changelog](../../mods/PhobosMedical/CHANGELOG.md).

## Tested in game

What the owner has passed, by row of [the test list](../development/in-game-test-pass.md). A row passed **in part** says which part.
A row marked — is a verdict the owner gave outside the test list, most before it existed, with where it is recorded.
Those before 7 November 2026 were on the five separate medical mods, before they became one.

| Row | What the owner passed | Date |
| --- | --- | --- |
| — | **In part:** More Injuries added to a copy of a 330-mod colony (Combat Extended, Medical System Expansion 2): it loads and plays well, with More Injuries' own migration dialogs and surgeries, then saves and reloads (the **Convert now** dialog, added since, and a new colony not yet) (the owner, before the test list; source: [Medical changelog](../../mods/PhobosMedical/CHANGELOG.md), Medical Save Bridge 0.1.0 and 0.1.1) | 3 Nov 2026 |
| — | Burn numbers, how burn conditions progress, and the More Injuries and Organ Failure tie-ins (the owner, before the test list; source: [Medical changelog](../../mods/PhobosMedical/CHANGELOG.md), Burns and Smoke 0.4.2; the [injuries and care record](../development/systems/medical-injuries-and-care.md)) | 5 Nov 2026 |
| — | **In part:** doctors give doses by themselves, seen in one case with penicillin and ketamine (self-medication and the bleeding hold not yet) (the owner, before the test list; source: [Medical changelog](../../mods/PhobosMedical/CHANGELOG.md), Emergency Dosing 0.3.0; the [injuries and care record](../development/systems/medical-injuries-and-care.md)) | 5 Nov 2026 |
| — | A patient's breathing improves on the oxygen concentrator (the owner, before the test list; source: [Medical changelog](../../mods/PhobosMedical/CHANGELOG.md), Medical Equipment 0.1.0; the [medical equipment record](../development/systems/medical-equipment.md)) | 5 Nov 2026 |
| — | The burn unit bed looks right and gives a burned patient air-cell care (the owner, before the test list; source: [Medical changelog](../../mods/PhobosMedical/CHANGELOG.md), Medical Equipment 0.2.0; the [medical equipment record](../development/systems/medical-equipment.md)) | 6 Nov 2026 |
| 31a | The radiation control line: colonists stop, put on gear, go in, and take it off on the way out (with Rimatomics) | 11 Nov 2026 |
| 166 | Doctors' work with many wounded | 18 Nov 2026 |
| 170 | Field care gives way to carrying a patient to bed | 18 Nov 2026 |
| 361 | Radiation sickness runs its real course (with Rimatomics) | 23 Nov 2026 |
| 363 | Rimatomics' radiation sickness in a save converts once | 21 Nov 2026 |

Everything else in this chapter is not yet tested in game.
