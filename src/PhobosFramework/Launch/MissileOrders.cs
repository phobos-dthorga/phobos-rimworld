using System;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>
/// The one place a strike is ordered (Framework 0.747.0; docs/development/strategic-submarine-tubes.md, TB5 to TB8): whether a place may be
/// struck from where a missile stands, what the world map's targeter says over a tile, and the targeter itself. A land silo and a submarine's
/// tubes both order through it, so the rule is written once: in reach, something there, and its holder at war with the colony (card
/// tb-fire-at-whom), and either a town (struck by sums) or a place whose map is open.
/// </summary>
public static class MissileOrders
{
    /// <summary>Why a strike of this load from <paramref name="from"/> cannot go to <paramref name="to"/>, or null.</summary>
    public static string? Refusal(PlanetTile from, PhobosLaunchLoadExtension? figures, PlanetTile to)
    {
        if (figures is not { kind: LaunchLoadKind.Strike }) return "PhobosLaunchBay_NotLoaded".Translate().Resolve();
        if (!from.Valid || !to.Valid || !WorldPlaces.SameLayer(from, to)) return "PhobosLaunchBay_NotHere".Translate().Resolve();
        double km = Km(from, to);
        if (!BallisticRule.InReach(km, figures.reachKm))
            return km <= 0 ? "PhobosLaunchBay_TooNear".Translate().Resolve()
                : "PhobosLaunchBay_OutOfReach".Translate(km.ToString("#,0").Named("KM"), figures.reachKm.ToString("#,0").Named("REACH")).Resolve();
        MapParent? at = Find.WorldObjects.MapParentAt(to);
        if (at == null) return "PhobosLaunchBay_NothingThere".Translate().Resolve();
        if (at.Faction is not { } faction || faction.IsPlayer) return "PhobosLaunchBay_Ours".Translate().Resolve();
        if (!faction.HostileTo(Faction.OfPlayer)) return "PhobosLaunchBay_NotAtWar".Translate(faction.Name.Named("FACTION")).Resolve();
        if (!at.HasMap && at is not Settlement) return "PhobosLaunchBay_NoMapNoTown".Translate().Resolve();
        return null;
    }

    /// <summary>The ground distance between two tiles, in km.</summary>
    public static double Km(PlanetTile from, PlanetTile to) => WorldScaleRule.Kilometres(WorldPlaces.TilesApart(from, to));

    /// <summary>What the targeter says over a tile: why not, or how far and how long.</summary>
    public static string Look(PlanetTile from, PhobosLaunchLoadExtension? figures, PlanetTile to)
    {
        if (Refusal(from, figures, to) is { } why) return why;
        double km = Km(from, to);
        return "PhobosLaunchBay_TargetLine".Translate(km.ToString("#,0").Named("KM"), BallisticRule.FlightTicks(km).ToStringTicksToPeriod().Named("TIME")).Resolve();
    }

    /// <summary>Opens the world map's targeter for a strike from <paramref name="from"/>; <paramref name="fire"/> runs on a tile that passes.</summary>
    public static void Pick(Func<PlanetTile> from, Func<PhobosLaunchLoadExtension?> figures, Action<PlanetTile> fire)
    {
        CameraJumper.TryShowWorld();
        Find.WorldTargeter.BeginTargeting(target =>
            {
                if (Refusal(from(), figures(), target.Tile) is { } why)
                {
                    Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
                    return false;
                }
                fire(target.Tile);
                return true;
            }, canTargetTiles: true, mouseAttachment: TexCommand.Attack, closeWorldTabWhenFinished: true, onUpdate: null,
            extraLabelGetter: target => Look(from(), figures(), target.Tile), canSelectTarget: null, originForClosest: null, showCancelButton: true);
    }
}
