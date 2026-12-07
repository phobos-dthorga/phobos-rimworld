# VehicleRaid Framework lists: templates for your own vehicles

How to make [VehicleRaid Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3667863988) (by gabrieel1482) send your
vehicles with other factions, from the templates D'thorga Vehicles (dthorga) ships. The templates are in
`mods/PhobosVehicles/Mods/VehicleRaid/Templates/`, one per tab of its settings window.

## Read this first (gotchas)

- **Its lists only add.** A preset adds an entry that is missing and never changes or removes one the player already has. To take
  one away, untick it in VehicleRaid's window. Deleting it there brings it back at the next start.
- **"Auto-load mod presets on startup"** (its Settings tab) must be on, or no mod's presets are read.
- **The folder must be called `NaturalRaidPresets`.** Any `.xml` in it is read; the templates folder is not, so nothing there turns on
  by itself.
- **A gun that is an upgrade is missing unless a loadout fits it**, and a loadout must list every prerequisite node too. A node it
  cannot fit is skipped, with a warning in the log.
- **Names are Def names.** A faction is its `defName` (`OutlanderCivil`, `OutlanderRough`, `Pirate`, `TribeCivil`, `Empire`...). A
  vehicle in a list is its PawnKind: the vehicle's `defName` followed by `_PawnKind`, unless the vehicle names its own `kindDef`.
  Hover Config uses the vehicle's own `defName`.
- **Two flight systems on one vehicle may fight.** Leave aircraft that fly by their own mod out of Hover Config.

## The six templates

| File | Tab | What it adds |
| --- | --- | --- |
| `Raids.xml` | Raids | Vehicles that come with a faction's raids, optionally flying in |
| `Settlements.xml` | Settlements | Vehicles standing at a faction's settlements when you attack one, and its budget |
| `Outposts.xml` | Outposts | The same for outposts and other sites |
| `Ambush.xml` | Ambush | Vehicles that ambush your caravans |
| `HoverConfig.xml` | Hover Config | VehicleRaid's own flight for a vehicle that has none (takes effect after a restart) |
| `Thrusters.xml` | Settings, "Configure Gravship Thrusters" | The speed each gravship thruster adds |

The four list files share one shape; one file may hold them all under the same faction.

## Steps

1. **Copy** a template into `NaturalRaidPresets/` in your mod. If your mod uses `LoadFolders.xml`, give that folder's parent an
   `IfModActive="gabrieel1482.raidvehicleframework"` line, so it is only there with VehicleRaid.
2. **Rename** the faction, the PawnKind and the upgrade nodes to your own.
3. **Start the game** and open VehicleRaid's window: your entries are listed under their faction.

Or set things up in its window and press **Export as Patch XML**: it writes the same format, ready to copy.

## A worked example: D'thorga Vehicles' own list

`mods/PhobosVehicles/Mods/VehicleRaid/NaturalRaidPresets/DthorgaVehicles.xml` sends six of our vehicles with outlanders and
pirates in all four lists. The Talus tipper has three loadouts: a 7.62 mm ring gun with its shield, a .50 ring gun with heavy cab
plates and smoke, or the remote weapon station. Each lists the gun ring first, because the guns need it.

**For another author's vehicles, give each mod its own file**, in a folder loaded only beside that mod (`IfModActiveAll` with
VehicleRaid's package ID and theirs). VehicleRaid keeps an entry even when its vehicle isn't installed, so one file naming every mod
would leave entries behind. D'thorga Vehicles' second list does this for the 19 vehicle mods it ties into, in
`mods/PhobosVehicles/Mods/VehicleRaidTied/`.

## Fields worth knowing

| Field | Meaning |
| --- | --- |
| `combatPowerOverride` | Points the vehicle costs out of the raid's vehicle share; 0 lets VehicleRaid estimate it |
| `minRaidPoints`, `maxRaidPoints` | The raid sizes it comes with; a ceiling of 0 means none |
| `fuelPercent` | Fuel it arrives with |
| `helicopterMode`, `airVehicleType` | Raids only: flies in, as a `Helicopter` or an `Airplane` |
| `upgradeLoadouts` | Loadouts of upgrade node keys; one is picked at random |
| `settlementBudget` (and outpost, ambush) | Points for vehicles at that place, when its manual budget is on |

These names are from its build of 28 November 2026; a later build may add more. What VehicleRaid does with each is its author's
design, read from its code, not ours.
