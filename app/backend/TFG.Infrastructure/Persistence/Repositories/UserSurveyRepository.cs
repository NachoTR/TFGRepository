using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Exceptions;
using TFG.Domain.Interfaces;

namespace TFG.Infrastructure.Persistence.Repositories
{
    public class UserSurveyRepository : IUserSurveyRepository
    {
        private readonly AppDbContext _context;

        public UserSurveyRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(UserSurvey userSurvey)
        {
            await _context.UserSurveys.AddAsync(userSurvey);
            await _context.SaveChangesAsync();
        }

        public async Task<UserSurvey> GetByIdAsync(Guid userId, int surveyId)
        {
            return await _context.UserSurveys
            .Include(us => us.Progress)
            .Include(us => us.Rankings)
            .FirstOrDefaultAsync(us => us.UserId == userId && us.SurveyId == surveyId);
        }

        public async Task UpdateAsync(UserSurvey userSurvey)
        {
            var entity = await _context.UserSurveys
                .Include(us => us.Progress)
                .Include(us => us.Rankings)
                .FirstOrDefaultAsync(us => us.UserId == userSurvey.UserId && us.SurveyId == userSurvey.SurveyId);

            if (entity == null)
            {
                throw new EntityNotFoundException("User survey with user id: " + userSurvey.UserId + " and survey id: " + userSurvey.SurveyId + " was not found");
            }

            _context.Entry(entity).CurrentValues.SetValues(userSurvey);

            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<UserSurvey>> GetAllByUserIdAsync(Guid userId)
        {
            return await _context.UserSurveys
                .Where(us => us.UserId == userId)
                .Include(us => us.Progress)
                .Include(us => us.Rankings)
                .ToListAsync();
        }

        public async Task<IEnumerable<UserSurveyRanking>> GetAllRankingsAsync()
        {
           return await _context.UserSurveyRankings.ToListAsync();
        }
    }
}
