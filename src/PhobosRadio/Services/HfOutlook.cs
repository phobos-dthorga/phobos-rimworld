using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Why a faction that would talk cannot be called from here now (Radio 0.137.0).</summary>
public enum OutOfReach
{
    /// <summary>Its towns keep no radio.</summary>
    NoRadio,
    /// <summary>No station here works HF, and they are past VHF and every relay.</summary>
    NeedsHf,
    /// <summary>Morse would get through now, but no station here has a key.</summary>
    NeedsKey,
    /// <summary>Morse would get through now, and a station has a key, but this caller has no callsign yet.</summary>
    NeedsOperator,
    /// <summary>No band is open to them now; one opens within a day.</summary>
    OpensLater,
    /// <summary>Nothing carries so far from here within a day.</summary>
    TooFar,
}

/// <summary>
/// What the call menu says about a faction it cannot call (Radio 0.137.0; docs/development/radio-hf-planet.md): the reason, and when a band opens.
/// The opening is worked out by the one link budget at the hours ahead (<see cref="HfService.Ahead"/>), for the faction's nearest few towns and
/// the colony's strongest few antennas, so it is a good guess, not a promise: a farther town may answer sooner.
/// <para>Cost: nothing until a call menu opens; then, once a game hour a faction out of reach, at most <see cref="Towns"/> times
/// <see cref="Antennas"/> links at each of <see cref="DayTicks"/> over <see cref="StepTicks"/> hours ahead (a few milliseconds).</para>
/// </summary>
public static class HfOutlook
{
    /// <summary>How many of a faction's nearest towns and of the colony's strongest antennas are asked, and how far apart the hours are (agent
    /// defaults, for the cost).</summary>
    public const int Towns = 4, Antennas = 3, StepTicks = 2 * GenDate.TicksPerHour, DayTicks = GenDate.TicksPerDay;

    static readonly Phobos.Framework.Persistence.TickCache<(Map Map, Faction Faction), (OutOfReach Why, int InTicks)> kept = new(GenDate.TicksPerHour, 128);

    /// <summary>Why this faction cannot be called from this map now by this caller, and in how many ticks a band opens (0 unless it does later).</summary>
    public static (OutOfReach Why, int InTicks) WhyNot(Map map, Faction faction, Pawn? caller)
    {
        var key = (map, faction);
        if (!kept.TryGet(key, out var why))
        {
            why = Work(map, faction);
            kept.Set(key, why);
        }
        // The same hour's answer serves every caller: one with a callsign was already offered Morse, so for them it is not what is missing.
        return why.Why == OutOfReach.NeedsOperator && RadioMorse.Practised(caller) ? (OutOfReach.TooFar, 0) : why;
    }

    static (OutOfReach, int) Work(Map map, Faction faction)
    {
        if (!SettlementRadios.HasRadio(faction)) return (OutOfReach.NoRadio, 0);
        RadioRulesDef rules = RadioRulesDef.Current;
        List<RelayNode> ends = HfReach.HfEnds(FactionDoctors.CallEnds(map));
        if (ends.Count == 0) return (OutOfReach.NeedsHf, 0);
        if (RadioMorse.Mode is { } morse && HfReach.Best(ends, rules, f => f == faction, morse) != null)
        {
            bool keyed = HfReach.Best(ends.Where(end => RadioMorse.Can(end.End)).ToList(), rules, f => f == faction, morse) != null;
            return (keyed ? OutOfReach.NeedsOperator : OutOfReach.NeedsKey, 0);
        }
        var towns = Find.WorldObjects.Settlements.Where(town => town.Faction == faction && WorldPlaces.SameLayer(map.Tile, town.Tile) && town.Tile != map.Tile && SettlementRadios.HasHf(town))
            .OrderBy(town => WorldPlaces.TilesApart(map.Tile, town.Tile)).Take(Towns).Select(SettlementRadios.EndOf).Where(end => end != null).ToList();
        List<RelayNode> strongest = ends.OrderByDescending(Strength).Take(Antennas).ToList();
        for (int ahead = StepTicks; ahead <= DayTicks; ahead += StepTicks)
            if (HfService.Ahead(ahead, () => towns.Any(town => HfReach.LinkTo(strongest, town!, rules, null) is { InTouch: true })))
                return (OutOfReach.OpensLater, ahead);
        return (OutOfReach.TooFar, 0);
    }

    /// <summary>What an end sends on its best HF band, in dBm.</summary>
    static double Strength(RelayNode node)
    {
        double most = double.NegativeInfinity;
        foreach (BandDef band in node.End.Bands)
        {
            if (band.path != BandPath.Hf) continue;
            EndSide side = node.End.Side(band);
            most = System.Math.Max(most, side.TransmitPowerDbm + side.AntennaGainDbi - side.FeedLossDb);
        }
        return most;
    }
}
