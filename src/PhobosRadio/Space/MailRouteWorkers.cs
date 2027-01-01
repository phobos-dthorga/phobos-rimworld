using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>By steps across the planet, held at places on the way (Radio 0.188.0): <see cref="MailSteps"/> takes a piece and moves it in one go.</summary>
public class MailRouteSteps : MailRouteWorker
{
    public override bool Takes(SatelliteMailItem item, Map? home) => MailSteps.Goes(item, home);
    public override void Move(SatelliteMailItem item, Map? home, double now) { }
    /// <summary>Each step has told of itself as it ended.</summary>
    internal override void Look(SatelliteMailItem item, Map? home, double now, MailStage before) { }
    public override double? Finish(SatelliteMailItem item, Map home, MapParent far) => MailSteps.Finish(item);
    public override (MailWait Wait, int Ticks) WaitOf(SatelliteMailItem item, Map? home) => (MailWait.Steps, 0);
    public override string ByText(SatelliteMailItem item) => MailSteps.ByText(item);

    public override string SentText(SatelliteMailItem item, MapParent far) =>
        "PhobosRadioSteps_Sent".Translate(item.def!.label.Named("KIND"), far.LabelCap.Named("TOWN"), MailSteps.Text(item).Named("DOING")).Resolve();

    /// <summary>The step it is on, or its next.</summary>
    public override PhobosMailWayDef WayOf(SatelliteMailItem item) => (item.step ?? item.plan?.FirstOrDefault())?.way ?? RadioMailDefOf.PhobosRadio_ByHF;
}

/// <summary>Across the colony's own microwave links, between two of its homes (Radio 0.153.0). Where there is such a way, it has the piece.</summary>
public class MailRouteMicrowave : MailRouteWorker
{
    /// <summary>The way found for the piece last taken: what moves it is asked straight after.</summary>
    BackboneWay? found;

    public override bool Takes(SatelliteMailItem item, Map? home) => (found = item.otherHome != null && home != null ? SatelliteMail.ByMicrowave(item, home) : null) != null;

    public override void Move(SatelliteMailItem item, Map? home, double now)
    {
        if (found is not { } way) return;
        MailStage before = item.Stage;
        MailRule.AdvanceDirect(item, now, SatelliteMail.BitsPerTick(way));
        if (before != MailStage.Answering || item.Stage != before) Backbone.Carry(way, Find.TickManager.TicksGame + SatelliteMail.LookTicks * 2);
    }

    public override double? Finish(SatelliteMailItem item, Map home, MapParent far) => SatelliteMail.Way(home, far) is { } way ? MailRule.FinishDirect(item, SatelliteMail.BitsPerTick(way)) : null;
    public override (MailWait Wait, int Ticks) WaitOf(SatelliteMailItem item, Map? home) => (MailWait.Microwave, 0);
    public override string ByText(SatelliteMailItem item) => RadioMailDefOf.PhobosRadio_ByMicrowave.By;
    public override string SentText(SatelliteMailItem item, MapParent far) => "PhobosRadioHomes_SentMicrowave".Translate(item.def!.label.Named("KIND"), far.LabelCap.Named("HOME")).Resolve();

    public override List<(string Name, PlanetTile Tile)> Passed(SatelliteMailItem item)
    {
        var passed = new List<(string, PlanetTile)>();
        if (item.HomeMap is not { } home || SatelliteMail.Way(home, item.otherHome) is not { } way) return passed;
        foreach ((BackboneLink link, bool forward) in Backbone.Links(way))
            if ((forward ? link.b.place : link.a.place) is { } site && site != item.otherHome) passed.Add((site.LabelCap, MailRoutes.TileOf(site)));
        return passed;
    }
}

/// <summary>Straight by data radio, or through relays that carry data (Radio 0.174.0 between two homes, 0.175.0 to a town).</summary>
public class MailRouteDataRadio : MailRouteWorker
{
    public override bool Takes(SatelliteMailItem item, Map? home) => home != null && SatelliteMail.ByRadio(item, home);
    public override void Move(SatelliteMailItem item, Map? home, double now) => MailRule.AdvanceDirect(item, now, SatelliteMail.RadioBitsPerTick(item, home!));
    public override double? Finish(SatelliteMailItem item, Map home, MapParent far) => SatelliteMail.RadioFinish(item, home, far);
    public override (MailWait Wait, int Ticks) WaitOf(SatelliteMailItem item, Map? home) => (home == null ? MailWait.NoRadio : SatelliteMail.RadioWaitOf(item, home), 0);
    public override string ByText(SatelliteMailItem item) => RadioMailDefOf.PhobosRadio_ByDataRadio.By;
    public override string SentText(SatelliteMailItem item, MapParent far) => "PhobosRadioHomes_SentRadio".Translate(item.def!.label.Named("KIND"), far.LabelCap.Named("HOME")).Resolve();
    public override string Carrier(SatelliteMailItem item) => "data radio";

    public override List<(string Name, PlanetTile Tile)> Passed(SatelliteMailItem item)
    {
        var passed = new List<(string, PlanetTile)>();
        if (item.HomeMap is not { } home || SatelliteMail.RadioWay(home, item.Far) is not { } radio) return passed;
        foreach (RelayNode relay in radio.Through) passed.Add((relay.Label.CapitalizeFirst(), WorldPlaces.OnSurface(relay.Tile) ? relay.Tile : PlanetTile.Invalid));
        return passed;
    }
}

/// <summary>By a satellite's memory (Radio 0.144.0): whatever nothing else takes, though it may have to wait for one.</summary>
public class MailRouteSatellite : MailRouteWorker
{
    public override bool Takes(SatelliteMailItem item, Map? home)
    {
        SatelliteMail.ChooseAgain(item, home);
        return true;
    }

    public override void Move(SatelliteMailItem item, Map? home, double now) => SatelliteMail.MoveBySatellite(item, home, now);
    public override double? Finish(SatelliteMailItem item, Map home, MapParent far) => SatelliteMail.BestFinish(item, home, far);

    public override double? Left(SatelliteMailItem item, Map home, MapParent far) =>
        item.satellite is { } satellite ? MailRule.Finish(item, satellite.LaunchedTick, SatelliteMail.Skies(satellite, home), SatelliteMail.Skies(satellite, far)) : null;

    public override (MailWait Wait, int Ticks) WaitOf(SatelliteMailItem item, Map? home) => SatelliteMail.SatelliteWaitOf(item, home!);
    public override string ByText(SatelliteMailItem item) => item.satellite is { } satellite ? PhobosMailWayDef.ByWords(satellite.Label) : "PhobosRadioMail_NoneYet".Translate().Resolve();

    public override string SentText(SatelliteMailItem item, MapParent far) =>
        "PhobosRadioMail_Sent".Translate(item.def!.label.Named("KIND"), far.LabelCap.Named("TOWN"), (item.satellite?.Label ?? "?").Named("CALL")).Resolve();

    public override string Carrier(SatelliteMailItem item) => item.satellite?.Label ?? "none";
}
