using System;
using System.Collections.Generic;
using System.Linq;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Entities.Enums;
using Xunit;

namespace TFG.Tests.Domain.Surveys;


// Verifies the three valid states of <see cref="UserSurvey.Status"/>:
// NotCompleted, InProgress and Completed, and the transitions between them.
public class SurveyStatusTests
{
    private static readonly Guid       UserId   = Guid.NewGuid();
    private static readonly List<int>  AudioIds = new() { 10, 20, 30, 40 };
    private const           int        SurveyId = 99;

    private static List<int> DefaultPreference =>
        AudioIds.OrderByDescending(x => x).ToList();

    // -----------------------------------------------------------------------
    // NotCompleted
    // -----------------------------------------------------------------------

    [Fact]
    public void Status_IsNotCompleted_WhenNeverStarted()
    {
        var survey = new UserSurvey(UserId, SurveyId);
        Assert.Equal(SurveyStatus.NotCompleted, survey.Status);
    }

    [Fact]
    public void Status_IsNotCompleted_AfterStartAndCancel()
    {
        var survey = new UserSurvey(UserId, SurveyId);
        survey.Start(AudioIds);
        survey.Cancel();

        Assert.Equal(SurveyStatus.NotCompleted, survey.Status);
    }

    // -----------------------------------------------------------------------
    // InProgress
    // -----------------------------------------------------------------------

    [Fact]
    public void Status_IsInProgress_ImmediatelyAfterStart()
    {
        var survey = new UserSurvey(UserId, SurveyId);
        survey.Start(AudioIds);

        Assert.Equal(SurveyStatus.InProgress, survey.Status);
    }

    [Fact]
    public void Status_IsInProgress_DuringPartialAnswers()
    {
        var survey = new UserSurvey(UserId, SurveyId);
        survey.Start(AudioIds);
        survey.RecordChoice(false);

        Assert.Equal(SurveyStatus.InProgress, survey.Status);
    }

    [Fact]
    public void Status_IsInProgress_AfterCompletionAndRestart()
    {
        var survey = SurveyFactory.StartedWithFixedOrder(AudioIds.ToList());
        SurveyDriver.Run(survey, DefaultPreference);

        survey.Start(AudioIds); // restart

        Assert.Equal(SurveyStatus.InProgress, survey.Status);
    }

    // -----------------------------------------------------------------------
    // Completed
    // -----------------------------------------------------------------------

    [Fact]
    public void Status_IsCompleted_AfterFullRun()
    {
        var survey = SurveyFactory.StartedWithFixedOrder(AudioIds.ToList());
        SurveyDriver.Run(survey, DefaultPreference);

        Assert.Equal(SurveyStatus.Completed, survey.Status);
    }

    [Fact]
    public void Status_IsCompleted_AfterCompletingTheSurveyTwice()
    {
        var survey = SurveyFactory.StartedWithFixedOrder(AudioIds.ToList());
        SurveyDriver.Run(survey, DefaultPreference);

        // Second run
        survey.Start(AudioIds);
        SurveyFactory.OverrideInitialOrder(survey, AudioIds.ToList());
        SurveyDriver.Run(survey, DefaultPreference);

        Assert.Equal(SurveyStatus.Completed, survey.Status);
    }

    [Fact]
    public void Status_IsCompleted_AfterCompletionThenRestartAndCancel()
    {
        // Complete once…
        var survey = SurveyFactory.StartedWithFixedOrder(AudioIds.ToList());
        SurveyDriver.Run(survey, DefaultPreference);

        // …then restart and immediately cancel.
        survey.Start(AudioIds);
        survey.Cancel();

        Assert.Equal(SurveyStatus.Completed, survey.Status);
    }
}
