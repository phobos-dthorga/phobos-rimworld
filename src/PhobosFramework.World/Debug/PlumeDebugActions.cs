using System.Linq;
using LudeonTK;
using Phobos.Framework.Buildings;
using RimWorld;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>For seeing others learn of a works by its smoke without a town in sight (Framework 0.1021.0). It changes the running game: use a copy of the save.</summary>
public static class PlumeDebugActions
{
    [DebugAction(DebugCategory.Name, "Works: seen as if every town stood 300 km nearer", allowedGameStates = AllowedGameStates.Playing)]
    public static void Look()
    {
        int news = SeenPlumes.Hourly(asIfNearer: 300);
        int smoking = Find.Maps.Where(static map => map.IsPlayerHome).Sum(static map => Plumes.On(map).Count(static plume => plume.RiseMetres > 0 || plume.Shines));
        Messages.Message(smoking + " works with something to see; news to " + news + " factions.", MessageTypeDefOf.TaskCompletion, historical: false);
    }
}
