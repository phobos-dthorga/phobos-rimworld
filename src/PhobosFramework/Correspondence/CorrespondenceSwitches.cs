using Phobos.Framework.Interface;
using Verse;

namespace Phobos.Framework.Correspondence;

/// <summary>
/// The switches in the settings for the kinds of writing people take up by themselves (Framework 0.469.0; docs/development/radio-care-mail.md, CL10), made from their Defs: a kind another
/// mod adds gets its own with no code. They are the Framework's, and shown on its own page unless a mod that carries the mail shows them beside its other mail settings.
/// </summary>
public static class CorrespondenceSwitches
{
    /// <summary>Set from a Mod's constructor by one that calls <see cref="Draw"/> on a page of its own, which also writes the Framework's settings (<see cref="SettingsBook.AlsoWrites"/>).</summary>
    public static bool ShownElsewhere { get; set; }

    public static void Draw(SettingsList list)
    {
        foreach (PhobosCorrespondenceDef def in Correspondences.ByThemselves)
        {
            bool on = def.On;
            if (list.Check(def.switchLabel, ref on, def.onAtFirst, def.switchTip)) def.On = on;
        }
    }
}
