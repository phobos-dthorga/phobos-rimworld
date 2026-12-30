using Phobos.Triage.Rules;
using Xunit;

namespace Phobos.Triage.Rules.Tests;

public class AuthorityRuleTests
{
    [Fact]
    public void EachLevelAllowsExactlyItsClasses()
    {
        Assert.False(AuthorityRule.Allows(TriageAuthority.None, ConditionClass.Lethal));
        Assert.True(AuthorityRule.Allows(TriageAuthority.LifeSaving, ConditionClass.Lethal));
        Assert.False(AuthorityRule.Allows(TriageAuthority.LifeSaving, ConditionClass.Crippling));
        Assert.True(AuthorityRule.Allows(TriageAuthority.LifeSavingAndCrippling, ConditionClass.Crippling));
        Assert.False(AuthorityRule.Allows(TriageAuthority.LifeSavingAndCrippling, ConditionClass.Other));
        Assert.True(AuthorityRule.Allows(TriageAuthority.AnyRepair, ConditionClass.Other));
    }
}

public class ConditionClassRuleTests
{
    static readonly ClassThresholds T = new(0.3f, 0.5f, -0.5f);

    static ConditionReading Reading(bool threatening = false, float mtb = -1f, float lethal = -1f, float severity = 0.5f, float perDay = 0f,
        bool isBad = true, bool clears = false, float vitalOffset = 0f, float vitalLevel = 1f, float cap = 1f, float capOffset = 0f, float partEff = 0f) =>
        new(threatening, mtb, lethal, severity, perDay, isBad, clears, vitalOffset, vitalLevel, cap, capOffset, partEff);

    [Fact]
    public void TheGamesOwnFlagsAreLethal()
    {
        // A collapsed lung: every stage life-threatening. Burn shock, severe: a death clock.
        Assert.Equal(ConditionClass.Lethal, ConditionClassRule.Classify(Reading(threatening: true), T));
        Assert.Equal(ConditionClass.Lethal, ConditionClassRule.Classify(Reading(mtb: 4f), T));
    }

    [Fact]
    public void AClimbingSeverityTowardLethalIsLethalAFallingOneIsNot()
    {
        Assert.Equal(ConditionClass.Lethal, ConditionClassRule.Classify(Reading(lethal: 1f, perDay: 0.5f), T));
        Assert.Equal(ConditionClass.Other, ConditionClassRule.Classify(Reading(lethal: 1f, perDay: -0.5f, clears: true), T));
    }

    [Fact]
    public void ACapNeverKillsButAnOffsetAtTheFloorDoes()
    {
        // The game's anaesthetic caps consciousness at 0.01: crippling at most, never lethal.
        Assert.Equal(ConditionClass.Crippling, ConditionClassRule.Classify(Reading(isBad: false, cap: 0.01f), T));
        // Cerebral hypoxia pushing consciousness down with the patient at 0.2: lethal.
        Assert.Equal(ConditionClass.Lethal, ConditionClassRule.Classify(Reading(vitalOffset: -0.5f, vitalLevel: 0.2f), T));
        // The same offset with the patient still at 0.8: not lethal, and under the crippling line it cripples.
        Assert.Equal(ConditionClass.Crippling, ConditionClassRule.Classify(Reading(vitalOffset: -0.5f, vitalLevel: 0.8f, capOffset: -0.5f), T));
    }

    [Fact]
    public void AFractureCripplesAConcussionClears()
    {
        Assert.Equal(ConditionClass.Crippling, ConditionClassRule.Classify(Reading(partEff: -1f), T));
        Assert.Equal(ConditionClass.Other, ConditionClassRule.Classify(Reading(perDay: -0.5f, clears: true, cap: 0.3f), T));
        Assert.Equal(ConditionClass.Other, ConditionClassRule.Classify(Reading(partEff: -0.2f), T));
    }
}

public class OperationChoiceRuleTests
{
    static readonly OperationLimits Limits = new(0.05f, false, true);

    static OperationCandidate Candidate(bool research = true, bool doctor = true, float best = 0.9f, float factor = 1f, float death = 0.025f,
        bool items = true, float cost = 100f, bool care = true, bool violation = false, bool rare = false) =>
        new(research, doctor, best, factor, death, items, cost, care, violation, rare);

    [Fact]
    public void SuccessIsTheRecipeFactorTimesTheDoctorClampedAndDeathFollowsFailure()
    {
        Assert.Equal(0.9f, OperationChoiceRule.ExpectedSuccess(Candidate()), 4);
        Assert.Equal(0.98f, OperationChoiceRule.ExpectedSuccess(Candidate(best: 1.2f, factor: 1.35f)), 4);
        Assert.Equal(0.1f * 0.025f, OperationChoiceRule.DeathChance(Candidate()), 5);
    }

    [Fact]
    public void TheLikeliestToSucceedWinsThenTheCheapest()
    {
        // Thoracotomy at a factor of 1 against video-assisted surgery at 1.35 with the same doctor: the latter wins.
        var candidates = new[] { Candidate(factor: 1f, cost: 50f), Candidate(factor: 1.35f, cost: 500f) };
        Assert.Equal(1, OperationChoiceRule.Choose(candidates, Limits, out Refusal nearest));
        Assert.Equal(Refusal.None, nearest);
        // The same success: the cheaper one.
        Assert.Equal(0, OperationChoiceRule.Choose(new[] { Candidate(cost: 50f), Candidate(cost: 500f) }, Limits, out _));
    }

    static OperationCandidate Part(PartGrade grade, float efficiency, float factor = 1f, float cost = 100f, bool items = true) =>
        new(true, true, 0.9f, factor, 0.025f, items, cost, true, false, false, grade, efficiency);

    [Fact]
    public void TheGradeSetComesFirstEvenWhenABetterPartIsLikelierOrCheaper()
    {
        // The owner's example: a bionic leg and an archotech leg in stock, with "bionic or better" set.
        var legs = new[] { Part(PartGrade.Archotech, 1.5f, factor: 1.05f, cost: 50f), Part(PartGrade.Bionic, 1.25f, cost: 1000f) };
        Assert.Equal(1, OperationChoiceRule.Choose(legs, Limits, out _));
    }

    [Fact]
    public void ABetterGradeIsUsedWhenNoneOfTheGradeSetIsInStock()
    {
        var legs = new[] { Part(PartGrade.Bionic, 1.25f, items: false), Part(PartGrade.Archotech, 1.5f) };
        Assert.Equal(1, OperationChoiceRule.Choose(legs, Limits, out Refusal nearest));
        Assert.Equal(Refusal.None, nearest);
    }

    [Fact]
    public void WithinAGradeTheBestPartWinsThenTheLikeliestThenTheCheapest()
    {
        Assert.Equal(1, OperationChoiceRule.Choose(new[] { Part(PartGrade.Bionic, 1.25f, cost: 50f), Part(PartGrade.Bionic, 1.4f, cost: 900f) }, Limits, out _));
        Assert.Equal(1, OperationChoiceRule.Choose(new[] { Part(PartGrade.Bionic, 1.25f, factor: 0.9f, cost: 50f), Part(PartGrade.Bionic, 1.25f) }, Limits, out _));
        Assert.Equal(1, OperationChoiceRule.Choose(new[] { Part(PartGrade.Bionic, 1.25f, cost: 900f), Part(PartGrade.Bionic, 1.25f, cost: 50f) }, Limits, out _));
    }

    [Fact]
    public void TheNearestRefusalIsReportedAndRiskIsAgainstTheLimit()
    {
        var candidates = new[] { Candidate(research: false), Candidate(items: false), Candidate(best: -1f) };
        Assert.Equal(-1, OperationChoiceRule.Choose(candidates, Limits, out Refusal nearest));
        Assert.Equal(Refusal.Item, nearest);
        Assert.Equal(Refusal.TooRisky, OperationChoiceRule.RefusalOf(Candidate(best: 0.5f, death: 0.2f), Limits));
        Assert.Equal(Refusal.None, OperationChoiceRule.RefusalOf(Candidate(best: 0.5f, death: 0.2f), new OperationLimits(0.2f, false, true)));
        Assert.Equal(Refusal.Violation, OperationChoiceRule.RefusalOf(Candidate(violation: true), Limits));
        Assert.Equal(Refusal.RareTool, OperationChoiceRule.RefusalOf(Candidate(rare: true), new OperationLimits(0.05f, false, false)));
        Assert.Equal(Refusal.NoRecipe, OperationChoiceRule.Choose(new OperationCandidate[0], Limits, out Refusal none) < 0 ? none : Refusal.None);
    }
}

public class TriageRuleTests
{
    static readonly TriageBands B = new(6f, 24f, 0.3f);

    [Fact]
    public void DyingPatientsAreImmediateOrUrgentByTheClockOrTheVitals()
    {
        Assert.Equal(TriageCategory.Immediate, TriageRule.Categorise(new PatientReading(3f, ConditionClass.Lethal, 0.9f, true, true), B));
        Assert.Equal(TriageCategory.Urgent, TriageRule.Categorise(new PatientReading(20f, ConditionClass.Lethal, 0.9f, true, true), B));
        Assert.Equal(TriageCategory.Immediate, TriageRule.Categorise(new PatientReading(float.PositiveInfinity, ConditionClass.Lethal, 0.2f, false, false), B));
        Assert.Equal(TriageCategory.Urgent, TriageRule.Categorise(new PatientReading(float.PositiveInfinity, ConditionClass.Lethal, 0.9f, false, false), B));
    }

    [Fact]
    public void NeedingAnOperationNobodyCanDoIsExpectant()
    {
        Assert.Equal(TriageCategory.Expectant, TriageRule.Categorise(new PatientReading(3f, ConditionClass.Lethal, 0.9f, true, false), B));
        // Field care can hold it: not expectant even with no operation.
        Assert.Equal(TriageCategory.Immediate, TriageRule.Categorise(new PatientReading(3f, ConditionClass.Lethal, 0.9f, false, false), B));
    }

    [Fact]
    public void CrippledIsDelayedAndTheRestMinor()
    {
        Assert.Equal(TriageCategory.Delayed, TriageRule.Categorise(new PatientReading(float.PositiveInfinity, ConditionClass.Crippling, 1f, false, false), B));
        Assert.Equal(TriageCategory.Minor, TriageRule.Categorise(new PatientReading(float.PositiveInfinity, ConditionClass.Other, 1f, false, false), B));
    }

    [Fact]
    public void TheTagOutranksTheClockAndLessTimeScoresHigherWithinIt()
    {
        float immediateLate = TriageRule.Score(TriageCategory.Immediate, 5f, 24f);
        float immediateSoon = TriageRule.Score(TriageCategory.Immediate, 0.5f, 24f);
        float urgentSoon = TriageRule.Score(TriageCategory.Urgent, 0.1f, 24f);
        Assert.True(immediateSoon > immediateLate);
        Assert.True(immediateLate > urgentSoon);
        Assert.True(urgentSoon < 400f);
        Assert.Equal(100f, TriageRule.Score(TriageCategory.Minor, float.PositiveInfinity, 24f));
        Assert.True(TriageRule.Score(TriageCategory.Expectant, 1f, 24f) < TriageRule.Score(TriageCategory.Minor, float.PositiveInfinity, 24f));
    }

    [Fact]
    public void TheUrgencyHalvesAtTheRulesTimeScale()
    {
        Assert.Equal(300f + 99f / 2f, TriageRule.Score(TriageCategory.Urgent, 24f, 24f), 3);
        Assert.Equal(300f + 99f / 2f, TriageRule.Score(TriageCategory.Urgent, 12f, 12f), 3);
        Assert.True(TriageRule.Score(TriageCategory.Urgent, 12f, 12f) < TriageRule.Score(TriageCategory.Urgent, 12f, 24f));
    }
}

public class BetterPartRuleTests
{
    static BetterPartReading Reading(PartsStep step, bool failing, PartGrade layer, PartGrade grade, float efficiency, float current, bool loses = false, bool belief = false) =>
        new(step, failing, layer, grade, efficiency, current, loses, belief);

    [Fact]
    public void AFailingPartNeedsTheFailingStepAndASoundOneTheUpgradesStep()
    {
        Assert.Equal(BetterPartVerdict.StepTooLow, BetterPartRule.Judge(Reading(PartsStep.Missing, true, PartGrade.Bionic, PartGrade.Bionic, 1.25f, 0.5f)));
        Assert.Equal(BetterPartVerdict.Fit, BetterPartRule.Judge(Reading(PartsStep.Failing, true, PartGrade.Bionic, PartGrade.Bionic, 1.25f, 0.5f)));
        Assert.Equal(BetterPartVerdict.StepTooLow, BetterPartRule.Judge(Reading(PartsStep.Failing, false, PartGrade.Bionic, PartGrade.Bionic, 1.25f, 1f)));
        Assert.Equal(BetterPartVerdict.Fit, BetterPartRule.Judge(Reading(PartsStep.Upgrades, false, PartGrade.Bionic, PartGrade.Bionic, 1.25f, 1f)));
        Assert.Equal(BetterPartVerdict.StepTooLow, BetterPartRule.Judge(Reading(PartsStep.Off, true, PartGrade.Archotech, PartGrade.Bionic, 1.25f, 0.5f)));
    }

    [Fact]
    public void NeitherACureNorAnUpgradeGoesAboveThePersonsGrade()
    {
        Assert.Equal(BetterPartVerdict.AboveGrade, BetterPartRule.Judge(Reading(PartsStep.Upgrades, true, PartGrade.Prosthetic, PartGrade.Archotech, 1.5f, 0.5f)));
        Assert.Equal(BetterPartVerdict.AboveGrade, BetterPartRule.Judge(Reading(PartsStep.Upgrades, false, PartGrade.Bionic, PartGrade.Archotech, 1.5f, 1f)));
    }

    [Fact]
    public void AFailingPartTakesALowerGradeThatIsBetterAndASoundOneWaitsForItsOwn()
    {
        // An eye with a cataract works at half: a prosthetic-grade eye cures it for someone on archotech.
        Assert.Equal(BetterPartVerdict.Fit, BetterPartRule.Judge(Reading(PartsStep.Failing, true, PartGrade.Archotech, PartGrade.Prosthetic, 0.75f, 0.5f)));
        // A sound natural arm is not swapped for a bionic one on the way to archotech.
        Assert.Equal(BetterPartVerdict.NotTheirGrade, BetterPartRule.Judge(Reading(PartsStep.Upgrades, false, PartGrade.Archotech, PartGrade.Bionic, 1.25f, 1f)));
    }

    [Fact]
    public void ThePartMustWorkBetterThanTheOneThereNow()
    {
        // A bad back leaves the spine itself whole, so only a spine better than natural cures it.
        Assert.Equal(BetterPartVerdict.NoBetter, BetterPartRule.Judge(Reading(PartsStep.Failing, true, PartGrade.Bionic, PartGrade.Prosthetic, 1f, 1f)));
        Assert.Equal(BetterPartVerdict.Fit, BetterPartRule.Judge(Reading(PartsStep.Failing, true, PartGrade.Bionic, PartGrade.Bionic, 1.25f, 1f)));
        // A prosthetic never replaces a sound natural part, and the same part never replaces itself.
        Assert.Equal(BetterPartVerdict.NoBetter, BetterPartRule.Judge(Reading(PartsStep.Upgrades, false, PartGrade.Prosthetic, PartGrade.Prosthetic, 0.75f, 1f)));
        Assert.Equal(BetterPartVerdict.NoBetter, BetterPartRule.Judge(Reading(PartsStep.Upgrades, false, PartGrade.Bionic, PartGrade.Bionic, 1.25f, 1.25f)));
        // A worse artificial part is swapped for a better one of the person's grade.
        Assert.Equal(BetterPartVerdict.Fit, BetterPartRule.Judge(Reading(PartsStep.Upgrades, false, PartGrade.Bionic, PartGrade.Bionic, 1.25f, 1.15f)));
    }

    [Fact]
    public void NothingElseFittedIsTakenOutAndBeliefsAreRespected()
    {
        Assert.Equal(BetterPartVerdict.WouldLoseFittings, BetterPartRule.Judge(Reading(PartsStep.Upgrades, false, PartGrade.Bionic, PartGrade.Bionic, 1.25f, 1f, loses: true)));
        Assert.Equal(BetterPartVerdict.Belief, BetterPartRule.Judge(Reading(PartsStep.Upgrades, true, PartGrade.Bionic, PartGrade.Bionic, 1.25f, 0.5f, belief: true)));
    }

    [Fact]
    public void NoMoreAtOnceThanThePlayersNumberAndNeverFewerThanOne()
    {
        Assert.True(BetterPartRule.RoomFor(1, 2));
        Assert.False(BetterPartRule.RoomFor(2, 2));
        Assert.True(BetterPartRule.RoomFor(0, 0));
        Assert.False(BetterPartRule.RoomFor(1, 0));
    }

    [Fact]
    public void ForAPartStillOnTheBodyTheBestGradeComesFirst()
    {
        var limits = new OperationLimits(0.05f, false, true);
        var eyes = new[]
        {
            new OperationCandidate(true, true, 0.9f, 1f, 0f, true, 100f, true, false, false, PartGrade.Prosthetic, 0.75f),
            new OperationCandidate(true, true, 0.9f, 1f, 0f, true, 900f, true, false, false, PartGrade.Bionic, 1.25f),
        };
        Assert.Equal(1, OperationChoiceRule.Choose(eyes, limits, out _, bestGradeFirst: true));
        Assert.Equal(0, OperationChoiceRule.Choose(eyes, limits, out _));
    }
}

public class PartGradeRuleTests
{
    static readonly PartGradeThresholds T = new(0.75f, 1.25f, 1.5f);

    [Fact]
    public void MakeshiftTakesAnythingThatFillsTheGap()
    {
        // A peg leg (0.6) and a nutrient port (0.2) both fill a gap.
        Assert.True(PartGradeRule.Meets(0.6f, PartGrade.Makeshift, T));
        Assert.True(PartGradeRule.Meets(0.2f, PartGrade.Makeshift, T));
    }

    [Fact]
    public void EachGradeStartsAtItsThresholdExactly()
    {
        Assert.False(PartGradeRule.Meets(0.6f, PartGrade.Prosthetic, T));
        Assert.True(PartGradeRule.Meets(0.75f, PartGrade.Prosthetic, T));
        Assert.True(PartGradeRule.Meets(1f, PartGrade.Prosthetic, T));
        Assert.False(PartGradeRule.Meets(1f, PartGrade.Bionic, T));
        Assert.True(PartGradeRule.Meets(1.25f, PartGrade.Bionic, T));
        Assert.False(PartGradeRule.Meets(1.4f, PartGrade.Archotech, T));
        Assert.True(PartGradeRule.Meets(1.5f, PartGrade.Archotech, T));
    }

    [Fact]
    public void AnAuthoredFigureRoundedInFloatStillMeetsItsOwnGrade()
    {
        // 0.1 + 0.65 is not exactly 0.75 in floating point; a part authored at 0.75 must not miss the prosthetic grade.
        Assert.True(PartGradeRule.Meets(0.1f + 0.65f, PartGrade.Prosthetic, T));
    }

    [Fact]
    public void APartIsTheHighestGradeItReaches()
    {
        Assert.Equal(PartGrade.Makeshift, PartGradeRule.GradeOf(0.6f, T));
        Assert.Equal(PartGrade.Prosthetic, PartGradeRule.GradeOf(1f, T));
        Assert.Equal(PartGrade.Bionic, PartGradeRule.GradeOf(1.4f, T));
        Assert.Equal(PartGrade.Archotech, PartGradeRule.GradeOf(1.5f, T));
    }

    [Fact]
    public void AGradeAsksNoMoreThanItsThreshold()
    {
        Assert.Equal(0f, PartGradeRule.MinimumEfficiency(PartGrade.Makeshift, T));
        Assert.Equal(1.25f, PartGradeRule.MinimumEfficiency(PartGrade.Bionic, T));
    }
}
