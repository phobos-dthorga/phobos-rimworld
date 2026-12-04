using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Incidents;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Dispatches;

/// <summary>
/// How a dispatch flies there and home again (Framework 0.458.0; docs/development/faction-dispatches.md, FD20), saved with its order: where it set out, the place it goes round by, and the storyteller's
/// share of the danger as it was when the player was told of it, so that the chance they heard is the chance it has. An order without one gets through, as every order did before.
/// </summary>
public sealed class DispatchWay : IExposable
{
    /// <summary>At what share of its time under way a flight is looked at: far enough that somebody who cleared the way for it meanwhile is thanked (authored).</summary>
    const float LookAt = 0.6f;

    PlanetTile from;
    Vector3 via;
    bool round;
    float share;
    bool knew;
    bool flown;
    int homeAt = -1;
    PlanetTile left;

    public DispatchWay() { }

    /// <param name="knew">Whether the player knew of a danger on it and sent them straight: then the loss is held against them.</param>
    public DispatchWay(SkyWay way, float share, bool knew)
    {
        from = way.From;
        round = way.Via != null;
        if (way.Via is { } at) via = new Vector3((float)at.X, (float)at.Y, (float)at.Z);
        this.share = share;
        this.knew = knew;
    }

    public bool Knew => knew;

    /// <summary>The storyteller's share of the danger, as it was when they were asked.</summary>
    public float StoryShare => share;

    /// <summary>Whether they are on their way home from this one.</summary>
    public bool GoingHome => homeAt >= 0;

    internal SkyWay To(DispatchOrder order, PlanetTile to) => new(order.def.Traveller(order.sender), from, to, round ? new GlobePoint(via.x, via.y, via.z).Unit : null);

    /// <summary>What brought it down on the way out, once the time for it has come; null when nothing did, or not yet.</summary>
    internal (SkyThreat Threat, SkyWay Way)? Out(DispatchOrder order, int now)
    {
        if (flown || now < order.asked + (int)((order.due - order.asked) * LookAt)) return null;
        flown = true;
        return Fly(To(order, order.target.Tile), order);
    }

    /// <summary>They have set off home, from here.</summary>
    internal void SetOff(DispatchOrder order, PlanetTile tile, int now)
    {
        left = tile;
        homeAt = now + (int)(order.def.Journey(To(order, tile).Tiles) * (1f - LookAt));
    }

    /// <summary>The way home, when the time for it has come: what brought them down, or null. True once it has been looked at.</summary>
    internal bool Home(DispatchOrder order, int now, out (SkyThreat Threat, SkyWay Way)? loss)
    {
        loss = null;
        if (now < homeAt) return false;
        loss = Fly(To(order, left).Back, order);
        return true;
    }

    (SkyThreat Threat, SkyWay Way)? Fly(SkyWay way, DispatchOrder order)
    {
        if (!FrameworkMod.Settings.helpersShotDown) return null;
        List<SkyThreat> threats = Skies.Skies.Along(way, share);
        if (threats.Count > 0 && Seen.Wants("sky.flown", null, order.def.defName)) Seen.Note("sky.flown", null, order.sender.Name + ": " + SkyRule.Percent(Skies.Skies.Chance(threats)) + "%", order.def.defName);
        return Skies.Skies.Fly(threats) is { } threat ? (threat, way) : null;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref from, "from");
        Scribe_Values.Look(ref via, "via");
        Scribe_Values.Look(ref round, "round");
        Scribe_Values.Look(ref share, "share");
        Scribe_Values.Look(ref knew, "knew");
        Scribe_Values.Look(ref flown, "flown");
        Scribe_Values.Look(ref homeAt, "homeAt", -1);
        Scribe_Values.Look(ref left, "left");
    }
}

/// <summary>What the faction asked says of the way there, and the ways they would take.</summary>
/// <param name="Text">What threatens it, with the chance of losing them.</param>
/// <param name="Straight">The offer as it stands.</param>
/// <param name="Round">The same by a safer way, or null where there is none.</param>
public sealed record DispatchWayChoice(string Text, DispatchOffer Straight, string StraightLabel, DispatchOffer? Round, string RoundLabel);

/// <summary>Works out the way an offer takes (Framework 0.458.0). Only as it is chosen; nothing is kept.</summary>
public static class DispatchWays
{
    static SkyWay Way(DispatchOffer offer) => new(offer.Def.Traveller(offer.Ask.Sender), offer.Ask.StartFor(offer.Target.Tile), offer.Target.Tile);

    /// <summary>The chance of losing them: there, and home again where somebody comes to work.</summary>
    static double Chance(DispatchOffer offer, List<SkyThreat> threats) => Skies.Skies.Chance(offer.Visit != null ? threats.Concat(threats) : threats);

    /// <summary>The way an order takes out (Framework 0.461.0), whether or not it can be lost on it; null once it is there, or where there is no ground under it. For whoever shows it.</summary>
    public static SkyWay? Out(DispatchOrder order)
    {
        if (order.fate != DispatchFate.OnItsWay || order.waitingSince >= 0 || order.target?.Tile is not { Valid: true } to) return null;
        SkyWay way = order.way?.To(order, to) ?? new SkyWay(order.def.Traveller(order.sender), new DispatchAsk(order.sender, null, null, order.receiver).StartFor(to), to);
        return way.Known ? way : null;
    }

    /// <summary>The offer with its way, straight there and nothing said of it: for whoever asks without asking about dangers.</summary>
    internal static DispatchWay? Plain(DispatchOffer offer) => FrameworkMod.Settings.helpersShotDown && Way(offer) is { Known: true } way ? new DispatchWay(way, StoryMercy.Share(), knew: false) : null;

    /// <summary>
    /// What there is to choose of the way there, or null when there is nothing to say of it. Whoever is asked names what they know of, so the player knows of those sites from now on.
    /// </summary>
    public static DispatchWayChoice? For(DispatchOffer offer)
    {
        if (!FrameworkMod.Settings.helpersShotDown || !offer.Ask.Receiver.IsPlayer || Way(offer) is not { Known: true } straight) return null;
        float share = StoryMercy.Share();
        List<SkyThreat> threats = Skies.Skies.Along(straight, share);
        double chance = Chance(offer, threats);
        if (chance < Skies.Skies.WorthSaying) return null;
        Skies.Skies.Name(threats);
        var text = new List<string>
        {
            "PhobosDispatch_WayDanger".Translate(offer.Ask.Sender.Name.Named("FACTION"), threats.OrderByDescending(static t => t.Chance).Select(Line).ToLineList("  - ").Named("THREATS"),
                SkyRule.Percent(chance).Named("CHANCE")).Resolve(),
        };
        if (offer.Visit != null) text.Add("PhobosDispatch_WayBothWays".Translate().Resolve());
        if (threats.Exists(static t => t.By is { IsPlayer: true })) text.Add("PhobosDispatch_WayOwn".Translate().Resolve());
        if (offer.Def.lostRideGoodwill > 0) text.Add("PhobosDispatch_WayBlame".Translate(offer.Def.lostRideGoodwill.Named("GOODWILL")).Resolve());
        DispatchOffer? roundOffer = null;
        string roundLabel = "";
        if (Skies.Skies.Round(straight, share) is { } round)
        {
            int later = Math.Max(GenDate.TicksPerHour / 2, offer.Def.Longer(straight.Tiles, round.Tiles));
            roundOffer = offer with { Way = new DispatchWay(round, share, knew: false), DelayTicks = offer.DelayTicks + later };
            roundLabel = "PhobosDispatch_WayRound".Translate(SkyRule.Percent(Chance(offer, Skies.Skies.Along(round, share))).Named("CHANCE"), later.ToStringTicksToPeriod().Named("TIME")).Resolve();
            if (Seen.Wants("dispatch.way-round")) Seen.Note("dispatch.way-round", null, WorldPlaces.DistanceText((float)straight.Tiles) + " or " + WorldPlaces.DistanceText((float)round.Tiles));
        }
        else text.Add("PhobosDispatch_WayNoRound".Translate().Resolve());
        if (Seen.Wants("dispatch.way-danger")) Seen.Note("dispatch.way-danger", null, offer.Ask.Sender.Name + ": " + SkyRule.Percent(chance) + "%");
        return new DispatchWayChoice(string.Join("\n\n", text), offer with { Way = new DispatchWay(straight, share, knew: true) },
            "PhobosDispatch_WayStraight".Translate(SkyRule.Percent(chance).Named("CHANCE")).Resolve(), roundOffer, roundLabel);
    }

    /// <summary>For trying it: a loss half way, to the site nearest the way that is not the sender's own.</summary>
    internal static (SkyThreat Threat, SkyWay Way)? DevLoss(DispatchOrder order)
    {
        PlanetTile to = order.target.Tile;
        var way = new SkyWay(order.def.Traveller(order.sender), new DispatchAsk(order.sender, null, null, order.receiver).StartFor(to), to);
        if (!way.Known || WorldComponent_PhobosSkies.Current is not { } skies) return null;
        SkySite? site = skies.Sites.Where(s => s.Faction != order.sender).OrderBy(s => way.TilesFrom(s.Tile, out _)).FirstOrDefault();
        return site == null ? null : (new SkyThreat(DefDatabase<PhobosSkyDangerDef>.AllDefsListForReading[0], site.Says, site.Faction, 1.0, 0.5, !site.Faction.HostileTo(order.sender), site), way);
    }

    static string Line(SkyThreat threat) => (threat.Mistake ? "PhobosDispatch_WayThreatMistake" : "PhobosDispatch_WayThreat").Translate(threat.Says.Named("SITE"), SkyRule.Percent(threat.Chance).Named("CHANCE")).Resolve();
}
