using System.Collections.Generic;

namespace Phobos.Framework.Rules;

// What a plant shows on the map while it works, as plain data (Framework 0.432.0; docs/development/building-systems.md, BS11). Every place is in the pixels of the
// building's own picture from its top left, as the window's are in those of its painting.

/// <summary>What is drawn on a building of a works.</summary>
public enum MapLookKind
{
    /// <summary>How full a vessel is, as a bar from left to right behind a clear window in the building's picture, in the colour of its gas.</summary>
    Gauge,
}

public class MapLook
{
    public MapLookKind kind;
    public ViewBox box = new();
    /// <summary>The vessel it shows.</summary>
    public string vessel = "";
}

public class PlantMapSpec
{
    /// <summary>The size of the building's picture.</summary>
    public double width = 512, height = 512;
    public List<MapLook> looks = new();

    /// <summary>What is wrong with it, in words for whoever wrote it.</summary>
    public List<string> Problems(PlantSpec plant)
    {
        var problems = new List<string>();
        foreach (MapLook look in looks)
        {
            string who = "the " + look.kind + " on the map";
            if (look.vessel == "") problems.Add(who + " names no vessel");
            else if (plant.Vessel(look.vessel) < 0) problems.Add(who + " shows " + look.vessel + ", which is no vessel of the plant");
            ViewBox box = look.box;
            if (box.w <= 0 || box.h <= 0) problems.Add(who + " has no place");
            else if (box.x < 0 || box.y < 0 || box.x + box.w > width || box.y + box.h > height) problems.Add(who + " is not on the building's picture");
        }
        return problems;
    }
}
