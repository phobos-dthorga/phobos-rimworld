using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using System.Linq;
using System.Text;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>The raids radars hold back, as the two alerts tell them: those within the hours an ordinary radar warns of, and those farther out (Radio 0.200.0).</summary>
internal static class RadarInbound
{
    static readonly List<GlobalTargetInfo> culprits = new();

    static IEnumerable<PhobosInboundRaid> Due(bool near)
    {
        int now = Find.TickManager.TicksGame, close = Mathf.RoundToInt(RadioRulesDef.Current.radarMaximumWarningHours * GenDate.TicksPerHour);
        return GameComponent_PhobosRadarWarnings.Current?.Inbound.Where(r => r.map != null && now < r.fireTick && r.fireTick - now <= close == near) ?? Enumerable.Empty<PhobosInboundRaid>();
    }

    public static string Label(bool near)
    {
        PhobosInboundRaid? first = Due(near).OrderBy(r => r.fireTick).FirstOrDefault();
        if (first == null) return string.Empty;
        return "PhobosRadar_AlertInbound".Translate((first.fireTick - Find.TickManager.TicksGame).ToStringTicksToPeriod().Named("TIME"));
    }

    public static TaggedString Explanation(bool near)
    {
        var text = new StringBuilder("PhobosRadar_AlertInboundDesc".Translate());
        foreach (PhobosInboundRaid raid in Due(near).OrderBy(r => r.fireTick))
        {
            string who = raid.identified && raid.faction != null ? raid.faction.Name : "PhobosRadar_UnknownContacts".Translate().Resolve();
            text.AppendLine().Append("  - ").Append("PhobosRadar_AlertInboundLine".Translate(who.Named("WHO"), raid.CountText.Named("COUNT"),
                raid.map!.Parent.LabelCap.Named("COLONY"), RadarWarning.CompassOf(raid.bearing).Named("BEARING"),
                (raid.fireTick - Find.TickManager.TicksGame).ToStringTicksToPeriod().Named("TIME")).Resolve());
        }
        return text.ToString();
    }

    public static AlertReport Report(bool near)
    {
        culprits.Clear();
        foreach (PhobosInboundRaid raid in Due(near))
            culprits.Add(raid.marker is { Destroyed: false } ? new GlobalTargetInfo(raid.marker) : new GlobalTargetInfo(raid.map!.Parent));
        return culprits.Count == 0 ? AlertReport.Inactive : AlertReport.CulpritsAre(culprits.ToList());
    }
}

/// <summary>
/// The countdown while a radar holds a raid back (Radio 0.74.0, row RD8; on the game's own "raids arriving" alert's pattern): "Inbound:
/// unknown contacts, 1 h 20 min", one line a raid, clicking through to its contact on the world map.
/// </summary>
public class Alert_PhobosRadarInbound : Alert_Critical
{
    public override string GetLabel() => RadarInbound.Label(near: true);
    public override TaggedString GetExplanation() => RadarInbound.Explanation(near: true);
    public override AlertReport GetReport() => RadarInbound.Report(near: true);
}

/// <summary>The same for one seen over the horizon and still many hours out (Radio 0.200.0): an ordinary alert, not a flashing red one for a whole day.</summary>
public class Alert_PhobosRadarFarInbound : Alert
{
    public Alert_PhobosRadarFarInbound() => defaultPriority = AlertPriority.High;

    public override string GetLabel() => RadarInbound.Label(near: false);
    public override TaggedString GetExplanation() => RadarInbound.Explanation(near: false);
    public override AlertReport GetReport() => RadarInbound.Report(near: false);
}

/// <summary>
/// A missile launcher no fire-control radar guides can never fire (Radio 0.551.0; docs/development/radar-and-air-defence.md, RD37): the alert names
/// each, and says what to build or move.
/// <para>Cost: with no launcher, a list count a map each time the game asks its alerts; otherwise the launchers by the fire-control radars, a few of each.</para>
/// </summary>
public class Alert_PhobosLauncherUnguided : Alert
{
    private readonly List<Thing> culprits = new();
    private readonly List<CompSamLauncher> unguided = new();

    public Alert_PhobosLauncherUnguided() => defaultLabel = "PhobosAirDefence_AlertUnguided".Translate();

    public override TaggedString GetExplanation()
    {
        var text = new StringBuilder("PhobosAirDefence_AlertUnguidedDesc".Translate());
        foreach (CompSamLauncher launcher in unguided)
            if (launcher.parent.Spawned) text.AppendLine().Append("  - ").Append(launcher.parent.LabelShortCap).Append(": ").Append(launcher.Unguided());
        return text.ToString();
    }

    public override AlertReport GetReport()
    {
        culprits.Clear();
        unguided.Clear();
        foreach (Map map in Find.Maps)
        {
            if (map.GetComponent<MapComponent_PhobosAirDefence>() is not { Launchers.Count: > 0 } defence || !WorldPlaces.PlayersPlace(map)) continue;
            foreach (CompSamLauncher launcher in defence.Launchers)
            {
                if (launcher.parent.Faction != Faction.OfPlayer || defence.ControlOf(launcher) != null) continue;
                unguided.Add(launcher);
                culprits.Add(launcher.parent);
            }
        }
        if (culprits.Count == 0) return AlertReport.Inactive;
        if (Seen.Wants("radio.launcher-unguided", culprits[0])) Seen.Note("radio.launcher-unguided", culprits[0], culprits.Count + " unguided");
        return AlertReport.CulpritsAre(culprits);
    }
}

/// <summary>A radar station under a roof sees nothing (Radio 0.74.0, row RD3): the alert names it, as the game's "cannot be used roofed" does.</summary>
public class Alert_PhobosRadarRoofed : Alert
{
    private readonly List<Thing> culprits = new();

    public Alert_PhobosRadarRoofed()
    {
        defaultLabel = "PhobosRadar_AlertRoofed".Translate();
        defaultExplanation = "PhobosRadar_AlertRoofedDesc".Translate();
    }

    public override AlertReport GetReport()
    {
        culprits.Clear();
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map) || map.GetComponent<MapComponent_PhobosRadar>() is not { } picture) continue;
            foreach (CompRadar radar in picture.Radars)
                if (radar.Roofed && radar.parent.Faction == Faction.OfPlayer) culprits.Add(radar.parent);
        }
        return culprits.Count == 0 ? AlertReport.Inactive : AlertReport.CulpritsAre(culprits);
    }
}
