using Phobos.Framework.Rules;
using Phobos.VehicleSystems;

namespace Phobos.Framework.Machines;

/// <summary>
/// How fast the parts of working machines wear, as the player has it: "Parts of working machines wear" and "How fast they wear" (Framework
/// 0.438.0 for buildings; vehicles too since 0.627.0, the owner's card of 12 Dec 2026, "Cover vehicles too"). Off, nothing wears through
/// use: no tread, pad, clutch, filter, battery or hot-section life is spent, and no wear breakdown is rolled. Damage is never wear: a hit,
/// a fire, a hard landing, oil starvation and an overheat still cost what they cost.
/// </summary>
public static class MachineWear
{
    /// <summary>0 with wear off; otherwise the chosen pace (1 is the authored pace).</summary>
    public static double Factor => WearRule.Factor(FrameworkMod.Settings.plantPartsWear, FrameworkMod.Settings.plantWearPace);

    /// <summary>
    /// A change the machine's own system makes to one of its quantities, scaled by the wear setting when that quantity is wear and the
    /// change spends it (a positive change to wear that rises, a negative one to what fades). Anything else passes unchanged.
    /// </summary>
    public static float Scale(MachineContext context, string quantity, float change)
    {
        PhobosMachineSystemDef spec = context.Machine.Spec;
        int index = spec.QuantityIndex(quantity);
        if (index < 0 || change == 0f) return change;
        return Spends(spec.quantities[index].wears, change > 0f) ? (float)(change * Factor) : change;
    }

    /// <summary>Whether a change that way spends a quantity that wears that way: up for wear that rises, down for what fades.</summary>
    public static bool Spends(QuantityWear wears, bool rising) => wears == QuantityWear.Rises ? rising : wears == QuantityWear.Fades && !rising;
}
