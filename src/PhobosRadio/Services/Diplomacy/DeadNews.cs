using Phobos.Framework.Identity;
using Phobos.Framework.WorldMap;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What comes of word that the colony used the bodies of the dead (Radio 0.628.0; docs/development/machines-and-chemistry/works-grim-side.md, HM483): the side that learnt it
/// books it in the trust ledger, as a desecration where they were its own, and the colony's paper prints it, since it is no secret any more. Cost: nothing between tellings.
/// </summary>
[StaticConstructorOnStartup]
public static class DeadNews
{
    static DeadNews() => DeadUse.Learned += Learned;

    static void Learned(DeadUseWord word)
    {
        Trust.Book(word.Learner, TrustSide.Theirs, word.OwnDead ? TrustDeed.Desecrated : TrustDeed.HeardDesecrated, word.Dead?.Name ?? "");
        string said = (word.OwnDead ? "PhobosRadio_DeadUsedOwn" : "PhobosRadio_DeadUsedOther").Translate(word.Learner.Name.Named("FACTION")).Resolve();
        RadioLog.Add(RadioLogKind.World, said);
        Gazette.TheDead(word.Learner.Name, said);
        if (Seen.Wants("radio.dead-used", null, word.OwnDead ? "own" : "heard")) Seen.Note("radio.dead-used", null, word.Learner.Name, word.OwnDead ? "own" : "heard");
    }
}
