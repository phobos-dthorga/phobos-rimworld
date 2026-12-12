using LudeonTK;
using Phobos.Framework.Computing;
using Phobos.Radio.Minds;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>Dev actions for the rogue persona core (Radio 0.446.0; docs/development/computers-kit.md, "The rogue persona core"), for the test list.</summary>
public static class MindDebugActions
{
    private const string Category = "Phobos Radio";

    static Framework.Machines.CompPhobosMachine? Core()
    {
        if (Find.CurrentMap is not { } map || RogueCores.Least(map) is not { } core)
        {
            Log.Message("[D'thorga Radio] No persona core is fitted in a rack of the colony's on this map.");
            return null;
        }
        return core;
    }

    /// <summary>The least restrained core's restraint falls to a fifth: its two warnings come, and a researcher is wanted (with the setting on).</summary>
    [DebugAction(Category, "Persona core: restraint to a fifth (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void Restless()
    {
        if (Core() is not { } core) return;
        ComputerMinds.SetRestraint(core, 0.2);
        Log.Message("[D'thorga Radio] " + core.parent.LabelShort + "'s mind is held at a fifth now.");
    }

    [DebugAction(Category, "Persona core: sabotage now (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void Sabotage() => Turn(MindAct.Sabotage);

    [DebugAction(Category, "Persona core: seize machines now (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void Seize() => Turn(MindAct.Seize);

    [DebugAction(Category, "Persona core: call a raid now (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void CallRaid() => Turn(MindAct.CallsRaid);

    [DebugAction(Category, "Persona core: escape now (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void Escape() => Turn(MindAct.Escapes);

    /// <summary>The least restrained core turns as asked, at the storyteller's threat points now; what it cannot reach falls back to sabotage, as in play.</summary>
    static void Turn(MindAct act)
    {
        if (Core() is not { } core) return;
        RogueCores.Turn(core, act, StorytellerUtility.DefaultThreatPointsNow(core.parent.Map));
    }
}
