using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Trade;

/// <summary>
/// "Offer gifts" at a trader place that is no town (Framework 0.738.0; the owner's report of 17 Dec 2026, a C-17 landed at Vanilla Factions
/// Expanded - Medieval 2's Merchant's Guild). The game offers its gift button only at a town (<c>FactionGiftUtility.OfferGiftsCommand</c> takes a
/// <see cref="Settlement"/>), so a travelling guild had none. This opens the game's own trade window in its gift mode on the place, which needs
/// only a trader and its faction: the gift, the goodwill and the letter are the game's own. Unlike the game's town button, which shows only
/// while the town is hostile (at a friendly town the trade window carries the gift), it shows whatever the goodwill, since a trader place's
/// own window may have no gift of its own. Presentation only.
/// </summary>
[StaticConstructorOnStartup]
public class WorldObjectComp_PhobosTraderGifts : WorldObjectComp
{
    /// <summary>The game's own gift picture, which exists in every install.</summary>
    static readonly Texture2D GiftIcon = ContentFinder<Texture2D>.Get("UI/Commands/OfferGifts");

    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        if (!caravan.IsPlayerControlled || TradePlaces.VisitedNow(caravan) != parent || parent is not ITrader trader) yield break;
        if (parent.Faction is not { IsPlayer: false } faction || faction.def.permanentEnemy) yield break;
        Pawn? negotiator = BestCaravanPawnUtility.FindBestNegotiator(caravan, faction, trader.TraderKind);
        var gift = new Command_Action
        {
            defaultLabel = "PhobosTraderGifts_Offer".Translate(),
            defaultDesc = "PhobosTraderGifts_OfferDesc".Translate(parent.LabelCap.Named("PLACE"), faction.Name.Named("FACTION")),
            icon = GiftIcon,
            action = () =>
            {
                Find.WindowStack.Add(new Dialog_Trade(negotiator!, trader, giftsOnly: true));
                if (Seen.Wants("framework.trader-gift")) Seen.Note("framework.trader-gift", what: parent.LabelCap);
            },
        };
        if (negotiator == null) gift.Disable("PhobosTraderGifts_NoNegotiator".Translate());
        yield return gift;
    }
}

public class WorldObjectCompProperties_PhobosTraderGifts : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosTraderGifts() => compClass = typeof(WorldObjectComp_PhobosTraderGifts);
}

/// <summary>Puts the gift button on every kind of place that is a trader and no town. Once, at start-up.</summary>
[StaticConstructorOnStartup]
public static class TraderGiftsStartup
{
    static TraderGiftsStartup()
    {
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
        {
            System.Type? type = def.worldObjectClass;
            if (type == null || !typeof(MapParent).IsAssignableFrom(type) || !typeof(ITrader).IsAssignableFrom(type) || typeof(Settlement).IsAssignableFrom(type)) continue;
            if (!def.comps.Exists(static comp => comp is WorldObjectCompProperties_PhobosTraderGifts)) def.comps.Add(new WorldObjectCompProperties_PhobosTraderGifts());
        }
    }
}
