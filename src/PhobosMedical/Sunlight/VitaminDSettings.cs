using Verse;

namespace Phobos.Medical.Sunlight;

/// <summary>
/// "Vitamin D without sun" (slice sub-pe-s7; PE36 of docs/development/strategic-submarine-people.md; the owner's card pe-vitamin-d, "gated behind
/// a main menu setting or something enabled via our wizard"): off unless chosen, and offered on this mod's setup card.
/// </summary>
public class VitaminDSettings : ModSettings
{
    public bool enabled;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref enabled, "PhobosMedical_VitaminD", false);
    }
}
