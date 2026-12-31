using System;
using System.Reflection;
using Phobos.Framework;
using Phobos.ModKit.Preview;
using Phobos.Radio;
using Phobos.VehicleSystems;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>
/// The settings pages, drawn by each mod's own page code with every setting at its default but those a scene switches off, to show what is greyed
/// beneath another. The game's own window frame is not drawn: the book fills the size the game gives it.
/// </summary>
public sealed class SettingsScenes : IScenes
{
    static readonly Vector2 GameWindow = new(864f, 600f);

    public void Add(SceneList scenes)
    {
        scenes.Add("settings-start", "D'thorga Framework's settings: the first page", () => Page(typeof(FrameworkMod), "general"));
        scenes.Add("settings-machines", "The same: machines and power", () => Page(typeof(FrameworkMod), "machines"));
        scenes.Add("settings-aircraft", "D'thorga Vehicle Systems' settings: aircraft, flying, with the drivetrain switched off", () =>
            Page(typeof(VehicleSystemsMod), "aircraft", static off => VehicleSystemsMod.Settings.drivetrainMode = off ? DrivetrainMode.Off : DrivetrainMode.Full));
        scenes.Add("settings-industry", "D'thorga Industry's settings, with the world's industry switched off in D'thorga Signals and Society", () =>
            Page(typeof(Phobos.Industry.IndustryMod), "general", static off => RadioMod.Settings.worldIndustry = !off));
        scenes.Add("settings-trade", "D'thorga Signals and Society's settings: towns and trade, with no credit unions and no living economy", () =>
            Page(typeof(RadioMod), "trade", static off => RadioMod.Settings.creditUnions = RadioMod.Settings.livingEconomy = !off));
    }

    /// <summary>The mod's own book at one page. The mod object is never made, as its constructor patches the game: only its list of pages is asked for.</summary>
    /// <param name="switches">Switches settings off for the drawing (true) and on again after it (false), so no other scene sees them.</param>
    static Phobos.ModKit.Preview.Screen Page(Type mod, string id, Action<bool>? switches = null)
    {
        const BindingFlags any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic;
        var book = (SettingsBook)mod.GetField("SettingsPages", any)!.GetValue(null)!;
        mod.GetMethod("AddSettingsPages", any)!.Invoke(System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(mod), null);
        Inside.Set(book, "selectedId", id);
        return new Phobos.ModKit.Preview.Screen(GameWindow, () =>
        {
            switches?.Invoke(true);
            try { book.Draw(new Rect(0f, 0f, GameWindow.x, GameWindow.y)); }
            finally { switches?.Invoke(false); }
        });
    }
}
