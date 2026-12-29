using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Notices;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio.Traffic;

/// <summary>How long one way of listening went on within one part of a day (<see cref="NetReadingRule.SlotTicks"/>).</summary>
public sealed class ListenedPart : IExposable
{
    public int slot, ticks;
    public string what = "";

    public void ExposeData()
    {
        Scribe_Values.Look(ref slot, "PhobosListened_Part");
        Scribe_Values.Look(ref ticks, "PhobosListened_Ticks");
        Scribe_Values.Look(ref what, "PhobosListened_What", "");
        what ??= "";
    }
}

/// <summary>
/// What the colony makes of how much others talk (Radio 0.610.0; docs/development/signals-intelligence-desk.md, SI28): each net's calls heard, counted against the hours somebody listened where
/// it could be heard, by the one rule (<see cref="NetReadingRule"/>). Calls count that a home's own ears made out as they went: a station, a listening post, the intercept desk. What a vehicle
/// or a satellite brings home later does not, as nobody can say how long either listened.
/// <para><b>Nothing is told while nothing changed.</b> A change is a line of one report a day; only a net that carries orders is told of at once, as a letter (the owner's card si-desk-sure).
/// Never what the calls say, and never that anybody comes: a side may call its people together for many reasons.</para>
/// <para>Cost: nothing ticks. A net is judged as one of its calls comes in, and all of them four times a day: a walk of the hours kept, a few hundred at most, for each. Saved: a line for each
/// way of listening and part of a day, a quadrum long, and a few numbers for each net.</para>
/// </summary>
public static class NetReadings
{
    static PhobosTrafficRulesDef Figures => PhobosTrafficRulesDef.Current;

    static string WayOf(BandDef band) => band.path == BandPath.Hf ? band.defName : NetReadingRule.Near;

    /// <summary>The words for what an ear on these bands listens to: each shortwave band by itself, and everything nearer as one.</summary>
    internal static List<string> WaysOf(IEnumerable<BandDef> bands) => bands.Select(WayOf).Distinct().ToList();

    // ---- Keeping the record ----

    /// <summary>Somebody listened in these ways for so many ticks up to now.</summary>
    internal static void Listened(GameComponent_PhobosIntercepts store, IEnumerable<string> ways, int ticks, int now)
    {
        int slot = NetReadingRule.SlotOf(now - 1);
        foreach (string way in ways)
        {
            ListenedPart? part = null;
            // The newest are last.
            for (int i = store.listened.Count - 1; i >= 0 && store.listened[i].slot >= slot && part == null; i--)
                if (store.listened[i].slot == slot && store.listened[i].what == way) part = store.listened[i];
            if (part == null) store.listened.Add(part = new ListenedPart { slot = slot, what = way });
            part.ticks = Math.Min(NetReadingRule.SlotTicks, part.ticks + ticks);
        }
    }

    /// <summary>A home's own ears made a call out: it counts once, however many homes and ears did.</summary>
    internal static void Counted(TrafficMessage message)
    {
        if (GameComponent_PhobosIntercepts.Current is not { } store || Intercepts.Of(Intercepts.NetOf(message)) is not { } net) return;
        net.Count(NetReadingRule.SlotOf(message.Tick), WayOf(message.Band));
        net.bandLast = message.Band.defName;
        Judge(store, net, Find.TickManager.TicksGame);
    }

    /// <summary>With each look of the ears: once a part of the day all nets are judged, what is too old goes, and once a day what changed is told.</summary>
    internal static void Look(GameComponent_PhobosIntercepts store, int now)
    {
        int slot = NetReadingRule.SlotOf(now);
        if (slot == store.judged) return;
        store.judged = slot;
        int kept = NetReadingRule.KeptFrom(now);
        store.listened.RemoveAll(part => part.slot < kept);
        foreach (HeardNet net in store.nets)
        {
            net.Trim(kept);
            Judge(store, net, now);
            // Radio 0.611.0: a town placed only since its orders were told of is looked at now.
            if (net.word == PhobosTrafficRulesDef.Orders && Unusual(net.told) && Unusual(Of(net).What)) Recon.ReconFollowUps.Consider(net.Net);
        }
        // Radio 0.613.0: once every side's orders have had their turn, a net new to the colony gets its one look.
        foreach (HeardNet net in store.nets) Recon.ReconFollowUps.ConsiderNew(net, now);
        if (slot % 4 == 0) Report(store);
    }

    /// <summary>For the dev action: these calls, sent within the last so many parts of days, as if every ear had been on every band all that time.</summary>
    internal static void Pretend(GameComponent_PhobosIntercepts store, IEnumerable<TrafficMessage> calls, IReadOnlyList<string> ways, int parts)
    {
        int now = Find.TickManager.TicksGame, slot = NetReadingRule.SlotOf(now);
        store.listened.RemoveAll(part => part.slot > slot - parts);
        for (int back = parts - 1; back >= 0; back--) Listened(store, ways, NetReadingRule.SlotTicks, (slot - back + 1) * NetReadingRule.SlotTicks);
        foreach (HeardNet net in store.nets) net.Trim(int.MaxValue);
        foreach (TrafficMessage message in calls) Intercepts.Of(Intercepts.NetOf(message))?.Count(NetReadingRule.SlotOf(message.Tick), WayOf(message.Band));
        store.judged = int.MinValue;
        Look(store, now);
        Report(store);
    }

    // ---- Reading it ----

    static IEnumerable<(int, string, int)> Parts(GameComponent_PhobosIntercepts store) => store.listened.Select(static part => (part.slot, part.what, part.ticks));

    /// <summary>The hours somebody listened where this net could be heard: in the last day, and before that.</summary>
    public static (double Recent, double Earlier) HoursFor(HeardNet net) => GameComponent_PhobosIntercepts.Current is { } store
        ? NetReadingRule.Hours(Parts(store), net.bands, net.Net, Find.TickManager.TicksGame) : (0.0, 0.0);

    /// <summary>A net's calls lately and before, with the hours listened.</summary>
    public static NetCounts CountsOf(HeardNet net)
    {
        int lately = NetReadingRule.RecentFrom(Find.TickManager.TicksGame), recent = 0, earlier = 0;
        for (int i = 0; i < net.slots.Count; i++)
            if (net.slots[i] >= lately) recent += net.counts[i];
            else earlier += net.counts[i];
        (double Recent, double Earlier) hours = HoursFor(net);
        return new NetCounts(recent, earlier, hours.Recent, hours.Earlier);
    }

    public static NetRead Of(HeardNet net) => NetReadingRule.Read(CountsOf(net));

    static bool CarriesOrders(string word) => Figures.tellAtOnce.Contains(word);

    /// <summary>Whether a side's orders were told of as busier than usual, or as never heard before, and still are: what a gathering sounds like, and much else.</summary>
    public static bool OrdersUnusual(Faction side) => GameComponent_PhobosIntercepts.Current is { } store && store.nets.Exists(net =>
        net.word == PhobosTrafficRulesDef.Orders && (net.faction == side.loadID || net.other == side.loadID) && Unusual(net.told) && Unusual(Of(net).What));

    static bool Unusual(NetReading what) => what is NetReading.Busy or NetReading.New;

    static void Judge(GameComponent_PhobosIntercepts store, HeardNet net, int now)
    {
        // An unknown station's coming and going is no news to anybody: it is told once somebody knows whose it is, and the desk's window shows it meanwhile.
        if (!Intercepts.Named(net.Net)) return;
        bool orders = CarriesOrders(net.word);
        NetCounts seen = CountsOf(net);
        NetRead read = NetReadingRule.Read(seen);
        NetTelling telling = NetReadingRule.Tell(read, net.told, orders, Figures.lineBelow, Figures.ordersBelow);
        if (telling == NetTelling.Nothing) return;
        if (telling == NetTelling.Settled)
        {
            net.told = NetReading.Usual;
            return;
        }
        // The same net is not told of twice within days: it keeps, and is told then if it still holds.
        if (net.toldTick > 0 && now - net.toldTick < Figures.tellAgainDays * GenDate.TicksPerDay) return;
        (net.told, net.toldTick) = (read.What, now);
        string line = Line(net, read, seen);
        RadioLog.Add(RadioLogKind.World, line);
        if (telling == NetTelling.AtOnce)
        {
            // Radio 0.611.0: where they come from, once that is placed, and which satellite looks at it, where one follows up what is heard.
            string from = StationPlaces.Sentence(net.Net), looks = Unusual(read.What) ? Recon.ReconFollowUps.Consider(net.Net) : "";
            PhobosNotices.Send(ListeningNotices.PhobosRadio_OrdersChanged, line, words: line + (from.Length > 0 ? "\n\n" + from : "") + (looks.Length > 0 ? " " + looks : "") + "\n\n"
                + (read.What == NetReading.Silent ? "PhobosRadioNetRead_OrdersSilentMeans" : "PhobosRadioNetRead_OrdersMeans")
                    .Translate(((float)Math.Max(0.01, read.Chance)).ToStringPercent().Named("CHANCE")).Resolve(), home: HomeWithLogs(store));
        }
        else store.lines.Add(line);
        if (Seen.Wants(orders ? "radio.orders-changed" : "radio.net-read", null, read.What.ToString()))
        {
            string which = read.What.ToString();
            var figures = new[]
            {
                new KeyValuePair<string, double>("calls", seen.Recent), new KeyValuePair<string, double>("due", read.Due), new KeyValuePair<string, double>("chance", read.Chance),
            };
            if (orders) Seen.Note("radio.orders-changed", null, line, which, figures);
            else Seen.Note("radio.net-read", null, line, which, figures);
        }
        if (net.word == PhobosTrafficRulesDef.Orders && Unusual(read.What)) PlanSigns.OrdersTold(net.Net);
    }

    static RimWorld.Planet.MapParent? HomeWithLogs(GameComponent_PhobosIntercepts store) => store.logs.Count > 0 ? store.logs[store.logs.Count - 1].home : null;

    /// <summary>What changed about a net, in one sentence.</summary>
    static string Line(HeardNet net, NetRead read, NetCounts seen)
    {
        NamedArgument name = Intercepts.NameOf(net).CapitalizeFirst().Named("NET"), calls = seen.Recent.Named("CALLS"), due = Due(read.Due).Named("USUAL");
        return (read.What switch
        {
            NetReading.New => "PhobosRadioNetRead_New".Translate(name, calls, Math.Round(seen.EarlierHours).ToString("0").Named("HOURS")),
            NetReading.Silent => "PhobosRadioNetRead_Silent".Translate(name, due),
            NetReading.Quiet => "PhobosRadioNetRead_Quiet".Translate(name, calls, due),
            _ => "PhobosRadioNetRead_Busy".Translate(name, calls, due),
        }).Resolve();
    }

    /// <summary>How many calls would be usual, as words need it.</summary>
    internal static string Due(double due) => due >= 9.5 ? due.ToString("0") : due.ToString("0.#");

    /// <summary>The day's one report, when anything changed.</summary>
    static void Report(GameComponent_PhobosIntercepts store)
    {
        if (store.lines.Count == 0) return;
        List<string> lines = store.lines;
        store.lines = new List<string>();
        PhobosNotices.Gathered(ListeningNotices.PhobosRadio_NetsChanged,
            lines.Count == 1 ? "PhobosRadioNetRead_HeadlineOne".Translate().Resolve() : "PhobosRadioNetRead_Headline".Translate(lines.Count.Named("COUNT")).Resolve(), lines, home: HomeWithLogs(store));
    }
}

/// <summary>What the listeners tell of.</summary>
[DefOf]
public static class ListeningNotices
{
    /// <summary>A net that carries orders is far busier than usual, new, or silent: at once.</summary>
    public static PhobosNoticeKindDef PhobosRadio_OrdersChanged = null!;
    /// <summary>The day's report of nets that changed.</summary>
    public static PhobosNoticeKindDef PhobosRadio_NetsChanged = null!;

    static ListeningNotices() => DefOfHelper.EnsureInitializedInCtor(typeof(ListeningNotices));
}
