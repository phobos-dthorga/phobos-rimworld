using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.Settling;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Medical.Sunlight;

[DefOf]
public static class VitaminDDefOf
{
    public static HediffDef PhobosMedical_LowVitaminD = null!;
    public static HediffDef PhobosMedical_VitaminDDose = null!;
    public static ThingDef PhobosMedical_VitaminDTablet = null!;

    static VitaminDDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(VitaminDDefOf));
}

/// <summary>
/// Low vitamin D, worked by <see cref="VitaminDRule"/>: each game hour, anyone of the colony standing under open sky in daylight has their day's
/// sun; each game day, everyone of the colony goes up, holds or comes down by their day. People held in a closed room are left to their room's
/// line at opening (<see cref="HeldLine"/>), which counts the days without sun and the tablets eaten from its stores.
/// </summary>
public class GameComponent_PhobosVitaminD : GameComponent
{
    /// <summary>The sky's glow from which an hour outside counts as sun [A]: the game's own line for daytime.</summary>
    public const float SunGlow = 0.5f;

    /// <summary>Who has had their hour of sun today. Saved, so a load mid-day keeps it.</summary>
    HashSet<Pawn> sunned = new();
    int lastDay = -1;

    public GameComponent_PhobosVitaminD(Game game) { }

    public static bool Enabled => MedicalMod.Settings.vitaminD.enabled;

    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % GenDate.TicksPerHour != 0 || !Enabled) return;
        Hour();
        int day = now / GenDate.TicksPerDay;
        if (lastDay < 0) lastDay = day;
        if (day == lastDay) return;
        lastDay = day;
        Day();
    }

    void Hour()
    {
        foreach (Map map in Find.Maps)
        {
            if (GenCelestial.CurCelestialSunGlow(map) < SunGlow) continue;
            foreach (Pawn pawn in map.mapPawns.AllHumanlikeSpawned)
                if (Counts(pawn) && !pawn.Position.Roofed(map)) sunned.Add(pawn);
        }
        int ticksAbs = Find.TickManager.TicksAbs;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (!caravan.IsPlayerControlled || GenCelestial.CelestialSunGlow(caravan.Tile, ticksAbs) < SunGlow) continue;
            foreach (Pawn pawn in caravan.PawnsListForReading)
                if (Counts(pawn)) sunned.Add(pawn);
        }
    }

    void Day()
    {
        foreach (Pawn pawn in Candidates().Distinct())
        {
            Hediff? low = pawn.health.hediffSet.GetFirstHediffOfDef(VitaminDDefOf.PhobosMedical_LowVitaminD);
            double before = low?.Severity ?? 0;
            bool sun = sunned.Contains(pawn);
            bool tablet = pawn.health.hediffSet.HasHediff(VitaminDDefOf.PhobosMedical_VitaminDDose);
            double after = VitaminDRule.Day(before, sun ? VitaminDRule.SunHoursADay : 0, tablet);
            Set(pawn, low, after);
            string variant = after > before ? "rise" : after < before ? "fall" : "hold";
            if (Seen.Wants("medical.vitamin-d", pawn, variant))
                Seen.Note("medical.vitamin-d", pawn, $"{before:0.000} to {after:0.000}", variant, new[]
                {
                    new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("after", after),
                });
        }
        sunned.Clear();
    }

    /// <summary>Everyone of the colony on a map, in a building or vehicle there too, and in caravans; never one held in a closed room.</summary>
    static IEnumerable<Pawn> Candidates()
    {
        foreach (Map map in Find.Maps)
            foreach (Pawn pawn in map.mapPawns.AllPawns)
                if (Counts(pawn) && !HeldMemories.Held(pawn)) yield return pawn;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (!caravan.IsPlayerControlled) continue;
            foreach (Pawn pawn in caravan.PawnsListForReading)
                if (Counts(pawn)) yield return pawn;
        }
    }

    /// <summary>People of the colony, its prisoners and slaves, made of flesh.</summary>
    static bool Counts(Pawn pawn) =>
        !pawn.Dead && pawn.RaceProps.Humanlike && pawn.RaceProps.IsFlesh && pawn.health != null
        && (pawn.Faction == Faction.OfPlayer || pawn.IsPrisonerOfColony);

    /// <summary>Sets the condition's severity: gone at 0, given when it first rises.</summary>
    internal static void Set(Pawn pawn, Hediff? low, double severity)
    {
        if (severity <= 0)
        {
            if (low != null) pawn.health.RemoveHediff(low);
            return;
        }
        if (low == null)
        {
            low = HediffMaker.MakeHediff(VitaminDDefOf.PhobosMedical_LowVitaminD, pawn);
            low.Severity = (float)severity;
            pawn.health.AddHediff(low);
            return;
        }
        low.Severity = (float)severity;
    }

    /// <summary>
    /// A closed room's people at opening (MindLines' held line): every day closed was a day without sun, a daylight panel giving light but no
    /// ultraviolet; each person takes a tablet a day from what the room held, while there are tablets.
    /// </summary>
    public static void HeldLine(MindLines.HeldDays days)
    {
        if (!Enabled || days.People.Count == 0) return;
        double daysClosed = days.Hours / GenDate.HoursPerDay;
        var tablets = days.Stores.Where(static t => !t.Destroyed && t.def == VitaminDDefOf.PhobosMedical_VitaminDTablet).ToList();
        int eaten = 0;
        foreach (Pawn pawn in days.People)
        {
            if (!Counts(pawn)) continue;
            int took = Stacks.Spend(tablets.Where(static t => !t.Destroyed), VitaminDRule.TabletsFor(daysClosed));
            eaten += took;
            Hediff? low = pawn.health.hediffSet.GetFirstHediffOfDef(VitaminDDefOf.PhobosMedical_LowVitaminD);
            Set(pawn, low, VitaminDRule.Held(low?.Severity ?? 0, daysClosed, took));
        }
        if (Seen.Wants("medical.vitamin-d-held", days.People[0]))
            Seen.Note("medical.vitamin-d-held", days.People[0], $"{days.People.Count} people, {daysClosed:0.0} days, {eaten} tablets", null, new[]
            {
                new KeyValuePair<string, double>("days", daysClosed), new KeyValuePair<string, double>("tablets", eaten),
            });
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref sunned, "PhobosMedical_VitaminDSunned", LookMode.Reference);
        Scribe_Values.Look(ref lastDay, "PhobosMedical_VitaminDLastDay", -1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            sunned ??= new HashSet<Pawn>();
            sunned.RemoveWhere(static pawn => pawn == null);
        }
    }
}
