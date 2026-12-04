using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A place whose HF path from home goes through the sky a radar listens to, and what each band does on that path.</summary>
public sealed class SkyPlace
{
    public WorldObject Place { get; }
    public string Name { get; }
    public double Km { get; }
    /// <summary>One for each of the page's bands; empty until worked out.</summary>
    public IReadOnlyList<SkyOpening> Openings { get; internal set; } = System.Array.Empty<SkyOpening>();

    public SkyPlace(WorldObject place, double km) => (Place, Name, Km) = (place, place.LabelCap, km);
}

/// <summary>The HF bands as they truly are from one home this hour, as its radars hear them. Derived, never saved.</summary>
public sealed class SkyPage
{
    public IReadOnlyList<WorldObject_PhobosRadarSite> By { get; }
    public IReadOnlyList<BandDef> Bands { get; }
    public IReadOnlyList<SkyPlace> Places { get; }
    internal long Hour { get; }
    internal bool Flare { get; }

    internal SkyPage(IReadOnlyList<WorldObject_PhobosRadarSite> by, IReadOnlyList<BandDef> bands, IReadOnlyList<SkyPlace> places, long hour, bool flare) =>
        (By, Bands, Places, Hour, Flare) = (by, bands, places, hour, flare);

    public bool Done => Places.Count == 0 || Places[Places.Count - 1].Openings.Count > 0;
}

/// <summary>
/// The HF bands as they truly are, for a home with an over-the-horizon radar on that job (Radio 0.205.0; docs/development/radio-over-the-horizon.md, OH9; the owner's card of 4 Dec 2026).
/// The HF forecast gives chances; the day's luck is drawn for each path. A radar hears its own signal come back through a stretch of sky, and so knows every path that is bent there
/// (<see cref="SkyOpeningRule.Through"/>): which bands are open on it now, for how long yet, and when the others open. What it says is asked of the very sums a call is weighed by, for two plain stations.
/// <para>It also hears which channels are clear, so what home sends and hears on such a path is better by the rules' <c>clearChannelDb</c>.</para>
/// <para>Cost: with no site, a count read for each link by the sky. With a radar on this job, one sum for each such link that begins or ends at the home. The page: nothing until it is looked at, then one
/// place a frame, some 13 hours by nine bands and about a quarter of a millisecond, and again when the hour turns.</para>
/// </summary>
public static class RadarBands
{
    static readonly TickCache<int, List<WorldObject_PhobosRadarSite>> serving = new(GenTicks.TickRareInterval, 16);
    static readonly Dictionary<int, SkyPage> pages = new();

    static OverHorizonRulesDef Rules => OverHorizonRulesDef.Current;

    public static void Forget()
    {
        serving.Empty();
        pages.Clear();
    }

    /// <summary>The receivers on this job whose picture comes to a home, where a working console reads it.</summary>
    static List<WorldObject_PhobosRadarSite> Serving(Map home) => serving.Get(home.uniqueID, _ =>
        MapComponent_PhobosRadar.For(home).OverHorizonPictures.Where(static picture => picture.Reaches && picture.Receiver.Does(RadarJob.Bands)).Select(static picture => picture.Receiver).ToList());

    /// <summary>The middle of the way between two places, where the sky bends it.</summary>
    static Vector3 Middle(PlanetTile a, PlanetTile b)
    {
        Vector3 from = Find.WorldGrid.GetTileCenter(a), to = Find.WorldGrid.GetTileCenter(b);
        return (from.normalized + to.normalized).normalized * from.magnitude;
    }

    static bool Known(List<WorldObject_PhobosRadarSite> by, PlanetTile a, PlanetTile b)
    {
        if (by.Count == 0 || a == b || !WorldPlaces.SameLayer(a, b)) return false;
        Vector3 middle = Middle(a, b);
        foreach (WorldObject_PhobosRadarSite receiver in by)
            if (WorldPlaces.SameLayer(receiver.Tile, a) && OverHorizon.LooksThrough(receiver, middle)) return true;
        return false;
    }

    // ---- What it gives a call ----

    /// <summary>How much better a link by the sky between two places is for a radar that tells one of them the clearest channel, in dB.</summary>
    public static double ClearChannelDb(PlanetTile a, PlanetTile b)
    {
        if (OverHorizon.Sites.Count == 0 || !AnyListens()) return 0.0;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || map.IsPocketMap || map.Tile != a && map.Tile != b || !Known(Serving(map), a, b)) continue;
            if (Seen.Wants("radio.radar-clear-channel")) Seen.Note("radio.radar-clear-channel", null, map.Parent.LabelCap);
            return Rules.clearChannelDb;
        }
        return 0.0;
    }

    static bool AnyListens()
    {
        foreach (WorldObject_PhobosRadarSite site in OverHorizon.Sites)
            if (site.Role == RadarSiteRole.Receiver && site.Does(RadarJob.Bands)) return true;
        return false;
    }

    // ---- What it shows ----

    /// <summary>The page for a home, or null where no radar on this job serves it. Its places are filled one by one by <see cref="Work"/>.</summary>
    public static SkyPage? Of(Map home)
    {
        if (OverHorizon.Sites.Count == 0) return null;
        List<WorldObject_PhobosRadarSite> by = Serving(home);
        if (by.Count == 0) return null;
        long hour = Find.TickManager.TicksAbs / GenDate.TicksPerHour;
        bool flare = RadioFlare.On();
        if (pages.TryGetValue(home.uniqueID, out SkyPage? page) && page.Hour == hour && page.Flare == flare && page.By.SequenceEqual(by)) return page;
        return pages[home.uniqueID] = new SkyPage(by.ToList(), HfForecast.BandsOf(home), Places(home, by), hour, flare);
    }

    /// <summary>The colony's own places first, then the towns that have HF, nearest first.</summary>
    static List<SkyPlace> Places(Map home, List<WorldObject_PhobosRadarSite> by)
    {
        IEnumerable<WorldObject> own = Find.Maps.Where(map => map != home && map.IsPlayerHome && !map.IsPocketMap && HfForecast.BandsOf(map).Count > 0).Select(static map => (WorldObject)map.Parent)
            .Concat(Find.WorldObjects.Caravans.Where(static caravan => caravan.IsPlayerControlled && CaravanRadios.Ends(caravan, atRest: true).Any(static node => node.End.Bands.Any(static band => band.path == BandPath.Hf))));
        IEnumerable<WorldObject> towns = Find.WorldObjects.Settlements.Where(static town => town.Faction is { IsPlayer: false } faction && FactionDoctors.Talks(faction) && SettlementRadios.HasHf(town));
        return own.Concat(towns).Where(place => Known(by, home.Tile, place.Tile))
            .Select(place => new SkyPlace(place, WorldPlaces.TilesApart(home.Tile, place.Tile) * RadioRulesDef.Current.hfMetresPerWorldTile / 1000.0))
            .OrderByDescending(static place => place.Place.Faction == Faction.OfPlayer).ThenBy(static place => place.Km).Take(Rules.bandsMostPlaces).ToList();
    }

    /// <summary>Works out one more place of a page; false once all are there.</summary>
    public static bool Work(Map home, SkyPage page)
    {
        foreach (SkyPlace place in page.Places)
        {
            if (place.Openings.Count > 0 || page.Bands.Count == 0) continue;
            place.Openings = page.Bands.Select(band => Opening(band, home.Tile, place)).ToList();
            return true;
        }
        return false;
    }

    static SkyOpening Opening(BandDef band, PlanetTile home, SkyPlace place)
    {
        PlanetTile there = place.Place.Tile;
        if (!there.Valid) return default;
        var hours = new HfCarry[Rules.bandsHoursAhead + 1];
        hours[0] = HfForecast.CarryNow(band, home, there, place.Km);
        for (int hour = 1; hour < hours.Length; hour++)
            hours[hour] = HfForecast.CarryAt(band, home, there, place.Km, Find.TickManager.TicksAbs + (long)hour * GenDate.TicksPerHour).Carry;
        return SkyOpeningRule.Of(hours);
    }
}
