using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Every satellite of the player's and when it next passes over each home (Radio 0.103.0; docs/development/radio-orbit-and-satellites.md,
/// slice 1). Presentation only: the lines come from <see cref="Satellites.PassText"/>, read again at most every 250 ticks.
/// </summary>
public class Window_SatellitePasses : Window
{
    Vector2 scroll;
    readonly List<(string Call, string Lines)> rows = new();
    int readTick = -99999;

    public Window_SatellitePasses()
    {
        doCloseX = true;
        doCloseButton = true;
        draggable = true;
        closeOnClickedOutside = true;
        absorbInputAroundWindow = false;
        forcePause = false;
    }

    public override Vector2 InitialSize => new(560f, 520f);

    /// <summary>The button that opens it, for a satellite on the world map and for the silo.</summary>
    public static Command_Action Button() => new()
    {
        defaultLabel = "PhobosRadioSat_PassesLabel".Translate(),
        defaultDesc = "PhobosRadioSat_PassesDesc".Translate(),
        icon = SatelliteTextures.Passes,
        action = () =>
        {
            Find.WindowStack.Add(new Window_SatellitePasses());
            if (Seen.Wants("radio.satellite-passes")) Seen.Note("radio.satellite-passes", null, "opened");
        },
    };

    public override void DoWindowContents(Rect inRect)
    {
        int now = Find.TickManager.TicksGame;
        if (now - readTick >= WorldObject_PhobosSatellite.LookTicks || now < readTick)
        {
            readTick = now;
            rows.Clear();
            foreach (WorldObject_PhobosSatellite sat in Find.WorldObjects.AllWorldObjects.OfType<WorldObject_PhobosSatellite>())
                rows.Add((sat.Label, Satellites.PassText(sat)));
        }
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "PhobosRadioSat_PassesTitle".Translate());
        Text.Font = GameFont.Small;
        Rect outRect = new(inRect.x, inRect.y + 40f, inRect.width, inRect.height - 40f - CloseButSize.y - 8f);
        if (rows.Count == 0)
        {
            Widgets.Label(outRect, "PhobosRadioSat_PassesNone".Translate());
            return;
        }
        float width = outRect.width - 16f;
        float height = rows.Sum(r => 28f + Text.CalcHeight(r.Lines, width) + 10f);
        Rect viewRect = new(0f, 0f, width, height);
        Widgets.BeginScrollView(outRect, ref scroll, viewRect);
        float y = 0f;
        foreach ((string call, string lines) in rows)
        {
            Text.Font = GameFont.Small;
            GUI.color = new Color(1f, 0.85f, 0.5f);
            Widgets.Label(new Rect(0f, y, width, 26f), call);
            GUI.color = Color.white;
            y += 28f;
            float h = Text.CalcHeight(lines, width);
            Widgets.Label(new Rect(12f, y, width - 12f, h), lines);
            y += h + 10f;
        }
        Widgets.EndScrollView();
    }
}

/// <summary>The satellites' button pictures: the night run's icons when shipped, else the satellite's own picture (never the red X).</summary>
[StaticConstructorOnStartup]
public static class SatelliteTextures
{
    static Texture2D Or(string path, string fallback) =>
        ContentFinder<Texture2D>.Get(path, reportFailure: false) ?? ContentFinder<Texture2D>.Get(fallback, reportFailure: false) ?? BaseContent.BadTex;

    public static readonly Texture2D Passes = Or("Phobos/Radio/Satellites/Passes", "Phobos/Radio/Things/Satellites/Satellite");
    public static readonly Texture2D Launch = Or("Phobos/Radio/Satellites/Launch", "Phobos/Radio/Things/Satellites/LaunchSilo");
    /// <summary>A hop from one satellite to another, on the link sheet (Radio 0.107.4).</summary>
    public static readonly Texture2D Crosslink = Or("Phobos/Radio/Satellites/Crosslink", "Phobos/Radio/Things/Satellites/Satellite");
}
