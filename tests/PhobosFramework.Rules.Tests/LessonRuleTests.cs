using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>When the Learning Helper may offer a lesson about a machine of ours (Framework 0.1039.0; IG14).</summary>
public class LessonRuleTests
{
    [Theory]
    [InlineData(false, LessonRule.Gap, true)]
    [InlineData(false, LessonRule.Gap - 1f, false)]
    [InlineData(true, LessonRule.Gap * 10f, false)]
    public void OneLessonAtATimeAndSeldom(bool shown, float since, bool may) => Assert.Equal(may, LessonRule.MayOffer(shown, since));
}
