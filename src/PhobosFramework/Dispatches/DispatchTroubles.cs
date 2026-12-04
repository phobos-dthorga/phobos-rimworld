using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Phobos.Framework.Dispatches;

/// <summary>
/// Something that cannot go on, and what it would take (Framework 0.449.0; docs/development/faction-dispatches.md, FD5): what is wrong, the goods that would mend it less what is at hand, and
/// what nobody can bring. Plain data, worked out as it is asked for.
/// </summary>
/// <param name="Subject">The thing itself: a ship's engine, a vehicle.</param>
/// <param name="Label">Its name, as the player knows it.</param>
/// <param name="Causes">What is wrong, a short phrase each.</param>
/// <param name="Goods">What to bring. Empty when all it takes is at hand.</param>
/// <param name="Beyond">What no goods would mend, a whole sentence each.</param>
public sealed record DispatchTrouble(Thing Subject, string Label, List<string> Causes, List<ThingDefCountClass> Goods, List<string> Beyond);

/// <summary>Finds one sort of thing in trouble. A mod with things of its own adds a <see cref="PhobosTroubleSourceDef"/> and a class like this.</summary>
public abstract class DispatchTroubleSource
{
    public PhobosTroubleSourceDef def = null!;

    /// <summary>The player's things of this sort that cannot go on now.</summary>
    public abstract IEnumerable<DispatchTrouble> Find();
}

/// <summary>A sort of thing that a faction may be asked to help with (Framework 0.449.0): all of them are asked about when a call opens.</summary>
public class PhobosTroubleSourceDef : Def
{
    public Type workerClass = null!;

    DispatchTroubleSource? worker;

    public DispatchTroubleSource Worker
    {
        get
        {
            if (worker != null) return worker;
            worker = (DispatchTroubleSource)Activator.CreateInstance(workerClass)!;
            worker.def = this;
            return worker;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (workerClass == null || !typeof(DispatchTroubleSource).IsAssignableFrom(workerClass) || workerClass.IsAbstract)
            yield return "workerClass is not a DispatchTroubleSource that can be made";
    }
}

/// <summary>What is in trouble, over every source.</summary>
public static class DispatchTroubles
{
    public static List<DispatchTrouble> All()
    {
        var all = new List<DispatchTrouble>();
        foreach (PhobosTroubleSourceDef source in DefDatabase<PhobosTroubleSourceDef>.AllDefsListForReading)
        {
            try
            {
                all.AddRange(source.Worker.Find());
            }
            catch (Exception e)
            {
                // One mod's fault must not take the whole call with it.
                FrameworkMod.Logger.ErrorOnce("Dispatches: " + source.defName + " could not say what is in trouble: " + e);
            }
        }
        return all;
    }

    /// <summary>The goods still lacking on a map, where <paramref name="needs"/> are wanted: less what lies there for the colony to use.</summary>
    public static List<ThingDefCountClass> Lacking(Map? map, IEnumerable<ThingDefCountClass> needs)
    {
        var lacking = new List<ThingDefCountClass>();
        foreach (ThingDefCountClass need in needs)
        {
            int held = map == null ? 0 : map.listerThings.ThingsOfDef(need.thingDef).Where(t => !t.IsForbidden(Faction.OfPlayer) && !t.Fogged()).Sum(t => t.stackCount);
            if (need.count > held) lacking.Add(new ThingDefCountClass(need.thingDef, need.count - held));
        }
        return lacking;
    }
}

/// <summary>
/// Help for something that cannot go on (Framework 0.449.0, FD8): the parts it lacks, brought to it wherever it is. With one thing in trouble the call names it; with several it opens a list.
/// </summary>
public sealed class DispatchWorker_Rescue : DispatchWorker
{
    const string PartsKey = "Parts";

    public override DispatchPage? Page(DispatchAsk ask)
    {
        List<DispatchPage> pages = DispatchTroubles.All().Where(t => t.Goods.Count > 0).Select(t => One(ask, t)).ToList();
        if (pages.Count < 2) return pages.FirstOrDefault();
        return new DispatchPage(def, ask)
        {
            OptionText = "PhobosDispatch_RescueSeveral".Translate().Resolve(),
            // Who they are and how lately they were asked is the same for all of them, so it is said once, before the list.
            Refusal = GameComponent_PhobosDispatches.Current?.Refusal(def, ask.Sender, ask.Receiver),
            Text = "PhobosDispatch_RescueWhich".Translate(ask.Sender.Name.Named("FACTION")).Resolve(),
            Pages = pages,
        };
    }

    DispatchPage One(DispatchAsk ask, DispatchTrouble trouble)
    {
        var target = new DispatchTarget_Thing(trouble.Subject);
        int goodwill = def.Price(trouble.Goods, ask.Sender, ask.Receiver);
        var offer = new DispatchOffer(def, ask, PartsKey, def.Choice(PartsKey)!.label, goodwill, trouble.Goods, target, def.DelayFor(ask, target.Tile));
        GameComponent_PhobosDispatches? dispatches = GameComponent_PhobosDispatches.Current;
        string? refusal = dispatches?.Orders.Any(o => o.def == def && o.receiver == ask.Receiver && o.target.Subject == trouble.Subject) == true
            ? "PhobosDispatch_RefuseHelpOnItsWay".Translate(trouble.Label.Named("THING")).Resolve()
            : dispatches?.Refusal(def, ask.Sender, ask.Receiver, goodwill) ?? (target.Find() is { } place
                ? DispatchCouriers.Refusal(ask.Sender, place)
                : "PhobosDispatch_RefuseNotReached".Translate(trouble.Label.Named("THING")).Resolve());
        string text = def.askText.Formatted(ask.Sender.Name.Named("FACTION"), trouble.Label.Named("THING"), trouble.Causes.ToLineList("  - ").Named("CAUSES"),
            Say(trouble.Goods).ToLineList("  - ").Named("GOODS"), offer.DelayTicks.ToStringTicksToPeriod().Named("TIME")).Resolve();
        if (trouble.Beyond.Count > 0) text += "\n\n" + "PhobosDispatch_RescueBeyond".Translate(trouble.Beyond.ToLineList("  - ").Named("WHAT")).Resolve();
        return new DispatchPage(def, ask)
        {
            OptionText = def.optionText.Formatted(trouble.Label.Named("THING")).Resolve(),
            Refusal = refusal,
            Text = text,
            Offers = new List<DispatchOffer> { offer },
        };
    }

    /// <summary>The parts themselves, not the choice's name.</summary>
    public override string What(DispatchOrder order) => Say(order.goods).ToCommaList(useAnd: true);

    static IEnumerable<string> Say(List<ThingDefCountClass> goods) => goods.Select(g => g.LabelCap.ToString());
}
