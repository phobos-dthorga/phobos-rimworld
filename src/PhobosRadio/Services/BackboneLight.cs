using System;
using System.Collections.Generic;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Whether a microwave link's lasers carry it now, or what keeps them from it.</summary>
public enum LightState
{
    /// <summary>No laser at either end.</summary>
    None,
    On,
    /// <summary>Only one of its dishes has one.</summary>
    OneEnd,
    /// <summary>Rain, snow, fog or blown sand.</summary>
    Weather,
    /// <summary>Smoke round a dish at home.</summary>
    Smoke,
    /// <summary>High ground, or the planet's curve, stands over the straight line, or the link goes round it by the air.</summary>
    NoSight,
    /// <summary>Too far for it.</summary>
    Far,
}

/// <summary>
/// The lasers beside two microwave dishes (Radio 0.194.0; docs/development/radio-upgrades-review.md, RU14): while light gets through, the link runs on it and is many
/// times faster; when weather closes in it goes back to its band by itself, as real paired links do. It rides on the link and never makes one: what the dishes'
/// radio cannot reach stays down [simplification].
/// <para>Cost: none with no laser. With one at each end, what the air holds over both ends is looked at with the link, and one walk over the ground between them when
/// the link is weighed afresh.</para>
/// </summary>
public static class BackboneLight
{
    const int Salt = 0x5D1E07;

    static LaserSet Set(RadioRulesDef rules) => new(rules.laserWatts, rules.laserGlassMetres, rules.laserSpreadMilliradians, rules.laserOtherLossDb);

    /// <summary>What the air holds over a tile now: its map's weather, or where no map is loaded the same made-up rain as the radio's, and fog by its own roll.</summary>
    public static LaserSky SkyAt(PlanetTile tile, RadioRulesDef rules)
    {
        if (!RadioMod.Settings.rainFadesMicrowave) return LaserSky.Clear;
        (double mm, bool freezing) = BackboneWeather.Falling(tile, rules);
        foreach (Map map in Find.Maps)
            if (map.Tile == tile)
                return new LaserSky(mm, freezing, LaserRule.VisibilityKm(map.weatherManager.CurWeatherAccuracyMultiplier, mm > 0, map.weatherManager.curWeather.sandRate > 0f));
        bool fog = mm <= 0 && tile.Valid && LaserRule.FogElsewhere(Find.WorldGrid[tile]?.rainfall ?? 0f, BackboneWeather.Roll(tile, Salt));
        return new LaserSky(mm, freezing, fog ? LaserRule.FogKm : LaserRule.ClearKm);
    }

    /// <summary>Whether smoke lies round a dish at home. One on a mast or at a post has none to see.</summary>
    static bool Smoke(Thing? dish)
    {
        if (dish is not { Spawned: true } || !dish.Map.gasGrid.AnyGasAt(dish.Position)) return false;
        foreach (IntVec3 cell in dish.OccupiedRect())
            if (dish.Map.gasGrid.DensityAt(cell, GasType.BlindSmoke) > 0) return true;
        return false;
    }

    /// <summary>What the two ends' air is now, for telling whether it changed: 0 with no laser at either.</summary>
    internal static int SignatureOf(BackboneLink link, DishFit a, DishFit b, RadioRulesDef rules)
    {
        if (!a.Laser || !b.Laser) return a.Laser || b.Laser ? 1 : 0;
        int hash = Gen.HashCombineInt(Smoke(link.a.building) ? 1 : 0, Smoke(link.b.building) ? 1 : 0);
        foreach (PlanetTile tile in new[] { link.a.place!.Tile, link.b.place!.Tile })
        {
            LaserSky sky = SkyAt(tile, rules);
            hash = Gen.HashCombineInt(hash, Gen.HashCombineInt((int)Math.Round(sky.MmPerHour * 2.0), sky.Freezing ? 1 : 0));
            hash = Gen.HashCombineInt(hash, (int)Math.Round(sky.VisibilityKm * 5.0));
        }
        return hash;
    }

    /// <summary>How its light stands, and its speed on light, in bits a second.</summary>
    internal static (LightState State, double Bps) Weigh(BackboneLink link, DishFit a, DishFit b, RadioRulesDef rules)
    {
        if (!a.Laser || !b.Laser) return (a.Laser || b.Laser ? LightState.OneEnd : LightState.None, 0);
        if (link.band!.scatter || link.Evaluation is not { } weighed || link.Nodes is not { } ends) return (LightState.NoSight, 0);
        double metres = weighed.DistanceMetres;
        double heightA = ends.A.End.AntennaHeightMetres + ends.A.SiteMetres, heightB = ends.B.End.AntennaHeightMetres + ends.B.SiteMetres;
        if (metres > Propagation.RadioHorizonMetres(heightA, heightB) || WorldTerrain.Between(ends.A.Tile, ends.B.Tile, heightA, heightB, metres, rules).OverLineMetres > 0)
            return (LightState.NoSight, 0);
        if (Smoke(link.a.building) || Smoke(link.b.building)) return (LightState.Smoke, 0);
        LaserSet set = Set(rules);
        double shower = rules.backboneRainCellKm * 1000.0;
        bool one = RadioMod.Settings.dataSpeed == DataSpeedChoice.Fixed;
        double Air(PlanetTile tile) => LaserRule.AirDb(SkyAt(tile, rules), metres, shower);
        double bps = LaserRule.Bps(LaserRule.ArrivesDbm(set, metres, Math.Max(Air(ends.A.Tile), Air(ends.B.Tile))), one);
        if (bps > 0) return (LightState.On, bps);
        return (LaserRule.Bps(LaserRule.ArrivesDbm(set, metres, LaserRule.AirDb(LaserSky.Clear, metres, shower)), one) > 0 ? LightState.Weather : LightState.Far, 0);
    }

    internal static void Note(BackboneLink link, LightState was)
    {
        if (link.Light == was || link.Light is not (LightState.On or LightState.Weather or LightState.Smoke)) return;
        string variant = link.Light == LightState.On ? "on" : "back to the radio";
        if (Seen.Wants("radio.laser-link", null, variant))
            Seen.Note("radio.laser-link", null, link.a.Label + " to " + link.b.Label + ", " + link.Light, variant,
                new[] { new KeyValuePair<string, double>("megabits", link.SlowerWay / 1e6) });
    }
}
