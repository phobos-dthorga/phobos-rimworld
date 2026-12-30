using System.Collections.Generic;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Operations;

/// <summary>
/// A town taken (Framework 0.701.0; FA11, FA19): a town of theirs the colony took in a war, from the wars' ledger of losses (who lost it to whom,
/// and when), and a town of theirs the colony holds now. Named by the town. While the colony holds it, the cause stands; given back to them, it
/// ends; razed or held by another, it fades over the reason's shelf life from the day it fell.
/// </summary>
public class AttackReasonWorker_TownTaken : AttackReasonWorker
{
    readonly HashSet<int> named = new();

    public override void Held(Faction faction, Settlement? from, List<AttackMatter> into)
    {
        if (GameComponent_PhobosWars.Current is not { } store) return;
        named.Clear();
        foreach (PhobosTownLoss loss in store.Losses)
        {
            if (loss.loser != faction || loss.taker is not { IsPlayer: true } || !named.Add(loss.town)) continue;
            Settlement? town = TownOf(loss.town);
            Faction? holder = town == null ? null : TownHolders.Of(town);
            if (holder == faction) continue;
            into.Add(new AttackMatter(loss.tick, town?.Tile ?? PlanetTile.Invalid, AttackReasons.TownWords(loss.town), Standing: holder is { IsPlayer: true }));
        }
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction != faction || named.Contains(town.ID) || TownHolders.OccupierOf(town) is not { IsPlayer: true }) continue;
            // Held with no loss on the ledger (taken before the ledger kept them): when is not known, so it counts as the oldest, standing while held.
            into.Add(new AttackMatter(0, town.Tile, town.LabelCap, Standing: true));
        }
        named.Clear();
    }

    static Settlement? TownOf(int townId)
    {
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (town.ID == townId) return town;
        return null;
    }
}

/// <summary>
/// A wrong the colony did them (Framework 0.701.0; FA12, FA15; the owner's card "A ledger of their own"): a party of theirs attacked on the road, a
/// ship of theirs boarded, their people shot down on their way in, a boat caught in their water, from the wars' ledger of the colony's own wrongs, kept a year.
/// </summary>
public class AttackReasonWorker_Wrong : AttackReasonWorker
{
    public override void Held(Faction faction, Settlement? from, List<AttackMatter> into)
    {
        if (GameComponent_PhobosWars.Current is not { } store) return;
        foreach (PhobosColonyWrong wrong in store.ColonyWrongs)
        {
            if (wrong.faction != faction || wrong.kind is PhobosColonyWrongKind.MissileStrike or PhobosColonyWrongKind.NuclearStrike) continue;
            string words = (wrong.kind switch
            {
                PhobosColonyWrongKind.PartyAttacked => "PhobosAttackReason_WrongParty".Translate(),
                PhobosColonyWrongKind.ShipBoarded => "PhobosAttackReason_WrongShip".Translate(),
                PhobosColonyWrongKind.TownAttacked => "PhobosAttackReason_WrongTown".Translate(),
                PhobosColonyWrongKind.BoatInWater => "PhobosAttackReason_WrongBoat".Translate(wrong.about.Named("PLACE")),
                _ => "PhobosAttackReason_WrongShotDown".Translate(),
            }).Resolve();
            into.Add(new AttackMatter(wrong.tick, wrong.tile, words));
        }
    }
}

/// <summary>
/// A place of theirs a missile of the colony's struck (Framework 0.973.0; WM36 in docs/development/strategic-submarine-world.md), where they lay it to the colony: a reason
/// of its own, stronger than a wrong and longer remembered, named by the place. From the same ledger.
/// </summary>
public class AttackReasonWorker_Struck : AttackReasonWorker
{
    protected virtual PhobosColonyWrongKind Kind => PhobosColonyWrongKind.MissileStrike;
    protected virtual string Key => "PhobosAttackReason_Struck";

    public override void Held(Faction faction, Settlement? from, List<AttackMatter> into)
    {
        if (GameComponent_PhobosWars.Current is not { } store) return;
        foreach (PhobosColonyWrong wrong in store.ColonyWrongs)
            if (wrong.faction == faction && wrong.kind == Kind) into.Add(new AttackMatter(wrong.tick, wrong.tile, Key.Translate(wrong.about.Named("PLACE")).Resolve()));
    }
}

/// <summary>The same for a nuclear warhead: the strongest reason there is, and remembered for years.</summary>
public class AttackReasonWorker_StruckNuclear : AttackReasonWorker_Struck
{
    protected override PhobosColonyWrongKind Kind => PhobosColonyWrongKind.NuclearStrike;
    protected override string Key => "PhobosAttackReason_StruckNuclear";
}

/// <summary>
/// Land (Framework 0.701.0; FA14): a home, an outpost or a camp of the colony's standing on this faction's land, while it stands there. Named by the
/// place. Nothing with the setting "Factions hold land" off.
/// <para>A home is itself a seed of land and always holds its own tile, so "their land" is the land as it would be without the colony's own homes
/// and outposts (<see cref="Territory.HolderBesideColony"/>; the fault-read of 16 Dec 2026, D2): before, the cause never fired.</para>
/// </summary>
public class AttackReasonWorker_Land : AttackReasonWorker
{
    public override void Held(Faction faction, Settlement? from, List<AttackMatter> into)
    {
        if (!Territory.On) return;
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
        {
            if (place is not MapParent || place.Faction is not { IsPlayer: true } || Territory.HolderBesideColony(place.Tile) != faction) continue;
            into.Add(new AttackMatter(place.creationGameTicks, place.Tile, "PhobosAttackReason_Land".Translate(place.LabelCap.Named("PLACE")).Resolve()));
        }
    }
}

/// <summary>
/// A prize (Framework 0.709.0; FA16 in docs/development/faction-attacks.md): a home of the colony's whose riches this faction has really seen, from
/// the knowledge kit's word carried home by raiders who got away (<see cref="CarriedHome"/>). Held only by factions that live by raiding (the game's
/// permanent enemies: the owner's card 3), and only for a home worth a raid: the stores and buildings they saw, as they saw them then, from
/// <see cref="PrizeLeast"/> silver, the whole strength from <see cref="PrizeFull"/>. A home nobody got away from is no prize, and a home emptied since
/// is still the prize they remember. Named by the home.
/// </summary>
public class AttackReasonWorker_Prize : AttackReasonWorker
{
    /// <summary>The least a home's riches must be, in silver, to be a prize [A, authored: for the replay to set].</summary>
    public const float PrizeLeast = 5000f;

    /// <summary>The riches, in silver, at which a home is a whole prize [A, authored: a well-kept colony in its second year].</summary>
    public const float PrizeFull = 40000f;

    public override void Held(Faction faction, Settlement? from, List<AttackMatter> into)
    {
        if (GameComponent_PhobosKnowledge.Current is not { } kit) return;
        foreach (PhobosKnownFact fact in kit.KnownBy(Known.Of(faction), KnowledgeDefOf.PhobosFramework_WayCarriedHome))
        {
            if (fact.subjectKind != SubjectKind.Map || Known.MapOf(fact.subject) is not { IsPlayerHome: true } map || map.Parent == null) continue;
            float share = AttackReasonRule.PrizeShare(CarriedHome.Riches(fact), PrizeLeast, PrizeFull);
            if (share <= 0f) continue;
            into.Add(new AttackMatter(fact.learned, map.Tile, "PhobosAttackReason_Prize".Translate(map.Parent.LabelCap.Named("PLACE")).Resolve(), share));
        }
    }
}

/// <summary>
/// A great works made out from far (Framework 0.1034.0; HM485 in docs/development/machines-and-chemistry/works-grim-side.md; the owner's yes of 31 Dec 2026 to "Yes, for a great
/// works they made out"): a home of the colony's where this faction saw the smoke or the light, near enough to tell that several large machines stand there. Held only by
/// factions that live by raiding, and for as long as they remember it: ten days from the last sight (<see cref="Buildings.SeenPlumes"/>). A kiln by itself is no reason.
/// </summary>
public class AttackReasonWorker_WorksSeen : AttackReasonWorker
{
    public override void Held(Faction faction, Settlement? from, List<AttackMatter> into)
    {
        if (GameComponent_PhobosKnowledge.Current is not { } kit) return;
        foreach (PhobosKnownFact fact in kit.KnownBy(Known.Of(faction), KnowledgeDefOf.PhobosFramework_WayPlumeSeen))
        {
            float share = Buildings.SeenPlumes.PrizeShare(fact);
            if (share <= 0f || fact.subjectKind != SubjectKind.Map || Known.MapOf(fact.subject) is not { IsPlayerHome: true } map || map.Parent == null) continue;
            into.Add(new AttackMatter(fact.learned, map.Tile, "PhobosAttackReason_WorksSeen".Translate(map.Parent.LabelCap.Named("PLACE")).Resolve(), share));
        }
    }
}
