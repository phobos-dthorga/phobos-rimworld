using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

// The live picture of a plant's window, as plain data (Framework 0.424.0; docs/development/building-systems.md, BS9): a painting of the machine cut open,
// with its hollow spaces clear, and what is drawn in and over them. Every place is in the painting's own pixels from its top left.

/// <summary>A place in the painting.</summary>
public class ViewBox
{
    public double x, y, w, h;
}

public class ViewPoint
{
    public double x, y;
}

/// <summary>What a layer of the live picture draws.</summary>
public enum ViewLayerKind
{
    /// <summary>The inside of a hollow space, lit by its vessel's heat. Every space needs one, or what is behind the window shows through it.</summary>
    Space,
    /// <summary>The solids a vessel holds, heaped up: their colours, their level and their glow are the vessel's.</summary>
    Lumps,
    /// <summary>The liquids a vessel holds, at their level, bubbling as fast as a reaction or a device goes.</summary>
    Liquid,
    /// <summary>A burner's fire on its grate, with its fuel under it.</summary>
    Fire,
    /// <summary>Smoke or steam rising through a space while a device works.</summary>
    Smoke,
    /// <summary>Marks drifting along a pipe as a device moves something, in its colour.</summary>
    Flow,
    /// <summary>A fan or a wheel that turns with a device.</summary>
    Wheel,
    /// <summary>A catalyst's grains: dull when dead or blocked, warm when hot.</summary>
    Grains,
    /// <summary>Sieve pellets that hold one gas back: its colour creeps up the bed while air goes through, and goes out of it while the bed rests.</summary>
    Sieve,
    /// <summary>A heap of small pellets as high as the vessel is full, whether the sums count them solid or melted.</summary>
    Pellets,
    /// <summary>Drops falling while a device works, or while a reaction turns something to liquid.</summary>
    Drips,
    /// <summary>Frost on what is below freezing.</summary>
    Frost,
    /// <summary>Glowing cracks, as a lining's health falls.</summary>
    Cracks,
    /// <summary>A painted piece, for what an upgrade adds to the machine.</summary>
    Picture,
}

/// <summary>One layer. Those behind the painting show through its clear spaces; the rest lie over it.</summary>
public class ViewLayer
{
    public ViewLayerKind kind;
    public ViewBox box = new();
    /// <summary>The vessel it shows, where it shows one.</summary>
    public string vessel = "";
    /// <summary>The device whose work moves it.</summary>
    public string device = "";
    /// <summary>The part whose wear it shows.</summary>
    public string part = "";
    /// <summary>The reaction that makes it bubble.</summary>
    public string reaction = "";
    /// <summary>Lumps and liquid: the moles that fill the box. 0: as full as the vessel is.</summary>
    public double fullMoles;
    /// <summary>The substance whose colour a flow or smoke takes; none: of whatever there is.</summary>
    public string substance = "";
    /// <summary>The width of one grain or pellet, pixels. 0: the ordinary one of its kind.</summary>
    public double grain;
    /// <summary>Beds that take turns: 1 for what goes on in the first's turn, 2 for the second's. 0: always.</summary>
    public int turn;
    /// <summary>A flow's pipe, corner by corner, in the direction it goes.</summary>
    public List<ViewPoint> path = new();
    public bool over;
    /// <summary>A wheel in a dark opening, drawn pale; otherwise it is a shadow on its casing.</summary>
    public bool pale;
    /// <summary>The texture of a painted piece, and whether it is drawn turned round left to right.</summary>
    public string picture = "";
    public bool flip;
    /// <summary>The upgrade that must be fitted for it to show, and the one that must not be, by their defNames.</summary>
    public string with = "", without = "";
}

/// <summary>A figure or a part's light, set on the painting beside what it belongs to.</summary>
public class ViewTag
{
    public ViewPoint at = new();
    /// <summary>The reading it shows, or the part.</summary>
    public string reading = "", part = "";
}

/// <summary>The vessel a porthole looks into, with a name for its button.</summary>
public class PortholeSpec
{
    public string vessel = "", label = "";
}

public class PlantViewSpec
{
    /// <summary>The painting's texture path and its size.</summary>
    public string picture = "";
    public double width = 1536, height = 1024;
    public List<ViewLayer> layers = new();
    public List<ViewTag> tags = new();
    public List<PortholeSpec> portholes = new();

    public bool Painted => picture != "";

    /// <summary>What is wrong with it, in words for whoever wrote it.</summary>
    public List<string> Problems(PlantSpec plant)
    {
        var problems = new List<string>();
        if (!Painted) return problems;
        foreach (ViewLayer layer in layers)
        {
            string who = "the view's " + layer.kind + " layer";
            if (layer.vessel != "" && plant.Vessel(layer.vessel) < 0) problems.Add(who + " shows " + layer.vessel + ", which is no vessel of the plant");
            if (layer.device != "" && plant.DevicesAt(layer.device).Count == 0) problems.Add(who + " moves with " + layer.device + ", which is no device of the plant");
            if (layer.part != "" && plant.Part(layer.part) < 0) problems.Add(who + " shows the part " + layer.part + ", which the plant has not");
            if (layer.reaction != "" && !plant.reactions.Contains(layer.reaction)) problems.Add(who + " bubbles with " + layer.reaction + ", which the plant has not");
            if (layer.substance != "" && !plant.substances.Contains(layer.substance)) problems.Add(who + " takes the colour of " + layer.substance + ", which the plant has not");
            (bool vessel, bool device) = Needs(layer.kind);
            if (vessel && layer.vessel == "") problems.Add(who + " names no vessel");
            if (device && layer.device == "") problems.Add(who + " names no device");
            if (layer.kind is ViewLayerKind.Cracks or ViewLayerKind.Sieve && layer.part == "") problems.Add(who + " names no part");
            if (layer.kind == ViewLayerKind.Sieve && layer.substance == "") problems.Add(who + " names no substance to hold back");
            if (layer.kind == ViewLayerKind.Drips && (layer.reaction == "" ? layer.device == "" : layer.vessel == "")) problems.Add(who + " names neither a device nor a vessel with its reaction");
            if ((layer.kind == ViewLayerKind.Picture) != (layer.picture != "")) problems.Add(who + (layer.picture == "" ? " names no picture" : " has a picture it never draws"));
            if (layer.turn is < 0 or > 2 || (layer.turn > 0 && layer.device == "")) problems.Add(who + " takes a turn that is neither first nor second, or names no device to turn with");
            if (layer.kind == ViewLayerKind.Flow ? layer.path.Count < 2 : layer.box.w <= 0 || layer.box.h <= 0) problems.Add(who + " has no place");
        }
        foreach (ViewTag tag in tags)
        {
            if ((tag.reading == "") == (tag.part == "")) problems.Add("a tag of the view shows one reading or one part");
            else if (tag.reading != "" ? plant.Reading(tag.reading) < 0 : plant.Part(tag.part) < 0) problems.Add("a tag of the view shows " + tag.reading + tag.part + ", which the plant has not");
        }
        foreach (PortholeSpec porthole in portholes)
        {
            if (plant.Vessel(porthole.vessel) < 0) problems.Add("a porthole looks into " + porthole.vessel + ", which is no vessel of the plant");
        }
        return problems;
    }

    static (bool vessel, bool device) Needs(ViewLayerKind kind) => kind switch
    {
        ViewLayerKind.Fire or ViewLayerKind.Smoke or ViewLayerKind.Flow or ViewLayerKind.Wheel or ViewLayerKind.Sieve => (false, true),
        ViewLayerKind.Cracks or ViewLayerKind.Drips or ViewLayerKind.Picture => (false, false),
        _ => (true, false),
    };
}
