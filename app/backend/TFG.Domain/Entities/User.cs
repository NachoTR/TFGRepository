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

        // Musical genres the user prefers.
        private readonly List<MusicalGenre> _musicalGenres = new();
        public IReadOnlyCollection<MusicalGenre> MusicalGenres => _musicalGenres.AsReadOnly();

        public User(Guid id, PreferredLanguage language)
        {
            Id = id;
            PreferredLanguage = language;
        }

        private User() { } // EF Core

        // Methods to manage genres
        public void AddGenre(MusicalGenre genre) => _musicalGenres.Add(genre);

        public void AddMultipleGenres(IEnumerable<MusicalGenre> genres) => _musicalGenres.AddRange(genres);

        public void ReplaceGenres(IEnumerable<MusicalGenre> genres)
        {
            _musicalGenres.Clear();
            _musicalGenres.AddRange(genres);
        }

        public void ClearGenres() => _musicalGenres.Clear();

        // Methods to set properties
        public void SetLanguage(PreferredLanguage language) => PreferredLanguage = language;
    }
}
