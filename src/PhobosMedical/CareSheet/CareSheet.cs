using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Medical.Care.Rules;
using Phobos.Triage;
using RimWorld;
using Verse;

namespace Phobos.Medical.Care;

/// <summary>
/// The one question every part of the doctors' work asks (docs/development/medical/care-sheet.md): what is to be done for this person unasked? Their own answer comes
/// first, then their group's, then their standing's, which is the settings' until the colony keeps a sheet of its own. Reads only.
/// </summary>
public static class CareSheet
{
    /// <summary>The number of a person's group, kept among their care choices, so that it is saved with them and nothing is written for somebody in none.</summary>
    internal const string GroupKey = "PhobosCare_Group";

    static List<PhobosCareOrderDef>? orders;

    /// <summary>The orders this game has, from the left.</summary>
    public static IReadOnlyList<PhobosCareOrderDef> Orders
    {
        get
        {
            if (orders != null) return orders;
            orders = new List<PhobosCareOrderDef>();
            foreach (PhobosCareOrderDef def in DefDatabase<PhobosCareOrderDef>.AllDefsListForReading)
            {
                if (def.Worker.Exists) orders.Add(def);
            }
            orders.SortBy(def => def.order, def => def.defName);
            return orders;
        }
    }

    static CareTable? Table => GameComponent_PhobosCareSheet.Current?.Table;

    /// <summary>Whether this colony keeps answers of its own, so the settings are for a new one only.</summary>
    public static bool KeepsOwn => Table is { Own: true };

    public static PatientGroup PatientGroupOf(CareStanding standing) => standing switch
    {
        CareStanding.Slave => PatientGroup.Slave,
        CareStanding.Prisoner => PatientGroup.Prisoner,
        CareStanding.Guest => PatientGroup.Guest,
        _ => PatientGroup.Colonist,
    };

    static CareStanding StandingOf(PatientGroup group) => group switch
    {
        PatientGroup.Slave => CareStanding.Slave,
        PatientGroup.Prisoner => CareStanding.Prisoner,
        PatientGroup.Guest => CareStanding.Guest,
        _ => CareStanding.Colonist,
    };

    /// <summary>The row a person belongs to by what they are, or null for anyone the doctors do not look after.</summary>
    public static CareStanding? StandingOf(Pawn pawn) => Patients.GroupOf(pawn) switch
    {
        null => null,
        PatientGroup.Colonist when PeopleStaying.ForAWhile(pawn) => CareStanding.Staying,
        { } group => StandingOf(group),
    };

    /// <summary>Who may be in a group of the player's own (the owner's card of 31 Dec 2026, "Colonists and slaves").</summary>
    public static bool MayHaveGroup(CareStanding? standing) => standing is CareStanding.Colonist or CareStanding.Slave;

    /// <summary>The group a person was put in, awake or not: it sleeps while they are a prisoner or lent, and wakes if they come back.</summary>
    public static CareGroup? PutIn(Pawn pawn) =>
        Table is { Groups.Count: > 0 } table && pawn.TryGetComp<CompPhobosPatient>()?.SavedChoice(GroupKey) is { } number ? table.Group(number) : null;

    /// <summary>The group a person is served in now, or null.</summary>
    public static CareGroup? GroupOf(Pawn pawn, CareStanding? standing) => MayHaveGroup(standing) ? PutIn(pawn) : null;

    /// <summary>What a standing's row says.</summary>
    public static int CellOf(CareStanding standing, PhobosCareOrderDef order)
    {
        int start = order.Worker.StartFor(standing);
        return Table is { } table ? table.CellOf(standing.ToString(), order.defName, order.answerKeys.Count, start) : start;
    }

    /// <summary>What a group's own cell says, or <see cref="CareAnswerRule.Unset"/> where its people go by their standing.</summary>
    public static int CellOf(CareGroup group, PhobosCareOrderDef order) => CareTable.CellOf(group, order.defName, order.answerKeys.Count);

    static (int Answer, CareSource From) Decide(Pawn pawn, PhobosCareOrderDef order, bool withOwn) => Decide(pawn, order, withOwn, StandingOf(pawn));

    static (int Answer, CareSource From) Decide(Pawn pawn, PhobosCareOrderDef order, bool withOwn, CareStanding? standing)
    {
        int own = withOwn && order.Worker.Person is { } preference && pawn.TryGetComp<CompPhobosPatient>()?.SavedChoice(preference.Key) is { } saved
            ? CareAnswerRule.Known(saved, order.answerKeys.Count) : CareAnswerRule.Unset;
        int group = GroupOf(pawn, standing) is { } mine ? CellOf(mine, order) : CareAnswerRule.Unset;
        return CareAnswerRule.Decide(own, group, CellOf(standing ?? CareStanding.Colonist, order));
    }

    /// <summary>What is to be done for this person, and who said so.</summary>
    public static (int Answer, CareSource From) AnswerFor(Pawn pawn, PhobosCareOrderDef order) => Decide(pawn, order, withOwn: true);

    /// <summary>The same for somebody whose standing the caller knows, as on the road, where nobody is a patient (Medical 0.66.0).</summary>
    public static (int Answer, CareSource From) AnswerFor(Pawn pawn, PhobosCareOrderDef order, CareStanding standing) => Decide(pawn, order, withOwn: true, standing);

    /// <summary>The same with no answer of their own: what their button calls "as their group".</summary>
    public static int AnswerWithoutOwn(Pawn pawn, PhobosCareOrderDef order) => Decide(pawn, order, withOwn: false).Answer;

    /// <summary>The person's turn, the first served first: the player's own groups in their order, then the standings in theirs.</summary>
    public static int PlaceOf(Pawn pawn)
    {
        CareStanding? standing = StandingOf(pawn);
        return GroupOf(pawn, standing) is { } group ? Table!.PlaceOf(group) : PlaceOf(standing ?? CareStanding.Guest);
    }

    static int PlaceOf(CareStanding standing) => (Table?.Groups.Count ?? 0) + (int)standing;

    /// <summary>The row of somebody who is dead, from what was kept of them (Medical 0.66.0).</summary>
    public static CareRow RowOf(CareStanding standing, int group) =>
        new(MayHaveGroup(standing) && group >= 0 ? Table?.Group(group) : null, standing);

    /// <summary>Their turn among the dead: that row's.</summary>
    public static int PlaceOf(CareStanding standing, int group) => RowOf(standing, group).Group is { } theirs ? Table!.PlaceOf(theirs) : PlaceOf(standing);

    /// <summary>The turn of whoever is served as one of these.</summary>
    public static int PlaceOf(PatientGroup group) => PlaceOf(StandingOf(group));

    /// <summary>What the row of these says.</summary>
    public static int CellOf(PatientGroup group, PhobosCareOrderDef order) => CellOf(StandingOf(group), order);
}
