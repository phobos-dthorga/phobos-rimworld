using System;
using Phobos.Framework.Defs;
using Phobos.Framework.Effects;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

// Framework 0.784.0 (docs/development/machine-systems.md, the finishing plan's step 1; docs/development/vehicle-working-machines.md, "One body,
// two kinds of machine"): the sound, sound loop and fleck effects, moved into the core from D'thorga Framework's vehicles so a building's machine
// sounds and shows its faults as a vehicle's does. They keep their namespace and names, so the Defs that name them
// (Class="Phobos.VehicleSystems.Effect_Sound") read as before. What each side does differently (a vehicle's petrol engine, its settling after a
// load, its heading and size, the player's Vehicle effects setting) is asked of the host through IMachineSignals.
namespace Phobos.VehicleSystems;

/// <summary>What a puff is, for its colour (Framework 0.321.0; in the core from 0.784.0): smoke's colour says what burns.</summary>
public enum FxTint
{
    /// <summary>The fleck's own colour.</summary>
    Plain,
    /// <summary>Blue-grey: oil burning (a worn turbo or engine, hot hydraulic oil).</summary>
    OilSmoke,
    /// <summary>Black: more fuel than air (high boost, a clogged filter, a cold diesel, a seizing engine).</summary>
    RichSmoke,
    /// <summary>White: water (boiling coolant, the boiler, cold-morning condensation, unburnt fuel cranked through).</summary>
    Steam,
    /// <summary>Pale grey: hot brake linings.</summary>
    BrakeSmoke,
    /// <summary>Brownish grey: a slipping clutch's lining.</summary>
    Acrid,
    /// <summary>Dark: fuel or oil dripping from a leak.</summary>
    Fuel,
    /// <summary>Light grey: tyre rubber.</summary>
    TyreSmoke,
    /// <summary>Earthy: bits thrown from a burst tyre.</summary>
    Debris,
}

/// <summary>Where on a machine a puff comes from, worked out from its size and heading (Framework 0.321.0; in the core from 0.784.0).</summary>
public enum FxSpot
{
    /// <summary>Anywhere over the body.</summary>
    Body,
    /// <summary>The back, a little to one side.</summary>
    Exhaust,
    /// <summary>The engine bay, toward the front.</summary>
    Engine,
    /// <summary>The front (the radiator).</summary>
    Front,
    /// <summary>Around the wheels, low.</summary>
    Wheels,
    /// <summary>Under the middle.</summary>
    Under,
}

/// <summary>
/// What a machine's sounds and visible signs ask of the thing that carries them (Framework 0.784.0). A host without it plays and shows nothing.
/// Presentation only: nothing here changes what a machine does.
/// </summary>
public interface IMachineSignals
{
    /// <summary>Which of two takes of a sound this machine plays (a vehicle's petrol engine has its own); a building plays the first.</summary>
    SoundDef? SoundFor(SoundDef? sound, SoundDef? petrol);

    /// <summary>Plays a sound once at the machine, unless it is settling after a load.</summary>
    void PlayOnce(SoundDef? sound);

    /// <summary>Keeps one loop of the machine's, named by key, playing while on holds.</summary>
    void Loop(object key, SoundDef? sound, bool on);

    /// <summary>A sign at once (a tyre blowing, a hose bursting), when the machine is on screen.</summary>
    void BurstSign(FxSign sign, int count);

    /// <summary>Keeps a fault's sign going while its stage lasts, renewed at each look.</summary>
    void HoldSign(object key, FxSign sign, float perHour);
}

/// <summary>One puff as a stage names it: the fleck, its tint, where on the machine, its size, and whether the wind carries it.</summary>
public readonly record struct FxSign(FleckDef Fleck, FxTint Tint, FxSpot At, float Scale, bool Drift);

/// <summary>
/// The colours of smoke and the other signs, by what burns (Framework 0.321.0 for vehicles; in the core from 0.784.0 so a building's signs take
/// the same colours with or without Vehicle Framework). Every colour is authored, a look to tune by eye; the hues are the smoke chemistry's
/// (blue oil, black fuel, white water). The first loaded instance wins; another mod may patch it in XML.
/// </summary>
public class PhobosMachineFxRulesDef : PhobosRulesDef
{
    public static PhobosMachineFxRulesDef Rules => Current<PhobosMachineFxRulesDef>();

    public Color oilSmoke = new(0.55f, 0.64f, 0.85f, 0.75f);
    public Color richSmoke = new(0.12f, 0.12f, 0.12f, 0.8f);
    public Color steam = new(1f, 1f, 1f, 0.55f);
    public Color brakeSmoke = new(0.85f, 0.85f, 0.85f, 0.6f);
    public Color acrid = new(0.6f, 0.55f, 0.45f, 0.7f);
    public Color fuel = new(0.15f, 0.12f, 0.08f, 0.7f);
    public Color tyreSmoke = new(0.9f, 0.9f, 0.9f, 0.7f);
    public Color debris = new(0.35f, 0.3f, 0.25f, 0.9f);

    public Color? ColourOf(FxTint tint) => tint switch
    {
        FxTint.OilSmoke => oilSmoke,
        FxTint.RichSmoke => richSmoke,
        FxTint.Steam => steam,
        FxTint.BrakeSmoke => brakeSmoke,
        FxTint.Acrid => acrid,
        FxTint.Fuel => fuel,
        FxTint.TyreSmoke => tyreSmoke,
        FxTint.Debris => debris,
        _ => null,
    };
}

/// <summary>The one way a sign becomes an emission, for vehicles and buildings alike (Framework 0.784.0).</summary>
public static class MachineFx
{
    /// <summary>How long a stage's puffs last after its last look: a little more than the rare tick that renews them.</summary>
    public const int HoldTicks = 300;

    /// <summary>Whether a building's signs are drawn: the player's "Building effects" at Light or Full (Framework 0.806.0; from 0.785.0 to then,
    /// "Fault signs on buildings"), read with or without Vehicle Framework. A fault's sign is a warning, never thinned at Light. A vehicle's
    /// signs follow "Vehicle effects" (VehicleFx).</summary>
    public static bool Shown => BuildingFx.Shown;

    /// <summary>A place on a machine: cells ahead of its middle, cells to its right, and how far a puff may land from it, from half its
    /// length and half its width along its heading.</summary>
    public static (float forward, float right, float spread) Place(float halfLength, float halfWidth, FxSpot spot) => spot switch
    {
        FxSpot.Exhaust => (-halfLength + 0.2f, halfWidth * 0.4f, 0.15f),
        FxSpot.Engine => (halfLength * 0.45f, 0f, halfWidth * 0.3f),
        FxSpot.Front => (halfLength - 0.2f, 0f, halfWidth * 0.3f),
        FxSpot.Wheels => (0f, 0f, Mathf.Max(halfLength, halfWidth) * 0.8f),
        FxSpot.Under => (0f, 0f, halfWidth * 0.35f),
        _ => (0f, 0f, Mathf.Max(halfLength, halfWidth) * 0.5f),
    };

    /// <summary>An emission of this sign on a machine of this size, at this rate.</summary>
    public static FxEmission Emission(FxSign sign, float halfLength, float halfWidth, float perHour)
    {
        (float forward, float right, float spread) = Place(halfLength, halfWidth, sign.At);
        FxEmission e = FxEmission.Of(sign.Fleck, perHour, sign.Scale);
        e.colour = PhobosMachineFxRulesDef.Rules.ColourOf(sign.Tint);
        e.forward = forward;
        e.right = right;
        e.spread = spread;
        e.drift = sign.Drift;
        e.speed = sign.Drift ? 0.3f : 0.6f;
        // A fault's sign is a warning: first at the emitter's cap (Framework 0.806.0, slice fx-s6), on a vehicle as on a building.
        e.rank = FxRank.Warning;
        return e;
    }

    /// <summary>A building's half length and width along its heading (its size is width by length facing north, as the game's is).</summary>
    public static (float halfLength, float halfWidth) Half(Thing thing)
    {
        IntVec2 size = thing.def.size;
        return (Mathf.Max(0.5f, size.z / 2f), Mathf.Max(0.5f, size.x / 2f));
    }

    /// <summary>Keeps a sign going on a thing while its stage lasts, unless the player switched signs off.</summary>
    public static void Hold(Thing thing, object key, FxEmission emission)
    {
        if (!Shown || !thing.Spawned) return;
        MapComponent_PhobosFx.For(thing.Map)?.Hold(thing, key, emission, HoldTicks);
    }

    /// <summary>A sign at once on a thing, unless the player switched signs off.</summary>
    public static void Burst(Thing thing, FxEmission emission, int count)
    {
        if (!Shown || !thing.Spawned) return;
        MapComponent_PhobosFx.For(thing.Map)?.Burst(thing, emission, count);
    }
}

/// <summary>Plays a sound once when the stage starts or the event fires (a tyre bursting, a hose giving way). A petrol engine plays
/// <c>soundPetrol</c> when given. Not a consequence, so it plays whatever the player's figures-only setting.</summary>
public class Effect_Sound : MachineEffect
{
    public SoundDef? sound;
    public SoundDef? soundPetrol;
    public override bool Consequential => false;

    public override void OnEnter(MachineContext context)
    {
        if (context.Host is IMachineSignals signals) signals.PlayOnce(signals.SoundFor(sound, soundPetrol));
    }
}

/// <summary>Keeps a sound looping while the stage lasts (coolant boiling, an engine knocking, a pump straining), and with
/// <c>whileEngineRunning</c> only while the machine's drive runs. With a <c>when</c> it stops at the next look after <c>when</c> turns false and
/// starts again once it turns true, and the stage ending stops it whatever <c>when</c> says (the owner's card of 28 Nov 2026). It picks up
/// again after a load at the next look.</summary>
public class Effect_SoundLoop : MachineEffect
{
    public SoundDef? sound;
    public SoundDef? soundPetrol;
    public bool whileEngineRunning;
    public override bool Consequential => false;
    protected override bool ReadsOwnWhen => true;

    public override void OnEnter(MachineContext context) => Update(context);
    public override void Apply(MachineContext context, float hours) => Update(context);

    public override void OnExit(MachineContext context)
    {
        if (context.Host is IMachineSignals signals) signals.Loop(this, null, false);
    }

    void Update(MachineContext context)
    {
        if (context.Host is not IMachineSignals signals) return;
        signals.Loop(this, signals.SoundFor(sound, soundPetrol), (!whileEngineRunning || context.Host is IMachineDrive { DriveRunning: true }) && (when == null || when.Holds(context)));
    }
}

/// <summary>
/// Puffs from the machine while the stage lasts, or once when it starts or the event fires (<c>burst</c>), so its state shows on the map
/// (Framework 0.321.0, the owner's cards of 26 Nov 2026; in the core from 0.784.0). <c>tint</c> colours it by what burns (blue oil, black
/// fuel, white water); <c>at</c> places it on the machine; <c>drift</c> lets the map's wind carry it. The core's emitter draws it evenly
/// between looks, on screen only.
/// </summary>
public class Effect_Fleck : MachineEffect
{
    public FleckDef? fleck;
    public float perHour = 20f;
    public float scale = 1f;
    public FxTint tint = FxTint.Plain;
    public FxSpot at = FxSpot.Body;
    /// <summary>How many at once when the stage starts or the event fires; 0 for none.</summary>
    public int burst;
    /// <summary>Carried off by the wind (smoke, steam); false for sparks and drips, thrown from their place.</summary>
    public bool drift = true;
    public override bool Consequential => false;

    FxSign Sign => new(fleck!, tint, at, scale, drift);

    public override void OnEnter(MachineContext context)
    {
        if (fleck == null || burst <= 0 || context.Host is not IMachineSignals signals) return;
        signals.BurstSign(Sign, burst);
    }

    public override void Apply(MachineContext context, float hours)
    {
        if (fleck == null || perHour <= 0f || context.Host is not IMachineSignals signals) return;
        signals.HoldSign(this, Sign, perHour);
    }
}
