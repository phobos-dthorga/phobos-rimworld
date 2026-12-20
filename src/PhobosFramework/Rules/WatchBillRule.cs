using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>One person who could stand a watch: an index of the caller's own, and their fitness for each kind of post.</summary>
public readonly record struct WatchHand(int Id, IReadOnlyDictionary<PostKind, double> Fitness)
{
    public double For(PostKind kind) => Fitness.TryGetValue(kind, out double f) ? f : 0;
}

/// <summary>One post in one section, and who stands it: <see cref="Hand"/> is the caller's index, or -1 for an empty post.</summary>
public readonly record struct WatchSlot(int Section, PostKind Kind, int Hand, double Fitness);

/// <summary>
/// A watch bill: how many sections it runs, the posts each section stands, and what an empty post costs her (PE9, PE11).
/// </summary>
public sealed class WatchBill
{
    public WatchBill(int sections, IReadOnlyList<WatchSlot> slots)
    {
        Sections = sections;
        Slots = slots;
    }

    /// <summary>Sections the crew is split into: 3 is a full bill, 2 a short one (12 hours on in 24), 1 a crew with none to spare, 0 nobody.</summary>
    public int Sections { get; }

    /// <summary>Every post of every section, filled or empty.</summary>
    public IReadOnlyList<WatchSlot> Slots { get; }

    /// <summary>Hours a person stands in a day on this bill.</summary>
    public double HoursOn => WatchBillRule.HoursOn(Sections);

    /// <summary>Whether every post is filled in every one of three sections.</summary>
    public bool Full => Sections >= WatchBillRule.Sections && Empty().Count == 0;

    /// <summary>The kinds with at least one empty post, once each.</summary>
    public List<PostKind> Empty()
    {
        List<PostKind> empty = new();
        foreach (WatchSlot slot in Slots)
        {
            if (slot.Hand < 0 && !empty.Contains(slot.Kind)) empty.Add(slot.Kind);
        }
        return empty;
    }

    /// <summary>How many of the three watches of a day see this kind of post filled ("Sonar: 2 of 3 watches"). Fewer sections stand
    /// longer watches, so a post filled in each of two sections is filled for all three watches.</summary>
    public int WatchesFilled(PostKind kind)
    {
        if (Sections <= 0) return 0;
        int sectionsFilled = 0;
        for (int s = 0; s < Sections; s++)
        {
            bool any = false, all = true;
            foreach (WatchSlot slot in Slots)
            {
                if (slot.Section != s || slot.Kind != kind) continue;
                any = true;
                if (slot.Hand < 0) all = false;
            }
            if (any && all) sectionsFilled++;
        }
        return sectionsFilled * WatchBillRule.Sections / Sections;
    }

    /// <summary>The section a person stands, or -1 for none.</summary>
    public int SectionOf(int hand)
    {
        foreach (WatchSlot slot in Slots)
        {
            if (slot.Hand == hand) return slot.Section;
        }
        return -1;
    }
}

/// <summary>What empty posts cost her (PE11): never a refusal to sail, each said in her window.</summary>
[Flags]
public enum ShortCost
{
    None = 0,
    /// <summary>No one at the helm or the ballast panel: held at creep speed at her depth, and she cannot dive deeper.</summary>
    Creep = 1,
    /// <summary>No one at sonar: she hears nothing (PE10).</summary>
    Deaf = 2,
    /// <summary>No one at the plant's panel: it stays as it was set, with no one to answer a fault.</summary>
    PlantUnwatched = 4,
    /// <summary>No one at the plot, signals or fire control: their work waits.</summary>
    Idle = 8,
}

/// <summary>Who may be given a key at a launch, best first (PE8).</summary>
public enum KeyState
{
    /// <summary>On watch now.</summary>
    OnWatch,
    /// <summary>Awake, off watch.</summary>
    Awake,
    /// <summary>Asleep: woken for it.</summary>
    Asleep,
    /// <summary>Cannot take a key: downed, in a mental break.</summary>
    Unable,
}

/// <summary>
/// The watch bill's sums (Framework 0.814.0; PE3, PE8 to PE11 of docs/development/strategic-submarine-people.md), game-free. Three sections of
/// eight hours each, as US submarines have stood since 2015 [S]; with too few hands, longer watches first and then empty posts (the owner's
/// card pe-watch-short: "Longer watches, then empty posts"). Who stands which post is a matching of people to posts, fittest first, so
/// the same crew always gives the same bill: nothing is rolled.
/// </summary>
/// <remarks>
/// For the next game: people with a fitness per kind of post, the posts a state needs, and the hour of the day. The game's own day of 24
/// hours is assumed; a game with another day passes its hours to <see cref="SectionOnWatch"/>.
/// </remarks>
public static class WatchBillRule
{
    /// <summary>Sections of a full bill: three watches of eight hours (PE3).</summary>
    public const int Sections = 3;

    /// <summary>Hours in the day the watches divide.</summary>
    public const double DayHours = 24;

    /// <summary>Crew a full bill needs: posts times three (PE3): 12 to run her deep, 15 at periscope depth.</summary>
    public static int CrewNeeded(int posts) => Math.Max(0, posts) * Sections;

    /// <summary>Hours on watch in a day for a bill of this many sections: 8 for three, 12 for two, 24 for one.</summary>
    public static double HoursOn(int sections) => sections <= 0 ? 0 : DayHours / sections;

    /// <summary>
    /// The section on watch at this hour of the day, 0 to sections − 1: each stands one block of hours, the same hours every day (PE3).
    /// Section 0 has the watch from midnight.
    /// </summary>
    public static int SectionOnWatch(double hourOfDay, int sections)
    {
        if (sections <= 0) return -1;
        double hour = ((hourOfDay % DayHours) + DayHours) % DayHours;
        return Math.Min(sections - 1, (int)(hour / HoursOn(sections)));
    }

    /// <summary>The hours of the day a section's watch begins and ends, for the Schedule tab (PE4).</summary>
    public static (int From, int To) WatchHours(int section, int sections)
    {
        double length = HoursOn(sections);
        return ((int)Math.Round(section * length), (int)Math.Round((section + 1) * length));
    }

    /// <summary>
    /// The bill for these people and these posts (PE9, PE11): three sections if every post of all three can be filled; else two (longer
    /// watches, everyone tired); else one (none to spare); and with one, the posts nobody can fill are left empty. Fittest people first.
    /// </summary>
    public static WatchBill Bill(IReadOnlyList<WatchHand> hands, IReadOnlyList<PostNeed> needs)
    {
        int posts = CrewPostRule.Count(needs);
        if (posts == 0 || hands.Count == 0) return new WatchBill(hands.Count == 0 ? 0 : Sections, Assign(hands, needs, Sections).slots);
        for (int sections = Sections; sections >= 1; sections--)
        {
            (List<WatchSlot> slots, int filled) = Assign(hands, needs, sections);
            if (filled == posts * sections || sections == 1) return new WatchBill(sections, slots);
        }
        throw new InvalidOperationException("unreachable");
    }

    /// <summary>A matching of people to the posts of this many sections, each person one post, by augmenting paths tried fittest first.</summary>
    static (List<WatchSlot> slots, int filled) Assign(IReadOnlyList<WatchHand> hands, IReadOnlyList<PostNeed> needs, int sections)
    {
        List<(int section, PostKind kind)> places = new();
        for (int s = 0; s < sections; s++)
        {
            foreach (PostNeed need in needs)
            {
                for (int i = 0; i < need.Count; i++) places.Add((s, need.Kind));
            }
        }
        // Sonar is matched first, every section's before any other post (PE10 [A]): it is the one post whose fitness feeds a sum, so the
        // best ears go there. The slots are given back in their own order below.
        int[] order = new int[places.Count];
        for (int i = 0; i < order.Length; i++) order[i] = i;
        Array.Sort(order, (a, b) =>
        {
            int c = First(places[a].kind).CompareTo(First(places[b].kind));
            return c != 0 ? c : a.CompareTo(b);
        });
        // Candidates for each place, fittest first, ties by the caller's order, so the bill never depends on anything but its inputs.
        List<int>[] candidates = new List<int>[places.Count];
        for (int p = 0; p < places.Count; p++)
        {
            PostKind kind = places[p].kind;
            List<int> able = new();
            for (int h = 0; h < hands.Count; h++)
            {
                if (CrewPostRule.CanStand(hands[h].For(kind))) able.Add(h);
            }
            able.Sort((a, b) => { int c = hands[b].For(kind).CompareTo(hands[a].For(kind)); return c != 0 ? c : a.CompareTo(b); });
            candidates[p] = able;
        }
        int[] handAt = new int[hands.Count];
        for (int h = 0; h < handAt.Length; h++) handAt[h] = -1;
        int[] placeHand = new int[places.Count];
        for (int p = 0; p < placeHand.Length; p++) placeHand[p] = -1;
        int filled = 0;
        foreach (int p in order)
        {
            bool[] seen = new bool[hands.Count];
            if (Augment(p, candidates, handAt, placeHand, seen)) filled++;
        }
        List<WatchSlot> slots = new(places.Count);
        for (int p = 0; p < places.Count; p++)
        {
            int hand = placeHand[p];
            slots.Add(new WatchSlot(places[p].section, places[p].kind, hand < 0 ? -1 : hands[hand].Id, hand < 0 ? 0 : hands[hand].For(places[p].kind)));
        }
        return (slots, filled);
    }

    static int First(PostKind kind) => kind == PostKind.Sonar ? 0 : 1;

    static bool Augment(int place, List<int>[] candidates, int[] handAt, int[] placeHand, bool[] seen)
    {
        // A free hand first, fittest first: someone already placed is moved only when no free hand can stand this post, so a post matched
        // early (sonar) keeps its fittest unless the bill could not be filled otherwise.
        foreach (int hand in candidates[place])
        {
            if (seen[hand] || handAt[hand] >= 0) continue;
            seen[hand] = true;
            handAt[hand] = place;
            placeHand[place] = hand;
            return true;
        }
        foreach (int hand in candidates[place])
        {
            if (seen[hand]) continue;
            seen[hand] = true;
            if (handAt[hand] < 0 || Augment(handAt[hand], candidates, handAt, placeHand, seen))
            {
                handAt[hand] = place;
                placeHand[place] = hand;
                return true;
            }
        }
        return false;
    }

    /// <summary>What her empty posts cost (PE11).</summary>
    public static ShortCost Cost(IEnumerable<PostKind> empty)
    {
        ShortCost cost = ShortCost.None;
        foreach (PostKind kind in empty)
        {
            cost |= kind switch
            {
                PostKind.Helm or PostKind.Ballast => ShortCost.Creep,
                PostKind.Sonar => ShortCost.Deaf,
                PostKind.Plant => ShortCost.PlantUnwatched,
                _ => ShortCost.Idle,
            };
        }
        return cost;
    }

    /// <summary>
    /// Her ears in the finding sums (PE10 [A]): the fitness of whoever stands sonar now, or closed the mean over the three watches of a day.
    /// An empty sonar post hears nothing. Held to 0 to 1.5, as a fitness is.
    /// </summary>
    public static double Ears(WatchBill bill, int? sectionNow = null)
    {
        if (bill.Sections <= 0) return 0;
        double sum = 0;
        int count = 0;
        for (int s = 0; s < bill.Sections; s++)
        {
            if (sectionNow is int now && now != s) continue;
            double best = 0;
            bool needed = false;
            foreach (WatchSlot slot in bill.Slots)
            {
                if (slot.Section != s || slot.Kind != PostKind.Sonar) continue;
                needed = true;
                best = Math.Max(best, slot.Fitness);
            }
            if (!needed) return 1;
            sum += best;
            count++;
        }
        return count == 0 ? 0 : Math.Clamp(sum / count, 0, 1.5);
    }

    /// <summary>
    /// The two who turn the keys at a launch (PE8): those on watch first, then those awake off watch, then sleepers woken, each group in the
    /// caller's order. Fewer than two able: as many as there are.
    /// </summary>
    public static List<int> KeyHolders(IReadOnlyList<KeyState> people, int keys = 2)
    {
        List<int> chosen = new();
        foreach (KeyState wanted in new[] { KeyState.OnWatch, KeyState.Awake, KeyState.Asleep })
        {
            for (int i = 0; i < people.Count && chosen.Count < keys; i++)
            {
                if (people[i] == wanted) chosen.Add(i);
            }
        }
        return chosen;
    }
}
