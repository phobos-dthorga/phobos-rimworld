using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>What a town has agreed to: so many watts at so much a day. Saved.</summary>
public sealed class PowerContract : IExposable
{
    public Settlement? town;
    public Faction? faction;
    public float watts;
    public float silverPerKilowattDay;
    public int agreedTick;
    /// <summary>When power first reached it, or -1.</summary>
    public int startedTick = -1;
    /// <summary>When it ends by the notice given, or -1.</summary>
    public int endsTick = -1;
    /// <summary>Since when it has been in the dark, or -1.</summary>
    public int darkTick = -1;
    /// <summary>Whether this darkness has cost goodwill already.</summary>
    public bool angered;
    public float owed;
    public float earned;
    public int nextSendTick;

    /// <summary>What reaches it now, in watts; worked out, never saved.</summary>
    public float gets;

    public bool Started => startedTick >= 0;
    public bool Dark => darkTick >= 0;
    public float SilverPerDay => (float)PowerContractRule.Pay(watts, 1, silverPerKilowattDay);
    public float DaysRelied => Started ? (Find.TickManager.TicksGame - startedTick) / (float)GenDate.TicksPerDay : 0f;

    public void ExposeData()
    {
        Scribe_References.Look(ref town, "PhobosContractTown");
        Scribe_References.Look(ref faction, "PhobosContractFaction");
        Scribe_Values.Look(ref watts, "PhobosContractWatts");
        Scribe_Values.Look(ref silverPerKilowattDay, "PhobosContractPrice");
        Scribe_Values.Look(ref agreedTick, "PhobosContractAgreed");
        Scribe_Values.Look(ref startedTick, "PhobosContractStarted", -1);
        Scribe_Values.Look(ref endsTick, "PhobosContractEnds", -1);
        Scribe_Values.Look(ref darkTick, "PhobosContractDark", -1);
        Scribe_Values.Look(ref angered, "PhobosContractAngered");
        Scribe_Values.Look(ref owed, "PhobosContractOwed");
        Scribe_Values.Look(ref earned, "PhobosContractEarned");
        Scribe_Values.Look(ref nextSendTick, "PhobosContractNextSend");
    }
}

/// <summary>
/// The towns along the lines (Framework 0.455.0; docs/development/remote-power.md, RP1 and RP6; the owner's words: "other factions where they pay appropriately and are mad if you suddenly cut their
/// connection"). Near a town its leave is asked: free from an ally, silver from a neutral one, and nobody asks an enemy. A town of industry that is not hostile buys power by contract.
/// </summary>
public static class PowerTowns
{
    static PhobosPowerLineRulesDef Rules => PhobosPowerLineRulesDef.Current;

    /// <summary>Other ways to talk to a town from home, beside the game's comms console: a radio that reaches it.</summary>
    static readonly List<Func<Settlement, bool>> callers = new();

    public static void RegisterCaller(Func<Settlement, bool> reaches) => callers.Add(reaches);

    /// <summary>Whether the game's comms console reaches everybody. Null means it does.</summary>
    public static Func<bool>? ConsoleCounts;

    static Caravan? CaravanAt(Settlement town) => Find.WorldObjects.ObjectsAt(town.Tile).OfType<Caravan>().FirstOrDefault(static caravan => caravan.IsPlayerControlled && CaravanHands.All(caravan).Any());

    static Faction? Owner(Settlement town) => town.Faction is { IsPlayer: false, defeated: false, Hidden: false } faction ? faction : null;

    /// <summary>Why nothing can be settled with a town now, or null: somebody must be there, or be able to call them.</summary>
    public static string? TalkRefusal(Settlement town)
    {
        if (Owner(town) is not { } faction) return "PhobosLine_NobodyThere".Translate().Resolve();
        if (faction.HostileTo(Faction.OfPlayer)) return "PhobosLine_Hostile".Translate(faction.Name.Named("FACTION")).Resolve();
        if (CaravanAt(town) != null || callers.Exists(reaches => reaches(town)) || ConsoleCounts?.Invoke() != false && CommsConsoleUtility.PlayerHasPoweredCommsConsole()) return null;
        return "PhobosLine_CannotTalk".Translate(town.LabelCap.Named("TOWN")).Resolve();
    }

    static Map? Payer(int silver) => Find.Maps.Where(static map => map.IsPlayerHome).FirstOrDefault(map => TradeUtility.ColonyHasEnoughSilver(map, silver));

    static IEnumerable<Thing> Silver(Caravan caravan) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(static thing => thing.def == ThingDefOf.Silver);

    static string? PayRefusal(Settlement town, int silver) =>
        silver <= 0 || CaravanAt(town) is { } caravan && Stacks.Count(Silver(caravan)) >= silver || Payer(silver) != null ? null : "PhobosLine_NoSilver".Translate(silver.Named("SILVER")).Resolve();

    static void Pay(Settlement town, int silver)
    {
        if (silver <= 0) return;
        if (CaravanAt(town) is { } caravan && Stacks.Count(Silver(caravan)) >= silver) Stacks.Spend(Silver(caravan), silver);
        else if (Payer(silver) is { } home) TradeUtility.LaunchSilver(home, silver);
    }

    // ---- Leave to pass ----

    /// <summary>The other factions' towns within so many tiles of any of these.</summary>
    public static List<Settlement> Near(IReadOnlyCollection<PlanetTile> tiles) => tiles.Count == 0 ? new List<Settlement>() : Find.WorldObjects.Settlements
        .Where(town => Owner(town) != null && tiles.Any(tile => WorldPlaces.TilesApart(tile, town.Tile) <= Rules.townTiles)).ToList();

    static PowerLeave LeaveOf(WorldComponent_PhobosPowerLines lines, Settlement town)
    {
        PowerLeave? leave = lines.Leaves.FirstOrDefault(one => one.town == town);
        if (leave == null) lines.Leaves.Add(leave = new PowerLeave { town = town });
        return leave;
    }

    /// <summary>Whether a line near this town should ask first: a neutral one that has not given leave and buys no power. Allies mind nothing, and an enemy is not asked.</summary>
    public static bool MustAsk(WorldComponent_PhobosPowerLines lines, Settlement town) => Owner(town) is { } faction && faction.PlayerRelationKind == FactionRelationKind.Neutral
        && !lines.Leaves.Any(leave => leave.town == town && leave.given) && !lines.Contracts.Any(contract => contract.town == town);

    /// <summary>What a town asks for leave: by the tiles of line near it.</summary>
    public static int LeavePrice(Settlement town, IEnumerable<PowerSpan> spans) =>
        Mathf.Max(Rules.leaveLeastSilver, Rules.leaveSilverPerTile * spans.Count(span => Mathf.Min(WorldPlaces.TilesApart(span.a, town.Tile), WorldPlaces.TilesApart(span.b, town.Tile)) <= Rules.townTiles));

    /// <summary>The planned lines' towns that should still be asked.</summary>
    public static List<Settlement> ToAsk(WorldComponent_PhobosPowerLines lines) =>
        Near(lines.Spans.Where(static span => !span.built).SelectMany(static span => new[] { span.a, span.b }).Distinct().ToList()).Where(town => MustAsk(lines, town)).ToList();

    public static string? LeaveRefusal(WorldComponent_PhobosPowerLines lines, Settlement town) => TalkRefusal(town) ?? PayRefusal(town, LeavePrice(town, lines.Spans));

    public static void AskLeave(WorldComponent_PhobosPowerLines lines, Settlement town)
    {
        if (LeaveRefusal(lines, town) is { } why)
        {
            Messages.Message(why, town, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        int price = LeavePrice(town, lines.Spans);
        Pay(town, price);
        LeaveOf(lines, town).given = true;
        lines.Changed();
        Messages.Message("PhobosLine_LeaveGiven".Translate(town.LabelCap.Named("TOWN"), price.Named("SILVER")), town, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("framework.power-line", null, "leave")) Seen.Note("framework.power-line", null, town.LabelCap, "leave");
    }

    /// <summary>A stretch now stands: a neutral town near it that nobody asked minds, once.</summary>
    public static void Crossed(WorldComponent_PhobosPowerLines lines, PowerSpan span)
    {
        foreach (Settlement town in Near(new[] { span.a, span.b }))
        {
            if (!MustAsk(lines, town) || LeaveOf(lines, town) is not { minded: false } leave) continue;
            leave.minded = true;
            town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, Rules.crossedGoodwill, canSendMessage: false, canSendHostilityLetter: true, PowerLineDefOf.PhobosFramework_PowerLineCrossed);
            Find.LetterStack.ReceiveLetter("PhobosLine_CrossedLabel".Translate(), "PhobosLine_Crossed".Translate(town.LabelCap.Named("TOWN"), town.Faction.Name.Named("FACTION"),
                Rules.crossedGoodwill.ToStringWithSign().Named("GOODWILL")), LetterDefOf.NegativeEvent, town);
            if (Seen.Wants("framework.power-line", null, "crossed")) Seen.Note("framework.power-line", null, town.LabelCap, "crossed");
        }
    }

    // ---- Contracts ----

    public static PowerContract? ContractOf(WorldComponent_PhobosPowerLines lines, Settlement town) => lines.Contracts.FirstOrDefault(contract => contract.town == town);

    /// <summary>Whether a town buys power at all: people of industry, not hostile.</summary>
    public static bool Buys(Settlement town) => Owner(town) is { } faction && faction.def.humanlikeFaction && faction.def.techLevel >= Rules.leastTech && !faction.HostileTo(Faction.OfPlayer);

    public static int WantsWatts(Settlement town) => PowerContractRule.Wants(TownKinds.Of(town)?.People ?? 0, Rules.wattsPerPerson, Rules.leastWatts, Rules.mostWatts);

    public static float PriceOf(Settlement town) => Rules.silverPerKilowattDay * (town.Faction.PlayerRelationKind == FactionRelationKind.Ally ? Rules.allyPays : 1f);

    public static void Agree(WorldComponent_PhobosPowerLines lines, Settlement town, int watts)
    {
        if (TalkRefusal(town) is { } why)
        {
            Messages.Message(why, town, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (!Buys(town) || ContractOf(lines, town) != null) return;
        int now = Find.TickManager.TicksGame;
        var contract = new PowerContract { town = town, faction = town.Faction, watts = watts, silverPerKilowattDay = PriceOf(town), agreedTick = now, nextSendTick = now + Days(Rules.sendDays) };
        lines.Contracts.Add(contract);
        lines.Changed();
        Messages.Message("PhobosLine_Agreed".Translate(town.LabelCap.Named("TOWN"), LineText.Watts(watts).Named("WATTS"), contract.SilverPerDay.ToString("0.#").Named("SILVER")), town, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("framework.power-contract", null, "agreed")) Seen.Note("framework.power-contract", null, town.LabelCap + ", " + watts + " W", "agreed");
    }

    /// <summary>Tells them it ends: after so many days, with no hard feelings, if it lasts until then. One that has not begun ends at once.</summary>
    public static void GiveNotice(WorldComponent_PhobosPowerLines lines, PowerContract contract)
    {
        if (contract.town is not { } town) return;
        if (TalkRefusal(town) is { } why)
        {
            Messages.Message(why, town, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (!contract.Started)
        {
            End(lines, contract, "PhobosLine_EndedBefore", MessageTypeDefOf.NeutralEvent);
            return;
        }
        contract.endsTick = Find.TickManager.TicksGame + Days(Rules.noticeDays);
        lines.Changed();
        Messages.Message("PhobosLine_Notice".Translate(town.LabelCap.Named("TOWN"), Rules.noticeDays.ToString("0.#").Named("DAYS")), town, MessageTypeDefOf.NeutralEvent);
    }

    static int Days(float days) => Mathf.RoundToInt(days * GenDate.TicksPerDay);

    static void End(WorldComponent_PhobosPowerLines lines, PowerContract contract, string key, MessageTypeDef type, bool pays = true)
    {
        lines.Contracts.Remove(contract);
        lines.Changed();
        if (contract.town is not { } town) return;
        // It has ended, so the line that fed it may stay where it is.
        LeaveOf(lines, town).given = true;
        if (pays) Send(contract);
        Messages.Message(key.Translate(town.LabelCap.Named("TOWN")), town, type);
        if (Seen.Wants("framework.power-contract", null, "ended")) Seen.Note("framework.power-contract", null, town.LabelCap, "ended");
    }

    /// <summary>Sends what is owed to the nearest home, in a pod. False where there is nobody to send it to, or too little.</summary>
    static bool Send(PowerContract contract)
    {
        int silver = Mathf.FloorToInt(contract.owed);
        Map? home = contract.town == null ? null : Find.Maps.Where(static map => map.IsPlayerHome && !map.IsPocketMap).OrderBy(map => WorldPlaces.TilesApart(contract.town.Tile, map.Tile)).FirstOrDefault();
        if (silver <= 0 || home == null) return false;
        contract.owed -= silver;
        contract.earned += silver;
        IntVec3 spot = DropCellFinder.TradeDropSpot(home);
        DropPodUtility.DropThingsNear(spot, home, Piles(silver), canRoofPunch: false, forbid: false);
        Messages.Message("PhobosLine_SilverSent".Translate(contract.town!.LabelCap.Named("TOWN"), silver.Named("SILVER")), new TargetInfo(spot, home), MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("framework.power-contract", null, "paid")) Seen.Note("framework.power-contract", null, contract.town.LabelCap + ", " + silver + " silver", "paid");
        return true;
    }

    static List<Thing> Piles(int silver)
    {
        var piles = new List<Thing>();
        while (silver > 0)
        {
            Thing pile = ThingMaker.MakeThing(ThingDefOf.Silver);
            pile.stackCount = Mathf.Min(silver, ThingDefOf.Silver.stackLimit);
            silver -= pile.stackCount;
            piles.Add(pile);
        }
        return piles;
    }

    /// <summary>A caravan at the town takes what is owed.</summary>
    public static void Collect(WorldComponent_PhobosPowerLines lines, Caravan caravan, PowerContract contract)
    {
        int silver = Mathf.FloorToInt(contract.owed);
        if (silver <= 0) return;
        contract.owed -= silver;
        contract.earned += silver;
        foreach (Thing pile in Piles(silver)) CaravanInventoryUtility.GiveThing(caravan, pile);
        lines.Changed();
        Messages.Message("PhobosLine_Collected".Translate(caravan.LabelCap.Named("CARAVAN"), silver.Named("SILVER")), caravan, MessageTypeDefOf.PositiveEvent, historical: false);
        if (Seen.Wants("framework.power-contract", null, "paid")) Seen.Note("framework.power-contract", null, contract.town!.LabelCap + ", " + silver + " silver", "paid");
    }

    /// <summary>One game hour of every contract.</summary>
    public static void Hour(WorldComponent_PhobosPowerLines lines)
    {
        for (int i = lines.Contracts.Count - 1; i >= 0; i--) Hour(lines, lines.Contracts[i]);
    }

    static void Hour(WorldComponent_PhobosPowerLines lines, PowerContract contract)
    {
        int now = Find.TickManager.TicksGame;
        if (contract.town is not { Destroyed: false } town || town.Faction != contract.faction)
        {
            lines.Contracts.Remove(contract);
            lines.Changed();
            if (contract.town != null) Messages.Message("PhobosLine_TownGone".Translate(contract.town.LabelCap.Named("TOWN")), MessageTypeDefOf.NegativeEvent);
            return;
        }
        if (town.Faction.HostileTo(Faction.OfPlayer))
        {
            End(lines, contract, "PhobosLine_EndedHostile", MessageTypeDefOf.NegativeEvent, pays: false);
            return;
        }
        bool dark = PowerContractRule.Dark(contract.gets, contract.watts);
        if (!contract.Started)
        {
            if (!dark) Begin(contract, town, now);
            else if (now - contract.agreedTick > Days(Rules.lapseDays)) End(lines, contract, "PhobosLine_Lapsed", MessageTypeDefOf.NeutralEvent);
            return;
        }
        contract.owed += (float)PowerContractRule.Pay(Mathf.Min(contract.gets, contract.watts), 1.0 / GenDate.HoursPerDay, contract.silverPerKilowattDay);
        if (contract.endsTick >= 0 && now >= contract.endsTick)
        {
            End(lines, contract, "PhobosLine_EndedWell", MessageTypeDefOf.NeutralEvent);
            return;
        }
        if (dark) InTheDark(lines, contract, town, now);
        else if (contract.Dark)
        {
            (contract.darkTick, contract.angered) = (-1, false);
            lines.Changed();
            Messages.Message("PhobosLine_LitAgain".Translate(town.LabelCap.Named("TOWN")), town, MessageTypeDefOf.PositiveEvent);
        }
        if (now < contract.nextSendTick || contract.Dark) return;
        contract.nextSendTick = now + Days(Rules.sendDays);
        if (contract.owed >= Rules.sendLeastSilver) Send(contract);
        FactionThanks.Give(town.Faction, Rules.thanksGoodwill, PowerLineDefOf.PhobosFramework_PowerSteady);
    }

    static void Begin(PowerContract contract, Settlement town, int now)
    {
        (contract.startedTick, contract.nextSendTick) = (now, now + Days(Rules.sendDays));
        Find.LetterStack.ReceiveLetter("PhobosLine_StartedLabel".Translate(town.LabelCap.Named("TOWN")), "PhobosLine_Started".Translate(town.LabelCap.Named("TOWN"),
            LineText.Watts(contract.gets).Named("WATTS"), contract.SilverPerDay.ToString("0.#").Named("SILVER")), LetterDefOf.PositiveEvent, town);
        if (Seen.Wants("framework.power-contract", null, "started")) Seen.Note("framework.power-contract", null, town.LabelCap + ", " + contract.gets.ToString("0") + " W", "started");
    }

    static void InTheDark(WorldComponent_PhobosPowerLines lines, PowerContract contract, Settlement town, int now)
    {
        // They can see a fallen wire, and give longer for it.
        bool fallen = FallenToward(lines, town.Tile);
        float patience = fallen ? Rules.darkHoursFallen : Rules.darkHours;
        if (!contract.Dark)
        {
            contract.darkTick = now;
            lines.Changed();
            Messages.Message((fallen ? "PhobosLine_DarkFallen" : "PhobosLine_Dark").Translate(town.LabelCap.Named("TOWN"), patience.ToString("0").Named("HOURS")), town, MessageTypeDefOf.NegativeEvent);
            return;
        }
        float hours = (now - contract.darkTick) / (float)GenDate.TicksPerHour;
        if (!contract.angered && hours >= patience)
        {
            contract.angered = true;
            int anger = PowerContractRule.Anger(contract.DaysRelied, Rules.angerFirst, Rules.angerDaysForOneMore, Rules.angerMost);
            town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, -anger, canSendMessage: false, canSendHostilityLetter: true, PowerLineDefOf.PhobosFramework_PowerCutOff);
            Find.LetterStack.ReceiveLetter("PhobosLine_CutOffLabel".Translate(town.LabelCap.Named("TOWN")), "PhobosLine_CutOff".Translate(town.LabelCap.Named("TOWN"), town.Faction.Name.Named("FACTION"),
                contract.DaysRelied.ToString("0").Named("DAYS"), (-anger).ToStringWithSign().Named("GOODWILL")), LetterDefOf.NegativeEvent, town);
            if (Seen.Wants("framework.power-contract", null, "cut off")) Seen.Note("framework.power-contract", null, town.LabelCap + ", " + -anger, "cut off");
        }
        else if (contract.angered && hours >= Rules.darkDaysToEnd * GenDate.HoursPerDay) End(lines, contract, "PhobosLine_EndedDark", MessageTypeDefOf.NegativeEvent, pays: false);
    }

    /// <summary>Whether a fallen stretch lies on the lines that lead to a place.</summary>
    static bool FallenToward(WorldComponent_PhobosPowerLines lines, PlanetTile tile)
    {
        var seen = new HashSet<PlanetTile> { tile };
        var open = new Queue<PlanetTile>(seen);
        while (open.Count > 0)
        {
            PlanetTile at = open.Dequeue();
            foreach (PowerSpan span in lines.TouchingAll(at))
            {
                if (span.down) return true;
                if (span.built && seen.Add(span.Other(at))) open.Enqueue(span.Other(at));
            }
        }
        return false;
    }
}
