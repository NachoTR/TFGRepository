using System.Collections.Generic;
using TFG.Domain.Entities.Surveys;
using Xunit;

namespace TFG.Tests.Domain.Surveys;


// Verifies GoBack behaviour: the user can navigate backwards through comparisons,
// restoring the exact state (pair shown, iteration counter) that existed before
// each choice was recorded.
public class GoBackTests
{
    private static readonly List<int> Order = new() { 1, 2, 3, 4 };

    // -----------------------------------------------------------------------
    // Single step back
    // -----------------------------------------------------------------------

    [Fact]
    public void GoBack_AfterOneChoice_RestoresIterationToZero()
    {
        var survey   = SurveyFactory.StartedWithFixedOrder(Order);
        var progress = UserSurveyAccessor.Progress(survey)!;

        survey.RecordChoice(false);
        survey.GoBack();

        Assert.Equal(0, UserSurveyProgressAccesor.Iteration(progress));
    }

    [Fact]
    public void GoBack_AfterOneChoice_RestoresOriginalPair()
    {
        var survey   = SurveyFactory.StartedWithFixedOrder(Order);
        var progress = UserSurveyAccessor.Progress(survey)!;

        var pairBefore = survey.GetNextPair();
        survey.RecordChoice(false);
        survey.GoBack();

        Assert.Equal(pairBefore, survey.GetNextPair());
    }

    // -----------------------------------------------------------------------
    // Multiple steps back
    // -----------------------------------------------------------------------

    [Fact]
    public void GoBack_ThreeTimes_LandsOnCorrectIteration()
    {
        var survey   = SurveyFactory.StartedWithFixedOrder(Order);
        var progress = UserSurveyAccessor.Progress(survey)!;

        survey.RecordChoice(false); // iter 0 → 1
        survey.RecordChoice(false); // iter 1 → 2
        survey.RecordChoice(false); // iter 2 → 3

        survey.GoBack(); Assert.Equal(2, UserSurveyProgressAccesor.Iteration(progress));
        survey.GoBack(); Assert.Equal(1, UserSurveyProgressAccesor.Iteration(progress));
        survey.GoBack(); Assert.Equal(0, UserSurveyProgressAccesor.Iteration(progress));
    }

    // -----------------------------------------------------------------------
    // GoBack at the very beginning is a safe no-op
    // -----------------------------------------------------------------------

    [Fact]
    public void GoBack_AtBeginning_DoesNotThrowAndKeepsIterationAtZero()
    {
        var survey   = SurveyFactory.StartedWithFixedOrder(Order);
        var progress = UserSurveyAccessor.Progress(survey)!;

        var ex = Record.Exception(() => survey.GoBack());

        Assert.Null(ex);
        Assert.Equal(0, UserSurveyProgressAccesor.Iteration(progress));
    }

    // -----------------------------------------------------------------------
    // GoBack on a survey that has never been started throws
    // -----------------------------------------------------------------------

    [Fact]
    public void GoBack_WhenNotStarted_ThrowsInvalidOperationException()
    {
        var survey = new UserSurvey(System.Guid.NewGuid(), 1);
        Assert.Throws<System.InvalidOperationException>(() => survey.GoBack());
    }
}
