# Truck armour, guns and smoke

**The five service trucks (Talus, Ullage, Kelly, Datum and Busbar) are civilian trucks: thin sheet metal that stops nothing aimed at
it. Kits make them harder to stop, a gun ring puts a gunner on the roof, and smoke hides them.** Part of D'thorga Vehicles.
[Back to working vehicles](working-vehicles.md).

## Read this first (gotchas)

- **Every kit is an upgrade**, after **truck armour** research. **Its weight rides as cargo**: the engine works harder and burns
  more. **On the Talus it also takes cargo room**; the other trucks keep their small stowage.
- **A gunner on the ring is exposed** until you fit a gun shield.
- **The Health tab names each part's armour** and what it stops. With Combat Extended, shots strike a truck across its full width.

## Kits

**With pictures** in [the catalogue](vehicle-upgrades.md#armour-and-smoke-for-the-trucks), and [the guns](vehicle-upgrades.md#guns-for-the-trucks) after them.

<!-- generated: table truck-armour-kits -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Weight column, cells in the rows Engine and crew fire suppression, Heavy cab plates, Spall liner. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Kit | Trucks | What it does | Weight |
| --- | --- | --- | --- |
| **Engine and tank guards** | All five | Engine and fuel tank rifle-proof. Once finally holed, a tank still leaks and an engine still burns | 300 kg |
| **Run-flat tyres** | All five | Wheels stop shell fragments and pistol bullets | 120 kg |
| **EMP hardening** | All five | An EMP harms the electrics less and stalls the engine less often | 60 kg |
| **Armoured cab** | All five | Bolted plates, rifle-proof. Shows on the truck | 1,000 kg |
| **Heavy cab plates** | All five, over the armoured cab | Stop armour-piercing rifle and heavy machine-gun fire. After **heavy truck armour** | 850 kg more |
| **Ram bar** | All five | Running into people, animals or walls harms the truck half as much, and what it hits more | 150 kg |
| **Body plates** | Talus, Ullage, Kelly | Side skirts make the tipping body, tank or deck rifle-proof | 900 to 1,400 kg |
| **Spall liner** | All five, over the armoured cab (Combat Extended) | Catches [spall](#spall) inside the cab. Four **spall liner panels**, made at the parts bench | 200 kg |
| **Engine** and **crew fire suppression** | All five, over the armoured cab, after **Firefoam** | Each puts out a fire in its own part of the truck, once, by itself; a mechanic recharges it with a suppressant bottle ([fire](vehicle-damage-and-repairs.md#putting-it-out)) | 30 kg |
<!-- end generated -->

**With its armoured cab, the Talus may keep gathering under fire**: in **Gather what**, set **When enemies come** to **keep
working** (it starts on stop). Whoever drives it is still in the fight.

## Gun ring

**Talus, Kelly, Ullage and Busbar**, after **truck guns** research (after truck armour and gunsmithing). A ring on the cab roof with a
**gunner's seat** and one gun, **swung by a gunner aboard**:

| Gun | Trucks |
| --- | --- |
| **7.62 mm machine gun** | All four |
| **.50 heavy machine gun** | Talus, Kelly |
| **40 mm grenade launcher** | Talus, Kelly (also needs mortars research) |
| **Gun shield**: plates that turn with the gun, so the gunner is covered | All four |

Ring 120 kg, guns 40 to 110 kg, shield 180 kg. **Other mods' guns fit it too**, worked by the gunner like ours:

- **GTek's MaxxPro:** its **M2HB** and **Mk 19**, on its own cupola (Talus and Kelly).
- **Frontline Workshop with Combat Extended:** its **M1919**, **PKM** and **MG3** (all four), and its **M2HB**, **DShK** and
  **Mk 19** (Talus and Kelly), firing that mod's rounds.

### On the ring instead of a gun

- **Remote weapon station** (Talus and Busbar, after **remote weapon station** research): a .50 on a powered mount with a camera
  sight. **Nobody sits at it.** It fires only while a radio station's operator has the truck's picture
  ([driven from a station](convoys-and-remote.md#driven-from-a-station)), or by itself with the setting **Remote guns fire on their
  own**. **Without D'thorga Signals and Society, only with that setting.** It feeds on steel like other vehicle guns, draws the battery
  while it tracks, and **stops without power** or when the cab is destroyed. 250 kg.
- **Ammunition locker** (Kelly, Ullage and Busbar, after **truck guns**): **150 kg of room for the truck's own rounds only** (steel or chemfuel without
  Combat Extended, their rounds with it). Other cargo goes in the truck's small space; if it spills into the locker the truck reads
  as **overloaded**, and its cargo figure says why. 40 kg.

## Smoke dischargers

**All five trucks**, after **truck armour**: two banks of four tubes at the cab's front corners, 50 kg.

- **One button fires both**, throwing blinding smoke ahead and to each side; shots through smoke miss more often.
- **Each shot uses 5 chemfuel**, or **a launcher smoke grenade with Combat Extended**. Colonists reload from the cargo.
- **Pop smoke when hit** (a switch, **on** to start): the truck fires by itself when hit while enemies are about, then waits 10
  seconds. A fire or a stray shot with no enemy about does not set it off.
- **Raiders' trucks with dischargers pop smoke too**, once a visit.

## Spall

**With Combat Extended only. Any vehicle with rifle-proof plate or heavier**, ours and other mods' tanks alike.

- **A round through the plate breaks the inside of it loose**, at whoever sits behind it and the parts inside: a crew member wounded,
  a fuel tank holed. **A round that only just gets through throws the most.** Thin sheet metal throws nothing.
- **A heavy hit the plate stops can still shake one piece loose**: a shell bursting against it, or a round that very nearly got
  through.
- **The spall liner catches most of it** and keeps the rest to one spot. It wears: the Health tab reads *catches spall*, then
  *worn* (catches less), then *spent*, and an alert names a spent liner.
- **Only liner panels mend it**: load them into the cargo and a mechanic re-lines it, a panel for each quarter worn. Ordinary repairs
  never do. The cab's liner catches only what comes off the cab.
- **The logbook** records when a liner wore through, and who was hurt by spall.
- **Raiders' crews take spall exactly as yours do.** Settings (D'thorga Framework, Dangers, all on): *Beaten armour throws spall
  inside*, *Also on other mods' vehicles* and *Heavy hits shake spall loose*.

<!-- guide covers: PhobosVehicles_SpallLinerPanel at spall -->
<!-- guide covers: PhobosResearch_TruckArmour, PhobosResearch_HeavyTruckArmour at kits -->
<!-- guide covers: PhobosResearch_TruckGuns at gun-ring -->
<!-- guide covers: PhobosResearch_RemoteWeaponStation at on-the-ring-instead-of-a-gun -->
