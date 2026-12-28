using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;

namespace Phobos.Framework.Stores;

/// <summary>How a station stands against what is chosen for it.</summary>
public enum StationState
{
    /// <summary>What hangs there is what is chosen.</summary>
    AsChosen,
    /// <summary>Something is still to be brought.</summary>
    ToBring,
    /// <summary>Something must come off first.</summary>
    ToTakeOff,
}

/// <summary>One station as the load screen shows it.</summary>
/// <param name="Store">The name of what is chosen for it; null for nothing.</param>
/// <param name="Carrier">What it needs before anything hangs there (a pylon), and whether that is chosen; null where it needs nothing.</param>
/// <param name="Kilograms">What is chosen for it weighs, its pylon apart.</param>
public readonly record struct StationView(string Label, StationPlace Place, string? Store, int Count, KindMarkFace? Face, Color Colour, string? Carrier, bool CarrierChosen,
    float Kilograms, float MostKilograms, StationState State);

/// <summary>One kind of store as the screen lists it for the station picked.</summary>
/// <param name="Plainly">What it is, in plain words.</param>
/// <param name="InStock">How many lie in store here.</param>
/// <param name="Most">How many go on the station.</param>
/// <param name="Refused">Why it does not go there, in words; null where it does.</param>
public readonly record struct StoreView(string Label, string Plainly, string ClassLabel, KindMarkFace Face, Color Colour, float Kilograms, int InStock, int Most, string? Refused);

/// <summary>How plainly the craft would show with what is chosen (Framework 0.931.0).</summary>
/// <param name="Parts">Its radar cross-section and what makes it up, in words.</param>
/// <param name="SeenKm">How far off a town's radar station would see it at the height it cruises at; not a number where no side keeps one.</param>
/// <param name="OpenSquareMetres">Its radar cross-section with a bay open to let something go; 0 where nothing leaves a bay.</param>
/// <param name="OpenKm">How far off that is seen.</param>
/// <param name="Answers">Whether its transponder answers everyone, so that it is found however small it is.</param>
public readonly record struct ShownView(double SquareMetres, string Parts, double SeenKm, double OpenSquareMetres, double OpenKm, bool Answers);

/// <summary>
/// What the load screen shows and what its presses do (Framework 0.929.0; docs/development/vehicle-f35b-stores.md, "The load screen"). The screen is the
/// core's and knows no vehicle; whoever has stations answers it. A choice is a draft until it is ordered, and every answer follows the draft at once.
/// </summary>
public interface IStoresDesk
{
    /// <summary>The craft's own name.</summary>
    string Craft { get; }
    /// <summary>The name the guide's page for this craft knows the window by, or null for the page on stores for any.</summary>
    string? GuidePage { get; }
    /// <summary>False once it has no more business on the screen: the craft is gone, no longer ours, or in the air.</summary>
    bool StillThere { get; }

    IReadOnlyList<StationView> Stations { get; }
    /// <summary>Every kind of store any station here takes, as it stands for the station picked.</summary>
    IReadOnlyList<StoreView> StoresFor(int station);

    /// <summary>Chooses a store for a station, as many as go there, its pylon with it; on the opposite station too where asked.</summary>
    void Put(int station, int store, bool bothSides);
    /// <summary>Chooses nothing for a station: first what hangs there, then its pylon.</summary>
    void Clear(int station, bool bothSides);

    // ---- This flight ----

    StoresAnswer Answer { get; }
    ShownView Shown { get; }
    /// <summary>The fuel it would leave with, what is in the tank now, and what the tank holds, in the fuel's own units.</summary>
    float Fuel { get; set; }
    float FuelAboard { get; }
    float Tank { get; }
    /// <summary>What a unit of its fuel weighs, kilograms.</summary>
    double KilogramsAUnit { get; }
    /// <summary>How far away the place is, tiles; and the furthest the slider goes.</summary>
    float Tiles { get; set; }
    float MostTiles { get; }
    /// <summary>The hours one way takes at that distance.</summary>
    double HoursEachWay { get; }
    /// <summary>The air at home, for the landing: the temperature it was worked out for, and the place's name.</summary>
    float HomeCelsius { get; }
    string HomeName { get; }

    // ---- Ordering ----

    /// <summary>What an order would have people do: things to bring, and to take off; and the first thing of which too few lie in store.</summary>
    int ToBring { get; }
    int ToTakeOff { get; }
    string? Short { get; }
    /// <summary>Whether the draft differs from what is ordered now.</summary>
    bool Differs { get; }
    void Order();
    void PutBack();

    // ---- Saved loads ----

    IReadOnlyList<string> SavedLoads { get; }
    /// <summary>Why nothing can be saved under this name, or null.</summary>
    string? SaveRefusal(string name);
    void Save(string name);
    void UseLoad(int index);
    void ForgetLoad(int index);

    // ---- The picture ----

    /// <summary>Draws the craft from above, nose up, in a square.</summary>
    void DrawCraft(Rect square);
    /// <summary>Where a station lies on that picture.</summary>
    Vector2 SpotOf(Rect square, int station);
}
