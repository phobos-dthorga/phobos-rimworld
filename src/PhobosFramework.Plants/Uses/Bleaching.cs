using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Plants;

/// <summary>On a thing cleaners use where it is stored (Framework 0.1055.0; docs/development/machines-and-chemistry/cell-hall.md, the owner's card "Bleach cleans"). At most one Def has it.</summary>
public class PhobosBleachExtension : DefModExtension
{
    /// <summary>How much faster filth goes, as a factor, and how many messes one of it cleans.</summary>
    public float faster = 1.3f;
    public int messes = 30;
    /// <summary>What a hospital room cleaned with it gains in cleanliness, and for how many hours.</summary>
    public float cleaner = 0.3f, hours = 24f;

    static ThingDef? bleach;
    static bool looked;

    /// <summary>The thing that has it, or null in a game with none.</summary>
    public static ThingDef? Thing
    {
        get
        {
            if (looked) return bleach;
            looked = true;
            return bleach = DefDatabase<ThingDef>.AllDefsListForReading.Find(static def => def.HasModExtension<PhobosBleachExtension>());
        }
    }

    public static PhobosBleachExtension? Figures => Thing?.GetModExtension<PhobosBleachExtension>();
}

/// <summary>
/// A map's bleach: whether there is any to clean with, how much of the open carboy is gone, and which hospital rooms were cleaned with it lately.
/// <para>Cost: one look for a stored stack every 250 ticks, and only while somebody cleans.</para>
/// </summary>
public class MapComponent_PhobosBleach : MapComponent
{
    const int LookTicks = 250;

    int used;
    List<IntVec3> cells = new();
    List<int> until = new();
    [Unsaved]
    int lookedTick = -LookTicks;
    [Unsaved]
    bool any;

    public MapComponent_PhobosBleach(Map map) : base(map) { }

    /// <summary>Whether a cleaner has bleach to clean with.</summary>
    public bool Any
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (now - lookedTick < LookTicks) return any;
            lookedTick = now;
            return any = StockUse.Stored(map, PhobosBleachExtension.Thing) != null;
        }
    }

    /// <summary>One mess was cleaned with it.</summary>
    public void Cleaned(Pawn cleaner, IntVec3 cell)
    {
        if (!Any || PhobosBleachExtension.Figures is not { } figures) return;
        if (++used >= figures.messes)
        {
            used = 0;
            StockUse.Use(map, PhobosBleachExtension.Thing, 1);
            lookedTick = -LookTicks;
        }
        Room? room = cell.GetRoom(map);
        bool hospital = room is { PsychologicallyOutdoors: false } && room.Role == RoomRoleDefOf.Hospital;
        if (hospital)
        {
            Forget(room!);
            cells.Add(cell);
            until.Add(Find.TickManager.TicksGame + (int)(figures.hours * GenDate.TicksPerHour));
        }
        string how = hospital ? "hospital" : "elsewhere";
        if (Seen.Wants("chemistry.bleach-cleans", null, how)) Seen.Note("chemistry.bleach-cleans", null, cleaner.def.defName, how);
    }

    /// <summary>What a room gains in cleanliness by it now.</summary>
    public float Gain(Room room)
    {
        int now = Find.TickManager.TicksGame;
        for (int i = cells.Count - 1; i >= 0; i--)
        {
            if (until[i] <= now)
            {
                cells.RemoveAt(i);
                until.RemoveAt(i);
            }
            else if (cells[i].GetRoom(map) == room) return PhobosBleachExtension.Figures?.cleaner ?? 0f;
        }
        return 0f;
    }

    void Forget(Room room)
    {
        for (int i = cells.Count - 1; i >= 0; i--)
        {
            if (cells[i].GetRoom(map) != room) continue;
            cells.RemoveAt(i);
            until.RemoveAt(i);
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref used, "PhobosBleach_used");
        Scribe_Collections.Look(ref cells, "PhobosBleach_cells", LookMode.Value);
        Scribe_Collections.Look(ref until, "PhobosBleach_until", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        cells ??= new List<IntVec3>();
        until ??= new List<int>();
        // Two lists that no longer match say nothing of which room is which.
        if (cells.Count == until.Count) return;
        cells.Clear();
        until.Clear();
    }
}

/// <summary>Cleaning goes faster where bleach is stored.</summary>
public class StatPart_PhobosBleach : StatPart
{
    static bool Applies(StatRequest request) => request.Thing is Pawn { Spawned: true, IsColonistPlayerControlled: true } or Pawn { Spawned: true, IsSlaveOfColony: true } or Pawn { Spawned: true, IsColonyMech: true }
        && request.Thing.Map.GetComponent<MapComponent_PhobosBleach>() is { Any: true };

    public override void TransformValue(StatRequest req, ref float val)
    {
        if (PhobosBleachExtension.Figures is { } figures && Applies(req)) val *= figures.faster;
    }

    public override string? ExplanationPart(StatRequest req) => PhobosBleachExtension.Figures is { } figures && Applies(req)
        ? "PhobosBleach_Faster".Translate(PhobosBleachExtension.Thing!.LabelCap.Named("BLEACH")).Resolve() + ": x" + figures.faster.ToStringPercent() : null;
}

/// <summary>
/// Counts each mess a cleaner finishes, for the bleach it took. The game's cleaning job tells nobody when a mess is gone but its own step, so a postfix adds an end to that step.
/// <para>Cost: once for each cleaning job begun, in a game with bleach.</para>
/// </summary>
[HarmonyPatch(typeof(JobDriver_CleanFilth), "MakeNewToils")]
static class BleachUsedByCleaners
{
    static void Postfix(JobDriver_CleanFilth __instance, ref IEnumerable<Toil> __result)
    {
        if (PhobosBleachExtension.Thing != null) __result = Counted(__instance, __result);
    }

    static IEnumerable<Toil> Counted(JobDriver_CleanFilth driver, IEnumerable<Toil> toils)
    {
        foreach (Toil toil in toils)
        {
            if (toil.tickIntervalAction != null)
            {
                toil.AddFinishAction(() =>
                {
                    LocalTargetInfo mess = driver.job.GetTarget(TargetIndex.A);
                    if (mess.Thing is { Destroyed: true } && driver.pawn is { Spawned: true } pawn) pawn.Map.GetComponent<MapComponent_PhobosBleach>()?.Cleaned(pawn, mess.Thing.Position);
                });
            }
            yield return toil;
        }
    }
}

/// <summary>
/// A hospital room cleaned with bleach stays sterile longer. The game works a room's cleanliness out from what lies in it, and nothing in it can carry this.
/// <para>Cost: one look at a short list each time a room's cleanliness is worked out.</para>
/// </summary>
[HarmonyPatch(typeof(RoomStatWorker_Cleanliness), nameof(RoomStatWorker_Cleanliness.GetScore))]
static class BleachedRoomsStayClean
{
    static void Postfix(Room room, ref float __result)
    {
        if (PhobosBleachExtension.Thing != null && room.Map?.GetComponent<MapComponent_PhobosBleach>() is { } bleach) __result += bleach.Gain(room);
    }
}
