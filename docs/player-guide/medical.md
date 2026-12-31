# Medical

**D'thorga Medical makes burns, smoke, gas and radiation matter, lets doctors dose and operate on their own, sorts patients by how
urgently they need help, and adds the hospital and field equipment to treat it all.** It sits beside **More Injuries** and **Search and
Rescue**, which handle care where a colonist falls; it handles what happens in bed. [Back to the guide](README.md).

![A doctor checking a patient on a field bed inside a lit tent at night](../../mods/PhobosMedical/About/Preview.png)

| Pages | What they cover |
| --- | --- |
| [Burns, smoke and gas](medical-fire-and-gas.md) | Burn shock, airways and eschar, carbon monoxide, starved fires, tox gas, acid, toxic control |
| [Doctors who dose](medical-doses.md) | Painkillers, cures, preventives, vaccines and long-term care, given by doctors on their own |
| [The care sheet](care-sheet.md) | What doctors do without orders, for everybody on one page; who waits; groups of your own |
| [Radiation](medical-radiation.md) | Doses, radiation sickness, late effects, medicines, fallout dust, radiation control |

## The five-minute version

**What it is**: burns, smoke, gas and radiation matter, doctors dose and operate on their own, patients are sorted by how urgently they
need help, and hospital and field equipment treats it all.

1. Give someone at each end of your base **Doctor work**.
2. Research **Respiratory care** on the D'thorga tab, and build an **oxygen concentrator** touching your hospital beds.
3. Hang a **smoke and carbon monoxide alarm** in each bedroom and hospital.
4. Build a **burn unit bed** if fire is a threat, and a **safety shower** if you fight with acid or gas.
5. Make or buy medicine, painkillers, oxygen and kits: **stock decides everything**.

**What bites**: **people in pain fetch their own painkillers by default**, so check your drug policies first. **Carbon monoxide ignores
gas masks** and lingers in a shut room for hours: open a door or a vent.

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#medical), for this chapter.
- **Needs Harmony, D'thorga Framework and Vanilla Expanded Framework.** **Vanilla Gravship Expanded is strongly recommended** (it needs
  Odyssey): most of the oxygen kit uses its canisters and pipes. More Injuries and Combat Extended are optional.
- **People in pain fetch their own painkillers by default. Check your drug policies first.**
- **Carbon monoxide ignores gas masks** and lingers in a shut room for hours: **open a door or a vent**.
- **Tox gas does lasting harm, by default about 4 hours later.** Keep gassed colonists in bed.
- **Doctors need Doctor work switched on**, and the skill each operation or kit asks for. When nobody can operate, a message says what
  is missing.
- **Give someone at each end of a large base Doctor work**: the nearest helper goes to a patient.
- **Switching from the five old mods** (Burns and Smoke, Emergency Dosing, Triage, Medical Equipment, Medical Save Bridge): all five off
  and this one on, in the same change.
- **Taking it out**: press **Remove every condition this mod adds, from every pawn** in its settings, deconstruct its machines and burn
  unit beds, take its items out of the colony, save, then switch it off.

## From injury to recovery

```mermaid
flowchart TD
    Hurt["A colonist is hurt: wounds, burns, smoke, gas, radiation"] --> Field["Where they fell (More Injuries, Search and Rescue):<br/>bleeding stopped, CPR, airway, fluids, the carry to bed"]
    Field --> Bed["In a hospital bed"]
    Bed --> Dose["Doctors dose: painkiller from 40% pain,<br/>sedative at 80%, a disease-fighting drug when immunity is losing"]
    Bed --> Oxygen["Equipment: oxygen when breathing is under 80%,<br/>air-cell care on a burn unit bed, a ventilator through a tube"]
    Bed --> Triage["Triage: a tag on each patient; the operation<br/>a killing condition needs is queued; the worst case first"]
    Triage --> Surgery["A doctor operates"]
    Dose --> Recover["Rest, tending and time"]
    Oxygen --> Recover
    Surgery --> Recover
```

- **Stock decides everything**: medicine, painkillers, oxygen and kits have to be made or bought.
- **Our doctors never hold someone on the ground against a carrier**: what they started goes on at the bed.
- **Weeks without sun can run people down**, with the setting **Vitamin D without sun** on ([vitamin D](medical-doses.md#vitamin-d)).

## Triage

![Triage tags: red immediate, yellow urgent, green delayed, white minor, black expectant, and the button for how far doctors may go](images/triage-tags.png)

**Each patient's tag shows by their name on the map** (with Useful Marks, in its row of marks), and **a doctor goes to the worst case
first**.

| Tag | Means |
| --- | --- |
| **Immediate** (red) | Dying within 6 hours, or a vital function at the floor |
| **Urgent** (yellow) | Dying, with more time |
| **Delayed** (green) | Crippled, not dying |
| **Minor** (white) | Nothing serious |
| **Expectant** (black) | Dying of something only an operation fixes, and nobody here can do it |

- **The nearest helper goes.** Someone more than 50 cells away leaves a rescue or tending to a person clearly nearer who does the same
  work; in an emergency that person drops ordinary work or recreation. If nobody nearer comes within half an hour, or sooner for someone
  bleeding to death, anyone may go. **Your own orders are never refused.** Settings, Triage, **Who goes to a patient**.
- **Doctors queue the operation a killing condition needs**: the likeliest to succeed among those your colony can do, with a death risk
  at the table no higher than the setting (5%). **Bills you added are never withdrawn.**
- **For everybody at once, open [the care sheet](care-sheet.md)**: **Care** on the bottom bar.
- **Every choice below can be made for one person or many.** Select them and press a care button, or open the health tab: the **care button** beside the
  medicine choice lists them all. **As their group** takes your answer back.
- **How much may doctors decide without your orders?** Four answers stand at the top of Settings, Triage, and in the setup wizard. Each sets the
  choices beneath it, for your colonists, slaves, prisoners and guests, and you can still change any of them.

| Answer | What the doctors do by themselves |
| --- | --- |
| **Only on my orders** | They tend people and give medicine, and never operate |
| **To save a life** (to start) | They operate on colonists, slaves and prisoners when a condition would kill them |
| **Keep people whole** | Any repair for colonists and slaves, whose gone or failing parts are replaced, up to bionic. A prisoner's life or limb; a guest's life |
| **Take care of everything** | Also better parts for healthy colonists, up to archotech, for five people at once; medicines for old wounds, addiction and strain; a healer serum for the dying. **It uses rare stock** |

- **How far the doctors may go**, a button on each person: never without orders; to save life (the
  default for colonists, slaves and prisoners); to save life or a limb; any repair. Guests start at never.
- **A healer mech serum for the dying** (Settings, Triage; off): for an expectant patient whose killing condition it would mend. A letter
  tells you.
- **Parts from your stock** (Settings, Triage; never, for everyone): by group, and with a button on each person, in four steps.
  - **Where one is gone**: a missing part is replaced with the best you have of the group's grade, or a better grade when you have none.
  - **Where one is gone or failing**: a cataract, asthma, a blocked artery, a bad back or an old scar is cured with a new part.
  - **Also better ones for healthy parts**: a healthy or worse artificial part is swapped for one of the group's grade.
  - **A cure or an upgrade never goes above the group's grade**, never takes out anything else fitted, and puts only a few people in
    bed at once (2; you set it). It takes a doctor with an 85% chance of success, about Medicine 9 (you set that too). **Colonists are served first**, then people staying
    a while, slaves, prisoners and guests; [a group of your own](care-sheet.md#a-group-of-your-own) goes before them all. **A body purist gets only natural parts**, unless you switch that off.
- **Empty neural stacks, with Altered Carbon 2** (Settings, Triage; off for everyone): tick a group and the doctors fit one in everybody
  there who has none, two at a time, if a doctor is good enough, as above. A button on each person makes an exception either way; select several to set them all at once. Your own operation on a neck goes first.
- **Oxygen, rest and time are not operations**: carbon monoxide or burn shock is tagged, but nothing is queued. **No surgery in a
  hyperbaric chamber.** Addictions are left to the drug, your policy and time.
- **More Injuries' brain-damage therapy uses glitterworld medicine**, so someone set to any repair may have it queued.

## Equipment

![Medical machines: oxygen concentrator, bedside oxygen stand, oxygen cylinder trolley, ventilator, nebuliser, anaesthesia machine, steriliser, safety shower, smoke and carbon monoxide alarm, burn unit bed, hyperbaric chamber, oxygen electrolyser and liquid oxygen store](images/medical-machines.png)

- **Bedside machines go touching a hospital bed**, as a vitals monitor does; one can serve two beds.
- **Nobody has to be told**: a patient who needs oxygen gets it, and doctors use the kits as Doctor work. A patient set to no care is
  left alone.
- **The research is on the D'thorga tab.**
- **An alarm flashes as well as sounds**: red for carbon monoxide, white for smoke.
- **What to build first**: an **oxygen concentrator** by your hospital beds, a **smoke and carbon monoxide alarm** in each bedroom and
  hospital, a **burn unit bed** if fire is a threat, and a **safety shower** if you fight with acid or gas.

<!-- generated: table medical-equipment -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Needs column, the Research column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Piece | Needs | Does | Research |
| --- | --- | --- | --- |
| Oxygen concentrator | 350 W | Oxygen for up to 2 patients in beds it touches | Respiratory care |
| Bedside oxygen stand | 1 canister per patient-hour, or an oxygen pipe | The same, without power | Piped oxygen |
| Oxygen cylinder trolley | Canisters (holds 40), or a pipe | **No bed needed**: oxygen for 1 patient lying beside it. Quick to move | Piped oxygen |
| Ventilator | 200 W | Breathes for a patient whose breathing failed, **through a breathing tube** only | Respiratory care |
| Nebuliser | 60 W; bronchodilator vials | Eases airways tightened after smoke | Respiratory care |
| Anaesthesia machine | 150 W | **Operations in that bed 8% likelier to succeed** | Anaesthesia |
| Steriliser | Nothing | The room counts as cleaner | Clinical equipment |
| Safety shower and eyewash | Water (plumbing with Dubs Bad Hygiene) | Washes off acid, gas and fallout dust; cool water eases burn pain | none |
| Smoke and carbon monoxide alarm | 5 W; hangs from the ceiling | **Warns you which room, and wakes anyone asleep there** | Electricity |
| Burn unit bed | 200 W | **Wounds heal 25% faster and pain falls 15%** for a burned patient; takes every bedside facility | Burn care |
| Hyperbaric chamber | 800 W; and oxygen | Stronger oxygen for one patient; carbon monoxide clears in about 22 minutes. No surgery inside | Hospital bed, Oxygen network |
| Oxygen electrolyser | 3,000 W; and water with Dubs Bad Hygiene | 1 canister of oxygen an hour into an oxygen pipe, for vacuum and thin air | Oxygen network |
| Liquid oxygen store | 300 W | Holds 2,000 units; about 2% boils off a day unpowered. **A badly damaged store bursts into a fireball** | Oxygen network |
<!-- end generated -->

**Oxygen**: given when a lung or smoke condition needs it or breathing is under 80%, the worst first. Breathing rises 20 points (30 in the
chamber or with the hand pump), never above normal. With More Injuries it also helps hypoxia heal.

![Medical kits: field oxygen kit, manual resuscitator, intubation kit, needle decompression kit, fluids kit, silver burn dressing and bronchodilator vial](images/medical-kits.png)

<!-- generated: table medical-kits -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Made at column, the Research column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Kit | Used by | For | Made at | Research |
| --- | --- | --- | --- | --- |
| Field oxygen kit | Doctors, by themselves | Oxygen for one patient lying down, about an hour | Machining table | Piped oxygen |
| Manual resuscitator | Doctors, by themselves | Pumps for breathing under 50%, as long as needed. Kept | Machining table | Clinical equipment |
| Intubation kit | A doctor with Medicine 4 | A breathing tube, for a swelling airway or a ventilator. Out after two days | Machining table | Clinical equipment |
| Needle decompression kit | Medicine 5 (More Injuries only) | Buys about a day for a collapsed lung, which still needs its operation | Machining table | Emergency medicine |
| Fluids kit | Doctors, by themselves | Burn shock | Drug lab | Clinical equipment |
| Silver burn dressing | Any tend | A medicine, used under normal medicine or better | Drug lab | Clinical equipment |
| Bronchodilator vial | The nebuliser | 4 from 1 neutroamine | Drug lab | Bronchodilators |
<!-- end generated -->

- **Right-click a patient with a doctor selected** to give a device yourself, or to see why not.
- **Oxygen canisters, and kits made from them, explode when they burn** (Vanilla Gravship Expanded's rule).
- **With Search and Rescue, its field responders use these kits where a colonist fell**, if they also have Doctor work. **Give your
  medics kits to carry**: its restocking does not fetch them.
- **A parked helicopter can take casualties** instead of a far bed: [an air ambulance](air-drops-and-rescue.md#an-air-ambulance).
- **Every machine has its own quiet sound**, under D'thorga Framework's **D'thorga sounds volume**.

## Adding More Injuries to an old colony

**More Injuries adds body parts, which scrambles old wounds, lost limbs and bionics in a save written without it.** D'thorga Medical puts
them back, for any mod that adds body parts.

1. **Back up the save** and load the copy.
2. **Switch on More Injuries and D'thorga Medical in the same step.**
3. Load. A dialog asks: **Convert now** (do this), **Not now**, or **Never for this save**. **If you choose Not now, don't save that
   colony.**
4. Check a colonist with a lost limb or a bionic, then **save**.

The log's lines start with [D'thorga Medical: save bridge]; the line about hediffs on parts newer than the save ends "none." when all
went well.

The settings, and links for modders, are in [D'thorga Medical's README](../../mods/PhobosMedical/README.md).

## Different from vanilla

| With RimWorld | Here |
| --- | --- |
| A doctor operates only on a bill you added | Doctors may also operate by themselves, as far as **How much may doctors decide without your orders?** lets them |
| Painkillers wait for a drug policy or an order | People in pain fetch their own by default |
| Whoever is hurt worst is yours to spot | Patients are sorted by how urgently they need help |

<!-- guide covers: PhobosMedical_*, PhobosResearch_BasicClinicalKit, PhobosResearch_PipedOxygen, PhobosResearch_Respiratory at equipment -->
