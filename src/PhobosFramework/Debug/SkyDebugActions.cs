using System.Linq;
using LudeonTK;
using Phobos.Framework.Dispatches;
using Phobos.Framework.Incidents;
using Phobos.Framework.Skies;
using RimWorld;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>For trying the dangers of the air without waiting for chance (Framework 0.458.0). The first only reads; the others change the running game, as their names say.</summary>
public static class SkyDebugActions
{
    static void Say(string text) => Messages.Message(text, MessageTypeDefOf.TaskCompletion, historical: false);

    [DebugAction(DebugCategory.Name, "Skies: list every air defence and the storyteller's share", allowedGameStates = AllowedGameStates.Playing)]
    public static void ListSites()
    {
        if (WorldComponent_PhobosSkies.Current is not { } skies) return;
        Log.Message("[Phobos] The storyteller's share of a chance is " + StoryMercy.Share().ToString("0.00") + ". " + skies.Sites.Count + " sites:\n"
            + string.Join("\n", skies.Sites.OrderBy(static s => s.Faction.Name).Select(static s => s.Says + (s.Known ? " (known)" : "") + (s.Faction.HostileTo(Faction.OfPlayer) ? " (enemy)" : ""))));
    }

    [DebugAction(DebugCategory.Name, "Skies: come to know of every air defence", allowedGameStates = AllowedGameStates.Playing)]
    public static void KnowAll()
    {
        if (WorldComponent_PhobosSkies.Current is not { } skies) return;
        foreach (SkySite site in skies.Sites) skies.Learn(site, "dev");
        Say(skies.Sites.Count + " sites are known.");
    }

    [DebugAction(DebugCategory.Name, "Skies: shoot down what other factions have on its way to you", allowedGameStates = AllowedGameStates.Playing)]
    public static void ShootDown() => Say((GameComponent_PhobosDispatches.Current?.DevShootDown() ?? 0) + " shot down.");
}
