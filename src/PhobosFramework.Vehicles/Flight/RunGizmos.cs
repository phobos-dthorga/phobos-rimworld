using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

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
        bool any = false, lines = false;
        List<PhobosAttackRunKindDef>? salvoes = null;
        foreach (RunWeapon weapon in AttackRunWeapons.Of(flight))
        {
            any = true;
            PhobosAttackRunKindDef kind = weapon.Kind;
            if (kind.shape == RunShape.GunLine) lines = true;
            else if (kind.salvoes.Count > 1 && salvoes?.Contains(kind) != true) (salvoes ??= new List<PhobosAttackRunKindDef>()).Add(kind);
            string key = weapon.Key;
            NamedArgument kindName = kind.label.Named("KIND"), name = weapon.Label.Named("WEAPON"), aboard = weapon.Rounds.Named("ROUNDS"),
                pass = weapon.PassMost.Named("PASS"), units = kind.unitsLabel.Named("UNITS");
            var run = new Command_Action
            {
                defaultLabel = "PhobosAttackRun_Button".Translate(weapon.Label.CapitalizeFirst().Named("WEAPON")),
                defaultDesc = kind.Targeted ? "PhobosAttackRun_ButtonDescTargets".Translate(who, kindName, name, aboard, pass, units)
                    : kind.shape != RunShape.GunLine ? "PhobosAttackRun_ButtonDescStores".Translate(who, kindName, name, aboard, pass, units)
                    : "PhobosAttackRun_ButtonDesc".Translate(who, kindName, name, aboard, pass),
                icon = weapon.Icon,
                action = () => PassTargeter.Begin(new PlacedAttackRun(flight, key)),
                onHover = () => AttackRunView.Example(flight, key),
            };
            if (flight.RunRefusal(weapon) is { } refused) run.Disable(refused);
            yield return run;
        }
        if (!any) yield break;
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
            defaultLabel = "PhobosAttackRun_SettingsChoices".Translate(Choices(flight, lines, salvoes).Named("CHOICES")),
            defaultDesc = "PhobosAttackRun_SettingsDesc".Translate(who),
            icon = Icon("RunSettings"),
            action = () => Find.WindowStack.Add(new FloatMenu(Options(flight, lines, salvoes))),
        };
    }

    /// <summary>The choices as they stand, in few words: the line where she has a gun, each kind's salvo, and whether she comes round again.</summary>
    static string Choices(CompPhobosFlight flight, bool lines, List<PhobosAttackRunKindDef>? salvoes)
    {
        var words = new List<string>();
        if (lines) words.Add((flight.RunDense ? "PhobosAttackRun_Dense" : "PhobosAttackRun_Thin").Translate().Resolve());
        for (int i = 0; salvoes != null && i < salvoes.Count; i++) words.Add(SalvoName(flight.SalvoFor(salvoes[i])));
        words.Add((flight.RunAgain ? "PhobosAttackRun_Again" : "PhobosAttackRun_Once").Translate().Resolve());
        return words.ToCommaList();
    }

    static List<FloatMenuOption> Options(CompPhobosFlight flight, bool lines, List<PhobosAttackRunKindDef>? salvoes)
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
        options.Add(new FloatMenuOption("PhobosAttackRun_OptionOnce".Translate(), () => flight.SetRunAgain(false)));
        options.Add(new FloatMenuOption("PhobosAttackRun_OptionAgain".Translate(), () => flight.SetRunAgain(true)));
        return options;
    }

    static string SalvoName(ReleaseSalvo salvo) => salvo switch
    {
        ReleaseSalvo.One => "PhobosAttackRun_SalvoOne".Translate().Resolve(),
        ReleaseSalvo.Pair => "PhobosAttackRun_SalvoPair".Translate().Resolve(),
        ReleaseSalvo.Half => "PhobosAttackRun_SalvoHalf".Translate().Resolve(),
        _ => "PhobosAttackRun_SalvoAll".Translate().Resolve(),
    };
}
