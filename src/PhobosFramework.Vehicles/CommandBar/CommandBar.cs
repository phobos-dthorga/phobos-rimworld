using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Debug;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Where our buttons go on the command bar (Framework 0.1035.0; the owner's cards of 31 Dec 2026; docs/development/screens-and-first-steps/gizmo-crowding.md):
/// one extension each button passes through, and what a tile does when it is pressed. The player's settings decide; the rule is <see cref="BarRule"/>.
/// </summary>
public static class CommandBar
{
    /// <summary>True while the Dashboard gathers a vehicle's buttons, which must all come marked whatever the bar's settings say.</summary>
    internal static bool Gathering;

    static VehicleSystemsSettings Settings => VehicleSystemsMod.Settings;

    /// <summary>
    /// Puts a button in its family. <paramref name="id"/> names it for good: pins and saved presets are kept by it. A button with a key of its own is
    /// never folded, since the game hears a key only for a button it draws; nor are take off, land, every stop and every emergency, which their own code
    /// leaves out. <paramref name="request"/> marks a job asked for, which no preset touches.
    /// </summary>
    public static Gizmo In(this Gizmo gizmo, PhobosBarFamilyDef family, string id, bool request = false)
    {
        if (gizmo is Command { hotKey: not null }) return gizmo;
        BarPlace place = Gathering ? BarPlace.Folded : PlaceOf(family, id);
        return place == BarPlace.AsBefore ? gizmo : new Command_PhobosFolded(gizmo, family, id, request, place);
    }

    /// <summary>The same for several at once, all of one kind.</summary>
    public static IEnumerable<Gizmo> AllIn(this IEnumerable<Gizmo> gizmos, PhobosBarFamilyDef family, string id)
    {
        foreach (Gizmo gizmo in gizmos) yield return gizmo.In(family, id);
    }

    /// <summary>The button itself, out of its wrapping.</summary>
    public static Gizmo Bare(this Gizmo gizmo) => gizmo is Command_PhobosFolded folded ? folded.Inner : gizmo;

    static BarPlace PlaceOf(PhobosBarFamilyDef family, string id) =>
        BarRule.Place(family.switches, Settings.barSwitches, !Settings.barFamiliesOff.Contains(family.defName), Settings.barPins.Contains(id));

    // ---- A tile pressed ----

    internal static void Open(Command_PhobosFolded tile)
    {
        if (tile.Family.switches && Settings.barSwitches == SwitchesShown.Dashboard && ToggleDashboard())
        {
            Seen.Note("vehicles.bar.dashboard-opened", Find.Selector?.SingleSelectedThing);
            return;
        }
        BarMenu.Open(tile.Family, tile.Entries);
        if (Seen.On) Seen.Note("vehicles.bar.tile-opened", Find.Selector?.SelectedObjects.OfType<Thing>().FirstOrDefault(), tile.Family.label, tile.Family.defName,
            new Dictionary<string, double> { ["buttons"] = tile.Entries.Count }.ToList());
    }

    /// <summary>Opens the Dashboard for the one thing selected, or closes it if it is open. False with several selected, which have no Dashboard.</summary>
    static bool ToggleDashboard()
    {
        if (WorldRendererUtility.WorldSelected)
        {
            if (Find.WorldSelector.SingleSelectedObject is not { } selected || Find.World.UI.inspectPane is not { } pane) return false;
            if (!selected.GetInspectTabs().Any(static tab => tab is WITab_PhobosVehicleDashboard { IsVisible: true })) return false;
            if (pane.OpenTabType == typeof(WITab_PhobosVehicleDashboard)) pane.CloseOpenTab();
            else Phobos.Framework.Interface.PhobosTabs.OpenWorldTab(typeof(WITab_PhobosVehicleDashboard));
            return true;
        }
        if (Find.Selector.SingleSelectedThing is null || MainButtonDefOf.Inspect.TabWindow is not MainTabWindow_Inspect inspect) return false;
        if (inspect.OpenTabType == typeof(ITab_VehicleDashboard))
        {
            inspect.CloseOpenTab();
            return true;
        }
        return InspectPaneUtility.OpenTab(typeof(ITab_VehicleDashboard)) != null;
    }

    /// <summary>What a tile's press does, for its description.</summary>
    internal static string ClickLine(PhobosBarFamilyDef family) => (!family.switches ? "PhobosBar_ClickList"
        : Settings.barSwitches == SwitchesShown.Dashboard ? "PhobosBar_ClickDashboard" : "PhobosBar_ClickSwitches").Translate().Resolve();

    // ---- A right-click ----

    internal static IEnumerable<FloatMenuOption> TileOptions(Command_PhobosFolded tile)
    {
        List<BarEntry> held = tile.Entries.ToList();
        if (!tile.Family.switches) return held.Select(KeepOption);
        List<FloatMenuOption> options = SwitchPresets.Options(held, SelectedKind());
        options.Add(new FloatMenuOption("PhobosBar_KeepOne".Translate(), () => Find.WindowStack.Add(new FloatMenu(held.Select(KeepOption).ToList()))));
        return options;
    }

    static ThingDef? SelectedKind()
    {
        List<ThingDef> kinds = Find.Selector.SelectedObjects.OfType<Vehicles.VehiclePawn>().Select(static v => (ThingDef)v.def).Distinct().ToList();
        return kinds.Count == 1 ? kinds[0] : null;
    }

    static FloatMenuOption KeepOption(BarEntry entry) => new("PhobosBar_Keep".Translate(entry.Label.Named("BUTTON")), () => SetPinned(entry.Id, true));

    internal static FloatMenuOption PutBackOption(Command_PhobosFolded pinned) =>
        new("PhobosBar_PutBack".Translate(pinned.Family.label.Named("FAMILY")), () => SetPinned(pinned.Id, false));

    /// <summary>Pins a button on the bar, or lets it back into its family, for every vehicle; saved with the settings at once.</summary>
    static void SetPinned(string id, bool pinned)
    {
        Settings.barPins.Remove(id);
        if (pinned) Settings.barPins.Add(id);
        Save();
        Seen.Note("vehicles.bar.pinned", null, id, pinned ? "pinned" : "put-back");
    }

    /// <summary>Writes the vehicle settings' file.</summary>
    internal static void Save() => LoadedModManager.GetMod<VehicleSystemsMod>().WriteSettings();
}
