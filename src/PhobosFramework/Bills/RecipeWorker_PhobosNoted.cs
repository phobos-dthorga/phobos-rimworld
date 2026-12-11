using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Framework.Bills;

/// <summary>
/// A recipe that notes, for the test list, that a colonist finished it (Framework 0.619.0; the paper chain's bills, docs/development/colony-gazette.md). The note's
/// case is the recipe's defName, so config/test-evidence.json maps each recipe to its row. Otherwise the game's own recipe worker.
/// </summary>
public class RecipeWorker_PhobosNoted : RecipeWorker
{
    public override void Notify_IterationCompleted(Pawn billDoer, List<Thing> ingredients)
    {
        base.Notify_IterationCompleted(billDoer, ingredients);
        if (Seen.Wants("framework.bill-made", billDoer, recipe.defName)) Seen.Note("framework.bill-made", billDoer, recipe.label, recipe.defName);
    }
}
