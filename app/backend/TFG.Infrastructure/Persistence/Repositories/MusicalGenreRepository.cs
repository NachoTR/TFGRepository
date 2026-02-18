using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities;
using TFG.Domain.Interfaces;
using TFG.Infrastructure.Mappers;

namespace TFG.Infrastructure.Persistence.Repositories
{
    public class MusicalGenreRepository : IMusicalGenreRepository
    {
        private readonly AppDbContext _context;

        public MusicalGenreRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<MusicalGenre>> GetAllAsync()
        {
            var entities = await _context.MusicalGenres.ToListAsync();

            return MusicalGenreMapper.ToDomainList(entities);

        }

        public async Task<IEnumerable<MusicalGenre>> GetByNamesAsync(IEnumerable<string> names)
        {
            var entities = await _context.MusicalGenres
                .Where(g => names.Contains(g.MusicalGenreName))
                .ToListAsync();

            return entities.Select(e =>
                new MusicalGenre(e.Id, e.MusicalGenreName));
        }


    }

}
