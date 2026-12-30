using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>The towns' papers with one of them open: what the window and the Ledger's page both draw (Radio 0.617.0). Made again only when a paper came, was opened, or the day turned.</summary>
internal sealed class TownPapersReader
{
    readonly TownPapersView view = new();
    TownPapersPicture? picture;
    List<PhobosTownPaper> come = new();
    PhobosTownPaper? chosen;
    int version = -1, day = -1;
    GameComponent_PhobosTownPapers? of;

    public TownPapersReader(PhobosTownPaper? first = null) => chosen = first;

    public void Draw(Rect rect)
    {
        if (GameComponent_PhobosTownPapers.Current is not { } store) return;
        if (picture == null || store != of || version != store.Version || day != Gazette.Today) Read(store);
        TownPapersClick click = view.Draw(rect, picture!);
        if (click.Row >= 0 && come[click.Row] != chosen)
        {
            chosen = come[click.Row];
            view.PageToTop();
            Read(store);
        }
        else if (click.Story >= 0 && chosen != null && Target(chosen.stories[click.Story].Key) is { IsValid: true } target) CameraJumper.TryJumpAndSelect(target);
    }

    void Read(GameComponent_PhobosTownPapers store)
    {
        come = store.Come;
        if (chosen == null || !come.Contains(chosen)) chosen = come.FirstOrDefault();
        // Open is read: the list still calls it new until another is opened.
        picture = TownPaperWords.Picture(come, chosen);
        if (chosen is { looked: false })
        {
            chosen.looked = true;
            if (Seen.Wants("radio.town-paper-opened", null, chosen.note.Length > 0 && chosen.Whole ? "with a gap" : "plain"))
                Seen.Note("radio.town-paper-opened", null, chosen.paper + " #" + chosen.number, chosen.note.Length > 0 && chosen.Whole ? "with a gap" : "plain");
        }
        (of, version, day) = (store, store.Version, Gazette.Today);
    }

    static GlobalTargetInfo Target(string key) => Gazette.PawnOf(key) is { } pawn ? pawn : GazettePage.TownOf(key);
}

/// <summary>The towns' papers in a window of their own (Radio 0.617.0): from the intercept desk, or from a copy, open at its issue.</summary>
public class Window_TownPapers : KitPanel
{
    readonly TownPapersReader reader;

    public Window_TownPapers(PhobosTownPaper? first = null) => reader = new TownPapersReader(first);

    protected override string Title => "PhobosPaper_WindowTitle".Translate();

    protected override string GuideName => "Window_TownPapers";

    protected override Vector2 WantedSize => new(920f, 700f);

    protected override void DrawBody(Rect body, Rect whole) => reader.Draw(body);
}

/// <summary>The Ledger's page of the towns' papers, beside the colony's own; shown once one has come.</summary>
[StaticConstructorOnStartup]
public static class TownPapersLedger
{
    static readonly TownPapersReader reader = new();

    static TownPapersLedger() => LedgerPages.Register(new LedgerPage("townpapers", static () => "PhobosPaper_LedgerPage".Translate().Resolve(), static () => "PhobosPaper_LedgerPageTip".Translate().Resolve(),
        static rect => reader.Draw(rect), static () => GameComponent_PhobosTownPapers.Current is { Any: true }));
}
