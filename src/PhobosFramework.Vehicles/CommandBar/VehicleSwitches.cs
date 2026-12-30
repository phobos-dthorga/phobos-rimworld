using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Sounds;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Every switch and standing job of one vehicle, for its Dashboard (Framework 0.1035.0): the very buttons its parts would put on the command bar, so the
/// Dashboard never knows a switch the bar does not, or presses one another way. Read again five times a second while the tab is open, and after a press.
/// </summary>
public static class VehicleSwitches
{
    const string EngineKeyIcon = "Phobos/VehicleSystems/Dash/EngineKey";
    const float ReadAgainSeconds = 0.2f;

    static VehiclePawn? heldFor;
    static bool heldOnWorld;
    static float heldUntil;
    static readonly List<SwitchTile> Switches = new(), Jobs = new();
    static List<BarEntry> entries = new();

    /// <summary>A switch was pressed: read them again before the next drawing.</summary>
    public static void Changed() => heldUntil = 0f;

    /// <summary>The switches and the jobs of <paramref name="comp"/>'s vehicle, and the presets' menu for them.</summary>
    public static (IReadOnlyList<SwitchTile> switches, IReadOnlyList<SwitchTile> jobs) Of(CompPhobosVehicleSystems comp, bool onWorld)
    {
        if (heldFor == comp.Vehicle && heldOnWorld == onWorld && Time.realtimeSinceStartup < heldUntil) return (Switches, Jobs);
        heldFor = comp.Vehicle;
        heldOnWorld = onWorld;
        heldUntil = Time.realtimeSinceStartup + ReadAgainSeconds;
        Switches.Clear();
        Jobs.Clear();
        entries = new List<BarEntry>();
        bool ours = comp.Vehicle.Faction == Faction.OfPlayer, here = ours && !onWorld && comp.Tier == Phobos.Framework.Rules.DetailTier.Full && comp.Vehicle.Spawned;
        if (here) Switches.Add(EngineKey(comp));
        // Another faction's vehicle gives no buttons, and its switches are shown as they stand, for looking at only.
        foreach (Gizmo gizmo in ours ? Gather(comp, onWorld) : LoadToggles(comp).Select(static l => l.gizmo.In(BarFamilyDefOf.PhobosBar_Switches, l.id)).ToList())
        {
            if (gizmo is not Command_PhobosFolded { Family.switches: true, Inner: Command } folded) continue;
            // The same switch of several vehicles of a convoy is one, as on the bar.
            if (entries.Find(e => e.TakesIn(folded.Id, folded.Inner)) is { } same) same.Gizmos.Add(folded.Inner);
            else entries.Add(new BarEntry(folded.Id, folded.Request, folded.Inner));
        }
        foreach (BarEntry entry in entries)
        {
            var command = (Command)entry.Lead;
            (entry.Request || command is not Command_Toggle ? Jobs : Switches).Add(Tile(comp, entry, command, ours));
        }
        if (here)
        {
            if (comp.IntakeSeparator.Fitted) Switches.Add(Separator(comp.IntakeSeparator));
            foreach (Command command in SetUpButtons(comp)) Jobs.Add(Tile(comp, new BarEntry("", true, command), command, ours));
        }
        if (comp.Tier == Phobos.Framework.Rules.DetailTier.Full && ours) AddWindows(comp);
        return (Switches, Jobs);
    }

    /// <summary>The presets' menu for this vehicle's switches as they stand.</summary>
    public static void OpenPresets(CompPhobosVehicleSystems comp) => Find.WindowStack.Add(new FloatMenu(SwitchPresets.Options(entries, comp.Vehicle.def)));

    // ---- Gathering ----

    /// <summary>A vehicle's switched loads as buttons, each with its id; the command bar shows these same ones.</summary>
    internal static IEnumerable<(Gizmo gizmo, string id)> LoadToggles(CompPhobosVehicleSystems comp)
    {
        if (comp.Props.loadout == null) yield break;
        foreach (ElectricalLoadSpec load in comp.Loads)
        {
            if (!load.toggle || !comp.LoadAvailable(load)) continue;
            ElectricalLoadSpec captured = load;
            yield return (new Command_Toggle
            {
                defaultLabel = captured.label,
                defaultDesc = captured.description + "\n\n" + "PhobosVehicleSystems_LoadDraw".Translate(comp.EngineLoads.AmpsNow(captured).ToString("0.#").Named("AMPS"))
                    + (comp.Automatic(captured) ? "\n\n" + "PhobosVehicleSystems_LoadAuto".Translate(captured.autoDescription.Named("WHEN")).Resolve() : ""),
                icon = SystemIcons.For(captured.iconPath),
                isActive = () => comp.IsOn(captured),
                toggleAction = () => comp.SetSwitch(captured, !comp.IsOn(captured)),
            }.AsPhysicalSwitch(), Phobos.Framework.Vehicles.Rules.BarRule.LoadPrefix + captured.name);
        }
    }

    /// <summary>Everything the vehicle's own parts of ours put on the bar; on the world map, what the convoy or the flight does, and the vehicle's loads.</summary>
    static List<Gizmo> Gather(CompPhobosVehicleSystems comp, bool onWorld)
    {
        var all = new List<Gizmo>();
        CommandBar.Gathering = true;
        try
        {
            if (!onWorld)
            {
                foreach (ThingComp part in comp.Vehicle.AllComps)
                {
                    if (Ours(part.GetType())) all.AddRange(part.CompGetGizmosExtra());
                }
                return all;
            }
            foreach ((Gizmo gizmo, string id) in LoadToggles(comp)) all.Add(gizmo.In(BarFamilyDefOf.PhobosBar_Switches, id));
            WorldObject? holder = comp.Vehicle.GetVehicleCaravan() ?? comp.Vehicle.GetAerialVehicle() as WorldObject;
            if (holder != null) all.AddRange(holder.GetGizmos());
            return all;
        }
        finally { CommandBar.Gathering = false; }
    }

    static readonly Dictionary<Type, bool> OursByType = new();

    static bool Ours(Type type)
    {
        if (!OursByType.TryGetValue(type, out bool ours)) OursByType[type] = ours = type.Namespace?.StartsWith("Phobos", StringComparison.Ordinal) == true;
        return ours;
    }

    // ---- Tiles ----

    static SwitchTile Tile(CompPhobosVehicleSystems comp, BarEntry entry, Command command, bool ours)
    {
        var tile = new SwitchTile
        {
            Label = command.LabelCap,
            Tip = command.Desc,
            Icon = command.icon as Texture2D,
            IconColour = command.IconDrawColor,
            Refused = !ours ? "PhobosBar_NotOurs".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")).Resolve()
                : command.Disabled ? command.disabledReason ?? "" : null,
            Press = () =>
            {
                entry.Press(Event.current);
                Changed();
            },
        };
        if (command is not Command_Toggle toggle) return tile;
        bool on = toggle.isActive();
        tile.Light = on ? SwitchLight.On : SwitchLight.Off;
        tile.Position = Words(on);
        if (!entry.Id.StartsWith(Phobos.Framework.Vehicles.Rules.BarRule.LoadPrefix, StringComparison.Ordinal)
            || comp.LoadNamed(entry.Id[Phobos.Framework.Vehicles.Rules.BarRule.LoadPrefix.Length..]) is not { } load) return tile;
        // A load that switches itself (Framework 0.171.0) says so: its switch allows it, or keeps it off on this vehicle.
        if (comp.Automatic(load)) tile.Position = (on ? "PhobosVehicleSystems_DashSwitchAuto" : "PhobosVehicleSystems_DashSwitchKeptOff").Translate();
        if (on && !comp.LoadActive(load.name))
        {
            tile.Light = SwitchLight.Waiting;
            tile.Tip = "PhobosBar_OnWaiting".Translate().Resolve() + "\n\n" + tile.Tip;
        }
        return tile;
    }

    static string Words(bool on) => (on ? "PhobosVehicleSystems_DashSwitchOn" : "PhobosVehicleSystems_DashSwitchOff").Translate();

    /// <summary>The engine key: Vehicle Framework's draft, which is its ignition.</summary>
    static SwitchTile EngineKey(CompPhobosVehicleSystems comp)
    {
        bool running = comp.Vehicle.Drafted;
        return new SwitchTile
        {
            Label = "PhobosVehicleSystems_DashEngine".Translate().CapitalizeFirst(),
            Tip = "PhobosVehicleSystems_DashEngineDesc".Translate(),
            Icon = SystemIcons.For(EngineKeyIcon),
            Light = running ? SwitchLight.On : SwitchLight.Off,
            Position = Words(running),
            Press = () =>
            {
                comp.SetIgnition(!running);
                Changed();
            },
        };
    }

    /// <summary>The intake separator (Framework 0.365.0): automatic, held on, held off. Held off by hand shows the dash, as a reminder the engines take the dust.</summary>
    static SwitchTile Separator(IntakeSeparator separator) => new()
    {
        Label = "PhobosVehicleSystems_SeparatorButton".Translate(separator.ModeLabel.Named("MODE"),
            Words(separator.On).Named("NOW")),
        Tip = "PhobosVehicleSystems_SeparatorButtonDesc".Translate(),
        Icon = SystemIcons.IntakeSeparator,
        Light = separator.On ? SwitchLight.On : separator.Mode == Phobos.Framework.Vehicles.Rules.SeparatorMode.Off ? SwitchLight.Waiting : SwitchLight.Off,
        Press = () =>
        {
            Verse.Sound.SoundStarter.PlayOneShotOnCamera(separator.On ? PhobosSoundDefOf.PhobosFramework_SwitchOff : PhobosSoundDefOf.PhobosFramework_SwitchOn);
            separator.Press();
            Changed();
        },
    };

    /// <summary>The vehicle's own working buttons: set up, pack up and the rest, the same the bar shows. Its switches among them are with the switches already.</summary>
    static List<Command> SetUpButtons(CompPhobosVehicleSystems comp)
    {
        var found = new List<Command>();
        CommandBar.Gathering = true;
        try
        {
            foreach (CompPhobosSetUp setUp in comp.Vehicle.AllComps.OfType<CompPhobosSetUp>())
            {
                foreach (Gizmo gizmo in setUp.CompGetGizmosExtra())
                {
                    if (gizmo is Command_PhobosFolded { Family.switches: true }) continue;
                    if (gizmo.Bare() is Command command and not Command_Toggle { isActive: null } && command.icon is Texture2D && !command.defaultLabel.NullOrEmpty() && !command.defaultLabel.StartsWith("DEV"))
                        found.Add(command);
                }
            }
        }
        finally { CommandBar.Gathering = false; }
        return found;
    }

    /// <summary>The two windows opened from here: fittings and tunes, wherever the vehicle is, and the systems schematic for those who read figures.</summary>
    static void AddWindows(CompPhobosVehicleSystems comp)
    {
        Jobs.Add(new SwitchTile
        {
            Label = "PhobosVehicleSystems_ButtonFittings".Translate(),
            Tip = "PhobosVehicleSystems_ButtonFittingsDesc".Translate(),
            Icon = SystemIcons.Fittings,
            Press = () => Find.WindowStack.Add(new Dialog_PhobosVehicleFittings(comp)),
        });
        if (VehicleSystemsMod.Settings.displayMode == Phobos.Framework.DisplayMode.Plain || Window_PhobosVehicleSchematic.PageFor(comp) == null) return;
        Jobs.Add(new SwitchTile
        {
            Label = "PhobosVehicleSystems_ButtonSchematic".Translate(),
            Tip = "PhobosVehicleSystems_ButtonSchematicDesc".Translate(),
            Icon = SystemIcons.Schematic,
            Light = Window_PhobosVehicleSchematic.IsOpenFor(comp) ? SwitchLight.On : SwitchLight.Off,
            Press = () =>
            {
                Window_PhobosVehicleSchematic.Toggle(comp);
                Changed();
            },
        });
    }
}
