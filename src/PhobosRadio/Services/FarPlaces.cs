using System;
using System.Collections.Generic;
using System.Linq;
using Outposts;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A place of the colony's with nobody of ours watching it, as its own radio would describe it: its lines, what is wrong there with a mark that stays the same while the same is
/// wrong ("" for nothing), and the mast or post whose radio says it, which is the place itself or one beside it.
/// </summary>
public sealed record FarPlaceNow(WorldObject Place, List<string> Lines, string Trouble, WorldObject Through);

/// <summary>What home knows of one far place. Saved.</summary>
public sealed class FarPlace : IExposable
{
    public WorldObject? place;
    public string name = "?";
    public PlanetTile tile = PlanetTile.Invalid;
    /// <summary>When home last heard from it, when that last made a message, and when one last told of something wrong; with a mark of what that was.</summary>
    public long heardAt, reportedAt, troubleAt;
    public string trouble = "";
    /// <summary>What it said last.</summary>
    public string words = "";
    /// <summary>Home has been told that it is silent.</summary>
    public bool missed;

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving && place is { Destroyed: true }) place = null;
        Scribe_References.Look(ref place, "PhobosPlace");
        Scribe_Values.Look(ref name, "PhobosName", "?");
        Scribe_Values.Look(ref tile, "PhobosTile", PlanetTile.Invalid);
        Scribe_Values.Look(ref heardAt, "PhobosHeardAt");
        Scribe_Values.Look(ref reportedAt, "PhobosReportedAt");
        Scribe_Values.Look(ref troubleAt, "PhobosTroubleAt");
        Scribe_Values.Look(ref trouble, "PhobosTroubleSaid", "");
        Scribe_Values.Look(ref words, "PhobosWords", "");
        Scribe_Values.Look(ref missed, "PhobosMissed");
    }
}

/// <summary>
/// Far places say how they are (Radio 0.189.0; docs/development/radio-mail.md, ML17): relay masts and posts that carry data, and the colony's other outposts, garages and (by way of a tie-in) fuel depots that have one
/// on or beside their tile. Once a day, at the first of the hours chosen for the mail, each sends home a line of figures; whether that makes a message is the player's choice under
/// <b>Who writes</b>, and until they choose only when something is wrong. One that was heard every day and falls silent is missed: one message says so, with the last it said.
/// <para>Cost: once a day, a look at each such place and one way home for it. Nothing in between.</para>
/// </summary>
public static class FarPlaces
{
    /// <summary>The days a place may be silent before home says so [authored]: rain on a microwave link is over sooner.</summary>
    const float SilentDays = 2.5f;
    /// <summary>A mast in worse order than this asks for its service [authored]: it passes calls on down to the rules' own least.</summary>
    const float PoorCondition = 0.5f;

    static readonly List<Func<IEnumerable<FarPlaceNow>>> sources = new() { Relays, Outposts };
    static List<FarPlace> places = new();
    static long askedAt;

    static long Now => Find.TickManager.TicksAbs;

    /// <summary>Adds a sort of far place: a tie-in's.</summary>
    public static void Register(Func<IEnumerable<FarPlaceNow>> source) => sources.Add(source);

    public static IReadOnlyList<FarPlace> Known => places;

    public static void Clear()
    {
        places = new List<FarPlace>();
        askedAt = 0;
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref places, "PhobosRadioFarPlaces", LookMode.Deep);
        Scribe_Values.Look(ref askedAt, "PhobosRadioFarPlacesAsked");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        places ??= new List<FarPlace>();
        places.RemoveAll(static place => place == null);
    }

    // ---- What they say ----

    static IEnumerable<FarPlaceNow> Relays()
    {
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
        {
            if (place is not (IDataRelaySite { CarriesData: true } and IMailboxSite site) || site.Node() == null) continue;
            var lines = new List<string>();
            var wrong = new List<string>();
            if (place is WorldObject_PhobosRelayMast mast && RelayMastLosses.On)
            {
                lines.Add("PhobosRadioAway_PlaceCondition".Translate(mast.Condition.ToStringPercent().Named("CONDITION")).Resolve());
                if (mast.Condition < PoorCondition) wrong.Add("worn");
            }
            else if (place is Outpost_PhobosRelayPost post) lines.Add("PhobosRadioAway_PlaceManned".Translate(post.PawnCount.Named("PEOPLE")).Resolve());
            foreach (BackboneLink link in Backbone.All)
            {
                if (!link.Has(place)) continue;
                lines.Add(UI.BackboneText.Line(link, place));
                // Rain and aiming put themselves right.
                if (!link.Up && link.State is not (BackboneState.Rain or BackboneState.Aiming)) wrong.Add("link" + link.Other(place).place?.ID);
            }
            if (Mailboxes.Line(site) is { } mail) lines.Add(mail);
            if (lines.Count == 0) lines.Add("PhobosRadioAway_PlaceWorks".Translate().Resolve());
            yield return new FarPlaceNow(place, lines, string.Join(";", wrong), place);
        }
    }

    /// <summary>The colony's other outposts with a relay beside them, a garage among them: who is there and what they are about, in the outpost's own words.</summary>
    static IEnumerable<FarPlaceNow> Outposts()
    {
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
        {
            if (place is not Outpost outpost || place is Outpost_PhobosRelayPost || place.Faction != Faction.OfPlayer || RelayBeside(place.Tile) is not { } relay) continue;
            var lines = new List<string> { "PhobosRadioAway_PlaceManned".Translate(outpost.PawnCount.Named("PEOPLE")).Resolve() };
            if (outpost.ProductionString() is { Length: > 0 } work) lines.AddRange(work.Split('\n').Where(static line => !line.NullOrEmpty()));
            yield return new FarPlaceNow(place, lines, "", relay);
        }
    }

    /// <summary>The mast or post with data gear on a tile or next to it, whose radio a place without one of its own would use; null with none.</summary>
    public static WorldObject? RelayBeside(PlanetTile tile)
    {
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
            if (place is IDataRelaySite { CarriesData: true } and IMailboxSite site && site.Node() != null && (place.Tile == tile || Find.WorldGrid.IsNeighbor(place.Tile, tile))) return place;
        return null;
    }

    // ---- Each day ----

    static int? DaysSince(long at) => at <= 0 ? null : MailReportRule.DaysBetween(at, Now, GenDate.TicksPerDay);

    internal static void Hourly()
    {
        if (HomeReports.Main is not { HasMap: true } main || MailPlaces.LocalHour(main, Now / GenDate.TicksPerHour) != HomeReports.Hour || DaysSince(askedAt) is 0) return;
        Look(main.Map, now: false);
    }

    static int Look(Map home, bool now)
    {
        // With no station at home nothing is heard, and nobody is there to miss anything.
        if (!SatelliteMail.HasStation(home)) return 0;
        askedAt = Now;
        int count = 0;
        var heard = new HashSet<FarPlace>();
        foreach (FarPlaceNow each in sources.SelectMany(static source => source()).ToList())
        {
            if (OwnPost.Straight(each.Through, home) == null && !OwnPost.Steps(each.Through, home)) continue;
            FarPlace? known = places.Find(place => place.place == each.Place);
            if (known == null) places.Add(known = new FarPlace { place = each.Place });
            heard.Add(known);
            if (Says(known, each, home, now)) count++;
        }
        foreach (FarPlace silent in places.Where(place => !heard.Contains(place)).ToList()) Silent(silent, home);
        return count;
    }

    /// <summary>A place has got through: what it says is kept, and is a message where one is due.</summary>
    static bool Says(FarPlace known, FarPlaceNow at, Map home, bool now)
    {
        string key = PhobosMail.KeyOf(at.Place);
        MailSender sender = PhobosMail.KnowOurs(key, at.Place.LabelCap, MailOften.OnlyTrouble);
        (known.name, known.tile, known.heardAt, known.words, known.missed) = (at.Place.LabelCap, at.Place.Tile, Now, string.Join("\n", at.Lines), false);
        bool wrong = at.Trouble.Length > 0;
        if (OwnPost.Unwanted(sender) || !now && !MailReportRule.Due(sender.Often, DaysSince(known.reportedAt), DaysSince(known.troubleAt), wrong, at.Trouble != known.trouble))
        {
            if (!wrong) known.trouble = "";
            return false;
        }
        (known.reportedAt, known.trouble) = (Now, at.Trouble);
        if (wrong) known.troubleAt = Now;
        PhobosMessage message = OwnPost.From(new PhobosMessage(RoadDefOf.PhobosRadio_PlaceReport, wrong ? MailGrade.Priority : MailGrade.Routine,
            (wrong ? "PhobosRadioAway_PlaceTrouble" : "PhobosRadioAway_PlaceSubject").Translate(known.name.Named("PLACE")).Resolve(), known.words) { kilobytes = OwnPost.ReportKilobytes, place = at.Place }, key, known.name);
        message.marks.Add(new MailPostmark(at.Place.LabelCap, at.Place.Tile, Now));
        if (at.Through != at.Place) message.marks.Add(new MailPostmark(at.Through.LabelCap, at.Through.Tile, Now, RadioMailDefOf.PhobosRadio_ByDataRadio));
        string kind = at.Through != at.Place ? "beside" : wrong ? "trouble" : "ordinary";
        if (Seen.Wants("radio.place-report", null, kind)) Seen.Note("radio.place-report", null, known.name + ": " + known.words, kind);
        return OwnPost.SendFrom(at.Through, message, home);
    }

    /// <summary>
    /// Nothing from a place today: once that has lasted, home says so, with what it said last. One that is no more is only forgotten: either the player took it down, or whoever
    /// destroyed it has had a letter of the game's own.
    /// </summary>
    static void Silent(FarPlace known, Map home)
    {
        if (known.place is not { Destroyed: false } place)
        {
            if (known.place is { } gone) PhobosMail.Forget(PhobosMail.KeyOf(gone));
            places.Remove(known);
            return;
        }
        if (known.missed || (Now - known.heardAt) / (float)GenDate.TicksPerDay < SilentDays) return;
        known.missed = true;
        PhobosMessage message = OwnPost.From(new PhobosMessage(RoadDefOf.PhobosRadio_PlaceReport, MailGrade.Priority, "PhobosRadioAway_PlaceSilent".Translate(known.name.Named("PLACE")).Resolve(),
            "PhobosRadioAway_PlaceSilentWords".Translate(known.name.Named("PLACE"), LastHeard.DayAndHour(known.heardAt, home.Tile).Named("TIME"), known.words.Named("WORDS")).Resolve())
            { place = place }, PhobosMail.KeyOf(place), known.name).To(home.Parent);
        message.marks.Add(new MailPostmark(known.name, known.tile, known.heardAt));
        PhobosMail.Deliver(message);
        if (Seen.Wants("radio.place-silent")) Seen.Note("radio.place-silent", null, known.name);
    }

    // ---- Testing ----

    /// <summary>For testing: every far place with a way home reports now. How many did.</summary>
    internal static int ReportNow() => HomeReports.Main is { HasMap: true } main ? Look(main.Map, now: true) : 0;
}
