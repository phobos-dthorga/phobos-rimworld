using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.PowerLines;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Data along a power line (Radio 0.210.0; docs/development/remote-power.md, RP7): standing wire between two places is a slow data link as well, as real lines carry their owners' signals. Every transformer,
/// radar site and relay on the line has what it takes, and a town has it once its contract runs. Power need not flow. No weather but what brings the line down touches it, and nobody overhears it.
/// Since Radio 0.555.0 a telephone cable (<see cref="CableWays"/>) is wire too, and a faster one.
/// <para>Cost: with no line a count is read. Otherwise a look at what stands at both ends, and at which wire touches which, which the lines keep. Nothing runs on its own or is saved.</para>
/// </summary>
public static class WireWays
{
    static readonly TickCache<int, bool> anyHome = new(GenTicks.TickRareInterval, 4);

    /// <summary>Its speed each way, in bits a second, whatever its length.</summary>
    public static double Bps => RadioRulesDef.Current.lineDataBps;

    /// <summary>Whether a place can put data on the line at its tile.</summary>
    static bool IsEnd(WorldComponent_PhobosPowerLines lines, WorldObject place) => !place.Destroyed && place switch
    {
        WorldObject_PhobosRadarSite site => site.Finished,
        IMailboxSite site => site.Node() != null,
        MapParent { HasMap: true, Map.IsPlayerHome: true } home => lines.Transformers.Any(transformer => transformer.Tile == home.Tile && !transformer.parent.IsBrokenDown()),
        Settlement { Faction.IsPlayer: false } town => lines.Contracts.Any(contract => contract.town == town && contract.Started),
        _ => false,
    };

    /// <summary>How fast data crosses between two places by wire, in bits a second, or nought: the faster of a telephone cable and a power line.</summary>
    public static double SpeedBetween(WorldObject a, WorldObject b) => CableWays.SpeedBetween(a, b) is > 0 and var cable ? System.Math.Max(cable, ByPowerLine(a, b)) : ByPowerLine(a, b);

    static double ByPowerLine(WorldObject a, WorldObject b) =>
        a != b && WorldComponent_PhobosPowerLines.Current is { Spans.Count: > 0 } lines && lines.Joined(a.Tile, b.Tile) && IsEnd(lines, a) && IsEnd(lines, b) ? Bps : 0;

    /// <summary>Whether the colony's mail could go from a home by wire.</summary>
    public static bool Joins(Map home, WorldObject? far) => far != null && SpeedBetween(home.Parent, far) > 0 && MailPlaces.Passes(home.Parent) && MailPlaces.Passes(far);

    /// <summary>Whether any home has a line that ends at it: with one, the mail window is offered, a cable whose hut is dark included, so that the window does not go away with the lights.</summary>
    public static bool AnyHomeSends => Find.Maps.Exists(static map => map.IsPlayerHome && CableWays.Arrives(map)) || WorldComponent_PhobosPowerLines.Current is { Spans.Count: > 0 } && anyHome.Get(0, static _ => WorldComponent_PhobosPowerLines.Current is { } lines
        && Find.Maps.Any(map => map.IsPlayerHome && map.Parent is { } home && IsEnd(lines, home) && lines.Spans.Any(span => span.Live && span.Touches(map.Tile))));
}
