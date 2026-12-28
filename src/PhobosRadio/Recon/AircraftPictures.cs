using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Recon;

/// <summary>What an aircraft's camera has taken on its way over the world map, until it is home, and whether it takes any. Saved with the colony's pictures.</summary>
public sealed class AircraftRoll : IExposable
{
    /// <summary>The aircraft, by its number in the save.</summary>
    public int aircraft;
    public bool on;
    public List<ReconPicture> aboard = new();

    public void ExposeData()
    {
        Scribe_Values.Look(ref aircraft, "PhobosReconAircraft");
        Scribe_Values.Look(ref on, "PhobosReconAircraftOn");
        Scribe_Collections.Look(ref aboard, "PhobosReconAircraftAboard", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        aboard ??= new List<ReconPicture>();
        aboard.RemoveAll(one => one == null);
    }
}

/// <summary>
/// Pictures an aircraft takes of what it passes on the world map (Radio 0.569.0; JS9 in docs/development/vehicle-f35b-signature-sensors.md): the recon satellites'
/// own pictures, read at the same desks and ageing as theirs do, but brought home in the aircraft and not sent down. It looks at one place at a time: by day
/// a picture in light, by night one in heat, sharp because it is near. Off until the player switches it on, for each picture takes a reader two hours (owner,
/// 28 Dec 2026, by card).
/// <para>What an aircraft is and whether its camera works is the vehicle part's to say; this holds the pictures. Cost: nothing while none is switched on; then a
/// walk over the world's objects at each look of an aircraft in flight.</para>
/// </summary>
public static class AircraftPictures
{
    /// <summary>The most it holds: a close look is some 200 MB, and the camera's store a few GB [authored].</summary>
    public const int Most = 12;
    /// <summary>How near she must pass, in tiles, and how long before the same place is worth another, hours [authored].</summary>
    const float BesideTiles = 1.5f, AgainHours = 12f;
    /// <summary>The least sun for a picture in light, the detail a heat picture keeps, and their sizes: the recon satellite's own figures (Recon.xml).</summary>
    const float LeastSunGlow = 0.3f, HeatShare = 0.5f;
    const double LightMegabytes = 200, HeatMegabytes = 100;

    static List<AircraftRoll> rolls = new();

    public static bool AnyOn => rolls.Exists(static roll => roll.on);
    public static bool AnyAboard => rolls.Exists(static roll => roll.aboard.Count > 0);

    static AircraftRoll? Of(Thing aircraft)
    {
        for (int i = 0; i < rolls.Count; i++)
            if (rolls[i].aircraft == aircraft.thingIDNumber) return rolls[i];
        return null;
    }

    public static bool On(Thing aircraft) => Of(aircraft) is { on: true };

    /// <summary>How many it has aboard now.</summary>
    public static int Aboard(Thing aircraft) => Of(aircraft)?.aboard.Count ?? 0;

    public static void Switch(Thing aircraft, bool on)
    {
        AircraftRoll? roll = Of(aircraft);
        if (roll == null) rolls.Add(roll = new AircraftRoll { aircraft = aircraft.thingIDNumber });
        roll.on = on;
    }

    /// <summary>Whether one aboard any aircraft shows this place by this sense, taken since then.</summary>
    internal static bool PicturedSince(PlanetTile tile, int since, ReconSense sense)
    {
        foreach (AircraftRoll roll in rolls)
            foreach (ReconPicture picture in roll.aboard)
                if (picture.tile == tile && picture.sense == sense && picture.taken >= since) return true;
        return false;
    }

    /// <summary>An aircraft with a camera that works passes over this tile: it pictures the nearest place worth one beside it. None while it is switched off, or
    /// full.</summary>
    public static void Pass(Thing aircraft, PlanetTile at)
    {
        if (Of(aircraft) is not { on: true } roll || roll.aboard.Count >= Most || !at.Valid || !WorldPlaces.OnSurface(at)) return;
        int now = Find.TickManager.TicksGame, since = now - Mathf.RoundToInt(AgainHours * GenDate.TicksPerHour);
        PlanetTile best = PlanetTile.Invalid;
        float least = BesideTiles;
        ReconSense sense = ReconSense.Light;
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
        {
            if (ReconPictures.KindOf(thing) == null || !thing.Tile.Valid || thing.Faction is { IsPlayer: true }) continue;
            float tiles = WorldPlaces.TilesApart(at, thing.Tile);
            if (tiles > least || best.Valid && tiles == least) continue;
            ReconSense by = ReconRule.Lit(GenCelestial.CelestialSunGlow(thing.Tile, Find.TickManager.TicksAbs), LeastSunGlow) ? ReconSense.Light : ReconSense.Heat;
            if (ReconPictures.PicturedSince(thing.Tile, since, by)) continue;
            (best, least, sense) = (thing.Tile, tiles, by);
        }
        if (best.Valid) Take(aircraft, roll, best, sense, least / BesideTiles, now);
    }

    static void Take(Thing aircraft, AircraftRoll roll, PlanetTile tile, ReconSense sense, double offTrack, int now)
    {
        double light = ReconRule.Light(GenCelestial.CelestialSunGlow(tile, Find.TickManager.TicksAbs), LeastSunGlow);
        var picture = new ReconPicture
        {
            id = ReconPictures.NextId(), tile = tile, taken = now, look = ReconLook.Close, sense = sense, by = aircraft.LabelShort, fromAircraft = true,
            sharpness = (float)ReconRule.Sharpness(sense, ReconLook.Close, offTrack, light, sense == ReconSense.Heat ? HeatShare : 1.0),
            down = (float)ReconRule.Bits(sense == ReconSense.Heat ? HeatMegabytes : LightMegabytes),
        };
        foreach (WorldObject thing in Find.WorldObjects.ObjectsAt(tile))
            if (ReconPictures.Record(thing) is { } seen) picture.seen.Add(seen);
        picture.place = ReconPictures.PlaceText(tile, picture.seen);
        roll.aboard.Add(picture);
        if (Seen.Wants("radio.aircraft-picture", aircraft, sense.ToString()))
            Seen.Note("radio.aircraft-picture", aircraft, picture.place, sense.ToString(), new[]
            {
                new KeyValuePair<string, double>("sharpness", picture.sharpness), new KeyValuePair<string, double>("things", picture.seen.Count),
                new KeyValuePair<string, double>("aboard", roll.aboard.Count),
            });
    }

    /// <summary>She stands on a home of the player's: what she has aboard is the home's, to be read there.</summary>
    public static void BringHome(Thing aircraft, Map home)
    {
        if (Of(aircraft) is not { aboard.Count: > 0 } roll) return;
        int brought = 0, had = roll.aboard.Count;
        foreach (ReconPicture picture in roll.aboard)
        {
            picture.home = home.Parent;
            if (ReconPictures.Home(picture)) brought++;
        }
        roll.aboard.Clear();
        Messages.Message((brought == had ? "PhobosRadioRecon_AirHome" : "PhobosRadioRecon_AirHomeLost").Translate(aircraft.LabelShort.Named("VEHICLE"), brought.Named("COUNT"),
            (had - brought).Named("LOST")).Resolve(), aircraft, MessageTypeDefOf.PositiveEvent, historical: false);
        if (Seen.Wants("radio.aircraft-picture-home", aircraft))
            Seen.Note("radio.aircraft-picture-home", aircraft, home.Parent.LabelCap, null, new[] { new KeyValuePair<string, double>("brought", brought), new KeyValuePair<string, double>("had", had) });
    }

    /// <summary>Pictures too old to matter, and switches of aircraft that hold nothing and take nothing, are forgotten.</summary>
    internal static void Forget(int before)
    {
        foreach (AircraftRoll roll in rolls) roll.aboard.RemoveAll(picture => picture.taken < before);
        rolls.RemoveAll(static roll => !roll.on && roll.aboard.Count == 0);
    }

    /// <summary>An aircraft that is destroyed takes its camera's switch and what was aboard with it (Radio 0.580.0). Nothing else told this of a
    /// loss: a roll left switched on was kept, and saved, for ever, and kept every flying aircraft's camera looking each second.</summary>
    public static void Lost(Thing aircraft) => rolls.RemoveAll(roll => roll.aircraft == aircraft.thingIDNumber);

    internal static void Clear() => rolls = new List<AircraftRoll>();

    internal static void ExposeData()
    {
        Scribe_Collections.Look(ref rolls, "PhobosReconAircraftRolls", LookMode.Deep);
        if (Scribe.mode is not (LoadSaveMode.LoadingVars or LoadSaveMode.PostLoadInit)) return;
        rolls ??= new List<AircraftRoll>();
        rolls.RemoveAll(static roll => roll == null);
    }
}
