using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Client states in the colony's wars (Radio 0.480.0; docs/development/client-states-wars-diplomacy.md, slice 7 step 1, DS1 to DS5, WA11; the owner's
/// cards S8 and S9 of 15 Dec 2026). A client fights in a war of the colony's when its loyalty is above half and one of its towns is within a front's reach
/// of a town the foe holds; otherwise it stays out, and its governor says why. Weighed when the war begins and at every quadrum's turn, so it may join
/// later or leave. Each quadrum it fights, a tenth of its year's output counts towards its burden, which weighs on its loyalty through the rule already
/// built (CS6). A war against a client may begin from tension like any war; its governor calls on the colony, which may join, and the client's war then
/// folds into the colony's. A client declares war only on the colony's order. <b>No dice</b>: every answer is read from loyalty and the map.
/// <para>Cost: nothing per tick. At each quadrum's turn and when a war with the colony begins, for each such war one pass over the world's towns for the
/// foe's, then each client's towns against them (a few dozen distances).</para>
/// </summary>
public static class ClientWars
{
    static WarFigures F => WarTensions.F;
    static WorldWarFigures Reach => WorldWarKeeper.F;
    static GameComponent_PhobosWars? Store => GameComponent_PhobosWars.Current;

    /// <summary>Whether one of a client's own towns is within a front's reach of a town the foe holds.</summary>
    static bool FacesFoe(ClientState client, List<PlanetTile> foeTowns) =>
        foeTowns.Count > 0 && client.Towns.Any(town => foeTowns.Any(tile => WorldPlaces.TilesApart(town.Tile, tile) < Reach.frontTiles));

    static List<PlanetTile> TownsHeldBy(Faction foe) =>
        Find.WorldObjects.Settlements.Where(town => !town.Destroyed && TownHolders.Of(town) == foe).Select(static town => town.Tile).ToList();

    /// <summary>How a client answers a war of the colony's now, by its loyalty and its towns.</summary>
    public static ClientWarAnswer AnswerOf(ClientState client, PhobosWar war) => AnswerOf(client, war, war.Foe is { } foe ? TownsHeldBy(foe) : new List<PlanetTile>());

    static ClientWarAnswer AnswerOf(ClientState client, PhobosWar war, List<PlanetTile> foeTowns)
    {
        bool allHeld = !client.Towns.Any() && client.StandsAnywhere;
        return WarTensionRule.ClientJoins(client.loyalty, FacesFoe(client, foeTowns), allHeld, client.faction != null && war.defended.Contains(client.faction), F);
    }

    /// <summary>
    /// Weighs every client for one war of the colony's (DS1): those on its side are kept on the war (<see cref="PhobosWar.joined"/>), which the fronts read.
    /// The first weighing tells every client's answer; later ones tell only a client that joins or leaves.
    /// </summary>
    internal static void Weigh(PhobosWar war)
    {
        if (!war.Fought || !war.WithColony || war.Foe is not { } foe) return;
        war.joined.RemoveAll(static faction => ClientStates.Of(faction) == null);
        war.defended.RemoveAll(static faction => ClientStates.Of(faction) == null);
        List<PlanetTile> foeTowns = TownsHeldBy(foe);
        bool first = !war.clientsWeighed;
        war.clientsWeighed = true;
        foreach (ClientState client in ClientStates.All)
        {
            if (client.faction is not { } faction || faction == foe) continue;
            ClientWarAnswer answer = AnswerOf(client, war, foeTowns);
            bool was = war.joined.Contains(faction), now = WarTensionRule.OnColonySide(answer);
            if (now && !was) war.joined.Add(faction);
            else if (!now && was) war.joined.Remove(faction);
            if (first || now != was) Tell(client, foe, answer, was && !now);
            if (Seen.Wants("radio.client-war-weighed", null, answer.ToString()))
                Seen.Note("radio.client-war-weighed", null, client.Name + " against " + foe.Name + ": " + answer, answer.ToString(),
                    new[] { new KeyValuePair<string, double>("loyalty", client.loyalty), new KeyValuePair<string, double>("line", F.clientJoinLoyalty) });
        }
    }

    /// <summary>
    /// The quadrum's turn (DS1, DS2): every war of the colony's weighed again, then each client fighting in one, with towns of its own to fight from, pays a
    /// share of its year's output towards its burden.
    /// </summary>
    internal static void Turn()
    {
        if (WorldWarKeeper.StandsDown || Store is not { } store) return;
        foreach (PhobosWar war in store.Wars.Where(static war => war.Fought && war.WithColony).ToList())
        {
            Weigh(war);
            foreach (Faction faction in war.joined)
            {
                if (ClientStates.Of(faction) is not { } client || !client.Towns.Any()) continue;
                double cost = WarTensionRule.ClientWarCost(ClientStates.OutputYear(client), F);
                ClientStates.AddWarCost(client, cost);
                if (Seen.Wants("radio.client-war-cost"))
                    Seen.Note("radio.client-war-cost", null, client.Name + " pays " + cost.ToString("0") + " towards its burden", null,
                        new[] { new KeyValuePair<string, double>("cost", cost), new KeyValuePair<string, double>("share", F.clientWarShare) });
            }
        }
    }

    /// <summary>The governor's report (DS3): a notice of the kind war news saying whether the client fights, and why it does not.</summary>
    static void Tell(ClientState client, Faction foe, ClientWarAnswer answer, bool leaves)
    {
        NamedArgument who = client.Name.Named("CLIENT"), them = foe.Name.Named("FOE");
        string reason = (answer switch
        {
            ClientWarAnswer.Loyalty => "PhobosRadioClientWar_ReasonLoyalty".Translate(client.loyalty.ToString("0").Named("LOYALTY"), F.clientJoinLoyalty.ToString("0").Named("LINE")),
            ClientWarAnswer.NoReach => "PhobosRadioClientWar_ReasonNoReach".Translate(them, Reach.frontTiles.ToString("0").Named("TILES")),
            ClientWarAnswer.Occupied => "PhobosRadioClientWar_ReasonOccupied".Translate(),
            ClientWarAnswer.Defending => "PhobosRadioClientWar_ReasonDefending".Translate(),
            _ => "PhobosRadioClientWar_ReasonJoins".Translate(client.loyalty.ToString("0").Named("LOYALTY"), Reach.frontTiles.ToString("0").Named("TILES"),
                F.clientWarShare.ToStringPercent().Named("SHARE")),
        }).Resolve();
        bool fights = WarTensionRule.OnColonySide(answer);
        string label = (fights ? "PhobosRadioClientWar_JoinsLabel".Translate(who, them)
            : leaves ? "PhobosRadioClientWar_LeavesLabel".Translate(who, them) : "PhobosRadioClientWar_OutLabel".Translate(who, them)).Resolve();
        Phobos.Framework.Notices.PhobosNotices.Send(WorldWarDefOf.PhobosRadio_WarNews, label, words: label + ". " + reason);
        RadioLog.Add(RadioLogKind.World, label);
        if (Seen.Wants("radio.client-war-told", null, fights ? "joins" : leaves ? "leaves" : "out"))
            Seen.Note("radio.client-war-told", null, label, fights ? "joins" : leaves ? "leaves" : "out");
    }

    // ---- A war against a client (DS4) ----

    /// <summary>Whether a client may be the one to begin a war: never by itself (WA11), only on the colony's order.</summary>
    public static bool WaitsOnOrder(Faction faction) => ClientStates.Of(faction) != null;

    /// <summary>
    /// A faction has declared war on a client (DS4): its governor calls on the colony, which may join from Your colony's wars, where "at war with its client"
    /// is a cause (WA7). Told by a notice of the kind war news.
    /// </summary>
    internal static void CalledFor(ClientState client, Faction foe)
    {
        NamedArgument who = client.Name.Named("CLIENT"), them = foe.Name.Named("FOE");
        string label = "PhobosRadioClientWar_CalledLabel".Translate(them, who).Resolve();
        Phobos.Framework.Notices.PhobosNotices.Send(WorldWarDefOf.PhobosRadio_WarNews, label, words: "PhobosRadioClientWar_CalledText".Translate(them, who).Resolve());
        if (Seen.Wants("radio.client-war-called")) Seen.Note("radio.client-war-called", null, foe.Name + " on " + client.Name);
    }

    /// <summary>
    /// The colony has gone to war with a foe that is at war with its clients (DS4): each such war folds into the colony's, its towns held moving with it, and
    /// the client fights on in the colony's war for its own towns. How many folded.
    /// </summary>
    internal static int Fold(GameComponent_PhobosWars store, PhobosWar colonys)
    {
        if (colonys.Foe is not { } foe) return 0;
        int now = Find.TickManager.TicksGame, folded = 0;
        foreach (PhobosWar war in store.Wars.Where(each => each != colonys && each.Fought && !each.WithColony && (each.a == foe || each.b == foe)).ToList())
        {
            Faction other = war.a == foe ? war.b! : war.a!;
            if (ClientStates.Of(other) == null) continue;
            foreach (KeyValuePair<int, Faction> held in war.occupiers) colonys.occupiers[held.Key] = held.Value;
            war.occupiers.Clear();
            store.End(war, now, 0);
            if (!colonys.defended.Contains(other)) colonys.defended.Add(other);
            folded++;
            RadioLog.Add(RadioLogKind.World, "PhobosRadioClientWar_FoldedLine".Translate(other.Name.Named("CLIENT"), foe.Name.Named("FOE")).Resolve());
            if (Seen.Wants("radio.client-war-folded")) Seen.Note("radio.client-war-folded", null, other.Name + " against " + foe.Name);
        }
        return folded;
    }

    // ---- A client's war on the colony's order (DS5) ----

    /// <summary>The factions a client could be ordered to declare war on: people the game lets it fall out with, not the colony, nor one of its clients.</summary>
    public static IEnumerable<Faction> Targets(ClientState client) => Find.FactionManager.AllFactionsVisibleInViewOrder.Where(faction =>
        client.faction != null && faction != client.faction && !faction.IsPlayer && !faction.defeated && faction.def.humanlikeFaction && ClientStates.Of(faction) == null);

    /// <summary>
    /// Why a client may not be ordered to war on anyone now, or null: what holds whoever the foe would be (the fault-read of 16 Dec 2026, E5). The
    /// client's "Declare war" button is greyed with it, so a client too disloyal says so, rather than being weighed against itself as a foe.
    /// </summary>
    public static string? DeclareRefusal(ClientState client)
    {
        if (WorldWarKeeper.StandsDown) return "PhobosRadioWar_TensionsStandDown".Translate().Resolve();
        if (Store == null || client.faction == null) return "PhobosRadioClients_Off".Translate().Resolve();
        if (client.loyalty <= F.clientJoinLoyalty)
            return "PhobosRadioClientWar_OrderLoyalty".Translate(client.Name.Named("CLIENT"), client.loyalty.ToString("0").Named("LOYALTY"),
                F.clientJoinLoyalty.ToString("0").Named("LINE")).Resolve();
        return null;
    }

    /// <summary>Why a client may not declare war on a faction now, or null (DS5): weighed when ordered and again when the order arrives.</summary>
    public static string? OrderRefusal(ClientState client, Faction? foe)
    {
        if (DeclareRefusal(client) is { } no) return no;
        if (Store is not { } store || client.faction is not { } faction) return "PhobosRadioClients_Off".Translate().Resolve();
        if (foe == null || foe.defeated) return "PhobosRadioClients_OrderGone".Translate().Resolve();
        NamedArgument who = client.Name.Named("CLIENT"), them = foe.Name.Named("FOE");
        if (foe.IsPlayer || ClientStates.Of(foe) != null) return "PhobosRadioClientWar_OrderOwnSide".Translate(who, them).Resolve();
        if (store.AtWar(faction, foe)) return "PhobosRadioClientWar_OrderAtWar".Translate(who, them).Resolve();
        if (store.InTruce(faction, foe, Find.TickManager.TicksGame)) return "PhobosRadioClientWar_OrderTruce".Translate(who, them).Resolve();
        if (!faction.CanChangeGoodwillFor(foe, F.warGoodwill - faction.GoodwillWith(foe))) return "PhobosRadioClientWar_OrderHeld".Translate(who, them).Resolve();
        return null;
    }

    /// <summary>The order arrives (DS5): the client declares war on the foe, as any faction does, and the colony may join it.</summary>
    internal static bool Declare(ClientState client, Faction foe)
    {
        if (OrderRefusal(client, foe) != null || Store is not { } store || client.faction is not { } faction) return false;
        PhobosWar war = store.Begin(faction, foe, Find.TickManager.TicksGame, "ordered");
        war.starter = faction;
        WarRelations.Declare(war, F.warGoodwill);
        NamedArgument who = client.Name.Named("CLIENT"), them = foe.Name.Named("FOE");
        string label = "PhobosRadioClientWar_OrderedLabel".Translate(who, them).Resolve();
        Phobos.Framework.Notices.PhobosNotices.Send(WorldWarDefOf.PhobosRadio_WarNews, label, words: "PhobosRadioClientWar_OrderedText".Translate(who, them).Resolve());
        RadioLog.Add(RadioLogKind.World, label);
        Gazette.War(WarStage.Declared, client.Name, foe.Name);
        if (Seen.Wants("radio.client-war-ordered")) Seen.Note("radio.client-war-ordered", null, client.Name + " on " + foe.Name);
        return true;
    }
}
