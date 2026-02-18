using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Infrastructure.Persistence.Entities
{
    internal class UserInfoMusicalGenre
    {
        public Guid UserId { get; set; }

        public int MusicalGenreId { get; set; }

        public UserInfo UserInfo { get; set; } = null!;

        public MusicalGenre MusicalGenre { get; set; } = null!;
    }
}
