using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Mail;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What holds two ends together, for the Ties tab (Radio 0.274.0; docs/development/radio-mail-answers.md, MA59). Its colour and label are the view's.</summary>
public enum TieKind
{
    Friend,
    Sweetheart,
    Frenemy,
    Counsellor,
    Research,
    Town,
    Homes,
}

/// <summary>
/// One tie as the Ties tab shows it: its kind, its two ends where they are known, who it is between, how close (a stage of so many), and, where it cannot be drawn on the map or is
/// faint, why (MA68). <paramref name="Busy"/>: a piece of mail is on its way between its ends.
/// </summary>
/// <summary>One letter in a tie's story (Radio 0.277.0, MA61): when, which way (from the far end, or sent to it), what it was, and what came of it.</summary>
public sealed record TieEvent(long At, bool FromThem, string What, IReadOnlyList<MailResult> Results);

public sealed record TieLine(TieKind Kind, WorldObject? Near, WorldObject? Far, string Who, int Stage, int Stages, string StageLabel, string? Why, bool Busy)
{
    /// <summary>The correspondence it is, by number; nought for a tie between places (Radio 0.277.0).</summary>
    public int PairId { get; init; }
    /// <summary>The next stage, and what it would give, in words; empty at the last (Radio 0.277.0, MA61).</summary>
    public string Next { get; init; } = "";
    /// <summary>The two people a tie between people is between, for the ring (Radio 0.275.0, MA60): ours, and the other, each by name and, where the game holds them, as a pawn.
    /// Empty names for a tie between places.</summary>
    public string OursName { get; init; } = "";
    public string OtherName { get; init; } = "";
    /// <summary>Who the two are by number, whoever is awake in their bodies now; below nought where the tie is not between people the game holds.</summary>
    public int OursPerson { get; init; } = -1;
    public int OtherPerson { get; init; } = -1;
    public Pawn? OursPawn { get; init; }
    public Pawn? OtherPawn { get; init; }
    /// <summary>How close, from 0 to 1.</summary>
    public float Closeness => Stages > 0 ? UnityEngine.Mathf.Clamp01(Stage / (float)Stages) : 0f;

    /// <summary>Whether it can be drawn on the map: both its ends are places.</summary>
    public bool OnMap => Near is { Destroyed: false } && Far is { Destroyed: false };

    /// <summary>Whether it is drawn faint: not on the map, not heard from, or faded to nothing.</summary>
    public bool Faint => Why != null || Stage == 0;
}

/// <summary>
/// Every tie the colony's mail holds, read for the Ties tab (Radio 0.274.0; MA58, MA59, MA68): the letters people write (friends, sweethearts, frenemies, counsellors), research
/// partners, and the trust between a town and the colony or between two of its homes. Nothing is left out: a tie with an end nobody knows the place of is listed faint, with why.
/// <para>Cost: read only while the tab is open, at most once a second of game time or when the mail changes; one pass over the correspondences, the ties, the partners and what is
/// under way. Saves nothing.</para>
/// </summary>
public static class MailTieList
{
    public static List<TieLine> Read()
    {
        var lines = new List<TieLine>();
        IReadOnlyList<SatelliteMailItem> under = SatelliteMail.Items;
        bool Busy(WorldObject? near, WorldObject? far) => far != null && under.Any(item => item.Far == far && (near == null || (item.HomeMap?.Parent ?? item.home) == near)
            || near != null && item.Far == near && (item.HomeMap?.Parent ?? item.home) == far);

        foreach (PhobosCorrespondence pair in Correspondences.All)
        {
            // Somebody whose mind is kept with no body has their ties still.
            if (pair.def == null || pair.ours == null && pair.OursPerson < 0) continue;
            TieKind kind = KindOf(pair);
            WorldObject? near = WhereIs(pair.ours), far = pair.place is { Destroyed: false } place ? place : WhereIs(pair.other);
            string? why = far == null ? "PhobosRadioTies_WhyNoPlace".Translate(pair.otherName.Named("WHO")).Resolve()
                : near == null ? "PhobosRadioTies_WhyAway".Translate(pair.OursName.Named("WHO")).Resolve()
                : pair.exchanges == 0 ? "PhobosRadioTies_WhyNotHeard".Translate(pair.otherName.Named("WHO")).Resolve() : null;
            lines.Add(new TieLine(kind, near, far, "PhobosRadioTies_Between".Translate(pair.OursName.Named("OURS"), pair.otherName.Named("OTHER")).Resolve(),
                pair.Stage, System.Math.Max(1, pair.def.stages.Count - 1), pair.StageLabel, why, Busy(near, far))
            {
                OursName = pair.OursName, OtherName = pair.other?.LabelShortCap ?? pair.otherName, OursPawn = pair.ours, OtherPawn = pair.other,
                OursPerson = pair.OursPerson, OtherPerson = pair.OtherPerson,
                PairId = pair.id, Next = pair.Stage + 1 < pair.def.stages.Count ? pair.def.stages[pair.Stage + 1].label : "",
            });
        }

        PhobosMailTieStagesDef stages = PhobosMailTieStagesDef.Only;
        foreach (MailTie tie in MailTies.All)
        {
            if (tie.a is not { Destroyed: false } a) continue;
            int stage = MailTies.Stage(tie);
            string next = stage < stages.stages.Count ? "PhobosRadioTies_NextGives".Translate(stages.stages[stage].label.Named("STAGE"), stages.stages[stage].gives.Named("GIVES")).Resolve() : "";
            string? why = stage == 0 ? "PhobosRadioTies_WhyFaded".Translate().Resolve() : null;
            if (tie.b == null)
            {
                // A town and the colony: drawn from the colony's home nearest it.
                WorldObject? near = a is Settlement town ? TownPost.Nearest(town)?.Parent : null;
                lines.Add(new TieLine(TieKind.Town, near, a, a.LabelCap, stage, stages.stages.Count, stage == 0 ? "" : stages.LabelOf(stage),
                    near == null ? "PhobosRadioTies_WhyNoStation".Translate().Resolve() : why, Busy(near, a)) { Next = next });
            }
            else if (tie.b is { Destroyed: false } b)
                lines.Add(new TieLine(TieKind.Homes, a, b, "PhobosRadioTies_Between".Translate(a.LabelCap.Named("OURS"), b.LabelCap.Named("OTHER")).Resolve(), stage, stages.stages.Count,
                    stage == 0 ? "" : stages.LabelOf(stage), why, Busy(a, b)) { Next = next });
        }

        foreach (JointPartner partner in JointResearch.Partners)
        {
            WorldObject? near = partner.home is { Destroyed: false } at ? at : null, far = partner.town is { Destroyed: false } town ? town : null;
            string? why = far == null ? "PhobosRadioTies_WhyNoPlace".Translate(partner.townName.Named("WHO")).Resolve() : null;
            lines.Add(new TieLine(TieKind.Research, near, far, "PhobosRadioTies_Researcher".Translate(partner.researcher.Named("WHO"), partner.townName.Named("TOWN")).Resolve(), 1, 1,
                "PhobosRadioTies_Partners".Translate().Resolve(), why, Busy(near, far)) { OursName = near?.LabelCap ?? "", OtherName = partner.researcher });
        }
        return lines.OrderBy(static line => line.Kind).ThenByDescending(static line => line.Stage).ThenBy(static line => line.Who).ToList();
    }

    /// <summary>
    /// A tie's story (Radio 0.277.0, MA61): every letter kept that passed between its ends, oldest first, each way, with what came of it. For two who write, the letters that came
    /// by their correspondence; for places, what came from the far one to the near one and what the near one sent it. Read on a click, never by itself.
    /// </summary>
    public static List<TieEvent> Story(TieLine line)
    {
        var story = new List<TieEvent>();
        foreach (PhobosMessage message in PhobosMail.Messages)
            if (CameBy(line, message, line.PairId > 0 ? RadioCarrier.PairOf(message) : null)) story.Add(new TieEvent(message.arrivedAt, true, message.subject, message.results));
        foreach (MailSent record in PhobosMail.Sent)
            if (WentBy(line, record)) story.Add(new TieEvent(record.sentAt, false, record.what, record.results));
        story.Sort(static (a, b) => a.At.CompareTo(b.At));
        return story;
    }

    /// <summary>
    /// When each tie's letters passed, oldest first, in the order of <paramref name="lines"/>, for playing the seasons back (Radio 0.278.0, MA62): the same letters as its story,
    /// gathered for every tie in one pass over the kept letters and Sent's records.
    /// </summary>
    public static List<List<long>> Times(IReadOnlyList<TieLine> lines)
    {
        var times = new List<List<long>>(lines.Count);
        for (int i = 0; i < lines.Count; i++) times.Add(new List<long>());
        bool anyPair = lines.Any(static line => line.PairId > 0);
        foreach (PhobosMessage message in PhobosMail.Messages)
        {
            PhobosCorrespondence? pair = anyPair ? RadioCarrier.PairOf(message) : null;
            for (int i = 0; i < lines.Count; i++)
                if (CameBy(lines[i], message, pair)) times[i].Add(message.arrivedAt);
        }
        foreach (MailSent record in PhobosMail.Sent)
            for (int i = 0; i < lines.Count; i++)
                if (WentBy(lines[i], record)) times[i].Add(record.sentAt);
        foreach (List<long> each in times) each.Sort();
        return times;
    }

    /// <summary>Whether a letter came by this tie: by its correspondence for two who write, or from its far place to its near one.</summary>
    static bool CameBy(TieLine line, PhobosMessage message, PhobosCorrespondence? pair) =>
        line.PairId > 0 ? pair?.id == line.PairId : line.Far != null && message.place == line.Far && (line.Near == null || message.home == line.Near);

    /// <summary>Whether a piece the colony sent went by this tie: from its near place to its far one. Letters between people are told by their correspondence only.</summary>
    static bool WentBy(TieLine line, MailSent record) =>
        line.PairId == 0 && line.Far != null && record.place == line.Far && (line.Near == null || record.home == line.Near);

    static TieKind KindOf(PhobosCorrespondence pair) =>
        pair.def == CareDefOf.PhobosRadio_Counselling ? TieKind.Counsellor
        : pair.def?.defName == "PhobosRadio_Frenemies" ? TieKind.Frenemy
        : PenPalWorker.Sweethearts(pair) ? TieKind.Sweetheart : TieKind.Friend;

    /// <summary>Where somebody is: the map they are on, or their caravan; null for anybody elsewhere in the world.</summary>
    static WorldObject? WhereIs(Pawn? pawn) => pawn == null ? null : pawn.MapHeld?.Parent ?? (WorldObject?)pawn.GetCaravan();
}
