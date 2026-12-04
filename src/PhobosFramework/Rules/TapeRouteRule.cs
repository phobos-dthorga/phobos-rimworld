namespace Phobos.Framework.Rules;

/// <summary>How a tape reaches whoever it is for.</summary>
public enum TapeRoute
{
    /// <summary>It cannot be played now; <see cref="TapeWhyNot"/> says why.</summary>
    None,
    /// <summary>The listener is well enough to go and hear it.</summary>
    GoesThemself,
    /// <summary>A player in their own room has the tape, or is linked to a station that has: nobody goes near.</summary>
    PlayerInRoom,
    /// <summary>Over the radio they wear, from the station that serves it, with the tape beside that station.</summary>
    OwnRadio,
    /// <summary>Somebody takes the tape to the station first, then over the radio they wear.</summary>
    FetchedThenRadio,
    /// <summary>Somebody brings it and plays it in their room.</summary>
    Brought,
}

/// <summary>Why a tape cannot be played now, one reason at a time.</summary>
public enum TapeWhyNot { None, NothingToPlayItOn, NobodyToBringIt, WouldMeanGoingNear }

/// <summary>What is known of a listener and their surroundings when a tape is to be played.</summary>
/// <param name="Able">The listener walks and takes orders: not broken down, downed or asleep in a coma.</param>
/// <param name="Violent">The listener would hurt whoever came near.</param>
/// <param name="PlayerInRoom">A player in the listener's room holds the tape, or is linked to a station with the tape beside it.</param>
/// <param name="RadioInTouch">The listener wears a radio that a station serves.</param>
/// <param name="TapeAtStation">The tape is in that station's room already.</param>
/// <param name="SomebodyAble">Somebody else is free to carry a tape.</param>
/// <param name="PlayerNear">There is something in the listener's room to play a brought tape on.</param>
/// <param name="AnyPlayer">There is something at the home to play a tape on at all.</param>
/// <param name="Ordered">The player asked for it; false when it would play by itself.</param>
public readonly record struct TapeScene(bool Able, bool Violent, bool PlayerInRoom, bool RadioInTouch, bool TapeAtStation, bool SomebodyAble, bool PlayerNear, bool AnyPlayer, bool Ordered);

/// <summary>
/// Which way a tape takes to its listener, game-free (Framework 0.466.0; docs/development/radio-care-mail.md, CL28). The ways are tried in an order that keeps people away from
/// somebody violent: nobody is ever sent near one by itself, and only the player's own order sends anybody into their room.
/// </summary>
public static class TapeRouteRule
{
    public static (TapeRoute Route, TapeWhyNot Why) Choose(TapeScene scene)
    {
        if (scene.Able) return scene.AnyPlayer ? (TapeRoute.GoesThemself, TapeWhyNot.None) : (TapeRoute.None, TapeWhyNot.NothingToPlayItOn);
        if (scene.PlayerInRoom) return (TapeRoute.PlayerInRoom, TapeWhyNot.None);
        if (scene.RadioInTouch && scene.TapeAtStation) return (TapeRoute.OwnRadio, TapeWhyNot.None);
        if (scene.RadioInTouch && scene.SomebodyAble) return (TapeRoute.FetchedThenRadio, TapeWhyNot.None);
        // Into their room: never by itself where they would hurt whoever came.
        if (scene.PlayerNear && scene.SomebodyAble) return scene.Violent && !scene.Ordered ? (TapeRoute.None, TapeWhyNot.WouldMeanGoingNear) : (TapeRoute.Brought, TapeWhyNot.None);
        if (!scene.PlayerNear && !scene.RadioInTouch) return (TapeRoute.None, TapeWhyNot.NothingToPlayItOn);
        return (TapeRoute.None, TapeWhyNot.NobodyToBringIt);
    }

    /// <summary>Whether anybody has to go into the listener's room for this way.</summary>
    public static bool GoesNear(TapeRoute route) => route == TapeRoute.Brought;
}
