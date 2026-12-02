using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Effects;

/// <summary>
/// A part of a building that turns as it is drawn: a radar's antenna, a dish, a launcher's rails (Framework 0.416.1). Keep one for each part and ask it for the
/// angle from <c>PostDraw</c>; it moves on by the time the frame took (<see cref="TurnRule"/>), so it turns smoothly at every game speed and frame rate, and
/// stands still while the game is paused. For looks only: nothing in play reads it, and it is not saved.
/// <para>Cost: a few sums for each part drawn; nothing while it is off screen.</para>
/// </summary>
public sealed class TurningPart
{
    /// <summary>Not drawn for this long, it goes straight to where it should point: it turned while nobody looked.</summary>
    const float UnseenSeconds = 1f;
    /// <summary>How many frames it is watched moving before it is noted as seen.</summary>
    const int NoteAfterFrames = 200;

    float shown = float.NaN, largestStep, lastDrawn = float.NegativeInfinity;
    int frame = -1, movingFrames;

    /// <summary>Turns steadily. <paramref name="startsAt"/> is where it stands when first drawn.</summary>
    public float Spin(Thing on, float startsAt, float turnsPerMinute)
    {
        Start(startsAt);
        return MoveTo(on, (float)TurnRule.Spin(shown, turnsPerMinute, Seconds(out _)));
    }

    /// <summary>Stands where it stopped.</summary>
    public float Rest(float startsAt)
    {
        Start(startsAt);
        Seconds(out _);
        return shown;
    }

    /// <summary>Turns the short way toward an angle, at a pace in degrees a game tick, faster as the game runs faster and never too fast to follow by eye.</summary>
    public float Follow(Thing on, float wanted, float degreesPerTick)
    {
        Start(wanted);
        double seconds = Seconds(out bool unseen);
        if (unseen) return shown = Mathf.Repeat(wanted, 360f);
        if (seconds <= 0 || Mathf.Approximately(Mathf.DeltaAngle(shown, wanted), 0f)) return shown;
        return MoveTo(on, (float)TurnRule.Toward(shown, wanted, degreesPerTick * GenTicks.TicksPerRealSecond * Math.Max(1f, Find.TickManager.TickRateMultiplier), seconds));
    }

    void Start(float angle)
    {
        if (float.IsNaN(shown)) shown = Mathf.Repeat(angle, 360f);
    }

    /// <summary>How long this frame counts for: once a frame, however often the part is drawn in it.</summary>
    double Seconds(out bool unseen)
    {
        unseen = false;
        if (frame == Time.frameCount) return 0;
        frame = Time.frameCount;
        unseen = RealTime.LastRealTime - lastDrawn > UnseenSeconds;
        lastDrawn = RealTime.LastRealTime;
        return TurnRule.FrameSeconds(Time.deltaTime, Find.TickManager.Paused);
    }

    float MoveTo(Thing on, float angle)
    {
        float step = Mathf.Abs(Mathf.DeltaAngle(shown, angle));
        shown = angle;
        if (step <= 0f || movingFrames >= NoteAfterFrames) return shown;
        largestStep = Mathf.Max(largestStep, step);
        if (++movingFrames == NoteAfterFrames && Seen.Wants("framework.turning-part", on))
            Seen.Note("framework.turning-part", on, null, null, new[] { new KeyValuePair<string, double>("largestStepDegrees", largestStep) });
        return shown;
    }
}
