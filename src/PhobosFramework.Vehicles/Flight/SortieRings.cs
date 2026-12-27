using System;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// How far an aircraft reaches, drawn on the world map while a place is picked for its mission (Framework 0.922.0, slice ar-s3;
/// docs/development/aircraft-attack-runs.md, AR29): three rings, each its own pattern and named in words. Inside the whole line it can fight for the time
/// last chosen and come home; inside the dashed line it gets there and home; inside the dotted line it only gets there. The figures are
/// <see cref="SortieRule"/>'s, the same the order is judged by. Worked out twice a second while the picking lasts, and nothing at any other time.
/// </summary>
sealed class SortieRings
{
    /// <summary>How often the reach is worked out again while a place is picked, seconds of real time: one in the air burns fuel and moves meanwhile.</summary>
    const float LookSeconds = 0.5f;
    const float LineWidth = 0.6f;

    readonly CompPhobosFlight flight;
    float nextLook;
    Vector3 centre, towards;
    // The most she can fly in all with the time over the place, and with none; and how far off home is. Radians of the planet.
    double fight, both, away;
    int hours;
    bool shown, hasHome;

    public SortieRings(CompPhobosFlight flight) => this.flight = flight;

    public void Draw()
    {
        if (Time.realtimeSinceStartup >= nextLook) Look();
        if (!shown) return;
        if (hasHome)
        {
            // The words of the inner two stand at opposite ends, since the lines themselves may lie close together.
            Ring(1, fight, KitColours.Good, KitLinePattern.Whole, Math.PI, "PhobosMission_RingFight".Translate(Sorties.HoursText(hours).Named("TIME")).Resolve());
            Ring(2, both, KitColours.Caution, KitLinePattern.Dashed, 0, "PhobosMission_RingHome".Translate().Resolve());
        }
        double oneWay = both;
        if (oneWay <= 0) return;
        KitGlobe.Loop(centre, towards, _ => oneWay, KitGlobe.LineMaterial(KitColours.Bad), LineWidth, KitLinePattern.Dotted);
        if (oneWay < Math.PI) Label(3, 0, oneWay, KitColours.Bad, "PhobosMission_RingOneWay".Translate().Resolve());
    }

    void Ring(int order, double total, Color colour, KitLinePattern pattern, double labelAt, string label)
    {
        if (total <= away) return;
        KitGlobe.Loop(centre, towards, bearing => SortieRule.Reach(total, away, bearing), KitGlobe.LineMaterial(colour), LineWidth, pattern);
        double reach = SortieRule.Reach(total, away, labelAt);
        if (reach is > 0 and < Math.PI) Label(order, labelAt, reach, colour, label);
    }

    void Label(int order, double bearing, double reach, Color colour, string text) =>
        KitGlobe.Mark(new KitGlobeMark((typeof(SortieRings), order), KitGlobe.PointFrom(centre, towards, bearing, reach), PlanetTile.Invalid)
        {
            Shape = KitMarkShape.Beside, Colour = colour, Label = text, LabelShow = KitLabelShow.Always, Order = order - 10, ReadOnly = true,
        });

    void Look()
    {
        nextLook = Time.realtimeSinceStartup + LookSeconds;
        shown = false;
        PlanetTile from = Sorties.TileOf(flight.Vehicle);
        if (!from.Valid || flight.Sortie() is not { } rule) return;
        double perTile = 1.0 / Math.Max(1f, WorldPlaces.TilesOfAngle(1f));
        hours = flight.SortieHours;
        centre = Find.WorldGrid.GetTileCenter(from);
        MapParent? home = AircraftHome.PlaceFor(flight, flight.Vehicle.Spawned ? flight.Vehicle.Map : null, from);
        hasHome = home != null && WorldPlaces.SameLayer(from, home.Tile);
        towards = hasHome ? Find.WorldGrid.GetTileCenter(home!.Tile) : Vector3.up;
        away = hasHome ? Vector3.Angle(centre, towards) * Mathf.Deg2Rad : 0;
        // Home where she stands: the rings are round, and measured from north.
        if (away < 1e-4) (away, towards) = (0, Vector3.up);
        fight = rule.MostTilesFor(hours) * perTile;
        both = rule.MostTilesFor(0) * perTile;
        shown = true;
    }
}
