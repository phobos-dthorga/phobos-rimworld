using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Phobos.Framework.Rules;

namespace Phobos.Tools.EconomyReplay;

/// <summary>
/// Smoke in the replay (Framework 0.912.0; docs/development/world-industry-slice-4.md, piece 8): what a town's own halls leave on its own tile, by the same
/// <see cref="IndustryPlaceRule"/> the game runs, and what that costs its harvest. <b>Left out</b>: a neighbour's and a place's smoke blown onto a town, for
/// the history holds no neighbours' bearings, so a crowded coast fares a little worse than this says. The harvest lost is reported, not taken from the
/// town's output, which the history gives as it was.
/// </summary>
sealed class SmokeReplay
{
    /// <summary>The setting "Halls and places pollute" and the clean-up's Def (HallChoices.xml), set as <c>industry.smoke.NAME</c>.</summary>
    public readonly Playing Play = new();

    public sealed class Playing
    {
        /// <summary>0 off, 1 light, 2 as the game's machines.</summary>
        public int level = 1;
        public int cleans = 1, cost = 400, days = 60;
    }

    readonly Dictionary<string, PlaceSmoke> on = new(StringComparer.Ordinal);
    readonly List<JsonObject> years = new();
    readonly List<int> cleaned = new();
    int cleanedNow;

    public double Times(string town, IndustryPlaceFigures f) => Play.level == 0 || Play.cleans == 0 || f.cleanUpAt <= 0 ? 0.0
        : IndustryPlaceRule.HarvestLost(on.GetValueOrDefault(town)) / f.cleanUpAt;

    public void Cleaned(string town, IndustryPlaceFigures f)
    {
        on[town] = IndustryPlaceRule.CleanUp(on.GetValueOrDefault(town), f);
        cleanedNow++;
    }

    /// <summary>A quadrum of a town's halls: the part that stays on its own tile, as there is always a neighbour downwind.</summary>
    public void Fall(string town, IEnumerable<(double Smoke, double Worked, double Metals)> halls, IndustryPlaceFigures f)
    {
        (double smoke, double metals) = IndustryPlaceRule.Together(halls);
        double level = Play.level switch { 0 => 0.0, 2 => f.smokeAsMachines, _ => 1.0 };
        PlaceSmoke now = IndustryPlaceRule.Turn(on.GetValueOrDefault(town), smoke * level * f.smokeStays, metals, f);
        on[town] = IndustryPlaceRule.OnTile(0.0, default, now).Ours;
    }

    public void End(int period)
    {
        cleaned.Add(cleanedNow);
        cleanedNow = 0;
        if (period + 1 is not (20 or 40 or 60 or 80)) return;
        List<double> lost = on.Values.Select(IndustryPlaceRule.HarvestLost).OrderBy(static v => v).ToList();
        if (lost.Count == 0) return;
        double At(double q) => Math.Round(lost[(int)(q * (lost.Count - 1))], 4);
        years.Add(new JsonObject
        {
            ["year"] = (period + 1) / IndustryPlaceRule.QuadrumsPerYear, ["towns"] = lost.Count, ["half"] = At(0.5), ["ninetieth"] = At(0.9), ["most"] = At(1.0),
            ["aTenthOrMore"] = lost.Count(static v => v >= 0.1), ["metalsShare"] = Math.Round(on.Values.Sum(static s => s.Metals) / Math.Max(1e-9, on.Values.Sum(static s => s.All)), 3),
        });
    }

    public JsonObject Summary() => new()
    {
        ["harvestLost"] = new JsonArray(years.Select(static y => (JsonNode)y).ToArray()), ["cleanUps"] = new JsonArray(cleaned.Select(static v => (JsonNode)v).ToArray()),
    };
}
