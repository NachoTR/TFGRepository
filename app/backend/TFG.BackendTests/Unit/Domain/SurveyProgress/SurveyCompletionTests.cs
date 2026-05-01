using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TFG.Domain.Entities.Surveys;
using Xunit;

namespace TFG.Tests.Domain.Surveys;


// Verifies that completing a <see cref="UserSurvey"/> produces the correct
// rankings, updates metadata (CompletedAt), clears Progress, and that
// Start() properly resets the survey for a new run.
public class SurveyCompletionTests
{
    private static readonly List<int> AudioIds   = new() { 10, 20, 30, 40 };
    private static readonly List<int> Preference = AudioIds.OrderByDescending(x => x).ToList();

    // -----------------------------------------------------------------------
    // RecordChoice return value
    // -----------------------------------------------------------------------

    [Fact]
    public void RecordChoice_ReturnsTrueOnFinalStep()
    {
        var survey = SurveyFactory.StartedWithFixedOrder(AudioIds.ToList());
        bool? lastResult = null;

        while (true)
        {
            var (left, right) = survey.GetNextPair();
            bool preferRight  = Preference.IndexOf(right) < Preference.IndexOf(left);
            lastResult = survey.RecordChoice(preferRight);
            if (lastResult == true) break;
        }

        Assert.True(lastResult);
    }

    // -----------------------------------------------------------------------
    // Rankings content and order
    // -----------------------------------------------------------------------

    [Fact]
    public void Rankings_HavePositions1Through4_AfterCompletion()
    {
        var survey = SurveyFactory.StartedWithFixedOrder(AudioIds.ToList());
        SurveyDriver.Run(survey, Preference);

        var positions = UserSurveyAccessor.Rankings(survey)
                            .OrderBy(r => r.Position)
                            .Select(r => r.Position)
                            .ToList();

        Assert.Equal(new[] { 1, 2, 3, 4 }, positions);
    }

    [Fact]
    public void Rankings_MatchPreferenceOrder_AfterCompletion()
    {
        var preference = new List<int> { 40, 30, 20, 10 };
        var survey     = SurveyFactory.StartedWithFixedOrder(AudioIds.ToList());
        SurveyDriver.Run(survey, preference);

        var result = UserSurveyAccessor.Rankings(survey)
                         .OrderBy(r => r.Position)
                         .Select(r => r.AudioId)
                         .ToList();

        Assert.Equal(preference, result);
    }

    [Fact]
    public void Rankings_AreReplaced_WhenSurveyIsCompletedAgain()
    {
        // First run (descending preference)
        var survey = SurveyFactory.StartedWithFixedOrder(AudioIds.ToList());
        var pref1 = AudioIds.OrderByDescending(x => x).ToList();
        SurveyDriver.Run(survey, pref1);
        var first = UserSurveyAccessor.Rankings(survey)
                        .OrderBy(r => r.Position).Select(r => r.AudioId).ToList();

        // Second run (ascending preference – opposite order)
        var pref2 = AudioIds.OrderBy(x => x).ToList();
        survey.Start(AudioIds);
        // Change DateTime.Now to DateTime.UtcNow
        survey.Progress.SetStartedAt(DateTime.UtcNow.AddSeconds(-16));
        SurveyFactory.OverrideInitialOrder(survey, AudioIds.ToList());
        SurveyDriver.Run(survey, pref2);
        var second = UserSurveyAccessor.Rankings(survey)
                         .OrderBy(r => r.Position).Select(r => r.AudioId).ToList();

        Assert.NotEqual(first, second);
        Assert.Equal(pref2, second);
    }

    // -----------------------------------------------------------------------
    // State after completion
    // -----------------------------------------------------------------------

    [Fact]
    public void Progress_IsNull_AfterCompletion()
    {
        var survey = SurveyFactory.StartedWithFixedOrder(AudioIds.ToList());
        SurveyDriver.Run(survey, Preference);

        Assert.Null(UserSurveyAccessor.Progress(survey));
    }

    [Fact]
    public void CompletedAt_IsSet_AfterCompletion()
    {
        var survey = SurveyFactory.StartedWithFixedOrder(AudioIds.ToList());
        SurveyDriver.Run(survey, Preference);

        var completedAt = (DateTime?)typeof(UserSurvey)
            .GetProperty("CompletedAt", BindingFlags.Public | BindingFlags.Instance)!
            .GetValue(survey);

        Assert.NotNull(completedAt);
    }

    // -----------------------------------------------------------------------
    // Start() resets the survey
    // -----------------------------------------------------------------------

    [Fact]
    public void Start_ResetsIterationToZero()
    {
        var survey = SurveyFactory.StartedWithFixedOrder(AudioIds.ToList());
        survey.RecordChoice(false);
        survey.RecordChoice(true);

        survey.Start(AudioIds);

        var progress = UserSurveyAccessor.Progress(survey)!;
        Assert.Equal(0, UserSurveyProgressAccesor.Iteration(progress));
    }

    [Fact]
    public void Start_ReplacesProgressWithFreshInstance()
    {
        var survey   = SurveyFactory.StartedWithFixedOrder(AudioIds.ToList());
        var progress1 = UserSurveyAccessor.Progress(survey);

        survey.Start(AudioIds);
        var progress2 = UserSurveyAccessor.Progress(survey);

        Assert.NotNull(progress2);
        Assert.NotSame(progress1, progress2);
    }

    // -----------------------------------------------------------------------
    // Cancel
    // -----------------------------------------------------------------------

    [Fact]
    public void Cancel_ClearsProgress()
    {
        var survey = new UserSurvey(Guid.NewGuid(), 1);
        survey.Start(AudioIds);
        survey.Cancel();

        Assert.Null(UserSurveyAccessor.Progress(survey));
    }

    [Fact]
    public void Cancel_DoesNotAffectExistingRankings()
    {
        var survey = SurveyFactory.StartedWithFixedOrder(AudioIds.ToList());
        SurveyDriver.Run(survey, Preference);

        int rankingsBefore = UserSurveyAccessor.Rankings(survey).Count;

        survey.Start(AudioIds);
        survey.Cancel();

        Assert.Equal(rankingsBefore, UserSurveyAccessor.Rankings(survey).Count);
    }

    // -----------------------------------------------------------------------
    // Guard clauses – operations on an unstarted survey
    // -----------------------------------------------------------------------

    [Fact]
    public void RecordChoice_WhenNotStarted_Throws()
    {
        var survey = new UserSurvey(Guid.NewGuid(), 1);
        Assert.Throws<InvalidOperationException>(() => survey.RecordChoice(true));
    }

    [Fact]
    public void GetNextPair_WhenNotStarted_Throws()
    {
        var survey = new UserSurvey(Guid.NewGuid(), 1);
        Assert.Throws<InvalidOperationException>(() => survey.GetNextPair());
    }
}
