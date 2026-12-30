using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Traffic;

/// <summary>An ear that goes about: what carries it, where it is, how high, and how far its bearings may be off (0 for one that takes none).</summary>
public readonly record struct CarriedEar(Thing Carrier, PlanetTile Tile, Map? OnMap, double HeightMetres, double ErrorDegrees);

/// <summary>
/// Every ear the colony has, and what they hear (Radio 0.609.0; docs/development/signals-intelligence-files.md, SI3 and SI8: "Every ear writes the same file"). What goes over the air comes from
/// the ledger of traffic, whether anybody hears it from the one link sum on the very band it went on, with today's sky, noise and jamming, and what is heard is filed (<see cref="Intercepts"/>).
/// <list type="bullet">
/// <item><b>A home's station</b>, on VHF, UHF and the bands beside them, while somebody listens or its subpersona keeps watch.</item>
/// <item><b>An intercept desk</b> (Radio 0.610.0; <see cref="ListeningDesks"/>), on shortwave, while somebody sits at it; and any shortwave desk while a colonist scans the bands for fun. With a
/// direction-finding array at that home it takes bearings too (Radio 0.611.0).</item>
/// <item><b>A listening post</b> at a repeater mast, by its tall antenna or its long wire, whose word gets home by radio. Its receivers run by themselves, and take rough bearings
/// (Radio 0.611.0).</item>
/// <item><b>A vehicle or an aircraft with a direction-finding set or listening gear</b>: at home it writes to the home, away it keeps notes aboard until it is back.</item>
/// </list>
/// A satellite's listening payload hears what goes on as it passes over (<see cref="Recon.ReconPictures"/>), and its calls come down with its log.
/// <para>Every ear that takes a bearing gives its own, and a few of the colony's client towns add theirs to a shortwave call (Radio 0.611.0; SI10): crossed, they say where a station is
/// (<see cref="StationPlaces"/>).</para>
/// <para>It only listens. Nothing it hears changes when, how or whether anything happens, nothing here opens what is kept secret, and nobody is told of a call.</para>
/// <para>Since Radio 0.610.0 it also says how long each way of listening went on (<see cref="NetReadings"/>), which is what makes the number of calls heard mean anything.</para>
/// <para>Cost: every <see cref="LookTicks"/> ticks, a look at what was sent since the last, a few calls in a busy world; with any, one link sum for each of them and each ear. The way home from a
/// listening post is looked for once an hour.</para>
/// </summary>
public static class Ears
{
    public const int LookTicks = 250;

    /// <summary>The tick of each <see cref="LookTicks"/> they look at: beside the satellites' look (131) and direction finding's (125), never on the same tick.</summary>
    public const int LookAt = 53;

    /// <summary>A place that hears for one home, or for what carries it. <paramref name="Takes"/>: what it takes down, where that is not all; <paramref name="Ways"/>: how it is written in the
    /// record of hours, nothing for one that goes about.</summary>
    sealed record Ear(string Label, List<RelayNode> Nodes, bool NearOnly, MapParent? Home, Thing? Carrier, bool Listening, Pawn? Listener, PlanetTile Tile, double Error,
        System.Func<TrafficMessage, bool>? Takes = null, List<string>? Ways = null);

    static readonly List<Action<List<CarriedEar>>> carried = new();
    static readonly Dictionary<WorldObject_PhobosRelayMast, (int Until, MapParent? Home)> waysHome = new();
    static int last = -1;

    /// <summary>Adds a source of ears that go about (the vehicle part's), called once at start-up.</summary>
    public static void AddSource(Action<List<CarriedEar>> source) => carried.Add(source);

    internal static void Clear()
    {
        last = -1;
        passingAt = -1;
        waysHome.Clear();
        NumbersStations.Clear();
        PaperReadings.Clear();
        StationPlaces.Clear();
    }

    /// <summary>The look: what went over the air since the last one, heard by whoever can.</summary>
    internal static void Look(GameComponent_PhobosIntercepts store)
    {
        int now = Find.TickManager.TicksGame, from = last >= 0 && now - last <= 4 * LookTicks ? last : now - LookTicks;
        last = now;
        if (store.logs.Count > 0) Intercepts.BringHome(store);
        NetReadings.Look(store, now);
        List<Ear> ears = All(now);
        if (ears.Count == 0) return;
        // First the hours, then the calls heard in them.
        NetReadings.Listened(store, ears.Where(static ear => ear.Ways != null).SelectMany(static ear => ear.Ways!).Distinct(), now - from, now);
        foreach (TrafficMessage message in TrafficLedger.Between(from, now)) Hear(message, ears);
    }

    static List<Ear> All(int now)
    {
        var ears = new List<Ear>();
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            RadioWatchState watch = RadioWatch.Of(map);
            if (!watch.HasStation || !watch.AnyListening && watch.Operator == null) continue;
            bool array = DirectionFinding.ArrayOn(map) != null;
            List<RelayNode> ends = FactionDoctors.StationEnds(map);
            if (ends.Count > 0)
                ears.Add(new Ear("PhobosRadioIntercept_ByStation".Translate(map.Parent.LabelCap.Named("HOME")).Resolve(), ends, true, map.Parent, null, true, watch.Reached, map.Tile,
                    array ? DirectionFinding.ErrorDegrees : 0.0, Ways: new List<string> { NetReadingRule.Near }));
            foreach (ManningDesk desk in ListeningDesks.Manned(map, now))
                ears.Add(new Ear("PhobosRadioIntercept_ByDesk".Translate(map.Parent.LabelCap.Named("HOME")).Resolve(), desk.Nodes, false, map.Parent, null, true, desk.Who ?? watch.Reached, map.Tile,
                    array ? PhobosTrafficRulesDef.Current.deskBearingDegrees : 0.0, desk.Takes, new List<string> { desk.Covers }));
        }
        foreach (WorldObject_PhobosRelayMast mast in MastFittings.WithGenerators())
        {
            if (mast.Destroyed || !mast.ListeningRuns) continue;
            var nodes = new List<RelayNode>();
            if (mast.HasAerial(ListeningAerial.Tall) && MastListening.End(mast, ListeningAerial.Tall) is { } tall) nodes.Add(tall);
            if (mast.HasAerial(ListeningAerial.Wire) && MastListening.End(mast, ListeningAerial.Wire) is { } wire) nodes.Add(wire);
            if (nodes.Count == 0 || HomeOf(mast) is not { Map: { } home } place) continue;
            RadioWatchState watch = RadioWatch.Of(home);
            // Its long wire hears every shortwave band at once: its receivers run by themselves.
            ears.Add(new Ear(mast.LabelCap, nodes, false, place, null, watch.AnyListening || watch.Operator != null, watch.Reached, mast.Tile, PhobosTrafficRulesDef.Current.postBearingDegrees,
                Ways: NetReadings.WaysOf(nodes.SelectMany(static node => node.End.Bands))));
        }
        if (carried.Count == 0 || SettlementRadios.EndFor(RelayDefOf.PhobosRadio_ListeningCarriedUnit) is not { } set) return ears;
        var about = new List<CarriedEar>();
        foreach (Action<List<CarriedEar>> source in carried) source(about);
        foreach (CarriedEar one in about)
        {
            // Its own height stands in for the unit's mast.
            var node = new RelayNode(set, one.Tile, one.Carrier.LabelCap, one.Carrier, SiteMetres: RelayNode.SiteOf(one.Tile) + one.HeightMetres - set.AntennaHeightMetres);
            ears.Add(new Ear(one.Carrier.LabelCap, new List<RelayNode> { node }, true, one.OnMap is { IsPlayerHome: true } map ? map.Parent : null, one.Carrier, false, null, one.Tile, one.ErrorDegrees));
        }
        return ears;
    }

    /// <summary>The home a listening post's word gets to by radio, looked for once an hour; null while none can be reached.</summary>
    static MapParent? HomeOf(WorldObject_PhobosRelayMast mast)
    {
        int now = Find.TickManager.TicksGame;
        if (waysHome.TryGetValue(mast, out (int Until, MapParent? Home) known) && now < known.Until && known.Home is not { Destroyed: true }) return known.Home;
        MapParent? home = null;
        if (mast.Node() is { } node)
            foreach (Map map in Find.Maps)
                if (map.IsPlayerHome && TownEars.CarriesHome(FactionDoctors.CallEnds(map), new[] { node }, (mast, "PhobosRadioMastListening")))
                {
                    home = map.Parent;
                    break;
                }
        if (waysHome.Count > 50) waysHome.Clear();
        waysHome[mast] = (now + GenDate.TicksPerHour, home);
        return home;
    }

    /// <summary>One message and every ear: each home files it once, by whichever of its ears made it out best, and what is away keeps its own note.</summary>
    static void Hear(TrafficMessage message, List<Ear> ears)
    {
        // The colony's own calls are nobody's secret here.
        if (message.Sender.Faction == Faction.OfPlayer.loadID) return;
        if (message.Kind.readsPaper)
        {
            HearPaper(message, ears);
            return;
        }
        bool steady = false;
        foreach (IGrouping<object, (Ear Ear, double Margin)> place in ears.Select(ear => (Ear: ear, Margin: Margin(message, ear))).Where(static one => !double.IsNegativeInfinity(one.Margin))
                     .GroupBy(static one => (object?)one.Ear.Home ?? one.Ear.Carrier!))
        {
            List<(Ear Ear, double Margin)> all = place.ToList();
            (Ear best, double margin) = all[InterceptRule.Best(all.ConvertAll(static one => one.Margin))];
            // The operator writes beside the call the bearing of the ear that made it out best, of those that take one, and then every other place's (Radio 0.611.0).
            List<EarBearing> bearings = all.Where(one => one.Ear.Error > 0.0 && one.Ear.Tile != message.From.Tile && WorldPlaces.SameLayer(one.Ear.Tile, message.From.Tile))
                .OrderByDescending(static one => one.Margin).Select(one => Bear(message, one.Ear.Tile, one.Ear.Error)).ToList();
            if (best.Home?.Map is { } at) bearings.AddRange(StationPlaces.FromClients(message, at));
            EarBearing? first = bearings.Count > 0 ? bearings[0] : null;
            Pawn? listener = all.Select(static one => one.Ear.Listener).FirstOrDefault(static pawn => pawn != null);
            HeardCall call = Intercepts.Take(message, margin, best.Label, first?.ear ?? best.Tile, all.Exists(static one => one.Ear.Listening), first?.bearing ?? 0f, first?.error ?? 0f);
            if (bearings.Count > 1) call.others = bearings.GetRange(1, bearings.Count - 1);
            Intercepts.File(call, best.Home, best.Carrier, listener);
            if (bearings.Count > 1 && Seen.Wants("radio.call-crossed", null, Case(message, bearings))) NoteCrossed(message, bearings);
            steady |= best.Home != null && all.Exists(static one => one.Ear.Ways != null);
            foreach ((Ear ear, double _) in all)
                if (ear.Listener?.jobs?.curDriver is JobDriver_PhobosScanBands { ListeningAt: not null } scans && ear.Takes != null) scans.Heard();
            // Their talk made out gives them away, as it does near a home (RN30): whose they are, and never when they come.
            if (message.Sender.Sort == TrafficEnd.Column && best.Home != null && listener != null && RaidColumns.NameKnown(message.Sender.Number) && Seen.Wants("radio.raid-column-heard", listener))
                Seen.Note("radio.raid-column-heard", listener, message.Sender.Name + " by " + best.Label, null, new[] { new KeyValuePair<string, double>("marginDb", margin) });
        }
        if (steady) NetReadings.Counted(message);
    }

    /// <summary>
    /// A town's front page read out (Radio 0.617.0, SI5): a home has it once somebody there listens, or its subpersona does, and an ear of theirs makes it out. It is meant to be heard, so no log is kept
    /// of it, no bearing taken and no net counted.
    /// </summary>
    static void HearPaper(TrafficMessage message, List<Ear> ears)
    {
        if (TrafficLedger.TownOf(message.Sender.Number) is not { } town) return;
        foreach (IGrouping<MapParent, Ear> home in ears.Where(static ear => ear.Home != null && ear.Listening).GroupBy(static ear => ear.Home!))
            if (home.Any(ear => !double.IsNegativeInfinity(Margin(message, ear)))) TownPapers.Heard(town, home.Key);
    }

    /// <summary>A bearing on a message from a place, off by as much as its set is, the same for the same call however often it is asked.</summary>
    internal static EarBearing Bear(TrafficMessage message, PlanetTile from, double error) => new()
    {
        ear = from, error = (float)error,
        bearing = (float)BearingRule.Read(SpacePath.Heading(from, message.From.Tile), error, 2.0 * TrafficRule.Share((uint)message.Tick, (uint)Gen.HashCombineInt(from.tileId, message.Sender.Number)) - 1.0),
    };

    /// <summary>Whether somebody else's station makes a message out, by the same sum.</summary>
    internal static bool MakesOut(TrafficMessage message, RelayNode node) => node.End.Bands.Contains(message.Band)
        && LinkBudgetService.EvaluateOnBand(message.From, node, message.Band, RadioRulesDef.Current, PhobosTrafficRulesDef.Current.leastMetres) is { } link
        && NetworkRule.MadeOut(RadioRulesDef.Current.MarginBands.Classify(link.Budget.Forward.MarginDb));

    /// <summary>How a call was crossed: with a client town's help, by two or more of ours on shortwave, or on the bands beside it.</summary>
    static string Case(TrafficMessage message, List<EarBearing> bearings) => bearings.Exists(static one => one.error == PhobosTrafficRulesDef.Current.clientBearingDegrees) ? "client town"
        : message.Band.path == BandPath.Hf ? "shortwave" : "near";

    static void NoteCrossed(TrafficMessage message, List<EarBearing> bearings)
    {
        string which = Case(message, bearings), who = message.Sender.Name + " on " + message.Band.defName;
        Seen.Note("radio.call-crossed", null, who, which, new[] { new KeyValuePair<string, double>("bearings", bearings.Count) });
    }

    /// <summary>How well this ear makes the message out, in dB to spare; minus infinity where it does not follow it.</summary>
    static double Margin(TrafficMessage message, Ear ear)
    {
        double best = double.NegativeInfinity;
        if (ear.NearOnly && message.Band.path == BandPath.Hf || ear.Takes != null && !ear.Takes(message)) return best;
        RadioRulesDef rules = RadioRulesDef.Current;
        foreach (RelayNode node in ear.Nodes)
            if (LinkBudgetService.EvaluateOnBand(message.From, node, message.Band, rules, PhobosTrafficRulesDef.Current.leastMetres) is { } link
                && link.Budget.Forward.MarginDb is var margin && margin > best && NetworkRule.MadeOut(rules.MarginBands.Classify(margin))) best = margin;
        return best;
    }

    /// <summary>For the dev action: every ear there is now and what of these messages it follows, as text. Files nothing.</summary>
    internal static string Describe(List<TrafficMessage> messages)
    {
        List<Ear> ears = All(Find.TickManager.TicksGame);
        var text = new System.Text.StringBuilder();
        text.Append(ears.Count).AppendLine(" ears now.");
        foreach (Ear ear in ears)
        {
            List<double> margins = messages.Select(message => Margin(message, ear)).Where(static margin => !double.IsNegativeInfinity(margin)).ToList();
            text.Append("  ").Append(ear.Label).Append(": follows ").Append(margins.Count).Append(" of ").Append(messages.Count).Append(" messages")
                .Append(margins.Count > 0 ? ", the best with " + margins.Max().ToString("0") + " dB to spare" : "").Append(ear.Listening ? ", somebody listens" : "")
                .Append(ear.Error > 0.0 ? ", takes bearings within " + ear.Error.ToString("0.#") + " degrees" : "").AppendLine(".");
        }
        return text.ToString();
    }

    // ---- From orbit ----

    static List<TrafficMessage> passing = new();
    static int passingAt = -1;

    /// <summary>What went over the air while a satellite had a place in view, up to now: worked out once for all it passes in one look.</summary>
    internal static List<TrafficMessage> InPass()
    {
        int now = Find.TickManager.TicksGame;
        if (passingAt == now) return passing;
        passingAt = now;
        passing = TrafficLedger.Between(now - PhobosTrafficRulesDef.Current.satellitePassTicks, now);
        // A front page read out is no intercept: a satellite keeps no log of it.
        passing.RemoveAll(static message => message.Kind.readsPaper);
        return passing;
    }
}
