using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// What is under way (Radio 0.144.0, a pane since 0.184.0; the record's ML6, the outbox): every piece with the one thing it waits for, what has come and waits to be printed, and the
/// satellites that carry mail with what they hold. A piece can be called back until it has left.
/// </summary>
public sealed partial class Window_RadioMail
{
    const float SatelliteHeight = 40f, PieceHeight = 62f;

    sealed record SatelliteRow(WorldObject_PhobosSatellite Satellite, double Held, string Pass, bool Serves);
    /// <summary>The list of what is under way's name, as saves and other mods know it (<see cref="PhobosLists"/>); its rows are <see cref="PieceRow"/>.</summary>
    public const string UnderWayList = "PhobosRadio.Mail.UnderWay";

    public const string PieceWaiting = "waiting", PieceCrossing = "crossing", PieceAnswering = "answering", PieceByHand = "hand", PiecePrinting = "print", PiecePromise = "promise";

    /// <summary>One piece under way, as the list shows it.</summary>
    /// <param name="State">What it is doing: one of the Piece words above.</param>
    /// <param name="Way">The way it goes, where it goes by one.</param>
    /// <param name="LeftTicks">How long until it is done; <see cref="int.MaxValue"/> where that is not known.</param>
    /// <param name="Size">How big it is, in words (Radio 0.635.0): how much of it is across while it crosses. "" for what has no size.</param>
    /// <param name="Bits">The same in bits, for the order by size.</param>
    /// <param name="Long">What takes the time, where that is not the crossing; or "".</param>
    public sealed record PieceRow(SatelliteMailItem? Item, SatelliteMailDef? Def, string Title, string Doing, string Left, string State = PieceWaiting, PhobosMailWayDef? Way = null, int LeftTicks = int.MaxValue, string Size = "", double Bits = 0, string Long = "");

    static readonly Color Writing = BudgetSteps.Needed;

    readonly List<SatelliteRow> satellites = new();
    readonly List<PieceRow> pieces = new();
    PhobosListBar<PieceRow>? piecesBar;
    int piecesVersion;
    Vector2 piecesScroll, satellitesScroll;

    PhobosListBar<PieceRow> PiecesBar
    {
        get
        {
            if (piecesBar != null) return piecesBar;
            piecesBar = new PhobosListBar<PieceRow>(UnderWayList, new[]
            {
                ListOrder<PieceRow>.Given("sent", "PhobosRadioList_AsSent".Translate()),
                new("soonest", "PhobosRadioList_BySoonest".Translate(), static (a, b) => a.LeftTicks.CompareTo(b.LeftTicks)),
                new("urgency", "PhobosRadioList_ByUrgency".Translate(), static (a, b) => (a.Item?.grade ?? MailGrade.Routine).CompareTo(b.Item?.grade ?? MailGrade.Routine), reversedFirst: true),
                new("size", "PhobosRadioList_BySize".Translate(), static (a, b) => a.Bits.CompareTo(b.Bits), reversedFirst: true),
                new("place", "PhobosRadioList_ByPlace".Translate(), static (a, b) => string.Compare(a.Item?.townName ?? "", b.Item?.townName ?? "", StringComparison.CurrentCultureIgnoreCase)),
            }, changed: () => piecesScroll = Vector2.zero);
            var filters = new List<ListFilter<PieceRow>>();
            string group = "PhobosRadioList_GroupDoing".Translate();
            filters.Add(new("doing", group, PieceWaiting, "PhobosRadioList_Waiting".Translate(), static row => row.State == PieceWaiting));
            filters.Add(new("doing", group, PieceCrossing, "PhobosRadioList_Crossing".Translate(), static row => row.State == PieceCrossing));
            filters.Add(new("doing", group, PieceAnswering, "PhobosRadioList_Answering".Translate(), static row => row.State == PieceAnswering));
            filters.Add(new("doing", group, PieceByHand, "PhobosRadioList_ByHand".Translate(), static row => row.State == PieceByHand));
            filters.Add(new("doing", group, PiecePrinting, "PhobosRadioList_Printing".Translate(), static row => row.State == PiecePrinting));
            filters.Add(new("doing", group, PiecePromise, "PhobosRadioList_Promised".Translate(), static row => row.State == PiecePromise));
            group = "PhobosRadioList_GroupWay".Translate();
            foreach (PhobosMailWayDef each in DefDatabase<PhobosMailWayDef>.AllDefsListForReading)
            {
                PhobosMailWayDef way = each;
                filters.Add(new("way", group, way.defName, way.LabelCap, row => row.Way == way));
            }
            piecesBar.SetFilters(filters);
            return piecesBar;
        }
    }

    static string StateOf(SatelliteMailItem item) => SatelliteMail.WaitOf(item).Wait switch
    {
        MailWait.Writing => PieceAnswering,
        MailWait.Moving or MailWait.Microwave or MailWait.Radio or MailWait.Steps => PieceCrossing,
        _ => PieceWaiting,
    };

    void ReadPieces()
    {
        satellites.Clear();
        if (pane == Pane.UnderWay)
            foreach (WorldObject_PhobosSatellite satellite in SatelliteMail.Carriers())
            {
                SkyGround? ground = SatelliteSky.Next(satellite, home, down: true)?.Ground;
                satellites.Add(new SatelliteRow(satellite, SatelliteMail.Held(satellite), PassOf(satellite, ground), ground != null && !satellite.Silent));
            }
        pieces.Clear();
        piecesVersion++;
        foreach (SatelliteMailItem item in SatelliteMail.Items)
            if (item.HomeMap == home)
            {
                int? left = SatelliteMail.LeftTicks(item);
                pieces.Add(new PieceRow(item, item.def, TitleOf(item), SatelliteMail.WaitText(item), left is { } ticks
                    ? (item.OneWay ? "PhobosRadioHomes_Left" : "PhobosRadioMail_Left").Translate(ticks.ToStringTicksToPeriod().Named("TIME")).Resolve() : "", StateOf(item), MailRoutes.WayOf(item), left ?? int.MaxValue,
                    SatelliteMail.SizeText(item), MailRule.Bits(item, item.Stage), SatelliteMail.LongPart(item, left)));
            }
        ReadRoadPieces();
        foreach (PrintWaiting print in HomePrinting.All)
            if (print is { def: { } def, content: { } content } && print.HomeMap == home)
                pieces.Add(new PieceRow(null, def, "PhobosRadioHomes_PrintTitle".Translate(content.LabelNoCount.CapitalizeFirst().Named("THING"), print.from.Named("FROM")).Resolve(),
                    "PhobosRadioHomes_PrintWaits".Translate(HomePrinting.CostText(def).Named("COST")).Resolve(), "", PiecePrinting, Size: RadioData.Size(print.FileBits), Bits: print.FileBits));
        // Radio 0.197.0 (ML13): what goes by hand belongs to no one home until it is opened.
        foreach (BagWaiting bag in Mailbags.Waiting) pieces.Add(Hand(bag.def, Mailbags.Row(bag), bag.def?.ReplyBits ?? 0));
        foreach (BagOut bag in Mailbags.Out) pieces.Add(Hand(bag.bag?.item?.def, Mailbags.Row(bag), bag.bag?.item is { } packed ? packed.OneWay ? packed.RequestBits : packed.ReplyBits : 0));
        // Radio 0.268.0 (MA13): each open promise made from this home, or to it, with the days it has left.
        foreach (MailPromise promise in MailPromises.All)
            if (promise.Open && (promise.from == home.Parent || promise.to == home.Parent))
            {
                int left = Mathf.Max(0, (int)((promise.dueAt - Find.TickManager.TicksAbs)));
                pieces.Add(new PieceRow(null, null, "PhobosRadioPromise_Row".Translate(promise.fromName.Named("FROM"), promise.toName.Named("TO"), promise.what.Named("WHAT")).Resolve(),
                    "PhobosRadioPromise_RowLeft".Translate(left.ToStringTicksToPeriod().Named("TIME")).Resolve(), "", PiecePromise, null, left));
            }

        static PieceRow Hand(SatelliteMailDef? def, (string Title, string State) row, double bits) =>
            new(null, def, row.Title, row.State, "", PieceByHand, RadioMailDefOf.PhobosRadio_ByHand, Size: bits > 0 ? RadioData.Size(bits) : "", Bits: bits);
    }

    static string TitleOf(SatelliteMailItem item)
    {
        NamedArgument by = item.Route.Worker.ByText(item).Named("BY");
        // Radio 0.189.0: what one of the colony's own has written.
        if (item.letter is { } letter) return "PhobosRadioAway_Piece".Translate(letter.from.Named("FROM"), letter.subject.Named("SUBJECT"), by).Resolve();
        return item.content is { } content
            ? "PhobosRadioHomes_PieceThing".Translate(content.LabelNoCount.CapitalizeFirst().Named("THING"), item.townName.Named("HOME"), by).Resolve()
            : "PhobosRadioMail_Piece".Translate((item.def?.LabelCap ?? "?").Named("KIND"), item.townName.Named("TOWN"), by).Resolve();
    }

    string PassOf(WorldObject_PhobosSatellite satellite, SkyGround? ground)
    {
        if (satellite.Dead) return "PhobosRadioMail_RowDead".Translate().Resolve();
        if (satellite.Silent) return "PhobosRadioMail_RowSilent".Translate().Resolve();
        if (ground == null) return SatelliteMail.WhyText(satellite, home);
        // Radio 0.179.0: over whichever of the home's grounds it is now, or comes to next.
        return (ground.Site == null ? "" : "PhobosRadioGround_RowOver".Translate(ground.Label.Named("PLACE")).Resolve() + " ") + PassText(satellite, ground.Sky);
    }

    static string PassText(WorldObject_PhobosSatellite satellite, SkyFigures sky)
    {
        // Radio 0.235.0: what this pass carries, since with the planet turning each differs.
        double clock = SatelliteSky.Clock(satellite);
        (double passDown, double passUp) = sky.PassAt(clock);
        NamedArgument down = RadioData.Size(passDown).Named("DOWN"), up = RadioData.Size(passUp).Named("UP");
        if (sky.Track.Always) return "PhobosRadioMail_RowAlways".Translate(down, up).Resolve();
        (double rises, double sets) = sky.Track.PassAt(clock);
        return rises <= clock ? "PhobosRadioMail_RowNow".Translate(((int)(sets - clock)).ToStringTicksToPeriod().Named("TIME"), down, up).Resolve()
            : "PhobosRadioMail_RowNext".Translate(((int)(rises - clock)).ToStringTicksToPeriod().Named("TIME"), down, up).Resolve();
    }

    void UnderWay(Rect rect)
    {
        float under = Mathf.Min(rect.height * 0.42f, KitRows.SectionHeight + 8f + Mathf.Max(1, satellites.Count) * SatelliteHeight + (refusal != null ? 44f : 0f));
        Pieces(new Rect(rect.x, rect.y, rect.width, rect.height - under - Gap));
        Widgets.BeginGroup(new Rect(rect.x, rect.yMax - under, rect.width, under));
        try
        {
            Satellites(rect.width, under);
        }
        finally
        {
            Widgets.EndGroup();
        }
    }

    void Satellites(float width, float high)
    {
        float y = KitRows.SectionBar(0f, width, SatelliteTextures.Satellite, "PhobosRadioMail_SectionSatellites".Translate(), satellites.Count.ToString(), rightReserve: 130f);
        if (satellites.Count > 0 && Widgets.ButtonText(new Rect(width - 150f, 1f, 118f, 23f), "PhobosRadioSat_PassesLabel".Translate())) Window_SatellitePasses.Open();
        if (refusal != null)
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, PhobosWidgets.Caution))
            {
                float tall = Mathf.Min(high - y, Text.CalcHeight(refusal, width - 12f));
                Widgets.Label(new Rect(6f, y, width - 12f, tall), refusal);
                y += tall + 4f;
            }
        var outer = new Rect(0f, y, width, Mathf.Max(0f, high - y));
        var view = new Rect(0f, 0f, width - 16f, satellites.Count * SatelliteHeight);
        Widgets.BeginScrollView(outer, ref satellitesScroll, view);
        width = view.width;
        y = 0f;
        foreach (SatelliteRow row in satellites)
        {
            var rect = new Rect(0f, y, width, SatelliteHeight - 4f);
            Widgets.DrawBoxSolid(rect, new Color(1f, 1f, 1f, 0.03f));
            KitRows.Edge(rect, row.Serves ? PhobosWidgets.Good : PhobosWidgets.Off);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(10f, y, 90f, rect.height), row.Satellite.Label);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft)) Widgets.Label(new Rect(100f, y, width - 340f, rect.height), row.Pass);
            double all = row.Satellite.Payload.MemoryBits;
            KitRows.ThinBar(new Rect(width - 230f, y + 22f, 220f, 6f), (float)(row.Held / all), row.Held > all * 0.8 ? PhobosWidgets.Caution : SkyArc.DownColour);
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, Soft)) Widgets.Label(new Rect(width - 230f, y + 2f, 220f, 18f), SatelliteMail.MemoryText(row.Satellite));
            TooltipHandler.TipRegion(rect, "PhobosRadioMail_RowTip".Translate());
            y += SatelliteHeight;
        }
        Widgets.EndScrollView();
    }

    void Pieces(Rect rect)
    {
        Widgets.BeginGroup(rect);
        float y = KitRows.SectionBar(0f, rect.width, null, "PhobosRadioMail_SectionUnderWay".Translate(), pieces.Count(piece => piece.Item is { letter: null }) + " / " + SatelliteMail.MostUnderWay);
        PhobosListBar<PieceRow> bar = PiecesBar;
        bar.Refresh(pieces, piecesVersion);
        IReadOnlyList<PieceRow> shown = bar.Shown;
        if (pieces.Count > 1 || bar.Hidden > 0) y += bar.Draw(new Rect(0f, y, rect.width, 0f));
        var outer = new Rect(0f, y, rect.width, rect.height - y);
        if (shown.Count == 0)
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(outer.ContractedBy(6f), (pieces.Count == 0 ? "PhobosRadioMail_NoneUnderWay" : "PhobosRadioList_NoneShownRows").Translate());
        var view = new Rect(0f, 0f, rect.width - 16f, shown.Count * PieceHeight);
        Widgets.BeginScrollView(outer, ref piecesScroll, view);
        for (int i = 0; i < shown.Count; i++)
        {
            PieceRow piece = shown[i];
            var row = new Rect(0f, i * PieceHeight, view.width, PieceHeight - 4f);
            Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.03f));
            if (piece.Def is { } def) GUI.DrawTexture(new Rect(6f, row.y + 14f, 28f, 28f), def.Icon, ScaleMode.ScaleToFit);
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(42f, row.y + 2f, row.width - 300f, 24f), piece.Title.Truncate(row.width - 302f));
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(42f, row.y + 23f, row.width - 300f, 20f), piece.Doing.Truncate(row.width - 302f));
            if (piece.Long.Length > 0)
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Writing)) Widgets.Label(new Rect(42f, row.y + 39f, row.width - 300f, 20f), piece.Long.Truncate(row.width - 302f));
            if (piece.Size.Length > 0)
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft)) Widgets.Label(new Rect(row.xMax - 250f, row.y + 3f, 210f, 20f), piece.Size);
            if (piece.Item is { grade: > MailGrade.Routine } urgent)
            {
                KitRows.Edge(row, GradeColour(urgent.grade));
                KitRows.Pill(row.xMax - 330f, row.y + 6f, GradeText(urgent.grade), GradeColour(urgent.grade));
            }
            if (piece.Item is not { } item)
            {
                TooltipHandler.TipRegion(row, TipOf(piece));
                continue;
            }
            Legs(new Rect(row.xMax - 250f, row.y + 24f, 210f, 9f), item);
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(row.xMax - 250f, row.y + 37f, 210f, 20f), piece.Left);
            TooltipHandler.TipRegion(new Rect(0f, row.y, row.width - 36f, row.height), TipOf(piece) + "\n\n" + (item.OneWay ? "PhobosRadioHomes_LegsTip" : "PhobosRadioMail_LegsTip").Translate().Resolve());
            if (!SatelliteMail.CanCancel(item)) continue;
            var cancel = new Rect(row.xMax - 30f, row.y + 17f, 24f, 24f);
            TooltipHandler.TipRegion(cancel, "PhobosRadioMail_CancelTip".Translate());
            if (!Widgets.ButtonImage(cancel, TexButton.CloseXSmall)) continue;
            SatelliteMail.Cancel(item);
            ReadAll();
            break;
        }
        Widgets.EndScrollView();
        Widgets.EndGroup();
    }

    /// <summary>All a row says, in full: what does not fit on it is cut short there.</summary>
    static string TipOf(PieceRow piece) =>
        piece.Title + (piece.Size.Length > 0 ? "\n" + piece.Size : "") + "\n\n" + piece.Doing + (piece.Long.Length > 0 ? "\n\n" + piece.Long : "");

    /// <summary>The way there and back as five bars: up, down, the town's answer, up, down. With no answer, the first two.</summary>
    static void Legs(Rect rect, SatelliteMailItem item)
    {
        const float Gap = 4f;
        int legs = item.OneWay ? 2 : 5;
        float wide = (rect.width - Gap * (legs - 1)) / legs;
        for (int leg = 0; leg < legs; leg++)
        {
            var stage = (MailStage)leg;
            Color colour = stage == MailStage.Answering ? Writing : MailRule.GoesUp(stage) ? SkyArc.UpColour : SkyArc.DownColour;
            KitRows.ThinBar(new Rect(rect.x + leg * (wide + Gap), rect.y, wide, rect.height), stage < item.Stage ? 1f : stage == item.Stage ? SatelliteMail.LegShare(item) : 0f, colour);
        }
    }
}
