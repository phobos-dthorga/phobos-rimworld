using Phobos.Framework.Setup;
using UnityEngine;
using Verse;

namespace DthorgaWelcomeExample;

/// <summary>
/// The example's one setting, and where it is registered for D'thorga Framework's setup wizard. Once registered, a question Def names it
/// (Defs/Question.xml), and the wizard and the page a new colony offers both ask it; the settings window below stays the master.
/// </summary>
public sealed class WelcomeExampleMod : Mod
{
    /// <summary>The setting's name as the question's XML reads it. Never change it once published: players' answers are kept by it.</summary>
    public const string GreetingId = "welcomeExample.greeting";

    public static WelcomeExampleSettings Settings { get; private set; } = null!;

    public WelcomeExampleMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<WelcomeExampleSettings>();
        // The same label and tip as the settings window, so both say the same thing.
        SetupSettings.Tick(GreetingId, this,
            () => "DthorgaWelcomeExample_SettingGreeting".Translate(),
            () => "DthorgaWelcomeExample_SettingGreetingDesc".Translate(),
            () => Settings.greeting, value => Settings.greeting = value, byDefault: true);
    }

    public override string SettingsCategory() => Content.Name;

    public override void DoSettingsWindowContents(Rect inRect)
    {
        var list = new Listing_Standard();
        list.Begin(inRect);
        list.CheckboxLabeled("DthorgaWelcomeExample_SettingGreeting".Translate(), ref Settings.greeting,
            "DthorgaWelcomeExample_SettingGreetingDesc".Translate());
        list.End();
    }
}

/// <summary>What the player chose, kept in the mod's settings file, never in a save.</summary>
public sealed class WelcomeExampleSettings : ModSettings
{
    public bool greeting = true;

    public override void ExposeData() => Scribe_Values.Look(ref greeting, "greeting", true);
}
