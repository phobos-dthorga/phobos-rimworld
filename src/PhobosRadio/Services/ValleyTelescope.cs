using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using Phobos.Framework.Items;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One of the four things a valley's telescope is built by: what it takes and how long.</summary>
public class ValleyStage
{
    [MustTranslate] public string label = "";
    public List<ThingDefCountClass> cost = new();
    /// <summary>Its work, in days of one person of middling skill at building.</summary>
    public float personDays = 24f;
    /// <summary>The picture of the valley while this is being built.</summary>
    public string picture = "";
}

/// <summary>A valley telescope's figures, from its Def (Radio 0.193.0; docs/development/radio-huge-telescopes.md). All authored.</summary>
public class PhobosValleyExtension : PhobosRelayPostExtension
{
    public TelescopeFigures figures = new() { litMetres = 200f, reachDegrees = 40f, topMHz = 3100f, radarWatts = 1000000f, radarSeen = 960f };
    public List<ValleyStage> stages = new();
    public string finishedPicture = "";
    public ResearchProjectDef? research;
    /// <summary>Words in the name of a landmark that is a hollow already: the first stage's digging is done by nature.</summary>
    public List<string> hollows = new() { "Basin", "Hollow" };
    /// <summary>The defNames of outposts whose people work its tapes out, and how near one must be, in tiles (Radio 0.195.0).</summary>
    public List<string> astronomers = new() { "Outpost_Science" };
    public float astronomerTiles = 12f;
    /// <summary>The radio its dish sends a bounce with: a ThingDef with a radio comp, never on a map.</summary>
    public ThingDef? bounceRadio;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (string error in figures.ConfigErrors()) yield return error;
        if (stages.Count == 0) yield return "a valley telescope needs stages";
        if (stages.Exists(stage => stage.personDays <= 0f)) yield return "a stage of a valley telescope needs personDays above 0";
    }
}

/// <summary>How far a valley has come: what stays in the ground whoever leaves.</summary>
public sealed class ValleyWorks : IExposable
{
    /// <summary>How many stages stand.</summary>
    public int done;
    /// <summary>The share of the next one that is worked, and whether its materials are in it.</summary>
    public float worked;
    public bool paid;

    public void ExposeData()
    {
        Scribe_Values.Look(ref done, "PhobosValleyDone");
        Scribe_Values.Look(ref worked, "PhobosValleyWorked");
        Scribe_Values.Look(ref paid, "PhobosValleyPaid");
    }
}

/// <summary>
/// A whole valley as a telescope (Radio 0.193.0; docs/development/radio-huge-telescopes.md): a place on the world map where people live, founded and kept as a relay post is, and built in four
/// stages from what caravans bring. When its people leave, what stands waits for the next (<see cref="WorldObject_PhobosLeftValley"/>). Its tapes come home as data where a radio link reaches, or
/// with a caravan.
/// <para>Cost: once a game hour, one walk over its people and, while it lacks something, its stores.</para>
/// </summary>
public class Outpost_PhobosValley : Outpost_PhobosRelayPost, ITelescope
{
    static readonly CachedTexture TakeIcon = new("Phobos/Radio/UI/TelescopeTape");
    static readonly PhobosValleyExtension ValleyDefaults = new();

    ValleyWorks works = new();
    TelescopeState state = new();
    int nextHour;
    /// <summary>What the stage in hand still wants, in words, or null. Worked out each hour.</summary>
    string? lacks;

    public PhobosValleyExtension Valley => Ext as PhobosValleyExtension ?? ValleyDefaults;
    public ValleyWorks Works => works;
    public bool Finished => works.done >= Valley.stages.Count;
    public ValleyStage? Stage => Finished ? null : Valley.stages[works.done];
    public string? Lacks => lacks;

    TelescopeFigures ITelescope.Figures => Valley.figures;
    public TelescopeState State => state;
    public string TelescopeLabel => LabelCap;
    public PlanetTile TelescopeTile => Tile;
    Map? ITelescope.TelescopeMap => null;
    public GlobalTargetInfo Where => this;
    public double NoiseDbm => double.NegativeInfinity;
    public bool KeepsTapes => TelescopeAstronomers.Of(this) != null;

    public string? Stopped => !Finished ? BuildingText() : !Manned ? "PhobosRadioTelescope_ValleyUnmanned".Translate().Resolve() : null;

    static readonly TickCache<Outpost_PhobosValley, MapParent?> homes = new(GenDate.TicksPerHour, 16);

    /// <summary>The home its radio reaches with data now, the fastest of several; its own choice of home first.</summary>
    public MapParent? TapesGoTo => Manned ? homes.Get(this, static valley =>
    {
        MapParent? best = null;
        double fastest = 0;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || map.IsPocketMap) continue;
            double speed = DataWays.SpeedBetween(valley, map.Parent);
            if (speed <= 0 || best != null && (best.Map == valley.deliveryMap || speed <= fastest && map != valley.deliveryMap)) continue;
            (best, fastest) = (map.Parent, speed);
        }
        return best;
    }) : null;

    // ---- Where one may be ----

    /// <summary>Asked by the "create outpost" window, by name.</summary>
    public static string? CanSpawnOnWith(PlanetTile tile, List<Pawn> pawns)
    {
        if (Def is not { } def || def.GetModExtension<PhobosValleyExtension>() is not { } valley) return null;
        if (valley.research is { IsFinished: false } research) return "PhobosRadioTelescope_ValleyResearch".Translate(research.LabelCap.Named("PROJECT"));
        if (!WorldPlaces.OnSurface(tile) || LeftAt(tile) == null && NaturalHollow(tile, valley) == null && Find.WorldGrid[tile].hilliness is not (Hilliness.LargeHills or Hilliness.Mountainous))
            return "PhobosRadioTelescope_ValleyHills".Translate();
        return null;
    }

    /// <summary>What each stage will take, for the tip of the "create outpost" window (<see cref="Patch_Outposts_ValleyNeeds"/>).</summary>
    internal static string Needs(PlanetTile tile, PhobosValleyExtension valley)
    {
        var text = new StringBuilder("PhobosRadioTelescope_ValleyNeeds".Translate().Resolve());
        foreach (ValleyStage stage in valley.stages) text.Append('\n').Append(stage.label.CapitalizeFirst()).Append(": ").Append(CostText(stage));
        if (NaturalHollow(tile, valley) is { } hollow) text.Append("\n\n").Append("PhobosRadioTelescope_ValleyNatural".Translate(hollow.Named("PLACE")).Resolve());
        return text.ToString();
    }

    static WorldObjectDef? Def => DefDatabase<WorldObjectDef>.GetNamedSilentFail("PhobosRadio_ValleyTelescope");

    /// <summary>The name of a landmark at a tile that is a hollow already, or null.</summary>
    static string? NaturalHollow(PlanetTile tile, PhobosValleyExtension valley) =>
        ModsConfig.OdysseyActive && Find.World.landmarks?[tile] is { def: { } def } landmark && valley.hollows.Exists(word => def.defName.Contains(word)) ? landmark.name ?? def.label : null;

    static WorldObject_PhobosLeftValley? LeftAt(PlanetTile tile) => Find.WorldObjects.ObjectsAt(tile).OfType<WorldObject_PhobosLeftValley>().FirstOrDefault();

    public static string CostText(ValleyStage stage) => stage.cost.Select(static cost => cost.count + " " + LabelOf(cost.thingDef)).ToCommaList();

    // ---- Its life ----

    public override void PostAdd()
    {
        base.PostAdd();
        // Its camp comes with a radio that can send data, so its tapes have a way home from the first day.
        FitDataRelay();
        if (LeftAt(Tile) is { } left)
        {
            (works, state, Name) = (left.works, left.state, left.name.NullOrEmpty() ? Name : left.name);
            left.Destroy();
        }
        else if (NaturalHollow(Tile, Valley) != null) works.done = Mathf.Min(1, Valley.stages.Count);
        if (Seen.Wants("radio.telescope-valley", null, "founded")) Seen.Note("radio.telescope-valley", null, Name + ", stage " + works.done, "founded");
    }

    public override void SpawnSetup()
    {
        base.SpawnSetup();
        Telescopes.Add(this);
    }

    public override void PostRemove()
    {
        base.PostRemove();
        Telescopes.Remove(this);
        if (works is { done: 0, paid: false } || !Tile.Valid || DefDatabase<WorldObjectDef>.GetNamedSilentFail("PhobosRadio_LeftValley") is not { } def) return;
        // Nobody can carry a valley away: what stands waits here.
        if (WorldObjectMaker.MakeWorldObject(def) is not WorldObject_PhobosLeftValley left) return;
        (left.works, left.state, left.name, left.Tile) = (works, state, Name ?? "", Tile);
        left.SetFaction(Faction.OfPlayer);
        Find.WorldObjects.Add(left);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref works, "PhobosValleyWorks");
        Scribe_Deep.Look(ref state, "PhobosTelescope");
        Scribe_Values.Look(ref nextHour, "PhobosValleyNextHour");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        works ??= new ValleyWorks();
        state ??= new TelescopeState();
    }

    public override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        if (Destroyed || Finished || Find.TickManager.TicksGame < nextHour) return;
        nextHour = Find.TickManager.TicksGame + GenDate.TicksPerHour;
        Build(1f / GenDate.HoursPerDay);
    }

    /// <summary>Its people build for some days. With something missing they wait for the caravan that brings it.</summary>
    internal void Build(float days)
    {
        if (Stage is not { } stage || Packing || HasMap) return;
        if (!works.paid && !Pay(stage)) return;
        float people = 0f;
        foreach (Pawn pawn in AllPawns)
            if (pawn is { Dead: false, Downed: false, skills: not null } && pawn.RaceProps.Humanlike && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Construction))
                people += 0.4f + 0.075f * pawn.skills.GetSkill(SkillDefOf.Construction).Level;
        works.worked += people * days / stage.personDays;
        if (works.worked < 1f) return;
        (works.done, works.worked, works.paid) = (works.done + 1, 0f, false);
        Find.LetterStack.ReceiveLetter((Finished ? "PhobosRadioTelescope_ValleyDoneLabel" : "PhobosRadioTelescope_ValleyStageDoneLabel").Translate(LabelCap.Named("VALLEY")),
            (Finished ? "PhobosRadioTelescope_ValleyDone" : "PhobosRadioTelescope_ValleyStageDone").Translate(LabelCap.Named("VALLEY"), stage.label.Named("STAGE"),
            (Stage?.label ?? "").Named("NEXT"), (Stage is { } next ? CostText(next) : "").Named("COST")), LetterDefOf.PositiveEvent, this);
        if (Finished) TelescopeTales.Feat("Valley");
        if (Seen.Wants("radio.telescope-valley", null, Finished ? "finished" : "stage")) Seen.Note("radio.telescope-valley", null, stage.label, Finished ? "finished" : "stage");
    }

    IEnumerable<Thing> Goods(ThingDef wanted) => Things.Where(thing => Takes(wanted, thing.def));

    /// <summary>Any stone's blocks do for blocks.</summary>
    static bool Takes(ThingDef wanted, ThingDef has) => wanted == has || wanted == ThingDefOf.BlocksGranite && has.thingCategories?.Contains(ThingCategoryDefOf.StoneBlocks) == true;

    bool Pay(ValleyStage stage)
    {
        var missing = new List<string>();
        foreach (ThingDefCountClass cost in stage.cost)
            if (cost.count - Stacks.Count(Goods(cost.thingDef)) is > 0 and int more) missing.Add(more + " " + LabelOf(cost.thingDef));
        lacks = missing.Count == 0 ? null : missing.ToCommaList();
        if (lacks != null) return false;
        foreach (ThingDefCountClass cost in stage.cost)
            Stacks.Spend(Goods(cost.thingDef), cost.count);
        foreach (Thing gone in Things.Where(static thing => thing.Destroyed).ToList()) TakeItem(gone);
        return works.paid = true;
    }

    static string LabelOf(ThingDef def) => def == ThingDefOf.BlocksGranite ? "PhobosRadioTelescope_StoneBlocks".Translate().Resolve() : def.label;

    string BuildingText()
    {
        if (Stage is not { } stage) return "";
        NamedArgument label = stage.label.Named("STAGE"), number = (works.done + 1).Named("NUMBER"), all = Valley.stages.Count.Named("ALL");
        return !works.paid && lacks != null ? "PhobosRadioTelescope_ValleyLacks".Translate(label, number, all, lacks.Named("MISSING")).Resolve()
            : "PhobosRadioTelescope_ValleyBuilding".Translate(label, number, all, works.worked.ToStringPercent().Named("DONE")).Resolve();
    }

    // ---- What the player reads and presses ----

    public override string ProductionString()
    {
        string text = Telescopes.Doing(this);
        if (Telescopes.TapesText(this) is { } tapes) text += "\n" + tapes;
        if (TelescopeAstronomers.Of(this) is { } near) text += "\n" + "PhobosRadioTelescope_ValleyAstronomers".Translate(near.LabelCap.Named("OUTPOST")).Resolve();
        else if (Finished && Manned)
            text += "\n" + (TapesGoTo is { } home ? "PhobosRadioTelescope_ValleyLinked".Translate(home.LabelCap.Named("HOME")) : "PhobosRadioTelescope_ValleyNoLink".Translate()).Resolve();
        if (state.radar && Stopped == null) text += "\n" + "PhobosRadioTelescope_RadarWatches".Translate(SkyRocks.WarningText(this).Named("TIME")).Resolve();
        if (TelescopeSenders.Text(this) is { } senders) text += "\n" + senders;
        return text + "\n" + base.ProductionString();
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        yield return CompTelescope.OpenButton(this);
        // Radio 0.248.1: before it is finished, greyed out, saying so (phobos-modkit rules/designs.md, "What is possible stays in view").
        Command_Toggle radar = CompTelescope.RadarButton(this, 0f);
        if (!Finished) radar.Disable("PhobosRadioTelescope_RadarNotFinished".Translate().Resolve());
        yield return radar;
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (!DebugSettings.ShowDevGizmos) yield break;
        if (!Finished)
        {
            yield return new Command_Action
            {
                defaultLabel = "DEV: Finish this stage",
                action = () =>
                {
                    works.paid = true;
                    works.worked = 1f;
                    Build(0f);
                },
            };
            yield break;
        }
        foreach (Gizmo gizmo in Debug.TelescopeActions.Gizmos(this)) yield return gizmo;
    }

    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        foreach (Gizmo gizmo in base.GetCaravanGizmos(caravan)) yield return gizmo;
        if (state.kept.Count == 0 || DefDatabase<ThingDef>.GetNamedSilentFail("PhobosRadio_TapeCase") is not { } box) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosRadioTelescope_TakeTapes".Translate(state.kept.Count.Named("COUNT")),
            defaultDesc = "PhobosRadioTelescope_TakeTapesDesc".Translate(),
            icon = TakeIcon.Texture,
            action = () =>
            {
                Thing made = ThingMaker.MakeThing(box);
                if (made.TryGetComp<CompTapeCase>() is not { } tapes) return;
                tapes.tapes.AddRange(state.kept);
                state.kept.Clear();
                CaravanInventoryUtility.GiveThing(caravan, made);
                if (Seen.Wants("radio.telescope-valley", null, "carried")) Seen.Note("radio.telescope-valley", null, tapes.tapes.Count + " tapes", "carried");
            },
        };
    }

    // ---- The voice round the planet ----

    RadioEndpoint? bounce;

    /// <summary>Its dish as an end a bounce can start from (HT12): the same weak signals, with a thousand times the dish. Null until it is built, manned and linked with that home.</summary>
    public RelayNode? BounceEnd(Map home)
    {
        if (Stopped != null || TapesGoTo != home.Parent || Valley.bounceRadio is not { } set) return null;
        if (bounce == null && SettlementRadios.EndFor(set) is { } plain)
        {
            float gain = TelescopeRulesDef.Current.valleyBounceDbi;
            bounce = new RadioEndpoint(plain.Thing, IntVec3.Zero, plain.Thing.TryGetComp<CompRadio>()!, plain.Bands.ToList(), plain.AntennaHeightMetres, gain, new List<FeedSegment>(), LabelCap)
            {
                GainByBand = plain.Bands.ToDictionary(static band => band, _ => gain), SkyShape = SkyShape.Even, Circular = true, LooksUp = true,
            };
        }
        return bounce == null ? null : new RelayNode(bounce, Tile, LabelCap, this, SiteMetres: RelayNode.SiteOf(Tile));
    }

    /// <summary>Every valley that could start a bounce for a home.</summary>
    public static IEnumerable<RelayNode> BounceEnds(Map home)
    {
        foreach (ITelescope telescope in Telescopes.All)
            if (telescope is Outpost_PhobosValley valley && valley.BounceEnd(home) is { } end) yield return end;
    }
}

/// <summary>
/// The "create outpost" window's tip for a valley telescope also says what each stage takes (Radio 0.193.0). Vanilla Expanded Framework asks an outpost's class for such a text only when the outpost
/// has no OutpostExtension, and every outpost has one, so there is no other way in. A postfix: it adds lines for our own extension and touches no other outpost.
/// </summary>
[HarmonyPatch(typeof(Outposts.Utils), nameof(Outposts.Utils.RequirementsStringBase))]
internal static class Patch_Outposts_ValleyNeeds
{
    static void Postfix(Outposts.OutpostExtension ext, PlanetTile tileIdx, ref string __result)
    {
        if (ext is PhobosValleyExtension valley) __result = __result.TrimEndNewlines() + "\n\n" + Outpost_PhobosValley.Needs(tileIdx, valley);
    }
}

/// <summary>A valley its people have left: what they built stands, and the next to found one here go on with it.</summary>
public class WorldObject_PhobosLeftValley : WorldObject
{
    internal ValleyWorks works = new();
    internal TelescopeState state = new();
    internal string name = "";

    public override string Label => name.NullOrEmpty() ? base.Label : "PhobosRadioTelescope_LeftValley".Translate(name.Named("VALLEY"));

    public override string GetInspectString()
    {
        int stages = DefDatabase<WorldObjectDef>.GetNamedSilentFail("PhobosRadio_ValleyTelescope")?.GetModExtension<PhobosValleyExtension>()?.stages.Count ?? 4;
        string text = "PhobosRadioTelescope_LeftStands".Translate(works.done.Named("DONE"), stages.Named("ALL")).Resolve();
        return base.GetInspectString() is { Length: > 0 } line ? line + "\n" + text : text;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref works, "PhobosValleyWorks");
        Scribe_Deep.Look(ref state, "PhobosTelescope");
        Scribe_Values.Look(ref name, "PhobosValleyName", "");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        works ??= new ValleyWorks();
        state ??= new TelescopeState();
    }
}

/// <summary>An item that carries a telescope's full tapes, and unpacks itself at any home of the colony's. It needs tickerType Rare.</summary>
public class CompProperties_TapeCase : CompProperties
{
    public CompProperties_TapeCase() => compClass = typeof(CompTapeCase);
}

/// <summary>A case of full tapes on its way home from the valley. Unpacked at any home of the colony's, they wait there to be worked out.</summary>
public class CompTapeCase : ThingComp
{
    internal List<SkyTape> tapes = new();

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (!parent.Spawned || !parent.Map.IsPlayerHome) return;
        Telescopes.Unpack(tapes, parent.Map.Parent, parent);
        tapes = new List<SkyTape>();
        parent.Destroy();
    }

    public override string CompInspectStringExtra() => "PhobosRadioTelescope_InCase".Translate(tapes.Count.Named("COUNT")).Resolve();

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref tapes, "PhobosCaseTapes", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        tapes ??= new List<SkyTape>();
        tapes.RemoveAll(tape => tape == null);
    }
}
