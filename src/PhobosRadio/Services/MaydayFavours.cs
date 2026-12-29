using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A favour the colony owes a town that came to one of its aircraft after a Mayday.</summary>
public sealed class OwedFavour : IExposable
{
    public Settlement? town;
    /// <summary>The aircraft they came to, by name, for the letter that asks the favour back.</summary>
    public string forWhat = "";
    public int since;

    public void ExposeData()
    {
        Scribe_References.Look(ref town, "PhobosFavour_Town");
        Scribe_Values.Look(ref forWhat, "PhobosFavour_For", "");
        Scribe_Values.Look(ref since, "PhobosFavour_Since");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) forWhat ??= "";
    }
}

/// <summary>
/// What help after a Mayday costs (Radio 0.596.0; AM11 in docs/development/airmanship.md; the owner's card of 29 Dec 2026: "Free, but you owe them a favour"). The town that
/// sent help asks no payment, and the colony owes it a favour; where its faction owed the colony one (<see cref="RadioFavours"/>), the two cancel. <b>When the favour is
/// asked back is the storyteller's</b> (<see cref="IncidentWorker_PhobosFavourAsked"/>): the town then asks by letter for the colony's best healer or builder to come, as a
/// runner's request does (<see cref="RadioRunners"/>). Going settles it and earns nothing more; refusing, or promising and not coming, costs what a favour is worth in
/// goodwill and is booked against the colony in the towns' trust. A letter left unanswered costs nothing: they ask again.
/// <para>Cost: nothing until a town sends help; then a line a favour, saved. When a storyteller asks, a look at the favours owed and the open letters.</para>
/// </summary>
public static class MaydayFavours
{
    static GameComponent_PhobosMaydays? Store => GameComponent_PhobosMaydays.Current;

    /// <summary>What refusing a favour owed costs in goodwill: what doing one would have earned.</summary>
    public const int Cost = FavourRule.Worth;

    /// <summary>The favours the colony owes and has not yet been asked for, or not yet answered.</summary>
    public static IReadOnlyList<OwedFavour> Owed => Store?.Owed ?? (IReadOnlyList<OwedFavour>)Array.Empty<OwedFavour>();

    /// <summary>The town's help is on its way: the colony owes it a favour, unless its faction owed the colony one, which this settles. The sentence that says so.</summary>
    internal static string Owe(Settlement town, string aircraft)
    {
        Faction side = town.Faction;
        if (RadioFavours.Owed(side) > 0)
        {
            RadioFavours.Spend(side);
            Note(town, "settled");
            return "PhobosRadioMayday_FavourSettled".Translate(side.Name.Named("FACTION")).Resolve();
        }
        Store?.Owe(new OwedFavour { town = town, forWhat = aircraft, since = Find.TickManager.TicksGame });
        Note(town, "owed");
        return "PhobosRadioMayday_FavourOwed".Translate(town.LabelCap.Named("TOWN"), Cost.Named("COST")).Resolve();
    }

    /// <summary>The favour a town could ask back of this home now, and the skill it would ask for; null with none. A town that is gone or no longer friendly asks nothing,
    /// nor one whose faction already waits for somebody, nor one whose letter is still open.</summary>
    internal static (OwedFavour Favour, SkillDef Skill)? CouldAsk(Map map)
    {
        if (Owed.Count == 0 || RadioRunners.BestSkill(map, RadioRulesDef.Current.neighbourMinSkill) is not { } skill) return null;
        foreach (OwedFavour favour in Owed)
        {
            if (favour.town is not { Destroyed: false, Faction: { } side } town || !WordOfMouth.Friendly(side) || !WorldPlaces.SameLayer(map.Tile, town.Tile)
                || RadioRunners.WaitingFor(side) || Asking(town)) continue;
            return (favour, skill);
        }
        return null;
    }

    static bool Asking(Settlement town) => Find.LetterStack.LettersListForReading.Any(letter => letter is ChoiceLetter_PhobosRunner asks && asks.OwedTo(town));

    /// <summary>A town asks its favour back, by letter. False when none could.</summary>
    internal static bool Ask(Map map)
    {
        if (CouldAsk(map) is not { } ask || ask.Favour.town is not { } town) return false;
        RadioRulesDef rules = RadioRulesDef.Current;
        var letter = (ChoiceLetter_PhobosRunner)LetterMaker.MakeLetter(WordOfMouthDefOf.PhobosRadio_RunnerRequest);
        letter.SetOwed(town.Faction, town, ask.Skill, rules.neighbourMinSkill, Find.TickManager.TicksGame + rules.neighbourExpiryTicks, ask.Favour.forWhat);
        Find.LetterStack.ReceiveLetter(letter);
        Note(town, "asked");
        return true;
    }

    /// <summary>The colony said it will come: the favour is promised now, and the request keeps it.</summary>
    internal static void Promised(Settlement town)
    {
        Store?.Drop(town);
        Note(town, "promised");
    }

    /// <summary>The colony said no. A town that is gone, or no longer friendly, is owed nothing.</summary>
    internal static void Refused(Faction side, Settlement town)
    {
        Store?.Drop(town);
        if (RadioRunners.Gone(side, town) != null) return;
        Lose(side, town, TrustDeed.CallIgnored, "refused",
            "PhobosRadioMayday_FavourRefused".Translate(town.LabelCap.Named("SETTLEMENT"), side.Name.Named("FACTION"), Cost.Named("COST")).Resolve());
    }

    /// <summary>The colony said it would come, and nobody did in time.</summary>
    internal static void Lapsed(Faction side, Settlement town) => Lose(side, town, TrustDeed.PromiseBroken, "lapsed",
        "PhobosRadioMayday_FavourLapsed".Translate(town.LabelCap.Named("SETTLEMENT"), side.Name.Named("FACTION"), Cost.Named("COST")).Resolve());

    static void Lose(Faction side, Settlement town, TrustDeed deed, string how, string text)
    {
        int before = side.PlayerGoodwill;
        side.TryAffectGoodwillWith(Faction.OfPlayer, -Cost, canSendMessage: true, canSendHostilityLetter: true, reason: MaydayDefOf.PhobosRadio_FavourNotRepaid);
        Trust.Book(side, TrustSide.Theirs, deed, town.LabelCap);
        Find.LetterStack.ReceiveLetter("PhobosRadioMayday_FavourLostLabel".Translate(side.Name.Named("FACTION")), text, LetterDefOf.NegativeEvent, new LookTargets(town), side);
        RadioLog.Add(RadioLogKind.Neighbour, text);
        if (Seen.Wants("radio.mayday-favour", null, how))
            Seen.Note("radio.mayday-favour", null, town.LabelCap, how, new[] { new KeyValuePair<string, double>("goodwill", side.PlayerGoodwill - before) });
    }

    /// <summary>Somebody with the skill reached the town: the favour is repaid, and nothing more is earned by it.</summary>
    internal static void Repaid(Faction side, Settlement town, Pawn helper)
    {
        Trust.Book(side, TrustSide.Theirs, TrustDeed.PromiseKept, town.LabelCap);
        string text = "PhobosRadioMayday_FavourRepaid".Translate(helper.LabelShort.Named("COLONIST"), town.LabelCap.Named("SETTLEMENT"), side.Name.Named("FACTION")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosRadioMayday_FavourRepaidLabel".Translate(side.Name.Named("FACTION")), text, LetterDefOf.PositiveEvent, new LookTargets(town), side);
        RadioLog.Add(RadioLogKind.Neighbour, text);
        Note(town, "repaid");
    }

    static void Note(Settlement town, string how)
    {
        if (Seen.Wants("radio.mayday-favour", null, how)) Seen.Note("radio.mayday-favour", null, town.LabelCap, how);
    }
}

/// <summary>
/// A town asks back the favour the colony owes it for help after a Mayday (Radio 0.596.0; AM11 in docs/development/airmanship.md). <b>The storyteller picks when</b> (the
/// owner's note of 29 Dec 2026: the storyteller keeps the say): an ordinary incident any storyteller may choose, which can fire only while a favour is owed to a town that
/// still stands and is still friendly, and the home has somebody good enough to ask for.
/// <para>Cost: when a storyteller asks, a look at the favours owed (seldom any) and, with one, at the home's colonists and the open letters.</para>
/// </summary>
public sealed class IncidentWorker_PhobosFavourAsked : IncidentWorker
{
    protected override bool CanFireNowSub(IncidentParms parms) => parms.target is Map { IsPlayerHome: true } map && MaydayFavours.CouldAsk(map) != null;

    protected override bool TryExecuteWorker(IncidentParms parms) => parms.target is Map map && MaydayFavours.Ask(map);
}
