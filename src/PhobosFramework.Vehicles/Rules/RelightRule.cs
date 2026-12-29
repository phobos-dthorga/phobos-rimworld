using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>What keeps an engine that stopped in the air from being relit; <see cref="Ready"/> when nothing does.</summary>
public enum RelightWait
{
    /// <summary>Nothing: it can be relit now.</summary>
    Ready,
    /// <summary>What stopped it still stops it: no fuel reaches it.</summary>
    Feed,
    /// <summary>The air is too thin to light it so high.</summary>
    Height,
    /// <summary>Nothing turns it: no air through it, no engine running, and a battery too weak.</summary>
    Turn,
}

/// <summary>
/// Relighting an engine that stopped in the air (D'thorga Framework 0.989.0; docs/development/airmanship.md, AM7): what it needs, and how long it takes, one
/// engine after another. The owner's choice is "a stopped engine relights only below a height, once the fuel is back" (<c>am-relight</c>, 14 Dec
/// 2026); the figures are authored. No chance in it: where the conditions are met it works. Game-free.
/// </summary>
public static class RelightRule
{
    /// <summary>The height below which a jet can be relit, metres over the sea, where its loadout gives none (authored: British Airways 9 relit its engines at
    /// about 4,100 m, a search summary, and this keeps a margin over that).</summary>
    public const double JetMetres = 6000;

    /// <summary>
    /// How long one engine takes, hours (authored): a jet's three minutes, as the air has to turn its big fan up to speed first; a propeller's or a rotor's half a
    /// minute, as a starter turns its small core. A transport's glide from 6,000 m lasts about a quarter of an hour, an attack jet's five to ten minutes and a
    /// helicopter's from 1,000 m two, so longer times would leave the relight no room in the glide it is for.
    /// </summary>
    public const double JetHours = 0.05, SmallHours = 0.5 / 60;

    /// <summary>How long one engine takes, hours, by what holds it up.</summary>
    public static double HoursEach(CruiseLift lift) => lift == CruiseLift.Jet ? JetHours : SmallHours;

    /// <summary>The least of a battery's starting power that turns a turbine fast enough to light, as a share: the turbine system's "too weak to light"
    /// (Systems_Turbine.xml).</summary>
    public const double LeastStart = 0.25;

    /// <summary>The height below which it can be relit, metres, by what holds it up: a propeller's or a rotor's engine at any height it reaches.</summary>
    public static double Metres(CruiseLift lift) => lift == CruiseLift.Jet ? JetMetres : double.PositiveInfinity;

    /// <summary>Whether the air it flies through turns a stopped engine: on wings, never on rotors.</summary>
    public static bool AirTurns(CruiseLift lift) => lift != CruiseLift.Rotor;

    /// <summary>
    /// What an engine waits for. <paramref name="metres"/> is how high it flies over the sea (not a number where that is not known, and then no bar), and
    /// <paramref name="start"/> its battery's starting power, 0 to 1.
    /// </summary>
    public static RelightWait Judge(bool fed, double metres, double below, bool airTurns, bool anotherRuns, double start) =>
        !fed ? RelightWait.Feed
        : metres > below ? RelightWait.Height
        : airTurns || anotherRuns || start >= LeastStart ? RelightWait.Ready
        : RelightWait.Turn;

    /// <summary>
    /// The engine worked on next, or -1: of those that can be relit now, the one furthest on, then the first. <paramref name="done"/> is the hours of work each
    /// has had, below 0 for one that needs none.
    /// </summary>
    public static int Next(IReadOnlyList<float> done, IReadOnlyList<RelightWait> waits)
    {
        int next = -1;
        for (int i = 0; i < done.Count && i < waits.Count; i++)
            if (done[i] >= 0 && waits[i] == RelightWait.Ready && (next < 0 || done[i] > done[next])) next = i;
        return next;
    }

    /// <summary>Works for so many hours, one engine at a time, <paramref name="each"/> hours for each, what is left over going to the next. An engine relit is
    /// marked -1; how many were.</summary>
    public static int Work(IList<float> done, IReadOnlyList<RelightWait> waits, double hours, double each)
    {
        int lit = 0;
        while (hours > 0 && Next(new List<float>(done), waits) is >= 0 and var engine)
        {
            double needs = each - done[engine];
            if (hours < needs - 1e-9)
            {
                done[engine] += (float)hours;
                break;
            }
            hours -= Math.Max(0, needs);
            done[engine] = -1;
            lit++;
        }
        return lit;
    }

    /// <summary>How long until this engine runs, hours, with those worked on before it; not a number while it cannot be relit.</summary>
    public static double HoursLeft(IReadOnlyList<float> done, IReadOnlyList<RelightWait> waits, int engine, double each)
    {
        var left = new List<float>(done);
        double hours = 0;
        while (Next(left, waits) is >= 0 and var next)
        {
            hours += Math.Max(0, each - left[next]);
            if (next == engine) return hours;
            left[next] = -1;
        }
        return double.NaN;
    }
}
