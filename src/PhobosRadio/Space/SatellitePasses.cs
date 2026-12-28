using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A pass over us (Radio 0.307.0; docs/development/radio-mail-answers.md, MA32): a town the satellite planner lists as short of satellite time (<see cref="SatelliteNeeds"/>:
/// a town the colony orders mail from with no ground way between) writes, while the colony has a silo: put one over us, and we will hold your mail and pay toward the launch.
/// A satellite launched after the letter that passes over the town, within <see cref="WaitDays"/>, keeps it: silver by drop pod, the town holds the colony's mail from then on
/// whatever its people's goodwill, and the tie grows. All of it is kept as facts on the town's tie, so nothing new is saved.
/// <para>Cost: once a game day, a look along the ties for a town that asked, and for each one waiting, a look at each satellite launched since (its kept track over the
/// town). About one day in <see cref="AskOneDayIn"/> with a silo: the planner's needs, read once (each satellite's kept day over each town ordered from).</para>
/// </summary>
public static class SatellitePasses
{
    /// <summary>How often a town may ask (about one game day in this many, with a silo), how long it waits for a satellite, and how long before it asks again, in days [A].</summary>
    public const int AskOneDayIn = 10, WaitDays = 60, AgainDays = 60;
    /// <summary>What the town pays when a satellite passes over it, and the goodwill it brings [A].</summary>
    public const int PassSilver = 500, PassGoodwill = 5;
    /// <summary>The least closeness by letters at which a town asks: it gets the colony's news.</summary>
    public const int FromStage = TownPost.NewsFrom;

    /// <summary>Kept on the town's tie: when it asked (cleared when kept or lapsed), when it last asked, its letter, the home it wrote to, and since when it holds the mail.</summary>
    const string FactAsked = "passAsked", FactLastAsked = "passLast", FactLetter = "passLetter", FactHome = "passHome", FactHolds = "passHolds";

    static long Now => Find.TickManager.TicksAbs;

    /// <summary>Whether a town holds the colony's mail because a satellite was put over it.</summary>
    public static bool Holds(Settlement town) => MailTies.Of(town) is { } tie && MailFactsRule.Long(tie.data, FactHolds) != 0;

    internal static void Daily()
    {
        foreach (MailTie tie in MailTies.All.ToList())
        {
            long asked = MailFactsRule.Long(tie.data, FactAsked);
            if (asked == 0 || tie.b != null) continue;
            if (tie.a is not Settlement { Destroyed: false } town || Now - asked > (long)WaitDays * GenDate.TicksPerDay)
            {
                tie.data = MailFactsRule.SetLong(tie.data, FactAsked, 0);
                continue;
            }
            if (Satellites.InOrbit().FirstOrDefault(satellite => !satellite.Dead && satellite.LaunchedTick >= asked && SatelliteSky.Track(satellite, town.Tile) != null) is { } over)
                Kept(tie, town, over);
        }
        if (Rand.Chance(1f / AskOneDayIn) && SatelliteChoices.Silos().Any()) Ask();
    }

    /// <summary>The town in most need that may ask writes to the home it orders mail with; one a day at most.</summary>
    static void Ask()
    {
        foreach (SatelliteNeed need in SatelliteNeeds.Read(null).Where(static need => need.Kind == SatelliteNeedKind.Town && need.Short).OrderBy(static need => need.Voice + need.Data))
        {
            if (Find.WorldObjects.SettlementAt(need.Tile) is not { Destroyed: false, Faction: { IsPlayer: false } faction } town || faction.HostileTo(Faction.OfPlayer)
                || !FactionDoctors.Talks(faction) || TownPost.Stage(town) < FromStage || MailTies.Of(town) is not { } tie || Holds(town)) continue;
            long last = MailFactsRule.Long(tie.data, FactLastAsked);
            if (last != 0 && Now - last < (long)AgainDays * GenDate.TicksPerDay) continue;
            if (MailOrders.Orders.FirstOrDefault(order => order.town == town)?.home is not { HasMap: true, Destroyed: false } home) continue;
            // Asked again tomorrow (Radio 0.582.0, RW28).
            if (!MailBudget.Room(home)) continue;
            var letter = new PhobosMessage(RadioMailDefOf.PhobosRadio_Letter, MailGrade.Routine, "PhobosRadioPass_Subject".Translate(town.LabelCap.Named("TOWN")).Resolve(),
                "PhobosRadioPass_Words".Translate(home.LabelCap.Named("HOME"), PassSilver.Named("SILVER"), WaitDays.Named("DAYS")).Resolve()) { signed = town.LabelCap }.From(town).To(home);
            MailBudget.Deliver(letter);
            tie.data = MailFactsRule.SetLong(tie.data, FactAsked, Now);
            tie.data = MailFactsRule.SetLong(tie.data, FactLastAsked, Now);
            tie.data = MailFactsRule.SetLong(tie.data, FactLetter, letter.id);
            tie.data = MailFactsRule.SetLong(tie.data, FactHome, home.ID);
            if (Seen.Wants("radio.satellite-pass", null, "asked")) Seen.Note("radio.satellite-pass", null, town.LabelCap + " to " + home.LabelCap, "asked");
            return;
        }
    }

    /// <summary>A satellite passes over the town that asked: it pays, holds the colony's mail from now on, and is glad.</summary>
    static void Kept(MailTie tie, Settlement town, WorldObject_PhobosSatellite over)
    {
        tie.data = MailFactsRule.SetLong(tie.data, FactAsked, 0);
        tie.data = MailFactsRule.SetLong(tie.data, FactHolds, Now);
        long homeId = MailFactsRule.Long(tie.data, FactHome), letterId = MailFactsRule.Long(tie.data, FactLetter);
        PhobosMessage? letter = letterId > 0 ? PhobosMail.WithId((int)letterId) : null;
        MapParent? home = Find.WorldObjects.MapParents.FirstOrDefault(parent => parent.ID == homeId && parent.HasMap);
        Thing? silver = home != null ? WorldPost.Bring(home.Map, ThingDefOf.Silver, PassSilver) : null;
        if (letter != null && home != null)
            PhobosMail.AddResult(letter, new MailResult(RadioResultDefOf.PhobosRadioResult_Came, PassSilver, WorldPost.Amount(ThingDefOf.Silver, PassSilver), home, PassSilver));
        town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, PassGoodwill, canSendMessage: false, canSendHostilityLetter: false);
        if (letter != null) PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Goodwill, PassGoodwill, town.Faction.Name, town));
        MailTies.Closer(town, null, PhobosMailTieStagesDef.Only.promisePoints, letter);
        string text = "PhobosRadioPass_Kept".Translate(town.LabelCap.Named("TOWN"), over.Label.Named("CALL"), PassSilver.Named("SILVER")).Resolve();
        Messages.Message(text, town, MessageTypeDefOf.PositiveEvent);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.satellite-pass", silver, "kept")) Seen.Note("radio.satellite-pass", silver, town.LabelCap + " by " + over.Label, "kept");
    }
}
