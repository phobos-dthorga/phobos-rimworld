using System.Collections.Generic;
using System.Linq;
using Outposts;
using Phobos.Framework.Items;
using Phobos.Framework.PowerLines;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// One of the two sites of an over-the-horizon radar (Radio 0.200.0; docs/development/radio-over-the-horizon.md, OH2, OH3 and OH12; the owner's choices of 4 Dec 2026): a place on
/// the world map of the relay mast's kind, so the mast's radio, data relay, dishes, wear, raids and reports are its own too. It is founded by a caravan, built in stages from what caravans
/// bring by whoever is there, and run on the generators brought to it. It runs by itself; people who stay stop its wear and tell contacts apart sooner.
/// <para>Cost: once a game hour, a look at who is on its tile; while it is drawn or asked, its electricity summed once every 250 ticks.</para>
/// </summary>
public class WorldObject_PhobosRadarSite : WorldObject_PhobosRelayMast
{
    static readonly PhobosRadarSiteExtension Defaults = new();
    const int HourTicks = GenDate.TicksPerHour;

    int done;
    float worked;
    bool paid;
    List<ThingDefCountClass> brought = new();
    /// <summary>The way a receiver looks, in degrees clockwise from north.</summary>
    float facing;
    ThingOwner<Thing>? generators;
    /// <summary>For a sender: whether it may send on any frequency, and until when it keeps to clear channels all the same, as somebody has sent dots back at it.</summary>
    bool anyFrequency;
    int movedOffUntil;
    /// <summary>For a receiver: what it watches, from when, and when it goes back to the air by itself (nought for never).</summary>
    RadarJob job;
    int jobFrom;
    int airAgainAt;

    readonly List<Pawn> people = new();
    int peopleTick = -999999;
    float watts;
    List<SitePower> powers = new();
    int powerTick = -999999;
    Material? material;
    int materialFor = -1;

    public PhobosRadarSiteExtension Site => def.GetModExtension<PhobosRadarSiteExtension>() ?? Defaults;
    public RadarSiteRole Role => Site.role;
    public float Facing => facing;
    public int Done => done;
    public bool Finished => done >= Site.stages.Count;
    public RadarSiteStage? Stage => Finished ? null : Site.stages[done];
    ThingOwner<Thing> Generators => generators ??= new ThingOwner<Thing>(this, oneStackOnly: false);
    public IReadOnlyList<Thing> PackedGenerators => Generators.InnerListForReading;
    public int GeneratorRoom => Site.mostGenerators - Generators.Count;

    public override string Label => Role == RadarSiteRole.Receiver
        ? "PhobosRadarSite_Label".Translate(def.label.Named("KIND"), RadarWarning.CompassOf(facing).Named("SIDE")).Resolve() : base.Label;

    /// <summary>Its camp and radio stand from its first stage on.</summary>
    public override bool Works => done > 0 && base.Works;

    // ---- Founding ----

    public static WorldObject_PhobosRadarSite Found(WorldObjectDef kind, PlanetTile tile, float facing)
    {
        var site = (WorldObject_PhobosRadarSite)WorldObjectMaker.MakeWorldObject(kind);
        site.Tile = tile;
        site.facing = facing;
        site.paid = true;
        site.FitDataRelay();
        Find.WorldObjects.Add(site);
        return site;
    }

    public override void SpawnSetup()
    {
        base.SpawnSetup();
        OverHorizon.Add(this);
    }

    public override void PostRemove()
    {
        base.PostRemove();
        OverHorizon.Remove(this);
    }

    // ---- Who is there ----

    /// <summary>The colony's people at the site now: of an outpost on its tile, or of a caravan halted there.</summary>
    public IReadOnlyList<Pawn> People
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (now - peopleTick < GenTicks.TickRareInterval && now >= peopleTick) return people;
            peopleTick = now;
            people.Clear();
            foreach (WorldObject here in Find.WorldObjects.ObjectsAt(Tile))
            {
                if (here.Faction != Faction.OfPlayer) continue;
                if (here is Outpost outpost) people.AddRange(outpost.AllPawns.Where(CaravanHands.CanWork));
                else if (here is Caravan caravan && CaravanTravel.Halted(caravan)) people.AddRange(CaravanHands.All(caravan));
            }
            return people;
        }
    }

    protected override bool Kept => People.Count > 0;

    /// <summary>Raiders go by a site with people in it, and one of which only the foundations are left.</summary>
    protected override bool WorthRaiding => People.Count == 0 && (done > Site.stagesThatStay || Generators.Count > 0 || PackedDishes.Any() || brought.Count > 0);

    // ---- Building ----

    protected override void Tick()
    {
        base.Tick();
        if (airAgainAt > 0 && !Destroyed && AirAgainTicks == 0) Take(RadarJob.Air);
        if (Destroyed || Finished || (Find.TickManager.TicksGame + ID) % HourTicks != 0) return;
        Build(1f / GenDate.HoursPerDay);
    }

    static bool Builds(Pawn pawn) => pawn.skills != null && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Construction);
    static int SkillOf(Pawn pawn) => pawn.skills.GetSkill(SkillDefOf.Construction).Level;

    /// <summary>Whoever is there builds for some days, once what the stage takes has been brought.</summary>
    internal void Build(float days)
    {
        if (Stage is not { } stage) return;
        if (!paid && !Pay(stage)) return;
        if (!People.Any(pawn => Builds(pawn) && SkillOf(pawn) >= stage.skill)) return;
        // The valley telescope's own rule: one person of middling skill does about a day's work in a day.
        worked += People.Where(Builds).Sum(pawn => 0.4f + 0.075f * SkillOf(pawn)) * days / stage.personDays;
        if (worked >= 1f) FinishStage();
    }

    /// <summary>A stage stands. Quietly, for a developer's whole radar at once: no letters.</summary>
    internal void FinishStage(bool quietly = false)
    {
        if (Stage is not { } stage) return;
        bool built = worked >= 1f;
        (done, worked, paid) = (done + 1, 0f, false);
        DataWays.Forget();
        PowerChanged();
        Find.World.renderer.Notify_StaticWorldObjectPosChanged();
        if (quietly) return;
        string text = Finished ? "PhobosRadarSite_Done".Translate(Label.Named("SITE"), OverHorizon.NextStep(this).Named("NEXT")).Resolve()
            : "PhobosRadarSite_StageDone".Translate(Label.Named("SITE"), stage.label.Named("STAGE"), Stage!.label.Named("NEXT"), RadarSites.CostText(Stage).Named("COST")).Resolve();
        Find.LetterStack.ReceiveLetter((Finished ? "PhobosRadarSite_DoneLabel" : "PhobosRadarSite_StageDoneLabel").Translate(Label.Named("SITE")), text, LetterDefOf.PositiveEvent, this);
        if (built && Seen.Wants("radio.radar-site", null, Role + (Finished ? ".finished" : ".stage")))
            Seen.Note("radio.radar-site", null, LabelCap + ", " + stage.label, Role + (Finished ? ".finished" : ".stage"));
    }

    int Brought(ThingDef what) => brought.FirstOrDefault(pile => pile.thingDef == what)?.count ?? 0;

    void Put(ThingDef what, int count)
    {
        if (brought.FirstOrDefault(pile => pile.thingDef == what) is { } pile) pile.count += count;
        else brought.Add(new ThingDefCountClass(what, count));
    }

    bool Pay(RadarSiteStage stage)
    {
        if (stage.cost.Any(cost => Brought(cost.thingDef) < cost.count)) return false;
        foreach (ThingDefCountClass cost in stage.cost) Put(cost.thingDef, -cost.count);
        brought.RemoveAll(static pile => pile.count <= 0);
        return paid = true;
    }

    /// <summary>What the stages not yet begun still want, beyond what has been brought.</summary>
    public IEnumerable<ThingDefCountClass> Wanting(bool nextStageOnly)
    {
        IEnumerable<RadarSiteStage> open = Site.stages.Skip(paid ? done + 1 : done);
        if (nextStageOnly) open = open.Take(paid ? 0 : 1);
        foreach (IGrouping<ThingDef, ThingDefCountClass> what in open.SelectMany(static stage => stage.cost).GroupBy(static cost => cost.thingDef))
            if (what.Sum(static cost => cost.count) - Brought(what.Key) is > 0 and int more) yield return new ThingDefCountClass(what.Key, more);
    }

    /// <summary>A caravan hands over what it carries of it, for this stage and the next ones. Returns what it gave, in words, or null for nothing.</summary>
    public string? HandOver(Caravan caravan)
    {
        var gave = new List<string>();
        foreach (ThingDefCountClass want in Wanting(nextStageOnly: false).ToList())
        {
            int spent = Stacks.Spend(RadarSites.Carried(caravan, want.thingDef), want.count);
            if (spent <= 0) continue;
            Put(want.thingDef, spent);
            gave.Add(spent + " " + want.thingDef.label);
        }
        if (gave.Count == 0) return null;
        if (Stage is { } stage && !paid) Pay(stage);
        return gave.ToCommaList(useAnd: true);
    }

    // ---- Electricity ----

    /// <summary>What the site has now, in watts.</summary>
    public float Watts => OwnWatts + LineWatts;

    /// <summary>What it has without a power line: its own generators, and other mods' grids.</summary>
    float OwnWatts
    {
        get
        {
            Power();
            return watts;
        }
    }

    /// <summary>What a power line brings it now (Radio 0.206.0; docs/development/remote-power.md, RP4).</summary>
    float LineWatts => WorldComponent_PhobosPowerLines.Current?.At(Tile)?.Gets ?? 0f;

    /// <summary>What it would take from a power line: what its own generators leave it short of its best.</summary>
    public float WantsFromLine => Finished ? Mathf.Max(0f, Site.fullWatts - OwnWatts) : 0f;

    public IEnumerable<SitePower> Powers
    {
        get
        {
            Power();
            return LineWatts > 0f ? powers.Append(new SitePower("PhobosRadarSite_PowerLine".Translate().Resolve(), LineWatts)) : powers;
        }
    }

    /// <summary>What it has or wants has changed: the radar is worked out again, and what the lines carry.</summary>
    void PowerChanged()
    {
        powerTick = -999999;
        OverHorizon.Changed();
        WorldComponent_PhobosPowerLines.Current?.Changed();
    }

    void Power()
    {
        int now = Find.TickManager.TicksGame;
        if (now - powerTick < GenTicks.TickRareInterval && now >= powerTick) return;
        powerTick = now;
        powers = new List<SitePower>();
        foreach (IGrouping<ThingDef, Thing> kind in Generators.GroupBy(static packed => PackedThings.CountsAs(packed)!))
            powers.Add(new SitePower(kind.Count() + " × " + kind.Key.label, kind.Sum(RadarSites.WattsOf)));
        SitePowers.Collect(this, powers);
        watts = powers.Sum(static power => power.Watts);
        if (LineWatts > 0f && Seen.Wants("radio.radar-site", null, "line")) Seen.Note("radio.radar-site", null, LabelCap + ", " + LineWatts.ToString("0") + " W by the line", "line");
    }

    public void AddGenerator(Thing packed)
    {
        Generators.TryAdd(packed, canMergeWithExistingStacks: false);
        PowerChanged();
    }

    public Thing? TakeGenerator(Thing packed)
    {
        if (!Generators.Remove(packed)) return null;
        PowerChanged();
        return packed;
    }

    // ---- Its noise (Radio 0.202.0; OH10) ----

    public bool AnyFrequency => anyFrequency;
    public int MovedOffTicks => Mathf.Max(0, movedOffUntil - Find.TickManager.TicksGame);

    /// <summary>Whether it sends on whatever frequency is best now. With its noise switched off in the settings it always does, and nobody hears it.</summary>
    public bool Loud => !RadarNoise.On || anyFrequency && MovedOffTicks == 0;

    public void SendOnAny(bool any)
    {
        if (anyFrequency == any) return;
        (anyFrequency, movedOffUntil) = (any, 0);
        OverHorizon.Changed();
    }

    internal void MoveOff(int ticks)
    {
        movedOffUntil = Find.TickManager.TicksGame + ticks;
        OverHorizon.Changed();
    }

    // ---- Its job (Radio 0.205.0; OH4) ----

    /// <summary>What it has been told to watch. It does so once it has changed over.</summary>
    public RadarJob Job => job;
    public int ChangingTicks => Mathf.Max(0, jobFrom - Find.TickManager.TicksGame);
    /// <summary>In how many ticks it goes back to the air by itself; nought for never.</summary>
    public int AirAgainTicks => Mathf.Max(0, airAgainAt - Find.TickManager.TicksGame);

    public bool Does(RadarJob what) => job == what && ChangingTicks == 0;

    /// <summary>Gives it a job, for good or for some hours. A change takes a while, in which it watches nothing.</summary>
    public void Take(RadarJob next, int hours = 0)
    {
        int now = Find.TickManager.TicksGame;
        if (next != job) (job, jobFrom) = (next, now + Mathf.RoundToInt(OverHorizonRulesDef.Current.jobChangeHours * HourTicks));
        airAgainAt = hours > 0 && next != RadarJob.Air ? Mathf.Max(now, jobFrom) + hours * HourTicks : 0;
        RadioLog.Add(RadioLogKind.Watch, "PhobosRadarJob_Log".Translate(LabelCap.Named("SITE"), RadarJobs.Words(new RadarJobChoice(next, hours)).UncapitalizeFirst().Named("JOB")).Resolve());
        OverHorizon.Changed();
        if (Seen.Wants("radio.radar-job", null, hours > 0 ? next + " for hours" : next.ToString())) Seen.Note("radio.radar-job", null, LabelCap, hours > 0 ? next + " for hours" : next.ToString());
    }

    // ---- How it stands ----

    /// <summary>Why it does not do its part now, or null while it does.</summary>
    public string? Silent
    {
        get
        {
            if (!Finished) return StageText();
            if (!Works) return "PhobosRadarSite_WornOut".Translate().Resolve();
            return Watts < Site.leastWatts
                ? "PhobosRadarSite_NoPower".Translate(Watts.ToString("0").Named("HAS"), Site.leastWatts.ToString("0").Named("LEAST"), Site.fullWatts.ToString("0").Named("FULL")).Resolve() : null;
        }
    }

    string StageText()
    {
        if (Stage is not { } stage) return "";
        NamedArgument label = stage.label.Named("STAGE"), number = (done + 1).Named("NUMBER"), all = Site.stages.Count.Named("ALL");
        if (!paid)
            return "PhobosRadarSite_Lacks".Translate(label, number, all, Wanting(nextStageOnly: true).Select(static want => want.count + " " + want.thingDef.label).ToCommaList(useAnd: true).Named("MISSING")).Resolve();
        if (!People.Any(Builds)) return "PhobosRadarSite_NoPeople".Translate(label, number, all, worked.ToStringPercent().Named("DONE")).Resolve();
        if (!People.Any(pawn => Builds(pawn) && SkillOf(pawn) >= stage.skill))
            return "PhobosRadarSite_NoSkill".Translate(label, number, all, stage.skill.Named("SKILL")).Resolve();
        return "PhobosRadarSite_Building".Translate(label, number, all, worked.ToStringPercent().Named("DONE")).Resolve();
    }

    protected override string WhatItIs
    {
        get
        {
            var lines = new List<string> { Silent ?? OverHorizon.Doing(this) };
            if (Finished && Silent == null && OverHorizon.PartnerText(this) is { } partner) lines.Add(partner);
            if (Role == RadarSiteRole.Sender && Finished && Silent == null && RadarNoise.Line(this) is { } noise) lines.Add(noise);
            if (Watts > 0f)
                lines.Add("PhobosRadarSite_Power".Translate(Watts.ToString("0").Named("WATTS"), Powers.Select(static power => power.Label + " (" + power.Watts.ToString("0") + " W)").ToCommaList().Named("FROM")).Resolve());
            if (People.Count > 0) lines.Add("PhobosRadarSite_Kept".Translate(People.Count.Named("COUNT")).Resolve());
            if (Role == RadarSiteRole.Receiver && Finished) lines.AddRange(OverHorizon.HomeLines(this));
            return string.Join("\n", lines);
        }
    }

    // ---- Its picture on the world map ----

    /// <summary>The picture of what stands: each stage adds to it.</summary>
    string Picture => Site.stages.Count == 0 ? "" : Site.stages[Mathf.Clamp(done - 1, 0, Site.stages.Count - 1)].picture;

    public override Texture2D ExpandingIcon => (Picture.NullOrEmpty() ? null : ContentFinder<Texture2D>.Get(Picture, reportFailure: false)) ?? base.ExpandingIcon;

    public override Material Material
    {
        get
        {
            if (material != null && materialFor == done) return material;
            materialFor = done;
            return material = MaterialPool.MatFrom(ExpandingIcon, ShaderDatabase.WorldOverlayTransparentLit, Color.white, WorldMaterials.WorldObjectRenderQueue);
        }
    }

    // ---- Losing it ----

    protected override string RaidedLabel => "PhobosRadarSite_RaidedLabel".Translate(def.label.Named("KIND"));

    protected override TaggedString RaidedText(Faction raiders)
    {
        TaggedString text = "PhobosRadarSite_Raided".Translate(Label.Named("SITE"), raiders.Name.Named("FACTION"));
        if (Generators.Count > 0) text += "\n\n" + "PhobosRadarSite_RaidedGenerators".Translate(Generators.Count.Named("COUNT"));
        return text;
    }

    /// <summary>Its foundations stay; everything that can be carried off or knocked down is gone.</summary>
    protected override void Wrecked()
    {
        done = Mathf.Min(done, Site.stagesThatStay);
        (worked, paid) = (0f, false);
        brought.Clear();
        Generators.ClearAndDestroyContents();
        powerTick = -999999;
        LoseWhatItHolds();
        MakeSound();
        OverHorizon.Changed();
        Find.World.renderer.Notify_StaticWorldObjectPosChanged();
    }

    public override int ServiceNeeds => Site.serviceComponents;

    protected override string? HoldsBack => Generators.Count > 0 ? "PhobosRadarSite_HoldsGenerators".Translate(Generators.Count.Named("COUNT")).Resolve() : null;

    // ---- What the player presses ----

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (UI.RadarNoiseView.Switch(this) is { } noisy) yield return noisy;
        if (UI.RadarJobView.Button(this) is { } work) yield return work;
        if (!DebugSettings.ShowDevGizmos) yield break;
        if (ChangingTicks > 0)
            yield return new Command_Action
            {
                defaultLabel = "DEV: Job changed now",
                action = () =>
                {
                    jobFrom = 0;
                    OverHorizon.Changed();
                },
            };
        if (!Finished) yield return new Command_Action { defaultLabel = "DEV: Finish this stage", action = () => FinishStage() };
        if (Role == RadarSiteRole.Sender && Finished)
        {
            foreach (float worn in new[] { 0.5f, 0.2f })
                yield return new Command_Action { defaultLabel = "DEV: Worn to " + worn.ToStringPercent(), action = () => DevWear(worn) };
            yield return new Command_Action { defaultLabel = "DEV: Somebody writes of its noise", action = () => Messages.Message(RadarNoise.DevLetter(), this, MessageTypeDefOf.NeutralEvent, historical: false) };
            yield return new Command_Action { defaultLabel = "DEV: Dots sent back", action = () => Messages.Message(RadarNoise.DevDots(this), this, MessageTypeDefOf.NeutralEvent, historical: false) };
        }
        yield return new Command_Action { defaultLabel = "DEV: Full power", action = () => RadarSites.DevPower(this) };
        if (Role == RadarSiteRole.Receiver)
            yield return new Command_Action { defaultLabel = "DEV: A drop raid from there", action = () => Messages.Message(RadarSites.DevRaid(this), this, MessageTypeDefOf.NeutralEvent, historical: false) };
        yield return new Command_Action
        {
            defaultLabel = "DEV: Raiders find it",
            action = () =>
            {
                if (Find.FactionManager.AllFactionsVisible.FirstOrDefault(static faction => faction.HostileTo(Faction.OfPlayer)) is { } raiders) Raided(raiders);
            },
        };
    }

    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        if (caravan.IsPlayerControlled)
            foreach (Gizmo gizmo in RadarSites.ForCaravan(caravan, this)) yield return gizmo;
        foreach (Gizmo gizmo in base.GetCaravanGizmos(caravan)) yield return gizmo;
    }

    public override void GetChildHolders(List<IThingHolder> outChildren)
    {
        base.GetChildHolders(outChildren);
        ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, Generators);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref done, "PhobosRadarSite_Done");
        Scribe_Values.Look(ref worked, "PhobosRadarSite_Worked");
        Scribe_Values.Look(ref paid, "PhobosRadarSite_Paid");
        Scribe_Values.Look(ref facing, "PhobosRadarSite_Facing");
        Scribe_Collections.Look(ref brought, "PhobosRadarSite_Brought", LookMode.Deep);
        Scribe_Deep.Look(ref generators, "PhobosRadarSite_Generators", this);
        Scribe_Values.Look(ref anyFrequency, "PhobosRadarSite_AnyFrequency");
        Scribe_Values.Look(ref movedOffUntil, "PhobosRadarSite_MovedOffUntil");
        Scribe_Values.Look(ref job, "PhobosRadarSite_Job");
        Scribe_Values.Look(ref jobFrom, "PhobosRadarSite_JobFrom");
        Scribe_Values.Look(ref airAgainAt, "PhobosRadarSite_AirAgainAt");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        brought ??= new List<ThingDefCountClass>();
        brought.RemoveAll(static pile => pile?.thingDef == null);
    }
}
