using Verse;

namespace Phobos.Framework.Setup;

/// <summary>
/// Tells the new colony's setup page when its choices take effect (Framework 0.688.4, the owner's card bh-setup-live: "Only once the colony
/// starts"): written as the colony starts, put back if a save is loaded instead. The game makes every game component as a game is made, so a
/// load is caught from its start, before the save's own parts read any setting.
/// </summary>
public sealed class GameComponent_PhobosColonySetup : GameComponent
{
    public GameComponent_PhobosColonySetup(Game game)
    {
        if (Scribe.mode == LoadSaveMode.LoadingVars) ColonySetup.Loading();
    }

    public override void StartedNewGame() => ColonySetup.Started();

    public override void LoadedGame() => ColonySetup.Loading();
}
