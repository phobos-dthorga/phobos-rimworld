using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What each town's strip of years shows (Radio 0.214.0; docs/development/history-views.md, HV3; the owner, 5 Dec 2026: "rich in information as it stands *currently* but not with how it has changed over
/// time"): when its radio was silent, which sets came and went, who held it, what came down on it, and what the colony did for it; and how its savings went. Kept to the day, where the town's past
/// (<see cref="TownPast"/>) keeps the year and the story. Only what the colony knows is shown: what it finds out later was there all along.
/// <para>Cost: a list append when something happens. Every fifth day one look at the savings of a town the colony knows.</para>
/// </summary>
public static class TownYears
{
    /// <summary>Something happened in a town, today unless another day is given.</summary>
    internal static void Note(TownRadio held, TownDid kind, string about, bool known = true, int day = -1)
    {
        int on = day >= 0 ? day : TownRadios.Today;
        TownYearsRule.Add(held.did, new TownLineDid(kind, on, on, known, about));
        TownRadios.Changed();
    }

    /// <summary>The same with an amount of silver.</summary>
    internal static void Note(TownRadio held, TownDid kind, double silver)
    {
        if (silver >= 0.5) Note(held, kind, ((int)System.Math.Round(silver)).ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>What was silent no longer is. One that nobody here missed leaves nothing.</summary>
    internal static void Over(TownRadio held, IEnumerable<TownDown> down)
    {
        foreach (TownDown each in down)
            if (each.known) TownYearsRule.Add(held.did, new TownLineDid(TownDid.Silent, each.from, System.Math.Max(each.from, TownRadios.Today), true, each.part.defName));
    }

    internal static void Daily(Dictionary<int, TownRadio> towns)
    {
        int today = TownRadios.Today;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (!towns.TryGetValue(town.ID, out TownRadio? held) || held.curve is { } curve && today - curve.First < curve.Shares.Count * TownYearsRule.Step) continue;
            // A town nobody has heard of is not worked out at all.
            (PhobosTownRadioPartDef Next, double Saved)? along = held.curve != null || held.told || held.heard.Count > 0 || held.helped > 0.0 ? TownSavings.Along(town) : null;
            TownLineCurve? now = TownYearsRule.Add(held.curve, today, along is var (next, saved) ? saved / next.price : null);
            if (ReferenceEquals(now, held.curve)) continue;
            held.curve = now;
            TownRadios.Changed();
        }
    }

    /// <summary>For testing: all of it was so many days earlier.</summary>
    internal static void DaysPass(TownRadio held, int days)
    {
        for (int i = 0; i < held.did.Count; i++) held.did[i] = held.did[i] with { Day = System.Math.Max(0, held.did[i].Day - days), Until = System.Math.Max(0, held.did[i].Until - days) };
        if (held.curve is { } curve) held.curve = curve with { First = System.Math.Max(0, curve.First - days) };
    }
}
