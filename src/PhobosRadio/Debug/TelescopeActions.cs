using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio.Debug;

/// <summary>For testing the huge telescopes: buttons on a telescope itself while the game's dev buttons are shown. Each changes the colony.</summary>
internal static class TelescopeActions
{
    public static IEnumerable<Gizmo> Gizmos(ITelescope telescope)
    {
        yield return Make("DEV: Fill tapes...", () => Menu(new[] { 1, 5, 12 }.Select(count => (count + " tapes", (System.Action)(() =>
            Messages.Message("DEV: " + Telescopes.Fill(telescope, count) + " tapes filled.", MessageTypeDefOf.SilentInput, false))))));
        yield return Make("DEV: Work out all tapes", () =>
        {
            if ((telescope.TelescopeMap ?? Find.AnyPlayerHomeMap)?.mapPawns.FreeColonistsSpawned.FirstOrDefault() is { } reader) Telescopes.WorkOutAll(reader);
        });
        if (telescope.TelescopeMap is { } map)
            yield return Make("DEV: Rock...", () => Menu(new (string, System.Action)[]
            {
                ("A rock is seen coming", () => Say(SkyRocks.Hold(map, DefDatabase<IncidentDef>.GetNamed("MeteoriteImpact"), telescope))),
                ("Every rock lands now", SkyRocks.LandNow),
            }));
        yield return Make("DEV: Odd signal...", () => Menu(new (string, System.Action)[]
        {
            ("Next step", () => OddSignal.Force(OddStage.Heard, false)),
            ("Friendly visitors now", () => OddSignal.Force(OddStage.Answered, true)),
            ("Hostile visitors now", () => OddSignal.Force(OddStage.Answered, false)),
        }));
        yield return Make("DEV: Other mods...", () => Menu(new (string, System.Action)[]
        {
            ("An old beacon leads to ruins", () => Say((telescope.TelescopeMap ?? Find.AnyPlayerHomeMap)?.mapPawns.FreeColonistsSpawned.FirstOrDefault() is { } reader
                && TelescopeRuins.Hear(telescope.TelescopeLabel, reader) ? null : "No Real Ruins, or it is busy with one or knows of too few.")),
            ("Every achievement", () => { foreach (string feat in TelescopeTales.Feats) TelescopeTales.Feat(feat); }),
            ("A day's gravdata and radar", () => { for (int hour = 0; hour < GenDate.HoursPerDay; hour++) TelescopeGravships.Hourly(); }),
        }));
        yield return Make("DEV: Somebody asks for hours", () => Say(TelescopeGuests.Ask() ? null : "Nobody friendly asks, or no telescope is free."));
    }

    static Command_Action Make(string label, System.Action action) => new() { defaultLabel = label, action = action };

    static void Menu(IEnumerable<(string Label, System.Action Action)> choices) =>
        Find.WindowStack.Add(new FloatMenu(choices.Select(choice => new FloatMenuOption(choice.Label, choice.Action)).ToList()));

    static void Say(string? what)
    {
        if (what != null) Messages.Message("DEV: " + what, MessageTypeDefOf.RejectInput, false);
    }
}
