using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using TFG.Application.DTOs;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Exceptions;
using TFG.Application.HttpExceptionMessages;
using TFG.Application.Interfaces.UseCases.Surveys;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases.Surveys
{
    // Returns surveys ordered to maximise information gain for all prediction
    // models while keeping engagement high (genre preference respected).
    //
    // Ordering pipeline:
    //  1. Group surveys into [preferred-genre | other-genre].
    //  2. Within each group, split further into [in-progress | not-completed].
    //  3. Sort each sub-group by the scoring formula (highest score first).
    //  4. Append completed surveys at the very bottom.
    //
    // Scoring formula within each sub-group:
    //
    //   score(u, e) =
    //       0.45 * model_disagreement(u, e)   ← main driver 
    //     + 0.35 * coverage_deficit(e)             ← avoid over-sampling
    //     + 0.10 * information_gain_potential(e)   ← cross-user ranking variance
    //     + 0.10 * validation_bonus(u, e)          ← occasionally re-validate
    //
    // ── Model disagreement
    //
    //   Measures how much the three representative models disagree on the
    //   predicted ranking for THIS USER on THIS SURVEY:
    //
    //     disagreement = avg( kendall_distance(pred_A, pred_B) )
    //                    over the three pairs {svd_k2 ↔ funk, svd_k2 ↔ ranknet,
    //                                          funk ↔ ranknet}
    //
    //   where kendall_distance(A,B) = (1 - kendall_tau(A,B)) / 2 ∈ [0, 1].
    //   A value of 1 means the two rankings are exactly opposite; 0 means identical.
    //   All components are normalised to [0, 1].
    //   When no PredictionLog data exists yet, scores default to 1.0 (random order).
    public class GetUserSurveyStatusesUseCase : IGetUserSurveyStatusesUseCase
    {

        private readonly IUserSurveyRepository _userSurveyRepository;
        private readonly ISurveyRepository _surveyRepository;
        private readonly IUserRepository _userRepository;
        private readonly IPredictionLogRepository _predictionLogRepository;

        public GetUserSurveyStatusesUseCase(
            IUserSurveyRepository userSurveyRepository, 
            ISurveyRepository surveyRepository, 
            IUserRepository userRepository,
            IPredictionLogRepository predictionLogRepository)
        {
            _userSurveyRepository = userSurveyRepository;
            _surveyRepository = surveyRepository;
            _userRepository = userRepository;
            _predictionLogRepository = predictionLogRepository;
        }

        public async Task<GetUserSurveyStatusesResponse> ExecuteAsync(Guid userId)
        {
            var userSurveys = await _userSurveyRepository.GetAllByUserIdAsync(userId);

            var surveys = await _surveyRepository.GetAllAsync();

            var user = await _userRepository.GetByIdAsync(userId)
                         ?? throw UserHttpExceptionMessages.NotFound();

            var preferredGenreIds = user.MusicalGenres
                .Select(g => g.Id)
                .ToHashSet();

            var userSurveysDict = userSurveys.ToDictionary(us => us.SurveyId);

            var allSurveys = (await _surveyRepository.GetAllAsync()).ToList();

            // Compute survey scores 
            var scores = await ComputeSurveyScores(userId, allSurveys);

            // Build DTOs with ordering
            var dtos = allSurveys
                .Select(s =>
                {
                    userSurveysDict.TryGetValue(s.Id, out var us);
                    var status = us?.Status ?? SurveyStatus.NotCompleted;
                    bool isCompleted = status == SurveyStatus.Completed;
                    bool isInProgress = status == SurveyStatus.InProgress;
                    bool isPreferred = preferredGenreIds.Contains(s.MusicalGenreId);

                    return new SurveyOrderingEntry(
                        SurveyId: s.Id,
                        TitleEs: s.TitleEs,
                        TitleEn: s.TitleEn,
                        StatusString: MapStatus(status),
                        IsCompleted: isCompleted,
                        IsInProgress: isInProgress,
                        IsPreferred: isPreferred,
                        Score: scores.GetValueOrDefault(s.Id, 1.0)
                    );
                })
                .OrderBy(e => e.IsCompleted ? 1 : 0)           // completed → bottom
                .ThenByDescending(e => e.IsPreferred ? 1 : 0)  // preferred genres first
                .ThenByDescending(e => e.Score)                 // then by formula score
                .Select(e => new UserSurveyStatusDTO
                {
                    SurveyId = e.SurveyId,
                    TitleEs = e.TitleEs,
                    TitleEn = e.TitleEn,
                    Status = e.StatusString
                })
                .ToList();

            return new GetUserSurveyStatusesResponse { UserSurveyStatuses = dtos };


        }

        // Scoring formula 

        private async Task<Dictionary<int, double>> ComputeSurveyScores(
            Guid userId, List<Survey> allSurveys)
        {
            // Gather all latest prediction logs per survey
            // (one per user per survey per algorithm)
            // excludeFistSurveyPerUser = true → avoid cold-start noise from users first-ever survey
            var logsBySurvey = new Dictionary<int, List<SurveyLogSummary>>();
            foreach (var s in allSurveys)
            {
                var logs = (await _predictionLogRepository
                    .GetLatestPerUserForSurveyAsync(s.Id, excludeFirstSurveyPerUser: true))
                    .ToList();
                logsBySurvey[s.Id] = BuildSummaries(logs);
            }

            // ── Component 1: Model disagreement for this user ──────────────
            // Variance of predicted rank (position 1-4) across algorithms,
            // averaged over the 4 audios.  High variance = uncertain.
            var disagreement = allSurveys.ToDictionary(
                s => s.Id,
                s => ComputeModelDisagreement(userId, logsBySurvey[s.Id]));

            // ── Component 2: Coverage deficit ─────────────────────────────
            // 1 / (distinct users who completed this survey + 1)
            var rawCoverage = allSurveys.ToDictionary(
                s => s.Id,
                s => logsBySurvey[s.Id].Select(l => l.UserId).Distinct().Count());

            int maxCount = rawCoverage.Values.DefaultIfEmpty(0).Max();
            var coverageDeficit = allSurveys.ToDictionary(
                s => s.Id,
                s => maxCount == 0
                    ? 1.0
                    : 1.0 - (double)rawCoverage[s.Id] / (maxCount + 1));

            // ── Component 3: Information gain potential ────────────────────
            // Standard deviation of actual rankings across users for this survey.
            // High = users disagree = valuable survey to sample.
            var infoGain = allSurveys.ToDictionary(
                s => s.Id,
                s => ComputeInformationGain(logsBySurvey[s.Id]));

            // Normalise all components to [0,1]
            NormaliseDict(disagreement);
            NormaliseDict(coverageDeficit);
            NormaliseDict(infoGain);

            // ── Component 4: Validation bonus ─────────────────────────────
            // When algorithms are confident (low avg MAE), occasionally validate.
            // Uses a deterministic hash per (userId, surveyId) → no flickering.
            var validation = allSurveys.ToDictionary(
                s => s.Id,
                s => ComputeValidationBonus(userId, s.Id, logsBySurvey[s.Id]));

            // ── Combine ────────────────────────────────────────────────────
            return allSurveys.ToDictionary(
                s => s.Id,
                s => 0.45 * disagreement[s.Id]
                     + 0.35 * coverageDeficit[s.Id]
                     + 0.10 * infoGain[s.Id]
                     + 0.10 * validation[s.Id]);
        }

        private static readonly HashSet<PredictionAlgorithm> DisagreementAlgorithms = new()
        {
            PredictionAlgorithm.Svd_k2,   
            PredictionAlgorithm.FunkSvd,   
            PredictionAlgorithm.RankNet    
        };


        // ── Component helpers ────────────────────────────────────────────────
 

        // Model disagreement for userId on a survey.
        //
        // For each of the three pairs (SVD_k2 ↔ FunkSVD, SVD_k2 ↔ RankNet,
        // FunkSVD ↔ RankNet) we compute the Kendall distance:
        //
        //   kendall_distance(A, B) = (1 − kendall_tau(A, B)) / 2  ∈ [0, 1]
        //
        // The disagreement is the average over the three pairs.
        //
        // Returns 1.0 (maximum uncertainty) when fewer than 2 of the 3 models/algorithms
        // have a logged prediction for this user on this survey.
        private static double ComputeModelDisagreement(
            Guid userId, List<SurveyLogSummary> logs)
        {
            // Latest prediction per algorithm for THIS user, filtered to the
            // three representative algorithms only
            var userPreds = logs
                .Where(l => l.UserId == userId
                         && DisagreementAlgorithms.Contains(l.Algorithm))
                .GroupBy(l => l.Algorithm)
                .ToDictionary(
                    g => g.Key,
                    g => DeserializeRanking(
                             g.OrderByDescending(l => l.Timestamp).First()
                              .PredictedRankingJson));

            // We need at least 2 algorithms to compute a pairwise distance
            var available = userPreds
                .Where(kv => kv.Value != null)
                .Select(kv => (kv.Key, Ranking: kv.Value!))
                .ToList();

            if (available.Count < 2) return 1.0;

            // Enumerate all C(n,2) pairs and average their Kendall distances
            double totalDist = 0;
            int pairs = 0;

            for (int i = 0; i < available.Count - 1; i++)
                for (int j = i + 1; j < available.Count; j++)
                {
                    double tau = ComputeKendallTau(available[i].Ranking, available[j].Ranking);
                    double dist = (1.0 - tau) / 2.0;   // map [-1,1] → [0,1]
                    totalDist += dist;
                    pairs++;
                }

            return pairs == 0 ? 1.0 : totalDist / pairs;
        }

        // Kendall τ between two audioId→rank dictionaries.
        // Returns 0.0 when the rankings share fewer than 2 common audio IDs.
        private static double ComputeKendallTau(
            Dictionary<int, int> a, Dictionary<int, int> b)
        {
            var ids = a.Keys.Intersect(b.Keys).ToList();
            int n = ids.Count;
            if (n < 2) return 0.0;

            int concordant = 0, discordant = 0;

            for (int i = 0; i < n - 1; i++)
                for (int j = i + 1; j < n; j++)
                {
                    int signA = Math.Sign(a[ids[i]] - a[ids[j]]);
                    int signB = Math.Sign(b[ids[i]] - b[ids[j]]);

                    if (signA == 0 || signB == 0) continue;
                    if (signA == signB) concordant++;
                    else discordant++;
                }

            int total = concordant + discordant;
            return total == 0 ? 0.0 : (double)(concordant - discordant) / total;
        }

        private static double ComputeInformationGain(List<SurveyLogSummary> logs)
        {
            // Use actual rankings of all users for this survey
            var actualRankings = logs
                .GroupBy(l => l.UserId)
                .Select(g => g.OrderByDescending(l => l.Timestamp).First())
                .Select(l => DeserializeRanking(l.ActualRankingJson))
                .Where(d => d != null)
                .ToList();

            if (actualRankings.Count < 2) return 1.0; // no data → max gain

            var audioIds = actualRankings[0]!.Keys.ToList();
            double totalStd = 0;
            foreach (var aid in audioIds)
            {
                var ranks = actualRankings.Select(d => (double)d![aid]).ToList();
                double mean = ranks.Average();
                double std = Math.Sqrt(ranks.Average(r => (r - mean) * (r - mean)));
                totalStd += std;
            }

            // Max std for uniform distribution over 1–4 ≈ 1.12
            return Math.Min(totalStd / audioIds.Count / 1.12, 1.0);
        }

        private static double ComputeValidationBonus(
            Guid userId, int surveyId, List<SurveyLogSummary> logs)
        {
            if (!logs.Any()) return 0.0;

            double avgMae = logs.Average(l => l.Mae);
            double confidence = Math.Exp(-avgMae); // high confidence = low MAE

            // Deterministic 15% sampling using (userId, surveyId) hash
            int hash = HashCode.Combine(userId, surveyId);
            bool selected = Math.Abs(hash) % 100 < 15;

            return selected ? confidence : 0.0;
        }

        private static void NormaliseDict(Dictionary<int, double> d)
        {
            double min = d.Values.DefaultIfEmpty(0).Min();
            double max = d.Values.DefaultIfEmpty(1).Max();
            if (max - min < 1e-10) return;
            foreach (var key in d.Keys.ToList())
                d[key] = (d[key] - min) / (max - min);
        }

        // ── Serialisation helpers ────────────────────────────────────────────

        private static List<SurveyLogSummary> BuildSummaries(
            IEnumerable<PredictionLog> logs)
        {
            return logs.Select(l => new SurveyLogSummary(
                l.UserId, l.Algorithm,
                l.PredictedRanking, l.ActualRanking,
                l.Mae, l.Timestamp)).ToList();
        }

        private static Dictionary<int, int>? DeserializeRanking(string json)
        {
            try
            {
                return JsonSerializer
                    .Deserialize<Dictionary<string, int>>(json)
                    ?.ToDictionary(kv => int.Parse(kv.Key), kv => kv.Value);
            }
            catch { return null; }
        }


        private static string MapStatus(SurveyStatus status)
        {
            return status switch
            {
                SurveyStatus.NotCompleted => "not-completed",
                SurveyStatus.InProgress => "in-progress",
                SurveyStatus.Completed => "completed",
                _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
            };
        }

        // ── Private types ────────────────────────────────────────────────────

        private record SurveyOrderingEntry(
            int SurveyId, string TitleEs, string TitleEn ,string StatusString,
            bool IsCompleted, bool IsInProgress, bool IsPreferred, double Score);

        private record SurveyLogSummary(
            Guid UserId, PredictionAlgorithm Algorithm,
            string PredictedRankingJson, string ActualRankingJson,
            double Mae, DateTime Timestamp);
    }
}

