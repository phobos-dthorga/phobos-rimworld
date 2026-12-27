using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld.Planet;

namespace Phobos.Framework.WorldMap;

/// <summary>Who keeps the halls inside towns: the mod whose towns build them registers one (D'thorga Industry).</summary>
public interface IIndustryHallsKeeper
{
    /// <summary>A town's halls at work, by its ID; null or empty for none. <see cref="Ran"/> answers in the same order.</summary>
    IReadOnlyList<HallAt>? At(int town);

    /// <summary>What each town's halls did in the quadrum just worked out, by its ID: handed over once a quadrum, after the deliveries.</summary>
    void Ran(int quadrum, IReadOnlyDictionary<int, HallsRun> runs);

    /// <summary>What a page says of a town's halls and works, a line each, in the game's words; empty for nothing to say.</summary>
    IReadOnlyList<string> Lines(Settlement town);

    /// <summary>The one line the world map says of a selected town's works, with the reason; null for nothing to say.</summary>
    string? MapLine(Settlement town);
}

/// <summary>
/// Halls inside towns, as the mod that sums towns' goods asks for them (Framework 0.860.0; piece 4 of docs/development/world-industry-slice-3.md):
/// their work joins what a town makes and their inputs what it needs. <b>Empty without a keeper</b>, and then nothing changes.
/// </summary>
public static class IndustryHalls
{
    // The registered keeper, or null. Not saved: the mod that keeps halls registers it at start-up.
    static IIndustryHallsKeeper? keeper;

    /// <summary>Registers the keeper. The last registered wins, and says so in the log.</summary>
    public static void Register(IIndustryHallsKeeper halls)
    {
        if (keeper != null && keeper != halls) FrameworkMod.Logger.Warn("industry halls: a second keeper was registered, and replaces the first");
        keeper = halls;
    }

    /// <summary>Whether any mod keeps halls.</summary>
    public static bool Kept => keeper != null;

    public static IReadOnlyList<HallAt>? At(int town) => keeper?.At(town);

    /// <summary>The size of a town's largest hall that makes a family of goods, or null where it has none (Framework 0.936.0): for what only a hall sells.</summary>
    public static HallSize? Making(int town, string family)
    {
        HallSize? largest = null;
        foreach (HallAt hall in keeper?.At(town) ?? System.Array.Empty<HallAt>())
            if (hall.Kind.Family == family && !(largest >= hall.Size)) largest = hall.Size;
        return largest;
    }

    public static void Ran(int quadrum, IReadOnlyDictionary<int, HallsRun> runs) => keeper?.Ran(quadrum, runs);

    public static IReadOnlyList<string> Lines(Settlement town) => keeper?.Lines(town) ?? System.Array.Empty<string>();

    public static string? MapLine(Settlement town) => keeper?.MapLine(town);
}
