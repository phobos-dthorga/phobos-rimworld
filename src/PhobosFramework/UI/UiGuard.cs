using System;
using Phobos.Framework.Kit;
using UnityEngine;

namespace Phobos.Framework.Interface;

/// <summary>
/// The screen guard's first name (Framework 0.94.0). It lives in the UI kit as <see cref="KitGuard"/> since Framework 0.475.0; this name
/// forwards to it and stays until the next version that raises the first number.
/// </summary>
[System.Obsolete("Use Phobos.Framework.Kit.KitGuard, the D'thorga UI kit's name since Framework 0.475.0; this one goes at the next first-number version.")]
public static class UiGuard
{
    public const double RestSeconds = KitGuard.RestSeconds;
    public const int RemindEvery = KitGuard.RemindEvery;

    public static bool Resting(string key) => KitGuard.Resting(key);

    public static void Report(string key, Exception exception) => KitGuard.Report(key, exception);

    public static void Fallback(Rect rect) => KitGuard.Fallback(rect);

    public static string FallbackText => KitGuard.FallbackText;

    public static (int screens, int faults) Tally() => KitGuard.Tally();
}
