using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Launch;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>For looking at what other sides know of a boat or a silo with missiles (Framework 0.970.0), and for teaching them. The first only reads; the second changes the running game.</summary>
public static class KnownArmsDebugActions
{
    /// <summary>The selected things that launch missiles, on a map or in a selected caravan.</summary>
    static IEnumerable<Thing> Selected() =>
        Find.Selector.SelectedObjects.OfType<Thing>().Concat((Find.WorldSelector?.SelectedObjects.OfType<Caravan>() ?? Enumerable.Empty<Caravan>()).SelectMany(static caravan => caravan.PawnsListForReading))
            .Where(static thing => KnownArms.Launchers(thing) > 0);

    static IEnumerable<Faction> Others(Thing thing) =>
        Find.FactionManager.AllFactionsVisible.Where(faction => faction != thing.Faction && faction.def.humanlikeFaction && !faction.defeated);

    [DebugAction(DebugCategory.Name, "Missile boats: what each side knows of the selected", allowedGameStates = AllowedGameStates.Playing)]
    public static void Say()
    {
        foreach (Thing thing in Selected())
        {
            Log.Message("[Phobos] " + thing.LabelShort + (KnownArms.AtSea(thing) ? ", at sea" : KnownArms.LiesAtHome(thing) ? ", at home" : ", neither at sea nor at home") + ":\n"
                + string.Join("\n", Others(thing).Select(faction => faction.Name + ": " + (KnownArms.Found(faction, thing) ? "found it" : KnownArms.Knows(faction, thing) ? "knows it exists, not where" : "knows nothing of it")
                    + ", " + KnownArms.WordOf(faction, thing))));
            foreach (Faction faction in Others(thing))
            {
                string knows = KnownArms.Found(faction, thing) ? "found" : KnownArms.Knows(faction, thing) ? "exists" : "nothing";
                if (Seen.Wants("framework.arms-asked", thing, knows)) Seen.Note("framework.arms-asked", thing, faction.Name, knows);
            }
        }
    }

    /// <summary>As if every nuclear burst that is remembered had fallen longer ago: their fallout falls away with age, and ports open again (Framework 0.981.1).</summary>
    [DebugAction(DebugCategory.Name, "Ports: the nuclear strikes fell longer ago...", allowedGameStates = AllowedGameStates.Playing)]
    public static void Age() => Find.WindowStack.Add(new FloatMenu(new[] { 15, 60, 300, 900 }.Select(static days => new FloatMenuOption(days + " days", () => WorldFallout.Age(days))).ToList()));

    [DebugAction(DebugCategory.Name, "Missile boats: every side learns of the selected", allowedGameStates = AllowedGameStates.Playing)]
    public static void Teach()
    {
        foreach (Thing thing in Selected())
            foreach (Faction faction in Others(thing).ToList()) KnownArms.Learn(faction, thing, KnowledgeDefOf.PhobosFramework_WayCarriedHome, told: true, KnownArms.Counted(thing));
        Messages.Message("Every side knows of it now.", MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>Finishes the bay being sealed or opened now on each of the selected, as if a builder had just done.</summary>
    [DebugAction(DebugCategory.Name, "Missile boats: finish sealing or opening on the selected", allowedGameStates = AllowedGameStates.Playing)]
    public static void FinishSeal()
    {
        foreach (Thing thing in Selected())
            foreach (ISealedBays bays in ((ThingWithComps)thing).AllComps.OfType<ISealedBays>()) bays.Seal.Finish();
    }

    /// <summary>As if a satellite of every side had passed over in daylight: what lies under a roof, or under water, is not in the picture.</summary>
    [DebugAction(DebugCategory.Name, "Missile boats: every side pictures this map now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    public static void Picture()
    {
        Map map = Find.CurrentMap;
        var news = new HashSet<Thing>();
        foreach (Faction faction in Find.FactionManager.AllFactionsVisible.Where(static faction => !faction.IsPlayer && !faction.defeated && !faction.temporary).ToList())
            news.UnionWith(KnownArms.Pictured(faction, map, 5 * GenDate.TicksPerDay, told: true));
        Messages.Message(KnownArms.On(map).Count + " with missiles here; " + news.Count + " in a picture for the first time.", MessageTypeDefOf.TaskCompletion, historical: false);
    }
}
