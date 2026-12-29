using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Defs;
using Phobos.Framework.Environment;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using Phobos.Framework.WorldMap;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>
/// The figures of treaties that limit launchers, and of sealing one (Framework 0.981.0; WM15 to WM19 in docs/development/strategic-submarine-world.md). One Def; the first loaded
/// wins.
/// </summary>
public class PhobosLauncherLimitRulesDef : PhobosRulesDef
{
    public LauncherLimitFigures figures = new();

    /// <summary>What sealing one bay takes. Opening it again takes none, and gives none back.</summary>
    public List<ThingDefCountClass> sealing = new();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (figures.Error() is { } wrong) yield return wrong;
    }
}

/// <summary>
/// The sealing of launch bays (Framework 0.981.0; WM19 in docs/development/strategic-submarine-world.md), a silo's one or a boat's tubes: builders bring steel and close one
/// bay at a time, by the jobs that fit an upgrade (<see cref="IBuildingWork"/>), and open it again the same way. A sealed bay takes no load, launches nothing, and does not count
/// under a treaty. A boat's tubes are worked where builders can stand beside her, so on a map and not under water.
/// <para>Cost: it joins the map's list of builders' work only while there is some. Saved by whoever carries it.</para>
/// </summary>
public sealed class BaySealWork : MendWork, IBuildingWork
{
    readonly ThingWithComps building;
    readonly int bays;
    readonly Func<int, bool> empty;
    List<int> states = new();
    /// <summary>The bays being opened whose opening the treaty partners are to be told of.</summary>
    List<int> tellOf = new();
    /// <summary>The bay at work, or -1.</summary>
    int current = -1;

    /// <param name="building">The silo or the boat.</param>
    /// <param name="bays">How many bays it has.</param>
    /// <param name="empty">Whether a bay holds nothing: only an empty one is sealed.</param>
    public BaySealWork(ThingWithComps building, int bays, Func<int, bool> empty)
    {
        this.building = building;
        this.bays = bays;
        this.empty = empty;
    }

    static PhobosLauncherLimitRulesDef Rules => PhobosRulesDef.Current<PhobosLauncherLimitRulesDef>();

    public BayState this[int bay] => bay >= 0 && bay < states.Count ? (BayState)states[bay] : BayState.Open;

    /// <summary>Whether a bay takes loads.</summary>
    public bool IsOpen(int bay) => this[bay] == BayState.Open;

    void Set(int bay, BayState state)
    {
        while (states.Count <= bay) states.Add((int)BayState.Open);
        states[bay] = (int)state;
        Join();
    }

    // ---- What the player orders ----

    /// <summary>Why a bay cannot be sealed, or null.</summary>
    public string? SealRefusal(int bay) => empty(bay) ? null : "PhobosBaySeal_NotEmpty".Translate().Resolve();

    public void Seal(int bay)
    {
        if (this[bay] == BayState.Open && SealRefusal(bay) == null) Set(bay, BayState.Sealing);
    }

    /// <summary>
    /// Seals an open, empty bay as its maker hands the thing over (Framework 0.983.0; SO22 in docs/development/strategic-submarine-order.md): no builders, nothing
    /// brought, no message, and nobody told, for it is not yet anybody's to count. False for a bay that holds something or is not open.
    /// </summary>
    public bool SealAsBuilt(int bay)
    {
        if (bay < 0 || bay >= bays || this[bay] != BayState.Open || SealRefusal(bay) != null) return false;
        Set(bay, BayState.Sealed);
        return true;
    }

    /// <summary>Has a sealed bay opened. <paramref name="tell"/>: those the colony has a treaty with are told as it is done.</summary>
    public void Open(int bay, bool tell)
    {
        if (this[bay] != BayState.Sealed) return;
        tellOf.Remove(bay);
        if (tell) tellOf.Add(bay);
        Set(bay, BayState.Opening);
    }

    /// <summary>Why an order cannot be taken back now, or null: at sea there is nowhere to put down what was brought for it.</summary>
    public string? StopRefusal(int bay) => current == bay && building.MapHeld == null && Rules.sealing.Any(each => Delivered(each.thingDef) > 0)
        ? "PhobosBaySeal_StopAtSea".Translate().Resolve() : null;

    /// <summary>Takes back an order not yet done: the bay stays as it was, and what was brought for it is put down.</summary>
    public void Stop(int bay)
    {
        if (this[bay] is not (BayState.Sealing or BayState.Opening) || StopRefusal(bay) != null) return;
        if (current == bay) StopWork(building.MapHeld);
        tellOf.Remove(bay);
        Set(bay, this[bay] == BayState.Sealing ? BayState.Open : BayState.Sealed);
    }

    // ---- As the builders' jobs see it ----

    /// <summary>The bay at work: the first that waits, once the last is done.</summary>
    int Current
    {
        get
        {
            if (current >= 0 && this[current] is BayState.Sealing or BayState.Opening) return current;
            current = -1;
            for (int bay = 0; bay < Math.Min(bays, states.Count) && current < 0; bay++)
                if (this[bay] is BayState.Sealing or BayState.Opening) current = bay;
            return current;
        }
    }

    bool Within => building.Spawned && LaunchPoints.HullOf(building) is not { HiddenFromAbove: true };

    public override ThingWithComps Building => building;
    public override int SkillNeeded => Rules.figures.baySkill;
    public override float Progress => Mathf.Clamp01(workDone / Rules.figures.bayWork);
    public override bool ReadyForWork => Within && Current >= 0 && Missing().Count == 0;
    bool IBuildingWork.WantsMaterials => Within && Current >= 0 && this[Current] == BayState.Sealing && Missing().Count > 0;

    public override List<(ThingDef what, int count)> Missing() => Current < 0 || this[Current] != BayState.Sealing ? new List<(ThingDef, int)>()
        : MissingOf(Rules.sealing.Select(static each => (each.thingDef, each.count)).ToList());

    public override bool Work(Pawn pawn, float amount)
    {
        if (!ReadyForWork) return false;
        workDone += amount;
        if (workDone < Rules.figures.bayWork) return false;
        Finish();
        return true;
    }

    /// <summary>The bay at work is done, whatever was left to do. For the builder who finishes it, and for the dev action.</summary>
    internal void Finish()
    {
        int bay = Current;
        if (bay < 0) return;
        bool sealing = this[bay] == BayState.Sealing, told = tellOf.Remove(bay);
        Finished();
        Set(bay, sealing ? BayState.Sealed : BayState.Open);
        Messages.Message((sealing ? "PhobosBaySeal_Sealed" : "PhobosBaySeal_Opened").Translate(BaySealing.NameOf(building, bay).Named("BAY")), building, MessageTypeDefOf.TaskCompletion,
            historical: false);
        if (sealing) LauncherLimits.Sealed(building, bay);
        else LauncherLimits.Opened(building, bay, told);
        string how = sealing ? "sealed" : told ? "opened, told" : "opened";
        if (Seen.Wants("framework.bay-sealed", building, how))
            Seen.Note("framework.bay-sealed", building, BaySealing.NameOf(building, bay), how,
                new[] { new KeyValuePair<string, double>("counted", Knowledge.KnownArms.Counted(building)), new KeyValuePair<string, double>("bays", Knowledge.KnownArms.Launchers(building)) });
    }

    protected override void Cleared() => current = -1;

    // ---- On the map, and saved ----

    /// <summary>Joins the map's list of builders' work while there is some, and leaves it when there is none. Call as the thing spawns, too.</summary>
    public void Join()
    {
        if (building.Spawned && Current >= 0) MapRegistry<IBuildingWork>.Add(building.Map, this);
        else MapRegistry<IBuildingWork>.Remove(building.MapHeld, this);
    }

    /// <summary>Call as the thing leaves a map.</summary>
    public void Leave(Map map) => MapRegistry<IBuildingWork>.Remove(map, this);

    /// <summary>Call as the thing is destroyed: what was brought is put down beside it.</summary>
    public void Gone(Map? map)
    {
        if (map != null) StopWork(map);
    }

    /// <summary>Saves it under the carrier's own words. Nothing is written for a thing whose bays are all open.</summary>
    public void Expose(string key)
    {
        if (Scribe.mode == LoadSaveMode.Saving && states.All(static state => state == (int)BayState.Open)) return;
        Scribe_Collections.Look(ref states, key + "States", LookMode.Value);
        Scribe_Collections.Look(ref tellOf, key + "Tell", LookMode.Value);
        ExposeWork(key + "Work", key + "Brought");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        states ??= new List<int>();
        if (states.Count > bays) states.RemoveRange(bays, states.Count - bays);
        tellOf ??= new List<int>();
    }
}

/// <summary>A comp whose launch bays can be sealed: a strike silo, or a boat with tubes (Framework 0.981.0).</summary>
public interface ISealedBays
{
    BaySealWork Seal { get; }
}

/// <summary>What can be done with one bay now: the button's words, its tip, why not (or null), and the order.</summary>
public readonly record struct BayOrder(string Label, string Desc, string? Why, Action Do);

/// <summary>The one order each bay has, worded alike on a silo and in a boat's window. Presentation only: the orders are <see cref="BaySealWork"/>'s.</summary>
public static class BaySealing
{
    /// <summary>A bay as it is called inside a sentence: "strike silo 3", "tube 2 of the Tauryk".</summary>
    public static string NameOf(Thing thing, int bay)
    {
        if (LaunchPoints.HullOf(thing) is { } hull) return hull.LaunchPoints.FirstOrDefault(point => point.Slot == bay)?.PadName ?? thing.LabelShort;
        return (thing as ThingWithComps)?.AllComps.OfType<IPhobosLaunchPoint>().FirstOrDefault()?.PadName ?? thing.LabelShort;
    }

    public static BayOrder OrderFor(BaySealWork work, int bay) => work[bay] switch
    {
        BayState.Sealing => new BayOrder("PhobosBaySeal_StopSealing".Translate().Resolve(), "PhobosBaySeal_StopSealingDesc".Translate().Resolve(), work.StopRefusal(bay), () => work.Stop(bay)),
        BayState.Opening => new BayOrder("PhobosBaySeal_StopOpening".Translate().Resolve(), "PhobosBaySeal_StopOpeningDesc".Translate().Resolve(), null, () => work.Stop(bay)),
        BayState.Sealed => new BayOrder("PhobosBaySeal_Open".Translate().Resolve(), "PhobosBaySeal_OpenDesc".Translate().Resolve(), null, () => AskOpen(work, bay)),
        _ => new BayOrder("PhobosBaySeal_Seal".Translate().Resolve(), "PhobosBaySeal_SealDesc".Translate(Costs().Named("COST")).Resolve(), work.SealRefusal(bay), () => work.Seal(bay)),
    };

    static string Costs() => PhobosRulesDef.Current<PhobosLauncherLimitRulesDef>().sealing.Select(static each => each.count + " " + each.thingDef.label).ToCommaList(useAnd: true);

    /// <summary>The button of a silo.</summary>
    public static Gizmo Button(BaySealWork work)
    {
        BayOrder order = OrderFor(work, 0);
        var button = new Command_Action { defaultLabel = order.Label, defaultDesc = order.Desc, icon = work.IsOpen(0) ? StrikeIcons.SealBay : StrikeIcons.OpenBay, action = order.Do };
        if (order.Why != null) button.Disable(order.Why);
        return button;
    }

    /// <summary>What a bay's state adds to an inspect line or a list; null for an open one.</summary>
    public static string? StateText(BaySealWork work, int bay) => work[bay] switch
    {
        BayState.Sealing => "PhobosBaySeal_StateSealing".Translate().Resolve(),
        BayState.Sealed => "PhobosBaySeal_StateSealed".Translate().Resolve(),
        BayState.Opening => "PhobosBaySeal_StateOpening".Translate().Resolve(),
        _ => null,
    };

    /// <summary>With no treaty that counts launchers it is opened at once; with one, the colony first says whether its partners are told (WM19).</summary>
    static void AskOpen(BaySealWork work, int bay)
    {
        List<PhobosTreaty> pacts = LauncherLimits.On(work.Building.Faction).ToList();
        if (pacts.Count == 0)
        {
            work.Open(bay, tell: false);
            return;
        }
        NamedArgument who = pacts.Select(static pact => pact.with!.Name).ToCommaList(useAnd: true).Named("FACTIONS");
        string tell = "PhobosBaySeal_OpenTell".Translate(who).Resolve();
        string? why = LauncherLimits.TellRefusal(work.Building.Faction);
        Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
        {
            why == null ? new FloatMenuOption(tell, () => work.Open(bay, tell: true)) : new FloatMenuOption(tell + " (" + why + ")", null),
            new("PhobosBaySeal_OpenSilent".Translate(who).Resolve(), () => work.Open(bay, tell: false)),
        }));
    }
}
