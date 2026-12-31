using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Gases;

/// <summary>
/// The one door for every mod that reads or adds a gas. Existing gases and effects come first (the game's gas grid, Combat
/// Extended's smoke inhalation); the framework's own room gases carry what nothing else does. Nothing here mutates a pawn: consumers decide what breathed gas does.
/// </summary>
public static class PhobosGases
{
    /// <summary>Whether Combat Extended's smoke inhalation is the smoke signal right now.</summary>
    public static bool UsesCombatExtendedSmoke =>
        SignalRule.UseCombatExtendedSmoke(CombatExtendedSmoke.Active, CombatExtendedSmoke.InUse);

    /// <summary>Density of an existing gas at a cell, 0 to 1, from every carrier.</summary>
    public static float Density(IntVec3 cell, Map map, GasKind kind) => GasCarriers.Density(cell, map, kind);

    /// <summary>Concentration of a framework gas in the room at a cell, 0 to 1.</summary>
    public static float Concentration(IntVec3 cell, Map map, PhobosGasDef gas) =>
        MapComponent_PhobosRoomGases.For(map)?.Concentration(cell, gas) ?? 0f;

    /// <summary>
    /// What a spawned pawn breathes of an existing gas kind, 0 to 1. Smoke is Combat Extended's own inhalation severity while
    /// that runs (its masks included), otherwise the cell's density through the mask rule.
    /// </summary>
    public static float Breathed(Pawn pawn, GasKind kind)
    {
        if (!pawn.Spawned || pawn.Map == null) return 0f;
        if (kind == GasKind.Smoke)
        {
            // Combat Extended's smoke inhalation leaves insects out, so theirs is always the smoke at their cell (Framework 0.403.0).
            bool insect = BadAir.IsInsect(pawn);
            bool useCe = UsesCombatExtendedSmoke && !insect;
            float ceSeverity = useCe ? CombatExtendedSmoke.Severity(pawn) : 0f;
            float vanilla = useCe ? 0f : Density(pawn.Position, pawn.Map, kind);
            return SignalRule.BreathedSmoke(useCe, ceSeverity, vanilla, useCe || insect ? 1f : MaskFactor.Smoke(pawn));
        }
        return Density(pawn.Position, pawn.Map, kind) * MaskFactor.Filtered(pawn);
    }

    /// <summary>What a spawned pawn breathes of a framework gas, 0 to 1, through the gas's own mask rule.</summary>
    public static float Breathed(Pawn pawn, PhobosGasDef gas)
    {
        if (!pawn.Spawned || pawn.Map == null) return 0f;
        float concentration = Concentration(pawn.Position, pawn.Map, gas);
        return concentration <= 0f ? 0f : concentration * MaskFactor.For(pawn, gas.filteredByMask);
    }

    /// <summary>How enclosed a cell is, 0 open air to 1 a sealed roofed room.</summary>
    public static float Enclosure(IntVec3 cell, Map map)
    {
        bool roofed = cell.Roofed(map);
        if (!roofed) return 0f;
        Room? room = cell.GetRoom(map);
        bool outdoors = room == null || room.UsesOutdoorTemperature || room.PsychologicallyOutdoors;
        return EnclosureRule.Compute(true, outdoors, room?.OpenRoofCount ?? 0, room?.CellCount ?? 0, PhobosGasRulesDef.Current.enclosureRoofedButOutdoors);
    }

    /// <summary>Adds an existing gas kind at a cell through every carrier that takes it (the game's grid spreads it itself).</summary>
    public static void Add(IntVec3 cell, Map map, GasKind kind, float fraction) => GasCarriers.Add(cell, map, kind, fraction);

    /// <summary>Adds as much of an existing gas kind as fills this many cells, which flows on from the cell it is let out at (Framework 0.859.0).</summary>
    public static void AddCells(IntVec3 cell, Map map, GasKind kind, float cells) => GasCarriers.AddCells(cell, map, kind, cells);

    /// <summary>Adds a framework gas to the room at a cell. <paramref name="cells"/> is in cells of gas; a 20-cell room gains cells/20.</summary>
    public static void AddOwn(IntVec3 cell, Map map, PhobosGasDef gas, float cells) =>
        MapComponent_PhobosRoomGases.For(map)?.AddGas(cell, gas, cells);

    /// <summary>Where a consumer should read this gas from, under the owner's rule.</summary>
    public static GasSource Source(PhobosGasDef gas)
    {
        bool existing = gas.preferExisting != GasKind.None && ExistingPresent(gas.preferExisting);
        return SourceRule.Decide(existing, gas.alwaysOwn);
    }

    /// <summary>The gas fires fill a closed room with, or null: none is named, another mod's stands in for it, or the player has switched it off
    /// (Framework 0.1038.0, "Fires give off carbon monoxide"). It also stands for the air a room's fires have used up.</summary>
    public static PhobosGasDef? FromFires =>
        FrameworkMod.Settings.firesGiveCarbonMonoxide && PhobosGasRulesDef.Current.fireCarbonMonoxideGas is { } gas && Source(gas) == GasSource.Own ? gas : null;

    /// <summary>Whether an existing carrier or effect covers a gas kind in this game.</summary>
    public static bool ExistingPresent(GasKind kind)
    {
        switch (kind)
        {
            case GasKind.Smoke: return true;
            case GasKind.Toxic: return ModsConfig.BiotechActive;
            case GasKind.RotStink: return true;
            case GasKind.DeadlifeDust: return ModsConfig.AnomalyActive;
            default: return false;
        }
    }
}
