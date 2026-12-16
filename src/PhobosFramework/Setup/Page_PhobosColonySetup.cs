using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Setup;

/// <summary>
/// D'thorga's settings among a new colony's steps (Framework 0.682.0, the welcome kit; the owner's card of 14 Dec 2026: "a wizard of some
/// kind ... that, given a new game and its start, should guide the player through setting up their individual settings to their liking";
/// docs/development/welcome-kit.md). The game's own page, with its title and its Back and Next, so it reads as one of the game's steps
/// (agent's choice: interfaces follow the game's own patterns); inside, the same steps and questions as the main menu's setup wizard
/// (<see cref="SetupView"/>), every question at once, as when the wizard is opened from the settings. Back and Next go through its steps
/// first, then to the game's pages either side. Nothing that needs a restart is set here (<see cref="SetupSession.NoRestart"/>).
/// Presentation only: every change goes through <see cref="SetupSession"/>.
/// </summary>
public sealed class Page_PhobosColonySetup : Page
{
    readonly SetupView view;
    bool done, kept;

    public Page_PhobosColonySetup(SetupSession session) => view = new SetupView(session, forColony: true);

    public SetupSession Session => view.Session;

    public override string PageTitle => "PhobosFramework_ColonySetupTitle".Translate();

    public override void PreOpen()
    {
        base.PreOpen();
        Seen.Note("framework.colony-setup", variant: "opened");
    }

    public override void DoWindowContents(Rect rect)
    {
        DrawPageTitle(rect);
        view.Draw(GetMainRect(rect));
        DoBottomButtons(rect, "PhobosFramework_SetupNext".Translate(), "PhobosFramework_ColonySetupKeep".Translate(), Keep);
    }

    /// <summary>Next: the page's next step, or, on its last, keeps the choices and goes on to the game's next page.</summary>
    protected override void DoNext()
    {
        if (!view.OnLast)
        {
            view.Next();
            return;
        }
        // Framework 0.688.4 (owner's card bh-setup-live, "Only once the colony starts"): kept, but written only when the colony starts
        // (ColonySetup.Started); leaving the steps first puts them back.
        kept = true;
        Seen.Note("framework.colony-setup", variant: "finished");
        base.DoNext();
    }

    /// <summary>Back: the page's step before, or, on its first, the game's page before. The choices so far stay, for when the player comes back.</summary>
    protected override void DoBack()
    {
        if (!view.OnFirst)
        {
            view.Back();
            return;
        }
        base.DoBack();
    }

    /// <summary>Keep my settings: every setting goes back to what it was when the page opened, and the colony's steps go on.</summary>
    void Keep()
    {
        done = true;
        view.Session.Skip();
        Seen.Note("framework.colony-setup", variant: "kept");
        base.DoNext();
    }

    /// <summary>
    /// A page left behind (the player went back to choose another scenario, which builds the steps again, or left the colony's steps and
    /// loaded a save): its settings go back to what they were, unwritten, and nothing counts as seen.
    /// </summary>
    internal void Abandon()
    {
        if (done) return;
        done = true;
        view.Session.Discard();
    }

    /// <summary>The colony starts: choices kept with Next are written and remembered; a page never finished is left behind.</summary>
    internal void Start()
    {
        if (done) return;
        if (!kept)
        {
            Abandon();
            return;
        }
        done = true;
        view.Session.Finish();
    }
}

/// <summary>
/// Whether a new colony's steps get the page, and where (<see cref="Page_PhobosColonySetup"/>): after the storyteller, with the setting on,
/// outside the tutorial, and only when there is a question to ask. Where another mod has rebuilt the steps without the game's storyteller
/// page, nothing is added.
/// </summary>
public static class ColonySetup
{
    static Page_PhobosColonySetup? last;

    /// <summary>A new colony has started (<see cref="GameComponent_PhobosColonySetup"/>): the page's kept choices are written.</summary>
    internal static void Started()
    {
        last?.Start();
        last = null;
    }

    /// <summary>A save is loading instead: the page's choices go back, unwritten.</summary>
    internal static void Loading()
    {
        last?.Abandon();
        last = null;
    }

    /// <summary>
    /// The main menu is showing with no step open: the player backed out of the colony's steps to it (fault-read of 16 Dec 2026, G4), so the page's
    /// choices go back, unwritten, before a settings window saves them. Costs nothing while no page waits.
    /// </summary>
    internal static void BackAtMenu()
    {
        if (last == null) return;
        last.Abandon();
        last = null;
    }

    /// <summary>Puts the page into the chain of steps starting at <paramref name="first"/>, right after the storyteller's.</summary>
    public static void Insert(Page? first)
    {
        if (first == null || !FrameworkMod.Settings.offerColonySetup || TutorSystem.TutorialMode) return;
        Page? storyteller = first;
        while (storyteller != null && storyteller is not Page_SelectStoryteller) storyteller = storyteller.next;
        if (storyteller == null) return;
        // Choosing a scenario again builds the steps again: the page from before is left behind.
        last?.Abandon();
        // Its steps have no "What we found": a card or tie-in due is left for the main menu's window to show (marked seen unshown before).
        var session = new SetupSession(everything: true, noRestart: true) { CardsShown = false };
        if (!System.Linq.Enumerable.Any(session.Asked))
        {
            last = null;
            return;
        }
        var page = new Page_PhobosColonySetup(session) { prev = storyteller, next = storyteller.next };
        if (storyteller.next != null) storyteller.next.prev = page;
        storyteller.next = page;
        last = page;
    }
}

/// <summary>Adds D'thorga's settings page to a new colony's steps as the game builds them (<see cref="ColonySetup"/>). UI only: the steps
/// have no other way in, and the game builds them afresh for each new colony.</summary>
[HarmonyPatch(typeof(Scenario), nameof(Scenario.GetFirstConfigPage))]
public static class Patch_Scenario_GetFirstConfigPage
{
    public static void Postfix(Page __result) => ColonySetup.Insert(__result);
}

/// <summary>
/// The main menu's buttons are drawn only while no dialog is open, and the colony's steps are dialogs: so drawing them while a page of ours waits
/// means the player has backed out of the steps (<see cref="ColonySetup.BackAtMenu"/>, G4). The game has no event for leaving its steps; a postfix
/// that reads nothing of the menu.
/// </summary>
[HarmonyPatch(typeof(MainMenuDrawer), nameof(MainMenuDrawer.MainMenuOnGUI))]
public static class Patch_MainMenuDrawer_MainMenuOnGUI_ColonySetup
{
    public static void Postfix() => ColonySetup.BackAtMenu();
}
