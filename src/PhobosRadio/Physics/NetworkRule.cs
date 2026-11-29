using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// The small rules of life on the air's slice 5, the network (Radio 0.82.0 and 0.83.0; docs/development/radio-life-on-the-air.md): the roll
/// call (RN3), calls ahead (RN28, RN29), overheard raiders (RN30), the road channel (RN27) and a call for a load (RN18). The figures are the
/// rules Def's, authored [A]. Game-free, for its tests.
/// </summary>
public static class NetworkRule
{
    /// <summary>Whether this hour of a colony's day is one of the roll call's two.</summary>
    public static bool RollCallHour(int hour, int morning, int evening) => hour == morning || hour == evening;

    /// <summary>
    /// Whether a caravan that did not answer the roll call is listed as not heard from: one that carries a radio, or one heard before. A caravan
    /// that never carried one and was never heard is not called for: nobody expects an answer.
    /// </summary>
    public static bool NotHeardFrom(bool answered, bool carriesRadio, bool heardBefore) => !answered && (carriesRadio || heardBefore);

    /// <summary>Whether an ally's check-in at the roll call is missed: it was due, and nobody was on watch to take it.</summary>
    public static bool CheckInMissed(bool due, bool onWatch) => due && !onWatch;

    /// <summary>
    /// How many game hours early a call ahead comes: <paramref name="first"/> for one who warns, and <paramref name="perMore"/> for each further
    /// one, at most <paramref name="most"/>. None who warn, no warning.
    /// </summary>
    public static float AheadHours(int warners, float first, float perMore, float most) =>
        warners <= 0 ? 0f : Math.Min(Math.Max(first, most), first + perMore * (warners - 1));

    /// <summary>Whether a net is heard at all: a marginal line or better.</summary>
    public static bool Heard(LinkOutcome outcome) => outcome >= LinkOutcome.Marginal;

    /// <summary>Whether an overheard raid's count and side are made out (RN30): a workable line or better; on a marginal one, only that something comes.</summary>
    public static bool MadeOut(LinkOutcome outcome) => outcome >= LinkOutcome.Workable;

    /// <summary>
    /// Whether a colonist calls for a truck to take a load (RN18): enough loose stacks near them, far enough from the loop's drop-off that the
    /// walk is worth a truck.
    /// </summary>
    public static bool CallsForLoad(int looseStacks, int leastStacks, double fromDropOffCells, double farCells) =>
        looseStacks >= Math.Max(1, leastStacks) && fromDropOffCells >= farCells;
}
