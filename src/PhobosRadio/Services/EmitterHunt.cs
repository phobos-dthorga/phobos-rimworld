using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What other factions' direction finders have on one of our emitters (Radio 0.327.0 for jammers, slice 21; Radio 0.334.0 for radars and stations,
/// RD17): the trail, in hours of sending at the reference watts; who follows it; whether the player was told of their bearing; and until when they
/// know its place (a game tick; 0: they do not). Kept on the emitter's comp and saved with it, under the keys that comp gives
/// (<see cref="Expose"/>), so a jammer's older saves load unchanged. Read and written by <see cref="JammerHunters"/> only.
/// </summary>
public sealed class EmitterHunt
{
    internal float trail;
    internal Faction? hunter;
    internal bool told;
    internal int fixedUntil;

    /// <summary>Saves it under the four keys given: stable once saves hold them.</summary>
    internal void Expose(string trailKey, string hunterKey, string toldKey, string fixedKey)
    {
        Scribe_Values.Look(ref trail, trailKey);
        Scribe_References.Look(ref hunter, hunterKey);
        Scribe_Values.Look(ref told, toldKey);
        Scribe_Values.Look(ref fixedUntil, fixedKey);
    }

    internal void Forget()
    {
        fixedUntil = 0;
        trail = 0f;
        told = false;
        hunter = null;
    }
}
