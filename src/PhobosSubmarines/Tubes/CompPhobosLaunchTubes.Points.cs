using System.Collections.Generic;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Launch;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Her tubes as launch points (Framework 0.846.0; LC7a, LC7b and LC13a in docs/development/launch-control.md): one each, numbered in the order she lists them, so a
/// planned launch may go from her, and a satellite of hers takes the heading planned for it. A tube keeps its load as a kind and a count, so nothing
/// fitted goes up from one, and a mission is matched to it by its kind alone. Her own Fire button still sends a satellite a random way.
/// <para>Since Framework 0.852.0 (LC28b) each is a strike point as well: a planned strike leaves from her once her own crew has turned its keys.</para>
/// <para>Nothing new is saved. Cost: nothing unless a mission goes from her, and then a short list of her tubes every 250 ticks once its time nears.</para>
/// </summary>
public partial class CompPhobosLaunchTubes
{
    PlanetTile IPhobosLaunchHull.LaunchTile => From;

    bool IPhobosLaunchHull.HiddenFromAbove => Submersibles.IsHidden(Vehicle);

    int IPhobosLaunchHull.LastAtHome => KnownArms.LiesAtHome(Vehicle) ? Find.TickManager.TicksGame : lastAtHome;

    IEnumerable<IPhobosLaunchPoint> IPhobosLaunchHull.LaunchPoints
    {
        get
        {
            for (int i = 0; i < Props.tubes; i++) yield return new Tube(this, i);
        }
    }

    /// <summary>Sends up the satellite in one tube, on a planned heading or into a slot. False, and the tube as it was, when it cannot go.</summary>
    bool FireOrbitAimed(int tube, ThingDef which, float headingRadians, float slotDegrees)
    {
        PlanetTile from = From;
        if (OrbitLoads.PutUpAimed is not { } putUp || TakeOne(which, tube) is not { } load) return false;
        if (!putUp(load, from, Vehicle.LabelCap, headingRadians, slotDegrees))
        {
            tubes[tube] = load.defName;
            counts[tube]++;
            return false;
        }
        PlayLaunch();
        if (Seen.Wants("framework.tube-orbit", Vehicle, "planned"))
            Seen.Note("framework.tube-orbit", Vehicle, load.label + " from " + Vehicle.LabelShort, "planned",
                new[] { new KeyValuePair<string, double>("heading", headingRadians * Mathf.Rad2Deg) });
        return true;
    }

    /// <summary>One of her tubes. Made as it is asked for and never kept: what it says is read from her.</summary>
    sealed class Tube : IPhobosCrewedStrikePoint
    {
        readonly CompPhobosLaunchTubes boat;

        public Tube(CompPhobosLaunchTubes boat, int slot)
        {
            this.boat = boat;
            Slot = slot;
        }

        public Thing Owner => boat.Vehicle;
        public int Slot { get; }
        public PlanetTile Tile => boat.From;
        public int PadNumber => Slot + 1;
        public string PadName => "PhobosTubes_TubeName".Translate(PadNumber.Named("NUMBER"), boat.Vehicle.LabelShortCap.Named("BOAT")).Resolve();
        public ThingDef? Held => boat.Tubes[Slot];
        public IReadOnlyCollection<string>? HeldParts => null;
        public ThingDef? ChosenLoad => null;
        // Her tubes are loaded from her hold, on her own order.
        public bool FreeToAsk => false;
        public void AskFor(ThingDef item) { }
        public BayState Bay => boat.Seal[Slot];
        public bool MadeFor(ThingDef item) => TubeLoad(item);
        public bool CanTake(ThingDef item) => boat.Seal.IsOpen(Slot) && MadeFor(item);

        public IEnumerable<LaunchCheck> Checks()
        {
            ThingDef? held = Held;
            if (BaySealing.StateText(boat.Seal, Slot) is { } state) yield return new LaunchCheck("Sealed", state, "PhobosBaySeal_Check".Translate().Resolve());
            yield return new LaunchCheck("NotLoaded", held != null ? null : "PhobosTubes_Empty".Translate().Resolve(), "PhobosSpace_Check_NotLoaded".Translate().Resolve());
            // Only named while it holds her: a lamp for it would say nothing on every other day.
            if (WaterCases.HeldWhy(boat.Vehicle) is { } heldAt) yield return new LaunchCheck("Port", heldAt, "PhobosTubes_Check_Port".Translate().Resolve());
            yield return new LaunchCheck("Depth", boat.DepthRefusal(), "PhobosTubes_Check_Depth".Translate().Resolve());
            yield return new LaunchCheck("Steady", boat.SteadyRefusal(), "PhobosTubes_Check_Steady".Translate().Resolve());
            yield return new LaunchCheck("Ice", boat.IceRefusal(), "PhobosTubes_Check_Ice".Translate().Resolve());
            yield return new LaunchCheck("Place", boat.From.Valid ? null : "PhobosLaunchBay_NotHere".Translate().Resolve(), "PhobosTubes_Check_Place".Translate().Resolve());
            if (Kind(held, LaunchLoadKind.Orbit))
                yield return new LaunchCheck("Orbit", OrbitLoads.Refusal(boat.From) ?? (OrbitLoads.PutUpAimed == null ? "PhobosTubes_NoOrbit".Translate().Resolve() : null),
                    "PhobosTubes_Check_Orbit".Translate().Resolve());
            else if (Kind(held, LaunchLoadKind.Strike))
                yield return new LaunchCheck("Keys", TwoKeys.AboardRefusal(KeyCrew), "PhobosTubes_Check_Keys".Translate().Resolve());
        }

        public IReadOnlyList<Pawn> KeyCrew => HerWatch.KeyCandidates(boat.Vehicle);

        // Every tube is at one panel, so a salvo's strikes wait there together; this tube's is the first that wants what it holds.
        public PhobosStrikeMission? WaitingFor => PhobosStrikeMission.WaitingAt(boat.Vehicle) is { } strike && strike.item == Held ? strike : null;

        public string CallKeys(PhobosStrikeMission mission) => TwoKeys.TurnAboard(boat.Vehicle, mission, KeyCrew).Says;

        public bool CanTakeOut => true;
        public string? TakeOut() => boat.UnloadTube(Slot) is > 0 and var count ? "PhobosTubes_Unloaded".Translate(count.Named("COUNT")).Resolve() : null;

        public bool LaunchFor(PhobosMission mission)
        {
            if (Held is not { } held || held != mission.item || LaunchPoints.Why(this) != null) return false;
            return mission switch
            {
                PhobosOrbitMission orbit => Kind(held, LaunchLoadKind.Orbit) && boat.FireOrbitAimed(Slot, held, orbit.headingDegrees * Mathf.Deg2Rad, orbit.slotDegrees),
                PhobosStrikeMission strike => boat.Strike(held, strike.target, Slot),
                _ => false,
            };
        }
    }
}
