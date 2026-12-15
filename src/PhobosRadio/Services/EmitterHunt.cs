using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What other factions' direction finders have on one of our emitters (Radio 0.327.0 for jammers, slice 21; Radio 0.334.0 for radars and stations,
/// RD17): the trail, in hours of sending at the reference watts; who follows it; whether the player was told of their bearing; and until when they
/// know its place. Kept on the emitter's comp and saved with it, under the keys that comp gives (<see cref="Expose"/>), so a jammer's older saves
/// load unchanged. Read and written by <see cref="JammerHunters"/> only.
/// <para>Since Radio 0.485.0 (slice 1 of factions that plan their attacks, FA100 and FA113 in docs/development/faction-attacks.md) the fix, which is
/// what the hunter knows, is a fact in D'thorga Framework's knowledge kit, of the emitter by its ID number. The trail, the hunter and "told" are the
/// sensing that leads to it, and stay here. The kit never drops a fix by itself: the hunt forgets it, and starts its trail again as it does
/// (<see cref="Forget"/>).</para>
/// </summary>
public sealed class EmitterHunt
{
    internal float trail;
    internal Faction? hunter;
    internal bool told;
    /// <summary>The fix as saves before Radio 0.485.0 held it, a tick (0: none). Still read from an older save, and handed to the kit once
    /// (<see cref="HandOver"/>); 0 after.</summary>
    int fixedUntil;

    static PhobosWayOfLearningDef Way => RadioKnowledgeDefOf.PhobosRadio_WayFixedBySignal;

    /// <summary>Saves it under the four keys given: stable once saves hold them.</summary>
    internal void Expose(string trailKey, string hunterKey, string toldKey, string fixedKey)
    {
        Scribe_Values.Look(ref trail, trailKey);
        Scribe_References.Look(ref hunter, hunterKey);
        Scribe_Values.Look(ref told, toldKey);
        Scribe_Values.Look(ref fixedUntil, fixedKey);
    }

    /// <summary>Until when the hunter knows this emitter's place, a tick, which may have passed until the hunt forgets it; 0 when nobody has fixed it.</summary>
    internal int FixedUntil(Thing emitter)
    {
        if (GameComponent_PhobosKnowledge.Current is not { } kit) return fixedUntil;
        HandOver(kit, emitter);
        return kit.AnyOf(Known.Of(emitter), Way) is { } fix ? fix.until : 0;
    }

    /// <summary>The hunter has fixed the emitter's place, until this tick.</summary>
    internal void Fix(Thing emitter, int until)
    {
        if (GameComponent_PhobosKnowledge.Current is not { } kit)
        {
            fixedUntil = until;
            return;
        }
        HandOver(kit, emitter);
        kit.Note(Hunter(), Known.Of(emitter), Way, Find.TickManager.TicksGame, until);
    }

    /// <summary>Forgets the fix and the trail: the hunt starts again from nothing.</summary>
    internal void Forget(Thing emitter)
    {
        GameComponent_PhobosKnowledge.Current?.Forget(Known.Of(emitter), Way);
        fixedUntil = 0;
        trail = 0f;
        told = false;
        hunter = null;
    }

    /// <summary>The emitter is destroyed: its fix goes with it, as it did with its comp. (One left on a map no longer loaded stays, a few numbers.)</summary>
    internal void Gone(Thing emitter) => GameComponent_PhobosKnowledge.Current?.Forget(Known.Of(emitter), Way);

    /// <summary>The hunter as the kit names it; a faction gone since an older save was made has no number, so the fix is nobody's.</summary>
    Knower Hunter() => hunter != null ? Known.Of(hunter) : new Knower(KnowerKind.Faction, -1);

    /// <summary>Hands what an older save held of the fix to the kit, once, until its own tick. When it was fixed was not kept, so it counts from the
    /// hand-over. Run twice, it moves nothing more.</summary>
    void HandOver(GameComponent_PhobosKnowledge kit, Thing emitter)
    {
        if (fixedUntil <= 0) return;
        kit.Note(Hunter(), Known.Of(emitter), Way, Find.TickManager.TicksGame, fixedUntil);
        fixedUntil = 0;
    }
}
