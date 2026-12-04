using System.Collections.Generic;
using Phobos.Framework.Persistence;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// One transmission at a time on each HF antenna (Radio 0.138.0; docs/development/radio-hf-planet.md, HP1, the owner's card of 2 Dec 2026, "One
/// call per antenna"): who is on which antenna, held by whoever is calling another faction, answering one, or working a contest or an
/// expedition. The next call goes through the best antenna that is free. Hand-helds, relays and everything on VHF are left to a station's
/// channels, as before; so is what nobody sits at a key for (news heard, the trade net, a doctor's advice in an emergency).
/// <para>Cost: nothing on its own. A hold is one entry, run out by its time; a search asks of the few antennas it already lists. Never saved: what
/// lasts longer than a moment holds its antenna again at its next step after a load.</para>
/// </summary>
public static class RadioOnAir
{
    static readonly TickCache<(Map Map, IntVec3 Antenna), (Pawn Who, int Until)> held = new(GenDate.TicksPerDay);

    /// <summary>This colonist is on this end's antenna for a while; nothing for a call on VHF, on an antenna of another map (unless a
    /// station there carries their call, Radio 0.141.0), or on one someone else holds.</summary>
    public static void Hold(Pawn who, RadioEndpoint? end, BandDef? band, int ticks)
    {
        if (band is not { path: BandPath.Hf } || end == null || end.Thing.MapHeld is not { } map || UserOf(map, end, who) != null) return;
        if (who.MapHeld != map && RadioCallsOnTheGo.Of(who)?.carrier?.MapHeld != map) return;
        held.Set((map, end.Cell), (who, Find.TickManager.TicksGame + ticks));
        RadarNoise.Calling(who, band);
    }

    /// <summary>This colonist is off the air: whatever antenna they held is free.</summary>
    public static void Release(Pawn who)
    {
        (Map, IntVec3)? free = null;
        foreach (var hold in held.Fresh())
            if (hold.Value.Who == who) free = hold.Key;
        if (free is { } antenna) held.Forget(antenna);
    }

    /// <summary>Who is on this end's antenna now, other than <paramref name="but"/>, or null when it is free.</summary>
    public static Pawn? UserOf(Map map, RadioEndpoint end, Pawn? but) =>
        held.TryGet((map, end.Cell), out var hold) && hold.Who != but && Find.TickManager.TicksGame < hold.Until && hold.Who is { Spawned: true, Downed: false }
            ? hold.Who
            : null;

    /// <summary>Who holds the antenna a link of ours would go through, or null when it may go ahead: only HF antennas are held.</summary>
    public static Pawn? Blocking(Map map, FactionDoctorLink link, Pawn? caller) =>
        link.Band is { path: BandPath.Hf } && link.Our is { } our ? UserOf(map, our, caller) : null;

    /// <summary>These ends without the antennas others are on.</summary>
    public static List<RelayNode> Free(Map map, IReadOnlyList<RelayNode> ends, Pawn? caller)
    {
        var free = new List<RelayNode>(ends.Count);
        foreach (RelayNode end in ends)
            if (!HfReach.HasHf(end.End) || UserOf(map, end.End, caller) == null) free.Add(end);
        return free;
    }
}
