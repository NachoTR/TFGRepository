using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities;

namespace TFG.Infrastructure.Mappers
{
    internal static class MusicalGenreMapper
    {
        public static Domain.Entities.MusicalGenre ToDomain(Persistence.Migrations.MusicalGenre entity)
        {
            return new Domain.Entities.MusicalGenre(
                entity.Id,
                entity.MusicalGenreName
            );
        }

        public static IEnumerable<Domain.Entities.MusicalGenre> ToDomainList(
          IEnumerable<Persistence.Migrations.MusicalGenre> entities)
        {
            return entities.Select(ToDomain);
        }

    }
}
