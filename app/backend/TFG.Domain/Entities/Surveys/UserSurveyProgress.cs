using System;
using System.Collections.Generic;
using System.Linq;
using TFG.Domain.Exceptions;

namespace TFG.Domain.Entities.Surveys;


// Represents the transient progress of a user while completing a survey via pairwise comparisons.
// This entity contains the business logic for the ranking algorithm (bubble-sort style driven by user choices).
public class UserSurveyProgress
{
    public Guid UserId { get; private set; }
    public int SurveyId { get; private set; }

    private readonly List<int> _currentOrder = new();
    public IReadOnlyList<int> CurrentOrder => _currentOrder.AsReadOnly();

    public int CurrentIndex { get; private set; }
    public bool IsFinished { get; private set; }

    private bool _swapOccurredInCurrentPass;

    private UserSurveyProgress() { } // EF Core

    
    // Factory method that creates a new progress with a completely random initial order.
    // Ensures the first two audios are always random.
    public static UserSurveyProgress CreateNew(Guid userId, int surveyId, List<int> processedAudioIds)
    {
        if (processedAudioIds == null || processedAudioIds.Count < 2)
            throw new ArgumentException("At least 2 processed audios are required.", nameof(processedAudioIds));

        var rng = new Random();
        var shuffled = processedAudioIds.OrderBy(_ => rng.Next()).ToList();

        return new UserSurveyProgress(userId, surveyId, shuffled);
    }

    private UserSurveyProgress(Guid userId, int surveyId, List<int> initialOrder)
    {
        UserId = userId;
        SurveyId = surveyId;
        _currentOrder = initialOrder;
        CurrentIndex = 0;
        IsFinished = false;
        _swapOccurredInCurrentPass = false;
    }

    // Current pair number.
    public int CurrentPairNumber => (CurrentIndex / 2) + 1;

    // Records the user's choice and updates the order (bubble-sort based step).
    // Returns true if the survey is finished.
    public bool RecordChoice(int leftAudioId, int rightAudioId, bool preferRight)
    {
        if (IsFinished) return true;
        if (CurrentIndex >= _currentOrder.Count - 1)
            throw new Exception("No more comparisons available.");

        if (_currentOrder[CurrentIndex] != leftAudioId || _currentOrder[CurrentIndex + 1] != rightAudioId)
            throw new Exception("Invalid comparison pair.");

        if (preferRight)
        {
            (_currentOrder[CurrentIndex], _currentOrder[CurrentIndex + 1]) = (_currentOrder[CurrentIndex + 1], _currentOrder[CurrentIndex]);
            _swapOccurredInCurrentPass = true;
        }

        CurrentIndex += 2;

        if (CurrentIndex >= _currentOrder.Count - 1)
        {
            if (!_swapOccurredInCurrentPass)
                IsFinished = true;
            else
            {
                CurrentIndex = 0;
                _swapOccurredInCurrentPass = false;
            }
        }

        return IsFinished;
    }

   
    // Reverts to the previous comparison pair (supports browser back button).
    public void GoBack()
    {
        if (CurrentIndex < 2) return;
        CurrentIndex -= 2;
        IsFinished = false;
        _swapOccurredInCurrentPass = true;
    }

    // Returns the final ranking positions (1 = most preferred).
    public List<UserSurveyRanking> GenerateFinalRankings()
    {
        if (!IsFinished)
            throw new Exception("Survey is not finished yet.");

        return _currentOrder
            .Select((audioId, index) => new UserSurveyRanking(UserId, SurveyId, audioId, index + 1))
            .ToList();
    }
}