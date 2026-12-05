using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A figure with its unit, the unit from the language files (Radio 0.231.0, the UI kit round: the radar scope, the satellite passes and the
/// link sheet had written " m", " km", "°", " dB" and " dBm" in C#). Each pattern is read once for the language in use and filled with a
/// replace, not a Translate per figure: the link sheets draw dozens of figures every frame, and the radio's first concern is speed.
/// </summary>
public static class RadioUnits
{
    /// <summary>What each pattern is translated with, then replaced by the figure: a character no translation writes.</summary>
    const string Figure = "\u0001";

    static LoadedLanguage? readFor;
    static string metres = "", kilometres = "", degrees = "", db = "", dbm = "";

    static void Read()
    {
        if (readFor == LanguageDatabase.activeLanguage) return;
        readFor = LanguageDatabase.activeLanguage;
        metres = "PhobosRadio_UnitMetres".Translate(Figure.Named("METRES")).RawText;
        kilometres = "PhobosRadio_UnitKilometres".Translate(Figure.Named("KM")).RawText;
        degrees = "PhobosRadio_UnitDegrees".Translate(Figure.Named("DEGREES")).RawText;
        db = "PhobosRadio_UnitDb".Translate(Figure.Named("DB")).RawText;
        dbm = "PhobosRadio_UnitDbm".Translate(Figure.Named("DBM")).RawText;
    }

    /// <summary>"120 m": <paramref name="figure"/> is the number already written.</summary>
    public static string Metres(string figure)
    {
        Read();
        return metres.Replace(Figure, figure);
    }

    /// <summary>"35 km".</summary>
    public static string Kilometres(string figure)
    {
        Read();
        return kilometres.Replace(Figure, figure);
    }

    /// <summary>A distance in metres or, from a kilometre, in kilometres, both to a whole number.</summary>
    public static string Distance(double metresAway) =>
        metresAway < 1000.0 ? Metres(metresAway.ToString("0")) : Kilometres((metresAway / 1000.0).ToString("0"));

    /// <summary>"42°".</summary>
    public static string Degrees(string figure)
    {
        Read();
        return degrees.Replace(Figure, figure);
    }

    /// <summary>"+3.0 dB": a gain or loss, with its sign already in <paramref name="figure"/>.</summary>
    public static string Db(string figure)
    {
        Read();
        return db.Replace(Figure, figure);
    }

    /// <summary>"37.0 dBm": a level.</summary>
    public static string Dbm(string figure)
    {
        Read();
        return dbm.Replace(Figure, figure);
    }
}
