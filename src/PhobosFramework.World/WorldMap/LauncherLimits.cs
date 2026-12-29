using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Framework.Defs;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>How a treaty that limits launchers was broken (WM18, WM19).</summary>
public enum LimitBreach
{
    /// <summary>The partner counts more than the number, and more truly stand.</summary>
    OverLimit,
    /// <summary>A sealed bay was opened again and nothing said, and the partner saw it.</summary>
    Reopened,
    /// <summary>A roof built since the signing hides a launcher from the partner's satellite.</summary>
    Covered,
    /// <summary>The partner's satellite was blinded.</summary>
    Blinded,
}

/// <summary>A treaty that limits launchers, broken by the side it binds: how, by which thing (null where it is the count), and how many the partner counted.</summary>
public sealed record LimitBroken(PhobosTreaty Pact, LimitBreach How, Thing? What, int Counted);

/// <summary>The constructed roofs that stood on one map as a treaty was signed, a bit a cell (WM18: roofs standing then may stay).</summary>
public sealed class RoofsThen : IExposable
{
    public int map = -1;
    public byte[]? marks;

    public void ExposeData()
    {
        Scribe_Values.Look(ref map, "map", -1);
        DataExposeUtility.LookByteArray(ref marks, "marks");
    }
}

/// <summary>
/// Treaties that limit launchers (Framework 0.981.0; WM15 to WM20 in docs/development/strategic-submarine-world.md): what counts, what a partner is told, and what it makes of
/// what it learns. A side promises to hold no more than a number of bays that can take a strike missile, loaded or not, sealed ones left out. At the signing it tells its partner
/// of each, truthfully; after that the partner checks by its own means, through what it learns of each (<see cref="KnownArms"/>), and a breach is always something it saw.
/// <para>This part knows and judges; what a breach costs is the mod's whose treaties they are (<see cref="Broken"/>). It binds the colony, or the side a treaty names, by the same
/// count.</para>
/// <para>It only counts: nothing here aims, sizes, times, adds or cancels a raid. Cost: nothing without such a treaty; with one, a count of that side's launchers when its partner
/// learns of one, at its satellite's picture, and once a game hour.</para>
/// </summary>
public static class LauncherLimits
{
    /// <summary>A treaty was broken by the side it binds. It is still in force as this is raised.</summary>
    public static event Action<LimitBroken>? Broken;

    /// <summary>The partner counted too many from what it saw at different times, was told the true count, and is satisfied: the treaty, and how many it had counted.</summary>
    public static event Action<PhobosTreaty, int>? Satisfied;

    /// <summary>Why a partner cannot be told anything now, or null. Set by the mod whose radio desks do it.</summary>
    public static Func<Faction, string?>? CannotReach { get; set; }

    public static LauncherLimitFigures F => PhobosRulesDef.Current<PhobosLauncherLimitRulesDef>().figures;

    static int Now => Find.TickManager.TicksGame;

    // ---- The treaties, and the count ----

    static IEnumerable<PhobosTreaty> InForce => (GameComponent_PhobosWars.Current?.Pacts ?? Enumerable.Empty<PhobosTreaty>())
        .Where(static pact => pact.InForce && pact.limit >= 0 && pact.kind?.Binds(TreatyBinds.Launchers) == true && pact.with is { defeated: false });

    /// <summary>The side a treaty binds.</summary>
    static Faction? BoundBy(PhobosTreaty pact) => pact.by ?? Faction.OfPlayerSilentFail;

    /// <summary>The treaties that limit a side's launchers now.</summary>
    public static IEnumerable<PhobosTreaty> On(Faction? side) => side == null ? Enumerable.Empty<PhobosTreaty>() : InForce.Where(pact => BoundBy(pact) == side);

    /// <summary>The treaties that limit the launchers of whoever a partner checks on.</summary>
    static List<PhobosTreaty> With(Faction partner) => InForce.Where(pact => pact.with == partner).ToList();

    /// <summary>Whether a partner checks on a side's launchers under a treaty now.</summary>
    public static bool Checks(Faction partner, Faction side) => InForce.Any(pact => pact.with == partner && BoundBy(pact) == side);

    /// <summary>How many launchers a side holds that count.</summary>
    public static int Held(Faction side) => KnownArms.HeldBy(side).Sum(KnownArms.Counted);

    /// <summary>How many a partner counts: what it knows of each, and one for anything it knows of without knowing its number.</summary>
    static int KnownTo(Faction partner, Faction side)
    {
        int known = 0;
        foreach (Thing thing in KnownArms.HeldBy(side))
            known += KnownArms.WordOf(partner, thing).Launchers is >= 0 and var count ? count : KnownArms.Knows(partner, thing) ? 1 : 0;
        return known;
    }

    /// <summary>How many a side must still seal or take down under a treaty: none where it holds the number or fewer.</summary>
    public static int Over(PhobosTreaty pact) => BoundBy(pact) is { } side ? Math.Max(0, Held(side) - pact.limit) : 0;

    // ---- The signing (WM17) ----

    /// <summary>A treaty was signed with this number: the partner is told of every launcher that counts, the roofs that stand now are noted, and the days to come down begin
    /// where too many are held.</summary>
    public static void Signed(PhobosTreaty pact, int limit)
    {
        if (BoundBy(pact) is not { } side) return;
        pact.limit = Math.Max(0, limit);
        int held = Held(side);
        pact.dueFrom = LauncherLimitRule.DueFrom(Now, pact.limit, held, Mathf.RoundToInt(F.comeDownDays * GenDate.TicksPerDay));
        pact.told = pact.dueFrom <= Now;
        pact.openedQuietly.Clear();
        pact.roofs = Find.Maps.Where(map => KnownArms.HomeOf(side, map)).Select(RoofsOn).ToList();
        Tell(pact, side);
        string how = held > pact.limit ? "to come down" : held < pact.limit ? "with room" : "as held";
        if (Seen.Wants("framework.limit-signed", null, how))
            Seen.Note("framework.limit-signed", null, pact.with!.Name, how, new[]
            {
                new KeyValuePair<string, double>("limit", pact.limit), new KeyValuePair<string, double>("held", held), new KeyValuePair<string, double>("told", KnownTo(pact.with!, side)),
            });
    }

    static RoofsThen RoofsOn(Map map)
    {
        byte[] marks = LauncherLimitRule.NewMarks(map.cellIndices.NumGridCells);
        for (int cell = 0; cell < map.cellIndices.NumGridCells; cell++)
            if (map.roofGrid.RoofAt(cell) is { isNatural: false }) LauncherLimitRule.Mark(marks, cell);
        return new RoofsThen { map = map.uniqueID, marks = marks };
    }

    static bool telling;

    /// <summary>The bound side tells its partner of each launcher it holds, as it stands: what counts, and no word of what is loaded.</summary>
    static void Tell(PhobosTreaty pact, Faction side)
    {
        if (pact.with is not { } partner) return;
        telling = true;
        try
        {
            foreach (Thing thing in KnownArms.HeldBy(side).ToList())
                KnownArms.Learn(partner, thing, KnowledgeDefOf.PhobosFramework_WayToldByTreaty, told: true, KnownArms.Counted(thing));
        }
        finally
        {
            telling = false;
        }
        pact.openedQuietly.Clear();
    }

    /// <summary>Once a game hour for each treaty in force: when the days to come down have run, the partner is told the count again, and judges it.</summary>
    public static void Hourly(PhobosTreaty pact)
    {
        if (pact.limit < 0 || pact.told || Now < pact.dueFrom || BoundBy(pact) is not { } side) return;
        pact.told = true;
        Tell(pact, side);
        Judge(pact, side);
        string how = pact.InForce ? "came down" : "did not";
        if (Seen.Wants("framework.limit-due", null, how)) Seen.Note("framework.limit-due", null, pact.with?.Name, how, new[] { new KeyValuePair<string, double>("held", Held(side)) });
    }

    // ---- What a partner makes of what it learns (WM18) ----

    static void Judge(PhobosTreaty pact, Faction side)
    {
        if (!pact.InForce || pact.with is not { } partner) return;
        int known = KnownTo(partner, side);
        switch (LauncherLimitRule.Judge(known, Held(side), pact.limit, Now, pact.dueFrom))
        {
            case LimitVerdict.Broken:
                Break(pact, LimitBreach.OverLimit, null, known);
                break;
            case LimitVerdict.Miscounted:
                Tell(pact, side);
                Satisfied?.Invoke(pact, known);
                if (Seen.Wants("framework.limit-asked")) Seen.Note("framework.limit-asked", null, partner.Name, null, new[] { new KeyValuePair<string, double>("counted", known) });
                break;
        }
    }

    static void Break(PhobosTreaty pact, LimitBreach how, Thing? what, int counted)
    {
        if (Seen.Wants("framework.limit-broken", what, how.ToString()))
            Seen.Note("framework.limit-broken", what, pact.with?.Name, how.ToString(), new[] { new KeyValuePair<string, double>("counted", counted), new KeyValuePair<string, double>("limit", pact.limit) });
        Broken?.Invoke(new LimitBroken(pact, how, what, counted));
    }

    /// <summary>A side learned something new of a thing that launches missiles (<see cref="KnownArms.Learn"/>): a partner looks at its treaty.</summary>
    internal static void Learned(Faction learner, Thing thing)
    {
        if (telling || thing.Faction is not { } side) return;
        foreach (PhobosTreaty pact in With(learner))
            if (BoundBy(pact) == side) Judge(pact, side);
    }

    /// <summary>
    /// A side saw how many open bays a thing has, whether or not that is news to it (<see cref="KnownArms.Learn"/>). Whoever counts hatches sees which are welded shut, so a
    /// partner finds one that was opened in silence even where another was sealed for it. A visitor tells of it only once home, so a count lower than what is open now was made
    /// before the last one was opened, and finds nothing.
    /// </summary>
    internal static void Counted(Faction learner, Thing thing, int counted)
    {
        if (telling || thing.Faction is not { } side || counted < KnownArms.Counted(thing)) return;
        foreach (PhobosTreaty pact in With(learner))
            if (BoundBy(pact) == side && pact.openedQuietly.Any(bay => IsOf(bay, thing))) Break(pact, LimitBreach.Reopened, thing, counted);
    }

    static string BayKey(Thing thing, int bay) => thing.thingIDNumber + "/" + bay;

    static bool IsOf(string bayKey, Thing thing) => bayKey.StartsWith(thing.thingIDNumber + "/", StringComparison.Ordinal);

    /// <summary>A partner's satellite pictured a home of the bound side's: a launcher it knows of, hidden by a roof built since the signing, is concealed from it. Smoke, the dark
    /// and deep water are no roof.</summary>
    internal static void Pictured(Faction partner, Map map)
    {
        foreach (PhobosTreaty pact in With(partner))
        {
            if (BoundBy(pact) is not { } side || pact.roofs.Find(each => each.map == map.uniqueID)?.marks is not { } marks) continue;
            foreach ((Thing thing, int counted) in KnownArms.On(map))
            {
                if (!pact.InForce) break;
                if (counted == 0 || thing.Faction != side || LaunchPoints.HullOf(thing) is { HiddenFromAbove: true } || !KnownArms.Knows(partner, thing) || !HiddenByNewRoof(thing, map, marks)) continue;
                Break(pact, LimitBreach.Covered, thing, counted);
            }
        }
    }

    static bool HiddenByNewRoof(Thing thing, Map map, byte[] marks)
    {
        int cells = 0, open = 0, fresh = 0;
        foreach (IntVec3 cell in thing.OccupiedRect())
        {
            cells++;
            if (!cell.InBounds(map)) continue;
            if (map.roofGrid.RoofAt(cell) is not { } roof) open++;
            else if (!roof.isNatural && !LauncherLimitRule.Marked(marks, map.cellIndices.CellToIndex(cell))) fresh++;
        }
        return LauncherLimitRule.HiddenByNewRoof(cells, open, fresh, NoticedWorks.OpenShare);
    }

    /// <summary>A partner's satellite was blinded over a home of the bound side's, by this.</summary>
    public static void Blinded(Faction partner, Thing by)
    {
        foreach (PhobosTreaty pact in With(partner))
            if (BoundBy(pact) == by.Faction) Break(pact, LimitBreach.Blinded, by, pact.limit);
    }

    // ---- Sealing and opening (WM19) ----

    /// <summary>Why the partners of a side cannot be told that one more bay is to be opened, or null: the number of one of them would be passed, or no word reaches it.</summary>
    public static string? TellRefusal(Faction? side)
    {
        if (side == null) return null;
        int after = Held(side) + KnownArms.HeldBy(side).SelectMany(KnownArms.StrikeBays).Count(static bay => bay.Bay == BayState.Opening) + 1;
        foreach (PhobosTreaty pact in On(side))
        {
            if (after > pact.limit)
                return "PhobosBaySeal_OverLimit".Translate(pact.with!.Name.Named("FACTION"), pact.limit.Named("LIMIT"), after.Named("COUNT")).Resolve();
            if (CannotReach?.Invoke(pact.with!) is { } unreached) return unreached;
        }
        return null;
    }

    /// <summary>A bay was opened again. <paramref name="told"/>: the partners are told how many it now has, truthfully, which owns up to any opened in silence before; else it is
    /// a breach once one of them sees it.</summary>
    internal static void Opened(Thing thing, int bay, bool told)
    {
        foreach (PhobosTreaty pact in On(thing.Faction).ToList())
        {
            if (told)
            {
                pact.openedQuietly.RemoveAll(each => IsOf(each, thing));
                KnownArms.Learn(pact.with, thing, KnowledgeDefOf.PhobosFramework_WayToldByTreaty, told: true, KnownArms.Counted(thing));
            }
            else if (!pact.openedQuietly.Contains(BayKey(thing, bay))) pact.openedQuietly.Add(BayKey(thing, bay));
        }
    }

    /// <summary>A bay was sealed: that it was once opened in silence is past.</summary>
    internal static void Sealed(Thing thing, int bay)
    {
        foreach (PhobosTreaty pact in On(thing.Faction)) pact.openedQuietly.Remove(BayKey(thing, bay));
    }
}
