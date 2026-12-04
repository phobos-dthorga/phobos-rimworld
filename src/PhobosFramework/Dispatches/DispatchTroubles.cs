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
public sealed record DispatchTrouble(Thing Subject, string Label, List<string> Causes, List<ThingDefCountClass> Goods, List<string> Beyond)
{
    /// <summary>What somebody who came could do there, in the order it is best done (Framework 0.454.0). Empty when nobody could.</summary>
    public List<DispatchTask> Tasks { get; init; } = new();

    /// <summary>What they would bring for it: what lies about on the map is not theirs to look for, so it is not taken off.</summary>
    public List<ThingDefCountClass> WorkGoods { get; init; } = new();

    /// <summary>What no goods would mend but somebody who came would, a whole sentence each: said where nobody can.</summary>
    public List<string> OnlyWork { get; init; } = new();
}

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
/// Help for something that cannot go on (Framework 0.449.0, FD8): the parts it lacks, brought to it wherever it is, or somebody who comes with them and does the work (0.454.0, FD10). With one
/// thing in trouble the call names it; with several it opens a list.
/// </summary>
public sealed class DispatchWorker_Rescue : DispatchWorker
{
    const string PartsKey = "Parts", MechanicKey = "Mechanic", AnywayKey = "MechanicAnyway";

    public override DispatchPage? Page(DispatchAsk ask)
    {
        List<DispatchPage> pages = DispatchTroubles.All().Where(t => t.Goods.Count > 0 || Comes(t)).Select(t => One(ask, t)).ToList();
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

    /// <summary>Whether somebody could be sent for this at all.</summary>
    bool Comes(DispatchTrouble trouble) => trouble.Tasks.Count > 0 && def.SendsVisitors;

    DispatchPage One(DispatchAsk ask, DispatchTrouble trouble)
    {
        var target = new DispatchTarget_Thing(trouble.Subject);
        int delay = def.DelayFor(ask, target.Tile);
        DispatchPlace? at = target.Find();
        var offers = new List<DispatchOffer>();
        var says = new List<string>
        {
            def.askText.Formatted(ask.Sender.Name.Named("FACTION"), trouble.Label.Named("THING"), trouble.Causes.ToLineList("  - ").Named("CAUSES"), delay.ToStringTicksToPeriod().Named("TIME")).Resolve(),
        };
        if (trouble.Goods.Count > 0)
        {
            says.Add("PhobosDispatch_RescueParts".Translate(Say(trouble.Goods).ToLineList("  - ").Named("GOODS")).Resolve());
            offers.Add(new DispatchOffer(def, ask, PartsKey, def.Choice(PartsKey)!.label, def.Price(trouble.Goods, ask.Sender, ask.Receiver), trouble.Goods, target, delay));
        }
        string? nobody = null;
        string? noDrop = at is { } spot ? DispatchCouriers.Refusal(ask.Sender, spot) : null;
        if (Comes(trouble) && at is { } place)
        {
            nobody = DispatchCarriers.Refusal(ask.Sender, place);
            if (nobody != null) says.Add("PhobosDispatch_RescueNoMechanic".Translate(nobody.Named("WHY")).Resolve());
            else
            {
                bool danger = PlaceDanger.To(ask.Sender, place) != null;
                if (trouble.Goods.Count == 0) says.Add("PhobosDispatch_RescueOnlyWork".Translate().Resolve());
                says.Add("PhobosDispatch_RescueMechanic".Translate(trouble.Tasks.Select(t => t.Label).ToLineList("  - ").Named("TASKS")).Resolve());
                if (danger) says.Add("PhobosDispatch_RescueDanger".Translate(trouble.Label.Named("THING"), ask.Sender.Name.Named("FACTION"), def.lostRideGoodwill.Named("GOODWILL")).Resolve());
                int theirs = def.VisitorPrice(ask.Sender, ask.Receiver, danger);
                string key = danger ? AnywayKey : MechanicKey;
                offers.Add(new DispatchOffer(def, ask, key, def.Choice(key)!.label, theirs + (trouble.WorkGoods.Count > 0 ? def.Price(trouble.WorkGoods, ask.Sender, ask.Receiver) : 0),
                    trouble.WorkGoods, target, delay) { Visit = new DispatchVisitPlan(trouble.Tasks, theirs, danger) });
            }
        }
        // Where nothing can be dropped but somebody can land, only they are offered.
        if (noDrop != null && offers.Any(o => o.Visit != null)) offers.RemoveAll(o => o.Visit == null);
        List<string> beyond = offers.Any(o => o.Visit != null) ? trouble.Beyond : trouble.Beyond.Concat(trouble.OnlyWork).ToList();
        if (beyond.Count > 0) says.Add("PhobosDispatch_RescueBeyond".Translate(beyond.ToLineList("  - ").Named("WHAT")).Resolve());
        return new DispatchPage(def, ask)
        {
            OptionText = def.optionText.Formatted(trouble.Label.Named("THING")).Resolve(),
            Refusal = Refusal(ask, trouble, at, offers, nobody ?? noDrop, noDrop),
            Text = string.Join("\n\n", says),
            Offers = offers,
        };
    }

    string? Refusal(DispatchAsk ask, DispatchTrouble trouble, DispatchPlace? at, List<DispatchOffer> offers, string? nobody, string? noDrop)
    {
        GameComponent_PhobosDispatches? dispatches = GameComponent_PhobosDispatches.Current;
        if (dispatches?.Orders.Any(o => o.def == def && o.receiver == ask.Receiver && o.target.Subject == trouble.Subject) == true)
            return "PhobosDispatch_RefuseHelpOnItsWay".Translate(trouble.Label.Named("THING")).Resolve();
        if (dispatches?.Refusal(def, ask.Sender, ask.Receiver, offers.Select(o => o.Goodwill).DefaultIfEmpty(0).Min()) is { } refused) return refused;
        if (at == null) return "PhobosDispatch_RefuseNotReached".Translate(trouble.Label.Named("THING")).Resolve();
        // Somebody can come, or somebody can drop the parts: either will do.
        return offers.Any(o => o.Visit != null) ? null : offers.Count > 0 ? noDrop : nobody ?? "PhobosDispatch_VisitNoWay".Translate(ask.Sender.Name.Named("FACTION")).Resolve();
    }

    /// <summary>The parts themselves, not the choice's name; and who comes with them.</summary>
    public override string What(string key, List<ThingDefCountClass> goods)
    {
        string parts = Say(goods).ToCommaList(useAnd: true);
        return key == PartsKey ? parts : goods.Count == 0 ? "PhobosDispatch_AMechanic".Translate().Resolve() : "PhobosDispatch_AMechanicWith".Translate(parts.Named("GOODS")).Resolve();
    }
}
