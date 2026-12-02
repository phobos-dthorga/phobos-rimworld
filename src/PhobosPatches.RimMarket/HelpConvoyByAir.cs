using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Shared;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.RimMarketPatches;

/// <summary>
/// D'thorga Patches' RimMarket part (from 0.54.0; the owner's card of 1 Dec 2026, "Our own small tie-in"), loaded only while RimMarket and
/// Vehicle Framework are both active. Not a fix of anyone's fault: a bridge between two mods that do not know each other. RimMarket offers
/// "Help the convoy" at an ambushed trade convoy only to a caravan on the ground (its convoy's caravan menu); Vehicle Framework gives an
/// aircraft in flight landing choices only at places with a map, so at a convoy it offers just "Form caravan here".
/// </summary>
public class RimMarketPatchesMod : Mod
{
    /// <summary>The Harmony ID is the packageId, shared by every part; never change it once the mod is published.</summary>
    public const string PackageId = "PhobosDthorga.Patches";
    public const string ModVersion = "0.55.0";
    public const string LogPrefix = "[D'thorga Patches]";

    public RimMarketPatchesMod(ModContentPack content) : base(content)
    {
        HarmonyPatchApplier.ApplyEach(new Harmony(PackageId), typeof(RimMarketPatchesMod).Assembly, LogPrefix);
        LongEventHandler.ExecuteWhenFinished(() =>
        {
            var report = new LoadReport(LogPrefix, ModVersion, "RimMarket");
            const string feature = "aircraft in flight can help an ambushed trade convoy";
            if (RimMarketConvoys.Found) report.On(feature);
            else report.Off(feature, "RimMarket's convoy was not found by name; this RimMarket may have changed");
            report.Log();
        });
    }
}

/// <summary>
/// RimMarket's convoy and its battle, found by name (RimMarket 1.0.20, decompiled for research 16 Nov 2026): the convoy world object
/// (RimMarket.Routes.TradeConvoy), whether a caravan may help it now (ConvoyBattleUtility.CanHelp), and joining its fight
/// (ConvoyBattleUtility.Arrive), the very calls RimMarket's own "Help the convoy" makes. Absent, nothing of ours shows.
/// </summary>
public static class RimMarketConvoys
{
    static readonly Type? convoyType = AccessTools.TypeByName("RimMarket.Routes.TradeConvoy");
    static readonly Type? battleUtility = AccessTools.TypeByName("RimMarket.Routes.ConvoyBattleUtility");
    static readonly MethodInfo? canHelp = convoyType == null ? null : AccessTools.Method(battleUtility, "CanHelp", new[] { convoyType });
    static readonly MethodInfo? arrive = convoyType == null ? null : AccessTools.Method(battleUtility, "Arrive", new[] { convoyType, typeof(Caravan) });

    public static bool Found => convoyType != null && canHelp != null && arrive != null;

    public static bool IsConvoy(WorldObject? thing) => thing != null && convoyType != null && convoyType.IsInstanceOfType(thing);

    /// <summary>RimMarket's own answer: whether a caravan may help this convoy now (under attack, the fight not lost, not an enemy's).</summary>
    public static FloatMenuAcceptanceReport CanHelp(WorldObject convoy) =>
        Found && IsConvoy(convoy) && canHelp!.Invoke(null, new object[] { convoy }) is FloatMenuAcceptanceReport report ? report : false;

    /// <summary>Joins the convoy's fight with this caravan, as RimMarket's own arrival does.</summary>
    public static void Arrive(WorldObject convoy, Caravan caravan)
    {
        if (Found && IsConvoy(convoy)) arrive!.Invoke(null, new object[] { convoy, caravan });
    }
}

/// <summary>
/// An aircraft's landing choices at a world-map place (Vehicle Framework's LaunchProtocol.GetArrivalOptions, which no protocol overrides):
/// at an ambushed RimMarket convoy that RimMarket would let a caravan help, one more choice, to land beside it and join the fight. A
/// postfix that only adds; any other target is untouched.
/// </summary>
[HarmonyPatch(typeof(LaunchProtocol), nameof(LaunchProtocol.GetArrivalOptions))]
public static class Patch_LaunchProtocol_GetArrivalOptions_HelpConvoy
{
    public static IEnumerable<ArrivalOption> Postfix(IEnumerable<ArrivalOption> __result, GlobalTargetInfo target, VehiclePawn ___vehicle)
    {
        foreach (ArrivalOption option in __result) yield return option;
        if (!RimMarketConvoys.IsConvoy(target.WorldObject) || ___vehicle == null || !RimMarketConvoys.CanHelp(target.WorldObject).Accepted) yield break;
        yield return new ArrivalOption("PhobosPatches_HelpConvoyByAir".Translate(), new ArrivalAction_PhobosHelpConvoy(___vehicle, target.WorldObject));
    }
}

/// <summary>
/// Landing to help a RimMarket convoy (D'thorga Patches 0.54.0): the aircraft lands as a caravan on the convoy's tile, then joins the fight
/// as a caravan on the ground would, through RimMarket's own arrival. A fight over by then is said, and the aircraft stays a caravan there.
/// </summary>
public class ArrivalAction_PhobosHelpConvoy : VehicleArrivalAction
{
    WorldObject? convoy;

    public ArrivalAction_PhobosHelpConvoy() { }

    public ArrivalAction_PhobosHelpConvoy(VehiclePawn vehicle, WorldObject convoy) : base(vehicle) => this.convoy = convoy;

    public override void Arrived(GlobalTargetInfo target)
    {
        AerialVehicle?.SwitchToCaravan();
        if (vehicle.GetVehicleCaravan() is not { } caravan) return;
        if (convoy == null || convoy.Destroyed || !RimMarketConvoys.CanHelp(convoy).Accepted)
        {
            Messages.Message("PhobosPatches_HelpConvoyOver".Translate(vehicle.LabelShort.Named("VEHICLE")), caravan, MessageTypeDefOf.NeutralEvent, false);
            return;
        }
        Seen.Note("patches.rimmarket-help-by-air", vehicle, convoy.LabelCap);
        RimMarketConvoys.Arrive(convoy, caravan);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref convoy, "PhobosPatches_Convoy");
    }
}
