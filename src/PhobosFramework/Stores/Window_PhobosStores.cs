using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Stores;

/// <summary>
/// The load screen (Framework 0.929.0; docs/development/vehicle-f35b-stores.md, "The load screen"): four named parts side by side. Stations, with the craft
/// from above and a line for each; Stores in stock, for the station picked; This flight, which answers at once; and Saved loads. One sentence says
/// the whole flight. Presentation only: every press is one call to the <see cref="IStoresDesk"/>.
/// </summary>
public class Window_PhobosStores : KitPanel
{
    const float Gap = 10f, FootHeight = 34f, StationsWidth = 460f, StoresWidth = 318f, PictureSide = 236f, StationRow = 26f, StoreRow = 42f, MarkSize = 16f;
    /// <summary>The keys that pick a station, in their order.</summary>
    const string StationKeys = "1234567890-";
    const string NameField = "PhobosStoresName";

    readonly IStoresDesk desk;
    readonly KitScroll stationScroll = new(), storeScroll = new(), loadScroll = new();
    int station, store;
    bool bothSides = true;
    string newName = "";

    public Window_PhobosStores(IStoresDesk desk)
    {
        this.desk = desk;
        resizeable = true;
        // Enter fits a store, so it must not close the window.
        closeOnAccept = false;
    }

    public IStoresDesk Desk => desk;

    protected override Vector2 WantedSize => new(1180f, 680f);
    protected override string Title => "PhobosStoresScreen_Title".Translate(desk.Craft.Named("VEHICLE")).Resolve();
    protected override string? GuideName => desk.GuidePage ?? "PhobosStores";

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (!desk.StillThere)
        {
            Close();
            return;
        }
        IReadOnlyList<StationView> stations = desk.Stations;
        station = Mathf.Clamp(station, 0, Mathf.Max(0, stations.Count - 1));
        IReadOnlyList<StoreView> stores = desk.StoresFor(station);
        store = Mathf.Clamp(store, 0, Mathf.Max(0, stores.Count - 1));
        Keys(stations, stores);
        var foot = new Rect(body.x, body.yMax - FootHeight, body.width, FootHeight);
        float high = body.height - FootHeight - Gap;
        var left = new Rect(body.x, body.y, StationsWidth, high);
        var middle = new Rect(left.xMax + Gap, body.y, StoresWidth, high);
        var right = new Rect(middle.xMax + Gap, body.y, body.xMax - middle.xMax - Gap, high);
        DrawStations(left, stations);
        DrawStores(middle, stations, stores);
        DrawFlight(right);
        DrawFoot(foot);
    }

    // ---- Keys ----

    void Keys(IReadOnlyList<StationView> stations, IReadOnlyList<StoreView> stores)
    {
        Event now = Event.current;
        if (now.type != EventType.KeyDown || GUI.GetNameOfFocusedControl() == NameField) return;
        switch (now.keyCode)
        {
            case KeyCode.UpArrow: store = Mathf.Max(0, store - 1); break;
            case KeyCode.DownArrow: store = Mathf.Min(Mathf.Max(0, stores.Count - 1), store + 1); break;
            case KeyCode.Return:
            case KeyCode.KeypadEnter:
                Fit(stores);
                break;
            case KeyCode.Delete:
            case KeyCode.Backspace:
                desk.Clear(station, bothSides);
                break;
            case KeyCode.B: bothSides = !bothSides; break;
            default:
                int picked = now.keyCode switch
                {
                    >= KeyCode.Alpha1 and <= KeyCode.Alpha9 => now.keyCode - KeyCode.Alpha1,
                    >= KeyCode.Keypad1 and <= KeyCode.Keypad9 => now.keyCode - KeyCode.Keypad1,
                    KeyCode.Alpha0 or KeyCode.Keypad0 => 9,
                    KeyCode.Minus or KeyCode.KeypadMinus => 10,
                    _ => -1,
                };
                if (picked < 0 || picked >= stations.Count) return;
                station = picked;
                break;
        }
        now.Use();
    }

    void Fit(IReadOnlyList<StoreView> stores)
    {
        if (store >= stores.Count) return;
        if (stores[store].Refused is { } why) Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
        else desk.Put(station, store, bothSides);
    }

    // ---- Stations ----

    void DrawStations(Rect at, IReadOnlyList<StationView> stations)
    {
        float y = KitRows.SectionBar(at, null, "PhobosStoresScreen_Stations".Translate(), stations.Count.ToString());
        var square = new Rect(at.x, y, PictureSide, PictureSide);
        KitStage.Board(square);
        Rect picture = square.ContractedBy(4f);
        desk.DrawCraft(picture);
        for (int i = 0; i < stations.Count; i++) DrawMark(desk.SpotOf(picture, i), stations[i], i);
        var words = new Rect(square.xMax + Gap, y, at.xMax - square.xMax - Gap, PictureSide);
        DrawHelp(words, stations);
        y = square.yMax + 6f;
        var list = new Rect(at.x, y, at.width, at.yMax - y);
        Rect inner = stationScroll.Begin(list);
        for (int i = 0; i < stations.Count; i++) DrawStation(new Rect(0f, i * StationRow, inner.width, StationRow), stations[i], i);
        stationScroll.End(stations.Count * StationRow);
    }

    /// <summary>A station on the picture: its key's figure in a ring of what is chosen for it, or a hollow one where nothing is.</summary>
    void DrawMark(Vector2 middle, StationView view, int index)
    {
        var box = new Rect(middle.x - MarkSize / 2f, middle.y - MarkSize / 2f, MarkSize, MarkSize);
        if (view.Face is { } face) KitFaces.Draw(box, face, view.Colour);
        else
        {
            Widgets.DrawBoxSolid(box.ContractedBy(4f), Back);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, KitColours.Quiet)) Widgets.Label(box.ExpandedBy(3f), KeyOf(index));
        }
        if (index == station) KitStage.Brackets(box.ExpandedBy(3f), KitColours.Planned);
        TooltipHandler.TipRegion(box, KeyOf(index) + "  " + view.Label + ": " + HoldsWords(view));
        if (Widgets.ButtonInvisible(box)) station = index;
    }

    static readonly Color Back = new(0f, 0f, 0f, 0.6f);

    static string KeyOf(int index) => index < StationKeys.Length ? StationKeys[index].ToString() : "";

    void DrawHelp(Rect at, IReadOnlyList<StationView> stations)
    {
        string text = "PhobosStoresScreen_Keys".Translate().Resolve();
        if (station < stations.Count) text = "PhobosStoresScreen_Picked".Translate(KeyOf(station).Named("KEY"), stations[station].Label.Named("STATION")).Resolve() + "\n\n" + text;
        KitText.Quiet(at, text, GameFont.Tiny);
    }

    void DrawStation(Rect row, StationView view, int index)
    {
        KitRows.Row(row, index, index == station);
        float x = row.x + 4f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, KitColours.Quiet)) Widgets.Label(new Rect(x, row.y, 14f, row.height), KeyOf(index));
        x += 18f;
        KitText.Cut(new Rect(x, row.y, 112f, row.height), view.Label, GameFont.Tiny);
        x += 116f;
        if (view.Face is { } face) KitFaces.Draw(new Rect(x, row.center.y - MarkSize / 2f, MarkSize, MarkSize), face, view.Colour);
        x += MarkSize + 5f;
        KitText.Cut(new Rect(x, row.y, 128f, row.height), HoldsWords(view), GameFont.Tiny, view.Store == null ? KitColours.Dim : null);
        x += 132f;
        bool over = view.Kilograms > view.MostKilograms + 0.5f;
        KitText.Cut(new Rect(x, row.y, 94f, row.height), "PhobosStoresScreen_Weight".Translate(Whole(view.Kilograms).Named("KILOGRAMS"), Whole(view.MostKilograms).Named("MOST")).Resolve(),
            GameFont.Tiny, over ? KitColours.Bad : KitColours.Quiet, TextAnchor.MiddleRight);
        x += 100f;
        (string word, Color colour) = view.State switch
        {
            StationState.ToBring => ("PhobosStoresScreen_ToBring", KitColours.Planned),
            StationState.ToTakeOff => ("PhobosStoresScreen_ToTakeOff", KitColours.Caution),
            _ => ("PhobosStoresScreen_AsChosen", KitColours.Good),
        };
        KitText.Cut(new Rect(x, row.y, row.xMax - x - 2f, row.height), word.Translate(), GameFont.Tiny, colour);
        if (Widgets.ButtonInvisible(row)) station = index;
    }

    /// <summary>What is chosen for a station, in words.</summary>
    static string HoldsWords(StationView view)
    {
        if (view.Store is { } name)
            return view.Count > 1 ? "PhobosStoresScreen_HoldsMany".Translate(name.Named("STORE"), view.Count.Named("COUNT")).Resolve() : name;
        if (view.Carrier is { } carrier)
            return (view.CarrierChosen ? "PhobosStoresScreen_CarrierOnly" : "PhobosStoresScreen_CarrierOff").Translate(carrier.Named("CARRIER")).Resolve().CapitalizeFirst();
        return "PhobosStoresScreen_Empty".Translate().Resolve();
    }

    // ---- Stores in stock ----

    void DrawStores(Rect at, IReadOnlyList<StationView> stations, IReadOnlyList<StoreView> stores)
    {
        float y = KitRows.SectionBar(at, null, "PhobosStoresScreen_Stores".Translate(), stores.Count.ToString());
        if (stores.Count == 0)
        {
            KitText.Empty(new Rect(at.x, y, at.width, at.yMax - y), "PhobosStoresScreen_NoStores".Translate());
            return;
        }
        if (station < stations.Count)
        {
            KitText.Cut(new Rect(at.x + 4f, y, at.width - 8f, 18f), "PhobosStoresScreen_For".Translate(stations[station].Label.Named("STATION"), Whole(stations[station].MostKilograms).Named("MOST")).Resolve(),
                GameFont.Tiny, KitColours.Quiet);
            y += 20f;
        }
        const float buttons = 62f;
        var list = new Rect(at.x, y, at.width, at.yMax - y - buttons);
        Rect inner = storeScroll.Begin(list);
        for (int i = 0; i < stores.Count; i++) DrawStore(new Rect(0f, i * StoreRow, inner.width, StoreRow), stores[i], i);
        storeScroll.End(stores.Count * StoreRow);
        y = at.yMax - buttons + 6f;
        if (KitRows.Switch(new Rect(at.x, y, at.width, 22f), "PhobosStoresScreen_BothSides".Translate(), bothSides, "PhobosStoresScreen_BothSidesTip".Translate())) bothSides = !bothSides;
        y += 26f;
        float half = (at.width - 6f) / 2f;
        if (KitButtons.Act(new Rect(at.x, y, half, 28f), "PhobosStoresScreen_Fit".Translate(), stores[store].Refused)) Fit(stores);
        if (KitButtons.Act(new Rect(at.x + half + 6f, y, half, 28f), "PhobosStoresScreen_Clear".Translate(), null, "PhobosStoresScreen_ClearTip".Translate())) desk.Clear(station, bothSides);
    }

    void DrawStore(Rect row, StoreView view, int index)
    {
        KitRows.Row(row, index, index == store);
        bool goes = view.Refused == null;
        var mark = new Rect(row.x + 4f, row.y + 5f, MarkSize, MarkSize);
        KitFaces.Draw(mark, view.Face, goes ? view.Colour : KitColours.Dim);
        TooltipHandler.TipRegion(mark, view.ClassLabel.CapitalizeFirst());
        const float side = 86f;
        float x = mark.xMax + 6f, wide = row.xMax - x - side - 6f;
        KitText.Cut(new Rect(x, row.y + 2f, wide, 20f), view.Label, GameFont.Small, goes ? null : KitColours.Dim);
        KitText.Cut(new Rect(x, row.y + 21f, wide, 18f), view.Refused ?? view.Plainly, GameFont.Tiny, goes ? KitColours.Quiet : KitColours.Caution);
        var figures = new Rect(row.xMax - side - 2f, row.y + 2f, side, 20f);
        string weight = view.Most > 1 ? "PhobosStoresScreen_EachMany".Translate(view.Most.Named("COUNT"), Whole(view.Kilograms).Named("KILOGRAMS")).Resolve()
            : "PhobosStoresScreen_Each".Translate(Whole(view.Kilograms).Named("KILOGRAMS")).Resolve();
        KitText.Cut(figures, weight, GameFont.Tiny, KitColours.Quiet, TextAnchor.MiddleRight);
        figures.y += 19f;
        KitText.Cut(figures, view.InStock == 0 ? "PhobosStoresScreen_NoneInStock".Translate().Resolve() : "PhobosStoresScreen_InStock".Translate(view.InStock.Named("COUNT")).Resolve(), GameFont.Tiny,
            view.InStock == 0 ? KitColours.Caution : KitColours.Quiet, TextAnchor.MiddleRight);
        if (!Widgets.ButtonInvisible(row)) return;
        // A second press on the one picked fits it.
        if (store == index && goes) desk.Put(station, index, bothSides);
        store = index;
    }

    // ---- This flight ----

    void DrawFlight(Rect at)
    {
        float y = KitRows.SectionBar(at, null, "PhobosStoresScreen_Flight".Translate());
        StoresAnswer answer = desk.Answer;
        desk.Fuel = Slider(ref y, at, "PhobosStoresScreen_Fuel".Translate(Whole(desk.Fuel).Named("FUEL"), Whole(desk.Tank).Named("TANK"), Whole(desk.Fuel * (float)desk.KilogramsAUnit).Named("KILOGRAMS")).Resolve(),
            desk.Fuel, desk.Tank);
        desk.Tiles = Slider(ref y, at, "PhobosStoresScreen_Distance".Translate(Whole(desk.Tiles).Named("TILES"), Whole(desk.Tiles * (float)WorldScaleRule.KilometresPerTile).Named("KM"),
            Hours(desk.HoursEachWay).Named("HOURS")).Resolve(), desk.Tiles, desk.MostTiles);
        string? tooFar = double.IsNaN(answer.LeastFuelKg) ? "PhobosStoresScreen_TooFarFullTank".Translate().Resolve() : null;
        float least = tooFar != null || desk.KilogramsAUnit <= 0 ? 0f : Mathf.Ceil((float)(answer.LeastFuelKg / desk.KilogramsAUnit));
        if (KitButtons.ActInRow(new Rect(at.x, y, at.width, 26f), 190f, tooFar != null ? "PhobosStoresScreen_LeastFuelPlain".Translate().Resolve()
                : "PhobosStoresScreen_LeastFuel".Translate(Whole(least).Named("FUEL")).Resolve(), tooFar, "PhobosStoresScreen_LeastFuelTip".Translate()))
            desk.Fuel = Mathf.Min(least, desk.Tank);
        y += 32f;
        y += KitTiles.Grid(new Rect(at.x, y, at.width, 0f), Tiles(answer, desk.Shown), 2) + 6f;
        if (desk.FuelAboard > desk.Fuel + 0.5f)
            y += KitText.Quiet(new Rect(at.x, y, at.width, 40f), "PhobosStoresScreen_MoreAboard".Translate(Whole(desk.FuelAboard - desk.Fuel).Named("FUEL")).Resolve(), GameFont.Tiny) + 4f;
        (KitLampState state, string says) = Sentence(answer);
        float high = KitBanner.HeightOf(says, at.width);
        KitBanner.Draw(new Rect(at.x, y, at.width, high), state, says);
        y += high + Gap;
        DrawLoads(new Rect(at.x, y, at.width, at.yMax - y));
    }

    static float Slider(ref float y, Rect at, string label, float value, float most)
    {
        KitText.Cut(new Rect(at.x + 2f, y, at.width - 4f, 18f), label, GameFont.Tiny);
        y += 18f;
        float now = Widgets.HorizontalSlider(new Rect(at.x, y, at.width, 16f), Mathf.Clamp(value, 0f, most), 0f, Mathf.Max(1f, most), roundTo: 1f);
        y += 22f;
        return now;
    }

    IReadOnlyList<KitTile> Tiles(StoresAnswer answer, ShownView shown)
    {
        TakeoffAnswer off = answer.TakeOff;
        string leaves = off.Can ? off.Way == TakeoffWay.StraightUp ? "PhobosStoresScreen_StraightUp".Translate().Resolve() : "PhobosStoresScreen_Cells".Translate(off.Cells.Named("CELLS")).Resolve()
            : "PhobosStoresScreen_CannotLeave".Translate().Resolve();
        double lost = answer.Aboard.OutsideLoss;
        string reach = "PhobosStoresScreen_Km".Translate(Whole((float)answer.ReachKm).Named("KM")).Resolve();
        if (lost > 0) reach = "PhobosStoresScreen_ReachLost".Translate(reach.Named("REACH"), lost.ToString("P0").Named("SHARE")).Resolve();
        string radar = (double.IsNaN(shown.SeenKm) ? "PhobosStoresScreen_SquareMetres" : "PhobosStoresScreen_SquareMetresSeen").Translate(Area(shown.SquareMetres).Named("AREA"),
            double.IsNaN(shown.SeenKm) ? "".Named("KM") : Whole((float)shown.SeenKm).Named("KM")).Resolve();
        return new[]
        {
            new KitTile("PhobosStoresScreen_TileWeight".Translate().Resolve(), Kilograms(answer.LeavesKg), Color.white,
                answer.MostKg > 0 ? "PhobosStoresScreen_TileWeightTip".Translate(Kilograms(answer.MostKg).Named("MOST")).Resolve() : null),
            new KitTile("PhobosStoresScreen_TileLeaves".Translate().Resolve(), leaves, off.Can ? Color.white : KitColours.Bad, "PhobosStoresScreen_TileLeavesTip".Translate().Resolve()),
            new KitTile("PhobosStoresScreen_TileReach".Translate().Resolve(), reach, !answer.Gets ? KitColours.Bad : lost > 0 ? KitColours.Caution : Color.white,
                "PhobosStoresScreen_TileReachTip".Translate(Whole((float)(answer.ReachKm / WorldScaleRule.KilometresPerTile)).Named("TILES")).Resolve()),
            new KitTile("PhobosStoresScreen_TileRadar".Translate().Resolve(), radar, answer.Aboard.OutsideSquareMetres > 0 || shown.Answers ? KitColours.Caution : Color.white,
                shown.Parts + ".\n\n" + SeenTip(shown)),
            HomeTile("PhobosStoresScreen_TileHomeUsed", answer.Released),
            HomeTile("PhobosStoresScreen_TileHomeKept", answer.Kept),
        };
    }

    /// <summary>Whose radar that is, and how much further off it is seen while a bay lets something go.</summary>
    static string SeenTip(ShownView shown)
    {
        string text = (shown.Answers ? "PhobosStoresScreen_TileSeenTipAnswering" : "PhobosStoresScreen_TileSeenTip").Translate().Resolve();
        if (shown.OpenSquareMetres > 0 && !double.IsNaN(shown.OpenKm))
            text += "\n\n" + "PhobosStoresScreen_TileSeenOpenTip".Translate(Area(shown.OpenSquareMetres).Named("AREA"), Whole((float)shown.OpenKm).Named("KM")).Resolve();
        return text;
    }

    KitTile HomeTile(string label, HomeAt home) => new(label.Translate().Resolve(), Kilograms(home.Kg), home.How == HomeLanding.StraightDown ? Color.white : home.How == HomeLanding.None ? KitColours.Bad : KitColours.Caution,
        LandsWords(home).CapitalizeFirst() + ".\n\n" + "PhobosStoresScreen_TileHomeTip".Translate(desk.HomeName.Named("PLACE"), desk.HomeCelsius.ToStringTemperature("F0").Named("TEMPERATURE")).Resolve());

    /// <summary>The whole flight in one sentence, and how serious what it says is.</summary>
    (KitLampState, string) Sentence(StoresAnswer answer)
    {
        TakeoffAnswer off = answer.TakeOff;
        if (!off.Can)
        {
            string why = off.Bar switch
            {
                TakeoffBar.Engines => "PhobosStoresScreen_NoEngines".Translate().Resolve(),
                TakeoffBar.LiftSystem => "PhobosStoresScreen_NoLift".Translate().Resolve(),
                _ when double.IsNaN(off.ShedKg) => "PhobosStoresScreen_TooHeavyPlain".Translate().Resolve(),
                _ => "PhobosStoresScreen_TooHeavy".Translate(Kilograms(off.ShedKg).Named("WEIGHT")).Resolve(),
            };
            return (KitLampState.Bad, why);
        }
        NamedArgument leaves = (off.Way == TakeoffWay.StraightUp ? "PhobosStoresScreen_LeavesUp".Translate().Resolve() : "PhobosStoresScreen_LeavesRoll".Translate(off.Cells.Named("CELLS")).Resolve()).Named("LEAVES");
        NamedArgument km = Whole((float)answer.ReachKm).Named("KM");
        if (!answer.Gets) return (KitLampState.Bad, "PhobosStoresScreen_SaysTooFar".Translate(leaves, km, Whole((float)answer.DistanceKm).Named("DISTANCE")).Resolve());
        NamedArgument lands = LandsWords(answer.Released).Named("LANDS");
        KitLampState state = answer.Released.How == HomeLanding.StraightDown && answer.Kept.How == HomeLanding.StraightDown ? KitLampState.Good
            : answer.Released.How == HomeLanding.None ? KitLampState.Bad : KitLampState.Waiting;
        string seen = double.IsNaN(desk.Shown.SeenKm) ? "" : " " + "PhobosStoresScreen_SaysSeen".Translate(Whole((float)desk.Shown.SeenKm).Named("KM")).Resolve();
        if (!answer.Leaves || answer.Released.How == answer.Kept.How) return (state, "PhobosStoresScreen_Says".Translate(leaves, km, lands).Resolve() + seen);
        return (state, "PhobosStoresScreen_SaysBoth".Translate(leaves, km, lands, LandsWords(answer.Kept).Named("KEPT")).Resolve() + seen);
    }

    static string LandsWords(HomeAt home) => home.How switch
    {
        HomeLanding.StraightDown when double.IsNaN(home.SpareKg) || home.SpareKg < 0 => "PhobosStoresScreen_LandsDown".Translate().Resolve(),
        HomeLanding.StraightDown => "PhobosStoresScreen_LandsDownSpare".Translate(Kilograms(home.SpareKg).Named("WEIGHT")).Resolve(),
        HomeLanding.OnceLighter => "PhobosStoresScreen_LandsLighter".Translate(Kilograms(-home.SpareKg).Named("WEIGHT")).Resolve(),
        HomeLanding.Rolling => "PhobosStoresScreen_LandsRolling".Translate().Resolve(),
        _ => "PhobosStoresScreen_LandsNever".Translate(Kilograms(-home.SpareKg).Named("WEIGHT")).Resolve(),
    };

    // ---- Saved loads ----

    void DrawLoads(Rect at)
    {
        IReadOnlyList<string> loads = desk.SavedLoads;
        float y = KitRows.SectionBar(at, null, "PhobosStoresScreen_Loads".Translate(), loads.Count.ToString());
        var saving = new Rect(at.x, at.yMax - 26f, at.width, 26f);
        var list = new Rect(at.x, y, at.width, saving.y - y - 4f);
        if (loads.Count == 0) KitText.Quiet(list, "PhobosStoresScreen_NoLoads".Translate(), GameFont.Tiny);
        else
        {
            Rect inner = loadScroll.Begin(list);
            const float row = 24f;
            for (int i = 0; i < loads.Count; i++)
            {
                var line = new Rect(0f, i * row, inner.width, row);
                KitRows.Row(line, i);
                KitText.Cut(new Rect(4f, line.y, line.width - 90f, row), loads[i], GameFont.Tiny);
                if (KitButtons.Act(new Rect(line.xMax - 84f, line.y + 1f, 56f, row - 2f), "PhobosStoresScreen_Use".Translate(), null, "PhobosStoresScreen_UseTip".Translate())) desk.UseLoad(i);
                if (KitButtons.Act(new Rect(line.xMax - 25f, line.y + 1f, 23f, row - 2f), "PhobosStoresScreen_Forget".Translate(), null, "PhobosStoresScreen_ForgetTip".Translate(loads[i].Named("LOAD")).Resolve()))
                {
                    desk.ForgetLoad(i);
                    break;
                }
            }
            loadScroll.End(loads.Count * row);
        }
        GUI.SetNextControlName(NameField);
        newName = Widgets.TextField(new Rect(saving.x, saving.y, saving.width - 96f, 24f), newName, 40) ?? "";
        if (!KitButtons.Act(new Rect(saving.xMax - 90f, saving.y, 90f, 24f), "PhobosStoresScreen_Save".Translate(), desk.SaveRefusal(newName.Trim()), "PhobosStoresScreen_SaveTip".Translate())) return;
        desk.Save(newName.Trim());
        newName = "";
        GUI.FocusControl(null);
    }

    // ---- The order ----

    void DrawFoot(Rect at)
    {
        const float order = 190f, back = 150f;
        var words = new Rect(at.x, at.y, at.width - order - back - 24f, at.height);
        bool work = desk.ToBring > 0 || desk.ToTakeOff > 0;
        string text = !desk.Differs && !work ? "PhobosStoresScreen_FootDone".Translate().Resolve()
            : !desk.Differs ? "PhobosStoresScreen_FootUnderWay".Translate(desk.ToBring.Named("BRING"), desk.ToTakeOff.Named("OFF")).Resolve()
            : "PhobosStoresScreen_FootOrder".Translate(desk.ToBring.Named("BRING"), desk.ToTakeOff.Named("OFF")).Resolve();
        if (desk.Short is { } shortOf) text += " " + "PhobosStoresScreen_FootShort".Translate(shortOf.Named("STORE")).Resolve();
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, desk.Short != null ? KitColours.Caution : KitColours.Quiet)) Widgets.Label(words, text);
        string? same = desk.Differs ? null : "PhobosStoresScreen_NothingToOrder".Translate().Resolve();
        if (KitButtons.Act(new Rect(at.xMax - order - back - 8f, at.y + 2f, back, at.height - 4f), "PhobosStoresScreen_PutBack".Translate(), same, "PhobosStoresScreen_PutBackTip".Translate())) desk.PutBack();
        if (KitButtons.Act(new Rect(at.xMax - order, at.y + 2f, order, at.height - 4f), "PhobosStoresScreen_Order".Translate(), same, "PhobosStoresScreen_OrderTip".Translate())) desk.Order();
    }

    // ---- Figures ----

    static string Area(double squareMetres) => squareMetres.ToString(squareMetres < 10 ? "0.00" : "N0");
    static string Whole(float figure) => Mathf.RoundToInt(figure).ToString("N0");
    static string Kilograms(double kilograms) => "PhobosStoresScreen_Kg".Translate(Whole((float)kilograms).Named("KILOGRAMS")).Resolve();
    static string Hours(double hours) => hours.ToString(hours < 10 ? "0.0" : "0");
}
