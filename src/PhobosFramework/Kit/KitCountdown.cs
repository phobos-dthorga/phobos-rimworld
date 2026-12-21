using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// Time to a moment, and what holds it (LC35 in docs/development/launch-control.md, Framework 0.843.0). It counts the game's own ticks, so it
/// stands still while the game is paused, and speaks in the game's own words for a stretch of time. The sums are <see cref="CountdownRule"/>'s.
/// Presentation only: whoever owns the moment decides what happens at it. On trial until launch control uses it.
/// </summary>
/// <param name="TargetTick">The moment, in the game's ticks.</param>
/// <param name="HoldReason">What holds it, in a word or two ("lightning"); null while nothing does.</param>
/// <param name="HoldSinceTick">When the hold began, for the tooltip; below 0 when not known.</param>
/// <param name="HoldUntilTick">When the hold has lasted as long as it may; below 0 for a hold with no limit.</param>
/// <param name="PastLimit">What to say once it has, in the caller's words ("given up"); null for the kit's own.</param>
public readonly record struct KitCountdown(int TargetTick, string? HoldReason = null, int HoldSinceTick = -1, int HoldUntilTick = -1, string? PastLimit = null)
{
    /// <summary>How tall the large form is.</summary>
    public const float LargeHeight = 32f;
    /// <summary>How tall the line form is.</summary>
    public const float LineHeight = 18f;

    /// <summary>The game's tick now; 0 at the main menu, where no game runs.</summary>
    public static int NowTick => Current.Game?.tickManager?.TicksGame ?? 0;

    /// <summary>What it says now: "in 3 hours", "now", "holding: lightning, 5 hours left to go", or what follows a hold past its limit.</summary>
    public static string Words(KitCountdown countdown)
    {
        int now = NowTick;
        switch (countdown.StateAt(now))
        {
            case CountdownState.ToCome:
                return "PhobosKit_CountdownIn".Translate(CountdownRule.Left(now, countdown.TargetTick).ToStringTicksToPeriod().Named("TIME"));
            case CountdownState.Now:
                return "PhobosKit_CountdownNow".Translate();
            case CountdownState.PastLimit:
                return countdown.PastLimit ?? "PhobosKit_CountdownPastLimit".Translate();
            default:
                string reason = countdown.HoldReason!;
                int left = CountdownRule.LimitLeft(now, countdown.HoldUntilTick);
                return left < 0
                    ? "PhobosKit_CountdownHolding".Translate(reason.Named("REASON"))
                    : "PhobosKit_CountdownHoldingLimit".Translate(reason.Named("REASON"), left.ToStringTicksToPeriod().Named("TIME"));
        }
    }

    /// <summary>The colour it is drawn in: white to come, good now, caution while held, bad past the limit.</summary>
    public static Color ColourOf(KitCountdown countdown) => countdown.StateAt(NowTick) switch
    {
        CountdownState.Now => KitColours.Good,
        CountdownState.Holding => KitColours.Caution,
        CountdownState.PastLimit => KitColours.Bad,
        _ => Color.white,
    };

    /// <summary>Draws it across <paramref name="rect"/>: <paramref name="large"/> for the head of a board, else one small line, as at a tile's foot.</summary>
    public static void Draw(Rect rect, KitCountdown countdown, bool large = false)
    {
        string words = Words(countdown);
        using (new TextBlock(large ? GameFont.Medium : GameFont.Tiny, TextAnchor.MiddleLeft, ColourOf(countdown)))
            Widgets.Label(rect, words.Truncate(rect.width));
        int held = countdown.HoldReason == null ? -1 : CountdownRule.Held(NowTick, countdown.HoldSinceTick);
        TooltipHandler.TipRegion(rect, held < 0 ? words : words + "\n" + "PhobosKit_CountdownHeldFor".Translate(held.ToStringTicksToPeriod().Named("TIME")));
    }

    CountdownState StateAt(int now) => CountdownRule.State(now, TargetTick, HoldReason != null, HoldUntilTick);
}
