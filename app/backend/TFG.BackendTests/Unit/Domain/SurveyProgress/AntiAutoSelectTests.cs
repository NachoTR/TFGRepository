using System.Collections.Generic;
using System.Linq;
using TFG.Domain.Entities.Surveys;
using Xunit;

namespace TFG.Tests.Domain.Surveys;


// Verifies the "anti-auto-select" invariant: whenever the previously chosen audio
// appears again in the next comparison, it must be placed on the RIGHT.
//
// Rationale: the frontend automatically highlights the left-side audio, so
// repeating the last selection on the left would bias the user's next choice.
public class AntiAutoSelectTests
{
    // -----------------------------------------------------------------------
    // Focused unit tests for single-step scenarios
    // -----------------------------------------------------------------------

    [Fact]
    public void AfterChoosingLeft_IfItReappears_ItIsOnTheRight()
    {
        var survey = SurveyFactory.StartedWithFixedOrder(new List<int> { 1, 2, 3, 4 });

        var (left0, _) = survey.GetNextPair();
        survey.RecordChoice(false); // choose left (audio 1)

        var (left1, right1) = survey.GetNextPair();

        // Audio 1 reappears later in the tree; if it does it must be on the right.
        if (left1 == left0 || right1 == left0)
            Assert.NotEqual(left0, left1);
    }

    [Fact]
    public void AfterChoosingRight_IfItReappears_ItIsOnTheRight()
    {
        var survey = SurveyFactory.StartedWithFixedOrder(new List<int> { 1, 2, 3, 4 });

        var (_, right0) = survey.GetNextPair();
        survey.RecordChoice(true); // choose right (audio 2)

        var (left1, right1) = survey.GetNextPair();

        if (left1 == right0 || right1 == right0)
            Assert.NotEqual(right0, left1);
    }

    // -----------------------------------------------------------------------
    // Full-run invariant for every step of the survey
    // -----------------------------------------------------------------------

    [Fact]
    public void SelectedAudio_NeverOnLeft_ThroughEntireSurvey()
    {
        var preferenceOrder = new List<int> { 4, 3, 2, 1 };
        var survey          = SurveyFactory.StartedWithFixedOrder(new List<int> { 1, 2, 3, 4 });

        int? lastSelected = null;

        while (true)
        {
            var (left, right) = survey.GetNextPair();

            // The last chosen audio must not be on the left side of the next pair.
            if (lastSelected.HasValue && (left == lastSelected || right == lastSelected))
                Assert.NotEqual(lastSelected.Value, left);

            bool preferRight = preferenceOrder.IndexOf(right) < preferenceOrder.IndexOf(left);
            lastSelected = preferRight ? right : left;

            bool finished = survey.RecordChoice(preferRight);
            if (finished) break;
        }
    }

    // -----------------------------------------------------------------------
    // Theory: the invariant holds for all 24 permutations
    // -----------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(PermutationData.All), MemberType = typeof(PermutationData))]
    public void AllPermutations_SelectedAudioNeverOnLeft(List<int> initialOrder)
    {
        var preferenceOrder = initialOrder.OrderByDescending(x => x).ToList();
        var survey          = SurveyFactory.StartedWithFixedOrder(initialOrder);

        int? lastSelected = null;

        while (true)
        {
            var (left, right) = survey.GetNextPair();

            if (lastSelected.HasValue && (left == lastSelected || right == lastSelected))
                Assert.True(
                  lastSelected.Value != left,
                  $"Audio {lastSelected} was selected and then placed on the LEFT in order {string.Join(",", initialOrder)}");

            bool preferRight = preferenceOrder.IndexOf(right) < preferenceOrder.IndexOf(left);
            lastSelected = preferRight ? right : left;

            bool finished = survey.RecordChoice(preferRight);
            if (finished) break;
        }
    }
}
