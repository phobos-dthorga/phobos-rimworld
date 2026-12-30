using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// The window of a whole works (Framework 0.1026.0; docs/development/machines-and-chemistry/running-a-works.md, HM334 to HM339), opened from any plant of it. It reads
/// the works again a few times a second and draws it (<see cref="WorksSheetView"/>); it starts and stops nothing.
/// </summary>
public sealed class Window_PhobosWorks : KitPanel
{
    /// <summary>How long a sheet is shown before the works is read again, seconds.</summary>
    const float ReadEvery = 0.5f;
    /// <summary>How fast the marks drift along the lines, pixels a second (authored).</summary>
    const float DriftSpeed = 22f;
    const float UnitButton = 82f, SpanWidth = 320f;

    readonly CompPhobosPlant from;
    readonly WorksSheetView view;
    WorksSheet sheet;
    float readAt, phase;

    protected override Vector2 WantedSize => new(1340f, 820f);
    protected override string? Title => "PhobosWorks_Title".Translate();
    protected override float TitleRightReserve => 2 * UnitButton + SpanWidth + 10f;
    protected override string? GuideName => "works";

    Window_PhobosWorks(CompPhobosPlant from)
    {
        this.from = from;
        view = new WorksSheetView(GoTo, OpenOne);
        sheet = Read();
        resizeable = true;
    }

    /// <summary>Whether the sheet is open, asked from this plant.</summary>
    public static bool Shows(CompPhobosPlant from) => Find.WindowStack.WindowOfType<Window_PhobosWorks>()?.from == from;

    /// <summary>Opens the sheet of a plant's works, in place of any other; or closes it when it is the one open.</summary>
    public static void Toggle(CompPhobosPlant from)
    {
        if (Shows(from)) Find.WindowStack.TryRemove(typeof(Window_PhobosWorks));
        else Open(new Window_PhobosWorks(from));
    }

    WorksSheet Read()
    {
        readAt = Time.realtimeSinceStartup;
        WorksSheet now = WorksSheet.Of(from);
        view.Show(now);
        // Seen in play (rows 3902 and 3903): a sheet of a works shown, once for each number of plants on it; and what held one back, once for each kind and cause.
        string size = now.Units.Count.ToString();
        if (now.Streams.Count > 0 && Seen.Wants("framework.works-sheet", from.parent, size))
            Seen.Note("framework.works-sheet", from.parent, now.Streams.Count + " streams", size);
        if (now.Holdup is { Kind: not HoldupKind.None } held)
        {
            string why = held.Kind + " " + now.Units[held.Root].Cause;
            Thing? root = now.Faces[held.Root].Plant?.parent;
            if (Seen.Wants("framework.works-holdup", root, why)) Seen.Note("framework.works-holdup", root, held.Stream < 0 ? null : now.Streams[held.Stream].Good, why);
        }
        return now;
    }

    protected override void DrawBody(Rect body, Rect inRect)
    {
        if (!from.parent.Spawned || from.Run == null)
        {
            Close();
            return;
        }
        if (Event.current.type == EventType.Repaint)
        {
            if (Time.realtimeSinceStartup - readAt > ReadEvery) sheet = Read();
            if (!Find.TickManager.Paused) phase += Time.deltaTime * DriftSpeed;
        }
        DrawUnits(inRect, view);
        view.Draw(body, phase);
    }

    /// <summary>Kilograms or moles, at the right of the title line, and what the figures cover.</summary>
    public static void DrawUnits(Rect inRect, WorksSheetView view)
    {
        float right = inRect.xMax - KitText.CloseXRoom;
        foreach (bool moles in new[] { true, false })
        {
            right -= UnitButton;
            if (KitRows.Toggle(new Rect(right, inRect.y + 5f, UnitButton - 4f, 24f), (moles ? "PhobosWorks_InMoles" : "PhobosWorks_InKilograms").Translate(), view.Moles == moles, "PhobosWorks_InTip".Translate()))
                view.Moles = moles;
        }
        KitText.Cut(new Rect(right - SpanWidth - 6f, inRect.y + 5f, SpanWidth, 24f), view.Span, GameFont.Tiny, KitColours.Quiet, TextAnchor.MiddleRight);
    }

    CompPhobosPlant? At(int unit) => unit < sheet.Faces.Count && sheet.Faces[unit].Plant is { parent.Spawned: true } plant ? plant : null;

    void GoTo(int unit)
    {
        if (At(unit) is { } plant) CameraJumper.TryJumpAndSelect(plant.parent);
    }

    void OpenOne(int unit)
    {
        if (At(unit) is { } plant) Window_PhobosPlant.Toggle(plant);
    }
}
