using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>The client states' pictures: the game's own command icons, each confirmed in the game's files (Radio 0.408.0), and three of ours
/// (Radio 0.451.0), each falling back to the game's icon it replaced.</summary>
[StaticConstructorOnStartup]
static class ClientIcons
{
    public static readonly Texture2D Found = KitIcons.Get("UI/Commands/Settle");
    public static readonly Texture2D Collect = KitIcons.Get("UI/Commands/AddToCaravan");
    public static readonly Texture2D Govern = KitIcons.Get("UI/Commands/RemoveFromCaravan");
    /// <summary>Starting a work in a town (CS9): the game's claim flag, confirmed in its code.</summary>
    public static readonly Texture2D Work = KitIcons.Get("UI/Designators/Claim");
    /// <summary>Bringing what a town called for (CS11).</summary>
    public static readonly Texture2D Help = KitIcons.Get("UI/Commands/OfferGifts");
    public static readonly Texture2D Goods = KitIcons.Get("UI/Commands/OfferGifts");
    public static readonly Texture2D People = KitIcons.Get("UI/Commands/CallAid");
    public static readonly Texture2D Home = KitIcons.Get("UI/Commands/ForColonists");
    public static readonly Texture2D SendHome = KitIcons.Get("UI/Commands/ForceCaravanToDepart");
    public static readonly Texture2D HandOn = KitIcons.Get("UI/Commands/MergeCaravans");
    public static readonly Texture2D CallOff = KitIcons.Get("UI/Commands/Halt");
    /// <summary>Moving off RimPacts (MV7): a flag lowered on one pole and raised on another, the owner's pick of 13 Dec 2026.</summary>
    public static readonly Texture2D Move = KitIcons.Get("Phobos/Radio/UI/ClientMove", "UI/Commands/FulfillTradeRequest");
    /// <summary>The colony's old treaties (MV4): a sealed scroll, the owner's pick of 13 Dec 2026.</summary>
    public static readonly Texture2D Treaties = KitIcons.Get("Phobos/Radio/UI/TreatyRecord", "UI/Letters/LetterUnopened");
    /// <summary>Keeping or ending a World War in the move (MV5): two flags crossed over the world, the owner's pick of 13 Dec 2026.</summary>
    public static readonly Texture2D WorldWarSides = KitIcons.Get("Phobos/Radio/UI/WorldWarSides", "UI/Commands/FulfillTradeRequest");
    /// <summary>Tensions between neighbours (WA1): the owner's pick of night 35 (try 3531).</summary>
    public static readonly Texture2D Tensions = KitIcons.Get("Phobos/Radio/UI/WarTensions");
}

/// <summary>
/// A caravan's "Found a client town" (CS2, the owner's first way): on every caravan of the colony's while client states are on, greyed with its reason
/// where the tile or the research will not allow it. Added to the game's Caravan Def by Patches/Clients.xml. Presentation only.
/// </summary>
public class WorldObjectComp_PhobosClientCaravan : WorldObjectComp
{
    public override IEnumerable<Gizmo> GetGizmos()
    {
        if (!ClientStates.Enabled || parent is not Caravan { IsPlayerControlled: true } caravan) yield break;
        var found = new Command_Action
        {
            defaultLabel = "PhobosRadioClients_FoundCommand".Translate(),
            defaultDesc = "PhobosRadioClients_FoundCommandDesc".Translate(ClientStates.F.foundingPeopleLeast.Named("COUNT"),
                ClientStates.F.foundingFoodDays.ToString("0").Named("DAYS"), ClientStates.F.foundingMaterialLeast.Named("STUFF")),
            icon = ClientIcons.Found,
            action = () => Find.WindowStack.Add(new Dialog_PhobosFoundClient(caravan)),
        };
        if (!ClientStates.Researched)
            found.Disable(ClientStates.ResearchRefusal);
        else if (ClientStates.TileRefusal(caravan.Tile) is { } why) found.Disable(why);
        yield return found;
    }
}

/// <summary>A client town's buttons for a caravan of the colony's there (CS10, CS5): collect what was set aside, and leave someone to govern.</summary>
public class WorldObjectCompProperties_PhobosClientTown : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosClientTown() => compClass = typeof(WorldObjectComp_PhobosClientTown);
}

public class WorldObjectComp_PhobosClientTown : WorldObjectComp
{
    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        if (!ClientStates.Enabled || parent is not Settlement town || ClientStates.Of(town.Faction) is not { } client) yield break;
        List<ClientAsk> waiting = ClientStates.WaitingAt(town).ToList();
        var collect = new Command_Action
        {
            defaultLabel = "PhobosRadioClients_CollectCommand".Translate(),
            defaultDesc = waiting.Count > 0
                ? "PhobosRadioClients_CollectCommandDesc".Translate(client.Name.Named("CLIENT"), string.Join(", ", waiting.Select(ClientStates.AskText)).Named("WHAT"))
                : "PhobosRadioClients_CollectNothingDesc".Translate(client.Name.Named("CLIENT")),
            icon = ClientIcons.Collect,
            action = () => ClientStates.Collect(caravan, town),
        };
        if (waiting.Count == 0) collect.Disable("PhobosRadioClients_NothingWaiting".Translate().Resolve());
        yield return collect;
        // Radio 0.411.0 (CS11): what its calls need, from the caravan's packs.
        var help = new Command_Action
        {
            defaultLabel = "PhobosRadioClients_BringHelpCommand".Translate(),
            defaultDesc = "PhobosRadioClients_BringHelpDesc".Translate(town.LabelCap.Named("TOWN")),
            icon = ClientIcons.Help,
            action = () => ClientCalls.Bring(caravan, town),
        };
        if (ClientCalls.BringRefusal(caravan, town) is { } noHelp) help.Disable(noHelp);
        yield return help;
        List<Pawn> may = Phobos.Framework.Identity.Persons.Once(caravan.PawnsListForReading).Where(ClientStates.MayGovern).ToList();
        var govern = new Command_Action
        {
            defaultLabel = "PhobosRadioClients_GovernCommand".Translate(),
            defaultDesc = "PhobosRadioClients_GovernCommandDesc".Translate(client.Name.Named("CLIENT")),
            icon = ClientIcons.Govern,
            action = () => Find.WindowStack.Add(new FloatMenu(may.Select(pawn => new FloatMenuOption(
                "PhobosRadioClients_GovernOption".Translate(pawn.LabelShort.Named("PAWN"), (pawn.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0).Named("SOCIAL"),
                    (pawn.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 0).Named("INTELLECTUAL")).Resolve(),
                () => ClientStates.SetGovernor(client, pawn, caravan))).ToList())),
        };
        if (client.governor != null) govern.Disable("PhobosRadioClients_HasGovernor".Translate(client.governor.LabelShort.Named("PAWN")).Resolve());
        else if (may.Count == 0) govern.Disable("PhobosRadioClients_NobodyToGovern".Translate().Resolve());
        yield return govern;
    }
}

/// <summary>
/// Who goes to found a client town, who governs, which client it joins and what it is called (CS2). From a caravan, it founds there; from the Ledger,
/// with a tile already picked, it plans the founding and opens the game's own caravan window with the route set. Presentation only: the founding and
/// the plan are <see cref="ClientStates"/>'.
/// </summary>
public class Dialog_PhobosFoundClient : KitDialog
{
    readonly Caravan? caravan;
    readonly Map? map;
    readonly PlanetTile tile;
    readonly List<Pawn> candidates;
    readonly HashSet<Pawn> staying = new();
    Pawn? governor;
    Faction? joins;
    string townName = "", clientName;
    Vector2 scroll;

    protected override Vector2 WantedSize => new(620f, 640f);

    protected override string? Title => "PhobosRadioClients_DialogTitle".Translate();

    public Dialog_PhobosFoundClient(Caravan caravan) : this(caravan.Tile, caravan.PawnsListForReading.Where(ClientStates.MayFound).ToList())
    {
        this.caravan = caravan;
    }

    public Dialog_PhobosFoundClient(Map map, PlanetTile tile) : this(tile, Phobos.Framework.Identity.Persons.Once(map.mapPawns.FreeColonistsSpawned.Concat(map.mapPawns.SlavesOfColonySpawned)).Where(ClientStates.MayFound).ToList())
    {
        this.map = map;
    }

    Dialog_PhobosFoundClient(PlanetTile tile, List<Pawn> candidates)
    {
        this.tile = tile;
        this.candidates = candidates;
        clientName = ClientStates.NewClientName();
    }

    string? Refused()
    {
        if (caravan == null) return ClientStates.PlanRefusal(tile, staying, governor, joins);
        List<Thing> goods = CaravanInventoryUtility.AllInventoryItems(caravan);
        return ClientStates.Refusal(tile, staying, governor, ClientStates.FoodIn(goods), ClientStates.MaterialIn(goods), joins);
    }

    protected override void DrawBody(Rect inRect, Rect whole)
    {
        float y = inRect.y;
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 44f), (caravan != null ? "PhobosRadioClients_DialogHereIntro" : "PhobosRadioClients_DialogPlanIntro").Translate(
                ClientStates.F.foundingPeopleLeast.Named("COUNT"), ClientStates.F.foundingFoodDays.ToString("0").Named("DAYS"), ClientStates.F.foundingMaterialLeast.Named("STUFF")));
        y += 46f;
        // Who stays and who governs.
        float listHeight = 220f;
        var outer = new Rect(inRect.x, y, inRect.width, listHeight);
        var view = new Rect(0f, 0f, outer.width - 16f, Mathf.Max(listHeight, candidates.Count * 28f));
        Widgets.BeginScrollView(outer, ref scroll, view);
        for (int i = 0; i < candidates.Count; i++)
        {
            Pawn pawn = candidates[i];
            var row = new Rect(0f, i * 28f, view.width, 26f);
            if (i % 2 == 1) Widgets.DrawLightHighlight(row);
            Widgets.Label(new Rect(row.x + 4f, row.y + 3f, 220f, 24f), pawn.LabelShort.Truncate(216f));
            bool stays = staying.Contains(pawn);
            Widgets.CheckboxLabeled(new Rect(row.x + 230f, row.y + 1f, 120f, 24f), "PhobosRadioClients_Stays".Translate(), ref stays);
            if (stays && !staying.Contains(pawn))
            {
                staying.Add(pawn);
                if (governor == pawn) governor = null;
            }
            else if (!stays) staying.Remove(pawn);
            if (ClientStates.MayGovern(pawn) && Widgets.RadioButtonLabeled(new Rect(row.x + 370f, row.y + 1f, 160f, 24f), "PhobosRadioClients_Governs".Translate(), governor == pawn))
            {
                governor = governor == pawn ? null : pawn;
                staying.Remove(pawn);
            }
        }
        Widgets.EndScrollView();
        y += listHeight + 6f;
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 22f), governor != null
                ? "PhobosRadioClients_GovernorChosen".Translate(governor.LabelShort.Named("PAWN"))
                : "PhobosRadioClients_GovernorLocal".Translate());
        y += 26f;
        // Which client it joins.
        Widgets.Label(new Rect(inRect.x, y + 4f, 120f, 24f), "PhobosRadioClients_Joins".Translate());
        if (Widgets.ButtonText(new Rect(inRect.x + 124f, y, 300f, 30f), joins == null ? "PhobosRadioClients_NewClient".Translate().Resolve() : joins.Name))
        {
            var options = new List<FloatMenuOption> { new("PhobosRadioClients_NewClient".Translate().Resolve(), () => joins = null) };
            options.AddRange(ClientStates.All.Where(static c => c.faction != null).Select(c => new FloatMenuOption(c.Name, () => joins = c.faction)));
            Find.WindowStack.Add(new FloatMenu(options));
        }
        y += 36f;
        if (joins == null)
        {
            Widgets.Label(new Rect(inRect.x, y + 4f, 120f, 24f), "PhobosRadioClients_ClientName".Translate());
            clientName = Widgets.TextField(new Rect(inRect.x + 124f, y, 300f, 30f), clientName);
            y += 36f;
        }
        Widgets.Label(new Rect(inRect.x, y + 4f, 120f, 24f), "PhobosRadioClients_TownName".Translate());
        townName = Widgets.TextField(new Rect(inRect.x + 124f, y, 300f, 30f), townName);
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet)) Widgets.Label(new Rect(inRect.x + 430f, y + 6f, inRect.width - 430f, 24f), "PhobosRadioClients_TownNameBlank".Translate());
        y += 40f;
        // What is missing, in words, and the button.
        string? refused = Refused();
        using (new TextBlock(GameFont.Small, refused == null ? KitColours.Good : KitColours.Caution))
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 60f), refused ?? (caravan != null ? "PhobosRadioClients_ReadyHere" : "PhobosRadioClients_ReadyPlan").Translate().Resolve());
        var button = new Rect(inRect.xMax - 220f, inRect.yMax - 36f, 220f, 34f);
        bool pressed;
        using (new TextBlock(refused == null ? Color.white : KitColours.Quiet))
            pressed = Widgets.ButtonText(button, "");
        GUI.DrawTexture(new Rect(button.x + 6f, button.y + 5f, 24f, 24f), ClientIcons.Found);
        using (new TextBlock(TextAnchor.MiddleCenter, refused == null ? Color.white : KitColours.Quiet))
            Widgets.Label(new Rect(button.x + 30f, button.y, button.width - 32f, button.height), (caravan != null ? "PhobosRadioClients_FoundButton" : "PhobosRadioClients_PlanButton").Translate());
        if (!pressed) return;
        if (refused != null)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (caravan != null)
        {
            if (ClientStates.Found(caravan, staying.ToList(), governor, joins, townName.Trim(), clientName.Trim()) != null) Close();
            return;
        }
        if (map == null || ClientStates.Plan(tile, staying.ToList(), governor, joins, townName.Trim(), clientName.Trim()) == null) return;
        Close();
        var form = new Dialog_FormCaravan(map);
        Find.WindowStack.Add(form);
        form.Notify_ChoseRoute(tile);
    }
}

/// <summary>
/// The Ledger's Client states page (CS13): the colony's clients on the left, the chosen one on the right with its loyalty and why, its graph over
/// quadrums, its towns, governor and tier, what may be asked of it, and the people it lent. Every button stays in view, greyed with its reason. Registered
/// with <see cref="LedgerPages"/>; presentation only, every change one call to <see cref="ClientStates"/>.
/// </summary>
[StaticConstructorOnStartup]
static class ClientsPage
{
    const string Key = "clients";
    const float ListWidth = 300f, Row = 34f, Gap = 10f, Line = 24f;
    static readonly Color LoyaltyLine = new(0.45f, 0.70f, 0.95f);

    static ClientState? chosen;
    static Vector2 listScroll, detailScroll;
    static float detailHeight = 900f;

    // Shown with the research, a client or a plan of ours; and, whatever the research (Radio 0.459.1, the owner's report of 14 Dec 2026: a save
    // with RimPacts' client and no statecraft had no page, so no way to move), while RimPacts can be moved off or old treaties are on the record.
    static ClientsPage() => LedgerPages.Register(new LedgerPage(Key, static () => "PhobosRadioClients_PageLabel".Translate().Resolve(),
        static () => "PhobosRadioClients_PageTip".Translate().Resolve(), Draw,
        static () => ClientStates.Enabled && (ClientStates.Researched || ClientStates.All.Count > 0 || ClientStates.Plans.Count > 0
            || RimPactsMove.Possible || GameComponent_PhobosWars.Current is { Treaties.Count: > 0 })));

    /// <summary>A button with its picture, greyed with its reason; true only when pressed and allowed (a refusal is said as a message).</summary>
    internal static bool Button(Rect rect, string label, Texture2D icon, string? refused, string? tip)
    {
        if ((refused ?? tip) is { } shown) TooltipHandler.TipRegion(rect, shown);
        bool pressed;
        using (new TextBlock(refused == null ? Color.white : KitColours.Quiet)) pressed = Widgets.ButtonText(rect, "");
        GUI.DrawTexture(new Rect(rect.x + 4f, rect.y + (rect.height - 20f) / 2f, 20f, 20f), icon);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, refused == null ? Color.white : KitColours.Quiet))
            Widgets.Label(new Rect(rect.x + 24f, rect.y, rect.width - 26f, rect.height), label);
        if (!pressed) return false;
        if (refused == null) return true;
        Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
        return false;
    }

    /// <summary>The two buttons on the world's wars, one under the other from <paramref name="y"/>: the height below them. The Diplomacy page has them too.</summary>
    internal static float WarButtons(Rect list, float y)
    {
        // Tensions between neighbours (WA1): always in view, greyed while the old treaties keep the world's wars.
        if (Button(new Rect(list.x, y, list.width, 32f), "PhobosRadioWar_TensionsCommand".Translate().Resolve(), ClientIcons.Tensions,
                WorldWarKeeper.StandsDown ? "PhobosRadioWar_TensionsStandDown".Translate().Resolve() : null, "PhobosRadioWar_TensionsCommandTip".Translate().Resolve()))
            Find.WindowStack.Add(new Dialog_PhobosWarTensions());
        y += 38f;
        // The colony's own wars (WA7 to WA9, Radio 0.468.0): always in view, greyed while the old treaties keep the world's wars.
        if (Button(new Rect(list.x, y, list.width, 32f), "PhobosRadioColonyWar_Command".Translate().Resolve(), ClientIcons.WorldWarSides,
                WorldWarKeeper.StandsDown ? "PhobosRadioWar_TensionsStandDown".Translate().Resolve() : null, "PhobosRadioColonyWar_CommandTip".Translate().Resolve()))
            Find.WindowStack.Add(new Dialog_PhobosColonyWars());
        y += 38f;
        return y;
    }

    static void Draw(Rect area)
    {
        IReadOnlyList<ClientState> clients = ClientStates.All;
        if (chosen != null && !clients.Contains(chosen)) chosen = null;
        chosen ??= clients.FirstOrDefault();
        var list = new Rect(area.x, area.y, ListWidth, area.height);
        float y = list.y;
        Map? home = Find.CurrentMap is { IsPlayerHome: true } current ? current : Find.Maps.FirstOrDefault(static m => m.IsPlayerHome);
        string? planWhy = !ClientStates.Researched
            ? ClientStates.ResearchRefusal
            : home == null ? "PhobosRadioClients_NoHome".Translate().Resolve() : null;
        if (Button(new Rect(list.x, y, list.width, 32f), "PhobosRadioClients_PlanCommand".Translate().Resolve(), ClientIcons.Found, planWhy,
                "PhobosRadioClients_PlanCommandTip".Translate().Resolve()) && home != null)
            PickTile(home);
        y += 38f;
        // The move off RimPacts (MV1): only while RimPacts is on, as nothing is left to move without it.
        if (RimPactsMove.Possible)
        {
            if (Button(new Rect(list.x, y, list.width, 32f), "PhobosRadioMove_Command".Translate().Resolve(), ClientIcons.Move, null,
                    "PhobosRadioMove_CommandTip".Translate().Resolve()))
                Find.WindowStack.Add(new Dialog_PhobosRimPactsLook());
            y += 38f;
        }
        // The colony's old treaties (MV4): only once there are some on the record.
        if (GameComponent_PhobosWars.Current is { Treaties.Count: > 0 })
        {
            if (Button(new Rect(list.x, y, list.width, 32f), "PhobosRadioTreaties_Command".Translate().Resolve(), ClientIcons.Treaties, null,
                    "PhobosRadioTreaties_CommandTip".Translate().Resolve()))
                Find.WindowStack.Add(new Dialog_PhobosTreatyRecord());
            y += 38f;
        }
        y = WarButtons(list, y);
        float plansHeight = ClientStates.Plans.Count * Row;
        var rows = new Rect(list.x, y, list.width, list.height - (y - list.y) - plansHeight);
        if (clients.Count == 0)
            using (new TextBlock(GameFont.Small, KitColours.Quiet)) Widgets.Label(rows, "PhobosRadioClients_None".Translate());
        else
        {
            var view = new Rect(0f, 0f, rows.width - 16f, clients.Count * Row);
            Widgets.BeginScrollView(rows, ref listScroll, view);
            for (int i = 0; i < clients.Count; i++)
            {
                ClientState client = clients[i];
                var row = new Rect(0f, i * Row, view.width, Row - 2f);
                if (client == chosen) Widgets.DrawHighlightSelected(row);
                else if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
                using (new TextBlock(TextAnchor.MiddleLeft))
                {
                    Widgets.Label(new Rect(row.x + 4f, row.y, 170f, row.height), client.Name.Truncate(166f));
                    using (new TextBlock(GameFont.Tiny, LoyaltyColour(client.loyalty)))
                        Widgets.Label(new Rect(row.x + 176f, row.y, row.width - 180f, row.height),
                            "PhobosRadioClients_RowLoyalty".Translate(client.loyalty.ToString("0").Named("LOYALTY")));
                }
                if (Widgets.ButtonInvisible(row)) chosen = client;
            }
            Widgets.EndScrollView();
        }
        // Foundings planned and not yet made, each with its button to call it off.
        float py = list.yMax - plansHeight;
        foreach (ClientPlan plan in ClientStates.Plans.ToList())
        {
            var row = new Rect(list.x, py, list.width, Row - 2f);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft))
                Widgets.Label(new Rect(row.x + 4f, row.y, row.width - 110f, row.height),
                    "PhobosRadioClients_PlanRow".Translate(plan.founders.Count.Named("COUNT"), (plan.townName.NullOrEmpty() ? "?" : plan.townName).Named("TOWN")));
            if (Button(new Rect(row.xMax - 104f, row.y + 2f, 104f, row.height - 4f), "PhobosRadioClients_CallOff".Translate().Resolve(), ClientIcons.CallOff, null,
                    "PhobosRadioClients_CallOffTip".Translate().Resolve()))
                ClientStates.CallOff(plan);
            py += Row;
        }
        if (chosen != null) DrawDetail(new Rect(list.xMax + Gap, area.y, area.width - list.width - Gap, area.height), chosen);
    }

    static (string Label, string Tip, float Value) Part(TaggedString label, TaggedString tip, float value) => (label.Resolve(), tip.Resolve(), value);

    static string Signed(float value) => value.ToString("+0.#;-0.#;0");

    static Color LoyaltyColour(float loyalty) => loyalty >= 60f ? KitColours.Good : loyalty > ClientStates.F.asksLoyaltyLeast ? KitColours.Caution : KitColours.Bad;

    /// <summary>The Ledger's way to found (CS2): a tile picked on the world map, then the party chosen.</summary>
    static void PickTile(Map home)
    {
        Find.World.renderer.wantedMode = WorldRenderMode.Planet;
        CameraJumper.TryJump(new GlobalTargetInfo(home.Tile));
        Find.WorldTargeter.BeginTargeting(target =>
        {
            if (ClientStates.TileRefusal(target.Tile) is { } why)
            {
                Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
                return false;
            }
            Find.WindowStack.Add(new Dialog_PhobosFoundClient(home, target.Tile));
            return true;
        }, canTargetTiles: true, ClientIcons.Found, closeWorldTabWhenFinished: false, extraLabelGetter: target => ClientStates.TileRefusal(target.Tile) ?? "");
    }

    static void DrawDetail(Rect area, ClientState client)
    {
        var view = new Rect(0f, 0f, area.width - 16f, detailHeight);
        Widgets.BeginScrollView(area, ref detailScroll, view);
        float y = 0f, w = view.width;
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(0f, y, w, 32f), client.Name);
        y += 32f;
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
            Widgets.Label(new Rect(0f, y, w, Line), "PhobosRadioClients_Kind".Translate((client.faction?.def.LabelCap ?? "").Named("KIND"),
                (client.founded >= 0 ? GenDate.DateFullStringAt(GenDate.TickGameToAbs(client.founded), client.Towns.FirstOrDefault() is { } first ? Find.WorldGrid.LongLatOf(first.Tile) : Vector2.zero) : "?").Named("DATE"),
                (client.founders.Count > 0 ? string.Join(", ", client.founders) : "?").Named("FOUNDERS")));
        y += Line + 4f;

        // Loyalty and why (CS6).
        using (new TextBlock(GameFont.Medium, LoyaltyColour(client.loyalty)))
            Widgets.Label(new Rect(0f, y, w, 30f), "PhobosRadioClients_Loyalty".Translate(client.loyalty.ToString("0").Named("LOYALTY"), ClientStateRule.LoyaltyMost.ToString("0").Named("MOST")));
        y += 30f;
        LoyaltyParts p = client.parts;
        var parts = new (string Label, string Tip, float Value)[]
        {
            Part("PhobosRadioClients_PartBase".Translate(ClientStates.F.loyaltyBase.ToString("0").Named("VALUE")), "PhobosRadioClients_PartBaseTip".Translate(), ClientStates.F.loyaltyBase),
            Part("PhobosRadioClients_PartProtection".Translate(Signed(p.Protection).Named("VALUE")), "PhobosRadioClients_PartProtectionTip".Translate(), p.Protection),
            Part("PhobosRadioClients_PartBurden".Translate(Signed(p.Burden).Named("VALUE")), "PhobosRadioClients_PartBurdenTip".Translate(), p.Burden),
            Part("PhobosRadioClients_PartProsperity".Translate(Signed(p.Prosperity).Named("VALUE")), "PhobosRadioClients_PartProsperityTip".Translate(), p.Prosperity),
            Part("PhobosRadioClients_PartKinship".Translate(Signed(p.Kinship).Named("VALUE")), "PhobosRadioClients_PartKinshipTip".Translate(), p.Kinship),
            Part("PhobosRadioClients_PartName".Translate(Signed(p.Name).Named("VALUE")), "PhobosRadioClients_PartNameTip".Translate(), p.Name),
            Part("PhobosRadioClients_PartTime".Translate(Signed(p.Time).Named("VALUE")), "PhobosRadioClients_PartTimeTip".Translate(), p.Time),
        };
        for (int i = 0; i < parts.Length; i++)
        {
            var cell = new Rect(i % 4 * (w / 4f), y + i / 4 * Line, w / 4f, Line);
            using (new TextBlock(GameFont.Tiny, parts[i].Value > 0.05f ? KitColours.Good : parts[i].Value < -0.05f ? KitColours.Bad : KitColours.Quiet))
                Widgets.Label(cell, parts[i].Label);
            TooltipHandler.TipRegion(cell, parts[i].Tip);
        }
        y += 2 * Line + 4f;
        // What its people say of what they see at the colony (CS15): only with the mod that has witnesses carry word home.
        if (ClientWitnesses.Works)
        {
            bool quiet = ClientWitnesses.KeepsQuiet(client);
            var cell = new Rect(0f, y, w, Line);
            using (new TextBlock(GameFont.Tiny, quiet ? KitColours.Good : KitColours.Bad))
                Widgets.Label(cell, (quiet ? "PhobosRadioClients_KeepsQuiet" : "PhobosRadioClients_Talks").Translate());
            TooltipHandler.TipRegion(cell, "PhobosRadioClients_KeepsQuietTip".Translate(ClientStates.F.asksLoyaltyLeast.ToString("0").Named("LINE")));
            y += Line + 4f;
        }
        if (client.history.Count >= 2)
        {
            List<float> line = client.history.ToList();
            PhobosWidgets.PeriodGraph(new Rect(0f, y, w, 130f), new List<PhobosWidgets.GraphSeries>
            {
                new(line, "PhobosRadioClients_GraphLoyalty".Translate().Resolve(), LoyaltyLine),
            }, null, 0f, 100f, line.Count, "PhobosRadioClients_GraphQuadrum".Translate().Resolve());
            y += 136f;
        }
        else
        {
            using (new TextBlock(GameFont.Tiny, KitColours.Quiet)) Widgets.Label(new Rect(0f, y, w, Line), "PhobosRadioClients_GraphSoon".Translate());
            y += Line;
        }
        y += 6f;

        // Its towns (CS1, CS4).
        using (new TextBlock(GameFont.Small)) Widgets.Label(new Rect(0f, y, w, Line), "PhobosRadioClients_Towns".Translate());
        y += Line;
        List<ClientState> others = ClientStates.All.Where(c => c != client && c.faction != null).ToList();
        foreach (Settlement town in client.Towns.ToList())
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft))
                Widgets.Label(new Rect(8f, y, w - 320f, 28f), "PhobosRadioClients_TownRow".Translate(town.LabelCap.Named("TOWN"), ClientStates.PeopleOf(town).Named("PEOPLE"),
                    (LivingEconomy.Of(town) is { outputs.Count: > 0 } place ? LivingEconomy.VerdictLabel(place.run.Verdict) : "PhobosRadioClients_NotMeasured".Translate().Resolve()).Named("TIMES")));
            string? handWhy = others.Count == 0 ? "PhobosRadioClients_NoOtherClient".Translate().Resolve() : null;
            if (Button(new Rect(w - 150f, y + 1f, 150f, 26f), "PhobosRadioClients_HandOn".Translate().Resolve(), ClientIcons.HandOn, handWhy,
                    "PhobosRadioClients_HandOnTip".Translate(town.LabelCap.Named("TOWN")).Resolve()))
                Find.WindowStack.Add(new FloatMenu(others.Select(to => ClientStates.HandOnRefusal(town, to) is { } no
                    ? new FloatMenuOption(to.Name + " (" + no + ")", null)
                    : new FloatMenuOption(to.Name, () => Order(client, new ClientOrder { kind = ClientOrder.HandOn, town = town.ID, to = to.faction }))).ToList()));
            if (Button(new Rect(w - 310f, y + 1f, 150f, 26f), "PhobosRadioClients_StartWork".Translate().Resolve(), ClientIcons.Work, null,
                    "PhobosRadioClients_StartWorkTip".Translate(town.LabelCap.Named("TOWN")).Resolve()))
                Find.WindowStack.Add(new FloatMenu(WorkOptions(client, town)));
            y += 30f;
            // Its works (CS9), built and building.
            foreach (ClientWork work in ClientWorks.At(town))
            {
                using (new TextBlock(GameFont.Tiny, work.finished ? KitColours.Good : KitColours.Quiet))
                    Widgets.Label(new Rect(24f, y, w - 24f, Line), work.finished
                        ? "PhobosRadioClients_WorkBuilt".Translate((work.def?.LabelCap ?? "?").Named("WORK"), (work.def?.effect ?? "").Named("EFFECT"))
                        : "PhobosRadioClients_WorkBuilding".Translate((work.def?.LabelCap ?? "?").Named("WORK"), DaysText(ClientWorks.DaysLeft(work)).Named("DAYS")));
                y += Line;
            }
            // Its calls for help (CS11).
            foreach (ClientCall call in ClientCalls.OpenAt(town).Where(static c => c.told))
            {
                using (new TextBlock(GameFont.Tiny, KitColours.Bad))
                    Widgets.Label(new Rect(24f, y, w - 24f, Line), "PhobosRadioClients_CallRow".Translate(ClientCalls.What(call).Named("WHAT"),
                        DaysText((call.until - Find.TickManager.TicksGame) / (double)GenDate.TicksPerDay).Named("DAYS"),
                        (call.pickupArrives >= 0 ? "PhobosRadioClients_CallCarrierComing".Translate().Resolve() : "").Named("CARRIER")));
                y += Line;
            }
        }
        y += 6f;

        // Its governor (CS5).
        using (new TextBlock(GameFont.Small)) Widgets.Label(new Rect(0f, y, w, Line), "PhobosRadioClients_GovernorHeading".Translate());
        y += Line;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft))
            Widgets.Label(new Rect(8f, y, w - 160f, 28f), client.governor is { } governor
                ? "PhobosRadioClients_GovernorIs".Translate(governor.LabelShort.Named("PAWN"), (governor.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0).Named("SOCIAL"),
                    (governor.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 0).Named("INTELLECTUAL"))
                : "PhobosRadioClients_LocalLeader".Translate((client.faction?.leader?.LabelShort ?? "?").Named("LEADER")));
        if (Button(new Rect(w - 150f, y + 1f, 150f, 26f), "PhobosRadioClients_Recall".Translate().Resolve(), ClientIcons.Home, ClientStates.RecallRefusal(client),
                "PhobosRadioClients_RecallTip".Translate().Resolve()))
            Order(client, new ClientOrder { kind = ClientOrder.Recall });
        y += 32f;
        // WA11 (Radio 0.480.0, DS5): a client declares war only on the colony's order; each faction in the menu says why it cannot be, where it cannot.
        if (Button(new Rect(w - 150f, y + 1f, 150f, 26f), "PhobosRadioClients_DeclareWar".Translate().Resolve(), ClientIcons.Tensions,
                ClientWars.DeclareRefusal(client), "PhobosRadioClients_DeclareWarTip".Translate(
                    WarTensions.F.clientJoinLoyalty.ToString("0").Named("LINE")).Resolve()))
            Find.WindowStack.Add(new FloatMenu(WarOptions(client)));
        y += 32f;

        // Its tier, and what the next one needs (CS8).
        int next = client.tier + 1;
        using (new TextBlock(GameFont.Small)) Widgets.Label(new Rect(0f, y, w, Line), "PhobosRadioClients_TierHeading".Translate());
        y += Line;
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
        {
            if (next < ClientStates.TierCount && next < ClientStates.F.tiers.Count && ClientStates.TierDef(next) is { } nextDef)
            {
                var needs = ClientStates.F.tiers[next];
                string research = needs.research.NullOrEmpty() ? "" : DefDatabase<ResearchProjectDef>.GetNamedSilentFail(needs.research) is { } project
                    ? "PhobosRadioClients_TierResearch".Translate(project.LabelCap.Named("RESEARCH"), (project.IsFinished ? "PhobosRadioClients_Done" : "PhobosRadioClients_NotYet").Translate().Named("STATE")).Resolve()
                    : "";
                Widgets.Label(new Rect(8f, y, w - 8f, 44f), "PhobosRadioClients_TierNext".Translate(nextDef.label.Named("NEXT"), client.Towns.Count().Named("TOWNS"), needs.towns.Named("TOWNSNEEDED"),
                    ClientStates.PeopleOf(client).ToString("0").Named("PEOPLE"), needs.people.Named("PEOPLENEEDED"), client.taught.ToString("0").Named("TAUGHT"),
                    needs.taught.ToString("0").Named("TAUGHTNEEDED"), research.Named("RESEARCH")));
            }
            else Widgets.Label(new Rect(8f, y, w - 8f, Line), "PhobosRadioClients_TierTop".Translate());
        }
        y += 48f;

        // How word reaches it, and orders on their way (CS12).
        using (new TextBlock(GameFont.Small)) Widgets.Label(new Rect(0f, y, w, Line), "PhobosRadioClients_OrdersHeading".Translate());
        y += Line;
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
            Widgets.Label(new Rect(8f, y, w - 8f, Line), ClientOrders.Reached(client)
                ? "PhobosRadioClients_OrdersByRadio".Translate(client.Name.Named("CLIENT"))
                : "PhobosRadioClients_OrdersByRider".Translate(client.Name.Named("CLIENT"), DaysText(ClientOrders.RiderTicks(client) / (double)GenDate.TicksPerDay).Named("DAYS")));
        y += Line;
        foreach (ClientOrder order in ClientOrders.OnTheWay(client))
        {
            using (new TextBlock(GameFont.Tiny))
                Widgets.Label(new Rect(8f, y, w - 8f, Line), "PhobosRadioClients_OrderOnWay".Translate(ClientOrders.What(order).Named("WHAT"),
                    DaysText((order.arrives - Find.TickManager.TicksGame) / (double)GenDate.TicksPerDay).Named("DAYS")));
            y += Line;
        }
        y += 6f;

        // What may be asked (CS10).
        using (new TextBlock(GameFont.Small)) Widgets.Label(new Rect(0f, y, w, Line), "PhobosRadioClients_AsksHeading".Translate());
        y += Line;
        double left = ClientStates.GoodsLeft(client);
        int lendable = ClientStates.PeopleLendable(client);
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
            Widgets.Label(new Rect(8f, y, w - 8f, 40f), "PhobosRadioClients_AsksNow".Translate(left.ToString("0").Named("SILVER"), lendable.Named("COUNT"),
                ClientStates.OutputYear(client).ToString("0").Named("OUTPUT"), ClientStates.AskedGoods(client).ToString("0").Named("ASKED")));
        y += 42f;
        float half = (w - Gap) / 2f;
        if (Button(new Rect(0f, y, half, 30f), "PhobosRadioClients_AskGoods".Translate().Resolve(), ClientIcons.Goods, ClientStates.AskRefusal(client, goods: true),
                "PhobosRadioClients_AskGoodsTip".Translate().Resolve()))
            Find.WindowStack.Add(new FloatMenu(GoodsOptions(client, left)));
        if (Button(new Rect(half + Gap, y, half, 30f), "PhobosRadioClients_AskPeople".Translate().Resolve(), ClientIcons.People, ClientStates.AskRefusal(client, goods: false),
                "PhobosRadioClients_AskPeopleTip".Translate().Resolve()))
            Find.WindowStack.Add(new FloatMenu(PeopleOptions(client, lendable)));
        y += 36f;
        foreach (ClientAsk ask in client.asks)
        {
            string at = Find.WorldObjects.Settlements.FirstOrDefault(s => s.ID == ask.town)?.LabelCap ?? "?";
            using (new TextBlock(GameFont.Tiny))
                Widgets.Label(new Rect(8f, y, w - 8f, Line), ask.bring
                    ? "PhobosRadioClients_AskOnWay".Translate(ClientStates.AskText(ask).Named("WHAT"), at.Named("TOWN"),
                        Mathf.Max(0f, (ask.arrives - Find.TickManager.TicksGame) / (float)GenDate.TicksPerDay).ToString("0.#").Named("DAYS"))
                    : "PhobosRadioClients_AskWaiting".Translate(ClientStates.AskText(ask).Named("WHAT"), at.Named("TOWN")));
            y += Line;
        }
        y += 6f;

        // The people lent (CS10).
        if (client.lent.Count > 0)
        {
            using (new TextBlock(GameFont.Small)) Widgets.Label(new Rect(0f, y, w, Line), "PhobosRadioClients_LentHeading".Translate());
            y += Line;
            foreach (ClientLent lent in client.lent.ToList())
            {
                using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(8f, y, w - 160f, 28f), lent.pawn?.LabelShort ?? "?");
                if (Button(new Rect(w - 150f, y + 1f, 150f, 26f), "PhobosRadioClients_SendHome".Translate().Resolve(), ClientIcons.SendHome, ClientStates.HomeRefusal(lent),
                        "PhobosRadioClients_SendHomeTip".Translate().Resolve()))
                    ClientStates.SendHome(client, lent);
                y += 30f;
            }
        }
        detailHeight = Mathf.Max(area.height, y + 10f);
        Widgets.EndScrollView();
    }

    /// <summary>Sends an order on its way (CS12); a refusal is said.</summary>
    static void Order(ClientState client, ClientOrder order)
    {
        if (ClientOrders.Send(client, order) is { } no) Messages.Message(no, MessageTypeDefOf.RejectInput, historical: false);
    }

    /// <summary>Days, to a tenth; "-" for never.</summary>
    static string DaysText(double days) => double.IsInfinity(days) || double.IsNaN(days) ? "-" : System.Math.Max(0.0, days).ToString("0.#");

    /// <summary>Each kind of work, with its cost and labour, greyed with its reason where this town cannot have it now (CS9).</summary>
    static List<FloatMenuOption> WorkOptions(ClientState client, Settlement town)
    {
        var options = new List<FloatMenuOption>();
        foreach (PhobosClientWorkDef kind in ClientWorks.Kinds)
        {
            string label = "PhobosRadioClients_WorkOption".Translate(kind.LabelCap.Named("WORK"), kind.silver.ToString("0").Named("SILVER"),
                DaysText(ClientStateRule.WorkDaysLeft(kind.labour, 0, ClientStates.PeopleOf(town), ClientStates.F)).Named("DAYS"), kind.effect.Named("EFFECT")).Resolve();
            options.Add(ClientWorks.Refusal(client, town, kind) is { } no
                ? new FloatMenuOption(label + " (" + no + ")", null)
                : new FloatMenuOption(label, () => Order(client, new ClientOrder { kind = ClientOrder.Work, town = town.ID, work = kind })));
        }
        return options;
    }

    /// <summary>Each faction the client could be ordered to declare war on (DS5), greyed with its reason where it cannot be.</summary>
    static List<FloatMenuOption> WarOptions(ClientState client)
    {
        var options = new List<FloatMenuOption>();
        foreach (Faction foe in ClientWars.Targets(client))
        {
            string label = "PhobosRadioClients_DeclareWarOn".Translate(foe.Name.Named("FOE")).Resolve();
            options.Add(ClientWars.OrderRefusal(client, foe) is { } no
                ? new FloatMenuOption(label + " (" + no + ")", null)
                : new FloatMenuOption(label, () => Order(client, new ClientOrder { kind = ClientOrder.War, to = foe })));
        }
        if (options.Count == 0) options.Add(new FloatMenuOption("PhobosRadioClients_DeclareWarNone".Translate().Resolve(), null));
        return options;
    }

    /// <summary>A share of what it will still give, in round sums, each to collect or to be brought.</summary>
    static List<FloatMenuOption> GoodsOptions(ClientState client, double left)
    {
        var options = new List<FloatMenuOption>();
        foreach (double share in new[] { 0.25, 0.5, 1.0 })
        {
            double worth = share >= 1.0 ? System.Math.Floor(left) : System.Math.Max(1.0, System.Math.Round(left * share / 10.0) * 10.0);
            if (worth < 1.0 || options.Exists(o => o.Label.StartsWith(worth.ToString("0") + " "))) continue;
            string sum = worth.ToString("0");
            options.Add(new FloatMenuOption("PhobosRadioClients_GoodsCollect".Translate(sum.Named("SILVER")).Resolve(), () => Order(client, new ClientOrder { kind = ClientOrder.Ask, goods = worth, bring = false })));
            options.Add(new FloatMenuOption("PhobosRadioClients_GoodsBring".Translate(sum.Named("SILVER")).Resolve(), () => Order(client, new ClientOrder { kind = ClientOrder.Ask, goods = worth, bring = true })));
        }
        return options;
    }

    /// <summary>One to as many as it will lend (five at most to a menu), each to collect or to be brought.</summary>
    static List<FloatMenuOption> PeopleOptions(ClientState client, int lendable)
    {
        var options = new List<FloatMenuOption>();
        for (int count = 1; count <= Mathf.Min(5, lendable); count++)
        {
            int n = count;
            options.Add(new FloatMenuOption("PhobosRadioClients_PeopleCollect".Translate(n.Named("COUNT")).Resolve(), () => Order(client, new ClientOrder { kind = ClientOrder.Ask, people = n, bring = false })));
            options.Add(new FloatMenuOption("PhobosRadioClients_PeopleBring".Translate(n.Named("COUNT")).Resolve(), () => Order(client, new ClientOrder { kind = ClientOrder.Ask, people = n, bring = true })));
        }
        return options;
    }
}
