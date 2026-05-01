using System;
using System.Collections.Generic;
using System.Linq;
using TFG.Domain.Exceptions;

namespace TFG.Domain.Entities.Surveys;


// Represents the the progress of a user ranking 4 audios using a decision tree.
// This entity contains the business logic for the ranking algorithm and maintains state for each iteration, allowing for unlimited backward navigation.
public class UserSurveyProgress
{
    public Guid UserId { get; private set; }
    public int SurveyId { get; private set; }

    // The initial and randomized order of audios for this survey.
    private readonly List<int> _initialOrder = new();

    // Indicates if the survey has been fully completed (all 5 comparisons done).
    public bool IsFinished { get; private set; }

    // Zero-based internal iteration counter (0..4)
    private int _iteration;

    // Returns the current iteration in 1-based counting (1..5).
    public int Iteration => _iteration + 1;

    private int? _lastSelectedAudio;

    // Decision tree state variables
    private int _winnerAB;
    private int _loserAB;
    private int _winnerCD;
    private int _loserCD;
    private int _top;
    private int _mid1;
    private int _mid2;
    private int _bottom;

    // Stack of previous states to allow unlimited GoBack functionality.
    private readonly Stack<StateSnapshot> _history = new();

    public DateTime StartedAt { get; private set; }

    public UserSurvey UserSurvey { get; set; }

    private UserSurveyProgress() { } // EF Core

    // Creates a new progress with a completely random initial order.
    internal static UserSurveyProgress CreateNew(Guid userId, int surveyId, List<int> audioIds)
    {
        if (audioIds.Count != 4)
            throw new ArgumentException("Decision tree requires exactly 4 audios.");

        var rng = new Random();
        var shuffled = audioIds.OrderBy(_ => rng.Next()).ToList();

        return new UserSurveyProgress(userId, surveyId, shuffled);
    }

    private UserSurveyProgress(Guid userId, int surveyId, List<int> initialOrder)
    {
        UserId = userId;
        SurveyId = surveyId;
        StartedAt = DateTime.UtcNow;
        _initialOrder = initialOrder;
        _iteration = 0;
        IsFinished = false;
    }

    public void SetStartedAt(DateTime startedAt)
    {
        StartedAt = startedAt;
    }

    // Returns the next pair of audios to show to the user
    internal (int leftAudioId, int rightAudioId) GetNextPair()
    {


        var pair = _iteration switch
        {
            0 => (_initialOrder[0], _initialOrder[1]),
            1 => (_initialOrder[2], _initialOrder[3]),
            2 => (_winnerAB, _winnerCD),
            3 => (_loserAB, _loserCD),
            4 => (_mid1, _mid2),
            _ => throw new InvalidOperationException("Invalid iteration state.")
        };

        return AdjustPairOrientation(pair);
    }

    // ENSURE last selected audio is never on the left
    private (int left, int right) AdjustPairOrientation((int left, int right) pair)
    {
        if (_lastSelectedAudio == null) return pair;

        if (pair.left == _lastSelectedAudio)
        {
            return (pair.right, pair.left); // swap
        }

        return pair;
    }

    // Records the user's choice and updates the order.
    // Returns true if the survey is finished.
    // Updates the decision tree and iteration counter.
    internal bool RecordChoice(bool preferRight)
    {
        if (IsFinished) return true;

        var (LeftAudioId, RightAudioId) = GetNextPair();

        SaveSnapshot(); // Save state for GoBack

        int winner = preferRight ? RightAudioId : LeftAudioId;
        _lastSelectedAudio = winner;

        int loser = preferRight ? LeftAudioId : RightAudioId;

        // Update tree based on iteration
        switch (_iteration)
        {
            case 0: _winnerAB = winner; _loserAB = loser; break;
            case 1: _winnerCD = winner; _loserCD = loser; break;
            case 2: _top = winner; _mid1 = loser; break;
            case 3:
                _mid2 = winner; _bottom = loser;
                // EARLY TERMINATION: try to resolve ordering without final comparison
                if (TryResolveWithoutLastComparison())
                {
                    IsFinished = true;
                    _iteration++; // Advance state to keep internal consistency
                    return true;
                }
                break;
            case 4:
                // Ensure mid1/mid2 order is correct
                if (_mid2 == winner)
                    (_mid1, _mid2) = (_mid2, _mid1);
                break;
        }

        _iteration++;
        if (_iteration > 4) IsFinished = true;

        return IsFinished;

    }

    // Reverts to the previous comparison pair.
    internal void GoBack()
    {
        if (_history.Count == 0) return;

        var s = _history.Pop();

        _iteration = s.Iteration;
        _winnerAB = s.WinnerAB;
        _loserAB = s.LoserAB;
        _winnerCD = s.WinnerCD;
        _loserCD = s.LoserCD;
        _top = s.Top;
        _mid1 = s.Mid1;
        _mid2 = s.Mid2;
        _bottom = s.Bottom;
        IsFinished = s.IsFinished;
        _lastSelectedAudio = s.LastSelectedAudio;
    }

    // Returns the final ranking positions (1 = most preferred).
    internal IReadOnlyList<int> GetFinalOrder()
    {
        if (!IsFinished)
            throw new InvalidOperationException("Survey not finished.");

        return new List<int> { _top, _mid1, _mid2, _bottom };
    }

    // Saves the current state into the history stack for GoBack functionality.
    private void SaveSnapshot()
    {
        _history.Push(new StateSnapshot
        {
            Iteration = _iteration,
            WinnerAB = _winnerAB,
            LoserAB = _loserAB,
            WinnerCD = _winnerCD,
            LoserCD = _loserCD,
            Top = _top,
            Mid1 = _mid1,
            Mid2 = _mid2,
            Bottom = _bottom,
            IsFinished = IsFinished,
            LastSelectedAudio = _lastSelectedAudio
        });
    }

    // ATTEMPTS TO DEDUCE mid1 vs mid2 USING TRANSITIVE RELATIONS (NO EXTRA STATE)
    private bool TryResolveWithoutLastComparison()
    {

        if (IsGreater(_mid1, _mid2))
        {
            // correct order already
            return true;
        }

        if (IsGreater(_mid2, _mid1))
        {
            // swap required
            (_mid1, _mid2) = (_mid2, _mid1);
            return true;
        }

        return false;
    }

    // CHECKS IF a > b USING TRANSITIVE CLOSURE OVER KNOWN COMPARISONS
    private bool IsGreater(int a, int b)
    {
        var visited = new HashSet<int>();
        return Dfs(a, b, visited);
    }

    // DEPTH-FIRST SEARCH OVER IMPLICIT COMPARISON GRAPH
    private bool Dfs(int current, int target, HashSet<int> visited)
    {
        if (current == target) return false;

        visited.Add(current);

        foreach (var next in GetDirectLosers(current))
        {
            if (next == target) return true;

            if (!visited.Contains(next) && Dfs(next, target, visited))
                return true;
        }

        return false;
    }

    // RETURNS DIRECT LOSERS BASED ON RECORDED COMPARISONS
    private IEnumerable<int> GetDirectLosers(int node)
    {
        if (_winnerAB == node) yield return _loserAB;
        if (_winnerCD == node) yield return _loserCD;

        if (_top == node) yield return _mid1;
        if (_mid2 == node) yield return _bottom;
    }

    // Serializable snapshot used for persisting history.
    public class StateSnapshot
    {
        public int Iteration { get; set; }
        public int WinnerAB { get; set; }
        public int LoserAB { get; set; }
        public int WinnerCD { get; set; }
        public int LoserCD { get; set; }
        public int Top { get; set; }
        public int Mid1 { get; set; }
        public int Mid2 { get; set; }
        public int Bottom { get; set; }
        public bool IsFinished { get; set; }
        public int? LastSelectedAudio { get; set; }
    }
}