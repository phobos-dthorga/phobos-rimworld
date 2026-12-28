# Mods being built

A mod waits here until it is whole: its buildings, their pictures, its About page and its guides. Nothing here is installed, packaged or published, since every tool of ours
that does so looks in [`mods`](../mods/README.md). When a mod is ready its folder moves there as it is. The tests already read its files.

**The F-35B Lightning II waits here** ([`PhobosVehicles-F35B`](PhobosVehicles-F35B), since 28 December 2026), a part of D'thorga Vehicles rather than a mod: her vehicle,
loadout, parts bill, two researches, sale, Combat Extended armour, and her first weapons with their parts. All wait for pictures: her body and doors first, up to US$5 (the owner, 28 December 2026; piece `f35-s10.1`). When she has them, the same change must:

- move both folders into [`mods/PhobosVehicles`](../mods/PhobosVehicles/README.md), which loads them with no line to add;
- pin her two researches to a joint field in D'thorga Signals and Society's `JointFields.xml`, without which `check-research` fails;
- give her the vehicle trade tag's rows, her place in the raid lists and her sounds;
- move the stock lines of `Traders_Munitions.xml` into D'thorga Framework's `Traders_Tags.xml`, and give each weapon and part its row in `config/trade-stock.json`;
- copy the bomb case and seeker head pictures from D'thorga Patches under the names her weapons' Defs use;
- write her upgrade tree, whose nodes wait for what they change: her signature, sensors and engine cooling (slices `f35-s4` to `f35-s6`).

D'thorga Weather waited here on 5 December 2026, and is now in [`mods`](../mods/PhobosWeather/README.md).

D'thorga Chemistry waited here until 4 December 2026, and is now in [`mods`](../mods/PhobosChemistry/README.md).
