using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.UI;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What is coming (Radio 0.313.0; docs/development/radio-mail-answers.md, MA53): when a caravan sets off from one of the colony's homes for another, or drop pods are launched
/// from one to another, the home it leaves sends a list ahead through the colony's own post: who and what is on its way. It carries a promise in MA13's ledger: when the list
/// arrives, the home that expects it has hope instead of worry while it waits, and the promise is kept when anybody on the list stands there (a caravan) or the pods come down.
/// Nothing to press.
/// <para>Cost: once an in-game hour, a look over the player's caravans and pods in flight (a handful), each one a dictionary-free check of the open promises; a list is made
/// once for each. Nothing new is saved: the ledger and the letter hold it.</para>
/// </summary>
public static class Coming
{
    /// <summary>How near a home a caravan must still be when it is first seen, in world tiles, for that home to have sent it; the most things named; days for pods [A].</summary>
    public const float FromTiles = 2f, PodDays = 2f;
    public const int MostThings = 8;
    /// <summary>Margin on a caravan's own estimate of its journey, and a day besides, before the promise is broken [A].</summary>
    public const float Margin = 1.5f;

    const string FactWhat = "comingObj", FactPods = "comingPods", FactPromise = "comingPromise";

    internal static void Hourly()
    {
        List<Map> homes = Find.Maps.Where(static map => map.IsPlayerHome && map.Parent != null).ToList();
        if (homes.Count < 2) return;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (!caravan.IsPlayerControlled || caravan.pather is not { Moving: true } pather || Listed(caravan.ID)) continue;
            if (HomeAt(homes, pather.Destination) is not { } to) continue;
            Map? from = homes.Where(home => home != to && WorldPlaces.TilesApart(home.Tile, caravan.Tile) <= FromTiles)
                .OrderBy(home => WorldPlaces.TilesApart(home.Tile, caravan.Tile)).FirstOrDefault();
            if (from == null) continue;
            float days = CaravanArrivalTimeEstimator.EstimatedTicksToArrive(caravan, allowCaching: true) / (float)GenDate.TicksPerDay * Margin + 1f;
            Send(from, to, caravan.ID, false, caravan.PawnsListForReading, CaravanInventoryUtility.AllInventoryItems(caravan), days);
        }
        foreach (TravellingTransporters pods in Find.WorldObjects.TravellingTransporters)
        {
            if (!pods.IsPlayerControlled || Listed(pods.ID) || HomeAt(homes, pods.destinationTile) is not { } to || HomeAt(homes, pods.Tile) is not { } from || from == to) continue;
            List<Thing> inside = ThingOwnerUtility.GetAllThingsRecursively(pods, allowUnreal: false);
            Send(from, to, pods.ID, true, inside.OfType<Pawn>().ToList(), inside.Where(static thing => thing is not Pawn), PodDays);
        }
    }

    static Map? HomeAt(List<Map> homes, PlanetTile tile) => tile.Valid ? homes.FirstOrDefault(home => home.Tile == tile) : null;

    /// <summary>Whether a list has gone ahead of this caravan or these pods already.</summary>
    static bool Listed(int id)
    {
        foreach (MailPromise promise in MailPromises.All)
            if (promise.def == ComingDefOf.PhobosRadio_PromiseComing && MailFactsRule.Numbers(promise.data, FactWhat).FirstOrDefault() == id) return true;
        return false;
    }

    static void Send(Map from, Map to, int id, bool pods, IReadOnlyList<Pawn> people, IEnumerable<Thing> things, float days)
    {
        if (!SatelliteMail.HasStation(from) || !SatelliteMail.HasStation(to) || SatelliteMail.Estimate(RoadDefOf.PhobosRadio_OwnPost, from, to.Parent, OwnPost.LetterKilobytes, 0f) == null) return;
        Pawn? writer = from.mapPawns.FreeColonistsSpawned.Where(RoadPost.Able).OrderByDescending(static pawn => pawn.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0).FirstOrDefault();
        if (writer == null) return;
        string key = PhobosMail.KeyOf(from.Parent);
        MailSender sender = PhobosMail.KnowOurs(key, from.Parent.LabelCap, MailOften.Weekly);
        if (OwnPost.Unwanted(sender)) return;
        List<Pawn> ours = people.Where(static pawn => pawn.IsFreeColonist).ToList();
        string who = ours.Count > 0 ? ours.Select(static pawn => pawn.LabelShort).ToCommaList(useAnd: true) : "PhobosRadioComing_Nobody".Translate().Resolve();
        string goods = string.Join("\n", things.GroupBy(static thing => thing.def).Select(static group => (Def: group.Key, Count: group.Sum(static thing => thing.stackCount),
                Worth: group.Sum(static thing => thing.MarketValue * thing.stackCount)))
            .OrderByDescending(static each => each.Worth).Take(MostThings).Select(static each => "- " + WorldPost.Amount(each.Def, each.Count)));
        if (goods.Length == 0) goods = "PhobosRadioComing_NoGoods".Translate().Resolve();
        string what = (pods ? "PhobosRadioComing_WhatPods" : "PhobosRadioComing_WhatCaravan").Translate(ours.Count.Named("COUNT")).Resolve();
        string data = MailFactsRule.Set("", FactWhat, new[] { id.ToString(CultureInfo.InvariantCulture) });
        if (pods) data = MailFactsRule.Set(data, FactPods, new[] { "yes" });
        data = MailFactsRule.Set(data, RadioPromises.FactWho, ours.Select(static pawn => Persons.SettledOf(pawn).ToString(CultureInfo.InvariantCulture)));
        MailPromise promise = MailPromises.Make(ComingDefOf.PhobosRadio_PromiseComing, from.Parent, to.Parent, what, days, data);
        var letter = new PhobosMessage(ComingDefOf.PhobosRadio_Coming, MailGrade.Routine, "PhobosRadioComing_Subject".Translate(what.Named("WHAT"), from.Parent.LabelCap.Named("HOME")).Resolve(),
            "PhobosRadioComing_Words".Translate(what.CapitalizeFirst().Named("WHAT"), who.Named("WHO"), goods.Named("GOODS"), RadioPromiseReplies.DateIn(days, to.Tile).Named("DATE")).Resolve())
        {
            signed = writer.LabelShort, kilobytes = OwnPost.LetterKilobytes, place = from.Parent,
            data = MailFactsRule.Set("", FactPromise, new[] { promise.id.ToString(CultureInfo.InvariantCulture) }),
        };
        SatelliteMail.SendReport(OwnPost.From(letter, sender.key, sender.name), from, to.Parent);
        if (Seen.Wants("radio.coming", null, "sent")) Seen.Note("radio.coming", null, from.Parent.LabelCap + " to " + to.Parent.LabelCap + ": " + what, "sent");
    }

    /// <summary>The list has come: the promise it carries is read out there, and it stands under the letter when it is kept.</summary>
    internal static void Read(PhobosMessage letter)
    {
        if (letter.kind != ComingDefOf.PhobosRadio_Coming || MailPromises.WithId(MailFactsRule.Numbers(letter.data, FactPromise).FirstOrDefault()) is not { } promise) return;
        promise.letter = letter.id;
        MailPromises.Read(promise);
        if (Seen.Wants("radio.coming", null, "read")) Seen.Note("radio.coming", null, promise.toName + ": " + promise.what, "read");
    }

    /// <summary>Whether it has come: anybody on the list stands at the home, or, for pods, they have come down.</summary>
    internal static bool Arrived(MailPromise promise)
    {
        if (promise.to is not MapParent { HasMap: true } home) return false;
        List<int> who = MailFactsRule.Numbers(promise.data, RadioPromises.FactWho);
        if (who.Count > 0 && home.Map.mapPawns.FreeColonistsSpawned.Any(pawn => !Persons.LeftBehind(pawn) && who.Contains(Persons.SettledOf(pawn)))) return true;
        if (MailFactsRule.Get(promise.data, FactPods).Count == 0) return false;
        int id = MailFactsRule.Numbers(promise.data, FactWhat).FirstOrDefault();
        return !Find.WorldObjects.TravellingTransporters.Any(pods => pods.ID == id);
    }
}

/// <summary>What is coming: kept when it has come.</summary>
public sealed class RadioPromiseComing : PhobosMailPromiseWorker
{
    public override bool Kept(MailPromise promise)
    {
        bool arrived = Coming.Arrived(promise);
        if (arrived && Seen.Wants("radio.coming", null, "arrived")) Seen.Note("radio.coming", null, promise.toName + ": " + promise.what, "arrived");
        return arrived;
    }
}

[DefOf]
public static class ComingDefOf
{
    public static PhobosMailKindDef PhobosRadio_Coming = null!;
    public static PhobosMailPromiseDef PhobosRadio_PromiseComing = null!;

    static ComingDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ComingDefOf));
}
