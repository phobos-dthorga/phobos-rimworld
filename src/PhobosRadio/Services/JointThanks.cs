using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What somebody of the colony's did for a project shared with a town, away from the bench it was researched at. Saved by name.</summary>
public enum JointDeed
{
    /// <summary>Took the case of papers there, or the notes home.</summary>
    Carried,
    /// <summary>Took the samples there.</summary>
    Hauled,
    /// <summary>Sat with the town's researcher and read out what could not be sent.</summary>
    ReadOut,
    /// <summary>Took the picture they had asked for.</summary>
    Picture,
    /// <summary>Worked at a bench on the town's own problem.</summary>
    Bench,
}

/// <summary>One of those who helped, and with what. Saved with the town's researcher while the work goes on, and with the paper that names them.</summary>
public sealed class JointHelp : IExposable
{
    public string id = "", name = "";
    public JointDeed deed;
    public int times;

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosHelpWho", "");
        Scribe_Values.Look(ref name, "PhobosHelpName", "");
        Scribe_Values.Look(ref deed, "PhobosHelpDeed");
        Scribe_Values.Look(ref times, "PhobosHelpTimes");
    }
}

/// <summary>
/// The people a results paper thanks (Radio 0.586.0; docs/development/research-letters-and-payback.md, RW27): those who really carried its papers, took its samples, read it out or did what the town had
/// asked for, noted as each did it. Nobody is thanked who did nothing. They are glad of it once, when the paper is printed.
/// <para>Cost: a line in a short list when one of those things is done.</para>
/// </summary>
public static class JointThanks
{
    /// <summary>The most a paper names; whoever did most comes first.</summary>
    const int Most = 4;

    /// <summary>Somebody has done something for the work with a town.</summary>
    internal static void Note(JointPartner partner, Pawn? who, JointDeed deed)
    {
        if (who == null) return;
        string id = PeopleById.Of(who);
        JointHelp? help = partner.helped.Find(each => each.id == id && each.deed == deed);
        if (help == null) partner.helped.Add(help = new JointHelp { id = id, deed = deed });
        help.name = who.LabelShort;
        help.times++;
        if (deed is JointDeed.Carried or JointDeed.Hauled or JointDeed.ReadOut && !partner.visitors.Contains(id)) partner.visitors.Add(id);
    }

    /// <summary>Whether somebody has been in the town for the work, and so has met the researcher there.</summary>
    internal static bool WasThere(JointPartner partner, string id) => partner.visitors.Contains(id);

    /// <summary>Those a paper thanks now, each once and for what they did most; and the list begins again. Its author is no name among the thanks.</summary>
    internal static List<JointHelp> Take(JointPartner partner, string author)
    {
        List<JointHelp> all = partner.helped;
        partner.helped = new List<JointHelp>();
        return all.Where(each => each.id != author).GroupBy(static each => each.id).Select(static of => of.MaxBy(static each => each.times)!).OrderByDescending(static each => each.times).Take(Most).ToList();
    }

    /// <summary>"Ana, who carried the papers; Bo, who took the samples to Karst"; "" for nobody.</summary>
    public static string Words(List<JointHelp> helped, string town) => string.Join("; ", helped.Select(each => (each.deed switch
    {
        JointDeed.Carried => "PhobosRadioPapers_DidCarry",
        JointDeed.Hauled => "PhobosRadioPapers_DidHaul",
        JointDeed.ReadOut => "PhobosRadioPapers_DidRead",
        JointDeed.Picture => "PhobosRadioPapers_DidPicture",
        _ => "PhobosRadioPapers_DidBench",
    }).Translate(each.name.Named("PAWN"), town.Named("TOWN")).Resolve()));

    /// <summary>The paper is printed: each of them still here reads their own name in it.</summary>
    internal static void Printed(JointPaper paper)
    {
        foreach (JointHelp help in paper.Thanked)
            if (PeopleById.Find(help.id) is { needs.mood.thoughts.memories: { } memories } who)
            {
                memories.TryGainMemory(JointResearchDefOf.PhobosRadio_ThankedInPaper);
                if (Seen.Wants("radio.paper-thanks", who, help.deed.ToString())) Seen.Note("radio.paper-thanks", who, paper.Title, help.deed.ToString());
            }
    }
}
