using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Each settlement's own kit (life on the air RN32, Radio 0.77.0; docs/development/radio-life-on-the-air.md): the one answer to "does this
/// faction keep a radio, and which", read by every reach to a settlement (faction calls, doctors and mechanics, friends, neighbours, hostile
/// listeners, rare stations).
/// <para>Cost: nothing each tick. A faction kind's kit is picked once (the Defs never change in play) and each kind of set is made once, as
/// the one settlement radio was before.</para>
/// </summary>
public static class SettlementRadios
{
    private static readonly Dictionary<FactionDef, SettlementRadioKitDef?> kits = new();
    private static readonly Dictionary<ThingDef, Thing> units = new();

    /// <summary>The kit a faction kind's settlements keep, or null when no kit fits it (no radio).</summary>
    public static SettlementRadioKitDef? KitOf(FactionDef faction)
    {
        if (kits.TryGetValue(faction, out SettlementRadioKitDef? held)) return held;
        List<SettlementRadioKitDef> all = DefDatabase<SettlementRadioKitDef>.AllDefsListForReading;
        var choices = all.Select(kit => new SettlementKitChoice((int)kit.minTechLevel, (int)kit.maxTechLevel,
            kit.factions.Where(f => f != null).Select(f => f.defName).ToList())).ToList();
        int at = SettlementKitRule.Pick((int)faction.techLevel, faction.defName, choices);
        SettlementRadioKitDef? kit = at < 0 ? null : all[at];
        kits[faction] = kit;
        return kit;
    }

    /// <summary>Whether this faction's settlements keep a radio at all.</summary>
    public static bool HasRadio(Faction faction) => KitOf(faction.def)?.radio != null;

    /// <summary>A settlement's radio as the end of a search, on its tile, its site lifted by the tile's hills; null when it keeps none.</summary>
    public static RelayNode? EndOf(Settlement settlement)
    {
        if (settlement.Faction is not { } faction || KitOf(faction.def) is not { radio: { } set } kit || EndFor(set) is not { } end) return null;
        if (Seen.Wants("radio.settlement-kit", variant: kit.defName)) Seen.Note("radio.settlement-kit", null, faction.Name + ", " + settlement.LabelCap, kit.defName);
        return new RelayNode(end, settlement.Tile, settlement.LabelCap, settlement, SiteMetres: RelayNode.SiteOf(settlement.Tile));
    }

    /// <summary>A set of this kind as a far end standing nowhere: made once a kind.</summary>
    public static RadioEndpoint? EndFor(ThingDef set)
    {
        if (!units.TryGetValue(set, out Thing? unit)) units[set] = unit = ThingMaker.MakeThing(set);
        return unit.TryGetComp<CompRadio>() is { } radio ? RadioEndpoint.BuiltIn(unit, IntVec3.Zero, radio) : null;
    }
}
