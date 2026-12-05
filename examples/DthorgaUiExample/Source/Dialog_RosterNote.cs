using Phobos.Framework.Kit;
using UnityEngine;
using Verse;

namespace DthorgaUiExample;

/// <summary>
/// A note about one person, as a kit dialog: it pauses the game, closes on a click outside or Escape, and has its title at the top
/// clear of the close X. It only reads.
/// </summary>
public sealed class Dialog_RosterNote : KitDialog
{
    readonly Pawn pawn;

    public Dialog_RosterNote(Pawn pawn) => this.pawn = pawn;

    protected override Vector2 WantedSize => new(420f, 220f);

    protected override string Title => pawn.LabelShortCap;

    protected override void DrawBody(Rect body, Rect whole)
    {
        float y = body.y;
        y += KitText.Quiet(new Rect(body.x, y, body.width, 30f),
            "DthorgaUiExample_NoteAge".Translate(pawn.ageTracker.AgeBiologicalYears.Named("AGE"))) + 10f;

        float? mood = pawn.needs?.mood?.CurLevelPercentage;
        if (mood == null)
        {
            KitText.Empty(new Rect(body.x, y, body.width, 30f), "DthorgaUiExample_NoteNoMood".Translate());
            return;
        }
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
            Widgets.Label(new Rect(body.x, y, body.width, 24f), "DthorgaUiExample_NoteMood".Translate());
        y += 26f;
        Color colour = mood < 0.25f ? KitColours.Bad : mood < 0.5f ? KitColours.Caution : KitColours.Good;
        KitRows.ThinBar(new Rect(body.x, y, body.width, 6f), mood.Value, colour);
    }
}
