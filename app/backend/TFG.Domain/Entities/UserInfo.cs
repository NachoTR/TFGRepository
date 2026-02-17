using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Infrastructure.Persistence.Migrations.Enums;

namespace TFG.Domain.Entities
{
    public class UserInfo
    {
        public Guid UserId { get; private set; }
        public PreferredLanguage PreferredLanguage { get; private set; } // Enum
        public AnnualConcertAttendance AnnualConcertAttendance { get; private set; } // Enum
        public List<MusicalGenre> MusicalGenres { get; private set; } = new List<MusicalGenre>();

        public UserInfo(Guid userId)
        {
            UserId = userId;
            PreferredLanguage = PreferredLanguage.Es; // Default
        }

        // Methods to set properties
        public void SetAttendance(AnnualConcertAttendance attendance) => AnnualConcertAttendance = attendance;
        public void AddGenre(MusicalGenre genre) => MusicalGenres.Add(genre);
        public void SetLanguage(PreferredLanguage language) => PreferredLanguage = language;
    }

   
}
