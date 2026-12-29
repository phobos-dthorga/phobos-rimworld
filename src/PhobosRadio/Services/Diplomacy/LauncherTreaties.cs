using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Treaties that limit launchers, as the colony signs and breaks them (Radio 0.593.0; WM15 to WM20 in docs/development/strategic-submarine-world.md, the owner's cards
/// wm-what-counts, wm-roofs and wm-treaty-gives of 18 Dec 2026). The Framework's world part counts and judges (<see cref="LauncherLimits"/>); here is what it costs, what the colony is
/// told, and the number it proposes. While one holds, its partner's worry over the colony's boats is lifted (<see cref="Deterrents.Worry"/>).
/// </summary>
[StaticConstructorOnStartup]
public static class LauncherTreaties
{
    static LauncherTreaties()
    {
        LauncherLimits.Broken += Broken;
        LauncherLimits.Satisfied += Satisfied;
        LauncherLimits.CannotReach = static faction => Treaties.WayRefusal(faction, TreatyWay.Desk);
    }

    /// <summary>Whether a kind of treaty is proposed with a number.</summary>
    public static bool Counts(PhobosTreatyKindDef kind) => kind.Binds(TreatyBinds.Launchers);

    /// <summary>How many launchers the colony holds that count.</summary>
    public static int Held => Faction.OfPlayerSilentFail is { } player ? LauncherLimits.Held(player) : 0;

    /// <summary>The numbers worth proposing now, the least first.</summary>
    public static List<int> Offers => LauncherLimitRule.Offers(Held, LauncherLimits.F);

    /// <summary>The trust a number needs over the kind's own line.</summary>
    public static float TrustExtra(PhobosTreatyKindDef kind, int limit) => Counts(kind) ? LauncherLimitRule.TrustExtra(limit, Held, LauncherLimits.F) : 0f;

    /// <summary>Why this number cannot be proposed, or null. A kind that counts nothing takes none.</summary>
    internal static string? NumberRefusal(PhobosTreatyKindDef kind, int limit) => Counts(kind) && limit < 0 ? "PhobosRadioLimit_NoNumber".Translate().Resolve() : null;

    /// <summary>What a number would mean, for its line in the menu.</summary>
    public static string OfferText(int limit)
    {
        int held = Held;
        NamedArgument count = limit.Named("LIMIT");
        if (limit == held) return "PhobosRadioLimit_OfferHeld".Translate(count).Resolve();
        return limit < held
            ? "PhobosRadioLimit_OfferFewer".Translate(count, (held - limit).Named("OVER"), LauncherLimits.F.comeDownDays.ToString("0").Named("DAYS")).Resolve()
            : "PhobosRadioLimit_OfferMore".Translate(count, (limit - held).Named("ROOM"), LauncherLimitRule.TrustExtra(limit, held, LauncherLimits.F).ToString("0.#").Named("TRUST")).Resolve();
    }

    /// <summary>A treaty was signed: a kind that counts launchers takes its number, and what the partner was told is said. Nothing for any other kind.</summary>
    internal static string Signed(PhobosTreaty pact, int limit)
    {
        if (pact.kind is not { } kind || !Counts(kind) || pact.with is not { } with) return "";
        LauncherLimits.Signed(pact, limit);
        List<Thing> told = Faction.OfPlayerSilentFail is { } player ? KnownArms.HeldBy(player).Where(static thing => KnownArms.Counted(thing) > 0).ToList() : new List<Thing>();
        NamedArgument name = with.Name.Named("FACTION");
        string text = "\n\n" + "PhobosRadioLimit_Signed".Translate(name, pact.limit.Named("LIMIT"), Held.Named("HELD")).Resolve();
        text += "\n\n" + (told.Count == 0 ? "PhobosRadioLimit_ToldNone".Translate(name).Resolve()
            : "PhobosRadioLimit_Told".Translate(name, told.Select(ToldLine).ToLineList("  - ").Named("LIST")).Resolve());
        if (LauncherLimits.Over(pact) is > 0 and var over) text += "\n\n" + "PhobosRadioLimit_ComeDown".Translate(over.Named("OVER"), DateText(pact.dueFrom).Named("DATE")).Resolve();
        return text + "\n\n" + "PhobosRadioLimit_Rules".Translate(name, (-Trust.F.treatyBroken).ToString("0").Named("COST")).Resolve();
    }

    static string ToldLine(Thing thing) => "PhobosRadioLimit_ToldLine".Translate(thing.LabelShortCap.Named("THING"), KnownArms.Counted(thing).Named("COUNT")).Resolve();

    static string DateText(int tick) => GenDate.DateFullStringAt(GenDate.TickGameToAbs(tick), Find.WorldGrid.LongLatOf(Find.AnyPlayerHomeMap?.Tile ?? RimWorld.Planet.PlanetTile.Invalid));

    /// <summary>What a treaty's row on the page adds: the number, how many the colony holds, and how many must still come down; null for a kind that counts nothing.</summary>
    public static string? RowText(PhobosTreaty pact)
    {
        if (pact.limit < 0) return null;
        string text = "PhobosRadioLimit_Row".Translate(pact.limit.Named("LIMIT"), Held.Named("HELD")).Resolve();
        return LauncherLimits.Over(pact) is > 0 and var over && Find.TickManager.TicksGame < pact.dueFrom
            ? text + " " + "PhobosRadioLimit_RowOver".Translate(over.Named("OVER"), DateText(pact.dueFrom).Named("DATE")).Resolve() : text;
    }

    /// <summary>The alert's line for a treaty: by how many the colony is over, and until when that is no breach.</summary>
    public static string AlertLine(PhobosTreaty pact, int over)
    {
        NamedArgument name = (pact.with?.Name ?? "?").Named("FACTION"), limit = pact.limit.Named("LIMIT"), count = over.Named("OVER");
        return (Find.TickManager.TicksGame < pact.dueFrom ? "PhobosRadioLimit_AlertUntil".Translate(name, limit, count, DateText(pact.dueFrom).Named("DATE"))
            : "PhobosRadioLimit_AlertNow".Translate(name, limit, count)).Resolve();
    }

    static void Broken(LimitBroken broken)
    {
        // Treaties between two other factions are theirs to tell of.
        if (!broken.Pact.WithColony || broken.Pact.with is not { } with) return;
        NamedArgument name = with.Name.Named("FACTION"), what = (broken.What?.LabelShort ?? "").Named("THING");
        string why = (broken.How switch
        {
            LimitBreach.Reopened => "PhobosRadioLimit_BrokenReopened".Translate(name, what),
            LimitBreach.Covered => "PhobosRadioLimit_BrokenCovered".Translate(name, what),
            LimitBreach.Blinded => "PhobosRadioLimit_BrokenBlinded".Translate(name, what),
            _ => "PhobosRadioLimit_BrokenOver".Translate(name, broken.Counted.Named("COUNT"), broken.Pact.limit.Named("LIMIT")),
        }).Resolve();
        Treaties.Breach(broken.Pact, "PhobosRadioLimit_BrokenLabel".Translate(name).Resolve(),
            why + " " + "PhobosRadioLimit_BrokenCost".Translate(name, (-Trust.F.treatyBroken).ToString("0").Named("COST")).Resolve(), broken.How.ToString());
    }

    static void Satisfied(PhobosTreaty pact, int counted)
    {
        if (!pact.WithColony || pact.with is not { } with) return;
        Messages.Message("PhobosRadioLimit_Satisfied".Translate(with.Name.Named("FACTION"), counted.Named("COUNT"), Held.Named("HELD")), MessageTypeDefOf.NeutralEvent);
    }

    /// <summary>The colony's treaties whose number it is over now, each with by how many.</summary>
    public static List<(PhobosTreaty Pact, int Over)> OverNow() =>
        LauncherLimits.On(Faction.OfPlayerSilentFail).Select(static pact => (pact, LauncherLimits.Over(pact))).Where(static each => each.Item2 > 0).ToList();
}
