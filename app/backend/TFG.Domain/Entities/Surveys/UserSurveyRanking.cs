using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Domain.Entities.Surveys
{
    // Stores final ranking position of a processed audio for a user survey.
    public class UserSurveyRanking
    {
        public Guid UserId { get; private set; }
        public int SurveyId { get; private set; }

        public int AudioId { get; private set; }
        public Audio Audio { get; private set; } = null!;


        // Ranking position (1 = best/highest).
        public int Position { get; private set; }

        // Survey the ranking belongs to.
        public UserSurvey UserSurvey { get; private set; } = null!;

        private UserSurveyRanking() { } // EF Core

        public UserSurveyRanking(Guid userId, int surveyId, int audioId, int position)
        {
            UserId = userId;
            SurveyId = surveyId;
            AudioId = audioId;
            Position = position;
        }
    }
}
