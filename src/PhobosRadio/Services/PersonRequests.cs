using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>How one feels about being sent to another home.</summary>
public enum GoingFeeling
{
    Glad,
    Willing,
    Reluctant,
}

/// <summary>
/// A request for a person (Radio 0.303.0; docs/development/radio-mail-answers.md, MA46). A home of the colony's with colonists who need a doctor and nobody there who can be
/// one writes to the nearest of the others that has one: "We need a doctor here until everyone is well." The answer, **Send our doctor**, names who would go and how they feel
/// about it (glad, where someone dear to them is there; reluctant, where someone dear stays behind; willing otherwise), and opens the game's caravan window with them chosen
/// and the way begun. What they feel goes with them as a thought. Nothing new is saved: when a home last asked is read from the kept letters.
/// <para>Cost: once a game day, a look over the colony's homes and their colonists' health; a letter at most once in <see cref="AgainDays"/> a home.</para>
/// </summary>
public static class PersonRequests
{
    /// <summary>The Medicine level that makes a colonist the doctor a home needs, and how long a home waits before asking again [A].</summary>
    public const int DoctorFrom = 6, AgainDays = 5;

    const string FactFrom = "personFrom", FactAskedAt = "personAt";
    const int StageGlad = 0, StageWilling = 1, StageReluctant = 2;

    static long Now => Find.TickManager.TicksAbs;

    /// <summary>Colonists at a home who can doctor: up and about, doctoring allowed, at least <see cref="DoctorFrom"/> in Medicine.</summary>
    public static IEnumerable<Pawn> Doctors(Map home) =>
        home.mapPawns.FreeColonistsSpawned.Where(static pawn => !pawn.Downed && pawn.workSettings?.WorkIsActive(WorkTypeDefOf.Doctor) == true
            && pawn.skills?.GetSkill(SkillDefOf.Medicine) is { TotallyDisabled: false } skill && skill.Level >= DoctorFrom);

    /// <summary>How many at a home need tending or are sick.</summary>
    static int Needing(Map home) =>
        home.mapPawns.FreeColonistsSpawned.Count(static pawn => pawn.health.HasHediffsNeedingTend() || pawn.health.hediffSet.hediffs.Any(static hediff => hediff.def.makesSickThought));

    internal static void Daily()
    {
        foreach (Map home in Find.Maps)
        {
            if (!home.IsPlayerHome || !SatelliteMail.HasStation(home) || Doctors(home).Any()) continue;
            int needing = Needing(home);
            if (needing == 0 || AskedLately(home.Parent)) continue;
            MapParent? to = SatelliteMail.Homes(home).Where(far => far.Map is { } map && SatelliteMail.HasStation(map) && Doctors(map).Any()
                    && SatelliteMail.Estimate(RoadDefOf.PhobosRadio_OwnPost, home, far, OwnPost.LetterKilobytes, 0f) != null)
                .OrderBy(far => SpacePath.Apart(home.Tile, far.Tile)).FirstOrDefault();
            if (to == null) continue;
            Pawn? writer = home.mapPawns.FreeColonistsSpawned.Where(RoadPost.Able).OrderByDescending(static pawn => pawn.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0).FirstOrDefault();
            if (writer == null) continue;
            string key = PhobosMail.KeyOf(home.Parent);
            MailSender sender = PhobosMail.KnowOurs(key, home.Parent.LabelCap, MailOften.Weekly);
            if (OwnPost.Unwanted(sender)) continue;
            string data = MailFactsRule.Set("", FactFrom, new[] { home.Parent.ID.ToString(CultureInfo.InvariantCulture) });
            data = MailFactsRule.Set(data, FactAskedAt, new[] { Now.ToString(CultureInfo.InvariantCulture) });
            var letter = new PhobosMessage(PersonDefOf.PhobosRadio_PersonRequest, MailGrade.Priority,
                "PhobosRadioPerson_Subject".Translate(home.Parent.LabelCap.Named("HOME")).Resolve(),
                "PhobosRadioPerson_Words".Translate(home.Parent.LabelCap.Named("HOME"), needing.Named("COUNT")).Resolve())
            {
                signed = writer.LabelShort, kilobytes = OwnPost.LetterKilobytes, place = home.Parent, data = data,
            };
            SatelliteMail.SendReport(OwnPost.From(letter, sender.key, sender.name), home, to);
            if (Seen.Wants("radio.person-request", writer, "asked"))
                Seen.Note("radio.person-request", writer, home.Parent.LabelCap + " to " + to.LabelCap, "asked", new[] { new KeyValuePair<string, double>("needing", needing) });
        }
    }

    /// <summary>Whether a home asked within <see cref="AgainDays"/>, by the kept letters, newest first.</summary>
    static bool AskedLately(MapParent home)
    {
        long since = Now - (long)AgainDays * GenDate.TicksPerDay;
        foreach (PhobosMessage message in PhobosMail.Messages.Reverse())
        {
            if (message.kind != PersonDefOf.PhobosRadio_PersonRequest || MailFactsRule.Numbers(message.data, FactFrom).FirstOrDefault() != home.ID) continue;
            return MailFactsRule.Get(message.data, FactAskedAt).FirstOrDefault() is { } text && long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long at) && at >= since;
        }
        return false;
    }

    /// <summary>The home that asked, while it stands.</summary>
    public static MapParent? AskingHome(PhobosMessage letter) =>
        MailFactsRule.Numbers(letter.data, FactFrom).FirstOrDefault() is > 0 and var id ? Find.Maps.Select(static map => map.Parent).FirstOrDefault(parent => parent.ID == id) : null;

    /// <summary>Who would go from here: the best of the doctors.</summary>
    public static Pawn? Who(Map home) => Doctors(home).OrderByDescending(static pawn => pawn.skills!.GetSkill(SkillDefOf.Medicine).Level).FirstOrDefault();

    /// <summary>How they feel about going, and the one it is about: somebody dear left here, somebody dear there, or neither.</summary>
    public static (GoingFeeling Feeling, Pawn? About) Feeling(Pawn who, Map here, Map there)
    {
        Pawn? stays = here.mapPawns.FreeColonistsSpawned.Where(other => other != who && RoadLetters.Kin(who, other) >= LetterKin.Family)
            .OrderByDescending(other => RoadLetters.Kin(who, other)).FirstOrDefault();
        if (stays != null) return (GoingFeeling.Reluctant, stays);
        Pawn? waits = there.mapPawns.FreeColonistsSpawned.Where(other => RoadLetters.Kin(who, other) != LetterKin.None)
            .OrderByDescending(other => RoadLetters.Kin(who, other)).FirstOrDefault();
        return waits != null ? (GoingFeeling.Glad, waits) : (GoingFeeling.Willing, null);
    }

    /// <summary>Why the doctor cannot be sent, or null.</summary>
    public static string? SendRefusal(Map here, MapParent? asks) =>
        asks is not { Map: not null } ? "PhobosRadioPerson_AskerGone".Translate().Resolve()
        : Who(here) == null ? "PhobosRadioPerson_NoDoctor".Translate(here.Parent.LabelCap.Named("HOME"), DoctorFrom.Named("LEVEL")).Resolve() : null;

    /// <summary>
    /// Yes: what they feel goes with them, and the game's own caravan window opens at this home with them chosen and the way begun. The player adds whoever else goes, or
    /// closes it; nothing leaves until the player sends the caravan.
    /// </summary>
    public static void Send(Map here, MapParent asks, PhobosMessage letter)
    {
        if (SendRefusal(here, asks) != null || Who(here) is not { } who || asks.Map is not { } there) return;
        (GoingFeeling feeling, _) = Feeling(who, here, there);
        int stage = feeling switch { GoingFeeling.Glad => StageGlad, GoingFeeling.Willing => StageWilling, _ => StageReluctant };
        ThoughtDef thought = PersonDefOf.PhobosRadio_SentToHelp;
        who.needs?.mood?.thoughts?.memories?.TryGainMemory((Thought_Memory)ThoughtMaker.MakeThought(thought, stage));
        letter.results.Add(new MailResult(PhobosMailResultDefOf.PhobosMailResult_Mood, thought.stages[stage].baseMoodEffect, who.LabelShortCap, here.Parent, 1, thought.durationDays));
        MailAnswers.MarkDone(letter, "person");
        var dialog = new Dialog_FormCaravan(here);
        Find.WindowStack.Add(dialog);
        dialog.transferables.FirstOrDefault(row => row.AnyThing == who)?.AdjustTo(1);
        if (Find.WorldRoutePlanner.Active) Find.WorldRoutePlanner.TryAddWaypoint(asks.Tile);
        if (Seen.Wants("radio.person-request", who, "sent")) Seen.Note("radio.person-request", who, here.Parent.LabelCap + " to " + asks.LabelCap + ", " + feeling, "sent");
    }
}

[DefOf]
public static class PersonDefOf
{
    public static PhobosMailKindDef PhobosRadio_PersonRequest = null!;
    public static ThoughtDef PhobosRadio_SentToHelp = null!;

    static PersonDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(PersonDefOf));
}
