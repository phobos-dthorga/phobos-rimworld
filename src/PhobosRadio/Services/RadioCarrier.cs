using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Mail;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Letters between two people who write to each other, carried as any mail is (Radio 0.225.0; docs/development/radio-care-mail.md, CL9): between two homes of the colony, and to and from
/// somebody out in the world by way of their own town, or of another that talks to both. It knows nothing of what is in them, so it serves every kind of correspondence there is.
/// <para>Cost: nothing but when a letter is handed over. Then the few towns that could take it are asked, the nearest to whoever it is for first.</para>
/// </summary>
public sealed class RadioCarrier : IMailCarrier
{
    /// <summary>How many towns are asked about for one letter.</summary>
    const int MostTowns = 3;
    const string Mark = "pair:";

    public int Order => 100;

    internal static string DataOf(PhobosCorrespondence pair) => Mark + pair.id;

    /// <summary>The home of the colony's somebody is at now, or null.</summary>
    internal static Map? HomeOf(Pawn? pawn) => pawn?.MapHeld is { IsPlayerHome: true } home ? home : null;

    public bool Serves(PhobosCorrespondence pair) => pair is { ours: not null, other: not null } && (!pair.BothOurs || HomeOf(pair.ours) is not { } home || HomeOf(pair.other) != home);

    // ---- By way of which town ----

    /// <summary>The towns a letter could go by, the likeliest first: their own while it talks to the colony, else the nearest to them whose people are at war with neither.</summary>
    internal static List<Settlement> Through(Pawn far, WorldObject? place, Map home)
    {
        if (far.Faction is not { } theirs) return new List<Settlement>();
        PlanetTile from = place is { Destroyed: false } ? place.Tile : home.Tile;
        return Find.WorldObjects.Settlements.Where(town => town.Faction is { IsPlayer: false } faction && SpacePath.InView(town.Tile, home.Tile) && MailPlaces.Passes(town) && (faction == theirs || !faction.HostileTo(theirs)))
            .OrderByDescending(town => town == place).ThenBy(town => SpacePath.Apart(from, town.Tile)).Take(MostTowns).ToList();
    }

    /// <summary>The first of them that would take a letter now, or null with why the first would not.</summary>
    static Settlement? By(PhobosCorrespondence pair, Map home, bool fromOurs, float kilobytes, out string? why)
    {
        why = null;
        foreach (Settlement town in Through(pair.other!, pair.place, home))
        {
            string? no = fromOurs ? SatelliteMail.SizedRefusal(PenDefOf.PhobosRadio_PenLetter, home, town, kilobytes, 0f)
                : WorldPost.Takes(town, home, kilobytes) ? null : "PhobosRadioPen_NothingHome".Translate(town.LabelCap.Named("TOWN")).Resolve();
            if (no == null) return town;
            why ??= no;
        }
        why ??= "PhobosRadioPen_NobodyBetween".Translate(pair.otherName.Named("OTHER")).Resolve();
        return null;
    }

    // ---- Carrying ----

    static bool IsPairs(SatelliteMailItem item) => item.def == PenDefOf.PhobosRadio_PenLetter || item.letter?.data.StartsWith(Mark, StringComparison.Ordinal) == true;

    /// <summary>How many such letters from a home, or to it, are under way.</summary>
    internal static int UnderWay(Map home)
    {
        int count = 0;
        foreach (SatelliteMailItem item in SatelliteMail.Items)
            if (IsPairs(item) && (item.home == home.Parent || item.otherHome == home.Parent)) count++;
        return count;
    }

    public string? Refusal(PhobosCorrespondence pair, bool fromOurs, float kilobytes)
    {
        if (HomeOf(pair.ours) is not { } home) return "PhobosRadioPen_Away".Translate((pair.ours?.LabelShortCap ?? "?").Named("OURS")).Resolve();
        if (UnderWay(home) >= PenPalRule.MostUnderWay * 2) return "PhobosRadioPen_Enough".Translate().Resolve();
        if (!pair.BothOurs)
        {
            By(pair, home, fromOurs, kilobytes, out string? why);
            return why;
        }
        if (HomeOf(pair.other) is not { } there) return "PhobosRadioPen_Away".Translate(pair.otherName.Named("OURS")).Resolve();
        if (!SatelliteMail.HasStation(home) || !SatelliteMail.HasStation(there)) return "PhobosRadioPen_NoStation".Translate().Resolve();
        (Map from, Map to) = fromOurs ? (home, there) : (there, home);
        return SatelliteMail.Estimate(RoadDefOf.PhobosRadio_OwnPost, from, to.Parent, kilobytes, 0f) != null ? null : "PhobosRadioPen_NothingThere".Translate(to.Parent.LabelCap.Named("PLACE")).Resolve();
    }

    public bool Take(PhobosCorrespondence pair, PhobosMessage letter, bool fromOurs)
    {
        if (HomeOf(pair.ours) is not { } home) return false;
        letter.data = DataOf(pair);
        // What it is known by at the other end, and by the player's choices about whoever wrote it.
        letter.sender = WorldPost.KeyOf(fromOurs ? pair.OursPerson : pair.OtherPerson);
        if (pair.BothOurs)
        {
            if (HomeOf(pair.other) is not { } there) return false;
            SatelliteMail.SendReport(letter, fromOurs ? home : there, (fromOurs ? there : home).Parent);
            return true;
        }
        if (By(pair, home, fromOurs, letter.kilobytes, out _) is not { } town) return false;
        if (fromOurs)
        {
            if (SatelliteMail.SendSized(PenDefOf.PhobosRadio_PenLetter, home, town, letter.kilobytes, 0f) is not { } item) return false;
            item.data = letter.data;
            return true;
        }
        letter.isSealed = CodeBooks.Between(town, home.Parent);
        if (pair.place is { Destroyed: false } place && place != town) letter.marks.Add(new MailPostmark(place.LabelCap, place.Tile, Find.TickManager.TicksAbs));
        WorldPost.HandIn(letter, town, home);
        return true;
    }

    // ---- There ----

    static int? IdOf(string data) => data.StartsWith(Mark, StringComparison.Ordinal) && int.TryParse(data.Substring(Mark.Length), out int id) ? id : null;

    /// <summary>Something has come to a home: whether it was such a letter, and somebody is there to deal with it.</summary>
    internal static bool Delivered(PhobosMessage message, Map home) =>
        IdOf(message.data) is { } id && Correspondences.WithId(id) is { } pair && (pair.ours != null || pair.OursPerson >= 0) && Correspondences.Arrived(id, message, message.sender == WorldPost.KeyOf(pair.OursPerson), home);

    /// <summary>One of the colony's own letters has reached the town it was sent to.</summary>
    internal static void Reached(SatelliteMailItem item)
    {
        if (IdOf(item.data) is { } id) Correspondences.Arrived(id, null, true, null);
    }

    internal static void Lost(SatelliteMailItem item)
    {
        if (IdOf(item.data) is { } id) Correspondences.Lost(id, true);
    }

    /// <summary>What the mail window's button needs: the two a message is between, while they still write.</summary>
    public static PhobosCorrespondence? PairOf(PhobosMessage message) => IdOf(message.data) is { } id ? Correspondences.WithId(id) : null;
}

/// <summary>A letter from one of the colony's to somebody out in the world: it is there when it is there, and what comes back comes by itself.</summary>
public sealed class SatelliteMailPenLetter : SatelliteMailWorker
{
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => RadioCarrier.Reached(item);
    public override void Lost(SatelliteMailItem item) => RadioCarrier.Lost(item);
}
