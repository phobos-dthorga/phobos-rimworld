using System.Collections.Generic;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Persistence;

/// <summary>
/// Saving a store that may hold people or animals the world already keeps (Framework 0.802.1; found by the review of 20 Dec 2026, in the
/// owner's save: one bison written twice, by the world and by a road party's trade stock). The game saves a world pawn in full, in its own
/// list. A store of ours that also saves its contents in full writes the same pawn a second time, and the next load makes two of it with
/// one ID: an error for each, and, once the second is handed back to the world, a twin for good. The game's own trader stock and transport
/// pods avoid it by taking such pawns out for the moment of saving and writing only who they are; <see cref="Look"/> does the same.
/// <para>A pawn the world does not keep stays in the store and is saved in full, as before. Cost: only while saving and loading.</para>
/// </summary>
public static class WorldPawnHolds
{
    /// <summary>
    /// Call in the holder's <c>ExposeData</c>, <b>before and after</b> its own <c>Scribe_Deep.Look</c> of the store (<paramref name="after"/>
    /// false, then true), with a list of its own that is used for nothing else. Before: when saving, the world's pawns leave the store and
    /// are written by who they are under <paramref name="label"/>. After: they go back in, when saving and once a load has finished; and a
    /// save written before this (a twin in the store) is mended, the world's own pawn taking its twin's place.
    /// </summary>
    public static void Look(ThingOwner? store, ref List<Pawn>? kept, string label, bool after)
    {
        if (!after)
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                kept ??= new List<Pawn>();
                kept.Clear();
                if (store != null)
                {
                    for (int i = store.Count - 1; i >= 0; i--)
                    {
                        if (store[i] is not Pawn pawn || !Find.WorldPawns.Contains(pawn)) continue;
                        store.Remove(pawn);
                        kept.Add(pawn);
                    }
                }
            }
            Scribe_Collections.Look(ref kept, label, LookMode.Reference);
            return;
        }
        if (Scribe.mode != LoadSaveMode.Saving && Scribe.mode != LoadSaveMode.PostLoadInit) return;
        kept ??= new List<Pawn>();
        if (store != null)
        {
            if (Scribe.mode == LoadSaveMode.PostLoadInit) MendTwins(store, kept);
            foreach (Pawn pawn in kept)
                if (pawn != null && !store.Contains(pawn)) store.TryAdd(pawn, canMergeWithExistingStacks: false);
        }
        kept.Clear();
    }

    /// <summary>A store loaded from a save written before this: a pawn in it that the world keeps too is the twin, and gives way to the world's own.</summary>
    static void MendTwins(ThingOwner store, List<Pawn> back)
    {
        Dictionary<string, Pawn>? world = null;
        for (int i = store.Count - 1; i >= 0; i--)
        {
            if (store[i] is not Pawn held) continue;
            if (world == null)
            {
                world = new Dictionary<string, Pawn>();
                foreach (Pawn pawn in Find.WorldPawns.AllPawnsAliveOrDead) world[pawn.ThingID] = pawn;
            }
            if (!world.TryGetValue(held.ThingID, out Pawn? own) || ReferenceEquals(own, held)) continue;
            store.Remove(held);
            if (!back.Contains(own)) back.Add(own);
        }
    }
}
