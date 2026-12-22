using System;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>
/// The one place a strike is ordered (Framework 0.747.0; docs/development/strategic-submarine-tubes.md, TB5 to TB8): whether a place may be
/// struck from where a missile stands, what the world map's targeter says over a tile, and the targeter itself. A land silo and a submarine's
/// tubes both order through it, so the rule is written once: in reach, something there that is not ours, and either a town (struck by sums)
/// or a place whose map is open. Whom to strike is the player's alone (the owner's card tb-fire-at-whom, 17 Dec 2026: "Shouldn't this be under
/// the manual control and operation of the player? If they wish to even attack an ally, that's on them"): since Framework 0.751.0 a faction
/// not at war with the colony may be struck too, the targeter says it would start a war, and the strike makes it hostile as it lands, by the
/// game's own goodwill (<see cref="MissileStrikes"/>).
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
        if (!at.HasMap && at is not Settlement) return "PhobosLaunchBay_NoMapNoTown".Translate().Resolve();
        return null;
    }

    /// <summary>The faction a strike at this tile would turn into an enemy, or null: nobody there, ours, or already at war with us.</summary>
    public static Faction? WouldStartWar(PlanetTile to) =>
        Find.WorldObjects.MapParentAt(to)?.Faction is { IsPlayer: false } faction && !faction.HostileTo(Faction.OfPlayer) ? faction : null;

    /// <summary>The same for one missile (Framework 0.850.0): a decoy carries nothing and starts no war.</summary>
    public static Faction? WouldStartWar(PhobosLaunchLoadExtension? figures, PlanetTile to) => figures is { warhead: WarheadKind.Decoy } ? null : WouldStartWar(to);

    /// <summary>The ground distance between two tiles, in km.</summary>
    public static double Km(PlanetTile from, PlanetTile to) => WorldScaleRule.Kilometres(WorldPlaces.TilesApart(from, to));

    /// <summary>What the targeter says over a tile: why not, or how far and how long.</summary>
    public static string Look(PlanetTile from, PhobosLaunchLoadExtension? figures, PlanetTile to)
    {
        if (Refusal(from, figures, to) is { } why) return why;
        double km = Km(from, to);
        string line = "PhobosLaunchBay_TargetLine".Translate(km.ToString("#,0").Named("KM"), figures!.FlightTicks(km).ToStringTicksToPeriod().Named("TIME")).Resolve();
        return WouldStartWar(figures, to) is { } faction ? line + "\n" + "PhobosLaunchBay_StartsWar".Translate(faction.Name.Named("FACTION")).Resolve() : line;
    }

    /// <summary>
    /// The targeter's line, and the act-of-war mark beside the cursor over a place the strike would turn into an enemy. The game asks for the
    /// line from inside its own drawing of the targeter, so the mark is drawn there, beside the game's own pointer icon (32 px, 8 px off the cursor).
    /// </summary>
    static string LookAndMark(PlanetTile from, PhobosLaunchLoadExtension? figures, PlanetTile to)
    {
        if (to.Valid && WouldStartWar(figures, to) != null && Event.current is { type: EventType.Repaint })
        {
            Vector2 mouse = Event.current.mousePosition;
            GUI.DrawTexture(new Rect(mouse.x + 44f, mouse.y + 8f, 32f, 32f), LaunchIcons.ActOfWar);
        }
        return Look(from, figures, to);
    }

    /// <summary>Opens the world map's targeter for a strike from <paramref name="from"/>; <paramref name="fire"/> runs on a tile that passes.</summary>
    public static void Pick(Func<PlanetTile> from, Func<PhobosLaunchLoadExtension?> figures, Action<PlanetTile> fire) => Pick(from, figures, fire, closeWorldTab: true);

    /// <summary>The same; <paramref name="closeWorldTab"/> false leaves the player on the world map, for a panel open there (Framework 0.850.0).</summary>
    public static void Pick(Func<PlanetTile> from, Func<PhobosLaunchLoadExtension?> figures, Action<PlanetTile> fire, bool closeWorldTab)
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
            }, canTargetTiles: true, mouseAttachment: TexCommand.Attack, closeWorldTabWhenFinished: closeWorldTab, onUpdate: null,
            extraLabelGetter: target => LookAndMark(from(), figures(), target.Tile), canSelectTarget: null, originForClosest: null, showCancelButton: true);
    }
}
