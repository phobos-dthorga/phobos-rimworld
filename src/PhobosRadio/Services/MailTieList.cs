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
public sealed record TieLine(TieKind Kind, WorldObject? Near, WorldObject? Far, string Who, int Stage, int Stages, string StageLabel, string? Why, bool Busy)
{
    /// <summary>The two people a tie between people is between, for the ring (Radio 0.275.0, MA60): ours, and the other, each by name and, where the game holds them, as a pawn.
    /// Empty names for a tie between places.</summary>
    public string OursName { get; init; } = "";
    public string OtherName { get; init; } = "";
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
            if (pair.def == null || pair.ours == null) continue;
            TieKind kind = KindOf(pair);
            WorldObject? near = WhereIs(pair.ours), far = pair.place is { Destroyed: false } place ? place : WhereIs(pair.other);
            string? why = far == null ? "PhobosRadioTies_WhyNoPlace".Translate(pair.otherName.Named("WHO")).Resolve()
                : near == null ? "PhobosRadioTies_WhyAway".Translate(pair.ours.LabelShortCap.Named("WHO")).Resolve()
                : pair.exchanges == 0 ? "PhobosRadioTies_WhyNotHeard".Translate(pair.otherName.Named("WHO")).Resolve() : null;
            lines.Add(new TieLine(kind, near, far, "PhobosRadioTies_Between".Translate(pair.ours.LabelShortCap.Named("OURS"), pair.otherName.Named("OTHER")).Resolve(),
                pair.Stage, System.Math.Max(1, pair.def.stages.Count - 1), pair.StageLabel, why, Busy(near, far))
            {
                OursName = pair.ours.LabelShortCap, OtherName = pair.other?.LabelShortCap ?? pair.otherName, OursPawn = pair.ours, OtherPawn = pair.other,
            });
        }

        PhobosMailTieStagesDef stages = PhobosMailTieStagesDef.Only;
        foreach (MailTie tie in MailTies.All)
        {
            if (tie.a is not { Destroyed: false } a) continue;
            int stage = MailTies.Stage(tie);
            string? why = stage == 0 ? "PhobosRadioTies_WhyFaded".Translate().Resolve() : null;
            if (tie.b == null)
            {
                // A town and the colony: drawn from the colony's home nearest it.
                WorldObject? near = a is Settlement town ? TownPost.Nearest(town)?.Parent : null;
                lines.Add(new TieLine(TieKind.Town, near, a, a.LabelCap, stage, stages.stages.Count, stage == 0 ? "" : stages.LabelOf(stage),
                    near == null ? "PhobosRadioTies_WhyNoStation".Translate().Resolve() : why, Busy(near, a)));
            }
            else if (tie.b is { Destroyed: false } b)
                lines.Add(new TieLine(TieKind.Homes, a, b, "PhobosRadioTies_Between".Translate(a.LabelCap.Named("OURS"), b.LabelCap.Named("OTHER")).Resolve(), stage, stages.stages.Count,
                    stage == 0 ? "" : stages.LabelOf(stage), why, Busy(a, b)));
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

    static TieKind KindOf(PhobosCorrespondence pair) =>
        pair.def == CareDefOf.PhobosRadio_Counselling ? TieKind.Counsellor
        : pair.def?.defName == "PhobosRadio_Frenemies" ? TieKind.Frenemy
        : PenPalWorker.Sweethearts(pair) ? TieKind.Sweetheart : TieKind.Friend;

    /// <summary>Where somebody is: the map they are on, or their caravan; null for anybody elsewhere in the world.</summary>
    static WorldObject? WhereIs(Pawn? pawn) => pawn == null ? null : pawn.MapHeld?.Parent ?? (WorldObject?)pawn.GetCaravan();
}
