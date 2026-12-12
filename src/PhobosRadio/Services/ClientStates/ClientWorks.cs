using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A kind of work a client can build in one of its towns (Radio 0.411.0; CS9, the owner's card of 12 Dec 2026: "Five with real effects"). Paid from the
/// goods it could still give the colony this year, and built by its own people at the town's pace. Each effect is read where that thing is worked out,
/// and only once the work is done. <b>Every figure is the agent's [A]</b>, for the owner to tune.
/// </summary>
public class PhobosClientWorkDef : Def
{
    /// <summary>What it costs the client, in silver, from its year's goods.</summary>
    public float silver;
    /// <summary>The labour it takes, in person-days.</summary>
    public float labour;
    /// <summary>The town's output counts this much more (a workshop).</summary>
    public float outputShare;
    /// <summary>The town grows by this much more each quadrum (an immigration office).</summary>
    public float growthAdd;
    /// <summary>Its caravans and riders take this share of the time (a roads office); 1 for no change.</summary>
    public float travelFactor = 1f;
    /// <summary>At full loyalty, this share more of the town's people may be lent (barracks).</summary>
    public float lendShareAdd;
    /// <summary>Its people put up a radio that talks, so the colony can reach it (a radio station).</summary>
    public bool radioStation;
    /// <summary>What it does, in a line, for its page.</summary>
    [MustTranslate] public string effect = "";

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (labour <= 0f) yield return "labour must be above 0";
        if (silver < 0f) yield return "silver must not be below 0";
        if (travelFactor <= 0f) yield return "travelFactor must be above 0";
    }
}

/// <summary>
/// Works in client towns (Radio 0.411.0; docs/development/client-states-wars-diplomacy.md, CS9): which a town has, what they do, what one costs, and the
/// daily labour that builds them. Ordered from the client's page, the order travelling as every order does (<see cref="ClientOrders"/>). No dice: a work
/// is done when its labour is.
/// </summary>
public static class ClientWorks
{
    static GameComponent_PhobosClients? Store => ClientStates.Enabled ? GameComponent_PhobosClients.Current : null;
    static ClientFigures F => ClientStates.F;

    public static List<PhobosClientWorkDef> Kinds => DefDatabase<PhobosClientWorkDef>.AllDefsListForReading;

    /// <summary>The works at a town, built or building.</summary>
    public static IEnumerable<ClientWork> At(Settlement town) => Store is { } store ? store.Works.Where(w => w.town == town.ID) : Enumerable.Empty<ClientWork>();

    static IEnumerable<PhobosClientWorkDef> Built(Settlement town) => At(town).Where(static w => w.finished && w.def != null).Select(static w => w.def!);

    /// <summary>How much more a town's output counts for its works (a workshop).</summary>
    public static float OutputShare(Settlement town) => Built(town).Sum(static d => d.outputShare);

    /// <summary>How much more a town grows each quadrum for its works (an immigration office).</summary>
    public static float GrowthAdd(Settlement town) => Built(town).Sum(static d => d.growthAdd);

    /// <summary>The share of the time its caravans and riders take (a roads office); 1 with none.</summary>
    public static float TravelFactor(Settlement? town) => town == null ? 1f : Built(town).Aggregate(1f, static (f, d) => f * d.travelFactor);

    /// <summary>People its barracks add to what a client lends at full loyalty: each town's share by its people.</summary>
    public static double LendExtra(ClientState client) => client.Towns.Sum(town => Built(town).Sum(static d => d.lendShareAdd) * ClientStates.PeopleOf(town));

    /// <summary>What its works cost it this year, in silver.</summary>
    public static double Spent(ClientState client) => client.spentYear == ClientStates.YearNow ? client.spentSilver : 0.0;

    /// <summary>Days until a work is done, at its town's pace now.</summary>
    public static double DaysLeft(ClientWork work) => work.def == null ? 0.0
        : ClientStateRule.WorkDaysLeft(work.def.labour, work.done, Find.WorldObjects.Settlements.FirstOrDefault(s => s.ID == work.town) is { } town ? ClientStates.PeopleOf(town) : 0, F);

    /// <summary>Why a client cannot build this work at this town now, or null.</summary>
    public static string? Refusal(ClientState client, Settlement? town, PhobosClientWorkDef? work)
    {
        if (!ClientStates.Enabled) return "PhobosRadioClients_Off".Translate().Resolve();
        if (town is not { Destroyed: false } || work == null || town.Faction != client.faction) return "PhobosRadioClients_OrderGone".Translate().Resolve();
        if (At(town).Any(w => w.def == work)) return "PhobosRadioClients_WorkHas".Translate(town.LabelCap.Named("TOWN"), work.label.Named("WORK")).Resolve();
        if (work.radioStation && SettlementRadios.Talks(town)) return "PhobosRadioClients_WorkRadioHas".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (client.loyalty <= F.asksLoyaltyLeast) return "PhobosRadioClients_TooDisloyal".Translate(client.loyalty.ToString("0").Named("LOYALTY")).Resolve();
        double left = ClientStates.GoodsLeft(client);
        if (left < work.silver)
            return "PhobosRadioClients_WorkTooDear".Translate(work.label.Named("WORK"), work.silver.ToString("0").Named("SILVER"), left.ToString("0").Named("LEFT")).Resolve();
        return null;
    }

    /// <summary>A client starts a work at a town, paying for it from its year's goods. False where it may not now.</summary>
    internal static bool Start(ClientState client, Settlement town, PhobosClientWorkDef work)
    {
        if (Store is not { } store || Refusal(client, town, work) != null) return false;
        if (client.spentYear != ClientStates.YearNow) (client.spentYear, client.spentSilver) = (ClientStates.YearNow, 0.0);
        client.spentSilver += work.silver;
        var started = new ClientWork { town = town.ID, def = work };
        store.Works.Add(started);
        store.Changed();
        Messages.Message("PhobosRadioClients_WorkStarted".Translate(client.Name.Named("CLIENT"), work.label.Named("WORK"), town.LabelCap.Named("TOWN"),
            DaysLeft(started).ToString("0").Named("DAYS")), town, MessageTypeDefOf.TaskCompletion);
        if (Seen.Wants("radio.client-work", null, "started"))
            Seen.Note("radio.client-work", null, town.LabelCap + ": " + work.defName, "started", new[] { new KeyValuePair<string, double>("silver", work.silver) });
        return true;
    }

    /// <summary>Once a day: each town's people give its works a day's labour; a work done takes effect. A town gone takes its works with it.</summary>
    internal static void Daily(GameComponent_PhobosClients store)
    {
        if (store.Works.Count == 0) return;
        var towns = Find.WorldObjects.Settlements.ToDictionary(static s => s.ID);
        bool changed = false;
        for (int i = store.Works.Count - 1; i >= 0; i--)
        {
            ClientWork work = store.Works[i];
            if (!towns.TryGetValue(work.town, out Settlement? town) || town.Destroyed)
            {
                store.Works.RemoveAt(i);
                changed = true;
                continue;
            }
            if (work.finished || work.def == null || ClientStates.Of(town.Faction) == null) continue;
            work.done += ClientStateRule.WorkPerDay(ClientStates.PeopleOf(town), F);
            changed = true;
            if (work.done >= work.def.labour) Finish(town, work);
        }
        if (changed) store.Changed();
    }

    static void Finish(Settlement town, ClientWork work)
    {
        work.finished = true;
        PhobosClientWorkDef def = work.def!;
        if (def.radioStation) TownSavings.StationBuilt(town);
        Messages.Message("PhobosRadioClients_WorkDone".Translate(def.label.Named("WORK"), town.LabelCap.Named("TOWN"), def.effect.Named("EFFECT")), town, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.client-work", null, def.defName)) Seen.Note("radio.client-work", null, town.LabelCap, def.defName);
    }
}
