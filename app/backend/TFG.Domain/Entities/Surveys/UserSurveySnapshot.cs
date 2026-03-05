using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Infrastructure.Persistence.Entities.Enums;

namespace TFG.Domain.Entities.Surveys
{
    // Immutable snapshot of user configuration at survey completion.
    // Composite key: (UserId, SurveyId).
    public class UserSurveySnapshot
    {
        public Guid UserId { get; private set; }
        public int SurveyId { get; private set; }

        public UserSurvey UserSurvey { get; private set; } = null!;

        // Concert attendance at completion time.
        public AnnualConcertAttendance AnnualConcertAttendance { get; private set; }

        // Listening method at completion time.
        public ListeningMethod? ListeningMethod { get; private set; }

        // Musical genres the user prefers at completion time.
        // Stored via join table.
        private readonly List<MusicalGenre> _musicalGenres = new();
        public IReadOnlyCollection<MusicalGenre> MusicalGenres => _musicalGenres.AsReadOnly();

        private UserSurveySnapshot() { } // EF Core

        public UserSurveySnapshot(
            Guid userId,
            int surveyId,
            AnnualConcertAttendance attendance,
            ListeningMethod? listeningMethod,
            IEnumerable<MusicalGenre> genres)
        {
            UserId = userId;
            SurveyId = surveyId;
            AnnualConcertAttendance = attendance;
            ListeningMethod = listeningMethod;
            _musicalGenres.AddRange(genres);
        }
    }
}
