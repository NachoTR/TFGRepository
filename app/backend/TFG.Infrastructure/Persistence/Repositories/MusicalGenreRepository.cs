using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities;
using TFG.Domain.Interfaces;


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
            return await _context.MusicalGenres.ToListAsync();
        }

        public async Task<IEnumerable<MusicalGenre>> GetByNamesAsync(IEnumerable<string> names)
        {
            return await _context.MusicalGenres
              .Where(g => names.Contains(g.NameEs) || names.Contains(g.NameEn))
              .ToListAsync();
        }


    }

}
