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

        // Surveys answered by the user.
        private readonly List<UserSurvey> _userSurveys = new();
        public IReadOnlyCollection<UserSurvey> UserSurveys => _userSurveys.AsReadOnly();

        // Preferred language of the user.
        public PreferredLanguage PreferredLanguage { get; private set; }

        public User(Guid id, PreferredLanguage language)
        {
            Id = id;
            PreferredLanguage = language;
        }

        private User() { } // EF Core

        // Methods to set properties
        public void SetLanguage(PreferredLanguage language) => PreferredLanguage = language;
    }
}
