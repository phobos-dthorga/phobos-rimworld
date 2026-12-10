using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Crop insurance in the living economy (Radio 0.391.0; docs/development/living-economy-next.md, CI1 to CI5). Towns insure each other through their
/// faction's pool (<see cref="InsuranceRule.Towns"/>, the replay's too), and the colony's home tiles are measured as towns' are, so its own policy at a
/// credit union (<see cref="CreditUnion.CoverTurn"/>) prices from the same harvest share.
/// <para>Cost: once a game hour, one day's sample for each home whose hour it is (one a day each). The first time a home is asked for, its tile's past
/// quadrums are worked out once from the game's own temperatures (at most <see cref="EconomyFigures.insuranceHistory"/> quadrums of 15 days). Once a
/// quadrum, one pass over the towns judged and the accounts with a policy. Saved: on the economy's lines, and five numbers an account.</para>
/// </summary>
public static partial class LivingEconomy
{
    /// <summary>The key of the colony's place for a home tile: "c" and the tile's number. Measured for its harvest only; it has no output.</summary>
    public static string KeyOfColony(PlanetTile tile) => "c" + tile.tileId.ToString(CultureInfo.InvariantCulture);

    /// <summary>Whether crop insurance is on: the economy and its setting both.</summary>
    public static bool Insuring => RadioMod.Settings.livingEconomy && RadioMod.Settings.cropInsurance;

    /// <summary>The colony's place for a home tile, made the first time it is asked for with its past worked out; null with insurance off or no tile.</summary>
    public static EconomyPlace? ColonyOf(PlanetTile tile)
    {
        if (!Insuring || GameComponent_PhobosEconomy.Current is not { } store || !tile.Valid || !WorldPlaces.OnSurface(tile)) return null;
        string key = KeyOfColony(tile);
        if (store.Get(key) is { } had) return had;
        EconomyPlace place = store.Place(key);
        Past(place, tile);
        return place;
    }

    /// <summary>
    /// A home tile's past, for its cover's price on the day it is first asked for (CI1, "from the replay tool's method"): each day of the quadrums before
    /// this one since the game began, through the rule's own <see cref="EconomyQuadrum.Day"/>, in the temperatures the game gives the tile for that day.
    /// The game's daily variation is worked out from the day itself, as the replay tool does from a save; the world's conditions then are not known, so
    /// a volcanic winter long past is not in it (an approximation), nor any pollution but today's.
    /// </summary>
    static void Past(EconomyPlace place, PlanetTile tile)
    {
        EconomyFigures f = F;
        int now = GameComponent_PhobosEconomy.QuadrumNow;
        int first = (Verse.Find.TickManager.gameStartAbsTick + GenDate.TicksPerQuadrum - 1) / GenDate.TicksPerQuadrum;
        int hour = tile.tileId % GenDate.HoursPerDay;
        float pollution = Verse.Find.WorldGrid[tile]?.pollution ?? 0f;
        for (int quadrum = System.Math.Max(first, now - System.Math.Max(1, f.insuranceHistory)); quadrum < now; quadrum++)
        {
            for (int day = 0; day < EconomyRule.QuadrumDays; day++)
            {
                int abs = quadrum * GenDate.TicksPerQuadrum + day * GenDate.TicksPerDay + hour * GenDate.TicksPerHour;
                float ordinary = GenTemperature.GetTemperatureFromSeasonAtTile(abs, tile);
                place.now.Day(ordinary, ordinary + Verse.Find.World.tileTemperatures.OffsetFromDailyRandomVariation(tile, abs), f);
                place.now.blight += 1;
            }
            place.now.pollution = pollution;
            place.Harvest((int)GenDate.Quadrum((long)quadrum * GenDate.TicksPerQuadrum, 0f), f);
        }
    }

    /// <summary>The hour's sample of the colony's homes whose hour it is: one day of each, as a town's (LivingEconomy.Sample) without a town's war or forecasts.</summary>
    static void SampleHomes(int hour, int abs, float offset)
    {
        if (!Insuring) return;
        foreach (Map map in Verse.Find.Maps)
        {
            if (!map.IsPlayerHome || map.Tile.tileId % GenDate.HoursPerDay != hour || ColonyOf(map.Tile) is not { } place) continue;
            float ordinary = GenTemperature.GetTemperatureFromSeasonAtTile(abs, map.Tile);
            place.now.Day(ordinary, ordinary + Verse.Find.World.tileTemperatures.OffsetFromDailyRandomVariation(map.Tile, abs) + offset, F);
            place.now.blight += Blight();
            place.now.pollution = Verse.Find.WorldGrid[map.Tile]?.pollution ?? 0f;
        }
    }

    /// <summary>
    /// The quadrum's insurance, after the towns are judged and their spill passed, before people move (the replay's order): the towns' pools (CI5), then
    /// the colony's home tiles closed for their harvest, then the colony's policies (CI1 to CI4).
    /// </summary>
    static void Insure(GameComponent_PhobosEconomy store, Dictionary<int, Settlement> judged, EconomyFigures f, int season)
    {
        if (!Insuring) return;
        var towns = new List<InsuredTown>(judged.Count);
        foreach (Settlement town in judged.Values)
            if (store.Get(KeyOf(town)) is { } place) towns.Add(new InsuredTown(place, PeopleLeavingRule.People(place, Born(town, f)), KeyOf(town.Faction)));
        Dictionary<string, InsuranceTurn> pools = InsuranceRule.Towns(towns, store.Place, f);
        foreach (EconomyPlace colony in store.Places.Values.Where(static place => place.key.StartsWith("c")).ToList()) colony.Harvest(season, f);
        CreditUnion.CoverTurn(store.Quadrum);
        if (pools.Count > 0 && Seen.Wants("radio.crop-insurance", null, "towns"))
            Seen.Note("radio.crop-insurance", null, pools.Count + " pools", "towns", new[]
            {
                new KeyValuePair<string, double>("premiums", pools.Values.Sum(static turn => turn.Premiums)), new KeyValuePair<string, double>("paid", pools.Values.Sum(static turn => turn.Paid)),
                new KeyValuePair<string, double>("returned", pools.Values.Sum(static turn => turn.Returned)),
            });
    }
}
