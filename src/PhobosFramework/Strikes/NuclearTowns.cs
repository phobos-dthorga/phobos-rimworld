using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Health;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Strikes;

/// <summary>
/// What a nuclear warhead of ours does to a town with no map open (Framework 0.765.0; docs/development/strategic-submarine-tubes.md, TB9d; the
/// owner's card tb-nuclear-town: "Provide each of the three as a setting for the player to customize"). A setting, from the settings window and the
/// setup wizard.
/// </summary>
public enum NuclearTownEnd
{
    /// <summary>The town stands, with heavy losses on its record by sums (the default, as built in Framework 0.757.0).</summary>
    HeavyLosses,
    /// <summary>The town is gone and its faction loses it, as InterRim Ballistic Missile's strategic warheads do.</summary>
    Destroyed,
    /// <summary>The town is gone, and a ruin stays on the world map with its wreckage and fallout, for a caravan to salvage at a cost.</summary>
    Ruin,
}

[DefOf]
public static class NuclearTownDefOf
{
    public static WorldObjectDef PhobosNuclear_Ruin = null!;
    public static SitePartDef PhobosNuclear_RuinPart = null!;

    static NuclearTownDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(NuclearTownDefOf));
}

/// <summary>A town's end, when the setting says it does not stand: the game's own ways with a lost town, as its defeat of a town does.</summary>
public static class NuclearTowns
{
    /// <summary>What the game gives in goodwill with each faction hostile to a town's owners when the player destroys it
    /// (SettlementDefeatUtility.CheckDefeated, read 17 Dec 2026), and InterRim Ballistic Missile's strike gives too.</summary>
    public const int GoodwillForDestroyedEnemyBase = 20;

    /// <summary>
    /// Takes <paramref name="town"/> off the world map, its faction defeated if it was their last, and, where <paramref name="ours"/>, the
    /// goodwill the game gives for a destroyed enemy town. With <paramref name="ruin"/>, a ruin of it takes its place. Gives the words for the letter.
    /// </summary>
    public static TaggedString End(Settlement town, bool ours, bool ruin, ThingDef? weapon, string label)
    {
        Faction? faction = town.Faction;
        PlanetTile tile = town.Tile;
        string name = town.LabelCap;
        var text = new StringBuilder();
        if (faction is { IsPlayer: false } && !Find.WorldObjects.Settlements.Any(s => s != town && s.Faction == faction))
        {
            faction.defeated = true;
            text.Append("\n\n").Append("LetterFactionBaseDefeated_FactionDestroyed".Translate(faction.Name).Resolve());
        }
        if (ours && faction is { IsPlayer: false })
        {
            foreach (Faction other in Find.FactionManager.AllFactions)
            {
                if (other.Hidden || other.IsPlayer || other == faction || !other.HostileTo(faction)) continue;
                FactionRelationKind before = other.PlayerRelationKind;
                Faction.OfPlayer.TryAffectGoodwillWith(other, GoodwillForDestroyedEnemyBase, canSendMessage: false, canSendHostilityLetter: false,
                    HistoryEventDefOf.DestroyedEnemyBase);
                text.Append("\n\n").Append("RelationsWith".Translate(other.Name).Resolve()).Append(": ").Append(GoodwillForDestroyedEnemyBase.ToStringWithSign());
                other.TryAppendRelationKindChangedInfo(text, before, other.PlayerRelationKind);
            }
        }
        town.Destroy();
        if (ruin) MakeRuin(tile, name, faction, weapon, label);
        FrameworkMod.Logger.Info($"{name} ({faction?.Name ?? "nobody's"}) was destroyed by a nuclear warhead ({label})" + (ruin ? "; its ruin stays." : "."));
        if (Seen.Wants("framework.nuclear-town", null, ruin ? "ruin" : "destroyed"))
            Seen.Note("framework.nuclear-town", null, name, ruin ? "ruin" : "destroyed");
        return text.ToString();
    }

    static void MakeRuin(PlanetTile tile, string town, Faction? faction, ThingDef? weapon, string label)
    {
        var site = (WorldObject_PhobosNuclearRuin)SiteMaker.MakeSite(NuclearTownDefOf.PhobosNuclear_RuinPart, tile, null, ifHostileThenMustRemainHostile: false,
            worldObjectDef: NuclearTownDefOf.PhobosNuclear_Ruin);
        site.Set(town, faction, weapon, label);
        Find.WorldObjects.Add(site);
    }
}

/// <summary>
/// What is left of a town a nuclear warhead struck (Framework 0.765.0): its wreckage, what can still be salvaged, and its fallout, as old as the
/// strike and weaker by the 7:10 rule the longer a caravan waits. It goes once a caravan has been and left, as the game's own sites do.
/// </summary>
public sealed class WorldObject_PhobosNuclearRuin : Site
{
    string town = "";
    Faction? owners;
    ThingDef? weapon;
    string label = "";
    int struckTick;

    public string Town => town;
    public ThingDef? Weapon => weapon;
    public string Source => label;
    public int StruckTick => struckTick;

    internal void Set(string town, Faction? owners, ThingDef? weapon, string label)
    {
        this.town = town;
        this.owners = owners;
        this.weapon = weapon;
        this.label = label;
        struckTick = Find.TickManager.TicksGame;
        customLabel = "PhobosNuclear_RuinLabel".Translate(town.Named("TOWN"));
    }

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        string more = "PhobosNuclear_RuinInspect".Translate(town.Named("TOWN"), (owners?.Name ?? "").Named("FACTION"),
            (Find.TickManager.TicksGame - struckTick).ToStringTicksToPeriod().Named("AGO"));
        return text.NullOrEmpty() ? more : text + "\n" + more;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref town, "PhobosRuin_Town", "");
        Scribe_References.Look(ref owners, "PhobosRuin_Owners");
        Scribe_Defs.Look(ref weapon, "PhobosRuin_Weapon");
        Scribe_Values.Look(ref label, "PhobosRuin_Source", "");
        Scribe_Values.Look(ref struckTick, "PhobosRuin_StruckTick");
    }
}

public sealed class SitePartWorker_PhobosNuclearRuin : SitePartWorker
{
    public override string GetArrivedLetterPart(Map map, out LetterDef preferredLetterDef, out LookTargets lookTargets)
    {
        base.GetArrivedLetterPart(map, out preferredLetterDef, out lookTargets);
        if (map.Parent is not WorldObject_PhobosNuclearRuin ruin) return def.arrivedLetter;
        bool fallout = map.GetComponent<MapComponent_PhobosFallout>() is { Active: true };
        return "PhobosNuclear_RuinArrived".Translate(ruin.Town.Named("TOWN"), (Find.TickManager.TicksGame - ruin.StruckTick).ToStringTicksToPeriod().Named("AGO"))
            + "\n\n" + (fallout ? "PhobosNuclear_RuinFallout" : "PhobosNuclear_RuinNoFallout").Translate();
    }
}

/// <summary>
/// The strike's marks on the ruin's map, after the game's ruins are laid (its own GenStep_ScatterRuinsSimple, linked to the site in XML): plants
/// dead and ash within the blast zone, what stands broken, slag and what can still be salvaged near the middle, and the strike's fallout at its age.
/// Figures are authored.
/// </summary>
public class GenStep_PhobosNuclearRuin : GenStep
{
    /// <summary>What can be salvaged, as piles near the middle (authored).</summary>
    static readonly (ThingDef Def, IntRange Count)[] Salvage =
    {
        (ThingDefOf.Steel, new IntRange(150, 300)),
        (ThingDefOf.ComponentIndustrial, new IntRange(4, 10)),
        (ThingDefOf.Plasteel, new IntRange(10, 40)),
    };

    static readonly IntRange SlagChunks = new(12, 24);
    static readonly FloatRange StandingHitPoints = new(0.2f, 0.7f);

    public override int SeedPart => 735518220;

    public override void Generate(Map map, GenStepParams parms)
    {
        if (map.Parent is not WorldObject_PhobosNuclearRuin ruin) return;
        PhobosNuclearBlast blast = PhobosNuclearBlast.Of(ruin.Weapon) ?? new PhobosNuclearBlast();
        PhobosNuclearStrikeRulesDef rules = PhobosNuclearStrikeRulesDef.Rules;
        IntVec3 centre = map.Center;
        foreach (IntVec3 cell in map.AllCells)
        {
            float distance = (cell - centre).LengthHorizontal;
            if (distance > blast.reach) continue;
            if (cell.GetPlant(map) is { } plant) plant.Destroy();
            if (distance <= blast.fireballRadius || (distance <= blast.blastRadius && Rand.Chance(rules.blastAshChance)))
                FilthMaker.TryMakeFilth(cell, map, ThingDefOf.Filth_Ash);
        }
        foreach (Building building in map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial).OfType<Building>().ToList())
            if (building.def.useHitPoints && (building.Position - centre).LengthHorizontal <= blast.reach)
                building.HitPoints = System.Math.Max(1, (int)(building.MaxHitPoints * StandingHitPoints.RandomInRange));
        for (int i = SlagChunks.RandomInRange; i > 0; i--) Place(map, centre, ThingMaker.MakeThing(ThingDefOf.ChunkSlagSteel), blast.blastRadius);
        foreach ((ThingDef def, IntRange count) in Salvage)
        {
            Thing pile = ThingMaker.MakeThing(def);
            pile.stackCount = count.RandomInRange;
            Place(map, centre, pile, blast.fireballRadius * 2f);
        }
        NuclearStrikeOptions options = NuclearStrikes.Options();
        bool fallout = options.fallout && options.radiation && blast.fallout && WorldPlaces.OnSurface(map.Tile)
            && FalloutFields.LaySince(map, rules.falloutGraysPerHour, centre, rules.falloutPattern, blast.fireballRadius, ruin.Source, ruin.StruckTick);
        FrameworkMod.Logger.Info($"The ruin of {ruin.Town} was made: struck {(Find.TickManager.TicksGame - ruin.StruckTick).ToStringTicksToPeriod()} ago, "
            + $"fallout {(fallout ? "laid" : "none")}.");
        if (Seen.Wants("framework.nuclear-ruin-map", null))
            Seen.Note("framework.nuclear-ruin-map", null, ruin.Town + (fallout ? ", fallout laid" : ", no fallout"), null,
                new[] { new KeyValuePair<string, double>("days", (Find.TickManager.TicksGame - ruin.StruckTick) / (double)GenDate.TicksPerDay) });
    }

    static void Place(Map map, IntVec3 centre, Thing thing, float radius)
    {
        if (!CellFinder.TryFindRandomCellNear(centre, map, (int)radius, c => c.Standable(map) && c.GetFirstItem(map) == null, out IntVec3 cell)) cell = centre;
        GenPlace.TryPlaceThing(thing, cell, map, ThingPlaceMode.Near);
    }
}
