using System.Collections.Generic;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Operations;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Recon;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A war of ours (Signals and Society 0.486.0; FA13 in docs/development/faction-attacks.md): the colony is at war with this faction on the war list,
/// since the war began, while it is fought. What the war is for (its aims, part K) is later.
/// </summary>
public class AttackReasonWorker_ColonyWar : AttackReasonWorker
{
    public override void Held(Faction faction, Settlement? from, List<AttackMatter> into)
    {
        if (ColonyWars.WarWith(faction) is not { } war) return;
        into.Add(new AttackMatter(System.Math.Max(0, war.begun), PlanetTile.Invalid, "PhobosRadioAttackReason_War".Translate().Resolve()));
    }
}

/// <summary>
/// Your client (Signals and Society 0.486.0; FA17): a town of theirs one of the colony's client states took (on the wars' ledger of losses) or holds
/// now, and a war of theirs with one of the colony's client states. The patron answers for its client.
/// </summary>
public class AttackReasonWorker_Client : AttackReasonWorker
{
    readonly HashSet<int> named = new();

    public override void Held(Faction faction, Settlement? from, List<AttackMatter> into)
    {
        if (ClientStates.All.Count == 0) return;
        named.Clear();
        if (GameComponent_PhobosWars.Current is { } store)
            foreach (PhobosTownLoss loss in store.Losses)
            {
                if (loss.loser != faction || loss.taker == null || ClientStates.Of(loss.taker) == null || !named.Add(loss.town)) continue;
                // Held by the client still, it stands; given back to them, it ends; razed or held by another, it fades from the day it fell.
                Settlement? lost = TownOf(loss.town);
                Faction? now = lost == null ? null : TownHolders.Of(lost);
                if (now == faction) continue;
                into.Add(new AttackMatter(loss.tick, lost?.Tile ?? PlanetTile.Invalid, TownWords(AttackReasons.TownWords(loss.town), loss.taker),
                    Standing: now == loss.taker));
            }
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction != faction || named.Contains(town.ID) || TownHolders.OccupierOf(town) is not { } holder || ClientStates.Of(holder) == null) continue;
            // Held with no loss on the ledger: when it fell is not known, so it counts as the oldest, standing while held.
            into.Add(new AttackMatter(0, town.Tile, TownWords(town.LabelCap, holder), Standing: true));
        }
        named.Clear();
        foreach (ClientState client in ClientStates.All)
        {
            if (client.faction == null || client.faction == faction || !FactionWars.AtWar(faction, client.faction)) continue;
            int since = 0;
            if (GameComponent_PhobosWars.Current is { } wars)
                foreach (PhobosWar war in wars.Wars)
                    if (war.Fought && war.Between(faction, client.faction)) since = System.Math.Max(0, war.begun);
            into.Add(new AttackMatter(since, PlanetTile.Invalid,
                "PhobosRadioAttackReason_ClientWar".Translate(client.faction.Name.Named("CLIENT")).Resolve(), Standing: true));
        }
    }

    static string TownWords(string town, Faction client) =>
        "PhobosRadioAttackReason_ClientTown".Translate(town.Named("TOWN"), client.Name.Named("CLIENT")).Resolve();

    static Settlement? TownOf(int townId)
    {
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (town.ID == townId) return town;
        return null;
    }
}

/// <summary>
/// Hunger (Signals and Society 0.486.0; FA18): the raid's own town is in hard times by the living economy, and the colony has heard of that town's
/// economy (<see cref="LivingEconomy.Known"/>). Hardship never adds a raid: it only gives the storyteller's raid a reason. Where they know food is
/// kept is the knowledge kit's, in the second half of the slice.
/// </summary>
public class AttackReasonWorker_Hunger : AttackReasonWorker
{
    public override void Held(Faction faction, Settlement? from, List<AttackMatter> into)
    {
        if (from == null || from.Faction != faction || !LivingEconomy.Known(from) || LivingEconomy.Hardship(from) < ReconPictures.HardTimes) return;
        into.Add(new AttackMatter(Find.TickManager.TicksGame, from.Tile, "PhobosRadioAttackReason_Hunger".Translate(from.LabelCap.Named("TOWN")).Resolve()));
    }
}

/// <summary>
/// One of theirs the colony holds prisoner, who called them from a hand-held (Signals and Society 0.616.0; docs/development/world/storyteller-timers.md, ST3, slice st-s3; the
/// owner's card st-own-act, "Hand both over"). It stands while the prisoner is held at a home of the colony's. Until then our own code queued a raid for it. Held by any faction
/// with people: those who live by raiding hold it by a Def of their own, as every reason of theirs is.
/// </summary>
public class AttackReasonWorker_Prisoner : AttackReasonWorker
{
    public override void Held(Faction faction, Settlement? from, List<AttackMatter> into)
    {
        if (GameComponent_PhobosKnowledge.Current is not { } kit) return;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            foreach (Pawn prisoner in map.mapPawns.PrisonersOfColony)
                if (prisoner.Faction == faction && kit.Known(Known.Of(faction), Known.Of(prisoner), RadioGuestsDefOf.PhobosRadio_WayPrisonerCalled) is { } call)
                    into.Add(new AttackMatter(call.learned, map.Tile, "PhobosRadioAttackReason_Prisoner".Translate(prisoner.LabelShort.Named("PRISONER")).Resolve()));
        }
    }
}

/// <summary>
/// Easy prey, by the colony's own mail (Signals and Society 0.616.0; ST2): people who live by raiding read that few live at a home, or that something is wrong there
/// (<see cref="MailEyes.KnownOf"/>). The fewer, the more it draws them (<see cref="MailEyesRule.HomeDraw"/>). Nothing for a home with many hands and no trouble.
/// </summary>
public class AttackReasonWorker_ReadMail : AttackReasonWorker
{
    public override void Held(Faction faction, Settlement? from, List<AttackMatter> into)
    {
        if (!RadioMod.Settings.enemiesReadMail) return;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || MailEyes.KnownOf(faction, map) is not { } fact || fact.detail.Count < 2) continue;
            (int people, bool trouble) = (fact.detail[0], fact.detail[1] != 0);
            if (MailEyesRule.HomeDraw(people, trouble) is not (> 0 and var draw)) continue;
            NamedArgument place = map.Parent.LabelCap.Named("PLACE");
            into.Add(new AttackMatter(fact.learned, map.Tile, (people <= MailEyesRule.FewHands ? "PhobosRadioAttackReason_ReadFew".Translate(place)
                : "PhobosRadioAttackReason_ReadTrouble".Translate(place)).Resolve(), (float)draw));
        }
    }
}
