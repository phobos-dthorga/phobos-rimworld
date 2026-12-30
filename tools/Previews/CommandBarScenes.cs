using System.Collections.Generic;
using System.Linq;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using Phobos.VehicleSystems;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>
/// The Dashboard's switches with their names (gizmo-crowding.md, slice gb-s3): an Osprey's, the most of any vehicle, and a car's few. The switches are made
/// up here from the names and pictures the loadouts give them, since a vehicle needs Vehicle Framework; the panel is the mod's own.
/// </summary>
public sealed class CommandBarScenes : IScenes
{
    // The Dashboard is 560 across, less its margins.
    const float Across = 536f;

    public void Add(SceneList scenes)
    {
        scenes.Part("bar-switches-osprey", "An Osprey's switches and jobs on the Dashboard", new Vector2(Across + 24f, 460f), rect => Both(rect, Osprey(), Jobs()));
        scenes.Part("bar-switches-car", "A car's", new Vector2(Across + 24f, 200f), rect => Both(rect, Osprey().Take(4).ToList(), Jobs().Take(2).ToList()));
        scenes.Part("bar-switches-theirs", "Another faction's vehicle: for looking at only", new Vector2(Across + 24f, 130f), rect => Both(rect, Theirs(), new List<SwitchTile>()));
    }

    static void Both(Rect rect, List<SwitchTile> switches, List<SwitchTile> jobs)
    {
        float y = 10f;
        SwitchPanel.Draw(12f, ref y, Across, "PhobosBar_HeadSwitches".Translate(), switches, "PhobosPreset_Button".Translate(), "PhobosPreset_ButtonTip".Translate(), static () => { });
        y += 6f;
        SwitchPanel.Draw(12f, ref y, Across, "PhobosBar_HeadJobs".Translate(), jobs);
    }

    static SwitchTile Tile(string label, string icon, SwitchLight light, string? refused = null) => new()
    {
        Label = label.CapitalizeFirst(), Icon = ContentFinder<Texture2D>.Get("Phobos/VehicleSystems/" + icon, reportFailure: false), Light = light, Refused = refused,
    };

    static List<SwitchTile> Theirs() => Osprey().Skip(1).Take(5).Select(t =>
    {
        t.Refused = "PhobosBar_NotOurs".Translate("Osprey".Named("VEHICLE"));
        return t;
    }).ToList();

    static List<SwitchTile> Osprey() => new()
    {
        Tile("engine", "Dash/EngineKey", SwitchLight.Off),
        Tile("navigation lights", "Switch", SwitchLight.On),
        Tile("landing lights", "Switch", SwitchLight.Off),
        Tile("climate control", "ClimateControl", SwitchLight.On),
        Tile("computers and instruments", "Switch", SwitchLight.On),
        Tile("mission avionics", "Switch", SwitchLight.Waiting),
        Tile("weather radar", "Switch", SwitchLight.Off),
        Tile("ground surveillance radar", "Switch", SwitchLight.Off),
        Tile("searchlight", "Fittings/Searchlight", SwitchLight.Off),
        Tile("litter vitals monitor", "Switch", SwitchLight.On),
        Tile("PhobosTransponder_Button".Translate(), "Flight/Transponder", SwitchLight.On),
        Tile("PhobosIff_BluffButton".Translate(), "Flight/Bluff", SwitchLight.Off),
        Tile("PhobosEmissionControl_Label".Translate(), "Switch", SwitchLight.Off),
        Tile("PhobosAirCombat_AutoSalvoGizmo".Translate(), "Switch", SwitchLight.Off),
        Tile("PhobosSmoke_PopWhenHit".Translate(), "Switch", SwitchLight.Off),
        Tile("PhobosAircraftOrders_Dry".Translate(), "Flight/ComeHomeDry", SwitchLight.On),
        Tile("PhobosRadioRecon_AirSwitch".Translate(), "Switch", SwitchLight.On),
        Tile("PhobosVisit_OpenGizmo".Translate(), "Switch", SwitchLight.On),
        Tile("PhobosDeliver_DriveBack".Translate(), "Switch", SwitchLight.Off, "The Osprey has nowhere to unload."),
    };

    static List<SwitchTile> Jobs() => new()
    {
        Tile("PhobosVehicleSystems_RequestService".Translate(), "Service", SwitchLight.Off),
        Tile("PhobosVehicleSystems_Diagnose".Translate(), "Diagnose", SwitchLight.On),
        Tile("PhobosVehicleSystems_RequestFieldFix".Translate(), "FieldFix", SwitchLight.Off),
        Tile("PhobosSearchlight_AimButton".Translate(), "Fittings/Searchlight", SwitchLight.None),
        Tile("PhobosVehicleSystems_ButtonSchematic".Translate(), "Schematic", SwitchLight.None),
        Tile("PhobosVehicleSystems_FitGizmo".Translate(), "Fittings", SwitchLight.None),
    };
}
