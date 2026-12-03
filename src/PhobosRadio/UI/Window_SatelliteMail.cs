using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A home's mail and data (Radio 0.144.0; docs/development/radio-data-links.md, DL13 and DL57): the satellites that carry it and what they hold, the colony's
/// other homes (Radio 0.153.0) and the towns it can reach, what can be sent there with how long it would take, every piece under way with the one thing it
/// waits for, and what has come and waits to be printed. Presentation only:
/// <see cref="SatelliteMail"/> decides and does.
/// <para>Cost: nothing while shut. Open, what it shows is read again every 60 ticks (the towns every game hour), the rest is drawing.</para>
/// </summary>
public class Window_SatelliteMail : Window
{
    const string Key = "The satellite mail window";
    const int ReadTicks = 60, KindsTicks = 250, TownsTicks = 2500;
    const float SatelliteHeight = 40f, TownHeight = 30f, KindHeight = 118f, PieceHeight = 50f, TownsWidth = 250f;

    sealed record SatelliteRow(WorldObject_PhobosSatellite Satellite, double Held, string Pass, bool Serves);
    sealed record KindRow(SatelliteMailDef Def, string? Refusal, string Takes);
    sealed record PieceRow(SatelliteMailItem? Item, SatelliteMailDef? Def, string Title, string Doing, string Left);

    static readonly Color Writing = BudgetSteps.Needed, Soft = new(0.74f, 0.77f, 0.79f);

    readonly Map home;
    MapParent? place;
    readonly List<SatelliteRow> satellites = new();
    readonly List<KindRow> kinds = new();
    readonly List<PieceRow> pieces = new();
    /// <summary>Where mail could go: the colony's other homes first, then the towns in reach.</summary>
    List<MapParent> places = new();
    int homes;
    /// <summary>Whether some town in the list is reached by data radio, as it was when the list was made.</summary>
    bool townByRadio;
    string? refusal;
    int readTick = -99999, kindsTick = -99999, townsTick = -99999;
    Vector2 townsScroll, kindsScroll, piecesScroll;

    public Window_SatelliteMail(Map home)
    {
        this.home = home;
        doCloseX = true;
        doCloseButton = true;
        draggable = true;
        closeOnClickedOutside = true;
        absorbInputAroundWindow = false;
        forcePause = false;
    }

    public override Vector2 InitialSize => new(860f, 760f);

    /// <summary>The station's button.</summary>
    public static Command_Action Button(Map home) => new()
    {
        defaultLabel = "PhobosRadioMail_Button".Translate(),
        defaultDesc = "PhobosRadioMail_ButtonDesc".Translate(),
        icon = SatelliteTextures.Mail,
        action = () => Find.WindowStack.Add(new Window_SatelliteMail(home)),
    };

    void Read()
    {
        int now = Find.TickManager.TicksGame;
        readTick = now;
        if (now - townsTick >= TownsTicks || now < townsTick)
        {
            townsTick = now;
            places = SatelliteMail.Homes(home);
            homes = places.Count;
            places.AddRange(SatelliteMail.Towns(home));
            townByRadio = places.Skip(homes).Any(town => SatelliteMail.Joined(home, town));
        }
        // With microwave or data radio to another home or to a town, that no satellite serves this one is no fault to show.
        refusal = SatelliteMail.HomeRefusal(home) ?? (townByRadio || places.Take(homes).Any(other => SatelliteMail.Joined(home, other)) ? null : SatelliteMail.SatelliteRefusal(home));
        if (place == null || place.Destroyed || !places.Contains(place))
        {
            place = places.FirstOrDefault();
            kindsTick = -99999;
        }
        satellites.Clear();
        foreach (WorldObject_PhobosSatellite satellite in SatelliteMail.Carriers())
        {
            SkyGround? ground = SatelliteSky.Next(satellite, home, down: true)?.Ground;
            satellites.Add(new SatelliteRow(satellite, SatelliteMail.Held(satellite), PassOf(satellite, ground), ground != null && !satellite.Silent));
        }
        // A kind's time is a sum over many passes: worked out again less often, and whenever another town is chosen or something is sent.
        if (now - kindsTick >= KindsTicks || now < kindsTick) Kinds(now);
        pieces.Clear();
        foreach (SatelliteMailItem item in SatelliteMail.Items)
            if (item.HomeMap == home)
                pieces.Add(new PieceRow(item, item.def, TitleOf(item), SatelliteMail.WaitText(item), SatelliteMail.LeftTicks(item) is { } left
                    ? (item.OneWay ? "PhobosRadioHomes_Left" : "PhobosRadioMail_Left").Translate(left.ToStringTicksToPeriod().Named("TIME")).Resolve() : ""));
        foreach (PrintWaiting print in HomePrinting.All)
            if (print is { def: { } def, content: { } content } && print.HomeMap == home)
                pieces.Add(new PieceRow(null, def, "PhobosRadioHomes_PrintTitle".Translate(content.LabelNoCount.CapitalizeFirst().Named("THING"), print.from.Named("FROM")).Resolve(),
                    "PhobosRadioHomes_PrintWaits".Translate(HomePrinting.CostText(def).Named("COST")).Resolve(), ""));
    }

    static string TitleOf(SatelliteMailItem item)
    {
        string by = item.byMicrowave ? "PhobosRadioHomes_ByMicrowave".Translate().Resolve() : item.byRadio ? "PhobosRadioHomes_ByRadio".Translate().Resolve() : item.satellite?.Label ?? "PhobosRadioMail_NoneYet".Translate().Resolve();
        return item.content is { } content
            ? "PhobosRadioHomes_PieceThing".Translate(content.LabelNoCount.CapitalizeFirst().Named("THING"), item.townName.Named("HOME"), by.Named("CALL")).Resolve()
            : "PhobosRadioMail_Piece".Translate((item.def?.LabelCap ?? "?").Named("KIND"), item.townName.Named("TOWN"), by.Named("CALL")).Resolve();
    }

    void ReadAll()
    {
        kindsTick = -99999;
        Read();
    }

    void Kinds(int now)
    {
        kindsTick = now;
        kinds.Clear();
        if (place != null)
            foreach (SatelliteMailDef def in SatelliteMail.KindsFor(place))
                kinds.Add(new KindRow(def, SatelliteMail.Refusal(def, home, place), SatelliteMail.Estimate(def, home, place) is { } ticks
                    ? "PhobosRadioMail_Takes".Translate(ticks.ToStringTicksToPeriod().Named("TIME")).Resolve() : "PhobosRadioMail_TakesNever".Translate().Resolve()));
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
        NamedArgument down = RadioData.Size(sky.DownBits).Named("DOWN"), up = RadioData.Size(sky.UpBits).Named("UP");
        if (sky.Track.Always) return "PhobosRadioMail_RowAlways".Translate(down, up).Resolve();
        double clock = SatelliteSky.Clock(satellite);
        (double rises, double sets) = sky.Track.PassAt(clock);
        return rises <= clock ? "PhobosRadioMail_RowNow".Translate(((int)(sets - clock)).ToStringTicksToPeriod().Named("TIME"), down, up).Resolve()
            : "PhobosRadioMail_RowNext".Translate(((int)(rises - clock)).ToStringTicksToPeriod().Named("TIME"), down, up).Resolve();
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (!home.IsPlayerHome || !Find.Maps.Contains(home)) { Close(); return; }
        if (UiGuard.Resting(Key)) { UiGuard.Fallback(inRect); return; }
        try { Draw(inRect); } catch (Exception e) { UiGuard.Report(Key, e); }
    }

    void Draw(Rect inRect)
    {
        int now = Find.TickManager.TicksGame;
        if (now - readTick >= ReadTicks || now < readTick) Read();
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "PhobosRadioMail_Title".Translate(home.Parent.LabelCap.Named("HOME")));
        Text.Font = GameFont.Small;
        var body = new Rect(inRect.x, inRect.y + 38f, inRect.width, inRect.height - 38f - CloseButSize.y - 8f);
        Widgets.BeginGroup(body);
        try
        {
            float y = Satellites(body.width);
            float under = Mathf.Clamp(PhobosRows.SectionHeight + 8f + pieces.Count * PieceHeight, 70f, body.height * 0.36f);
            Towns(new Rect(0f, y, TownsWidth, body.height - y - under - 8f));
            Kinds(new Rect(TownsWidth + 10f, y, body.width - TownsWidth - 10f, body.height - y - under - 8f));
            Pieces(new Rect(0f, body.height - under, body.width, under));
        }
        finally
        {
            Widgets.EndGroup();
        }
    }

    float Satellites(float width)
    {
        float y = PhobosRows.SectionBar(0f, width, SatelliteTextures.Satellite, "PhobosRadioMail_SectionSatellites".Translate(), satellites.Count.ToString(), rightReserve: 130f);
        if (satellites.Count > 0 && Widgets.ButtonText(new Rect(width - 150f, 1f, 118f, 23f), "PhobosRadioSat_PassesLabel".Translate())) Window_SatellitePasses.Open();
        foreach (SatelliteRow row in satellites)
        {
            var rect = new Rect(0f, y, width, SatelliteHeight - 4f);
            Widgets.DrawBoxSolid(rect, new Color(1f, 1f, 1f, 0.03f));
            PhobosRows.Edge(rect, row.Serves ? PhobosWidgets.Good : PhobosWidgets.Off);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(10f, y, 90f, rect.height), row.Satellite.Label);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft)) Widgets.Label(new Rect(100f, y, width - 340f, rect.height), row.Pass);
            double all = row.Satellite.Payload.MemoryBits;
            PhobosRows.ThinBar(new Rect(width - 230f, y + 22f, 220f, 6f), (float)(row.Held / all), row.Held > all * 0.8 ? PhobosWidgets.Caution : SkyArc.DownColour);
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, Soft)) Widgets.Label(new Rect(width - 230f, y + 2f, 220f, 18f), SatelliteMail.MemoryText(row.Satellite));
            TooltipHandler.TipRegion(rect, "PhobosRadioMail_RowTip".Translate());
            y += SatelliteHeight;
        }
        if (refusal != null)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, PhobosWidgets.Caution))
            {
                float high = Text.CalcHeight(refusal, width - 12f);
                Widgets.Label(new Rect(6f, y, width - 12f, high), refusal);
                y += high + 4f;
            }
        }
        return y + 4f;
    }

    void Towns(Rect rect)
    {
        Widgets.BeginGroup(rect);
        float y = PhobosRows.SectionBar(0f, rect.width, null, "PhobosRadioMail_SectionTowns".Translate(), places.Count.ToString());
        var outer = new Rect(0f, y, rect.width, rect.height - y);
        if (places.Count == 0)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(outer.ContractedBy(6f), "PhobosRadioMail_NoTowns".Translate());
            Widgets.EndGroup();
            return;
        }
        var view = new Rect(0f, 0f, rect.width - 16f, places.Count * TownHeight);
        Widgets.BeginScrollView(outer, ref townsScroll, view);
        int first = Mathf.Max(0, (int)(townsScroll.y / TownHeight)), last = Mathf.Min(places.Count - 1, (int)((townsScroll.y + outer.height) / TownHeight));
        for (int i = first; i <= last; i++)
        {
            MapParent each = places[i];
            bool ours = i < homes;
            var row = new Rect(0f, i * TownHeight, view.width, TownHeight - 2f);
            if (each == place) Widgets.DrawHighlightSelected(row);
            Widgets.DrawHighlightIfMouseover(row);
            if ((ours ? each.ExpandingIcon : each.Faction?.def.FactionIcon) is { } icon)
            {
                GUI.color = ours ? each.ExpandingIconColor : each.Faction!.Color;
                GUI.DrawTexture(new Rect(4f, row.y + 4f, 20f, 20f), icon);
                GUI.color = Color.white;
            }
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(30f, row.y, row.width - 70f, row.height), each.Label.Truncate(row.width - 72f));
            int goodwill = ours ? 0 : each.Faction?.PlayerGoodwill ?? 0;
            if (ours)
                using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, PhobosWidgets.Good))
                    Widgets.Label(new Rect(row.xMax - 42f, row.y, 38f, row.height), "PhobosRadioHomes_Ours".Translate());
            else
                using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, each.Faction?.PlayerRelationKind.GetColor() ?? Color.white))
                    Widgets.Label(new Rect(row.xMax - 42f, row.y, 38f, row.height), goodwill.ToStringWithSign());
            if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, ours ? "PhobosRadioHomes_HomeTip".Translate(each.LabelCap.Named("HOME")) : "PhobosRadioMail_TownTip".Translate(each.LabelCap.Named("TOWN"), (each.Faction?.Name ?? "").Named("FACTION"), goodwill.ToStringWithSign().Named("GOODWILL")));
            if (!Widgets.ButtonInvisible(row)) continue;
            place = each;
            ReadAll();
            break;
        }
        Widgets.EndScrollView();
        Widgets.EndGroup();
    }

    void Kinds(Rect rect)
    {
        Widgets.BeginGroup(rect);
        bool joint = JointResearch.Offered;
        float y = PhobosRows.SectionBar(0f, rect.width, SatelliteTextures.Mail, place == null ? "PhobosRadioMail_SectionSend".Translate().Resolve()
            : "PhobosRadioMail_SectionSendTo".Translate(place.LabelCap.Named("TOWN")).Resolve(), rightReserve: joint ? 160f : 0f);
        // Radio 0.160.0: research together with a town has a window of its own, opened at the town chosen here.
        if (joint)
        {
            var open = new Rect(rect.width - 154f, 1f, 150f, 23f);
            if (Widgets.ButtonText(open, "PhobosRadioJoint_Button".Translate())) Window_JointResearch.Open(home, place as Settlement);
            TooltipHandler.TipRegion(open, "PhobosRadioJoint_ButtonTip".Translate());
        }
        var outer = new Rect(0f, y, rect.width, rect.height - y);
        var view = new Rect(0f, 0f, rect.width - 16f, kinds.Count * KindHeight);
        Widgets.BeginScrollView(outer, ref kindsScroll, view);
        for (int i = 0; i < kinds.Count && place != null; i++)
        {
            KindRow kind = kinds[i];
            var row = new Rect(0f, i * KindHeight, view.width, KindHeight - 6f);
            Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.03f));
            GUI.DrawTexture(new Rect(8f, row.y + 8f, 34f, 34f), kind.Def.Icon, ScaleMode.ScaleToFit);
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(50f, row.y + 4f, 200f, 24f), "<b>" + kind.Def.LabelCap + "</b>");
            float x = 50f;
            void Pill(string text, Color colour) => x += PhobosRows.Pill(x, row.yMax - PhobosRows.PillHeight - 5f, text, colour) + 5f;
            Pill(kind.Def.oneWay ? RadioData.Size(kind.Def.RequestBits)
                : "PhobosRadioMail_PillSize".Translate(RadioData.Size(kind.Def.RequestBits).Named("THERE"), RadioData.Size(kind.Def.ReplyBits).Named("BACK")).Resolve(), SkyArc.DownColour);
            Pill(kind.Takes, Soft);
            if (kind.Def.goodwillGain > 0) Pill("PhobosRadioMail_PillGoodwill".Translate(kind.Def.goodwillGain.ToStringWithSign().Named("GOODWILL")).Resolve(), PhobosWidgets.Good);
            if (kind.Def.goodwillCost > 0) Pill("PhobosRadioMail_PillGoodwill".Translate((-kind.Def.goodwillCost).ToStringWithSign().Named("GOODWILL")).Resolve(), PhobosWidgets.Caution);
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(50f, row.y + 27f, row.width - 160f, 62f), kind.Def.description);
            var button = new Rect(row.xMax - 96f, row.y + 8f, 88f, 30f);
            if (Widgets.ButtonText(button, "PhobosRadioMail_Send".Translate(), active: kind.Refusal == null) && kind.Refusal == null)
            {
                Send(kind.Def, place);
                break;
            }
            TooltipHandler.TipRegion(kind.Refusal == null ? row : button, kind.Refusal ?? kind.Def.description);
        }
        Widgets.EndScrollView();
        Widgets.EndGroup();
    }

    /// <summary>Sends it; where its kind sends a thing, the things there are come up to choose from first.</summary>
    void Send(SatelliteMailDef def, MapParent far)
    {
        if (def.Worker.Choices(home) is not { } choices)
        {
            SatelliteMail.Send(def, home, far);
            ReadAll();
            return;
        }
        if (choices.Count == 0) return;
        Find.WindowStack.Add(new FloatMenu(choices.Select(choice => new FloatMenuOption(choice.Label, () =>
        {
            SatelliteMail.Send(def, home, far, choice.Thing);
            ReadAll();
        }, choice.Thing, Color.white)).ToList()));
    }

    void Pieces(Rect rect)
    {
        Widgets.BeginGroup(rect);
        float y = PhobosRows.SectionBar(0f, rect.width, null, "PhobosRadioMail_SectionUnderWay".Translate(), pieces.Count(piece => piece.Item != null) + " / " + SatelliteMail.MostUnderWay);
        var outer = new Rect(0f, y, rect.width, rect.height - y);
        if (pieces.Count == 0)
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(outer.ContractedBy(6f), "PhobosRadioMail_NoneUnderWay".Translate());
        var view = new Rect(0f, 0f, rect.width - 16f, pieces.Count * PieceHeight);
        Widgets.BeginScrollView(outer, ref piecesScroll, view);
        for (int i = 0; i < pieces.Count; i++)
        {
            PieceRow piece = pieces[i];
            var row = new Rect(0f, i * PieceHeight, view.width, PieceHeight - 4f);
            Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.03f));
            if (piece.Def is { } def) GUI.DrawTexture(new Rect(6f, row.y + 8f, 28f, 28f), def.Icon, ScaleMode.ScaleToFit);
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(42f, row.y + 2f, row.width - 300f, 24f), piece.Title.Truncate(row.width - 302f));
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(42f, row.y + 25f, row.width - 300f, 20f), piece.Doing.Truncate(row.width - 302f));
            if (piece.Item is not { } item)
            {
                TooltipHandler.TipRegion(row, piece.Title + "\n\n" + piece.Doing);
                continue;
            }
            Legs(new Rect(row.xMax - 250f, row.y + 8f, 210f, 10f), item);
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(row.xMax - 250f, row.y + 23f, 210f, 20f), piece.Left);
            TooltipHandler.TipRegion(new Rect(0f, row.y, row.width - 36f, row.height), piece.Title + "\n\n" + piece.Doing + "\n\n" + (item.OneWay ? "PhobosRadioHomes_LegsTip" : "PhobosRadioMail_LegsTip").Translate().Resolve());
            if (!SatelliteMail.CanCancel(item)) continue;
            var cancel = new Rect(row.xMax - 30f, row.y + 10f, 24f, 24f);
            TooltipHandler.TipRegion(cancel, "PhobosRadioMail_CancelTip".Translate());
            if (!Widgets.ButtonImage(cancel, TexButton.CloseXSmall)) continue;
            SatelliteMail.Cancel(item);
            ReadAll();
            break;
        }
        Widgets.EndScrollView();
        Widgets.EndGroup();
    }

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
            PhobosRows.ThinBar(new Rect(rect.x + leg * (wide + Gap), rect.y, wide, rect.height), stage < item.Stage ? 1f : stage == item.Stage ? SatelliteMail.LegShare(item) : 0f, colour);
        }
    }
}
