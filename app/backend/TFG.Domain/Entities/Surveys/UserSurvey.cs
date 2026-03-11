using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Domain.Entities.Surveys
{
    // Represents a user's participation in a survey.
    // Composite key: (UserId, SurveyId).
    public class UserSurvey
    {
        public Guid UserId { get; private set; }
        public User User { get; private set; } = null!;

        public int SurveyId { get; private set; }
        public Survey Survey { get; private set; } = null!;

        public DateTime? StartedAt { get; private set; }
        public DateTime? CompletedAt { get; private set; }

        // Snapshot of user configuration at completion.
        public UserSurveySnapshot? Snapshot { get; private set; }

        private readonly List<UserSurveyRanking> _rankings = new();
        public IReadOnlyCollection<UserSurveyRanking> Rankings => _rankings.AsReadOnly();

        // 1-based iteration count (1 = first iteration/comparison, 2 = second iteration/comparison and so on
        public int CurrentIteration => Progress.CurrentIndex + 1;

        // Indicates whether the audio list is sorted and the survey can be finalized.
        public bool IsSorted => Progress.IsFinished;

        // Progress tracking entity for ongoing surveys.
        public UserSurveyProgress? Progress { get; private set; }

        private UserSurvey() { } // EF Core

        public UserSurvey(Guid userId, int surveyId)
        {
            UserId = userId;
            SurveyId = surveyId;
            StartedAt = DateTime.UtcNow;
        }

        // Starts a new survey for the user with the given audio IDs to rank.
        public void Start(List<int> audioIds)
        {
            if (Progress != null)
                throw new InvalidOperationException("Survey already in progress.");

            Progress = UserSurveyProgress.CreateNew(UserId, SurveyId, audioIds);

            StartedAt = Progress.StartedAt;

            CompletedAt = null;
        }

        public bool RecordChoice(int leftAudioId, int rightAudioId, bool preferRight)
        {
            if (Progress == null)
                throw new InvalidOperationException("Survey not started.");

            return Progress.RecordChoice(leftAudioId, rightAudioId, preferRight);
        }

        // Allows the user to go back to the previous comparison step (if not at the beginning).
        public void GoBack()
        {
            if (Progress == null)
                throw new InvalidOperationException("Survey not started.");

            Progress.GoBack();
        }

        // Completes the survey, storing the final rankings and user snapshot. Can only be called if the survey is finished.
        public void Complete(UserSurveySnapshot snapshot)
        {
            if (Progress == null || !Progress.IsFinished)
                throw new InvalidOperationException("Survey not finished.");

            var order = Progress.GetFinalOrder();

            var rankings = order
                .Select((audioId, index) =>
                    new UserSurveyRanking(UserId, SurveyId, audioId, index + 1))
                .ToList();

            Snapshot = snapshot;

            CompletedAt = DateTime.UtcNow;

            _rankings.Clear();
            _rankings.AddRange(rankings);

            Progress = null;
        }

        // Cancels the ongoing survey, if any.
        public void Cancel()
        {
            Progress = null;

            StartedAt = null;
        }

        // Returns the next pair of audio IDs to compare, or throws if the survey is not started.
        public (int leftAudioId, int rightAudioId) GetNextPair()
        {
            return Progress?.GetNextPair() ?? throw new InvalidOperationException("Survey not started.");
        }

    }
}
