using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The man-made noise round an over-the-horizon receiver (slice 35 of the 6 Dec 2026 round; GAT12 in docs/development/frameworks-to-gather-2026-12-06.md):
/// a settlement of anyone's, the player's own homes included, on its tile or beside it makes it residential, about 20 dB noisier across HF than the quiet
/// site the HF tables were made for (<see cref="Phobos.Radio.Physics.OverHorizonRule.ResidentialNoiseDbwPerHz"/>). Anything else leaves it quiet, as
/// before; an outpost is not a settlement, so keepers on silent generators leave it quiet (the owner, 6 Dec 2026). Senders do not listen, so only
/// receivers. Worked out from the world at most once an hour for each receiver, so a town founded or razed beside it counts within the hour
/// [A: the record said worked out at founding and kept; asking the world each hour gives the same answer with nothing saved].
/// <para>Cost: nothing per tick; for each receiver once an hour, one pass over the world's settlements.</para>
/// </summary>
public static class RadarSiteNoise
{
    static readonly TickCache<int, bool> residential = new(GenDate.TicksPerHour, 64);

    /// <summary>"Over-the-horizon receivers hear towns near them", on by default.</summary>
    public static bool On => RadioMod.Settings.overHorizonTownNoise;

    /// <summary>Whether this receiver hears a town's noise now.</summary>
    public static bool Residential(WorldObject_PhobosRadarSite site) =>
        On && site.Role == RadarSiteRole.Receiver && residential.Get(site.ID, _ =>
        {
            bool town = TownBeside(site.Tile);
            if (town && Seen.Wants("radio.radar-site-town-noise", null, site.LabelCap))
                Seen.Note("radio.radar-site-town-noise", null, site.LabelCap, "residential");
            return town;
        });

    /// <summary>Whether a settlement of anyone's stands on this tile or beside it.</summary>
    public static bool TownBeside(PlanetTile tile)
    {
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (WorldPlaces.TilesApart(tile, town.Tile) < 1.5f) return true;
        return false;
    }
}
