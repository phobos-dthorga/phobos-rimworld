using System.Collections.Generic;
using Phobos.Framework.Effects;
using Phobos.Framework.Environment;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>What tells a turning mount where to point, in place of its own choice.</summary>
public interface ISkyAim
{
    /// <summary>The bearing and the height above the horizon, in degrees.</summary>
    (float Bearing, float Elevation) Aim { get; }
}

/// <summary>A huge radio telescope on a map (Radio 0.193.0; docs/development/radio-huge-telescopes.md).</summary>
public class CompProperties_Telescope : CompProperties
{
    public TelescopeFigures figures = new();
    /// <summary>The square about its middle that must stay free of roofs, and of tall things when it turns, in cells.</summary>
    public int clearSquare = 13;
    /// <summary>It turns low over its square: nothing tall may stand there.</summary>
    public bool sweeps;
    /// <summary>What its radar draws on top, in watts.</summary>
    public float radarDraw = 1200f;

    public CompProperties_Telescope() => compClass = typeof(CompTelescope);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        foreach (string error in figures.ConfigErrors()) yield return $"{parentDef.defName}: {error}";
        if (parentDef.tickerType != TickerType.Rare) yield return $"{parentDef.defName}: a telescope needs tickerType Rare";
    }

    /// <summary>The first thing in the way about a place, in words, or null.</summary>
    public string? Blocked(Map map, IntVec3 middle, Thing? self = null)
    {
        foreach (IntVec3 cell in CellRect.CenteredOn(middle, clearSquare, clearSquare))
        {
            if (!cell.InBounds(map)) continue;
            if (map.roofGrid.Roofed(cell)) return "PhobosRadioTelescope_Roofed".Translate().Resolve();
            if (!sweeps) continue;
            foreach (Thing thing in cell.GetThingList(map))
                if (thing != self && thing.def.blockWind) return "PhobosRadioTelescope_InTheWay".Translate(thing.LabelShort.Named("THING")).Resolve();
        }
        return null;
    }
}

/// <summary>
/// The telescope in a building: what stops it, where it looks, its radar's draw and its buttons. What it hears is <see cref="Telescopes"/>'s.
/// <para>Cost: every rare tick, a look at the wind, the power and its own square (169 cells for the dish, 625 for the bowl's roofs); where it looks, once every 250 ticks.</para>
/// </summary>
public class CompTelescope : ThingComp, ITelescope, ISkyAim
{
    internal static readonly CachedTexture OpenIcon = new("Phobos/Radio/UI/TelescopeOpen"), RadarIcon = new("Phobos/Radio/UI/TelescopeRadar");

    TelescopeState state = new();
    CompPowerTrader? power;
    string? stopped;
    bool looked;
    int aimedAt = -9999;
    (float Bearing, float Elevation) aim = (0f, 90f);

    public CompProperties_Telescope Props => (CompProperties_Telescope)props;
    public TelescopeFigures Figures => Props.figures;
    public TelescopeState State => state;
    public string TelescopeLabel => parent.Label;
    public PlanetTile TelescopeTile => parent.MapHeld?.Tile ?? PlanetTile.Invalid;
    public Map? TelescopeMap => parent.MapHeld;
    public GlobalTargetInfo Where => parent;
    public MapParent? TapesGoTo => parent.MapHeld?.Parent;
    public void RadarChanged() => looked = false;
    public double NoiseDbm => parent.Spawned ? RadioNet.For(parent.Map).NoiseAt(parent.Position) : double.NegativeInfinity;

    public string? Stopped
    {
        get
        {
            if (!looked) Look();
            return stopped;
        }
    }

    /// <summary>The wind has laid it face up.</summary>
    bool stowed;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        looked = false;
        Telescopes.Add(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        Telescopes.Remove(this);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Deep.Look(ref state, "PhobosTelescope");
        Scribe_Values.Look(ref stowed, "PhobosTelescopeStowed");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) state ??= new TelescopeState();
    }

    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (signal is CompPowerTrader.PowerTurnedOnSignal or CompPowerTrader.PowerTurnedOffSignal or CompBreakdownable.BreakdownSignal) looked = false;
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (parent.Spawned) Look();
    }

    void Look()
    {
        looked = true;
        bool was = stowed;
        stowed = false;
        if (!parent.Spawned)
        {
            stopped = "PhobosRadioTelescope_NoPower".Translate().Resolve();
            return;
        }
        // The game sets a machine's own draw again whenever its net changes, so the radar's is put on top here.
        if (power is { PowerOn: true }) power.PowerOutput = -(power.Props.PowerConsumption + (state.radar ? Props.radarDraw : 0f));
        stopped = parent.IsBrokenDown() ? "PhobosRadioTelescope_Broken".Translate().Resolve()
            : power is { PowerOn: false } ? "PhobosRadioTelescope_NoPower".Translate().Resolve()
            : NoSky(parent.Map) ?? Props.Blocked(parent.Map, parent.Position, parent);
        if (stopped != null || Props.figures.stowsAtKmh <= 0f) return;
        float kmh = PhobosWind.Knots(parent.Map) * 1.852f;
        // Once down, it waits until the wind is well below what laid it down.
        if (kmh < Props.figures.stowsAtKmh * (was ? 0.85f : 1f)) return;
        stowed = true;
        stopped = "PhobosRadioTelescope_Stowed".Translate(kmh.ToString("0").Named("WIND"), Props.figures.stowsAtKmh.ToString("0").Named("MOST")).Resolve();
        if (Seen.Wants("radio.telescope-wind", parent)) Seen.Note("radio.telescope-wind", parent, kmh.ToString("0") + " km/h");
    }

    /// <summary>Why a map has no sky for a telescope, or null.</summary>
    internal static string? NoSky(Map map) => map.IsPocketMap || !WorldPlaces.OnSurface(map.Tile) ? "PhobosRadioTelescope_NoSky".Translate().Resolve() : null;

    // ---- Where it looks ----

    public (float Bearing, float Elevation) Aim
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (now - aimedAt is >= 0 and < 250) return aim;
            aimedAt = now;
            return aim = stowed || !parent.Spawned ? (aim.Bearing, 90f) : Telescopes.AimOf(this) ?? (aim.Bearing, 90f);
        }
    }

    // ---- What the player reads and presses ----

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned || parent.Faction is not { IsPlayer: true }) return string.Empty;
        string text = Telescopes.Doing(this);
        if (Telescopes.TapesText(this) is { } tapes) text += "\n" + tapes;
        if (Stopped == null) text += "\n" + "PhobosRadioTelescope_Hears".Translate(Telescopes.SystemK(this, SkySurveyRule.LineMHz).ToString("N0").Named("KELVIN")).Resolve();
        if (state.radar && Stopped == null) text += "\n" + "PhobosRadioTelescope_RadarWatches".Translate(SkyRocks.WarningText(this).Named("TIME")).Resolve();
        if (TelescopeSenders.Text(this) is { } senders) text += "\n" + senders;
        return text;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (!parent.Spawned || parent.Faction is not { IsPlayer: true }) yield break;
        yield return OpenButton(this, parent.def);
        yield return RadarButton(this, Props.radarDraw);
        if (!DebugSettings.ShowDevGizmos) yield break;
        foreach (Gizmo gizmo in Debug.TelescopeActions.Gizmos(this)) yield return gizmo;
    }

    internal static Command_Action OpenButton(ITelescope telescope, Def? guide = null) => new Phobos.Framework.Guide.Command_PhobosGuided(guide)
    {
        defaultLabel = "PhobosRadioTelescope_Open".Translate(),
        defaultDesc = "PhobosRadioTelescope_OpenDesc".Translate(),
        icon = OpenIcon.Texture,
        action = () => UI.Window_Telescope.Open(telescope),
    };

    internal static Command_Toggle RadarButton(ITelescope telescope, float watts) => new()
    {
        defaultLabel = "PhobosRadioTelescope_Radar".Translate(),
        defaultDesc = "PhobosRadioTelescope_RadarDesc".Translate(watts.ToString("N0").Named("WATTS"), TelescopeRulesDef.Current.radarShare.ToStringPercent().Named("SHARE")).Resolve()
            + (TelescopeGravships.RadarIsSeen ? "\n\n" + "PhobosRadioTelescope_RadarSeen".Translate().Resolve() : ""),
        icon = RadarIcon.Texture,
        isActive = () => telescope.State.radar,
        toggleAction = () => Telescopes.SetRadar(telescope, !telescope.State.radar),
    };
}

/// <summary>Where a huge telescope may stand: under open sky, with its square clear. The square is drawn round it.</summary>
public class PlaceWorker_Telescope : PlaceWorker
{
    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        if (checkingDef is not ThingDef def || def.GetCompProperties<CompProperties_Telescope>() is not { } telescope) return true;
        if (CompTelescope.NoSky(map) is { } noSky) return noSky;
        CellRect square = CellRect.CenteredOn(loc, telescope.clearSquare, telescope.clearSquare);
        if (!square.InBounds(map)) return "PhobosRadioTelescope_NeedsRoom".Translate(telescope.clearSquare.Named("CELLS"));
        return telescope.Blocked(map, loc, thing) is { } blocked ? blocked : true;
    }

    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        if (def.GetCompProperties<CompProperties_Telescope>() is not { } telescope) return;
        GenDraw.DrawFieldEdges(new List<IntVec3>(CellRect.CenteredOn(center, telescope.clearSquare, telescope.clearSquare).ClipInsideMap(Find.CurrentMap).Cells), ghostCol);
    }

    public override void DrawPlaceMouseAttachments(float curX, ref float curY, BuildableDef def, IntVec3 center, Rot4 rot)
    {
        Map map = Find.CurrentMap;
        if (map == null || !center.InBounds(map) || def is not ThingDef thingDef || thingDef.GetCompProperties<CompProperties_Telescope>() is not { } telescope) return;
        double kelvin = TelescopeRule.SystemK(RadioNet.For(map).NoiseAt(center), SkySurveyRule.LineMHz, telescope.figures.shieldDb);
        string text = "PhobosRadioTelescope_SiteNoise".Translate(kelvin.ToString("N0").Named("KELVIN")).Resolve();
        if (RadioNet.For(map).Noise.LoudestAt(center, RadioMod.Settings.metresPerCell, SkySurveyRule.LineMHz) is { } loudest && kelvin > 60)
            text += "\n" + "PhobosRadioTelescope_SiteLoudest".Translate(loudest.Machine.LabelShort.Named("MACHINE")).Resolve();
        float height = Text.CalcHeight(text, 400f);
        GUI.color = kelvin < 60 ? Color.white : kelvin < 400 ? Color.yellow : new Color(1f, 0.6f, 0.4f);
        Widgets.Label(new Rect(curX, curY, 400f, height), text);
        GUI.color = Color.white;
        curY += height;
    }
}
