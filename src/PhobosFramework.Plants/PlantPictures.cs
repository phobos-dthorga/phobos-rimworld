using System;
using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>Draws a plant's live picture (Framework 0.424.0): the pieces <see cref="PlantScene"/> and <see cref="PortholeScene"/> list, and nothing it decides itself.</summary>
[StaticConstructorOnStartup]
public static class PlantPictures
{
    /// <summary>The button that opens a plant's window.</summary>
    public static readonly Texture2D Button = KitIcons.Get("Phobos/Plants/Button");

    /// <summary>The button that empties a gas holder.</summary>
    public static readonly Texture2D LetOut = KitIcons.Get("Phobos/Plants/LetOut");

    /// <summary>The button that has a tank or silo emptied out (Framework 0.746.0).</summary>
    public static readonly Texture2D EmptyOut = KitIcons.Get("Phobos/Plants/EmptyOut");

    /// <summary>The button for who is served first on a heat main (Framework 0.1027.0).</summary>
    public static readonly Texture2D Served = KitIcons.Get("Phobos/Plants/Served");

    static readonly Texture2D[] Pictures = Load();

    /// <summary>One of the little pictures, for what is drawn on the map.</summary>
    public static Texture2D Of(ScenePicture picture) => Pictures[(int)picture];

    static Texture2D[] Load()
    {
        string[] names = Enum.GetNames(typeof(ScenePicture));
        // Painted has no picture of its own here: each such piece names its texture.
        var pictures = new Texture2D[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            pictures[i] = i == (int)ScenePicture.Solid ? BaseContent.WhiteTex : ContentFinder<Texture2D>.Get("Phobos/Plants/" + names[i], reportFailure: false) ?? BaseContent.ClearTex;
        }
        return pictures;
    }

    static readonly Dictionary<string, Texture2D> painted = new();

    /// <summary>A picture by its path, looked up once.</summary>
    internal static Texture2D Painted(string path)
    {
        if (!painted.TryGetValue(path, out Texture2D? texture)) painted[path] = texture = KitIcons.Get(path);
        return texture;
    }

    /// <param name="at">Where the pieces' own 0, 0 lies.</param>
    /// <param name="scale">How many pixels of the window one of the pieces' units is, across and down.</param>
    public static void Draw(Vector2 at, Vector2 scale, List<ScenePiece> pieces)
    {
        if (Event.current.type != EventType.Repaint) return;
        Color before = GUI.color;
        foreach (ScenePiece piece in pieces)
        {
            SceneColour own = piece.Colour;
            GUI.color = new Color((float)own.R, (float)own.G, (float)own.B, (float)own.A);
            float w = (float)piece.W * scale.x, h = (float)piece.H * scale.y;
            var rect = new Rect(at.x + (float)piece.X * scale.x - w / 2f, at.y + (float)piece.Y * scale.y - h / 2f, w, h);
            if (piece.Path == null) Widgets.DrawTextureRotated(rect, Pictures[(int)piece.Picture], (float)piece.Turn);
            else GUI.DrawTextureWithTexCoords(rect, Painted(piece.Path), piece.Flip ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f));
        }
        GUI.color = before;
    }

    /// <summary>For each of a plant's substances, the colour its Def gives it.</summary>
    public static SceneColour[] ColoursOf(PlantSpec plant)
    {
        var colours = new SceneColour[plant.substances.Count];
        for (int i = 0; i < colours.Length; i++)
        {
            Color own = DefDatabase<PhobosSubstanceDef>.GetNamedSilentFail(plant.substances[i])?.colour ?? Color.white;
            colours[i] = new SceneColour(own.r, own.g, own.b);
        }
        return colours;
    }

    /// <summary>How far the picture moves on this frame, seconds: not at all while the game is paused, and no jump after a long frame.</summary>
    public static double Passed => Event.current.type != EventType.Repaint || Find.TickManager.Paused ? 0 : Math.Min(0.1, RealTime.deltaTime);
}
