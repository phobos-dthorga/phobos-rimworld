# Hand-off: our own merchants, slice 5 of trade stock (15 Dec 2026)

**Status (15 Dec 2026):** done: Framework 0.689.0 and Signals and Society 0.476.0, recorded in [the record](../world/trade-stock.md), "What slice 5 built". It asked for slice 5 of [our goods at the world's traders](../world/trade-stock.md): three merchants of our
own, which also sell the satellites. The owner asked for this hand-off (15 Dec 2026): "Create a handoff for another session to begin
Step #5, please, as this session has grown quite large."

From the phobos-rimworld session that built slices 1 to 4 (kit 1.245.0 to 1.251.0; Framework 0.688.0 with six other mods).

## Read this first (gotchas)

- **Read before starting**: `mods/AGENTS.md` ("Traders and stock": the eight tags, "every good writes a techLevel"),
  `external/phobos-modkit/rules/trade.md`, `external/phobos-modkit/rules/designs.md`, `external/phobos-modkit/rules/words.md` (labels
  players read) and [the record](../world/trade-stock.md) whole, especially "Merchants of our own" and "The owner's answers to the cards".
- **The owner's answers are settled; do not ask them again.** `ts-merchants`: **three** (radio dealer, medical supplier, parts trader).
  `ts-satellites`: **only our parts trader's ship** sells them. That was **not** the agent's lean (which added the game's exotic trade
  ships too): **no game trader gets a satellite line.**
- **The two cards may already be gone from `config/decisions.json`.** On 15 Dec 2026 the working tree held someone else's
  uncommitted edit removing them (with the am-* and ts-wet-paper cards). The answers above stand either way. **Leave that edit alone**
  (the shared rule: never take others' uncommitted work); if the cards are still in the committed file when you commit, remove them in
  your commit, as the rule says (acted on, removed in the same commit).
- **The stock lines live in two places now, not one.** Slice 4 put every tag line in
  `mods/PhobosFramework/Common/Patches/Phobos/Framework/Traders_Tags.xml`. The bug hunt of 14 Dec 2026 (`5f0fa6578`, Framework
  0.688.2) moved the lines naming Signals and Society's goods (jammers, the heavy amplifier, the three SAM missiles) to
  `mods/PhobosRadioFramework/Common/Patches/Traders_Stock.xml`, because the Framework alone logged an error for each missing name, and
  gave Medical's names in the exclusion list `MayRequire`. **The same trap waits for the merchants**: a merchant in the Framework may
  read our tags freely (a tag names no Def), but **any line naming a Def from another mod needs `MayRequire`, or lives in that mod.**
  The satellites are Signals and Society's (`PhobosRadio_*`), so the parts trader's satellite line must be one of those two.
- **The newest versions are Framework 0.688.2 and Signals and Society 0.475.2** (check `python scripts/release.py constants`; others
  may have moved them). A new merchant is new functionality: **the middle number goes up**. **Take a claim for each version before
  starting** (`python -m phobos_modkit claims take "D'thorga Framework 0.689.0" --by <your session>`), fetch before committing, release
  after.
- **No setting.** The record's agent default: buying puts nothing of the player's at risk. Run
  `python scripts/mod-settings.py changes --since <start commit>` before reporting done, and tell the owner if anything shows.
- **Never write "untested"** anywhere. Add rows to `docs/development/in-game-test-pass.md` for the owner (one per merchant: it arrives,
  and carries what the table says).
- **The hook blocks `python -` with stdin**: write a script file in the scratchpad and run it with `</dev/null`.

## What to build

| Merchant | Arrives as | Carries (in depth: more kinds and counts than the game's traders) |
| --- | --- | --- |
| **Radio dealer** | An outlander caravan, and a settlement trader at outlander towns | RadioGoods, Antennas, Computing; some CampGear |
| **Medical supplier** | An orbital ship, and an imperial caravan | Medical; LabChemicals |
| **Parts trader** | An outlander caravan, and an orbital ship | VehicleParts; LabChemicals; CampGear; **satellites, ship only** |

The tag names are in `mods/AGENTS.md` and the record's "Our trade tags" (the `DThorga_` prefix). Each merchant also needs silver and
the buy lines a trader of its kind would have (`StockGenerator_BuyTradeTag`, `BuyExpensiveSimple`); copy the shape of the game's own
kinds (`python scripts/query-defs.py` shows `Caravan_Outlander_BulkGoods`, `Orbital_Exotic`, `Empire_Caravan_TraderGeneral` as patched).

**Where they go (agent default, for you to confirm):** the TraderKindDefs in the Framework,
`mods/PhobosFramework/Common/Defs/Phobos/Framework/Traders_Merchants.xml`; the caravan and town patches beside the tag lines; the
satellite line in Signals and Society's `Traders_Stock.xml`. Our one existing TraderKindDef, the boat that calls
(`PhobosTrader_SeaCaller`, `mods/PhobosFramework/Mods/VehicleFramework/Common/Defs/Phobos/Framework/VehicleSystems/SeaCallers.xml`),
is a model of the Def's shape. Names: `DThorga`/`Phobos` defNames as the tags do; labels plain ("radio dealer", "medical supplier",
"parts trader"), checked with `words list`.

**How they arrive, read in RimWorld 1.7's code:**

- **Orbital ships** are drawn from every TraderKindDef with `<orbital>true</orbital>`, weighted by `commonality`. No other patch is
  needed. Set commonality below the game's own ships (theirs are 1; an agent figure such as 0.5 [A]), so ours do not crowd them out.
- **Caravans** come from a faction's `caravanTraderKinds`; **town traders** from `baseTraderKinds`. Patch the outlander factions
  (`OutlanderCivil`, `OutlanderRough`) for the radio dealer and parts trader; the empire (`Empire`, wrapped in a
  `PatchOperationConditional`, as slice 4 did for Royalty traders) for the medical supplier's caravan. **Other mods' factions are
  patched only when the owner asks** (card `ts-other-mods`).
- **Tech limits**: give each kind a `maxTechLevelBuy`/`Generate` fitting its arrival (the ships may reach Spacer; caravans
  Industrial, so the satellites stay off them anyway).
- **Our own traffic meets them for free**: road parties and radio trade calls draw from `caravanTraderKinds`, and `GoodsWanted`
  (coasters, town trucks) asks a kind's stock lines. Check nothing in `src/PhobosFramework/Trade/` assumes only the game's kinds (a
  `query-code` look at `GoodsWanted` and `RemoteTrader`).

## The table and the checks

- **`config/trade-stock.json`**: each tagged good's sellers gain the merchants that read its tag; **the 8 satellite rows**
  (including `PhobosRadio_SatelliteMissile`) change from `undecided` to the parts trader's ship. The tool reads sellers after patches,
  so `python -m phobos_modkit trade-stock list --root ../../..` (from `external/phobos-modkit/python`) shows whether each promise holds.
  The table has `requireTech: true`: every new good row needs a tech level.
- **Gate**: `python scripts/check-all.py && git commit ...` (never through a pipe). Its "trade stock", "Def check"
  (`rimworld-def-check`) and "products" steps are the ones this touches.
- **Changelog entries** in the same commit: Framework (players' "Added": three new traders; a For modders line naming the kinds) and
  Signals and Society (satellites from the parts trader's ship), with "Needs D'thorga Framework 0.689.0" where it applies.
- **Record**: update `trade-stock.md`'s status line and add "What slice 5 built", with agent choices labelled; update this file's
  status line and its index line in `docs/development/README.md`.

## One loose end, small

- **The kit's `rules/trade.md` says "About 45 more were reachable only by accident"**; the exact count, from the tool, was **33** (the
  record says 33). A one-word fix in phobos-modkit (its own commit, changelog entry and patch version, then the pin moved here), not in
  the submodule in place. The owner has been told; fix it if you are in the kit anyway.
