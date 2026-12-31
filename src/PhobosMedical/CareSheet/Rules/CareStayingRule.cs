using System;
using Phobos.Triage.Rules;

namespace Phobos.Medical.Care.Rules;

/// <summary>
/// What the settings say of somebody who is only staying a while (SV161; the owner's card of 31 Dec 2026, "Missing parts as colonists, the rest as guests"): a lost leg is
/// replaced as a colonist's is, since they work here meanwhile; a cure or an upgrade goes home with them, so guests' answer decides it.
/// </summary>
public static class CareStayingRule
{
    public static PartsStep StepFor(PartsStep colonist, PartsStep guest) =>
        (PartsStep)Math.Max(Math.Min((int)colonist, (int)PartsStep.Missing), (int)guest);

    /// <summary>One grade serves both: guests' once guests' step gives them cures, else colonists' (the agent's choice).</summary>
    public static PartGrade GradeFor(PartGrade colonist, PartsStep guestStep, PartGrade guest) => guestStep >= PartsStep.Failing ? guest : colonist;
}
