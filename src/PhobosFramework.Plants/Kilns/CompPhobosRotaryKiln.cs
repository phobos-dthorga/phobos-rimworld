using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Buildings;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>What a sibling comp of a plant says is wrong with it, for the plant's own alert (Framework 0.1050.0).</summary>
public interface IPlantTrouble
{
    /// <summary>What needs seeing to, in one sentence, or null.</summary>
    string? Trouble { get; }
}

/// <summary>What a rotary kiln is besides a plant: what turns it, the shell that bends when nothing does, and the drive that stands by.</summary>
public class CompProperties_PhobosRotaryKiln : CompProperties
{
    /// <summary>Its hottest vessel, the device that turns it, and the part that is its shell.</summary>
    [NoTranslate] public string burning = "", drive = "", shell = "";
    /// <summary>The upgrade that is its standby drive, its tank, and the kilograms of fuel a day of creeping takes.</summary>
    public PhobosBuildingUpgradeDef? standby;
    [NoTranslate] public string standbyTank = "";
    public float standbyPerDay = 12f;
    /// <summary>The band of light that slides over its shell while it turns: its picture, how much of each end it leaves out and how wide the shell is, cells.</summary>
    [NoTranslate] public string shine = "";
    public float shineEnds = 4f, shellWidth = 2.4f;

    public CompProperties_PhobosRotaryKiln() => compClass = typeof(CompPhobosRotaryKiln);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        PlantSpec? plant = parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant?.plant;
        if (plant == null || plant.Vessel(burning) < 0 || plant.Device(drive) < 0 || plant.Part(shell) < 0)
            yield return parentDef.defName + ": CompProperties_PhobosRotaryKiln names something its plant has not";
        else if (standby != null && (plant.Vessel(standbyTank) is not (>= 0 and var tank) || !plant.vessels[tank].store || standbyPerDay <= 0f))
            yield return parentDef.defName + ": CompProperties_PhobosRotaryKiln has a standby drive with no tank of the plant's, or one that burns nothing";
    }
}

/// <summary>
/// A rotary kiln's turning (Framework 0.1050.0; docs/development/machines-and-chemistry/kiln-and-cement.md, HM289 to HM291; the owner's cards of 30 Dec 2026). Stopped
/// while it is hot, its shell bends after four hours: the pane counts them, a message comes at once and the alert stays. A standby drive with fuel in its tank creeps
/// it round instead. Shut for its turnaround it is barred round by hand while it cools, so it never bends then. Bent, it is mended like any part, for far more.
/// </summary>
public class CompPhobosRotaryKiln : ThingComp, ISteadyLook, IPlantTrouble
{
    /// <summary>How long one unlooked at is worked out for at most, hours, as the plant itself is.</summary>
    const double MostHours = 1;
    /// <summary>The drive's work below which it does not turn; and how much of the band's strength is drawn. Authored by eye.</summary>
    const double Turning = 0.01;
    const float ShineAlpha = 0.55f, ShineWide = 0.34f, ShineOver = 0.01f;
    /// <summary>The ticks a band takes to cross the shell. Authored, for the eye: one turn a minute would be a flicker on the game's clock.</summary>
    const float ShineTicks = 150f;

    [Unsaved]
    CompPhobosPlant? plant;
    int lookedTick = -1, testedTick = -1;
    double stood;
    bool creeps;
    /// <summary>How far it has turned, for the band of light alone, and the tick it was last drawn.</summary>
    [Unsaved]
    double turned;
    [Unsaved]
    int drawnTick = -1;

    CompProperties_PhobosRotaryKiln Props => (CompProperties_PhobosRotaryKiln)props;
    CompPhobosPlant? Plant => plant ??= parent.GetComp<CompPhobosPlant>();
    int Tank(PlantRun run) => run.Spec.Vessel(Props.standbyTank);

    /// <summary>Whether its own drive turned it at the plant's last look.</summary>
    bool Turns => Plant?.Run is { } run && run.Duty(run.Spec.Device(Props.drive)) > Turning;
    bool HasStandby => Props.standby != null && Plant?.Fitted(Props.standby.defName) == true;
    bool Bent => Plant?.Run is { } run && run.HealthOf(run.Spec.Part(Props.shell)) <= 0;
    double Celsius(PlantRun run) => PlantSpec.Celsius(run.VesselOf(Props.burning).Kelvin);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (lookedTick < 0 || !respawningAfterLoad) lookedTick = Find.TickManager.TicksGame;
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
        TestStandby(run, now);
        double celsius = Celsius(run);
        bool turns = Turns || run.Stopped, hot = celsius >= KilnRule.HotAbove;
        bool crept = creeps;
        creeps = !turns && hot && !Bent && HasStandby && Creep(run, hours);
        if (creeps && !crept)
        {
            Messages.Message("PhobosKiln_StandbyStarts".Translate(parent.LabelNoParenthesisCap.Named("KILN")), parent, MessageTypeDefOf.NeutralEvent);
            if (Seen.Wants("chemistry.kiln-standby", parent, "starts")) Seen.Note("chemistry.kiln-standby", parent, null, "starts");
        }
        double before = stood;
        // A bent one is past counting: it stands still until it is mended.
        stood = Bent ? 0 : KilnRule.Stood(stood, hours, turns || creeps, celsius);
        if (stood <= 0) return;
        if (!FrameworkMod.Settings.hotKilnBends)
        {
            stood = 0;
            return;
        }
        if (before <= 0)
        {
            Messages.Message("PhobosKiln_Stopped".Translate(parent.LabelNoParenthesisCap.Named("KILN"), Left.Named("TIME")), parent, MessageTypeDefOf.ThreatSmall);
            if (Seen.Wants("chemistry.kiln-stands", parent)) Seen.Note("chemistry.kiln-stands", parent, null, null, new[] { new KeyValuePair<string, double>("celsius", celsius) });
        }
        if (KilnRule.Bends(stood)) Bend(run);
    }

    /// <summary>The standby drive creeps it round for these hours, if its tank lasts.</summary>
    bool Creep(PlantRun run, double hours)
    {
        int tank = Tank(run);
        (double burns, bool enough) = KilnRule.Creeps(run.Held(tank), Props.standbyPerDay, hours);
        if (burns > 0) run.Drain(tank, burns, new Passage(StreamRoute.Used));
        return enough;
    }

    /// <summary>Each quadrum the standby drive is tried, and says so if it would not start.</summary>
    void TestStandby(PlantRun run, int now)
    {
        if (!HasStandby)
        {
            testedTick = -1;
            return;
        }
        if (testedTick < 0) testedTick = now;
        if (now - testedTick < GenDate.TicksPerQuadrum) return;
        testedTick = now;
        bool dry = !KilnRule.Creeps(run.Held(Tank(run)), Props.standbyPerDay, 1).enough;
        if (dry) Messages.Message("PhobosKiln_StandbyDry".Translate(parent.LabelNoParenthesisCap.Named("KILN")), parent, MessageTypeDefOf.CautionInput);
        if (Seen.Wants("chemistry.kiln-standby", parent, dry ? "test-dry" : "test-ready")) Seen.Note("chemistry.kiln-standby", parent, null, dry ? "test-dry" : "test-ready");
    }

    void Bend(PlantRun run)
    {
        stood = 0;
        int shell = run.Spec.Part(Props.shell);
        run.SetHealth(shell, 0);
        // Def loading has seen to it that a part's service is there; a shell of somebody's own with none is still told of.
        PlantPartService? service = Plant!.Props.plant!.services.Find(each => each.part == Props.shell);
        string materials = service == null ? "" : service.costList.Select(static line => line.count + " " + line.thingDef.label).ToCommaList(useAnd: true);
        Find.LetterStack.ReceiveLetter("PhobosKiln_BentLabel".Translate(), "PhobosKiln_BentText".Translate(parent.LabelNoParenthesis.Named("KILN"),
            materials.Named("MATERIALS")), LetterDefOf.NegativeEvent, parent);
        if (Seen.Wants("chemistry.kiln-bent", parent)) Seen.Note("chemistry.kiln-bent", parent, null, null, new[] { new KeyValuePair<string, double>("hours", KilnRule.BendsAfter) });
    }

    /// <summary>The time left before it bends, in words.</summary>
    string Left => Mathf.RoundToInt((float)(System.Math.Max(0, KilnRule.BendsAfter - stood) * GenDate.TicksPerHour)).ToStringTicksToPeriod();

    public string? Trouble => Plant?.Run == null ? null
        : Bent ? "PhobosKiln_AlertBent".Translate().Resolve()
        : stood > 0 ? "PhobosKiln_AlertStands".Translate(Left.Named("TIME")).Resolve() : null;

    // ---- What it says ----

    public override string CompInspectStringExtra()
    {
        if (Plant?.Run is not { } run) return "";
        var text = new StringBuilder();
        text.Append(Bent ? "PhobosKiln_AlertBent".Translate().Resolve()
            : stood > 0 ? "PhobosKiln_AlertStands".Translate(Left.Named("TIME")).Resolve()
            : Turns ? "PhobosKiln_Turning".Translate(KilnRule.Turns.ToString("0").Named("TURNS")).Resolve()
            : creeps ? "PhobosKiln_Turning".Translate(KilnRule.CreepTurns.ToString("0").Named("TURNS")).Resolve() : "PhobosKiln_Still".Translate().Resolve());
        if (HasStandby)
        {
            double held = run.Held(Tank(run));
            text.Append('\n').Append((creeps ? "PhobosKiln_StandbyRuns" : held * 24 < Props.standbyPerDay ? "PhobosKiln_StandbyEmpty" : "PhobosKiln_StandbyReady")
                .Translate(((int)(held / Props.standbyPerDay * GenDate.TicksPerDay)).ToStringTicksToPeriod().Named("TIME")).Resolve());
        }
        return text.ToString();
    }

    // ---- What it shows ----

    /// <summary>A band of light slides across the shell while it turns, the whole length between its two ends.</summary>
    public override void PostDraw()
    {
        base.PostDraw();
        if (Props.shine == "" || !(Turns || creeps)) return;
        int now = Find.TickManager.TicksGame;
        turned = (turned + (drawnTick < 0 ? 0 : now - drawnTick) / ShineTicks * (Turns ? 1 : KilnRule.CreepTurns / KilnRule.Turns)) % 1;
        drawnTick = now;
        (double across, double strength) = KilnRule.Shine(turned);
        float length = parent.def.graphicData.drawSize.x - 2f * Props.shineEnds, half = Props.shellWidth / 2f - ShineWide / 2f;
        Vector3 at = parent.DrawPos + BuildingFacing.Place(parent, new Vector3(0f, ShineOver, (float)across * half));
        PlantMapLooks.Plane(PlantPictures.Painted(Props.shine), at, new Vector2(length, ShineWide), BuildingFacing.Angle(parent), new Color(1f, 1f, 1f, (float)strength * ShineAlpha));
    }

    // ---- The save ----

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref lookedTick, "PhobosKiln_looked", -1);
        Scribe_Values.Look(ref testedTick, "PhobosKiln_tested", -1);
        Scribe_Values.Look(ref stood, "PhobosKiln_stood");
        Scribe_Values.Look(ref creeps, "PhobosKiln_creeps");
    }
}
