using System;
using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Rules;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using UnityEngine;

namespace Phobos.Industry.Prospecting;

/// <summary>A resource as the desk offers it.</summary>
public sealed record SurveyThing(string Key, string Label, Texture2D Icon, Color Tint);

/// <summary>A tile in one of the desk's lists.</summary>
/// <param name="Where">How far and which way from the nearest of the colony's places.</param>
/// <param name="Ground">Its biome and hills.</param>
/// <param name="Says">What is known or thought of it, in words.</param>
public sealed record SurveyRow(int Tile, string Where, string Ground, string Says, GroundGrade Grade, ProspectMark Mark, bool Exact);

/// <summary>The estimate of the chosen resource, or the one in the making.</summary>
/// <param name="Says">How it stands, in words.</param>
/// <param name="Part">How far along the one in the making is; null when none is.</param>
/// <param name="Refused">Why none can be ordered now; null when one can.</param>
public sealed record DeskEstimate(string Says, float? Part, string? Refused);

/// <summary>A town that trades survey sheets (0.23.0).</summary>
/// <param name="Where">Its people, and how far off it is.</param>
/// <param name="Buy">What its own sheet would hold and cost, in words; <paramref name="NoBuy"/> says why it cannot be had now, null when it can.</param>
/// <param name="Sell">What it would give for the colony's, and <paramref name="NoSell"/> likewise.</param>
public sealed record DeskSheetTown(int Id, string Name, string Where, Texture2D Icon, Color Tint, string Buy, string? NoBuy, string Sell, string? NoSell);

/// <summary>How the desk's lists are put in order.</summary>
public enum SurveyOrder { Best, Nearest }

/// <summary>One of a recon satellite's senses, and whether it is on.</summary>
public readonly record struct DeskSense(ReconSense Sense, string Label, bool On);

/// <summary>A recon satellite as the desk shows it.</summary>
/// <param name="Refused">Why it can be asked for nothing now; null when it can.</param>
public sealed record DeskSatellite(int Id, string Name, Texture2D Icon, string Over, float Memory, int Pictures, int Asked, int TurnsLeft, ReconSweep Sweep, IReadOnlyList<DeskSense> Senses,
    string? Refused);

/// <summary>Another faction's recon satellite the colony knows of.</summary>
public sealed record DeskWatcher(int Id, string Name, Texture2D Icon, Color Tint, string Over);

/// <summary>One way of surveying an area, with everybody who could be sent.</summary>
/// <param name="Id">Its place among the ways, for the desk's own use.</param>
public sealed record DeskWay(int Id, string Title, string Tip, IReadOnlyList<SurveyParty> Parties);

/// <summary>
/// What the survey desk's window reads and asks for (D'thorga Industry 0.21.0; PR6). The window draws and hands each press to this; <see cref="SurveyDesk"/> answers in the game, and a
/// drawing of the window outside it gives its own.
/// </summary>
public interface ISurveyDesk
{
    IReadOnlyList<SurveyThing> Things { get; }
    string Chosen { get; }
    void Choose(string key);
    bool OnMap { get; set; }
    /// <summary>Whether tiles are still being read, so the lists are not whole yet.</summary>
    bool Working { get; }
    /// <summary>How many tiles are surveyed, and how many only looked at.</summary>
    (int Surveyed, int Looked) Known { get; }
    /// <summary>Where the chosen resource was found, and how many finds there are in all.</summary>
    (IReadOnlyList<SurveyRow> Rows, int All) Finds(SurveyOrder order);
    /// <summary>Ground nobody has seen that could hold it, and how many such tiles there are in all.</summary>
    (IReadOnlyList<SurveyRow> Rows, int All) Next(SurveyOrder order);
    void GoTo(int tile);
    /// <summary>How the estimates between surveys stand (0.23.0).</summary>
    DeskEstimate Estimate { get; }
    /// <summary>Orders an estimate of the chosen resource, or calls off the one in the making.</summary>
    void PressEstimate();

    /// <summary>The area to be surveyed, in words; null while none is picked.</summary>
    string? Area { get; }
    /// <summary>How many tiles out it reaches: one of <see cref="SurveyDesk.Sizes"/>.</summary>
    int Size { get; set; }
    void PickArea();
    /// <summary>Puts the area's middle on a tile.</summary>
    void AreaAt(int tile);
    /// <summary>What a caravan's order says besides: every tile of it, and home once done.</summary>
    bool Every { get; set; }
    bool ThenHome { get; set; }
    IReadOnlyList<DeskWay> Ways { get; }
    void Send(int way, int id);
    void CallOff(int way, int id);
    void GoToParty(SurveyParty party);

    /// <summary>The towns that trade survey sheets, the nearest first.</summary>
    IReadOnlyList<DeskSheetTown> Sheets { get; }
    /// <summary>How good a copy of a sheet is bought or sold, in a word, and choosing another (D'thorga Industry 0.25.0).</summary>
    string SheetCopy(bool buying);
    void PickSheetCopy(bool buying);
    void BuySheet(int town);
    void SellSheet(int town);
    void GoToTown(int town);

    IReadOnlyList<DeskSatellite> Satellites { get; }
    IReadOnlyList<DeskWatcher> Watchers { get; }
    SatellitesShown Shown { get; set; }
    void GoToSatellite(int id);
    void AskCloseLook(int id);
    void ForgetAsked(int id);
    void Sweep(int id, ReconSweep sweep);
    void Switch(int id, ReconSense sense, bool on);
}
