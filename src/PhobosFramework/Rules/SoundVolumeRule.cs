using System;

namespace Phobos.Framework.Rules;

/// <summary>The arithmetic of the one volume setting every D'thorga sound answers to (docs/development/sound-generation.md), game-free.
/// A sound's authored volume is set against the game's own sounds; the setting scales it, and never past <see cref="MaxFactor"/>.</summary>
public static class SoundVolumeRule
{
    /// <summary>The most the setting may raise our sounds above their authored level (agent choice: twice as loud, about 6 dB, for players who
    /// want them plainer; raised from half as loud again in Framework 0.108.1, after the owner found the vehicles too quiet against the game's
    /// mix on 13 Nov 2026. The game's own sliders still apply on top).</summary>
    public const float MaxFactor = 2f;

    /// <summary>The setting's value kept in range: none to <see cref="MaxFactor"/>.</summary>
    public static float Clamp(float factor) => float.IsNaN(factor) ? 1f : Math.Clamp(factor, 0f, MaxFactor);

    /// <summary>The steps the slider moves in: a twentieth, so its label always reads a round figure.</summary>
    public const float Step = 0.05f;
    /// <summary>The round figures offered as buttons under it.</summary>
    public static readonly float[] Figures = { 0f, 0.5f, 1f, 1.5f, MaxFactor };

    /// <summary>A dragged value at the nearest <see cref="Step"/>.</summary>
    public static float Snap(float factor) => Clamp(MathF.Round(factor / Step) * Step);

    /// <summary>An authored volume scaled by the setting.</summary>
    public static float Scale(float authored, float factor) => authored * Clamp(factor);

    /// <summary>The setting as a whole percentage, for its label.</summary>
    public static int Percent(float factor) => (int)MathF.Round(Clamp(factor) * 100f);
}
