using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The Dashboard tab: does anything need me now? Gauges for the quantities marked for it, a warning light for every notable stage,
/// what the vehicle waits for, the switches, and (Operator and Engineer) the tachometer and gear. A gauge click opens the Systems tab
/// at that system. Presentation only: every click delegates to the comp.
/// </summary>
public class ITab_VehicleDashboard : KitTab
{
    const float GaugeHeight = 36f;
    const float LightHeight = 18f;
    const float TellTaleSize = 24f;
    const float SparklineHeight = 16f;
    const float CheckEngineBelow = 0.5f;
    const float CheckEngineBadBelow = 0.25f;
    const string CheckEngineIcon = "Phobos/VehicleSystems/Dash/CheckEngine";

    public ITab_VehicleDashboard() => labelKey = "PhobosVehicleSystems_TabDashboard";

    /// <summary>The least height, and how much more than its contents the tab asks for, so a new warning light does not bring a scrollbar at once.</summary>
    const float LeastHeight = 368f, Spare = 4f;

    /// <summary>Three switches side by side, each with room for its name in two lines.</summary>
    protected override float Width => 560f;
    /// <summary>As tall as what it held when last drawn; the kit keeps it on the screen, and the rest scrolls.</summary>
    protected override float WantedHeight => Mathf.Max(LeastHeight, OnMap.Height + Margin * 2f + Spare);

    /// <summary>One scroll view for the map's tab and one for the world map's: the game makes one of each tab, so each serves every vehicle.</summary>
    static readonly KitScroll OnMap = new(), OnWorld = new();

    static CompPhobosVehicleSystems? CompOf(Thing? thing) => thing is VehiclePawn vehicle ? vehicle.GetComp<CompPhobosVehicleSystems>() : null;

    public override bool IsVisible => CompOf(SelThing)?.Usable == true;

    protected override void DrawTab(Rect rect)
    {
        if (CompOf(SelThing) is { Usable: true } comp) Draw(comp, rect, onWorld: false);
    }

    /// <summary>
    /// Draws one vehicle's dashboard in <paramref name="outer"/>: for this tab on a map, and for the world map's tab on a caravan or an
    /// aircraft in flight (<paramref name="onWorld"/>), where a gauge click opens the world's Systems tab instead.
    /// </summary>
    public static void Draw(CompPhobosVehicleSystems comp, Rect outer, bool onWorld)
        // Unguarded here: the map tab's and the world tab's kit bases each guard their own side (Framework 0.475.0).
    {
        KitScroll scroll = onWorld ? OnWorld : OnMap;
        Rect view = scroll.Begin(outer);
        float drawn = 0f;
        try { drawn = DrawInner(comp, view, onWorld); }
        finally { scroll.End(drawn); }
    }

    /// <summary>Draws it all from the top of <paramref name="outer"/>, and returns how tall it came out.</summary>
    static float DrawInner(CompPhobosVehicleSystems comp, Rect outer, bool onWorld)
    {
        DisplayMode mode = VehicleSystemsMod.Settings.displayMode;
        bool figures = mode != DisplayMode.Plain;
        float y = outer.y;

        // What it waits for; or, for another faction's vehicle, that its systems are not followed closely.
        string waiting = comp.Tier != DetailTier.Full
            ? "PhobosVehicleSystems_DashLiteModel".Translate()
            : InspectText.WaitingLine(comp) ?? "PhobosVehicleSystems_DashReady".Translate();
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
        {
            float height = Mathf.Max(24f, Text.CalcHeight(waiting, outer.width));
            Widgets.Label(new Rect(outer.x, y, outer.width, height), waiting);
            y += height + 4f;
        }
        // What it tows (hitch slice 3, Framework 0.104.0), as the Systems tab's rows since Framework 0.263.0 (the owner's word of 23 Nov
        // 2026): the towed vehicle and its weight, the whole train for engineers, and while a tow holds it back, what holds it, with the
        // share of its speed it keeps for those who read figures. The rows' text lines up with the line above and the gauges below.
        if (comp.Hitch is { Trailer: not null } hitch)
        {
            float rowX = outer.x - PhobosWidgets.FigureRowInset, rowWidth = outer.width + PhobosWidgets.FigureRowInset * 2f;
            ITab_VehicleSystems.DrawTowing(hitch, comp.Powertrain, ref y, rowWidth, mode == DisplayMode.Engineer, rowX);
            if (hitch.FullModel && comp.Powertrain is { } towing) ITab_VehicleSystems.DrawHeldBack(comp, towing, ref y, rowWidth, figures, rowX);
            Seen.Note("vehicles.dashboard.tow-rows", comp.Vehicle);
            y += 6f;
        }

        // The gauges.
        List<(SystemState state, int q)> gauges = comp.States.Where(comp.IsEnabled)
            .SelectMany(s => Enumerable.Range(0, s.values.Length).Where(q => s.Def.quantities[q].showOnDashboard).Select(q => (s, q))).ToList();
        if (gauges.Count > 0)
        {
            float width = (outer.width - 6f * (gauges.Count - 1)) / gauges.Count;
            float x = outer.x;
            bool sparklines = false;
            foreach ((SystemState state, int q) in gauges)
            {
                QuantitySpec quantity = state.Def.quantities[q];
                StageSpec? stage = state.CurrentStage(q);
                var rect = new Rect(x, y, width, GaugeHeight);
                GaugeReading reading = GaugeReading.For(state, q);
                // The gauge shows no stage, so its tooltip names it; then what the reading is and what moves it (Framework 0.96.0).
                PhobosWidgets.Gauge(rect, reading.Fill, StageColour(stage), reading.Label, figures ? reading.Figure : null,
                    (stage != null ? reading.Label + ": " + stage.label + (figures ? " (" + reading.Figure + ")" : "") : reading.Label)
                    + (quantity.description.NullOrEmpty() ? "" : "\n\n" + quantity.description));
                if (Widgets.ButtonInvisible(rect)) OpenSystem(comp, state, mode, onWorld);
                // The last day under the gauge, for those who read figures (0.79.0, G2): a climbing coolant is seen before it is red.
                if (figures && comp.History.For(state, q) is { Count: >= 2 } ring)
                {
                    sparklines = true;
                    // Upside down for a gauge that shows what is left (tread), so the line falls as the gauge does.
                    bool remaining = !quantity.remainingLabel.NullOrEmpty();
                    float low = (float)state.min[q], high = (float)state.max[q];
                    PhobosWidgets.Sparkline(new Rect(x, y + GaugeHeight + 2f, width, SparklineHeight), ring, remaining ? high : low, remaining ? low : high, StageColour(stage));
                    TooltipHandler.TipRegion(new Rect(x, y + GaugeHeight + 2f, width, SparklineHeight), "PhobosVehicleSystems_DashSparklineTip".Translate(reading.Label.Named("QUANTITY"), QuantityHistory.Hours.Named("HOURS")));
                }
                x += width + 6f;
            }
            y += GaugeHeight + 6f + (sparklines ? SparklineHeight + 2f : 0f);
        }

        // The warning lights: every notable stage, red when it refuses or damages.
        float lightX = outer.x;
        float rowHeight = LightHeight;
        bool anyLight = false;

        // A picture and its tint where the quantity has one; the warning in words where it does not.
        void Light(Color colour, string label, Texture2D? icon, System.Action? clicked, string? about = null)
        {
            float needed;
            if (icon != null)
            {
                needed = TellTaleSize + 6f;
            }
            else
            {
                using (new TextBlock(GameFont.Tiny)) needed = Text.CalcSize(label).x + 24f;
            }
            if (lightX + needed > outer.xMax && lightX > outer.x)
            {
                lightX = outer.x;
                y += rowHeight;
                rowHeight = LightHeight;
            }
            if (icon != null)
            {
                var rect = new Rect(lightX, y, TellTaleSize, TellTaleSize);
                GUI.color = colour;
                GUI.DrawTexture(rect, icon);
                GUI.color = Color.white;
                // A picture alone needs its name; under it, what the reading is (Framework 0.96.0).
                TooltipHandler.TipRegion(rect, about.NullOrEmpty() ? label : label + "\n\n" + about);
                if (clicked != null && Widgets.ButtonInvisible(rect)) clicked();
                lightX += needed;
                rowHeight = TellTaleSize;
            }
            else
            {
                lightX += PhobosWidgets.WarningLight(new Rect(lightX, y, outer.xMax - lightX, LightHeight), colour, label) + 10f;
            }
            anyLight = true;
        }

        float engineHealth = comp.Tier == DetailTier.Full ? comp.EngineHealthShare() : 1f;
        if (engineHealth < CheckEngineBelow)
        {
            Light(engineHealth < CheckEngineBadBelow ? PhobosWidgets.Bad : PhobosWidgets.Caution,
                "PhobosVehicleSystems_DashCheckEngine".Translate(engineHealth.ToStringPercent().Named("HEALTH")).Resolve(), SystemIcons.IfExists(CheckEngineIcon), null);
        }
        foreach (SystemState state in comp.States)
        {
            if (!comp.IsEnabled(state)) continue;
            for (int q = 0; q < state.values.Length; q++)
            {
                StageSpec? stage = state.CurrentStage(q);
                if (stage == null || !stage.notable) continue;
                string label = state.Def.quantities[q].label.CapitalizeFirst() + ": " + stage.label;
                SystemState lit = state;
                // Framework 0.378.0 (the owner's card of 28 Nov 2026): a lamp whose reading the schematic shows opens it there, the part outlined;
                // any other opens the Systems tab, as before. The schematic's part still opens the Systems tab in one click.
                string? node = Window_PhobosVehicleSchematic.NodeShowing(comp, state.Def, state.Def.quantities[q].name);
                System.Action clicked = node != null ? () => Window_PhobosVehicleSchematic.OpenAt(comp, node) : () => OpenSystem(comp, lit, mode, onWorld);
                Light(StageColour(stage), label, SystemIcons.IfExists(state.Def.quantities[q].telltale), clicked, state.Def.quantities[q].description);
            }
        }
        if (anyLight) y += rowHeight + 6f;

        // The engine, for those who read figures.
        Powertrain? train = comp.Powertrain;
        if (figures && train != null && VehicleSystemsMod.Settings.drivetrainMode != DrivetrainMode.Off && comp.EngineRunning)
        {
            DriveResult r = train.Result;
            if (train.Turbine != null)
            {
                // Framework 0.372.1 (F6): an engine its control holds at its limit reads amber, and says it gives less than asked.
                NamedArgument spool = train.TurbineNow.SpeedPercent.ToString("0").Named("SPOOL");
                NamedArgument hot = train.ShownTurbineTemperature.ToStringTemperature("F0").Named("TEMPERATURE");
                PhobosWidgets.Gauge(new Rect(outer.x, y, outer.width, GaugeHeight), (float)(train.TurbineNow.SpeedPercent / 110.0),
                    train.TurbineNow.OverTop > 0 ? PhobosWidgets.Bad
                        : train.TurbineNow.OverContinuous > 0 || train.ControlHeld ? PhobosWidgets.Caution : PhobosWidgets.Good,
                    "PhobosVehicleSystems_SysTurbine".Translate(),
                    train.ControlHeld
                        ? "PhobosVehicleSystems_InspectTurbineHeld".Translate(spool, hot).Resolve()
                        : "PhobosVehicleSystems_InspectTurbine".Translate(spool, hot).Resolve());
            }
            else
            {
                string figure = r.Gear > 0
                    ? "PhobosVehicleSystems_InspectGear".Translate(r.Gear.Named("GEAR"), r.Rpm.ToString("N0").Named("RPM")).Resolve()
                    : "PhobosVehicleSystems_InspectRpm".Translate(r.Rpm.ToString("N0").Named("RPM")).Resolve();
                PhobosWidgets.Tachometer(new Rect(outer.x, y, outer.width, GaugeHeight), (float)r.Rpm, (float)train.Spec.RatedRpm,
                    (float)DrivetrainModel.RevLimitShare, "PhobosVehicleSystems_SysDrivetrain".Translate(), figure);
            }
            y += GaugeHeight + 6f;
        }

        // The switches with their names, then the jobs that can be asked for and the windows opened from here (Framework 0.1034.0).
        y += 2f;
        (IReadOnlyList<SwitchTile> switches, IReadOnlyList<SwitchTile> jobs) = VehicleSwitches.Of(comp, onWorld);
        bool ours = comp.Vehicle.Faction == Faction.OfPlayer;
        SwitchPanel.Draw(outer.x, ref y, outer.width, "PhobosBar_HeadSwitches".Translate(), switches, ours ? "PhobosPreset_Button".Translate().Resolve() : null,
            "PhobosPreset_ButtonTip".Translate(), () => VehicleSwitches.OpenPresets(comp));
        SwitchPanel.Draw(outer.x, ref y, outer.width, "PhobosBar_HeadJobs".Translate(), jobs);
        return y - outer.y;
    }

    /// <summary>A gauge or a warning clicked: the Systems tab opens at that system (in Plain mode there is no Systems tab to open).</summary>
    internal static void OpenSystem(CompPhobosVehicleSystems comp, SystemState state, DisplayMode mode, bool onWorld)
    {
        ITab_VehicleSystems.ScrollTo(comp.Vehicle.thingIDNumber, state.Def.defName);
        if (mode == DisplayMode.Plain) return;
        if (onWorld) PhobosTabs.OpenWorldTab(typeof(WITab_PhobosVehicleSystems));
        else InspectPaneUtility.OpenTab(typeof(ITab_VehicleSystems));
    }

    /// <summary>A stage's colour: green when nothing is notable, amber when it is, red when the stage refuses or damages.</summary>
    public static Color StageColour(StageSpec? stage)
    {
        if (stage == null || !stage.notable) return PhobosWidgets.Good;
        return stage.Severe ? PhobosWidgets.Bad : PhobosWidgets.Caution;
    }
}
