using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics;

/// <summary>One of the colony's people, as the hourly look at who needs a letter sees them.</summary>
/// <param name="Broken">Broken down.</param>
/// <param name="Grave">Something they have could kill them, and a monitor has its figures.</param>
/// <param name="Low">So low that a small thing would break them, and not on the way up.</param>
/// <param name="DaysSinceTroubles">Days since anybody last wrote of their troubles; infinity for never.</param>
/// <param name="DaysSinceReadings">Days since their readings last went; infinity for never.</param>
public readonly record struct CareNeed(bool Broken, bool Grave, bool Low, double DaysSinceTroubles, double DaysSinceReadings);

/// <summary>What is to be written about somebody.</summary>
public enum CareErrand { None, Breakdown, Readings, Low }

/// <summary>A place that could be written to.</summary>
/// <param name="Ours">Another home of the colony's.</param>
/// <param name="Known">Whoever answers there has answered this person before.</param>
/// <param name="Free">It costs no goodwill.</param>
/// <param name="GoodwillLeft">What their goodwill would be after it.</param>
/// <param name="Distance">How far it is, in tiles.</param>
public readonly record struct CarePlace(bool Ours, bool Known, bool Free, int GoodwillLeft, double Distance);

/// <summary>
/// Who is written of with nobody asking, and where to, game-free (Radio 0.224.0; docs/development/radio-care-mail.md, CL31 and CL32). Every figure is authored.
/// </summary>
public static class CareMailRule
{
    /// <summary>The fewest days between two letters of one sort for one person, and the most places asked about in one look: whether mail would get somewhere is the one dear question here.</summary>
    public const double DaysBetween = 5.0;
    public const int PlacesEachLook = 4;

    /// <summary>The least goodwill that may be chosen to be spent down to, as the settings offer it. At <see cref="NeverSpend"/> nobody spends any: no faction that is asked to pay has that much.</summary>
    public static readonly int[] Floors = { 0, 20, 40, 60, NeverSpend };
    public const int DefaultFloor = 20, NeverSpend = 100;

    /// <summary>What to write about one person now, if anything.</summary>
    public static CareErrand Errand(CareNeed need) =>
        need.Broken && need.DaysSinceTroubles >= DaysBetween ? CareErrand.Breakdown
        : need.Grave && need.DaysSinceReadings >= DaysBetween ? CareErrand.Readings
        : need.Low && !need.Broken && need.DaysSinceTroubles >= DaysBetween ? CareErrand.Low : CareErrand.None;

    /// <summary>The one person to write of now: a breakdown before a patient in danger, and a patient before somebody low; of two alike the first. -1 for nobody.</summary>
    public static int First(IReadOnlyList<CareNeed> people)
    {
        int best = -1;
        CareErrand most = CareErrand.None;
        for (int i = 0; i < people.Count; i++)
        {
            CareErrand errand = Errand(people[i]);
            if (errand == CareErrand.None || most != CareErrand.None && errand >= most) continue;
            (best, most) = (i, errand);
        }
        return best;
    }

    /// <summary>Whether a place may be written to at all.</summary>
    /// <param name="onlyOurs">Only the colony's own people may be written to for this person.</param>
    /// <param name="floor">The lowest goodwill that may be spent down to.</param>
    public static bool Allowed(CarePlace place, bool onlyOurs, int floor) => place.Ours || !onlyOurs && (place.Free || floor < NeverSpend && place.GoodwillLeft >= floor);

    /// <summary>The places that may be written to, the best first: whoever knows them, then our own, then whoever asks nothing, then the rest; of two alike the nearer.</summary>
    public static List<int> Order(IReadOnlyList<CarePlace> places, bool onlyOurs, int floor)
    {
        var order = new List<int>();
        for (int i = 0; i < places.Count; i++)
            if (Allowed(places[i], onlyOurs, floor)) order.Add(i);
        order.Sort((a, b) => Rank(places[a]) != Rank(places[b]) ? Rank(places[a]).CompareTo(Rank(places[b]))
            : places[a].Distance != places[b].Distance ? places[a].Distance.CompareTo(places[b].Distance) : a.CompareTo(b));
        return order;
    }

    static int Rank(CarePlace place) => place.Known ? 0 : place.Ours ? 1 : place.Free ? 2 : 3;

    /// <summary>The few places to ask about in this look, the best of them first. Those that mail does not reach give way to the next few in the next look, until one is found.</summary>
    /// <param name="next">Where the last look ended; moved on.</param>
    public static List<int> Few(IReadOnlyList<int> order, ref int next)
    {
        List<int> few = CorrespondenceRule.Turn(order.Count, ref next, PlacesEachLook);
        few.Sort();
        return few.ConvertAll(index => order[index]);
    }

    /// <summary>Whether an answer about a breakdown would come before it is over. One that keeps no time is always worth a letter.</summary>
    public static bool InTime(double? hoursLeft, double hoursThereAndBack) => hoursLeft is not { } left || hoursThereAndBack <= left;
}
