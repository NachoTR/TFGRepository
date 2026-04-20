using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Logs;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Interfaces;

namespace TFG.Application.Services
{
    public class SurveyStatsService
    {
        private readonly IPredictionLogRepository _repo;
        private readonly ISurveyRepository _surveyRepo;

        public SurveyStatsService(
            IPredictionLogRepository repo,
            ISurveyRepository surveyRepo)
        {
            _repo = repo;
            _surveyRepo = surveyRepo;
        }

        public async Task<SurveyStats> GenerateAsync(
            PredictionAlgorithm algorithm,
            int surveyId,
            DateTime? before,
            int? maxUsers,
            bool excludeFirstSurveyPerUser = false)
        {
            var allLogs = await _repo.GetLatestPerUserSurveyAsync(
                algorithm, before: null, maxUsers: null, excludeFirstSurveyPerUser: excludeFirstSurveyPerUser);

            if (before.HasValue)
                allLogs = allLogs.Where(l => l.Timestamp < before.Value).ToList();

            // ── Survey logs ─────────────────────────
            var surveyLogs = allLogs
                .Where(l => l.SurveyId == surveyId)
                .ToList();

            // ── Users who have done this survey ─────────────────────
            var userIds = surveyLogs
                .GroupBy(l => l.UserId)
                .OrderBy(g => g.Min(l => l.Timestamp))
                .Select(g => g.Key)
                .Take(maxUsers ?? int.MaxValue)
                .ToHashSet();

            surveyLogs = surveyLogs
                .Where(l => userIds.Contains(l.UserId))
                .ToList();

            var survey = await _surveyRepo.GetByIdAsync(surveyId);

            double avgMae = surveyLogs.Average(l => l.Mae);

            return new SurveyStats
            {
                SurveyId = surveyId,
                SurveyTitle = survey?.TitleEs ?? "?",
                Algorithm = algorithm,
                GeneratedAt = DateTime.UtcNow,
                TimesAnswered = surveyLogs.Count,
                AvgMae = avgMae,
                VarianceMae = surveyLogs.Average(l => Math.Pow(l.Mae - avgMae, 2)),
                AvgSpearman = surveyLogs.Average(l => l.Spearman),
                AvgKendallTau = surveyLogs.Average(l => l.KendallTau),
                Top1Accuracy = surveyLogs.Average(l => l.Top1Correct ? 1.0 : 0.0),
                AvgImprovement = surveyLogs.Any(l => l.DeltaMae.HasValue)
                    ? surveyLogs.Where(l => l.DeltaMae.HasValue)
                        .Average(l => l.DeltaMae!.Value)
                    : null,
                LastUpdated = surveyLogs.Max(l => l.Timestamp)
            };
        }
    }
}
