using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldLines;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>
/// The gas works beside a pit (D'thorga Industry 0.17.0; docs/development/world/open-cut.md, HM382 and HM383): briquettes into town gas, which goes home by a pipe across the world map, or into char, with
/// a little gas. It holds only a few hours' gas, so run for gas it makes no more than is taken. <b>The pit is an end of that pipe itself</b> (<see cref="IPhobosPipeEnd"/>): it has no map for a pump to stand on.
/// <para><b>Cost</b>: one small sum an hour while it stands.</para>
/// </summary>
public partial class WorldObject_PhobosPit : IPhobosPipeEnd
{
    // Whether the player has it make char; without a pipe for the gas it always does.
    bool wantsChar;
    // Char that lies there, and gas in its holder, in kilograms.
    double charred;
    double knownCharred;
    double gasHeld;
    // Briquettes used today, and lately in a day, for its smoke.
    double gasToday, gasLately;
    // What the pipe took in the last hour, in kilograms.
    float gasSent;

    public PitGas? Gas => Kind.gas;
    public bool HasGas => SiteOf(Gas) is { Stands: true };
    public bool GasOff => SiteOf(Gas) is { off: true };
    /// <summary>Whether it is run for char now.</summary>
    public bool MakesChar => wantsChar || Gas?.gasLine == null;
    public double Charred => charred;
    public double GasHeld => gasHeld;
    /// <summary>What goes away by the pipe in a day, at the last hour's pace.</summary>
    public double GasSentPerDay => gasSent * GenDate.HoursPerDay;
    double GasRoom => Math.Max(0.0, (Gas?.gasHolds ?? 0f) - gasHeld);
    double CharRoom => Math.Max(0.0, (Gas?.holds ?? 0f) - charred);

    /// <summary>Whether it would run now if it had the power.</summary>
    bool GasReady => HasGas && !GasOff && made >= 1.0 && (MakesChar ? CharRoom >= 1.0 : GasRoom >= 1.0) && Manned;

    /// <summary>What it takes in a day, which nobody but a caravan may take from it: 0 while it is off.</summary>
    double GasKeeps => HasGas && !GasOff ? Gas!.perDay : 0.0;

    /// <summary>Why it makes nothing now, in words, or null while it does.</summary>
    internal string? GasIdle => GasOff ? "PhobosPit_GasOff".Translate().Resolve()
        : !Manned ? "PhobosPit_GasNobody".Translate().Resolve()
        : made < 1.0 ? "PhobosPit_GasNothing".Translate(PitWords.Many(Press!.makes).Named("MADE")).Resolve()
        : !GasReady ? (MakesChar ? "PhobosPit_GasCharFull" : "PhobosPit_GasFull").Translate().Resolve()
        : Powered <= 0.01f ? "PhobosPit_GasNoPower".Translate(Phobos.Framework.PowerLines.LineText.Watts(Gas!.watts).Named("WATTS")).Resolve() : null;

    void GasHour()
    {
        if (!GasReady) return;
        PitGas works = Gas!;
        bool forChar = MakesChar;
        double before = made, share = Powered;
        GasRun run = PitGasRule.Run(made, works.perDay, 1.0, share, forChar ? works.charEach : 0.0, forChar ? works.charGasEach : works.gasEach, CharRoom, works.gasLine == null ? 0.0 : GasRoom);
        if (run.Used <= 0.0) return;
        made -= run.Used;
        charred += run.Char;
        gasHeld += run.Gas;
        gasToday += run.Used;
        // No more comes out than went in, and what went in is gone.
        bool held = Math.Abs(before - made - run.Used) < 0.001 && run.Char + run.Gas + run.Burnt <= run.Used + 0.001 && gasHeld <= works.gasHolds + 0.001;
        string which = forChar ? "char" : "gas";
        if (Seen.WantsResult("industry.pit-gas", held, null, which))
            Seen.Result("industry.pit-gas", held, null, Label, which, new[] { new KeyValuePair<string, double>("used", run.Used), new KeyValuePair<string, double>("char", run.Char), new KeyValuePair<string, double>("gas", run.Gas), new KeyValuePair<string, double>("power", share) });
    }

    void GasDay()
    {
        gasLately += (gasToday - gasLately) / 15.0;
        gasToday = 0.0;
    }

    internal void MakeChar(bool now) => wantsChar = now;

    // ---- The end of its pipe ----

    PhobosWorldLineDef? IPhobosPipeEnd.PipeLine => HasGas ? Gas!.gasLine : null;
    // It sends whatever it has, even switched off: the gas is made.
    bool IPhobosPipeEnd.Sends => HasGas && gasHeld > 0.0;
    bool IPhobosPipeEnd.Takes => false;
    float IPhobosPipeEnd.Held => (float)gasHeld;
    float IPhobosPipeEnd.Room => 0f;

    void IPhobosPipeEnd.Fetch()
    {
    }

    void IPhobosPipeEnd.Sent(double units, int onTheWay)
    {
        gasSent = (float)units;
        gasHeld = Math.Max(0.0, gasHeld - units);
        if (units > 0.0 && Seen.Wants("industry.pit-gas-sent")) Seen.Note("industry.pit-gas-sent", null, Label, null, new[] { new KeyValuePair<string, double>("kilograms", units), new KeyValuePair<string, double>("left", gasHeld) });
    }

    void IPhobosPipeEnd.Got(double units, bool joined)
    {
    }

    void IPhobosPipeEnd.Deliver()
    {
    }

    void IPhobosPipeEnd.Stood() => gasSent = 0f;

    // ---- Buttons ----

    static string GasMode(bool makesChar) => (makesChar ? "PhobosPit_GasMakesChar" : "PhobosPit_GasMakesGas").Translate().Resolve();

    IEnumerable<Gizmo> GasGizmos()
    {
        if (!HasGas) yield break;
        PitGas works = Gas!;
        NamedArgument made = PitWords.Many(Press!.makes).Named("MADE");
        yield return Switch(works, "PhobosPit_GasOnDesc".Translate(works.perDay.ToString("0").Named("USES"), made, Phobos.Framework.PowerLines.LineText.Watts(works.watts).Named("WATTS")), KitIcons.Get("Phobos/Industry/UI/GasWorks", "UI/Commands/DesirePower"), Color.white);
        var mode = new Command_Action
        {
            defaultLabel = GasMode(MakesChar),
            defaultDesc = "PhobosPit_GasModeDesc".Translate(made, works.gasEach.ToString("0.##").Named("GAS"), works.charEach.ToString("0.##").Named("CHARRED"), works.charGasEach.ToString("0.##").Named("LITTLE")).Resolve(),
            icon = KitIcons.Or(works.makes.uiIcon), defaultIconColor = works.makes.uiIconColor,
            action = () => Find.WindowStack.Add(new FloatMenu(new[] { false, true }.Select(one => new FloatMenuOption(GasMode(one), () => MakeChar(one))).ToList())),
        };
        // Gas with no pipe that could ever carry it is of no use: the mod that burns it brings the pipe.
        if (works.gasLine == null) mode.Disable("PhobosPit_GasNoBurner".Translate());
        yield return mode;
    }

    void ExposeGas()
    {
        Scribe_Values.Look(ref wantsChar, "PhobosPit_WantsChar");
        Scribe_Values.Look(ref charred, "PhobosPit_Charred");
        Scribe_Values.Look(ref knownCharred, "PhobosPit_KnownCharred");
        Scribe_Values.Look(ref gasHeld, "PhobosPit_GasHeld");
        Scribe_Values.Look(ref gasToday, "PhobosPit_GasToday");
        Scribe_Values.Look(ref gasLately, "PhobosPit_GasLately");
        Scribe_Values.Look(ref gasSent, "PhobosPit_GasSent");
    }
}
