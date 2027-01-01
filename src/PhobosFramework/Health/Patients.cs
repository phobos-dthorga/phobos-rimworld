using RimWorld;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>Who a pawn is to the colony's doctors. The order of the checks matters: a slave is also the player's, a prisoner is also hosted.</summary>
public enum PatientGroup
{
    Colonist,
    Slave,
    Prisoner,
    Guest,
}

/// <summary>Where a treatment finds its patient (Framework 0.399.0, the one patient rule: <see cref="Patients.Treatable"/>).</summary>
public enum PatientPlace
{
    /// <summary>Downed or in a bed: where most treatments are given.</summary>
    Lying,
    /// <summary>In a bed: a bed's own machines.</summary>
    InBed,
    /// <summary>Downed and not in a bed: carried somewhere first, such as a pressure chamber.</summary>
    OnTheGround,
    /// <summary>Anywhere, up and about included: a medicine someone can be handed on their feet, such as radiation pills.</summary>
    Anywhere,
}

/// <summary>Why the one patient rule refuses someone, in the order it asks: who they are, where they are, the care setting, then a rage.</summary>
public enum PatientRefusal
{
    None,
    NotPatient,
    NotThere,
    Care,
    Raging,
}

/// <summary>
/// Which pawns the player's doctors look after, and under what care. One answer for every Phobos mod, so a patient Emergency
/// Dosing treats is a patient Triage triages. Nothing here changes game state.
/// </summary>
public static class Patients
{
    /// <summary>Spawned, alive, humanlike, past babyhood, and the player's own or the player's guest or prisoner. Never a body with nobody in it, which the game counts as a guest
    /// once it lies in a bed (Framework 0.1066.0, SV99).</summary>
    public static bool IsPlayersPerson(Pawn pawn) =>
        pawn.Spawned && !pawn.Dead && pawn.RaceProps.Humanlike && pawn.health?.hediffSet != null
        && !DevelopmentalStageExtensions.Baby(pawn.DevelopmentalStage)
        && (pawn.Faction == Faction.OfPlayer || pawn.HostFaction == Faction.OfPlayer) && !EmptyBodies.IsEmpty(pawn);

    /// <summary>
    /// One of the colony's people with a flesh body: what every Phobos treatment needs before anything else. A vehicle is a pawn to
    /// the game but not humanlike, so it never passes (the owner's game, 7 Nov 2026, showed a tank checked as a patient).
    /// </summary>
    public static bool IsFleshPerson(Pawn pawn) => IsPlayersPerson(pawn) && pawn.RaceProps.IsFlesh;

    /// <summary>
    /// One of the player's own animals with a flesh body (Framework 0.351.0, for D'thorga Medical's care of animals): spawned, alive, an
    /// animal by its race, and the player's. Which of them a mod looks after (bonded, with a master) is that mod's own choice.
    /// </summary>
    public static bool IsPlayersAnimal(Pawn pawn) =>
        pawn.Spawned && !pawn.Dead && pawn.RaceProps.Animal && pawn.RaceProps.IsFlesh && pawn.health?.hediffSet != null
        && pawn.Faction == Faction.OfPlayer;

    /// <summary>Lying down where a doctor can treat them: downed, or in a bed.</summary>
    public static bool IsLyingDown(Pawn pawn) => pawn.Downed || pawn.InBed();

    /// <summary>Downed and not in a bed: where field care is given, and where it gives way to anyone who would carry them to one.</summary>
    public static bool OnTheGround(Pawn pawn) => pawn.Downed && !pawn.InBed();

    /// <summary>A patient a doctor can treat where they lie: one of the colony's flesh people, downed or in bed. Each mod adds its own
    /// need and care-setting check on top.</summary>
    public static bool IsLyingPatient(Pawn pawn) => IsFleshPerson(pawn) && IsLyingDown(pawn);

    /// <summary>The group a player's person belongs to, or null for anyone the doctors do not look after.</summary>
    public static PatientGroup? GroupOf(Pawn pawn)
    {
        if (!IsPlayersPerson(pawn)) return null;
        if (pawn.IsPrisonerOfColony) return PatientGroup.Prisoner;
        if (pawn.IsSlaveOfColony) return PatientGroup.Slave;
        if (pawn.Faction == Faction.OfPlayer) return PatientGroup.Colonist;
        return PatientGroup.Guest;
    }

    /// <summary>
    /// Whether something stops surgeons operating on this patient for now, and why (in-world, from the mod that owns the bar). A mod
    /// that queues operations holds them while this is true, rather than withdrawing them. See <see cref="SurgeryBars"/>.
    /// </summary>
    public static bool SurgeryBarred(Pawn pawn, out string? reason)
    {
        reason = SurgeryBars.ReasonFor(pawn);
        return reason != null;
    }

    /// <summary>The player's medical care setting for the pawn; no care for a pawn with no settings.</summary>
    public static MedicalCareCategory CareLevel(Pawn pawn) => pawn.playerSettings?.medCare ?? MedicalCareCategory.NoCare;

    /// <summary>Whether the patient is where a treatment finds them.</summary>
    public static bool At(Pawn pawn, PatientPlace place) => place switch
    {
        PatientPlace.Lying => IsLyingDown(pawn),
        PatientPlace.InBed => pawn.InBed(),
        PatientPlace.OnTheGround => OnTheGround(pawn),
        _ => true,
    };

    /// <summary>
    /// The one patient rule for a treatment (Framework 0.399.0; the owner's card of 1 Dec 2026, "machines respect No care"): one of the
    /// colony's flesh people, where the treatment finds them, with a care setting that lets doctors act at the treatment's level, and not
    /// raging. Every treatment of ours asks it, or <see cref="MayTreat"/> where it chooses who its patients are itself (animals, a bed's
    /// occupants); what each treatment needs on top (a condition, a free bed) stays at the treatment.
    /// </summary>
    public static bool Treatable(Pawn pawn, PatientPlace place, MedicalCareCategory minimum = MedicalCareCategory.NoMeds, bool requireMedicine = false) =>
        WhyNotTreatable(pawn, place, minimum, requireMedicine) == PatientRefusal.None;

    /// <summary>Why <see cref="Treatable"/> refuses, for a right-click's reason; None when it does not.</summary>
    public static PatientRefusal WhyNotTreatable(Pawn pawn, PatientPlace place, MedicalCareCategory minimum = MedicalCareCategory.NoMeds, bool requireMedicine = false) =>
        !IsFleshPerson(pawn) ? PatientRefusal.NotPatient : WhyNotTreat(pawn, place, minimum, requireMedicine);

    /// <summary>The patient rule without its "who": for a treatment that picks its own patients (the colony's animals, a bed's occupants).</summary>
    public static bool MayTreat(Pawn pawn, PatientPlace place, MedicalCareCategory minimum = MedicalCareCategory.NoMeds, bool requireMedicine = false) =>
        WhyNotTreat(pawn, place, minimum, requireMedicine) == PatientRefusal.None;

    /// <summary>Why <see cref="MayTreat"/> refuses; None when it does not.</summary>
    public static PatientRefusal WhyNotTreat(Pawn pawn, PatientPlace place, MedicalCareCategory minimum = MedicalCareCategory.NoMeds, bool requireMedicine = false)
    {
        if (!At(pawn, place)) return PatientRefusal.NotThere;
        if (!CareAllows(pawn, minimum, requireMedicine)) return PatientRefusal.Care;
        return pawn.InAggroMentalState ? PatientRefusal.Raging : PatientRefusal.None;
    }

    /// <summary>
    /// Whether the player's care setting lets doctors act: never under no care, never under no medicine when the act needs
    /// medicine, and at least the minimum a mod's setting asks for.
    /// </summary>
    public static bool CareAllows(Pawn pawn, MedicalCareCategory minimum, bool requireMedicine)
    {
        MedicalCareCategory care = CareLevel(pawn);
        if (care == MedicalCareCategory.NoCare) return false;
        if (requireMedicine && care == MedicalCareCategory.NoMeds) return false;
        return care >= minimum;
    }
}
