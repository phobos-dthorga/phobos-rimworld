using Phobos.Framework.WorldMap;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Two code books alike (ML28): who has them, and where the one that travels is. Saved.</summary>
public sealed class CodePair : IExposable
{
    public int id;
    public MapParent? home;
    /// <summary>Whose the other book is: a town, or another home of the colony's. Null for one that is carried on the road.</summary>
    public MapParent? far;
    public string homeName = "?", farName = "?";
    public bool road;
    /// <summary>The book that travels, until it is where it is for.</summary>
    public CodeBook? book;
    /// <summary>Both ends have theirs. One for the road works for as long as it is carried.</summary>
    public bool inUse;
    public long since;

    public bool Joins(WorldObject? a, WorldObject? b) => far != null && (a == home && b == far || a == far && b == home);

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            if (home is { Destroyed: true }) home = null;
            if (far is { Destroyed: true }) far = null;
            if (book is { Destroyed: true }) book = null;
        }
        Scribe_Values.Look(ref id, "PhobosCodeId");
        Scribe_References.Look(ref home, "PhobosCodeHomePlace");
        Scribe_References.Look(ref far, "PhobosCodeFarPlace");
        Scribe_Values.Look(ref homeName, "PhobosCodeHomeName", "?");
        Scribe_Values.Look(ref farName, "PhobosCodeFarName", "?");
        Scribe_Values.Look(ref road, "PhobosCodeForRoad");
        Scribe_References.Look(ref book, "PhobosCodeBookOut");
        Scribe_Values.Look(ref inUse, "PhobosCodeInUse");
        Scribe_Values.Look(ref since, "PhobosCodeSince");
    }
}

/// <summary>
/// Code books (Radio 0.197.0; docs/development/radio-mail.md, ML28): somebody writes two alike at a station's desk, and one of them is taken to whoever is to read the colony's
/// letters: by a caravan, or as a gift, since what went by radio anybody could have copied. From then on all mail between the two is sealed: whoever hears it on the way cannot
/// read it, and a town that has one never sends a letter without (<see cref="WorldMeetings"/>). One may also go on the road, and works for as long as a caravan of ours carries it;
/// any home of the colony's can read what they write [simplification]. A book lost on its way seals nothing.
/// <para>Cost: once a game hour, a look at each pair. A lookup in the same short list when a letter is written.</para>
/// </summary>
public static class CodeBooks
{
    /// <summary>What it is worth to a town that somebody trusts it with one [authored]; once for each.</summary>
    const int Goodwill = 4;
    /// <summary>The most towns that are listed to write one for, the nearest first.</summary>
    const int MostTowns = 24;

    static List<CodePair> pairs = new();
    static HashSet<int> thanked = new();
    static int nextId = 1;

    public static IReadOnlyList<CodePair> All => pairs;

    public static void Clear()
    {
        pairs = new List<CodePair>();
        thanked = new HashSet<int>();
        nextId = 1;
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref pairs, "PhobosRadioCodePairs", LookMode.Deep);
        Scribe_Collections.Look(ref thanked, "PhobosRadioCodeThanked", LookMode.Value);
        Scribe_Values.Look(ref nextId, "PhobosRadioCodeNextId", 1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        pairs ??= new List<CodePair>();
        thanked ??= new HashSet<int>();
        pairs.RemoveAll(static pair => pair == null);
    }

    // ---- What is sealed ----

    /// <summary>Whether what one of two places writes to the other is sealed now.</summary>
    public static bool Between(WorldObject? a, WorldObject? b)
    {
        foreach (CodePair pair in pairs)
            if (pair.inUse && pair.Joins(a, b)) return true;
        return false;
    }

    /// <summary>Whether a caravan or an aircraft carries a book for the road.</summary>
    public static bool OnRoad(WorldObject at)
    {
        foreach (CodePair pair in pairs)
            if (pair.road && HandCarried.Carrier(pair.book) == at) return true;
        return false;
    }

    // ---- Writing one ----

    /// <summary>Whoever a home could write one for, with why not: its other homes, and the towns its mail goes to.</summary>
    public static IEnumerable<(MapParent Place, string? Refusal)> Places(Map home)
    {
        foreach (MapParent other in SatelliteMail.Homes(home)) yield return (other, Refusal(home, other));
        foreach (Settlement town in SatelliteMail.Towns(home, small: true).OrderBy(town => SpacePath.Apart(home.Tile, town.Tile)).Take(MostTowns)) yield return (town, Refusal(home, town));
    }

    static string? Refusal(Map home, MapParent far) => pairs.Find(pair => pair.Joins(home.Parent, far)) is not { } pair ? null
        : (pair.inUse ? "PhobosRadioSeal_HasOne" : "PhobosRadioSeal_OneWritten").Translate(far.LabelCap.Named("PLACE")).Resolve();

    /// <summary>Under which name unfinished work on one is kept.</summary>
    internal static string Key(Map home, MapParent? far) => "codes|" + home.Parent.ID + "|" + (far?.ID.ToString() ?? "road");

    /// <summary>They are written: the one that travels, to be put down at the desk. Null where the place is no more, or has one by now.</summary>
    internal static CodeBook? Written(Map home, MapParent? far, bool road)
    {
        if (!road && (far is not { Destroyed: false } || Refusal(home, far) != null)) return null;
        var pair = new CodePair { id = nextId++, home = home.Parent, homeName = home.Parent.LabelCap, far = road ? null : far, farName = far?.LabelCap ?? "", road = road, inUse = road, since = Find.TickManager.TicksAbs };
        pair.book = (CodeBook)ThingMaker.MakeThing(MailEyesDefOf.PhobosRadio_CodeBook);
        (pair.book.pair, pair.book.homeName, pair.book.farName, pair.book.road) = (pair.id, pair.homeName, pair.farName, road);
        pair.book.Name();
        pairs.Add(pair);
        return pair.book;
    }

    // ---- Once a game hour ----

    internal static void Hourly()
    {
        for (int i = pairs.Count - 1; i >= 0; i--)
        {
            CodePair pair = pairs[i];
            // A home that has flown on takes its papers along.
            if (pair.home is not { Destroyed: false }) pair.home = SatelliteMail.HomeOf(null, pair.far)?.Parent;
            if (pair.home == null || !pair.road && Over(pair)) pairs.RemoveAt(i);
            else if ((pair.road || !pair.inUse) && HandCarried.Gone(pair.book))
            {
                pairs.RemoveAt(i);
                Say((pair.road ? "PhobosRadioSeal_LostRoad" : "PhobosRadioSeal_Lost").Translate(pair.farName.Named("PLACE")).Resolve(), pair.home, MessageTypeDefOf.NegativeEvent);
                if (Seen.Wants("radio.code-lost")) Seen.Note("radio.code-lost", null, pair.homeName + " and " + pair.farName);
            }
            else if (!pair.road && !pair.inUse && HandCarried.Home(pair.book) is { } at && at.Parent == pair.far) InUse(pair, "home");
        }
    }

    /// <summary>Whoever had the other one is no more, or no friend: nothing is said of a book nobody misses.</summary>
    static bool Over(CodePair pair)
    {
        if (pair.far is { Destroyed: false } far && (far is not Settlement { Faction: { IsPlayer: false } faction } || !faction.HostileTo(Faction.OfPlayer))) return false;
        if (pair.inUse) Say("PhobosRadioSeal_Over".Translate(pair.farName.Named("PLACE")).Resolve(), pair.home, MessageTypeDefOf.NeutralEvent);
        return true;
    }

    static void InUse(CodePair pair, string how)
    {
        CodeBook? book = pair.book;
        (pair.book, pair.inUse, pair.since) = (null, true, Find.TickManager.TicksAbs);
        if (book is { Destroyed: false }) book.Destroy();
        string text = "PhobosRadioSeal_InUse".Translate(pair.farName.Named("PLACE"), pair.homeName.Named("HOME")).Resolve();
        if (pair.far is Settlement { Faction: { IsPlayer: false } faction } town && thanked.Add(town.ID))
        {
            WorldPost.Goodwill(faction, Goodwill);
            text += " " + "PhobosRadioSeal_Trust".Translate(faction.Name.Named("FACTION"), Goodwill.ToStringWithSign().Named("GOODWILL")).Resolve();
        }
        Say(text, pair.far, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.code-in-use", null, how)) Seen.Note("radio.code-in-use", null, pair.homeName + " and " + pair.farName, how);
    }

    static void Say(string text, WorldObject? at, MessageTypeDef type)
    {
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        Messages.Message(text, at is { Destroyed: false } ? new GlobalTargetInfo(at) : GlobalTargetInfo.Invalid, type, historical: false);
        SatelliteMail.Changed();
    }

    // ---- By hand ----

    static CodePair? Of(Thing thing, Settlement town) => thing is CodeBook book ? pairs.Find(pair => pair.book == book && pair.far == town && !pair.inUse) : null;

    /// <summary>The button of a caravan that stands at a town it carries a book for.</summary>
    internal static IEnumerable<Gizmo> Gizmos(WorldObject place, Caravan caravan)
    {
        if (pairs.Count == 0 || place is not Settlement town || !caravan.IsPlayerControlled || CaravanVisitUtility.SettlementVisitedNow(caravan) != town) yield break;
        foreach (Thing thing in CaravanInventoryUtility.AllInventoryItems(caravan))
        {
            if (Of(thing, town) is not { } pair) continue;
            yield return new Command_Action
            {
                defaultLabel = "PhobosRadioSeal_HandOver".Translate(),
                defaultDesc = "PhobosRadioSeal_HandOverDesc".Translate(pair.farName.Named("PLACE"), pair.homeName.Named("HOME"), Goodwill.ToStringWithSign().Named("GOODWILL")),
                icon = thing.def.uiIcon, defaultIconColor = thing.def.uiIconColor,
                action = () => InUse(pair, "caravan"),
            };
        }
    }

    /// <summary>A gift that reaches a town, with its book in it.</summary>
    internal static void FromGift(List<ActiveTransporterInfo> pods, Settlement town)
    {
        if (pairs.Count == 0 || town == null || pods == null) return;
        foreach (CodePair pair in pods.SelectMany(static pod => pod.innerContainer).Select(thing => Of(thing, town)).OfType<CodePair>().ToList()) InUse(pair, "gift");
    }

    // ---- Words ----

    internal static string BookText(CodeBook book) => pairs.Find(pair => pair.book == book) is not { } pair ? "PhobosRadioSeal_BookOld".Translate().Resolve()
        : pair.road ? "PhobosRadioSeal_BookRoadText".Translate().Resolve() : "PhobosRadioSeal_BookText".Translate(pair.farName.Named("PLACE"), pair.homeName.Named("HOME")).Resolve();

    /// <summary>One pair in a line: whose it is, and whether it is in use or where its book is.</summary>
    public static (string Title, string State) Row(CodePair pair) =>
        (pair.road ? "PhobosRadioSeal_RowRoad".Translate(pair.homeName.Named("HOME")).Resolve() : "PhobosRadioSeal_Row".Translate(pair.homeName.Named("HOME"), pair.farName.Named("PLACE")).Resolve(),
            pair.road ? HandCarried.Carrier(pair.book) is { } carrier ? "PhobosRadioSeal_StateCarried".Translate(carrier.LabelCap.Named("CARRIER")).Resolve()
                    : "PhobosRadioSeal_StateLies".Translate(HandCarried.WhereText(pair.book).Named("WHERE")).Resolve()
                : pair.inUse ? "PhobosRadioSeal_StateInUse".Translate().Resolve() : "PhobosRadioSeal_StateOnWay".Translate(HandCarried.WhereText(pair.book).Named("WHERE")).Resolve());

    /// <summary>The player has done with one: the book, if there still is one, is waste paper.</summary>
    public static void GiveUp(CodePair pair)
    {
        if (!pairs.Remove(pair)) return;
        if (pair.book is { Destroyed: false } book) book.Destroy();
        SatelliteMail.Changed();
    }

    // ---- Testing ----

    /// <summary>For testing: a home has one with every other home, and with the towns nearest it. With whom.</summary>
    internal static string SomeNow(Map home)
    {
        var with = new List<string>();
        foreach ((MapParent place, string? why) in Places(home).Take(5).ToList())
        {
            if (why == null) Written(home, place, road: false);
            if (pairs.Find(pair => pair.Joins(home.Parent, place)) is not { } made) continue;
            if (!made.inUse) InUse(made, "testing");
            with.Add(made.farName);
        }
        return with.Count == 0 ? "nobody the mail goes to" : string.Join(", ", with);
    }
}
