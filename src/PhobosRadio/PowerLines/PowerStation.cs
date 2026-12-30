using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Seen = Phobos.Radio.Seen;

namespace Phobos.Framework.PowerLines;

/// <summary>
/// A place on the world map that only makes power: a dam, a wind ridge, a geothermal field or a solar field (Framework 0.457.0; docs/development/remote-power.md, RP11; the owner's card of 4 Dec 2026, "All
/// four"). A caravan founds it, it is built in stages from what caravans bring, and a power line takes what it makes to whoever wants it. What the ground and the weather let it make is
/// <see cref="PowerStations"/>'.
/// <para>Cost: once a game hour, a look at who is on its tile while it is being built. What it makes is worked out when the lines are, and kept for 250 ticks.</para>
/// </summary>
public class WorldObject_PhobosPowerStation : WorldObject
{
    static readonly PhobosPowerStationExtension Defaults = new();

    SiteBuild? build;
    int tendedTick;

    float watts;
    int wattsTick = -999999;
    /// <summary>What the lines take of it now; written by <see cref="WorldComponent_PhobosPowerLines.Settle"/>, never saved.</summary>
    public float sends;
    Material? material;
    int materialFor = -1;

    public PhobosPowerStationExtension Kind => def.GetModExtension<PhobosPowerStationExtension>() ?? Defaults;
    public SiteBuild Build => build ??= new SiteBuild(Kind.stages, "PhobosPowerStation");
    List<Pawn> People => Find.WorldObjects.ObjectsAt(Tile).SelectMany(CaravanHands.At).ToList();
    public float DaysUntended => (Find.TickManager.TicksGame - tendedTick) / (float)GenDate.TicksPerDay;

    /// <summary>What is left of its output by wear, with the setting on.</summary>
    public float Sound => FrameworkMod.Settings.powerLinesWear ? (float)PowerStationRule.Sound(DaysUntended, Kind.graceDays, Kind.daysToLeast, Kind.leastSound) : 1f;

    /// <summary>What it makes now, in watts, whether anybody takes it or not.</summary>
    public float Watts
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (now - wattsTick < GenTicks.TickRareInterval && now >= wattsTick) return watts;
            wattsTick = now;
            return watts = Build.Standing is { makes: > 0f } standing ? PowerStations.Makes(Kind, Tile, GenTicks.TicksAbs) * standing.makes * Sound : 0f;
        }
    }

    public static WorldObject_PhobosPowerStation Found(WorldObjectDef kind, PlanetTile tile)
    {
        var station = (WorldObject_PhobosPowerStation)WorldObjectMaker.MakeWorldObject(kind);
        station.Tile = tile;
        station.SetFaction(Faction.OfPlayer);
        station.tendedTick = Find.TickManager.TicksGame;
        station.Build.Founded();
        Find.WorldObjects.Add(station);
        return station;
    }

    public override void SpawnSetup()
    {
        base.SpawnSetup();
        WorldComponent_PhobosPowerLines.Current?.StationsChanged();
    }

    public override void PostRemove()
    {
        base.PostRemove();
        WorldComponent_PhobosPowerLines.Current?.StationsChanged();
    }

    // ---- Building and upkeep ----

    protected override void Tick()
    {
        base.Tick();
        if (Destroyed || Build.Finished || (Find.TickManager.TicksGame + ID) % GenDate.TicksPerHour != 0) return;
        if (Build.Work(People, 1f / GenDate.HoursPerDay, Tile)) FinishStage(built: true);
    }

    internal void FinishStage(bool quietly = false, bool built = false)
    {
        if (Build.Stage is not { } stage) return;
        Build.Finish();
        tendedTick = Find.TickManager.TicksGame;
        Altered();
        if (quietly) return;
        string makes = "PhobosPowerStation_MakesNow".Translate(LineText.Watts(Watts).Named("WATTS")).Resolve() + (lines is { } at && at.TouchingAll(Tile).Any(static span => span.built) ? "" : " " + "PhobosPowerStation_NoLine".Translate().Resolve());
        Find.LetterStack.ReceiveLetter((Build.Finished ? "PhobosPowerStation_DoneLabel" : "PhobosPowerStation_StageDoneLabel").Translate(def.LabelCap.Named("KIND")), Build.Stage is { } next
            ? "PhobosPowerStation_StageDone".Translate(Label.Named("SITE"), stage.label.Named("STAGE"), next.label.Named("NEXT"), next.CostText.Named("COST"), makes.Named("MAKES"))
            : "PhobosPowerStation_Done".Translate(Label.Named("SITE"), makes.Named("MAKES")), LetterDefOf.PositiveEvent, this);
        if (built && Seen.Wants("framework.power-station", null, Kind.kind + (Build.Finished ? ".finished" : ".stage")))
            Seen.Note("framework.power-station", null, LabelCap + ", " + stage.label, Kind.kind + (Build.Finished ? ".finished" : ".stage"));
    }

    static WorldComponent_PhobosPowerLines? lines => WorldComponent_PhobosPowerLines.Current;

    void Altered()
    {
        wattsTick = -999999;
        lines?.Changed();
        Find.World.renderer.Notify_StaticWorldObjectPosChanged();
    }

    public string? ServiceRefusal(Caravan caravan)
    {
        if (Sound >= 0.999f) return "PhobosPowerStation_ServiceNotNeeded".Translate().Resolve();
        return Items.Stacks.Count(SiteBuild.Carried(caravan, ThingDefOf.ComponentIndustrial)) < Kind.serviceComponents
            ? "PhobosPowerStation_ServiceShort".Translate(Kind.serviceComponents.Named("COUNT")).Resolve() : null;
    }

    void Service(Caravan caravan)
    {
        if (ServiceRefusal(caravan) != null) return;
        Items.Stacks.Spend(SiteBuild.Carried(caravan, ThingDefOf.ComponentIndustrial), Kind.serviceComponents);
        tendedTick = Find.TickManager.TicksGame;
        Altered();
        Messages.Message("PhobosPowerStation_Serviced".Translate(caravan.LabelCap.Named("CARAVAN"), Label.Named("SITE")), this, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("framework.power-station", null, "serviced")) Seen.Note("framework.power-station", null, LabelCap, "serviced");
    }

    /// <summary>Whether enemies would find anything here to pull down, with nobody in their way.</summary>
    public bool WorthWrecking => Build.Done > Kind.stagesThatStay && People.Count == 0;

    /// <summary>Enemies pull down what they can.</summary>
    public void Wreck(Faction enemies)
    {
        Build.FallBackTo(Kind.stagesThatStay);
        Altered();
        Find.LetterStack.ReceiveLetter("PhobosPowerStation_WreckedLabel".Translate(def.LabelCap.Named("KIND")),
            "PhobosPowerStation_Wrecked".Translate(enemies.Name.Named("FACTION"), Label.Named("SITE"), Build.Stage!.label.Named("NEXT"), Build.Stage.CostText.Named("COST")), LetterDefOf.NegativeEvent, this);
        if (Seen.Wants("framework.power-station", null, "wrecked")) Seen.Note("framework.power-station", null, LabelCap + ", " + enemies.Name, "wrecked");
    }

    // ---- What the player sees ----

    public override string GetInspectString()
    {
        var said = new List<string>();
        if (base.GetInspectString() is { Length: > 0 } text) said.Add(text);
        if (Build.Standing is { makes: > 0f } standing)
        {
            said.Add("PhobosPowerStation_Makes".Translate(LineText.Watts(Watts).Named("WATTS"), LineText.Watts(sends).Named("SENT"), LineText.Watts(PowerStations.Most(Kind, Tile) * standing.makes).Named("MOST")).Resolve());
            said.Add(PowerStations.WhyNow(Kind, Tile));
            if (Sound < 0.999f) said.Add("PhobosPowerStation_Worn".Translate(Sound.ToStringPercent().Named("SHARE")).Resolve());
            if (lines is { } at && !at.TouchingAll(Tile).Any(static span => span.built)) said.Add("PhobosPowerStation_NoLine".Translate().Resolve());
        }
        if (!Build.Finished) said.Add(Build.StageText(People, Tile));
        return string.Join("\n", said);
    }

    public override Texture2D ExpandingIcon => (Build.Picture.NullOrEmpty() ? null : ContentFinder<Texture2D>.Get(Build.Picture, reportFailure: false)) ?? base.ExpandingIcon;

    public override Material Material
    {
        get
        {
            if (material != null && materialFor == Build.Done) return material;
            materialFor = Build.Done;
            return material = MaterialPool.MatFrom(ExpandingIcon, ShaderDatabase.WorldOverlayTransparentLit, Color.white, WorldMaterials.WorldObjectRenderQueue);
        }
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (lines is { } at)
        {
            yield return LineButtons.Plan(at, Tile);
            yield return LineButtons.Open();
        }
        yield return new Command_Action
        {
            defaultLabel = "PhobosPowerStation_GiveUp".Translate(),
            defaultDesc = "PhobosPowerStation_GiveUpDesc".Translate(Label.Named("SITE")),
            icon = LineTextures.GiveUp,
            action = () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosPowerStation_GiveUpConfirm".Translate(Label.Named("SITE")), Destroy, destructive: true)),
        };
        if (!DebugSettings.ShowDevGizmos) yield break;
        if (!Build.Finished) yield return new Command_Action { defaultLabel = "DEV: Finish this stage", action = () => FinishStage() };
        yield return new Command_Action
        {
            defaultLabel = "DEV: Nobody came for 90 days",
            action = () =>
            {
                tendedTick = Find.TickManager.TicksGame - 90 * GenDate.TicksPerDay;
                Altered();
            },
        };
        if (Build.Done > Kind.stagesThatStay && Find.FactionManager.AllFactionsVisible.FirstOrDefault(static faction => faction.HostileTo(Faction.OfPlayer)) is { } enemies)
            yield return new Command_Action { defaultLabel = "DEV: Enemies wreck it", action = () => Wreck(enemies) };
    }

    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        foreach (Gizmo gizmo in base.GetCaravanGizmos(caravan)) yield return gizmo;
        if (!caravan.IsPlayerControlled) yield break;
        if (Build.HandOverButton(caravan, this, LineTextures.HandOver) is { } give) yield return give;
        if (Build.TakeBackButton(caravan, this) is { } back) yield return back;
        if (!FrameworkMod.Settings.powerLinesWear || Build.Standing is not { makes: > 0f }) yield break;
        var service = new Command_Action
        {
            defaultLabel = "PhobosPowerStation_Service".Translate(),
            defaultDesc = "PhobosPowerStation_ServiceDesc".Translate(Label.Named("SITE"), Kind.serviceComponents.Named("COUNT"), Kind.graceDays.ToString("0").Named("DAYS")),
            icon = LineTextures.Service,
            action = () => Service(caravan),
        };
        if (ServiceRefusal(caravan) is { } why) service.Disable(why);
        yield return service;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Build.ExposeData();
        Scribe_Values.Look(ref tendedTick, "PhobosPowerStationTended");
    }
}
