using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Space;

/// <summary>
/// A kind of thing in orbit (D'thorga Framework 0.597.0, the satellite kit's SK6 and SK7 in docs/development/satellite-kit.md): its orbit's
/// height, whether it stays over one point of the equator, what goes up, and how it wears. Code never tells kinds apart by name; it reads these
/// fields.
/// <para>
/// <b>Parts</b> (SK7) are the game's own world object comps, on <see cref="worldObject"/>'s Def: a mod adds a part to another mod's kind by
/// patching that Def's <c>comps</c> list, and each part keeps its own Def data in its comp properties. A part ticks only if its comp does.
/// </para>
/// </summary>
public class PhobosSpaceKindDef : Def
{
    /// <summary>What goes up: a world object Def whose class derives from <see cref="WorldObject_PhobosSpaceThing"/>. Its comps are the kind's parts.</summary>
    public WorldObjectDef? worldObject;

    /// <summary>Its height above the ground, in metres; 0: the low orbit of the mod that launches it.</summary>
    public float heightMetres;

    /// <summary>Whether it stays over one point of the equator (geostationary).</summary>
    public bool geostationary;

    /// <summary>How its battery wears, and what follows (Framework 0.601.0, the owner's card of 10 Dec 2026); none: it never ages.</summary>
    public PhobosSpaceWear? wear;

    /// <summary>Its colour on the planner (Framework 0.605.0, SK10): its tracks, footprints, bars and rows.</summary>
    public Color plannerColour = Color.white;

    /// <summary>Its icon's texture path (Framework 0.605.0, SK10), shown beside it where the planner offers kinds; none: its world object's icon.</summary>
    public string? iconPath;

    /// <summary>Its pictures on the world map (Framework 0.1057.0), each a texture path; none: its world object's own. With several, each one launched wears
    /// the picture fewest of its kind in orbit wear.</summary>
    public List<string> mapIcons = new();

    /// <summary>The outline of its mark, drawn in its colour wherever a screen tells kinds apart (Framework 0.873.0, LC76); none: the next one free.</summary>
    public KindShape? markShape;

    /// <summary>Whether a bar stands under <see cref="markShape"/>: for a second kind that belongs with the first of that shape.</summary>
    public bool markBar;

    /// <summary>The one capital letter inside its mark; none: the first of its label like no other in use. A translator gives it as any label.</summary>
    [MustTranslate] public string? markLetter;

    /// <summary>Its mark: what it asked for, or what was free.</summary>
    public KindMarkFace Mark => SpaceKindMarks.Of(this);

    Texture2D? icon;
    Texture2D?[]? maps;

    /// <summary>One of its pictures on the world map, by its number: <see cref="mapIcons"/>'s, else its world object's icon, else <see cref="Icon"/>.</summary>
    public Texture2D MapIcon(int look)
    {
        if (mapIcons.Count == 0) return worldObject?.ExpandingIconTexture ?? Icon;
        maps ??= new Texture2D?[mapIcons.Count];
        int at = GenMath.PositiveMod(look, maps.Length);
        return maps[at] ??= ContentFinder<Texture2D>.Get(mapIcons[at], reportFailure: false) ?? worldObject?.ExpandingIconTexture ?? Icon;
    }

    /// <summary>Its icon: <see cref="iconPath"/>'s texture, else its world object's, else a plain white square (never the game's red X).</summary>
    public Texture2D Icon => icon ??= (iconPath.NullOrEmpty() ? null : ContentFinder<Texture2D>.Get(iconPath, reportFailure: false))
        ?? worldObject?.ExpandingIconTexture ?? BaseContent.WhiteTex;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (worldObject == null) yield return "a space kind needs the worldObject that goes up";
        else if (worldObject.worldObjectClass == null || !typeof(WorldObject_PhobosSpaceThing).IsAssignableFrom(worldObject.worldObjectClass))
            yield return $"worldObject {worldObject.defName}'s class must derive from {nameof(WorldObject_PhobosSpaceThing)}";
        if (markLetter is { } letter && letter.Trim().Length != 1) yield return "markLetter is one letter";
        if (markBar && markShape == null) yield return "markBar stands under a markShape, and there is none";
        if (heightMetres < 0f) yield return "heightMetres cannot be below 0";
        if (wear != null) foreach (string error in wear.ConfigErrors()) yield return error;
    }
}

/// <summary>
/// How a kind in orbit ages (D'thorga Framework 0.601.0; moved from the Radio's rules, where it was since Radio 0.107.0, every figure authored
/// after AO-7's story): its battery wears day by day; below a share it is worn, silent in the planet's shadow and liable to die; and a dead one
/// may, rarely, come back working in sunlight only. The defaults are the Radio's figures.
/// </summary>
public class PhobosSpaceWear
{
    /// <summary>How much of its battery wears away a day [authored]: 1/240, so about a game year from new to empty.</summary>
    public float batteryWearPerDay = 1f / 240f;
    /// <summary>Below this its battery is worn, and it goes quiet in the planet's shadow [authored].</summary>
    public float wornBattery = 0.5f;
    /// <summary>A worn battery shorts, and it goes dead, about this often on average, in days [authored].</summary>
    public float deathMeanDays = 60f;
    /// <summary>A dead one comes back, in sunlight only, about this rarely on average, in days [authored]: AO-7 took 21 years. 0: never.</summary>
    public float reviveMeanDays = 300f;
    /// <summary>The sun's glow on the ground beneath, below which it counts as in the planet's shadow [approximation].</summary>
    public float shadowGlow = 0.05f;

    public IEnumerable<string> ConfigErrors()
    {
        if (batteryWearPerDay < 0f) yield return "wear.batteryWearPerDay cannot be below 0";
        if (wornBattery is < 0f or > 1f) yield return "wear.wornBattery is a share, from 0 to 1";
        if (deathMeanDays <= 0f) yield return "wear.deathMeanDays must be above 0";
        if (reviveMeanDays < 0f) yield return "wear.reviveMeanDays cannot be below 0";
    }
}

/// <summary>How a thing in orbit's life goes (Radio 0.107.0; the kit's since Framework 0.601.0): sound, dead (its battery shorted), or back from the
/// dead in sunlight only, as AO-7. Saved by name, so the Radio's satellites keep theirs.</summary>
public enum SpaceLife { Sound, Dead, Revived }
