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
            int surveyId, PredictionAlgorithm algorithm, bool excludeFirstSurveyPerUser = false)
        {
            // All logs for this (survey, algorithm)
            var logs = await _context.PredictionLogs
                .Where(l => l.SurveyId == surveyId && l.Algorithm == algorithm)
                .OrderBy(l => l.Timestamp)
                .ToListAsync();

            if (!logs.Any()) return null;

            if (excludeFirstSurveyPerUser)
            {
                var firstSurveyIds = await GetFirstSurveyPerUserAsync(
                    logs.Select(l => l.UserId).Distinct().ToList());

                logs = logs
                    .Where(l => !firstSurveyIds.TryGetValue(l.UserId, out int fid)
                                || l.SurveyId != fid)
                    .ToList();

                if (!logs.Any()) return null;
            }

            return logs.Average(l => l.Mae);
        }

        public async Task<IEnumerable<PredictionLog>> GetLatestPerUserSurveyAsync(
            PredictionAlgorithm algorithm,
            DateTime? before = null,
            int? maxUsers = null,
            bool excludeFirstSurveyPerUser = false)
        {
            var query = _context.PredictionLogs
                .Where(l => l.Algorithm == algorithm);

            if (before.HasValue)
                query = query.Where(l => l.Timestamp <= before.Value);

            var all = await query.OrderBy(l => l.Timestamp).ToListAsync();

            if (maxUsers.HasValue)
                all = FilterToMaxUsers(all, maxUsers.Value).ToList();

            var latestPerPair = all
              .GroupBy(l => (l.UserId, l.SurveyId))
              .Select(g => g.OrderByDescending(l => l.Timestamp).First())
              .ToList();

            if (!excludeFirstSurveyPerUser) return latestPerPair;

            var firstSurveyIds = await GetFirstSurveyPerUserAsync(
                latestPerPair.Select(l => l.UserId).Distinct().ToList());

            return latestPerPair
                .Where(l => !firstSurveyIds.TryGetValue(l.UserId, out int fid)
                            || l.SurveyId != fid)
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
            int surveyId, bool excludeFirstSurveyPerUser = false)
        {
            var all = await _context.PredictionLogs
                .Where(l => l.SurveyId == surveyId)
                .OrderBy(l => l.Timestamp)
                .ToListAsync();

            // Latest per (userId, algorithm)
            var latest = all
                .GroupBy(l => (l.UserId, l.Algorithm))
                .Select(g => g.OrderByDescending(l => l.Timestamp).First())
                .ToList();

            if (!excludeFirstSurveyPerUser) return latest;

            var firstSurveyIds = await GetFirstSurveyPerUserAsync(
                latest.Select(l => l.UserId).Distinct().ToList());

            return latest
                .Where(l => !firstSurveyIds.TryGetValue(l.UserId, out int fid)
                            || l.SurveyId != fid)
                .ToList();
        }

        // ── Shared first-survey helper ────────────────────────────────────────

        // Returns a dictionary userId → surveyId of each user's first-ever
        // completed survey, determined by the minimum Timestamp across ALL
        // prediction logs for those users (all algorithms, all surveys).
        //
        // Handles repeated completions of the same survey: if a user completed
        // survey 3 three times before completing anything else, survey 3 is still
        // their first survey and all their logs for survey 3 are excluded.
        private async Task<Dictionary<Guid, int>> GetFirstSurveyPerUserAsync(
            IReadOnlyCollection<Guid> userIds)
        {
            if (!userIds.Any()) return new Dictionary<Guid, int>();

            var allForUsers = await _context.PredictionLogs
                .Where(l => userIds.Contains(l.UserId))
                .OrderBy(l => l.Timestamp)
                .ToListAsync();

            return allForUsers
                .GroupBy(l => l.UserId)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderBy(l => l.Timestamp).First().SurveyId);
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
