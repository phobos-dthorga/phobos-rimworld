using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Kit;
using Phobos.Framework.Interface;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>The microwave links' pictures: a dish's own head once it ships, else the signal bars (never the red X).</summary>
[StaticConstructorOnStartup]
public static class BackboneTextures
{
    public static readonly Texture2D Dish = ContentFinder<Texture2D>.Get("Phobos/Radio/Things/Microwave/DishHead", false) ?? RadioTextures.Signal;
    public static readonly Texture2D TakeDown = ContentFinder<Texture2D>.Get("UI/Designators/Uninstall", false) ?? Dish;
}

/// <summary>A microwave link in the player's words (Radio 0.151.0). Presentation only; <see cref="Backbone"/> decides.</summary>
public static class BackboneText
{
    /// <summary>How a link stands, in a word or two.</summary>
    public static string Word(BackboneState state) => (state switch
    {
        BackboneState.Up => "PhobosRadioMw_WordUp".Translate(),
        BackboneState.Aiming => "PhobosRadioMw_WordAiming".Translate(),
        BackboneState.Rain => "PhobosRadioMw_WordRain".Translate(),
        _ => "PhobosRadioMw_WordDown".Translate(),
    }).Resolve();

    /// <summary>Why a link is not up, as a sentence; <paramref name="place"/> is the end at fault, where it is one end's,
    /// and <paramref name="wanting"/> the end a troposcatter set is wanting at, where that is why.</summary>
    public static string Reason(BackboneState state, string place, SetShort? wanting = null) => (state switch
    {
        BackboneState.Aiming => "PhobosRadioMw_ReasonAiming".Translate(),
        BackboneState.NoDish => "PhobosRadioMw_ReasonNoDish".Translate(place.Named("PLACE")),
        BackboneState.Roofed => "PhobosRadioMw_ReasonRoofed".Translate(place.Named("PLACE")),
        BackboneState.Broken => "PhobosRadioMw_ReasonBroken".Translate(place.Named("PLACE")),
        BackboneState.NoPower => "PhobosRadioMw_ReasonNoPower".Translate(place.Named("PLACE")),
        BackboneState.Unmanned => "PhobosRadioMw_ReasonUnmanned".Translate(place.Named("PLACE")),
        BackboneState.WornOut => "PhobosRadioMw_ReasonWornOut".Translate(place.Named("PLACE")),
        BackboneState.Horizon => "PhobosRadioMw_ReasonHorizon".Translate(),
        BackboneState.Ground => "PhobosRadioMw_ReasonGround".Translate(),
        BackboneState.Rain => "PhobosRadioMw_ReasonRain".Translate(),
        BackboneState.Weak => "PhobosRadioMw_ReasonWeak".Translate(),
        BackboneState.NoSet => "PhobosRadioMw_ReasonNoSet".Translate((wanting?.Place.LabelCap ?? place).Named("PLACE")),
        BackboneState.NoSetPower => "PhobosRadioMw_ReasonNoSetPower".Translate((wanting?.Place.LabelCap ?? place).Named("PLACE"), (wanting?.Needs ?? 0f).ToString("N0").Named("NEED"),
            (wanting?.Has ?? 0f).ToString("N0").Named("HAS")),
        _ => "PhobosRadioMw_ReasonNone".Translate(),
    }).Resolve();

    /// <summary>Why a link is not up, with how long is left while its dishes are still being seen to.</summary>
    public static string Reason(BackboneLink link)
    {
        string reason = Reason(link.State, link.Fault?.Label ?? "", link.State is BackboneState.NoSet or BackboneState.NoSetPower ? Backbone.SetShortOf(link) : null);
        int left = link.readyTick - Find.TickManager.TicksGame;
        return link.State == BackboneState.Aiming && left > 0 ? reason + " " + "PhobosRadioMw_Left".Translate(left.ToStringTicksToPeriod().Named("TIME")).Resolve() : reason;
    }

    /// <summary>A speed, or that nothing crosses.</summary>
    public static string Speed(double bitsPerSecond) => bitsPerSecond > 0 ? RadioData.Speed(bitsPerSecond) : "PhobosRadio_DataNone".Translate().Resolve();

    /// <summary>How the lasers beside a link's dishes stand, in a word or two, and as a sentence; null with none (Radio 0.194.0).</summary>
    public static (string Word, string Why, Color Colour)? Light(BackboneLink link) => link.Light == LightState.None || !link.Up ? null
        : (("PhobosRadioMw_Light" + link.Light).Translate().Resolve(),
            ("PhobosRadioMw_Light" + link.Light + "Tip").Translate(link.band!.LabelCap.Named("BAND")).Resolve(),
            link.OnLight ? PhobosWidgets.Good : PhobosWidgets.Caution);

    /// <summary>The laser's line in the list of bands (Radio 0.552.0): it is never chosen, it takes over by itself, and the list says so and how it stands.</summary>
    public static string LaserChoice(BackboneLink link, bool heads) =>
        (Light(link) is { } light ? "PhobosRadioMw_BandLaser".Translate(light.Word.Named("STATE"))
            : heads ? "PhobosRadioMw_BandLaserWaits".Translate() : "PhobosRadioMw_BandLaserNone".Translate()).Resolve();

    /// <summary>A link in one line for an inspect pane, from one of its ends.</summary>
    public static string Line(BackboneLink link, WorldObject here)
    {
        string there = link.Other(here).Label;
        return link.OnLight
            ? "PhobosRadioMw_LineLight".Translate(there.Named("PLACE"), link.band!.LabelCap.Named("BAND"), Speed(link.SlowerWay).Named("SPEED")).Resolve()
            : link.Up
            ? "PhobosRadioMw_LineUp".Translate(there.Named("PLACE"), link.band!.LabelCap.Named("BAND"), Speed(link.SlowerWay).Named("SPEED")).Resolve()
            : "PhobosRadioMw_LineDown".Translate(there.Named("PLACE"), Reason(link).Named("REASON")).Resolve();
    }

    /// <summary>A mast's or a post's dishes in lines for its inspect pane, or null with none.</summary>
    public static string? Lines(WorldObject place)
    {
        if (!Backbone.Available) return null;
        List<BackboneDish> dishes = Backbone.Dishes(place);
        if (dishes.Count == 0) return null;
        var text = new StringBuilder();
        foreach (BackboneDish dish in dishes)
            if (dish.Link != null) text.AppendLine(Line(dish.Link, place));
        int free = dishes.Count(dish => dish.Link == null);
        if (free > 0) text.AppendLine("PhobosRadioMw_DishesFree".Translate(free.Named("COUNT")).Resolve());
        return text.ToString().TrimEndNewlines();
    }

    /// <summary>How a link's state is coloured everywhere.</summary>
    public static Color Colour(BackboneState state) => state switch
    {
        BackboneState.Up => PhobosWidgets.Good,
        BackboneState.Aiming or BackboneState.Rain => PhobosWidgets.Caution,
        _ => PhobosWidgets.Bad,
    };
}

/// <summary>The microwave links' buttons: the window, and fitting and taking down a dish at a mast or a post.</summary>
public static class BackboneButtons
{
    public static Command_Action Open(WorldObject place) => new()
    {
        defaultLabel = "PhobosRadioMw_Open".Translate(),
        defaultDesc = "PhobosRadioMw_OpenDesc".Translate(),
        icon = BackboneTextures.Dish,
        action = () => Window_Backbone.Open(place),
    };

    /// <summary>For a mast or a post itself, while there are dishes in the game.</summary>
    public static IEnumerable<Gizmo> ForPlace(WorldObject place)
    {
        if (Backbone.Available) yield return Open(place);
    }

    /// <summary>For a caravan of the colony's on its tile.</summary>
    public static IEnumerable<Gizmo> ForCaravan(Caravan caravan, IDishSite site)
    {
        if (!Backbone.Available || !caravan.IsPlayerControlled) yield break;
        var place = (WorldObject)site;
        var fit = new Command_Action
        {
            defaultLabel = "PhobosRadioMw_Fit".Translate(),
            defaultDesc = "PhobosRadioMw_FitDesc".Translate(place.LabelCap.Named("PLACE")),
            icon = BackboneTextures.Dish,
            action = () =>
            {
                List<Thing> kinds = Backbone.Carried(caravan).GroupBy(Backbone.KindOf).Select(group => group.First()).ToList();
                if (kinds.Count == 1) Backbone.Fit(caravan, site, kinds[0]);
                else Find.WindowStack.Add(new FloatMenu(kinds.Select(packed => new FloatMenuOption(Backbone.KindOf(packed)!.LabelCap, () => Backbone.Fit(caravan, site, packed))).ToList()));
            },
        };
        if (Backbone.FitRefusal(caravan, site) is { } why) fit.Disable(why);
        yield return fit;
        List<BackboneDish> dishes = Backbone.Dishes(place);
        if (dishes.Count == 0) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosRadioMw_TakeDown".Translate(),
            defaultDesc = "PhobosRadioMw_TakeDownDesc".Translate(place.LabelCap.Named("PLACE")),
            icon = BackboneTextures.TakeDown,
            action = () => Find.WindowStack.Add(new FloatMenu(dishes.Select(dish => new FloatMenuOption(dish.Link == null
                    ? "PhobosRadioMw_TakeDownFree".Translate(dish.Name.Named("DISH")).Resolve()
                    : "PhobosRadioMw_TakeDownAimed".Translate(dish.Name.Named("DISH"), dish.Link.Other(place).Label.Named("PLACE")).Resolve(),
                () => Backbone.TakeDown(caravan, site, dish))).ToList())),
        };
    }
}

/// <summary>
/// The colony's microwave links on the world map (Radio 0.151.0; docs/development/radio-data-links.md, DL55): a beam along each, the brighter the faster it
/// runs, amber where rain holds it back, and broken where it is down; while a call or data crosses, a light runs along it each way. Satellite mail is drawn going
/// up and coming down too (Radio 0.179.0): three lines for each place it crosses at.
/// <para>Cost: nothing unless the world map is shown, the setting is on and there are links; then about a dozen short lines a link each frame.</para>
/// </summary>
public sealed class WorldComponent_PhobosBackboneView : WorldComponent
{
    const int Dashes = 9;
    /// <summary>How many seconds a light takes along a link, and the share of the link it covers (authored, for looks).</summary>
    const float LightSeconds = 2.4f, LightShare = 0.09f;
    static readonly Color Beam = new(0.36f, 0.88f, 1f), Wet = new(1f, 0.72f, 0.28f), Down = new(0.95f, 0.36f, 0.30f), Light = new(1f, 1f, 1f, 0.95f), Data = new(0.45f, 1f, 0.66f, 0.7f), Hf = new(0.95f, 0.65f, 0.35f, 0.7f);
    static readonly Dictionary<Color, Material> materials = new();

    public WorldComponent_PhobosBackboneView(World world) : base(world) { }

    static Material For(Color colour)
    {
        if (materials.TryGetValue(colour, out Material? material) && material != null) return material;
        return materials[colour] = MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.WorldOverlayTransparent, colour, 3591);
    }

    /// <summary>A link's colour: its state's, and while it is up as much nearer amber as rain has slowed it, in five steps, so the materials stay few.</summary>
    static Color ColourOf(BackboneLink link)
    {
        if (link.State is BackboneState.Aiming or BackboneState.Rain) return Wet;
        if (!link.Up) return Down;
        (double there, double back) = link.SpeedIn(0, RadioRulesDef.Current);
        double dry = System.Math.Min(there, back);
        float share = dry > 0 ? Mathf.Clamp01((float)(link.SlowerWay / dry)) : 1f;
        Color colour = Color.Lerp(Wet, Beam, Mathf.Round(share * 4f) / 4f);
        colour.a = 0.9f;
        return colour;
    }

    /// <summary>Whether a letter's crossing by HF was drawn last frame, for test row 1282.</summary>
    bool hfDrawn;

    public override void WorldComponentUpdate()
    {
        if (!RadioMod.Settings.showMicrowaveBeams || !WorldRendererUtility.WorldSelected) return;
        // Radio 0.174.0: data crossing by radio, hop by hop, for as long as it crosses.
        foreach (DataHop hop in DataWays.Carrying())
        {
            // Radio 0.181.0: a road camera's picture may go by a satellite.
            WorldObject_PhobosSatellite? up = hop.A.Owner as WorldObject_PhobosSatellite, down = hop.B.Owner as WorldObject_PhobosSatellite;
            if (up == null && down == null) DrawData(Find.WorldGrid.GetTileCenter(hop.A.Tile), Find.WorldGrid.GetTileCenter(hop.B.Tile), Data);
            else if (up != null && down != null) KitGlobe.Segment(up.DrawPos, down.DrawPos, For(Data), 0.45f);
            else DrawSky(Find.WorldGrid.GetTileCenter(up == null ? hop.A.Tile : hop.B.Tile), (up ?? down)!.DrawPos, mail: false);
        }
        // Radio 0.188.0: mail crossing by HF, the whole way over the planet.
        bool crossed = hfDrawn;
        hfDrawn = false;
        foreach ((PlanetTile a, PlanetTile b) in MailSteps.Carrying())
        {
            hfDrawn = true;
            DrawData(Find.WorldGrid.GetTileCenter(a), Find.WorldGrid.GetTileCenter(b), Hf);
            if (Seen.Wants("radio.mail-hf-drawn")) Seen.Note("radio.mail-hf-drawn");
        }
        // Test row 1282: a line drawn a frame ago, and none now.
        if (crossed && !hfDrawn && Seen.Wants("radio.mail-hf-gone")) Seen.Note("radio.mail-hf-gone");
        // Radio 0.179.0: satellite mail going up and coming down, at whichever place it does.
        foreach ((WorldObject_PhobosSatellite satellite, PlanetTile tile) in SatelliteSky.Carrying()) DrawSky(Find.WorldGrid.GetTileCenter(tile), satellite.DrawPos, mail: true);
        foreach (BackboneLink link in Backbone.All)
        {
            if (link.a.place is not { Destroyed: false } a || link.b.place is not { Destroyed: false } b) continue;
            Draw(link, a.DrawPos, b.DrawPos);
        }
    }

    static void Draw(BackboneLink link, Vector3 from, Vector3 to)
    {
        Material material = For(ColourOf(link));
        if (!link.Up)
        {
            for (int i = 0; i < Dashes; i++)
                KitGlobe.Arc(Vector3.Slerp(from, to, (i + 0.2f) / Dashes), Vector3.Slerp(from, to, (i + 0.7f) / Dashes), material, 0.6f);
            NoteSeen(link, "down");
            return;
        }
        // Wider the faster: from 1 Mbit/s up, a step a tenfold.
        float width = Mathf.Clamp(0.7f + 0.25f * Mathf.Log10(Mathf.Max(1f, (float)(link.SlowerWay / 1e6))), 0.7f, 1.4f);
        KitGlobe.Arc(from, to, material, width);
        if (link.Carrying)
        {
            float at = Time.realtimeSinceStartup / LightSeconds % 1f;
            RunLight(from, to, at, width);
            RunLight(to, from, (at + 0.5f) % 1f, width);
            NoteSeen(link, "carrying");
        }
        else NoteSeen(link, "up");
    }

    static void DrawData(Vector3 from, Vector3 to, Color colour)
    {
        KitGlobe.Arc(from, to, For(colour), 0.45f);
        float at = Time.realtimeSinceStartup / LightSeconds % 1f;
        RunLight(from, to, at, 0.6f);
        RunLight(to, from, (at + 0.5f) % 1f, 0.6f);
        if (Seen.Wants("radio.data-way-drawn")) Seen.Note("radio.data-way-drawn");
    }

    /// <summary>A straight line from a place up to the satellite over it, with a light each way; none while it has gone below the horizon since.</summary>
    static void DrawSky(Vector3 ground, Vector3 satellite, bool mail)
    {
        if (Vector3.Dot(satellite - ground, ground) <= 0f) return;
        Vector3 from = ground * 1.001f;
        KitGlobe.Segment(from, satellite, For(Data), 0.45f);
        float at = Time.realtimeSinceStartup / LightSeconds % 1f;
        Light2(at);
        Light2(1f - at);
        if (mail && Seen.Wants("radio.sky-mail-drawn")) Seen.Note("radio.sky-mail-drawn");

        void Light2(float t) => KitGlobe.Segment(Vector3.Lerp(from, satellite, t * (1f - LightShare)), Vector3.Lerp(from, satellite, t * (1f - LightShare) + LightShare), For(Light), 0.9f);
    }

    static void RunLight(Vector3 from, Vector3 to, float at, float width) =>
        KitGlobe.Arc(Vector3.Slerp(from, to, at * (1f - LightShare)), Vector3.Slerp(from, to, at * (1f - LightShare) + LightShare), For(Light), width * 1.5f);

    static void NoteSeen(BackboneLink link, string how)
    {
        if (Seen.Wants("radio.backbone-beams", null, how)) Seen.Note("radio.backbone-beams", null, link.a.Label + " to " + link.b.Label, how);
    }
}

/// <summary>A microwave link is down for something the colony can mend (Radio 0.151.0): not for rain, and not while its dishes are seen to.</summary>
public class Alert_PhobosBackboneDown : Alert
{
    readonly List<GlobalTargetInfo> culprits = new();

    public Alert_PhobosBackboneDown()
    {
        defaultLabel = "PhobosRadioMw_AlertLabel".Translate();
        defaultPriority = AlertPriority.Medium;
    }

    static IEnumerable<BackboneLink> DownNow() =>
        Backbone.All.Where(link => link.State is not (BackboneState.Up or BackboneState.Aiming or BackboneState.Rain));

    public override AlertReport GetReport()
    {
        culprits.Clear();
        if (Backbone.All.Count == 0) return AlertReport.Inactive;
        foreach (BackboneLink link in DownNow())
        {
            BackboneEnd end = link.Fault ?? link.a;
            if (end.building is { Spawned: true } dish) culprits.Add(dish);
            else if (end.place is { Destroyed: false } place) culprits.Add(place);
        }
        return culprits.Count == 0 ? AlertReport.Inactive : AlertReport.CulpritsAre(culprits);
    }

    public override TaggedString GetExplanation()
    {
        var text = new StringBuilder("PhobosRadioMw_AlertDesc".Translate());
        foreach (BackboneLink link in DownNow())
            text.AppendLine().Append("  - ").Append("PhobosRadioMw_AlertLine".Translate(link.a.Label.Named("PLACE"), link.b.Label.Named("OTHER"),
                BackboneText.Reason(link).Named("REASON")).Resolve());
        return text.ToString();
    }
}
