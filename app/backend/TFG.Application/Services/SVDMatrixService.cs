using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using TFG.Application.DTOs.Logs;
using TFG.Application.Interfaces.Predictions;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Interfaces;
using TFG.Domain.Services;
using MathNet.Numerics.LinearAlgebra;

namespace TFG.Application.Services
{
    // Reconstructs the global rating matrix R used for SVD:
    //   Rows    = eligible users (those with ≥1 completed survey within the filters).
    //   Columns = all surveys, ordered by survey ID.
    //   Cells   = actual rankings when the user answered the survey, SVD k=2
    //             predicted rankings (marked with *) when they did not.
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

            // Same eligibility logic used elsewhere
            var logs = (await _predictionLogRepository.GetLatestPerUserSurveyAsync(
                    PredictionAlgorithm.Svd_k2,
                    before: null,
                    maxUsers: null))
                .ToList();

            if (before.HasValue)
                logs = logs.Where(l => l.Timestamp < before.Value).ToList();

            var userIds = logs
                .GroupBy(l => l.UserId)
                .OrderBy(g => g.Min(l => l.Timestamp))
                .Select(g => g.Key)
                .Take(maxUsers ?? int.MaxValue)
                .ToList();

            var rankings = (await _userSurveyRepository.GetAllRankingsAsync())
                .Where(r => userIds.Contains(r.UserId))
                .ToList();

            // Actual rankings displayed as-is
            var actualRankings = rankings
                .GroupBy(r => (r.UserId, r.SurveyId))
                .ToDictionary(
                    g => g.Key,
                    g => string.Join("-",
                        g.OrderBy(r => r.AudioId)
                         .Select(r => PredictionMetricsService.ConvertDomainRankToModelRank(r.Position))));

            // Convert to model format
            var trainingRankings = rankings
                .Select(r => new RankingEntry(
                    r.UserId,
                    r.SurveyId,
                    r.AudioId,
                    PredictionMetricsService.ConvertDomainRankToModelRank(r.Position)))
                .ToList();

            if (!trainingRankings.Any())
            {
                return new SvdMatrix
                {
                    GeneratedAt = DateTime.UtcNow,
                    Before = before,
                    MaxUsers = maxUsers,
                    SurveyTitles = allSurveys.Select(s => s.TitleEs).ToList(),
                    Rows = userIds
                        .Select(u => new SvdMatrixRow(
                            u,
                            allSurveys.Select(_ => "NA").ToList()))
                        .ToList()
                };
            }

            // ── Build user × audio matrix ───────────────────────────────

            var audioIds = trainingRankings
                .Select(r => r.AudioId)
                .Distinct()
                .OrderBy(id => id)
                .ToList();

            int n = userIds.Count;
            int m = audioIds.Count;

            var userIndex = userIds
                .Select((id, i) => (id, i))
                .ToDictionary(x => x.id, x => x.i);

            var audioIndex = audioIds
                .Select((id, i) => (id, i))
                .ToDictionary(x => x.id, x => x.i);

            double[,] raw = new double[n, m];

            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                    raw[i, j] = double.NaN;

            foreach (var r in trainingRankings)
            {
                raw[
                    userIndex[r.UserId],
                    audioIndex[r.AudioId]
                ] = r.Rank;
            }

            // ── Column mean imputation ──────────────────────────────────

            double[] colMean = new double[m];

            for (int j = 0; j < m; j++)
            {
                int audioId = audioIds[j];

                var vals = trainingRankings
                    .Where(r => r.AudioId == audioId)
                    .Select(r => (double)r.Rank)
                    .ToList();

                colMean[j] = vals.Count > 0
                    ? vals.Average()
                    : 2.5;
            }

            double[,] imputed = (double[,])raw.Clone();

            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < m; j++)
                {
                    if (double.IsNaN(imputed[i, j]))
                        imputed[i, j] = colMean[j];
                }
            }

            // ── Global mean + centering ────────────────────────────────

            double globalMean = 0;

            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < m; j++)
                {
                    globalMean += imputed[i, j];
                }
            }

            globalMean /= (n * m);

            var matrix = Matrix<double>.Build.Dense(
                n,
                m,
                (i, j) => imputed[i, j] - globalMean);

            // ── SVD k=2 ────────────────────────────────────────────────

            var svd = matrix.Svd(true);

            int k = Math.Min(2, Math.Min(n, m));

            var Uk = svd.U.SubMatrix(0, n, 0, k);

            var Sk = Matrix<double>.Build
                .DiagonalOfDiagonalArray(
                    svd.S.Take(k).ToArray());

            var VTk = svd.VT.SubMatrix(0, k, 0, m);

            var Rhat = Uk * Sk * VTk;

            // ── Build output matrix ────────────────────────────────────

            var rows = userIds.Select(uid =>
            {
                var cells = allSurveys.Select(survey =>
                {
                    // Real ranking always wins
                    if (actualRankings.TryGetValue(
                        (uid, survey.Id),
                        out var actual))
                    {
                        return actual;
                    }

                    // Generate prediction from reconstructed matrix
                    var surveyAudioIds = survey.Audios
                        .OrderBy(a => a.Id)
                        .Select(a => a.Id)
                        .ToList();

                    if (surveyAudioIds.Count != 4)
                        return "NA";

                    var scores = new Dictionary<int, double>();

                    foreach (var audioId in surveyAudioIds)
                    {
                        if (!audioIndex.TryGetValue(audioId, out int aj))
                            continue;

                        scores[audioId] =
                            Rhat[userIndex[uid], aj] + globalMean;
                    }

                    if (scores.Count != 4)
                        return "NA";

                    var predicted =
                        PredictionMetricsService.ScoresToRanks(scores);

                    return string.Join("-",
                        surveyAudioIds.Select(a => predicted[a])) + "*";
                })
                .ToList();

                return new SvdMatrixRow(uid, cells);
            })
            .ToList();

            return new SvdMatrix
            {
                GeneratedAt = DateTime.UtcNow,
                Before = before,
                MaxUsers = maxUsers,
                SurveyTitles = allSurveys
                    .Select(s => s.TitleEs)
                    .ToList(),
                Rows = rows
            };
        }

    }

}