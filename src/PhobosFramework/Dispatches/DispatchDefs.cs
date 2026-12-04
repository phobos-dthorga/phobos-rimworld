using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Patching;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Dispatches;

/// <summary>
/// A kind of dispatch (Framework 0.448.0; docs/development/faction-dispatches.md): one faction sends goods to a place when asked. Who may be asked, what it costs, how long it
/// takes, what there is to choose from, and its words are here, so a kind that offers a choice of goods is XML alone. One that works out what to send names a worker of its own.
/// </summary>
public class PhobosDispatchDef : Def
{
    /// <summary>What makes its offers. The default gives one for each of <see cref="choices"/>.</summary>
    public Type workerClass = typeof(DispatchWorker_Choices);
    /// <summary>Whether only an ally may be asked; else anybody not hostile.</summary>
    public bool alliesOnly = true;
    public TechLevel minTechLevel = TechLevel.Industrial;
    /// <summary>The goodwill asking costs over a comms console.</summary>
    public int goodwill = 15;
    /// <summary>How long before the same faction may be asked for this again, in ticks.</summary>
    public int cooldownTicks = GenDate.TicksPerDay;
    /// <summary>How long it takes to come, in ticks: somewhere between the two, or by the distance and never outside them.</summary>
    public IntRange delayTicks = new(5000, 10000);
    /// <summary>Above 0, how long it takes goes by the distance: an hour to set out, and this many ticks a world tile.</summary>
    public int ticksPerTile;
    /// <summary>Above 0, the price goes by what is sent: a point of goodwill for this much silver's worth, between <see cref="goodwill"/> and <see cref="mostGoodwill"/>.</summary>
    public float silverPerGoodwill;
    public int mostGoodwill = 40;
    /// <summary>An ally's share of a price by worth.</summary>
    public float allyShare = 1f;
    /// <summary>The share of the goodwill that returns if what it was for is gone when they get there.</summary>
    public float refundIfGone = 1f;
    /// <summary>Above 0, somebody may be sent to do the work too, for this much more goodwill (Framework 0.454.0).</summary>
    public int visitorGoodwill;
    /// <summary>What it costs more to have them land among enemies, and what is lost besides if what they came in is destroyed.</summary>
    public int dangerGoodwill = 10;
    public int lostRideGoodwill = 15;
    /// <summary>How high it flies on its way, metres above the ground, and how large a radar sees it, square metres (Framework 0.458.0): what enemies of theirs on the way have to shoot at.</summary>
    public float flightMetres = 1000f;
    public float flightSquareMetres = 10f;
    /// <summary>The player's setting that keeps visitors away, as <see cref="setting"/>.</summary>
    public string visitorSetting = "";
    /// <summary>The player's setting that switches it off, by the name it is registered under (PatchFlags), read as a call opens. Empty for none.</summary>
    public string setting = "";
    /// <summary>What there is to choose from.</summary>
    public List<DispatchChoice> choices = new();

    /// <summary>The offer on a call; {GOODWILL} is the price.</summary>
    [MustTranslate] public string optionText = "";
    /// <summary>The page the offer opens; {FACTION} and {VALUE}.</summary>
    [MustTranslate] public string askText = "";
    /// <summary>What they say once asked; {FACTION}.</summary>
    [MustTranslate] public string sentText = "";
    [MustTranslate] public string letterLabel = "";
    /// <summary>The letter as it comes; {FACTION} and {WHAT}. How it comes down is the courier's own sentence after it.</summary>
    [MustTranslate] public string letterText = "";

    DispatchWorker? worker;

    public DispatchWorker Worker
    {
        get
        {
            if (worker != null) return worker;
            worker = (DispatchWorker)Activator.CreateInstance(workerClass)!;
            worker.def = this;
            return worker;
        }
    }

    /// <summary>Whether the player has it switched on.</summary>
    public bool On => setting.NullOrEmpty() || PatchFlags.IsOn(setting);

    /// <summary>Whether somebody may be sent to do the work, not only the goods.</summary>
    public bool SendsVisitors => visitorGoodwill > 0 && (visitorSetting.NullOrEmpty() || PatchFlags.IsOn(visitorSetting));

    /// <summary>What a visitor costs beside the goods.</summary>
    public int VisitorPrice(Faction sender, Faction receiver, bool danger) =>
        Math.Max(1, (int)Math.Round((visitorGoodwill + (danger ? dangerGoodwill : 0)) * (sender.RelationKindWith(receiver) == FactionRelationKind.Ally ? allyShare : 1f), MidpointRounding.AwayFromZero));

    /// <summary>What these goods cost from this faction, in goodwill, over a comms console.</summary>
    public int Price(IEnumerable<ThingDefCountClass> goods, Faction sender, Faction receiver)
    {
        if (silverPerGoodwill <= 0f) return goodwill;
        float silver = goods.Sum(g => g.thingDef.BaseMarketValue * g.count);
        return DispatchRule.Goodwill(silver, silverPerGoodwill, goodwill, mostGoodwill, sender.RelationKindWith(receiver) == FactionRelationKind.Ally ? allyShare : 1f);
    }

    /// <summary>How long it would take to come to a place on the world map, in ticks.</summary>
    public int DelayFor(DispatchAsk ask, PlanetTile to)
    {
        if (ticksPerTile <= 0) return delayTicks.RandomInRange;
        return DispatchRule.JourneyTicks(WorldPlaces.TilesApart(ask.StartFor(to), to), ticksPerTile, delayTicks.min, delayTicks.max);
    }

    /// <summary>How long they are under way over so many tiles, in ticks: for the way home, which nobody waits for.</summary>
    public int Journey(double tiles) => DispatchRule.JourneyTicks(tiles, TicksPerTile, delayTicks.min, delayTicks.max);

    /// <summary>How much longer the way round takes than the straight one, both in tiles, in ticks (Framework 0.458.0).</summary>
    public int Longer(double straight, double round) => (int)(Math.Max(0.0, round - straight) * TicksPerTile);

    int TicksPerTile => ticksPerTile > 0 ? ticksPerTile : DispatchRule.UsualTicksPerTile;

    /// <summary>What flies, as anybody on the way sees it.</summary>
    public SkyTraveller Traveller(Faction sender) => new(sender, flightMetres, flightSquareMetres);

    public DispatchChoice? Choice(string key) => choices.Find(c => c.key == key);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (!typeof(DispatchWorker).IsAssignableFrom(workerClass) || workerClass.IsAbstract) yield return "workerClass is not a DispatchWorker that can be made";
        if (flightMetres <= 0f || flightSquareMetres <= 0f) yield return "flightMetres and flightSquareMetres must be above 0";
        if (goodwill < 0) yield return "goodwill must not be below 0";
        if (silverPerGoodwill > 0f && mostGoodwill < goodwill) yield return "mostGoodwill is below goodwill, the least it costs";
        if (workerClass == typeof(DispatchWorker_Choices) && choices.Count == 0) yield return "it offers nothing: it has no choices";
        var keys = new HashSet<string>();
        foreach (DispatchChoice choice in choices)
        {
            if (choice.key.NullOrEmpty() || !keys.Add(choice.key)) yield return "each choice needs a key of its own: '" + choice.key + "'";
            if (workerClass == typeof(DispatchWorker_Choices) && choice.goods.Count == 0) yield return "the choice '" + choice.key + "' sends nothing";
        }
    }
}

/// <summary>One thing to choose on a dispatch's page: a load of about so much silver's worth.</summary>
public class DispatchChoice
{
    /// <summary>Its name in saves; never shown.</summary>
    [TranslationHandle] public string key = "";
    [MustTranslate] public string label = "";
    public float valueSilver = 800f;
    public List<DispatchGood> goods = new();
}

/// <summary>One thing in a load, and its share of the load's value.</summary>
public class DispatchGood
{
    public ThingDef thing = null!;
    public float share = 1f;
}

/// <summary>
/// A way to get there (Framework 0.448.0): what brings goods to a place. Every one that can is considered, the lowest <see cref="order"/> first, so another mod's way
/// is a Def and a worker, and works for every kind of dispatch.
/// </summary>
public class PhobosCourierDef : Def
{
    public Type workerClass = typeof(DispatchCourier_DropPods);
    public int order = 100;
    /// <summary>Whether it goes to maps on the planet's ground, to maps in space, and to a convoy on the road, which has no map.</summary>
    public bool ground = true;
    public bool space;
    public bool road;
    /// <summary>How it comes down, a whole sentence for the letter.</summary>
    [MustTranslate] public string arrivalText = "";

    DispatchCourier? worker;

    public DispatchCourier Worker
    {
        get
        {
            if (worker != null) return worker;
            worker = (DispatchCourier)Activator.CreateInstance(workerClass)!;
            worker.def = this;
            return worker;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (!typeof(DispatchCourier).IsAssignableFrom(workerClass) || workerClass.IsAbstract) yield return "workerClass is not a DispatchCourier that can be made";
        if (!ground && !space && !road) yield return "it goes nowhere: neither ground, space nor the road";
    }
}
