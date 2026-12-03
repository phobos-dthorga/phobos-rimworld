using System.Collections.Generic;
using Phobos.Radio.Physics;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Why a link carries no data one way, for the player's words.</summary>
public enum NoData
{
    /// <summary>It carries data.</summary>
    None,
    /// <summary>The first end only passes calls on.</summary>
    FirstPassesOn,
    /// <summary>The second end only passes calls on.</summary>
    SecondPassesOn,
    /// <summary>The first end has no modem that works on this band.</summary>
    FirstHasNone,
    /// <summary>The second end has none.</summary>
    SecondHasNone,
    /// <summary>Both have modems, but none in common.</summary>
    NoneShared,
    /// <summary>They share one, but the signal is too weak for it one way or the other.</summary>
    TooWeak,
}

/// <summary>One direction of a data link: its speed in bits a second, the modem that gives it, and the most its channel could carry.</summary>
public readonly record struct DataWay(double Bps, ModeDef? Modem, double LimitBps);

/// <summary>What a link carries as data, each way, and why not when it carries none.</summary>
public sealed record DataLink(DataWay Forward, DataWay Reverse, NoData Why)
{
    public bool Any => Forward.Bps > 0 || Reverse.Bps > 0;
}

/// <summary>
/// The speed of a link as data (Radio 0.142.0; docs/development/radio-data-links.md, DL1 and DL8): which modems both ends have, and how fast the best of
/// them runs each way by the player's chosen rule. The path, the antennas and the noise are the link's own, already worked out; only the width and
/// the need differ, so nothing is walked again (<see cref="OtherMode.SnrDb"/>). A transfer's far end answers for each piece, so the other way must
/// close too. Cost: a few logarithms for each modem shared, once for each link a window shows, and nothing otherwise.
/// </summary>
public static class RadioData
{
    static List<ModeDef>? upgradeModems;

    /// <summary>Every modem an upgrade can give a station: those whose Def names an upgrade figure. Read once.</summary>
    static List<ModeDef> UpgradeModems
    {
        get
        {
            if (upgradeModems != null) return upgradeModems;
            upgradeModems = new List<ModeDef>();
            foreach (ModeDef mode in DefDatabase<ModeDef>.AllDefsListForReading)
                if (mode.modem is { } modem && !modem.upgradeFigure.NullOrEmpty()) upgradeModems.Add(mode);
            return upgradeModems;
        }
    }

    /// <summary>
    /// An end's modems on a band: its mode's basic one, those built in, those its upgrades add, and weak-signal digital when it can send it now. On HF
    /// only those that fit one of its 3 kHz channels.
    /// </summary>
    public static List<ModeDef> ModemsOf(RadioEndpoint end, BandDef band)
    {
        var found = new List<ModeDef>();
        CompProperties_Radio props = end.Radio.Props;
        if (props.relayOnly) return found;
        void Add(ModeDef? mode)
        {
            if (mode?.modem == null || found.Contains(mode)) return;
            if (band.path == BandPath.Hf && mode.bandwidthHz > band.ChannelWidthHz) return;
            found.Add(mode);
        }
        if (end.Mode.modem != null) Add(end.Mode);
        Add(end.Mode.basicModem);
        foreach (ModeDef mode in props.modems) Add(mode);
        if (props.isStation)
            foreach (ModeDef mode in UpgradeModems)
                if (RadioUpgrades.Figure(end.Thing, mode.modem!.upgradeFigure!, 0f) >= 1f) Add(mode);
        if (RadioDigital.Mode is { } weak && !found.Contains(weak) && RadioDigital.Can(end)) Add(weak);
        return found;
    }

    /// <summary>Whether an end has a modem faster than the basic one every FM radio carries: what a picture or a file needs.</summary>
    public static bool HasFastModem(RadioEndpoint end)
    {
        foreach (ModeDef mode in end.Radio.Props.modems) if (mode.modem != null) return true;
        if (!end.Radio.Props.isStation) return false;
        foreach (ModeDef mode in UpgradeModems) if (RadioUpgrades.Figure(end.Thing, mode.modem!.upgradeFigure!, 0f) >= 1f) return true;
        return false;
    }

    /// <summary>What a link carries as data now, by the player's rule; kept on the link until that rule changes.</summary>
    public static DataLink Of(LinkEvaluation link)
    {
        DataSpeedChoice choice = RadioMod.Settings.dataSpeed;
        if (link.Data is { } held && link.DataBy == choice) return held;
        DataLink made = Work(link, choice);
        link.Data = made;
        link.DataBy = choice;
        if (made.Any && Seen.Wants("radio.data-speed", link.A.Thing, choice.ToString()))
            Seen.Note("radio.data-speed", link.A.Thing, link.A.AntennaLabel + " to " + link.B.AntennaLabel + ", " + (made.Forward.Modem?.label ?? "none"), choice.ToString(),
                new[]
                {
                    new KeyValuePair<string, double>("sendingBps", made.Forward.Bps),
                    new KeyValuePair<string, double>("receivingBps", made.Reverse.Bps),
                });
        return made;
    }

    static DataLink Work(LinkEvaluation link, DataSpeedChoice choice)
    {
        var nothing = new DataWay(0, null, 0);
        if (link.A.Radio.Props.relayOnly) return new DataLink(nothing, nothing, NoData.FirstPassesOn);
        if (link.B.Radio.Props.relayOnly) return new DataLink(nothing, nothing, NoData.SecondPassesOn);
        List<ModeDef> first = ModemsOf(link.A, link.Band), second = ModemsOf(link.B, link.Band);
        if (first.Count == 0) return new DataLink(nothing, nothing, NoData.FirstHasNone);
        if (second.Count == 0) return new DataLink(nothing, nothing, NoData.SecondHasNone);
        DataWay forward = nothing, reverse = nothing;
        bool shared = false;
        foreach (ModeDef mode in first)
        {
            if (!second.Contains(mode)) continue;
            shared = true;
            ModemFigures modem = mode.modem!.Figures(mode);
            // What each end needs more in this mode (an unsynced clock) is as good as that much less signal.
            double there = SnrIn(link, link.Budget.Forward, mode) - RadioDigital.NeedShiftDb(link.B, mode);
            double back = SnrIn(link, link.Budget.Reverse, mode) - RadioDigital.NeedShiftDb(link.A, mode);
            double sends = DataSpeed.AcknowledgedBps(modem, there, back, choice), hears = DataSpeed.AcknowledgedBps(modem, back, there, choice);
            if (sends > forward.Bps) forward = new DataWay(sends, mode, DataSpeed.LimitBps(mode.bandwidthHz, there));
            if (hears > reverse.Bps) reverse = new DataWay(hears, mode, DataSpeed.LimitBps(mode.bandwidthHz, back));
        }
        return new DataLink(forward, reverse, !shared ? NoData.NoneShared : forward.Bps <= 0 && reverse.Bps <= 0 ? NoData.TooWeak : NoData.None);
    }

    /// <summary>The modems both ends of a link worked out overhead share, each with what its ends would hear in its own width (Radio 0.144.0): the second
    /// end is the satellite, so "down" is heard by the first.</summary>
    public static List<SkyModem> SkyModems(LinkEvaluation link)
    {
        var shared = new List<SkyModem>();
        List<ModeDef> second = ModemsOf(link.B, link.Band);
        foreach (ModeDef mode in ModemsOf(link.A, link.Band))
            if (second.Contains(mode))
                shared.Add(new SkyModem(mode.modem!.Figures(mode), SnrIn(link, link.Budget.Reverse, mode) - RadioDigital.NeedShiftDb(link.A, mode),
                    SnrIn(link, link.Budget.Forward, mode) - RadioDigital.NeedShiftDb(link.B, mode)));
        return shared;
    }

    /// <summary>
    /// How fast a link carries a picture in one channel of its band each way, in bits a second, by Shannon's limit (Radio 0.173.0): over the fastest modem
    /// both ends share, narrowed to that channel where it is wider, and over <paramref name="carried"/>, a modem that only needs to be heard.
    /// <paramref name="passedOn"/>: relays pass the call on, and tones through a voice channel are all they pass.
    /// </summary>
    public static (double There, double Back) InOneChannel(LinkEvaluation link, ModeDef? carried = null, bool passedOn = false)
    {
        double there = 0, back = 0;
        void Over(ModeDef mode, bool answered)
        {
            ModemFigures modem = mode.modem!.Figures(mode).Within(link.Band.ChannelWidthHz, out double gain);
            double snrThere = SnrIn(link, link.Budget.Forward, mode) - RadioDigital.NeedShiftDb(link.B, mode) + gain;
            double snrBack = SnrIn(link, link.Budget.Reverse, mode) - RadioDigital.NeedShiftDb(link.A, mode) + gain;
            there = System.Math.Max(there, DataSpeed.AcknowledgedBps(modem, snrThere, answered ? snrBack : double.PositiveInfinity, DataSpeedChoice.Shannon));
            back = System.Math.Max(back, DataSpeed.AcknowledgedBps(modem, snrBack, answered ? snrThere : double.PositiveInfinity, DataSpeedChoice.Shannon));
        }
        if (carried?.modem != null) Over(carried, answered: false);
        if (passedOn) return (there, back);
        List<ModeDef> second = ModemsOf(link.B, link.Band);
        foreach (ModeDef mode in ModemsOf(link.A, link.Band))
            if (second.Contains(mode)) Over(mode, answered: true);
        return (there, back);
    }

    static double SnrIn(LinkEvaluation link, LinkDirection direction, ModeDef mode) =>
        OtherMode.SnrDb(direction.SnrDb, link.Mode.bandwidthHz, mode.bandwidthHz);

    /// <summary>A speed as the player reads it: bit/s, kbit/s or Mbit/s, two or three figures.</summary>
    public static string Speed(double bitsPerSecond)
    {
        if (bitsPerSecond >= 1e6) return "PhobosRadio_SpeedMega".Translate(Short(bitsPerSecond / 1e6).Named("SPEED")).Resolve();
        if (bitsPerSecond >= 1e3) return "PhobosRadio_SpeedKilo".Translate(Short(bitsPerSecond / 1e3).Named("SPEED")).Resolve();
        return "PhobosRadio_SpeedPlain".Translate(Short(bitsPerSecond).Named("SPEED")).Resolve();
    }

    /// <summary>A size as the player reads it, from bits: bytes, kB, MB or GB (1,000 each), two or three figures (Radio 0.144.0).</summary>
    public static string Size(double bits)
    {
        double bytes = bits / 8.0;
        if (bytes >= 1e9) return "PhobosRadio_SizeGiga".Translate(Short(bytes / 1e9).Named("SIZE")).Resolve();
        if (bytes >= 1e6) return "PhobosRadio_SizeMega".Translate(Short(bytes / 1e6).Named("SIZE")).Resolve();
        if (bytes >= 1e3) return "PhobosRadio_SizeKilo".Translate(Short(bytes / 1e3).Named("SIZE")).Resolve();
        return "PhobosRadio_SizePlain".Translate(Short(bytes).Named("SIZE")).Resolve();
    }

    static string Short(double x) => x.ToString(x >= 99.95 ? "0" : "0.#");
}
