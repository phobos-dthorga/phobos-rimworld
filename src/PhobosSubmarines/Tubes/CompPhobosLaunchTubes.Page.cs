using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.Sea;
using RimWorld.Planet;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What launch control's page about her asks (Framework 0.852.0; LC24 to LC30 in docs/development/launch-control.md): how many each tube holds, her lamps,
/// her patrol box, whether her standing order is sealed, and what her last loud noise gave away. The page reads it and sets nothing but the box.
/// <para>What stops a launch (depth, holding steady, ice, keys) is her tubes' own checks too; the fix and her damage only warn. <b>The fix is not
/// worked out by anything yet</b> (SB46), so its lamp says so and is never green.</para>
/// <para>Saved: her box, by its two corners. Cost: nothing until read; the lamps then walk her crew once and her holed compartments once.</para>
/// </summary>
public partial class CompPhobosLaunchTubes : IPhobosLaunchBoat
{
    PlanetTile patrolFirst = PlanetTile.Invalid, patrolSecond = PlanetTile.Invalid;
    /// <summary>Not saved: found again from the corners when asked for.</summary>
    PlanetTile patrolMiddle = PlanetTile.Invalid;

    public PatrolBox? Patrol => patrolFirst.Valid && patrolSecond.Valid ? new PatrolBox(patrolFirst, patrolSecond) : null;

    public PlanetTile PatrolMiddle
    {
        get
        {
            if (!patrolMiddle.Valid && Patrol is { } box) patrolMiddle = PatrolBoxes.MiddleOf(box);
            return patrolMiddle;
        }
    }

    public void SetPatrol(PatrolBox? box)
    {
        (patrolFirst, patrolSecond, patrolMiddle) = (box?.First ?? PlanetTile.Invalid, box?.Second ?? PlanetTile.Invalid, PlanetTile.Invalid);
        string variant = box != null ? "drawn" : "removed";
        if (Seen.Wants("framework.patrol-box", Vehicle, variant)) Seen.Note("framework.patrol-box", Vehicle, Vehicle.LabelShort, variant);
    }

    public int CountIn(int slot)
    {
        Fit();
        return slot >= 0 && slot < counts.Count ? counts[slot] : 0;
    }

    public (SealedOrder State, int WrittenTick) Sealed =>
        (order == StandingOrderKind.None ? SealedOrder.None : orderOpen ? SealedOrder.Open : SealedOrder.Sealed, orderWritten);

    public BoatExposure? Exposure
    {
        get
        {
            if (Submersibles.CompOf(Vehicle) is not { LoudUntil: > 0 } boat) return null;
            int known = boat.LoudUntil + FrameworkSeaDefOf.PhobosFramework_WayHeardAtSea.LastingTicks;
            if (Find.TickManager.TicksGame >= known) return null;
            PlanetTile tile = From;
            return new BoatExposure(boat.LoudUntil - CompPhobosSubmersible.LoudTicks, boat.LoudUntil, known, tile.Valid ? SeaFinding.TypicallyHeardWithin(tile, boat.LoudLevel, Known.Of(Vehicle)) / 1000.0 : 0);
        }
    }

    public IReadOnlyList<BoatLamp> Lamps()
    {
        var lamps = new List<BoatLamp>();
        CompPhobosSubmersible? boat = Submersibles.CompOf(Vehicle);
        if (WaterCases.HeldWhy(Vehicle) is { } held) Stops("Port", held, "PhobosTubes_Check_Port".Translate().Resolve());
        if (boat != null)
        {
            Stops("Depth", DepthRefusal(), "PhobosTubes_Check_Depth".Translate().Resolve());
            Stops("Steady", SteadyRefusal(), "PhobosTubes_Check_Steady".Translate().Resolve());
        }
        lamps.Add(new BoatLamp("Fix", "PhobosTubes_Lamp_Fix".Translate().Resolve(), LampState.NotModelled, "PhobosTubes_FixNotModelled".Translate().Resolve()));
        Stops("Keys", TwoKeys.AboardRefusal(HerWatch.KeyCandidates(Vehicle)), "PhobosTubes_Check_Keys".Translate().Resolve());
        if (boat != null) Stops("Ice", boat.LaunchIceRefusal, "PhobosTubes_Check_Ice".Translate().Resolve());
        Damage(lamps, boat);
        return lamps;

        void Stops(string id, string? why, string label) => lamps.Add(new BoatLamp(id, label, why == null ? LampState.Good : LampState.Bad, why));
    }

    /// <summary>Her damage (LC27): the water aboard against what her ballast can still lift, how deep her hull still goes against her launch depth, and the
    /// space her tubes stand in. Amber while it warns; red once she is about to blow her tanks and come up by herself, which breaks a steady launch.</summary>
    void Damage(List<BoatLamp> lamps, CompPhobosSubmersible? boat)
    {
        CompPhobosHullHits? hits = HullHits.Of(Vehicle);
        CompPhobosHullRooms? rooms = HullRooms.Of(Vehicle);
        bool down = boat is { Down: true };
        if (HullHits.Floods && hits != null && rooms != null)
        {
            double water = HullHits.WaterKg(hits) / 1000, spare = HullHits.SpareLiftKg(hits, rooms) / 1000;
            int holed = hits.Floods.Count(static flood => flood.holeCm2 > 0);
            (LampState state, string? why) = spare < 0 && down
                ? (LampState.Bad, "PhobosTubes_WaterBlows".Translate(water.ToString("0").Named("TONNES")).Resolve())
                : holed > 0 ? (LampState.Waiting, "PhobosTubes_Holed".Translate(holed.Named("COUNT"), water.ToString("0.0").Named("TONNES"), Math.Max(0, spare).ToString("0").Named("SPARE")).Resolve())
                : water > 0.01 ? (LampState.Waiting, "PhobosTubes_WaterAboard".Translate(water.ToString("0.0").Named("TONNES"), Math.Max(0, spare).ToString("0").Named("SPARE")).Resolve())
                : (LampState.Good, (string?)null);
            lamps.Add(new BoatLamp("Water", "PhobosTubes_Lamp_Water".Translate().Resolve(), state, why));
        }
        if (boat is { Props.testDepthMetres: > 0, LaunchDepthMetres: > 0 and var launch })
        {
            double limit = boat.HullLimit;
            NamedArgument deep = limit.ToString("0").Named("LIMIT");
            (LampState state, string? why) = down && boat.DepthNow > limit ? (LampState.Bad, "PhobosTubes_HullBlows".Translate(deep).Resolve())
                : limit < launch ? (LampState.Waiting, "PhobosTubes_HullShallow".Translate(deep, launch.ToString("0").Named("LAUNCH")).Resolve())
                : (LampState.Good, (string?)null);
            lamps.Add(new BoatLamp("Hull", "PhobosTubes_Lamp_Hull".Translate().Resolve(), state, why));
        }
        // Only a hull whose plan has a space for the tubes has this lamp.
        if (HullHits.Floods && hits != null && rooms != null && rooms.Props.rooms.Any(room => room.plan?.Plan.Compartments.Any(space => space.Key == Props.tubeSpace) == true))
        {
            HullFlood? space = hits.Floods.FirstOrDefault(flood => flood.key == Props.tubeSpace);
            string? why = space is { shut: true } ? "PhobosTubes_SpaceShut".Translate().Resolve() : space is { waterM3: > 0.01 } ? "PhobosTubes_SpaceFlooded".Translate().Resolve() : null;
            lamps.Add(new BoatLamp("Space", "PhobosTubes_Lamp_Space".Translate().Resolve(), why == null ? LampState.Good : LampState.Waiting, why));
        }
    }

    void ExposePage()
    {
        Scribe_Values.Look(ref patrolFirst, "PhobosPatrolFirst", PlanetTile.Invalid);
        Scribe_Values.Look(ref patrolSecond, "PhobosPatrolSecond", PlanetTile.Invalid);
        if (Scribe.mode == LoadSaveMode.LoadingVars) patrolMiddle = PlanetTile.Invalid;
    }
}
