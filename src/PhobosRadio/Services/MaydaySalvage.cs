using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>The game's ambush by enemies, with the faction given rather than drawn (Radio 0.197.0; its own class since Radio 0.594.0).</summary>
public abstract class IncidentWorker_PhobosKnownAmbush : IncidentWorker_Ambush_EnemyFaction
{
    protected override List<Pawn> GeneratePawns(IncidentParms parms)
    {
        PawnGroupMakerParms group = IncidentParmsUtility.GetDefaultPawnGroupMakerParms(PawnGroupKindDefOf.Combat, parms);
        group.generateFightersOnly = true;
        group.dontUseSingleUseRocketLaunchers = true;
        return PawnGroupMakerUtility.GeneratePawns(group).ToList();
    }
}

/// <summary>
/// Enemies who heard an aircraft's Mayday come for what is left of it (Radio 0.594.0; AM4 in docs/development/airmanship.md). <b>The storyteller picks when, and how
/// strong</b> (the owner's card of 14 Dec 2026): an ordinary ambush of a caravan that any storyteller may choose, which can fire only while the aircraft
/// still stands where it came down, away from home, within reach of a town of enemies who really heard its call.
/// <para>Cost: when a storyteller asks, a look at the open Maydays; with one, a distance to every town.</para>
/// </summary>
public sealed class IncidentWorker_PhobosSalvageParty : IncidentWorker_PhobosKnownAmbush
{
    protected override bool CanFireNowSub(IncidentParms parms) =>
        parms.target is Caravan caravan && base.CanFireNowSub(parms) && Maydays.Salvagers(caravan, parms.points).Count > 0;

    protected override bool TryExecuteWorker(IncidentParms parms)
    {
        if (parms.target is not Caravan caravan || Maydays.Salvagers(caravan, parms.points).FirstOrDefault() is not { } side) return false;
        MaydayCall? call = GameComponent_PhobosMaydays.Current?.DownWith(caravan);
        parms.faction = side;
        if (!base.TryExecuteWorker(parms)) return false;
        if (call?.aircraft is { } aircraft)
        {
            // They came: nobody else comes for the same aircraft.
            GameComponent_PhobosMaydays.Current?.Close(aircraft);
            if (Seen.Wants("radio.mayday-salvage", aircraft))
                Seen.Note("radio.mayday-salvage", aircraft, side.Name, null, new[] { new KeyValuePair<string, double>("points", parms.points) });
        }
        return true;
    }
}

/// <summary>
/// How often enemies who know where a caravan is may come in each sort of country (Radio 0.594.0 for salvagers; one place for both since Radio 0.616.0): as often as the game's own
/// ambushes there, sooner by the share of each kind (<see cref="MaydayRule.AmbushDaysShare"/>, <see cref="MailEyesRule.AmbushDaysShare"/>). Read from the game's ambush once at
/// start-up, so country another mod adds to it counts too, and country with no ambushes has none of these.
/// </summary>
[StaticConstructorOnStartup]
public static class KnownAmbushDays
{
    static KnownAmbushDays()
    {
        if (DefDatabase<IncidentDef>.GetNamedSilentFail("Ambush")?.mtbDaysByBiome is not { } ambushes) return;
        foreach (IncidentDef def in DefDatabase<IncidentDef>.AllDefsListForReading)
        {
            float share = def.workerClass == typeof(IncidentWorker_PhobosSalvageParty) ? MaydayRule.AmbushDaysShare
                : def.workerClass == typeof(IncidentWorker_PhobosReadMailAmbush) ? MailEyesRule.AmbushDaysShare : 0f;
            if (share > 0f && def.mtbDaysByBiome.NullOrEmpty())
                def.mtbDaysByBiome = ambushes.Select(one => new MTBByBiome { biome = one.biome, mtbDays = one.mtbDays * share }).ToList();
        }
    }
}
