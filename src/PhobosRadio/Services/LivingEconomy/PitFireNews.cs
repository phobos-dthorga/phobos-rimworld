namespace Phobos.Radio.Services;

/// <summary>News of a fire in a pit of the colony's (Radio 0.620.0; docs/development/world/open-cut.md, HM391): the one call D'thorga Industry makes as one starts. Everybody hears of it.</summary>
public static class PitFireNews
{
    /// <summary>Tells it in the radio log and the colony's paper: the whole sentence, in the game's words.</summary>
    public static void Tell(string pit, string sentence)
    {
        RadioLog.Add(RadioLogKind.World, sentence);
        Gazette.Pit(pit, sentence);
    }
}
