using System.Collections.Generic;

namespace Phobos.VehicleSystems;

/// <summary>
/// What a powered fitting needs to work (Framework 0.115.0; owner, 13 Nov 2026: "an accessory uses up something real";
/// docs/development/vehicle-knocked-out-systems.md, W4). One shape for the winch, the field kitchen's power lead, a fridge and anything
/// after: Feeds answers whether it can run and, if not, why. Any of the three may be left out.
/// </summary>
public class FeedSpec
{
    /// <summary>The electrical load (in the vehicle's loadout) that powers it: it must be fitted, not shed, and the battery above flat.</summary>
    public string? load;
    /// <summary>A quantity of the vehicle's systems it draws on (hydraulicSupply, airPressure), and the least it needs.</summary>
    public string? quantity;
    public float atLeast;
    /// <summary>It works only with the engine running (an engine-driven pump, a power take-off).</summary>
    public bool engineRunning;
}

/// <summary>
/// Another mod's comp whose buttons do work on our systems (Framework 0.740.0): while a role it needs is wrecked, or its feed is short, every
/// button the comp shows is greyed out with the reason. The comp's own code is left as it is.
/// </summary>
public class AuthorWorkSpec
{
    /// <summary>The comp's full type name, as GarbageTruckCompactor.CompTruckCompactor.</summary>
    public string comp = "";
    /// <summary>What the work is called in the reason, as "the compactor".</summary>
    [Verse.MustTranslate] public string label = "";
    /// <summary>Roles whose parts must still work; any one wrecked stops it.</summary>
    public List<string> roles = new();
    public FeedSpec? feed;
}
