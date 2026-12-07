namespace Phobos.Framework.Forecasts;

/// <summary>
/// Help a forecast has from afar (Framework 0.528.0; docs/development/radio-mail-answers.md, MA33): what it is, as the station's page names it ("the weather chart by HF from
/// Toxo"), and the skills it gives at the next change, a day, two and three ahead (<see cref="Phobos.Framework.Rules.ForecastRule.Chart"/>).
/// </summary>
public sealed record ForecastHelp(string Label, double[] Skills);
