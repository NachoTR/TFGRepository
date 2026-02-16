using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Infrastructure.Persistence.Migrations
{
    internal class MusicalGenre
    {
        [Key]
        public int Id { get; set; }

        [MaxLength(50)]
        public string MusicalGenreName { get; set; } = null!;

        public ICollection<UserInfoMusicalGenre> UserInfoMusicalGenres { get; set; } = new List<UserInfoMusicalGenre>();
    }
}
