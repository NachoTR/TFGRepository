using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities.Surveys;
using TFG.Infrastructure.Persistence.Entities.Enums;

namespace TFG.Domain.Entities
{
    public class User
    {
        public Guid Id { get; private set; }

        public UserInfo UserInfo { get; private set; }

        // Surveys answered by the user.
        private readonly List<UserSurvey> _userSurveys = new();
        public IReadOnlyCollection<UserSurvey> UserSurveys => _userSurveys.AsReadOnly();

        public User(Guid id, PreferredLanguage language, AnnualConcertAttendance attendance)
        {
            Id = id;
            UserInfo = new UserInfo(id,language,attendance); // Initialize
        }

        public User(Guid id, PreferredLanguage language, AnnualConcertAttendance attendance, ListeningMethod? method)
        {
            Id = id;
            UserInfo = new UserInfo(id, language, attendance, method); // Initialize
        }

        private User() { } // EF Core
    }
}
