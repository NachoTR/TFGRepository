using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Interfaces;

namespace TFG.Infrastructure.Persistence.Repositories
{
    public class SurveyRepository : ISurveyRepository
    {
        private readonly AppDbContext _context;

        public SurveyRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Survey?> GetByIdAsync(int surveyId)
        {
            return await _context.Surveys
                .Include(s => s.Audios)
                .ThenInclude(a => a.Room)
                .Include(s => s.MusicalGenre)
                .FirstOrDefaultAsync(s => s.Id == surveyId);
        }

        public async Task<IEnumerable<Survey>> GetAllAsync()
        {
            return await _context.Surveys
                .Include(s => s.Audios)
                .ThenInclude(a => a.Room)
                .Include(s => s.MusicalGenre)
                .ToListAsync();
        }

    }
}
