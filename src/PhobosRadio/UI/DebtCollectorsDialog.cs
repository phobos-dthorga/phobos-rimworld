using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The debt collectors' question as they arrive (Radio 0.359.0, MD18): pay from the silver at home, or refuse. Presentation only: each answer is
/// one call to <see cref="CreditUnion"/>, and the window says what it did.
/// </summary>
public static class DebtCollectorsDialog
{
    public static void Open(CreditUnionLoan loan, Map home, int silverHome)
    {
        var root = new DiaNode("PhobosRadioLoan_CollectorsAsk".Translate((loan.faction?.Name ?? loan.townName).Named("FACTION"), loan.townName.Named("TOWN"),
            loan.owed.Named("OWED"), silverHome.Named("SILVER")).Resolve());
        root.options.Add(Answer(silverHome > 0
            ? "PhobosRadioLoan_CollectorsPay".Translate(System.Math.Min(silverHome, loan.owed).Named("AMOUNT")).Resolve()
            : "PhobosRadioLoan_CollectorsNothing".Translate().Resolve(), () => CreditUnion.PayCollectors(loan, home)));
        root.options.Add(Answer("PhobosRadioLoan_CollectorsRefuse".Translate().Resolve(), () => CreditUnion.RefuseCollectors(loan)));
        Find.WindowStack.Add(new Dialog_NodeTree(root, delayInteractivity: true, radioMode: false, title: "PhobosRadioLoan_CollectorsTitle".Translate(loan.townName.Named("TOWN")).Resolve()));
    }

    static DiaOption Answer(string label, System.Func<string> act) => new(label)
    {
        action = () => Messages.Message(act(), MessageTypeDefOf.NeutralEvent, historical: true),
        resolveTree = true,
    };
}
