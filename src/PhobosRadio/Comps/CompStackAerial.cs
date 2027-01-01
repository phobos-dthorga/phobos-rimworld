using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Buildings;
using Phobos.Framework.Environment;
using Phobos.Framework.Upgrades;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// An aerial that an upgrade puts at the top of a tall building (Radio 0.634.0, slice hm-s12.4; docs/development/machines-and-chemistry/tall-things.md, HM424 to
/// HM427). Until the upgrade that sets <see cref="RadioUpgrades.StackAerial"/> is fitted it is no antenna at all. It stands at the building's own height, and its
/// signal has that whole height of cable to go up first.
/// </summary>
public class CompProperties_StackAerial : CompProperties_Antenna, IPhobosTallProps
{
    /// <summary>The cable up the building, as built and with the better one fitted: each a cable of the radio's own, with its own loss.</summary>
    public ThingDef? riser, betterRiser;

    public CompProperties_StackAerial() => compClass = typeof(CompStackAerial);

    /// <summary>The building has its height already, and no thing has two.</summary>
    double IPhobosTallProps.TallMetres => 0.0;

    public override void ResolveReferences(ThingDef parentDef)
    {
        base.ResolveReferences(parentDef);
        if (parentDef.GetCompProperties<CompProperties_PhobosHeight>() is { } height) heightMetres = height.metres;
    }

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (parentDef.GetCompProperties<CompProperties_PhobosHeight>() == null) yield return "CompProperties_StackAerial needs a CompProperties_PhobosHeight: it stands at that height";
        if (riser?.GetModExtension<RadioCoaxExtension>() == null || betterRiser?.GetModExtension<RadioCoaxExtension>() == null)
            yield return "CompProperties_StackAerial needs a riser and a betterRiser that are cables of the radio's (RadioCoaxExtension)";
    }
}

/// <summary>
/// The aerial at the top of a stack. Soot settles on it while the stack smokes, and builders wipe it down by themselves once nothing does.
/// <para>Cost: with the aerial fitted, one sum over the units the stack serves each 250 ticks; without it, one comparison. The links are worked out again at each
/// tenth of a coat, so at most ten times in 40 days of full smoke. <b>Saved</b>: the coat, and the wiping done so far. Never rename a key.</para>
/// </summary>
public class CompStackAerial : CompAntenna, IPhobosTall, ISteadyLook, IBuildingWork, IBuildingWorkHands
{
    const int LookTicks = 250;
    /// <summary>The work to wipe it down and the skill it takes: up a ladder with a bucket. Authored.</summary>
    const float CleanWork = 1500f;
    const int CleanSkill = 4;

    double coat;
    float wiped;
    [Unsaved] bool listed;
    [Unsaved] IPhobosSmokeTop? top;
    [Unsaved] bool topSought;

    public new CompProperties_StackAerial Props => (CompProperties_StackAerial)props;

    public override bool Fitted => RadioUpgrades.Figure(parent, RadioUpgrades.StackAerial, 0f) >= 1f;
    protected override bool OwnHeight => false;
    double IPhobosTall.TallMetres => 0.0;
    public override float SootDb => Fitted ? (float)StackSootRule.LossDb(coat) : 0f;

    /// <summary>The smoke that leaves the building's top now, 1 for one whole unit's; 0 for one that is no stack.</summary>
    double Smoke
    {
        get
        {
            if (!topSought)
            {
                topSought = true;
                top = parent.AllComps.OfType<IPhobosSmokeTop>().FirstOrDefault();
            }
            return top?.SmokeNow ?? 0;
        }
    }

    /// <summary>The cable from the building's foot to the aerial, with its height and its loss as the radio's own cables have them.</summary>
    public override FeedSegment? Riser
    {
        get
        {
            ThingDef? cable = RadioUpgrades.Figure(parent, RadioUpgrades.StackHardline, 0f) >= 1f ? Props.betterRiser : Props.riser;
            return cable?.GetModExtension<RadioCoaxExtension>() is { } coax ? new FeedSegment(AntennaFigures.Now(this).HeightMetres, coax) : null;
        }
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
        List();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapRegistry<ISteadyLook>.Remove(map, this);
        if (listed) MapRegistry<IBuildingWork>.Remove(map, this);
        listed = false;
    }

    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (signal != CompPhobosBuildingUpgrades.ChangedSignal) return;
        // Taken down, it takes its soot with it.
        if (!Fitted)
        {
            coat = 0;
            wiped = 0f;
        }
        else if (parent.Spawned && Seen.Wants("radio.stack-aerial", parent, RiserKind)) NoteFitted();
        if (parent.Spawned) List();
    }

    string RiserKind => RadioUpgrades.Figure(parent, RadioUpgrades.StackHardline, 0f) >= 1f ? "hardline" : "coax";

    void NoteFitted()
    {
        BandDef band = Props.bands[0];
        Seen.Note("radio.stack-aerial", parent, variant: RiserKind, values: new[]
        {
            new KeyValuePair<string, double>("metres", AntennaFigures.Now(this).HeightMetres), new KeyValuePair<string, double>("riserDb", Riser?.LossDb(band) ?? 0),
        });
    }

    void ISteadyLook.SteadyLook()
    {
        if (!Fitted) return;
        double smoke = Smoke;
        if (smoke > 0)
        {
            int before = StackSootRule.StepOf(coat);
            coat = StackSootRule.Grown(coat, smoke, (double)LookTicks / GenDate.TicksPerDay);
            if (StackSootRule.StepOf(coat) != before)
            {
                RadioUpgrades.Notice(parent, CompPhobosBuildingUpgrades.ChangedSignal);
                if (Seen.Wants("radio.stack-soot", parent, "gathers"))
                    Seen.Note("radio.stack-soot", parent, null, "gathers", new[] { new KeyValuePair<string, double>("lossDb", SootDb), new KeyValuePair<string, double>("smoke", smoke) });
            }
        }
        List();
    }

    // ---- Wiping it down ----

    /// <summary>The builders' jobs see it only while there is something to do, and lose it again when the fires are lit.</summary>
    void List()
    {
        bool wanted = ReadyForWork;
        if (wanted == listed) return;
        listed = wanted;
        if (wanted) MapRegistry<IBuildingWork>.Add(parent.Map, this);
        else MapRegistry<IBuildingWork>.Remove(parent.Map, this);
    }

    ThingWithComps IBuildingWork.Building => parent;
    List<(ThingDef what, int count)> IBuildingWork.Missing() => new();
    bool IBuildingWork.WantsMaterials => false;
    int IBuildingWork.SkillNeeded => CleanSkill;
    float IBuildingWork.Progress => Mathf.Clamp01(wiped / CleanWork);
    void IBuildingWork.Brought(ThingDef what, int count) { }
    /// <summary>One ladder, and room for one at the top of it.</summary>
    int IBuildingWorkHands.Hands => 1;
    public bool ReadyForWork => Fitted && StackSootRule.ToClean(coat, Smoke);

    bool IBuildingWork.Work(Pawn pawn, float amount)
    {
        if (!ReadyForWork) return true;
        wiped += amount;
        if (wiped < CleanWork) return false;
        double was = SootDb;
        wiped = 0f;
        coat = 0;
        RadioUpgrades.Notice(parent, CompPhobosBuildingUpgrades.ChangedSignal);
        if (Seen.Wants("radio.stack-soot", parent, "wiped"))
            Seen.Note("radio.stack-soot", parent, pawn.LabelShort, "wiped", new[] { new KeyValuePair<string, double>("wasDb", was), new KeyValuePair<string, double>("lossDb", SootDb) });
        List();
        return true;
    }

    /// <summary>For testing: a coat thick enough to be wiped off.</summary>
    internal void DebugSoot()
    {
        coat = 1;
        RadioUpgrades.Notice(parent, CompPhobosBuildingUpgrades.ChangedSignal);
        List();
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned || !Fitted) return string.Empty;
        var text = new StringBuilder(base.CompInspectStringExtra());
        if (text.Length > 0) text.AppendLine();
        AntennaFigures now = AntennaFigures.Now(this);
        text.Append("PhobosStackAerial_Line".Translate(now.HeightMetres.ToString("0").Named("METRES")).Resolve());
        if (RadioMod.Settings.displayMode != DisplayMode.Plain && Riser is { } riser)
        {
            text.Append(" ");
            text.Append("PhobosStackAerial_Riser".Translate(Props.bands.Select(band => "PhobosStackAerial_RiserBand"
                .Translate(band.ShortLabel.Named("BAND"), riser.LossDb(band).ToString("0.0").Named("DB")).Resolve()).ToCommaList().Named("LOSSES")).Resolve());
        }
        if (coat >= StackSootRule.Step)
        {
            text.AppendLine();
            text.Append((ReadyForWork ? "PhobosStackAerial_SootCleaning" : coat >= StackSootRule.CleanFrom ? "PhobosStackAerial_SootWaits" : "PhobosStackAerial_Soot")
                .Translate(((float)coat).ToStringPercent("F0").Named("SHARE")).Resolve());
        }
        return text.ToString();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref coat, "PhobosStackAerial_Coat");
        Scribe_Values.Look(ref wiped, "PhobosStackAerial_Wiped");
    }
}
