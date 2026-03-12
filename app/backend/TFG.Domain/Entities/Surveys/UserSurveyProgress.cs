using System;
using System.Collections.Generic;
using System.Linq;
using TFG.Domain.Exceptions;

namespace TFG.Domain.Entities.Surveys;


// Represents the transient progress of a user while completing a survey via pairwise comparisons.
// This entity contains the business logic for the ranking algorithm (insertion-sort style driven by user choices).
public class UserSurveyProgress
{
    public Guid UserId { get; private set; }
    public int SurveyId { get; private set; }

    private readonly List<int> _currentOrder = new();
    public IReadOnlyList<int> CurrentOrder => _currentOrder.AsReadOnly();

    private readonly List<int> _sortedPrefix = new(); // already sorted audios
    private int _nextIndex; // index of the next audio to insert

    public int CurrentIndex => _nextIndex - 1;
    public bool IsFinished { get; private set; }

    public DateTime StartedAt { get; private set; }

    public UserSurvey UserSurvey { get; set; }

    private UserSurveyProgress() { } // EF Core

    // Creates a new progress with a completely random initial order.
    internal static UserSurveyProgress CreateNew(Guid userId, int surveyId, List<int> processedAudioIds)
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
        _nextIndex = 1; // start with the second audio to insert
        _sortedPrefix.Add(_currentOrder[0]); // first audio is already "sorted"
        IsFinished = false;
    }

    // Returns the next pair of audios to show to the user
    internal (int leftAudioId, int rightAudioId) GetNextPair()
    {
        if (IsFinished) throw new InvalidOperationException("Survey is finished.");
        return (_sortedPrefix[_sortedPrefix.Count - 1], _currentOrder[_nextIndex]);
    }

    // Records the user's choice and updates the order (insertion-sort based step).
    // Returns true if the survey is finished.
    internal bool RecordChoice(int leftAudioId, int rightAudioId, bool preferRight)
    {
        if (IsFinished) return true;

        var (expectedLeft, expectedRight) = GetNextPair();
        if (leftAudioId != expectedLeft || rightAudioId != expectedRight)
            throw new Exception("Invalid audio pair.");

        int currentAudio = expectedRight;

        // Insert the chosen audio in the "sorted" prefix according to preference
        if (preferRight)
        {
            _sortedPrefix.Insert(_sortedPrefix.Count - 1, currentAudio);
        }
        else
        {
            _sortedPrefix.Add(currentAudio);
        }

        _nextIndex++;

        if (_sortedPrefix.Count == _currentOrder.Count)
            IsFinished = true;

        return IsFinished;
    }

   
    // Reverts to the previous comparison pair.
    internal void GoBack()
    {
        if (_nextIndex <= 1) return;

        _nextIndex--;

        int removed = _sortedPrefix[_sortedPrefix.Count - 1];
        _sortedPrefix.RemoveAt(_sortedPrefix.Count - 1);

        IsFinished = false;
    }

    // Returns the final ranking positions (1 = most preferred).
    internal IReadOnlyList<int> GetFinalOrder()
    {
        if (!IsFinished)
            throw new InvalidOperationException("Survey not finished.");

        return _sortedPrefix.AsReadOnly();
    }

}