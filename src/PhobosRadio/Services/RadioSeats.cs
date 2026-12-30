using Phobos.Framework.Work;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>
/// A job that, while its colonist sits at a radio station's desk, makes a call that goes out through that station (Radio 0.51.0; the owner's
/// card of 27 Nov 2026: a call at the desk takes a channel "like a hand-held"). The net reads it each pass and serves the call from the
/// station's channels, of the local voice kind; a call the station has no room for is busy, and ends.
/// </summary>
public interface IRadioDeskCall
{
    /// <summary>The desk whose channel the call takes now, or null: still walking there, on a hand-held, or talking to someone beside them.</summary>
    Thing? CallingFrom { get; }
}

/// <summary>
/// What a seat at a radio station's desk adds to one at any desk (Radio 0.51.0; the owner's cards of 27 Nov 2026: a spot in front of the desk with the player's own
/// chair, one seat on the base station and two on the radio terminal). Taking a seat, walking to it and sitting there are the Framework's
/// <see cref="DeskSeats"/> since Radio 0.624.1.
/// </summary>
public static class RadioSeats
{
    /// <summary>Saying it was seen sitting at a radio desk (row 720), with a chair or standing.</summary>
    public static void NoteSeated(Pawn pawn, Thing desk)
    {
        if (!DeskSeats.HasSeats(desk)) return;
        // A chair as the game's own comfort check finds one (PawnUtility.GainComfortFromCellIfPossible, chairs only).
        Building? edifice = pawn.Position.GetEdifice(pawn.Map);
        string variant = edifice != null && edifice.def.category == ThingCategory.Building && edifice.def.building?.isSittable == true ? "chair" : "standing";
        if (Seen.Wants("radio.desk-seat", pawn, variant)) Seen.Note("radio.desk-seat", pawn, desk.LabelShort, variant);
    }

    /// <summary>
    /// Ends a call at the desk that the station has no channel for (Radio 0.51.0), with a message: looked at every 250 ticks, as the net
    /// serves calls about once a second. Returns true when it ended the job.
    /// </summary>
    public static bool HungUpBusy(JobDriver driver, Pawn pawn, Thing desk, int delta)
    {
        if (!pawn.IsHashIntervalTick(250, delta) || !RadioNet.For(pawn.Map).DeskCallBusy(pawn)) return false;
        Messages.Message("PhobosRadio_DeskCallBusy".Translate(pawn.LabelShort.Named("PAWN"), desk.LabelShort.Named("DESK")).Resolve(),
            new LookTargets(pawn), MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("radio.desk-call-busy", pawn)) Seen.Note("radio.desk-call-busy", pawn, desk.LabelShort);
        driver.EndJobWith(JobCondition.Incompletable);
        return true;
    }
}
