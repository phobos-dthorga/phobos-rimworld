using System;
using System.Collections.Generic;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>What a carrier of patients can give them, beyond a doctor's tending (slice 27 of the 6 Dec 2026 round; FDP7).</summary>
[Flags]
public enum CarriedCareKind
{
    None = 0,
    /// <summary>Oxygen at every place: a vehicle's cabin oxygen concentrator, fed and running.</summary>
    Oxygen = 1,
}

/// <summary>
/// Care given to patients carried by something that is not a bed (slice 27 of the 6 Dec 2026 round; FDP7 in
/// docs/development/vehicle-fittings-depth.md): a vehicle's litters say what they can give (<see cref="CarriedCareKind"/>) to whom, each
/// pass, and the mod that owns a treatment registers how to give it, so neither references the other. D'thorga Medical gives its oxygen
/// treatment to a litter patient who needs it while the vehicle's cabin oxygen works. Nothing is saved; mods register at start-up.
/// <para>Cost: nothing with no carer registered or no care to give; otherwise each carer once a pass of the carrier (every 250 ticks for
/// the litters, while anyone lies on one).</para>
/// </summary>
public static class CarriedCare
{
    /// <summary>A carer: given the carrier, its patients, the care it can give now and the ticks since its last pass, it gives what it owns.</summary>
    public delegate void Carer(Thing carrier, IReadOnlyList<Pawn> patients, CarriedCareKind care, int intervalTicks);

    static readonly List<Carer> carers = new();

    public static void Register(Carer carer)
    {
        if (!carers.Contains(carer)) carers.Add(carer);
    }

    /// <summary>Whether any mod gives carried care: with none, a carrier need not work out what it could give.</summary>
    public static bool Any => carers.Count > 0;

    /// <summary>Gives the carrier's patients what every registered carer owns of this care.</summary>
    public static void Give(Thing carrier, IReadOnlyList<Pawn> patients, CarriedCareKind care, int intervalTicks)
    {
        if (care == CarriedCareKind.None || patients.Count == 0) return;
        for (int i = 0; i < carers.Count; i++) carers[i](carrier, patients, care, intervalTicks);
    }
}
