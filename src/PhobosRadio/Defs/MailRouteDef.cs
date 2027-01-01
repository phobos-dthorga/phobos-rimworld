using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// What carries a piece of mail (Radio 0.583.0; docs/development/research-letters-and-payback.md, slice rw-s2): by steps across the planet, a microwave way between two homes, data radio,
/// or a satellite. Before, these were three ticks on each piece and an order fixed in code. They are asked in <see cref="order"/>; the first that takes a piece has it. The
/// word on its postmark is <see cref="way"/>. Saves hold its defName, and a piece whose route has gone waits for a satellite, as one with nothing to carry it does.
/// </summary>
public class MailRouteDef : Def
{
    public Type? workerClass;
    /// <summary>Lowest first. A satellite's is last: it takes whatever nothing else will.</summary>
    public int order;
    /// <summary>The word its postmarks bear and the colour of its line on the mail's map.</summary>
    public PhobosMailWayDef? way;
    /// <summary>It crosses in one leg, from place to place: nothing holds it on the way, as a satellite's memory does.</summary>
    public bool direct;
    /// <summary>Where it can carry a piece at all it is reckoned as the way that will, whatever another might do.</summary>
    public bool always;
    /// <summary>Its desk must have a station with power, or the piece waits for one.</summary>
    public bool needsStation = true;
    /// <summary>What the test notes call it.</summary>
    public string note = "";

    [Unsaved] MailRouteWorker? worker;
    [Unsaved] bool? ours;
    static List<MailRouteDef>? inOrder;

    public MailRouteWorker Worker => DefWorkers.Made(ref worker, workerClass, null, this, static (w, d) => w.Def = d);

    /// <summary>Its worker is one of this mod's: asked straight, where another mod's is asked with care (<see cref="Phobos.Framework.OthersCode"/>).</summary>
    internal bool Ours => ours ??= Worker.GetType().Assembly == typeof(MailRouteDef).Assembly;

    public static List<MailRouteDef> InOrder => inOrder ??= DefDatabase<MailRouteDef>.AllDefsListForReading.OrderBy(each => each.order).ThenBy(each => each.defName).ToList();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<MailRouteWorker>(workerClass) is { } problem) yield return problem;
        if (way == null) yield return "a route needs a 'way' for its postmarks";
    }
}

/// <summary>What a route does with a piece of mail. Its four of ours are in <see cref="MailRouteSteps"/> and beside it.</summary>
public abstract class MailRouteWorker
{
    public MailRouteDef Def = null!;

    /// <summary>
    /// Whether a piece goes by it now: asked when it is handed over and at each look (every <see cref="SatelliteMail.LookTicks"/> ticks), before every later route. One that has the
    /// piece already says whether it keeps it. <paramref name="home"/> is null while the colony has no home standing.
    /// </summary>
    public abstract bool Takes(SatelliteMailItem item, Map? home);

    /// <summary>Moves a piece it has just taken on to <paramref name="now"/>, a tick since the year nought: <see cref="MailRule.AdvanceDirect"/> does so for bits at a speed.</summary>
    public abstract void Move(SatelliteMailItem item, Map? home, double now);

    /// <summary>A look at a piece it has taken: moves it on, and what its new stage brings is seen to.</summary>
    internal virtual void Look(SatelliteMailItem item, Map? home, double now, MailStage before)
    {
        Move(item, home, now);
        SatelliteMail.Came(item, before);
    }

    /// <summary>When a piece would be done, were it to go by it from where it is now: a tick since the year nought; null when it cannot.</summary>
    public abstract double? Finish(SatelliteMailItem item, Map home, MapParent far);

    /// <summary>The same for a piece that goes by it already.</summary>
    public virtual double? Left(SatelliteMailItem item, Map home, MapParent far) => Finish(item, home, far);

    /// <summary>What a piece that goes by it is doing or waiting for, and for a pass, how many ticks off that is.</summary>
    public virtual (MailWait Wait, int Ticks) WaitOf(SatelliteMailItem item, Map? home) => (MailWait.Moving, 0);

    /// <summary>The same in words, for a route with words of its own; null for ours.</summary>
    public virtual string? WaitText(SatelliteMailItem item) => null;

    /// <summary>What carries the piece, as a phrase to end a line with: "by satellite", "in steps" (<see cref="PhobosMailWayDef.By"/>; until Radio 0.635.0 without the "by").</summary>
    public abstract string ByText(SatelliteMailItem item);

    /// <summary>What the player is told of a piece that has just been handed over.</summary>
    public abstract string SentText(SatelliteMailItem item, MapParent far);

    /// <summary>What carries it, for the test notes: never shown.</summary>
    public virtual string Carrier(SatelliteMailItem item) => Def.note;

    /// <summary>The word on its postmark now.</summary>
    public virtual PhobosMailWayDef WayOf(SatelliteMailItem item) => Def.way!;

    /// <summary>The places it passes, in order from its home; one that moves has no tile.</summary>
    public virtual List<(string Name, PlanetTile Tile)> Passed(SatelliteMailItem item) => new();
}

[DefOf]
public static class MailRouteDefOf
{
    public static MailRouteDef PhobosRadio_RouteSteps = null!;
    public static MailRouteDef PhobosRadio_RouteMicrowave = null!;
    public static MailRouteDef PhobosRadio_RouteDataRadio = null!;
    public static MailRouteDef PhobosRadio_RouteSatellite = null!;

    static MailRouteDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(MailRouteDefOf));
}
