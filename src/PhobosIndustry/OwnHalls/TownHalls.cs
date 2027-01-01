using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Halls;
using Phobos.Industry.Rules;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.OwnHalls;

/// <summary>
/// Halls of the colony's own inside other people's towns (D'thorga Industry 0.29.0; world industry IN68 and IN69): which towns would have one, of which kinds, and how one is begun. In a friendly town a
/// caravan that has halted there agrees on it; to a client's town an order travels as well, by radio or by a rider. <b>It takes one of the town's own places for a hall</b>, so a village holds one and a city three.
/// </summary>
public static class TownHalls
{
    /// <summary>The word its orders are saved under: never rename it.</summary>
    const string OrderWord = "PhobosHall";

    static WorldObjectDef? site;
    static bool looked;

    /// <summary>The kind of world object such a hall is.</summary>
    static WorldObjectDef? Site
    {
        get
        {
            if (looked) return site;
            looked = true;
            return site = DefDatabase<WorldObjectDef>.AllDefsListForReading.Find(static def => def.GetModExtension<PhobosHallExtension>() is { inTown: true });
        }
    }

    public static IEnumerable<WorldObject_PhobosHall> At(Settlement town) => Find.WorldObjects.AllWorldObjects.OfType<WorldObject_PhobosHall>().Where(hall => hall.Town == town);

    /// <summary>The kinds the colony has in a town, which take places the town would have for its own.</summary>
    internal static IEnumerable<string> KindsAt(Settlement town) => At(town).Select(static hall => hall.HallKind?.defName).Where(static kind => kind != null).Select(static kind => kind!);

    static TownSize SizeOf(Settlement town) => TownKinds.Of(town)?.Size ?? TownSize.Town;

    /// <summary>How many of a town's people work in one hall of the colony's at most.</summary>
    internal static int HandsOf(Settlement town, PhobosHallExtension hall) => hall.townHands.Count == 0 ? 0 : hall.townHands[Mathf.Clamp((int)SizeOf(town), 0, hall.townHands.Count - 1)];

    /// <summary>Why a town would have no hall of the colony's, whatever its kind; null when it would.</summary>
    static string? Refusal(Settlement town, PhobosHallExtension hall)
    {
        NamedArgument name = town.LabelCap.Named("TOWN");
        if (!LivingEconomy.Counts(town) || TownHolders.Occupied(town) || town.Faction.def.permanentEnemy) return "PhobosHall_TownNone".Translate(name).Resolve();
        if (town.Faction.HostileTo(Faction.OfPlayer)) return "PhobosHall_TownHostile".Translate(name).Resolve();
        if (ClientStates.Of(town.Faction) == null && town.Faction.PlayerGoodwill < hall.figures.friendFrom)
            return "PhobosHall_TownCool".Translate(name, hall.figures.friendFrom.ToString("0").Named("NEEDS"), town.Faction.PlayerGoodwill.Named("GOODWILL")).Resolve();
        int most = HallRule.Most((int)SizeOf(town), HallScores.Figures), has = (GameComponent_PhobosHalls.Current?.Of(town.ID).Count ?? 0) + At(town).Count();
        return has >= most ? "PhobosHall_TownFull".Translate(name, most.Named("MOST")).Resolve() : null;
    }

    /// <summary>Why this kind cannot stand there, in words that follow its name and a colon; null when it can. A town's own halls go by the same.</summary>
    static string? KindRefusal(PhobosHallKindDef kind, Settlement town)
    {
        if (HallFounding.KindRefusal(kind, town.Tile) is { } why) return why;
        if (SizeOf(town) < kind.leastPlace) return "PhobosHall_TownSmall".Translate().Resolve();
        if (town.Faction.def.techLevel < kind.leastTech) return "PhobosHall_TownTech".Translate().Resolve();
        return GameComponent_PhobosHalls.Current?.Of(town.ID, kind.defName) != null || KindsAt(town).Contains(kind.defName) ? "PhobosHall_TownHas".Translate().Resolve() : null;
    }

    /// <summary>The town sets ground aside. A caravan there hands over at once what it carries for it.</summary>
    static void Found(WorldObjectDef def, Settlement town, PhobosHallKindDef kind, Caravan? caravan)
    {
        WorldObject_PhobosHall hall = WorldObject_PhobosHall.FoundIn(def, town, kind);
        if (caravan != null) hall.Build.HandOver(caravan);
        string brings = string.Join(", ", hall.Build.Wanting(nextStageOnly: true).Select(static want => want.count + " " + want.thingDef.label));
        Messages.Message((brings.Length == 0 ? "PhobosHall_TownFoundedPaid" : "PhobosHall_TownFounded").Translate(town.LabelCap.Named("TOWN"), kind.label.Named("HALL"), brings.Named("GOODS")).Resolve(), town, MessageTypeDefOf.PositiveEvent, historical: false);
        string how = caravan == null ? "order" : ClientStates.Of(town.Faction) == null ? "friend" : "client";
        if (Seen.Wants("industry.hall-town", null, how)) Seen.Note("industry.hall-town", null, hall.Label, how, new[] { new KeyValuePair<string, double>("hands", HandsOf(town, hall.Hall)), new KeyValuePair<string, double>("share", hall.LeastShare) });
    }

    /// <summary>Everything it costs and gives, said before anybody agrees to it.</summary>
    static string Terms(WorldObjectDef def, Settlement town, PhobosHallKindDef kind)
    {
        var hall = def.GetModExtension<PhobosHallExtension>();
        OwnHallFigures f = hall.figures;
        bool client = ClientStates.Of(town.Faction) != null;
        double share = client ? f.shareOld : OwnHallRule.LeastShare(town.Faction.PlayerGoodwill, f);
        return "PhobosHall_TownConfirm".Translate(town.LabelCap.Named("TOWN"), kind.label.Named("HALL"), kind.description.Named("ABOUT"), HallFounding.Makes(kind).Named("GOODS")).Resolve()
            + "\n\n" + "PhobosPit_FoundStages".Translate().Resolve() + string.Concat(hall.stages.Select(static stage => "\n  - " + stage.label.CapitalizeFirst() + ": " + stage.CostText))
            + "\n\n" + "PhobosHall_TownConfirmHands".Translate(HandsOf(town, hall).Named("HANDS"), f.payPerDay.ToString("0").Named("PAY")).Resolve()
            + "\n\n" + (client ? "PhobosHall_TownConfirmClient" : "PhobosHall_TownConfirmFriend").Translate(((float)share).ToStringPercent().Named("SHARE")).Resolve();
    }

    static List<FloatMenuOption> Menu(WorldObjectDef def, Settlement town, System.Action<PhobosHallKindDef> agreed) => HallFounding.Kinds.Select(kind => KindRefusal(kind, town) is { } why
        ? new FloatMenuOption(kind.LabelCap + ": " + why, null)
        : new FloatMenuOption(kind.LabelCap, () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(Terms(def, town, kind), () => agreed(kind))))).ToList();

    /// <summary>The button of a caravan that has halted in a town: the same one that builds a hall on empty land.</summary>
    internal static Command_Action? Button(Caravan caravan, Settlement town)
    {
        if (Site is not { } def) return null;
        string? refused = CaravanTravel.Halted(caravan) ? Refusal(town, def.GetModExtension<PhobosHallExtension>()) : "PhobosIndustry_PlaceMoving".Translate().Resolve();
        var found = new Command_Action
        {
            defaultLabel = "PhobosHall_FoundTown".Translate(),
            defaultDesc = "PhobosHall_FoundTownDesc".Translate(town.LabelCap.Named("TOWN")).Resolve(),
            icon = KitIcons.Get("Phobos/Industry/World/Hall", "UI/Commands/Settle"),
            action = () => Find.WindowStack.Add(new FloatMenu(Menu(def, town, kind =>
            {
                if ((Refusal(town, def.GetModExtension<PhobosHallExtension>()) ?? KindRefusal(kind, town)) is { } why) Messages.Message(why, town, MessageTypeDefOf.RejectInput, historical: false);
                else Found(def, town, kind, caravan);
            }))),
        };
        if (refused != null) found.Disable(refused);
        return found;
    }

    /// <summary>The buttons of a town picked on the map: to a hall of the colony's there, and the order for one where the town is a client's.</summary>
    internal static IEnumerable<Gizmo> TownButtons(Settlement town)
    {
        if (Site is not { } def) yield break;
        WorldObject_PhobosHall? first = At(town).FirstOrDefault();
        if (first != null)
            yield return new Command_Action
            {
                defaultLabel = "PhobosHall_Yours".Translate(),
                defaultDesc = "PhobosHall_YoursDesc".Translate(At(town).Select(static hall => hall.HallKind?.label ?? hall.Label).ToCommaList(useAnd: true).Named("HALLS")).Resolve(),
                icon = KitIcons.Get("Phobos/Industry/World/Hall", "UI/Commands/Settle"),
                action = () => HallLedger.Open(first),
            };
        if (ClientStates.Of(town.Faction) is not { } client) yield break;
        string? refused = Refusal(town, def.GetModExtension<PhobosHallExtension>());
        if (refused == null && ClientOrders.OnTheWay(client).Any(order => order.by == OrderWord && order.town == town.ID)) refused = "PhobosHall_OrderOnWay".Translate().Resolve();
        var order = new Command_Action
        {
            defaultLabel = "PhobosHall_Order".Translate(),
            defaultDesc = "PhobosHall_OrderDesc".Translate(town.LabelCap.Named("TOWN")).Resolve(),
            icon = KitIcons.Get("UI/Commands/Settle"),
            action = () => Find.WindowStack.Add(new FloatMenu(Menu(def, town, kind =>
            {
                if (ClientOrders.SendToTown(client, town, OrderWord, kind.defName) is { } why) Messages.Message(why, town, MessageTypeDefOf.RejectInput, historical: false);
            }))),
        };
        if (refused != null) order.Disable(refused);
        yield return order;
    }

    /// <summary>The line of a town's own page for each hall of the colony's there.</summary>
    internal static void PageLines(Settlement town, List<string> lines)
    {
        foreach (WorldObject_PhobosHall hall in At(town)) lines.Add("PhobosHall_TownPage".Translate((hall.HallKind?.label ?? hall.Label).Named("HALL"), HallWords.Doing(hall).Named("DOING")).Resolve());
    }

    /// <summary>The order as it travels to a client's town, for D'thorga Signals and Society to carry.</summary>
    sealed class HallOrder : IClientTownOrder
    {
        static PhobosHallKindDef? Kind(string what) => DefDatabase<PhobosHallKindDef>.GetNamedSilentFail(what);

        public string? Refusal(ClientState client, Settlement town, string what)
        {
            if (Site is not { } def || Kind(what) is not { } kind) return "PhobosHall_WhyUnknown".Translate().Resolve();
            return TownHalls.Refusal(town, def.GetModExtension<PhobosHallExtension>()) ?? (KindRefusal(kind, town) is { } why ? kind.LabelCap + ": " + why + "." : null);
        }

        public string Text(Settlement town, string what) => "PhobosHall_OrderText".Translate((Kind(what)?.label ?? what).Named("HALL"), town.LabelCap.Named("TOWN")).Resolve();

        public bool Do(ClientState client, Settlement town, string what)
        {
            if (Site is not { } def || Kind(what) is not { } kind) return false;
            Found(def, town, kind, null);
            return true;
        }
    }

    internal static void Start()
    {
        ClientOrders.Register(OrderWord, new HallOrder());
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
            if (def.worldObjectClass != null && typeof(Settlement).IsAssignableFrom(def.worldObjectClass) && !def.comps.Exists(static comp => comp is WorldObjectCompProperties_PhobosTownHalls))
                def.comps.Add(new WorldObjectCompProperties_PhobosTownHalls());
    }

    // For trying it.
    internal static WorldObject_PhobosHall? DevFound(Settlement town, PhobosHallKindDef kind) => Site is { } def ? WorldObject_PhobosHall.FoundIn(def, town, kind) : null;
}

public class WorldObjectCompProperties_PhobosTownHalls : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosTownHalls() => compClass = typeof(WorldObjectComp_PhobosTownHalls);
}

/// <summary>Gives a town picked on the map its buttons about halls of the colony's in it. It saves nothing, does nothing each tick, and costs nothing until a town is picked.</summary>
public sealed class WorldObjectComp_PhobosTownHalls : WorldObjectComp
{
    public override IEnumerable<Gizmo> GetGizmos() => parent is Settlement { Faction: { IsPlayer: false } } town ? TownHalls.TownButtons(town) : Enumerable.Empty<Gizmo>();
}
