using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Framework.Effects;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Plants;

[DefOf]
public static class SmokeThoughtDefOf
{
    public static ThoughtDef PhobosFramework_SleptInSmoke = null!, PhobosFramework_AteInSmoke = null!;

    static SmokeThoughtDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SmokeThoughtDefOf));
}

/// <summary>
/// Smoke at home (Framework 0.1046.0, slice hm-s12.2, HM413 to HM416): which stack serves which unit, the flues on the ground between them, and the haze of a unit
/// whose Def says it is smoky. People who sleep or eat outdoors in it mind it a little, and soot comes in at the doors; nobody falls ill of it unless the player
/// has asked for that (<see cref="SmokeIllness"/>, off by default).
/// <para><b>Cost</b>: every 250 ticks, each smoking unit against each stack, and each colonist against each haze, of which there are a few; once an hour, the colony's doors.
/// A map where nothing smokes costs one count. <b>Saved</b>: two figures, what the works sent up since the land round about last took it. Never rename a key.</para>
/// </summary>
public sealed class MapComponent_PhobosStacks : MapComponent
{
    const int LookTicks = 250;
    /// <summary>How wide the flue is drawn, in cells.</summary>
    const float FlueWide = 0.72f;
    const string FluePicture = "Phobos/Chemistry/Things/Stack/Flue", JointPicture = "Phobos/Chemistry/Things/Stack/FlueJoint";
    /// <summary>How wide the box at a corner is drawn, and how far over the flue.</summary>
    const float JointWide = 0.95f, JointOver = 0.01f;

    readonly record struct Haze(IntVec3 At, double Smoke, double Share);

    // Worked out again at the first look after a load: not saved.
    [Unsaved] readonly List<Haze> hazes = new();
    [Unsaved] readonly List<(Vector3 at, float turn)> flues = new();
    [Unsaved] readonly List<Vector3> joints = new();
    [Unsaved] readonly List<PlantMapLooks> units = new();
    [Unsaved] readonly List<(double metres, double cells)> near = new();
    [Unsaved] Material? flue, joint;
    [Unsaved] bool soon = true;
    double smokeDays, groundDays;

    public MapComponent_PhobosStacks(Map map) : base(map) { }

    public static MapComponent_PhobosStacks? For(Map? map) => map?.GetComponent<MapComponent_PhobosStacks>();

    /// <summary>A stack or a unit came or went: look at the next tick, once all are set down.</summary>
    internal void LookSoon() => soon = true;

    internal static double Cells(Vector3 a, Vector3 b) => Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));

    public override void MapComponentTick()
    {
        int now = Find.TickManager.TicksGame + map.uniqueID * 31;
        bool due = now % LookTicks == 0;
        if (!due && !soon) return;
        soon = false;
        IReadOnlyList<IPhobosPlume> plumes = Plumes.On(map);
        IReadOnlyList<CompPhobosStack> stacks = MapRegistry<CompPhobosStack>.On(map);
        if (plumes.Count == 0 && stacks.Count == 0)
        {
            hazes.Clear();
            return;
        }
        Serve(plumes, stacks);
        if (!due) return;
        Settle();
        if (hazes.Count == 0) return;
        People();
        if (now % GenDate.TicksPerHour < LookTicks) Soot();
    }

    /// <summary>Finds each unit its stack, and lays the flues.</summary>
    void Serve(IReadOnlyList<IPhobosPlume> plumes, IReadOnlyList<CompPhobosStack> stacks)
    {
        units.Clear();
        for (int i = 0; i < plumes.Count; i++) if (plumes[i] is PlantMapLooks { Smokes: true } unit) units.Add(unit);
        bool moved = false;
        for (int i = 0; i < stacks.Count; i++) stacks[i].Serves.Clear();
        foreach (PlantMapLooks unit in units)
        {
            near.Clear();
            Vector3 at = unit.Unit.TrueCenter();
            for (int i = 0; i < stacks.Count; i++) near.Add((stacks[i].Metres, Cells(at, stacks[i].parent.TrueCenter())));
            int best = StackRule.Best(near);
            CompPhobosStack? stack = best < 0 ? null : stacks[best];
            stack?.Serves.Add(unit);
            if (unit.Stack == stack) continue;
            unit.Stack = stack;
            moved = true;
            if (stack != null && Seen.Wants("chemistry.stack", stack.parent, stack.parent.def.defName))
                Seen.Note("chemistry.stack", stack.parent, unit.Unit.LabelShort, stack.parent.def.defName, new[]
                {
                    new KeyValuePair<string, double>("metres", stack.Metres), new KeyValuePair<string, double>("cells", near[best].cells), new KeyValuePair<string, double>("share", unit.GroundShare),
                });
        }
        if (moved || flues.Count > 0 != units.Any(static unit => unit.Stack != null)) LayFlues();
    }

    void LayFlues()
    {
        flues.Clear();
        joints.Clear();
        float high = AltitudeLayer.FloorEmplacement.AltitudeFor();
        foreach (PlantMapLooks unit in units)
        {
            if (unit.Stack is not { } stack) continue;
            Vector3 from = unit.Unit.Position.ToVector3Shifted(), to = stack.parent.Position.ToVector3Shifted();
            List<FlueRun> runs = StackRule.Flue(from.x, from.z, to.x, to.z);
            if (runs.Count > 1) joints.Add(new Vector3((float)runs[0].ToX, high + JointOver, (float)runs[0].ToZ));
            foreach (FlueRun run in runs)
            {
                int cells = Mathf.RoundToInt((float)run.Length);
                float turn = Math.Abs(run.ToX - run.FromX) > 0.01 ? 90f : 0f;
                for (int i = 0; i <= cells; i++)
                    flues.Add((new Vector3(Mathf.Lerp((float)run.FromX, (float)run.ToX, (float)i / cells), high, Mathf.Lerp((float)run.FromZ, (float)run.ToZ, (float)i / cells)), turn));
            }
        }
    }

    public override void MapComponentUpdate()
    {
        if (flues.Count == 0 || map != Find.CurrentMap || RimWorld.Planet.WorldRendererUtility.WorldRendered) return;
        flue ??= MaterialPool.MatFrom(FluePicture, ShaderDatabase.Cutout);
        joint ??= MaterialPool.MatFrom(JointPicture, ShaderDatabase.Cutout);
        CellRect view = Find.CameraDriver.CurrentViewRect.ExpandedBy(1);
        foreach ((Vector3 at, float turn) in flues)
            if (view.Contains(at.ToIntVec3())) Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, Quaternion.AngleAxis(turn, Vector3.up), new Vector3(FlueWide, 1f, 1f)), flue, 0);
        foreach (Vector3 at in joints)
            if (view.Contains(at.ToIntVec3())) Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, Quaternion.identity, new Vector3(JointWide, 1f, JointWide)), joint, 0);
    }

    /// <summary>What hangs near the ground now, and what the works sent up since the last look.</summary>
    void Settle()
    {
        hazes.Clear();
        foreach (PlantMapLooks unit in units)
        {
            if (!unit.Smoky || unit.Unit.Faction != Faction.OfPlayer || StackRule.Smoke(unit.SmokePuffs) is not (> 0 and var smoke)) continue;
            double passes = unit.Stack?.Passes ?? 1, share = unit.GroundShare;
            hazes.Add(new Haze(unit.Unit.Position, smoke * passes, share));
            smokeDays += smoke * passes * LookTicks / GenDate.TicksPerDay;
            groundDays += smoke * passes * share * LookTicks / GenDate.TicksPerDay;
        }
    }

    /// <summary>A unit's own line: the stack its smoke goes up, or that it hangs about; null where nobody minds.</summary>
    internal static string? InspectLine(PlantMapLooks unit)
    {
        if (unit.Stack is { } stack) return "PhobosStack_UnitServed".Translate(stack.parent.LabelShort.Named("STACK")).Resolve();
        return unit.Smoky && StackRule.Haze(StackRule.Smoke(unit.SmokePuffs), 1, 1) >= StackRule.Minded 
            ? (SmokeIllness.On ? "PhobosStack_UnitHazeIll" : "PhobosStack_UnitHaze").Translate(StackRule.HazeReach.Named("CELLS")).Resolve() : null;
    }

    /// <summary>The haze at a cell now, 0 where the air is clear.</summary>
    public double HazeAt(IntVec3 cell)
    {
        double sum = 0;
        foreach (Haze haze in hazes) sum += StackRule.Haze(haze.Smoke, haze.Share, cell.DistanceTo(haze.At));
        return sum;
    }

    void People()
    {
        List<Pawn> people = map.mapPawns.FreeColonistsAndPrisonersSpawned;
        bool ill = SmokeIllness.On;
        for (int i = 0; i < people.Count; i++)
        {
            Pawn pawn = people[i];
            if (ill && !pawn.Position.Roofed(map) && HazeAt(pawn.Position) is >= StackRule.Minded and var breathed) SmokeIllness.Breathe(pawn, breathed, LookTicks);
            if (pawn.needs?.mood?.thoughts?.memories is not { } memories) continue;
            bool asleep = !pawn.Awake() && !pawn.Downed, eating = !asleep && pawn.CurJobDef == JobDefOf.Ingest && !pawn.pather.Moving;
            if (!asleep && !eating || pawn.Position.Roofed(map) || HazeAt(pawn.Position) is not (>= StackRule.Minded and var haze)) continue;
            ThoughtDef thought = asleep ? SmokeThoughtDefOf.PhobosFramework_SleptInSmoke : SmokeThoughtDefOf.PhobosFramework_AteInSmoke;
            memories.TryGainMemory(thought);
            string how = asleep ? "slept" : "ate";
            if (Seen.Wants("chemistry.haze", pawn, how)) Seen.Note("chemistry.haze", pawn, thought.defName, how, new[] { new KeyValuePair<string, double>("haze", haze) });
        }
    }

    /// <summary>A speck of soot just inside a door the haze hangs at.</summary>
    void Soot()
    {
        List<Building> all = map.listerBuildings.allBuildingsColonist;
        for (int i = 0; i < all.Count; i++)
        {
            Building door = all[i];
            if (!door.def.IsDoor || HazeAt(door.Position) is not (>= StackRule.Minded and var haze) || !Rand.Chance((float)(StackRule.SootADay * haze / GenDate.HoursPerDay))) continue;
            IntVec3 inside = GenAdj.CardinalDirections.Select(way => door.Position + way).FirstOrFallback(cell => cell.InBounds(map) && cell.Standable(map) && cell.Roofed(map), IntVec3.Invalid);
            if (inside.IsValid && FilthMaker.TryMakeFilth(inside, map, ThingDefOf.Filth_Ash) && Seen.Wants("chemistry.haze", door, "soot"))
                Seen.Note("chemistry.haze", door, null, "soot", new[] { new KeyValuePair<string, double>("haze", haze) });
        }
    }

    /// <summary>What the works sent up since this was last asked, as a share of a tile's pollution, and the share of it that comes down at home. It is then counted.</summary>
    internal (double Tile, double Home) TakeSent()
    {
        (double tile, double home) = StackRule.Sent(smokeDays, groundDays, GenDate.DaysPerQuadrum);
        smokeDays = groundDays = 0;
        return (tile, home);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref smokeDays, "PhobosStacks_SmokeDays");
        Scribe_Values.Look(ref groundDays, "PhobosStacks_GroundDays");
    }
}

/// <summary>What the land round about asks of the colony's own works (HM416).</summary>
sealed class HomeSmoke : IPhobosHomeSmoke
{
    public (double Tile, double Home) Take(Map map) => MapComponent_PhobosStacks.For(map)?.TakeSent() ?? default;
}
