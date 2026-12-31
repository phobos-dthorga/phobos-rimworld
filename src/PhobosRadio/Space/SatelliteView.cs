using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Radio.Recon;
using Phobos.Radio.UI;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Which satellites the world map shows. Saved by name: never rename one.</summary>
public enum SatellitesShown { All, Recon, Mine, None }

/// <summary>
/// The world map's choice of which satellites it shows (Radio 0.632.0; PR16 in docs/development/world/prospecting.md, the owner's card of 1 Jan 2027: "A
/// button with choices"): every one, only recon ones (the colony's and others'), only the colony's, or none. It changes what is drawn and what a click
/// finds, nothing else; launch control's own filter is its own. One that is selected is always shown.
/// <para>Cost: one look at the saved choice a frame. The button counts what is in orbit once a second.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class SatelliteView
{
    const float CountEvery = 1f;

    static int readFrame = -1;
    static SatellitesShown read;
    static float countedAt = -99f;
    static bool any;

    static SatelliteView() => KitWorldButtons.Add(new KitWorldButton("PhobosRadio_SatellitesShown", SatelliteTextures.Satellite,
        static () => "PhobosSatView_Tip".Translate(Words(Choice).Named("SHOWN")).Resolve(), Menu, static () => Any(), static () => Choice != SatellitesShown.None));

    /// <summary>What the player chose for this game; every one until they choose.</summary>
    public static SatellitesShown Choice
    {
        get
        {
            if (readFrame == Time.frameCount) return read;
            readFrame = Time.frameCount;
            return read = WorldComponent_PhobosSatellitePlans.Current?.mapShows ?? SatellitesShown.All;
        }
    }

    /// <summary>Whether one is among what is shown.</summary>
    public static bool Shows(bool ours, bool recon) => Choice switch
    {
        SatellitesShown.Recon => recon,
        SatellitesShown.Mine => ours,
        SatellitesShown.None => false,
        _ => true,
    };

    public static void Choose(SatellitesShown shown)
    {
        if (WorldComponent_PhobosSatellitePlans.Current is not { } plans) return;
        plans.mapShows = shown;
        readFrame = -1;
        string variant = shown.ToString();
        if (Seen.Wants("radio.satellites-shown", null, variant)) Seen.Note("radio.satellites-shown", null, variant, variant, Counted());
    }

    /// <summary>How many the colony knows of in orbit, and how many of them the map shows now.</summary>
    static KeyValuePair<string, double>[] Counted()
    {
        List<WorldObject> up = Satellites.InOrbit().Concat<WorldObject>(Watchers.Known()).ToList();
        return new[] { new KeyValuePair<string, double>("inorbit", up.Count), new KeyValuePair<string, double>("shown", up.Count(static one => one.SelectableNow)) };
    }

    public static string Words(SatellitesShown shown) => (shown switch
    {
        SatellitesShown.Recon => "PhobosSatView_Recon".Translate(),
        SatellitesShown.Mine => "PhobosSatView_Mine".Translate(),
        SatellitesShown.None => "PhobosSatView_None".Translate(),
        _ => "PhobosSatView_All".Translate(),
    }).Resolve();

    static void Menu()
    {
        var options = new List<FloatMenuOption>();
        foreach (SatellitesShown one in (SatellitesShown[])Enum.GetValues(typeof(SatellitesShown)))
        {
            string words = Words(one);
            options.Add(new FloatMenuOption(one == Choice ? "PhobosSatView_Now".Translate(words.Named("SHOWN")).Resolve() : words, () => Choose(one)));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    static bool Any()
    {
        if (Time.realtimeSinceStartup - countedAt < CountEvery) return any;
        countedAt = Time.realtimeSinceStartup;
        return any = Satellites.InOrbit().Any() || Watchers.Known().Any();
    }
}
