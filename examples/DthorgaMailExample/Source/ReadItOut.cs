using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace DthorgaMailExample;

/// <summary>The button "Read it out", under letters that are somebody else's.</summary>
public class ReadItOut : PhobosMailButton
{
    // Not shown at all where there is nobody to read to.
    public override bool Shown(PhobosMessage message) => message.home is { HasMap: true };

    // Shown, and greyed out with the reason, where it only cannot be done now.
    public override string? Refusal(PhobosMessage message) =>
        message.home!.Map.mapPawns.FreeColonistsSpawned.Any(pawn => pawn.needs?.mood?.thoughts?.memories?.GetFirstMemoryOfDef(ExampleDefOf.DthorgaMailExample_HeardALetter) != null)
            ? "DthorgaMailExample_HeardToday".Translate().Resolve() : null;

    public override void Press(PhobosMessage message) => WorldPost.Everybody(message.home!.Map, ExampleDefOf.DthorgaMailExample_HeardALetter);
}

[DefOf]
public static class ExampleDefOf
{
    public static ThoughtDef DthorgaMailExample_HeardALetter = null!;

    static ExampleDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ExampleDefOf));
}
