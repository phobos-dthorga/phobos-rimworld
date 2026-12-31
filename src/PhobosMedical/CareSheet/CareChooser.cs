using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Phobos.Medical.Care;

/// <summary>A set of people the game already knows, offered for a new group: what its button says, what the group is named, and who they are.</summary>
public sealed record CareChoice(string Label, string Name, List<Pawn> People);

/// <summary>The people a group may be made of (SV162), from what the game knows about them: nobody has to be picked one by one, and nothing is typed. Reads only.</summary>
public static class CareChooser
{
    const int Most = 12;

    /// <summary>Everybody on the map who may be in a group, by name.</summary>
    public static List<Pawn> Everyone(Map map) =>
        map.mapPawns.AllPawnsSpawned.Where(p => CareSheet.MayHaveGroup(CareSheet.StandingOf(p))).OrderBy(p => p.LabelShortCap, StringComparer.CurrentCultureIgnoreCase).ToList();

    public static List<CareChoice> Offered(Map map)
    {
        List<Pawn> all = Everyone(map);
        var offered = new List<CareChoice>();
        void Offer(string key, string nameKey, Func<Pawn, bool> isIn)
        {
            List<Pawn> people = all.Where(isIn).ToList();
            if (people.Count > 0) offered.Add(new CareChoice(key.Translate(people.Count.Named("COUNT")).Resolve(), nameKey.Translate().Resolve(), people));
        }

        Offer("PhobosCare_PickSelected", "PhobosCare_NameSelected", Find.Selector.IsSelected);
        Offer("PhobosCare_PickDrafted", "PhobosCare_NameDrafted", p => p.Drafted);
        Offer("PhobosCare_PickDoctors", "PhobosCare_NameDoctors", p => p.workSettings is { EverWork: true } work && !p.WorkTypeIsDisabled(WorkTypeDefOf.Doctor) && work.WorkIsActive(WorkTypeDefOf.Doctor));
        ByName(all, p => p.outfits?.CurrentApparelPolicy?.label, "PhobosCare_PickWears", offered);
        ByName(all, p => p.playerSettings?.AreaRestrictionInPawnCurrentMap?.Label, "PhobosCare_PickKeptTo", offered);
        if (offered.Count >= Most) offered.RemoveRange(Most - 1, offered.Count - Most + 1);
        Offer("PhobosCare_PickEveryone", "PhobosCare_NameEveryone", _ => true);
        return offered;
    }

    static void ByName(List<Pawn> all, Func<Pawn, string?> nameOf, string key, List<CareChoice> into)
    {
        foreach (IGrouping<string, Pawn> set in all.Where(p => !nameOf(p).NullOrEmpty()).GroupBy(p => nameOf(p)!).OrderByDescending(g => g.Count()).ThenBy(g => g.Key))
            into.Add(new CareChoice(key.Translate(set.Key.Named("NAME"), set.Count().Named("COUNT")).Resolve(), set.Key, set.ToList()));
    }
}
