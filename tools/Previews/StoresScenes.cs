using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Stores;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>
/// An aircraft's load screen, with a desk of the scene's own: Vehicle Framework is not here, so the aircraft is a stand-in with the F-35B's figures. What
/// the flight comes to is worked out by the shipped rule (<see cref="StoresFlightRule"/>), never written here.
/// </summary>
public sealed class StoresScenes : IScenes
{
    public void Add(SceneList scenes)
    {
        scenes.Window("stores-inside", "Two bombs and two missiles inside, with all the fuel she holds", () => new Window_PhobosStores(Desk.Inside()));
        scenes.Window("stores-full", "Everything outside too, half of it still to bring", () => new Window_PhobosStores(Desk.Full()));
        scenes.Window("stores-far", "The same, further than she reaches", () => new Window_PhobosStores(Desk.Full(tiles: 346f)));
        scenes.Window("stores-none", "Nothing in stock that hangs on her", () => new Window_PhobosStores(new Desk(Array.Empty<Desk.Kind>())));
    }

    sealed class Desk : IStoresDesk
    {
        internal sealed record Kind(string Label, string Plainly, string Class, KindMarkFace Face, Color Colour, float Kilograms, int InStock, int PerStation, float Metres, float Loss, bool OutsideOnly,
            bool Leaves, StationPlace[] Places);

        sealed record Spot(string Label, StationPlace Place, float Aside, float Along, float Most, string? Carrier, int Twin, bool MissilesOnly = false, bool PodsOnly = false);

        const float PylonKg = 120f, RailKg = 45f, TankUnits = 1780f, CellsAcross = 19f;
        const double Dry = 14850, KgPerUnit = 6125.0 / 1780, HoverLimit = 18349, Constant = 81000;

        static readonly StationPlace[] Everywhere = { StationPlace.Bay, StationPlace.Wing }, Wings = { StationPlace.Wing }, Middle = { StationPlace.Centreline };

        static readonly Kind[] Kinds =
        {
            new("GAU-22/A gun pod", "25 mm gun with 220 rounds", "gun pod", new(KindShape.Round, false, "G"), new(.90f, .83f, .40f), 330, 1, 1, .06f, .04f, true, false, Middle),
            new("Mk 82", "230 kg bomb, unguided", "bomb", new(KindShape.Square, false, "B"), new(.80f, .80f, .78f), 230, 6, 1, .10f, .03f, false, true, Everywhere),
            new("GBU-12", "230 kg bomb, laser-guided", "guided bomb", new(KindShape.Diamond, false, "U"), new(.45f, .72f, .95f), 230, 4, 1, .10f, .03f, false, true, Everywhere),
            new("GBU-32", "450 kg bomb, satellite-guided", "guided bomb", new(KindShape.Diamond, false, "U"), new(.45f, .72f, .95f), 460, 2, 1, .14f, .03f, false, true, Everywhere),
            new("GBU-31", "900 kg bomb, satellite-guided", "guided bomb", new(KindShape.Diamond, false, "U"), new(.45f, .72f, .95f), 925, 1, 1, .20f, .04f, true, true, Wings),
            new("AIM-120 AMRAAM", "air-to-air missile, long range", "air-to-air missile", new(KindShape.Triangle, false, "A"), new(.60f, .85f, .55f), 160, 4, 1, .08f, .015f, false, true, Everywhere),
        };

        static readonly Spot[] Spots =
        {
            new("Left outer rail", StationPlace.Wing, -5.2f, -1.4f, 135, "rail", 10, MissilesOnly: true), new("Left middle pylon", StationPlace.Wing, -3.9f, -.9f, 1130, "pylon", 9),
            new("Left inner pylon", StationPlace.Wing, -2.6f, -.4f, 2270, "pylon", 8), new("Left bay, roof", StationPlace.Bay, -1.1f, .6f, 500, null, 7),
            new("Left bay, door", StationPlace.Bay, -.7f, 2.2f, 170, null, 6, MissilesOnly: true), new("Centreline", StationPlace.Centreline, 0, -.8f, 450, null, -1, PodsOnly: true),
            new("Right bay, door", StationPlace.Bay, .7f, 2.2f, 170, null, 4, MissilesOnly: true), new("Right bay, roof", StationPlace.Bay, 1.1f, .6f, 500, null, 3),
            new("Right inner pylon", StationPlace.Wing, 2.6f, -.4f, 2270, "pylon", 2), new("Right middle pylon", StationPlace.Wing, 3.9f, -.9f, 1130, "pylon", 1),
            new("Right outer rail", StationPlace.Wing, 5.2f, -1.4f, 135, "rail", 0, MissilesOnly: true),
        };

        readonly IReadOnlyList<Kind> kinds;
        readonly (Kind? Store, bool Carrier, bool There)[] chosen = new (Kind?, bool, bool)[Spots.Length];

        internal Desk(IReadOnlyList<Kind> kinds) => this.kinds = kinds;

        internal static Desk Inside()
        {
            var desk = new Desk(Kinds);
            foreach (int roof in new[] { 3, 7 }) desk.chosen[roof] = (Kinds[3], false, true);
            foreach (int door in new[] { 4, 6 }) desk.chosen[door] = (Kinds[5], false, true);
            return desk;
        }

        internal static Desk Full(float tiles = 120f)
        {
            Desk desk = Inside();
            foreach (int inner in new[] { 2, 8 }) desk.chosen[inner] = (Kinds[4], true, false);
            foreach (int middle in new[] { 1, 9 }) desk.chosen[middle] = (Kinds[2], true, middle == 1);
            desk.chosen[0] = (null, true, true);
            desk.Tiles = tiles;
            desk.SavedLoads = new[] { "Bay only", "Everything on" };
            return desk;
        }

        public string Craft => "Lightning II";
        public string? GuidePage => null;
        public bool StillThere => true;

        public IReadOnlyList<StationView> Stations => Spots.Select((spot, i) => new StationView(spot.Label, spot.Place, chosen[i].Store?.Label, chosen[i].Store == null ? 0 : 1, chosen[i].Store?.Face,
            chosen[i].Store?.Colour ?? Color.white, spot.Carrier, chosen[i].Carrier, chosen[i].Store?.Kilograms ?? 0, spot.Most,
            chosen[i].There || chosen[i] is { Store: null, Carrier: false } ? StationState.AsChosen : StationState.ToBring)).ToList();

        public IReadOnlyList<StoreView> StoresFor(int station) => kinds.Select(kind => new StoreView(kind.Label, kind.Plainly, kind.Class, kind.Face, kind.Colour, kind.Kilograms, kind.InStock, kind.PerStation,
            Why(Spots[station], kind))).ToList();

        static string? Why(Spot spot, Kind kind)
        {
            if (kind.OutsideOnly && spot.Place == StationPlace.Bay && kind.Leaves) return "PhobosStoresScreen_WhyOutsideOnly".Translate().Resolve();
            if (!kind.Places.Contains(spot.Place) || spot.MissilesOnly && kind.Class != "air-to-air missile" || spot.PodsOnly && kind.Leaves)
                return "PhobosStoresScreen_WhyWrongKind".Translate(kind.Class.Named("CLASS")).Resolve();
            return kind.Kilograms > spot.Most ? "PhobosStoresScreen_WhyTooHeavy".Translate(spot.Most.ToString("N0").Named("MOST")).Resolve() : null;
        }

        public void Put(int station, int store, bool bothSides) => chosen[station] = (kinds[store], Spots[station].Carrier != null, false);
        public void Clear(int station, bool bothSides) => chosen[station] = default;

        public StoresAnswer Answer
        {
            get
            {
                static IEnumerable<HungStore> Hung(Spot spot, Kind? store, bool carrier)
                {
                    bool rail = spot.Carrier == "rail";
                    if (carrier) yield return new HungStore(spot.Place, 1, rail ? RailKg : PylonKg, .10, rail ? .01 : .03);
                    if (store != null) yield return new HungStore(spot.Place, 1, store.Kilograms, store.Metres, store.Loss);
                }
                StoresSum full = HungStoresRule.Sum(Spots.SelectMany((spot, i) => Hung(spot, chosen[i].Store, chosen[i].Carrier)));
                StoresSum after = HungStoresRule.Sum(Spots.SelectMany((spot, i) => Hung(spot, chosen[i].Store is { Leaves: true } ? null : chosen[i].Store, chosen[i].Carrier)));
                var takeOff = new TakeoffCraft(true, true, (float)RollRule.RollingShareThrust(HoverLimit, 27200), 27200, 6, 24, 40, double.NaN);
                var craft = new StoresCraft(Dry, Constant, 0, 1.15, TankUnits * KgPerUnit, takeOff, true, true, true, 250);
                var air = new StoresAir(kg => HoverLimit / kg, kg => HoverLimit / kg, false, false, false, true);
                return StoresFlightRule.Of(craft, air, Fuel * KgPerUnit, Tiles * WorldScaleRule.KilometresPerTile, full, after);
            }
        }

        /// <summary>By the shipped rules, for a town's radar station (Skies.xml) and her clean figure.</summary>
        public ShownView Shown
        {
            get
            {
                const double clean = .01, station = 10, cruise = 9000;
                double outside = Answer.Aboard.OutsideSquareMetres;
                static double Km(double metres) => SkyRule.SeesTiles(station, cruise, metres) * WorldScaleRule.KilometresPerTile;
                RadarSize shut = SignatureRule.Sum(clean, outside, 0), open = SignatureRule.Sum(clean, outside, 1);
                return new ShownView(shut.SquareMetres, "", Km(shut.SquareMetres), open.SquareMetres, Km(open.SquareMetres), false);
            }
        }

        public float Fuel { get; set; } = TankUnits;
        public float FuelAboard => TankUnits;
        public float Tank => TankUnits;
        public double KilogramsAUnit => KgPerUnit;
        public float Tiles { get; set; } = 9f;
        public float MostTiles => 450f;
        public double HoursEachWay => Tiles * WorldScaleRule.KilometresPerTile / 950;
        public float HomeCelsius => 15f;
        public string HomeName => "Audeamus";

        public int ToBring => chosen.Count(c => c is { Store: not null, There: false }) + chosen.Count(c => c is { Carrier: true, There: false });
        public int ToTakeOff => 0;
        public string? Short => ToBring > 3 ? "GBU-31" : null;
        public bool Differs => ToBring > 0;
        public void Order() { }
        public void PutBack() { }

        public IReadOnlyList<string> SavedLoads { get; private set; } = Array.Empty<string>();
        public string? SaveRefusal(string name) => name.Length == 0 ? "PhobosStoresScreen_WhyNoName".Translate().Resolve() : null;
        public void Save(string name) { }
        public void UseLoad(int index) { }
        public void ForgetLoad(int index) { }

        /// <summary>A plain shape of a jet where the game draws the aircraft itself.</summary>
        public void DrawCraft(Rect square)
        {
            float cell = square.width / CellsAcross;
            var body = new Color(.42f, .45f, .48f);
            Rect At(float aside, float along, float wide, float high) => new(square.center.x + (aside - wide / 2f) * cell, square.center.y - (along + high / 2f) * cell, wide * cell, high * cell);
            Widgets.DrawBoxSolid(At(0, 0, 3f, 15f), body);
            Widgets.DrawBoxSolid(At(0, -1.2f, 13.4f, 3.4f), body);
            Widgets.DrawBoxSolid(At(0, -6.4f, 7f, 2f), body);
        }

        public Vector2 SpotOf(Rect square, int station) => new(square.center.x + Spots[station].Aside * square.width / CellsAcross, square.center.y - Spots[station].Along * square.width / CellsAcross);
    }
}
