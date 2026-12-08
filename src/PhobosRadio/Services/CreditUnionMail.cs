using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A credit union's statement in the mail (Radio 0.347.0, MD18 slice B): its coming tells the Ledger the balance; lost, nothing is resent.</summary>
public sealed class SatelliteMailBankStatement : SatelliteMailWorker
{
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => CreditUnion.StatementByMail(item);
}

/// <summary>A transfer's instruction to the paying town, and its receipt (Radio 0.347.0, MD18 slice B): lost, the record sends it again.</summary>
public sealed class SatelliteMailBankTransfer : SatelliteMailWorker
{
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => CreditUnion.Receipt(item);
    public override void Lost(SatelliteMailItem item) => CreditUnion.InstructionLost(item);
}

[DefOf]
public static class CreditUnionDefOf
{
    public static SatelliteMailDef PhobosRadio_BankStatement = null!;
    public static SatelliteMailDef PhobosRadio_BankTransfer = null!;

    static CreditUnionDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(CreditUnionDefOf));
}
