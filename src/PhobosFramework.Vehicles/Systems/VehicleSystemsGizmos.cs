using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Phobos.Framework;
using Phobos.Framework.Debug;
using Phobos.Framework.Defs;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Presentation (reads only): the vehicle's buttons on the command bar and the world map, the notice when damage stops it, and the dev
/// description. Split out of <see cref="CompPhobosVehicleSystems"/> by concern (Framework 0.804.1, the owner's card rv-systems-file);
/// the comp's gizmo overrides give the base comp's buttons and then these.
/// </summary>
internal sealed class VehicleSystemsGizmos
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleSystemsGizmos(CompPhobosVehicleSystems comp) => this.comp = comp;

    // Whether damage had stopped this vehicle at the last look, so the player hears of it once (Framework 0.115.0, M1). Derived, never saved:
    // null until the first look after a load, which sets it without a message.
    bool? wasStopped;

    // ---- Presentation (reads only) ----

    /// <summary>Tells the player once when damage stops one of their vehicles (Vehicle Framework undrafts it without a word), and why.</summary>
    internal void NoticeStopped()
    {
        if (!comp.Vehicle.Spawned || comp.Vehicle.Faction != Faction.OfPlayer) { wasStopped = null; return; }
        bool stopped = Mobility.StoppedByDamage(comp.Vehicle, comp.Props);
        bool first = wasStopped == null;
        bool news = stopped && wasStopped == false;
        wasStopped = stopped;
        if (first || !news) return;
        string? why = Mobility.Line(comp.Vehicle, comp.Props);
        Messages.Message("PhobosVehicleSystems_MsgCannotMove".Translate(comp.Vehicle.LabelShort.Named("VEHICLE"), (why ?? "").Named("WHY")),
            comp.Vehicle, MessageTypeDefOf.NegativeEvent);
        Seen.Note("vehicles.stopped-by-damage", comp.Vehicle, why);
        if (Mobility.ThrownTrack(comp.Vehicle, comp.Props) is { } track) Seen.Note("vehicles.track-thrown", comp.Vehicle, track.props.label);
    }

    /// <summary>This vehicle's own buttons on the world map, after the base comp's (<see cref="CompCaravanGizmos"/>).</summary>
    internal IEnumerable<Gizmo> ConvoyGizmos()
    {
        // Framework 0.329.0: the radio's buttons for the convoy (a relay mast), once, on its first vehicle.
        if (comp.Vehicle.Faction == Faction.OfPlayer && comp.Vehicle.GetVehicleCaravan() is { } radioConvoy && radioConvoy.VehiclesListForReading.FirstOrDefault() == comp.Vehicle)
        {
            foreach (Gizmo gizmo in ConvoyRadio.Gizmos(radioConvoy)) yield return gizmo;
            // Framework 0.345.0: call a medevac aircraft from home.
            foreach (Gizmo gizmo in Medevac.Gizmos(radioConvoy)) yield return gizmo;
        }
        if (comp.Vehicle.Faction != Faction.OfPlayer || comp.Vehicle.GetVehicleCaravan() is not { } convoy
            || WorldComponent_PhobosRoadWork.Current?.HoldOf(convoy) is not { kind: RoadGround.HoldBogged } hold || hold.stuck != comp.Vehicle) yield break;
        var stone = new Command_Action
        {
            defaultLabel = "PhobosGround_StoneGizmo".Translate().Resolve(),
            defaultDesc = "PhobosGround_StoneGizmoDesc".Translate(Phobos.Framework.Rules.GroundRule.StoneChunks.Named("CHUNKS")).Resolve(),
            icon = SystemIcons.For("Phobos/VehicleSystems/RoadWork/StoneUnderWheels"),
            action = () => RoadGround.LayStone(convoy),
        };
        if (RoadGround.StoneRefusal(convoy) is { } refused) stone.Disable(refused);
        yield return stone;
    }

    /// <summary>This vehicle's own buttons on the command bar, after the base comp's (<see cref="CompGetGizmosExtra"/>).</summary>
    internal IEnumerable<Gizmo> CommandBarGizmos()
    {
        if (!comp.Usable || comp.Vehicle.Faction != Faction.OfPlayer) yield break;
        if (comp.homeBay is { parent.Destroyed: false }) yield return BayGizmos.GoButton(comp, comp.homeBay);
        // The systems schematic on the command bar (Framework 0.378.0; the owner's card of 28 Nov 2026: it "should be much more prominent"),
        // as well as the Dashboard's button and its own tab: opens or closes this vehicle's page.
        if (Window_PhobosVehicleSchematic.PageFor(comp) != null)
        {
            yield return new Phobos.Framework.Guide.Command_PhobosGuidedToggle(comp.Vehicle.def, "vehicle-systems")
            {
                defaultLabel = "PhobosVehicleSystems_ButtonSchematic".Translate(),
                defaultDesc = "PhobosVehicleSystems_ButtonSchematicDesc".Translate(),
                icon = SystemIcons.Schematic,
                isActive = () => Window_PhobosVehicleSchematic.IsOpenFor(comp),
                toggleAction = () => Window_PhobosVehicleSchematic.Toggle(comp),
            };
        }
        // Framework 0.848.0 (slice fossor-s4): a land vehicle's firing position, laid out round where it stands.
        if (DigIn.Offered(comp.Vehicle)) yield return DigIn.Button(comp.Vehicle);
        // Framework 0.252.0: a twin's fuel cross-feed.
        if (comp.SideTanks.Applies) yield return comp.SideTanks.Button();
        // Framework 0.568.0: a parked vehicle with an engine and a battery may idle to charge it (ParkedCharging).
        if (comp.Vehicle.Spawned && !comp.IsTrailer && !comp.AccessoryPower.GeneratorOnly && comp.TryGetQuantity("charge", out _)) yield return ParkedCharging.Toggle(comp);
        // Framework 0.568.0: goods moved between parked vehicles by hand (CargoMoves), and calling it off.
        if (comp.Vehicle.Spawned && !comp.Vehicle.Drafted && comp.Vehicle.inventory != null)
        {
            foreach (Gizmo gizmo in CargoMoveButtons.For(comp.Vehicle)) yield return gizmo;
        }
        // Slice 29 of the 6 Dec 2026 round (FDP9): the searchlight turned onto a spot or a person, and back ahead.
        if (comp.Vehicle.Spawned && comp.Spot.CanAim)
        {
            foreach (Gizmo gizmo in SearchlightButtons.For(comp)) yield return gizmo;
        }
        // Slice 34 of the 6 Dec 2026 round (FDP14): whom the transponder answers. In flight on the world map too (TransponderInFlight).
        if (Transponder.Offered(comp.Vehicle)) yield return TransponderButton.For(comp);
        if (GuardBluff.Offered(comp.Vehicle)) yield return GuardBluffButton.For(comp);
        // A vehicle that won't start: the button sends the nearest colonist with a way to jump-start it (Framework 0.242.0).
        if (comp.Vehicle.Spawned && comp.JumpStarts.JumpStartNeed() != null)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosVehicleSystems_JumpStartButton".Translate(),
                defaultDesc = "PhobosVehicleSystems_JumpStartButtonDesc".Translate(),
                icon = SystemIcons.For("Phobos/VehicleSystems/JumpStart"),
                action = () =>
                {
                    if (JumpStartSend.OrderNearest(comp.Vehicle) is { } why) Messages.Message(why, comp.Vehicle, MessageTypeDefOf.RejectInput, historical: false);
                },
            };
        }
        // The cab's windows (Framework 0.233.0, hotboxing): a closed cab only; an open one is always open to the air.
        if (comp.ClosedCab && comp.Vehicle.VehicleDef.type == VehicleType.Land)
        {
            var windows = new Command_Toggle
            {
                defaultLabel = "PhobosLifeAboard_Windows".Translate(),
                defaultDesc = "PhobosLifeAboard_WindowsDesc".Translate(),
                icon = SystemIcons.For("Phobos/VehicleSystems/Windows"),
                isActive = () => comp.WindowsDown,
                toggleAction = () => comp.SetWindowsDown(!comp.WindowsDown),
            };
            // With the glass gone there is nothing to wind up (Framework 0.238.0, VG4).
            if (Glass.Gone(comp.Vehicle)) windows.Disable("PhobosVehicleSystems_GlassGoneWindows".Translate());
            yield return windows;
        }
        // People use parked vehicles (Framework 0.289.0): one switch keeps this vehicle's stores for the road. The game's own forbid picture.
        if (VehicleVisits.Enabled && comp.Vehicle.Spawned)
        {
            yield return new Command_Toggle
            {
                defaultLabel = "PhobosVisit_OpenGizmo".Translate(),
                defaultDesc = "PhobosVisit_OpenGizmoDesc".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")),
                icon = comp.OpenToColony ? TexCommand.ForbidOff : TexCommand.ForbidOn,
                isActive = () => comp.OpenToColony,
                toggleAction = () => VehicleVisits.SetOpen(comp, !comp.OpenToColony),
            };
        }
        if (comp.Props.loadout != null)
        {
            foreach (ElectricalLoadSpec load in comp.Switches.Loads)
            {
                if (!load.toggle || !comp.Switches.LoadAvailable(load)) continue;
                ElectricalLoadSpec captured = load;
                yield return new Command_Toggle
                {
                    defaultLabel = captured.label,
                    defaultDesc = captured.description + "\n\n" + "PhobosVehicleSystems_LoadDraw".Translate(comp.EngineLoads.AmpsNow(captured).ToString("0.#").Named("AMPS"))
                        + (comp.Switches.Automatic(captured) ? "\n\n" + "PhobosVehicleSystems_LoadAuto".Translate(captured.autoDescription.Named("WHEN")).Resolve() : ""),
                    icon = SystemIcons.For(captured.iconPath),
                    isActive = () => comp.Switches.IsOn(captured),
                    toggleAction = () => comp.Switches.SetSwitch(captured, !comp.Switches.IsOn(captured)),
                }.AsPhysicalSwitch();
            }
        }
        if (comp.Vehicle.Spawned && CargoRefuel.AircraftToggle(comp.Vehicle, comp) is { } refuel)
        {
            // Framework 0.139.0: set before a journey, an aircraft sets down on the way to refuel from the fuel it carries aboard.
            yield return refuel;
        }
        if (comp.Vehicle.Spawned && AirCombat.HasMapSalvo(comp.Vehicle))
        {
            // Avionics A16 (Framework 0.119.0; owner, 17 Nov 2026): a salvo of chaff and flares on a map, for a few seconds' extra dodge.
            // Its icon is the cartridges' own picture: the button spends them.
            string? refusal = AirCombat.MapSalvoRefusal(comp.Vehicle, When_Airborne.Airborne(comp, live: true));
            var salvo = new Command_Action
            {
                defaultLabel = "PhobosAirCombat_SalvoGizmo".Translate(),
                defaultDesc = "PhobosAirCombat_SalvoGizmoDesc".Translate(AirCombat.SalvoCartridges(comp.Vehicle).Named("COUNT"), AirCombat.Cartridges(comp.Vehicle).Named("LEFT"),
                    AirCombat.SalvoSeconds(comp.Vehicle).Named("SECONDS")),
                icon = AirCombat.CartridgeIcon,
                action = () => AirCombat.MapSalvoNow(comp.Vehicle, When_Airborne.Airborne(comp, live: true)),
            };
            if (refusal != null) salvo.Disable(refusal);
            yield return salvo;
            // Framework 0.482.0 (ACM9; the owner's card of 6 Dec 2026, "Off by default"): a salvo by itself when shot at, per aircraft.
            if (comp.Vehicle.Faction == Faction.OfPlayer && comp.Vehicle.GetComp<CompPhobosDispensers>() is { } dispensers)
            {
                yield return new Command_Toggle
                {
                    defaultLabel = "PhobosAirCombat_AutoSalvoGizmo".Translate(),
                    defaultDesc = "PhobosAirCombat_AutoSalvoGizmoDesc".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")),
                    icon = AirCombat.CartridgeIcon,
                    isActive = () => dispensers.Automatic,
                    toggleAction = () => dispensers.SetAutomatic(!dispensers.Automatic),
                };
            }
        }
        if (comp.Repairs.AnyFieldFixable)
        {
            yield return new Command_Toggle
            {
                defaultLabel = "PhobosVehicleSystems_RequestFieldFix".Translate(),
                defaultDesc = "PhobosVehicleSystems_RequestFieldFixDesc".Translate(),
                icon = SystemIcons.For("Phobos/VehicleSystems/FieldFix"),
                isActive = () => comp.Repairs.FieldFixRequested,
                toggleAction = () => comp.Repairs.SetFieldFixRequested(!comp.Repairs.FieldFixRequested),
            };
        }
        if (comp.Fittings.AnythingToFit && comp.Fittings.AtRigShown)
        {
            // Fittings and tunes on the command bar while a dyno bay is in reach (always, with the bay requirement off), so the window
            // is found where tuning can happen (owner, 11 Nov 2026: tuning was too hard to find); the Dashboard's button stays too.
            yield return new Command_Action
            {
                defaultLabel = "PhobosVehicleSystems_FitGizmo".Translate(),
                defaultDesc = "PhobosVehicleSystems_FitGizmoDesc".Translate(),
                icon = SystemIcons.Fittings,
                action = () => Find.WindowStack.Add(new Dialog_PhobosVehicleFittings(comp)),
            };
        }
        if (VehicleFittings.RigReach > 0 && !comp.Props.hull)
        {
            // Any vehicle can be diagnosed once the player has a tuning rig to do it at; the button says what it waits for.
            string? waiting = comp.Diagnostics.Requested ? comp.Diagnostics.WaitingFor() : null;
            yield return new Command_Toggle
            {
                defaultLabel = "PhobosVehicleSystems_Diagnose".Translate(),
                defaultDesc = "PhobosVehicleSystems_DiagnoseDesc".Translate() + (waiting != null ? "\n\n" + waiting : ""),
                icon = SystemIcons.For("Phobos/VehicleSystems/Diagnose"),
                isActive = () => comp.Diagnostics.Requested,
                toggleAction = () => comp.Diagnostics.SetRequested(!comp.Diagnostics.Requested),
            };
        }
        if (comp.Props.hull) yield return HullRefits.Gizmo(comp);
        else if (comp.Servicing.AllServices().Any())
        {
            yield return new Command_Toggle
            {
                defaultLabel = "PhobosVehicleSystems_RequestService".Translate(),
                defaultDesc = "PhobosVehicleSystems_RequestServiceDesc".Translate(),
                icon = SystemIcons.Service,
                isActive = () => comp.serviceRequested,
                toggleAction = () => comp.SetServiceRequested(!comp.serviceRequested),
            };
        }
    }

    /// <summary>Everything the comp holds, for the dev action that logs it.</summary>
    public string DebugDescription()
    {
        comp.EnsureStates();
        var text = new StringBuilder();
        text.AppendLine(comp.Vehicle.LabelShort + " (" + comp.Vehicle.def.defName + "), loadout " + comp.Props.loadout?.defName + ", last update " + comp.lastUpdateTick
                        + ", engine " + (comp.EngineRunning ? "running" : "off") + ", load " + comp.EngineLoad + ", moving " + comp.Moving + ", ambient " + comp.Ambient.ToString("0.0")
                        + ", loads " + comp.loadAmps + " A, shore power " + comp.HookUp.ShorePowered());
        foreach (KeyValuePair<string, List<string>> pair in comp.Props.roleKeys)
        {
            text.AppendLine("  role " + pair.Key + ": " + string.Join(", ", pair.Value) + " (efficiency " + comp.PartEfficiency(pair.Key, -1f).ToString("0.00") + ")");
        }
        if (comp.states != null)
        {
            foreach (SystemState state in comp.states)
            {
                text.AppendLine("  " + state.Def.defName + (comp.Enabled(state) ? "" : " (switched off)") + (comp.Servicing.Due(state) ? ", service due" : ""));
                for (int i = 0; i < state.values.Length; i++)
                {
                    text.AppendLine("    " + state.Def.quantities[i].name + " = " + state.values[i].ToString("0.###") + " stage " + (state.CurrentStage(i)?.label ?? "-"));
                }
            }
        }
        if (comp.conditions != null)
        {
            foreach (VehicleCondition condition in comp.conditions.All)
            {
                text.AppendLine("  condition " + condition.def!.defName + " on " + condition.partKey + " (" + condition.role + ", from " + condition.system
                                + ") severity " + condition.severity.ToString("0.###") + " stage " + (condition.CurrentStage?.label ?? "-"));
            }
        }
        foreach (KeyValuePair<VehicleStatDef, float> pair in comp.Factors.statFactors) text.AppendLine("  factor " + pair.Key.defName + " x" + pair.Value.ToString("0.###"));
        return text.ToString().TrimEnd();
    }
}
