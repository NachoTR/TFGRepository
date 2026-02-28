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
        public PreferredLanguage PreferredLanguage { get; private set; } // Enum
        public AnnualConcertAttendance AnnualConcertAttendance { get; private set; } // Enum
        public List<MusicalGenre> MusicalGenres { get; private set; } = new List<MusicalGenre>();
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

        // Methods to manage genres

        public void AddGenre(MusicalGenre genre) => MusicalGenres.Add(genre);

        public void AddMultipleGenres(IEnumerable<MusicalGenre> genres) => MusicalGenres.AddRange(genres);

        public void ReplaceGenres(IEnumerable<MusicalGenre> genres)
        {
            MusicalGenres.Clear();
            MusicalGenres.AddRange(genres);
        }

        public void ClearGenres() => MusicalGenres.Clear();

        // Methods to set properties
        public void SetAttendance(AnnualConcertAttendance attendance) => AnnualConcertAttendance = attendance;
        public void SetLanguage(PreferredLanguage language) => PreferredLanguage = language;
        public void SetListeningMethod(ListeningMethod method) => ListeningMethod = method;
    }

   
}
