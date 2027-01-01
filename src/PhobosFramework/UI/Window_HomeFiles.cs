using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Computing;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Interface;

/// <summary>
/// A home's files (Framework 0.1064.0; docs/development/mail-and-data/files-and-sizes.md, DF7): each with its kind, its size, its age and where it lies, and a bar of what takes the room.
/// Presentation only: what is there is the store's (<see cref="MapComponent_PhobosDataStore.ReadFiles"/>), and deleting or keeping one is its own mod's.
/// <para>Cost: nothing while shut. Open, the files are read again every <see cref="ReadTicks"/> ticks, and when the store or the player changes something; the rest is drawing the rows on
/// screen.</para>
/// </summary>
public sealed class Window_HomeFiles : KitPanel
{
    /// <summary>The list's name, as saves and other mods know it (<see cref="PhobosLists"/>).</summary>
    public const string List = "PhobosFramework_HomeFiles";
    const int ReadTicks = 250;
    const float RowHigh = 30f, Gap = 6f, BarHigh = 16f, Line = 20f, SizeWide = 86f, AgeWide = 96f, WhereWide = 170f, KindWide = 128f, Mark = 20f;

    readonly Func<HomeFiles> read;
    readonly Func<int> version;
    readonly MapComponent_PhobosDataStore? store;
    readonly PhobosListBar<HomeFile> bar;
    readonly KitScroll scroll = new();
    readonly List<(PhobosFileKindDef Kind, double Bits, int Count)> kinds = new();
    readonly List<KitKeyEntry> key = new();
    HomeFiles files = null!;
    int readAt = -ReadTicks, readVersion = -1, rows;

    /// <param name="read">What the home keeps now.</param>
    /// <param name="version">A number that changes when that may have.</param>
    /// <param name="store">The home's store, whose copies the player may choose; null for a drawing.</param>
    public Window_HomeFiles(Func<HomeFiles> read, Func<int> version, MapComponent_PhobosDataStore? store = null)
    {
        this.store = store;
        this.read = read;
        this.version = version;
        bar = new PhobosListBar<HomeFile>(List, new[]
        {
            new ListOrder<HomeFile>("size", "PhobosFiles_BySize".Translate(), static (a, b) => a.Bits.CompareTo(b.Bits), reversedFirst: true),
            new ListOrder<HomeFile>("age", "PhobosFiles_ByAge".Translate(), static (a, b) => a.AgeTicks.CompareTo(b.AgeTicks)),
            new ListOrder<HomeFile>("name", "PhobosFiles_ByName".Translate(), static (a, b) => string.Compare(a.Label, b.Label, StringComparison.CurrentCultureIgnoreCase)),
            new ListOrder<HomeFile>("kind", "PhobosFiles_ByKind".Translate(), static (a, b) => PhobosFileKindDef.InOrder.Compare(a.Kind, b.Kind)),
            new ListOrder<HomeFile>("where", "PhobosFiles_ByWhere".Translate(), static (a, b) => string.Compare(a.Where, b.Where, StringComparison.CurrentCultureIgnoreCase)),
        }, static (file, looked) => file.Label.Contains(looked, StringComparison.CurrentCultureIgnoreCase), static (a, b) => b.Bits.CompareTo(a.Bits), scroll.ToTop);
        var filters = DefDatabase<PhobosFileKindDef>.AllDefsListForReading.OrderBy(static kind => kind, PhobosFileKindDef.InOrder)
            .Select(static kind => new ListFilter<HomeFile>("kind", "PhobosFiles_ByKind".Translate(), kind.defName, kind.LabelCap, file => file.Kind == kind)).ToList();
        filters.Add(new ListFilter<HomeFile>("kept", "PhobosFiles_Kept".Translate(), "yes", "PhobosFiles_KeptYes".Translate(), static file => file.File.FileKeep));
        filters.Add(new ListFilter<HomeFile>("kept", "PhobosFiles_Kept".Translate(), "no", "PhobosFiles_KeptNo".Translate(), static file => !file.File.FileKeep));
        filters.Add(new ListFilter<HomeFile>("copied", "PhobosFiles_Copies".Translate(), "yes", "PhobosFiles_CopiedYes".Translate(), static file => file.Copied));
        filters.Add(new ListFilter<HomeFile>("copied", "PhobosFiles_Copies".Translate(), "no", "PhobosFiles_CopiedNo".Translate(), static file => !file.Copied));
        bar.SetFilters(filters);
        Read();
    }

    /// <summary>Opens a home's files.</summary>
    public static void OpenAt(Map home)
    {
        if (home.GetComponent<MapComponent_PhobosDataStore>() is not { } store) return;
        Open(new Window_HomeFiles(() => store.ReadFiles(), () => Find.Maps.Contains(home) ? store.Version : -2, store));
        if (Seen.Wants("computing.files-window")) Seen.Note("computing.files-window", null, home.Parent.Label);
    }

    protected override Vector2 WantedSize => new(980f, 700f);
    protected override string Title => "PhobosFiles_Title".Translate(files.Home.Named("HOME"));
    protected override string GuideName => "home files";

    void Read()
    {
        readVersion = version();
        readAt = Current.ProgramState == ProgramState.Playing ? Find.TickManager.TicksGame : 0;
        files = read();
        rows++;
        kinds.Clear();
        key.Clear();
        foreach (IGrouping<PhobosFileKindDef, HomeFile> kind in files.Files.GroupBy(static file => file.Kind).OrderBy(static kind => kind.Key, PhobosFileKindDef.InOrder))
        {
            (double bits, int count) = (kind.Sum(static file => file.Bits), kind.Count());
            kinds.Add((kind.Key, bits, count));
            key.Add(new KitKeyEntry(kind.Key.colour, "PhobosFiles_KindSays".Translate(kind.Key.Counted(count).Named("COUNTED"), DataWords.Size(bits).Named("SIZE")).Resolve()));
        }
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        int now = version();
        if (now == -2)
        {
            Close();
            return;
        }
        if (now != readVersion || Current.ProgramState == ProgramState.Playing && Find.TickManager.TicksGame - readAt >= ReadTicks) Read();
        float y = Room(new Rect(body.x, body.y, body.width, body.height));
        bar.Refresh(files.Files, rows);
        y += bar.Draw(new Rect(body.x, y, body.width, 0f));
        IReadOnlyList<HomeFile> shown = bar.Shown;
        var list = new Rect(body.x, y, body.width, body.yMax - y - 30f - Gap);
        if (shown.Count == 0) KitText.Empty(list, (files.Files.Count == 0 ? "PhobosFiles_None" : "PhobosFiles_NoneShown").Translate());
        else
        {
            Rect view = scroll.Begin(list);
            bool changed = false;
            for (int i = 0; i < shown.Count; i++)
                if (scroll.InView(i * RowHigh, RowHigh)) changed |= Row(new Rect(0f, i * RowHigh, view.width, RowHigh), shown[i], i);
            scroll.End(shown.Count * RowHigh);
            if (changed) Read();
        }
        Foot(new Rect(body.x, body.yMax - 28f, body.width, 28f), shown);
    }

    /// <summary>How full the store is, and what takes the room. Returns the y below it.</summary>
    float Room(Rect rect)
    {
        float y = rect.y;
        string says = files.RoomBits > 0
            ? "PhobosFiles_Room".Translate(DataWords.Size(files.UsedBits).Named("USED"), DataWords.Size(files.RoomBits).Named("ROOM"), files.Files.Count.Named("COUNT")).Resolve()
            : "PhobosFiles_NoRoom".Translate(DataWords.Size(files.AllBits).Named("SIZE"), files.Files.Count.Named("COUNT")).Resolve();
        KitText.Cut(new Rect(rect.x, y, rect.width * 0.5f, Line), says);
        if (files.Days != null) KitText.Cut(new Rect(rect.x + rect.width * 0.5f, y, rect.width * 0.5f, Line), files.Days, GameFont.Tiny, KitColours.Caution, TextAnchor.MiddleRight);
        y += Line + 2f;
        var track = new Rect(rect.x, y, rect.width, BarHigh);
        Widgets.DrawBoxSolid(track, new Color(1f, 1f, 1f, 0.07f));
        // Against the store's room; with no store, or with more waiting than it holds, against all there is.
        double whole = Math.Max(files.RoomBits, files.AllBits);
        float x = track.x;
        foreach ((PhobosFileKindDef kind, double bits, int count) in kinds)
        {
            if (whole <= 0) break;
            var part = new Rect(x, track.y, Mathf.Min(track.xMax - x, (float)(bits / whole) * track.width), track.height);
            // What is there is seen, however small beside a large disk.
            if (bits > 0) part.width = Mathf.Min(track.xMax - x, Mathf.Max(2f, part.width));
            Widgets.DrawBoxSolid(part, kind.colour);
            x = part.xMax;
        }
        y += BarHigh + 4f;
        y += KitKey.Draw(new Rect(rect.x, y, rect.width, 100f), key) + 2f;
        if (files.State != null)
        {
            KitText.Cut(new Rect(rect.x, y, rect.width, 18f), files.State, GameFont.Tiny, KitColours.Quiet);
            y += 18f;
        }
        if (files.Copies != null)
        {
            var choose = new Rect(rect.xMax - 150f, y, 150f, 22f);
            TooltipHandler.TipRegion(choose, "PhobosFiles_CopyKindsTip".Translate());
            if (Widgets.ButtonText(choose, "PhobosFiles_CopyKinds".Translate()) && store != null) Find.WindowStack.Add(new FloatMenu(CopyOptions(store).ToList()));
            KitText.Cut(new Rect(rect.x, y, rect.width - 156f, 22f), files.Copies, GameFont.Tiny, KitColours.Quiet);
            y += 24f;
        }
        return y + Gap;
    }

    static IEnumerable<FloatMenuOption> CopyOptions(MapComponent_PhobosDataStore store)
    {
        foreach (PhobosFileKindDef kind in DefDatabase<PhobosFileKindDef>.AllDefsListForReading.OrderBy(static kind => kind, PhobosFileKindDef.InOrder))
        {
            bool on = store.Copies(kind);
            yield return new FloatMenuOption((on ? "PhobosFiles_CopyKindOn" : "PhobosFiles_CopyKindOff").Translate(kind.LabelCap.Named("KIND")), () => store.SetCopies(kind, !on));
        }
    }

    /// <summary>One file. Whether something was done to it.</summary>
    bool Row(Rect row, HomeFile file, int index)
    {
        KitRows.Row(row, index);
        KitRows.Edge(row, file.Kind.colour);
        bool kept = file.File.FileKeep;
        float right = row.xMax - 4f - Mark;
        var delete = new Rect(right, row.y + 5f, Mark, Mark);
        right -= Mark + Gap;
        var star = new Rect(right, row.y + 5f, Mark, Mark);
        right -= Gap + AgeWide;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, KitColours.Quiet)) Widgets.Label(new Rect(right, row.y, AgeWide, row.height), "PhobosFiles_Ago".Translate(((int)Math.Min(int.MaxValue, file.AgeTicks)).ToStringTicksToPeriod(allowSeconds: false).Named("TIME")));
        right -= Gap + SizeWide;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleRight)) Widgets.Label(new Rect(right, row.y, SizeWide, row.height), DataWords.Size(file.Bits));
        right -= Gap + WhereWide;
        KitText.Cut(new Rect(right, row.y, WhereWide, row.height), file.Copied ? "PhobosFiles_WhereCopied".Translate(file.Where.Named("WHERE")).Resolve() : file.Where, GameFont.Tiny, KitColours.Quiet);
        right -= Gap + KindWide;
        KitText.Cut(new Rect(right, row.y, KindWide, row.height), file.Kind.LabelCap, GameFont.Tiny, file.Kind.colour);
        var name = new Rect(row.x + 10f, row.y, right - row.x - 10f - Gap, row.height);
        KitText.Cut(name, file.Label);
        if (file.File.FileOpens)
        {
            Widgets.DrawHighlightIfMouseover(name);
            if (Widgets.ButtonInvisible(name)) file.File.OpenFile();
        }

        bool can = file.File.FileCanKeep;
        GUI.color = kept ? PhobosMarks.StarLit : Mouse.IsOver(star) && can ? Color.white : PhobosMarks.StarDim;
        GUI.DrawTexture(star, PhobosMarks.Star);
        GUI.color = Color.white;
        TooltipHandler.TipRegion(star, (!can ? kept ? "PhobosFiles_KeptAlways" : "PhobosFiles_KeepCannot" : kept ? "PhobosFiles_KeepOff" : "PhobosFiles_KeepOn").Translate());
        if (can && Widgets.ButtonInvisible(star))
        {
            file.File.KeepFile(!kept);
            return true;
        }
        TooltipHandler.TipRegion(delete, "PhobosFiles_DeleteTip".Translate());
        if (Widgets.ButtonImage(delete, TexButton.Delete)) Ask(new List<HomeFile> { file }, "PhobosFiles_DeleteOne".Translate(file.Label.Named("FILE"), DataWords.Size(file.Bits).Named("SIZE")).Resolve());
        return false;
    }

    /// <summary>Deleting everything the list shows, but for what is kept.</summary>
    void Foot(Rect rect, IReadOnlyList<HomeFile> shown)
    {
        List<HomeFile> going = shown.Where(static file => !file.File.FileKeep).ToList();
        string size = DataWords.Size(going.Sum(static file => file.Bits));
        string? refused = going.Count == 0 ? "PhobosFiles_NothingToDelete".Translate().Resolve() : !bar.Narrowed ? "PhobosFiles_NarrowFirst".Translate().Resolve() : null;
        if (KitButtons.ActInRow(rect, 300f, "PhobosFiles_DeleteShown".Translate(going.Count.Named("COUNT"), size.Named("SIZE")), refused, "PhobosFiles_DeleteShownTip".Translate()))
            Ask(going, "PhobosFiles_DeleteMany".Translate(going.Count.Named("COUNT"), size.Named("SIZE")).Resolve());
    }

    void Ask(List<HomeFile> going, string question) => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(question, () =>
    {
        int done = HomeFileActions.Delete(going);
        Messages.Message((done == going.Count ? "PhobosFiles_Deleted" : "PhobosFiles_DeletedSome").Translate(done.Named("COUNT"), (going.Count - done).Named("LEFT")), MessageTypeDefOf.TaskCompletion, historical: false);
        Read();
    }, destructive: true));
}

/// <summary>What the player does to files from the window.</summary>
public static class HomeFileActions
{
    /// <summary>Deletes these, kept or not, but for what the game still needs (a letter whose choice is still to be made). How many went.</summary>
    public static int Delete(IReadOnlyList<HomeFile> going)
    {
        int done = 0;
        foreach (HomeFile file in going)
            if (file.Source.Lose(file.File)) done++;
        if (done > 0 && Seen.Wants("computing.file-deleted")) Seen.Note("computing.file-deleted", null, going[0].Label, null, new[] { new KeyValuePair<string, double>("files", done) });
        return done;
    }
}
