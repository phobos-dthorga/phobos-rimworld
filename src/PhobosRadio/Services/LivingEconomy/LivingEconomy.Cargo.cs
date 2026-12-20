using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld.Planet;

namespace Phobos.Radio.Services;

/// <summary>
/// Real cargo, the economy's half (Radio 0.440.0 with Framework 0.652.0; docs/development/living-region.md, section I, LR47 to LR49): what a port
/// can spare to load, how much a port needs a hold, and what food landed does there. Every sum is <see cref="CargoRule"/>'s.
/// </summary>
public static partial class LivingEconomy
{
    /// <summary>A port's last kept harvest share, or -1 where none is kept yet.</summary>
    static float LastHarvest(EconomyPlace? place) => place is { shares.Count: > 0 } ? place.shares[place.shares.Count - 1] : -1f;

    /// <summary>What a ship loads at her port (LR47): an ordinary arrival's silver by the port's gap and its last harvest; ordinary for a port not
    /// measured yet, or with the economy off. Since world industry's slice 2, piece 4 (the owner's card wi2-ship-holds), in the mix of her port's spare
    /// by family where world industry knows it (<see cref="GoodsLoads.Mix"/>).</summary>
    public static CargoManifest CargoFor(Settlement port)
    {
        EconomyPlace? place = Of(port);
        double gap = place is { outputs.Count: >= 2 } ? place.Gap(F) : 0.0;
        return CargoRule.Load(F.arrivalSilver, gap, LastHarvest(place), GoodsLoads.Mix(port));
    }

    /// <summary>How much a port needs this hold (LR48): its want of food from its last harvest, and its hardship.</summary>
    public static double NeedFor(Settlement port, CargoManifest cargo) => CargoRule.Need(cargo, CargoRule.FoodNeed(LastHarvest(Of(port))), Hardship(port));

    /// <summary>The trade between two towns lately, in silver, as the economy keeps its partners'; nothing for towns not measured.</summary>
    public static double TradeBetween(Settlement from, Settlement to) =>
        Of(from) is { } place && place.partners.TryGetValue(to.ID, out double silver) ? silver : 0.0;

    /// <summary>
    /// A ship landed her food at a port (LR49): the share the rule gives counts in its next output as recovery, up to what its harvest fell short;
    /// nothing where its harvest was ordinary, as her trade was counted on arrival already.
    /// </summary>
    internal static void FedBySea(Settlement port, double food, string ship)
    {
        if (food < 1.0 || Measured(port) is not { } place) return;
        double recovery = CargoRule.FoodRecovery(food, LastHarvest(place), PeopleOf(port), F);
        if (recovery <= 0.0) return;
        place.now.fedBySea += recovery;
        Store?.Changed();
        if (Seen.Wants("radio.economy-measured", null, "fed by sea"))
            Seen.Note("radio.economy-measured", null, ship + " at " + port.LabelCap, "fed by sea",
                new[] { new KeyValuePair<string, double>("food", food), new KeyValuePair<string, double>("recovery", recovery) });
    }
}
