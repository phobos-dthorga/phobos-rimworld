using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Upgrades;
using Phobos.Framework.Effects;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>What a Yagi's rotator turns the beam to (Radio 0.109.0; the owner's card 11 of 30 Nov 2026).</summary>
public enum YagiMode
{
    /// <summary>The latest call or contact, then it stays (the default).</summary>
    LatestCall,
    /// <summary>The call with the least to spare among those heard lately.</summary>
    StrongestNeed,
    /// <summary>As the latest call, then a slow turn while idle, listening (cosmetic: it helps nothing it is not pointed at).</summary>
    Sweep,
}

/// <summary>
/// A beam antenna's pattern and rotator (Radio 0.109.0; docs/development/radio-hf-upgrades.md, slice F). The forward gain is the antenna
/// comp's <c>gainDbi</c>; the rest of the pattern is here. Figures approximate for a three-element tribander, authored.
/// </summary>
public class CompProperties_Yagi : CompProperties
{
    public float halfPowerWidthDegrees = 66f;
    public float frontToBackDb = 20f;
    /// <summary>The rotator's pace, degrees a tick: a full turn in about 3,600 ticks, a minute at normal speed (common rotators, authored).</summary>
    public float degreesPerTick = 0.1f;
    /// <summary>The sweep's pace while idle, degrees a tick (authored).</summary>
    public float sweepDegreesPerTick = 0.02f;
    /// <summary>How long a call is remembered for the strongest need, and idle before a sweep, in game hours (authored).</summary>
    public float rememberHours = 24f, idleBeforeSweepHours = 2f;
    /// <summary>The head picture (a part), its width as drawn in cells, the tower top's height above the cell's centre in cells, and the
    /// pivot (the mounting plate) as a share of the picture from its left and from its top. The beam points to the picture's right.</summary>
    public string headTexPath = "Phobos/Radio/Things/HfParts/HfYagiHead";
    public float headWidthCells = 4f, topHeightCells = 5.4f;
    public Vector2 pivot = new(0.5f, 0.5f);
    /// <summary>The head's picture, its width and its pivot once a longer boom is fitted (Radio 0.167.0): the figure <see cref="CompYagi.BoomElements"/> at five.</summary>
    public string longHeadTexPath = "Phobos/Radio/Things/HfParts/HfYagiHeadLong";
    public float longHeadWidthCells = 7f;
    public Vector2 longPivot = new(0.5f, 0.5f);

    public CompProperties_Yagi() => compClass = typeof(CompYagi);
}

/// <summary>
/// A Yagi beam on a rotator (Radio 0.109.0; docs/development/radio-hf-upgrades.md, slice F, the owner's note: rotators that "rotate in the
/// direction for where the signal is"). It hears every contact its colony makes far away (<see cref="Services.RadioBeams.Heard"/>), turns
/// at the rotator's pace to the latest, or to the one with least to spare, or sweeps while idle, as its gizmo is set; the link budget reads
/// its bearing for links between tiles (<see cref="Services.RadioEndpoint.GainToward"/>). It turns once a rare tick and is drawn each frame,
/// eased between; nothing else runs.
/// </summary>
public class CompYagi : ThingComp, IPhobosUpgradePicture
{
    sealed class Heard : IExposable
    {
        public int tick;
        public float bearing;
        public float marginDb;

        public void ExposeData()
        {
            Scribe_Values.Look(ref tick, "PhobosYagi_Tick");
            Scribe_Values.Look(ref bearing, "PhobosYagi_Bearing");
            Scribe_Values.Look(ref marginDb, "PhobosYagi_Margin");
        }
    }

    float bearing, drawnFrom;
    int turnedTick;
    YagiMode mode = YagiMode.LatestCall;
    List<Heard> heard = new();
    const int Remember = 8;

    public CompProperties_Yagi Props => (CompProperties_Yagi)props;

    /// <summary>How many elements the beam has: three, or what a longer boom brings.</summary>
    public const string BoomElements = "boomElements";

    /// <summary>The head with a set of upgrades: its picture, its size in cells, where in it the beam turns, and how high over the cell it stands.</summary>
    (Material Head, Vector2 Size, Vector2 Pivot, float Top) HeadOf(UpgradeView view)
    {
        bool longer = view.Figure(BoomElements, 3f) >= 5f;
        Material head = MaterialPool.MatFrom(longer ? Props.longHeadTexPath : Props.headTexPath, ShaderDatabase.Cutout);
        Texture tex = head.mainTexture;
        float w = longer ? Props.longHeadWidthCells : Props.headWidthCells, own = parent.GetComp<CompAntenna>().Props.heightMetres;
        // A taller tower is drawn taller by the same share, and the head stands on its top.
        return (head, new Vector2(w, tex == null ? w / 3f : w * tex.height / tex.width), longer ? Props.longPivot : Props.pivot,
            Props.topHeightCells * view.Figure(RadioUpgrades.HeightMetres, own) / own);
    }

    /// <summary>The head for the upgrades' window, pointing east.</summary>
    public bool AddPieces(UpgradeView view, List<UpgradePiece> pieces)
    {
        (Material head, Vector2 size, Vector2 pivot, float top) = HeadOf(view);
        pieces.Add(new UpgradePiece(head.mainTexture, new Vector2((0.5f - pivot.x) * size.x, top + (pivot.y - 0.5f) * size.y), size, 0f, Color.white));
        return false;
    }

    /// <summary>Where the beam points now, degrees clockwise from north.</summary>
    public float Bearing => bearing;

    public YagiMode Mode => mode;

    /// <summary>A contact far away from this colony, toward <paramref name="far"/>, with this much to spare.</summary>
    public void Hear(PlanetTile far, double marginDb)
    {
        if (!parent.Spawned || !far.Valid || !Phobos.Framework.WorldMap.WorldPlaces.SameLayer(parent.Map.Tile, far) || far == parent.Map.Tile) return;
        heard.Add(new Heard { tick = Find.TickManager.TicksGame, bearing = Find.WorldGrid.GetHeadingFromTo(parent.Map.Tile, far), marginDb = (float)marginDb });
        if (heard.Count > Remember) heard.RemoveAt(0);
    }

    /// <summary>How close the beam must point to the one called before the call opens, in degrees either side: half its half-power points.</summary>
    const float OnTheLineDegrees = 15f;

    float callBearing;
    int callUntil;

    /// <summary>Turns the beam to a place for a call (Radio 0.137.0): whatever its mode, until the call's while is over.</summary>
    public void CallTo(PlanetTile far, int forTicks)
    {
        if (!parent.Spawned || !far.Valid || !Phobos.Framework.WorldMap.WorldPlaces.SameLayer(parent.Map.Tile, far) || far == parent.Map.Tile) return;
        callBearing = Find.WorldGrid.GetHeadingFromTo(parent.Map.Tile, far);
        callUntil = Find.TickManager.TicksGame + forTicks;
    }

    /// <summary>How long until the beam points at the one it was turned to, in ticks: 0 when it does, or has no call.</summary>
    public int TurnTicks()
    {
        if (Find.TickManager.TicksGame >= callUntil) return 0;
        float off = (float)BeamRule.OffAxis(bearing, callBearing);
        return off <= OnTheLineDegrees ? 0 : Mathf.CeilToInt((off - OnTheLineDegrees) / Mathf.Max(0.001f, Props.degreesPerTick));
    }

    /// <summary>Where the beam is turning to, or null when it has nothing to follow.</summary>
    public float? Target()
    {
        int now = Find.TickManager.TicksGame;
        if (now < callUntil) return callBearing;
        int remember = (int)(Props.rememberHours * GenDate.TicksPerHour);
        var recent = heard.Where(h => now - h.tick <= remember).ToList();
        if (recent.Count == 0) return null;
        return mode == YagiMode.StrongestNeed ? recent.OrderBy(h => h.marginDb).First().bearing : recent[recent.Count - 1].bearing;
    }

    bool Idle()
    {
        if (heard.Count == 0) return true;
        return Find.TickManager.TicksGame - heard[heard.Count - 1].tick > Props.idleBeforeSweepHours * GenDate.TicksPerHour;
    }

    public override void CompTickRare()
    {
        drawnFrom = bearing;
        turnedTick = Find.TickManager.TicksGame;
        float? target = Target();
        if (mode == YagiMode.Sweep && Idle() && turnedTick >= callUntil) bearing = (float)BeamRule.Normalise(bearing + Props.sweepDegreesPerTick * GenTicks.TickRareInterval);
        else if (target is { } to)
        {
            float before = bearing;
            bearing = (float)BeamRule.TurnToward(bearing, to, Props.degreesPerTick * GenTicks.TickRareInterval);
            if (before != bearing && bearing == to && Seen.Wants("radio.yagi-turned", parent, mode.ToString()))
                Seen.Note("radio.yagi-turned", parent, CompassOf(bearing), mode.ToString());
        }
    }

    /// <summary>It is drawn turning a little faster than it turns, so the picture keeps up while the game's ticks come in uneven bunches.</summary>
    const float EasingPace = 1.25f;

    readonly TurningPart turning = new();

    /// <summary>The bearing now, between the last rare tick's and this one's.</summary>
    float DrawnBearing()
    {
        float t = Mathf.Clamp01((Find.TickManager.TicksGame - turnedTick) / (float)GenTicks.TickRareInterval);
        float delta = Mathf.DeltaAngle(drawnFrom, bearing);
        return drawnFrom + delta * t;
    }

    public override void PostDraw()
    {
        base.PostDraw();
        (Material head, Vector2 size, Vector2 pivot, float height) = HeadOf(UpgradeView.Now(parent));
        // The picture points to its right (east, 90 degrees): turn it by the bearing less that, clockwise, about its mounting plate.
        Quaternion turn = Quaternion.AngleAxis(turning.Follow(parent, DrawnBearing(), Props.degreesPerTick * EasingPace) - 90f, Vector3.up);
        Vector3 top = parent.DrawPos + new Vector3(0f, 0.05f, height);
        Vector3 pivotOffset = new((0.5f - pivot.x) * size.x, 0f, (pivot.y - 0.5f) * size.y);
        Vector3 at = top + turn * pivotOffset;
        at.y = AltitudeLayer.MetaOverlays.AltitudeFor() - 0.01f;
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, turn, new Vector3(size.x, 1f, size.y)), head, 0);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (parent.Faction != Faction.OfPlayer) yield break;
        YagiMode next = mode == YagiMode.Sweep ? YagiMode.LatestCall : mode + 1;
        yield return new Command_Action
        {
            defaultLabel = ModeLabel(mode),
            defaultDesc = "PhobosRadioYagi_ModeDesc".Translate(ModeLabel(mode).Named("NOW"),
                ModeLabel(next).Named("NEXT")),
            icon = ContentFinder<Texture2D>.Get(IconOf(mode), reportFailure: false) ?? BaseContent.BadTex,
            action = () => SetMode(next),
        };
    }

    static string ModeLabel(YagiMode m) => m switch
    {
        YagiMode.StrongestNeed => "PhobosRadioYagi_ModeStrongestNeed".Translate(),
        YagiMode.Sweep => "PhobosRadioYagi_ModeSweep".Translate(),
        _ => "PhobosRadioYagi_ModeLatestCall".Translate(),
    };

    static string IconOf(YagiMode m) => m switch
    {
        YagiMode.StrongestNeed => "Phobos/Radio/UI/YagiFollowWeakest",
        YagiMode.Sweep => "Phobos/Radio/UI/YagiSweep",
        _ => "Phobos/Radio/UI/YagiFollowLatest",
    };

    /// <summary>The gizmo's choice, saved with the antenna.</summary>
    public void SetMode(YagiMode next)
    {
        mode = next;
        Messages.Message("PhobosRadioYagi_ModeSet".Translate(parent.LabelShort.Named("ANTENNA"), ModeLabel(mode).Named("MODE")),
            parent, MessageTypeDefOf.SilentInput, historical: false);
    }

    public override string CompInspectStringExtra()
    {
        // Packed up (Radio 0.154.0) it points nowhere.
        if (!parent.Spawned) return string.Empty;
        float? target = Target();
        string line = "PhobosRadioYagi_Pointing".Translate(CompassOf(bearing).Named("DIRECTION"), bearing.ToString("0").Named("DEGREES"));
        if (target is { } to && Mathf.Abs(Mathf.DeltaAngle(bearing, to)) > 0.5f)
            line += " " + "PhobosRadioYagi_Turning".Translate(CompassOf(to).Named("DIRECTION"));
        else if (mode == YagiMode.Sweep && Idle()) line += " " + "PhobosRadioYagi_Sweeping".Translate();
        return line;
    }

    static string CompassOf(float degrees) => Services.RadarWarning.CompassOf(degrees);

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref bearing, "PhobosYagi_Bearing");
        Scribe_Values.Look(ref mode, "PhobosYagi_Mode", YagiMode.LatestCall);
        Scribe_Collections.Look(ref heard, "PhobosYagi_Heard", LookMode.Deep);
        Scribe_Values.Look(ref callBearing, "PhobosYagi_CallBearing");
        Scribe_Values.Look(ref callUntil, "PhobosYagi_CallUntil");
        heard ??= new List<Heard>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) drawnFrom = bearing;
    }
}
