using System.Collections.Generic;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// A plant whose arc has to be struck (Framework 0.1045.0; docs/development/machines-and-chemistry/arc-furnace-and-press.md, HM306): it reads what its power line has
/// to spare and strikes only where there is enough, so that it never blacks out a colony by surprise. Struck, it burns on until its step is done, it is
/// switched off, or the power goes.
/// </summary>
public partial class CompPhobosPlant
{
    /// <summary>How long an arc is taken to burn, hours, for what the batteries could give it.</summary>
    const double ArcHours = 4;

    bool arcStruck;
    /// <summary>What the line had to spare when it last could not strike, kilowatts, or below nothing where it does not wait to.</summary>
    [Unsaved]
    double arcSpare = -1;

    /// <summary>Its arc burns.</summary>
    public bool ArcBurns => Run is { Struck: true, WantsArc: true };

    /// <summary>What it waits for before it strikes, in words, or null.</summary>
    public string? ArcWaits => arcSpare < 0 || Run is not { Strikes: >= 0 } plant ? null
        : "PhobosPlant_ArcNeeds".Translate(plant.Spec.devices[plant.Strikes].strikes.ToString("0").Named("NEED"), arcSpare.ToString("0").Named("SPARE")).Resolve();

    void LookAtArc(PlantRun plant, bool hasPower)
    {
        if (plant.Strikes < 0) return;
        plant.Struck = arcStruck;
        arcSpare = -1;
        if (!hasPower || !plant.WantsArc)
        {
            plant.Struck = arcStruck = false;
            return;
        }
        if (arcStruck || power == null) return;
        double needs = plant.Spec.devices[plant.Strikes].strikes, spare = 0;
        if (PowerNetLedger.Read(power.PowerNet) is { } line)
        {
            // Game watts, and the batteries' watt-days.
            spare = ArcStrikeRule.Spare(PowerUnits.FromGameWatts(line.Supply) / 1000, PowerUnits.FromGameWatts(line.Draw) / 1000, PowerUnits.FromGameWatts(-power.PowerOutput) / 1000,
                PowerUnits.FromGameWatts(line.Stored) * 24 / 1000, PowerUnits.FromGameWatts(line.StoredMax) * 24 / 1000, ArcHours);
        }
        bool may = ArcStrikeRule.May(spare, needs);
        if (may) plant.Struck = arcStruck = true;
        else arcSpare = spare;
        string variant = may ? "struck" : "waits";
        if (Seen.Wants("chemistry.arc", parent, variant))
        {
            Seen.Note("chemistry.arc", parent, parent.def.defName, variant,
                new[] { new KeyValuePair<string, double>("spare", spare), new KeyValuePair<string, double>("needs", needs) });
        }
    }

    void ExposeArc() => Scribe_Values.Look(ref arcStruck, "PhobosPlant_struck");
}
