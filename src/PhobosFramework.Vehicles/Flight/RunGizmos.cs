using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A run's button, with that weapon's own choices on a right-click where it has any (Framework 0.962.0).</summary>
public sealed class Command_PhobosRun : Command_Action
{
    public Func<IEnumerable<FloatMenuOption>>? Choices;

    public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions => Choices?.Invoke() ?? base.RightClickFloatMenuOptions;
}

/// <summary>
/// The attack run buttons on an aircraft's bar (Framework 0.876.0; docs/development/aircraft-attack-runs.md, AR1): one for each weapon that takes a
/// run, shown on the ground too, greyed with its reason; Break off while a run is ordered; and the player's choices, those her weapons ask for and no
/// others. Nothing is shown on an aircraft with no such weapon. Presentation only.
/// </summary>
public static class RunGizmos
{
    static Texture2D Icon(string name) => SystemIcons.For("Phobos/VehicleSystems/Flight/" + name);

    public static IEnumerable<Gizmo> Of(CompPhobosFlight flight)
    {
        VehiclePawn vehicle = flight.Vehicle;
        NamedArgument who = vehicle.LabelShort.Named("VEHICLE");
        bool any = false, lines = false, heavy = false;
        List<PhobosAttackRunKindDef>? salvoes = null, circles = null;
        foreach (RunWeapon weapon in AttackRunWeapons.Of(flight))
        {
            any = true;
            PhobosAttackRunKindDef kind = weapon.Kind;
            bool large = kind.shape == RunShape.Heavy;
            heavy |= large;
            if (kind.shape == RunShape.GunLine) lines = true;
            else if (kind.salvoes.Count > 1 && salvoes?.Contains(kind) != true) (salvoes ??= new List<PhobosAttackRunKindDef>()).Add(kind);
            string key = weapon.Key;
            if (kind.circleReachCells > 0f && circles?.Contains(kind) != true) (circles ??= new List<PhobosAttackRunKindDef>()).Add(kind);
            if (weapon is RunStore store && flight.FromCircle(kind))
            {
                yield return FromCircle(flight, store).In(BarFamilyDefOf.PhobosBar_AttackRuns, "run." + key);
                continue;
            }
            NamedArgument kindName = kind.label.Named("KIND"), name = weapon.Label.Named("WEAPON"), aboard = weapon.Rounds.Named("ROUNDS"),
                pass = weapon.PassMost.Named("PASS"), units = kind.unitsLabel.Named("UNITS");
            var run = new Command_PhobosRun
            {
                Choices = large ? () => BurstOptions(flight) : kind.circleReachCells > 0f ? () => CircleOptions(flight, kind) : null,
                defaultLabel = "PhobosAttackRun_Button".Translate(weapon.Label.CapitalizeFirst().Named("WEAPON")),
                defaultDesc = kind.Targeted ? "PhobosAttackRun_ButtonDescTargets".Translate(who, kindName, name, aboard, pass, units)
                    : large ? "PhobosBurst_ButtonDesc".Translate(who, name, BurstName(flight.BurstOnGround).Named("BURST"), aboard)
                    : kind.shape != RunShape.GunLine ? "PhobosAttackRun_ButtonDescStores".Translate(who, kindName, name, aboard, pass, units)
                    : "PhobosAttackRun_ButtonDesc".Translate(who, kindName, name, aboard, pass),
                icon = weapon.Icon,
                action = () => PassTargeter.Begin(new PlacedAttackRun(flight, key)),
                onHover = () => AttackRunView.Example(flight, key),
            };
            if (kind.circleReachCells > 0f)
                run.defaultDesc += "\n\n" + "PhobosCircle_SetToRun".Translate(kind.circleReachCells.ToString("0").Named("REACH")).Resolve();
            if (flight.RunRefusal(weapon) is { } refused) run.Disable(refused);
            yield return run.In(BarFamilyDefOf.PhobosBar_AttackRuns, "run." + key);
        }
        if (!any) yield break;
        if (flight.CircleAims.Count > 0)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosCircle_Cancel".Translate(),
                defaultDesc = "PhobosCircle_CancelDesc".Translate(who, flight.CircleAims.Count.Named("COUNT")),
                icon = Icon("BreakOff"),
                action = flight.CancelCircle,
            };
        }
        if (flight.Run != null)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosAttackRun_BreakOff".Translate(),
                defaultDesc = "PhobosAttackRun_BreakOffDesc".Translate(who),
                icon = Icon("BreakOff"),
                action = flight.BreakOff,
            };
        }
        yield return new Command_Action
        {
            defaultLabel = "PhobosAttackRun_SettingsChoices".Translate(Choices(flight, lines, heavy, salvoes).Named("CHOICES")),
            defaultDesc = "PhobosAttackRun_SettingsDesc".Translate(who),
            icon = Icon("RunSettings"),
            action = () => Find.WindowStack.Add(new FloatMenu(Options(flight, lines, heavy, salvoes, circles))),
        }.In(BarFamilyDefOf.PhobosBar_AttackRuns, "run.settings");
    }

    /// <summary>The button of a weapon let go from wherever she flies (Framework 0.1013.0; GS37). Its description says which way it is set.</summary>
    static Command_PhobosRun FromCircle(CompPhobosFlight flight, RunStore weapon)
    {
        PhobosAttackRunKindDef kind = weapon.Kind;
        string key = weapon.Key;
        var button = new Command_PhobosRun
        {
            Choices = () => CircleOptions(flight, kind),
            defaultLabel = "PhobosCircle_Button".Translate(weapon.Label.CapitalizeFirst().Named("WEAPON")),
            defaultDesc = "PhobosCircle_ButtonDesc".Translate(flight.Vehicle.LabelShort.Named("VEHICLE"), weapon.Label.Named("WEAPON"), kind.circleReachCells.ToString("0").Named("REACH"),
                weapon.Figures.reachCells.ToString("0").Named("RUNREACH"), weapon.Rounds.Named("ROUNDS"), kind.unitsLabel.Named("UNITS"), kind.maxTargets.Named("MOST")),
            icon = weapon.Icon,
            action = () => PassTargeter.Begin(new PlacedCircleRelease(flight, key)),
            onHover = () => AttackRunView.Ring(flight, kind.circleReachCells),
        };
        if (flight.CircleRefusal(weapon) is { } refused) button.Disable(refused);
        return button;
    }

    /// <summary>How one kind is let go: from wherever she flies, or on a run.</summary>
    static IEnumerable<FloatMenuOption> CircleOptions(CompPhobosFlight flight, PhobosAttackRunKindDef kind)
    {
        NamedArgument units = kind.unitsLabel.CapitalizeFirst().Named("UNITS");
        yield return new FloatMenuOption("PhobosCircle_OptionCircle".Translate(units), () => flight.SetFromCircle(kind, true));
        yield return new FloatMenuOption("PhobosCircle_OptionRun".Translate(units), () => flight.SetFromCircle(kind, false));
    }

    /// <summary>The choices as they stand, in few words: the line where she has a gun, each kind's salvo, where a heavy bomb bursts, and whether she comes round again.</summary>
    static string Choices(CompPhobosFlight flight, bool lines, bool heavy, List<PhobosAttackRunKindDef>? salvoes)
    {
        var words = new List<string>();
        if (lines) words.Add((flight.RunDense ? "PhobosAttackRun_Dense" : "PhobosAttackRun_Thin").Translate().Resolve());
        for (int i = 0; salvoes != null && i < salvoes.Count; i++) words.Add(SalvoName(flight.SalvoFor(salvoes[i])));
        if (heavy) words.Add(BurstName(flight.BurstOnGround));
        words.Add((flight.RunAgain ? "PhobosAttackRun_Again" : "PhobosAttackRun_Once").Translate().Resolve());
        return words.ToCommaList();
    }

    static List<FloatMenuOption> Options(CompPhobosFlight flight, bool lines, bool heavy, List<PhobosAttackRunKindDef>? salvoes, List<PhobosAttackRunKindDef>? circles)
    {
        var options = new List<FloatMenuOption>();
        if (lines)
        {
            options.Add(new FloatMenuOption("PhobosAttackRun_OptionDense".Translate(), () => flight.SetRunDense(true)));
            options.Add(new FloatMenuOption("PhobosAttackRun_OptionThin".Translate(), () => flight.SetRunDense(false)));
        }
        for (int i = 0; salvoes != null && i < salvoes.Count; i++)
        {
            PhobosAttackRunKindDef kind = salvoes[i];
            foreach (ReleaseSalvo salvo in kind.salvoes)
            {
                options.Add(new FloatMenuOption("PhobosAttackRun_OptionSalvo".Translate(kind.label.Named("KIND"), SalvoName(salvo).Named("SALVO")),
                    () => flight.SetSalvo(kind, salvo)));
            }
        }
        if (heavy) options.AddRange(BurstOptions(flight));
        for (int i = 0; circles != null && i < circles.Count; i++) options.AddRange(CircleOptions(flight, circles[i]));
        options.Add(new FloatMenuOption("PhobosAttackRun_OptionOnce".Translate(), () => flight.SetRunAgain(false)));
        options.Add(new FloatMenuOption("PhobosAttackRun_OptionAgain".Translate(), () => flight.SetRunAgain(true)));
        return options;
    }

    /// <summary>Where her heavy bombs burst (Framework 0.962.0; RB19): above the ground, or on it.</summary>
    static IEnumerable<FloatMenuOption> BurstOptions(CompPhobosFlight flight)
    {
        yield return new FloatMenuOption("PhobosBurst_OptionAbove".Translate(), () => flight.SetBurstOnGround(false));
        yield return new FloatMenuOption("PhobosBurst_OptionGround".Translate(), () => flight.SetBurstOnGround(true));
    }

    static string BurstName(bool onGround) => (onGround ? "PhobosBurst_ChoiceGround" : "PhobosBurst_ChoiceAbove").Translate().Resolve();

    static string SalvoName(ReleaseSalvo salvo) => salvo switch
    {
        ReleaseSalvo.One => "PhobosAttackRun_SalvoOne".Translate().Resolve(),
        ReleaseSalvo.Pair => "PhobosAttackRun_SalvoPair".Translate().Resolve(),
        ReleaseSalvo.Half => "PhobosAttackRun_SalvoHalf".Translate().Resolve(),
        _ => "PhobosAttackRun_SalvoAll".Translate().Resolve(),
    };
}
