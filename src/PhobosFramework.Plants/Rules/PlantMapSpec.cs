using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

// What a plant shows on the map while it works, as plain data (Framework 0.432.0; docs/development/building-systems.md, BS11). Every place is in the pixels of the
// building's own picture from its top left, as the window's are in those of its painting.

/// <summary>What is drawn on a building of a works.</summary>
public enum MapLookKind
{
    /// <summary>How full a vessel is, as a bar from left to right behind a clear window in the building's picture, in the colour of its gas.</summary>
    Gauge,
    /// <summary>An opening that glows as hot as its vessel is, and sheds that glow on what is round it. With a device and a colour and no vessel, a light of that colour as its device works (Framework 0.1067.0).</summary>
    Glow,
    /// <summary>Smoke from a flue while a device works: thick and dark while the vessel it names is cold, thin and pale once it is hot.</summary>
    Smoke,
    /// <summary>White steam while a device works.</summary>
    Steam,
    /// <summary>A fan that turns while a device works.</summary>
    Fan,
    /// <summary>Frost on what is below freezing.</summary>
    Frost,
    /// <summary>A painted heap that rises in its box as its vessel fills. Its picture is as large as the building's, with the heap at its full height in the box.</summary>
    Heap,
}

public class MapLook
{
    public MapLookKind kind;
    public ViewBox box = new();
    /// <summary>The vessel it shows.</summary>
    public string vessel = "";
    /// <summary>The device whose work moves it. On a glow (Framework 0.1053.0), it glows only while that device works: iron running from a furnace somebody has tapped.</summary>
    public string device = "";
    /// <summary>A heap's texture.</summary>
    public string picture = "";
    /// <summary>Smoke and steam: puffs a game hour at full work.</summary>
    public double puffs = 100;
    /// <summary>Smoke and steam: how far it stands above the building's top at full work, in metres, for whoever sees it from far (Framework 0.1021.0, HM421). Authored [A].</summary>
    public double riseMetres = 25;
    /// <summary>
    /// A gauge's colour, as "(r, g, b)" from 0 to 255, where its vessel holds no good of our pipes (Framework 0.744.0, TF5): asphalt's own black would not show
    /// against an empty gauge. None, and it takes the colour of what the vessel holds most of. Also the colour of a glow that no heat makes (Framework 0.1067.0), as a discharge in a gas.
    /// </summary>
    public string colour = "";
    /// <summary>The upgrade that must be fitted for it to show, and the one that must not be, by their defNames.</summary>
    public string with = "", without = "";

    /// <summary>Whether it is a light no heat makes: a glow of its own colour that follows its device alone.</summary>
    public bool Cold => kind == MapLookKind.Glow && vessel == "";

    /// <summary>
    /// How far its smoke or steam stands above the building's top now, in metres (Framework 0.1021.0): by the device's work, and for smoke by its fire. A
    /// well-kept hot fire burns its own smoke and shows half as much as a cold one [A].
    /// </summary>
    public double Rise(PlantRun run)
    {
        if (kind is not (MapLookKind.Smoke or MapLookKind.Steam)) return 0;
        double fire = kind == MapLookKind.Smoke && vessel != "" ? Math.Clamp(PlantScene.Glow(run.VesselOf(vessel).Kelvin) * HotFire, 0, 1) : 0;
        return riseMetres * Shown(run) * (1 - CleanShare * fire);
    }

    /// <summary>Authored: how much of its smoke a hot fire burns, and how a fire's glow counts toward a hot one (as its smoke's colour does on the map).</summary>
    const double CleanShare = 0.5, HotFire = 1.6;
    /// <summary>Authored: a runner glows as bright as it can from a quarter of its most.</summary>
    const double FullGlowFrom = 4;

    /// <summary>How much of it there is to see now, 0 to 1.</summary>
    public double Shown(PlantRun run) => kind switch
    {
        MapLookKind.Gauge or MapLookKind.Heap => Math.Clamp(PlantReading.Full(run.VesselOf(vessel)), 0, 1),
        MapLookKind.Glow when !Cold => PlantScene.Glow(run.VesselOf(vessel).Kelvin) * (device == "" ? 1 : Math.Clamp(run.Duty(run.Busiest(device)) * FullGlowFrom, 0, 1)),
        MapLookKind.Frost => PlantScene.Frosted(run.VesselOf(vessel).Kelvin),
        _ => Math.Clamp(run.Duty(run.Busiest(device)), 0, 1),
    };
}

public class PlantMapSpec
{
    /// <summary>The size of the building's picture.</summary>
    public double width = 512, height = 512;
    public List<MapLook> looks = new();
    /// <summary>
    /// For one plant on buildings of several lengths (Framework 0.1050.0, a rotary kiln): the cells the picture above is long. On a shorter building each look keeps its
    /// distance from the nearer end, so the chimney stays over the cold end. 0, for a building always as long as its picture.
    /// </summary>
    public double wholeCells;
    /// <summary>
    /// Whether its smoke hangs about at home with no stack to lift it (Framework 0.1046.0, HM414), and counts for the land round about: for a new unit or a large one.
    /// A stack serves any unit that smokes, this or not.
    /// </summary>
    public bool smoky;

    /// <summary>The puffs of smoke an hour it makes now, each fire by its work.</summary>
    public double SmokePuffs(PlantRun run, Predicate<MapLook> fitted)
    {
        double puffs = 0;
        foreach (MapLook look in looks) if (look.kind == MapLookKind.Smoke && fitted(look)) puffs += look.puffs * look.Shown(run);
        return puffs;
    }

    /// <summary>Whether it glows enough to light the ground round it.</summary>
    public bool Shines(PlantRun run)
    {
        foreach (MapLook look in looks)
        {
            if (look.kind == MapLookKind.Glow && look.Shown(run) >= ShinesFrom) return true;
        }
        return false;
    }

    /// <summary>Authored: about 520 °C, a dull red.</summary>
    const double ShinesFrom = 0.18;

    /// <summary>What is wrong with it, in words for whoever wrote it.</summary>
    public List<string> Problems(PlantSpec plant)
    {
        var problems = new List<string>();
        if (wholeCells < 0) problems.Add("the map has a wholeCells below nothing");
        if (smoky && !looks.Exists(static look => look.kind == MapLookKind.Smoke)) problems.Add("the map says it is smoky, and nothing on it smokes");
        foreach (MapLook look in looks)
        {
            string who = "the " + look.kind + " on the map";
            bool works = look.kind is MapLookKind.Smoke or MapLookKind.Steam or MapLookKind.Fan;
            if (look.Cold ? look.device == "" || look.colour == "" : !works && look.vessel == "") problems.Add(who + (look.Cold ? " names neither a vessel nor a device with a colour" : " names no vessel"));
            if (works && look.device == "") problems.Add(who + " names no device");
            if (look.vessel != "" && plant.Vessel(look.vessel) < 0) problems.Add(who + " shows " + look.vessel + ", which is no vessel of the plant");
            if (look.device != "" && plant.DevicesAt(look.device).Count == 0) problems.Add(who + " moves with " + look.device + ", which is no device of the plant");
            if ((look.kind == MapLookKind.Heap) != (look.picture != "")) problems.Add(who + (look.picture == "" ? " names no picture" : " has a picture it never draws"));
            ViewBox box = look.box;
            if (box.w <= 0 || box.h <= 0) problems.Add(who + " has no place");
            else if (box.x < 0 || box.y < 0 || box.x + box.w > width || box.y + box.h > height) problems.Add(who + " is not on the building's picture");
        }
        return problems;
    }
}
