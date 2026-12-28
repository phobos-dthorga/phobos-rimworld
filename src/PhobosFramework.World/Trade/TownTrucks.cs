using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Trade;

/// <summary>
/// The way a town's own road vehicle comes to a colony with goods and goes home again (Framework 0.553.0; docs/development/mail-and-data-connections.md,
/// MD17 #2, "their truck"). The core says only what may be asked; D'thorga Vehicles does the driving (<c>TownTruckRuns</c>), so a mod without it sees
/// every truck refused, with the reason. The truck enters at the map's edge, parks near where traders wait, its driver gets out as a trader holding the
/// goods, and once they are bought (or the stay is over) gets back in and drives away.
/// <para>Who sent it is asked by its <c>owner</c> name, as registered with <see cref="Register"/>, whether its driver is still wanted: so nothing that
/// cannot be saved is kept with a run.</para>
/// </summary>
public static class TownTrucks
{
    /// <summary>The service that drives them: D'thorga Vehicles sets it at start-up; null without it.</summary>
    public static ITownTruckService? Service { get; set; }

    static readonly Dictionary<string, Func<int, bool>> wanted = new();

    /// <summary>A sender says how to ask whether a run of its, by its key, still has a reason to stay.</summary>
    public static void Register(string owner, Func<int, bool> stillWanted) => wanted[owner] = stillWanted;

    /// <summary>Whether the run's sender still wants it to stay; an unknown sender's run does not.</summary>
    public static bool StillWanted(string owner, int key) => wanted.TryGetValue(owner, out Func<int, bool>? ask) && ask(key);

    /// <summary>Why this town cannot send its truck to this map, in the player's words, or null when it can.</summary>
    public static string? Refusal(Settlement town, Map map) =>
        Service == null ? "PhobosTownTruck_NoVehicles".Translate().Resolve() : Service.Refusal(town, map);

    /// <summary>Sends the town's truck to the map now. Its driver, a trader of this kind with nothing yet to sell; null when it could not come.</summary>
    public static Pawn? Send(Settlement town, Map map, TraderKindDef kind, string owner, int key, int stayTicks) =>
        Service?.Send(town, map, kind, owner, key, stayTicks);
}

/// <summary>What D'thorga Vehicles does for <see cref="TownTrucks"/>.</summary>
public interface ITownTruckService
{
    string? Refusal(Settlement town, Map map);

    Pawn? Send(Settlement town, Map map, TraderKindDef kind, string owner, int key, int stayTicks);
}
