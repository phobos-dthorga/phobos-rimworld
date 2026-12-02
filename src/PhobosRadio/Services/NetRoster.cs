using System;
using System.Collections.Generic;
using Phobos.Radio.Physics;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Where a radio stands with a station: the Net tab's three lists.</summary>
public enum NetPlace
{
    /// <summary>On one of this station's channels.</summary>
    OnChannel,
    /// <summary>Heard well enough, with no channel here: standing by, waiting for a free one, or on another station.</summary>
    InReach,
    /// <summary>Too weak for a channel, or no contact at all.</summary>
    OutOfReach,
}

/// <summary>One radio as the Net tab lists it. <paramref name="Channel"/> counts from 0, or is -1; <paramref name="ServedBy"/> is the other
/// station it is on, if any; <paramref name="BestHere"/> is false wherever the map has one station only, as it says nothing there.</summary>
public sealed record NetRow(LinkEvaluation Link, Thing Radio, Pawn? Holder, string Name, NetPlace Place, int Channel, bool BestHere,
    bool Busy, bool StandingBy, bool WaitsForOperator, Thing? ServedBy)
{
    /// <summary>What to draw for it: whoever has it, or the thing itself (a turret's own radio).</summary>
    public Thing Shown => Holder ?? Radio;
}

/// <summary>One use of a station's channels: its kind (null for a free channel), the channels it takes from <paramref name="Start"/> (counting
/// from 0), how many radios and calls share it of the <paramref name="Turns"/> that can, and those of them that are radios.</summary>
public sealed record NetUse(ChannelKindDef? Kind, int Start, int Width, int Sharing, int Turns, IReadOnlyList<NetRow> Radios)
{
    /// <summary>What crosses it, for data (Radio 0.150.0), which no radio of the colony's holds; or null.</summary>
    public string? Carries { get; init; }
}

/// <summary>A station's net as the Net tab shows it: the channels one use at a time, every radio in the tab's order, how many radios have
/// each outcome (by <see cref="LinkOutcome"/>) and how many are in each list (by <see cref="NetPlace"/>).</summary>
public sealed record NetPage(bool Works, StationChannels Channels, IReadOnlyList<NetUse> Uses, IReadOnlyList<NetRow> Rows, int[] Outcomes, int[] Places);

/// <summary>
/// What the station's Net tab shows, gathered here so the tab only reads (Radio 0.143.0; docs/development/radio-visuals.md, "The Net tab's new
/// look"): every radio against this station, sorted so that those in touch come first, and the station's channels one use at a time.
/// <para>Cost: nothing while no Net tab is open. While one is, the page is put together again only after the net's own recompute (about once
/// a second): one pass over the links it already worked out, and a sort. It works out no link of its own.</para>
/// </summary>
public static class NetRoster
{
    private static Thing? pageOf;
    private static RadioNet? pageNet;
    private static int pageVersion = -1;
    private static NetPage? page;

    /// <summary>Forgets what was kept, at a new game or a load.</summary>
    public static void Clear()
    {
        pageOf = null;
        pageNet = null;
        page = null;
        pageVersion = -1;
    }

    /// <summary>The station's page, as of the net's last recompute.</summary>
    public static NetPage Of(Thing station, RadioNet net)
    {
        int version = net.Version;
        if (page != null && pageOf == station && pageNet == net && pageVersion == version) return page;
        pageOf = station;
        pageNet = net;
        pageVersion = version;
        return page = Gather(station, net);
    }

    private static NetPage Gather(Thing station, RadioNet net)
    {
        IReadOnlyList<LinkEvaluation> pairs = net.PairsFor(station);
        bool several = net.Stations.Count > 1;
        var rows = new List<NetRow>(pairs.Count);
        var outcomes = new int[Enum.GetValues<LinkOutcome>().Length];
        var places = new int[Enum.GetValues<NetPlace>().Length];
        foreach (LinkEvaluation link in pairs)
        {
            NetRow row = RowOf(link, station, net, several);
            rows.Add(row);
            outcomes[(int)link.Outcome]++;
            places[(int)row.Place]++;
        }
        rows.Sort(Compare);
        StationChannels channels = net.ChannelsOf(station);
        return new NetPage(RadioFlare.Works(station), channels, UsesOf(channels, rows), rows, outcomes, places);
    }

    private static NetRow RowOf(LinkEvaluation link, Thing station, RadioNet net, bool several)
    {
        Thing radio = link.A.Thing;
        Pawn? holder = CompRadio.HolderOf(radio);
        int channel = net.ChannelOf(station, radio);
        bool onHere = channel >= 0;
        NetPlace place = onHere ? NetPlace.OnChannel : link.InTouch ? NetPlace.InReach : NetPlace.OutOfReach;
        bool best = several && holder != null && net.TryGetBest(holder, out LinkEvaluation? found) && found != null && found.B.Thing == station;
        Thing? servedBy = !onHere && holder != null ? net.ServedBy(holder) : null;
        return new NetRow(link, radio, holder, holder?.LabelShortCap ?? radio.LabelCap, place, channel, best,
            Busy: !onHere && holder != null && net.IsBusy(holder),
            StandingBy: !onHere && holder != null && net.IsStandingBy(holder),
            WaitsForOperator: onHere && radio is Pawn vehicle && net.WaitsForOperator(vehicle),
            ServedBy: servedBy == station ? null : servedBy);
    }

    /// <summary>By name within an outcome, never by the margin: it changes with every step, and rows would swap places under the pointer.</summary>
    private static int Compare(NetRow a, NetRow b)
    {
        int order = a.Place.CompareTo(b.Place);
        if (order == 0) order = b.Link.Outcome.CompareTo(a.Link.Outcome);
        if (order == 0) order = string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
        return order != 0 ? order : a.Radio.thingIDNumber.CompareTo(b.Radio.thingIDNumber);
    }

    private static List<NetUse> UsesOf(StationChannels channels, List<NetRow> rows)
    {
        var uses = new List<NetUse>();
        foreach (KindLedger ledger in channels.Kinds)
            foreach (ChannelUse use in Physics.Channels.UsesOf(ledger.Served, ledger.Shape, ledger.Start))
                uses.Add(new NetUse(ledger.Kind, use.Start, use.Width, use.Sharing, use.Turns, rows.FindAll(row => row.Channel == use.Start)));
        // Radio 0.150.0: data has channels its calls leave, after theirs.
        if (channels.Data is { } data && channels.InUse > channels.Calls && ChannelKindDef.Data is { } kind)
            uses.Add(new NetUse(kind, channels.Calls, channels.InUse - channels.Calls, 1, 1, Array.Empty<NetRow>()) { Carries = data.What });
        for (int free = channels.InUse; free < channels.Channels; free++)
            uses.Add(new NetUse(null, free, 1, 0, 0, Array.Empty<NetRow>()));
        return uses;
    }

    /// <summary>Whether this radio is taking its turn on its channel now.</summary>
    public static bool Speaking(Thing station, RadioNet net, NetRow row) => row.Channel >= 0 && net.RadioKeyed(station, row.Radio);

    /// <summary>What the station's own S-meter shows for a radio: the level arriving here, whichever direction limits the link.</summary>
    public static SReading Meter(LinkEvaluation link) => SMeter.Read(link.Budget.Forward.ReceivedDbm, link.Band.centreMHz);
}
