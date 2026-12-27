using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>
/// A faction as a station's calls list it (Radio 0.254.0): reached, with its <paramref name="Link"/> and the station that carries the call when it is
/// not the desk (<paramref name="Via"/>); or not, with <paramref name="Why"/>. <paramref name="Settlement"/> is the town the call reaches, or for one
/// out of reach the faction's nearest, where it has one. <paramref name="Refused"/> (Radio 0.265.0): reached, but this caller cannot call it now, and why.
/// </summary>
public sealed record CallRow(Faction Faction, Settlement? Settlement, FactionDoctorLink? Link, Thing? Via, string? Why, double Km, string? Refused = null)
{
    public bool Reached => Link != null;
    public bool Hostile => Faction.HostileTo(Faction.OfPlayer);
}

/// <summary>
/// Which factions a call from a station reaches, and why the rest are out of reach (Radio 0.254.0; docs/development/radio-menus-clear.md, MC8): read
/// once, for the station's "Call a faction..." menu and for the calls window alike, so the two never differ. A call goes out from the desk or a
/// station it passes calls to (Radio 0.250.1, MC11).
/// <para>Cost: one look per faction through the searches <see cref="RadioDiplomacy"/> already keeps a while; on a menu's opening, or once a
/// second while the calls window is open.</para>
/// </summary>
public static class CallBook
{
    /// <summary>Every faction the colony knows, as this desk would call it now.</summary>
    public static List<CallRow> AtDesk(Thing desk, Pawn? caller)
    {
        Map map = desk.Map;
        var rows = new List<CallRow>();
        var reached = new HashSet<Faction>();
        List<Thing> through = RadioRoutes.Carriers(desk);
        foreach (Faction faction in Find.FactionManager.AllFactionsVisibleInViewOrder)
        {
            if (faction.IsPlayer || RadioDiplomacy.RequestReach(map, faction, caller) is not { } best) continue;
            reached.Add(faction);
            if (RadioDiplomacy.RequestReachThrough(map, faction, caller, through) is not { } link)
            {
                string why = RadioRoutes.NotThrough(desk, best.Our!.Thing, RadioCallNeeds.FactionCall);
                rows.Add(new CallRow(faction, best.Settlement, null, null, why, WorldDistance.Km(map.Tile, best.Settlement.Tile)));
                continue;
            }
            Thing? via = link.Our?.Thing is { } station && station != desk ? station : null;
            rows.Add(new CallRow(faction, link.Settlement, link, via, null, WorldDistance.Km(map.Tile, link.Settlement.Tile)));
        }
        foreach (Faction faction in Unreached(map, reached))
        {
            Settlement? nearest = Nearest(map, faction);
            rows.Add(new CallRow(faction, nearest, null, null, WhyNot(map, faction, caller), nearest != null ? WorldDistance.Km(map.Tile, nearest.Tile) : 0.0));
        }
        return rows;
    }

    /// <summary>
    /// Every faction the colony knows, as this colonist would call it now on the go, from where they stand (Radio 0.265.0; MC8's hand-held way in,
    /// docs/development/radio-menus-clear.md): the hand-held's "Call a faction..." menu and the calls window opened from the hand-held both read it.
    /// A call goes out through a station their radio reaches (<see cref="RadioRoutes.OnTheGo(Pawn, CallNeeds, out Thing?, System.Func{Thing, List{Thing}, Thing?}?)"/>),
    /// from <paramref name="calling"/>: their own map, or the home a vehicle's radio reaches. <paramref name="Via"/> is the station that carries it.
    /// </summary>
    public static List<CallRow> OnTheGo(Pawn pawn, Map calling)
    {
        var rows = new List<CallRow>();
        var reached = new HashSet<Faction>();
        foreach (Faction faction in Find.FactionManager.AllFactionsVisibleInViewOrder)
        {
            if (faction.IsPlayer || RadioDiplomacy.RequestReach(calling, faction, pawn) is not { } best) continue;
            reached.Add(faction);
            double km = WorldDistance.Km(calling.Tile, best.Settlement.Tile);
            FactionDoctorLink? link = null;
            string? refused = RadioRoutes.OnTheGo(pawn, RadioCallNeeds.FactionCall, out Thing? carrier, (serving, able) =>
            {
                link = RadioDiplomacy.RequestReachThrough(calling, faction, pawn, able);
                return link?.Our?.Thing;
            });
            if (refused != null)
            {
                rows.Add(new CallRow(faction, best.Settlement, best, null, null, km, refused));
                continue;
            }
            if (link == null && best.Our?.Thing is { } only)
            {
                Thing from = RadioNet.For(calling).ServedBy(pawn) ?? RemoteReach.StationOf(pawn) ?? only;
                rows.Add(new CallRow(faction, best.Settlement, null, null, RadioRoutes.NotThrough(from, only, RadioCallNeeds.FactionCall), km));
                continue;
            }
            FactionDoctorLink used = link ?? best;
            rows.Add(new CallRow(faction, used.Settlement, used, carrier, null, WorldDistance.Km(calling.Tile, used.Settlement.Tile)));
        }
        foreach (Faction faction in Unreached(calling, reached))
        {
            Settlement? nearest = Nearest(calling, faction);
            rows.Add(new CallRow(faction, nearest, null, null, WhyNot(calling, faction, pawn), nearest != null ? WorldDistance.Km(calling.Tile, nearest.Tile) : 0.0));
        }
        return rows;
    }

    /// <summary>Has a colonist call a faction on the go, carrying on with their work: the hand-held's own call (Radio 0.135.0).</summary>
    public static void CallOnTheGo(Pawn pawn, Faction faction) => RadioCallsOnTheGo.Order(pawn, new FactionCallOnTheGo { faction = faction });

    /// <summary>The station that would carry a colonist's call on the go now, or null with the reason.</summary>
    public static Thing? CarrierOnTheGo(Pawn pawn, out string? refused)
    {
        refused = RadioRoutes.OnTheGo(pawn, RadioCallNeeds.FactionCall, out Thing? carrier);
        return carrier;
    }

    /// <summary>The factions a call list shows as out of reach: those who would talk and have a town, that no station reaches now. A hostile
    /// faction out of reach, or one with no town, is left out.</summary>
    public static IEnumerable<Faction> Unreached(Map map, HashSet<Faction> reached) =>
        Find.FactionManager.AllFactionsVisibleInViewOrder.Where(faction => !faction.IsPlayer && !faction.defeated && !reached.Contains(faction)
            && !faction.HostileTo(Faction.OfPlayer) && Find.WorldObjects.Settlements.Any(town => town.Faction == faction));

    /// <summary>Why no station of this map reaches a faction now, with what would help first: an antenna busy with somebody else's call, no radio,
    /// HF or a Morse key, a colonist with no callsign yet, a band that opens later, or plain distance.</summary>
    public static string WhyNot(Map map, Faction faction, Pawn? caller)
    {
        // Radio 0.558.0 (WL29): a cable leads to them, and only the hut at home is in its way.
        if (CableWays.WhyOut(map, faction) is { } cable) return cable;
        if (RadioDiplomacy.WaitsFor(map, faction, caller) is { } wait)
            return "PhobosRadioCall_WhyAntennaBusy".Translate(wait.Antenna.Named("ANTENNA"), wait.Who.LabelShort.Named("PAWN")).Resolve();
        (OutOfReach why, int inTicks) = HfOutlook.WhyNot(map, faction, caller);
        return why switch
        {
            OutOfReach.NoRadio => "PhobosRadioCall_WhyNoRadio".Translate().Resolve(),
            OutOfReach.NeedsHf => "PhobosRadioCall_WhyNeedsHf".Translate().Resolve(),
            OutOfReach.NeedsKey => "PhobosRadioCall_WhyNeedsKey".Translate().Resolve(),
            OutOfReach.NeedsOperator => "PhobosRadioCall_WhyNeedsOperator".Translate((caller?.LabelShort ?? "").Named("PAWN"),
                RadioRulesDef.Current.operatorCallsignHours.ToString("0").Named("HOURS")).Resolve(),
            OutOfReach.OpensLater => "PhobosRadioCall_WhyOpensLater".Translate(inTicks.ToStringTicksToPeriod().Named("TIME")).Resolve(),
            _ => "PhobosRadioCall_WhyTooFar".Translate().Resolve(),
        };
    }

    /// <summary>Sends a colonist to call a faction from a desk: the same job the desk's menu gives.</summary>
    public static void Call(Thing desk, Pawn pawn, Faction faction)
    {
        Job job = JobMaker.MakeJob(RadioDiplomacyDefOf.PhobosRadio_CallFaction, desk);
        job.commTarget = faction;
        pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
    }

    /// <summary>Why this colonist cannot call from this desk now, or null: the route's answer (Radio 0.135.0), the same a hand-held gets.</summary>
    public static string? Refusal(Thing desk, Pawn pawn) => RadioRoutes.AtDesk(pawn, desk, RadioCallNeeds.FactionCall);

    static Settlement? Nearest(Map map, Faction faction)
    {
        Settlement? best = null;
        float bestApart = float.MaxValue;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction != faction) continue;
            float apart = WorldPlaces.TilesApart(map.Tile, town.Tile);
            if (apart < bestApart) (best, bestApart) = (town, apart);
        }
        return best;
    }
}
