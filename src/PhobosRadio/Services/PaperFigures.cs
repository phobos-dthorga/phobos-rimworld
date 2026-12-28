using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>The real measurements in a joint paper (Radio 0.586.0; RW19), kept as they were when it was written: they never change after, whatever becomes of what was measured. Saved.</summary>
public sealed class PaperFigure : IExposable
{
    public JointFigure drawn;
    public string measure = "", against = "", counted = "";
    List<float> along = new(), high = new();
    FigureFit? fit; // not saved: worked out from the measurements when somebody first looks

    public PaperFigure() { }

    public PaperFigure(JointFigure drawn, string measure, string against, string counted, List<(float Along, float Height)> points)
    {
        (this.drawn, this.measure, this.against, this.counted) = (drawn, measure, against, counted);
        along = points.Select(static each => each.Along).ToList();
        high = points.Select(static each => each.Height).ToList();
    }

    public int Count => Math.Min(along.Count, high.Count);
    public (float Along, float Height) this[int at] => (along[at], high[at]);
    public (float Low, float High) Foot => (along.Min(), along.Max());
    public (float Low, float High) Side => (high.Min(), high.Max());

    /// <summary>What they show, worked out from them alone.</summary>
    public FigureFit Fit => fit ??= FigureFitRule.Fit(Enumerable.Range(0, Count).Select(i => this[i]).ToList());

    /// <summary>The same facts for a copy of the paper.</summary>
    public PaperFigure Copy() => new(drawn, measure, against, counted, Enumerable.Range(0, Count).Select(i => this[i]).ToList());

    public void ExposeData()
    {
        Scribe_Values.Look(ref drawn, "PhobosFigureDrawn");
        Scribe_Values.Look(ref measure, "PhobosFigureMeasure", "");
        Scribe_Values.Look(ref against, "PhobosFigureAgainst", "");
        Scribe_Values.Look(ref counted, "PhobosFigureCounted", "");
        Scribe_Collections.Look(ref along, "PhobosFigureAlong", LookMode.Value);
        Scribe_Collections.Look(ref high, "PhobosFigureHigh", LookMode.Value);
        along ??= new List<float>();
        high ??= new List<float>();
    }
}

/// <summary>
/// Finds a joint paper its figure among what the game really keeps (Radio 0.586.0; RW19; <see cref="JointFigureSourceDef"/>). What people have done is in the game's own records of them, the weather in
/// the world's own figures, a radio path in the same reckoning the radio works by. Nothing is made up: with too little to show, there is none, and the paper's figure is a sketch that says so.
/// <para>Cost: once for each paper written; nothing after.</para>
/// </summary>
public static class PaperFigures
{
    /// <summary>A real figure for a paper in a field, from a home; null where the game keeps nothing for it yet. <paramref name="seed"/> says which is tried first.</summary>
    public static PaperFigure? For(JointFieldDef? field, Map home, int seed)
    {
        if (field == null) return null;
        List<JointFigureSourceDef> sources = DefDatabase<JointFigureSourceDef>.AllDefsListForReading.Where(each => each.fields.Contains(field)).ToList();
        for (int i = 0; i < sources.Count; i++)
            if (Of(sources[(QslRule.Pick(seed, sources.Count) + i) % sources.Count], home) is { } figure) return figure;
        return null;
    }

    /// <summary>What one source shows at a home now, or null with too little.</summary>
    public static PaperFigure? Of(JointFigureSourceDef source, Map home)
    {
        List<(float, float)> points = OthersCode.Ask(source, () => FigureFitRule.Thin(source.Worker.Measure(home)), new List<(float Along, float Height)>());
        if (!FigureFitRule.Enough(points, source.least)) return null;
        var figure = new PaperFigure(source.figure, source.measure, source.against, source.counted.Formatted(points.Count.Named("COUNT"), home.Parent.Label.Named("HOME")).Resolve(), points);
        if (Seen.Wants("radio.paper-figure", null, source.defName))
            Seen.Note("radio.paper-figure", null, figure.measure + " / " + figure.against + ": " + figure.Fit.Shape, source.defName,
                new[] { new KeyValuePair<string, double>("points", points.Count), new KeyValuePair<string, double>("fits", figure.Fit.Fits) });
        return figure;
    }

    /// <summary>A number as it stands at the end of an axis.</summary>
    public static string Number(float value) => Math.Abs(value) >= 100f ? value.ToString("N0") : Math.Abs(value) >= 10f ? value.ToString("0.#") : value.ToString("0.##");
}

/// <summary>A point for each of the colony's people at a home, from what the game has recorded of them (<see cref="PersonFigure"/>).</summary>
public sealed class FigureOfPeople : JointFigureWorker
{
    public override IEnumerable<(float Along, float Height)> Measure(Map home)
    {
        foreach (Pawn pawn in home.mapPawns.FreeColonists)
            if (Def.up?.Of(pawn) is { } up && Def.along?.Of(pawn) is { } along) yield return (along, up);
    }
}

/// <summary>The air outside through the year at a home, a bar for each twelfth: the world's own average, as its climate has it.</summary>
public sealed class FigureOfTheYear : JointFigureWorker
{
    public override IEnumerable<(float Along, float Height)> Measure(Map home)
    {
        if (!WorldPlaces.OnSurface(home.Tile)) yield break;
        for (int i = 0; i < GenDate.TwelfthsPerYear; i++) yield return (i + 1, GenTemperature.AverageTemperatureAtTileForTwelfth(home.Tile, (Twelfth)i));
    }
}

/// <summary>What the colony's people wear, a point for each piece: its weight, and how much warmth it keeps.</summary>
public sealed class FigureOfClothes : JointFigureWorker
{
    public override IEnumerable<(float Along, float Height)> Measure(Map home)
    {
        foreach (Pawn pawn in home.mapPawns.FreeColonists)
            foreach (Apparel worn in pawn.apparel?.WornApparel ?? new List<Apparel>())
                if (worn.GetStatValue(StatDefOf.Insulation_Cold) is var warmth and > 0f) yield return (worn.GetStatValue(StatDefOf.Mass), warmth);
    }
}

/// <summary>Works of art at a home, a point for each: how well it was made, from 0 for awful to 6 for legendary, and its beauty.</summary>
public sealed class FigureOfArt : JointFigureWorker
{
    public override IEnumerable<(float Along, float Height)> Measure(Map home)
    {
        foreach (Thing thing in home.listerThings.ThingsInGroup(ThingRequestGroup.Art))
            if (thing.TryGetQuality(out QualityCategory quality)) yield return ((int)quality, thing.GetStatValue(StatDefOf.Beauty));
    }
}

/// <summary>How many words in a hundred get through to each town near a home by its own radios, reckoned as every call is, against how far off the town is.</summary>
public sealed class FigureOfWords : JointFigureWorker
{
    const int MostTowns = 16, MostEnds = 3;

    public override IEnumerable<(float Along, float Height)> Measure(Map home)
    {
        List<RelayNode> ends = FactionDoctors.StationEnds(home).Take(MostEnds).ToList();
        if (ends.Count == 0) yield break;
        foreach ((Settlement town, float tiles) in Find.WorldObjects.Settlements.Where(town => town.Faction is { IsPlayer: false } && WorldPlaces.SameLayer(town.Tile, home.Tile))
            .Select(town => (town, WorldPlaces.TilesApart(town.Tile, home.Tile))).OrderBy(static each => each.Item2).Take(MostTowns))
        {
            if (SettlementRadios.EndOf(town) is not { } far) continue;
            double? best = null;
            foreach (RelayNode end in ends)
                if (LinkBudgetService.EvaluateWorld(end, far, RadioRulesDef.Current) is { } link && (best == null || link.MarginDb > best)) best = link.MarginDb;
            if (best is { } margin) yield return (tiles, (float)(SpeechRule.Words(margin) * 100.0));
        }
    }
}

/// <summary>How content the colony's people were on each of the last days, as the game's own history has it: the last of them is today.</summary>
public sealed class FigureOfMood : JointFigureWorker
{
    const int Days = 15;

    public override IEnumerable<(float Along, float Height)> Measure(Map home)
    {
        if (Find.History.Groups().SelectMany(static group => group.recorders).FirstOrDefault(static each => each.def.defName == "ColonistMood") is not { } kept) yield break;
        int aDay = Math.Max(1, GenDate.TicksPerDay / Math.Max(1, kept.def.recordTicksFrequency)), days = Math.Min(Days, kept.records.Count / aDay);
        for (int day = 1; day <= days; day++)
        {
            int from = kept.records.Count - (days - day + 1) * aDay;
            yield return (day, Enumerable.Range(from, aDay).Average(i => kept.records[i]));
        }
    }
}

/// <summary>How well disposed each faction is to the colony, against how far off its nearest town is.</summary>
public sealed class FigureOfGoodwill : JointFigureWorker
{
    public override IEnumerable<(float Along, float Height)> Measure(Map home)
    {
        foreach (IGrouping<Faction, Settlement> theirs in Find.WorldObjects.Settlements.Where(town => town.Faction is { IsPlayer: false, Hidden: false, HasGoodwill: true } && WorldPlaces.SameLayer(town.Tile, home.Tile))
            .GroupBy(static town => town.Faction))
            yield return (theirs.Min(town => WorldPlaces.TilesApart(town.Tile, home.Tile)), theirs.Key.PlayerGoodwill);
    }
}
