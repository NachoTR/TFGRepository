using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities.Enums;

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

        private readonly List<UserSurveyRanking> _rankings = new();
        public IReadOnlyCollection<UserSurveyRanking> Rankings => _rankings.AsReadOnly();

        // 1-based iteration count (1 = first iteration/comparison, 2 = second iteration/comparison and so on
        public int CurrentIteration => Progress?.Iteration ?? 0;

        // Indicates whether the audio list is sorted and the survey can be finalized.
        public bool IsSorted => Progress?.IsFinished ?? false;

        // Current status of the survey for the user (NotStarted, InProgress, Completed).
        public SurveyStatus Status => CalculateStatus();

        // Progress tracking entity for ongoing surveys.
        public UserSurveyProgress? Progress { get; private set; }

        private UserSurvey() { } // EF Core

        public UserSurvey(Guid userId, int surveyId)
        {
            UserId = userId;
            SurveyId = surveyId;

        }

        // Starts a new survey for the user with the survey audio IDs to rank.
        public void Start(List<int> audioIds)
        {

            Progress = UserSurveyProgress.CreateNew(UserId, SurveyId, audioIds);

        }


        // Returns true if the survey is finished after recording the user's choice.
        public bool RecordChoice(bool preferRight)
        {
            if (Progress == null)
                throw new InvalidOperationException("Survey not started.");


            if (Progress.RecordChoice(preferRight))
            {

                Complete();
                return true;
            }

            return false;
        }

        // Allows the user to go back to the previous comparison step (if not at the beginning).
        public void GoBack()
        {
            if (Progress == null)
                throw new InvalidOperationException("Survey not started.");

            Progress.GoBack();
        }

        // Completes the survey, storing the final rankings and user snapshot. Can only be called if the survey is finished.
        private void Complete()
        {
            if (Progress == null)
                throw new InvalidOperationException("Survey not started.");

            var order = Progress.GetFinalOrder();

            StartedAt = Progress.StartedAt;
            CompletedAt = DateTime.UtcNow;

            var duration = GetSurveyDuration();

            _rankings.Clear();        

            Progress = null;

            if (duration.HasValue && duration.Value.TotalSeconds >= 15)
            {
                for (int i = 0; i < order.Count; i++)
                    _rankings.Add(new UserSurveyRanking(UserId, SurveyId, order[i], i + 1));

            }
        }

        private TimeSpan? GetSurveyDuration()
        {
            if (StartedAt == null || CompletedAt == null)
                return null;

            return CompletedAt - StartedAt;
        }

        // Cancels the ongoing survey, if any.
        public void Cancel()
        {

            Progress = null;

        }

        // Returns the next pair of audio IDs to compare, or throws if the survey is not started.
        public (int leftAudioId, int rightAudioId) GetNextPair()
        {

            return Progress?.GetNextPair() ?? throw new InvalidOperationException("Survey not started.");
        }

        private SurveyStatus CalculateStatus()
        {
            if (this.CompletedAt == null && this.Progress == null)
                return SurveyStatus.NotCompleted;

            if (this.CompletedAt != null && this.Progress == null)
                return SurveyStatus.Completed;

            return SurveyStatus.InProgress;
        }
    }
}
