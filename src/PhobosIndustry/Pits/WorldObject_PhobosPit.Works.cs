using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.PowerLines;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>
/// What stands beside a pit (D'thorga Industry 0.13.0; HM379 to HM381): a briquette works, where the field's coal will press, and a power station on the colony's power lines. Each is built in stages
/// once the pit is finished, one after the other. Both need somebody at the pit; neither takes anybody from the digging.
/// <para><b>Cost</b>: the station burns by the hour what the lines took of it, and says once a day what it can promise until the next; the works presses once a day. Nothing between.</para>
/// </summary>
public partial class WorldObject_PhobosPit : IPhobosPowerMaker
{
    SiteBuild? pressBuild, powerBuild;
    bool pressBegun, powerBegun;
    bool pressOff, powerOff;
    // What the works made and nobody has fetched, in kilograms.
    double made;
    double knownMade;
    // What the station can promise until the next day's sum, in watts.
    float promised;
    // What each has used lately in a day, for its smoke.
    double pressedLately, burntToday, burntLately;

    /// <summary>What the lines take of the station now; written by them, never saved.</summary>
    public float PowerSends { get; set; }

    public PitPress? Press => Kind.press;
    public PitPower? Station => Kind.power;
    SiteBuild? PressBuild => Press is { } press ? pressBuild ??= new SiteBuild(press.stages, "PhobosPitPress") : null;
    SiteBuild? PowerBuild => Station is { } power ? powerBuild ??= new SiteBuild(power.stages, "PhobosPitPower") : null;
    public bool HasPress => pressBegun && PressBuild is { Finished: true };
    public bool HasStation => powerBegun && PowerBuild is { Finished: true };
    public bool Pressing => HasPress && !pressOff;
    public bool PressOff => pressOff;
    public bool StationOff => powerOff;
    public double Made => made;
    double MadeRoom => Math.Max(0.0, (Press?.holds ?? 0f) - made);

    /// <summary>What is being built now: the pit itself, then whatever was begun beside it. Null with nothing to build.</summary>
    internal SiteBuild? Site => !Build.Finished ? Build : pressBegun && PressBuild is { Finished: false } press ? press : powerBegun && PowerBuild is { Finished: false } power ? power : null;

    /// <summary>What <see cref="Site"/> is called.</summary>
    internal string SiteLabel => Site is not { } site || site == Build ? Label : site == pressBuild ? Press!.label : Station!.label;

    /// <summary>Whether anybody is there to run what stands beside it.</summary>
    bool Manned => hired > 0 || lodgers.Count > 0 || Camped().Any(static caravan => CaravanHands.All(caravan).Any());

    // ---- Building ----

    /// <summary>Why a work cannot be begun, or null.</summary>
    internal string? BeginRefusal(PitWork work)
    {
        if (!Build.Finished) return "PhobosPit_WorkPitFirst".Translate().Resolve();
        if (work is PitPress ? pressBegun : powerBegun) return (work is PitPress ? HasPress : HasStation) ? "PhobosPit_WorkStands".Translate().Resolve() : "PhobosPit_WorkBegun".Translate().Resolve();
        if (Site != null) return "PhobosPit_WorkOther".Translate(SiteLabel.Named("OTHER")).Resolve();
        if (work is PitPress && !presses) return "PhobosPit_WorkNotThisCoal".Translate(Kind.good.label.Named("WHAT")).Resolve();
        return work.research is { IsFinished: false } needs ? "PhobosPit_WorkResearch".Translate(needs.LabelCap.Named("PROJECT")).Resolve() : null;
    }

    internal void Begin(PitWork work)
    {
        if (BeginRefusal(work) != null) return;
        if (work is PitPress) pressBegun = true;
        else powerBegun = true;
        Messages.Message("PhobosPit_WorkAsked".Translate(work.label.Named("WORK"), Label.Named("PIT"), work.stages[0].CostText.Named("COST")).Resolve(), this, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    void FinishWorkStage(SiteBuild site, bool built)
    {
        if (site.Stage is not { } stage) return;
        PitWork work = site == pressBuild ? Press! : Station!;
        site.Finish();
        if (site.Finished)
        {
            StationChanged();
            PromisePower();
        }
        TaggedString text = site.Stage is { } next ? "PhobosPit_WorkStageDone".Translate(work.label.Named("WORK"), Label.Named("PIT"), stage.label.Named("STAGE"), next.label.Named("NEXT"), next.CostText.Named("COST"))
            : work is PitPress ? "PhobosPit_PressDone".Translate(Label.Named("PIT"), PitWords.Many(Press!.makes).Named("MADE"))
            : "PhobosPit_PowerDone".Translate(Label.Named("PIT"), LineText.Watts(Station!.watts).Named("WATTS"), (OnLine ? "" : " " + "PhobosPit_PowerNoLine".Translate().Resolve()).Named("LINE"));
        Find.LetterStack.ReceiveLetter(site.Finished ? "PhobosPit_WorkDoneLabel".Translate(work.label.CapitalizeFirst().Named("WORK")) : "PhobosPit_WorkStageDoneLabel".Translate(work.label.CapitalizeFirst().Named("WORK")),
            text, LetterDefOf.PositiveEvent, this);
        string which = (work is PitPress ? "press" : "power") + (site.Finished ? " finished" : " stage");
        if (built && Seen.Wants("industry.pit-work", null, which)) Seen.Note("industry.pit-work", null, Label + ", " + stage.label, which, new[] { new KeyValuePair<string, double>("done", site.Done) });
    }

    static void StationChanged() => WorldComponent_PhobosPowerLines.Current?.StationsChanged();

    public override void SpawnSetup()
    {
        base.SpawnSetup();
        StationChanged();
    }

    public override void PostRemove()
    {
        base.PostRemove();
        StationChanged();
    }

    // ---- The station ----

    public bool MakesPower => HasStation && !Destroyed;
    public float PowerWatts => HasStation && !powerOff ? promised : 0f;

    /// <summary>An hour of what the lines took, burnt. What a day promised is always there, so nothing goes out in the night.</summary>
    void BurnHour()
    {
        if (PowerWatts <= 0f || PowerSends <= 0f) return;
        double burnt = Math.Min(store, PitRule.Burn(Math.Min(PowerSends, PowerWatts), 1.0, Station!.rawPerKilowattDay));
        store -= burnt;
        burntToday += burnt;
        if (Seen.Wants("industry.pit-power")) Seen.Note("industry.pit-power", null, Label, null, new[]
        {
            new KeyValuePair<string, double>("watts", PowerSends), new KeyValuePair<string, double>("burnt", burnt), new KeyValuePair<string, double>("left", store),
        });
    }

    /// <summary>What it can promise from the store, once a day and whenever somebody asks it to begin.</summary>
    void PromisePower()
    {
        float now = HasStation && !powerOff && Manned ? (float)PitRule.Promise(store, Station!.watts, Station.rawPerKilowattDay) : 0f;
        if (Mathf.Approximately(now, promised)) return;
        promised = now;
        WorldComponent_PhobosPowerLines.Current?.Changed();
    }

    internal void TogglePower()
    {
        powerOff = !powerOff;
        PromisePower();
        WorldComponent_PhobosPowerLines.Current?.Changed();
    }

    internal void TogglePress() => pressOff = !pressOff;

    // ---- The day ----

    /// <summary>After the digging: the works presses what the station does not need until tomorrow, and the station says what it can give.</summary>
    void WorksDay()
    {
        double used = 0.0;
        if (Pressing && Manned)
        {
            double keep = HasStation && !powerOff ? PitRule.Burn(Station!.watts, 24.0, Station.rawPerKilowattDay) : 0.0, raw = store, before = made;
            (used, double pressed) = PitRule.Press(store, keep, Press!.rawPerDay, Press.rawPerKilogram, MadeRoom);
            store -= used;
            made += pressed;
            bool held = Math.Abs(raw - store - (made - before) * Press.rawPerKilogram) < 0.01;
            if (used > 0.0 && Seen.WantsResult("industry.pit-press", held)) Seen.Result("industry.pit-press", held, null, Label, null, new[] { new KeyValuePair<string, double>("raw", used), new KeyValuePair<string, double>("made", pressed) });
        }
        pressedLately += (used - pressedLately) / 15.0;
        burntLately += (burntToday - burntLately) / 15.0;
        burntToday = 0.0;
        PromisePower();
    }

    /// <summary>The smoke of a quadrum's work beside the pit, as a part of a tile's pollution.</summary>
    internal double WorksSmoke => (HasPress ? Press!.smoke * Math.Min(1.0, pressedLately / Press.rawPerDay) : 0.0)
        + (HasStation ? Station!.smoke * Math.Min(1.0, burntLately / Math.Max(1e-6, PitRule.Burn(Station.watts, 24.0, Station.rawPerKilowattDay))) : 0.0);

    // ---- Buttons ----

    IEnumerable<Gizmo> WorksGizmos()
    {
        List<PitWork> works = new PitWork?[] { Press, Station }.OfType<PitWork>().ToList();
        if (works.Count > 0 && !(HasPress || Press == null) | !(HasStation || Station == null))
        {
            var begin = new Command_Action
            {
                defaultLabel = "PhobosPit_Beside".Translate(),
                defaultDesc = "PhobosPit_BesideDesc".Translate(works.Select(static work => work.label).ToCommaListOr().Named("WORKS")).Resolve(),
                icon = KitIcons.Get("UI/Commands/Settle"),
                action = () => Find.WindowStack.Add(new FloatMenu(works.Select(BesideOption).ToList())),
            };
            if (!Build.Finished) begin.Disable("PhobosPit_WorkPitFirst".Translate());
            yield return begin;
        }
        if (HasPress) yield return new Command_Toggle
        {
            defaultLabel = "PhobosPit_PressOn".Translate(), defaultDesc = "PhobosPit_PressOnDesc".Translate(Press!.rawPerKilogram.ToString("0.#").Named("RAW"), Kind.good.label.Named("WHAT"), PitWords.Many(Press.makes).Named("MADE")).Resolve(),
            icon = KitIcons.Or(Press.makes.uiIcon), defaultIconColor = Press.makes.uiIconColor, isActive = () => !pressOff, toggleAction = TogglePress,
        };
        if (HasStation) yield return new Command_Toggle
        {
            defaultLabel = "PhobosPit_PowerOn".Translate(), defaultDesc = "PhobosPit_PowerOnDesc".Translate(Kind.good.label.Named("WHAT"), Station!.rawPerKilowattDay.ToString("0").Named("RAW")).Resolve(),
            icon = KitIcons.Get("UI/Commands/DesirePower"), isActive = () => !powerOff, toggleAction = TogglePower,
        };
    }

    FloatMenuOption BesideOption(PitWork work) => BeginRefusal(work) is { } why ? new FloatMenuOption(work.label.CapitalizeFirst() + ": " + why, null)
        : new FloatMenuOption(work.label.CapitalizeFirst(), () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(work.description + "\n\n" + "PhobosPit_WorkStages".Translate().Resolve() + SiteBuild.StagesText(work.stages), () => Begin(work))));

    void ExposeWorks()
    {
        Scribe_Values.Look(ref pressBegun, "PhobosPit_PressBegun");
        Scribe_Values.Look(ref powerBegun, "PhobosPit_PowerBegun");
        PressBuild?.ExposeData();
        PowerBuild?.ExposeData();
        Scribe_Values.Look(ref pressOff, "PhobosPit_PressOff");
        Scribe_Values.Look(ref powerOff, "PhobosPit_PowerOff");
        Scribe_Values.Look(ref made, "PhobosPit_Made");
        Scribe_Values.Look(ref knownMade, "PhobosPit_KnownMade");
        Scribe_Values.Look(ref promised, "PhobosPit_Promised");
        Scribe_Values.Look(ref pressedLately, "PhobosPit_PressedLately");
        Scribe_Values.Look(ref burntToday, "PhobosPit_BurntToday");
        Scribe_Values.Look(ref burntLately, "PhobosPit_BurntLately");
    }
}
