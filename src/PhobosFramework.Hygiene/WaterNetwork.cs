using System;
using System.Linq;
using DubsBadHygiene;
using Phobos.Framework.Plants;
using RimWorld;
using Verse;

namespace Phobos.Framework.Hygiene;

/// <summary>
/// Dubs Bad Hygiene's plumbing as a network a building can draw on and give to, in litres (Framework 0.894.0; docs/development/world-lines.md, WL13): the plumbing with a water tower beneath the building or
/// against its side. It gives nothing while a tower on it is contaminated, so a pipe across the country never spreads bad water. Dubs' lite mode has no plumbing.
/// </summary>
[StaticConstructorOnStartup]
public sealed class WaterNetwork : IPlantNetwork
{
    public const string Name = "DubsBadHygiene:water";

    static WaterNetwork() => PlantNetworks.Register(Name, new WaterNetwork());

    public string Label => "PhobosPipe_Plumbing".Translate().Resolve();

    public bool Joined(Thing building) => PlumbingFeed.TowerNet(building) != null;

    public double Has(Thing building) => PlumbingFeed.TowerNet(building) is { } net && !net.IsNetContaminated() ? net.WaterStorage : 0;

    public double Room(Thing building) => PlumbingFeed.TowerNet(building) is { } net ? PlumbingFeed.RoomIn(net) : 0;

    public double Take(Thing building, double units)
    {
        if (PlumbingFeed.TowerNet(building) is not { } net || net.IsNetContaminated()) return 0;
        float litres = Math.Min((float)units, net.WaterStorage);
        return litres > 0f && PlumbingFeed.TryPullFrom(net, litres, out _) == WaterDraw.Flowing ? litres : 0;
    }

    public double Give(Thing building, double units) => PlumbingFeed.TowerNet(building) is { } net ? PlumbingFeed.PushInto(net, (float)units) : 0;

    public string? Refusal(Thing building) => PlumbingFeed.TowerNet(building) is { } net && net.IsNetContaminated() ? "PhobosPipe_WaterBad".Translate().Resolve() : null;
}
