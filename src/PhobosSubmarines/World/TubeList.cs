using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Launch;
using Phobos.VehicleSystems;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.Submarines;

/// <summary>
/// Her tubes in her window (Submarines 0.41.0; WM19 in docs/development/strategic-submarine-world.md): what is in each, and whether it is sealed. A click on one offers its order: to
/// seal it, to open it again, or to stop. Presentation only: the orders are <see cref="BaySealWork"/>'s.
/// </summary>
public static class TubeList
{
    public static void Register() => HullWindowSections.Add(Section);

    static HullWindowSection? Section(VehiclePawn boat)
    {
        if (boat.GetComp<CompPhobosLaunchTubes>() is not { } comp) return null;
        IReadOnlyList<ThingDef?> tubes = comp.Tubes;
        var section = new HullWindowSection { Title = "PhobosSubmarines_TubesTitle".Translate().Resolve(), Tip = "PhobosSubmarines_TubesTip".Translate().Resolve() };
        bool ours = boat.Faction == Faction.OfPlayer;
        for (int i = 0; i < tubes.Count; i++)
        {
            int tube = i;
            string holds = BaySealing.StateText(comp.Seal, i)?.UncapitalizeFirst() ?? (tubes[i] is not { } load ? "PhobosSubmarines_TubeEmpty".Translate().Resolve()
                : comp.CountIn(i) > 1 ? "PhobosSubmarines_TubeSeveral".Translate(load.LabelCap.Named("LOAD"), comp.CountIn(i).Named("COUNT")).Resolve() : load.LabelCap.Resolve());
            section.Lines.Add(new HullWindowLine("PhobosSubmarines_TubeLine".Translate((i + 1).Named("NUMBER"), holds.Named("HOLDS")).Resolve(),
                ours ? BaySealing.OrderFor(comp.Seal, i).Desc : null, Do: ours ? () => Offer(comp, tube) : null));
        }
        string how = Enumerable.Range(0, tubes.Count).Any(i => !comp.Seal.IsOpen(i)) ? "some sealed" : "all open";
        if (Seen.Wants("submarines.tube-list", boat, how)) Seen.Note("submarines.tube-list", boat, boat.LabelShort, how);
        return section;
    }

    /// <summary>The order the tube has now, greyed with its reason where it cannot be given.</summary>
    static void Offer(CompPhobosLaunchTubes comp, int tube)
    {
        BayOrder order = BaySealing.OrderFor(comp.Seal, tube);
        Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
        {
            order.Why == null ? new FloatMenuOption(order.Label, order.Do) : new FloatMenuOption(order.Label + " (" + order.Why + ")", null),
        }));
    }
}
