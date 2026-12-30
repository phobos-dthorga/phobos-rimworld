namespace Phobos.Triage.Rules;

/// <summary>
/// How far the doctors may go with parts for one person, without orders (Medical 0.58.0; the owner's card of 30 Dec 2026, "One
/// ladder"). Each step includes the ones before it. Saved on the pawn by index and in the settings by name: never reorder or rename.
/// </summary>
public enum PartsStep
{
    Off,
    /// <summary>A part that is gone gets a replacement (Medical 0.40.0).</summary>
    Missing,
    /// <summary>Also a part with a lasting condition that a new part takes away: a clouded eye, a blocked heart, an old scar.</summary>
    Failing,
    /// <summary>Also a healthy natural part, or a worse artificial one, where a better part of the person's grade is in stock.</summary>
    Upgrades,
}

/// <summary>Why a part still on the body is, or is not, replaced by one from stock. The order is from the widest reason to the narrowest.</summary>
public enum BetterPartVerdict
{
    Fit,
    /// <summary>The person's step does not reach this: a failing part needs Failing, a sound one needs Upgrades.</summary>
    StepTooLow,
    /// <summary>The part offered is artificial and the person's beliefs object.</summary>
    Belief,
    /// <summary>Something else fitted on this part or under it would come out with it.</summary>
    WouldLoseFittings,
    /// <summary>The part offered is above the grade of the person's layer.</summary>
    AboveGrade,
    /// <summary>The part on the body is sound, and the part offered is below the person's grade: an upgrade waits for the right one.</summary>
    NotTheirGrade,
    /// <summary>The part offered works no better than the one on the body does now.</summary>
    NoBetter,
}

/// <summary>One part still on the body beside one part from stock, read from the game by the caller.</summary>
public readonly struct BetterPartReading
{
    public readonly PartsStep Step;
    /// <summary>The part on the body carries a lasting bad condition.</summary>
    public readonly bool Failing;
    /// <summary>The grade of the layer the person is served in.</summary>
    public readonly PartGrade LayerGrade;
    /// <summary>The grade of the part offered.</summary>
    public readonly PartGrade Grade;
    /// <summary>How well the part offered works against a natural one.</summary>
    public readonly float Efficiency;
    /// <summary>How well the part on the body works now, by the game's own figure: 1 for a sound natural part, 0.5 for a clouded eye.</summary>
    public readonly float Current;
    public readonly bool LosesFittings;
    public readonly bool BeliefObjects;

    public BetterPartReading(PartsStep step, bool failing, PartGrade layerGrade, PartGrade grade, float efficiency, float current,
        bool losesFittings = false, bool beliefObjects = false)
    {
        Step = step;
        Failing = failing;
        LayerGrade = layerGrade;
        Grade = grade;
        Efficiency = efficiency;
        Current = current;
        LosesFittings = losesFittings;
        BeliefObjects = beliefObjects;
    }
}

/// <summary>
/// The one place that says whether a part still on the body is replaced by a part from stock (Medical 0.58.0; the owner's cards of
/// 30 Dec 2026). Never above the grade of the person's layer: only a missing part takes a better one ("Better only for a missing
/// part"). A failing part takes the best part at or below that grade, so nobody waits with a clouded eye for a part that may never
/// come (the agent's choice, for the owner to revise); a sound part takes only that very grade, so nobody is operated on twice
/// on the way up (the agent's choice). Always a part that works better than the one there now.
/// </summary>
public static class BetterPartRule
{
    /// <summary>Efficiencies are authored to two places; this keeps an equal part from counting as better through float rounding.</summary>
    public const float Tolerance = 0.0001f;

    public static bool MissingWanted(PartsStep step) => step >= PartsStep.Missing;

    /// <summary>The step a part still on the body needs before the doctors may replace it.</summary>
    public static PartsStep StepNeeded(bool failing) => failing ? PartsStep.Failing : PartsStep.Upgrades;

    public static BetterPartVerdict Judge(in BetterPartReading r)
    {
        if (r.Step < StepNeeded(r.Failing)) return BetterPartVerdict.StepTooLow;
        if (r.BeliefObjects) return BetterPartVerdict.Belief;
        if (r.LosesFittings) return BetterPartVerdict.WouldLoseFittings;
        if (r.Grade > r.LayerGrade) return BetterPartVerdict.AboveGrade;
        if (!r.Failing && r.Grade != r.LayerGrade) return BetterPartVerdict.NotTheirGrade;
        if (r.Efficiency <= r.Current + Tolerance) return BetterPartVerdict.NoBetter;
        return BetterPartVerdict.Fit;
    }

    /// <summary>
    /// Whether one more patient may be given such an operation: the player's number of people waiting for or having one at once on a
    /// map (the owner's card, "A number I set, 2 to start"). Missing parts and life-saving operations are never counted.
    /// </summary>
    public static bool RoomFor(int patientsWithOne, int atOnce) => patientsWithOne < (atOnce < 1 ? 1 : atOnce);
}
