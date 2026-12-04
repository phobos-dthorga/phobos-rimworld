using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A place's microwave links (Radio 0.151.0; docs/development/radio-data-links.md, DL22 to DL28 and DL55): each dish there with the link it is aimed along (its
/// side view, its speed each way now and in heavy rain), a free dish's choice of places, and every place the links join this one to.
/// Presentation only: <see cref="Backbone"/> decides. Read again when a link changes, and at most every 250 ticks.
/// </summary>
public class Window_Backbone : Window
{
    const string Key = "The microwave links window";
    const float HeaderHeight = 30f, TileHeight = 40f, Gap = 4f, CardGap = 12f, ButtonHeight = 28f, FreeHeight = 40f, JoinedHeight = 30f, NoteHeight = 22f;

    readonly WorldObject place;
    Vector2 scroll;
    float viewHeight = 600f;
    List<BackboneDish> dishes = new();
    List<(WorldObject Place, BackboneWay Way)> joined = new();
    readonly Dictionary<BackboneLink, WorldLinkPath> paths = new();
    int readTick = -99999, readVersion = -1;

    Window_Backbone(WorldObject place)
    {
        this.place = place;
        doCloseX = true;
        doCloseButton = true;
        draggable = true;
        closeOnClickedOutside = false;
        absorbInputAroundWindow = false;
        forcePause = false;
        preventCameraMotion = false;
    }

    public override Vector2 InitialSize => new(760f, 700f);

    public static void Open(WorldObject place)
    {
        Find.WindowStack.TryRemove(typeof(Window_Backbone), doCloseSound: false);
        Find.WindowStack.Add(new Window_Backbone(place));
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (place.Destroyed) { Close(); return; }
        if (UiGuard.Resting(Key)) { UiGuard.Fallback(inRect); return; }
        try { Draw(inRect); } catch (Exception e) { UiGuard.Report(Key, e); }
    }

    void Read()
    {
        int now = Find.TickManager.TicksGame;
        if (readVersion == Backbone.Version && now >= readTick && now - readTick < Backbone.LookTicks) return;
        readTick = now;
        if (readVersion != Backbone.Version) paths.Clear();
        readVersion = Backbone.Version;
        dishes = Backbone.Dishes(place).OrderBy(dish => dish.Link == null).ToList();
        joined = Backbone.Joined(place);
    }

    WorldLinkPath? PathOf(BackboneLink link)
    {
        if (link.Nodes is not { } ends) return null;
        if (!paths.TryGetValue(link, out WorldLinkPath? path))
            paths[link] = path = link.a.place == place ? WorldLinkPath.For(ends.A, ends.B, RadioRulesDef.Current) : WorldLinkPath.For(ends.B, ends.A, RadioRulesDef.Current);
        return path;
    }

    void Draw(Rect inRect)
    {
        Read();
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 40f, 34f), "PhobosRadioMw_Title".Translate(place.LabelCap.Named("PLACE")));
        Text.Font = GameFont.Small;
        var body = new Rect(inRect.x, inRect.y + 40f, inRect.width, inRect.height - 40f - CloseButSize.y - 8f);
        var view = new Rect(0f, 0f, body.width - 16f, viewHeight);
        Widgets.BeginScrollView(body, ref scroll, view);
        float y = PhobosRows.SectionBar(0f, view.width, BackboneTextures.Dish, "PhobosRadioMw_SectionDishes".Translate(), dishes.Count.ToString());
        if (dishes.Count == 0)
        {
            string how = (place is IDishSite ? "PhobosRadioMw_NoDishesAway" : "PhobosRadioMw_NoDishesHome").Translate().Resolve();
            float height = Text.CalcHeight(how, view.width - 8f);
            Widgets.Label(new Rect(4f, y, view.width - 8f, height), how);
            y += height + CardGap;
        }
        foreach (BackboneDish dish in dishes)
            y = dish.Link is { } link ? LinkCard(link, dish, view.width, y) : FreeCard(dish, view.width, y);
        if (joined.Count > 0)
        {
            y = PhobosRows.SectionBar(y + 4f, view.width, RadioTextures.Signal, "PhobosRadioMw_SectionJoined".Translate(), joined.Count.ToString());
            foreach ((WorldObject far, BackboneWay way) in joined) y = JoinedRow(far, way, view.width, y);
        }
        Widgets.EndScrollView();
        viewHeight = y + 4f;
    }

    float FreeCard(BackboneDish dish, float width, float y)
    {
        var card = new Rect(0f, y, width, FreeHeight);
        Widgets.DrawBoxSolid(card, new Color(1f, 1f, 1f, 0.03f));
        PhobosRows.Edge(card, PhobosWidgets.Off);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            Widgets.Label(new Rect(12f, y, width - 200f, FreeHeight), "PhobosRadioMw_FreeDish".Translate(dish.Name.Named("DISH"),
                dish.Figures.diameterMetres.ToString("0.#").Named("METRES")));
        var aim = new Rect(width - 168f, y + (FreeHeight - ButtonHeight) / 2f, 160f, ButtonHeight);
        if (Widgets.ButtonText(aim, "PhobosRadioMw_Aim".Translate())) Find.WindowStack.Add(new FloatMenu(AimOptions(dish)));
        TooltipHandler.TipRegion(aim, "PhobosRadioMw_AimTip".Translate());
        return y + FreeHeight + CardGap;
    }

    static List<FloatMenuOption> AimOptions(BackboneDish dish)
    {
        var options = new List<FloatMenuOption>();
        foreach (BackboneDish target in Backbone.Targets(dish))
        {
            string km = WorldDistance.Text(WorldDistance.Km(dish.Place.Tile, target.Place.Tile));
            (BackbonePrediction? best, BackboneState why) = Backbone.BestBand(dish, target);
            options.Add(best == null
                ? new FloatMenuOption("PhobosRadioMw_AimRefused".Translate(target.Place.LabelCap.Named("PLACE"), km.Named("KM"), BackboneText.Reason(why, "").Named("REASON")), null)
                : new FloatMenuOption("PhobosRadioMw_AimAt".Translate(target.Place.LabelCap.Named("PLACE"), km.Named("KM"), best.Band.LabelCap.Named("BAND"),
                    BackboneText.Speed(best.DryBps).Named("SPEED")), () => Backbone.Aim(dish, target, best.Band)));
        }
        if (options.Count == 0) options.Add(new FloatMenuOption("PhobosRadioMw_AimNowhere".Translate(), null));
        return options;
    }

    float LinkCard(BackboneLink link, BackboneDish dish, float width, float y)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        WorldLinkPath? path = PathOf(link);
        bool reason = !link.Up, past = SignalPicture.Has(SignalBook.Link(link));
        float height = HeaderHeight + (path != null ? WorldPathProfile.Height + Gap : 0f) + (TileHeight + Gap) * 2f + (reason ? NoteHeight : 0f) + (past ? SignalPicture.Height + Gap + 2f : 0f) + ButtonHeight + 10f;
        var card = new Rect(0f, y, width, height);
        Color colour = BackboneText.Colour(link.State);
        Widgets.DrawBoxSolid(card, new Color(1f, 1f, 1f, 0.03f));
        PhobosRows.Edge(card, colour);
        float x = 12f;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.5f)))
        {
            string title = "PhobosRadioMw_CardTitle".Translate(link.Other(place).Label.Named("PLACE"), link.band!.LabelCap.Named("BAND"), dish.Name.Named("DISH")).Resolve();
            Widgets.Label(new Rect(x, y, 520f, HeaderHeight), title.Truncate(520f));
            x += Mathf.Min(520f, Text.CalcSize(title).x) + 12f;
        }
        x += PhobosRows.Pill(x, y + (HeaderHeight - PhobosRows.PillHeight) / 2f, BackboneText.Word(link.State), colour) + 6f;
        if (BackboneText.Light(link) is { } light)
        {
            float wideAs = PhobosRows.Pill(x, y + (HeaderHeight - PhobosRows.PillHeight) / 2f, light.Word, light.Colour);
            TooltipHandler.TipRegion(new Rect(x, y, wideAs, HeaderHeight), light.Why);
            x += wideAs + 6f;
        }
        if (link.Carrying) PhobosRows.Pill(x, y + (HeaderHeight - PhobosRows.PillHeight) / 2f, "PhobosRadioMw_WordCarrying".Translate(), PhobosWidgets.Good);
        float at = y + HeaderHeight;
        if (path != null)
        {
            WorldPathProfile.Draw(new Rect(8f, at, width - 16f, WorldPathProfile.Height), path, RadioMod.Settings.displayMode);
            at += WorldPathProfile.Height + Gap;
        }

        bool first = link.a.place == place;
        (double there, double back) = link.Speed;
        (double wetThere, double wetBack) = link.SpeedIn(RadioMod.Settings.rainFadesMicrowave ? Backbone.HeavyRain : 0, rules);
        float wide = (width - 16f - 2f * Gap) / 3f;
        int tile = 0;
        void Tile(string label, string value, Color ink, string? tip = null)
        {
            PhobosRows.Tile(new Rect(8f + tile % 3 * (wide + Gap), at + tile / 3 * (TileHeight + Gap), wide, TileHeight), label, value, ink, tip);
            tile++;
        }
        Color SpeedInk(double bps) => bps > 0 ? Color.white : PhobosWidgets.Caution;
        Tile("PhobosRadioMw_TileThere".Translate(), BackboneText.Speed(first ? there : back), SpeedInk(first ? there : back));
        Tile("PhobosRadioMw_TileBack".Translate(), BackboneText.Speed(first ? back : there), SpeedInk(first ? back : there));
        double wet = Math.Min(wetThere, wetBack);
        Tile("PhobosRadioMw_TileHeavyRain".Translate(), link.Evaluation == null ? "PhobosRadio_DataNone".Translate().Resolve() : BackboneText.Speed(wet), SpeedInk(wet),
            "PhobosRadioMw_TileHeavyRainTip".Translate(Backbone.HeavyRain.ToString("0").Named("RAIN")));
        Tile("PhobosRadio_SheetTileDistance".Translate(), path != null ? "PhobosRadioMw_Km".Translate(WorldDistance.Text(path.RealKm(path.Metres)).Named("KM")).Resolve() : "-", Color.white,
            path != null ? WorldLinkText.Apart(path) : null);
        Tile("PhobosRadioMw_TileRain".Translate(), link.RainMm > 0 ? "PhobosRadioMw_RainNow".Translate(link.RainMm.ToString("0").Named("RAIN")).Resolve()
            : "PhobosRadioMw_RainNone".Translate().Resolve(), link.RainMm > 0 ? PhobosWidgets.Caution : Color.white, "PhobosRadioMw_TileRainTip".Translate());
        double limit = link.Evaluation is { } weighed ? RadioData.Of(weighed).Forward.LimitBps : 0;
        Tile("PhobosRadioMw_TileLimit".Translate(), BackboneText.Speed(limit), Color.white, "PhobosRadioMw_TileLimitTip".Translate());
        at += (TileHeight + Gap) * 2f;
        if (reason)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, colour)) Widgets.Label(new Rect(12f, at, width - 20f, NoteHeight), BackboneText.Reason(link).Truncate(width - 20f));
            TooltipHandler.TipRegion(new Rect(12f, at, width - 20f, NoteHeight), BackboneText.Reason(link));
            at += NoteHeight;
        }
        // Radio 0.215.0: the last fifteen days of it; the rain shows.
        if (past)
        {
            SignalPicture.Draw(new Rect(8f, at, width - 16f, SignalPicture.Height), SignalBook.Link(link));
            at += SignalPicture.Height + Gap + 2f;
        }
        if (link.RainDb > 0.5 && link.Up && Seen.Wants("radio.backbone-rain", null, "slowed"))
            Seen.Note("radio.backbone-rain", null, link.a.Label + " to " + link.b.Label, "slowed", new[] { new KeyValuePair<string, double>("rainMm", link.RainMm) });
        Buttons(link, path, width, at);
        return y + height + CardGap;
    }

    void Buttons(BackboneLink link, WorldLinkPath? path, float width, float y)
    {
        const float Wide = 150f;
        float x = 8f;
        bool Button(string label, string tip)
        {
            var rect = new Rect(x, y, Wide, ButtonHeight);
            x += Wide + 6f;
            TooltipHandler.TipRegion(rect, tip);
            return Widgets.ButtonText(rect, label);
        }
        if (Button("PhobosRadioMw_ChangeBand".Translate(), "PhobosRadioMw_ChangeBandTip".Translate(RadioRulesDef.Current.backboneRefitHours.ToString("0.#").Named("HOURS"))))
            Find.WindowStack.Add(new FloatMenu(BandOptions(link)));
        if (path != null && Button("PhobosRadioMw_Details".Translate(), "PhobosRadioMw_DetailsTip".Translate()))
            Find.WindowStack.Add(new Dialog_WorldLink("PhobosRadioWorld_SheetTitle".Translate(link.Other(place).Label.Named("PLACE")),
                () => PathOf(link) is { } now ? new[] { now } : Array.Empty<WorldLinkPath>()));
        if (link.Other(place).place is { Destroyed: false } far && Button("PhobosRadioMw_Show".Translate(), "PhobosRadioMw_ShowTip".Translate()))
            CameraJumper.TryJumpAndSelect(far);
        if (Button("PhobosRadioMw_Release".Translate(), "PhobosRadioMw_ReleaseTip".Translate())) Backbone.Release(link);
    }

    static List<FloatMenuOption> BandOptions(BackboneLink link)
    {
        var options = new List<FloatMenuOption>();
        if (link.a.place == null || link.b.place == null || link.a.kind == null || link.b.kind == null) return options;
        BackboneDish from = Backbone.DishAt(link.a, link), to = Backbone.DishAt(link.b, link);
        foreach (BandDef band in Backbone.Bands)
        {
            if (band == link.band)
            {
                options.Add(new FloatMenuOption("PhobosRadioMw_BandNow".Translate(band.LabelCap.Named("BAND")), null));
                continue;
            }
            // Troposcatter is named once either dish has a set for it.
            if (band.scatter && !from.Fit.Scatter && !to.Fit.Scatter) continue;
            BackbonePrediction would = Backbone.Predict(from, to, band);
            options.Add(would.State == BackboneState.Up
                ? new FloatMenuOption("PhobosRadioMw_BandWould".Translate(band.LabelCap.Named("BAND"), BackboneText.Speed(would.DryBps).Named("DRY"),
                    BackboneText.Speed(would.HeavyRainBps).Named("WET")), () => Backbone.ChangeBand(link, band))
                : new FloatMenuOption("PhobosRadioMw_BandRefused".Translate(band.LabelCap.Named("BAND"), BackboneText.Reason(would.State, "").Named("REASON")), null));
        }
        return options;
    }

    static float JoinedRow(WorldObject far, BackboneWay way, float width, float y)
    {
        var row = new Rect(0f, y, width, JoinedHeight - 2f);
        Widgets.DrawHighlightIfMouseover(row);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            Widgets.Label(new Rect(8f, y, width * 0.5f, JoinedHeight), far.LabelCap.Truncate(width * 0.5f - 12f));
            Widgets.Label(new Rect(width * 0.5f, y, width * 0.22f, JoinedHeight), BackboneText.Speed(way.Worth));
            Widgets.Label(new Rect(width * 0.72f, y, width * 0.28f - 8f, JoinedHeight), "PhobosRadioMw_JoinedLinks".Translate(way.Hops.Named("LINKS")));
        }
        TooltipHandler.TipRegion(row, () =>
        {
            BackboneLink? slowest = Backbone.Links(way).Select(hop => hop.Link).OrderBy(link => link.SlowerWay).FirstOrDefault();
            return slowest == null ? "" : "PhobosRadioMw_JoinedTip".Translate(slowest.a.Label.Named("PLACE"), slowest.b.Label.Named("OTHER")).Resolve();
        }, far.ID * 397 ^ 0x4D57);
        if (Widgets.ButtonInvisible(row)) CameraJumper.TryJumpAndSelect(far);
        return y + JoinedHeight;
    }
}
