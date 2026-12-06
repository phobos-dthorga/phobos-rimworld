using Phobos.Framework.WorldMap;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A mailbag a town packs, from when it has been asked until a caravan has fetched it. Saved.</summary>
public sealed class BagWaiting : IExposable
{
    public SatelliteMailDef? def;
    public Settlement? town;
    public MapParent? home;
    public string townName = "?";
    public long readyAt;

    public bool Ready => Find.TickManager.TicksAbs >= readyAt;

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            if (town is { Destroyed: true }) town = null;
            if (home is { Destroyed: true }) home = null;
        }
        Scribe_Defs.Look(ref def, "PhobosBagKind");
        Scribe_References.Look(ref town, "PhobosBagTown");
        Scribe_References.Look(ref home, "PhobosBagHome");
        Scribe_Values.Look(ref townName, "PhobosBagTownName", "?");
        Scribe_Values.Look(ref readyAt, "PhobosBagReady");
    }
}

/// <summary>A mailbag on its way, with what it was in words, for when it is lost. Saved.</summary>
public sealed class BagOut : IExposable
{
    public Mailbag? bag;
    public string label = "?";

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving && bag is { Destroyed: true }) bag = null;
        Scribe_References.Look(ref bag, "PhobosBag");
        Scribe_Values.Look(ref label, "PhobosBagLabel", "?");
    }
}

/// <summary>
/// Mailbags (Radio 0.197.0; docs/development/radio-mail.md, ML13 and docs/development/radio-data-links.md, DL51): what no satellite, microwave or data radio takes, and HF is too slow
/// for, goes by hand, and all of it at once. <b>From a town</b>: it is asked by a small letter, packs what was asked for, and a caravan fetches it there; it is opened once it lies at
/// any home. <b>Between homes</b>: packed at once at the home it is from, and opened once it lies at the other. A bag is a thing like any other: it can be loaded, dropped, left
/// behind, stolen and burned, and what was in it is lost with it.
/// <para>Cost: nothing with none. With one, once a game hour: where it is. Whether a bag is offered is asked only where a window already asks whether anything else would do.</para>
/// </summary>
public static class Mailbags
{
    static List<BagWaiting> waiting = new();
    static List<BagOut> bags = new();

    static long Now => Find.TickManager.TicksAbs;

    public static IReadOnlyList<BagWaiting> Waiting => waiting;
    public static IReadOnlyList<BagOut> Out => bags;

    public static void Clear()
    {
        waiting = new List<BagWaiting>();
        bags = new List<BagOut>();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref waiting, "PhobosRadioBagsWaiting", LookMode.Deep);
        Scribe_Collections.Look(ref bags, "PhobosRadioBagsOut", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        waiting ??= new List<BagWaiting>();
        bags ??= new List<BagOut>();
        waiting.RemoveAll(static each => each?.def == null);
        bags.RemoveAll(static each => each == null);
    }

    // ---- Whether one would do ----

    /// <summary>Whether a kind could go by mailbag where nothing on the air takes it: it is too big for HF, and it is something that can be packed.</summary>
    public static bool Offers(SatelliteMailDef def, Map home, MapParent far) =>
        (SatelliteMail.OwnHome(far) ? def is { betweenHomes: true, oneWay: true } && !HfMail.Fits(def.RequestBits) : def.asked && !HfMail.Fits(def.ReplyBits)) && SatelliteMail.Estimate(def, home, far) == null;

    /// <summary>Why it cannot now, or null.</summary>
    public static string? Refusal(SatelliteMailDef def, Map home, MapParent far)
    {
        if (SatelliteMail.OwnHome(far)) return SatelliteMail.HomeTurnRefusal(def, far) ?? SatelliteMail.OwnRefusal(def, home, far);
        if (far is not Settlement { Destroyed: false, Faction: { } faction } town || !FactionDoctors.Talks(faction)) return "PhobosRadioMail_WillNotTalk".Translate(far.LabelCap.Named("TOWN")).Resolve();
        if (waiting.Exists(each => each.town == town && each.def == def)) return "PhobosRadioBag_OneWaits".Translate(town.LabelCap.Named("TOWN")).Resolve();
        return SatelliteMail.TurnRefusal(def, town, faction) ?? SatelliteMail.OwnRefusal(def, home, town) ?? SatelliteMail.SizedRefusal(Ask, home, town, Ask.requestKilobytes, 0f);
    }

    static SatelliteMailDef Ask => MailEyesDefOf.PhobosRadio_BagAsk;

    // ---- From a town ----

    /// <summary>Asks a town to pack something, by a letter small enough for any way there is.</summary>
    public static void AskFor(SatelliteMailDef def, Map home, Settlement town)
    {
        if (Refusal(def, home, town) is { } why)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (SatelliteMail.SendSized(Ask, home, town, Ask.requestKilobytes, 0f) is not { } item) return;
        item.data = def.defName;
        SatelliteMail.TakeTurn(def, town);
        Say("PhobosRadioBag_Asked".Translate(town.LabelCap.Named("TOWN"), def.label.Named("WHAT")).Resolve(), town, MessageTypeDefOf.TaskCompletion);
    }

    /// <summary>They have the letter, and go to look for a bag.</summary>
    internal static void AskedThere(SatelliteMailItem item, Map home, Settlement town)
    {
        if (DefDatabase<SatelliteMailDef>.GetNamedSilentFail(item.data) is not { } def) return;
        var bag = new BagWaiting { def = def, town = town, home = home.Parent, townName = town.LabelCap, readyAt = Now + (long)(def.answerHours.RandomInRange * GenDate.TicksPerHour) };
        waiting.Add(bag);
        Say("PhobosRadioBag_Packing".Translate(town.LabelCap.Named("TOWN"), def.label.Named("WHAT"), ((int)(bag.readyAt - Now)).ToStringTicksToPeriod().Named("TIME")).Resolve(), town, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.mailbag-asked")) Seen.Note("radio.mailbag-asked", null, town.LabelCap + ", " + def.label);
    }

    /// <summary>The letter never got there: nothing is owed.</summary>
    internal static void AskLost(SatelliteMailItem item)
    {
        if (DefDatabase<SatelliteMailDef>.GetNamedSilentFail(item.data) is { } def) SatelliteMail.Forgive(def, item.Far);
    }

    /// <summary>The button of a caravan that stands at a town which has one ready.</summary>
    internal static IEnumerable<Gizmo> Gizmos(WorldObject place, Caravan caravan)
    {
        if (waiting.Count == 0 || place is not Settlement town || !caravan.IsPlayerControlled || CaravanVisitUtility.SettlementVisitedNow(caravan) != town) yield break;
        foreach (BagWaiting bag in waiting)
        {
            if (bag.town != town) continue;
            ThingDef look = MailEyesDefOf.PhobosRadio_Mailbag;
            var fetch = new Command_Action
            {
                defaultLabel = "PhobosRadioBag_Fetch".Translate(), defaultDesc = "PhobosRadioBag_FetchDesc".Translate(bag.def!.label.Named("WHAT")), icon = look.uiIcon, defaultIconColor = look.uiIconColor,
                action = () => Fetch(bag, town, caravan),
            };
            if (!bag.Ready) fetch.Disable("PhobosRadioBag_NotReady".Translate(((int)(bag.readyAt - Now)).ToStringTicksToPeriod().Named("TIME")).Resolve());
            yield return fetch;
        }
    }

    static void Fetch(BagWaiting each, Settlement town, Caravan caravan)
    {
        if (SatelliteMail.HomeOf(each.home) is not { } home || !waiting.Remove(each)) return;
        SatelliteMailItem item = SatelliteMail.ForBag(each.def!, home, town);
        item.marks = new List<MailPostmark> { new(town.LabelCap, town.Tile, Now) };
        Mailbag bag = Pack(item, town.LabelCap, "PhobosRadioBag_AnyHome".Translate().Resolve());
        CaravanInventoryUtility.GiveThing(caravan, bag);
        Say("PhobosRadioBag_Fetched".Translate(caravan.LabelCap.Named("CARAVAN"), bag.LabelNoCount.Named("BAG")).Resolve(), caravan, MessageTypeDefOf.TaskCompletion);
        if (Seen.Wants("radio.mailbag-packed", null, "town")) Seen.Note("radio.mailbag-packed", null, bag.LabelNoCount + ", " + town.LabelCap, "town");
    }

    static Mailbag Pack(SatelliteMailItem item, string from, string to)
    {
        var bag = (Mailbag)ThingMaker.MakeThing(MailEyesDefOf.PhobosRadio_Mailbag);
        (bag.item, bag.fromName, bag.toName) = (item, from, to);
        bags.Add(new BagOut { bag = bag, label = bag.LabelNoCount });
        return bag;
    }

    // ---- Between homes ----

    /// <summary>Packs something at a home for another, beside its station.</summary>
    public static void PackFor(SatelliteMailDef def, Map home, MapParent far, Thing? chosen)
    {
        if (Refusal(def, home, far) is { } why)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        SatelliteMailItem item = SatelliteMail.ForBag(def, home, far);
        if (chosen != null && (item.content = def.Worker.Pack(chosen, home)) == null) return;
        item.marks = new List<MailPostmark> { new(home.Parent.LabelCap, home.Tile, Now) };
        SatelliteMail.TakeTurn(def, far);
        Mailbag bag = Pack(item, home.Parent.LabelCap, far.LabelCap);
        GenPlace.TryPlaceThing(bag, RadioNet.For(home).Stations.FirstOrDefault()?.parent.InteractionCell ?? DropCellFinder.TradeDropSpot(home), home, ThingPlaceMode.Near);
        Say("PhobosRadioBag_Packed".Translate(bag.LabelNoCount.Named("BAG"), far.LabelCap.Named("PLACE")).Resolve(), far, MessageTypeDefOf.TaskCompletion, bag);
        if (Seen.Wants("radio.mailbag-packed", null, "home")) Seen.Note("radio.mailbag-packed", null, bag.LabelNoCount + ", " + home.Parent.LabelCap, "home");
    }

    /// <summary>Whether a bag still lies at the home it was packed at.</summary>
    /// <summary>Whether a bag on a map is mail between homes at all, whose button shows (Radio 0.248.1); <see cref="CanUnpack"/> says whether it can be unpacked here.</summary>
    internal static bool Addressed(Mailbag bag) => bag.item is { otherHome: not null, home: not null } && bag.Spawned;

    internal static bool CanUnpack(Mailbag bag) => bag.item is { otherHome: not null, home: { } home } && bag.Spawned && bag.Map.Parent == home;

    internal static void Unpack(Mailbag bag)
    {
        if (!CanUnpack(bag) || bag.item is not { } item) return;
        SatelliteMail.GiveBack(item);
        SatelliteMail.Forgive(item);
        Done(bag);
    }

    // ---- Once a game hour ----

    internal static void Hourly()
    {
        for (int i = waiting.Count - 1; i >= 0; i--)
        {
            BagWaiting each = waiting[i];
            if (each.town is { Destroyed: false, Faction: { } faction } && !faction.HostileTo(Faction.OfPlayer)) continue;
            waiting.RemoveAt(i);
            Say("PhobosRadioBag_TownGone".Translate(each.townName.Named("TOWN"), each.def!.label.Named("WHAT")).Resolve(), null, MessageTypeDefOf.NegativeEvent);
        }
        for (int i = bags.Count - 1; i >= 0; i--)
        {
            BagOut each = bags[i];
            if (HandCarried.Gone(each.bag) || each.bag!.item == null)
            {
                bags.RemoveAt(i);
                Say("PhobosRadioBag_Lost".Translate(each.label.Named("BAG")).Resolve(), null, MessageTypeDefOf.NegativeEvent);
                if (Seen.Wants("radio.mailbag-lost")) Seen.Note("radio.mailbag-lost", null, each.label);
            }
            else if (HandCarried.Home(each.bag) is { } at && ForHere(each.bag, at)) Open(each.bag, at);
        }
    }

    /// <summary>A town's is for any home; one from another home for the one it was packed for, or any other should that be no more.</summary>
    static bool ForHere(Mailbag bag, Map at) => bag.item is { } item
        && (item.def is not { betweenHomes: true } || (item.otherHome is { Destroyed: false } far && SatelliteMail.OwnHome(far) ? at.Parent == far : at.Parent != item.home));

    static void Open(Mailbag bag, Map at)
    {
        SatelliteMailItem item = bag.item!;
        SatelliteMailDef def = item.def!;
        string what = bag.LabelNoCount, how = def.betweenHomes ? "home" : "town";
        bag.item = null;
        Done(bag);
        item.marks.Add(new MailPostmark(at.Parent.LabelCap, at.Tile, Now, RadioMailDefOf.PhobosRadio_ByHand));
        item.At = Now;
        if (def.betweenHomes)
        {
            item.otherHome = at.Parent;
            def.Worker.Reached(item, at);
        }
        else if (item.town is { } town) SatelliteMail.Answered(item, def, at, town);
        else
        {
            Say("PhobosRadioBag_Nobody".Translate(what.Named("BAG")).Resolve(), at.Parent, MessageTypeDefOf.NeutralEvent);
            return;
        }
        RadioLog.Add(RadioLogKind.Talk, "PhobosRadioBag_Opened".Translate(what.Named("BAG"), at.Parent.LabelCap.Named("HOME")).Resolve());
        if (Seen.Wants("radio.mailbag-opened", null, how)) Seen.Note("radio.mailbag-opened", null, what + " at " + at.Parent.LabelCap, how);
    }

    static void Done(Mailbag bag)
    {
        bags.RemoveAll(each => each.bag == bag);
        if (!bag.Destroyed) bag.Destroy();
        SatelliteMail.Changed();
    }

    static void Say(string text, WorldObject? at, MessageTypeDef type, Thing? thing = null)
    {
        RadioLog.Add(RadioLogKind.Talk, text);
        Messages.Message(text, thing != null ? thing : at is { Destroyed: false } ? new LookTargets(at) : LookTargets.Invalid, type, historical: false);
        SatelliteMail.Changed();
    }

    // ---- Words ----

    internal static string BagText(Mailbag bag) => bag.item is not { } item ? "PhobosRadioBag_Empty".Translate().Resolve()
        : (item.def is { betweenHomes: true } ? "PhobosRadioBag_TextHome" : "PhobosRadioBag_TextTown").Translate(bag.fromName.Named("FROM"), bag.toName.Named("PLACE")).Resolve();

    /// <summary>One a town packs, or has ready, in a line.</summary>
    public static (string Title, string State) Row(BagWaiting each) => ("PhobosRadioBag_RowTown".Translate(each.def!.label.Named("WHAT"), each.townName.Named("TOWN")).Resolve(),
        (each.Ready ? "PhobosRadioBag_StateReady".Translate() : "PhobosRadioBag_StatePacking".Translate(((int)(each.readyAt - Now)).ToStringTicksToPeriod().Named("TIME"))).Resolve());

    /// <summary>One on its way, in a line.</summary>
    public static (string Title, string State) Row(BagOut each) => (each.label.CapitalizeFirst(), HandCarried.WhereText(each.bag));

    // ---- Testing ----

    /// <summary>For testing: a town's book and another home's are in bags at a home, the second still to be opened there. What lies there, in words.</summary>
    internal static string SomeNow(Map home)
    {
        foreach (BagWaiting each in waiting) each.readyAt = Now;
        Settlement? town = Find.WorldObjects.Settlements.Where(town => town.Faction is { IsPlayer: false, Hidden: false } faction && FactionDoctors.Talks(faction)).OrderBy(town => WorldPlaces.TilesApart(home.Tile, town.Tile)).FirstOrDefault();
        SatelliteMailDef? def = SatelliteMail.Asked.FirstOrDefault(static def => !HfMail.Fits(def.ReplyBits));
        if (town == null || def == null) return "no town could pack one";
        SatelliteMailItem item = SatelliteMail.ForBag(def, home, town);
        item.marks = new List<MailPostmark> { new(town.LabelCap, town.Tile, Now - 3 * GenDate.TicksPerDay) };
        Mailbag bag = Pack(item, town.LabelCap, "PhobosRadioBag_AnyHome".Translate().Resolve());
        GenPlace.TryPlaceThing(bag, DropCellFinder.TradeDropSpot(home), home, ThingPlaceMode.Near);
        return bag.LabelNoCount + ", opened at the next hour";
    }
}

/// <summary>The letter that asks a town to pack a mailbag: small, and answered by the bag itself.</summary>
public sealed class SatelliteMailBagAsk : SatelliteMailWorker
{
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => Mailbags.AskedThere(item, home, town);
    public override void Lost(SatelliteMailItem item) => Mailbags.AskLost(item);
}
