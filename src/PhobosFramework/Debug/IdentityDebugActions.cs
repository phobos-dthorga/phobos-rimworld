using System.Linq;
using Phobos.Framework.Identity;
using LudeonTK;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>Dev actions for the Identity cards (Framework 0.472.0; docs/development/identity-cards.md): read a stranger at once, or forget it.</summary>
public static class IdentityDebugActions
{
    /// <summary>Select strangers or their bodies: each is read as if a colonist had looked through their things, the first selected colonist as reader.</summary>
    [DebugAction(DebugCategory.Name, "Identity: read selected strangers now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    public static void ReadNow()
    {
        Pawn? reader = DebugSelection.SelectedThings<Pawn>().FirstOrDefault(static pawn => pawn.IsColonist);
        int read = 0;
        foreach (Thing thing in DebugSelection.SelectedThings<Thing>().ToList())
        {
            if (ITab_PhobosIdentity.PersonIn(thing) is not { } person || IdentityCards.Readable(person)) continue;
            IdentityCards.Search(person, reader);
            read++;
        }
        Log.Message(FrameworkMod.LogPrefix + " Identity: read " + read + " stranger(s).");
    }

    /// <summary>Select strangers or their bodies: forgets that anybody looked through their things, so it can be tried again. Their first reading's
    /// letters and log lines come again too.</summary>
    [DebugAction(DebugCategory.Name, "Identity: forget selected strangers were read", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    public static void Forget()
    {
        int forgot = 0;
        foreach (Thing thing in DebugSelection.SelectedThings<Thing>().ToList())
            if (ITab_PhobosIdentity.PersonIn(thing) is { } person && IdentityCards.Forget(person)) forgot++;
        Log.Message(FrameworkMod.LogPrefix + " Identity: forgot " + forgot + " stranger(s).");
    }

    /// <summary>Select bodies: each person's effects are kept now, as if the body had been destroyed where it lies (KS2); the body stays (Framework 0.473.0).</summary>
    [DebugAction(DebugCategory.Name, "Identity: keep selected bodies' effects now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    public static void KeepNow()
    {
        int kept = DebugSelection.SelectedThings<Corpse>().ToList().Count(Keepsakes.KeepNow);
        Log.Message(FrameworkMod.LogPrefix + " Identity: kept the effects of " + kept + " body(ies); they are put down at the next tick.");
    }

    /// <summary>
    /// Select a colonist: the game's own duplication copies them beside themselves, as the obelisk would, with the hooks that follow (DU1 to DU7,
    /// the Radio's DU2 and DU5). Needs Anomaly.
    /// </summary>
    [DebugAction(DebugCategory.Name, "Identity: duplicate selected colonist", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    public static void Duplicate()
    {
        if (!ModsConfig.AnomalyActive || DebugSelection.SelectedThings<Pawn>().FirstOrDefault(static pawn => pawn.IsColonist && pawn.Spawned) is not { } pawn)
        {
            Log.Message(FrameworkMod.LogPrefix + " Identity: select one spawned colonist, with Anomaly active.");
            return;
        }
        Pawn copy = Find.PawnDuplicator.Duplicate(pawn);
        GenSpawn.Spawn(copy, CellFinder.StandableCellNear(pawn.Position, pawn.Map, 3f), pawn.Map);
        Log.Message(FrameworkMod.LogPrefix + " Identity: copied " + pawn.LabelShort + " (set " + Duplicates.SetOf(pawn) + ").");
    }
}
