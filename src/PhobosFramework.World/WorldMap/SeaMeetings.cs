using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Meeting a coaster at sea (Framework 0.615.0; docs/development/living-region.md, LR44; the owner's card <c>st4-board</c>: on, under the roads' "may
/// attack" setting, a choice in a window standing in for boarding until WB56's deck map). A caravan of the player's stopped on her tile can
/// <b>trade</b> with her, in the game's own trade window, as with a party on the road (LR37); and, out on the water only, <b>board</b> her: a window
/// says her crew against those able to fight, and she gives up only when far outnumbered (<see cref="BoardingRule"/>, working boats' WB52). Taken,
/// her hold goes to the caravan, her side turns hostile as for an attack on its traders, her friends hear of it (the sender's
/// <see cref="RoadParties.Attacked"/>), and she sails home empty, bringing her port nothing.
/// <para>She stays a world object: her hull is not taken, and no deck map is made (WB56 is not built). Cost: nothing until a button is pressed.</para>
/// </summary>
public static class SeaMeetings
{
    /// <summary>The crew a ship of this side carries, from its typical boat (set by the vehicles' assembly); null, or a null answer, takes
    /// <see cref="BoardingRule.FallbackCrew"/>.</summary>
    public static Func<Faction?, int?>? CrewOf { get; set; }

    /// <summary>Her crew.</summary>
    public static int Crew(WorldObject_PhobosShip ship) => CrewOf?.Invoke(ship.Faction) ?? BoardingRule.FallbackCrew;

    /// <summary>Those in the caravan able to fight: colonists, not downed, not unable to do violence.</summary>
    public static int Able(Caravan caravan) =>
        (CaravanTravel.Aboard is { } aboard ? caravan.PawnsListForReading.Concat(aboard(caravan)).Distinct() : caravan.PawnsListForReading).Count(static p => p.IsColonist && !p.Downed && !p.WorkTagIsDisabled(WorkTags.Violent));

    static readonly Texture2D TakeOffIcon = KitIcons.Get("Phobos/Framework/UI/Sea/TakeOffCrew");
    static readonly Texture2D TowIcon = KitIcons.Get("Phobos/Framework/UI/Sea/TakeInTow");
    static readonly Texture2D StandByIcon = KitIcons.Get("UI/Commands/PauseCaravan");

    internal static IEnumerable<Gizmo> Gizmos(WorldObject_PhobosShip ship, Caravan caravan)
    {
        if (!ship.Shown || !caravan.IsPlayerControlled) yield break;
        if (ship.InTrouble)
        {
            // LR46: a ship in trouble is helped, not traded with or boarded.
            foreach (Gizmo gizmo in HelpGizmos(ship, caravan)) yield return gizmo;
            yield break;
        }
        yield return RoadParties.TradeGizmo(ship, caravan);
        if (RoadParties.MayAttack?.Invoke() != true || ship.Faction == null) yield break;
        var board = new Command_Action
        {
            defaultLabel = "PhobosSea_Board".Translate(),
            defaultDesc = "PhobosSea_BoardDesc".Translate(ship.ShipName.Named("SHIP"), ship.Faction.Name.Named("FACTION")),
            icon = RoadParties.AttackButton,
            action = () => Board(ship, caravan),
        };
        if (WhyNoBoard(ship, caravan) is { } why) board.Disable(why);
        yield return board;
    }

    /// <summary>LR46: take off her crew, stand by her, take her in tow (WB13); each greyed with its reason.</summary>
    static IEnumerable<Gizmo> HelpGizmos(WorldObject_PhobosShip ship, Caravan caravan)
    {
        string? why = ship.WhyNoHelp(caravan);
        NamedArgument name = ship.ShipName.Named("SHIP");
        var takeOff = new Command_Action
        {
            defaultLabel = "PhobosSea_TakeOffCrew".Translate(),
            defaultDesc = "PhobosSea_TakeOffCrewDesc".Translate(name, Crew(ship).Named("COUNT")),
            icon = TakeOffIcon,
            action = () => ship.TakeOffCrew(caravan),
        };
        if (ship.Abandoned) takeOff.Disable("PhobosSea_NobodyAboard".Translate(name).Resolve());
        else if (why != null) takeOff.Disable(why);
        yield return takeOff;
        bool standing = ship.StoodByBy(caravan);
        var standBy = new Command_Toggle
        {
            defaultLabel = "PhobosSea_StandBy".Translate(),
            defaultDesc = "PhobosSea_StandByDesc".Translate(name),
            icon = StandByIcon,
            isActive = () => ship.StoodByBy(caravan),
            toggleAction = () => ship.StandBy(caravan, !ship.StoodByBy(caravan)),
        };
        if (ship.Abandoned) standBy.Disable("PhobosSea_NobodyAboard".Translate(name).Resolve());
        else if (!standing && why != null) standBy.Disable(why);
        yield return standBy;
        bool towing = ship.TowedBy(caravan);
        var tow = new Command_Toggle
        {
            defaultLabel = "PhobosSea_Tow".Translate(),
            defaultDesc = "PhobosSea_TowDesc".Translate(name, ((float)SeaTowRule.SpeedShare).ToStringPercent().Named("PACE"),
                ((float)SalvageAwardRule.LeastShare).ToStringPercent().Named("LEAST"), ((float)SalvageAwardRule.MostShare).ToStringPercent().Named("MOST")),
            icon = TowIcon,
            isActive = () => ship.TowedBy(caravan),
            toggleAction = () => ship.TakeInTow(caravan, !ship.TowedBy(caravan)),
        };
        if (!towing && why != null) tow.Disable(why);
        else if (!towing && ship.TowingCaravan >= 0) tow.Disable("PhobosSea_TowTaken".Translate(name).Resolve());
        yield return tow;
    }

    /// <summary>Why this caravan cannot go alongside her now, or null. The crew's answer is the window's, not this.</summary>
    public static string? WhyNoBoard(WorldObject_PhobosShip ship, Caravan caravan)
    {
        if (caravan.pather.Moving) return "PhobosRoad_PartyMoving".Translate().Resolve();
        if (Find.WorldGrid[ship.Tile] is not { WaterCovered: true }) return "PhobosSea_BoardInPort".Translate(ship.ShipName.Named("SHIP")).Resolve();
        if (ship.Homeward && ship.Plundered) return "PhobosSea_BoardEmpty".Translate(ship.ShipName.Named("SHIP")).Resolve();
        return null;
    }

    /// <summary>The window: her crew against those able to fight, and what giving up would cost.</summary>
    public static void Board(WorldObject_PhobosShip ship, Caravan caravan)
    {
        if (WhyNoBoard(ship, caravan) != null || ship.Faction is not { } faction) return;
        int crew = Crew(ship), able = Able(caravan), needed = BoardingRule.Needed(crew);
        var node = new DiaNode("PhobosSea_BoardText".Translate(ship.ShipName.Named("SHIP"), faction.Name.Named("FACTION"), crew.Named("CREW"), able.Named("ABLE"),
            needed.Named("NEEDED")).Resolve());
        var take = new DiaOption("PhobosSea_BoardTake".Translate().Resolve()) { resolveTree = true, action = () => Take(ship, caravan) };
        if (!BoardingRule.GivesUp(able, crew)) take.Disable("PhobosSea_BoardTooFew".Translate(needed.Named("NEEDED"), able.Named("ABLE")).Resolve());
        node.options.Add(take);
        node.options.Add(new DiaOption("PhobosSea_BoardLeave".Translate().Resolve()) { resolveTree = true });
        Find.WindowStack.Add(new Dialog_NodeTree(node, delayInteractivity: true, radioMode: false, "PhobosSea_BoardTitle".Translate(ship.ShipName.Named("SHIP")).Resolve()));
    }

    /// <summary>She gives up: her side turns hostile, her hold goes to the caravan, the sender is told, and she sails home empty.</summary>
    static void Take(WorldObject_PhobosShip ship, Caravan caravan)
    {
        if (ship.Faction is not { } faction || !BoardingRule.GivesUp(Able(caravan), Crew(ship))) return;
        if (!faction.HostileTo(Faction.OfPlayer))
            faction.TryAffectGoodwillWith(Faction.OfPlayer, Faction.OfPlayer.GoodwillToMakeHostile(faction), canSendMessage: true, canSendHostilityLetter: true,
                RoadPartyDefOf.PhobosRoad_AttackedTraders);
        ship.Taking();
        ThingOwner hold = ship.Trader.GetDirectlyHeldThings();
        int taken = 0;
        foreach (Thing thing in hold.ToList())
        {
            hold.Remove(thing);
            if (thing is Pawn pawn)
            {
                // As if bought: an animal or a freed captive is the colony's, one sold as a slave stays one (the game's own rule for a pawn traded to the player).
                pawn.PreTraded(TradeAction.PlayerBuys, null!, ship.Trader);
                caravan.AddPawn(pawn, addCarriedPawnToWorldPawnsIfAny: true);
            }
            else CaravanInventoryUtility.GiveThing(caravan, thing);
            taken++;
        }
        GameComponent_PhobosWars.Current?.NoteColonyWrong(faction, PhobosColonyWrongKind.ShipBoarded, ship.Tile, Find.TickManager.TicksGame);
        RoadParties.Attacked?.Invoke(ship, caravan);
        ship.Boarded(caravan.LabelCap);
        Messages.Message("PhobosSea_BoardTaken".Translate(ship.ShipName.Named("SHIP"), caravan.LabelCap.Named("CARAVAN")).Resolve(), caravan, MessageTypeDefOf.NeutralEvent,
            historical: false);
        if (Seen.Wants("sea.boarded", null)) Seen.Note("sea.boarded", null, ship.ShipName + " of " + faction.Name,
            values: new[] { new KeyValuePair<string, double>("stacks", taken) });
    }
}
