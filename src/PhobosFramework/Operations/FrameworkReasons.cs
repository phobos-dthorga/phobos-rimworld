using System.Collections.Generic;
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
/// ship of theirs boarded, their people shot down on their way in, from the wars' ledger of the colony's own wrongs, kept a year.
/// </summary>
public class AttackReasonWorker_Wrong : AttackReasonWorker
{
    public override void Held(Faction faction, Settlement? from, List<AttackMatter> into)
    {
        if (GameComponent_PhobosWars.Current is not { } store) return;
        foreach (PhobosColonyWrong wrong in store.ColonyWrongs)
        {
            if (wrong.faction != faction) continue;
            string words = (wrong.kind switch
            {
                PhobosColonyWrongKind.PartyAttacked => "PhobosAttackReason_WrongParty".Translate(),
                PhobosColonyWrongKind.ShipBoarded => "PhobosAttackReason_WrongShip".Translate(),
                _ => "PhobosAttackReason_WrongShotDown".Translate(),
            }).Resolve();
            into.Add(new AttackMatter(wrong.tick, wrong.tile, words));
        }
    }
}

/// <summary>
/// Land (Framework 0.701.0; FA14): a home, an outpost or a camp of the colony's standing on this faction's land (<see cref="Territory.HolderAt"/>),
/// while it stands there. Named by the place. Nothing with the setting "Factions hold land" off.
/// </summary>
public class AttackReasonWorker_Land : AttackReasonWorker
{
    public override void Held(Faction faction, Settlement? from, List<AttackMatter> into)
    {
        if (!Territory.On) return;
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
        {
            if (place is not MapParent || place.Faction is not { IsPlayer: true } || Territory.HolderAt(place.Tile) != faction) continue;
            into.Add(new AttackMatter(place.creationGameTicks, place.Tile, "PhobosAttackReason_Land".Translate(place.LabelCap.Named("PLACE")).Resolve()));
        }
    }
}
