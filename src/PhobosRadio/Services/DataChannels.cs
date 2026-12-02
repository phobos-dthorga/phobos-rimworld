using System.Collections.Generic;
using Phobos.Radio.Physics;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Data crossing a station now: the channels it holds, whether some of it runs in the pauses between calls, and what it is, for the player.</summary>
public sealed record DataUse(int Channels, bool Pauses, string What, int Tick);

/// <summary>
/// The channels data holds at each station (Radio 0.150.0; docs/development/radio-data-links.md, DL7). It never asks the ledger for one: whoever moves
/// data reads what the calls have left (<see cref="DataRoomRule"/>) and notes here what it used, so calls are served exactly as if there were none.
/// <para>Cost: nothing while no data moves. While it does, every 250 ticks and for each satellite over a home: the net's own count, which is at most
/// a second old, and a few sums. Nothing is saved.</para>
/// </summary>
public static class DataChannels
{
    /// <summary>How long a note stands, in ticks: until whoever made it looks again, and a little over.</summary>
    const int StandsTicks = WorldObject_PhobosSatellite.LookTicks + 10;

    static readonly Dictionary<Thing, DataUse> uses = new();

    /// <summary>Starts the count again: at every look of the mover's, and at a new game.</summary>
    public static void Begin() => uses.Clear();

    /// <summary>The data crossing a station now, or null.</summary>
    public static DataUse? At(Thing station) =>
        uses.TryGetValue(station, out DataUse? use) && Find.TickManager.TicksGame - use.Tick is >= 0 and <= StandsTicks ? use : null;

    /// <summary>The width of one of a station's channels, in Hz.</summary>
    public static double WidthHz(Thing station) =>
        station.TryGetComp<CompRadio>() is { } radio ? BandDef.ChannelWidthHzOf(radio.Bands) : RadioRulesDef.Current.channelWidthHz;

    /// <summary>The room a station has with nobody calling: what its own channels allow, for saying what a pass could carry.</summary>
    public static DataRoom Empty(Thing station) =>
        DataRoomRule.Of(RadioMod.Settings.dataSpeed, Total(station), 0, 0, false, 0);

    static int Total(Thing station) =>
        station.TryGetComp<CompRadio>() is { } radio ? (int)RadioUpgrades.Figure(station, RadioUpgrades.Channels, radio.Props.channels) : 0;

    /// <summary>The room a station has for data now. <paramref name="besidesData"/> leaves out the data crossing it already, for asking about that data.</summary>
    public static DataRoom Now(Thing station, bool besidesData = false)
    {
        var choice = RadioMod.Settings.dataSpeed;
        if (choice == DataSpeedChoice.Fixed || station.MapHeld is not { } map) return Empty(station);
        StationChannels channels = RadioNet.For(map).ChannelsOf(station);
        double quietest = 0;
        foreach (KindLedger kind in channels.Kinds)
            if (kind.Held > 0) quietest = System.Math.Max(quietest, DataRoomRule.Quietest(kind.Served, kind.Shape));
        DataUse? data = besidesData ? null : At(station);
        return DataRoomRule.Of(choice, channels.Channels, channels.Calls, data?.Channels ?? 0, data?.Pauses ?? false, quietest);
    }

    /// <summary>Notes what a transfer uses of a station until the mover's next look.</summary>
    public static void Note(Thing station, double modemWidthHz, DataRoom room, string what)
    {
        int takes = DataRoomRule.Takes(RadioMod.Settings.dataSpeed, modemWidthHz, WidthHz(station), room);
        DataUse? before = At(station);
        uses[station] = new DataUse(takes + (before?.Channels ?? 0), room.Pauses || before is { Pauses: true }, before == null ? what : before.What + "\n" + what,
            Find.TickManager.TicksGame);
        string how = room.Pauses ? "pauses" : takes > 0 ? "channels" : "uncounted";
        if (Seen.Wants("radio.data-channels", station, how))
            Seen.Note("radio.data-channels", station, what, how, new[] { new KeyValuePair<string, double>("channels", takes), new KeyValuePair<string, double>("share", room.Share) });
    }
}
