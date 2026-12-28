using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What a town's researcher has asked for, and how far it is met. Saved.</summary>
public sealed class JointAsk : IExposable
{
    public JointAskDef? def;
    /// <summary>What it is worth, in points of bench work: what is worked instead, when it cannot be had.</summary>
    public float points;
    /// <summary>All of it and how much is done, in the kind's own measure: points at a bench, hours of a log, pieces of a sample.</summary>
    public float need = 1f, done;
    /// <summary>How many rounds have gone since it was asked.</summary>
    public int rounds;
    /// <summary>The sample asked for, and the thing a picture is asked of, with what it was called then.</summary>
    public ThingDef? sample;
    public Thing? subject;
    public string subjectName = "";
    /// <summary>The colonist who did the last of it.</summary>
    public string helper = "";
    /// <summary>What was seen while a log was kept, and for how many hours.</summary>
    public Dictionary<string, int> seen = new();

    // Since Radio 0.171.0 (JointInitiative).
    /// <summary>Asked, and the player has not said yes: nothing is done about it, and it is gone at <see cref="until"/>, in game ticks.</summary>
    public bool offered;
    public int until;
    /// <summary>They asked for it of their own accord, and not in return for notes.</summary>
    public bool first;
    /// <summary>Of figures that did not agree: they were let stand; or they were run again, and the colony's were the right ones.</summary>
    public bool stood, ours;
    /// <summary>
    /// Of figures that did not agree (Radio 0.582.0, RW8): the bench work behind the colony's and behind the town's, settled when the doubt was raised, since whoever was right was right already then.
    /// Hours are 0 for a doubt raised before that.
    /// </summary>
    public float oursSkill, oursBench, oursHours, theirsSkill, theirsBench, theirsHours;
    /// <summary>What they ask to be taught.</summary>
    public ResearchProjectDef? lesson;

    public bool Met => done >= need;
    /// <summary>The next round waits for it. What was asked as a favour holds nothing up.</summary>
    public bool Holds => !Met && !offered && !first && rounds >= (def?.patience ?? 0);
    public float Part => need <= 0f ? 1f : Mathf.Clamp01(done / need);
    /// <summary>What was seen most while the log was kept; null with nothing.</summary>
    public string? Noted => seen.Count == 0 ? null : seen.MaxBy(pair => pair.Value).Key;

    public void ExposeData()
    {
        // A thing that is gone cannot be found again when the save is loaded.
        if (Scribe.mode == LoadSaveMode.Saving && subject is { Destroyed: true }) subject = null;
        Scribe_Defs.Look(ref def, "PhobosJointAskKind");
        Scribe_Values.Look(ref points, "PhobosJointAskPoints");
        Scribe_Values.Look(ref need, "PhobosJointAskNeed", 1f);
        Scribe_Values.Look(ref done, "PhobosJointAskMet");
        Scribe_Values.Look(ref rounds, "PhobosJointAskRounds");
        Scribe_Defs.Look(ref sample, "PhobosJointAskSample");
        Scribe_References.Look(ref subject, "PhobosJointAskSubject");
        Scribe_Values.Look(ref subjectName, "PhobosJointAskSubjectName", "");
        Scribe_Values.Look(ref helper, "PhobosJointAskHelper", "");
        Scribe_Collections.Look(ref seen, "PhobosJointAskSeen", LookMode.Value, LookMode.Value);
        seen ??= new Dictionary<string, int>();
        Scribe_Values.Look(ref offered, "PhobosJointAskOffered");
        Scribe_Values.Look(ref until, "PhobosJointAskUntil");
        Scribe_Values.Look(ref first, "PhobosJointAskFirst");
        Scribe_Values.Look(ref stood, "PhobosJointAskStood");
        Scribe_Values.Look(ref ours, "PhobosJointAskOurs");
        Scribe_Values.Look(ref oursSkill, "PhobosJointAskOursSkill");
        Scribe_Values.Look(ref oursBench, "PhobosJointAskOursBench");
        Scribe_Values.Look(ref oursHours, "PhobosJointAskOursHours");
        Scribe_Values.Look(ref theirsSkill, "PhobosJointAskTheirsSkill");
        Scribe_Values.Look(ref theirsBench, "PhobosJointAskTheirsBench");
        Scribe_Values.Look(ref theirsHours, "PhobosJointAskTheirsHours");
        Scribe_Defs.Look(ref lesson, "PhobosJointAskLesson");
    }
}

/// <summary>What a kind of ask counts, and whether a home could meet it (<see cref="JointAskDef"/>).</summary>
public abstract class JointAskWorker
{
    public JointAskDef Def = null!;

    /// <summary>Sets what is wanted, for an ask that is being made. False when this home could not meet it.</summary>
    public abstract bool Fill(JointAsk ask, JointPartner partner, Map home);
    /// <summary>Whether it can still be met at all; when not, bench work is done instead.</summary>
    public virtual bool Stands(JointAsk ask) => true;
    /// <summary>Whether nothing can go on with it just now.</summary>
    public virtual bool Stopped(JointAsk ask, Map home) => false;
    /// <summary>An hour of the game has gone by.</summary>
    public virtual void Hour(JointAsk ask, Map home) { }
    /// <summary>An amount of it, in words.</summary>
    public abstract string Amount(JointAsk ask, JointPartner partner, float amount);
    /// <summary>What it is, in words.</summary>
    public virtual string Asked(JointAsk ask, JointPartner partner) => Amount(ask, partner, ask.need);
    /// <summary>It has just been done: what comes of it, in words, after the kind's own; "" for nothing (Radio 0.171.0).</summary>
    public virtual string Done(JointAsk ask, JointPartner partner) => ask.sample != null ? ""
        : (partner.project != null ? "PhobosRadioJoint_WithNext" : "PhobosRadioJoint_ByItself").Translate().Resolve();
}

/// <summary>Hours at a bench on the town's own problem: any home that does research can.</summary>
public class JointAskBench : JointAskWorker
{
    public override bool Fill(JointAsk ask, JointPartner partner, Map home)
    {
        ask.need = ask.points;
        return true;
    }

    public override string Amount(JointAsk ask, JointPartner partner, float amount) => JointResearch.HoursText(partner.HomeMap, partner.lastAbout, amount);
}

/// <summary>The same work run again at a bench, because the two sets of figures do not agree (Radio 0.171.0, DL74).</summary>
public class JointAskCheck : JointAskBench
{
    public override string Done(JointAsk ask, JointPartner partner) => JointInitiative.Checked(partner, ask);
}

/// <summary>Something the colony has finished, written up at a bench for a town whose people do not know it yet (Radio 0.171.0, DL72).</summary>
public class JointAskLesson : JointAskBench
{
    public override bool Fill(JointAsk ask, JointPartner partner, Map home)
    {
        ask.lesson = JointInitiative.Lesson(partner);
        return ask.lesson != null && base.Fill(ask, partner, home);
    }

    public override bool Stands(JointAsk ask) => ask.lesson != null;
    public override string Asked(JointAsk ask, JointPartner partner) => ask.lesson?.label ?? "?";
}

/// <summary>A log kept for some time: each hour counts while the station works and, where the Def names things, while one of them has power too.</summary>
public class JointAskWatch : JointAskWorker
{
    protected virtual bool Working(Map home)
    {
        if (Def.things.Count == 0) return true;
        foreach (Building building in home.listerBuildings.allBuildingsColonist)
            if (Def.things.Contains(building.def.defName) && building.GetComp<CompPowerTrader>() is null or { PowerOn: true } && !building.IsBrokenDown()) return true;
        return false;
    }

    /// <summary>What was to be seen this hour, for the thanks; null with nothing to say.</summary>
    protected virtual string? Note(Map home) => null;

    static bool StationWorks(Map home)
    {
        foreach (CompRadio station in RadioNet.For(home).Stations)
            if (RadioFlare.Works(station.parent)) return true;
        return false;
    }

    public override bool Fill(JointAsk ask, JointPartner partner, Map home)
    {
        if (Stopped(ask, home)) return false;
        // No longer than the next round takes to gather, so that keeping it holds nothing up.
        double? gather = partner.project is not { IsFinished: false } project ? null
            : JointWorkRule.GatherHours(project.Cost, partner.work, JointResearch.BestPerHour(home, project), RadioRulesDef.Current.jointBenchHoursADay, JointResearch.Figures);
        ask.need = Mathf.Ceil((float)JointWorkRule.WatchHours(Def.hours, gather, JointResearch.Figures));
        return true;
    }

    public override bool Stopped(JointAsk ask, Map home) => !StationWorks(home) || !Working(home);

    public override void Hour(JointAsk ask, Map home)
    {
        if (Stopped(ask, home)) return;
        ask.done += 1f;
        if (Note(home) is { Length: > 0 } note) ask.seen[note] = ask.seen.GetValueOrDefault(note) + 1;
    }

    public override string Amount(JointAsk ask, JointPartner partner, float amount) => Mathf.CeilToInt(amount * GenDate.TicksPerHour).ToStringTicksToPeriod();
}

/// <summary>A log of the weather over the home.</summary>
public class JointAskWeather : JointAskWatch
{
    protected override string? Note(Map home) => home.weatherManager?.curWeather?.label;
}

/// <summary>What a home's radar sees, hour by hour.</summary>
public class JointAskRadar : JointAskWatch
{
    protected override bool Working(Map home) => MapComponent_PhobosRadar.For(home).WorkingRadarCount > 0;
}

/// <summary>The HF bands, by the beacons a station's monitor hears. An hour in which none is heard says as much as any other.</summary>
public class JointAskSoundings : JointAskWatch
{
    protected override bool Working(Map home)
    {
        foreach (CompRadio station in RadioNet.For(home).Stations)
            if (RadioFlare.Works(station.parent) && RadioUpgrades.Figure(station.parent, RadioDigital.BeaconMonitor, 0f) >= 1f) return true;
        return false;
    }

    protected override string? Note(Map home)
    {
        BeaconHeard? farthest = null;
        foreach (BeaconHeard heard in RadioBeacons.HeardOn(home))
            if (farthest == null || heard.Km > farthest.Km) farthest = heard;
        return farthest?.Call;
    }
}

/// <summary>A still picture of one thing at the home: a work of art, an animal of the colony's with a name, or something built that the town works on too.</summary>
public class JointAskPicture : JointAskWorker
{
    public override bool Fill(JointAsk ask, JointPartner partner, Map home)
    {
        if (partner.town is not { } town) return false;
        List<JointFieldDef> fields = JointFields.Of(town);
        List<Thing> art = new(), built = new();
        foreach (Building building in home.listerBuildings.allBuildingsColonist)
        {
            if (building.GetComp<CompArt>() is { Active: true, CanShowArt: true }) art.Add(building);
            else if (building.def.researchPrerequisites is { Count: > 0 } needed && needed.Any(project => JointFields.Of(project) is { } field && fields.Contains(field))) built.Add(building);
        }
        List<Thing> animals = home.mapPawns.SpawnedColonyAnimals.Where(animal => animal.Name is { Numerical: false }).ToList<Thing>();
        if (!new[] { art, built, animals }.Where(group => group.Count > 0).TryRandomElement(out List<Thing> chosen)) return false;
        ask.subject = chosen.RandomElement();
        ask.subjectName = NameOf(ask.subject);
        ask.need = 1f;
        return true;
    }

    static string NameOf(Thing thing) => thing switch
    {
        Pawn animal => "PhobosRadioJoint_PictureAnimal".Translate(animal.Name.ToStringShort.Named("NAME"), animal.kindDef.label.Named("KIND")).Resolve(),
        _ when thing.TryGetComp<CompArt>() is { Active: true, CanShowArt: true } art => "PhobosRadioJoint_PictureArt".Translate(art.Title.Named("TITLE"), thing.def.label.Named("KIND")).Resolve(),
        _ => "PhobosRadioJoint_PictureBuilt".Translate(thing.def.label.Named("KIND")).Resolve(),
    };

    public override bool Stands(JointAsk ask) => ask.subject is { Destroyed: false } and not Pawn { Dead: true };
    public override bool Stopped(JointAsk ask, Map home) => ask.subject?.MapHeld != home || !ask.subject.Spawned;
    public override string Amount(JointAsk ask, JointPartner partner, float amount) => ask.subjectName;
}

/// <summary>A few of something the home has in its stores that the town works with, taken there by anybody: never silver.</summary>
public class JointAskSamples : JointAskWorker
{
    public override bool Fill(JointAsk ask, JointPartner partner, Map home)
    {
        if (partner.town is not { } town || !JointJourneys.ByRoad(home, town, Def.mostTiles)) return false;
        List<string> categories = JointFields.Of(town).SelectMany(field => field.samples).Distinct().ToList();
        if (categories.Count == 0) return false;
        var found = new List<(ThingDef Thing, int Count)>();
        foreach ((ThingDef thing, int have) in home.resourceCounter.AllCountedAmounts)
            if (have > 0 && Sendable(thing) && JointFieldTest.InCategory(thing, categories) && JointWorkRule.SampleCount(have, thing.BaseMarketValue, Def.worth, Def.most) is > 0 and var count) found.Add((thing, count));
        if (!found.TryRandomElement(out (ThingDef Thing, int Count) one)) return false;
        (ask.sample, ask.need) = (one.Thing, one.Count);
        return true;
    }

    /// <summary>Not silver, and nothing that came from a person.</summary>
    static bool Sendable(ThingDef thing) => thing != ThingDefOf.Silver && thing != ThingDefOf.Human.race.meatDef && thing != ThingDefOf.Human.race.leatherDef;

    public override bool Stands(JointAsk ask) => ask.sample != null;
    public override string Amount(JointAsk ask, JointPartner partner, float amount) => Mathf.CeilToInt(amount).ToString();
    public override string Asked(JointAsk ask, JointPartner partner) => ask.sample?.label ?? "?";
}

/// <summary>
/// What a town asks for in return for its notes (Radio 0.165.0; docs/development/radio-data-links.md, DL67; slice J3): chosen when its answer comes, among the kinds this home
/// could meet now, those that suit the town's fields first, and never one that costs more than the notes saved (<see cref="JointAskDef.leastHoursSaved"/>). Any of them
/// may be met with bench work instead, or turned down for a little goodwill, so none is ever in the way for good.
/// <para>Cost: with no ask under way, nothing. With one, once a game hour: for a log, a look at the home's stations and radars; for soundings also what its beacon
/// monitors hear, which is worked out once an hour for the whole mod and kept. A picture or a sample: one read of the thing.</para>
/// </summary>
public static class JointAsks
{
    /// <summary>How often a kind that suits none of the town's fields is asked, beside one that does.</summary>
    const float Elsewhere = 0.2f;

    // ---- Asking ----

    /// <summary>
    /// What they ask for, for notes worth <paramref name="points"/> of bench work in return. <paramref name="saved"/> is what the notes saved, in hours at the bench. With
    /// <paramref name="first"/> it is in return for nothing: they ask of their own accord (Radio 0.171.0).
    /// </summary>
    internal static JointAsk New(JointPartner partner, Map home, float points, float saved, bool first = false)
    {
        bool radio = !JointJourneys.NoRadio(partner.town);
        var kinds = DefDatabase<JointAskDef>.AllDefsListForReading
            .Where(kind => kind != partner.lastAsk && kind.leastHoursSaved <= saved && kind.Commonality(first) > 0f && (radio || !kind.needsRadio))
            .Select(kind => (Kind: kind, Weight: kind.Commonality(first) * (Suits(kind, partner) ? 1f : Elsewhere))).ToList();
        while (kinds.Count > 0)
        {
            var one = kinds.RandomElementByWeight(each => each.Weight);
            kinds.Remove(one);
            if (Try(one.Kind, partner, home, points) is not { } ask) continue;
            partner.lastAsk = one.Kind;
            ask.first = first;
            if (Seen.Wants("radio.joint-ask", null, one.Kind.defName))
                Seen.Note("radio.joint-ask", null, partner.townName + ": " + Asked(partner, ask), one.Kind.defName, new[] { new KeyValuePair<string, double>("need", ask.need) });
            return ask;
        }
        partner.lastAsk = JointResearchDefOf.PhobosRadio_AskBench;
        JointAsk bench = Bench(points);
        bench.first = first;
        return bench;
    }

    static bool Suits(JointAskDef kind, JointPartner partner) =>
        kind.fields.Count == 0 || partner.town is { } town && JointFields.Of(town).Any(field => kind.fields.Contains(field.defName));

    /// <summary>An ask of a kind, or null when this home could not meet it.</summary>
    internal static JointAsk? Try(JointAskDef kind, JointPartner partner, Map home, float points)
    {
        var ask = new JointAsk { def = kind, points = points };
        return OthersCode.Ask(kind, () => kind.Worker.Fill(ask, partner, home), false) ? ask : null;
    }

    internal static JointAsk Bench(float points, float part = 0f) =>
        new() { def = JointResearchDefOf.PhobosRadio_AskBench, points = points, need = points, done = points * part };

    /// <summary>Whether it can still be met: never where its kind has a fault, and then bench work is done instead.</summary>
    static bool StandsStill(JointAskDef def, JointAsk ask) => OthersCode.Ask(def, () => def.Worker.Stands(ask), false);

    static string AmountText(JointPartner partner, JointAsk ask, float amount) => ask.def is { } def ? OthersCode.Ask(def, () => def.Worker.Amount(ask, partner, amount), "?") : "?";

    // ---- Every game hour ----

    internal static void Hour(JointPartner partner)
    {
        if (partner.ask is not { } ask || partner.HomeMap is not { } home) return;
        if (ask.offered)
        {
            if (Find.TickManager.TicksGame >= ask.until || ask.def is not { } offered || !StandsStill(offered, ask)) JointInitiative.Decline(partner, lapsed: true);
            return;
        }
        if (ask.def is not { } def || !StandsStill(def, ask))
        {
            string asked = Asked(partner, ask);
            Instead(partner);
            Messages.Message("PhobosRadioJoint_AskGone".Translate(partner.researcher.Named("RESEARCHER"), asked.Named("ASKED"), LeftText(partner).Named("HOURS")), MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
        float before = ask.done;
        OthersCode.Run(def, () => def.Worker.Hour(ask, home));
        if (ask.done > before) partner.Heard();
        if (ask.Met) Met(partner, "");
    }

    /// <summary>It is done, and goes with the next papers.</summary>
    internal static void Met(JointPartner partner, string helper, LookTargets? look = null)
    {
        if (partner.ask is not { def: { } def } ask) return;
        ask.done = ask.need;
        if (helper.Length > 0) ask.helper = helper;
        partner.ask = null;
        partner.met = ask;
        partner.Heard();
        string text = Words(def.metText, partner, ask);
        if (OthersCode.Ask(def, () => def.Worker.Done(ask, partner), "") is { Length: > 0 } more) text += " " + more;
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        Messages.Message(text, look ?? (LookTargets)new GlobalTargetInfo(partner.town!), MessageTypeDefOf.PositiveEvent, historical: false);
        if (Seen.Wants("radio.joint-ask-done", null, def.defName))
            Seen.Note("radio.joint-ask-done", null, partner.townName, def.defName, new[] { new KeyValuePair<string, double>("points", ask.points), new KeyValuePair<string, double>("need", ask.need) });
    }

    // ---- The player's other two answers ----

    /// <summary>Whether bench work could be done in its place.</summary>
    public static bool CanInstead(JointPartner partner) => partner.ask is { offered: false } ask && ask.def?.Worker is not JointAskBench;

    /// <summary>Bench work in its place, worth as much, with what is done of it counted.</summary>
    public static void Instead(JointPartner partner)
    {
        if (partner.ask is not { } ask || !CanInstead(partner)) return;
        partner.ask = Bench(ask.points, ask.Part);
        partner.ask.rounds = ask.rounds;
        partner.ask.first = ask.first;
        if (Seen.Wants("radio.joint-ask-instead")) Seen.Note("radio.joint-ask-instead", null, partner.townName + ": " + (ask.def?.label ?? "?"));
    }

    /// <summary>Whether saying no costs anything: an offer not taken up does not, and figures may always be let stand (Radio 0.171.0).</summary>
    public static bool FreeToRefuse(JointPartner partner) => partner.ask is { offered: true } || JointInitiative.IsCheck(partner.ask);

    /// <summary>Turns it down: nothing more is owed, and the town's people think a little less of the colony.</summary>
    public static void Refuse(JointPartner partner)
    {
        if (partner.ask is not { } ask) return;
        if (FreeToRefuse(partner))
        {
            JointInitiative.Decline(partner);
            return;
        }
        partner.ask = null;
        int cost = RadioRulesDef.Current.jointAskRefusedGoodwill;
        string text = "PhobosRadioJoint_Refused".Translate(partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN"), cost.Named("GOODWILL")).Resolve();
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);
        if (cost > 0 && partner.faction is { } faction)
            faction.TryAffectGoodwillWith(Faction.OfPlayer, -cost, canSendMessage: false, canSendHostilityLetter: false, reason: JointResearchDefOf.PhobosRadio_JointResearch);
        if (Seen.Wants("radio.joint-ask-refused")) Seen.Note("radio.joint-ask-refused", null, partner.townName + ": " + (ask.def?.label ?? "?"), null, new[] { new KeyValuePair<string, double>("goodwill", cost) });
    }

    // ---- Samples ----

    /// <summary>Whoever in a town still waits for samples; null with nobody.</summary>
    static JointPartner? Waiting(Settlement town) => JointResearch.On && JointResearch.PartnerOf(town) is { ask: { sample: not null, Met: false } } partner ? partner : null;

    static void Brought(JointPartner partner, int count, string helper, LookTargets look, string how)
    {
        JointAsk ask = partner.ask!;
        if (Seen.Wants("radio.joint-samples", null, how))
            Seen.Note("radio.joint-samples", null, partner.townName + ": " + ask.sample!.label, how, new[] { new KeyValuePair<string, double>("count", count) });
        ask.done += count;
        // Bringing them is a yes.
        ask.offered = false;
        partner.Heard();
        if (ask.Met) Met(partner, helper, look);
        else Messages.Message("PhobosRadioJoint_SamplesPart".Translate(partner.researcher.Named("RESEARCHER"), ask.sample!.label.Named("ASKED"), count.Named("COUNT"), LeftText(partner).Named("LEFT")), look,
            MessageTypeDefOf.PositiveEvent, historical: false);
    }

    static int Aboard(Caravan caravan, ThingDef def) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == def).Sum(thing => thing.stackCount);

    /// <summary>The button of a caravan that stands at a town waiting for samples.</summary>
    internal static IEnumerable<Gizmo> Gizmos(Settlement town, Caravan caravan)
    {
        if (Waiting(town) is not { } partner) yield break;
        ThingDef sample = partner.ask!.sample!;
        var give = new Command_Action
        {
            defaultLabel = "PhobosRadioJoint_HandOver".Translate(sample.label.Named("ASKED")),
            defaultDesc = "PhobosRadioJoint_HandOverDesc".Translate(partner.researcher.Named("RESEARCHER"), town.Label.Named("TOWN"), sample.label.Named("ASKED"), LeftText(partner).Named("LEFT")),
            icon = sample.uiIcon,
            iconAngle = sample.uiIconAngle,
            action = () => HandOver(town, caravan),
        };
        if (Aboard(caravan, sample) == 0) give.Disable("PhobosRadioJoint_HandOverNone".Translate(sample.label.Named("ASKED")));
        yield return give;
    }

    static void HandOver(Settlement town, Caravan caravan)
    {
        if (Waiting(town) is not { ask: { sample: { } sample } ask } partner) return;
        int left = Mathf.CeilToInt(ask.need - ask.done), given = 0;
        foreach (Thing thing in CaravanInventoryUtility.TakeThings(caravan, thing =>
        {
            int take = thing.def == sample ? Mathf.Min(left - given, thing.stackCount) : 0;
            given += take;
            return take;
        })) thing.Destroy();
        if (given <= 0) return;
        Pawn? by = caravan.PawnsListForReading.FirstOrDefault(pawn => pawn.IsColonist);
        JointThanks.Note(partner, by, JointDeed.Hauled);
        Brought(partner, given, by?.LabelShort ?? "", caravan, "caravan");
    }

    /// <summary>Samples among what reaches a town as a gift, by drop pod, by airdrop or by a supply run: they are taken out first, and the rest is the gift.</summary>
    internal static void FromGift(List<ActiveTransporterInfo> pods, Settlement town)
    {
        if (town == null || pods == null || Waiting(town) is not { ask: { sample: { } sample } ask } partner) return;
        int left = Mathf.CeilToInt(ask.need - ask.done), given = 0;
        foreach (ActiveTransporterInfo pod in pods)
            for (int i = pod.innerContainer.Count - 1; i >= 0 && given < left; i--)
            {
                Thing thing = pod.innerContainer[i];
                if (thing.def != sample) continue;
                int take = Mathf.Min(left - given, thing.stackCount);
                given += take;
                pod.innerContainer.Take(thing, take).Destroy();
            }
        if (given > 0) Brought(partner, given, "", town, "gift");
    }

    // ---- Pictures ----

    /// <summary>Whose picture waits to be taken at a home, of this thing or of any; null with none.</summary>
    internal static JointPartner? Picture(Map home, Thing? of = null)
    {
        if (!JointResearch.On) return null;
        foreach (JointPartner partner in JointResearch.Partners)
            if (partner.ask is { Met: false, offered: false, subject: { Spawned: true } subject } && subject.Map == home && (of == null || of == subject)) return partner;
        return null;
    }

    /// <summary>Everything a picture is wanted of at a home.</summary>
    internal static IEnumerable<Thing> Subjects(Map home)
    {
        foreach (JointPartner partner in JointResearch.Partners)
            if (partner.ask is { Met: false, offered: false, subject: { Spawned: true } subject } && subject.Map == home) yield return subject;
    }

    // ---- Words ----

    static string Words(string text, JointPartner partner, JointAsk ask)
    {
        return text.Formatted(partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN"), Asked(partner, ask).Named("ASKED"), AmountText(partner, ask, ask.need).Named("AMOUNT"),
            AmountText(partner, ask, Mathf.Max(0f, ask.need - ask.done)).Named("LEFT"), (ask.helper.Length > 0 ? ask.helper : "PhobosRadioJoint_Somebody".Translate().Resolve()).Named("HELPER"))
            .Resolve().CapitalizeFirst();
    }

    internal static string Asked(JointPartner partner, JointAsk ask) => ask.def is { } def ? OthersCode.Ask(def, () => def.Worker.Asked(ask, partner), "?") : "?";

    static string LeftText(JointPartner partner) => partner.ask is { def: not null } ask ? AmountText(partner, ask, Mathf.Max(0f, ask.need - ask.done)) : "";

    /// <summary>What they ask for, said plainly under their letter.</summary>
    internal static string AsksText(JointPartner partner) => partner.ask is { def: { } def } ask ? Words(def.asksText, partner, ask) : "";

    /// <summary>What is still to be done for them; "" when they have asked for nothing.</summary>
    public static string WaitText(JointPartner partner)
    {
        if (partner.ask is not { def: { } def } ask) return "";
        if (ask.offered) return Words(def.asksText, partner, ask);
        bool stopped = def.stoppedText.Length > 0 && (partner.HomeMap is not { } home || OthersCode.Ask(def, () => def.Worker.Stopped(ask, home), false));
        return Words(stopped ? def.stoppedText : def.waitText, partner, ask);
    }

    // ---- Testing ----

    /// <summary>For testing: every town worked with asks for this now, where this home could meet it. How many do.</summary>
    internal static int AskNow(JointAskDef kind)
    {
        int asked = 0;
        foreach (JointPartner partner in JointResearch.Partners)
        {
            if (partner.HomeMap is not { } home || Try(kind, partner, home, 60f) is not { } ask) continue;
            partner.ask = JointInitiative.IsCheck(ask) ? JointInitiative.Offer(ask) : ask;
            asked++;
        }
        return asked;
    }

    /// <summary>For testing: what every town has asked for is done.</summary>
    internal static int MeetNow()
    {
        int met = 0;
        foreach (JointPartner partner in JointResearch.Partners.ToList())
        {
            if (partner.ask == null) continue;
            Met(partner, "");
            met++;
        }
        return met;
    }
}
