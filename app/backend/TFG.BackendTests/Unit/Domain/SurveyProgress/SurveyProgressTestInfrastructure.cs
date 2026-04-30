using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TFG.Domain.Entities.Surveys;

namespace TFG.Tests.Domain.Surveys;

// ---------------------------------------------------------------------------
// Accessors – expose private/internal state via reflection
// ---------------------------------------------------------------------------

//
// Exposes private fields of <see cref="UserSurveyProgress"/> for white-box testing.
//
public static class UserSurveyProgressAccesor
{
    private static T Get<T>(UserSurveyProgress p, string field)
    {
        var fi = typeof(UserSurveyProgress)
                     .GetField(field, BindingFlags.NonPublic | BindingFlags.Instance)
                 ?? throw new MissingFieldException(nameof(UserSurveyProgress), field);
        return (T)fi.GetValue(p)!;
    }

    // Zero-based internal iteration counter (_iteration field)
    public static int Iteration(UserSurveyProgress p) =>
        Get<int>(p, "_iteration");

    // The randomised initial order that was assigned at creation time
    public static List<int> InitialOrder(UserSurveyProgress p) =>
        Get<List<int>>(p, "_initialOrder");

    // The last audio ID the user selected, used for orientation logic.
    public static int? LastSelectedAudio(UserSurveyProgress p) =>
        Get<int?>(p, "_lastSelectedAudio");
}

//
// Exposes private members of <see cref="UserSurvey"/> for white-box testing.
//
public static class UserSurveyAccessor
{
    // Returns the in-progress <see cref="UserSurveyProgress"/>, or null.
    public static UserSurveyProgress? Progress(UserSurvey s) =>
        (UserSurveyProgress?)typeof(UserSurvey)
            .GetProperty("Progress", BindingFlags.Public | BindingFlags.Instance)!
            .GetValue(s);

    // Returns the backing <c>_rankings</c> list.
    public static List<UserSurveyRanking> Rankings(UserSurvey s)
    {
        var fi = typeof(UserSurvey)
                     .GetField("_rankings", BindingFlags.NonPublic | BindingFlags.Instance)
                 ?? throw new MissingFieldException(nameof(UserSurvey), "_rankings");
        return (List<UserSurveyRanking>)fi.GetValue(s)!;
    }
}

// ---------------------------------------------------------------------------
// Factory – creates surveys in a deterministic state for tests
// ---------------------------------------------------------------------------

// <summary>
// Creates <see cref="UserSurvey"/> instances ready for testing.
// </summary>
public static class SurveyFactory
{
    public static readonly Guid DefaultUserId   = Guid.NewGuid();
    public const           int  DefaultSurveyId = 1;

    
    // Creates a <see cref="UserSurvey"/> and starts it.
    // Because <c>Start</c> internally shuffles the audio order, the resulting
    // order is random; use <see cref="StartedWithFixedOrder"/> for deterministic tests. 
    public static UserSurvey Started(List<int> audioIds)
    {
        var survey = new UserSurvey(DefaultUserId, DefaultSurveyId);
        survey.Start(audioIds);
        survey.Progress.SetStartedAt(DateTime.UtcNow.AddSeconds(-16));
        return survey;
    }

    // Creates a survey and pins the internal <c>_initialOrder</c> to
    // <paramref name="fixedOrder"/> so that permutation tests are fully deterministic.
    public static UserSurvey StartedWithFixedOrder(List<int> fixedOrder)
    {
        var survey = Started(fixedOrder);
        OverrideInitialOrder(survey, fixedOrder);
        return survey;
    }

  
    // Replaces the shuffled initial order inside <see cref="UserSurveyProgress"/>
    // with the supplied list via reflection.
    public static void OverrideInitialOrder(UserSurvey survey, List<int> order)
    {
        var progress = UserSurveyAccessor.Progress(survey)
                       ?? throw new InvalidOperationException("Survey not started.");

        var fi = typeof(UserSurveyProgress)
                     .GetField("_initialOrder", BindingFlags.NonPublic | BindingFlags.Instance)
                 ?? throw new MissingFieldException("_initialOrder");

        var list = (List<int>)fi.GetValue(progress)!;
        list.Clear();
        list.AddRange(order);
    }
}

// ---------------------------------------------------------------------------
// SurveyDriver – simulates a user who follows a given total preference order
// ---------------------------------------------------------------------------


// Drives a <see cref="UserSurvey"/> to completion by always choosing
// the audio that ranks higher in the supplied <paramref name="preferenceOrder"/>.
public static class SurveyDriver
{
    // Answers every comparison according to <paramref name="preferenceOrder"/>
    // (index 0 = most preferred) and returns the number of steps taken.
    public static int Run(UserSurvey survey, List<int> preferenceOrder)
    {
        int steps = 0;
        while (true)
        {
            var (left, right) = survey.GetNextPair();

            // Lower index in preferenceOrder = more preferred.
            bool preferRight = preferenceOrder.IndexOf(right) < preferenceOrder.IndexOf(left);
            steps++;
            bool finished = survey.RecordChoice(preferRight);
            if (finished) {  return steps; }
        }
    }
}

// ---------------------------------------------------------------------------
// PermutationData – xUnit MemberData source shared across test classes
// ---------------------------------------------------------------------------

// Provides all 24 permutations of [1,2,3,4] as xUnit theory data.
public static class PermutationData
{
    public static IEnumerable<object[]> All()
    {
        foreach (var p in Permute(new[] { 1, 2, 3, 4 }))
            yield return new object[] { p };
    }

    private static IEnumerable<List<int>> Permute(int[] arr)
    {
        if (arr.Length == 1) { yield return arr.ToList(); yield break; }

        for (int i = 0; i < arr.Length; i++)
        {
            var rest = arr.Where((_, idx) => idx != i).ToArray();
            foreach (var tail in Permute(rest))
            {
                var result = new List<int> { arr[i] };
                result.AddRange(tail);
                yield return result;
            }
        }
    }
}
