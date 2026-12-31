using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Machines;
using Phobos.Framework.PowerLines;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Rules;
using RimWorld;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>
/// The dredger on a pit's floor (D'thorga Industry 0.18.0; docs/development/world/open-cut.md, HM376 to HM378). It makes the first few people there dig many times as fast, for as long as it has power and teeth, and
/// it reaches coal that lies too deep for them: what the field holds grows once, the day it is finished. It covers bare coal as fast as it digs, and is no use against a fire.
/// <para><b>Cost</b>: part of the pit's own hour and day; nothing of its own.</para>
/// </summary>
public partial class WorldObject_PhobosPit
{
    // What went through its wheel since its teeth were new, in kilograms, at the player's own pace of wear.
    double teethWorn;
    // How much of the day's hands was its doing.
    double dredgedToday;
    // How far the player has been told of its teeth: 0 not at all, 1 that they are blunt, 2 that they are gone.
    int toldTeeth;
    // Whether new teeth were asked for, and how that work stands.
    bool refitting;
    SiteBuild? refit; // not saved as such: made again from the Def, and it saves itself

    public PitDredger? Dredger => Kind.dredger;
    public bool HasDredger => SiteOf(Dredger) is { Stands: true };
    public bool DredgerOff => SiteOf(Dredger) is { off: true };
    SiteBuild? Refit => Dredger is { refit.Count: > 0 } dredger ? refit ??= new SiteBuild(dredger.refit, "PhobosPitTeeth") : null;

    /// <summary>What its teeth have left, 0 to 1.</summary>
    public double Teeth => Dredger is { } dredger ? PitDredgeRule.Teeth(teethWorn, dredger.teethLast) : 0.0;
    double TeethDo => ToolWearRule.WorkFactor(Teeth);

    /// <summary>Whether it would dig now if it had the power.</summary>
    bool DredgerReady => HasDredger && !DredgerOff && Digs && Room > 0.0 && !Burning && TeethDo > 0.0 && Manned;

    /// <summary>What it gives of its whole pace now, by its power and its teeth.</summary>
    PitDredge Dredge => DredgerReady ? new PitDredge(Dredger!.crew, Dredger.times, Powered * TeethDo) : default;

    /// <summary>Why it does not dig now, in words, or null while it does.</summary>
    internal string? DredgerIdle => DredgerOff ? "PhobosPit_DredgerOff".Translate().Resolve()
        : Teeth <= 0.0 ? "PhobosPit_DredgerNoTeeth".Translate().Resolve()
        : !Manned ? "PhobosPit_DredgerNobody".Translate(Dredger!.crew.ToString("0").Named("CREW")).Resolve()
        : !DredgerReady ? "PhobosPit_DredgerWaits".Translate().Resolve()
        : Powered <= 0.01f ? "PhobosPit_DredgerNoPower".Translate(LineText.Watts(Dredger!.watts).Named("WATTS")).Resolve() : null;

    /// <summary>It is finished: deeper coal lies open to it.</summary>
    void OpenDeeper(PitDredger dredger)
    {
        double whole = PitGround.Whole(def, Tile), gone = GameComponent_PhobosPits.Current?.Dug(def, Tile) ?? 0.0, before = held;
        // A pit made for trying it may stand where the seed laid nothing.
        if (whole <= 0.0) (whole, gone) = (held, 0.0);
        held = PitDredgeRule.Deeper(whole, dredger.deeper, gone, held);
        (warned, toldEnd, teethWorn, toldTeeth) = (false, false, 0.0, 0);
        bool more = held > before && Math.Abs(held + gone - whole * dredger.deeper) < 1.0;
        if (Seen.WantsResult("industry.pit-deeper", more)) Seen.Result("industry.pit-deeper", more, null, Label, null, new[] { new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("after", held), new KeyValuePair<string, double>("left", Left) });
    }

    /// <summary>What the day's digging did to its teeth.</summary>
    void DredgerDay(double brought, double hands)
    {
        double through = HasDredger ? PitDredgeRule.Through(brought, dredgedToday, hands) : 0.0;
        dredgedToday = 0.0;
        if (through <= 0.0) return;
        teethWorn += through * MachineWear.Factor;
        if (Seen.Wants("industry.pit-dredged")) Seen.Note("industry.pit-dredged", null, Label, null, new[] { new KeyValuePair<string, double>("kilograms", through), new KeyValuePair<string, double>("dug", brought), new KeyValuePair<string, double>("teeth", Teeth) });
        int now = Teeth <= 0.0 ? 2 : TeethDo < 1.0 ? 1 : 0;
        if (now <= toldTeeth) return;
        toldTeeth = now;
        Messages.Message((now == 2 ? "PhobosPit_TeethGone" : "PhobosPit_TeethBlunt").Translate(Label.Named("PIT"), Dredger!.refit[0].CostText.Named("COST")).Resolve(), this, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("industry.pit-teeth", null, now == 2 ? "gone" : "blunt")) Seen.Note("industry.pit-teeth", null, Label, now == 2 ? "gone" : "blunt", new[] { new KeyValuePair<string, double>("teeth", Teeth) });
    }

    // ---- New teeth ----

    /// <summary>Whether new teeth that were asked for can still be called off: nothing was brought for them.</summary>
    bool RefitOnlyAsked => refitting && Refit is { HoldsGoods: false } work && work.Wanting(nextStageOnly: true).Any();

    internal string? RefitRefusal => refitting ? RefitOnlyAsked ? null : "PhobosPit_TeethBegun".Translate().Resolve()
        : Teeth > 0.9 ? "PhobosPit_TeethSharp".Translate(PitWords.Percent(Teeth).Named("TEETH")).Resolve()
        : Site != null ? "PhobosPit_WorkOther".Translate(SiteLabel.Named("OTHER")).Resolve() : null;

    internal void AskRefit()
    {
        if (RefitRefusal != null || Refit == null) return;
        refitting = !refitting;
        if (refitting) Messages.Message("PhobosPit_TeethAsked".Translate(Label.Named("PIT"), Dredger!.refit[0].CostText.Named("COST")).Resolve(), this, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    void FinishRefit(bool built)
    {
        double before = Teeth;
        Refit!.Finish();
        // The next set begins at the beginning.
        Refit.FallBackTo(0);
        (refitting, teethWorn, toldTeeth) = (false, 0.0, 0);
        Messages.Message("PhobosPit_TeethNew".Translate(Label.Named("PIT")).Resolve(), this, MessageTypeDefOf.PositiveEvent, historical: false);
        if (built && Seen.Wants("industry.pit-teeth", null, "new")) Seen.Note("industry.pit-teeth", null, Label, "new", new[] { new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("teeth", Teeth) });
    }

    IEnumerable<Gizmo> DredgerGizmos()
    {
        if (!HasDredger) yield break;
        PitDredger dredger = Dredger!;
        yield return Switch(dredger, "PhobosPit_DredgerOnDesc".Translate(LineText.Watts(dredger.watts).Named("WATTS"), dredger.crew.ToString("0").Named("CREW"), dredger.times.ToString("0.#").Named("TIMES")), KitIcons.Get("Phobos/Industry/UI/Dredger", "UI/Designators/Mine"), UnityEngine.Color.white);
        var teeth = new Command_Action
        {
            defaultLabel = (refitting ? "PhobosPit_TeethCallOff" : "PhobosPit_TeethAsk").Translate(),
            defaultDesc = "PhobosPit_TeethDesc".Translate(PitWords.Percent(Teeth).Named("TEETH"), dredger.refit[0].CostText.Named("COST"), PitWords.Tonnes(dredger.teethLast).Named("TONNES")).Resolve(),
            icon = KitIcons.Get("Phobos/Industry/UI/DredgerTeeth", "UI/Designators/Mine"),
            action = AskRefit,
        };
        if (RefitRefusal is { } why) teeth.Disable(why);
        yield return teeth;
    }

    internal void DevTeeth(double left)
    {
        if (Dredger is { } dredger) teethWorn = (1.0 - left) * dredger.teethLast;
    }

    void ExposeDredger()
    {
        Scribe_Values.Look(ref teethWorn, "PhobosPit_TeethWorn");
        Scribe_Values.Look(ref dredgedToday, "PhobosPit_DredgedToday");
        Scribe_Values.Look(ref toldTeeth, "PhobosPit_ToldTeeth");
        Scribe_Values.Look(ref refitting, "PhobosPit_Refitting");
        Refit?.ExposeData();
    }
}
