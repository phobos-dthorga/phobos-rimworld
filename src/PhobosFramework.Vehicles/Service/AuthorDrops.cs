using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Potemkin Villager's own map airdrop, on the C-130 and C-295, by our wind and landings (Framework 0.857.0; the owner's answer of 22 Dec 2026,
/// "Our wind and landings, as a setting", off by default; docs/development/c130-airdrops-beside-ours.md, "Our rules on his drops"). His passes,
/// his choosing, his free parachutes and his pictures stay his. Off, every hook here returns at once.
/// <para>The code exists in two copies, one in the C-130's mod and one in Supplemental Framework for VTOL Vehicle, which swaps in its own while
/// its takeover is on; both are hooked and only one ever runs. Read 22 Dec 2026 from the builds of 18 and 22 Dec. Every lookup names its type
/// and member in full, so <c>scripts/check-targets.py</c> checks them. He updates often: a copy whose members are not all as read is left alone
/// whole, wind and landings together, and one line in the log says so.</para>
/// <para>Cost: nothing but a setting read when a load is let go or lands.</para>
/// </summary>
public static class AuthorDrops
{
    /// <summary>The mod whose aircraft carry his airdrop.</summary>
    public const string PackageId = "potemkinvillager.c130hercules";

    /// <summary>He looks for open ground this far from a load's spot (his LandingCell), so a spot of ours always has some within it.</summary>
    const float HisOpenGroundCells = 5f;

    /// <summary>A drop's wind is told once: not again for this aircraft and kind until this long after the last load, ticks (authored).</summary>
    const int TellAgainTicks = 2500;

    sealed class Copy
    {
        public Type Comp = null!;
        public MethodInfo Release = null!, PersonLands = null!, VehicleLands = null!;
        public FieldInfo Kind = null!, Chutes = null!, Radius = null!;
    }

    static List<Copy>? copies;
    static bool changed;

    static List<Copy> Copies
    {
        get
        {
            if (copies != null) return copies;
            copies = new List<Copy>();
            try
            {
                Add(AccessTools.TypeByName("VTOLSupplemental.Roles.CompAirdrop"), AccessTools.Method("VTOLSupplemental.Roles.CompAirdrop:ReleaseOne"),
                    AccessTools.Field("VTOLSupplemental.Roles.CompAirdrop:kind"), AccessTools.Field("VTOLSupplemental.Roles.CompAirdrop:runChutes"),
                    AccessTools.Field("VTOLSupplemental.Roles.CompProperties_Airdrop:scatterRadius"),
                    AccessTools.Method("VTOLSupplemental.Roles.Skyfaller_Parachute:Impact"), AccessTools.Method("VTOLSupplemental.Roles.Skyfaller_VehicleDrop:Impact"));
                Add(AccessTools.TypeByName("C130Hercules.CompAirdrop"), AccessTools.Method("C130Hercules.CompAirdrop:ReleaseOne"),
                    AccessTools.Field("C130Hercules.CompAirdrop:kind"), AccessTools.Field("C130Hercules.CompAirdrop:runChutes"),
                    AccessTools.Field("C130Hercules.CompProperties_Airdrop:scatterRadius"),
                    AccessTools.Method("C130Hercules.Skyfaller_Parachute:Impact"), AccessTools.Method("C130Hercules.Skyfaller_VehicleDrop:Impact"));
            }
            catch (AmbiguousMatchException)
            {
                changed = true;
            }
            // Either copy may be the one that runs, so one changed stands both down: half his aircraft on our rules would be a puzzle.
            if (changed) copies.Clear();
            if (copies.Count == 0 && ModsConfig.IsActive(PackageId))
            {
                changed = true;
                VehicleSystemsMod.Logger.WarnOnce("The C-130's and C-295's own airdrop has changed: its drops stay as their author made them, whatever the setting for our wind and landings says.");
            }
            return copies;
        }
    }

    static void Add(Type? comp, MethodInfo? release, FieldInfo? kind, FieldInfo? chutes, FieldInfo? radius, MethodInfo? person, MethodInfo? vehicle)
    {
        if (comp == null) return;
        // DeclaringType: a landing method he no longer overrides would be found on the game's own skyfaller, and every skyfaller hooked.
        if (release?.DeclaringType != comp || release.GetParameters() is not { Length: 1 } spot || spot[0].ParameterType != typeof(Vector3)
            || kind == null || chutes?.FieldType != typeof(bool) || radius?.FieldType != typeof(float)
            || person?.DeclaringType is not { Name: "Skyfaller_Parachute" } || vehicle?.DeclaringType is not { Name: "Skyfaller_VehicleDrop" })
        {
            changed = true;
            return;
        }
        copies!.Add(new Copy { Comp = comp, Release = release, Kind = kind, Chutes = chutes, Radius = radius, PersonLands = person, VehicleLands = vehicle });
    }

    /// <summary>Whether his code is as we read it, so the setting does something. False, too, without his mod.</summary>
    public static bool Hooked => Copies.Count > 0;

    /// <summary>Whether his drops follow our rules now.</summary>
    static bool On => VehicleSystemsMod.Settings.authorDropsOurRules;

    internal static IEnumerable<MethodBase> Releases => Copies.Select(c => c.Release);
    internal static IEnumerable<MethodBase> Landings => Copies.SelectMany(c => new[] { c.PersonLands, c.VehicleLands });

    // ---- The wind ----

    static readonly Dictionary<(int, ParachuteLoad), int> told = new();

    /// <summary>
    /// Where a load of his comes down, in our wind. His spot is on the line the player drew, with his own scatter in it; as with our own drops
    /// the crew lets go upwind for the drift, and what is left is the scatter that grows with it. A spot with no open ground by it (or, for a
    /// vehicle, no room) is not used: the load keeps his, so no pass is wasted and nothing is set down in a wall by our doing.
    /// </summary>
    internal static Vector3 Blown(ThingComp comp, Vector3 spot)
    {
        if (!On || comp.parent is not VehiclePawn { Spawned: true } aircraft) return spot;
        Copy? his = Copies.FirstOrDefault(c => c.Comp.IsInstanceOfType(comp));
        if (his == null || AuthorDropRule.Load(his.Kind.GetValue(comp)?.ToString(), his.Chutes.GetValue(comp) is true) is not { } load) return spot;
        Map map = aircraft.Map;
        IntVec3 aim = spot.ToIntVec3();
        float drift = PhobosParachuteFaller.DriftCells(map, load, (float)ParachuteRule.For(load).PlannedFeet);
        float hisCells = his.Radius.GetValue(comp.props) is float cells ? cells : 0f;
        float more = (float)AuthorDropRule.MoreScatter(drift, DropZoneMarkers.ScatterShare(map, aim), hisCells);
        DropZoneMarkers.Puff(map, aim);
        if (more <= 0f) return spot;
        Tell(aircraft, load, map, hisCells + more);
        Vector2 spread = Rand.InsideUnitCircle * more;
        var blown = new Vector3(Mathf.Clamp(spot.x + spread.x, 1f, map.Size.x - 1.01f), spot.y, Mathf.Clamp(spot.z + spread.y, 1f, map.Size.z - 1.01f));
        return Room(aircraft, load, map, blown.ToIntVec3()) ? blown : spot;
    }

    static bool Room(VehiclePawn aircraft, ParachuteLoad load, Map map, IntVec3 at)
    {
        if (load == ParachuteLoad.Vehicle)
        {
            if (VehicleHolds.Held(aircraft).FirstOrDefault() is not { } held) return false;
            // He tries it both ways round.
            return SlingPlacement.TryFindClear(held.VehicleDef, Rot4.North, map, at, HisOpenGroundCells, CellRect.Empty, out _)
                || SlingPlacement.TryFindClear(held.VehicleDef, Rot4.East, map, at, HisOpenGroundCells, CellRect.Empty, out _);
        }
        return GenRadial.RadialCellsAround(at, HisOpenGroundCells, true).Any(c => c.InBounds(map) && c.Standable(map) && !c.Roofed(map) && !c.Fogged(map));
    }

    /// <summary>Says, as a drop starts, how far the wind may put its loads from the line: his targeter does not know of the wind.</summary>
    static void Tell(VehiclePawn aircraft, ParachuteLoad load, Map map, float reach)
    {
        int now = Find.TickManager.TicksGame;
        var key = (aircraft.thingIDNumber, load);
        bool again = told.TryGetValue(key, out int last) && now >= last && now - last < TellAgainTicks;
        told[key] = now;
        if (again) return;
        float knots = PhobosWind.Knots(map);
        Messages.Message("PhobosAirdrop_MsgAuthorWind".Translate(aircraft.LabelShort.Named("VEHICLE"), Mathf.RoundToInt(knots).Named("KNOTS"),
                Mathf.CeilToInt(reach).Named("CELLS")).Resolve(), aircraft,
            knots > ParachuteRule.For(load).WindLimitKnots ? MessageTypeDefOf.CautionInput : MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.On)
        {
            string variant = load.ToString().ToLowerInvariant();
            if (Seen.Wants("airdrop.author-wind", aircraft, variant))
                Seen.Note("airdrop.author-wind", aircraft, variant: variant, values: new[] { new KeyValuePair<string, double>("knots", knots),
                    new KeyValuePair<string, double>("reach", reach) });
        }
    }

    // ---- The landing ----

    /// <summary>Who and what a load of his is about to put down: looked at before his landing, which empties it.</summary>
    internal sealed class Coming
    {
        public Map Map = null!;
        public IntVec3 At;
        public List<Pawn> Loads = null!;
    }

    /// <summary>The people or vehicle in a load about to land, or null when it is none of ours to touch: the setting off, only cargo inside, or
    /// a load of another kind built on his (his ejection seats' canopy lands through the same method).</summary>
    internal static Coming? Before(object faller, MethodBase landing)
    {
        if (!On || faller is not Skyfaller load || load.GetType() != landing.DeclaringType || load.Map is not { } map) return null;
        List<Pawn> pawns = load.innerContainer.OfType<Pawn>().ToList();
        return pawns.Count == 0 ? null : new Coming { Map = map, At = load.Position, Loads = pawns };
    }

    internal static void After(Coming? coming)
    {
        if (coming != null) ParachuteLanding.LandedByAnother(coming.Loads, coming.Map, coming.At);
    }
}

/// <summary>Moves where a load of his lands, as he lets it go, by our wind (<see cref="AuthorDrops"/>). Private methods of his, by name.</summary>
[HarmonyPatch]
static class AuthorDropWind
{
    static bool Prepare() => AuthorDrops.Hooked;

    static IEnumerable<MethodBase> TargetMethods() => AuthorDrops.Releases;

    static void Prefix(object __instance, ref Vector3 __0)
    {
        if (__instance is ThingComp comp) __0 = AuthorDrops.Blown(comp, __0);
    }
}

/// <summary>Adds our landing risks after his own landing of people and of a vehicle (<see cref="AuthorDrops"/>). Nothing of his is skipped.</summary>
[HarmonyPatch]
static class AuthorDropLanding
{
    static bool Prepare() => AuthorDrops.Hooked;

    static IEnumerable<MethodBase> TargetMethods() => AuthorDrops.Landings;

    static void Prefix(object __instance, MethodBase __originalMethod, out AuthorDrops.Coming? __state) => __state = AuthorDrops.Before(__instance, __originalMethod);

    static void Postfix(AuthorDrops.Coming? __state) => AuthorDrops.After(__state);
}
