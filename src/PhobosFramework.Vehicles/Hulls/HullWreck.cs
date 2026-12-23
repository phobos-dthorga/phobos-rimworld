using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Rooms;
using Phobos.Framework.Rules;
using Phobos.Framework.Sea;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>One of a lost hull's compartments as she lies: its room, its key, and whether it is open to the sea.</summary>
public sealed class PhobosWreckCompartment : IExposable
{
    public string room = "", key = "";
    public bool flooded;

    public void ExposeData()
    {
        Scribe_Values.Look(ref room, "room", "");
        Scribe_Values.Look(ref key, "key", "");
        Scribe_Values.Look(ref flooded, "flooded");
    }
}

/// <summary>
/// A hull on the bottom of the sea (Framework 0.880.0; LS3, LS4 and LS22's place in docs/development/strategic-submarine-loss.md). It keeps the
/// boat herself, with her parts' health, her fittings, her cargo and what was in her tubes, and her closed rooms' ledgers stay hers in the core's
/// component, so whoever was in a dry compartment is still there and still counted. It keeps what lost her and when, which compartments are open
/// to the sea, and what no ledger could hold. Out of anyone's reach until there is a way to raise her: it is no vehicle holder for the fleet board.
/// <para>Saved with a version of its own. If the boat's mod goes, her rooms' ledgers have no host and are emptied ashore, as for any host (RL10).
/// Cost: nothing ticks; it costs nothing until someone looks at it.</para>
/// </summary>
public class PhobosHullWreck : WorldObject, IThingHolder
{
    /// <summary>The wreck's saved shape. Raise it with a step in <see cref="ExposeData"/> when that changes.</summary>
    const int Version = 1;

    int version = Version;
    ThingOwner<Thing> held;
    internal string shipName = "";
    internal HullLossCause cause;
    /// <summary>Whether she lies whole, or broke up on her way down.</summary>
    internal bool whole = true;
    /// <summary>How deep she lies and how deep she was when lost, metres; the rung she was at, in words.</summary>
    internal float liesAtMetres, lostAtMetres;
    internal string lostAtRung = "";
    internal int lostTick;
    /// <summary>The ice held her down.</summary>
    internal bool underIce;
    /// <summary>Whose hit did it, where one did.</summary>
    internal Faction? by;
    internal List<PhobosWreckCompartment> compartments = new();
    /// <summary>What no ledger could hold when she was lost, by name (LS6).</summary>
    internal List<string> lostWithHer = new();
    /// <summary>Until when her breaking up is heard at sea (LS3): an hour, or 0.</summary>
    internal int loudUntilTick;

    public PhobosHullWreck() => held = new ThingOwner<Thing>(this, oneStackOnly: false);

    /// <summary>The boat herself, or null where her mod is gone.</summary>
    public VehiclePawn? Boat => held.InnerListForReading.OfType<VehiclePawn>().FirstOrDefault();
    public CompPhobosHullRooms? Rooms => HullRooms.Of(Boat);
    public HullLossCause Cause => cause;
    public bool Whole => whole;
    public IReadOnlyList<PhobosWreckCompartment> Compartments => compartments;
    public IReadOnlyList<string> LostWithHer => lostWithHer;

    internal bool Take(VehiclePawn boat) => held.TryAdd(boat, canMergeWithExistingStacks: false);

    public override string Label => shipName.NullOrEmpty() ? base.Label : "PhobosHullLoss_WreckLabel".Translate(shipName.Named("VEHICLE")).Resolve();

    // ---- Who is where (LS7, LS8) ----

    /// <summary>Everyone alive aboard her, each with the compartment they are in.</summary>
    public IEnumerable<(PhobosWreckCompartment Place, Pawn Pawn)> Alive()
    {
        if (Rooms is not { } rooms) yield break;
        foreach ((string room, Pawn pawn, int column, int row) in HullRooms.People(rooms))
        {
            if (HullLoss.CompartmentOf(rooms, room, column, row) is not { } key) continue;
            if (compartments.FirstOrDefault(c => c.room == room && c.key == key) is { } place) yield return (place, pawn);
        }
    }

    public string PlaceLabel(PhobosWreckCompartment place)
    {
        string? label = Rooms?.Spec(place.room)?.plan?.Compartment(place.key)?.label;
        return label.NullOrEmpty() ? place.key : label!;
    }

    // ---- What it says ----

    /// <summary>What lost her, in words (LS4).</summary>
    public string CauseLine() => HullLoss.CauseWords(cause, shipName, by, underIce);

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        var lines = new List<string>();
        if (!text.NullOrEmpty()) lines.Add(text);
        lines.Add(CauseLine());
        lines.Add((whole ? "PhobosHullLoss_LiesWhole" : "PhobosHullLoss_LiesBroken").Translate(liesAtMetres.ToString("0").Named("DEPTH")).Resolve());
        lines.Add("PhobosHullLoss_LastKnown".Translate(lostAtRung.Named("RUNG"), (Find.TickManager.TicksGame - lostTick).ToStringTicksToPeriod().Named("TIME")).Resolve());
        return string.Join("\n", lines);
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        // Another side's boat: who lives aboard her is not the player's to know (LS8).
        if (Boat is not { } boat || boat.Faction != Faction.OfPlayer) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosHullLoss_Muster".Translate().Resolve(),
            defaultDesc = "PhobosHullLoss_MusterDesc".Translate(shipName.Named("VEHICLE")).Resolve(),
            icon = SystemIcons.Schematic,
            action = () => Window_PhobosMuster.Show(this),
        };
    }

    // ---- Holding and saving ----

    public ThingOwner GetDirectlyHeldThings() => held;
    public new IThingHolder? ParentHolder => Find.World;
    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, held);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref version, "PhobosHullWreck_Version", 0);
        Scribe_Deep.Look(ref held, "PhobosHullWreck_Held", this);
        Scribe_Values.Look(ref shipName, "PhobosHullWreck_Name", "");
        Scribe_Values.Look(ref cause, "PhobosHullWreck_Cause");
        Scribe_Values.Look(ref whole, "PhobosHullWreck_Whole", true);
        Scribe_Values.Look(ref liesAtMetres, "PhobosHullWreck_LiesAt");
        Scribe_Values.Look(ref lostAtMetres, "PhobosHullWreck_LostAt");
        Scribe_Values.Look(ref lostAtRung, "PhobosHullWreck_LostAtRung", "");
        Scribe_Values.Look(ref lostTick, "PhobosHullWreck_LostTick");
        Scribe_Values.Look(ref underIce, "PhobosHullWreck_UnderIce");
        Scribe_References.Look(ref by, "PhobosHullWreck_By");
        Scribe_Collections.Look(ref compartments, "PhobosHullWreck_Compartments", LookMode.Deep);
        Scribe_Collections.Look(ref lostWithHer, "PhobosHullWreck_LostWithHer", LookMode.Value);
        Scribe_Values.Look(ref loudUntilTick, "PhobosHullWreck_LoudUntil");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        held ??= new ThingOwner<Thing>(this, oneStackOnly: false);
        compartments ??= new List<PhobosWreckCompartment>();
        compartments.RemoveAll(static c => c == null);
        lostWithHer ??= new List<string>();
        shipName ??= "";
        lostAtRung ??= "";
        if (version < Version) version = Version;
    }
}

[DefOf]
public static class HullWreckDefOf
{
    public static WorldObjectDef PhobosHullWreck = null!;

    static HullWreckDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(HullWreckDefOf));
}

/// <summary>
/// The muster of a lost boat (LS8): each compartment as she lies, who is alive in it, and what was lost with her. A flooded one gives no answer.
/// It changes nothing. How long each dry compartment's air lasts, and the ways out, join it with their own slice (sub-ls-s2).
/// </summary>
public sealed class Window_PhobosMuster : KitPanel
{
    const float Line = 24f;
    const float Indent = 12f;

    readonly PhobosHullWreck wreck;
    readonly KitScroll scroll = new();

    Window_PhobosMuster(PhobosHullWreck wreck) => this.wreck = wreck;

    protected override Vector2 WantedSize => new(520f, 560f);
    protected override string Title => "PhobosHullLoss_MusterTitle".Translate(wreck.shipName.Named("VEHICLE")).Resolve();

    public static void Show(PhobosHullWreck wreck)
    {
        Open(new Window_PhobosMuster(wreck));
        List<(PhobosWreckCompartment Place, Pawn Pawn)> alive = wreck.Alive().ToList();
        if (Seen.Wants("vehicles.hull-muster", wreck.Boat))
            Seen.Note("vehicles.hull-muster", wreck.Boat, $"{alive.Count} alive", null, new[]
            {
                new KeyValuePair<string, double>("alive", alive.Count), new KeyValuePair<string, double>("inFlooded", alive.Count(static a => a.Place.flooded)),
            });
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (wreck.Destroyed || wreck.Rooms == null)
        {
            Close();
            return;
        }
        body.yMin += KitText.Quiet(body, wreck.CauseLine()) + 8f;
        List<(PhobosWreckCompartment Place, Pawn Pawn)> alive = wreck.Alive().ToList();
        Rect view = scroll.Begin(body);
        float y = 0f;
        foreach (PhobosWreckCompartment place in wreck.Compartments)
        {
            List<Pawn> here = alive.Where(a => a.Place == place).Select(static a => a.Pawn).ToList();
            y = KitRows.SectionBar(y, view.width, null, wreck.PlaceLabel(place).CapitalizeFirst(), place.flooded ? null : here.Count.ToString());
            if (place.flooded) y += Words(view, y, "PhobosHullLoss_MusterNoAnswer".Translate().Resolve(), KitColours.Bad);
            else if (here.Count == 0) y += Words(view, y, "PhobosHullLoss_MusterNobody".Translate().Resolve(), KitColours.Dim);
            foreach (Pawn pawn in here)
                y += Words(view, y, pawn.LabelShortCap + (pawn.Downed ? " " + "PhobosHullLoss_MusterDowned".Translate().Resolve() : ""), pawn.Downed ? KitColours.Caution : Color.white);
            y += 6f;
        }
        if (wreck.LostWithHer.Count > 0)
        {
            y = KitRows.SectionBar(y, view.width, null, "PhobosHullLoss_MusterLostWithHer".Translate().Resolve(), wreck.LostWithHer.Count.ToString());
            y += KitText.Quiet(new Rect(Indent, y, view.width - Indent, 9999f), string.Join(", ", wreck.LostWithHer.Distinct())) + 6f;
        }
        scroll.End(y);
    }

    static float Words(Rect view, float y, string text, Color colour)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, colour))
            Widgets.Label(new Rect(Indent, y, view.width - Indent, Line), text);
        return Line;
    }
}
