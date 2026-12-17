using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// When a vehicle lays its network pieces beneath it. Its rules moved to <see cref="UndersideRule"/> in Framework 0.776.0 (the owner's card pu-one-rule), the one
/// place for every underside rule; this class only forwards there, and goes at the next version that raises the first number.
/// </summary>
[Obsolete("Use UndersideRule; UnderlayRule only forwards to it (Framework 0.776.0).")]
public static class UnderlayRule
{
    public static bool Lays(bool spawned, bool players, bool moving) => UndersideRule.Lays(spawned, players, moving);

    public static bool ServiceTakesWater(float litres, string? litresParameter, string? scaledLitresParameter) =>
        UndersideRule.ServiceTakesWater(litres, litresParameter, scaledLitresParameter);

    public static bool Adopts(bool adoptedBefore, bool oldHiddenKind, bool cellAlreadyHeld) => UndersideRule.Adopts(adoptedBefore, oldHiddenKind, cellAlreadyHeld);
}
