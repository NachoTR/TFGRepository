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

        public DateTime StartedAt { get; private set; }
        public DateTime? CompletedAt { get; private set; }

        // Snapshot of user configuration at completion.
        public UserSurveySnapshot Snapshot { get; private set; } = null!;

        private readonly List<UserSurveyRanking> _rankings = new();
        public IReadOnlyCollection<UserSurveyRanking> Rankings => _rankings.AsReadOnly();

        private UserSurvey() { } // EF Core

        public UserSurvey(Guid userId, int surveyId)
        {
            UserId = userId;
            SurveyId = surveyId;
            StartedAt = DateTime.UtcNow;
        }

        public void Complete(UserSurveySnapshot snapshot)
        {
            Snapshot = snapshot;
            CompletedAt = DateTime.UtcNow;
        }
    }
}
