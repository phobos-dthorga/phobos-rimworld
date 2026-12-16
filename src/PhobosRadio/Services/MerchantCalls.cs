using System.Linq;
using Phobos.Framework.Trade;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What the radio adds to the letter that introduces our merchants (Radio 0.503.0; docs/development/trade-stock.md, "Introductions", the owner's
/// card of 16 Dec 2026, "Request by radio"): a faction at peace with the colony, not only an ally, can be asked by radio for a merchant that
/// allows it (<see cref="RadioDiplomacy.AskedAtPeace"/>). Said only when one of the merchants introduced allows it.
/// </summary>
[StaticConstructorOnStartup]
public static class MerchantCalls
{
    static MerchantCalls() =>
        MerchantIntroductions.ExtraLines.Add(static kinds =>
            kinds.Any(RadioDiplomacy.AskedAtPeace) ? "PhobosRadioMerchants_AskByRadio".Translate().Resolve() : null);
}
