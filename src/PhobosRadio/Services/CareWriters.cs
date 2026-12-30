using Phobos.Framework.WorldMap;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Health;
using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>A letter about somebody that waits for one of the colony's to sit down and write it. Never saved: the next hour's look finds it again.</summary>
public sealed class CareWish
{
    public CareWish(SatelliteMailDef kind, Pawn patient, MapParent home, MapParent far, CareErrand errand, int at) => (Kind, Patient, Home, Far, Errand, At) = (kind, patient, home, far, errand, at);

    public SatelliteMailDef Kind { get; }
    public Pawn Patient { get; }
    public MapParent Home { get; }
    /// <summary>The town or the other home it would go to.</summary>
    public MapParent Far { get; }
    public CareErrand Errand { get; }
    /// <summary>When it was first wanted, in game ticks.</summary>
    public int At { get; }
    public bool ToOurs => SatelliteMail.OwnHome(Far);
}

/// <summary>
/// The colony's people look after each other by mail (Radio 0.224.0; docs/development/radio-care-mail.md, CL31, CL32 and CL35): somebody low writes for themself, a friend or a doctor writes for
/// one who has broken down, and a doctor sends the readings of a patient in danger. What goes is the same mail the player sends, on the same terms, and it is written at a desk by whoever
/// has the time. At most one letter an hour for each home, and one of a sort every five days for each person, whoever sent the last.
/// <para>
/// Cost: one look each game hour for each home, with the switch on: a few reads for each colonist, and only where somebody needs a letter, the towns put in order once and four of them
/// asked about. Between the looks, a count of nought when somebody looks for work.
/// </para>
/// </summary>
public static class CareWriters
{
    /// <summary>Hours a letter waits to be written, and hours somebody low has to write their own before a friend does it for them (authored).</summary>
    const int WaitsHours = 8, OwnHours = 4;

    static readonly List<CareWish> wishes = new();
    /// <summary>When each person's troubles and readings last went, in game ticks, whoever sent them. Troubles are the person's, whatever body they are in; readings are the body's.</summary>
    static Dictionary<string, int> troubles = new(), readings = new();
    /// <summary>For each home: which towns to ask about next, and what the last look came to, in words.</summary>
    static readonly Dictionary<int, int> next = new();
    static readonly Dictionary<int, string> doing = new();

    static int Now => Find.TickManager.TicksGame;

    public static IReadOnlyList<CareWish> Wishes => wishes;

    public static void Clear()
    {
        wishes.Clear();
        next.Clear();
        doing.Clear();
        troubles = new Dictionary<string, int>();
        readings = new Dictionary<string, int>();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref troubles, "PhobosCareTroublesSent", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref readings, "PhobosCareReadingsSent", LookMode.Value, LookMode.Value);
        troubles ??= new Dictionary<string, int>();
        readings ??= new Dictionary<string, int>();
    }

    /// <summary>Whether this person may be looked after with nobody asking: the setting, and what was chosen for them.</summary>
    public static bool May(Pawn pawn, bool outsider = false) => Correspondences.May(CareDefOf.PhobosRadio_Counselling, pawn, outsider);

    /// <summary>A letter about somebody has gone, by whoever's hand: nobody writes of them again by themself for a while, also where it is called back.</summary>
    internal static void Wrote(Pawn patient, bool itsReadings)
    {
        if (itsReadings) readings[patient.ThingID] = Now;
        else troubles[Persons.TextOf(patient)] = Now;
        wishes.RemoveAll(wish => wish.Patient == patient && wish.Errand == CareErrand.Readings == itsReadings);
    }

    static double DaysSince(Dictionary<string, int> sent, string who) => sent.TryGetValue(who, out int at) ? (Now - at) / (double)GenDate.TicksPerDay : double.PositiveInfinity;

    // ---- The look ----

    static bool Over(CareWish wish) => Now - wish.At > WaitsHours * GenDate.TicksPerHour || wish.Patient is not { Dead: false, Spawned: true } patient || patient.Map.Parent != wish.Home || !Needed(wish, patient);

    /// <summary>Whether what it would be written of is still so.</summary>
    static bool Needed(CareWish wish, Pawn patient) => wish.Errand switch
    {
        CareErrand.Breakdown => MindCare.BrokenDown(patient),
        CareErrand.Readings => MailedAdvice.InDanger(patient),
        _ => MindCare.Low(patient) || MindCare.BrokenDown(patient),
    };

    /// <summary>The hour's look at one home: at most one letter is wanted there at a time.</summary>
    internal static void Look(Map home)
    {
        wishes.RemoveAll(static wish => Over(wish));
        if (wishes.Exists(wish => wish.Home == home.Parent)) return;
        doing[home.uniqueID] = LookNow(home);
    }

    static string LookNow(Map home)
    {
        if (!SatelliteMail.HasStation(home)) return "PhobosRadioCare_DoingNoStation".Translate().Resolve();
        List<Pawn> people = home.mapPawns.FreeColonistsSpawned.Where(static pawn => !pawn.DevelopmentalStage.Baby() && May(pawn)).ToList();
        int index = CareMailRule.First(people.ConvertAll(NeedOf));
        if (index < 0) return "PhobosRadioCare_DoingNothing".Translate().Resolve();
        Pawn patient = people[index];
        CareErrand errand = CareMailRule.Errand(NeedOf(patient));
        NamedArgument who = patient.LabelShortCap.Named("PATIENT");

        List<(MapParent Place, CarePlace Is)> places = PlacesFor(home, patient, errand);
        List<int> order = CareMailRule.Order(places.ConvertAll(static place => place.Is), !May(patient, outsider: true), RadioMod.Settings.careGoodwillFloor);
        if (order.Count == 0) return "PhobosRadioCare_DoingNowhere".Translate(who).Resolve();
        next.TryGetValue(home.uniqueID, out int from);
        string? why = null;
        foreach (int at in CareMailRule.Few(order, ref from))
        {
            MapParent far = places[at].Place;
            SatelliteMailDef kind = KindFor(errand, SatelliteMail.OwnHome(far));
            if (SatelliteMail.Refusal(kind, home, far) is { } no)
            {
                why ??= no;
                continue;
            }
            if (errand == CareErrand.Breakdown && SatelliteMail.Estimate(kind, home, far) is { } ticks && !CareMailRule.InTime(MindCare.HoursLeft(patient), ticks / (double)GenDate.TicksPerHour))
            {
                why ??= "PhobosRadioCare_DoingTooLate".Translate(who, far.LabelCap.Named("PLACE")).Resolve();
                continue;
            }
            next[home.uniqueID] = 0;
            wishes.Add(new CareWish(kind, patient, home.Parent, far, errand, Now));
            return ("PhobosRadioCare_DoingWaits" + errand).Translate(who, far.LabelCap.Named("PLACE"), OwnHours.Named("HOURS")).Resolve();
        }
        next[home.uniqueID] = from;
        return "PhobosRadioCare_DoingNoWay".Translate(who, (why ?? "").Named("WHY")).Resolve();
    }

    static CareNeed NeedOf(Pawn pawn)
    {
        bool broken = MindCare.BrokenDown(pawn), low = !broken && MindCare.Low(pawn) && pawn.needs.mood.CurInstantLevel < pawn.mindState.mentalBreaker.BreakThresholdMinor;
        // Whoever has written and had no answer, or not heard it yet, needs no second letter.
        if ((broken || low) && MailedTherapy.Open(pawn)) (broken, low) = (false, false);
        return new CareNeed(broken, MailedAdvice.InDanger(pawn) && !MailedAdvice.Advised(pawn), low, DaysSince(troubles, Persons.TextOf(pawn)), DaysSince(readings, pawn.ThingID));
    }

    static SatelliteMailDef KindFor(CareErrand errand, bool ours) => errand == CareErrand.Readings ? ours ? CareDefOf.PhobosRadio_HomeReadings : CareDefOf.PhobosRadio_MailReadings
        : ours ? CareDefOf.PhobosRadio_HomeTherapy : CareDefOf.PhobosRadio_Therapy;

    /// <summary>Every place whose people would help, whether or not mail gets there. What a faction asks is worked out once for each, however many towns it has.</summary>
    static List<(MapParent Place, CarePlace Is)> PlacesFor(Map home, Pawn patient, CareErrand errand)
    {
        var places = new List<(MapParent, CarePlace)>();
        bool forBody = errand == CareErrand.Readings;
        int level = forBody ? MailedAdvice.LevelAt(home) : 0;
        // The pair is kept, never asked for again by its pawn: somebody else may be awake in that body.
        PhobosCorrespondence? closest = null;
        if (!forBody)
            foreach (PhobosCorrespondence pair in Correspondences.All)
                if (pair.def == CareDefOf.PhobosRadio_Counselling && pair.IsOurs(patient) && pair.other != null && (closest == null || pair.trust > closest.trust)) closest = pair;
        Pawn? knows = closest?.other;

        double Far(MapParent place) => SpacePath.Apart(home.Tile, place.Tile);
        foreach (MapParent other in SatelliteMail.Homes(home))
        {
            Pawn? helps = forBody ? MailedAdvice.LevelAt(other.Map) > level ? MailedAdvice.DoctorAt(other.Map) : null : MailedTherapy.CounsellorAt(other.Map, patient);
            if (helps != null) places.Add((other, new CarePlace(true, helps == knows, true, 0, Far(other))));
        }
        if (!FactionDoctors.On) return places;
        var terms = new Dictionary<Faction, CarePlace?>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction is not { IsPlayer: false } faction) continue;
            if (!terms.TryGetValue(faction, out CarePlace? asked)) terms[faction] = asked = Terms(faction, forBody, level, knows);
            if (asked is { } known) places.Add((town, known with { Distance = Far(town) }));
        }
        return places;
    }

    static CarePlace? Terms(Faction faction, bool forBody, int level, Pawn? knows)
    {
        if (!FactionDoctors.Talks(faction) || (forBody ? FactionDoctors.Counted(faction, FactionDoctors.LevelOf(faction), SkillDefOf.Medicine) <= level : FactionDoctors.LevelOf(faction) <= 0)) return null;
        FactionTerms terms = FactionDoctors.TermsOf(faction);
        if (terms == FactionTerms.Refused) return null;
        int cost = terms == FactionTerms.Goodwill ? RadioRulesDef.Current.factionNeutralGoodwillCost : 0;
        return new CarePlace(false, knows != null && knows.Faction == faction, cost == 0, faction.PlayerGoodwill - cost, 0.0);
    }

    /// <summary>What the last look at a home came to, or what is wanted there now.</summary>
    internal static string Doing(Map home) => doing.TryGetValue(home.uniqueID, out string? words) ? words : "PhobosRadioCare_DoingNotYet".Translate().Resolve();

    // ---- Who writes it ----

    static CareWish? For(Pawn patient)
    {
        foreach (CareWish wish in wishes)
            if (wish.Patient == patient) return wish;
        return null;
    }

    /// <summary>Whether a letter about somebody still waits to be written.</summary>
    internal static bool Wanted(Pawn patient) => For(patient) != null;

    /// <summary>Whether somebody other than this one is at it already.</summary>
    static bool BeingWritten(Pawn patient, Pawn besides)
    {
        foreach (Pawn other in patient.Map.mapPawns.FreeColonistsSpawned)
            if (other != besides && other.CurJob is { } job && job.def == CareDefOf.PhobosRadio_WriteCare && job.targetB.Thing == patient) return true;
        return false;
    }

    static Job? JobAtDesk(Pawn writer, CareWish wish) => TapePlaying.Able(writer) && !writer.Drafted && writer.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) && May(writer, !wish.ToOurs)
        && RadioAdvice.NearestDesk(writer, RadioNet.For(writer.Map), forCall: false) is { } desk ? JobMaker.MakeJob(CareDefOf.PhobosRadio_WriteCare, desk, wish.Patient) : null;

    /// <summary>Somebody low writes for themself.</summary>
    internal static Job? OwnJob(Pawn pawn) => For(pawn) is { Errand: CareErrand.Low } wish && wish.Home == pawn.Map?.Parent && pawn.Map.dangerWatcher.DangerRating != StoryDanger.High && !BeingWritten(pawn, pawn)
        ? JobAtDesk(pawn, wish) : null;

    /// <summary>Somebody else writes: a doctor for a patient's body, a friend at once for a troubled mind, and any doctor once it has waited an hour. Somebody low is given time to do it themself first.</summary>
    internal static Job? JobFor(Pawn writer, Pawn patient, bool friendsOnly, bool forced)
    {
        if (writer == patient || For(patient) is not { } wish || wish.Home != writer.Map?.Parent || patient.Map != writer.Map) return null;
        if (wish.Errand == CareErrand.Readings)
        {
            if (friendsOnly) return null;
        }
        else if (!forced)
        {
            if (wish.Errand == CareErrand.Low && !MailedTherapy.MustBeBrought(patient) && Now - wish.At < OwnHours * GenDate.TicksPerHour) return null;
            if ((friendsOnly || Now - wish.At < GenDate.TicksPerHour) && !Frenemies.CaresFor(writer, patient)) return null;
        }
        return BeingWritten(patient, writer) ? null : JobAtDesk(writer, wish);
    }

    /// <summary>It is written: it goes as any mail of its kind, if it still may.</summary>
    internal static void Written(Pawn writer, Pawn patient)
    {
        if (For(patient) is not { } wish) return;
        wishes.Remove(wish);
        Map home = writer.Map;
        NamedArgument by = writer.LabelShortCap.Named("WRITER"), who = patient.LabelShort.Named("PATIENT"), where = wish.Far.LabelCap.Named("PLACE");
        string? no = Over(wish) ? "PhobosRadioCare_NoLongerNeeded".Translate(who).Resolve() : wish.Errand != CareErrand.Readings && MailedTherapy.Open(patient) ? "PhobosRadioCare_WrittenAlready".Translate(who).Resolve()
            : SatelliteMail.Refusal(wish.Kind, home, wish.Far);
        if (no != null)
        {
            Messages.Message("PhobosRadioCare_NotSent".Translate(by, where, no.Named("WHY")).Resolve(), writer, MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
        SatelliteMail.Send(wish.Kind, home, wish.Far, patient, wish.Errand == CareErrand.Low ? MailGrade.Routine : MailGrade.Priority, quiet: true);
        int cost = SatelliteMail.Items.LastOrDefault(item => (item.about == patient || item.about == (Persons.Home(patient) ?? patient)) && item.def == wish.Kind)?.goodwillSpent ?? 0;
        string text = (wish.Errand == CareErrand.Readings ? "PhobosRadioCare_WroteReadings" : writer == patient ? "PhobosRadioCare_WroteOwn" : "PhobosRadioCare_WroteFor").Translate(by, who, where).Resolve();
        if (cost > 0) text += " " + "PhobosRadioCare_WroteCost".Translate(cost.Named("GOODWILL"), (wish.Far.Faction?.Name ?? "").Named("FACTION")).Resolve();
        Messages.Message(text, writer, MessageTypeDefOf.TaskCompletion, historical: false);
        doing[home.uniqueID] = text;
        string variant = wish.Errand == CareErrand.Readings ? "readings" : writer == patient ? "own" : "for another";
        if (Seen.Wants("radio.care-wrote", patient, variant)) Seen.Note("radio.care-wrote", patient, writer.LabelShort + " to " + wish.Far.LabelCap, variant, new[] { new KeyValuePair<string, double>("goodwill", cost) });
    }

    // ---- Testing ----

    /// <summary>For testing: nobody has to wait to be written of again.</summary>
    internal static void ForgetWaits()
    {
        troubles.Clear();
        readings.Clear();
        wishes.Clear();
    }
}

/// <summary>The counsellor and the patient as a kind of writing people take up by themselves: what the hour's look does is <see cref="CareWriters"/>'s.</summary>
public sealed class CounsellingWorker : PhobosCorrespondenceWorker
{
    public override void Look(Map home) => CareWriters.Look(home);
    public override string Doing(Map home) => CareWriters.Doing(home);
}
