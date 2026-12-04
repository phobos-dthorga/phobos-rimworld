using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The odds a weather station states are the odds (docs/development/weather-station.md, WX1).</summary>
public class ForecastRuleTests
{
    const int Hour = ForecastRule.TicksPerHour, Day = ForecastRule.TicksPerDay;

    // A temperate place, much as the game writes one.
    static readonly Dictionary<string, SkySort> Sorts = new[]
    {
        new SkySort { id = "Clear", kind = SkyKind.Fair, shortest = 16000, longest = 160000, repeatable = true, odd = 18 },
        new SkySort { id = "Fog", kind = SkyKind.Fog, shortest = 8000, longest = 32000, odd = 2 },
        new SkySort { id = "Rain", kind = SkyKind.Rain, shortest = 16000, longest = 48000, coldest = 0, odd = 3 },
        new SkySort { id = "Storm", kind = SkyKind.Storm, shortest = 16000, longest = 48000, coldest = 0, odd = 1.5 },
        new SkySort { id = "Snow", kind = SkyKind.Snow, shortest = 16000, longest = 48000, warmest = 0.5, odd = 4 },
    }.ToDictionary(sort => sort.id);

    static readonly SkyPlace Mild = new(Sorts, tick => 15 + 6 * Math.Sin(2 * Math.PI * tick / Day));
    static readonly SkyPlace Wintry = new(Sorts, tick => 1 + 5 * Math.Sin(2 * Math.PI * tick / Day));

    /// <summary>A station at some hour, with what is coming and what it sees of it. The weather now is one met at any time, so a long one is likelier.</summary>
    sealed class Station
    {
        public readonly string NowId;
        public readonly int Now, NowEnds;
        public readonly List<HeldSky> Held = new();
        public readonly SkyView View = new();

        public Station(Random random, SkyPlace place, double[] skills, int start, int lookedBefore = 0)
        {
            Now = start + 60 * Day;
            var past = new List<HeldSky>();
            place.Extend(past, start, "Clear", Now - lookedBefore, random.NextDouble);
            NowId = past[^1].id;
            NowEnds = past[^1].ends;
            place.Extend(Held, NowEnds, NowId, Now + 4 * Day, random.NextDouble);
            View.Lose(random.NextDouble());
            // A station that looked some hours ago, and looks again now, with the same weather overhead.
            if (lookedBefore > 0) View.Look(Held, Now - lookedBefore, NowId, NowEnds, Now - lookedBefore + 4 * Day, skills, place, random.NextDouble);
            View.Look(Held, Now, NowId, NowEnds, Now + 4 * Day, skills, place, random.NextDouble);
        }

        public bool WetBetween(int from, int to) => (NowEnds > from && ForecastRule.Wet(Sorts[NowId].kind)) || Held.Any(sky => sky.ends > from && sky.begins < to && ForecastRule.Wet(Sorts[sky.id].kind));
        public SkyKind KindAt(int at) => Sorts[at < NowEnds ? NowId : Held.First(sky => at >= sky.begins && at < sky.ends).id].kind;
    }

    /// <summary>What was said against what came, in ten boxes.</summary>
    sealed class Judge
    {
        readonly double[] said = new double[10];
        readonly int[] came = new int[10], count = new int[10];

        public void Add(double chance, bool did)
        {
            int box = Math.Min(9, (int)(chance * 10));
            said[box] += chance;
            count[box]++;
            if (did) came[box]++;
        }

        public void Holds(double within)
        {
            for (int box = 0; box < 10; box++)
                if (count[box] >= 400) Assert.InRange(came[box] / (double)count[box], said[box] / count[box] - within, said[box] / count[box] + within);
        }

        /// <summary>The mean square of what it was wrong by: less is better.</summary>
        public static double Wrong(IEnumerable<(double Chance, bool Did)> forecasts) => forecasts.Average(one => Math.Pow(one.Chance - (one.Did ? 1 : 0), 2));
    }

    [Theory]
    [InlineData(true, 0.0, false)]
    [InlineData(true, 1.0, false)]
    [InlineData(false, 0.7, false)]
    [InlineData(true, 1.0, true)]
    public void SeventyMeansSeventy(bool barometer, double screen, bool wintry)
    {
        SkyPlace place = wintry ? Wintry : Mild;
        double[] skills = ForecastRule.Skills(barometer, screen);
        var random = new Random(11);
        var days = new[] { new Judge(), new Judge(), new Judge() };
        for (int play = 0; play < 4000; play++)
        {
            var station = new Station(random, place, skills, play * Hour, play % 2 * 9 * Hour);
            var spans = Enumerable.Range(0, 3).Select(day => (station.Now + day * Day, station.Now + (day + 1) * Day)).ToList();
            SkyChances chances = ForecastRule.Play(station.Now, station.NowId, station.NowEnds, station.View.All(station.Held), skills, place, 24, spans, random.NextDouble, 80);
            for (int day = 0; day < 3; day++) days[day].Add(chances.Wet[day], station.WetBetween(spans[day].Item1, spans[day].Item2));
        }
        foreach (Judge day in days) day.Holds(0.07);
    }

    [Fact]
    public void TheHoursAheadAreHonestToo()
    {
        double[] skills = ForecastRule.Skills(true, 1);
        var random = new Random(5);
        int[] hours = { 4, 16, 30, 60 };
        Judge[] judges = hours.Select(_ => new Judge()).ToArray();
        for (int play = 0; play < 4000; play++)
        {
            var station = new Station(random, Mild, skills, play * Hour);
            SkyChances chances = ForecastRule.Play(station.Now, station.NowId, station.NowEnds, station.View.All(station.Held), skills, Mild, 72, Array.Empty<(int, int)>(), random.NextDouble, 80);
            double[][] smooth = ForecastRule.Smoothed(chances.Hours, skills[1]);
            for (int i = 0; i < hours.Length; i++)
            {
                Assert.Equal(1, smooth[hours[i]].Sum(), 6);
                judges[i].Add(smooth[hours[i]][(int)SkyKind.Fair], station.KindAt(station.Now + hours[i] * Hour) == SkyKind.Fair);
            }
        }
        foreach (Judge judge in judges) judge.Holds(0.09);
    }

    /// <summary>More instruments, fewer mistakes; and any at all are better than the climate alone.</summary>
    [Fact]
    public void ABetterStationIsWrongLess()
    {
        double Wrong(bool barometer, double screen)
        {
            double[] skills = ForecastRule.Skills(barometer, screen);
            var random = new Random(21);
            var all = new List<(double, bool)>();
            for (int play = 0; play < 4000; play++)
            {
                var station = new Station(random, Mild, skills, play * Hour);
                (int, int) span = (station.Now, station.Now + Day);
                all.Add((ForecastRule.Play(station.Now, station.NowId, station.NowEnds, station.View.All(station.Held), skills, Mild, 1, new[] { span }, random.NextDouble, 60).Wet[0], station.WetBetween(span.Item1, span.Item2)));
            }
            return Judge.Wrong(all);
        }
        double none = Wrong(false, 0), barometer = Wrong(true, 0), full = Wrong(true, 1);
        Assert.True(barometer < none, barometer + " against " + none);
        Assert.True(full < barometer, full + " against " + barometer);
    }

    /// <summary>The weather held early has the same mix as the game's own, chosen one by one as the last one ends.</summary>
    [Fact]
    public void ThePlaceKeepsItsOwnClimate()
    {
        foreach (SkyPlace place in new[] { Mild, Wintry })
        {
            Dictionary<string, double> early = Shares(place, atOnce: 4), late = Shares(place, atOnce: 0);
            foreach (string id in Sorts.Keys) Assert.InRange(early.GetValueOrDefault(id), late.GetValueOrDefault(id) - 0.02, late.GetValueOrDefault(id) + 0.02);
        }
    }

    static Dictionary<string, double> Shares(SkyPlace place, int atOnce)
    {
        var random = new Random(3);
        var time = new Dictionary<string, double>();
        string now = "Clear";
        var held = new List<HeldSky>();
        int tick = 0;
        while (tick < 12000 * Day)
        {
            if (held.Count == 0) place.Extend(held, tick, now, tick + atOnce * Day + 1, random.NextDouble);
            HeldSky next = held[0];
            held.RemoveAt(0);
            time[next.id] = time.GetValueOrDefault(next.id) + next.ends - next.begins;
            (tick, now) = (next.ends, next.id);
        }
        return time.ToDictionary(pair => pair.Key, pair => pair.Value / tick);
    }

    [Fact]
    public void AForecastGrowsSurerUntilTheSkyChanges()
    {
        double[] skills = ForecastRule.Skills(true, 1);
        var random = new Random(8);
        for (int play = 0; play < 300; play++)
        {
            var station = new Station(random, Mild, skills, play * Hour);
            int known = station.View.shared;
            HeldSky? guess = station.View.guessed.FirstOrDefault();
            for (int now = station.Now; now < station.NowEnds; now += Hour)
            {
                station.View.Look(station.Held, now, station.NowId, station.NowEnds, now + 4 * Day, skills, Mild, random.NextDouble);
                Assert.True(station.View.shared >= known);
                if (station.View.shared == known && guess != null) Assert.Same(guess, station.View.guessed[0]);
                known = station.View.shared;
                guess = station.View.guessed.FirstOrDefault();
            }
        }
    }

    [Fact]
    public void SkillFadesWithTheDaysAndGrowsWithTheInstruments()
    {
        double[] barometer = ForecastRule.Skills(true, 0), full = ForecastRule.Skills(true, 1), screen = ForecastRule.Skills(false, 1), none = ForecastRule.Skills(false, 0);
        Assert.Equal(0.55, ForecastRule.Skill(barometer, 0.1), 6);
        Assert.Equal(0.20, ForecastRule.Skill(barometer, 1), 6);
        Assert.Equal(0.50, ForecastRule.Skill(full, 1), 6);
        Assert.Equal(0.375, ForecastRule.Skill(full, 1.5), 6);
        Assert.Equal(0, ForecastRule.Skill(full, 5));
        for (double days = 0; days < 3; days += 0.1)
        {
            Assert.True(ForecastRule.Skill(full, days) >= ForecastRule.Skill(barometer, days));
            Assert.True(ForecastRule.Skill(full, days) >= ForecastRule.Skill(screen, days));
            Assert.Equal(0, ForecastRule.Skill(none, days));
        }
    }

    [Fact]
    public void TheNextChangeIsAlwaysInTheHoursGiven()
    {
        var random = new Random(2);
        for (int play = 0; play < 3000; play++)
        {
            int left = random.Next(0, 3 * Day);
            (int soonest, int latest) = ForecastRule.ChangeBetween(left, random.NextDouble(), random.NextDouble());
            Assert.InRange(left / (double)Hour, soonest, latest);
            Assert.True(latest > soonest);
        }
        (int s, int l) = ForecastRule.ChangeBetween(10 * Hour, 0.75, 0.5);
        Assert.InRange(l - s, 3, 6);
    }

    [Fact]
    public void SnowThatMeetsAWarmNoonIsCutShort()
    {
        SkySort snow = Sorts["Snow"];
        Assert.Equal(48000, new SkyPlace(Sorts, _ => -5).Ends(snow, 0, 48000));
        Assert.InRange(new SkyPlace(Sorts, tick => tick < 20000 ? -5 : 4).Ends(snow, 0, 48000), 20000, 20000 + Hour);
        Assert.Equal(12000, new SkyPlace(Sorts, _ => 4).Ends(snow, 0, 48000));
    }

    [Fact]
    public void AFrostTakesTheTenderPlantsFirst()
    {
        Assert.Equal(0, ForecastRule.FrostShare(-10, 0));
        Assert.Equal(0.5, ForecastRule.FrostShare(-14, 0), 6);
        Assert.Equal(1, ForecastRule.FrostShare(-25, 0));
        Assert.Equal(0, ForecastRule.FrostShare(-14, -10));
    }

    [Fact]
    public void AScreenWantsOpenGround()
    {
        Assert.Equal(1, ForecastRule.Siting(1, false));
        Assert.Equal(0, ForecastRule.Siting(0.5, false));
        Assert.True(ForecastRule.Siting(1, true) < ForecastRule.Siting(0.9, false));
    }

    [Fact]
    public void OddsThatHaveChangedGiveWay()
    {
        Dictionary<string, double> mild = Mild.Odds(), other = Mild.Odds();
        Assert.Equal(0, ForecastRule.Apart(mild, other), 9);
        other["Rain"] *= 4;
        Assert.True(ForecastRule.Apart(mild, other) > ForecastRule.GivesWay);
        Assert.Null(new SkyPlace(new Dictionary<string, SkySort>(), _ => 0).Next("Clear", 0, () => 0.5));
        // A cold snap lets the snow in and keeps the rain out, so what was chosen by the old temperature is chosen again, whatever it was.
        var chosen = new HeldSky { id = "Clear", degrees = 12 };
        Assert.True(Mild.SameChoice(chosen, 5));
        Assert.False(Mild.SameChoice(chosen, -8));
    }

    /// <summary>Only the first that a change touches is let go of, and those after it: the ones before were chosen as they would be now.</summary>
    [Fact]
    public void OnlyWhatIsTouchedIsLetGo()
    {
        var held = new List<HeldSky>();
        new SkyPlace(Sorts, _ => 12).Extend(held, 0, "Clear", 10 * Day, new Random(4).NextDouble);
        int count = held.Count, third = held[2].begins;
        Assert.Equal(-1, new SkyPlace(Sorts, _ => 5).LetGo(held));
        Assert.Equal(count, held.Count);
        Assert.Equal(2, new SkyPlace(Sorts, tick => tick < third ? 12 : -8).LetGo(held));
        Assert.Equal(2, held.Count);
    }

    /// <summary>A colony's first days have no storms, and half a day after a flashstorm no rain, also in what is foretold for after them.</summary>
    [Fact]
    public void NothingIsChosenBeforeItsTime()
    {
        Dictionary<string, SkySort> sorts = Sorts.Values.Select(sort => new SkySort
        {
            id = sort.id, kind = sort.kind, shortest = sort.shortest, longest = sort.longest, coldest = sort.coldest, warmest = sort.warmest, repeatable = sort.repeatable, odd = sort.odd,
            notBefore = sort.id == "Storm" ? 8 * Day : 0,
        }).ToDictionary(sort => sort.id);
        var place = new SkyPlace(sorts, _ => 12);
        var random = new Random(6);
        int storms = 0;
        for (int play = 0; play < 300; play++)
        {
            var held = new List<HeldSky>();
            place.Extend(held, 0, "Clear", 14 * Day, random.NextDouble);
            Assert.DoesNotContain(held, sky => sky.id == "Storm" && sky.begins < 8 * Day);
            storms += held.Count(sky => sky.id == "Storm");
            Assert.Equal(-1, place.LetGo(held));
        }
        Assert.True(storms > 50);
        // A colony that has only just been told it may have them chooses again what was chosen without them.
        Assert.False(place.SameChoice(new HeldSky { id = "Clear", degrees = 12, chosenFor = 7 * Day, begins = 9 * Day }, 12));
    }

    /// <summary>The game ends a weather by a temperature up to a second old, at the tick it finds it. What was held for that moment is still the choice it would make: round
    /// freezing, where rain, sleet and snow each stop at a figure of their own, as anywhere.</summary>
    [Fact]
    public void AFrostThatEndsTheRainIsNoSurprise()
    {
        var random = new Random(9);
        int changes = 0, surprises = 0;
        for (int play = 0; play < 3000; play++)
        {
            double mean = random.NextDouble() * 10 - 5, phase = random.NextDouble() * Day;
            var place = new SkyPlace(Sorts, tick => mean + 3.5 * Math.Sin(2 * Math.PI * (tick + phase) / Day));
            SkySort now = Sorts[place.TemperatureAt(0) >= 0 ? "Rain" : "Snow"];
            int lasts = random.Next(now.shortest, now.longest), age = 0;
            var held = new List<HeldSky>();
            place.Extend(held, place.Ends(now, 0, lasts), now.id, 4 * Day, random.NextDouble);
            double degrees;
            do
            {
                age++;
                degrees = place.TemperatureAt(age / 60 * 60);
                // Once an hour the station looks again, as it does in the game.
                if (age % Hour == 0)
                {
                    place.FollowOn(held, place.Ends(now, 0, lasts, age));
                    Assert.Equal(-1, place.LetGo(held));
                }
            }
            while (age <= (now.Bears(degrees) ? lasts : (int)(lasts * ForecastRule.CutShare)));
            held[0].begins = age;
            changes++;
            if (!place.SameChoice(held[0], degrees)) surprises++;
        }
        Assert.InRange(surprises / (double)changes, 0, 0.01);
    }

    [Fact]
    public void TheGlassSaysWhatIsComing()
    {
        Assert.Equal(ForecastRule.Glass.Fair, ForecastRule.Reads(SkyKind.Fair, SkyKind.Storm, Day));
        Assert.Equal(ForecastRule.Glass.Stormy, ForecastRule.Reads(SkyKind.Fair, SkyKind.Storm, 3 * Hour));
        Assert.Equal(ForecastRule.Glass.Changing, ForecastRule.Reads(SkyKind.Fair, SkyKind.Rain, 3 * Hour));
        Assert.Equal(ForecastRule.Glass.Changing, ForecastRule.Reads(SkyKind.Rain, SkyKind.Fair, 3 * Hour));
        Assert.Equal(ForecastRule.Glass.Fair, ForecastRule.Reads(SkyKind.Fair, SkyKind.Cloud, 3 * Hour));
    }
}
