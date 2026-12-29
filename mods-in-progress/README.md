# Mods being built

A mod waits here until it is whole: its buildings, their pictures, its About page and its guides. Nothing here is installed, packaged or published, since every tool of ours
that does so looks in [`mods`](../mods/README.md). When a mod is ready its folder moves there as it is. The tests already read its files.

**The F-35B Lightning II waits here** ([`PhobosVehicles-F35B`](PhobosVehicles-F35B), since 28 December 2026), a part of D'thorga Vehicles rather than a mod: her vehicle,
loadout, parts bill, two researches, sale, Combat Extended armour, and her first weapons with their parts. **Her body waits for the owner's pick** (30 December 2026, card `f35b-body`; both tries are exported by `assets/phobos-vehicles/export_f35b.py`), her doors come after it, and her weapons' pictures wait for the card `f35-weapon-pictures`. Her body and Def may go in before her weapons. When she has them, the same change must:

- move both folders into [`mods/PhobosVehicles`](../mods/PhobosVehicles/README.md), which loads them with no line to add;
- pin her two researches to a joint field in D'thorga Signals and Society's `JointFields.xml`, without which `check-research` fails;
- give her the vehicle trade tag's rows, her place in the raid lists and her sounds;
- give each weapon and part its row in `config/trade-stock.json` (the munitions tag's traders are in D'thorga Framework's `Traders_Tags.xml` since 0.963.0);
- copy the bomb case and seeker head pictures from D'thorga Patches under the names her weapons' Defs use;
- lay the picked try's damage looks in her Def (`python scripts/art/vehicle_looks.py comp LAYOUT Phobos/Vehicles/F35B`; try 2's are in it now);
- draw her upgrade tree's diagram, and add what the card `f35-first-upgrades` says to the one node written.

D'thorga Weather waited here on 5 December 2026, and is now in [`mods`](../mods/PhobosWeather/README.md).

D'thorga Chemistry waited here until 4 December 2026, and is now in [`mods`](../mods/PhobosChemistry/README.md).
