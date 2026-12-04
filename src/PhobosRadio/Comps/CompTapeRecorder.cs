using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Tapes;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>Gives a building the right-click line for recording a tape, as a radio station has it. Beside it goes the Framework's CompProperties_PhobosTapePlayer.</summary>
public class CompProperties_TapeRecorder : CompProperties
{
    public CompProperties_TapeRecorder() => compClass = typeof(CompTapeRecorder);
}

/// <summary>
/// The tape recorder (Radio 0.223.0; docs/development/radio-care-mail.md, CL18 and CL19): a set that records and plays tapes with no radio and no power line. This gives it the right-click
/// line a radio station has for recording; keeping its tapes is the Framework's tape shelf, and playing them is <see cref="TapePlaying"/>.
/// </summary>
public class CompTapeRecorder : ThingComp
{
    /// <summary>Whether what is recorded at this has pictures: with the camera fitted.</summary>
    public static bool Films(Thing? at) => at != null && RadioUpgrades.Figure(at, RadioUpgrades.TapeCamera, 0f) >= 1f;

    /// <summary>Whether a home has something that films now.</summary>
    public static bool FilmsAt(Map? home) => home != null && TapePlayers.On(home).Any(static player => player is { Works: true, Props.records: true } && player.parent.Faction is { IsPlayer: true } && Films(player.parent));

    public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn) => parent is { Spawned: true, Faction.IsPlayer: true } ? Work.RecordTapeMenu.For(parent, selPawn) : Enumerable.Empty<FloatMenuOption>();
}
