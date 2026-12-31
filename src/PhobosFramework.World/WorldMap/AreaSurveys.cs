using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>A round piece of country to be looked over on one order (Framework 0.1059.0): its middle, how many tiles out it reaches, and every tile in it.</summary>
public sealed class SurveyArea
{
    /// <summary>The farthest an area may reach, so a list of its tiles stays small [A].</summary>
    public const int MostRadius = 20;

    readonly HashSet<int> inside = new();

    public PlanetTile Centre { get; }
    public int Radius { get; }
    /// <summary>Its tiles, land and water, the middle first and then ring by ring.</summary>
    public IReadOnlyList<PlanetTile> Tiles { get; }

    public SurveyArea(PlanetTile centre, int radius)
    {
        (Centre, Radius) = (centre, Mathf.Clamp(radius, 1, MostRadius));
        var tiles = new List<PlanetTile> { centre };
        inside.Add(centre.tileId);
        var neighbours = new List<PlanetTile>();
        for (int ring = 0, from = 0; ring < Radius; ring++)
        {
            int to = tiles.Count;
            for (; from < to; from++)
            {
                neighbours.Clear();
                Find.WorldGrid.GetTileNeighbors(tiles[from], neighbours);
                foreach (PlanetTile next in neighbours)
                    if (inside.Add(next.tileId)) tiles.Add(next);
            }
        }
        Tiles = tiles;
    }

    public bool Has(PlanetTile tile) => tile.Layer == Centre.Layer && inside.Contains(tile.tileId);
}

/// <summary>Somebody or something that could survey an area, as a list shows it.</summary>
/// <param name="Id">Known to who offered it, for the whole of a game.</param>
/// <param name="Says">What it would take, or how far its order has come, in the player's words.</param>
/// <param name="Refused">Why it cannot go now; null when it can.</param>
/// <param name="OnOrder">Whether it is surveying an area now.</param>
/// <param name="Where">What a click on it goes to.</param>
public sealed record SurveyParty(int Id, string Name, Texture2D Icon, Color Tint, string Says, string? Refused, bool OnOrder, GlobalTargetInfo Where);

/// <summary>One way of surveying an area: caravans, aircraft or satellites, each said by the mod or part that has them.</summary>
public interface ISurveyParties
{
    /// <summary>What they are called together, as the heading of a list.</summary>
    string Title { get; }

    /// <summary>What they learn and what it takes, in a line.</summary>
    string Tip { get; }

    /// <summary>Where the heading comes among the others, the lowest first.</summary>
    int Order { get; }

    /// <summary>Everybody who could be asked. Null for the area while none is picked: then only what they do now is said.</summary>
    IEnumerable<SurveyParty> For(SurveyArea? area);

    /// <summary>Sends one off, telling the player what it does or why it does not.</summary>
    void Send(int id, SurveyArea area);

    /// <summary>Takes its order back.</summary>
    void CallOff(int id);
}

/// <summary>
/// Everybody who can survey an area of the world map on one order (Framework 0.1059.0; PR8, PR10 and PR11 in docs/development/world/prospecting.md). Each way registers itself at start-up,
/// and whoever shows the list asks here. Holds nothing of a game.
/// </summary>
public static class AreaSurveys
{
    static readonly List<ISurveyParties> ways = new();

    public static IReadOnlyList<ISurveyParties> Ways => ways;

    public static void Register(ISurveyParties way)
    {
        ways.Add(way);
        ways.SortStable(static (a, b) => a.Order.CompareTo(b.Order));
    }
}
