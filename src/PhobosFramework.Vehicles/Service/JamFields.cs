using System.Collections.Generic;
using Phobos.Framework.Emitters;
using Phobos.Framework.Persistence;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Jamming fields jam our systems (Framework 0.225.0; owner, 22 Nov 2026: "fields jam our systems"; docs/development/ea6b-prowler.md, step 2).
/// Any mod's jammer registers where its fields are (the EA-6B Prowler's, through D'thorga Patches; our own Busbar's ground jammer since 0.227.0,
/// built in); inside a field of a faction
/// hostile to it, a vehicle's radar and warning receiver (the rules Def's list) read as not working, so everything that relies on them (aim
/// by radar in rain and at night, the dodge's warning, the lock-on warning) follows. Any faction's vehicles, both ways: the player's Prowler
/// jams raiders' aircraft as theirs jams the player's. Fields are read again at most every second of game time per map and never saved.
/// <para>Since slice 8 of the 6 Dec 2026 round (GAT7, docs/development/frameworks-to-gather-2026-12-06.md) a field is a
/// jamming <see cref="Emitter"/> in D'thorga Framework's one list (<see cref="EmitterList"/>, slice 9, GAT5), which radars and radios read too: a mod's jammer registers
/// there, once. A jammer of radios only (radius 0) never covers a vehicle.</para>
/// </summary>
public static class JamFields
{
    /// <summary>The player's vehicles told they are jammed, so each is told once while it stays inside.</summary>
    static readonly HashSet<VehiclePawn> told = new();
    static readonly PerGame game = new(() => told.Clear());

    static PhobosVehicleRulesDef Rules => PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();

    /// <summary>Our own: each Busbar generator set whose jammer mast is working (Framework 0.227.0; docs/development/ea6b-prowler.md, step 4).</summary>
    internal static IEnumerable<Emitter> GroundJammers(Map map)
    {
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            if (pawns[i] is not VehiclePawn vehicle || vehicle.GetComp<CompPhobosGeneratorSet>() is not { JammerLive: true } set) continue;
            if (set.JammerRadius > 0f && Seen.Wants("vehicles.ground-jammer", vehicle)) Seen.Note("vehicles.ground-jammer", vehicle, set.JammerRadius.ToString("0") + " cells");
            // Since 0.355.0 (EW11): the mast's switch shares its watts between radar (the radius) and radios (the watts sent out).
            yield return Emitter.Jammer(vehicle.DrawPos, set.JammerRadius, vehicle.Faction, vehicle, set.JammerRadioWatts);
        }
    }

    /// <summary>Whether any jammer could have a field: always, since our own ground jammers are built in.</summary>
    public static bool Any => EmitterList.Any;

    /// <summary>A field of a faction hostile to this thing's that covers where it is now, or null.</summary>
    public static Emitter? Covering(Thing thing)
    {
        if (!Any || !thing.Spawned) return null;
        Faction? own = thing.Faction;
        Vector3 at = thing.DrawPos;
        foreach (Emitter field in EmitterList.On(thing.Map))
        {
            if (!field.Jams) continue;
            if (field.source == thing || field.faction == own) continue;
            if (field.faction != null && own != null && !field.faction.HostileTo(own)) continue;
            if (JamFieldRule.Inside(at.x - field.centre.x, at.z - field.centre.z, field.jamRadius)) return field;
        }
        return null;
    }

    /// <summary>Whose the jamming is and from which side it comes, in words; null where it is right overhead and nobody's.</summary>
    static string? From(VehiclePawn vehicle, Emitter field)
    {
        Vector3 at = field.centre - vehicle.DrawPos;
        // Under a cell or two away there is no side to name.
        string? side = at.MagnitudeHorizontal() < 3f ? null : CompassText.From(vehicle.Position, field.centre.ToIntVec3());
        string? whose = field.faction?.Name;
        return whose != null && side != null ? "PhobosJam_FromWhoseSide".Translate(whose.Named("FACTION"), side.Named("BEARING")).Resolve()
            : whose != null ? "PhobosJam_FromWhose".Translate(whose.Named("FACTION")).Resolve()
            : side != null ? "PhobosJam_FromSide".Translate(side.Named("BEARING")).Resolve() : null;
    }

    /// <summary>Whether this capability of the vehicle is jammed now. The player is told once while their vehicle stays inside a field.</summary>
    public static bool Jams(VehiclePawn vehicle, string quantity)
    {
        if (!Any || !JamFieldRule.Blinds(Rules.jammedQuantities, quantity)) return false;
        game.Check();
        if (Covering(vehicle) is not { } field)
        {
            told.Remove(vehicle);
            return false;
        }
        // Vehicles gone from the game are let go now and then (they were when their map closed, before slice 8).
        if (told.Count > 0 && Find.TickManager.TicksGame % EmitterList.RefreshTicks == 0) told.RemoveWhere(gone => gone.Destroyed || gone.Discarded);
        if (vehicle.Faction == Faction.OfPlayer && told.Add(vehicle))
        {
            // Framework 0.1004.0 (SI20 in docs/development/signals-intelligence.md): whose jammer it is, and which way, as its own warning receiver shows them.
            string text = "PhobosJam_Jammed".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
            if (From(vehicle, field) is { } whence) text += " " + whence;
            Messages.Message(text, vehicle, MessageTypeDefOf.NegativeEvent, historical: false);
            if (Seen.Wants("vehicles.jammed-by", vehicle)) Seen.Note("vehicles.jammed-by", vehicle, text);
        }
        if (Seen.Wants("vehicles.jammed", vehicle, quantity)) Seen.Note("vehicles.jammed", vehicle, field.source?.LabelShort ?? "a field", quantity);
        return true;
    }
}
