using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Infrastructure.Persistence.Migrations.Enums;

namespace TFG.Infrastructure.Persistence.Migrations
{
    internal class UserInfo
    {
        [Key]
        [ForeignKey(nameof(User))]
        public Guid UserId { get; set; }

        public PreferredLanguage PreferredLanguage { get; set; }

        public AnnualConcertAttendance AnnualConcertAttendance { get; set; }

        public ListeningMethod? ListeningMethod { get; set; }

        public User User { get; set; } = null!;

        public ICollection<UserInfoMusicalGenre> UserInfoMusicalGenres { get; set; } = new List<UserInfoMusicalGenre>();
    }
}
