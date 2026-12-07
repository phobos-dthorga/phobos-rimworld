# VehicleRaid Framework list templates

Copy-ready lists for [VehicleRaid Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3667863988)'s six tabs, from
D'thorga Vehicles (dthorga). **Nothing in this folder is loaded**: VehicleRaid only reads a folder named `NaturalRaidPresets`. The
full guide is `docs/modding/vehicleraid-lists.md` in the D'thorga RimWorld repository.

**Before you start:**

- **Its lists only add.** A preset adds an entry that is missing; it never changes or removes one the player already has. To take
  an entry away, untick it in VehicleRaid's window: deleting it from your file brings nothing back, and deleting it from the
  window brings it back at the next start.
- **"Auto-load mod presets on startup"** (VehicleRaid's Settings tab) must be on for a mod's presets to be read.
- **Names are Def names**: a faction's `defName` (`OutlanderCivil`, `Pirate`, `TribeRough`...), and a vehicle's PawnKind, which is
  its vehicle `defName` followed by `_PawnKind` unless the vehicle names its own `kindDef`.
- **A gun that is an upgrade is not there unless a loadout fits it.** List every prerequisite node in the loadout too.

| File | Tab | Where it goes in your own mod |
| --- | --- | --- |
| `Raids.xml` | Raids | `NaturalRaidPresets/` (any name ending `.xml`) |
| `Settlements.xml` | Settlements | the same |
| `Outposts.xml` | Outposts | the same |
| `Ambush.xml` | Ambush | the same |
| `HoverConfig.xml` | Hover Config | the same |
| `Thrusters.xml` | Settings, "Configure Gravship Thrusters" | the same |

One file may hold all of these together: every list sits under the same `<factionConfigs>`, so join them faction by faction.

**Using one:** copy it into a `NaturalRaidPresets` folder in your mod (with `LoadFolders.xml`, give the folder an
`IfModActive="gabrieel1482.raidvehicleframework"` line), change the names, and start the game. Or press **Export as Patch XML**
in VehicleRaid's window to write what you already set up there, and copy that.
