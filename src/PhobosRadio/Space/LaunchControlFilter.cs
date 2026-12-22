using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>The switches of launch control's filter. Their names are saved ("PhobosLaunchCtl_Filter" and the name): never rename one.</summary>
public enum OrbitSwitch { Ours, Others, WornOut, FaintElsewhere, GlobeTracks, GlobeFootprints, FlatTracks, FlatFootprints }

/// <summary>
/// Launch control's one filter for everything in orbit (slice lc-s9 of docs/development/launch-control.md, LC49 to LC56, Radio 0.540.0): the choice, saved
/// with the game in <see cref="WorldComponent_PhobosSatellitePlans"/>, and the list of what is shown, which the globe and the flat map
/// (<see cref="Phobos.Radio.UI.LaunchControlMarks"/>) and the timeline (<see cref="LaunchTimeline"/>) all read. Which is shown, and how, is
/// <see cref="OrbitFilterRule"/>'s. It changes what is drawn, never what is counted: cover, needs and launch windows do not read it.
/// <para>Cost: nothing while launch control is shut. Open, one walk over the world's objects every <see cref="ReadEvery"/> ticks and on each press, change
/// of place or change of what is selected; each frame, a look at what is selected.</para>
/// </summary>
public sealed class LaunchControlFilter : IExposable
{
    public const int ReadEvery = WorldObject_PhobosSpaceThing.LookTicks;

    /// <summary>How much of its colour one drawn faint keeps [authored].</summary>
    const float FaintShare = 0.3f;

    static readonly OrbitSwitch[] All = (OrbitSwitch[])Enum.GetValues(typeof(OrbitSwitch));

    // Rises with every reading of any game's filter, so nothing kept from another game is taken for this one's.
    static int versions;

    readonly bool[] on = All.Select(AtFirst).ToArray();
    List<string> hiddenKinds = new();

    // Read again from the world after a load.
    [Unsaved] readonly List<(WorldObject_PhobosSpaceThing Thing, OrbitShow Show)> shown = new();
    [Unsaved] readonly List<SpaceGlobeLook> globe = new();
    [Unsaved] readonly List<(PhobosSpaceKindDef Kind, int Count)> kinds = new();
    [Unsaved] int readTick = -99999, pickedRead;
    [Unsaved] bool stale = true, noteKept;
    [Unsaved] PlanetTile placeRead = PlanetTile.Invalid;

    public static LaunchControlFilter? Current => WorldComponent_PhobosSatellitePlans.Current?.Filter;

    /// <summary>What starts on: everything but the worn out, the faint and the flat map's lines (the owner's cards lc-s9-start and lc-s9-lines).</summary>
    static bool AtFirst(OrbitSwitch which) => which is OrbitSwitch.Ours or OrbitSwitch.Others or OrbitSwitch.GlobeTracks or OrbitSwitch.GlobeFootprints;

    /// <summary>What is shown, the player's own first; the hidden are left out.</summary>
    public IReadOnlyList<(WorldObject_PhobosSpaceThing Thing, OrbitShow Show)> Shown => shown;

    /// <summary>The same, as the globe draws it.</summary>
    public IReadOnlyList<SpaceGlobeLook> Globe => globe;

    /// <summary>The kinds of the player's now in orbit, hidden or not, by name, each with how many.</summary>
    public IReadOnlyList<(PhobosSpaceKindDef Kind, int Count)> Kinds => kinds;

    /// <summary>How many the player knows of in orbit; the player's, others' and the worn out among them.</summary>
    public int Total { get; private set; }
    public int Ours { get; private set; }
    public int Others { get; private set; }
    public int WornOut { get; private set; }
    /// <summary>How many of those shown are faint. They are shown, so the count on the button has them.</summary>
    public int Faint { get; private set; }
    /// <summary>How many that still work are hidden.</summary>
    public int WorkingHidden { get; private set; }

    /// <summary>Which reading this is: anything kept from another is old.</summary>
    public int Version { get; private set; }

    public bool Is(OrbitSwitch which) => on[(int)which];

    public bool ShowsKind(PhobosSpaceKindDef kind) => !hiddenKinds.Contains(kind.defName);

    public void Press(OrbitSwitch which)
    {
        on[(int)which] = !on[(int)which];
        stale = true;
        Note(which.ToString());
    }

    public void Press(PhobosSpaceKindDef kind)
    {
        if (!hiddenKinds.Remove(kind.defName)) hiddenKinds.Add(kind.defName);
        stale = true;
        Note("kind");
    }

    /// <summary>Every satellite, none faint. The tracks and footprints stay as they are.</summary>
    public void ShowAll()
    {
        on[(int)OrbitSwitch.Ours] = on[(int)OrbitSwitch.Others] = on[(int)OrbitSwitch.WornOut] = true;
        on[(int)OrbitSwitch.FaintElsewhere] = false;
        hiddenKinds.Clear();
        stale = true;
        Note("all");
    }

    /// <summary>Everything as it was before anything was pressed.</summary>
    public void Reset()
    {
        foreach (OrbitSwitch which in All) on[(int)which] = AtFirst(which);
        hiddenKinds.Clear();
        stale = true;
        Note("reset");
    }

    bool Changed => hiddenKinds.Count > 0 || All.Any(which => Is(which) != AtFirst(which));

    /// <summary>Selects one on the globe, as a click on its lane does (LC55); it is then drawn whole whatever the filter says.</summary>
    public static void Pick(WorldObject_PhobosSpaceThing thing)
    {
        if (thing.Destroyed) return;
        CameraJumper.TryJumpAndSelect(new GlobalTargetInfo(thing));
        if (Seen.Wants("radio.launch-control-lane-picked")) Seen.Note("radio.launch-control-lane-picked", null, thing.Label);
    }

    /// <summary>Reads what is in orbit again where due; <paramref name="place"/> is the one chosen in What for.</summary>
    public void Read(PlanetTile place)
    {
        int now = Find.TickManager.TicksGame, picked = PickedNow();
        if (!stale && place == placeRead && picked == pickedRead && now >= readTick && now - readTick < ReadEvery) return;
        (stale, placeRead, pickedRead, readTick, Version) = (false, place, picked, now, ++versions);
        shown.Clear();
        globe.Clear();
        kinds.Clear();
        Total = Ours = Others = WornOut = Faint = WorkingHidden = 0;
        bool faint = Is(OrbitSwitch.FaintElsewhere) && place.Valid;
        var filter = new OrbitFilter(Is(OrbitSwitch.Ours), Is(OrbitSwitch.Others), Is(OrbitSwitch.WornOut), faint, hiddenKinds);
        var counts = new Dictionary<PhobosSpaceKindDef, int>();
        // In two walks of one list, so the player's own come first in the lanes, as they did.
        List<WorldObject_PhobosSpaceThing> up = SpaceGlobe.InOrbit().ToList();
        foreach (bool ours in new[] { true, false })
            foreach (WorldObject_PhobosSpaceThing thing in up)
            {
                if (thing.Ours != ours) continue;
                Total++;
                if (ours) Ours++;
                else Others++;
                if (thing.Dead) WornOut++;
                if (ours && thing.Kind is { } kind) counts[kind] = counts.TryGetValue(kind, out int count) ? count + 1 : 1;
                OrbitShow show = OrbitFilterRule.Of(new OrbitFact(ours, thing.Kind?.defName ?? "", thing.Dead, Find.WorldSelector.IsSelected(thing),
                    !faint || thing.TrackOver(place) != null), filter);
                if (show == OrbitShow.Hidden)
                {
                    if (!thing.Dead) WorkingHidden++;
                    continue;
                }
                if (show == OrbitShow.Faint) Faint++;
                shown.Add((thing, show));
                globe.Add(new SpaceGlobeLook(thing, ColourOf(thing, show), OrbitFilterRule.Line(show, Is(OrbitSwitch.GlobeTracks)), OrbitFilterRule.Line(show, Is(OrbitSwitch.GlobeFootprints))));
            }
        kinds.AddRange(counts.OrderBy(static pair => pair.Key.label).Select(static pair => (pair.Key, pair.Value)));
        if (Seen.Wants("radio.launch-control-filter", null, "shown"))
            Seen.Note("radio.launch-control-filter", null, shown.Count + " of " + Total, "shown", Figures());
        if (Faint > 0 && Seen.Wants("radio.launch-control-filter", null, "faint"))
            Seen.Note("radio.launch-control-filter", null, Faint + " faint", "faint", Figures());
        if (!noteKept) return;
        noteKept = false;
        if (Seen.Wants("radio.launch-control-filter", null, "kept")) Seen.Note("radio.launch-control-filter", null, "loaded as it was set", "kept", Figures());
    }

    /// <summary>Its colour on the globe and the flat map: its kind's, thin where it is drawn faint.</summary>
    public static Color ColourOf(WorldObject_PhobosSpaceThing thing, OrbitShow show)
    {
        Color colour = SpaceGlobe.ColourOf(thing);
        if (show == OrbitShow.Faint) colour.a *= FaintShare;
        return colour;
    }

    /// <summary>What is selected on the world map, as one number: it changes when the selection does.</summary>
    static int PickedNow()
    {
        int picked = 0;
        foreach (WorldObject one in Find.WorldSelector.SelectedObjects)
            if (one is WorldObject_PhobosSpaceThing) picked = picked * 397 ^ one.ID;
        return picked;
    }

    void Note(string variant)
    {
        if (Seen.Wants("radio.launch-control-filter", null, variant)) Seen.Note("radio.launch-control-filter", null, variant, variant);
    }

    KeyValuePair<string, double>[] Figures() => new[]
    {
        new KeyValuePair<string, double>("shown", shown.Count), new KeyValuePair<string, double>("total", Total),
        new KeyValuePair<string, double>("faint", Faint), new KeyValuePair<string, double>("wornOut", WornOut),
    };

    public void ExposeData()
    {
        foreach (OrbitSwitch which in All) Scribe_Values.Look(ref on[(int)which], "PhobosLaunchCtl_Filter" + which, AtFirst(which));
        // Names, not Defs: a kind whose mod is gone is simply passed over, and is hidden again should it come back.
        Scribe_Collections.Look(ref hiddenKinds, "PhobosLaunchCtl_FilterHiddenKinds", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        hiddenKinds ??= new List<string>();
        noteKept = Changed;
    }
}
