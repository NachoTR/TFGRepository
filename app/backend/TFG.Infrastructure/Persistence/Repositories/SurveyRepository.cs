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

        public async Task<Survey?> GetSurveyAsync(int surveyId)
        {
            return await _context.Surveys
                .Include(s => s.OriginalAudio)
                .Include(s => s.ProcessedAudios)
                .ThenInclude(a => a.Room)
                .Include(s => s.MusicalGenre)
                .FirstOrDefaultAsync(s => s.Id == surveyId);
        }
    }
}
