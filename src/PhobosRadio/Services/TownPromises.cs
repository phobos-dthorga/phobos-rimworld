using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A town's own promise to the colony (Radio 0.272.0; docs/development/radio-mail-answers.md, MA13's other half): when the colony keeps its promise of goods to a town it is
/// familiar with, the town writes to thank it and promises silver in return, in D'thorga Framework's ledger like the colony's own. It comes by drop pod on a day of its choosing
/// before the promise's day; a town that falls, turns hostile or stops talking breaks it, and now and then one simply cannot. Kept, the colony is glad and the tie grows; broken,
/// the colony is let down and the tie falls a stage, as for the colony's own promises.
/// <para>Cost: one pass over the open promises once a game day, a handful at most.</para>
/// </summary>
public static class TownPromises
{
    /// <summary>The silver a town promises in return, its days, the least stage it promises from, and how often one falls through [A].</summary>
    public const int ReturnSilver = 100;
    public const float ReturnDays = 10f, FallsThrough = 0.1f;
    public const int FromStage = TownPost.NewsFrom;
    /// <summary>The promise's data: when it comes, and whether it will not.</summary>
    const string FactComes = "comes", FactFails = "fails";

    /// <summary>When a town's promise comes, in ticks since the year nought (too large for a whole number); nought where it was not written.</summary>
    static long ComesAt(MailPromise promise) =>
        MailFactsRule.Get(promise.data, FactComes).FirstOrDefault() is { } text && long.TryParse(text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long at) ? at : 0L;

    /// <summary>The colony has kept its promise of goods to a town: a familiar town that talks writes, and promises silver in return.</summary>
    internal static void InReturn(MailPromise kept, Settlement town)
    {
        if (kept.from is not MapParent { HasMap: true } home || town.Faction is not { IsPlayer: false } faction || faction.HostileTo(Faction.OfPlayer) || !FactionDoctors.Talks(faction)
            || TownPost.Stage(town) < FromStage) return;
        long comes = Find.TickManager.TicksAbs + (long)(Rand.Range(2f, ReturnDays - 1f) * GenDate.TicksPerDay);
        string data = MailFactsRule.Set("", FactComes, new[] { comes.ToString(System.Globalization.CultureInfo.InvariantCulture) });
        if (Rand.Chance(FallsThrough)) data = MailFactsRule.Set(data, FactFails, new[] { "yes" });
        string what = "PhobosRadioPromise_Goods".Translate(ReturnSilver.Named("COUNT"), ThingDefOf.Silver.label.Named("THING")).Resolve();
        MailPromise back = MailPromises.Make(RadioPromiseDefOf.PhobosRadio_PromiseFromTown, town, home, what, ReturnDays, data);
        var letter = new PhobosMessage(RadioMailDefOf.PhobosRadio_Letter, MailGrade.Routine, "PhobosRadioTownPromise_Subject".Translate(town.LabelCap.Named("TOWN")).Resolve(),
            "PhobosRadioTownPromise_Words".Translate(kept.what.Named("GOT"), what.Named("WHAT"), ((int)ReturnDays).Named("DAYS")).Resolve()) { signed = town.LabelCap }.From(town).To(home);
        PhobosMail.Deliver(letter);
        back.letter = letter.id;
        MailPromises.Read(back);
        if (Seen.Wants("radio.town-promise", null, "made")) Seen.Note("radio.town-promise", null, town.LabelCap + ": " + what, "made");
    }

    /// <summary>Once a game day: a town's promise whose day has come is kept by a drop pod of silver, unless the town cannot. Past its day, the ledger breaks it.</summary>
    internal static void Daily()
    {
        long now = Find.TickManager.TicksAbs;
        foreach (MailPromise promise in MailPromises.All.ToList())
        {
            if (!promise.Open || promise.def != RadioPromiseDefOf.PhobosRadio_PromiseFromTown) continue;
            if (promise.from is not Settlement { Destroyed: false, Faction: { IsPlayer: false } faction } town || faction.HostileTo(Faction.OfPlayer) || !FactionDoctors.Talks(faction)) continue;
            if (MailFactsRule.Get(promise.data, FactFails).Count > 0 || now < ComesAt(promise)) continue;
            if (promise.to is not MapParent { HasMap: true } home) continue;
            Thing? silver = WorldPost.Bring(home.Map, ThingDefOf.Silver, ReturnSilver);
            if (promise.letter > 0 && PhobosMail.WithId(promise.letter) is { } letter)
                PhobosMail.AddResult(letter, new MailResult(RadioResultDefOf.PhobosRadioResult_Came, ReturnSilver, WorldPost.Amount(ThingDefOf.Silver, ReturnSilver), home, ReturnSilver));
            MailPromises.Keep(promise);
            if (Seen.Wants("radio.town-promise", silver, "kept")) Seen.Note("radio.town-promise", silver, town.LabelCap, "kept");
        }
    }
}
