using RimWorld;
using Verse;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

/// <summary>
/// Who can use a radio now (Radio 0.135.0, the owner's card of 1 Dec 2026, "one 'can talk' rule"): the one rule every radio feature asked by
/// itself before, in about a dozen places. Alive, up, awake and in their right mind; by voice, able to talk and usually to hear. What a feature
/// adds on top (not drafted, not in a ceremony, not in bed, hands for a prisoner) stays written at that feature, in plain view.
/// <para>Cost: a few capacity reads, as before.</para>
/// </summary>
public static class RadioUsers
{
    public static bool Talks(Pawn pawn) => pawn.health?.capacities?.CapableOf(PawnCapacityDefOf.Talking) ?? false;

    public static bool Hears(Pawn pawn) => pawn.health?.capacities?.CapableOf(PawnCapacityDefOf.Hearing) ?? false;

    /// <summary>
    /// Whether a person can use a radio now: alive, not downed, awake and not in a mental state; with <paramref name="talk"/>, able to talk, and
    /// with <paramref name="hear"/>, to hear. Weak-signal digital and pictures need neither (the operator types and watches).
    /// </summary>
    public static bool Able(Pawn pawn, bool talk = true, bool hear = true) =>
        !pawn.Dead && !pawn.Downed && pawn.Awake() && !pawn.InMentalState && (!talk || Talks(pawn)) && (!hear || Hears(pawn));

    /// <summary>
    /// In touch with the colony's net now: sitting at a working station's desk, or on a radio a station serves (busy channels included: a
    /// full station is still heard), or through a cross-band vehicle. Needs a pawn on a map.
    /// </summary>
    public static bool InTouch(Pawn pawn) =>
        (RadioWatch.DeskOf(pawn) is { } desk && NetworkDesks.Works(desk)) || RadioAdvice.InTouch(pawn) || RadioNet.For(pawn.Map).IsBusy(pawn);

    /// <summary>
    /// Who hears the colony's news on the radio (Radio 0.135.0; the owner's card of 1 Dec 2026, "who hears colony news"): awake, able to hear,
    /// and in touch by hand-held or at a desk, everywhere: the radar's warnings, take cover, the memorial net, a rant, propaganda and radio
    /// watch. What a feature adds (jamming, belief, the guard net for the drafted) stays written at that feature.
    /// <para>Cost: a few capacity reads and the net's kept lookups, as each copy cost before.</para>
    /// </summary>
    public static bool OnNet(Pawn pawn) => !pawn.Dead && pawn.Awake() && Hears(pawn) && InTouch(pawn);

    /// <summary>
    /// Already on a radio call of any kind (Radio 0.135.0; the owner's card of 1 Dec 2026, "free to take a call"): in an over, advising or
    /// being advised, teaching a lesson, on a neighbour's call, on a call on the go, or doing a radio job that is a call at a desk.
    /// </summary>
    public static bool OnACall(Pawn pawn) => RadioAir.OnAir(pawn) || RadioSchool.Teaching(pawn) || RadioNeighbours.OnCall(pawn);

    /// <summary>
    /// Free to take a call now (the owner's card, "free to take a call"): able to use a radio by voice, not drafted or in a lord's duty, and
    /// on no call already. The owner's rule on beds: someone in bed may take a call on a hand-held, but is never sent to a desk
    /// (<paramref name="toDesk"/>). How the call is carried on a hand-held is the one gate, <see cref="RadioRoutes.OnTheGo"/>.
    /// </summary>
    public static bool FreeForCall(Pawn pawn, bool toDesk = false) =>
        Able(pawn) && !pawn.Drafted && pawn.GetLord() == null && !OnACall(pawn) && !(toDesk && pawn.InBed());
}
