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

    /// <summary>Whether a faction keeps radio by itself: its raiders have them, and its towns, but for the odd one.</summary>
    public static bool KeepsRadio(Faction faction) => KitOf(faction.def)?.radio != null;

    /// <summary>Whether anybody in this faction has a radio to talk by: it keeps them, or (Radio 0.208.0) a town of theirs was given one.</summary>
    public static bool HasRadio(Faction faction) => KeepsRadio(faction) || TownRadios.GivenToAny(faction);

    /// <summary>The kit a town's radio is made by: its faction's, or the rules' for a town that was given a radio where its faction keeps none (Radio 0.208.0). Null for a town that has none.</summary>
    public static SettlementRadioKitDef? KitOf(Settlement town) =>
        town.Faction is not { } faction ? null : KitOf(faction.def) is { radio: not null } kit ? kit : TownRadios.WasGiven(town) ? PhobosTownRadioRulesDef.Only.givenKit : null;

    /// <summary>
    /// A settlement's radio as the end of a search, on its tile, its site lifted by the tile's hills; null when it has nothing to send on. Since Radio 0.199.0 each town has
    /// its own mix (<see cref="TownRadios"/>), so a faction that keeps radio may have towns that do not.
    /// </summary>
    public static RelayNode? EndOf(Settlement settlement)
    {
        if (settlement.Faction is not { } faction || KitOf(settlement) is not { radio: { } set } kit) return null;
        bool main = IsMain(settlement);
        if ((!main && TownRadios.MixOf(settlement, kit) is { } mine ? TownRadios.SetOf(settlement, mine, set) : EndFor(main ? kit.mainRadio! : set)) is not { } end) return null;
        if (main && Seen.Wants("radio.main-station", variant: kit.defName)) Seen.Note("radio.main-station", null, faction.Name + ", " + settlement.LabelCap, kit.defName);
        if (Seen.Wants("radio.settlement-kit", variant: kit.defName)) Seen.Note("radio.settlement-kit", null, faction.Name + ", " + settlement.LabelCap, kit.defName);
        return new RelayNode(end, settlement.Tile, settlement.LabelCap, settlement, SiteMetres: RelayNode.SiteOf(settlement.Tile));
    }

    /// <summary>Whether a settlement can answer at all: it has something to send on (Radio 0.199.0).</summary>
    public static bool Talks(Settlement settlement) => EndOf(settlement) != null;

    /// <summary>Whether a settlement can at least hear: a receiver is enough.</summary>
    public static bool Hears(Settlement settlement) =>
        Talks(settlement) || KitOf(settlement) is { radio: not null } kit && TownRadios.MixOf(settlement, kit) is { Working.Count: > 0 };

    /// <summary>Whether a settlement works HF.</summary>
    public static bool HasHf(Settlement settlement) => EndOf(settlement)?.End.Bands.Any(static band => band.path == BandPath.Hf) == true;

    /// <summary>Whether a settlement sends on a band that carries to the country around it, VHF and up.</summary>
    public static bool SendsNearby(Settlement settlement) => EndOf(settlement)?.End.Bands.Any(static band => band.path != BandPath.Hf) == true;

    /// <summary>Whether somebody in a settlement works satellites (Radio 0.199.0).</summary>
    public static bool WorksSatellites(Settlement settlement) => SendsNearby(settlement)
        && (IsMain(settlement) || KitOf(settlement) is { } kit && (TownRadios.MixOf(settlement, kit) is not { } mine || mine.Working.Exists(static part => part.satellites)));

    static readonly Dictionary<Thing, RadioEndpoint?> skyEnds = new();
    static readonly List<FeedSegment> NoFeedline = new();

    /// <summary>
    /// A settlement's radio for a call through a satellite (Radio 0.139.0; docs/development/radio-everywhere.md, RV4): the same set through the small
    /// beam its operator points at the sky (the rules' <see cref="RadioRulesDef.townSatelliteGainDbi"/>), since the mast's antenna looks along the
    /// ground. Null when nobody there works
    /// satellites. One end a kind of set, made once.
    /// </summary>
    public static RelayNode? EndTowardSky(Settlement settlement)
    {
        if (!WorksSatellites(settlement) || EndOf(settlement) is not { } ground) return null;
        Thing set = ground.End.Thing;
        if (!skyEnds.TryGetValue(set, out RadioEndpoint? sky))
        {
            if (ground.End.Thing.TryGetComp<CompRadio>() is { } radio)
            {
                float beam = RadioRulesDef.Current.townSatelliteGainDbi;
                var gains = new Dictionary<BandDef, float>();
                foreach (BandDef band in ground.End.Bands)
                    if (band.path != BandPath.Hf) gains[band] = System.Math.Max(beam, ground.End.GainOn(band));
                sky = new RadioEndpoint(ground.End.Thing, IntVec3.Zero, radio, gains.Keys.ToList(), ground.End.AntennaHeightMetres, beam, NoFeedline, ground.End.AntennaLabel)
                {
                    GainByBand = gains, SkyShape = SkyShape.Even, Circular = true, LooksUp = true,
                };
            }
            skyEnds[set] = sky;
        }
        return sky == null ? null : ground with { End = sky };
    }

    static readonly Phobos.Framework.Persistence.TickCache<string, Dictionary<Faction, int>> mains = new(GenDate.TicksPerHour, 1);

    /// <summary>The ID of a faction's main station (Radio 0.137.0): its oldest town still standing, the lowest ID (an agent's rule: the founding
    /// town). Worked out for every faction at once, in one walk over the settlements, and kept a game hour. -1 with no town.</summary>
    static int MainOf(Faction faction)
    {
        Dictionary<Faction, int> all = mains.Get("", static _ =>
        {
            var found = new Dictionary<Faction, int>();
            foreach (Settlement town in Find.WorldObjects.Settlements)
                if (town.Faction is { } owner && (!found.TryGetValue(owner, out int id) || town.ID < id)) found[owner] = town.ID;
            return found;
        });
        return all.TryGetValue(faction, out int main) ? main : -1;
    }

    /// <summary>Whether a settlement is its faction's main station, with a stronger set than its other towns.</summary>
    public static bool IsMain(Settlement settlement) =>
        settlement.Faction is { } faction && KitOf(faction.def)?.mainRadio != null && MainOf(faction) == settlement.ID;

    /// <summary>A set of this kind as a far end standing nowhere: made once a kind.</summary>
    public static RadioEndpoint? EndFor(ThingDef set)
    {
        if (!units.TryGetValue(set, out Thing? unit)) units[set] = unit = ThingMaker.MakeThing(set);
        return unit.TryGetComp<CompRadio>() is { } radio ? RadioEndpoint.BuiltIn(unit, IntVec3.Zero, radio) : null;
    }
}
