using System;
using System.Collections.Generic;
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

    IReadOnlyList<DeskSatellite> Satellites { get; }
    IReadOnlyList<DeskWatcher> Watchers { get; }
    SatellitesShown Shown { get; set; }
    void GoToSatellite(int id);
    void AskCloseLook(int id);
    void ForgetAsked(int id);
    void Sweep(int id, ReconSweep sweep);
    void Switch(int id, ReconSense sense, bool on);
}
