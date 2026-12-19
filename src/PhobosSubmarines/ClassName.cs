using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Submarines;

/// <summary>
/// Her class takes the name of the colony's first boat (D'thorga Submarines 0.12.0; the owner's answer to card sh-class-name, 20 Dec 2026, "After the
/// colony's first boat"; docs/development/strategic-submarine-hull.md, "As built: her class's name"). A Def's label is fixed when the game loads, so
/// the name is saved here, one a world, and written into her two Defs' labels (hers and her sister's, and the pawn kinds Vehicle Framework made for
/// them) when a game starts or loads and whenever it changes. Every choice below is the agent's, for the owner to revise [A]:
/// <list type="bullet">
/// <item>Before any boat is named, both read as their XML says, "strategic submarine".</item>
/// <item>The class takes the first name the player gives a strategic submarine of the colony's own: her Def only, never a sister taken from
/// another faction, and a name equal to her label (the rename dialog's starting text) is no name.</item>
/// <item>While that boat is still the colony's, renaming her renames the class; taking her name away leaves the class's as it was.</item>
/// <item>Once she is lost, sunk or no longer the colony's, the class keeps her last name for good: a navy's class stays named for its first boat.</item>
/// </list>
/// Saved keys are stable: never rename them.
/// </summary>
public class WorldComponent_PhobosSubmarineClass : WorldComponent
{
    /// <summary>Her Def's name: the class's first boat is always one of hers, never her sister.</summary>
    public const string HerDefName = "PhobosSubmarines_StrategicSubmarine";
    /// <summary>Every Def that reads the class's label: hers, and her sister's, which has none of her own (card sh-sister-name).</summary>
    static readonly string[] ClassDefNames = { HerDefName, "PhobosSubmarines_SisterBoat" };
    /// <summary>Ticks between looks for a name: a rename shows within a few seconds of play, and a look is a handful of list reads.</summary>
    const int LookEvery = 250;

    /// <summary>The class's name, or null before any boat is named.</summary>
    string? className;
    /// <summary>The thing ID of the boat the class is named for, or -1; once she is gone the name stays and nothing follows.</summary>
    int leadId = -1;
    /// <summary>Whether the boat the class is named for has been lost or left the colony, so her renames no longer reach it.</summary>
    bool leadGone;

    /// <summary>Each Def's label and its pawn kind's as XML gave them, read once, so a new game or another save starts from them.</summary>
    static Dictionary<ThingDef, string>? xmlLabels;
    static Dictionary<PawnKindDef, string>? xmlKindLabels;

    public WorldComponent_PhobosSubmarineClass(World world) : base(world)
    {
    }

    /// <summary>The class's name in this world, or null before any boat is named.</summary>
    public string? ClassName => className;

    public override void FinalizeInit(bool fromLoad)
    {
        base.FinalizeInit(fromLoad);
        Apply();
    }

    public override void WorldComponentTick()
    {
        if (leadGone || Find.TickManager.TicksGame % LookEvery != 0) return;
        Look();
    }

    /// <summary>Finds the class's first boat, or the first named one while the class has no name, and follows her name.</summary>
    void Look()
    {
        ThingDef? her = DefDatabase<ThingDef>.GetNamedSilentFail(HerDefName);
        if (her == null) return;
        // A boat destroyed leaves every map and caravan, so she is never found again and her name simply stays; one seen held by another
        // faction is marked gone, so a later name of theirs never reaches the class.
        foreach (Pawn boat in Boats(her))
        {
            if (leadId >= 0 && boat.thingIDNumber != leadId) continue;
            if (leadId >= 0 && (boat.Dead || boat.Destroyed || boat.Faction != Faction.OfPlayer)) { leadGone = true; return; }
            else if (boat.Faction != Faction.OfPlayer || boat.Dead) continue;
            string? name = Usable(boat);
            if (name == null || name == className) { if (leadId >= 0) return; continue; }
            bool first = className == null;
            className = name;
            leadId = boat.thingIDNumber;
            Apply();
            Messages.Message("PhobosSubmarines_ClassNamed".Translate(boat.LabelShort.Named("VEHICLE"), ClassLabel(name).Named("LABEL")), boat,
                MessageTypeDefOf.NeutralEvent, historical: false);
            if (Seen.Wants("submarines.class-named", boat, first ? "first" : "renamed"))
                Seen.Note("submarines.class-named", boat, name, first ? "first" : "renamed");
            return;
        }
    }

    /// <summary>Her boats on every map and in every caravan: a few list reads, every <see cref="LookEvery"/> ticks.</summary>
    static IEnumerable<Pawn> Boats(ThingDef her)
    {
        foreach (Map map in Find.Maps)
            foreach (Thing thing in map.listerThings.ThingsOfDef(her))
                if (thing is Pawn boat) yield return boat;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
            foreach (Pawn pawn in caravan.PawnsListForReading)
                if (pawn.def == her) yield return pawn;
    }

    /// <summary>The boat's own name, trimmed, or null when she has none or it only repeats her label.</summary>
    static string? Usable(Pawn boat)
    {
        string? name = boat.Name?.ToStringShort?.Trim();
        if (name.NullOrEmpty()) return null;
        string lower = name!.ToLowerInvariant();
        if (lower == boat.def.label?.ToLowerInvariant() || lower == boat.kindDef?.label?.ToLowerInvariant()) return null;
        if (xmlLabels != null && xmlLabels.TryGetValue(boat.def, out string? xml) && lower == xml?.ToLowerInvariant()) return null;
        return name;
    }

    /// <summary>The label both boats read with the class named.</summary>
    static string ClassLabel(string name) => "PhobosSubmarines_ClassLabel".Translate(name.Named("NAME")).Resolve();

    /// <summary>Writes the class's label into her Defs and their pawn kinds, or their XML labels when the class has no name.</summary>
    void Apply()
    {
        Remember();
        foreach (KeyValuePair<ThingDef, string> pair in xmlLabels!)
        {
            pair.Key.label = className == null ? pair.Value : ClassLabel(className);
            pair.Key.ClearCachedData();
        }
        foreach (KeyValuePair<PawnKindDef, string> pair in xmlKindLabels!)
        {
            pair.Key.label = className == null ? pair.Value : ClassLabel(className);
            pair.Key.ClearCachedData();
        }
    }

    /// <summary>Reads the XML labels once, before anything here changes them.</summary>
    static void Remember()
    {
        if (xmlLabels != null) return;
        xmlLabels = new Dictionary<ThingDef, string>();
        xmlKindLabels = new Dictionary<PawnKindDef, string>();
        foreach (string defName in ClassDefNames)
            if (DefDatabase<ThingDef>.GetNamedSilentFail(defName) is { } def) xmlLabels[def] = def.label;
        foreach (PawnKindDef kind in DefDatabase<PawnKindDef>.AllDefsListForReading)
            if (kind.race != null && xmlLabels.ContainsKey(kind.race)) xmlKindLabels[kind] = kind.label;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref className, "PhobosSubmarineClass_Name");
        Scribe_Values.Look(ref leadId, "PhobosSubmarineClass_LeadId", -1);
        Scribe_Values.Look(ref leadGone, "PhobosSubmarineClass_LeadGone");
    }
}
