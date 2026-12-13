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

    /// <summary>How long a station has sent data without a break, for the kettle: when it began and when it was last heard of. Never saved.</summary>
    static readonly Dictionary<Thing, (int From, int Last)> busy = new();
    /// <summary>A game hour of it [authored].</summary>
    const int KettleTicks = RimWorld.GenDate.TicksPerHour;

    /// <summary>Whether a station has sent data for so long that somebody has put a kettle on it (Radio 0.194.0; the owner, 4 Dec 2026: "Just something harmless and
    /// non-consequential beyond a mere mention"). A real set would not last minutes of it; here it costs nothing.</summary>
    public static bool KettleOn(Thing station) => At(station) != null && busy.TryGetValue(station, out var span) && Find.TickManager.TicksGame - span.From >= KettleTicks;

    /// <summary>Starts the count again: at every look of the mover's, and at a new game.</summary>
    public static void Begin()
    {
        uses.Clear();
        begunTick = Phobos.Framework.GameNow.Ticks(-1);
    }

    static int begunTick = -1;

    /// <summary>Starts the count again unless something already did at this tick (Radio 0.398.0): for what sends data at the mover's look after
    /// it, the telescopes and the recon cameras, so the second never clears the first's.</summary>
    public static void BeginLook()
    {
        if (Find.TickManager.TicksGame != begunTick) Begin();
    }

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
        // Radio 0.364.0: a radio somebody carries (a laptop desk's) keeps no station's ledger, so its own channels are all it has.
        if (choice == DataSpeedChoice.Fixed || station.MapHeld is not { } map || station.TryGetComp<CompRadio>() is { Props.isStation: false }) return Empty(station);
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
        int now = Find.TickManager.TicksGame;
        if (busy.Count > 64) busy.Clear();
        busy[station] = (busy.TryGetValue(station, out var span) && now - span.Last is >= 0 and <= StandsTicks ? span.From : now, now);
        uses[station] = new DataUse(takes + (before?.Channels ?? 0), room.Pauses || before is { Pauses: true }, before == null ? what : before.What + "\n" + what,
            Find.TickManager.TicksGame);
        string how = room.Pauses ? "pauses" : takes > 0 ? "channels" : "uncounted";
        if (Seen.Wants("radio.data-channels", station, how))
            Seen.Note("radio.data-channels", station, what, how, new[] { new KeyValuePair<string, double>("channels", takes), new KeyValuePair<string, double>("share", room.Share) });
    }
}
