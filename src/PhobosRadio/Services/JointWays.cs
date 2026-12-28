using Phobos.Framework.Mail;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A round as working papers by mail: data radio, a wire or a satellite.</summary>
public class JointWayByMail : JointWayWorker
{
    public override bool Usual(Settlement? town) => !JointJourneys.NoRadio(town);

    /// <summary>A letter is small: data radio or a satellite that serves both brings it at once.</summary>
    public override bool Writes(Map home, Settlement town) => !JointJourneys.NoRadio(town) && JointResearch.MailHours(0, 1, home, town) != null;

    public override string? Refusal(JointPartner partner, ResearchProjectDef project, Map home, Settlement town)
    {
        if (JointJourneys.NoRadio(town)) return "PhobosRadioJoint_NoRadioThere".Translate(town.Label.Named("TOWN")).Resolve();
        float work = JointResearch.NextWork(partner, Def);
        return SatelliteMail.SizedRefusal(JointResearchDefOf.PhobosRadio_MailResearch, home, town, JointResearch.KilobytesOf(work), JointResearch.PartnerHours(work, project), JointResearch.AttachedTo(partner, work));
    }

    public override bool SetOut(JointPartner partner, JointRound round, ResearchProjectDef project, Map home, Settlement town)
    {
        if (SatelliteMail.SendSized(JointResearchDefOf.PhobosRadio_MailResearch, home, town, JointResearch.KilobytesOf(round.work), JointResearch.PartnerHours(round.work, project),
                JointResearch.AttachedTo(partner, round.work)) is not { } item) return false;
        round.mail = item.id;
        return true;
    }

    public override string SentText(JointPartner partner, JointRound round) => "PhobosRadioJoint_Sent".Translate(RadioData.Size(JointResearch.KilobytesOf(round.work) * 8000.0).Named("SIZE"),
        (round.project?.label ?? "?").Named("PROJECT"), partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN")).Resolve();

    public override double? Hours(double work, double cost, Map home, Settlement town) => JointJourneys.NoRadio(town) ? null : JointResearch.MailHours(work, cost, home, town);
    public override string HoursText(string time) => "PhobosRadioJoint_WayMail".Translate(time.Named("TIME")).Resolve();

    public override PhobosMailWayDef Postmark(Map home, Settlement town) => SatelliteMail.RadioWay(home, town) != null ? RadioMailDefOf.PhobosRadio_ByDataRadio
        : WireWays.Joins(home, town) ? RadioMailDefOf.PhobosRadio_ByWire : RadioMailDefOf.PhobosRadio_BySatellite;

    public override string WroteText(string researcher, string town) => "PhobosRadioJoint_FirstMail".Translate(researcher.Named("RESEARCHER"), town.Named("TOWN")).Resolve();
    public override string SendTip(string researcher, string town) => "PhobosRadioJoint_SendMailTip".Translate(researcher.Named("RESEARCHER")).Resolve();
}

/// <summary>A round read out by somebody of the colony's who stays in the town (Radio 0.168.0).</summary>
public class JointWayByVoice : JointWayWorker
{
    public override double? MostWork => JointResearch.Figures.voiceMostWork;
    public override bool Small => true;
    public override bool Usual(Settlement? town) => JointJourneys.NoRadio(town);
    public override string? Refusal(JointPartner partner, ResearchProjectDef project, Map home, Settlement town) => JointJourneys.VoiceRefusal(town);
    public override bool SetOut(JointPartner partner, JointRound round, ResearchProjectDef project, Map home, Settlement town) => JointJourneys.SetOutByVoice(partner, round);

    public override string SentText(JointPartner partner, JointRound round) => "PhobosRadioJoint_SentVoice".Translate(round.visitor.Named("VISITOR"), (round.project?.label ?? "?").Named("PROJECT"),
        partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN")).Resolve();

    public override double? Hours(double work, double cost, Map home, Settlement town) => JointJourneys.VoiceHours(work, cost);
    public override string HoursText(string time) => "PhobosRadioJoint_WayVoice".Translate(time.Named("TIME")).Resolve();
    public override PhobosMailWayDef Postmark(Map home, Settlement town) => RadioMailDefOf.PhobosRadio_ByVoice;
    public override string WroteText(string researcher, string town) => "PhobosRadioJoint_FirstRoad".Translate(researcher.Named("RESEARCHER"), town.Named("TOWN")).Resolve();
    public override string SendTip(string researcher, string town) => "PhobosRadioJoint_SendVoiceTip".Translate(researcher.Named("RESEARCHER")).Resolve();
}

/// <summary>A round packed in a case, for a caravan to hand over or to be sent as a gift (Radio 0.168.0).</summary>
public class JointWayByRoad : JointWayWorker
{
    public override double? MostWork => double.MaxValue;

    /// <summary>A traveller brings a letter from a town that people could walk from.</summary>
    public override bool Writes(Map home, Settlement town) => JointJourneys.ByRoad(home, town);

    public override string? Refusal(JointPartner partner, ResearchProjectDef project, Map home, Settlement town) => null;
    public override bool SetOut(JointPartner partner, JointRound round, ResearchProjectDef project, Map home, Settlement town) => JointJourneys.Pack(partner, round, home);

    public override string SentText(JointPartner partner, JointRound round) => "PhobosRadioJoint_PackedNow".Translate((round.project?.label ?? "?").Named("PROJECT"),
        partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN")).Resolve();

    public override double? Hours(double work, double cost, Map home, Settlement town) =>
        JointJourneys.RoadTicks(home, town) is { } there ? 2.0 * there / GenDate.TicksPerHour + Phobos.Framework.Rules.JointWorkRule.PartnerHours(work, cost, JointResearch.Figures) : null;

    public override string HoursText(string time) => "PhobosRadioJoint_WayRoad".Translate(time.Named("TIME")).Resolve();
    public override PhobosMailWayDef Postmark(Map home, Settlement town) => RadioMailDefOf.PhobosRadio_ByHand;
    public override string WroteText(string researcher, string town) => "PhobosRadioJoint_FirstRoad".Translate(researcher.Named("RESEARCHER"), town.Named("TOWN")).Resolve();
    public override string SendTip(string researcher, string town) => "PhobosRadioJoint_PackTip".Translate(town.Named("TOWN")).Resolve();
}

/// <summary>The town's own people have learnt from the project (Radio 0.165.0, DL69): its doctor or mechanic is better at the help they give by radio.</summary>
public class JointPaybackLearnt : JointPaybackWorker
{
    public override bool Has(JointDone done) => JointFields.Of(done.Project) != null;
    public override string Give(JointDone done) => JointResearch.Learnt(done.Partner, done.Project).Trim();
}

/// <summary>The papers that come with a town's last word (DL68). Its letter speaks of them.</summary>
public class JointPaybackPaper : JointPaybackWorker
{
    public override bool Has(JointDone done) => done.Home != null;

    public override string Give(JointDone done)
    {
        done.Paper |= JointPapers.LastWord(done.Partner, done.Project, done.Home!);
        return "";
    }
}

/// <summary>Their part in a finished project is thanked for once, with the last word on it: goodwill.</summary>
public class JointPaybackThanks : JointPaybackWorker
{
    public override bool Has(JointDone done) => done.Partner.faction is { } faction && JointJourneys.Shares(faction);

    public override string Give(JointDone done)
    {
        RadioFavours.Thank(done.Partner.faction!, RadioRulesDef.Current.jointResearchGoodwill, JointResearchDefOf.PhobosRadio_JointResearch);
        return "";
    }
}
