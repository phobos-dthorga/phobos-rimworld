using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// An exchange of prisoners (Radio 0.321.0; docs/development/radio-mail-answers.md, MA50): a town whose raid the colony beat (<see cref="TownLosses"/>, by the raid's home town,
/// <see cref="RaidHomes"/>) writes, a day to ten after, asking for its people the colony holds prisoner: <b>for silver</b>, half their worth [A], sent by drop pod; <b>for
/// goodwill</b>, theirs given back freely; or, where the faction holds one of the colony's own, <b>one for one</b>, theirs for ours, ours coming home as the game's own ransom
/// brings them. Each releases the prisoners the game's own way (<see cref="GenGuest.PrisonerRelease"/>): they walk off the map, and the game's goodwill for a prisoner set free
/// stands as it is. Never a raid changed: this is what follows one (src/AGENTS.md). The town is at war with the colony, so no letter goes back
/// [<b>a simplification</b>]: the answer is what the colony does.
/// <para>Cost: once a game day, a pass over the towns still weakened (a short list) and, for each, the prisoners at the colony's homes. Nothing else until an answer.</para>
/// </summary>
public static class Prisoners
{
    /// <summary>The days after a town's last loss within which it writes; the share of a prisoner's worth paid in silver; goodwill for each set free, and at most [A].</summary>
    public const int FirstDay = 1, LastDay = 10;
    public const float SilverShare = 0.5f;
    public const int GoodwillEach = 4, MostGoodwill = 15;

    const string FactTown = "prisonTown", FactTheirs = "prisonTheirs", FactOurs = "prisonOurs", FactSilver = "prisonSilver", FactLoss = "prisonLoss";
    const string DoneAnswer = "prisonAnswer";

    static readonly List<TownLoss> weakened = new();

    internal static void Daily()
    {
        TownLosses.Weakened(weakened);
        int now = Find.TickManager.TicksGame;
        foreach (TownLoss loss in weakened)
        {
            float days = (now - loss.LastTick) / (float)GenDate.TicksPerDay;
            if (days < FirstDay || days > LastDay || loss.Town.Faction is not { IsPlayer: false, Hidden: false, defeated: false } faction || !SettlementRadios.HasRadio(faction)
                || Asked(loss.Town, loss.LastTick)) continue;
            foreach (Map home in Find.Maps)
            {
                if (!home.IsPlayerHome) continue;
                List<Pawn> theirs = Held(home, faction).ToList();
                if (theirs.Count == 0) continue;
                // They have days to write in, so they wait for room as anybody does (Radio 0.582.0, RW28).
                if (!MailBudget.Room(home.Parent)) break;
                Write(home, loss, theirs);
                break;
            }
        }
    }

    /// <summary>Prisoners of the colony's at this home who belong to the faction and are not already let go.</summary>
    static IEnumerable<Pawn> Held(Map home, Faction faction) =>
        home.mapPawns.PrisonersOfColonySpawned.Where(pawn => pawn.Faction == faction && !pawn.Dead && pawn.guest is { Released: false } && !pawn.IsSlave);

    /// <summary>Whether the town has asked already since this loss.</summary>
    static bool Asked(Settlement town, int lossTick)
    {
        foreach (PhobosMessage message in PhobosMail.Messages)
            if (message.kind == PrisonersDefOf.PhobosRadio_PrisonerAsk && MailFactsRule.Numbers(message.data, FactTown).FirstOrDefault() == town.ID
                && MailFactsRule.Long(message.data, FactLoss) >= lossTick) return true;
        return false;
    }

    static void Write(Map home, TownLoss loss, List<Pawn> theirs)
    {
        Settlement town = loss.Town;
        int silver = (int)System.Math.Round(theirs.Sum(static pawn => pawn.MarketValue) * SilverShare);
        Pawn? ours = Ours(town.Faction);
        string data = MailFactsRule.Set("", FactTown, new[] { town.ID.ToString(CultureInfo.InvariantCulture) });
        data = MailFactsRule.Set(data, FactTheirs, theirs.Select(static pawn => Persons.Of(pawn).ToString(CultureInfo.InvariantCulture)).ToArray());
        data = MailFactsRule.Set(data, FactSilver, new[] { silver.ToString(CultureInfo.InvariantCulture) });
        data = MailFactsRule.SetLong(data, FactLoss, loss.LastTick);
        if (ours != null) data = MailFactsRule.Set(data, FactOurs, new[] { Persons.Of(ours).ToString(CultureInfo.InvariantCulture) });
        string names = theirs.Select(static pawn => pawn.LabelShort).ToCommaList(useAnd: true);
        string words = "PhobosRadioPrisoners_Words".Translate(town.LabelCap.Named("TOWN"), names.Named("NAMES"), silver.Named("SILVER")).Resolve();
        if (ours != null) words += "\n\n" + "PhobosRadioPrisoners_WordsOurs".Translate(ours.LabelShort.Named("OURS"), town.LabelCap.Named("TOWN")).Resolve();
        var letter = new PhobosMessage(PrisonersDefOf.PhobosRadio_PrisonerAsk, MailGrade.Priority, "PhobosRadioPrisoners_Subject".Translate(town.LabelCap.Named("TOWN")).Resolve(), words)
            { signed = town.LabelCap, data = data }.From(town).To(home.Parent);
        MailBudget.Deliver(letter);
        if (Seen.Wants("radio.prisoners", null, "asked"))
            Seen.Note("radio.prisoners", null, town.LabelCap + ": " + names, "asked", new[] { new KeyValuePair<string, double>("prisoners", theirs.Count), new KeyValuePair<string, double>("silver", silver) });
    }

    /// <summary>One of the colony's own the faction holds, alive; null with none.</summary>
    static Pawn? Ours(Faction faction) => faction.kidnapped?.KidnappedPawnsListForReading.FirstOrDefault(static pawn => pawn is { Dead: false, Destroyed: false });

    public static Settlement? TownOf(PhobosMessage letter)
    {
        if (letter.kind != PrisonersDefOf.PhobosRadio_PrisonerAsk) return null;
        int id = MailFactsRule.Numbers(letter.data, FactTown).FirstOrDefault();
        return Find.WorldObjects.Settlements.Find(town => town.ID == id) is { Destroyed: false, Faction: { IsPlayer: false } } found ? found : null;
    }

    /// <summary>Those the letter asks for, still held prisoner at a home of the colony's.</summary>
    public static List<Pawn> Theirs(PhobosMessage letter)
    {
        var ids = MailFactsRule.Numbers(letter.data, FactTheirs);
        var found = new List<Pawn>();
        if (ids.Count == 0 || TownOf(letter)?.Faction is not { } faction) return found;
        foreach (Map home in Find.Maps)
            if (home.IsPlayerHome) found.AddRange(Persons.Once(Held(home, faction)).Where(pawn => ids.Contains(Persons.Of(pawn))));
        return found;
    }

    public static int Silver(PhobosMessage letter) => MailFactsRule.Numbers(letter.data, FactSilver).FirstOrDefault();

    /// <summary>The colony's own the letter named, while the faction still holds them.</summary>
    public static Pawn? OursHeld(PhobosMessage letter)
    {
        int id = MailFactsRule.Numbers(letter.data, FactOurs).FirstOrDefault();
        return id > 0 && TownOf(letter)?.Faction is { } faction && faction.kidnapped is { } taken ? Persons.Among(taken.KidnappedPawnsListForReading.Where(static pawn => !pawn.Dead), id) : null;
    }

    /// <summary>The goodwill for giving them back freely.</summary>
    public static int Goodwill(int count) => System.Math.Min(MostGoodwill, GoodwillEach * count);

    public static string? Refusal(PhobosMessage letter) =>
        MailAnswers.Done(letter, DoneAnswer) ? "PhobosRadioPrisoners_Answered".Translate().Resolve()
        : Theirs(letter).Count == 0 ? "PhobosRadioPrisoners_NoneHeld".Translate().Resolve()
        : null;

    public static string? GoodwillRefusal(PhobosMessage letter) =>
        Refusal(letter) ?? (TownOf(letter)?.Faction is { def.permanentEnemy: true } ? "PhobosRadioPrisoners_NoFriends".Translate().Resolve() : null);

    public static string? ExchangeRefusal(PhobosMessage letter) =>
        Refusal(letter) ?? (OursHeld(letter) == null ? "PhobosRadioPrisoners_OursGone".Translate().Resolve() : null);

    /// <summary>For silver: theirs go free, and the silver comes by drop pod to the home that held the first of them.</summary>
    public static void ForSilver(PhobosMessage letter)
    {
        if (Refusal(letter) != null || TownOf(letter) is not { } town) return;
        List<Pawn> theirs = Theirs(letter);
        int silver = Silver(letter);
        Map home = theirs[0].Map;
        Release(theirs);
        if (silver > 0) WorldPost.Bring(home, ThingDefOf.Silver, silver);
        PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Silver, silver, town.Faction.Name, town));
        Done(letter, town, "silver", theirs.Count);
    }

    /// <summary>For goodwill: theirs go free, and the faction is glad of it, beyond the game's own for a prisoner set free.</summary>
    public static void ForGoodwill(PhobosMessage letter)
    {
        if (GoodwillRefusal(letter) != null || TownOf(letter) is not { } town) return;
        List<Pawn> theirs = Theirs(letter);
        int goodwill = Goodwill(theirs.Count);
        Release(theirs);
        town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, canSendMessage: true, canSendHostilityLetter: true);
        PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Goodwill, goodwill, town.Faction.Name, town));
        Done(letter, town, "goodwill", theirs.Count);
    }

    /// <summary>One for one: theirs go free, and ours comes home, as the game's own ransom brings them: on foot to a low-tech faction's people, by drop pod otherwise.</summary>
    public static void Exchange(PhobosMessage letter)
    {
        if (ExchangeRefusal(letter) != null || TownOf(letter) is not { } town || OursHeld(letter) is not { } ours) return;
        List<Pawn> theirs = Theirs(letter);
        Map home = theirs[0].Map;
        Release(theirs);
        town.Faction.kidnapped.RemoveKidnappedPawn(ours);
        if (Find.WorldPawns.Contains(ours)) Find.WorldPawns.RemovePawn(ours);
        IntVec3 at;
        if (town.Faction.def.techLevel < TechLevel.Industrial)
        {
            if (!CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(home) && home.reachability.CanReachColony(c), home, CellFinder.EdgeRoadChance_Friendly, out at)
                && !CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(home), home, CellFinder.EdgeRoadChance_Friendly, out at))
                at = DropCellFinder.TradeDropSpot(home);
            GenSpawn.Spawn(ours, at, home);
        }
        else
        {
            at = DropCellFinder.TradeDropSpot(home);
            TradeUtility.SpawnDropPod(at, home, ours);
        }
        Messages.Message("PhobosRadioPrisoners_Home".Translate(ours.LabelShort.Named("OURS"), town.LabelCap.Named("TOWN")), new LookTargets(at, home), MessageTypeDefOf.PositiveEvent);
        Done(letter, town, "exchange", theirs.Count);
    }

    static void Release(List<Pawn> theirs)
    {
        foreach (Pawn pawn in theirs) GenGuest.PrisonerRelease(pawn);
    }

    static void Done(PhobosMessage letter, Settlement town, string how, int count)
    {
        MailAnswers.MarkDone(letter, DoneAnswer);
        TownPost.Exchanged(town, letter);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioPrisoners_Log".Translate(count.Named("COUNT"), town.Label.Named("TOWN")).Resolve());
        if (Seen.Wants("radio.prisoners", null, how)) Seen.Note("radio.prisoners", null, town.LabelCap + ": " + count, how);
    }
}

[DefOf]
public static class PrisonersDefOf
{
    public static PhobosMailKindDef PhobosRadio_PrisonerAsk = null!;

    static PrisonersDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(PrisonersDefOf));
}
