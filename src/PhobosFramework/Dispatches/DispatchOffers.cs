using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Dispatches;

/// <summary>Somebody asking a faction for something.</summary>
/// <param name="Sender">The faction asked.</param>
/// <param name="Asker">Who asks, or null.</param>
/// <param name="Home">The colony it is for.</param>
/// <param name="Receiver">Whose colony it is.</param>
/// <param name="From">Where they would set out from, or null for the nearest place of theirs.</param>
public sealed record DispatchAsk(Faction Sender, Pawn? Asker, Map Home, Faction Receiver, PlanetTile? From = null);

/// <summary>One thing a faction would send, with its price: plain data, shown by a console, a radio call or anything else in its own way.</summary>
public sealed record DispatchOffer(PhobosDispatchDef Def, DispatchAsk Ask, string Key, string Label, int Goodwill, List<ThingDefCountClass> Goods,
    DispatchTarget Target, int DelayTicks)
{
    /// <summary>The line to choose, with this price where it names one.</summary>
    public string Option(int goodwill) => Label.Formatted(goodwill.Named("GOODWILL")).Resolve();
}

/// <summary>A page of a call: what the line that opens it says, why it is refused, or null; and what it says and offers, or the pages it leads on to.</summary>
public sealed record DispatchPage(PhobosDispatchDef Def, DispatchAsk Ask)
{
    /// <summary>The line on the call, where it is not the kind's own.</summary>
    public string? OptionText { get; init; }
    /// <summary>The price the line itself names, where the kind has one.</summary>
    public int Goodwill { get; init; }
    public string? Refusal { get; init; }
    public string Text { get; init; } = "";
    public List<DispatchOffer> Offers { get; init; } = new();
    public List<DispatchPage> Pages { get; init; } = new();

    /// <summary>The line on the call, with this price.</summary>
    public string Option(int goodwill) => OptionText ?? Def.optionText.Formatted(goodwill.Named("GOODWILL")).Resolve();

    /// <summary>What they say once it is asked for.</summary>
    public string Sent(DispatchOffer offer) =>
        Def.sentText.Formatted(Ask.Sender.Name.Named("FACTION"), (offer.Target.Label ?? "").Named("THING")).Resolve() + offer.Target.Hint();
}

/// <summary>What each faction would send, for whatever shows it (Framework 0.448.0). Worked out only as it is asked for; nothing is kept.</summary>
public static class DispatchOffers
{
    /// <summary>The pages a call to this faction offers, refused ones among them with their reasons.</summary>
    public static IEnumerable<DispatchPage> For(DispatchAsk ask)
    {
        if (ask.Sender is not { IsPlayer: false } || ask.Sender == ask.Receiver || ask.Sender.HostileTo(ask.Receiver)) yield break;
        foreach (PhobosDispatchDef def in DefDatabase<PhobosDispatchDef>.AllDefsListForReading)
            if (def.On && def.Worker.Page(ask) is { } page) yield return page;
    }
}

/// <summary>What one kind of dispatch offers (Framework 0.448.0). A kind that works out what to send is a class of its own, named by its Def.</summary>
public abstract class DispatchWorker
{
    public PhobosDispatchDef def = null!;

    /// <summary>Its page for this call, or null when there is nothing to say of it.</summary>
    public abstract DispatchPage? Page(DispatchAsk ask);

    /// <summary>What was sent, for the letter: a choice's name, or a list.</summary>
    public virtual string What(DispatchOrder order) =>
        def.Choice(order.key)?.label ?? order.goods.Select(g => g.LabelCap.ToString()).ToCommaList();
}

/// <summary>A choice of loads, each written in the Def.</summary>
public sealed class DispatchWorker_Choices : DispatchWorker
{
    public override DispatchPage Page(DispatchAsk ask)
    {
        var target = new DispatchTarget_Colony(ask.Home, ask.Asker);
        string? refusal = GameComponent_PhobosDispatches.Current?.Refusal(def, ask.Sender, ask.Receiver, def.goodwill)
            ?? (target.Find() is { } place ? DispatchCouriers.Refusal(ask.Sender, place) : null);
        string text = def.askText.Formatted(ask.Sender.Name.Named("FACTION"), def.choices.Max(c => c.valueSilver).ToString("0").Named("VALUE")).Resolve();
        List<DispatchOffer> offers = def.choices.Select(c =>
            new DispatchOffer(def, ask, c.key, c.label.CapitalizeFirst(), def.goodwill, Goods(c), target, def.DelayFor(ask, target.Tile))).ToList();
        return new DispatchPage(def, ask) { Goodwill = def.goodwill, Refusal = refusal, Text = text, Offers = offers };
    }

    /// <summary>The load's things: each its share of the value, in whole numbers.</summary>
    public static List<ThingDefCountClass> Goods(DispatchChoice choice)
    {
        float shares = choice.goods.Sum(g => g.share);
        return choice.goods.Select(g => new ThingDefCountClass(g.thing, DispatchRule.CountFor(choice.valueSilver * g.share / shares, g.thing.BaseMarketValue))).ToList();
    }
}
