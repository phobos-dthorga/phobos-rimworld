using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using System.Linq;
using Phobos.Framework.Kit;
using RimWorld;
using RimWorld.QuestGen;
using RimWorld.Planet;
using Verse;
using Phobos.Framework.Trade;

namespace Phobos.Radio.Services;

/// <summary>
/// Listening to the region (Radio 0.131.0; docs/development/radio-everyday-and-radar.md, RE9): whoever is listening overhears other people's business on the air. A friendly town calling its
/// friends for help becomes a request to send someone in person (the runner's request, heard by radio instead); a trader caravan setting out can be asked to call here instead, for nothing.
/// Rides on the setting for neighbours' calls.
/// <para>Since Radio 0.610.0 (docs/development/signals-intelligence-desk.md) nothing is rolled: it answers calls that were really sent and really made out, by a town something bad befell
/// (<see cref="Traffic.TrafficLedger.AskedForHelp"/>) or a party that has just left. The rules only say how many days lie between two such letters at the least.</para>
/// <para>Cost: a few comparisons for a call heard as it was sent.</para>
/// </summary>
public static class RadioRegion
{
    /// <summary>A party still counts as setting out for this long after it left.</summary>
    const int SetOutTicks = 6 * GenDate.TicksPerHour;

    /// <summary>A call in clear was understood as it came in: if it is one that can be answered, a letter asks.</summary>
    internal static void Overheard(Traffic.HeardCall call, Pawn listener, MapParent home)
    {
        bool help = call.Kind == Traffic.TrafficDefOf.PhobosTraffic_CallsForHelp, leaves = call.Kind == Traffic.TrafficDefOf.PhobosTraffic_PartyOnTheRoad;
        if (!help && !leaves || !RadioNeighbours.On || home.Map is not { } map || Traffic.GameComponent_PhobosIntercepts.Current is not { } store) return;
        int now = Find.TickManager.TicksGame;
        if (store.regionTick > 0 && now - store.regionTick < RadioRulesDef.Current.regionListenLeastDays * GenDate.TicksPerDay) return;
        bool told = help ? Help(Traffic.TrafficLedger.TownOf(call.sender), map, listener) : Leaves(Traffic.TrafficLedger.TripOf(call.sender), map, listener);
        if (!told) return;
        store.regionTick = now;
        if (Seen.Wants("radio.region-really-heard", listener, help ? "help" : "trader"))
            Seen.Note("radio.region-really-heard", listener, call.senderName, help ? "help" : "trader", new[] { new KeyValuePair<string, double>("hoursOld", (now - call.tick) / (double)GenDate.TicksPerHour) });
    }

    static bool Help(Settlement? town, Map map, Pawn listener)
    {
        if (town?.Faction is not { } faction || !WordOfMouth.Friendly(faction) || RadioRunners.WaitingFor(faction)) return false;
        RadioRulesDef rules = RadioRulesDef.Current;
        if (RadioRunners.BestSkill(map, rules.neighbourMinSkill) is not { } skill) return false;
        // What befell it, in the words its past keeps it by.
        string? what = TownRadios.HeldOf(town)?.past?.FindLast(static each => each.def.time == TownEventTime.InPlay)?.def.label;
        AskHelp(faction, town, skill, listener, what);
        return true;
    }

    static void AskHelp(Faction faction, Settlement town, SkillDef skill, Pawn listener, string? what)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        var letter = (ChoiceLetter_PhobosRunner)LetterMaker.MakeLetter(WordOfMouthDefOf.PhobosRadio_RunnerRequest);
        letter.SetOverheard(faction, town, skill, rules.neighbourMinSkill, Find.TickManager.TicksGame + rules.neighbourExpiryTicks, listener, what);
        Find.LetterStack.ReceiveLetter(letter);
        Note(listener, faction, "help");
    }

    static bool Leaves(WorldObject_PhobosRoadTraveller? party, Map map, Pawn listener)
    {
        if (party is not { from: { Destroyed: false } town, Faction: { } faction } || Find.TickManager.TicksGame - party.creationGameTicks > SetOutTicks || !WordOfMouth.Friendly(faction)) return false;
        if (CaravanKinds.Pick(faction, static k => k.requestable) is not { } kind) return false;
        AskToCall(faction, town, kind, map, listener);
        return true;
    }

    static void AskToCall(Faction faction, Settlement town, TraderKindDef kind, Map map, Pawn listener)
    {
        var divert = (ChoiceLetter_PhobosDivertTrader)LetterMaker.MakeLetter(RadioRegionDefOf.PhobosRadio_DivertTrader);
        divert.Set(faction, town, kind, map, listener, Find.TickManager.TicksGame + RadioRulesDef.Current.neighbourExpiryTicks);
        Find.LetterStack.ReceiveLetter(divert);
        Note(listener, faction, "trader");
    }

    /// <summary>For the dev action alone: overhears something now that nobody sent, on a home map where someone listens. Why not, or null when something was heard.</summary>
    public static string? Pretend()
    {
        foreach (Map map in Find.Maps.Where(m => WorldPlaces.PlayersPlace(m) && RadioNet.For(m).Stations.Count > 0).InRandomOrder())
        {
            if (RadioWatch.Reaches(map) is not { } listener) continue;
            IReadOnlyList<FactionDoctorLink> reach = RadioDiplomacy.InReach(map);
            var helps = reach.Where(link => WordOfMouth.Friendly(link.Faction) && !RadioRunners.WaitingFor(link.Faction)).ToList();
            var traders = reach.Where(link => !link.Faction.HostileTo(Faction.OfPlayer) && link.Faction.def.caravanTraderKinds.Any(kind => kind.requestable)).ToList();
            SkillDef? skill = RadioRunners.BestSkill(map, RadioRulesDef.Current.neighbourMinSkill);
            bool help = helps.Count > 0 && skill != null;
            if (!help && traders.Count == 0) continue;
            if (help && (traders.Count == 0 || Rand.Bool))
            {
                FactionDoctorLink link = helps.RandomElement();
                AskHelp(link.Faction, link.Settlement, skill!, listener, null);
                return null;
            }
            FactionDoctorLink trader = traders.RandomElement();
            AskToCall(trader.Faction, trader.Settlement, CaravanKinds.Pick(trader.Faction, static k => k.requestable)!, map, listener); // the list above keeps only factions with one
            return null;
        }
        return "nobody listening on a home map, or nobody in reach to overhear";
    }

    private static void Note(Pawn listener, Faction faction, string kind)
    {
        RadioLog.Add(RadioLogKind.World, "PhobosRadioRegion_Log".Translate(listener.LabelShort.Named("LISTENER"), faction.Name.Named("FACTION")).Resolve());
        if (Seen.Wants("radio.region", listener, kind)) Seen.Note("radio.region", listener, faction.Name, kind);
    }

    /// <summary>Yes to a diverted trader: it calls here instead, after the travel from its settlement, for nothing.</summary>
    public static void Divert(Faction faction, Settlement settlement, TraderKindDef kind, Map map)
    {
        int arrive = Find.TickManager.TicksGame + RadioDiplomacy.TravelTicks(settlement.Tile, map.Tile);
        (int ambush, Faction? by) = RadioDiplomacy.Ambush(map);
        GameComponent_PhobosRadioDiplomacy.Current?.Order(new RadioTraderOrder(faction, map, kind, arrive, ambush, by, settlement.LabelCap) { free = true });
        string text = "PhobosRadioRegion_Diverted".Translate(faction.Name.Named("FACTION"), settlement.LabelCap.Named("SETTLEMENT"),
            (arrive - Find.TickManager.TicksGame).ToStringTicksToPeriod().Named("TIME")).Resolve();
        Messages.Message(text, MessageTypeDefOf.PositiveEvent, historical: false);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.region-diverted", null)) Seen.Note("radio.region-diverted", null, faction.Name);
    }
}

/// <summary>A trader caravan overheard setting out (Radio 0.131.0, RE9): ask it to call here instead, or let it go.</summary>
public class ChoiceLetter_PhobosDivertTrader : ChoiceLetter_PhobosOffer
{
    private Faction? faction;
    private Settlement? settlement;
    private TraderKindDef? kind;
    private Map? map;

    public void Set(Faction trader, Settlement from, TraderKindDef traderKind, Map home, Pawn listener, int expires)
    {
        faction = trader;
        settlement = from;
        kind = traderKind;
        map = home;
        EndsAt(expires);
        relatedFaction = trader;
        lookTargets = new LookTargets(from);
        Label = "PhobosRadioRegion_TraderLabel".Translate(trader.Name.Named("FACTION"));
        Text = "PhobosRadioRegion_TraderText".Translate(listener.LabelShort.Named("LISTENER"), trader.Name.Named("FACTION"), from.LabelCap.Named("SETTLEMENT"),
            traderKind.label.Named("KIND")).Resolve();
    }

    /// <summary>The same question, when they call and offer it themselves (Radio 0.138.0, a far faction's call).</summary>
    public void SetOffered(Faction trader, Settlement from, TraderKindDef traderKind, Map home, Pawn listener, int expires)
    {
        Set(trader, from, traderKind, home, listener, expires);
        radioMode = true;
        Label = "PhobosRadioFar_TraderLabel".Translate(trader.Name.Named("FACTION"));
        Text = "PhobosRadioFar_TraderText".Translate(listener.LabelShort.Named("LISTENER"), trader.Name.Named("FACTION"), from.LabelCap.Named("SETTLEMENT"),
            WorldDistance.Text(WorldDistance.Km(home.Tile, from.Tile)).Named("KM"), traderKind.label.Named("KIND"),
            RadioDiplomacy.TravelTicks(from.Tile, home.Tile).ToStringTicksToPeriod().Named("TIME")).Resolve();
    }

    protected override bool StillOpen => faction != null && settlement != null && kind != null && map != null;

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            yield return Answer("PhobosRadioRegion_TraderYes".Translate(), () => RadioRegion.Divert(faction!, settlement!, kind!, map!),
                faction!.HostileTo(Faction.OfPlayer) || !Find.Maps.Contains(map) ? "PhobosRadioRegion_TraderGone".Translate().Resolve() : null);
            yield return Answer("PhobosRadioRegion_TraderNo".Translate());
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref faction, "PhobosRadioDivertFaction");
        Scribe_References.Look(ref settlement, "PhobosRadioDivertSettlement");
        Scribe_Defs.Look(ref kind, "PhobosRadioDivertKind");
        Scribe_References.Look(ref map, "PhobosRadioDivertMap");
        LoadOldEnd("PhobosRadioDivertExpires");
    }
}

/// <summary>
/// Found radios (Radio 0.131.0; RE14): once per map, when it is first looked at, ruins on it (walls of no faction) may hold an old hand-held,
/// battered and forbidden, by chance. Whoever of the colony first takes it up reads its last log: an item stash's place, as the game's own
/// opportunity quest.
/// <para>Cost (the record's, stated before building): once per map, one walk over its buildings of no faction; then once a game hour, a look at
/// the few old radios not yet read.</para>
/// </summary>
public static class RadioFoundRadios
{
    private static HashSet<int> looked = new();
    private static List<Thing> old = new();

    public static void Clear()
    {
        looked = new HashSet<int>();
        old = new List<Thing>();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref looked, "PhobosRadioFoundMapsLooked", LookMode.Value);
        Scribe_Collections.Look(ref old, "PhobosRadioFoundOld", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            looked ??= new HashSet<int>();
            old ??= new List<Thing>();
            old.RemoveAll(thing => thing == null);
        }
    }

    public static void Hourly()
    {
        var rules = RadioRulesDef.Current;
        foreach (Map map in Find.Maps)
        {
            if (!looked.Add(map.uniqueID)) continue;
            if (Rand.Chance(rules.foundRadioChance)) Place(map, rules);
        }
        for (int i = old.Count - 1; i >= 0; i--)
        {
            Thing radio = old[i];
            if (radio.Destroyed)
            {
                old.RemoveAt(i);
                continue;
            }
            if (HolderOf(radio) is not { IsFreeColonist: true } finder) continue;
            old.RemoveAt(i);
            ReadLastLog(finder, radio);
        }
    }

    /// <summary>An old hand-held by a wall of the map's ruins, if it has enough of them; the thing placed, or null.</summary>
    public static Thing? Place(Map map, RadioRulesDef rules)
    {
        if (rules.fieldSet is not { } def) return null;
        var walls = map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial)
            .Where(b => b.Faction == null && b.def.IsEdifice() && b.def.passability == Traversability.Impassable && b.def.building is { isNaturalRock: false }).ToList();
        if (walls.Count < rules.foundRuinsWalls) return null;
        for (int attempt = 0; attempt < 10; attempt++)
        {
            Thing wall = walls.RandomElement();
            if (!GenAdj.CellsAdjacent8Way(wall).Where(c => c.InBounds(map) && c.Standable(map) && c.GetFirstItem(map) == null).TryRandomElement(out IntVec3 cell)) continue;
            Thing radio = ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
            radio.HitPoints = (int)(radio.MaxHitPoints * rules.foundRadioHitPoints.RandomInRange);
            GenSpawn.Spawn(radio, cell, map);
            radio.SetForbidden(true, warnOnFail: false);
            old.Add(radio);
            if (Seen.Wants("radio.found-placed", radio)) Seen.Note("radio.found-placed", radio, map.Parent.LabelCap);
            return radio;
        }
        return null;
    }

    private static Pawn? HolderOf(Thing thing) => thing.ParentHolder switch
    {
        Pawn_ApparelTracker apparel => apparel.pawn,
        Pawn_InventoryTracker inventory => inventory.pawn,
        Pawn_CarryTracker carry => carry.pawn,
        _ => null,
    };

    private static void ReadLastLog(Pawn finder, Thing radio)
    {
        QuestScriptDef? script = DefDatabase<QuestScriptDef>.GetNamedSilentFail("OpportunitySite_ItemStash");
        string text = "PhobosRadioFound_Log".Translate(finder.LabelShort.Named("FINDER")).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        // Radio 0.378.1: the stash quest names "the map" in its text, so it gets the finder's home and a slate the game checks first;
        // made from threat points alone, its description read "ERR:" with [map_definite] and [itemStashContentsValue] unfilled.
        Map? home = finder.MapHeld is { IsPlayerHome: true } held ? held : Find.AnyPlayerHomeMap;
        string discovery = "PhobosRadioFound_Discovery".Translate(finder.LabelShort.Named("FINDER")).Resolve();
        var slate = new RimWorld.QuestGen.Slate();
        if (home != null)
        {
            slate.Set("points", StorytellerUtility.DefaultThreatPointsNow(home));
            slate.Set("map", home);
            slate.Set("discoveryMethod", discovery);
        }
        if (script == null || home == null || !script.CanRun(slate, home))
        {
            Messages.Message(text, new LookTargets(finder), MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
        Quest quest = QuestUtility.GenerateQuestAndMakeAvailable(script, slate);
        QuestUtility.SendLetterQuestAvailable(quest, discovery);
        if (Seen.Wants("radio.found-read", finder)) Seen.Note("radio.found-read", finder, quest.name);
    }
}

[DefOf]
public static class RadioRegionDefOf
{
    public static LetterDef PhobosRadio_DivertTrader = null!;

    static RadioRegionDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioRegionDefOf));
}
