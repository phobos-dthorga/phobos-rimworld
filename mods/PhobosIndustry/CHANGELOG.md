# D'thorga Industry changelog

Maintained from 20 December 2026. Draft entries record preparation, not Steam publication; nothing is published yet.

## [Unreleased]

## [0.3.0] - 2026-12-23 - Draft

The kinds of place a town will open on the world map (slice wi-s4.2; docs/development/world-industry-slice-4.md, piece 2), on the owner's go of 23 Dec
2026. Nothing opens one yet: the place itself comes next. The kinds, their figures and every text are agent-authored, held for the owner's review. Their
pictures are not in: they are being drawn, and the owner picks them. No setting is added, removed or given a new default. Needs D'thorga Framework
0.867.0.

### For modders

- **A PhobosPlaceKindDef adds a kind of place** in XML alone: the goods it works for, the ground it wants, how long that ground lasts, its smoke, its
  stages and what it leaves behind. The mine, farm, mill, salvage yard and abandoned place are in PlaceKinds.xml, which says what each field does.
- **PhobosIndustryPlaceRulesDef** holds the figures every place goes by, for a pack of Defs to tune.
- **A dev action, "Industry: what places would suit the selected tile"**, lists in the log what a tile gives and which kinds it would do for.

### Save compatibility

- Safe to update mid-game: nothing new is saved.

## [0.2.0] - 2026-12-22 - Draft

Pieces 4 to 6 of world industry's slice 3 (slice wi-s3.4, slice wi-s3.5 and slice wi-s3.6; docs/development/world-industry-slice-3.md), on the
owner's go for the slice of 20 Dec 2026 and their answers of 18 Dec 2026. With them slice wi-s3 is whole. The kinds of hall, their
figures and every text are agent-authored, held for the owner's review. Two settings are new, both under Towns act: Towns build halls (on)
and How busy towns are (Ordinary).

### Added

- **Towns build halls of their own.** Other people's towns save up and build a tannery, a foundry, a gunsmith or one of fourteen other
  halls inside their walls, where they have the makings and somebody near wants the goods. The town then offers more of them and wants
  more of what they are made from. A village has room for one hall, a town for two and a city for three.
- **Halls grow, slow down and close.** One that does well for three quadrums is made larger, up to twice. One short of its makings works
  at a part of its strength. One that has too little to work with, or sells hardly anything, for three quadrums is closed.
- **Every reason can be read.** The Ledger's Industry page shows a town's halls, why each opened, what it is at work on and what it would
  build but cannot, with the silver it is short. The world map gives one line for the town you select. The radio log and your colony's
  newspaper tell of halls in towns you have heard from.
- **Your gifts help a town build.** A quarter of a gift's worth goes to its works. When it could not have paid without you, its reason
  names your colony.
- **Two settings**: Towns build halls (on), and How busy towns are (Ordinary: one work in two years at most for each town). The setup
  wizard asks both.

### For modders

- **A PhobosHallKindDef adds a kind of hall** in XML alone: the goods it makes, the least town for it, and what it turns out and costs at each size.

### Save compatibility

- **Safe to add to a running colony, and safe to remove.** Without the mod the halls are gone, the deals that hung on them end as nobody's
  fault, and their towns take that quadrum as usual, so none falls on hard times for it.

## [0.1.1] - 2026-12-22 - Draft

The owner's pick of 22 Dec 2026: the mod's painted scene, made locally. No setting is new or changed.

### Changed

- **D'thorga Industry has its own picture in the mod list**: a brick foundry hall glowing at dusk.

### Save compatibility

- Safe to add to a running save, and safe to remove.

## [0.1.0] - 2026-12-20 - Draft

The mod's first version, slice wi-s3.0: its frame only (docs/development/world-industry-slice-3.md, "Its setup (piece 0)"). The owner
gave the go for world industry's slice 3 on 20 Dec 2026; the mod's name, its description line and its two hard dependencies are the
owner's answers of 17 Dec 2026 (docs/development/world-industry.md). Its README and Workshop page are agent-authored, held for the
owner's review.

### Added

- **A new mod for manufacturing, trade and enterprise across the world, begun.** This first version is its frame: it loads, says so
  in the log, and adds nothing to a colony yet. Towns' own halls come in the versions after it.

### Dependencies

- **Needs D'thorga Framework and D'thorga Signals and Society.**

### Save compatibility

- **Safe to add to a running colony, and safe to remove**: this version saves nothing.
