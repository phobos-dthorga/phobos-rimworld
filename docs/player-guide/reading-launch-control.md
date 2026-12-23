# Reading launch control

**Launch control shows two different things: launches you have planned, and a new one you are planning.** Read it from the top down.
This page says what each part is. What to do with them is in [Satellites and orbit](radio-satellites.md#launch-control).

## The screen from top to bottom

1. **One sentence**: how many launches are planned, when the next goes, and how long the chosen place has a satellite overhead.
2. **In orbit and planned**: a timeline that starts now.
   - **Launches**: a mark for each planned launch. The bar after it is how long it may wait. A pale mark called **new** is the launch
     you are planning.
   - **Over** your chosen place: when any satellite of yours is above it. The pale part is what the new launch would add.
   - **Passes over** your chosen place: a line for each satellite. Scroll for more. **The shape with a letter in it** at the start of a
     line is its kind of satellite.
   - **The key** under them says what each shape and colour means.
3. **Planned launch 1 of 2**: one launch you have already planned, with buttons that change or remove it. **<** and **>** go to the others.
4. **Pads**, **Plan a launch** and, with a boat that has launch tubes, **Boat**. In Plan a launch, everything under **New launch (not
   planned yet)** is only an idea until you press **Plan it**.

## The four steps

**A green step has an answer, written under its name.** Click a step, press **Next**, or press **Tab**.

| Step | What you choose | What to look at |
| --- | --- | --- |
| **What for** | The place that needs a satellite | **Needs more** or **has enough**; **Now** is what it has; **With this launch** is what it would have |
| **What** | The satellite, and where it goes from | How many are loaded; grey means none |
| **Where to** | Its heading, or its place in the sky | What it adds at the time set, and why where it adds nothing |
| **When** | The time, and how long it may wait | The whole plan in one sentence, before you press **Plan it** |

**Closing launch control loses nothing.** The new launch waits as you left it until you quit or load a game. It is not saved with your colony.

After **Plan it**, the launch moves up to the planned ones and the steps say so.

## The marks of the satellites

Each kind has a shape and a letter, so you never have to tell them apart by colour. The timeline, the flat map, the keys and the filter
all use the same ones.

| Mark | Satellite |
| --- | --- |
| Round, **C** | Communications satellite |
| Round with a bar under it, **L** | Linear-transponder satellite |
| Square, **M** | Mail satellite |
| Square with a bar under it, **T** | Radio telescope satellite |
| Hexagon, **S** | Geostationary satellite |
| Hexagon with a bar under it, **H** | Big-dish satellite |
| Diamond, **R** | Recon satellite |
| Triangle, **X** | Another faction's recon satellite |

When you plan a strike, the map has shapes with no letter: **a triangle is an enemy, a round one an ally, a square anyone else**.

## The time of a launch

- **A new launch takes the best time by itself.** That is the time of day when it fills the most hours your other satellites leave empty.
- **Once you move the time, it is yours.** The best time is still shown beside it, and **Use this time** takes it back.
- **The hours it adds are for a whole day once it is up**, however far ahead the launch is.

## When it adds nothing

The screen gives the reason:

- **Another satellite is already there** whenever this one would be. Try another heading, or another place.
- **It never comes into view** of the place. Change its heading or its place in the sky. For a town or an aircraft, it must see
  them and your home at the same time.

## Talk, Data and Pictures down

| Line | What the hours are for |
| --- | --- |
| **Talk** | People there can talk by radio with far places |
| **Data** | Mail and other data go between there and your homes |
| **Pictures down** | A recon satellite can send down what it has photographed |

**The longest gap** is the longest wait between one satellite and the next. For mail, a short gap can matter more than many hours.

## What the words mean

**Rest the mouse on a word on the screen and its tip says the same as this table.** The words follow **Display mode** in the D'thorga
Signals and Society settings. Plain leaves the inclination off the screen.

| Plain | Operator | Engineer | What it means |
| --- | --- | --- | --- |
| Best time | Best time (launch window) | Launch window | The time of day at which a launch fills the most hours your other satellites leave empty. It comes round again each day. |
| This launch | This launch | Trial | The new launch you are choosing in the steps. It is only an idea until you press Plan it. |
| Launch by itself | Launch by itself at the window | Launch at the window | On: it launches by itself when its time comes, and colonists are asked to load one if no silo there holds it. Off: only a letter comes, and you launch it yourself. |
| Wait | Hold | Hold | How long the launch may wait once its time comes, for weather, power, propellant or a satellite still being loaded. It goes as soon as that clears. After this long it waits for the same time the next day. A later launch only moves its passes later in the day. |
| Heading | Heading | Heading | The direction it leaves in: 0 degrees is north, 90 is east. It decides which places its orbit passes over. |
| Inclination | Inclination | Inclination | How far north and south of the equator its orbit reaches. It is never less than the silo's latitude, and least when heading due east. |
| Position | Position (slot) | Slot | Where a geostationary satellite stands: over the equator, always above the same ground. |
| Footprint | Footprint | Footprint | The ground a satellite can be heard from now. |
| Longest gap | Longest gap | Longest gap | The longest wait in a day between one satellite leaving this place's sky and the next one coming. |

## Keys

They work while the mouse is over the panel. The line at its foot says which ones work where you are.

| Where | Keys |
| --- | --- |
| **Pads** | Arrows choose a pad, Enter goes to it |
| **Every step** | Tab goes to the next, Shift and Tab to the one before |
| **Where to** | Left and right turn the heading, up and down move the time |
| **When** | Enter plans it |

<!-- guide covers: window LaunchControl at the-screen-from-top-to-bottom -->
<!-- guide covers: PhobosRadio_StrikeSilo, PhobosRadio_InterceptorSilo at the-screen-from-top-to-bottom -->
