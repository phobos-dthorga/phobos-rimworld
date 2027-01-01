using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What the colony's own people, vehicles and places write, and how it is read at home (Radio 0.189.0; docs/development/radio-mail.md, slice 3).
/// Every message here was carried by something: the radio that got home, a place that held it, or somebody's hands.
/// <para>Cost: one message made for each that comes.</para>
/// </summary>
public static class OwnPost
{
    /// <summary>What is reckoned for what they write before it is written [authored]: a page, and a few lines of figures. Written, it weighs its words (<see cref="PhobosMessage.Weigh"/>).</summary>
    public const float LetterKilobytes = 2f, ReportKilobytes = 1f;

    static long Now => Find.TickManager.TicksAbs;

    /// <summary>A message from one of our own, with our own sign on its stamp. Our own are never strangers (Radio 0.255.0, PG14), though one the player has blocked stays blocked.</summary>
    public static PhobosMessage From(PhobosMessage message, string key, string name)
    {
        (message.sender, message.from, message.fromWhere) = (key, name, "PhobosRadioAway_Ours".Translate().Resolve());
        (message.stamp, message.stampColour) = (Faction.OfPlayer.def, Faction.OfPlayer.Color);
        // Radio 0.635.0 (files-and-sizes.md, DF5): what is written is as big as its words. One with no size is written and read at home, and nothing carries it.
        if (message.kilobytes > 0f) message.Weigh();
        if (PhobosMail.SenderOf(key) is { blocked: true } or { known: true }) return message;
        PhobosMail.Know(key, name);
        if (Seen.Wants("radio.own-known", null)) Seen.Note("radio.own-known", null, name);
        return message;
    }

    /// <summary>It has come to a home, its postmarks on it. What it does to whoever reads it happens whether or not the player keeps it.</summary>
    internal static void Deliver(PhobosMessage message, Map home)
    {
        message.To(home.Parent);
        // Radio 0.225.0: from one of two people who write to each other: what becomes of it is their own kind's to say.
        if (RadioCarrier.Delivered(message, home)) return;
        // Radio 0.304.0 (MA54): a round letter on its way round gains a line here and goes on.
        if (RoundLetters.PassOn(message, home)) return;
        if (message.kind == RoadDefOf.PhobosRadio_LetterHome) RoadLetters.Read(message, home);
        // Radio 0.301.0 (MA47): news of a life, read by those it was written for.
        if (message.kind == LifeNewsDefOf.PhobosRadio_LifeNews) LifeNews.Read(message, home);
        // Radio 0.196.0: what the world has written, with what it brings.
        WorldPost.Came(message, home);
        if (!PhobosMail.Deliver(message)) WorldPost.Unread(message);
        // Radio 0.313.0 (MA53): a list of what is coming is read out, and hope rises there.
        Coming.Read(message);
        if (Seen.Wants("radio.own-post", null, message.kind?.defName))
            Seen.Note("radio.own-post", null, message.from + ", " + message.subject + ": " + MailRoutes.Text(message.marks), message.kind?.defName,
                new[] { new KeyValuePair<string, double>("hours", message.marks.Count == 0 ? 0 : (Now - message.marks[0].at) / (double)GenDate.TicksPerHour) });
    }

    /// <summary>The same by a way that takes no time worth telling: the places it passed, and home.</summary>
    internal static void Deliver(PhobosMessage message, Map home, PhobosMailWayDef way, IEnumerable<(string Name, PlanetTile Tile)> passed)
    {
        foreach ((string name, PlanetTile tile) in passed) message.marks.Add(new MailPostmark(name, tile, Now, way));
        message.marks.Add(new MailPostmark(home.Parent.LabelCap, home.Tile, Now, way));
        Deliver(message, home);
    }

    /// <summary>
    /// Sends what a place of ours has written home: at once by microwave, data radio or a power line, else by steps where the place passes the colony's mail on. False where nothing takes it now.
    /// </summary>
    internal static bool SendFrom(WorldObject place, PhobosMessage message, Map home)
    {
        if (Straight(place, home) is { } way)
        {
            Deliver(message, home, way, Enumerable.Empty<(string, PlanetTile)>());
            return true;
        }
        if (!Steps(place, home)) return false;
        SatelliteMail.LeaveAt(message, place, home);
        return true;
    }

    /// <summary>Whether a place keeps the colony's mail, and something would take a letter home from there.</summary>
    internal static bool Steps(WorldObject place, Map home) =>
        MailPlaces.Holders.Contains(place) && MailPlaces.Passes(place) && MailSteps.Due(place, home.Parent, ReportKilobytes * 8000.0).At != null;

    /// <summary>The way that joins a place of ours to a home at any moment, or null.</summary>
    internal static PhobosMailWayDef? Straight(WorldObject place, Map home) => !SatelliteMail.HasStation(home) ? null
        : Backbone.Fastest(place, home.Parent) is { Worth: > 0 } ? RadioMailDefOf.PhobosRadio_ByMicrowave
        : DataWays.SpeedBetween(place, home.Parent) > 0 ? RadioMailDefOf.PhobosRadio_ByDataRadio
        : WireWays.SpeedBetween(place, home.Parent) > 0 ? RadioMailDefOf.PhobosRadio_ByWire : null;

    /// <summary>Whether what one of them sends is thrown away unread: then nobody sits down to write it.</summary>
    internal static bool Unwanted(MailSender sender) => sender.blocked || sender.Telling == MailTelling.Off;
}
