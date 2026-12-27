using System.Text;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>Turns a link into words at the chosen depth. Presentation only; nothing here decides.</summary>
public static class LinkText
{
    public static string Bars(LinkOutcome outcome) => outcome switch
    {
        LinkOutcome.Clean => "[||||]",
        LinkOutcome.Workable => "[||| ]",
        LinkOutcome.Marginal => "[||  ]",
        _ => "[    ]",
    };

    public static string OutcomeLabel(LinkOutcome outcome) => ("PhobosRadio_Outcome" + outcome).Translate();

    /// <summary>
    /// A station's channels as the ledger counted them (Radio 0.7.0): in use, width and free, then a line for each kind in use, as
    /// the BVR system's tooltip counts its kinds (0.8.0). With nothing served, the local voice net's line says how many it has room for.
    /// </summary>
    public static string ChannelsLine(StationChannels channels)
    {
        var sb = new StringBuilder("PhobosRadio_StationChannels".Translate(channels.InUse.Named("INUSE"), channels.Channels.Named("CHANNELS"),
            ((channels.WidthHz > 0 ? channels.WidthHz : RadioRulesDef.Current.channelWidthHz) / 1000f).ToString("0.#").Named("WIDTH"),
            channels.Free.Named("FREE")));
        var any = false;
        foreach (var kind in channels.Kinds)
        {
            if (kind.Served == 0) continue;
            any = true;
            AppendKind(sb, kind);
        }
        if (!any && channels.Channels > 0) AppendKind(sb, channels.Of(ChannelKindDef.LocalVoice));
        return sb.ToString();
    }

    private static void AppendKind(StringBuilder sb, KindLedger kind)
    {
        sb.AppendLine();
        sb.Append("PhobosRadio_StationChannelKind".Translate(kind.Kind.LabelCap.Named("KIND"), kind.Held.Named("HELD"),
            kind.Served.Named("SERVED"), kind.Room.Named("ROOM")));
    }

    /// <summary>The one-line reason for the Plain mode: jamming when it holds the link back (Radio 0.45.0), the biggest loss, or noise when the floor is raised.</summary>
    public static string PlainReason(LinkEvaluation link)
    {
        if (link.JammingLimits) return "PhobosRadio_ReasonJamming".Translate();
        var limiting = link.Budget.Limiting;
        if (StormDrowns(link)) return "PhobosRadio_ReasonStorm".Translate();
        var noiseAtReceiver = link.Budget.ReverseLimits ? link.LocalNoiseAtADbm : link.LocalNoiseAtBDbm;
        var thermal = NoiseFloor.ThermalDbm(link.Mode.bandwidthHz, link.Budget.ReverseLimits ? link.NoiseFigureADb : link.NoiseFigureBDb);
        if (!double.IsNegativeInfinity(noiseAtReceiver) && limiting.Inputs.NoiseFloorDbm - thermal > 6.0)
        {
            return LoudestNear(link.Budget.ReverseLimits ? link.A : link.B, link.Band) is { } loudest
                ? "PhobosRadio_ReasonNoiseFrom".Translate(loudest.Machine.LabelShort.Named("MACHINE")) : "PhobosRadio_ReasonNoise".Translate();
        }
        return limiting.LargestLoss().Key switch
        {
            LinkDirection.KeyObstruction => "PhobosRadio_ReasonObstruction".Translate(),
            LinkDirection.KeyTransmitFeed => "PhobosRadio_ReasonTransmitFeed".Translate(),
            LinkDirection.KeyReceiveFeed => "PhobosRadio_ReasonReceiveFeed".Translate(),
            _ => "PhobosRadio_ReasonPath".Translate(),
        };
    }

    /// <summary>Whether a thunderstorm's static is most of what the limiting receiver hears on HF (Radio 0.564.0).</summary>
    private static bool StormDrowns(LinkEvaluation link)
    {
        if (link.Band.path != BandPath.Hf) return false;
        RadioEndpoint end = link.Budget.ReverseLimits ? link.A : link.B;
        double machines = link.Budget.ReverseLimits ? link.LocalNoiseAtADbm : link.LocalNoiseAtBDbm;
        return HfStorms.StaticDbm(link.Band, TileOf(end), NoiseFloor.ReferenceBandwidthHz) is var storm && storm > machines && HfStorms.LiftDb(link.Band, TileOf(end)) > 6.0;
    }

    private static RimWorld.Planet.PlanetTile TileOf(RadioEndpoint end) => Phobos.Framework.WorldMap.WorldPlaces.TileOf(end.Thing);

    private static void AppendStorm(StringBuilder sb, RadioEndpoint end, BandDef band)
    {
        if (band.path != BandPath.Hf || HfStorms.StaticDbm(band, TileOf(end), NoiseFloor.ReferenceBandwidthHz) is var storm && double.IsNegativeInfinity(storm)) return;
        sb.AppendLine("PhobosRadio_SheetStorm".Translate(end.AntennaLabel.Named("ANTENNA"), storm.ToString("0.0").Named("NOISE")));
    }

    /// <summary>Operator depth: band, SNR, margin and which direction limits.</summary>
    public static string OperatorSummary(LinkEvaluation link)
    {
        var limiting = link.Budget.Limiting;
        var direction = link.Budget.ReverseLimits ? "PhobosRadio_DirectionStationToHandheld" : "PhobosRadio_DirectionHandheldToStation";
        return "PhobosRadio_OperatorSummary".Translate(link.Band.LabelCap.ToString().Named("BAND"), limiting.SnrDb.ToString("0.0").Named("SNR"),
            limiting.MarginDb.ToString("0.0").Named("MARGIN"), direction.Translate().ToString().Named("DIRECTION"), link.DistanceMetres.ToString("0").Named("DISTANCE"));
    }

    /// <summary>Engineer depth: the whole sheet, both directions.</summary>
    public static string EngineerSheet(LinkEvaluation link)
    {
        var sb = new StringBuilder();
        sb.AppendLine("PhobosRadio_SheetHeader".Translate(link.Band.LabelCap.ToString().Named("BAND"), link.Band.centreMHz.ToString("0.0").Named("FREQUENCY"), link.Mode.LabelCap.ToString().Named("MODE")));
        sb.AppendLine("PhobosRadio_SheetAntennas".Translate(link.A.AntennaLabel.ToString().Named("FIRST"), link.B.AntennaLabel.ToString().Named("SECOND")));
        AppendDirection(sb, "PhobosRadio_DirectionHandheldToStation".Translate(), link.Budget.Forward, !link.Budget.ReverseLimits);
        AppendDirection(sb, "PhobosRadio_DirectionStationToHandheld".Translate(), link.Budget.Reverse, link.Budget.ReverseLimits);
        // Radio 0.158.0: the colony's noise is in each direction's floor too; these lines say how much reaches each receiver, and from what.
        if (!double.IsNegativeInfinity(link.LocalNoiseAtADbm) || !double.IsNegativeInfinity(link.LocalNoiseAtBDbm))
        {
            sb.AppendLine();
            AppendNoise(sb, link.A, link.Band, link.LocalNoiseAtADbm);
            AppendNoise(sb, link.B, link.Band, link.LocalNoiseAtBDbm);
        }
        AppendStorm(sb, link.A, link.Band);
        AppendStorm(sb, link.B, link.Band);
        // Radio 0.45.0 (EW1): jamming is already in each direction's floor above; this line says how much of it is jamming.
        if (!double.IsNegativeInfinity(link.JammingAtADbm) || !double.IsNegativeInfinity(link.JammingAtBDbm))
        {
            sb.AppendLine();
            sb.AppendLine("PhobosRadio_SheetJamming".Translate(JammingText(link.JammingAtBDbm).Named("ATSECOND"), JammingText(link.JammingAtADbm).Named("ATFIRST")));
        }
        return sb.ToString().TrimEnd();
    }

    /// <summary>The machine that makes the most of the noise an end hears on a band, after its own gear (Radio 0.158.0, 0.164.0), or null for one away
    /// from any map or in quiet.</summary>
    private static (Thing Machine, double Share)? LoudestNear(RadioEndpoint end, BandDef band) =>
        end.Thing.MapHeld is { } map ? RadioNet.For(map).Noise.LoudestAt(end.Cell, RadioMod.Settings.metresPerCell, band.centreMHz, end.NoiseCuts) : null;

    private static void AppendNoise(StringBuilder sb, RadioEndpoint end, BandDef band, double noiseDbm)
    {
        if (double.IsNegativeInfinity(noiseDbm)) return;
        string level = noiseDbm.ToString("0.0");
        sb.AppendLine(LoudestNear(end, band) is { } loudest
            ? "PhobosRadio_SheetNoiseFrom".Translate(end.AntennaLabel.Named("ANTENNA"), level.Named("NOISE"), loudest.Machine.LabelShort.Named("MACHINE"),
                (loudest.Share * 100).ToString("0").Named("SHARE"))
            : "PhobosRadio_SheetNoise".Translate(end.AntennaLabel.Named("ANTENNA"), level.Named("NOISE")));
    }

    private static string JammingText(double dbm) => double.IsNegativeInfinity(dbm) ? "-" : $"{dbm:0.0} dBm";

    private static void AppendDirection(StringBuilder sb, string title, LinkDirection direction, bool limits)
    {
        sb.AppendLine();
        sb.AppendLine(limits ? "PhobosRadio_SheetDirectionLimiting".Translate(title.Named("DIRECTION")) : title);
        foreach (var term in direction.Terms) sb.AppendLine($"  {term.Key.Translate()}: {Db(term.Value, term.IsLevel)}");
    }

    /// <summary>
    /// A figure as the sheet writes it, to a tenth: a level in dBm ("37.0 dBm"), a gain or loss in dB with its sign ("+3.0 dB", "-57.9 dB").
    /// One that rounds to nothing is "0.0 dB" (Radio 0.98.0: the owner's screenshot of 30 Nov 2026 showed a lossless feedline as "+-0.0 dB").
    /// </summary>
    public static string Db(double value, bool level)
    {
        double rounded = System.Math.Round(value, 1);
        if (level) return RadioUnits.Dbm((rounded == 0 ? 0.0 : rounded).ToString("0.0"));
        if (System.Math.Abs(rounded) < 0.05) return RadioUnits.Db(0.0.ToString("0.0"));
        return RadioUnits.Db((rounded > 0 ? "+" : "") + rounded.ToString("0.0"));
    }

    public static string Describe(LinkEvaluation? link, DisplayMode mode)
    {
        if (link == null) return "PhobosRadio_NoStation".Translate();
        var head = Bars(link.Outcome) + " " + OutcomeLabel(link.Outcome);
        return mode switch
        {
            DisplayMode.Engineer => head + "\n" + OperatorSummary(link) + "\n\n" + EngineerSheet(link),
            DisplayMode.Operator => head + "\n" + OperatorSummary(link),
            _ => head + (link.InTouch ? "" : "\n" + "PhobosRadio_PlainReason".Translate(PlainReason(link).ToString().Named("REASON"))),
        };
    }
}
