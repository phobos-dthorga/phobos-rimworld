using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// Trying her air and quiet on land (Framework 0.734.0; docs/development/strategic-submarine-plant.md, "Seen on land first"): nothing seals a
/// map's air until her decks exist, so these two dev actions do it for the map in view, for a copy of a save.
/// </summary>
public static class AirPlantDebug
{
    [DebugAction(DebugCategory.Name, "Air plant: breathe this map sealed for a day", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void BreatheADay()
    {
        Map map = Find.CurrentMap;
        AirSpell spell = SealedAir.Breathe(map, 24.0);
        string result = $"Sealed for a day: {spell.CandleKgBurnt:0.##} kg of candles and {spell.CanisterKgUsed:0.##} kg of lithium hydroxide used; "
            + $"{spell.OxygenShortPersonHours:0.#} person-hours short of oxygen, {spell.CarbonDioxideShortPersonHours:0.#} short of carbon dioxide taken out.";
        Log.Message("[D'thorga Framework] " + result);
        Messages.Message(result, MessageTypeDefOf.NeutralEvent, historical: false);
    }

    [DebugAction(DebugCategory.Name, "Air plant: rig this map for quiet, or lift it", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void ToggleQuiet()
    {
        Map map = Find.CurrentMap;
        bool on = !QuietOrders.IsQuiet(map);
        QuietOrders.Set(map, on);
        Messages.Message(on ? "This map is rigged for quiet: machines with a quiet rank switch off at their next look." : "Rig for quiet lifted on this map.",
            MessageTypeDefOf.NeutralEvent, historical: false);
    }
}
