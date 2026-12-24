using Phobos.Framework.Buildings;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Sounds;

/// <summary>On a loud machine's Def: how loud it is while it runs, and how big a square of the map is (Framework 0.618.0).</summary>
public class CompProperties_PhobosLoud : CompProperties
{
    /// <summary>How loud it is a metre away while it runs, decibels (A-weighted). Given per machine, each with its reason in its Def.</summary>
    public float decibels = 100f;
    /// <summary>How far one square of the map is, metres [A]: a person fills about one.</summary>
    public float metresPerSquare = 1.5f;

    public CompProperties_PhobosLoud() => compClass = typeof(CompPhobosLoud);
}

/// <summary>
/// A machine people hear (Framework 0.618.0; the wood chipper first, GZ22 in docs/development/colony-gazette.md). While it runs it is heard by the numbers of
/// <see cref="LoudnessRule"/>: a sleeper it reaches above the night limit sleeps badly, with the game's own "sleep disturbed" memory, and anybody awake it reaches above
/// the level ears need protecting from minds it. Deaf ears hear nothing of it. The machine says when it runs (<see cref="Running"/>); nothing ticks of its own, and
/// people are looked at once every <see cref="LookTicks"/> while it does. On one of our work tables (<see cref="Building_PhobosWorkTable"/>) it runs while it is
/// worked, with no code of the machine's own (Framework 0.621.0: the rotary press, GZ20).
/// </summary>
public class CompPhobosLoud : ThingComp, IPhobosWorkUse
{
    /// <summary>How often people are looked at while it runs, ticks.</summary>
    const int LookTicks = 250;
    /// <summary>The farthest anybody is looked for, squares, whatever the sums say: the cost of a look stays small.</summary>
    const int MostSquares = 80;
    /// <summary>Hearing at or below this is deaf.</summary>
    const float Deaf = 0.05f;

    int nextLook; // not saved: set again at the first look it runs in

    public CompProperties_PhobosLoud Props => (CompProperties_PhobosLoud)props;

    /// <summary>A colonist works the table it stands on: it runs.</summary>
    public void WorkUsed() => Running();

    /// <summary>Whether it has run within the last two looks, for what counts the noise of a place now and then (a hull's census). Not saved: a machine at
    /// work says so again within a look of a load.</summary>
    public bool RunningNow => parent.Spawned && nextLook > 0 && Find.TickManager.TicksGame < nextLook + LookTicks;

    /// <summary>The machine is running this tick.</summary>
    public void Running()
    {
        int now = Find.TickManager.TicksGame;
        if (now < nextLook || !parent.Spawned) return;
        nextLook = now + LookTicks;
        Look(parent.Map);
    }

    void Look(Map map)
    {
        Room? here = parent.GetRoom();
        bool hereOutside = here == null || here.PsychologicallyOutdoors;
        float squares = UnityEngine.Mathf.Min(MostSquares, (float)(LoudnessRule.Reach(Props.decibels, 0, LoudnessRule.SleepLimit) / Props.metresPerSquare));
        float reachSquared = squares * squares;
        IntVec3 at = parent.Position;
        var pawns = map.mapPawns.AllHumanlikeSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn pawn = pawns[i];
            if (pawn.needs?.mood == null || (pawn.Faction != Faction.OfPlayer && pawn.HostFaction != Faction.OfPlayer)) continue;
            float distanceSquared = pawn.Position.DistanceToSquared(at);
            if (distanceSquared > reachSquared) continue;
            float hearing = pawn.health.capacities.GetLevel(PawnCapacityDefOf.Hearing);
            if (hearing <= Deaf) continue;
            Room? theirs = pawn.GetRoom();
            bool sameSpace = theirs == here || (hereOutside && (theirs == null || theirs.PsychologicallyOutdoors));
            double metres = System.Math.Sqrt(distanceSquared) * Props.metresPerSquare;
            double level = LoudnessRule.Heard(LoudnessRule.Level(Props.decibels, metres, sameSpace ? 0 : 1), hearing);
            if (!pawn.Awake())
            {
                if (!LoudnessRule.WakesSleeper(level) || pawn.needs.mood.thoughts.memories.GetFirstMemoryOfDef(ThoughtDefOf.SleepDisturbed) != null) continue;
                // The game's own memory for broken sleep, so every mod that reads it sees ours too.
                pawn.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.SleepDisturbed);
                if (Seen.Wants("loud.sleep-broken", parent)) Seen.Note("loud.sleep-broken", parent, pawn.LabelShort + ", " + level.ToString("0") + " dB",
                    values: new[] { new System.Collections.Generic.KeyValuePair<string, double>("decibels", level) });
            }
            else if (Deafen(pawn, level) && Seen.Wants("loud.deafening", parent))
                Seen.Note("loud.deafening", parent, pawn.LabelShort + ", " + level.ToString("0") + " dB", values: Decibels(level));
        }
    }

    /// <summary>
    /// Someone inside the running machine (Framework 0.723.0; docs/development/walk-in-machines.md, WR16): its inside is a map of its own,
    /// which the look above never reaches, so the machine's inside hears them at its own loudness at a metre (<see cref="WalkInRule.HeardInside"/>).
    /// Deaf ears and those asleep hear nothing of it here; awake, it hurts, with the same memory as standing beside it.
    /// </summary>
    public void HeardInside(Pawn pawn)
    {
        if (pawn.needs?.mood == null || !pawn.Awake()) return;
        float hearing = pawn.health.capacities.GetLevel(PawnCapacityDefOf.Hearing);
        if (hearing <= Deaf) return;
        double level = WalkInRule.HeardInside(Props.decibels, hearing);
        if (Deafen(pawn, level) && Seen.Wants("walk-in.deafening", parent))
            Seen.Note("walk-in.deafening", parent, pawn.LabelShort + ", " + level.ToString("0") + " dB", values: Decibels(level));
    }

    /// <summary>Gives someone awake the memory of a deafening machine, where it is loud enough; whether it was.</summary>
    static bool Deafen(Pawn pawn, double level)
    {
        if (!LoudnessRule.Deafening(level) || LoudDefOf.PhobosFramework_DeafeningMachine is not { } deafening) return false;
        pawn.needs!.mood!.thoughts.memories.TryGainMemory(deafening);
        return true;
    }

    static System.Collections.Generic.KeyValuePair<string, double>[] Decibels(double level) =>
        new[] { new System.Collections.Generic.KeyValuePair<string, double>("decibels", level) };
}

[DefOf]
public static class LoudDefOf
{
    public static ThoughtDef? PhobosFramework_DeafeningMachine;

    static LoudDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(LoudDefOf));
}
