using Phobos.Radio.Services;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A case of research papers on its way by road or by air (Radio 0.168.0; docs/development/radio-data-links.md, DL51 and DL71): the colony's working papers for a town,
/// or the town's notes on their way home. What is in it, and what becomes of it, is <see cref="JointJourneys"/>'s: the case knows only whose it is.
/// </summary>
public sealed class JointCase : ThingWithComps
{
    /// <summary>The partner it is for, or from, by number.</summary>
    internal int partner;
    internal string townName = "?", researcher = "?";
    /// <summary>The town's notes, on their way home; otherwise the colony's papers, on their way there.</summary>
    internal bool notes;

    public override string LabelNoCount => (notes ? "PhobosRadioJoint_CaseNotes" : "PhobosRadioJoint_CasePapers").Translate(townName.Named("TOWN")).Resolve();

    public override string GetInspectString()
    {
        string text = base.GetInspectString(), what = JointJourneys.CaseText(this);
        return text.NullOrEmpty() ? what : text + "\n" + what;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref partner, "PhobosJointCasePartner");
        Scribe_Values.Look(ref townName, "PhobosJointCaseTown", "?");
        Scribe_Values.Look(ref researcher, "PhobosJointCaseResearcher", "?");
        Scribe_Values.Look(ref notes, "PhobosJointCaseNotes");
    }
}
