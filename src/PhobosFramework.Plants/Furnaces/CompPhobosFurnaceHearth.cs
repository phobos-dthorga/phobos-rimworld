using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>What a blast furnace is besides a plant: the hearth its iron lies in, the brick that holds it, and what its iron is broken out as.</summary>
public class CompProperties_PhobosFurnaceHearth : CompProperties
{
    /// <summary>The vessel the iron lies in and the part that is its brick.</summary>
    [NoTranslate] public string hearth = "", lining = "";
    /// <summary>What sets solid in it: the irons, which are broken out as <see cref="pig"/>, and what is thrown away with them.</summary>
    [NoTranslate] public List<string> irons = new(), dross = new();
    public ThingDef? pig;
    /// <summary>Its ore bin, the control and option under which it is wanted, and the rock the ore is dug from, for the line that says where ore can come from (HM194).</summary>
    [NoTranslate] public string ore = "", oreControl = "", oreOption = "";
    public ThingDef? oreRock;
    /// <summary>The upgrade that is its standby blower, and the plant's tank it burns from.</summary>
    public PhobosBuildingUpgradeDef? standby;
    [NoTranslate] public string standbyTank = "";

    public CompProperties_PhobosFurnaceHearth() => compClass = typeof(CompPhobosFurnaceHearth);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        PlantSpec? plant = parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant?.plant;
        if (plant == null || plant.Vessel(hearth) < 0 || plant.Part(lining) < 0 || irons.Concat(dross).Any(each => !plant.substances.Contains(each)))
            yield return parentDef.defName + ": CompProperties_PhobosFurnaceHearth names something its plant has not";
        else if (irons.Count == 0 || pig == null || pig.BaseMass <= 0f)
            yield return parentDef.defName + ": CompProperties_PhobosFurnaceHearth has no iron, or no pig to break it out as";
        else if (ore != "" && (plant.Vessel(ore) < 0 || plant.Control(oreControl) is not (>= 0 and var by) || !plant.controls[by].options.Exists(each => each.key == oreOption) || oreRock == null))
            yield return parentDef.defName + ": CompProperties_PhobosFurnaceHearth has an ore bin with no control, option or rock of its own";
        else if (standby != null && (plant.Vessel(standbyTank) is not (>= 0 and var tank) || !plant.vessels[tank].store || plant.EaseControl < 0))
            yield return parentDef.defName + ": CompProperties_PhobosFurnaceHearth has a standby blower with no tank of the plant's, or a plant that cannot turn itself down";
    }
}

/// <summary>
/// A blast furnace's hearth (Framework 0.1053.0; docs/development/machines-and-chemistry/blast-furnace.md, HM210 to HM213; the owner's card of 30 Dec 2026, "Its lining:
/// moderate risk, on at first"). Gone cold with its charge in it, the iron and slag set to one block and the brick is lost: the pane counts the hours at the rate it
/// cools, messages come at a day and at six hours, and the alert stays. Once the lining is renewed the block is broken out as pig iron. With its setting off it only
/// loses its charge. A standby blower with fuel in its tank blows softly when the electricity fails, and the furnace is the last thing on its power line to lose it.
/// </summary>
public class CompPhobosFurnaceHearth : ThingComp, ISteadyLook, IPlantTrouble, IPlantStandby
{
    /// <summary>How long one unlooked at is worked out for at most, hours, as the plant itself is.</summary>
    const double MostHours = 1;

    [Unsaved]
    CompPhobosPlant? plant;
    int lookedTick = -1, said;
    double was, cooling;
    bool first = true, drives;
    /// <summary>When others were last said to have gone out for it.</summary>
    [Unsaved]
    int firstSaid = -FirstSaidTicks;
    const int FirstSaidTicks = 6 * GenDate.TicksPerHour;
    [Unsaved]
    CompPowerTrader? power;
    /// <summary>Whether its iron has run since it was last cold, and whether it has set.</summary>
    bool ran, set;
    /// <summary>Whether this map has any of the rock its ore comes from: asked once each time it is set up or loaded.</summary>
    [Unsaved]
    bool? oreHere;

    CompProperties_PhobosFurnaceHearth Props => (CompProperties_PhobosFurnaceHearth)props;
    CompPhobosPlant? Plant => plant ??= parent.GetComp<CompPhobosPlant>();
    CompPowerTrader? Power => power ??= parent.GetComp<CompPowerTrader>();
    bool HasStandby => Props.standby != null && Plant?.Fitted(Props.standby.defName) == true;
    public bool Drives => drives;
    int Hearth(PlantRun run) => run.Spec.Vessel(Props.hearth);
    int Lining(PlantRun run) => run.Spec.Part(Props.lining);
    double Celsius(PlantRun run) => PlantSpec.Celsius(run.Plant.Vessels[Hearth(run)].Kelvin);
    static double Kilograms(PlantRun run, int vessel, List<string> substances) => substances.Sum(each => run.Stock(vessel, run.SubstanceOf(each)).held);
    double Charge(PlantRun run) => Kilograms(run, Hearth(run), Props.irons) + Kilograms(run, Hearth(run), Props.dross);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (lookedTick < 0 || !respawningAfterLoad) lookedTick = Find.TickManager.TicksGame;
        oreHere = null;
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<ISteadyLook>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    public void SteadyLook()
    {
        int now = Find.TickManager.TicksGame;
        double hours = ElapsedRule.Hours(now, lookedTick, MostHours);
        lookedTick = now;
        if (hours <= 0 || !parent.Spawned || Plant?.Run is not { } run) return;
        KeepBlowing(run, hours);
        double celsius = Celsius(run);
        cooling = ran ? HearthRule.Cooling(cooling, was, celsius, hours) : 0;
        was = celsius;
        if (set)
        {
            // Its brick renewed, by a mend or by its turnaround, the block has been broken out to do it.
            if (!run.Stopped && run.HealthOf(Lining(run)) > 0) BreakOut(run);
            return;
        }
        if (!ran)
        {
            ran = celsius >= HearthRule.RunsAbove;
            return;
        }
        bool charged = HearthRule.Charged(Charge(run));
        if (HearthRule.Sets(celsius))
        {
            (ran, said) = (false, 0);
            if (charged) Set(run);
            return;
        }
        double left = charged ? HearthRule.HoursLeft(celsius, cooling) : double.PositiveInfinity;
        int says = HearthRule.Said(said, left);
        if (says > said)
        {
            Messages.Message((FrameworkMod.Settings.coldFurnaceLosesLining ? "PhobosHearth_Cooling" : "PhobosHearth_CoolingLoses").Translate(parent.LabelNoParenthesisCap.Named("FURNACE"), Words(left).Named("TIME")), parent,
                says == 2 ? MessageTypeDefOf.ThreatSmall : MessageTypeDefOf.CautionInput);
            if (Seen.Wants("chemistry.hearth-cooling", parent, says == 2 ? "hours" : "day"))
                Seen.Note("chemistry.hearth-cooling", parent, null, says == 2 ? "hours" : "day", new[] { new KeyValuePair<string, double>("celsius", celsius), new KeyValuePair<string, double>("hoursLeft", left) });
        }
        said = says;
    }

    /// <summary>
    /// Its guards when the electricity runs short (HM211): it is the last on its line to go without, unless the player says otherwise, and its standby blower, where it has
    /// one, turns on fuel of its own while there is none at all.
    /// </summary>
    void KeepBlowing(PlantRun run, double hours)
    {
        bool drove = drives;
        drives = false;
        // Banked or out it needs none, and shut for its turnaround it takes none.
        if (Power is not { PowerOn: false } line || run.Stopped || !ran || run.Resting || !Blown(run)) return;
        if (first && PowerFirst.Take(line, static each => each.TryGetComp<CompPhobosFurnaceHearth>() is { first: true }) is > 0 and var others)
        {
            int now = Find.TickManager.TicksGame;
            if (now - firstSaid < FirstSaidTicks) return;
            firstSaid = now;
            Messages.Message("PhobosHearth_First".Translate(parent.LabelNoParenthesisCap.Named("FURNACE"), others.Named("COUNT")), parent, MessageTypeDefOf.CautionInput);
            if (Seen.Wants("chemistry.hearth-first", parent)) Seen.Note("chemistry.hearth-first", parent, null, null, new[] { new KeyValuePair<string, double>("others", others) });
        }
        if (line.PowerOn || !HasStandby || parent.GetComp<CompFlickable>() is { SwitchIsOn: false }) return;
        int tank = run.Spec.Vessel(Props.standbyTank);
        double burns = StandbyRule.KilogramsPerHour(Plant!.DemandKilowatts) * hours;
        drives = run.Held(tank) >= burns && run.Held(tank) > 0;
        if (drives) run.Drain(tank, burns, new Passage(StreamRoute.Used));
        if (!drives || drove) return;
        Messages.Message("PhobosHearth_StandbyStarts".Translate(parent.LabelNoParenthesisCap.Named("FURNACE")), parent, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("chemistry.hearth-standby", parent)) Seen.Note("chemistry.hearth-standby", parent);
    }

    /// <summary>Whether the player has it blown, and neither banked nor out.</summary>
    static bool Blown(PlantRun run) => run.Spec.EaseControl is not (>= 0 and var control) || run.Spec.controls[control].options[run.Chosen[control]] is { off: false, rests: false };

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer || Power == null) yield break;
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosHearth_FirstLabel".Translate(),
            defaultDesc = "PhobosHearth_FirstDesc".Translate(),
            icon = FirstIcon.Texture,
            isActive = () => first,
            toggleAction = () => first = !first,
        };
    }

    static readonly CachedTexture FirstIcon = new("UI/Commands/DesirePower");

    /// <summary>Its iron and slag set solid.</summary>
    void Set(PlantRun run)
    {
        double kilograms = Charge(run);
        bool loses = FrameworkMod.Settings.coldFurnaceLosesLining;
        if (Seen.Wants("chemistry.hearth-set", parent, loses ? "lining" : "charge")) Seen.Note("chemistry.hearth-set", parent, null, loses ? "lining" : "charge", new[] { new KeyValuePair<string, double>("kilograms", kilograms) });
        if (!loses)
        {
            Clear(run, Passage.Lost);
            Messages.Message("PhobosHearth_ChargeLost".Translate(parent.LabelNoParenthesisCap.Named("FURNACE"), kilograms.ToString("0").Named("KG")), parent, MessageTypeDefOf.NegativeEvent);
            return;
        }
        set = true;
        run.SetHealth(Lining(run), 0);
        PlantPartService? service = Plant!.Props.plant!.services.Find(each => each.part == Props.lining);
        string materials = service == null ? "" : service.costList.Select(static line => line.count + " " + line.thingDef.label).ToCommaList(useAnd: true);
        Find.LetterStack.ReceiveLetter("PhobosHearth_SetLabel".Translate(), "PhobosHearth_SetText".Translate(parent.LabelNoParenthesis.Named("FURNACE"), kilograms.ToString("0").Named("KG"),
            materials.Named("MATERIALS")), LetterDefOf.NegativeEvent, parent);
    }

    /// <summary>The block comes out with the old brick, and its iron is not lost: it was iron all along.</summary>
    void BreakOut(PlantRun run)
    {
        set = false;
        double iron = Kilograms(run, Hearth(run), Props.irons);
        Clear(run, new Passage(StreamRoute.Hands, Props.pig!.defName));
        int pigs = HearthRule.Pigs(iron, Props.pig.BaseMass);
        for (int left = pigs; left > 0;)
        {
            Thing stack = ThingMaker.MakeThing(Props.pig);
            stack.stackCount = Mathf.Min(left, Props.pig.stackLimit);
            left -= stack.stackCount;
            GenPlace.TryPlaceThing(stack, parent.InteractionCell.InBounds(parent.Map) ? parent.InteractionCell : parent.Position, parent.Map, ThingPlaceMode.Near);
        }
        Messages.Message("PhobosHearth_BrokenOut".Translate(parent.LabelNoParenthesisCap.Named("FURNACE"), pigs.Named("COUNT")), parent, MessageTypeDefOf.PositiveEvent);
        bool held = !HearthRule.Charged(Charge(run));
        if (Seen.WantsResult("chemistry.hearth-broken-out", held))
            Seen.Result("chemistry.hearth-broken-out", held, parent, null, null, new[] { new KeyValuePair<string, double>("iron", iron), new KeyValuePair<string, double>("pigs", pigs) });
    }

    /// <summary>Everything in the hearth but its gas goes.</summary>
    void Clear(PlantRun run, Passage by)
    {
        int hearth = Hearth(run);
        var all = Props.irons.Concat(Props.dross).Select(run.SubstanceOf).ToList();
        run.Shovel(hearth, all, run.Stock(hearth, all).held, by);
    }

    static string Words(double hours) => Mathf.RoundToInt((float)(hours * GenDate.TicksPerHour)).ToStringTicksToPeriod();

    public string? Trouble => set ? "PhobosHearth_AlertSet".Translate().Resolve()
        : said > 0 && Plant?.Run is { } run ? "PhobosHearth_AlertCooling".Translate(Words(HearthRule.HoursLeft(Celsius(run), cooling)).Named("TIME")).Resolve() : null;

    // ---- What it says ----

    public override string CompInspectStringExtra()
    {
        if (Plant?.Run is not { } run) return "";
        if (set) return "PhobosHearth_AlertSet".Translate().Resolve();
        var lines = new List<string>();
        if (ran && HearthRule.Charged(Charge(run)) && HearthRule.HoursLeft(Celsius(run), cooling) is < 24 * 15 and var left)
            lines.Add("PhobosHearth_AlertCooling".Translate(Words(left).Named("TIME")).Resolve());
        if (HasStandby)
        {
            double held = run.Held(run.Spec.Vessel(Props.standbyTank)), each = StandbyRule.KilogramsPerHour(StandbyKilowatts);
            lines.Add((drives ? "PhobosHearth_StandbyRuns" : held < each ? "PhobosHearth_StandbyEmpty" : "PhobosHearth_StandbyReady").Translate(Words(held / each).Named("TIME")).Resolve());
        }
        if (WantsOre(run)) lines.Add((OreHere ? "PhobosHearth_OreHere" : "PhobosHearth_OreNone").Translate().Resolve());
        return string.Join("\n", lines);
    }

    /// <summary>What it draws at half blast, for the time its tank lasts. Authored, from the furnace's own figures.</summary>
    const double StandbyKilowatts = 2.2;

    /// <summary>Whether it is set to ore and has next to none of it.</summary>
    bool WantsOre(PlantRun run) => Props.ore != "" && run.Spec.controls[run.Spec.Control(Props.oreControl)].options[run.Option(run.Spec.Control(Props.oreControl))].key == Props.oreOption
        && run.Held(run.Spec.Vessel(Props.ore)) < 1;

    bool OreHere => oreHere ??= parent.Map.listerThings.ThingsOfDef(Props.oreRock).Count > 0;

    // ---- The save ----

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref lookedTick, "PhobosHearth_looked", -1);
        Scribe_Values.Look(ref was, "PhobosHearth_was");
        Scribe_Values.Look(ref cooling, "PhobosHearth_cooling");
        Scribe_Values.Look(ref said, "PhobosHearth_said");
        Scribe_Values.Look(ref ran, "PhobosHearth_ran");
        Scribe_Values.Look(ref set, "PhobosHearth_set");
        Scribe_Values.Look(ref first, "PhobosHearth_first", true);
        Scribe_Values.Look(ref drives, "PhobosHearth_drives");
    }
}
