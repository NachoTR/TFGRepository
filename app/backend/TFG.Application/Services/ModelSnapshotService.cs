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
    public class ModelSnapshotService
    {
        private readonly IPredictionLogRepository _repo;
        private readonly ISurveyRepository _surveyRepo;

        public ModelSnapshotService(
            IPredictionLogRepository repo,
            ISurveyRepository surveyRepo)
        {
            _repo = repo;
            _surveyRepo = surveyRepo;
        }

        public async Task<ModelSnapshot> GenerateAsync(
            PredictionAlgorithm algorithm,
            DateTime? before,
            int? maxUsers, bool excludeFirstSurveyPerUser = false)
        {
            var allLogs = await _repo.GetLatestPerUserSurveyAsync(
                algorithm, before: null, maxUsers: null, excludeFirstSurveyPerUser: excludeFirstSurveyPerUser);

            // ── Temporal filter (UTC) ─────────────────────────
            if (before.HasValue)
                allLogs = allLogs.Where(l => l.Timestamp < before.Value).ToList();

            // ── Users that have done at least ≥1 surveys ─────────────────────
            var userIds = allLogs
                .GroupBy(l => l.UserId)
                .OrderBy(g => g.Min(l => l.Timestamp)) // order by those who did their first survey earlier
                .Select(g => g.Key)
                .Take(maxUsers ?? int.MaxValue)
                .ToHashSet();

            var logs = allLogs
                .Where(l => userIds.Contains(l.UserId))
                .ToList();

            if (!logs.Any())
                return new ModelSnapshot
                {
                    Algorithm = algorithm,
                    GeneratedAt = DateTime.UtcNow,
                };

            double globalMae = logs.Average(l => l.Mae);

            var surveys = (await _surveyRepo.GetAllAsync())
                .ToDictionary(s => s.Id);

            return new ModelSnapshot
            {
                Algorithm = algorithm,
                GeneratedAt = DateTime.UtcNow,
                NumUsers = userIds.Count,
                NumRatings = logs.Count,
                GlobalMae = globalMae,
                GlobalMaeVariance = logs.Average(l => Math.Pow(l.Mae - globalMae, 2)),
                SpearmanAvg = logs.Average(l => l.Spearman),
                KendallAvg = logs.Average(l => l.KendallTau),
                Top1Accuracy = logs.Average(l => l.Top1Correct ? 1.0 : 0.0),
                AvgDeltaMae = logs.Any(l => l.DeltaMae.HasValue)
                    ? logs.Where(l => l.DeltaMae.HasValue).Average(l => l.DeltaMae!.Value)
                    : null,

                PerSurvey = logs
                     .GroupBy(l => l.SurveyId)
                     .OrderBy(g => g.Key)
                     .Select(g =>
                     {
                         double surveyMae = g.Average(l => l.Mae);
                         double surveyMaeVariance = g.Average(l => Math.Pow(l.Mae - surveyMae, 2));
                         double? avgImprovement = g.Any(l => l.DeltaMae.HasValue)
                             ? g.Where(l => l.DeltaMae.HasValue).Average(l => l.DeltaMae!.Value)
                             : null;
                         DateTime lastUpdated = g.Max(l => l.Timestamp);

                         return new SurveySnapshot(
                             g.Key,
                             surveys.TryGetValue(g.Key, out var s) ? s.TitleEs : "?",
                             g.Count(),
                             surveyMae,
                             surveyMaeVariance,
                             g.Average(l => l.Spearman),
                             g.Average(l => l.KendallTau),
                             g.Average(l => l.Top1Correct ? 1.0 : 0.0),
                             avgImprovement,
                             lastUpdated
                         );
                     })
                    .ToList()
            };
        }
    }
}
