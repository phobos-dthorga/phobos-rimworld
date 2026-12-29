using System;
using System.Collections.Generic;
using Phobos.Framework.Space;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>How a thing in orbit stands towards the player.</summary>
public enum OrbitStand
{
    /// <summary>Not known yet: the mod that made it has not said whose it is.</summary>
    Unknown,
    /// <summary>Nobody's: a wreck, a rock.</summary>
    Nobody,
    /// <summary>A faction's that is not at war with the player.</summary>
    Peace,
    /// <summary>An enemy's.</summary>
    Hostile,
    /// <summary>The player's own.</summary>
    Ours,
}

/// <summary>
/// What our radar and our missile ask about a thing in orbit, whichever mod made it (Radio 0.603.0; docs/development/things-in-orbit.md, TO1;
/// the owner's card hb-orbit-targets, 29 Dec 2026: "Both, through one seam"). This class answers for the game's own things and for any mod
/// nobody has written a source for: one radar size, one height, found only by our radar. A mod whose things are its own kind gets a source that
/// answers better.
/// </summary>
public class OrbitSource
{
    /// <summary>Whether this source answers for the thing.</summary>
    public virtual bool Speaks(WorldObject thing) => false;

    /// <summary>Called once at each look, before the source is asked about anything: where it reads what does not change within one look.</summary>
    public virtual void LookStarts()
    {
    }

    /// <summary>The mod that made it told the player of it, as a quest does: never hidden (TO6).</summary>
    public virtual bool Told(WorldObject thing) => false;

    /// <summary>The mod that made it shows it only once it is found by its own rules, so it is no find of ours to make (TO3).</summary>
    public virtual bool FoundByItsOwnRules(WorldObject thing) => false;

    /// <summary>A ship of the player's up there sees it now, by that mod's own rules, though no radar on the ground does (TO4).</summary>
    public virtual bool InAShipsSight(WorldObject thing) => false;

    /// <summary>Its radar size, in m².</summary>
    public virtual float SquareMetres(WorldObject thing, RadioRulesDef rules) => rules.orbitObjectSquareMetres;

    /// <summary>How high it circles, in metres.</summary>
    public virtual double HeightMetres(WorldObject thing, RadioRulesDef rules) =>
        thing is WorldObject_PhobosSpaceThing up ? up.HeightMetres : rules.orbitHeightMetres;

    /// <summary>How it stands towards the player, and whose it is where that is known.</summary>
    public virtual OrbitStand Stand(WorldObject thing, out Faction? faction)
    {
        faction = thing.Faction;
        return StandOf(faction);
    }

    /// <summary>Places the mod that made them keeps hidden until something finds them (TO5). They have no world object yet.</summary>
    public virtual IEnumerable<HiddenInOrbit> Hidden(RadioRulesDef rules) => Array.Empty<HiddenInOrbit>();

    /// <summary>The line its info pane gains, or null where the game's own lines say enough (TO7).</summary>
    public virtual string? StandLine(WorldObject thing) => null;

    protected static OrbitStand StandOf(Faction? faction) =>
        faction == null ? OrbitStand.Nobody
        : faction.IsPlayer ? OrbitStand.Ours
        : faction.HostileTo(Faction.OfPlayer) ? OrbitStand.Hostile
        : OrbitStand.Peace;
}

/// <summary>
/// A place in orbit that the mod that made it still hides (Radio 0.604.0, TO5): the tile it lies over, its radar size, and how that mod shows it
/// (null where it could not, as where the tile is taken).
/// </summary>
public readonly record struct HiddenInOrbit(PlanetTile Tile, float SquareMetres, Func<WorldObject?> Show);

/// <summary>What was asked of a thing's source at a look, kept until the next one.</summary>
public readonly record struct OrbitFacts(bool Told, bool FoundByItsOwnRules, bool InAShipsSight);

/// <summary>
/// The one list of things in orbit: which source answers for a thing. A source is made only for a mod that is active, so without one there is
/// nothing to ask but the game's own.
/// </summary>
public static class OrbitThings
{
    static readonly OrbitSource Plain = new();
    static List<OrbitSource>? sources;

    static List<OrbitSource> Sources => sources ??= Made();

    static List<OrbitSource> Made()
    {
        var made = new List<OrbitSource>();
        if (HardBurnOrbit.Make() is { } hardBurn) made.Add(hardBurn);
        return made;
    }

    /// <summary>The source that answers for this thing.</summary>
    public static OrbitSource For(WorldObject thing)
    {
        foreach (OrbitSource source in Sources)
            if (source.Speaks(thing)) return source;
        return Plain;
    }

    /// <summary>A look begins: what the sources kept for the last one is read afresh.</summary>
    public static void LookStarts()
    {
        foreach (OrbitSource source in Sources) source.LookStarts();
    }

    public static OrbitFacts Facts(WorldObject thing)
    {
        OrbitSource source = For(thing);
        return new OrbitFacts(source.Told(thing), source.FoundByItsOwnRules(thing), source.InAShipsSight(thing));
    }

    /// <summary>Every place in orbit some mod still hides, in a list of its own, so that showing one does not disturb the reading.</summary>
    public static List<HiddenInOrbit> Hidden(RadioRulesDef rules)
    {
        var hidden = new List<HiddenInOrbit>();
        foreach (OrbitSource source in Sources) hidden.AddRange(source.Hidden(rules));
        return hidden;
    }

    /// <summary>Whether any mod in the game puts places in orbit of its own up there, and may hide them.</summary>
    public static bool AnySource => Sources.Count > 0;

    /// <summary>The direction from the planet's centre to it, as long as the map's own units.</summary>
    public static Vector3 Direction(WorldObject thing) =>
        thing is WorldObject_PhobosSpaceThing up ? up.Direction : Find.WorldGrid.GetTileCenter(thing.Tile);

    /// <summary>
    /// Whether this radar sees it now: above its horizon, and within the radar sum's range for the thing's size, clear of rain and clutter
    /// [simplification, as <see cref="GameComponent_PhobosOrbitWatch"/> says].
    /// </summary>
    public static bool Sees(CompRadar radar, WorldObject thing, RadioRulesDef rules)
    {
        OrbitSource source = For(thing);
        return Sees(radar, Direction(thing), source.HeightMetres(thing, rules), source.SquareMetres(thing, rules), rules);
    }

    /// <summary>The same for a place that has no world object, such as one another mod still hides.</summary>
    public static bool Sees(CompRadar radar, Vector3 there, double heightMetres, float squareMetres, RadioRulesDef rules)
    {
        PlanetTile home = radar.parent.Map.Tile;
        if (!home.Valid) return false;
        double angle = Vector3.Angle(Find.WorldGrid.GetTileCenter(home), there) * Mathf.Deg2Rad;
        return SpaceSightRule.Sees(angle, rules.orbitPlanetRadiusMetres, heightMetres, radar.ClearRangeMetres(squareMetres));
    }

    /// <summary>The colony's working long-range radars that look into orbit; null when there is none, the usual case.</summary>
    public static List<CompRadar>? Eyes()
    {
        List<CompRadar>? eyes = null;
        foreach (Map map in Find.Maps)
        {
            if (map.GetComponent<MapComponent_PhobosRadar>() is not { } picture) continue;
            foreach (CompRadar radar in picture.Radars)
            {
                if (radar.Working && radar.parent.Faction == Faction.OfPlayer
                    && RadioUpgrades.Figure(radar.parent, GameComponent_PhobosOrbitWatch.SurveillanceFigure, 0f) >= 1f)
                    (eyes ??= new List<CompRadar>()).Add(radar);
            }
        }
        return eyes;
    }
}

/// <summary>The part another mod's place in orbit is given by our patch, so that its info pane says whose it is (TO7). It holds nothing.</summary>
public class WorldObjectCompProperties_PhobosOrbitStand : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosOrbitStand() => compClass = typeof(WorldObjectComp_PhobosOrbitStand);
}

public class WorldObjectComp_PhobosOrbitStand : WorldObjectComp
{
    public override string CompInspectStringExtra() => OrbitThings.For(parent).StandLine(parent) ?? string.Empty;
}
