using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// An invitation (Radio 0.319.0; docs/development/radio-mail-answers.md, MA56): the feast letter as it was, now also to a fair, and a funeral when somebody one of ours wrote
/// to as a pen pal dies, asked by their faction's town. Answering <b>we come</b> to any of them is a promise in MA13's ledger: hopes rise at the home, and it is kept when a
/// caravan of ours is at the town from the evening before; missed, it is broken, besides the goodwill the feast letter takes already.
/// <para>Cost: nothing but at an answer and at a pen pal's death; then the ledger's own hourly look at one town's caravans.</para>
/// </summary>
public static class Invitations
{
    const string FactDay = "inviteDay";

    /// <summary>The colony says it will come: the promise is written, and read out at the home at once (the answer is written there).</summary>
    internal static void Promise(WorldAffair affair)
    {
        if (affair.home is not { HasMap: true } home || affair.town is not { Destroyed: false } town || affair.day <= 0) return;
        float days = (affair.day - Find.TickManager.TicksAbs) / (float)GenDate.TicksPerDay + 1f;
        if (days <= 0f) return;
        string what = "PhobosRadioInvite_PromiseWhat".Translate(affair.say.GetValueOrDefault("day", "").Named("DAY"), town.LabelCap.Named("TOWN")).Resolve();
        MailPromise promise = MailPromises.Make(InvitationDefOf.PhobosRadio_PromiseInvitation, home, town, what, days,
            MailFactsRule.SetLong("", FactDay, affair.day));
        MailPromises.Read(promise);
        if (Seen.Wants("radio.invitation", null, "promised")) Seen.Note("radio.invitation", null, town.LabelCap + ": " + affair.def?.defName, "promised");
    }

    /// <summary>Kept once a caravan of ours is at the town, from the evening before the day.</summary>
    public static bool Came(MailPromise promise) => promise.to is Settlement town
        && Find.TickManager.TicksAbs >= MailFactsRule.Long(promise.data, FactDay) - GenDate.TicksPerDay / 2 && JointJourneys.Visit(town) != null;

    /// <summary>A pen pal of ours at a town has died: a town of their faction asks the colony to the funeral, through the world's post.</summary>
    internal static void Funeral(Pawn dead, string name)
    {
        if (dead.Faction is not { IsPlayer: false } faction || faction.HostileTo(Faction.OfPlayer)
            || Find.Maps.FirstOrDefault(static map => map.IsPlayerHome && SatelliteMail.HasStation(map)) is not { } home) return;
        if (WorldPost.Write(InvitationDefOf.PhobosRadio_TownFuneral, home, faction, name) && Seen.Wants("radio.invitation", null, "funeral"))
            Seen.Note("radio.invitation", null, name + " of " + faction.Name, "funeral");
    }
}

/// <summary>A funeral: asked sooner than a feast, for the pen pal named in the letter.</summary>
public class WorldLetterFuneral : WorldLetterInvites
{
    protected override IntRange Ahead => new(3, 6);

    public override bool Begin(WorldAffair affair)
    {
        Say(affair, "dead", affair.say.GetValueOrDefault("word"));
        return affair.say.ContainsKey("dead") && base.Begin(affair);
    }

    protected override string Note(WorldAffair affair, string day, string time) =>
        "PhobosRadioInvite_FuneralNote".Translate(affair.say.GetValueOrDefault("dead", "").Named("DEAD"), affair.townName.Named("TOWN"), day.Named("DAY"), time.Named("TIME"),
            Def.goodwill.Named("GOODWILL")).Resolve();

    protected override string Went(Caravan caravan, WorldAffair affair) =>
        "PhobosRadioInvite_Funeral".Translate(caravan.LabelCap.Named("CARAVAN"), affair.say.GetValueOrDefault("dead", "").Named("DEAD"), affair.townName.Named("TOWN")).Resolve();

    protected override string Missed(WorldAffair affair) => "PhobosRadioInvite_FuneralMissed".Translate(affair.townName.Named("TOWN")).Resolve();
}

/// <summary>A promise to come to an invitation.</summary>
public sealed class RadioPromiseInvitation : PhobosMailPromiseWorker
{
    public override bool Kept(MailPromise promise)
    {
        bool came = Invitations.Came(promise);
        if (came && Seen.Wants("radio.invitation", null, "kept")) Seen.Note("radio.invitation", null, promise.toName, "kept");
        return came;
    }
}

[DefOf]
public static class InvitationDefOf
{
    public static WorldLetterDef PhobosRadio_TownFuneral = null!;
    public static PhobosMailPromiseDef PhobosRadio_PromiseInvitation = null!;

    static InvitationDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(InvitationDefOf));
}
