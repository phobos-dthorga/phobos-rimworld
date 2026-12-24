using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One place in a week of HF: what each look of two hours carries best, and by which band.</summary>
public sealed class HfWeekPlace
{
    internal PlanetTile tile;
    internal readonly List<BandDef> bands = new();

    public string Name { get; internal set; } = "?";
    public double Km { get; internal set; }
    public HfCarry[] Looks { get; } = new HfCarry[AskedRule.Looks];
    public BandDef?[] Bands { get; } = new BandDef?[AskedRule.Looks];
    /// <summary>How many of its days have been worked out.</summary>
    public int Days { get; internal set; }
}

/// <summary>
/// HF openings by mail (Radio 0.191.0; docs/development/radio-mail.md, ML25): for the coming seven days, which band opens to each of a few places and when. It is the sky every
/// HF contact is weighed by (<see cref="HfService"/>), with the luck of each day, which is settled by the day, the band and the two places and so can be known before; between two
/// plain stations, as the station's own forecast has it. A solar flare is not in it: nobody knows one a week ahead.
/// <para>The letter keeps only where, from when and by which bands; the week is worked out from that while the letter lies open, and comes out the same each time.</para>
/// <para>Cost: nothing but while such a letter is open and not worked out yet: then one day of one place a frame, twelve looks for each band, about a tenth of a millisecond.</para>
/// </summary>
public sealed class HfWeek
{
    /// <summary>The most places one letter tells of [authored].</summary>
    public const int MostPlaces = 4;

    static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

    PlanetTile from;

    /// <summary>The midnight it begins at by the home's own clock, in ticks since the year nought.</summary>
    public long Start { get; private set; }
    public List<HfWeekPlace> Places { get; } = new();

    // ---- The answer ----

    /// <summary>Why a town could tell nothing of it, or nobody here could use it; or null.</summary>
    public static string? Refusal(Map home, Settlement town)
    {
        if (HfForecast.BandsOf(home).Count == 0) return "PhobosRadioAsk_OpeningsNoHf".Translate().Resolve();
        return BandsAt(town).Count == 0 ? "PhobosRadioAsk_OpeningsTownNoHf".Translate(town.LabelCap.Named("TOWN")).Resolve() : null;
    }

    static List<BandDef> BandsAt(WorldObject place) => place switch
    {
        MapParent { HasMap: true } own when SatelliteMail.OwnHome(own) => HfForecast.BandsOf(own.Map),
        Settlement town => SettlementRadios.EndOf(town)?.End.Bands.Where(static band => band.path == BandPath.Hf).ToList() ?? new List<BandDef>(),
        _ => new List<BandDef>(),
    };

    internal static void Answered(SatelliteMailItem item, Map home, Settlement town, string words)
    {
        List<BandDef> ours = HfForecast.BandsOf(home);
        // Whoever tells of it first; then who holds the colony's mail, its other homes, and the towns nearest to it.
        IEnumerable<WorldObject> others = new WorldObject[] { town }.Concat(MailPlaces.Holders).Concat(SatelliteMail.Homes(home))
            .Concat(Find.WorldObjects.Settlements.Where(static other => other.Faction is { IsPlayer: false } faction && FactionDoctors.Talks(faction))
                .OrderBy(other => WorldPlaces.TilesApart(home.Tile, other.Tile)).Take(30));
        var lines = new List<string>();
        foreach (WorldObject place in others.Where(static place => !place.Destroyed).Distinct())
        {
            if (lines.Count >= MostPlaces) break;
            if (!WorldPlaces.SameLayer(home.Tile, place.Tile) || place.Tile == home.Tile) continue;
            // A place with no set of its own (a mast that holds mail) is told of by the bands of home.
            List<BandDef> theirs = BandsAt(place), shared = theirs.Count == 0 && place is not Settlement ? ours : ours.Where(theirs.Contains).ToList();
            if (shared.Count > 0) lines.Add(place.Tile.tileId.ToString(Plain) + "," + string.Join("+", shared.Select(static band => band.defName)) + "," + place.LabelCap.Replace('\n', ' '));
        }
        PhobosMessage message = RadioMail.Brought(item, AskedDefOf.PhobosRadio_Openings, town, home.Parent, item.ReplyBits, "PhobosRadioAsk_OpeningsSubject".Translate().Resolve(), words);
        long now = Find.TickManager.TicksAbs, start = AskedRule.Midnight(now, GenDate.HourFloat(now, Find.WorldGrid.LongLatOf(home.Tile).x));
        message.data = start.ToString(Plain) + "," + home.Tile.tileId.ToString(Plain) + "\n" + string.Join("\n", lines);
        message.note = "PhobosRadioAsk_OpeningsNote".Translate(home.Parent.LabelCap.Named("HOME")).Resolve();
        PhobosMail.Deliver(message);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioAsk_OpeningsLog".Translate(town.Label.Named("TOWN")).Resolve());
    }

    // ---- Reading it ----

    /// <summary>The week a letter tells of, with nothing worked out yet; null where it cannot be read.</summary>
    public static HfWeek? Of(PhobosMessage message)
    {
        string[] lines = message.data.Split('\n');
        if (lines[0].Split(',') is not [{ } begins, { } at] || !long.TryParse(begins, NumberStyles.Integer, Plain, out long start) || !TileOf(at, out PlanetTile home)) return null;
        var week = new HfWeek { from = home, Start = start };
        foreach (string line in lines.Skip(1))
        {
            if (line.Split(',', 3) is not [{ } tile, { } bands, { } name] || !TileOf(tile, out PlanetTile there)) continue;
            var place = new HfWeekPlace { tile = there, Name = name, Km = SpacePath.Apart(home, there) * RadioRulesDef.Current.hfMetresPerWorldTile / 1000.0 };
            place.bands.AddRange(bands.Split('+').Select(DefDatabase<BandDef>.GetNamedSilentFail).Where(static band => band != null));
            week.Places.Add(place);
        }
        return week.Places.Count > 0 ? week : null;
    }

    static bool TileOf(string text, out PlanetTile tile)
    {
        PlanetLayer surface = Find.WorldGrid.Surface;
        bool read = int.TryParse(text, NumberStyles.Integer, Plain, out int id) && id >= 0 && id < surface.TilesCount;
        tile = read ? new PlanetTile(id, surface) : PlanetTile.Invalid;
        return read;
    }

    /// <summary>Test row 1323: a call by HF speech to a town a letter tells of, on the very band the letter has open for speech at this hour. Only while notes are taken.</summary>
    internal static void NoteCall(FactionDoctorLink link, Pawn caller)
    {
        if (link.Way != null || link.Direct is not { InTouch: true } direct || direct.Band.path != BandPath.Hf || RadioMorse.IsMorse(link.Mode) || !Seen.Wants("radio.hf-week-held", caller)) return;
        PlanetTile home = RemoteReach.TileOf(caller);
        long now = Find.TickManager.TicksAbs;
        foreach (PhobosMessage letter in PhobosMail.Messages)
        {
            if (letter.kind != AskedDefOf.PhobosRadio_Openings || Of(letter) is not { } week || week.from != home || now < week.Start) continue;
            long look = (now - week.Start) / (GenDate.TicksPerDay / AskedRule.Slots);
            if (look >= AskedRule.Looks || week.Places.Find(place => place.tile == link.Settlement.Tile) is not { } there) continue;
            while (there.Days * AskedRule.Slots <= look && week.Work()) { }
            if (there.Looks[look] != HfCarry.Speech || there.Bands[look] != direct.Band || !Seen.On) continue;
            Seen.Note("radio.hf-week-held", caller, link.Settlement.LabelCap + ", " + direct.Band.label, null, new[]
            {
                new KeyValuePair<string, double>("marginDb", direct.MarginDb), new KeyValuePair<string, double>("daysOn", (now - week.Start) / (double)GenDate.TicksPerDay),
            });
            return;
        }
    }

    /// <summary>Works out one more day of one place; whether there was one to do.</summary>
    public bool Work()
    {
        if (Places.Where(static place => place.Days < AskedRule.Days).OrderBy(static place => place.Days).FirstOrDefault() is not { } place) return false;
        for (int look = place.Days * AskedRule.Slots, end = look + AskedRule.Slots; look < end; look++)
        {
            double best = double.NegativeInfinity;
            foreach (BandDef band in place.bands)
            {
                (HfCarry carry, double clear) = HfForecast.CarryAt(band, from, place.tile, place.Km, AskedRule.TickOf(Start, look));
                if (carry == HfCarry.None || carry < place.Looks[look] || carry == place.Looks[look] && clear <= best) continue;
                (place.Looks[look], place.Bands[look], best) = (carry, band, clear);
            }
        }
        place.Days++;
        return true;
    }
}
