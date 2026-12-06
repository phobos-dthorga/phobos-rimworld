using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// One flight of another faction's (Radio 0.213.0; docs/development/living-region.md, LR6): two places, and two times. Nothing moves it. Where it is and how high is worked out when a radar looks or
/// somebody listens, and it is gone when its time is up. Saved, so a load does not empty the sky.
/// </summary>
public sealed class SkyFlight : IExposable
{
    public int id;
    public PhobosSkyTrafficDef def = null!;
    public Faction faction = null!;
    public string craft = "";
    public PlanetTile from, to;
    public string fromName = "", toName = "";
    Vector3 via;
    bool round;
    public int start, end;
    public float metres, squareMetres;
    /// <summary>The regular flight it is one of, or the exchange it belongs to; 0 for neither.</summary>
    public int route, exchange;
    /// <summary>At what share of its way it is brought down; above 1 for one that gets there.</summary>
    public float lostShare = 2f;
    /// <summary>When it passes nearest to a home, the only time anybody is asked whether they hear it; -1 once asked, or never.</summary>
    public int hearAt = -1;
    /// <summary>Whether a radar of the colony's has seen it, and whether somebody heard where it goes.</summary>
    public bool plotted, heard;
    /// <summary>A flight sent to look (Radio 0.259.0, <see cref="SkySorties"/>): when it is over the place it was sent to; -1 for any other, or once there.</summary>
    public int lookAt = -1;

    SkyWay? way;

    /// <summary>For the radar: the same for the same flight after a load.</summary>
    public string Key => "f" + id;

    public SkyWay Way => way ??= new SkyWay(new SkyTraveller(faction, metres, squareMetres), from, to, round ? new GlobePoint(via.x, via.y, via.z).Unit : null);

    /// <summary>Its last tick in the air, wherever that is.</summary>
    public int Ends => lostShare >= 1f ? end : start + (int)((end - start) * lostShare);

    public bool Aloft => Find.TickManager.TicksGame is var now && now >= start && now < Ends;

    public double ShareAt(int tick) => Math.Min(lostShare, SkyTrafficRule.Share(tick, start, end));

    public double MetresAt(int tick) => Math.Max(10.0, SkyTrafficRule.Metres(metres, ShareAt(tick), def.path));

    /// <summary>Who it is, and where from and to once that is known: somebody heard it, or it comes by timetable.</summary>
    public string Label(bool places)
    {
        string what = "PhobosSkyTraffic_Craft".Translate(craft.CapitalizeFirst().Named("CRAFT"), faction.Name.Named("FACTION")).Resolve();
        return !places || fromName.Length == 0 ? what
            : (fromName == toName ? "PhobosSkyTraffic_CraftFrom".Translate(what.Named("WHAT"), fromName.Named("FROM"))
                : "PhobosSkyTraffic_CraftWay".Translate(what.Named("WHAT"), fromName.Named("FROM"), toName.Named("TO"))).Resolve();
    }

    public SkyFlight() { }

    public SkyFlight(int id, PhobosSkyTrafficDef def, Faction faction, SkyCraft craft, SkyWay way, string fromName, string toName, int start)
    {
        this.id = id;
        this.def = def;
        this.faction = faction;
        this.craft = craft.Label;
        (metres, squareMetres) = (craft.Metres, craft.SquareMetres);
        (from, to, round) = (way.From, way.To, way.Via != null);
        if (way.Via is { } at) via = new Vector3((float)at.X, (float)at.Y, (float)at.Z);
        (this.fromName, this.toName) = (fromName, toName);
        this.start = start;
        end = start + SkyTrafficRule.Ticks(way.Tiles, def.ticksPerTile, LeastTicks);
    }

    /// <summary>No flight is over sooner than this, so that a radar's look does not miss it (authored).</summary>
    public const int LeastTicks = 600;

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "id");
        Scribe_Defs.Look(ref def, "def");
        Scribe_References.Look(ref faction, "faction");
        Scribe_Values.Look(ref craft!, "craft", "");
        Scribe_Values.Look(ref from, "from");
        Scribe_Values.Look(ref to, "to");
        Scribe_Values.Look(ref fromName!, "fromName", "");
        Scribe_Values.Look(ref toName!, "toName", "");
        Scribe_Values.Look(ref via, "via");
        Scribe_Values.Look(ref round, "round");
        Scribe_Values.Look(ref start, "start");
        Scribe_Values.Look(ref end, "end");
        Scribe_Values.Look(ref metres, "metres");
        Scribe_Values.Look(ref squareMetres, "squareMetres");
        Scribe_Values.Look(ref route, "route");
        Scribe_Values.Look(ref exchange, "exchange");
        Scribe_Values.Look(ref lookAt, "lookAt", -1);
        Scribe_Values.Look(ref lostShare, "lostShare", 2f);
        Scribe_Values.Look(ref hearAt, "hearAt", -1);
        Scribe_Values.Look(ref plotted, "plotted");
        Scribe_Values.Look(ref heard, "heard");
    }
}

/// <summary>A flight that comes again and again (LR9): between which places, how often, and how long it goes on.</summary>
public sealed class SkyRoute : IExposable
{
    public int id;
    public PhobosSkyTrafficDef def = null!;
    public Faction faction = null!;
    /// <summary>The towns it flies between; the same one twice for one that comes home again.</summary>
    public Settlement? fromTown, toTown;
    public string fromName = "", toName = "", craft = "";
    Vector3 via;
    bool round;
    public float metres, squareMetres;
    public int everyDays = 1, due, until;
    /// <summary>How often the colony's radars have seen it, and how often somebody heard it.</summary>
    public int seen, heard;
    /// <summary>When it should have come and did not, for as long as the colony's picture goes back.</summary>
    public List<int> missed = new();
    /// <summary>Whether it failed to come the last time.</summary>
    public bool absent;
    /// <summary>When it stopped for good; -1 while it flies.</summary>
    public int ended = -1;

    /// <summary>Whether the colony knows it as a regular flight, so that its absence is news.</summary>
    public bool Known => seen >= SkyTrafficRule.KnownAfter;

    public string Label => fromName == toName ? "PhobosSkyTraffic_RouteRound".Translate(craft.CapitalizeFirst().Named("CRAFT"), fromName.Named("FROM")).Resolve()
        : "PhobosSkyTraffic_Route".Translate(fromName.Named("FROM"), toName.Named("TO")).Resolve();

    public bool Stands => fromTown is { Destroyed: false } from && toTown is { Destroyed: false } && from.Faction == faction;

    /// <summary>The way as it is now, or null with no ground under it.</summary>
    public SkyWay? Way() => Stands && new SkyWay(new SkyTraveller(faction, metres, squareMetres), fromTown!.Tile, toTown!.Tile, round ? new GlobePoint(via.x, via.y, via.z).Unit : null) is { Known: true } way ? way : null;

    public SkyRoute() { }

    public SkyRoute(int id, PhobosSkyTrafficDef def, SkyPlan plan, int due, int until)
    {
        this.id = id;
        this.def = def;
        faction = plan.Faction;
        (fromTown, toTown, fromName, toName) = (plan.From, plan.To, plan.From.Label, plan.To.Label);
        craft = plan.Craft.Label;
        (metres, squareMetres) = (plan.Craft.Metres, plan.Craft.SquareMetres);
        round = plan.Way.Via != null;
        if (plan.Way.Via is { } at) via = new Vector3((float)at.X, (float)at.Y, (float)at.Z);
        everyDays = Math.Max(1, def.everyDays.RandomInRange);
        this.due = due;
        this.until = until;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "id");
        Scribe_Defs.Look(ref def, "def");
        Scribe_References.Look(ref faction, "faction");
        Scribe_References.Look(ref fromTown, "fromTown");
        Scribe_References.Look(ref toTown, "toTown");
        Scribe_Values.Look(ref fromName!, "fromName", "");
        Scribe_Values.Look(ref toName!, "toName", "");
        Scribe_Values.Look(ref craft!, "craft", "");
        Scribe_Values.Look(ref via, "via");
        Scribe_Values.Look(ref round, "round");
        Scribe_Values.Look(ref metres, "metres");
        Scribe_Values.Look(ref squareMetres, "squareMetres");
        Scribe_Values.Look(ref everyDays, "everyDays", 1);
        Scribe_Values.Look(ref due, "due");
        Scribe_Values.Look(ref until, "until");
        Scribe_Values.Look(ref seen, "seen");
        Scribe_Values.Look(ref heard, "heard");
        Scribe_Collections.Look(ref missed!, "missed", LookMode.Value);
        missed ??= new List<int>();
        Scribe_Values.Look(ref absent, "absent");
        Scribe_Values.Look(ref ended, "ended", -1);
    }
}
