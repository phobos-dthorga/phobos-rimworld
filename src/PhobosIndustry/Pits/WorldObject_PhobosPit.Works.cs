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
/// What stands beside a pit (D'thorga Industry 0.13.0; HM379 to HM383): a briquette works, where the field's coal will press, a power station, and since 0.17.0 a gas works that takes the briquettes.
/// Each is built in stages once the pit is finished, one after the other. All need somebody at the pit; none takes anybody from the digging.
/// <para><b>Who gets the station's power first</b> (0.17.0): the pit's own works, then the lines. What it cannot give them they ask of the lines, as any far place does.</para>
/// <para><b>Cost</b>: the station burns by the hour what was taken of it, and says once a day what it can promise until the next; the briquette works presses once a day. Nothing between.</para>
/// </summary>
public partial class WorldObject_PhobosPit : IPhobosPowerMaker
{
    List<PitSite>? sites; // not saved as such: made again from the Def, and each saves itself
    // What the works made and nobody has fetched, in kilograms.
    double made;
    double knownMade;
    // What the station can promise until the next day's sum, in watts.
    float promised;
    // What each has used lately in a day, for its smoke.
    double pressedLately, burntToday, burntLately;

    /// <summary>What the lines take of the station now; written by them, never saved.</summary>
    public float PowerSends { get; set; }

    List<PitSite> Sites => sites ??= Kind.Works.Select(static work => new PitSite(work)).ToList();
    PitSite? SiteOf(PitWork? work) => work == null ? null : Sites.Find(site => site.Work == work);

    public PitPress? Press => Kind.press;
    public PitPower? Station => Kind.power;
    public bool HasPress => SiteOf(Press) is { Stands: true };
    public bool HasStation => SiteOf(Station) is { Stands: true };
    public bool PressOff => SiteOf(Press) is { off: true };
    public bool StationOff => SiteOf(Station) is { off: true };
    public bool Pressing => HasPress && !PressOff;
    public double Made => made;
    double MadeRoom => Math.Max(0.0, (Press?.holds ?? 0f) - made);

    /// <summary>What is being built now: the pit itself, then whatever was begun beside it. Null with nothing to build.</summary>
    internal SiteBuild? Site => !Build.Finished ? Build : Sites.Find(static site => site.Open)?.Build ?? (refitting ? Refit : null);

    PitWork? WorkOf(SiteBuild site) => Sites.Find(one => one.Build == site)?.Work;

    /// <summary>What <see cref="Site"/> is called.</summary>
    internal string SiteLabel => Site is not { } site ? Label : WorkOf(site) is { } work ? work.label : site == Refit ? "PhobosPit_TeethWork".Translate().Resolve() : Label;

    /// <summary>Whether anybody is there to run what stands beside it.</summary>
    public bool Manned => hired > 0 || lodgers.Count > 0 || Camped().Any(static caravan => CaravanHands.All(caravan).Any());

    // ---- Building ----

    /// <summary>Why a work cannot be begun, or null.</summary>
    internal string? BeginRefusal(PitWork work)
    {
        if (!Build.Finished) return "PhobosPit_WorkPitFirst".Translate().Resolve();
        if (SiteOf(work) is not { } site) return "PhobosPit_WorkPitFirst".Translate().Resolve();
        if (site.begun) return (site.Stands ? "PhobosPit_WorkStands" : "PhobosPit_WorkBegun").Translate().Resolve();
        if (Site != null) return "PhobosPit_WorkOther".Translate(SiteLabel.Named("OTHER")).Resolve();
        if (work is PitPress or PitGas && !presses) return "PhobosPit_WorkNotThisCoal".Translate(Kind.good.label.Named("WHAT")).Resolve();
        if (work is PitGas && !HasPress) return "PhobosPit_WorkPressFirst".Translate((Press?.label ?? "").Named("PRESS")).Resolve();
        return work.research is { IsFinished: false } needs ? "PhobosPit_WorkResearch".Translate(needs.LabelCap.Named("PROJECT")).Resolve() : null;
    }

    internal void Begin(PitWork work)
    {
        if (BeginRefusal(work) != null || SiteOf(work) is not { } site) return;
        site.begun = true;
        Messages.Message("PhobosPit_WorkAsked".Translate(work.label.Named("WORK"), Label.Named("PIT"), work.stages[0].CostText.Named("COST")).Resolve(), this, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    void FinishWorkStage(SiteBuild site, bool built)
    {
        if (site.Stage is not { } stage || WorkOf(site) is not { } work) return;
        site.Finish();
        if (site.Finished)
        {
            if (work is PitDredger dredger) OpenDeeper(dredger);
            StationChanged();
            PromisePower();
        }
        TaggedString text = site.Stage is { } next ? "PhobosPit_WorkStageDone".Translate(work.label.Named("WORK"), Label.Named("PIT"), stage.label.Named("STAGE"), next.label.Named("NEXT"), next.CostText.Named("COST")) : DoneText(work);
        Find.LetterStack.ReceiveLetter((site.Finished ? "PhobosPit_WorkDoneLabel" : "PhobosPit_WorkStageDoneLabel").Translate(work.label.CapitalizeFirst().Named("WORK")), text, LetterDefOf.PositiveEvent, this);
        string which = work.Key.ToLowerInvariant() + (site.Finished ? " finished" : " stage");
        if (built && Seen.Wants("industry.pit-work", null, which)) Seen.Note("industry.pit-work", null, Label + ", " + stage.label, which, new[] { new KeyValuePair<string, double>("done", site.Done) });
    }

    /// <summary>What a finished work is good for, and what it still wants.</summary>
    TaggedString DoneText(PitWork work) => work switch
    {
        PitPress press => "PhobosPit_PressDone".Translate(Label.Named("PIT"), PitWords.Many(press.makes).Named("MADE")),
        PitGas gas => (gas.gasLine != null ? "PhobosPit_GasDone" : "PhobosPit_GasDoneChar").Translate(Label.Named("PIT"), PitWords.Many(Press!.makes).Named("MADE"), gas.makes.label.Named("CHAR"), LineText.Watts(gas.watts).Named("WATTS")),
        PitDredger dredger => "PhobosPit_DredgerDone".Translate(Label.Named("PIT"), PitWords.Tonnes(Left).Named("TONNES"), LineText.Watts(dredger.watts).Named("WATTS"), dredger.crew.ToString("0").Named("CREW"), dredger.times.ToString("0.#").Named("TIMES")),
        _ => "PhobosPit_PowerDone".Translate(Label.Named("PIT"), LineText.Watts(Station!.watts).Named("WATTS"), (OnLine ? "" : " " + "PhobosPit_PowerNoLine".Translate().Resolve()).Named("LINE")),
    };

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

    // ---- The station, and what the pit's works want (0.17.0) ----

    /// <summary>What it could give today, whoever takes it.</summary>
    float StationWatts => HasStation && !StationOff ? promised : 0f;

    /// <summary>What the works beside the pit want now, in watts, whether they get it or not.</summary>
    public float WorksWant => (GasReady ? Gas!.watts : 0f) + (DredgerReady ? Dredger!.watts : 0f);

    PitCurrent Current => PitGasRule.Current(StationWatts, WorksWant);

    public bool MakesPower => HasStation && !Destroyed;
    /// <summary>What is left of it for the lines.</summary>
    public float PowerWatts => (float)Current.ForLines;
    /// <summary>What the pit's own works take of it.</summary>
    public float OwnWatts => (float)Current.Own;
    /// <summary>What the works ask of the lines.</summary>
    public float WantsFromLines => (float)Current.FromLines;

    /// <summary>The part of the power they want that the works get, 0 to 1.</summary>
    public float Powered
    {
        get
        {
            float wants = WorksWant;
            if (wants <= 0f) return 1f;
            PitCurrent now = Current;
            float lines = now.FromLines <= 0.0 ? 0f : Mathf.Min((float)now.FromLines, WorldComponent_PhobosPowerLines.Current?.At(Tile)?.Gets ?? 0f);
            return Mathf.Clamp01(((float)now.Own + lines) / wants);
        }
    }

    /// <summary>An hour of what the lines and the pit's own works took, burnt. What a day promised is always there, so nothing goes out in the night.</summary>
    void BurnHour()
    {
        float own = OwnWatts, sent = Mathf.Min(PowerSends, PowerWatts);
        if (own + sent <= 0f) return;
        double burnt = Math.Min(store, PitRule.Burn(own + sent, 1.0, Station!.rawPerKilowattDay));
        store -= burnt;
        burntToday += burnt;
        if (sent > 0f && Seen.Wants("industry.pit-power")) Seen.Note("industry.pit-power", null, Label, null, new[]
        {
            new KeyValuePair<string, double>("watts", sent), new KeyValuePair<string, double>("burnt", burnt), new KeyValuePair<string, double>("left", store),
        });
        if (own > 0f && Seen.Wants("industry.pit-power", null, "own works")) Seen.Note("industry.pit-power", null, Label, "own works", new[] { new KeyValuePair<string, double>("watts", own), new KeyValuePair<string, double>("burnt", burnt) });
    }

    /// <summary>What it can promise from the store, once a day and whenever somebody asks it to begin.</summary>
    void PromisePower()
    {
        float now = HasStation && !StationOff && Manned ? (float)PitRule.Promise(store, Station!.watts, Station.rawPerKilowattDay) : 0f;
        if (Mathf.Approximately(now, promised)) return;
        promised = now;
        WorldComponent_PhobosPowerLines.Current?.Changed();
    }

    /// <summary>What the station may burn until tomorrow, which nothing else may take: 0 while it is off.</summary>
    double StationKeeps => HasStation && !StationOff ? PitRule.Burn(Station!.watts, 24.0, Station.rawPerKilowattDay) : 0.0;

    /// <summary>Switches a work off, or on again.</summary>
    internal void Toggle(PitWork work)
    {
        if (SiteOf(work) is not { } site) return;
        site.off = !site.off;
        if (work is PitPower) PromisePower();
        WorldComponent_PhobosPowerLines.Current?.Changed();
    }

    // ---- The day ----

    /// <summary>After the digging: the works presses what the station does not need until tomorrow, and the station says what it can give.</summary>
    void WorksDay()
    {
        double used = 0.0;
        if (Pressing && Manned)
        {
            double raw = store, before = made;
            (used, double pressed) = PitRule.Press(store, StationKeeps, Press!.rawPerDay, Press.rawPerKilogram, MadeRoom);
            store -= used;
            made += pressed;
            bool held = Math.Abs(raw - store - (made - before) * Press.rawPerKilogram) < 0.01;
            if (used > 0.0 && Seen.WantsResult("industry.pit-press", held)) Seen.Result("industry.pit-press", held, null, Label, null, new[] { new KeyValuePair<string, double>("raw", used), new KeyValuePair<string, double>("made", pressed) });
        }
        pressedLately += (used - pressedLately) / 15.0;
        burntLately += (burntToday - burntLately) / 15.0;
        burntToday = 0.0;
        GasDay();
        PromisePower();
    }

    /// <summary>The smoke of a quadrum's work beside the pit, as a part of a tile's pollution.</summary>
    internal double WorksSmoke => (HasPress ? Press!.smoke * Math.Min(1.0, pressedLately / Press.rawPerDay) : 0.0)
        + (HasStation ? Station!.smoke * Math.Min(1.0, burntLately / Math.Max(1e-6, PitRule.Burn(Station.watts, 24.0, Station.rawPerKilowattDay))) : 0.0)
        + (HasGas ? Gas!.smoke * Math.Min(1.0, gasLately / Gas.perDay) : 0.0);

    // ---- Buttons ----

    IEnumerable<Gizmo> WorksGizmos()
    {
        if (Sites.Exists(static site => !site.Stands))
        {
            var begin = new Command_Action
            {
                defaultLabel = "PhobosPit_Beside".Translate(),
                defaultDesc = "PhobosPit_BesideDesc".Translate(Sites.Select(static site => site.Work.label).ToCommaListOr().Named("WORKS")).Resolve(),
                icon = KitIcons.Get("UI/Commands/Settle"),
                action = () => Find.WindowStack.Add(new FloatMenu(Sites.Select(site => BesideOption(site.Work)).ToList())),
            };
            if (!Build.Finished) begin.Disable("PhobosPit_WorkPitFirst".Translate());
            yield return begin;
        }
        if (HasPress) yield return Switch(Press!, "PhobosPit_PressOnDesc".Translate(Press!.rawPerKilogram.ToString("0.#").Named("RAW"), Kind.good.label.Named("WHAT"), PitWords.Many(Press.makes).Named("MADE")), KitIcons.Or(Press.makes.uiIcon), Press.makes.uiIconColor);
        if (HasStation) yield return Switch(Station!, "PhobosPit_PowerOnDesc".Translate(Kind.good.label.Named("WHAT"), Station!.rawPerKilowattDay.ToString("0").Named("RAW")), KitIcons.Get("UI/Commands/DesirePower"), Color.white);
        foreach (Gizmo gizmo in GasGizmos()) yield return gizmo;
        foreach (Gizmo gizmo in DredgerGizmos()) yield return gizmo;
    }

    Command_Toggle Switch(PitWork work, TaggedString desc, Texture2D icon, Color colour) => new()
    {
        defaultLabel = ("PhobosPit_" + work.Key + "On").Translate(), defaultDesc = desc.Resolve(), icon = icon, defaultIconColor = colour,
        isActive = () => SiteOf(work) is { off: false }, toggleAction = () => Toggle(work),
    };

    FloatMenuOption BesideOption(PitWork work) => BeginRefusal(work) is { } why ? new FloatMenuOption(work.label.CapitalizeFirst() + ": " + why, null)
        : new FloatMenuOption(work.label.CapitalizeFirst(), () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(work.description + "\n\n" + "PhobosPit_WorkStages".Translate().Resolve() + SiteBuild.StagesText(work.stages), () => Begin(work))));

    void ExposeWorks()
    {
        // Each saves what it is under its own keys: PhobosPit_PressBegun, PhobosPitPressDone, PhobosPit_PressOff and so on.
        foreach (PitSite site in Sites) site.ExposeData();
        Scribe_Values.Look(ref made, "PhobosPit_Made");
        Scribe_Values.Look(ref knownMade, "PhobosPit_KnownMade");
        Scribe_Values.Look(ref promised, "PhobosPit_Promised");
        Scribe_Values.Look(ref pressedLately, "PhobosPit_PressedLately");
        Scribe_Values.Look(ref burntToday, "PhobosPit_BurntToday");
        Scribe_Values.Look(ref burntLately, "PhobosPit_BurntLately");
        ExposeGas();
    }
}
