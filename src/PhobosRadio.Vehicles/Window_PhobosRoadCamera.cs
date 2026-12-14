using System;
using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>The road camera button's picture (Radio 0.180.1, the owner's pick of 4 Dec 2026), else the signal bars (never the red X).</summary>
[StaticConstructorOnStartup]
public static class RoadCameraTextures
{
    public static readonly Texture2D Camera = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/RoadCamera", false) ?? Phobos.Radio.UI.RadioTextures.Signal;
}

/// <summary>
/// The view through a convoy's road camera (Radio 0.180.0; docs/development/radio-data-links.md, slice 6 part 2), as it arrives at home: sharper and smoother
/// the more of it gets through, and grey specks with the reason when none does. Presentation only: <see cref="RoadCameras"/> decides, and
/// <see cref="RoadView"/> paints.
/// <para>Cost: while it is open, up to <see cref="MostFrames"/> paintings a second of 240 by 135 pixels or fewer (one to two thousandths of a second
/// each on the agent's bench, outside the game); with the game paused, one. The way home is looked at every <see cref="RoadCameras.KeepTicks"/> ticks.</para>
/// </summary>
public sealed class Window_PhobosRoadCamera : KitPanel
{
    const int FullWidth = 240, FullHeight = 135;
    const float MostFrames = 12f, LeastFrames = 4f, NoPictureFrames = 8f;
    static readonly Color Bezel = new(0.09f, 0.10f, 0.11f), BezelEdge = new(0.26f, 0.28f, 0.30f), Ink = new(0.90f, 0.95f, 0.90f), Live = new(1f, 0.28f, 0.22f);

    VehicleCaravan convoy;
    VehiclePawn vehicle;
    RoadPicture? picture;
    RoadView? view;
    Texture2D? screen;
    Color32[] colours = Array.Empty<Color32>();
    byte[] specks = Array.Empty<byte>();
    /// <summary>The last view's points, used again by the next one of its size.</summary>
    byte[]? points;
    int readTick = -99999, frame;
    float nextFrame, lastFrame, metres, seconds;
    bool painted;

    public Window_PhobosRoadCamera(VehicleCaravan convoy, VehiclePawn vehicle)
    {
        this.convoy = convoy;
        this.vehicle = vehicle;
    }

    protected override Vector2 WantedSize => new(676f, 520f);

    public static void Open(VehicleCaravan convoy, VehiclePawn vehicle)
    {
        KitWindow.Open(new Window_PhobosRoadCamera(convoy, vehicle));
    }

    public override void PostClose()
    {
        base.PostClose();
        RoadCameras.StopWatching();
        if (screen != null) UnityEngine.Object.Destroy(screen);
        screen = null;
    }

    bool Gone => convoy.Destroyed || !convoy.VehiclesListForReading.Contains(vehicle);

    void Show((VehicleCaravan Convoy, VehiclePawn Vehicle) other)
    {
        (convoy, vehicle) = other;
        metres = 0f;
        readTick = -99999;
    }

    void Read()
    {
        readTick = Find.TickManager.TicksGame;
        picture = RoadCameras.HasCamera(vehicle) ? RoadCameras.Of(convoy) : null;
        painted = false;
        // Radio 0.181.0: while it is watched it holds its channels; with no picture they are free again.
        RoadCameras.Watch(convoy, vehicle, picture);
        if (picture is not { Shown: true } shown)
        {
            view = null;
            return;
        }
        // What gets through is fewer points and fewer frames, each by the root of it, so the two together are the share of the speed there is.
        float root = Mathf.Sqrt((float)shown.Share);
        view = new RoadView(RoadCameras.Scene(convoy, vehicle), Mathf.RoundToInt(FullWidth * root), Mathf.RoundToInt(FullHeight * root), points);
        points = view.Pixels;
    }

    protected override void DrawBody(Rect inRect, Rect whole) => Draw(inRect);

    void Draw(Rect inRect)
    {
        if (Gone)
        {
            // Its convoy came home, broke up or was lost: another camera if there is one.
            RoadCameras.StopWatching();
            List<(VehicleCaravan, VehiclePawn)> left = RoadCameras.All();
            if (left.Count == 0)
            {
                Widgets.Label(inRect, "PhobosRadioRoad_Gone".Translate());
                return;
            }
            Show(left[0]);
        }
        int now = Find.TickManager.TicksGame;
        if (now - readTick >= RoadCameras.KeepTicks || now < readTick) Read();

        var tube = new Rect(inRect.x, inRect.y + 4f, inRect.width, inRect.width * FullHeight / FullWidth);
        if (Event.current.type == EventType.Repaint) Advance();
        Widgets.DrawBoxSolid(tube, Bezel);
        GUI.color = BezelEdge;
        Widgets.DrawBox(tube, 2);
        GUI.color = Color.white;
        Rect glass = tube.ContractedBy(8f);
        if (screen != null) GUI.DrawTexture(glass, screen, ScaleMode.StretchToFill);
        Overlay(glass);

        var under = new Rect(inRect.x, tube.yMax + 8f, inRect.width, inRect.yMax - tube.yMax - 8f);
        const float button = 150f;
        Widgets.Label(new Rect(under.x, under.y, under.width - button - 12f, under.height), picture == null ? "PhobosRadioRoad_CameraDown".Translate().Resolve() : RoadCameras.Line(picture));
        if (Widgets.ButtonText(new Rect(under.xMax - button, under.y, button, 28f), "PhobosRadioRoad_Next".Translate())) Next();
        if (Widgets.ButtonText(new Rect(under.xMax - button, under.y + 32f, button, 28f), "PhobosRadioRoad_ShowConvoy".Translate())) CameraJumper.TryJumpAndSelect(convoy);
    }

    void Next()
    {
        List<(VehicleCaravan Convoy, VehiclePawn Vehicle)> all = RoadCameras.All();
        if (all.Count <= 1)
        {
            Messages.Message("PhobosRadioRoad_OnlyOne".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Show(all[(all.FindIndex(one => one.Vehicle == vehicle) + 1) % all.Count]);
    }

    /// <summary>The next frame, when it is due: the road goes by with the game, and stands still with it paused.</summary>
    void Advance()
    {
        float real = Time.realtimeSinceStartup;
        if (real < nextFrame && painted) return;
        bool paused = Find.TickManager.Paused;
        float passed = Mathf.Min(0.5f, real - lastFrame);
        lastFrame = real;
        if (view is not { } road)
        {
            nextFrame = real + 1f / NoPictureFrames;
            int width = FullWidth / 2, height = FullHeight / 2;
            if (specks.Length != width * height * 4) specks = new byte[width * height * 4];
            RoadView.NoPicture(specks, ++frame);
            Put(specks, width, height);
            painted = true;
            return;
        }
        double share = picture?.Share ?? 1;
        nextFrame = real + 1f / Mathf.Max(LeastFrames, MostFrames * Mathf.Sqrt((float)share));
        if (paused && painted) return;
        if (!paused)
        {
            seconds += passed;
            metres += passed * RoadCameras.ScreenSpeed(convoy);
        }
        road.Paint(metres, seconds, VehicleMotion.Moving(convoy) && !paused);
        // Blocks go missing a few times a second, not with each frame.
        road.Spoil(share, (int)(seconds * 3f));
        Put(road.Pixels, road.Width, road.Height);
        painted = true;
    }

    void Put(byte[] pixels, int width, int height)
    {
        if (screen == null || screen.width != width || screen.height != height)
        {
            if (screen != null) UnityEngine.Object.Destroy(screen);
            screen = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            colours = new Color32[width * height];
        }
        for (int i = 0; i < colours.Length; i++) colours[i] = new Color32(pixels[i * 4], pixels[i * 4 + 1], pixels[i * 4 + 2], 255);
        screen.SetPixels32(colours);
        screen.Apply(false);
    }

    /// <summary>What the camera writes over its picture: which it is, when, where, and how much of it comes through.</summary>
    void Overlay(Rect glass)
    {
        Rect text = glass.ContractedBy(8f);
        Vector2 place = Find.WorldGrid.LongLatOf(convoy.Tile);
        bool shown = picture is { Shown: true };
        if (shown && (Find.TickManager.Paused || Time.realtimeSinceStartup % 1.4f < 0.9f)) Widgets.DrawBoxSolid(new Rect(text.x, text.y + 6f, 8f, 8f), Live);
        // Radio 0.476.1: each line's two ends share it, never written over each other; one cut short shows all of itself as a tooltip.
        Line(new Rect(text.x + 14f, text.y, text.width - 14f, 22f), TextAnchor.UpperLeft, TextAnchor.UpperRight,
            convoy.LabelCap + ", " + vehicle.LabelShortCap, GenDate.DateFullStringWithHourAt(Find.TickManager.TicksAbs, place));
        Line(new Rect(text.x, text.yMax - 22f, text.width, 22f), TextAnchor.LowerLeft, TextAnchor.LowerRight, place.y.ToStringLatitude() + " " + place.x.ToStringLongitude(),
            shown ? "PhobosRadioRoad_Share".Translate(((float)picture!.Share).ToStringPercent().Named("SHARE")).Resolve() : null);
        if (!shown) Say(text, TextAnchor.MiddleCenter, "PhobosRadioRoad_NoPicture".Translate());
    }

    static void Line(Rect rect, TextAnchor leftAnchor, TextAnchor rightAnchor, string left, string? right)
    {
        float Wide(string? words)
        {
            if (string.IsNullOrEmpty(words)) return 0f;
            using (new TextBlock(GameFont.Small)) return Text.CalcSize(words).x + 1f;
        }
        SpreadRule.Layout layout = SpreadRule.For(rect.width, Wide(left), 0f, Wide(right));
        Part(rect, layout.Left, leftAnchor, left);
        Part(rect, layout.Right, rightAnchor, right);
    }

    static void Part(Rect rect, SpreadRule.Place place, TextAnchor anchor, string? words)
    {
        if (string.IsNullOrEmpty(words) || place.Width <= 0f) return;
        var at = new Rect(rect.x + place.X, rect.y, place.Width, rect.height);
        string shown;
        using (new TextBlock(GameFont.Small)) shown = place.Cut ? words!.Truncate(place.Width) : words!;
        Say(at, anchor, shown);
        if (place.Cut) TooltipHandler.TipRegion(at, words);
    }

    static void Say(Rect rect, TextAnchor anchor, string words)
    {
        using (new TextBlock(GameFont.Small, anchor, new Color(0f, 0f, 0f, 0.85f))) Widgets.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), words);
        using (new TextBlock(GameFont.Small, anchor, Ink)) Widgets.Label(rect, words);
    }
}
