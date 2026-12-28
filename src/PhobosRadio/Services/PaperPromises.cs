using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Mail;
using Phobos.Framework.Uninstall;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A paper that was burnt or lost, of which another town keeps a copy: its words, its figure and its names, as they were. Saved.</summary>
public sealed class LostPaper : IExposable
{
    public JointPaper? paper;
    /// <summary>The player has been told.</summary>
    public bool told;

    public void ExposeData()
    {
        Scribe_Deep.Look(ref paper, "PhobosLostPaper");
        Scribe_Values.Look(ref told, "PhobosLostPaperTold");
    }
}

/// <summary>A town papers were written with that is gone, and who has a copy of them since, if anybody. Saved.</summary>
public sealed class FallenTown : IExposable
{
    /// <summary>The researcher there, by the number joint research knew them by; and what they, the town and its people were called.</summary>
    public int partner;
    public string researcher = "?", town = "?", faction = "?";
    public Faction? of, by;
    public long at, next;
    /// <summary>The town the colony has sent copies to.</summary>
    public Settlement? keeper;
    /// <summary>Somebody has asked, or nobody ever will.</summary>
    public bool over;

    public void ExposeData()
    {
        Scribe_Values.Look(ref partner, "PhobosFallenPartner");
        Scribe_Values.Look(ref researcher, "PhobosFallenResearcher", "?");
        Scribe_Values.Look(ref town, "PhobosFallenTown", "?");
        Scribe_Values.Look(ref faction, "PhobosFallenFaction", "?");
        Scribe_References.Look(ref of, "PhobosFallenOf");
        Scribe_References.Look(ref by, "PhobosFallenBy");
        Scribe_Values.Look(ref at, "PhobosFallenAt");
        Scribe_Values.Look(ref next, "PhobosFallenNext");
        Scribe_References.Look(ref keeper, "PhobosFallenKeeper");
        Scribe_Values.Look(ref over, "PhobosFallenOver");
    }
}

/// <summary>A question a results paper left open. Saved, and kept when the paper itself is gone.</summary>
public sealed class LeftOpen : IExposable
{
    public int id;
    public OpenQuestion question;
    public float limit;
    public JointFieldDef? field;
    /// <summary>The paper it stands in, the town it was written with, and whose that town was.</summary>
    public string paper = "?", town = "?";
    public Faction? faction;
    /// <summary>The paper that answers it; "" while none does.</summary>
    public string answeredBy = "";

    public bool Open => answeredBy.Length == 0;

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosQuestionId");
        Scribe_Values.Look(ref question, "PhobosQuestion");
        Scribe_Values.Look(ref limit, "PhobosQuestionLimit");
        Scribe_Defs.Look(ref field, "PhobosQuestionField");
        Scribe_Values.Look(ref paper, "PhobosQuestionPaper", "?");
        Scribe_Values.Look(ref town, "PhobosQuestionTown", "?");
        Scribe_References.Look(ref faction, "PhobosQuestionFaction");
        Scribe_Values.Look(ref answeredBy, "PhobosQuestionAnswered", "");
    }
}

/// <summary>
/// What a joint paper says of itself, kept (Radio 0.586.0; docs/development/research-letters-and-payback.md, slice rw-s3). <b>"The full tables are kept at both places"</b>: a paper that is burnt or
/// lost can be had again from the town it was written with, by mail, once (RW20). Where that town has fallen, the colony's is the only copy, and sooner or later somebody writes for it (RW21).
/// <b>"We would like to be told"</b>: the question a results paper leaves is a real one, and research done somewhere far enough beyond both places answers it, in a paper of its own (RW22).
/// <para>Cost: nothing for a paper that stands on its shelf. Once a game hour, three counts; once a day while a fallen town's papers are here and nobody has asked, one look for them.</para>
/// </summary>
public static class PaperPromises
{
    /// <summary>The most papers a colony can ask for again at one time, the oldest let go first [A].</summary>
    const int MostLost = 40;
    /// <summary>How long after a town falls anybody asks for its papers, and how long it is worth trying [A].</summary>
    const int AskAfterDays = 15, AskUntilDays = 90;

    static List<LostPaper> lost = new();
    static List<FallenTown> fallen = new();
    static List<LeftOpen> open = new();
    static int nextId = 1;

    static long Now => Find.TickManager.TicksAbs;

    internal static void Clear()
    {
        lost = new List<LostPaper>();
        fallen = new List<FallenTown>();
        open = new List<LeftOpen>();
        nextId = 1;
    }

    internal static void ExposeData()
    {
        Scribe_Collections.Look(ref lost, "PhobosPapersLost", LookMode.Deep);
        Scribe_Collections.Look(ref fallen, "PhobosPapersFallen", LookMode.Deep);
        Scribe_Collections.Look(ref open, "PhobosPapersQuestions", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosPapersNextQuestion", 1);
        lost ??= new List<LostPaper>();
        fallen ??= new List<FallenTown>();
        open ??= new List<LeftOpen>();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        lost.RemoveAll(static each => each?.paper == null);
        fallen.RemoveAll(static each => each == null);
        open.RemoveAll(static each => each?.field == null);
    }

    // ---- Every game hour ----

    internal static void Look()
    {
        if (lost.Count > 0) TellLost();
        if (fallen.Count == 0) return;
        foreach (FallenTown each in fallen)
            if (!each.over && Now >= each.next) SomebodyAsks(each);
    }

    // ---- The other copy (RW20) ----

    static bool Same(JointPaper paper, int partner, string town, string faction) =>
        paper.PartnerId > 0 && partner > 0 ? paper.PartnerId == partner : paper.Town == town && paper.FactionName == faction;

    static FallenTown? FallenOf(JointPaper paper) => fallen.FirstOrDefault(each => Same(paper, each.partner, each.town, each.faction));

    /// <summary>The town that keeps a copy of a paper: the one it was written with, or, where that has fallen, one the colony has sent a copy to; null when the colony's is the only one.</summary>
    public static Settlement? KeeperOf(JointPaper paper)
    {
        Settlement? town = FallenOf(paper) is { } gone ? gone.keeper
            : JointResearch.Partners.FirstOrDefault(each => Same(paper, each.id, each.townName, each.faction?.Name ?? ""))?.town
            ?? Find.WorldObjects.Settlements.Find(each => each.Label == paper.Town && each.Faction is { IsPlayer: false } theirs && theirs.Name == paper.FactionName);
        return town is { Destroyed: false } ? town : null;
    }

    /// <summary>Whether something is the colony's to lose: on a map, with one of its own people, or in a caravan or a pod of its own. What a trader has bought is not.</summary>
    static bool Ours(Thing thing)
    {
        if (thing.Spawned) return true;
        for (IThingHolder? holder = thing.ParentHolder; holder != null; holder = holder.ParentHolder)
            switch (holder)
            {
                case Map: return true;
                case PassingShip: return false;
                case Pawn pawn: return pawn.Faction is not { IsPlayer: false };
                case WorldObject place: return place.Faction is { IsPlayer: true };
            }
        return false;
    }

    /// <summary>A paper is about to be destroyed.</summary>
    internal static void Destroying(JointPaper paper)
    {
        if (Current.ProgramState == ProgramState.Playing && Ours(paper)) Lost(paper);
    }

    /// <summary>So is a folder, with everything in it: by the time the papers' own turn comes, nobody can tell whose they were.</summary>
    internal static void Destroying(PaperFolder folder)
    {
        if (Current.ProgramState != ProgramState.Playing || !Ours(folder)) return;
        foreach (JointPaper paper in folder.Papers) Lost(paper);
    }

    /// <summary>A paper of the colony's is gone: where a town keeps a copy, it can be asked for. One that was a copy itself is not sent twice, unless it was never <paramref name="printed"/>.</summary>
    internal static void Lost(JointPaper paper, bool printed = true)
    {
        if (CleanupService.Sweeping || printed && paper.Reprint) return;
        if (KeeperOf(paper) == null)
        {
            if (FallenOf(paper) is { } gone)
                Messages.Message("PhobosRadioPapers_LastGone".Translate(paper.Title.Named("TITLE"), gone.town.Named("TOWN")).Resolve(), MessageTypeDefOf.NegativeEvent, historical: false);
            return;
        }
        lost.Add(new LostPaper { paper = paper.Copy() });
        if (lost.Count > MostLost) lost.RemoveAt(0);
    }

    /// <summary>Says once, for all that went together, that there are other copies; and lets go of any whose keeper is gone.</summary>
    static void TellLost()
    {
        lost.RemoveAll(static each => KeeperOf(each.paper!) == null);
        foreach (IGrouping<Settlement, LostPaper> there in lost.Where(static each => !each.told).GroupBy(static each => KeeperOf(each.paper!)!).ToList())
        {
            NamedArgument town = there.Key.LabelCap.Named("TOWN");
            string text = (there.Count() == 1 ? "PhobosRadioPapers_LostOne".Translate(there.First().paper!.Title.Named("TITLE"), town) : "PhobosRadioPapers_LostMany".Translate(there.Count().Named("COUNT"), town)).Resolve();
            foreach (LostPaper each in there) each.told = true;
            Messages.Message(text, there.Key, MessageTypeDefOf.NeutralEvent, historical: false);
            RadioLog.Add(RadioLogKind.Diplomacy, text);
        }
    }

    /// <summary>The papers of the colony's that are gone and that this town keeps copies of.</summary>
    internal static List<JointPaper> KeptAt(MapParent town) => lost.Where(each => KeeperOf(each.paper!) == town).Select(static each => each.paper!).ToList();

    /// <summary>They have come, and wait to be printed: they are lost no more, unless that goes wrong too.</summary>
    internal static void Sent(JointPaper paper) => lost.RemoveAll(each => each.paper == paper);

    // ---- The last copy (RW21) ----

    /// <summary>A town papers were written with is gone, or another faction's. What that means for its papers, in words with a space before them; "" for nothing.</summary>
    internal static string Fell(JointPartner partner)
    {
        var gone = new FallenTown
        {
            partner = partner.id, researcher = partner.researcher, town = partner.townName, faction = partner.faction?.Name ?? "", of = partner.faction,
            by = partner.town is { Destroyed: false } taken ? taken.Faction : null, at = Now, next = Now + AskAfterDays * GenDate.TicksPerDay,
        };
        int copies = lost.RemoveAll(each => Same(each.paper!, gone.partner, gone.town, gone.faction));
        fallen.Add(gone);
        int here = Held(gone).Count;
        string text = here == 0 ? "" : " " + "PhobosRadioPapers_OnlyCopies".Translate(here.Named("COUNT")).Resolve();
        if (copies > 0) text += " " + "PhobosRadioPapers_CopiesLost".Translate(copies.Named("COUNT")).Resolve();
        if (here > 0 && Seen.Wants("radio.paper-last-copy")) Seen.Note("radio.paper-last-copy", null, gone.town, null, new[] { new KeyValuePair<string, double>("papers", here) });
        return text;
    }

    internal static FallenTown? FallenBy(int partner) => fallen.FirstOrDefault(each => each.partner == partner);
    /// <summary>For testing: any of them.</summary>
    internal static FallenTown? AnyFallen => fallen.LastOrDefault();

    /// <summary>The papers of a fallen town's that the colony has: at its homes, in folders and out, waiting to be printed, or with a caravan.</summary>
    internal static List<JointPaper> Held(FallenTown gone)
    {
        IEnumerable<JointPaper> all = HomePrinting.All.Select(static print => print.content).OfType<JointPaper>();
        foreach (Map map in Find.Maps)
            all = all.Concat(BookHolders.At<JointPaper>(map, JointResearchDefOf.PhobosRadio_JointPaper)).Concat(BookHolders.At<PaperFolder>(map, JointResearchDefOf.PhobosRadio_PaperFolder).SelectMany(static folder => folder.Papers));
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
            if (caravan.IsPlayerControlled)
                foreach (Thing thing in CaravanInventoryUtility.AllInventoryItems(caravan))
                    all = thing is JointPaper one ? all.Append(one) : thing is PaperFolder folder ? all.Concat(folder.Papers) : all;
        return all.Where(paper => Same(paper, gone.partner, gone.town, gone.faction)).ToList();
    }

    /// <summary>Whoever has most reason to want a fallen town's papers writes for them, once, when there is room in the mail: its own people elsewhere, then whoever holds it now, then anybody.</summary>
    static void SomebodyAsks(FallenTown gone)
    {
        gone.next = Now + GenDate.TicksPerDay;
        if (Now - gone.at > AskUntilDays * GenDate.TicksPerDay) gone.over = true;
        if (gone.over || Held(gone).Count == 0) return;
        foreach (Map home in Find.Maps)
        {
            if (!home.IsPlayerHome || !SatelliteMail.HasStation(home) || !MailBudget.Room(home.Parent)) continue;
            gone.over = gone.of != null && Asks(gone.of) || gone.by is { IsPlayer: false } && Asks(gone.by) || Asks(null);
            if (gone.over) return;
            bool Asks(Faction? who) => WorldPost.Write(PaperDefOf.PhobosRadio_LastCopy, home, who, gone.partner.ToString());
        }
    }

    /// <summary>For testing: whoever would ask for a fallen town's papers thinks of it now.</summary>
    internal static string ComeDue()
    {
        if (fallen.Count == 0) return "No town that papers were written with has fallen.";
        foreach (FallenTown each in fallen) (each.next, each.over) = (Now, false);
        Look();
        return fallen.Select(each => $"{each.town}: papers here {Held(each).Count}, {(each.over ? "somebody writes" : "nobody writes (no station, no room in the mail, or no papers)")}, copy at {each.keeper?.Label ?? "no other town"}").ToLineList();
    }

    // ---- The open question (RW22) ----

    static PlaceClimate? ClimateOf(PlanetTile tile) => WorldPlaces.OnSurface(tile) && Find.WorldGrid[tile] is { } place ? new PlaceClimate(place.temperature, place.elevation, place.rainfall) : null;

    /// <summary>The question a paper leaves open, of those that some place in this world could answer; null with none. It is in the list from now on, under the paper's name once it has one.</summary>
    internal static LeftOpen? Leave(JointFieldDef? field, JointPartner partner, Map home, int seed)
    {
        if (field == null || partner.town is not { } town || ClimateOf(home.Tile) is not { } here || ClimateOf(town.Tile) is not { } there) return null;
        foreach (OpenQuestion question in OpenQuestionRule.Order(seed))
        {
            double limit = OpenQuestionRule.Limit(question, here, there);
            if (!Find.WorldGrid.Surface.Tiles.Any(tile => !tile.WaterCovered && tile.hilliness != Hilliness.Impassable && tile.PrimaryBiome.canBuildBase
                && OpenQuestionRule.Answers(question, limit, new PlaceClimate(tile.temperature, tile.elevation, tile.rainfall)))) continue;
            var left = new LeftOpen { id = nextId++, question = question, limit = (float)limit, field = field, town = partner.townName, faction = partner.faction };
            open.Add(left);
            return left;
        }
        return null;
    }

    /// <summary>The oldest open question in a project's field that research done at this home answers; null with none.</summary>
    public static LeftOpen? AnsweredAt(ResearchProjectDef project, Map home)
    {
        if (!open.Exists(static each => each.Open) || JointFields.Of(project) is not { } field || ClimateOf(home.Tile) is not { } here) return null;
        return open.Find(each => each.Open && each.field == field && OpenQuestionRule.Answers(each.question, each.limit, here));
    }

    public static LeftOpen? Question(int id) => id <= 0 ? null : open.Find(each => each.id == id);

    /// <summary>What a question asks for, in words: "below -12C on average over the year".</summary>
    public static string Words(OpenQuestion question, float limit) => question switch
    {
        OpenQuestion.Colder => "PhobosRadioPapers_QuestionColder".Translate(limit.ToStringTemperature("F0").Named("LIMIT")),
        OpenQuestion.Hotter => "PhobosRadioPapers_QuestionHotter".Translate(limit.ToStringTemperature("F0").Named("LIMIT")),
        OpenQuestion.Higher => "PhobosRadioPapers_QuestionHigher".Translate(limit.ToString("N0").Named("LIMIT")),
        _ => "PhobosRadioPapers_QuestionWetter".Translate(limit.ToString("N0").Named("LIMIT")),
    };

    // ---- What a paper says of itself now ----

    /// <summary>Who else has a copy of it, and what became of its question: a line each, for under the paper.</summary>
    internal static IEnumerable<string> Standing(JointPaper paper)
    {
        if (Question(paper.QuestionId) is { } left)
            yield return (left.Open ? "PhobosRadioPapers_StillOpen".Translate(Words(left.question, left.limit).Named("WHERE"), (left.field?.label ?? "").Named("FIELD"))
                : "PhobosRadioPapers_NowAnswered".Translate(left.answeredBy.Named("TITLE"))).Resolve();
        if (KeeperOf(paper) is { } keeper) yield return (paper.Reprint ? "PhobosRadioPapers_IsReprint" : "PhobosRadioPapers_OtherCopy").Translate(keeper.LabelCap.Named("TOWN")).Resolve();
        else if (FallenOf(paper) is { } gone) yield return "PhobosRadioPapers_OnlyCopy".Translate(gone.town.Named("TOWN")).Resolve();
    }
}

/// <summary>Asks a town for its copies of the papers the colony has lost (RW20): all of them in one answer, each to be printed at the station like the first time.</summary>
public sealed class SatelliteMailReprint : SatelliteMailWorker
{
    public override string? Refusal(Map home, MapParent far) => PaperPromises.KeptAt(far).Count == 0 ? "PhobosRadioPapers_NoneKept".Translate(far.LabelCap.Named("TOWN")).Resolve() : null;

    public override void Written(SatelliteMailItem item)
    {
        if (item.Far is { } far) SatelliteMail.SizeAnswer(item, Def.replyKilobytes * Math.Max(1, PaperPromises.KeptAt(far).Count));
    }

    public override void Answered(SatelliteMailItem item, Map home, Settlement town)
    {
        List<JointPaper> papers = PaperPromises.KeptAt(town);
        if (papers.Count == 0) return;
        foreach (JointPaper paper in papers)
        {
            PaperPromises.Sent(paper);
            HomePrinting.Wait(JointResearchDefOf.PhobosRadio_MailResearch, paper, home, town.Label, "PhobosRadioPapers_ReprintCame".Translate(town.LabelCap.Named("TOWN"), paper.Title.Named("TITLE")).Resolve());
        }
        RadioMail.Letter(item, home, town, Reply(home, town));
        if (Seen.Wants("radio.paper-reprint")) Seen.Note("radio.paper-reprint", null, town.LabelCap + ": " + papers[0].Title, null, new[] { new KeyValuePair<string, double>("papers", papers.Count) });
    }
}

/// <summary>
/// Somebody writes for the last copy of what was found out with a town that has fallen (RW21). What they are to that town is the truth: its own people elsewhere, whoever holds it now, or somebody who
/// never knew it. A copy costs the colony a letter. Its own people hear of one that goes to whoever took their town.
/// </summary>
public sealed class WorldLetterLastCopy : WorldLetterWorker
{
    static FallenTown? Of(WorldAffair affair) => int.TryParse(affair.say.GetValueOrDefault("word"), out int id) ? PaperPromises.FallenBy(id) : PaperPromises.AnyFallen;

    public override bool Asks(WorldAffair affair) => base.Asks(affair) && affair.outcome.Length == 0;

    public override bool Begin(WorldAffair affair)
    {
        if (Of(affair) is not { } gone || PaperPromises.Held(gone) is not { Count: > 0 } papers) return false;
        Faction? by = affair.town?.Faction;
        affair.topic = by == gone.of ? "own" : by == gone.by ? "taker" : "other";
        affair.say["word"] = gone.partner.ToString();
        Say(affair, "fallen", gone.town);
        Say(affair, "author", gone.researcher);
        Say(affair, "title", papers[0].Title);
        Say(affair, "about", papers[0].ProjectLabel);
        return true;
    }

    int Loss => -Math.Max(1, Def.goodwill / 2);

    /// <summary>The fallen town's own people, where a copy for this town would be a copy for those who took it, and they are still somebody to talk to.</summary>
    static Faction? Hurt(WorldAffair affair) => affair.topic == "taker" && Of(affair)?.of is { defeated: false, Hidden: false, HasGoodwill: true } of && !of.HostileTo(Faction.OfPlayer) ? of : null;

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        string tip = GoodwillText(affair, Def.goodwill);
        if (Hurt(affair) is { } hurt) tip += "\n\n" + "PhobosRadioPapers_CopyHurts".Translate(hurt.Name.Named("FACTION"), Loss.ToStringWithSign().Named("GOODWILL")).Resolve();
        MailAction copy = Choice(affair, home, "PhobosRadioPapers_SendCopy".Translate().Resolve(), "copy", tip);
        yield return Of(affair) is { } gone && PaperPromises.Held(gone).Count > 0 ? copy : copy with { Refusal = "PhobosRadioPapers_NoCopyLeft".Translate(affair.say.GetValueOrDefault("fallen", "?").Named("TOWN")).Resolve() };
        yield return Choice(affair, home, "PhobosRadioPapers_KeepIt".Translate().Resolve(), "no", "PhobosRadioPapers_KeepItTip".Translate().Resolve());
    }

    public override void Answered(WorldAffair affair, string answer)
    {
        if (answer != "copy" || Of(affair) is not { } gone) return;
        gone.keeper = affair.town;
        affair.outcome = "copied";
        WorldPost.Goodwill(affair.town?.Faction, Def.goodwill);
        WorldPost.Goodwill(Hurt(affair), Loss);
        WorldPost.Note(affair, "PhobosRadioPapers_CopyThere".Translate(affair.townName.Named("TOWN")).Resolve());
        if (Seen.Wants("radio.paper-copy-sent", null, affair.topic)) Seen.Note("radio.paper-copy-sent", null, gone.town + " to " + affair.townName, affair.topic);
        Then(affair);
    }

    public override void Due(WorldAffair affair) => WorldPost.WriteAgain(affair, "r_thankssubject", "r_thanks");
}

/// <summary>A paper that answers a question an earlier one left open: it is written when notes come home to a place far enough beyond (RW22).</summary>
public sealed class JointPaperReply : JointPaperKindWorker
{
    /// <summary>What it is worth to the town that asked [A].</summary>
    const int Goodwill = 3;

    public override bool Due(JointPartner partner, ResearchProjectDef project, float part, bool last) => last && partner.HomeMap is { } home && PaperPromises.AnsweredAt(project, home) != null;

    public override void Prepare(JointPaper paper, JointPartner partner, ResearchProjectDef project, Map home)
    {
        if (PaperPromises.AnsweredAt(project, home) is { } left) paper.AnswersId = left.id;
    }

    public override void Tell(JointPaper paper, LetterTold told)
    {
        if (PaperPromises.Question(paper.AnswersId) is not { } left) return;
        told.Fact("asked", left.paper);
        told.Fact("askedtown", left.town);
        told.Fact("where", PaperPromises.Words(left.question, left.limit));
        told.Asked("question", left.question.ToString());
        told.Asked("stands", Find.WorldObjects.Settlements.Exists(town => town.Label == left.town && town.Faction == left.faction) ? "true" : "false");
    }

    public override void Written(JointPaper paper, JointPartner partner, Map home)
    {
        if (PaperPromises.Question(paper.AnswersId) is not { } left) return;
        left.answeredBy = paper.Title;
        string text = "PhobosRadioPapers_Answers".Translate(paper.Title.Named("TITLE"), left.paper.Named("ASKED"), left.town.Named("TOWN")).Resolve();
        Messages.Message(text, home.Parent, MessageTypeDefOf.PositiveEvent, historical: false);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        // The town the work was done with has its thanks in the work; the one that asked hears of it.
        if (left.faction is { defeated: false } asked && asked != partner.faction && !asked.HostileTo(Faction.OfPlayer)) WorldPost.Goodwill(asked, Goodwill);
        if (Seen.Wants("radio.paper-reply", null, left.question.ToString())) Seen.Note("radio.paper-reply", null, paper.Title + " answers " + left.paper, left.question.ToString());
    }
}

[DefOf]
public static class PaperDefOf
{
    public static WorldLetterDef PhobosRadio_LastCopy = null!;

    static PaperDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(PaperDefOf));
}
