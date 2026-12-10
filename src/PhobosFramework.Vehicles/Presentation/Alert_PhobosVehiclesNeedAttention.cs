using System.Collections.Generic;
using Phobos.Framework.Interface;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// "Vehicles need attention" (Framework 0.585.0; the owner's choice by card, 10 Dec 2026: standing vehicle problems move to one grouped
/// alert). Names the player's vehicles, on their maps and in their caravans, that have a warning standing (low coolant, worn brakes,
/// radios kept off to save the start), with each warning in its own words, for as long as it stands. What counts and the words are
/// <see cref="VehicleAttention"/>'s; this only shows them.
/// </summary>
public class Alert_PhobosVehiclesNeedAttention : Alert_PhobosNamed
{
    /// <summary>Vehicles listed before the rest are counted (agent's choice: a screen's worth).</summary>
    const int Shown = 10;

    readonly List<string> troubles = new();

    public Alert_PhobosVehiclesNeedAttention() : base("PhobosVehicleSystems_AttentionAlert".Translate()) { }

    protected override TaggedString Intro => "PhobosVehicleSystems_AttentionIntro".Translate();

    protected override int MostLines => Shown;

    /// <summary>The vehicles' states move at their rare look, so the alert reads them as often.</summary>
    protected override int RecheckTicks => GenTicks.TickRareInterval;

    protected override string More(int count) => "PhobosVehicleSystems_AttentionMore".Translate(count.Named("COUNT")).Resolve();

    protected override void Collect()
    {
        foreach (Vehicles.VehiclePawn vehicle in Contracts.PlayerVehicles())
        {
            if (vehicle.GetComp<CompPhobosVehicleSystems>() is not { Usable: true } comp) continue;
            troubles.Clear();
            VehicleAttention.Troubles(comp, troubles);
            if (troubles.Count == 0) continue;
            if (Seen.Wants("vehicles.attention-alert-line", vehicle)) Seen.Note("vehicles.attention-alert-line", vehicle, string.Join(" ", troubles));
            Name(vehicle, string.Join(" ", troubles));
        }
    }

    protected override TaggedString Explain(string joinedLines) => Intro + "\n\n" + joinedLines.Replace("\n", "\n\n");
}
