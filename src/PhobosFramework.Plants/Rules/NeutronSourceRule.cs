using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a neutron source must be (Framework 0.1018.0; docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, fc-s18's plan): it drives one
/// nuclear step in one vessel, and always draws more than all its neutrons give, so no plant can ever be a reactor (the owner's ruling of 15 Dec 2026, "no
/// reactor of ours, anywhere"). Game-free.
/// </summary>
public static class NeutronSourceRule
{
    const double JoulesPerKilowattHour = ProcessPlant.KilojoulesPerKilowattHour * 1000;

    /// <summary>Joules a source's own changes give for each mole of neutrons it makes: all of them happen equally often, and some may give no neutron.</summary>
    public static double OwnHeat(DeviceSpec source, out string error)
    {
        error = "";
        double heat = 0;
        int neutrons = 0;
        foreach (NuclearChangeFigures figures in source.bornBy)
        {
            if (NuclearChange.Make(figures, out string wrong) is not { } change)
            {
                error = wrong;
                return 0;
            }
            heat += change.Heat;
            neutrons += change.NeutronsOut - change.NeutronsIn;
        }
        if (source.bornBy.Count == 0) return 0;
        if (neutrons > 0) return heat / neutrons;
        error = "its own changes make no neutrons";
        return 0;
    }

    /// <summary>The least a source may draw for each mole of neutrons, kilowatt-hours: what they and the making of them give.</summary>
    public static double LeastKilowattHours(NuclearStep step, double ownHeat) => (step.Change.Heat / step.Change.NeutronsIn + ownHeat) / JoulesPerKilowattHour;

    /// <summary>What is wrong with a source, given the reaction it names (null for none).</summary>
    public static IEnumerable<string> Problems(PlantSpec plant, DeviceSpec source, ReactionFigures? reaction, NuclearStep? step)
    {
        int vessel = plant.Vessel(source.from);
        if (vessel < 0) yield return "sends its neutrons into no vessel of the plant (from)";
        else if (plant.vessels[vessel].store) yield return "sends its neutrons into a store, where nothing reacts";
        if (reaction?.nuclear == null) yield return "drives no nuclear step of the plant";
        double own = OwnHeat(source, out string error);
        if (error != "") yield return error;
        if (step == null || reaction == null) yield break;
        if (source.unpowered) yield return "takes no electricity: a source must draw more than its neutrons give";
        else if (source.kilowattHoursPerMole <= LeastKilowattHours(step, own))
            yield return "draws " + Whole(source.kilowattHoursPerMole) + " kWh a mole of neutrons, and they give " + Whole(LeastKilowattHours(step, own)) + ": it would be a reactor";
        foreach (OutletSpec outlet in source.outlets)
        {
            // Its share in the vessel is how the source knows when it is done.
            if (outlet.substance == reaction.makes[0].substance && outlet.vessel != source.from) yield return "sends " + outlet.substance + " away, and could never tell how much it has turned";
        }
    }

    static string Whole(double figure) => figure.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
}
