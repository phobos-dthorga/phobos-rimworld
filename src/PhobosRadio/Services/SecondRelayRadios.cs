using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A second relay radio at a relay mast (Radio 0.250.0; docs/development/relay-mast-sharing.md; the owner's decisions of 6 Dec 2026, "Build it now" and
/// "Sharing parts when needed"). It shares the mast's antenna through a combiner, so the mast relays on twice the channels, and every transmitter through
/// the combiner sends weaker by the rules' <see cref="RadioRulesDef.combinerLossDb"/>. Its price is the radio's and the combiner's, and a data modem's
/// too where the mast sends data on, each named before the caravan pays [all authored]. The combiner sits in the mast's cabinet and the radio shares its
/// antenna, so nothing of it shows from outside.
/// <para>Cost: nothing each tick; a node's channel count and its transmit power are read when a route is worked out, as before.</para>
/// </summary>
public static class SecondRelayRadios
{
    static RadioRulesDef Rules => RadioRulesDef.Current;

    /// <summary>What fitting one takes at this mast: the radio, the combiner and, where the mast sends data on, a data modem for the new radio.</summary>
    public static List<(ThingDef What, int Count)> Cost(WorldObject_PhobosRelayMast mast)
    {
        var lines = new List<(ThingDef What, int Count)>();
        void Add(ThingDef what, int count)
        {
            int at = lines.FindIndex(line => line.What == what);
            if (at < 0) lines.Add((what, count));
            else lines[at] = (what, lines[at].Count + count);
        }
        foreach (ThingDefCountClass line in Rules.secondRelayRadioCosts) Add(line.thingDef, line.count);
        foreach (ThingDefCountClass line in Rules.combinerCosts) Add(line.thingDef, line.count);
        if (mast.CarriesData) foreach ((ThingDef what, int count) in DataRelays.KitCost) Add(what, count);
        return lines;
    }

    static string Text(IEnumerable<(ThingDef What, int Count)> lines) => lines.Select(static line => new ThingDefCountClass(line.What, line.Count).Summary).ToCommaList(useAnd: true);

    static string Text(List<ThingDefCountClass> lines) => lines.Select(static line => line.Summary).ToCommaList(useAnd: true);

    static IEnumerable<Thing> Carried(Caravan caravan, ThingDef what) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == what);

    /// <summary>Why a caravan cannot fit one now, or null.</summary>
    public static string? Refusal(Caravan caravan, WorldObject_PhobosRelayMast mast)
    {
        if (mast.SecondRadio) return "PhobosRadio_SecondRadioFittedAlready".Translate().Resolve();
        List<(ThingDef What, int Count)> cost = Cost(mast);
        return cost.Any(line => Stacks.Count(Carried(caravan, line.What)) < line.Count) ? "PhobosRadio_DataRelayShort".Translate(Text(cost).Named("COST")).Resolve() : null;
    }

    public static void Fit(Caravan caravan, WorldObject_PhobosRelayMast mast)
    {
        if (Refusal(caravan, mast) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        foreach ((ThingDef what, int count) in Cost(mast)) Stacks.Spend(Carried(caravan, what), count);
        mast.FitSecondRadio();
        DataWays.Forget();
        Messages.Message("PhobosRadio_SecondRadioFitted".Translate(mast.LabelCap.Named("PLACE"), mast.Channels.Named("CHANNELS")), mast, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.second-relay-radio", null, mast.CarriesData ? "data" : "speech"))
            Seen.Note("radio.second-relay-radio", null, mast.LabelCap, mast.CarriesData ? "data" : "speech", new[] { new KeyValuePair<string, double>("channels", mast.Channels) });
    }

    /// <summary>The button a caravan of the colony's has on the mast's tile; once fitted it stays, greyed out, saying so.</summary>
    public static IEnumerable<Gizmo> ForCaravan(Caravan caravan, WorldObject_PhobosRelayMast mast)
    {
        if (!caravan.IsPlayerControlled) yield break;
        string modem = mast.CarriesData ? "PhobosRadio_SecondRadioModem".Translate(Text(DataRelays.KitCost).Named("MODEM")).Resolve() : "";
        var fit = new Command_Action
        {
            defaultLabel = "PhobosRadio_SecondRadioFit".Translate(),
            defaultDesc = "PhobosRadio_SecondRadioFitDesc".Translate(mast.LabelCap.Named("PLACE"), (RadioRulesDef.Current.repeaterChannels * 2).Named("CHANNELS"),
                Text(Rules.secondRelayRadioCosts).Named("RADIO"), Text(Rules.combinerCosts).Named("COMBINER"), modem.Named("MODEM")),
            icon = Phobos.Framework.Kit.KitIcons.Get("Phobos/Radio/World/RelayMast"),
            action = () => Fit(caravan, mast),
        };
        if (Refusal(caravan, mast) is { } why) fit.Disable(why);
        yield return fit;
        if (!mast.SecondRadio) yield break;
        var cavity = new Command_Action
        {
            defaultLabel = "PhobosRadio_CavityCombinerFit".Translate(),
            defaultDesc = "PhobosRadio_CavityCombinerFitDesc".Translate(mast.LabelCap.Named("PLACE"), Rules.combinerLossDb.ToString("0.#").Named("PLAIN"),
                Rules.cavityCombinerLossDb.ToString("0.#").Named("CAVITY"), Text(Rules.cavityCombinerCosts).Named("COST")),
            icon = Phobos.Framework.Kit.KitIcons.Get("Phobos/Radio/World/RelayMast"),
            action = () => FitCavity(caravan, mast),
        };
        if (CavityRefusal(caravan, mast) is { } cavityWhy) cavity.Disable(cavityWhy);
        yield return cavity;
    }

    // ---- A tuned cavity combiner (Radio 0.490.0; docs/development/rtg-carried.md, the owner's card rc-cavity-combiner of 15 Dec 2026) ----
    // In place of the plain combiner, at a mast with two relay radios: it loses less with no power, so a generator there has less to make up. The plain
    // combiner it replaces is left in the cabinet, not given back [authored]. It sits in the cabinet as the plain one did, so nothing shows.

    /// <summary>Why a caravan cannot fit a cavity combiner here now, or null.</summary>
    public static string? CavityRefusal(Caravan caravan, WorldObject_PhobosRelayMast mast)
    {
        if (mast.CavityCombiner) return "PhobosRadio_CavityCombinerFittedAlready".Translate().Resolve();
        return Rules.cavityCombinerCosts.Any(line => Stacks.Count(Carried(caravan, line.thingDef)) < line.count)
            ? "PhobosRadio_DataRelayShort".Translate(Text(Rules.cavityCombinerCosts).Named("COST")).Resolve() : null;
    }

    static void FitCavity(Caravan caravan, WorldObject_PhobosRelayMast mast)
    {
        if (CavityRefusal(caravan, mast) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        foreach (ThingDefCountClass line in Rules.cavityCombinerCosts) Stacks.Spend(Carried(caravan, line.thingDef), line.count);
        mast.FitCavityCombiner();
        DataWays.Forget();
        Messages.Message("PhobosRadio_CavityCombinerFitted".Translate(mast.LabelCap.Named("PLACE"), mast.CombinerLossDb.ToString("0.#").Named("LOSS")), mast,
            MessageTypeDefOf.TaskCompletion, historical: false);
        string kind = mast.PackedGenerators.Count > 0 ? "with generator" : "alone";
        if (Seen.Wants("radio.cavity-combiner", null, kind))
            Seen.Note("radio.cavity-combiner", null, mast.LabelCap + ", " + mast.CombinerLossDb.ToString("0.0") + " dB left", kind);
    }

    /// <summary>The mast's own line once it has one.</summary>
    public static string? Line(WorldObject_PhobosRelayMast mast) =>
        !mast.SecondRadio ? null
        : mast.CavityCombiner ? "PhobosRadio_CavityCombinerLine".Translate(mast.Channels.Named("CHANNELS"), mast.CombinerRatedLossDb.ToString("0.#").Named("LOSS")).Resolve()
        : "PhobosRadio_SecondRadioLine".Translate(mast.Channels.Named("CHANNELS")).Resolve();
}
