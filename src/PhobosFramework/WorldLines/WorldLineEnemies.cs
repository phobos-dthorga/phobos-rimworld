using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Incidents;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>
/// Hostile towns that cut a line which passes close to them (Framework 0.457.0 for power lines, 0.853.0 for any), with the setting "Enemies cut your lines and cables" on. The storyteller has a say in how often
/// (<see cref="StoryMercy"/>), and nobody touches what the colony's people stand beside.
/// <para>Cost: nothing with the setting off, or for a kind of line nobody cuts. Otherwise once a day, each hostile town against each stretch.</para>
/// </summary>
public static class WorldLineEnemies
{
    public static bool Hostile(Settlement town) => town.Faction is { IsPlayer: false, defeated: false } faction && faction.HostileTo(Faction.OfPlayer);

    public static List<Settlement> Towns => Find.WorldObjects.Settlements.Where(Hostile).ToList();

    /// <summary>Whether it comes to it today. Asked of the storyteller each time, so that what one town has just done keeps the next from doing it the same day.</summary>
    public static bool Comes(float everyDays) => everyDays > 0f && Rand.Chance(StoryMercy.Share() / everyDays);

    /// <summary>Whether the colony's people are at a place, so that nobody dares to touch what stands there.</summary>
    public static bool Watched(PlanetTile tile) => Find.WorldObjects.ObjectsAt(tile).Any(static here => here.Faction == Faction.OfPlayer && here is Caravan or MapParent { HasMap: true });

    /// <summary>The standing stretches a town can get to.</summary>
    public static List<TStretch> Near<TStretch>(WorldLineNet<TStretch> net, Settlement town) where TStretch : WorldStretch, new() =>
        net.Stretches.Where(stretch => stretch.Live && WorldPlaces.TilesApart(stretch.a, town.Tile) <= net.Kind.enemyTiles).ToList();

    /// <summary>Those among them that nobody watches.</summary>
    public static List<TStretch> Unwatched<TStretch>(IEnumerable<TStretch> near) where TStretch : WorldStretch =>
        near.Where(static stretch => stretch.Live && !Watched(stretch.a) && !Watched(stretch.b)).ToList();

    /// <summary>One day of every hostile town near a line.</summary>
    public static void Day<TStretch>(WorldLineNet<TStretch> net) where TStretch : WorldStretch, new()
    {
        if (!FrameworkMod.Settings.powerLinesCut || net.Kind.cutEveryDays <= 0f) return;
        foreach (Settlement town in Towns)
        {
            if (!Comes(net.Kind.cutEveryDays) || !Unwatched(Near(net, town)).TryRandomElement(out TStretch cut)) continue;
            net.Fall(cut, town);
            StoryMercy.Note();
        }
    }
}
