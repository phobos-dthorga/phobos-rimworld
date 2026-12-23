using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Phobos.Framework.Setup;

/// <summary>
/// A mod's first steps in a new colony (Framework 0.683.0, the welcome kit; the owner's card of 14 Dec 2026, "Add a first-steps letter";
/// docs/development/welcome-kit.md): the few things worth doing in the first days, in the colony's own words, gathered from every loaded
/// mod into one letter a while after landing (<see cref="GameComponent_PhobosFirstSteps"/>). Any mod writes one in XML, with no code.
/// Words in play never name a mod or a setting: a step speaks of the things and research it names, whose labels come from those Defs, so
/// a renamed thing never leaves the letter stale.
/// </summary>
public class PhobosFirstStepsDef : Def
{
    /// <summary>Where the mod's steps come among the others; then by load order.</summary>
    public int order;
    public List<PhobosFirstStep> steps = new();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (steps.Count == 0) yield return "has no steps";
        for (int i = 0; i < steps.Count; i++)
        {
            PhobosFirstStep step = steps[i];
            if (step.text.NullOrEmpty()) yield return "step " + (i + 1) + " has no text";
            foreach (PhobosFirstStepName name in step.names)
            {
                if (name.key.NullOrEmpty()) yield return "step " + (i + 1) + " has a name with no key";
                else if (step.text != null && !step.text.Contains("{" + name.key + "}"))
                    yield return "step " + (i + 1) + " names " + name.key + ", which its text never uses";
            }
        }
    }
}

/// <summary>One step: its text, with a named placeholder for each thing or research it names.</summary>
public class PhobosFirstStep
{
    /// <summary>In-world words, such as "Build a {STATION} where your colonists gather". Each {KEY} is filled from <see cref="names"/>.</summary>
    [MustTranslate] public string? text;
    public List<PhobosFirstStepName> names = new();

    /// <summary>
    /// Whether every Def it names is loaded. A name whose Def belongs to a mod not loaded (written with MayRequire) is empty, and the
    /// step is left out of the letter rather than shown with a hole in it.
    /// </summary>
    public bool Whole => names.All(n => n.Label() != null);

    /// <summary>The step's text with each name filled by its Def's label.</summary>
    public string Resolve() => (text ?? "").Formatted(names.Select(n => n.Label()!.Named(n.key!)).ToArray());
}

/// <summary>A placeholder in a step's text and the thing or research that fills it.</summary>
public class PhobosFirstStepName
{
    public string? key;
    public ThingDef? thing;
    public ResearchProjectDef? research;

    public string? Label() => thing?.label ?? research?.label;
}

/// <summary>
/// Sends the first-steps letter once, in a new colony only, a while after landing so it comes after the game's own first letters; an old
/// colony loaded with this version gets none. Behind <see cref="FrameworkSettings.firstStepsLetter"/>.
/// </summary>
public sealed class GameComponent_PhobosFirstSteps : GameComponent
{
    /// <summary>How long after the colony starts the letter comes: two in-game hours (agent default), after the game's own opening letters.</summary>
    const int DelayTicks = 2 * GenDate.TicksPerHour;
    const int LookEvery = 250;

    /// <summary>Waiting to be sent: set only when a new colony starts.</summary>
    bool pending;

    public GameComponent_PhobosFirstSteps(Game game)
    {
    }

    public override void ExposeData() => Scribe_Values.Look(ref pending, "PhobosFirstSteps_Pending", false);

    public override void StartedNewGame() => pending = FrameworkMod.Settings.firstStepsLetter;

    public override void GameComponentTick()
    {
        if (!pending || Find.TickManager.TicksGame % LookEvery != 0 || Find.TickManager.TicksGame < DelayTicks) return;
        pending = false;
        FirstSteps.Send();
    }
}

/// <summary>The letter's service: gathers the loaded mods' whole steps, in order, and sends them as one letter.</summary>
public static class FirstSteps
{
    /// <summary>Every step the loaded mods give whose Defs are all loaded: by each mod's order, then its load order.</summary>
    public static List<string> Lines() =>
        DefDatabase<PhobosFirstStepsDef>.AllDefsListForReading
            .OrderBy(d => d.order)
            .ThenBy(d => d.modContentPack?.loadOrder ?? int.MaxValue)
            .SelectMany(d => d.steps)
            .Where(s => s.Whole)
            .Select(s => s.Resolve())
            .ToList();

    public static void Send()
    {
        List<string> lines = Lines();
        if (lines.Count == 0) return;
        string text = "PhobosFramework_FirstStepsText".Translate() + "\n\n" + string.Join("\n\n", lines.Select(l => "- " + l));
        // Framework 0.870.0 (IG8): the game's own neutral letter in every way but one more answer, which opens the guide.
        Find.LetterStack.ReceiveLetter(new Guide.ChoiceLetter_PhobosFirstSteps
        {
            def = LetterDefOf.NeutralEvent,
            ID = Find.UniqueIDsManager.GetNextLetterID(),
            Label = "PhobosFramework_FirstStepsLabel".Translate(),
            title = "PhobosFramework_FirstStepsLabel".Translate(),
            Text = text,
        });
        if (Seen.Wants("framework.first-steps-letter"))
            Seen.Note("framework.first-steps-letter", what: lines.Count + " steps", values: new[] { new KeyValuePair<string, double>("steps", lines.Count) });
    }
}
