using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Infrastructure.Persistence.Entities.Enums;

namespace TFG.Domain.Entities
{
    public class UserInfo
    {
        public Guid UserId { get; private set; }
        public PreferredLanguage PreferredLanguage { get; private set; } 
        public AnnualConcertAttendance AnnualConcertAttendance { get; private set; }

        private readonly List<MusicalGenre> _musicalGenres = new();
        public IReadOnlyCollection<MusicalGenre> MusicalGenres => _musicalGenres.AsReadOnly();

        public ListeningMethod? ListeningMethod { get; private set; }

        public UserInfo(Guid userId, PreferredLanguage language, AnnualConcertAttendance attendance)
        {
            UserId = userId;
            PreferredLanguage = language;
            AnnualConcertAttendance = attendance;
        }

        public UserInfo(Guid userId, PreferredLanguage language, AnnualConcertAttendance attendance, ListeningMethod? method)
        {
            UserId = userId;
            PreferredLanguage = language;
            AnnualConcertAttendance = attendance;
            ListeningMethod = method;
        }

        private UserInfo() { } // EF Core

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
        public void SetAttendance(AnnualConcertAttendance attendance) => AnnualConcertAttendance = attendance;
        public void SetLanguage(PreferredLanguage language) => PreferredLanguage = language;
        public void SetListeningMethod(ListeningMethod method) => ListeningMethod = method;
    }

   
}
