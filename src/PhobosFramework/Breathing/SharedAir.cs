using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Breathing;

/// <summary>
/// Marks a disease as one that passes by breath in shared air (Framework 0.835.0; PE33 of docs/development/strategic-submarine-people.md; the
/// owner's card pe-air-spread, "Flu and plague"). Put on a HediffDef by patch: flu and the game's plague are ours; a modder adds theirs. Which
/// diseases pass by breath is data, never code.
/// </summary>
public class PhobosPassesByBreathExtension : DefModExtension
{
}

/// <summary>
/// The exposure a person has had to one disease in shared air (PE33): its severity is the share of the way to catching it, so the Health tab
/// shows it rising, and it fades by itself once nobody aboard carries it [A: over two days]. One for each disease breathed.
/// </summary>
public class Hediff_PhobosAirExposure : HediffWithComps
{
    /// <summary>The disease breathed.</summary>
    public HediffDef? disease;
    /// <summary>When it last rose; it fades only after an hour without a carrier.</summary>
    public int lastExposed;

    /// <summary>How fast it fades with no carrier about, a share a day [A]: a full exposure is gone in two days.</summary>
    public const float FadePerDay = 0.5f;

    public override string LabelBase => disease == null ? base.LabelBase : "PhobosAir_ExposureLabel".Translate(disease.label.Named("DISEASE")).Resolve();

    public override bool TryMergeWith(Hediff other) => other is Hediff_PhobosAirExposure exposure && exposure.disease == disease && base.TryMergeWith(other);

    public override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        if (GameNow.Ticks() - lastExposed > ElapsedRule.TicksPerHour) Severity -= FadePerDay * delta / SettleUpRule.TicksPerDay;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Defs.Look(ref disease, "PhobosCrew_Disease");
        Scribe_Values.Look(ref lastExposed, "PhobosCrew_LastExposed");
    }
}

/// <summary>
/// Sickness in shared air (Framework 0.835.0; PE33, slice sub-pe-s6), the game side of <see cref="AirSpreadRule"/>. A mod registers its groups
/// of people who breathe one air (<see cref="RegisterGroups"/>): her open deck is the first, a sealed bunker could be next. Each game hour, in a
/// group where someone carries a disease that passes by breath, everyone else who could catch it gains an hour of exposure times their own
/// chance [C: the game's <c>ImmunityHandler.DiseaseContractChanceFactor</c> and the <c>DiseaseContractChanceFactor</c> stat], and at 24 hours
/// catches it. Nothing is rolled. The game's own disease incidents stay the game's.
/// <para>Cost: nothing with no group registered or no such disease in the game; else once a game hour, one look at each person in each group,
/// and sums only where a carrier is.</para>
/// </summary>
public class GameComponent_PhobosSharedAir : GameComponent
{
    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Shared air");

    static readonly List<Func<IEnumerable<SharedAirGroup>>> sources = new();
    static List<HediffDef>? byBreath;
    static HediffDef? exposureDef;
    static StatDef? chanceStat;
    static bool looked;

    public GameComponent_PhobosSharedAir(Game game)
    {
    }

    /// <summary>A mod gives its groups of people who breathe one air, looked at once a game hour. Registered once, from its mod's start.</summary>
    public static void RegisterGroups(Func<IEnumerable<SharedAirGroup>> source) => sources.Add(source);

    /// <summary>The diseases that pass by breath in this game, from their Defs.</summary>
    public static IReadOnlyList<HediffDef> ByBreath
    {
        get
        {
            Look();
            return byBreath!;
        }
    }

    static void Look()
    {
        if (looked) return;
        looked = true;
        byBreath = DefDatabase<HediffDef>.AllDefsListForReading.Where(static def => def.HasModExtension<PhobosPassesByBreathExtension>()).ToList();
        exposureDef = DefDatabase<HediffDef>.GetNamedSilentFail("PhobosAirExposure");
        chanceStat = DefDatabase<StatDef>.GetNamedSilentFail("DiseaseContractChanceFactor");
    }

    public override void GameComponentTick()
    {
        if (sources.Count == 0 || Find.TickManager.TicksGame % ElapsedRule.TicksPerHour != 0) return;
        Look();
        if (byBreath!.Count == 0 || exposureDef == null) return;
        foreach (Func<IEnumerable<SharedAirGroup>> source in sources)
        {
            try
            {
                foreach (SharedAirGroup group in source()) Breathe(group);
            }
            catch (Exception error) { Logger.Error("a group of shared air was not looked at", error); }
        }
    }

    /// <summary>One hour of one air: who carries what, then everyone else's exposure to each.</summary>
    static void Breathe(SharedAirGroup group)
    {
        if (group.People.Count < 2) return;
        var carried = new HashSet<HediffDef>();
        foreach (Pawn pawn in group.People)
            foreach (HediffDef def in byBreath!)
                if (Carries(pawn, def)) carried.Add(def);
        if (carried.Count == 0) return;
        foreach (Pawn pawn in group.People)
            foreach (HediffDef def in carried)
                Expose(pawn, def, group);
    }

    /// <summary>Whether a person carries this disease now: has it, and is not yet over it.</summary>
    public static bool Carries(Pawn pawn, HediffDef def) =>
        pawn.health?.hediffSet?.GetFirstHediffOfDef(def) is { } sick && sick.TryGetComp<HediffComp_Immunizable>() is not { FullyImmune: true };

    /// <summary>A person's own chance of catching this disease, 0 for none: their immunity, then their body's [C].</summary>
    public static double ChanceFactor(Pawn pawn, HediffDef def)
    {
        if (pawn.health?.immunity is not { } immunity) return 0;
        double factor = immunity.DiseaseContractChanceFactor(def);
        if (factor > 0 && chanceStat != null) factor *= pawn.GetStatValue(chanceStat);
        return factor;
    }

    static void Expose(Pawn pawn, HediffDef def, SharedAirGroup group)
    {
        if (pawn.Dead || pawn.health == null) return;
        bool carrier = pawn.health.hediffSet.HasHediff(def);
        double factor = ChanceFactor(pawn, def);
        double gain = AirSpreadRule.Gain(1, factor, group.Filtered, factor <= 0, carrier);
        if (gain <= 0) return;
        Hediff_PhobosAirExposure? exposure = pawn.health.hediffSet.hediffs.OfType<Hediff_PhobosAirExposure>().FirstOrDefault(e => e.disease == def);
        if (exposure == null)
        {
            exposure = (Hediff_PhobosAirExposure)HediffMaker.MakeHediff(exposureDef, pawn);
            exposure.disease = def;
            exposure.Severity = 0.001f;
            pawn.health.AddHediff(exposure);
        }
        double hours = exposure.Severity * AirSpreadRule.CatchAt + gain;
        exposure.lastExposed = GameNow.Ticks();
        if (!AirSpreadRule.Caught(hours))
        {
            exposure.Severity = (float)AirSpreadRule.Share(hours);
            if (Seen.Wants("air.exposure", pawn, def.defName))
                Seen.Note("air.exposure", pawn, $"{def.defName}: {hours:0.#} h of {AirSpreadRule.CatchAt}", def.defName,
                    new[] { new KeyValuePair<string, double>("hours", hours), new KeyValuePair<string, double>("factor", factor) });
            return;
        }
        pawn.health.RemoveHediff(exposure);
        pawn.health.AddHediff(HediffMaker.MakeHediff(def, pawn));
        Messages.Message("PhobosAir_Caught".Translate(pawn.LabelShort.Named("PERSON"), def.label.Named("DISEASE"), group.Label.Named("PLACE")).Resolve(),
            pawn, MessageTypeDefOf.NegativeHealthEvent, historical: true);
        if (Seen.Wants("air.caught", pawn, def.defName))
            Seen.Note("air.caught", pawn, $"{def.defName} after {AirSpreadRule.CatchAt} exposure hours in {group.Label}", def.defName);
    }
}

/// <summary>People who breathe one air for an hour: who, where (for a message), and whether filters clean it.</summary>
public readonly record struct SharedAirGroup(IReadOnlyList<Pawn> People, string Label, bool Filtered);
