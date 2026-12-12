using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Bills;
using Phobos.Framework.Buildings;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

// More printing (Radio 0.406.0; docs/development/colony-gazette.md, GZ19, GZ20, GZ25, "More printing: what was checked and the owner's answers"): a stencil
// typed at the desk, the stencil duplicator printing from it, and the rotary press printing the newest issue. Both printers are the game's own bills; the
// bill's count is copies, and a batch takes the paper and ink its copies need (GazetteRule's figures).

/// <summary>
/// A stencil (GZ19, GZ25): a waxed sheet the editor has typed one issue onto, for the stencil duplicator. It carries its issue as a copy does, so it prints the
/// same issue after the Ledger has let it go. Stencils of one issue stack; one prints a batch and is used up.
/// </summary>
public class GazetteStencil : ThingWithComps
{
    string issueLine = "", paper = "";
    int number;

    public int Number => number;

    public string Paper => paper;

    public GazetteIssue? Issue => GazetteIssue.Parse(issueLine);

    /// <summary>Old once two newer issues are out, as a copy is (GZ13): the duplicator's bills leave it, by the game's own special filter.</summary>
    public bool Old => Gazette.IsOld(number);

    public static GazetteStencil Make(GazetteIssue issue, string paper)
    {
        var stencil = (GazetteStencil)ThingMaker.MakeThing(GazetteDefOf.PhobosRadio_Stencil);
        stencil.issueLine = issue.ToLine();
        stencil.number = issue.number;
        stencil.paper = paper;
        return stencil;
    }

    public override string LabelNoCount => "PhobosGazette_StencilLabel".Translate(base.LabelNoCount.Named("LABEL"), number.Named("NUMBER")).Resolve();

    public override bool CanStackWith(Thing other) => base.CanStackWith(other) && other is GazetteStencil stencil && stencil.number == number && stencil.paper == paper;

    /// <summary>A stencil taken off a stack keeps its issue.</summary>
    public override Thing SplitOff(int count)
    {
        Thing piece = base.SplitOff(count);
        if (piece != this && piece is GazetteStencil stencil)
        {
            stencil.issueLine = issueLine;
            stencil.number = number;
            stencil.paper = paper;
        }
        return piece;
    }

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        string own = (Old ? "PhobosGazette_StencilOld" : "PhobosGazette_StencilOf").Translate(paper.Named("PAPER"), number.Named("NUMBER")).Resolve();
        return text.NullOrEmpty() ? own : text + "\n" + own;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref issueLine, "PhobosGazetteIssue", "");
        Scribe_Values.Look(ref paper, "PhobosGazettePaper", "");
        Scribe_Values.Look(ref number, "PhobosGazetteNumber", 0);
    }
}

/// <summary>Stencils of an issue two newer ones have passed (GZ13): the duplicator's bills leave them, so its copies are of fresh news unless the player
/// says otherwise. Cost: one integer comparison a stencil asked about.</summary>
public class SpecialThingFilterWorker_GazetteStencilOld : SpecialThingFilterWorker
{
    public override bool Matches(Thing t) => t is GazetteStencil { Old: true };

    public override bool CanEverMatch(ThingDef def) => typeof(GazetteStencil).IsAssignableFrom(def.thingClass);
}

/// <summary>
/// Typing a stencil at the desk (GZ19; the owner's card of 12 Dec 2026, "Stencil typed at desk"): when an issue is due it is written here, onto the stencil,
/// as the other typing bills write it; otherwise the stencil is of the newest issue. Its bill waits only for there to be an issue to type.
/// </summary>
public class RecipeWorker_PhobosTypeStencil : RecipeWorker_PhobosNoted
{
    public override void Notify_IterationCompleted(Pawn billDoer, List<Thing> ingredients)
    {
        base.Notify_IterationCompleted(billDoer, ingredients);
        if (billDoer.MapHeld is not { } map) return;
        bool wrote = Gazette.Due;
        if ((wrote ? Gazette.Write(billDoer) : Gazette.Newest) is not { } issue) return;
        GazetteStencil stencil = GazetteStencil.Make(issue, Gazette.Name);
        GenPlace.TryPlaceThing(stencil, billDoer.PositionHeld, map, ThingPlaceMode.Near);
        Messages.Message((wrote ? "PhobosGazette_StencilTypedNew" : "PhobosGazette_StencilTyped").Translate(billDoer.LabelShort.Named("PAWN"),
            issue.number.Named("NUMBER"), Gazette.Name.Named("PAPER")).Resolve(), stencil, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.gazette-stencil", stencil, wrote ? "written" : "newest"))
            Seen.Note("radio.gazette-stencil", stencil, "No. " + issue.number, wrote ? "written" : "newest");
        if (wrote) RecipeWorker_PhobosTypeIssue.Written();
    }
}

/// <summary>On a printing bill: the most copies a batch prints there (GZ19: 25 at the duplicator; GZ20: 200 at the press).</summary>
public class GazettePrintExtension : DefModExtension
{
    public int most = GazetteRule.DuplicatorBatch;
}

/// <summary>
/// A printing bill (GZ19, GZ20; the owner's card of 12 Dec 2026, "the bill sets it, capped"). The bill's count is copies: a batch is what it still wants, up to
/// the machine's most, and its newsprint and ink follow from that (the game asks this worker for each count). When the batch is done its copies are laid
/// down, as many as the paper and ink brought allow, of the stencil's issue, or with no stencil the newest, and the bill's count goes down by all of them.
/// </summary>
public class RecipeWorker_PhobosPrint : RecipeWorker_PhobosNoted
{
    int Most => recipe.GetModExtension<GazettePrintExtension>()?.most ?? GazetteRule.DuplicatorBatch;

    /// <summary>The copies a batch of this bill prints.</summary>
    public int Batch(Bill? bill) => bill is Bill_Production production
        ? GazetteRule.Batch(production.repeatCount, production.repeatMode != BillRepeatModeDefOf.RepeatCount, Most)
        : Most;

    public override float GetIngredientCount(IngredientCount ing, Bill bill)
    {
        if (ing.filter.Allows(GazetteDefOf.PhobosRadio_Newsprint)) return GazetteRule.NewsprintFor(Batch(bill));
        if (ing.filter.Allows(GazetteDefOf.PhobosRadio_PrintingInk)) return GazetteRule.InkFor(Batch(bill));
        return base.GetIngredientCount(ing, bill);
    }

    public override void Notify_IterationCompleted(Pawn billDoer, List<Thing> ingredients)
    {
        // The bill's own count has gone down by one already; its batch is read as the game left it, so add that one back.
        Bill_Production? bill = billDoer.CurJob?.bill as Bill_Production;
        bool counted = bill != null && bill.repeatMode == BillRepeatModeDefOf.RepeatCount;
        int asked = bill == null ? Most : counted ? GazetteRule.Batch(bill.repeatCount + 1, false, Most) : Most;
        base.Notify_IterationCompleted(billDoer, ingredients);
        if (billDoer.MapHeld is not { } map) return;
        int newsprint = ingredients.Where(static t => t.def == GazetteDefOf.PhobosRadio_Newsprint).Sum(static t => t.stackCount);
        int ink = ingredients.Where(static t => t.def == GazetteDefOf.PhobosRadio_PrintingInk).Sum(static t => t.stackCount);
        GazetteStencil? stencil = ingredients.OfType<GazetteStencil>().FirstOrDefault();
        GazetteIssue? issue = stencil != null ? stencil.Issue : Gazette.Newest;
        string paper = stencil?.Paper is { Length: > 0 } named ? named : Gazette.Name;
        int printed = GazetteRule.Printed(newsprint, ink, asked, Most);
        if (issue == null || printed <= 0)
        {
            Messages.Message("PhobosGazette_PrintNothing".Translate(), billDoer, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        GazetteCopy? first = GazetteCopy.Lay(issue, paper, printed, billDoer.PositionHeld, map);
        if (counted && bill!.repeatCount > 0)
        {
            bill.repeatCount = System.Math.Max(0, bill.repeatCount - (printed - 1));
            if (bill.repeatCount == 0)
                Messages.Message("MessageBillComplete".Translate(bill.LabelCap), (Thing)bill.billStack.billGiver, MessageTypeDefOf.TaskCompletion);
        }
        Messages.Message("PhobosGazette_Printed".Translate(billDoer.LabelShort.Named("PAWN"), printed.Named("COPIES"), issue.number.Named("NUMBER"), paper.Named("PAPER"))
            .Resolve(), first, MessageTypeDefOf.TaskCompletion, historical: false);
        string variant = recipe.defName;
        if (Seen.Wants("radio.gazette-printed", first, variant))
            Seen.Note("radio.gazette-printed", first, "No. " + issue.number + ", " + printed + " copies", variant,
                new[] { new KeyValuePair<string, double>("copies", printed) });
    }
}

/// <summary>On a printer: whether its bills need a room around it (GZ20, the press) and whether it prints from stencils (GZ19, the duplicator).</summary>
public class CompProperties_PhobosGazettePrinter : CompProperties
{
    public bool needsRoom;
    public bool stencils;

    public CompProperties_PhobosGazettePrinter() => compClass = typeof(CompPhobosGazettePrinter);
}

/// <summary>
/// A printer's bills wait for what it needs (GZ19, GZ20): an issue to print, unless it prints from stencils and stencils are on (then the stencil is the
/// bill's own ingredient); and, for the press, a room, never the open sky. Its inspect text names the one thing it waits for.
/// <para>Cost: the answer is kept for a second of game time; the room is the game's own, kept for the cell.</para>
/// </summary>
public class CompPhobosGazettePrinter : ThingComp, IPhobosBillGate
{
    const int KeptTicks = 60;
    int keptUntil = -1;
    string? waits;

    CompProperties_PhobosGazettePrinter Props => (CompProperties_PhobosGazettePrinter)props;

    public bool AllowsBills => Waits() == null;

    /// <summary>What its bills wait for, in words, or null when they may be worked.</summary>
    string? Waits()
    {
        int now = Find.TickManager.TicksGame;
        if (now < keptUntil) return waits;
        keptUntil = now + KeptTicks;
        waits = null;
        if (!(Props.stencils && GazettePrinting.StencilsOn) && Gazette.NewestNumber <= 0) waits = "PhobosGazette_PrinterNoIssue".Translate().Resolve();
        else if (Props.needsRoom && parent.Spawned && parent.GetRoom() is not { PsychologicallyOutdoors: false })
            waits = "PhobosGazette_PrinterNeedsRoom".Translate().Resolve();
        return waits;
    }

    public override string CompInspectStringExtra() => Waits() ?? (Props.stencils && GazettePrinting.StencilsOn
        ? "PhobosGazette_PrinterStencils".Translate().Resolve()
        : "PhobosGazette_PrinterNewest".Translate(Gazette.NewestNumber.Named("NUMBER")).Resolve());
}

/// <summary>Content kept in one place for the printers.</summary>
public static class GazettePrinting
{
    /// <summary>Whether the duplicator prints from typed stencils (GZ19): the setting as it was at start-up, since the Defs follow it then.</summary>
    public static bool StencilsOn { get; internal set; } = true;
}

/// <summary>
/// The stencil setting (GZ19; the owner's word: an option for players who wish to disable the step), applied once at start-up: with it off the duplicator's
/// bill takes no stencil, and the bills that make and type stencils are taken off their tables. The game has no hook that hides a recipe by a setting (a
/// recipe's availability reads research and memes only), so the Defs are changed here, and a change in the settings takes effect after a restart.
/// </summary>
[StaticConstructorOnStartup]
public static class GazetteStencilSetting
{
    static readonly AccessTools.FieldRef<ThingDef, List<RecipeDef>?> AllRecipesCached = AccessTools.FieldRefAccess<ThingDef, List<RecipeDef>?>("allRecipesCached");

    static GazetteStencilSetting()
    {
        GazettePrinting.StencilsOn = RadioMod.Settings.gazetteStencils;
        if (GazettePrinting.StencilsOn) return;
        ThingDef stencil = GazetteDefOf.PhobosRadio_Stencil;
        var gone = new HashSet<RecipeDef>();
        foreach (RecipeDef recipe in DefDatabase<RecipeDef>.AllDefsListForReading)
        {
            if (recipe.Worker is RecipeWorker_PhobosPrint) recipe.ingredients.RemoveAll(ing => ing.filter.Allows(stencil));
            if (recipe.Worker is RecipeWorker_PhobosTypeStencil || recipe.products.Any(p => p.thingDef == GazetteDefOf.PhobosRadio_StencilSheet)) gone.Add(recipe);
        }
        foreach (RecipeDef recipe in gone) recipe.recipeUsers?.Clear();
        // Every table's list of recipes is made once and kept: let each be made again without the ones gone.
        foreach (ThingDef table in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            table.recipes?.RemoveAll(gone.Contains);
            AllRecipesCached(table) = null;
        }
    }
}
