using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using TFG.Application.DTOs.Logs;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Interfaces;
using TFG.Domain.Services;

namespace TFG.Application.Services
{
    // Reconstructs the global rating matrix R used for SVD:
    //   Rows    = eligible users (those with ≥1 completed survey within the filters).
    //   Columns = all surveys, ordered by survey ID.
    //   Cells   = actual rankings when the user answered the survey, SVD k=2
    //             predicted rankings (marked with *) when they did not, or "NA"
    //             when no prediction is available either.
    //
    // Rankings are formatted as "r1-r2-r3-r4" where rᵢ is the position
    // (1=least preferred, 4=most preferred) of the i-th audio in ascending
    // audio-id order.
    public class SvdMatrixService
    {
        private readonly IPredictionLogRepository _predictionLogRepository;
        private readonly ISurveyRepository _surveyRepository;
        private readonly IUserSurveyRepository _userSurveyRepository;

        public SvdMatrixService(
            IPredictionLogRepository predictionLogRepo,
            ISurveyRepository surveyRepository,
            IUserSurveyRepository userSurveyRepository)
        {
            _predictionLogRepository = predictionLogRepo;
            _surveyRepository = surveyRepository;
            _userSurveyRepository = userSurveyRepository;
        }

        public async Task<SvdMatrix> GenerateAsync(
            DateTime? before,
            int? maxUsers)
        {
            var allSurveys = (await _surveyRepository.GetAllAsync())
                .OrderBy(s => s.Id)
                .ToList();

            // Svd_k2 logs provide both user eligibility and predicted cells
            var predLogs = (await _predictionLogRepository.GetLatestPerUserSurveyAsync(
                    PredictionAlgorithm.Svd_k2, before: null, maxUsers: null))
                .ToList();

            if (before.HasValue)
                predLogs = predLogs.Where(l => l.Timestamp < before.Value).ToList();

            // Eligible users ordered by first activity
            var userIds = predLogs
                .GroupBy(l => l.UserId)
                .OrderBy(g => g.Min(l => l.Timestamp))
                .Select(g => g.Key)
                .Take(maxUsers ?? int.MaxValue)
                .ToList();

            // Actual rankings: (userId, surveyId) → "r1-r2-r3-r4"
            var actualRankings = (await _userSurveyRepository.GetAllRankingsAsync())
               .Where(r => userIds.Contains(r.UserId))
               .GroupBy(r => (r.UserId, r.SurveyId))
               .ToDictionary(
                   g => g.Key,
                   g => string.Join("-",
                       g.OrderBy(r => r.AudioId)
                        .Select(r =>
                            // convert domain → model rank
                            PredictionMetricsService.ConvertDomainRankToModelRank(r.Position)
                        )
               ));

            // Predicted rankings indexed by (userId, surveyId)
            var predIndex = predLogs
                .Where(l => userIds.Contains(l.UserId))
                .ToDictionary(l => (l.UserId, l.SurveyId));

            // Build rows
            var rows = userIds.Select(uid =>
            {
                var cells = allSurveys.Select(survey =>
                {
                    // Prefer actual ranking
                    if (actualRankings.TryGetValue((uid, survey.Id), out var actual))
                        return actual;

                    // Fall back to SVD prediction (marked with *)
                    if (predIndex.TryGetValue((uid, survey.Id), out var log)
                        && !string.IsNullOrEmpty(log.PredictedRanking))
                        return FormatRankingJson(log.PredictedRanking) + "*";

                    return "NA";
                }).ToList();

                return new SvdMatrixRow(uid, cells);
            }).ToList();

            return new SvdMatrix
            {
                GeneratedAt = DateTime.UtcNow,
                Before = before,
                MaxUsers = maxUsers,
                SurveyTitles = allSurveys.Select(s => s.Title).ToList(),
                Rows = rows
            };
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static string FormatRankingJson(string json)
        {
            try
            {
                var dict = JsonSerializer.Deserialize<Dictionary<string, int>>(json)!;
                return string.Join("-",
                    dict.OrderBy(kv => int.Parse(kv.Key)).Select(kv => kv.Value));
            }
            catch { return "?"; }
        }
    }
}
