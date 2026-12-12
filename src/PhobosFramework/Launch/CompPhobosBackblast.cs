using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>The blast of flame and hot gas round a launcher at a hot launch (Framework 0.634.0; docs/development/launch-kit.md, LK6). Every figure authored.</summary>
public class CompProperties_PhobosBackblast : CompProperties
{
    /// <summary>How far it reaches from the launcher's edge, in cells.</summary>
    public float radius = 5f;
    public DamageDef? damage;
    /// <summary>The damage a pawn takes at the launcher's edge; it falls to none at the radius.</summary>
    public float damageAmount = 12f;
    /// <summary>How long a pawn at the edge is stunned, falling likewise.</summary>
    public int stunTicks = 150;
    /// <summary>Whether it sets light to plants and flammable litter in the inner half of its reach (no roll).</summary>
    public bool lights = true;
    /// <summary>The upgrade under which it launches cold, with no blast (the silo's).</summary>
    public PhobosBuildingUpgradeDef? noneWith;

    public CompProperties_PhobosBackblast() => compClass = typeof(CompPhobosBackblast);
}

/// <summary>
/// A launcher's backblast (LK6; the owner's card of 12 Dec 2026, "Both, by launcher upgrade": a hot launch at first, a cold one from a silo by upgrade, which
/// spares colonists nearby). At a hot launch, everyone within its reach is burnt and stunned, less the further away, and in the inner half plants and
/// litter catch fire. Buildings are never harmed [A]. Its reach is drawn round the launcher while it is selected, so it is seen coming. Under the
/// setting "Launch backblasts hurt people", on by default (a moderate risk the player sees and controls: they order each launch).
/// </summary>
public class CompPhobosBackblast : ThingComp
{
    public CompProperties_PhobosBackblast Props => (CompProperties_PhobosBackblast)props;

    /// <summary>Whether it blasts at a launch now: not under the upgrade that launches cold.</summary>
    public bool Active => Props.noneWith == null || parent.TryGetComp<CompPhobosBuildingUpgrades>()?.Has(Props.noneWith) != true;

    /// <summary>The cells it reaches, outside the launcher itself.</summary>
    public IEnumerable<IntVec3> Cells()
    {
        CellRect rect = parent.OccupiedRect();
        float reach = Props.radius + System.Math.Max(rect.Width, rect.Height) / 2f;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(parent.Position, reach, true))
            if (cell.InBounds(parent.Map) && !rect.Contains(cell)) yield return cell;
    }

    float FromEdge(IntVec3 cell) => (float)System.Math.Sqrt(parent.OccupiedRect().ClosestCellTo(cell).DistanceToSquared(cell));

    /// <summary>The colony's own people within its reach now, for a warning before a launch is ordered.</summary>
    public List<Pawn> ColonistsInReach() => !Active || !FrameworkMod.Settings.backblastHurts ? new List<Pawn>()
        : Cells().SelectMany(cell => cell.GetThingList(parent.Map).OfType<Pawn>()).Where(static pawn => pawn.IsColonist || pawn.IsColonyMech).Distinct().ToList();

    /// <summary>The blast, at a hot launch: nothing under the cold upgrade or with the setting off.</summary>
    public void Blast()
    {
        if (!Active || !FrameworkMod.Settings.backblastHurts || parent.Map is not { } map) return;
        DamageDef damage = Props.damage ?? DamageDefOf.Flame;
        int caught = 0;
        foreach (IntVec3 cell in Cells().ToList())
        {
            float distance = FromEdge(cell);
            float share = LaunchRule.BlastShare(distance, Props.radius);
            if (share <= 0f) continue;
            foreach (Pawn pawn in cell.GetThingList(map).OfType<Pawn>().ToList())
            {
                caught++;
                pawn.TakeDamage(new DamageInfo(damage, Props.damageAmount * share, instigator: parent));
                if (!pawn.Dead && Props.stunTicks > 0) pawn.stances?.stunner?.StunFor((int)(Props.stunTicks * share), parent, addBattleLog: false);
            }
            if (Props.lights && LaunchRule.BlastLights(distance, Props.radius) && cell.GetEdifice(map) == null
                && (cell.GetPlant(map) != null || cell.GetThingList(map).Any(static thing => thing.def.category == ThingCategory.Filth && thing.FlammableNow)))
                FireUtility.TryStartFireIn(cell, map, 0.3f, parent);
        }
        // Framework 0.639.0: seen when it caught someone, by the launcher's kind.
        if (caught > 0 && Seen.Wants("framework.backblast", parent, parent.def.defName))
            Seen.Note("framework.backblast", parent, caught + " caught", parent.def.defName, new[] { new KeyValuePair<string, double>("caught", caught) });
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        if (!Active || !FrameworkMod.Settings.backblastHurts) return;
        CellRect rect = parent.OccupiedRect();
        GenDraw.DrawRadiusRing(parent.Position, Props.radius + System.Math.Max(rect.Width, rect.Height) / 2f);
    }

    public override string? CompInspectStringExtra() => Active && FrameworkMod.Settings.backblastHurts
        ? "PhobosLaunch_BackblastNote".Translate(Props.radius.ToString("0").Named("CELLS")).Resolve() : null;
}
