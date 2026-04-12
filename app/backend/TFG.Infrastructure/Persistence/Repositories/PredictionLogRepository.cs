using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Exceptions;
using TFG.Domain.Interfaces;

namespace TFG.Infrastructure.Persistence.Repositories
{
    public class PredictionLogRepository : IPredictionLogRepository
    {
        private readonly AppDbContext _context;

        public PredictionLogRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(PredictionLog log)
        {
            await _context.PredictionLogs.AddAsync(log);
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<PredictionLog>> GetByAlgorithmAsync(
            PredictionAlgorithm algorithm,
            DateTime? before = null,
            int? maxUsers = null)
        {
            var query = _context.PredictionLogs
                .Where(l => l.Algorithm == algorithm);

            if (before.HasValue)
                query = query.Where(l => l.Timestamp <= before.Value);

            var logs = await query.OrderBy(l => l.Timestamp).ToListAsync();

            return maxUsers.HasValue
                ? FilterToMaxUsers(logs, maxUsers.Value)
                : logs;
        }

        public async Task<IEnumerable<PredictionLog>> GetBySurveyAndAlgorithmAsync(
            int surveyId,
            PredictionAlgorithm algorithm,
            DateTime? before = null,
            int? maxUsers = null)
        {
            var query = _context.PredictionLogs
                .Where(l => l.SurveyId == surveyId && l.Algorithm == algorithm);

            if (before.HasValue)
                query = query.Where(l => l.Timestamp <= before.Value);

            var logs = await query.OrderBy(l => l.Timestamp).ToListAsync();

            return maxUsers.HasValue
                ? FilterToMaxUsers(logs, maxUsers.Value)
                : logs;
        }

        public async Task<double?> GetAverageMaeAsync(
            int surveyId, PredictionAlgorithm algorithm)
        {
            var maes = await _context.PredictionLogs
                .Where(l => l.SurveyId == surveyId && l.Algorithm == algorithm)
                .Select(l => l.Mae)
                .ToListAsync();

            return maes.Count == 0 ? null : maes.Average();
        }

        public async Task<IEnumerable<PredictionLog>> GetLatestPerUserSurveyAsync(
            PredictionAlgorithm algorithm,
            DateTime? before = null,
            int? maxUsers = null)
        {
            var query = _context.PredictionLogs
                .Where(l => l.Algorithm == algorithm);

            if (before.HasValue)
                query = query.Where(l => l.Timestamp <= before.Value);

            var all = await query.OrderBy(l => l.Timestamp).ToListAsync();

            if (maxUsers.HasValue)
                all = FilterToMaxUsers(all, maxUsers.Value).ToList();

            // Keep only the latest log per (userId, surveyId)
            return all
                .GroupBy(l => (l.UserId, l.SurveyId))
                .Select(g => g.OrderByDescending(l => l.Timestamp).First())
                .ToList();
        }

        public async Task<PredictionLog?> GetLatestAsync(
            Guid userId, int surveyId, PredictionAlgorithm algorithm)
        {
            var entity = await _context.PredictionLogs
                .Where(l => l.UserId == userId
                         && l.SurveyId == surveyId
                         && l.Algorithm == algorithm)
                .OrderByDescending(l => l.Timestamp)
                .FirstOrDefaultAsync();

            if (entity == null)
            {
                throw new EntityNotFoundException("Prediction log for user with user id: " + userId + " and survey id: " + surveyId  + " using the algorithm " + algorithm.ToString() + " was not found");
            }

            return entity;
        }

        public async Task<IEnumerable<PredictionLog>> GetLatestPerUserForSurveyAsync(
            int surveyId)
        {
            var all = await _context.PredictionLogs
                .Where(l => l.SurveyId == surveyId)
                .OrderBy(l => l.Timestamp)
                .ToListAsync();

            // Latest per (userId, algorithm) for this survey
            return all
                .GroupBy(l => (l.UserId, l.Algorithm))
                .Select(g => g.OrderByDescending(l => l.Timestamp).First())
                .ToList();
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        // Returns the subset of logs that were created while the number of
        // distinct users was ≤ maxUsers.
        // Logs are assumed to be ordered by Timestamp (ascending).
        private static IEnumerable<PredictionLog> FilterToMaxUsers(
            IEnumerable<PredictionLog> ordered, int maxUsers)
        {
            var seen = new HashSet<Guid>();
            var result = new List<PredictionLog>();

            foreach (var log in ordered)
            {
                seen.Add(log.UserId);
                if (seen.Count > maxUsers) break;
                result.Add(log);
            }

            return result;
        }
    }
}
