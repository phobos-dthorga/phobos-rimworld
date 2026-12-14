using RimWorld;
using Verse;

namespace DthorgaWelcomeExample;

/// <summary>
/// The greeting: one message when a new colony begins, if the player kept it on. The game finds a GameComponent by itself; this one saves
/// nothing, so the mod is safe to take out of a save.
/// </summary>
public sealed class GameComponent_Greeting : GameComponent
{
    public GameComponent_Greeting(Game game)
    {
    }

    public override void StartedNewGame()
    {
        if (WelcomeExampleMod.Settings.greeting)
            Messages.Message("DthorgaWelcomeExample_Greeting".Translate(), MessageTypeDefOf.PositiveEvent, historical: false);
    }
}
