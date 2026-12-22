using Phobos.Framework.Rules;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// News of towns' own works (Radio 0.543.0; world industry IN5 and IN46, slice 3 piece 5): the one call the mod whose towns build halls makes when one
/// opens, grows, slows or closes. A town the colony has heard from is told once in the radio log, a few a quadrum and the rest as a count, and noted for
/// the colony's paper; of any other town nothing is told.
/// </summary>
public static class TownWorksNews
{
    /// <summary>The most lines the radio log gives it in a quadrum; the rest are counted in one line, as broken deals are [A].</summary>
    public const int LinesMost = 5;

    // This quadrum's lines and the news past them. Not saved: a load starts the count again, so a few more lines at most.
    static int lines, more;

    internal static void NewGame() => (lines, more) = (0, 0);

    /// <summary>A new quadrum's figures are in: what was held back last quadrum is told as a count.</summary>
    internal static void Quadrum()
    {
        if (more > 0) RadioLog.Add(RadioLogKind.World, "PhobosIndustry_WorksMore".Translate(more.Named("COUNT")).Resolve());
        (lines, more) = (0, 0);
    }

    /// <summary>
    /// Tells it: <paramref name="kind"/> one of the hall kinds of <see cref="GazetteKind"/>, <paramref name="sentence"/> the whole of it with its reason, in the
    /// game's words, and <paramref name="silver"/> the worth of the goods it is about, which ranks it on the page. False for a town not heard from.
    /// </summary>
    public static bool Tell(Settlement town, GazetteKind kind, string sentence, double silver)
    {
        if (!LivingEconomy.Counts(town) || !LivingEconomy.Known(town)) return false;
        if (lines < LinesMost)
        {
            lines++;
            RadioLog.Add(RadioLogKind.World, sentence);
        }
        else more++;
        Gazette.Hall(town, kind, sentence, silver);
        return true;
    }
}
