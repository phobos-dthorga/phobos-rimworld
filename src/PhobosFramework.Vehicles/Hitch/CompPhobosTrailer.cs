using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A trailer (Framework 0.101.0, the hitch's slice 2; docs/development/vehicle-hitch-design.md): a vehicle with no engine and no seats that a
/// vehicle with a hitch can tow. Its two lengths set how it follows: from the hitch to its axle, and from the axle to the middle of its
/// picture. Named in a trailer's own Def, so other modders can make trailers in XML.
/// </summary>
public sealed class CompProperties_PhobosTrailer : CompProperties
{
    /// <summary>From the hitch to the trailer's axle, in cells (the drawbar and the front of the deck). The trailer's middle stands
    /// <c>hitchToAxle - axleToCentre</c> behind the hitch: measure both from the picture, so its drawbar's eye sits on the hitch.</summary>
    public float hitchToAxle = 3.2f;
    /// <summary>From the axle forward to the middle of the trailer's picture, in cells (the middle of a tandem pair for two axles).</summary>
    public float axleToCentre = 0.2f;
    /// <summary>The most the trailer may stand turned from the vehicle towing it, in degrees (authored, not a force).</summary>
    public float jackKnifeDegrees = 70f;
    /// <summary>An articulated vehicle's rear half (Framework 0.194.0, the Thane T400): its wheels are driven, so its own weight counts as the
    /// vehicle's grip, not as weight towed (TowRule.DrivenSplit). What it tows behind it is still towed.</summary>
    public bool drivenAxle;
    /// <summary>The trailer's part whose loss leaves nothing to hitch to; empty for none.</summary>
    public string drawbarPart = "Drawbar";
    /// <summary>A working trailer is set up by a colonist, not by a crew it does not have (Framework 0.111.0; docs/development/vehicle-trailers.md, B0.1):
    /// the work to set it up and to pack it up, at a colonist's construction speed (authored).</summary>
    public float setUpWork = 1500f;
    public float packUpWork = 1000f;
    /// <summary>
    /// Its deck takes camp gear (Framework 0.216.0; the owner, 22 Nov 2026: a camper trailer): it gets a roof mount and a side rail for the roof
    /// tent and the awning, and the camp order, which sets out those and the swags in its cargo beside it once it stands unhitched. For a plain
    /// deck; a tank or a kitchen has no room for a tent on top.
    /// </summary>
    public bool campDeck;
    /// <summary>
    /// Its side takes camp gear (Framework 0.217.0; the owner, 22 Nov 2026: tank trailers, the field kitchen and the shower trailer): it gets a
    /// side rail for an awning or a tent, and the camp order. Nothing goes on top: a tank or a kitchen's body has no room for a tent there.
    /// </summary>
    public bool campSide;

    public CompProperties_PhobosTrailer() => compClass = typeof(CompPhobosTrailer);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (hitchToAxle <= 0f) yield return "hitchToAxle must be above 0";
        // Nought is the rigid linkage: an implement held straight behind (the fault-read of 21 Nov 2026: it had been refused).
        if (jackKnifeDegrees < 0f || jackKnifeDegrees > 180f) yield return "jackKnifeDegrees must be between 0 and 180";
        if (setUpWork <= 0f || packUpWork <= 0f) yield return "setUpWork and packUpWork must be above 0";
    }
}

/// <summary>
/// The trailer's side of a hitch: what it says, and the unhitch button. The vehicle towing it holds the hitch (CompPhobosHitch). Since Framework 0.111.0 it
/// also holds the trailer's own pipes beneath it (a trailer has none of our vehicle systems to hold them): a water bowser parked on its own lays plumbing
/// across its footprint as any vehicle of ours does, and takes it up when it is hitched (owner's rule: anything that takes water or piping has its own pipes
/// beneath it).
/// </summary>
public sealed class CompPhobosTrailer : VehicleComp, VehiclePipes.IHost
{
    /// <summary>How often, in rare ticks, a parked trailer looks at its pipes, as our vehicles do (about every half an hour).</summary>
    const int RareTicksPerPipeLook = 8;

    readonly VehiclePipes.Store pipes = new();
    int pipeLooks;

    public CompProperties_PhobosTrailer Props => (CompProperties_PhobosTrailer)props;

    /// <summary>The vehicle towing this trailer now, or null.</summary>
    public CompPhobosHitch? TowedBy => Hitches.Towing(Vehicle);

    /// <summary>Whether the trailer's drawbar is gone, so there is nothing to hitch to.</summary>
    public bool DrawbarBroken =>
        !Props.drawbarPart.NullOrEmpty() && Vehicle.statHandler?.GetComponent(Props.drawbarPart) is { } part && part.HealthPercent <= 0f;

    // ---- Its own pipes (VehiclePipes.IHost) ----

    public Phobos.Framework.Persistence.PipeUnderlay Underlay(string key) => pipes.Get(key);

    public List<KeyValuePair<string, Phobos.Framework.Persistence.PipeUnderlay>> UnderlaysStartingWith(string prefix) => pipes.StartingWith(prefix);

    /// <summary>The player's, on a map, not towed: a trailer has no engine, so it is parked whenever nothing pulls it.</summary>
    public bool ParkedForPipes => Phobos.Framework.Rules.UndersideRule.Lays(Vehicle.Spawned, Vehicle.Faction == Faction.OfPlayer, TowedBy != null);

    /// <summary>A trailer has no fuel tank of its own for a line to fill.</summary>
    public string? PipeFuelLine { get; set; }

    /// <summary>Lays or takes up its pipes now: hitched, unhitched, set up or a load chosen.</summary>
    public void LookAtPipes()
    {
        pipeLooks = 0;
        VehiclePipes.Update(this);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (++pipeLooks < RareTicksPerPipeLook) return;
        pipeLooks = 0;
        VehiclePipes.Update(this);
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        // Never from here directly (AGENTS.md: nothing is spawned from PostSpawnSetup): once every thing stands.
        if (respawningAfterLoad) LongEventHandler.ExecuteWhenFinished(SettlePipesAfterLoad);
    }

    void SettlePipesAfterLoad()
    {
        if (!Vehicle.Spawned) return;
        VehiclePipes.AfterLoad(this);
        VehiclePipes.Update(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        if (mode != DestroyMode.WillReplace) VehiclePipes.Leave(this);
        base.PostDeSpawn(map, mode);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        pipes.Expose("PhobosTrailer_PipeUnderlays");
    }

    // ---- It never drives itself ----

    /// <summary>
    /// A trailer has no engine and no seat: it moves only on a hitch. Vehicle Framework takes a vehicle with no driver's seat for one that
    /// needs no driver (VehiclePawn.RecacheMovementPermissions), so without this a parked plough, cart or rear half could be drafted and
    /// driven off by itself (the fault-read of 21 Nov 2026, H3). The hitch moves it by setting its place, which asks neither of these.
    /// </summary>
    string NoEngine => "PhobosHitch_NoEngine".Translate(Vehicle.LabelShort.Named("TRAILER")).Resolve();

    public override AcceptanceReport CanDraft() => new AcceptanceReport(NoEngine);

    public override AcceptanceReport CanMove(FloatMenuContext context) => new AcceptanceReport(NoEngine);

    // ---- What the player sees ----

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (Seen.On) NoteUndraftable();
        if (Vehicle.Faction != Faction.OfPlayer || TowedBy is not { } hitch) yield break;
        // Framework 0.195.0: an articulated vehicle's rear half offers no Unhitch.
        if (Couplings.Permanent(Vehicle)) yield break;
        yield return hitch.UnhitchGizmo();
    }

    /// <summary>Test row 133: an unhitched trailer selected on the map, by Vehicle Framework's own answer (what greys its draft button) and its
    /// own state: refused, and not drafted.</summary>
    void NoteUndraftable()
    {
        if (Vehicle.Faction != Faction.OfPlayer || !Vehicle.Spawned || TowedBy != null) return;
        AcceptanceReport draft = Vehicle.CanDraft();
        bool refused = !draft.Accepted && !Vehicle.Drafted;
        if (Seen.WantsResult("trailers.lone-not-drafted", refused, Vehicle)) Seen.Result("trailers.lone-not-drafted", refused, Vehicle, draft.Reason);
    }

    public override string? CompInspectStringExtra()
    {
        if (KitGuard.Resting(GuardKey)) return KitGuard.FallbackText;
        try
        {
            if (TowedBy is { } hitch) return "PhobosHitch_InspectTowedBy".Translate(hitch.Vehicle.LabelShort.Named("TRACTOR")).Resolve();
            if (DrawbarBroken) return "PhobosHitch_InspectDrawbarBroken".Translate().Resolve();
            // Framework 0.182.0: the coupling it is towed by, when it names one.
            return Couplings.TowedLine(Vehicle);
        }
        catch (System.Exception e) { KitGuard.Report(GuardKey, e); return null; }
    }

    const string GuardKey = "A trailer's line";
}
