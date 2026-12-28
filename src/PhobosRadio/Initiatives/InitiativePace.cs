using System;
using Phobos.Framework.Rules;

namespace Phobos.Framework.Initiatives;

/// <summary>
/// The pace a player chose for how busy actors are (Framework 0.820.0; slice 3 piece 2 of docs/development/world-industry-slice-3.md): the mod
/// whose choices they take registers its own setting here, as D'thorga Industry's "How busy towns are" will. With none registered, the
/// Framework's own is <see cref="InitiativePaceKind.Ordinary"/> (the owner's choice, 17 Dec 2026). It is read at each day's look, never kept.
/// </summary>
public static class InitiativePace
{
    // The registered setting, or null. Not saved: the mod that registers it does so at start-up.
    static Func<InitiativePaceKind>? chosen;

    /// <summary>Registers the setting that gives the pace. The last registered wins, and says so in the log.</summary>
    public static void Register(Func<InitiativePaceKind> pace)
    {
        if (chosen != null) Phobos.Radio.RadioMod.Logger.Warn("initiatives: a second pace was registered, and replaces the first");
        chosen = pace;
    }

    /// <summary>The pace now.</summary>
    public static InitiativePaceKind Current => chosen?.Invoke() ?? InitiativePaceKind.Ordinary;
}
