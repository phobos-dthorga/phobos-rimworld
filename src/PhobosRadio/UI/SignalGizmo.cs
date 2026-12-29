using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

[StaticConstructorOnStartup]
public static class RadioTextures
{
    public static readonly Texture2D Signal = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/Signal");
    /// <summary>The station's standing orders button (the owner's pick, 30 Nov 2026); the signal icon if it is ever missing.</summary>
    public static readonly Texture2D StandingOrders = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/StandingOrders", false) ?? Signal;
    /// <summary>The station's intercept desk button (Radio 0.610.0): its own picture once the owner has picked one, until then the radar's Listen button's, a pair of headphones.</summary>
    /// <summary>A satellite that follows up what is heard (Radio 0.611.0); the signals log's own picture until its own one ships.</summary>
    public static readonly Texture2D FollowsHeard = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/FollowUpHeard", false) ?? ContentFinder<Texture2D>.Get("Phobos/Radio/UI/RadarNoiseListen", false) ?? Signal;
    public static readonly Texture2D InterceptDesk = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/InterceptDesk", false) ?? ContentFinder<Texture2D>.Get("Phobos/Radio/UI/RadarNoiseListen", false) ?? Signal;
    /// <summary>The HF station's Call the rare station button (the owner's pick, 30 Nov 2026); the signal icon if it is ever missing.</summary>
    public static readonly Texture2D CallRareStation = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/CallRareStation", false) ?? Signal;

    /// <summary>A caravan's button to fit a relay for data (Radio 0.180.1, the owner's pick, 4 Dec 2026); the signal icon if it is ever missing.</summary>
    public static readonly Texture2D FitDataRelay = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/FitDataRelay", false) ?? Signal;

    /// <summary>The hand-held's Radio calls button (Radio 0.135.0): the call-a-faction picture already shipped; the signal icon if it is ever missing.</summary>
    public static readonly Texture2D RadioCalls = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/CallFaction", false) ?? Signal;

    // The short call menus' lines (Radio 0.252.0, MC7; docs/development/radio-menus-clear.md). Until each has a picture of its own, painted
    // locally, it borrows one of ours that says the same thing; the signal icon if one is ever missing.
    /// <summary>"On the air now...": the rare station's button picture.</summary>
    public static readonly Texture2D CallsOnAir = CallRareStation;
    /// <summary>"Hail a ship...": the tracking beam's picture.</summary>
    public static readonly Texture2D CallsShips = ContentFinder<Texture2D>.Get("Phobos/Radio/Things/SkyGear/TrackingBeamIcon", false) ?? Signal;
    /// <summary>"Send a picture...": the slow-scan camera kit.</summary>
    public static readonly Texture2D CallsPictures = ContentFinder<Texture2D>.Get("Phobos/Radio/Things/SSTVKit", false) ?? Signal;
    /// <summary>"At the desk...": the tape recorder.</summary>
    public static readonly Texture2D CallsAtDesk = ContentFinder<Texture2D>.Get("Phobos/Radio/Things/Tapes/Recorder", false) ?? Signal;
    /// <summary>"Go on the air for the colony": the signal.</summary>
    public static readonly Texture2D CallsBroadcast = Signal;
    /// <summary>"Out of reach...": the bars with no signal.</summary>
    public static readonly Texture2D CallsOutOfReach = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/SignalNone", false) ?? Signal;

    // The nuclear pulse's buttons (Radio 0.300.0, PU3 and PU17), each the owner's pick of night 29; the signal icon if one is ever missing.
    /// <summary>A station's "Unplug antennas" (try 2903).</summary>
    public static readonly Texture2D PulseUnplug = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/PulseUnplug", false) ?? Signal;
    /// <summary>"Unplug every antenna" (try 2905).</summary>
    public static readonly Texture2D PulseUnplugAll = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/PulseUnplugAll", false) ?? Signal;
    /// <summary>A caravan's "Reset the relay" (try 2910).</summary>
    public static readonly Texture2D PulseResetRelay = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/PulseResetRelay", false) ?? Signal;

    // The remote-control Drive from the station button's own picture (Radio 0.28.0, the owner's night-16 pick).
    public static readonly Texture2D DriveFromStation = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/DriveFromStation");

    // The world map's radio coverage button's own picture (Radio 0.76.2, the owner's pick of the bought tries, 29 Nov 2026).
    public static readonly Texture2D WorldCover = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/WorldCover");
    /// <summary>Radio 0.248.0 (JAM8): a station's net's place in its band; the bands picture the radar's band job uses (a comb of channels).</summary>
    public static readonly Texture2D BandPlace = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/RadarJobBands");

    // One icon per outcome for the Radio button (Radio 0.13.0; drawn by scripts/art/draw_signal_bars.py, the owner's pick of 25 Nov 2026).
    private static readonly Texture2D SignalNone = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/SignalNone");
    private static readonly Texture2D SignalMarginal = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/SignalMarginal");
    private static readonly Texture2D SignalWorkable = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/SignalWorkable");
    private static readonly Texture2D SignalClean = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/SignalClean");

    /// <summary>The bars for a link's outcome; no link is no contact.</summary>
    public static Texture2D SignalFor(LinkOutcome? outcome) => outcome switch
    {
        LinkOutcome.Clean => SignalClean,
        LinkOutcome.Workable => SignalWorkable,
        LinkOutcome.Marginal => SignalMarginal,
        _ => SignalNone,
    };
}

/// <summary>The signal-bars gizmo on a worn hand-held or a station. Reads the net; delegates nothing yet.</summary>
public static class SignalGizmo
{
    /// <summary>What a tie-in says of a person no station serves who can point an antenna at the sky (Radio 0.169.0), or null: kept answers only.</summary>
    public static System.Func<Pawn, string?>? AwayLine;

    public static Gizmo ForHandheld(CompRadio radio, LinkEvaluation? link)
    {
        var mode = RadioMod.Settings.displayMode;
        // The wearer of a hand-held, or the vehicle a radio is built into (Radio 0.10.0).
        var wearer = radio.Holder;
        var unpowered = link == null && wearer?.Map != null && RadioNet.For(wearer.Map).HasUnpoweredStation;
        // In touch, but every channel that can hear it is taken (Radio 0.7.0).
        var busy = link != null && wearer?.Map != null && RadioNet.For(wearer.Map).IsBusy(wearer);
        var standingBy = wearer?.Map != null && RadioNet.For(wearer.Map).IsStandingBy(wearer);
        // A vehicle on a channel that nobody at its station drives yet (Radio 0.12.0).
        var waiting = radio.parent is Pawn && wearer?.Map != null && RadioNet.For(wearer.Map).WaitsForOperator(wearer);
        var label = unpowered
            ? "PhobosRadio_GizmoNoPower".Translate()
            : link == null
                ? "PhobosRadio_GizmoNoStation".Translate()
                : busy
                    ? "PhobosRadio_GizmoBusy".Translate()
                    : "PhobosRadio_GizmoLabel".Translate(LinkText.OutcomeLabel(link!.Outcome).ToString().Named("OUTCOME"));
        var description = unpowered
            ? "PhobosRadio_StationNoPower".Translate().Resolve()
            : (busy ? "PhobosRadio_NetBusy".Translate() + "\n" : "") + (standingBy ? "PhobosRadio_StandingBy".Translate() + "\n" : "") +
              (waiting ? "PhobosRadio_WaitingOperator".Translate() + "\n" : "") +
              LinkText.Describe(link, mode);
        if (link == null && wearer is { Spawned: true } && AwayLine?.Invoke(wearer) is { } away) description = away + "\n" + description;
        // A built-in radio's own label is the vehicle's: name the radio's kind instead.
        var title = radio.parent is Pawn ? radio.Kind.LabelCap.ToString() : radio.parent.LabelCap.ToString();
        return new Command_Action
        {
            defaultLabel = label,
            defaultDesc = title + "\n" + description,
            icon = RadioTextures.SignalFor(link?.Outcome),
            // Keying the set up to listen, with its squelch tail (Radio 0.16.0, S103; agent's choice of when, for the owner to revise).
            activateSound = RadioSoundDefOf.PhobosRadio_HandheldKeyUp,
            action = () =>
            {
                if (wearer == null) return;
                var map = wearer.Map;
                Find.WindowStack.Add(new Dialog_LinkBudget(wearer.LabelShortCap + ": " + title, () =>
                    wearer.Spawned && wearer.Map == map && RadioNet.For(map).TryGetBest(wearer, out var current) ? current : null));
            },
        };
    }

    public static Gizmo ForStation(CompRadio station, RadioNet net)
    {
        var pairs = net.PairsFor(station.parent);
        var inTouch = net.InTouchCount(station.parent);
        var lines = new System.Text.StringBuilder();
        lines.AppendLine(pairs.Count == 0
            ? "PhobosRadio_StationNoRadios".Translate()
            : "PhobosRadio_StationInTouch".Translate(inTouch.Named("INTOUCH"), pairs.Count.Named("TOTAL")));
        lines.AppendLine(LinkText.ChannelsLine(net.ChannelsOf(station.parent)));
        foreach (var pair in pairs)
        {
            var wearer = CompRadio.HolderOf(pair.A.Thing);
            lines.AppendLine($"  {LinkText.Bars(pair.Outcome)} {wearer?.LabelShortCap ?? pair.A.Thing.LabelCap}: {LinkText.OutcomeLabel(pair.Outcome)}");
        }
        return new Command_Action
        {
            defaultLabel = "PhobosRadio_GizmoStation".Translate(inTouch.Named("INTOUCH"), pairs.Count.Named("TOTAL")),
            defaultDesc = lines.ToString().TrimEnd(),
            icon = RadioTextures.Signal,
            action = () => RimWorld.InspectPaneUtility.OpenTab(typeof(ITab_RadioNet)),
        };
    }
}
