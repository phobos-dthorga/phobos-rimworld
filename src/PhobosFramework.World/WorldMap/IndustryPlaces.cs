using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld.Planet;

namespace Phobos.Framework.WorldMap;

/// <summary>Who keeps the places towns open on the world map: the mod whose towns open them registers one (D'thorga Industry).</summary>
public interface IIndustryPlacesKeeper
{
    /// <summary>How many places stand, every faction's and the abandoned ones too.</summary>
    int Count { get; }

    /// <summary>The place standing on a tile, or null.</summary>
    PlaceAt? At(PlanetTile tile);

    /// <summary>A town's places, by its ID, in the order they were opened; empty for none. What each gives is <see cref="IndustryPlaceRule.Gives"/>'s to say.</summary>
    IReadOnlyList<PlaceAt> Of(int town);

    /// <summary>The places' figures, as the keeper's rules Def gives them (Framework 0.907.0).</summary>
    IndustryPlaceFigures Figures { get; }

    /// <summary>
    /// What each town's places moved in the quadrum just worked out, by the town's ID (Framework 0.907.0): handed over once a quadrum, after the
    /// deliveries, as halls' runs are. A town with no place at work is left out.
    /// </summary>
    void Ran(int quadrum, IReadOnlyDictionary<int, IReadOnlyList<PlaceRun>> runs);
}

/// <summary>
/// Mines, farms, mills and salvage yards on the world map, as others ask for them (Framework 0.868.0; piece 3 of
/// docs/development/world-industry-slice-4.md), beside <see cref="IndustryHalls"/>: what stands on a tile, and a town's places. Who asks never names the
/// mod that keeps them. <b>Empty without a keeper</b>, and then nothing changes. A page's lines of a town's places come with its halls', through
/// <see cref="IndustryHalls.Lines"/>.
/// The sums of what towns make ask for each town's places once a quadrum, and hand back what each gave (<see cref="Ran"/>, Framework 0.907.0).
/// <para>Cost: a lookup by tile or by town; nothing is worked out here.</para>
/// </summary>
public static class IndustryPlaces
{
    // The registered keeper, or null. Not saved: the mod that keeps places registers it at start-up.
    static IIndustryPlacesKeeper? keeper;

    static readonly IReadOnlyList<PlaceAt> none = System.Array.Empty<PlaceAt>();

    /// <summary>Registers the keeper. The last registered wins, and says so in the log.</summary>
    public static void Register(IIndustryPlacesKeeper places)
    {
        if (keeper != null && keeper != places) FrameworkMod.Logger.Warn("industry places: a second keeper was registered, and replaces the first");
        keeper = places;
    }

    /// <summary>Whether any mod keeps places.</summary>
    public static bool Kept => keeper != null;

    public static int Count => keeper?.Count ?? 0;

    public static PlaceAt? At(PlanetTile tile) => keeper?.At(tile);

    public static IReadOnlyList<PlaceAt> Of(int town) => keeper?.Of(town) ?? none;

    static readonly IndustryPlaceFigures plain = new();

    /// <summary>The figures a town's places are summed by; the plain ones without a keeper.</summary>
    public static IndustryPlaceFigures Figures => keeper?.Figures ?? plain;

    public static void Ran(int quadrum, IReadOnlyDictionary<int, IReadOnlyList<PlaceRun>> runs) => keeper?.Ran(quadrum, runs);
}
