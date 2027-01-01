using Phobos.Framework.WorldMap;
using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The colony's mail (Radio 0.184.0; docs/development/radio-mail.md, slice 1; before that the mail and data window of Radio 0.144.0): the map across the top, with every piece on
/// its way, and beneath it one of its panes. <b>Inbox</b>: what has come, as a list and a letter on paper. <b>Under way</b>: what has been sent, what it waits for, and the satellites
/// that carry it. <b>Write</b>: to whom, what, and how urgent. <b>Ask</b> (Radio 0.191.0): what a town can be asked for, once or every few days. <b>Who writes</b>: how each sender's letters make themselves known, and whose are thrown away.
/// Those of the colony who are away are in a part of their own (Radio 0.189.0, Window_RadioMail.Road.cs).
/// <b>Board</b> (Radio 0.590.0): what the towns this home's mail reaches have pinned up (Window_RadioMail.Board.cs).
/// <b>Places and hours</b> (Radio 0.188.0): who holds the colony's mail on its way, and when its stations connect. A home with HF's modem has the radio strip along the bottom (<see cref="MailStrip"/>).
/// Presentation only: <see cref="PhobosMail"/> keeps the mail, <see cref="SatelliteMail"/> carries it, and a letter's own buttons are its kind's worker's.
/// <para>Cost: nothing while shut. Open, what it shows is read again every <see cref="ReadTicks"/> ticks or when something has changed (the towns every game hour), the rest is
/// drawing: the map (<see cref="MailMap"/>), the rows on screen and one letter (<see cref="MailPaper"/>).</para>
/// </summary>
public sealed partial class Window_RadioMail : KitPanel
{
    enum Pane { Inbox, UnderWay, Sent, Write, Ask, Board, Senders, Places, Ties }

    const int ReadTicks = 60, KindsTicks = 250, TownsTicks = 2500;
    const float TitleHigh = 36f, TabsHigh = 28f, Gap = 8f;

    static readonly Color Soft = KitColours.Quiet, RowFill = new(1f, 1f, 1f, 0.03f);
    static readonly Color[] GradeColours = { new(0.427f, 0.459f, 0.486f), new(0.910f, 0.831f, 0.416f), new(0.949f, 0.651f, 0.353f), new(1f, 0.365f, 0.302f) };

    Map home;
    Pane pane;
    MailMap? map;
    readonly List<MailMapPlace> mapPlaces = new();
    readonly List<MailMapWay> mapWays = new();
    readonly List<PlanetTile> trail = new();
    MailMapWay? shownWay;
    readonly MailStrip strip = new();

    /// <summary>Where mail could go from this home: the colony's other homes first, then the towns in reach.</summary>
    List<MapParent> places = new();
    int homes;
    /// <summary>Whether some place in the list is reached with no satellite, as it was when the list was made.</summary>
    bool anyByRadio;
    string? refusal;
    int readTick = -99999, townsTick = -99999, mailVersion = -1, carriedVersion = -1, hfVersion = -1, placesVersion = -1;

    Window_RadioMail(Map home)
    {
        this.home = home;
        isOpen = message => selected != null && message.id == selected.id;
        isChosen = row => row.Town == place;
    }

    protected override Vector2 WantedSize => new(1200f, 940f);

    /// <summary>The place whose mail is open: a laptop's battery is drawn on while it is (Radio 0.364.0, <see cref="LaptopDesks.Look"/>).</summary>
    internal Map Home => home;

    /// <summary>The station's button.</summary>
    public static Command_Action Button(Map home) => new()
    {
        defaultLabel = PhobosMail.UnreadAt(home.Parent) is > 0 and var unread ? "PhobosRadioPost_ButtonUnread".Translate(unread.Named("COUNT")) : "PhobosRadioMail_Button".Translate(),
        defaultDesc = "PhobosRadioMail_ButtonDesc".Translate(),
        icon = SatelliteTextures.Mail,
        action = () => Open(home),
    };

    /// <summary>Opens the mail at a home: at what is new there, or where there is nothing to read, at writing.</summary>
    public static void Open(Map home)
    {
        Window_RadioMail window = Shown(home);
        window.SetHome(home);
        PhobosMessage? first = PhobosMail.FirstNew();
        window.pane = PhobosMail.Messages.Count == 0 && first == null ? Pane.Write : Pane.Inbox;
        if (first != null) window.Select(first);
    }

    /// <summary>Opens the mail at a message, wherever the player is: the Framework's alert and letters ask for this (<see cref="PhobosMail.Reader"/>).</summary>
    public static void Open(PhobosMessage? message)
    {
        Map? at = message?.home is { HasMap: true } theirs && WorldPlaces.PlayersPlace(theirs.Map) ? theirs.Map
            : Find.CurrentMap is { } here && WorldPlaces.PlayersPlace(here) ? here : Find.AnyPlayerHomeMap;
        if (at == null)
        {
            // With no home at all there is no desk to read it at: the words alone.
            if (message != null) Find.WindowStack.Add(new Dialog_MessageBox(message.words + (message.note.Length > 0 ? "\n\n" + message.note : ""), title: message.from + ": " + message.subject));
            if (message != null) PhobosMail.SetRead(message);
            return;
        }
        Window_RadioMail window = Shown(at);
        window.SetHome(at);
        window.pane = Pane.Inbox;
        if (message != null) window.Select(message);
    }

    static Window_RadioMail Shown(Map home)
    {
        if (Find.WindowStack.WindowOfType<Window_RadioMail>() is { } open) return open;
        var window = new Window_RadioMail(home);
        Find.WindowStack.Add(window);
        return window;
    }

    void SetHome(Map at)
    {
        if (home == at) return;
        home = at;
        place = null;
        ReadAll();
    }

    public override void PostClose()
    {
        base.PostClose();
        map?.Free();
        map = null;
        strip.Free();
        foreach (PhobosMailKindDef kind in DefDatabase<PhobosMailKindDef>.AllDefsListForReading) (kind.Worker as IMailDrawing)?.Free();
    }

    // ---- Reading ----

    void ReadAll()
    {
        kindsTick = asksTick = townsTick = boardTick = readTick = -99999;
    }

    void Read()
    {
        int now = Find.TickManager.TicksGame;
        // Radio 0.188.0: the hours HF is open are worked out a look at a time, while the game is paused as well; what waited for them is read again once they are there.
        if (Event.current.type == EventType.Repaint) HfMail.Work();
        if (hfVersion != HfMail.Version && !HfMail.Working)
        {
            hfVersion = HfMail.Version;
            kindsTick = asksTick = readTick = -99999;
        }
        if (placesVersion != MailPlaces.Version)
        {
            placesVersion = MailPlaces.Version;
            ReadAll();
        }
        bool changed = mailVersion != PhobosMail.Version || carriedVersion != SatelliteMail.Version || roadVersion != LastHeard.Version;
        if (now - readTick < ReadTicks && now >= readTick && !changed) return;
        readTick = now;
        (mailVersion, carriedVersion) = (PhobosMail.Version, SatelliteMail.Version);
        if (now - townsTick >= TownsTicks || now < townsTick)
        {
            townsTick = now;
            places = SatelliteMail.Homes(home);
            homes = places.Count;
            places.AddRange(SatelliteMail.Towns(home, small: true));
            anyByRadio = places.Any(other => SatelliteMail.MayStep(home, other) || SatelliteMail.Joined(home, other));
            ReadTowns();
        }
        // With microwave, data radio or HF to another home or to a town, that no satellite serves this one is no fault to show.
        refusal = Refusal(asking: false);
        if (place == null || place.Destroyed || !places.Contains(place))
        {
            place = places.FirstOrDefault();
            kindsTick = -99999;
        }
        // A kind's time is a sum over many passes: worked out again less often, and whenever another town is chosen or something is sent.
        if (now - kindsTick >= KindsTicks || now < kindsTick) ReadKinds(now);
        ReadRoad();
        ReadPieces();
        ReadInbox();
        if (pane == Pane.Ask) ReadAsks();
        // Radio 0.590.0 (RW29): the towns' boards, only while their tab is open.
        if (pane == Pane.Board) ReadBoard();
        if (pane == Pane.Senders) ReadSenders();
        if (pane == Pane.Places) ReadPlaces();
        // Radio 0.274.0 (MA58): who is tied to whom, only while its tab is open.
        if (pane == Pane.Ties) ReadTies();
        ReadMap();
    }

    string? Refusal(bool asking) =>
        SatelliteMail.HomeRefusal(home, asking) ?? (anyByRadio || places.Take(homes).Any(other => SatelliteMail.Joined(home, other)) ? null : SatelliteMail.SatelliteRefusal(home));

    void ReadMap()
    {
        mapPlaces.Clear();
        mapWays.Clear();
        var shown = new HashSet<WorldObject>();
        foreach (Map each in Find.Maps)
            if (WorldPlaces.PlayersPlace(each) && each.Parent is { } own && shown.Add(own))
                mapPlaces.Add(new MailMapPlace(own, own.LabelCap, own.Faction?.Color ?? Color.white, true, PhobosMail.UnreadAt(own), "PhobosRadioPost_MapHomeTip".Translate(own.LabelCap.Named("HOME")).Resolve()));
        void Town(WorldObject town, bool reached)
        {
            if (town.Destroyed || !shown.Add(town)) return;
            mapPlaces.Add(new MailMapPlace(town, town.LabelCap, town.Faction?.Color ?? Soft, false, 0, (reached ? "PhobosRadioPost_MapTownTip" : "PhobosRadioPost_MapFarTip")
                .Translate(town.LabelCap.Named("TOWN"), (town.Faction?.Name ?? "").Named("FACTION")).Resolve()));
        }
        foreach (MapParent each in places.Skip(homes)) Town(each, true);
        // Radio 0.188.0: the places that hold mail, those that are no town among them.
        foreach (WorldObject place in MailPlaces.Holders)
            if (!place.Destroyed && shown.Add(place))
                mapPlaces.Add(new MailMapPlace(place, place.LabelCap, RadioMailDefOf.PhobosRadio_ByHF.colour, false, 0, "PhobosRadioSteps_MapHolderTip".Translate(place.LabelCap.Named("PLACE"), MailSteps.HeldAt(place).Named("COUNT")).Resolve()));
        foreach (SatelliteMailItem item in SatelliteMail.Items)
        {
            if (item.Far is { } far) Town(far, places.Contains(far));
            mapWays.Add(new MailMapWay(MailMap.LegsOf(item), item, item.def?.Icon ?? SatelliteTextures.Mail, TitleOf(item) + "\n" + SatelliteMail.SizeText(item) + "\n\n" + SatelliteMail.WaitText(item)));
        }
        shownWay = pane == Pane.Inbox && selected is { marks.Count: > 1 } letter ? new MailMapWay(MailMap.LegsOf(letter.marks), null, letter.kind?.Icon ?? SatelliteTextures.Mail, MailRoutes.Text(letter.marks)) : null;
        // Radio 0.274.0 (MA59): on the Ties tab the map shows what holds, in place of what moves.
        if (pane == Pane.Ties) ReadTieMap(Town);
        if (pane == Pane.Inbox && selected?.place is Settlement writer) Town(writer, places.Contains(writer));
        // Radio 0.189.0: those of the colony who are away, where home last heard them.
        ReadRoadMap();
        // In view: the homes, whatever is under way or looked at, and the towns in reach, but not so many of those that nothing can be told apart.
        var tiles = new List<PlanetTile>(mapPlaces.Where(each => each.Ours || each.Road != null).Select(each => each.Tile));
        tiles.AddRange(trail);
        tiles.AddRange(mapWays.SelectMany(way => way.Legs).Concat(shownWay?.Legs ?? new List<MailMapLeg>()).SelectMany(leg => new[] { leg.From, leg.To }));
        if (pane is Pane.Write or Pane.Ask && place != null) tiles.Add(place.Tile);
        tiles.AddRange(MailPlaces.Holders.Where(static held => !held.Destroyed).Select(static held => held.Tile));
        tiles.AddRange(places.Skip(homes).OrderBy(town => SpacePath.Apart(home.Tile, town.Tile)).Take(12).Select(town => town.Tile));
        map?.Show(tiles);
    }

    // ---- Drawing ----

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (!WorldPlaces.PlayersPlace(home) || !Find.Maps.Contains(home)) { Close(); return; }
        Draw(whole);
    }

    void Draw(Rect inRect)
    {
        float mapHigh = Mathf.Clamp(inRect.height * 0.27f, 150f, 250f);
        map ??= NewMap(inRect.width / mapHigh);
        Read();
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 360f, 34f), "PhobosRadioMail_Title".Translate(home.Parent.LabelCap.Named("HOME")));
        HomeButton(new Rect(inRect.xMax - 250f, inRect.y + 2f, 215f, 28f));
        // Radio 0.635.0 (files-and-sizes.md, DF7): everything this home keeps, mail among it.
        var filesButton = new Rect(inRect.xMax - 350f, inRect.y + 2f, 94f, 28f);
        TooltipHandler.TipRegion(filesButton, "PhobosFiles_ButtonDesc".Translate());
        if (Widgets.ButtonText(filesButton, "PhobosFiles_Button".Translate())) Phobos.Framework.Interface.Window_HomeFiles.OpenAt(home);
        var top = new Rect(inRect.x, inRect.y + TitleHigh, inRect.width, mapHigh + MailMap.FootHigh);
        map.OwnLegend = pane == Pane.Ties ? TieLegend : null;
        WorldObject? looked = pane switch
        {
            Pane.Ask => Asked,
            Pane.Write when roadKey == null => place,
            Pane.Inbox => selected?.place,
            Pane.Ties => tieFocus,
            _ => null,
        };
        if (map.Draw(top, mapPlaces, mapWays, looked, shownWay, trail, pane == Pane.Write ? roadKey : null) is { } clicked)
        {
            if (pane == Pane.Ties) TieClicked(clicked);
            else Clicked(clicked);
        }
        var tabs = new Rect(inRect.x, top.yMax + Gap, inRect.width, TabsHigh);
        Tabs(tabs);
        float bottom = inRect.yMax;
        if (MailStrip.Shown(home))
        {
            bottom -= MailStrip.High + Gap;
            strip.Draw(new Rect(inRect.x, bottom + Gap, inRect.width, MailStrip.High), home);
        }
        var body = new Rect(inRect.x, tabs.yMax + Gap, inRect.width, bottom - tabs.yMax - Gap);
        switch (pane)
        {
            case Pane.Inbox: Inbox(body); break;
            case Pane.UnderWay: UnderWay(body); break;
            case Pane.Sent: Sent(body); break;
            case Pane.Write: Write(body); break;
            case Pane.Ask: Ask(body); break;
            case Pane.Board: Board(body); break;
            case Pane.Senders: Senders(body); break;
            case Pane.Places: Places(body); break;
            case Pane.Ties: Ties(body); break;
        }
    }

    MailMap NewMap(float aspect)
    {
        readTick = -99999;
        return new MailMap(aspect);
    }

    /// <summary>Which home's desk this is, where the colony has more than one.</summary>
    void HomeButton(Rect rect)
    {
        List<Map> all = Find.Maps.Where(each => WorldPlaces.PlayersPlace(each)).ToList();
        if (all.Count < 2 || !Widgets.ButtonText(rect, "PhobosRadioPost_AtHome".Translate(home.Parent.LabelCap.Named("HOME")).Resolve().Truncate(rect.width - 12f))) return;
        Find.WindowStack.Add(new FloatMenu(all.Select(each => new FloatMenuOption(each.Parent.LabelCap, () => SetHome(each))).ToList()));
    }

    void Tabs(Rect rect)
    {
        float x = rect.x;
        void Tab(Pane which, string label, string tip)
        {
            float wide;
            using (new TextBlock(GameFont.Tiny)) wide = Mathf.Max(120f, Text.CalcSize(label).x + 28f);
            if (KitRows.Toggle(new Rect(x, rect.y, wide, rect.height), label, pane == which, tip))
            {
                pane = which;
                readTick = -99999;
            }
            x += wide + 6f;
        }
        int unread = PhobosMail.Unread, under = pieces.Count;
        Tab(Pane.Inbox, unread > 0 ? "PhobosRadioPost_TabInboxUnread".Translate(unread.Named("COUNT")).Resolve() : "PhobosRadioPost_TabInbox".Translate().Resolve(), "PhobosRadioPost_TabInboxTip".Translate().Resolve());
        Tab(Pane.UnderWay, under > 0 ? "PhobosRadioPost_TabUnderWayCount".Translate(under.Named("COUNT")).Resolve() : "PhobosRadioPost_TabUnderWay".Translate().Resolve(), "PhobosRadioPost_TabUnderWayTip".Translate().Resolve());
        Tab(Pane.Sent, "PhobosRadioSent_Tab".Translate().Resolve(), "PhobosRadioSent_TabTip".Translate().Resolve());
        Tab(Pane.Write, "PhobosRadioPost_TabWrite".Translate().Resolve(), "PhobosRadioPost_TabWriteTip".Translate().Resolve());
        Tab(Pane.Ask, "PhobosRadioAsk_Tab".Translate().Resolve(), "PhobosRadioAsk_TabTip".Translate().Resolve());
        Tab(Pane.Board, "PhobosBoard_Tab".Translate().Resolve(), "PhobosBoard_TabTip".Translate().Resolve());
        Tab(Pane.Senders, "PhobosRadioPost_TabSenders".Translate().Resolve(), "PhobosRadioPost_TabSendersTip".Translate().Resolve());
        Tab(Pane.Places, "PhobosRadioSteps_Tab".Translate().Resolve(), "PhobosRadioSteps_TabTip".Translate().Resolve());
        Tab(Pane.Ties, "PhobosRadioTies_Tab".Translate().Resolve(), "PhobosRadioTies_TabTip".Translate().Resolve());
    }

    /// <summary>A place on the map: one that can be written to is chosen to write to; a home's own is whose desk this is.</summary>
    void Clicked(MailMapPlace clicked)
    {
        if (clicked.Road is { } key)
        {
            WriteTo(key);
            return;
        }
        if (clicked.Place is not MapParent at) return;
        if (pane == Pane.Ask && places.IndexOf(at) >= homes)
        {
            place = at;
            kindsTick = asksTick = readTick = -99999;
        }
        else if (places.Contains(at)) WriteTo(at, MailGrade.Routine);
        else if (at is { HasMap: true } && WorldPlaces.PlayersPlace(at.Map)) SetHome(at.Map);
        else Messages.Message("PhobosRadioMail_NoneServesBoth".Translate(at.LabelCap.Named("TOWN")), at, MessageTypeDefOf.RejectInput, historical: false);
    }

    static string GradeText(MailGrade grade) => ("PhobosMail_Grade" + grade).Translate().Resolve();

    static Color GradeColour(MailGrade grade) => GradeColours[(int)grade];
}

/// <summary>Tells D'thorga Framework which window the colony's mail is read in (Radio 0.184.0).</summary>
[StaticConstructorOnStartup]
static class RadioMailReader
{
    static RadioMailReader() => PhobosMail.Reader = Window_RadioMail.Open;
}
