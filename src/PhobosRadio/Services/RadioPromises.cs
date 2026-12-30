using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The Radio's promises by mail (Radio 0.268.0; docs/development/radio-mail-answers.md, MA13): goods to a town, kept when a trade or a gift brings it as many; goods to another home,
/// kept when its stores hold what it asked for; a visit to another home, kept when anybody who was at the home that promised it stands there. Their data: "thing=defName;count=N;got=N"
/// and "who=id,id".
/// </summary>
public static class RadioPromises
{
    public const string FactThing = "thing", FactCount = "count", FactGot = "got", FactWho = "who";

    /// <summary>The promises a piece of mail carries, by number, read out where it comes.</summary>
    public const string FactPromises = "promises";

    /// <summary>A piece of mail between homes has come: the promises it carries are read out there, and hopes rise.</summary>
    internal static void ReadOut(SatelliteMailItem item)
    {
        foreach (int id in MailFactsRule.Numbers(item.data, FactPromises))
            if (MailPromises.WithId(id) is { } promise) MailPromises.Read(promise);
    }

    /// <summary>How much a town is sent of what it is short of, worth about this much silver, and at least one [A].</summary>
    public const float GoodsWorth = 200f;

    public static int CountFor(ThingDef thing) => System.Math.Max(1, (int)System.Math.Ceiling(GoodsWorth / System.Math.Max(0.5f, thing.BaseMarketValue)));

    public static string GoodsData(ThingDef thing, int count) =>
        MailFactsRule.Set(MailFactsRule.Set("", FactThing, new[] { thing.defName }), FactCount, new[] { count.ToString(System.Globalization.CultureInfo.InvariantCulture) });

    public static ThingDef? ThingOf(MailPromise promise) => MailFactsRule.Get(promise.data, FactThing).FirstOrDefault() is { } name ? DefDatabase<ThingDef>.GetNamedSilentFail(name) : null;

    internal static int Number(MailPromise promise, string fact) => MailFactsRule.Numbers(promise.data, fact).FirstOrDefault();

    /// <summary>What a trade or a gift brought a town, thing by thing: counted against each open promise of goods to it, and kept when as many came.</summary>
    internal static void Came(Settlement town, IEnumerable<(ThingDef Thing, int Count, float Worth)> came)
    {
        foreach (MailPromise promise in MailPromises.All)
        {
            if (!promise.Open || promise.to != town || promise.def != RadioPromiseDefOf.PhobosRadio_PromiseGoodsToTown || ThingOf(promise) is not { } thing) continue;
            int got = Number(promise, FactGot) + came.Where(each => each.Thing == thing).Sum(static each => each.Count);
            promise.data = MailFactsRule.Set(promise.data, FactGot, new[] { got.ToString(System.Globalization.CultureInfo.InvariantCulture) });
            if (got < Number(promise, FactCount)) continue;
            MailPromises.Keep(promise);
            // Radio 0.272.0: a familiar town promises something in return.
            TownPromises.InReturn(promise, town);
            // Kept, the town's people think better of the colony (MA13) [A].
            if (town.Faction is { IsPlayer: false } faction && faction.TryAffectGoodwillWith(Faction.OfPlayer, Phobos.Radio.UI.RadioPromiseReplies.GoodsGoodwill, canSendMessage: false,
                    canSendHostilityLetter: false) && promise.letter > 0 && PhobosMail.WithId(promise.letter) is { } letter)
                PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Goodwill, Phobos.Radio.UI.RadioPromiseReplies.GoodsGoodwill, faction.Name, town));
        }
    }

    /// <summary>The data of a visit: everyone of the colony's at the home that promised it, now.</summary>
    public static string VisitData(Map from) =>
        MailFactsRule.Set("", FactWho, from.mapPawns.FreeColonistsSpawned.Select(static pawn => Persons.SettledOf(pawn).ToString(System.Globalization.CultureInfo.InvariantCulture)));
}

/// <summary>Goods to another home: kept once its stores hold as many as it asked for.</summary>
public sealed class RadioPromiseGoodsHome : PhobosMailPromiseWorker
{
    public override bool Kept(MailPromise promise) => promise.to is MapParent { HasMap: true } home && RadioPromises.ThingOf(promise) is { } thing && HomeReports.InStore(home.Map, thing) >= RadioPromises.Number(promise, RadioPromises.FactCount);
}

/// <summary>A visit to another home: kept once anybody who was at the home that promised it stands at this one.</summary>
public sealed class RadioPromiseVisit : PhobosMailPromiseWorker
{
    public override bool Kept(MailPromise promise)
    {
        if (promise.to is not MapParent { HasMap: true } home) return false;
        List<int> who = MailFactsRule.Numbers(promise.data, RadioPromises.FactWho);
        return home.Map.mapPawns.FreeColonistsSpawned.Any(pawn => !Persons.LeftBehind(pawn) && who.Contains(Persons.SettledOf(pawn)));
    }
}

[DefOf]
public static class RadioPromiseDefOf
{
    public static PhobosMailPromiseDef PhobosRadio_PromiseGoodsToTown = null!;
    public static PhobosMailPromiseDef PhobosRadio_PromiseGoodsHome = null!;
    public static PhobosMailPromiseDef PhobosRadio_PromiseVisit = null!;
    public static PhobosMailPromiseDef PhobosRadio_PromiseFromTown = null!;

    static RadioPromiseDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioPromiseDefOf));
}
