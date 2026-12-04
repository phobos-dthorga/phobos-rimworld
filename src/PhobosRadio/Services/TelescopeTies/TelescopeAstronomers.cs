using Outposts;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Astronomers for a valley telescope (Radio 0.195.0; docs/development/radio-huge-telescopes.md, "The ties"): a science outpost near the valley (Vanilla Outposts Expanded's, and any kind the
/// valley's extension lists by name) works its tapes out where they are, so none waits for a link or a caravan, and nobody at home is kept from other work.
/// <para>Cost: once a game hour for a valley that stands, a walk over the world's objects and, with such an outpost near, over its people.</para>
/// </summary>
internal static class TelescopeAstronomers
{
    static readonly TickCache<Outpost_PhobosValley, Outpost?> near = new(GenDate.TicksPerHour, 16);

    /// <summary>The nearest outpost that works a valley's tapes out, or null.</summary>
    public static Outpost? Of(Outpost_PhobosValley valley) => valley.Finished && valley.Valley.astronomers.Count > 0 ? near.Get(valley, static one =>
    {
        Outpost? best = null;
        float tiles = one.Valley.astronomerTiles;
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
        {
            if (place is not Outpost { Packing: false, Faction.IsPlayer: true } outpost || !one.Valley.astronomers.Contains(place.def.defName)) continue;
            float far = WorldPlaces.TilesApart(one.Tile, place.Tile);
            if (far <= tiles && Best(outpost) != null) (best, tiles) = (outpost, far);
        }
        return best;
    }) : null;

    /// <summary>Whoever there knows most, of those who could.</summary>
    static Pawn? Best(Outpost outpost)
    {
        Pawn? best = null;
        foreach (Pawn pawn in outpost.AllPawns)
            if (pawn is { Dead: false, Downed: false, skills: not null, IsColonist: true } && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Research)
                && (best == null || pawn.skills.GetSkill(SkillDefOf.Intellectual).Level > best.skills.GetSkill(SkillDefOf.Intellectual).Level)) best = pawn;
        return best;
    }

    /// <summary>An hour of their day: one tape worked out, which is more than a valley fills.</summary>
    public static void Hourly(Outpost_PhobosValley valley)
    {
        if (valley.State.kept.Count == 0 || Of(valley) is not { Destroyed: false, Packing: false } outpost || GenLocalDate.HourInteger(outpost.Tile) is < 8 or > 17) return;
        if (Best(outpost) is not { } reader) return;
        SkyTape tape = valley.State.kept[0];
        valley.State.kept.RemoveAt(0);
        reader.skills.Learn(SkillDefOf.Intellectual, 0.1f * TelescopeRulesDef.Current.readHours * GenDate.TicksPerHour);
        TelescopeFinds.WorkOut(tape, reader);
        if (Seen.Wants("radio.telescope-astronomers", reader)) Seen.Note("radio.telescope-astronomers", reader, outpost.LabelCap);
    }
}
